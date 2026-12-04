// ===== DUTC SOLAR TRACKER ===== v1.5
// v1.5: aim by oxygen farms. Put [SOLAR] in an oxygen farm's name (half farms too) and its
//       array turns the farms to the sun instead of the panels.
// v1.4.2: [SOLAR] on rotors and [ignore] on panels work in any case, the screen tag is found
//       after another [..] that starts the same way, and a free-turning helper rotor gets its
//       torque back when it has to take over as the driver.
// v1.4.1: lighter on big bases that put [brackets] in every block name (only blocks with a
//       screen are checked for the screen tag now).
// v1.4: night lights. Put [NIGHT] in a light's name and it goes on at sunset, off at sunrise.
// v1.3: works with Dutc Power Deck. Run both on the same ship/station and they find each
//       other: this screen shows your battery level, and Power Deck's [POWER] screen shows
//       each array as one row instead of a row per panel.
// v1.2: new screen look shared by all DUTC scripts (header with hazard stripes,
//       striped rows, page scrollbar).
// v1.1: any number of arrays on one PB, each numbered on screen; "off 2" / "align 1" per array;
//       arms and panels found through untagged pistons, rotors or hinges in between.
// Points your solar panels at the sun with rotors and hinges, and shows how well they're doing.
//
// SETUP: put [SOLAR] in the name of every rotor and hinge that moves panels. That's it -
// the script works out the layout by itself. Build as many arrays as you like, any of these:
//
//   1-AXIS  rotor -> solar panels
//   2-AXIS  rotor (turns) -> rotor or hinge (tilts) -> solar panels
//   BIG     rotor (turns) -> a rotor or hinge on each side, each tilting its own wing of panels
//
//   Every tagged base rotor is its own array, so one PB runs arrays all round your base.
//   They're numbered on the screen in name order (name them "A", "B"... to set the order).
//   Wing held by a rotor/hinge at BOTH ends? Tag both: one drives it,
//   the other is set to turn freely (torque 0) so they don't fight.
//
// Farms on one side? Panels make the same power from either face, so an array can lock
//   either way round. Put [SOLAR] in your oxygen farm names and that array aims the farms
//   at the sun instead (algae farms can't be read by scripts, but ones beside them follow).
//
// Screen tags (put in LCD/cockpit name):
//   [SOLAR]   = overview of every array (the PB's own screen shows it too)
//   Cockpit surfaces: [SOLAR:1] = second screen, etc.
//
// Night lights: put [NIGHT] in the name of any light (or any other block you can switch
//   on/off) and it turns on when the sun sets and off when it rises. The brightest solar
//   panel on the grid decides, so this works with plain fixed panels too, no trackers needed.
//   Lights only get switched at sunset and sunrise, so you can still flip them by hand between.
//
// Toolbar / terminal arguments (optional, add a number for one array: "off 2"):
//   align  = realign now
//   off    = stop and lock the rotors
//   on     = resume tracking
//   rescan = reload blocks right away (it also rescans by itself every ~10s)

string TAG = "[SOLAR]";          // tracker rotors/hinges and screens
string IGNORE_TAG = "[ignore]";  // solar panels with this in the name are left out
double RECHECK_SECONDS = 60;     // a locked tracker looks for a better angle this often
double RECHECK_DROP = 0.5;       // % - realign early if output falls this much
float MAX_RPM = 1.5f;            // fastest alignment speed (far from the sun)
float MIN_RPM = 0.05f;           // slowest speed (fine tuning near the sun)
float SCAN_RPM = 1.0f;           // speed while sweeping around to find the sun
double SCAN_SECONDS = 90;        // stop sweeping after this long (probably night)
double DARK_WAIT_SECONDS = 120;  // first wait in the dark before sweeping again (doubles up to 10 min)
bool LOCK_WHEN_IDLE = true;      // lock rotors while they hold position
double PAGE_SECONDS = 3;         // how long each list page shows before scrolling
string NIGHT_TAG = "[NIGHT]";    // blocks with this in the name go on at night, off by day
double NIGHT_SUN = 5;            // % - it's night when no solar panel gets more sun than this

//======= no need to edit below =======

Color COL_BG    = new Color(8, 10, 16);
Color COL_FRAME = new Color(95, 105, 125);
Color COL_TEXT  = new Color(210, 220, 235);
Color COL_DIM   = new Color(110, 120, 140);
Color COL_GOOD  = new Color(80, 220, 120);
Color COL_WARN  = new Color(255, 190, 60);
Color COL_BAD   = new Color(255, 80, 70);
Color COL_BLUE  = new Color(120, 160, 255);
Color COL_PANEL = new Color(18, 22, 32);
Color COL_BRAND = new Color(255, 138, 61); // Solar Tracker accent (header, scrollbar)

const double EPS = 1e-7;            // MW - smallest change that counts as a new reading
const double TOL = 0.0005;          // 0.05% below the best reading = moving away from the sun
const int MAX_REVERSALS = 4;        // each reversal halves the speed; stop after this many
const double SEARCH_SECONDS = 120;  // give up on one axis after this long
const double DARK = 0.005, LIGHT = 0.01; // efficiency below/above which a tracker is dark/lit
const double LARGE_MW = 0.16, SMALL_MW = 0.04; // full-sun output of one panel (raised if the game reports more)

enum Phase { Idle, Yaw, Pitch, Scan, Dark }

class Axis
{
    public IMyMotorStator Rotor;
    public List<IMySolarPanel> Panels = new List<IMySolarPanel>();
    public List<IMyOxygenFarm> Farms = new List<IMyOxygenFarm>(); // [SOLAR] farms: aimed instead of the panels
    public bool Done = true, Improved, FreeFlip;
    public int Dir = 1, Reversals, Cooldown, Stuck;
    public double Best, Last, Scale = 1, Started;
    public float LastAngle;
}

class Tracker
{
    public int Num;
    public long RootId;
    public string Name;
    public Axis Yaw;                                  // null for a one-axis tracker
    public List<Axis> Arms = new List<Axis>();
    public List<IMySolarPanel> Panels = new List<IMySolarPanel>();
    public Phase Phase = Phase.Idle;
    public bool Paused;
    public double Since, NextCheck, Settled, Output, Max, DarkWait;
}

List<Tracker> trackers = new List<Tracker>();
List<IMyMotorStator> rotors = new List<IMyMotorStator>();
List<IMyMechanicalConnectionBlock> mechs = new List<IMyMechanicalConnectionBlock>();
Dictionary<long, IMyCubeGrid> parent = new Dictionary<long, IMyCubeGrid>();
List<IMySolarPanel> panels = new List<IMySolarPanel>();
List<IMyOxygenFarm> farms = new List<IMyOxygenFarm>();
List<IMyTerminalBlock> tagged = new List<IMyTerminalBlock>();
List<IMyTextSurface> screens = new List<IMyTextSurface>();
double now, largeMax = LARGE_MW, smallMax = SMALL_MW;
double totalOut, totalMax;
int panelCount, helpers, rescan = 0, tick = 0;
long signature;

// link with Dutc Power Deck: messages stay on this ship/station, so docked ships keep their own
const string SOLAR_LINK = "DUTC_SOLAR", POWER_LINK = "DUTC_POWER";
IMyBroadcastListener powerLink;
double battPct, battNet, battSeen = -100;
int battCount;
StringBuilder link = new StringBuilder();

// night lights: switched once at sunset and once at sunrise (and once when first found)
const double NIGHT_DELAY = 10;   // s - day or night must hold this long before lights switch
List<IMyFunctionalBlock> nightBlocks = new List<IMyFunctionalBlock>();
HashSet<long> nightSet = new HashSet<long>(); // already switched since the last change
int night = -1, nightVote = -1;  // -1 = not sure yet, 0 = day, 1 = night
double nightVoteSince, sunPct;
bool sunSeen;

public Program()
{
    powerLink = IGC.RegisterBroadcastListener(POWER_LINK);
    Scan();
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
}

public void Main(string arg, UpdateType src)
{
    tick++;
    now += Runtime.TimeSinceLastRun.TotalSeconds;
    arg = arg.Trim().ToLower();

    // "off" = every array, "off 2" = just array 2
    string cmd = arg; int target = 0;
    int sp = arg.IndexOf(' ');
    if (sp > 0) { cmd = arg.Substring(0, sp); int.TryParse(arg.Substring(sp + 1).Trim(), out target); }

    if (cmd == "rescan") signature = 0;
    if (cmd == "rescan" || --rescan <= 0) { Scan(); rescan = 60; } // re-scan every ~10s

    totalOut = 0; totalMax = 0; panelCount = 0;
    foreach (var t in trackers)
    {
        t.Output = Out(t.Panels); t.Max = Cap(t.Panels);
        totalOut += t.Output; totalMax += t.Max; panelCount += t.Panels.Count;
    }

    foreach (var t in trackers)
    {
        if (target > 0 && t.Num != target) continue;
        if (cmd == "off") { t.Paused = true; Hold(t); t.Phase = Phase.Idle; }
        else if (cmd == "on" || cmd == "align") { t.Paused = false; Align(t); }
    }

    foreach (var t in trackers) if (!t.Paused) Run(t);
    NightLights();
    ReadPower();
    if (tick % 6 == 0) SendStatus();

    Echo("DUTC Solar Tracker" + (AllPaused() ? " [STOPPED]" : ""));
    if (BattLinked()) Echo("Power Deck linked: battery " + battPct.ToString("0") + "%");
    Echo("Arrays: " + trackers.Count + "  Panels: " + panelCount);
    if (helpers > 0) Echo("Free-turning helper rotors: " + helpers);
    Echo("Output: " + FmtPower(totalOut) + " / " + FmtPower(totalMax) + " (" + Pct(totalOut, totalMax) + "%)");
    Echo("Screens: " + screens.Count);
    if (nightBlocks.Count > 0)
        Echo("Night lights: " + nightBlocks.Count + (!sunSeen ? ", no solar panel to see the sun with"
            : (night == 1 ? " on (night)" : (night == 0 ? " off (day)" : " (reading the sun...)")) + ", sun " + sunPct.ToString("0") + "%"));
    if (trackers.Count == 0) Echo("No arrays found. Put " + TAG + " in your tracker rotor and hinge names.");
    foreach (var t in trackers)
        Echo(t.Num + " " + t.Name + ": " + (t.Yaw != null ? "turn + " + t.Arms.Count + " tilt" : "1 axis") + ", "
            + t.Panels.Count + " panels, " + (Aim(t).Farms.Count > 0 ? "aims " + Aim(t).Farms.Count + " farms, " : "") + StateText(t) + "  " + Pct(t.Output, t.Max) + "%");

    if (tick % 3 == 0 || arg != "") foreach (var s in screens) Draw(s);
}

bool AllPaused()
{
    if (trackers.Count == 0) return false;
    foreach (var t in trackers) if (!t.Paused) return false;
    return true;
}

// ================= BLOCKS =================

void Scan()
{
    // same construct only: rotor/hinge subgrids count, ships docked on connectors don't
    GridTerminalSystem.GetBlocksOfType(rotors, r => r.IsSameConstructAs(Me) && Has(r.CustomName, TAG));
    GridTerminalSystem.GetBlocksOfType(mechs, m => m.IsSameConstructAs(Me));
    GridTerminalSystem.GetBlocksOfType(panels, p => p.IsSameConstructAs(Me) && !Has(p.CustomName, IGNORE_TAG));
    GridTerminalSystem.GetBlocksOfType(farms, f => f.IsSameConstructAs(Me) && Has(f.CustomName, TAG));
    GridTerminalSystem.GetBlocksOfType<IMyTextSurfaceProvider>(tagged, b => b.IsSameConstructAs(Me) && b.CustomName.Contains("["));
    GridTerminalSystem.GetBlocksOfType(nightBlocks, b => b.IsSameConstructAs(Me) && b.EntityId != Me.EntityId
        && b.CustomName.IndexOf(NIGHT_TAG, StringComparison.OrdinalIgnoreCase) >= 0);
    CollectScreens();

    // only rebuild when something changed, so a rescan doesn't interrupt alignment
    long sig = rotors.Count * 7919L + mechs.Count * 131L + panels.Count;
    foreach (var r in rotors) sig = sig * 31 + r.CustomName.GetHashCode();
    foreach (var m in mechs) sig = sig * 31 + m.EntityId + (m.TopGrid != null ? m.TopGrid.EntityId : 0);
    foreach (var p in panels) sig = sig * 31 + p.EntityId + p.CubeGrid.EntityId;
    foreach (var f in farms) sig = sig * 31 + f.EntityId + f.CubeGrid.EntityId;
    if (sig == signature) return;
    signature = sig;
    Build();
}

void Build()
{
    var wasPaused = new HashSet<long>();
    foreach (var t in trackers) { if (t.Paused) wasPaused.Add(t.RootId); Hold(t); }
    trackers.Clear();
    helpers = 0;

    // which grid each rotor/hinge/piston top sits on, so chains of moving parts can be followed
    parent.Clear();
    foreach (var m in mechs) if (m.TopGrid != null) parent[m.TopGrid.EntityId] = m.CubeGrid;

    // one driver per moving part: a second tagged rotor/hinge on the same part turns freely
    var drivers = new List<IMyMotorStator>();
    var byTop = new Dictionary<long, IMyMotorStator>();
    foreach (var r in rotors)
    {
        if (r.TopGrid == null) continue;
        if (byTop.ContainsKey(r.TopGrid.EntityId)) { Free(r); continue; }
        byTop[r.TopGrid.EntityId] = r;
        drivers.Add(r);
    }

    // the tracker rotor each driver sits on (null = it's a base rotor)
    var below = new Dictionary<long, IMyMotorStator>();
    foreach (var r in drivers) below[r.EntityId] = Under(r.CubeGrid, byTop);

    // each panel (and [SOLAR] farm) belongs to the nearest tracker rotor under it; deeper rotors count as their arm
    var owned = new Dictionary<long, List<IMySolarPanel>>();
    foreach (var p in panels) Own(owned, p, byTop, below);
    var ownedFarms = new Dictionary<long, List<IMyOxygenFarm>>();
    foreach (var f in farms) Own(ownedFarms, f, byTop, below);

    var roots = new List<IMyMotorStator>();
    foreach (var r in drivers) if (below[r.EntityId] == null) roots.Add(r);
    roots.Sort((a, b) => string.Compare(a.CustomName, b.CustomName, StringComparison.OrdinalIgnoreCase));

    foreach (var root in roots)
    {
        var t = new Tracker { RootId = root.EntityId, Name = CleanName(root.CustomName), Paused = wasPaused.Contains(root.EntityId) };
        foreach (var c in drivers)
        {
            if (below[c.EntityId] != root) continue;
            var arm = NewAxis(c, owned, ownedFarms);
            if (arm.Panels.Count + arm.Farms.Count > 0) t.Arms.Add(arm);
        }
        var own = NewAxis(root, owned, ownedFarms);
        if (t.Arms.Count == 0)
        {
            if (own.Panels.Count + own.Farms.Count == 0) continue;
            t.Arms.Add(own);
            t.Panels = own.Panels;
        }
        else
        {
            t.Yaw = own;
            foreach (var a in t.Arms) { t.Yaw.Panels.AddRange(a.Panels); t.Yaw.Farms.AddRange(a.Farms); }
            t.Panels = t.Yaw.Panels;
        }
        t.Num = trackers.Count + 1;
        trackers.Add(t);
    }
}

// nearest tracker rotor below grid g, following any rotors/hinges/pistons in between
IMyMotorStator Under(IMyCubeGrid g, Dictionary<long, IMyMotorStator> byTop)
{
    for (int depth = 0; g != null && depth < 20; depth++)
    {
        IMyMotorStator r; IMyCubeGrid up;
        if (byTop.TryGetValue(g.EntityId, out r)) return r;
        g = parent.TryGetValue(g.EntityId, out up) ? up : null;
    }
    return null;
}

void Own<T>(Dictionary<long, List<T>> owned, T b, Dictionary<long, IMyMotorStator> byTop, Dictionary<long, IMyMotorStator> below) where T : IMyTerminalBlock
{
    var d = Under(b.CubeGrid, byTop);
    if (d == null) return;
    while (below[d.EntityId] != null && below[below[d.EntityId].EntityId] != null) d = below[d.EntityId];
    List<T> list;
    if (!owned.TryGetValue(d.EntityId, out list)) { list = new List<T>(); owned[d.EntityId] = list; }
    list.Add(b);
}

Axis NewAxis(IMyMotorStator r, Dictionary<long, List<IMySolarPanel>> owned, Dictionary<long, List<IMyOxygenFarm>> ownedFarms)
{
    var a = new Axis { Rotor = r, LastAngle = r.Angle };
    List<IMySolarPanel> list;
    if (owned.TryGetValue(r.EntityId, out list)) a.Panels.AddRange(list);
    List<IMyOxygenFarm> fl;
    if (ownedFarms.TryGetValue(r.EntityId, out fl)) a.Farms.AddRange(fl);
    r.TargetVelocityRPM = 0;
    // a free-turning helper (torque 0, see Free) that now has to drive gets its default torque
    // back, or the array would sit at "aligning" forever once the old driver is gone
    if (r.Torque <= 0) try { r.Torque = r.GetDefaultValue<float>("Torque"); } catch { }
    return a;
}

// a second rotor/hinge on a wing that's already driven: let it turn freely so the two don't fight
void Free(IMyMotorStator r)
{
    r.RotorLock = false;
    r.TargetVelocityRPM = 0;
    r.Torque = 0;
    r.BrakingTorque = 0;
    helpers++;
}

string CleanName(string n)
{
    int i = n.IndexOf(TAG, StringComparison.OrdinalIgnoreCase);
    if (i >= 0) n = n.Remove(i, TAG.Length);
    n = n.Trim();
    return n == "" ? "ARRAY" : n.ToUpper();
}

// tags work in any case: [SOLAR], [solar], [Solar]
bool Has(string name, string tag) { return name.IndexOf(tag, StringComparison.OrdinalIgnoreCase) >= 0; }

void CollectScreens()
{
    screens.Clear();
    string tag = TAG.Trim('[', ']').ToUpper();
    foreach (var b in tagged) AddTagged(b, tag, screens);
    var mine = Me.GetSurface(0);
    if (!screens.Contains(mine)) screens.Add(mine);
}

// adds the screen(s) a block's name asks for with [TAG] or [TAG:n]. Every [..] group in the
// name is checked: "[POWER ROOM] LCD [POWER]" used to stop at the first group and find nothing
void AddTagged(IMyTerminalBlock b, string tag, List<IMyTextSurface> list)
{
    string name = b.CustomName.ToUpper();
    for (int i = name.IndexOf('['); i >= 0; i = name.IndexOf('[', i + 1))
    {
        int end = name.IndexOf(']', i);
        if (end < 0) break;
        string inner = name.Substring(i + 1, end - i - 1);
        int idx = 0, colon = inner.IndexOf(':');
        if (colon >= 0) { int.TryParse(inner.Substring(colon + 1), out idx); inner = inner.Substring(0, colon); }
        if (inner.Trim() != tag) continue;
        var prov = b as IMyTextSurfaceProvider;
        IMyTextSurface sf = prov != null && idx >= 0 && idx < prov.SurfaceCount ? prov.GetSurface(idx) : b as IMyTextSurface;
        if (sf != null && !list.Contains(sf)) list.Add(sf);
    }
}

// ================= TRACKING =================

void Run(Tracker t)
{
    double cap, sun = Sun(Aim(t), out cap), eff = cap > 0 ? sun / cap : 0;
    switch (t.Phase)
    {
        case Phase.Idle:
            if (eff < DARK) StartScan(t);
            else if (now >= t.NextCheck || sun < t.Settled * (1 - RECHECK_DROP / 100)) Align(t);
            break;

        case Phase.Yaw:
            if (Step(t.Yaw))
            {
                foreach (var a in t.Arms) StartAxis(a);
                t.Phase = Phase.Pitch;
            }
            break;

        case Phase.Pitch:
            bool done = true;
            foreach (var a in t.Arms) if (!Step(a)) done = false;
            if (done)
            {
                t.Phase = Phase.Idle;
                t.Settled = Sun(Aim(t), out cap);
                t.NextCheck = now + RECHECK_SECONDS;
            }
            break;

        case Phase.Scan:
            if (eff >= LIGHT) { t.DarkWait = 0; Align(t); }
            else if (now - t.Since > SCAN_SECONDS)
            {
                Hold(t);
                t.DarkWait = t.DarkWait <= 0 ? DARK_WAIT_SECONDS : Math.Min(600, t.DarkWait * 2);
                t.Phase = Phase.Dark; t.Since = now;
            }
            else
            {
                if (t.Yaw != null) Sweep(t.Yaw, SCAN_RPM);
                foreach (var a in t.Arms) Sweep(a, t.Yaw != null ? SCAN_RPM * 0.4f : SCAN_RPM);
            }
            break;

        case Phase.Dark:
            if (eff >= LIGHT) { t.DarkWait = 0; Align(t); }
            else if (now - t.Since > t.DarkWait) Align(t);
            break;
    }
}

// start a full alignment: base rotor first, then every arm at once
void Align(Tracker t)
{
    Hold(t);
    double cap, sun = Sun(Aim(t), out cap);
    if (cap > 0 && sun / cap < DARK) { StartScan(t); return; }
    t.Since = now;
    if (t.Yaw != null) { StartAxis(t.Yaw); t.Phase = Phase.Yaw; }
    else { foreach (var a in t.Arms) StartAxis(a); t.Phase = Phase.Pitch; }
}

void StartScan(Tracker t)
{
    Hold(t);
    t.Phase = Phase.Scan; t.Since = now;
}

void Hold(Tracker t)
{
    if (t.Yaw != null) Stop(t.Yaw);
    foreach (var a in t.Arms) Stop(a);
}

void StartAxis(Axis a)
{
    if (!Usable(a.Rotor)) { a.Done = true; return; }
    a.Done = false; a.Improved = false; a.FreeFlip = false;
    a.Reversals = 0; a.Cooldown = 0; a.Stuck = 0; a.Scale = 1;
    double cap;
    a.Best = a.Last = Sun(a, out cap);
    a.Started = now; a.LastAngle = a.Rotor.Angle;
    a.Rotor.RotorLock = false;
    Drive(a);
}

void Stop(Axis a)
{
    a.Done = true;
    if (!Usable(a.Rotor)) return;
    a.Rotor.TargetVelocityRPM = 0;
    if (LOCK_WHEN_IDLE) a.Rotor.RotorLock = true;
}

// hill climb: keep turning while output rises; when it falls, reverse at half speed.
// returns true once this axis has settled on its best angle
bool Step(Axis a)
{
    if (a.Done) return true;
    if (!Usable(a.Rotor) || now - a.Started > SEARCH_SECONDS) { Stop(a); return true; }

    double cap, p = Sun(a, out cap);
    bool turn = Blocked(a);
    if (Math.Abs(p - a.Last) > EPS) // the game has refreshed the panel readings
    {
        if (p > a.Best + EPS) { a.Best = p; a.Improved = true; }
        if (a.Cooldown > 0) a.Cooldown--;
        else if (p < a.Last && p < a.Best * (1 - TOL)) turn = true;
        a.Last = p;
    }
    if (turn)
    {
        if (!a.Improved && !a.FreeFlip) a.FreeFlip = true; // started off the wrong way, no penalty
        else if (++a.Reversals >= MAX_REVERSALS) { Stop(a); return true; }
        else a.Scale *= 0.5;
        a.Dir = -a.Dir; a.Cooldown = 2; a.Stuck = 0;
    }
    Drive(a);
    return false;
}

// speed scales with how far off the panels are: fast when far, slow near the peak
void Drive(Axis a)
{
    double cap, sun = Sun(a, out cap);
    double eff = cap > 0 ? Math.Min(1, sun / cap) : 0;
    double errDeg = Math.Acos(eff) * 180 / Math.PI;
    double rpm = Math.Max(MIN_RPM, Math.Min(MAX_RPM, errDeg / 24 * a.Scale));
    a.Rotor.TargetVelocityRPM = (float)rpm * a.Dir;
}

void Sweep(Axis a, float rpm)
{
    if (!Usable(a.Rotor)) return;
    a.Rotor.RotorLock = false;
    if (Blocked(a)) a.Dir = -a.Dir;
    a.Rotor.TargetVelocityRPM = rpm * a.Dir;
}

// true at a rotor limit, or when the rotor hasn't moved for ~3s (jammed or out of torque)
bool Blocked(Axis a)
{
    float ang = a.Rotor.Angle;
    if (Math.Abs(ang - a.LastAngle) > 0.0005f) { a.LastAngle = ang; a.Stuck = 0; }
    else if (++a.Stuck > 18) { a.Stuck = 0; return true; }
    return AtLimit(a.Rotor, a.Dir);
}

bool AtLimit(IMyMotorStator r, int dir)
{
    float ang = r.Angle, lo = r.LowerLimitRad, hi = r.UpperLimitRad;
    bool hasLo = lo > -7f, hasHi = hi < 7f; // unlimited rotors report huge limits
    if (hasLo && lo < 0 && ang > Math.PI) ang -= MathHelper.TwoPi;
    return (dir > 0 && hasHi && ang >= hi - 0.003f) || (dir < 0 && hasLo && ang <= lo + 0.003f);
}

bool Usable(IMyMotorStator r)
{
    return r != null && !r.Closed && r.IsFunctional && r.Enabled && r.IsAttached;
}

// current sun-limited output of a set of panels, in MW
double Out(List<IMySolarPanel> list)
{
    double s = 0;
    foreach (var p in list)
    {
        if (p.Closed) continue;
        double mw = p.MaxOutput;
        if (p.CubeGrid.GridSizeEnum == MyCubeSize.Large) { if (mw > largeMax) largeMax = mw; }
        else if (mw > smallMax) smallMax = mw;
        s += mw;
    }
    return s;
}

// what an axis aims for, in MW: its working [SOLAR] oxygen farms if it has any, else its panels.
// Panels and farms both work from either face, so only a farm shaded on one side (say by the
// panels behind it) can tell the tracker which way round the array should face.
double Sun(Axis a, out double cap)
{
    double s = 0; cap = 0;
    foreach (var f in a.Farms)
    {
        if (f.Closed || !f.IsWorking) continue;
        double full = f.CubeGrid.GridSizeEnum == MyCubeSize.Large ? largeMax : smallMax;
        s += f.GetOutput() * full; cap += full; // GetOutput = sun on the farm, 0..1
    }
    if (cap > 0) return s;
    cap = Cap(a.Panels);
    return Out(a.Panels);
}

// the axis that sees every panel/farm of an array
Axis Aim(Tracker t) { return t.Yaw ?? t.Arms[0]; }

// what the same panels would make facing the sun head-on, in MW
double Cap(List<IMySolarPanel> list)
{
    double s = 0;
    foreach (var p in list)
        if (!p.Closed && p.IsFunctional) s += p.CubeGrid.GridSizeEnum == MyCubeSize.Large ? largeMax : smallMax;
    return s;
}

string StateText(Tracker t)
{
    if (t.Paused) return "STOPPED";
    switch (t.Phase)
    {
        case Phase.Idle: return "LOCKED - CHECK IN " + Math.Max(0, t.NextCheck - now).ToString("0") + "S";
        case Phase.Yaw: return "ALIGNING ROTATION";
        case Phase.Pitch: return t.Yaw != null ? "ALIGNING TILT" : "ALIGNING";
        case Phase.Scan: return "SEARCHING FOR THE SUN";
        default: return "DARK - RETRY IN " + Math.Max(0, t.DarkWait - (now - t.Since)).ToString("0") + "S";
    }
}

Color StateColor(Tracker t)
{
    if (t.Paused) return COL_BAD;
    switch (t.Phase)
    {
        case Phase.Idle: return COL_GOOD;
        case Phase.Yaw:
        case Phase.Pitch: return COL_BLUE;
        case Phase.Scan: return COL_WARN;
        default: return COL_DIM;
    }
}

Color EffColor(double eff)
{
    return eff >= 0.9 ? COL_GOOD : (eff >= 0.6 ? COL_WARN : (eff >= DARK ? COL_BAD : COL_DIM));
}

// ================= NIGHT LIGHTS =================

// the brightest panel decides: tracked panels see the sun until it really sets,
// and one panel in a shadow can't switch the lights on
void NightLights()
{
    double best = 0; sunSeen = false;
    foreach (var p in panels)
    {
        if (p.Closed || !p.IsFunctional || !p.Enabled) continue;
        double full = p.CubeGrid.GridSizeEnum == MyCubeSize.Large ? largeMax : smallMax;
        best = Math.Max(best, p.MaxOutput / full);
        sunSeen = true;
    }
    sunPct = best * 100;
    if (!sunSeen) { nightVote = -1; return; } // nothing to see the sun with: leave the lights alone

    // night below NIGHT_SUN, day again only above twice that, so dusk doesn't flicker
    int seen = (night == 1 ? sunPct <= NIGHT_SUN * 2 : sunPct < NIGHT_SUN) ? 1 : 0;
    if (seen == night) nightVote = -1;
    else
    {
        if (seen != nightVote) { nightVote = seen; nightVoteSince = now; }
        if (now - nightVoteSince >= NIGHT_DELAY) { night = seen; nightVote = -1; nightSet.Clear(); }
    }
    if (night < 0) return;
    foreach (var b in nightBlocks)
        if (!b.Closed && nightSet.Add(b.EntityId)) b.Enabled = night == 1;
}

// ================= POWER DECK LINK =================

// one line per array for a Dutc Power Deck on this ship/station, about once a second:
// name, actual output, sun-limited output, full-sun output (kW), state, panel count
void SendStatus()
{
    link.Clear();
    foreach (var t in trackers)
    {
        double cur = 0;
        foreach (var p in t.Panels) if (!p.Closed) cur += p.CurrentOutput;
        if (link.Length > 0) link.Append('\n');
        link.Append(t.Name.Replace('\t', ' ')).Append('\t')
            .Append((int)Math.Round(cur * 1000)).Append('\t')
            .Append((int)Math.Round(t.Output * 1000)).Append('\t')
            .Append((int)Math.Round(t.Max * 1000)).Append('\t')
            .Append(StateCode(t)).Append('\t')
            .Append(t.Panels.Count);
    }
    IGC.SendBroadcastMessage(SOLAR_LINK, link.ToString(), TransmissionDistance.CurrentConstruct);
}

// 0 locked, 1 aligning, 2 searching, 3 dark, 4 stopped
int StateCode(Tracker t)
{
    if (t.Paused) return 4;
    switch (t.Phase)
    {
        case Phase.Idle: return 0;
        case Phase.Yaw:
        case Phase.Pitch: return 1;
        case Phase.Scan: return 2;
        default: return 3;
    }
}

void ReadPower()
{
    while (powerLink.HasPendingMessage)
    {
        var data = powerLink.AcceptMessage().Data as string;
        if (data == null) continue;
        var f = data.Split('\t');
        int pct10, count; long netKw;
        if (f.Length < 4 || !int.TryParse(f[0], out pct10) || !long.TryParse(f[1], out netKw) || !int.TryParse(f[3], out count)) continue;
        battPct = pct10 / 10.0; battNet = netKw / 1000.0; battCount = count; battSeen = now;
    }
}

bool BattLinked() { return battCount > 0 && now - battSeen < 5; }

// current page for a list: cycles automatically every PAGE_SECONDS
int Page(int pageCount)
{
    if (pageCount <= 1) return 0;
    int hold = Math.Max(1, (int)(PAGE_SECONDS * 6)); // Update10 = 6 runs/second
    return (tick / hold) % pageCount;
}

// ================= DISPLAY =================

void Draw(IMyTextSurface s)
{
    var frame = Frame(s);
    Vector2 size = s.SurfaceSize, off = (s.TextureSize - size) * 0.5f;
    float W = size.X, H = size.Y, sc = Math.Min(W, H) / 512f;

    double eff = totalMax > 0 ? totalOut / totalMax : 0;
    Color col = EffColor(eff);
    Head(frame, off, W, sc, "SOLAR TRACKER", nightBlocks.Count > 0 && night >= 0 ? (night == 1 ? "LIGHTS ON" : "LIGHTS OFF") : "DUTC");
    frame.Add(Txt((eff * 100).ToString("0") + "%", off + new Vector2(W * 0.5f, H * 0.125f), 2.2f * sc, col));

    float gw = W * 0.86f, gh = H * 0.05f, t = 4f * sc;
    Vector2 gc = off + new Vector2(W * 0.5f, H * 0.29f);
    frame.Add(Box(gc, new Vector2(gw + t * 2, gh + t * 2), COL_FRAME));
    frame.Add(Box(gc, new Vector2(gw, gh), COL_BG));
    float fw = (float)(gw * Clamp01(eff));
    if (fw > 1) frame.Add(Box(gc + new Vector2(-gw * 0.5f + fw * 0.5f, 0), new Vector2(fw, gh), col));

    frame.Add(Txt("OUTPUT  " + FmtPower(totalOut) + "  /  " + FmtPower(totalMax),
        off + new Vector2(W * 0.5f, H * 0.33f), 0.85f * sc, COL_TEXT));
    bool stopped = AllPaused();
    string sub = stopped ? "STOPPED - RUN 'on' TO RESUME"
        : trackers.Count + (trackers.Count == 1 ? " ARRAY   " : " ARRAYS   ") + panelCount + " PANELS";
    if (stopped || !BattLinked())
        frame.Add(Txt(sub, off + new Vector2(W * 0.5f, H * 0.39f), 0.7f * sc, stopped ? COL_BAD : COL_DIM));
    else
    {
        // battery from a linked Power Deck: green charging, amber draining
        Color battCol = battNet > 0.001 ? COL_GOOD : (battNet < -0.001 ? COL_WARN : COL_DIM);
        frame.Add(Txt(sub, off + new Vector2(W * 0.06f, H * 0.39f), 0.7f * sc, COL_DIM, TextAlignment.LEFT));
        frame.Add(Txt("BATTERY " + battPct.ToString("0") + "%", off + new Vector2(W * 0.94f, H * 0.39f), 0.7f * sc, battCol, TextAlignment.RIGHT));
    }
    frame.Add(Box(off + new Vector2(W * 0.5f, H * 0.455f), new Vector2(W * 0.94f, 2f * sc), COL_FRAME));

    int total = trackers.Count;
    if (total == 0)
    {
        frame.Add(Txt("NO SOLAR ARRAYS FOUND", off + new Vector2(W * 0.5f, H * 0.55f), 0.9f * sc, COL_DIM));
        frame.Add(Txt("PUT " + TAG + " IN YOUR TRACKER", off + new Vector2(W * 0.5f, H * 0.64f), 0.7f * sc, COL_DIM));
        frame.Add(Txt("ROTOR AND HINGE NAMES", off + new Vector2(W * 0.5f, H * 0.70f), 0.7f * sc, COL_DIM));
        frame.Dispose(); return;
    }

    float y = 0.48f, step = 0.1f;
    int maxRows = Math.Max(1, (int)((0.93f - y) / step));
    int pageCount = (total + maxRows - 1) / maxRows;
    int page = Page(pageCount);
    int start = page * maxRows;
    int maxChars = (int)(W * 0.48f / (12f * sc));

    for (int i = start; i < total && i < start + maxRows; i++)
    {
        var tr = trackers[i];
        double te = tr.Max > 0 ? tr.Output / tr.Max : 0;
        Color ec = EffColor(te);
        float ry = H * (y + (i - start) * step);
        Vector2 rowPos = off + new Vector2(0, ry);
        Stripe(frame, off, W, ry + H * 0.038f, H * step * 0.92f, i - start);
        frame.Add(Box(rowPos + new Vector2(W * 0.06f, H * 0.022f), new Vector2(9f * sc, 9f * sc), StateColor(tr)));
        frame.Add(Txt(Trunc(tr.Num + "  " + tr.Name, maxChars), rowPos + new Vector2(W * 0.10f, 0), 0.68f * sc, COL_TEXT, TextAlignment.LEFT));
        frame.Add(Txt(StateText(tr), rowPos + new Vector2(W * 0.10f, H * 0.045f), 0.5f * sc, COL_DIM, TextAlignment.LEFT));
        float bw = W * 0.20f, bh = 12f * sc;
        Vector2 bc = rowPos + new Vector2(W * 0.71f, H * 0.022f);
        frame.Add(Box(bc, new Vector2(bw + 4f * sc, bh + 4f * sc), COL_FRAME));
        frame.Add(Box(bc, new Vector2(bw, bh), COL_BG));
        float tfw = (float)(bw * Clamp01(te));
        if (tfw > 1) frame.Add(Box(bc + new Vector2(-bw * 0.5f + tfw * 0.5f, 0), new Vector2(tfw, bh), ec));
        frame.Add(Txt((te * 100).ToString("0") + "%", rowPos + new Vector2(W * 0.93f, 0), 0.68f * sc, ec, TextAlignment.RIGHT));
    }
    Footer(frame, off, W, H, sc, y, step * maxRows, page, pageCount, total);
    frame.Dispose();
}

// ================= DUTC SCREEN KIT =================
// Same look in every DUTC script: header band with hazard stripes and title,
// accent rule, striped list rows and a page scrollbar. Only COL_BRAND differs.

void Head(MySpriteDrawFrame f, Vector2 off, float W, float sc, string title, string right = "DUTC")
{
    f.Add(Box(off + new Vector2(W * 0.5f, 26f * sc), new Vector2(W, 52f * sc), COL_PANEL));
    f.Add(Box(off + new Vector2(W * 0.5f, 53.5f * sc), new Vector2(W, 3f * sc), COL_BRAND));
    for (int i = 0; i < 4; i++)
        f.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", off + new Vector2((24f + i * 11f) * sc, 26f * sc),
            new Vector2(5f * sc, 22f * sc), COL_BRAND, null, TextAlignment.CENTER, 0.5f));
    f.Add(Txt(title, off + new Vector2(76f * sc, 12f * sc), 0.95f * sc, COL_TEXT, TextAlignment.LEFT));
    f.Add(new MySprite(SpriteType.TEXT, right, off + new Vector2(W - 16f * sc, 17f * sc), null, COL_DIM, "Monospace", TextAlignment.RIGHT, 0.6f * sc));
}

void Stripe(MySpriteDrawFrame f, Vector2 off, float W, float y, float h, int row)
{
    if (row % 2 == 0) f.Add(Box(off + new Vector2(W * 0.5f, y), new Vector2(W * 0.94f, h), COL_PANEL));
}

// page counter + scrollbar for a paged list starting at yTop (fractions of H)
void Footer(MySpriteDrawFrame f, Vector2 off, float W, float H, float sc, float yTop, float listH, int page, int pages, int total)
{
    if (pages <= 1) return;
    float x = W - 7f * sc, top = H * yTop, h = H * listH;
    f.Add(Box(off + new Vector2(x, top + h * 0.5f), new Vector2(4f * sc, h), COL_PANEL));
    f.Add(Box(off + new Vector2(x, top + h * (page + 0.5f) / pages), new Vector2(4f * sc, h / pages), COL_BRAND));
    f.Add(Txt("PAGE " + (page + 1) + "/" + pages + "   (" + total + " TOTAL)", off + new Vector2(W * 0.5f, H * 0.955f), 0.6f * sc, COL_DIM));
}

// ================= HELPERS =================

MySpriteDrawFrame Frame(IMyTextSurface s)
{
    s.ContentType = ContentType.SCRIPT;
    s.Script = "";
    var frame = s.DrawFrame();
    frame.Add(Box((s.TextureSize - s.SurfaceSize) * 0.5f + s.SurfaceSize * 0.5f, s.SurfaceSize, COL_BG));
    return frame;
}

MySprite Box(Vector2 pos, Vector2 size, Color c)
{
    return new MySprite() { Type = SpriteType.TEXTURE, Data = "SquareSimple",
        Position = pos, Size = size, Color = c, Alignment = TextAlignment.CENTER };
}

MySprite Txt(string text, Vector2 pos, float scale, Color c, TextAlignment al = TextAlignment.CENTER)
{
    return new MySprite() { Type = SpriteType.TEXT, Data = text, Position = pos,
        RotationOrScale = scale, Color = c, Alignment = al, FontId = "White" };
}

double Clamp01(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
string Pct(double a, double b) { return b > 0 ? (a / b * 100).ToString("0") : "0"; }
string Trunc(string t, int max) { return max > 2 && t.Length > max ? t.Substring(0, max - 2) + ".." : t; }

string FmtPower(double mw)
{
    if (Math.Abs(mw) >= 1) return mw.ToString("0.00") + " MW";
    return (mw * 1000).ToString("0") + " kW";
}
