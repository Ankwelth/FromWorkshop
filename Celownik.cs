// ===== Celownik PB (TargetSelector v1) =====
// 1. Postaw Programmable Block na swoim statku, nazwij go tak, żeby nazwa zawierała [Celownik]
//    (np. "PB [Celownik]").
// 2. Wklej cały ten tekst do PB (Edit -> zaznacz wszystko -> wklej), Check Code, OK.
// 3. Plugin TargetSelector sam uruchamia ten PB z argumentami:
//      cel <idBloku> <idGridu>   -> wszystkie bronie WeaponCore celują w ten blok
//      stop                      -> zwolnij cel, bronie wracają do zwykłego AI
// Opcje w Custom Data PB (tworzą się same przy pierwszym uruchomieniu):
//      Grupa=        nazwa grupy broni (puste = wszystkie bronie WeaponCore na statku)
//      WymusStrzal=true   strzelaj, gdy broń jest wycelowana w blok (false = tylko AI decyduje)
// W ekranie PB (terminal) widać, ile broni faktycznie namierza blok.

IReadOnlyDictionary<string, Delegate> wc;
Action<IMyTerminalBlock, long, int> setWeaponTarget;
Func<IMyTerminalBlock, int, MyDetectedEntityInfo> getWeaponTarget;
Func<IMyTerminalBlock, long, int, bool> setAiFocus;
Func<IMyTerminalBlock, long, bool> releaseAiFocus;
Func<IMyTerminalBlock, long, int, bool> isTargetAligned;
Func<IMyTerminalBlock, long, int, bool> canShootTarget;
Action<IMyTerminalBlock, bool, int> fireWeaponOnce;
Func<IMyTerminalBlock, bool> hasCoreWeapon;

readonly List<IMyTerminalBlock> weapons = new List<IMyTerminalBlock>();
long targetBlock, targetGrid;
string groupName = "";
bool forceFire = true;
int ticks;
string lastError = "";

public Program()
{
    Runtime.UpdateFrequency = UpdateFrequency.None;
    ReadConfig();
    if (!LoadApi()) Echo("Brak WeaponCore API: " + lastError);
    else Echo("Celownik gotowy. Czekam na cel od pluginu.");
}

void ReadConfig()
{
    if (string.IsNullOrWhiteSpace(Me.CustomData))
        Me.CustomData = "Grupa=\nWymusStrzal=true\n";
    foreach (var line in Me.CustomData.Split('\n'))
    {
        var kv = line.Split(new[] { '=' }, 2);
        if (kv.Length != 2) continue;
        var k = kv[0].Trim().ToLowerInvariant();
        var v = kv[1].Trim();
        if (k == "grupa") groupName = v;
        else if (k == "wymusstrzal") forceFire = v.ToLowerInvariant() != "false";
    }
}

T Get<T>(string name) where T : class
{
    Delegate d;
    if (wc != null && wc.TryGetValue(name, out d)) { var t = d as T; if (t != null) return t; }
    lastError += name + " ";
    return null;
}

bool LoadApi()
{
    lastError = "";
    wc = Me.GetProperty("WcPbAPI")?.As<IReadOnlyDictionary<string, Delegate>>().GetValue(Me);
    if (wc == null) { lastError = "WcPbAPI (czy WeaponCore jest na serwerze?)"; return false; }
    setWeaponTarget = Get<Action<IMyTerminalBlock, long, int>>("SetWeaponTarget");
    getWeaponTarget = Get<Func<IMyTerminalBlock, int, MyDetectedEntityInfo>>("GetWeaponTarget");
    setAiFocus = Get<Func<IMyTerminalBlock, long, int, bool>>("SetAiFocus");
    releaseAiFocus = Get<Func<IMyTerminalBlock, long, bool>>("ReleaseAiFocus");
    isTargetAligned = Get<Func<IMyTerminalBlock, long, int, bool>>("IsTargetAligned");
    canShootTarget = Get<Func<IMyTerminalBlock, long, int, bool>>("CanShootTarget");
    fireWeaponOnce = Get<Action<IMyTerminalBlock, bool, int>>("FireWeaponOnce");
    hasCoreWeapon = Get<Func<IMyTerminalBlock, bool>>("HasCoreWeapon");
    return setWeaponTarget != null && hasCoreWeapon != null;
}

void CollectWeapons()
{
    weapons.Clear();
    if (!string.IsNullOrEmpty(groupName))
    {
        var g = GridTerminalSystem.GetBlockGroupWithName(groupName);
        if (g != null) g.GetBlocks(weapons, b => hasCoreWeapon(b));
    }
    if (weapons.Count == 0)
        GridTerminalSystem.GetBlocks(weapons);
    weapons.RemoveAll(b => !b.IsSameConstructAs(Me) || !hasCoreWeapon(b));
}

public void Main(string argument, UpdateType updateSource)
{
    if (wc == null && !LoadApi()) { Echo("Brak WeaponCore API: " + lastError); return; }

    if ((updateSource & (UpdateType.Terminal | UpdateType.Trigger | UpdateType.Script)) != 0 && !string.IsNullOrWhiteSpace(argument))
    {
        var parts = argument.Trim().Split(' ');
        if (parts[0] == "cel" && parts.Length >= 3)
        {
            long b, g;
            if (long.TryParse(parts[1], out b) && long.TryParse(parts[2], out g))
            {
                ReadConfig();
                CollectWeapons();
                targetBlock = b;
                targetGrid = g;
                if (setAiFocus != null) setAiFocus(Me, targetGrid, 0);
                Runtime.UpdateFrequency = UpdateFrequency.Update10;
                ticks = 0;
                Apply();
            }
        }
        else if (parts[0] == "stop")
        {
            foreach (var w in weapons) setWeaponTarget(w, 0, 0);
            if (releaseAiFocus != null) releaseAiFocus(Me, Me.OwnerId);
            targetBlock = targetGrid = 0;
            Runtime.UpdateFrequency = UpdateFrequency.None;
            Echo("Cel zwolniony. Bronie wracają do AI.");
            return;
        }
    }

    if ((updateSource & UpdateType.Update10) != 0 && targetBlock != 0) Apply();
}

void Apply()
{
    int onBlock = 0, onGrid = 0, aligned = 0, fired = 0;
    foreach (var w in weapons)
    {
        if (!w.IsFunctional) continue;
        setWeaponTarget(w, targetBlock, 0);

        if (getWeaponTarget != null)
        {
            var t = getWeaponTarget(w, 0);
            if (t.EntityId == targetBlock) onBlock++;
            else if (t.EntityId == targetGrid) onGrid++;
        }

        bool ok = isTargetAligned != null && isTargetAligned(w, targetBlock, 0);
        if (ok) aligned++;
        if (forceFire && ok && fireWeaponOnce != null && (canShootTarget == null || canShootTarget(w, targetBlock, 0)))
        {
            fireWeaponOnce(w, false, 0);
            fired++;
        }
    }

    ticks++;
    Echo("Celownik — cel: blok " + targetBlock);
    Echo("Broni WeaponCore: " + weapons.Count + (weapons.Count == 0 ? "  (brak broni WeaponCore na statku/grupie!)" : ""));
    Echo("Namierza BLOK: " + onBlock + "   namierza grid: " + onGrid);
    Echo("Wycelowane: " + aligned + "   strzały wymuszone: " + fired);
    if (lastError.Length > 0) Echo("Brak w API: " + lastError);
}
