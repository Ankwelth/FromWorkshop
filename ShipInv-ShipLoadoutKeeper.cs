// ShipInv 1.0.4 — ship inventory loadout. Put it on the SHIP's Programmable Block (one per ship).
// When a ship connector locks to another grid (your base), ShipInv tops the ship up to the targets
// in this PB's Custom Data, pulling from that grid's cargo containers, and sends anything ABOVE a
// target back to them. Items you don't list are left alone (unloadOther=true sends them back too).
// Ammo goes straight into this ship's turrets, fixed guns and launchers; the rest goes to cargo
// (ammoInCargo). Uranium and everything else stay in cargo; reactors and assemblers pull from cargo.
// Args: sync (or run) = sync now | status = recount and redraw | reset = reload Custom Data + rescan
// Custom Data: a commented template is written on first run. Missing setting keys are added back;
//   missing example lines (extra ingots, components, torpedoes) are appended as comments. Your values and lines are never changed.
//   LCDs auto-fit FontSize to the panel width (0.5-1.5, fontSize=0) and scroll the item
//   list when it is taller than the panel. Header lines stay pinned. scrollSeconds (2)
//   is the step. An LCD may set fontSize or color in its own Custom Data to override.
//   color=status|cyan|green|amber|orange|violet|purple|blue|none. Default status matches
//   the BaseOS status LCD: black background, white headers, green ok, red low/bad, amber
//   warn. Named colors accent header text only and do not tint status colors or the background.
//   Targets: Type/SubtypeId=amount, e.g. Ingot/Iron=5000
// produceAmmo=true queues missing ammo on a ship assembler for ships without ShipOS. If ShipOS runs
//   on this ship, ShipOS does ammo production and ShipInv never queues anything.
// Only this ship (IsSameConstructAs) and the grid the connector is locked to are used. Other ships
//   docked to the same base are ignored. Blocks named with ignoreTag are skipped on both sides.

const string Ver = "ShipInv 1.0.4";
string ConName = "", BaseTag = "", LcdTag = "[ShipInv]", IgnoreTag = "[NoInv]";
bool AutoSync = true, AmmoInCargo = true, UnloadOther = false, ProduceAmmo = false, PbScreen = true;
double Interval = 10, ScrollSec = 2;
float LcdFont; // 0 = auto-fit to surface width
string ColorName = "status";
const StringComparison OI = StringComparison.OrdinalIgnoreCase;

public class Tgt {
  public string Type, Sub, Bp = "", Key;
  public double Target, Ceil = -1, Cur, All, Base, Queued;
  public bool Ammo, Frac = true, Tried, Ok;
  public float Vol;
  public MyItemType T;
  public MyDefinitionId Id;
}

List<Tgt> _t = new List<Tgt>();
HashSet<string> _tk = new HashSet<string>();
List<IMyTerminalBlock> _blk = new List<IMyTerminalBlock>();
List<IMyShipConnector> _con = new List<IMyShipConnector>();
List<IMyInventory> _cargo = new List<IMyInventory>(), _guns = new List<IMyInventory>(), _base = new List<IMyInventory>(), _ship = new List<IMyInventory>();
List<IMyAssembler> _asm = new List<IMyAssembler>();
List<IMyTextSurface> _lcd = new List<IMyTextSurface>();
List<MyProductionItem> _q = new List<MyProductionItem>();
List<MyInventoryItem> _items = new List<MyInventoryItem>();
Dictionary<string, double> _os = new Dictionary<string, double>();
IMyShipConnector _dock;
long _dockId;
bool _shipOS, _rescan = true;
int _phase, _idx, _cIdx, _moves, _lastMoves = -1;
double _clock, _next, _scanT = -99, _syncT = -1, _cntT = -99;
string _cd = null, _warn = "", _cfgWarn = "", _prod = "off", _drawn = "", _msg = "";
List<string> _head = new List<string>(), _body = new List<string>(), _page = new List<string>();
HashSet<string> _clash = new HashSet<string>();
Dictionary<long, LcdView> _view = new Dictionary<long, LcdView>();
StringBuilder _ms = new StringBuilder();

class LcdView { public int Scroll, Hold = 2; public double Next; }

public Program() {
  Runtime.UpdateFrequency = UpdateFrequency.Update100;
  LoadCd();
}

public void Main(string argument, UpdateType src) {
  _clock += Runtime.TimeSinceLastRun.TotalSeconds;
  var a = (argument ?? "").Trim().ToLower();
  if (a.Length > 0) {
    if (a == "sync" || a == "run") { _rescan = true; _next = 0; _phase = 0; _msg = "sync requested"; }
    else if (a == "status") { _rescan = true; _cntT = -99; _msg = "status refreshed"; }
    else if (a == "reset") { _cd = null; _rescan = true; _phase = 0; _next = 0; foreach (var t in _t) t.Tried = false; _msg = "reset: Custom Data reloaded, blocks rescanned"; }
    else _msg = "unknown arg '" + a + "' (sync|status|reset)";
  }
  if (Me.CustomData != _cd) LoadCd();
  if (_rescan || _clock - _scanT > 30) { Scan(); if (_phase > 0 && _phase < 5) { _phase = 1; _cIdx = 0; } else if (_phase == 5) _cIdx = 0; }
  var d = Docked();
  long id = d == null ? 0 : d.OtherConnector.EntityId;
  if (id != _dockId) { _dockId = id; _dock = d; Scan(); _phase = 0; _cntT = -99; _next = 0; _msg = id != 0 ? "locked to " + d.OtherConnector.CubeGrid.CustomName : "undocked"; }
  // phases: 0 idle, 1 count, 2 move, 3 unload unlisted, 4 recount + produce, 5 idle recount + produce
  if (_phase == 0) {
    if (_dock != null && (AutoSync || _next == 0) && _clock >= _next && _t.Count + (UnloadOther ? 1 : 0) > 0) { _phase = 1; _moves = 0; _cIdx = 0; }
    else if (_clock - _cntT >= Interval) { _phase = 5; _cIdx = 0; }
  }
  if (_phase == 1) { if (CountStep()) { _phase = 2; _idx = 0; } }
  else if (_phase == 2) {
    do { if (_idx < _t.Count) Sync(_t[_idx]); _idx++; } while (_idx < _t.Count && !Busy());
    if (_idx >= _t.Count) { _phase = UnloadOther ? 3 : 4; _cIdx = 0; }
  } else if (_phase == 3) { Unload(); _phase = 4; }
  else if (_phase == 4 || _phase == 5) {
    if (CountStep()) {
      _cntT = _clock; Produce();
      if (_phase == 4) { _lastMoves = _moves; _syncT = _clock; _next = _clock + Interval; }
      _phase = 0;
    }
  }
  Draw();
}

bool Busy() { return Runtime.CurrentInstructionCount > Runtime.MaxInstructionCount * 0.4; }

IMyShipConnector Docked() {
  foreach (var c in _con) {
    if (c.Closed || c.Status != MyShipConnectorStatus.Connected || c.OtherConnector == null) continue;
    if (ConName.Length > 0 && c.CustomName.IndexOf(ConName, OI) < 0) continue;
    return c;
  }
  return null;
}

bool Skip(IMyTerminalBlock b) { return IgnoreTag.Length > 0 && b.CustomName.IndexOf(IgnoreTag, OI) >= 0; }

void Scan() {
  _rescan = false; _scanT = _clock; _warn = "";
  _con.Clear(); _cargo.Clear(); _guns.Clear(); _base.Clear(); _ship.Clear(); _asm.Clear(); _lcd.Clear(); _os.Clear(); _shipOS = false;
  _blk.Clear();
  GridTerminalSystem.GetBlocksOfType(_blk);
  foreach (var b in _blk) { var c = b as IMyShipConnector; if (c != null && b.IsSameConstructAs(Me)) _con.Add(c); }
  var d = Docked();
  IMyTerminalBlock other = d == null ? null : d.OtherConnector;
  foreach (var b in _blk) {
    if (b.IsSameConstructAs(Me)) {
      var p = b as IMyProgrammableBlock;
      if (p != null && p != Me && p.Enabled && p.IsFunctional) {
        var sp = b as IMyTextSurfaceProvider;
        string scr = sp != null && sp.SurfaceCount > 0 ? sp.GetSurface(0).GetText() : "";
        if (IsShipOS(b.CustomName, b.CustomData, b.DetailedInfo, scr)) { _shipOS = true; ShipOSAmmo(b.CustomData, _os); }
      }
      if (LcdTag.Length > 0 && b is IMyTextPanel && b.CustomName.IndexOf(LcdTag, OI) >= 0) _lcd.Add((IMyTextSurface)b);
      if (!b.HasInventory || Skip(b)) continue;
      for (int i = 0; i < b.InventoryCount; i++) _ship.Add(b.GetInventory(i));
      if (b is IMyCargoContainer) _cargo.Add(b.GetInventory(0));
      else if (b is IMyUserControllableGun) _guns.Add(b.GetInventory(0));
      var asm = b as IMyAssembler; if (asm != null) _asm.Add(asm);
    } else if (other != null && b is IMyCargoContainer && b.IsSameConstructAs(other) && !Skip(b) && (BaseTag.Length == 0 || b.CustomName.IndexOf(BaseTag, OI) >= 0))
      _base.Add(b.GetInventory(0));
  }
  if (_con.Count == 0) _warn += "! no connector on this ship\n";
  if (_cargo.Count == 0) _warn += "! no cargo containers on this ship\n";
  if (other != null && _base.Count == 0) _warn += "! no cargo on the docked grid" + (BaseTag.Length > 0 ? " named " + BaseTag : "") + "\n";
}

double Amt(List<IMyInventory> l, MyItemType t) { double n = 0; foreach (var i in l) n += (double)i.GetItemAmount(t); return n; }
double Have(Tgt t) { return Amt(_cargo, t.T) + (t.Ammo ? Amt(_guns, t.T) : 0); }

// Counts a few targets per run (big bases have many containers). True when all are counted.
bool CountStep() {
  do {
    if (_cIdx >= _t.Count) return true;
    var t = _t[_cIdx++];
    t.Cur = Have(t); t.All = Amt(_ship, t.T); t.Base = _dock != null ? Amt(_base, t.T) : 0;
    double c; t.Ceil = _shipOS && t.Ammo && _os.TryGetValue(t.Sub.ToLower(), out c) ? c : -1;
  } while (!Busy());
  return _cIdx >= _t.Count;
}

void Sync(Tgt t) {
  if (t.Ammo && _guns.Count > 0) { double c = Amt(_cargo, t.T); if (c > 0) Fill(_cargo, _guns, t, c, true); }
  double need = t.Target - Have(t);
  if (need > 0 && _base.Count > 0) {
    if (t.Ammo) { need -= Fill(_base, _guns, t, need, true); if (AmmoInCargo && need > 0) Fill(_base, _cargo, t, need, false); }
    else Fill(_base, _cargo, t, need, false);
  }
  if (t.Ammo && !AmmoInCargo) { double c = Amt(_cargo, t.T); if (c > 0) Fill(_cargo, _base, t, c, false); }
  double over = Have(t) - Math.Max(t.Target, t.Ceil);
  if (over > 0) { over -= Fill(_cargo, _base, t, over, false); if (t.Ammo && over > 0) Fill(_guns, _base, t, over, false); }
}

void Unload() {
  foreach (var inv in _cargo) {
    _items.Clear(); inv.GetItems(_items);
    foreach (var it in _items) {
      var k = Key(it.Type.TypeId, it.Type.SubtypeId);
      if (_tk.Contains(k) || (_shipOS && it.Type.TypeId.EndsWith("AmmoMagazine") && _os.ContainsKey(it.Type.SubtypeId.ToLower()))) continue;
      var tmp = new Tgt { T = it.Type, Type = it.Type.TypeId.Replace("MyObjectBuilder_", "") };
      Info(tmp);
      var one = new List<IMyInventory> { inv };
      Fill(one, _base, tmp, (double)it.Amount, false);
    }
    if (Busy()) break;
  }
}

// Move up to amt of t from src inventories into dst inventories. even=true spreads it over dst (guns).
double Fill(List<IMyInventory> src, List<IMyInventory> dst, Tgt t, double amt, bool even) {
  if (amt <= 0 || src.Count == 0 || dst.Count == 0) return 0;
  var fits = new double[dst.Count];
  for (int i = 0; i < dst.Count; i++) fits[i] = src.Contains(dst[i]) ? 0 : Fits(dst[i], t);
  var share = even ? Shares(amt, fits, t.Frac) : Greedy(amt, fits, t.Frac);
  double moved = 0;
  for (int i = 0; i < dst.Count; i++) {
    double want = share[i];
    foreach (var s in src) { if (want <= 0) break; if (s == dst[i]) continue; double m = Move(s, dst[i], t, want); want -= m; moved += m; }
  }
  return moved;
}

double Fits(IMyInventory d, Tgt t) {
  if (!d.CanItemsBeAdded((MyFixedPoint)(t.Frac ? 0.01 : 1), t.T)) return 0;
  double free = (double)(d.MaxVolume - d.CurrentVolume);
  if (t.Vol <= 0) return 1e9;
  double n = free / t.Vol;
  return t.Frac ? n : Math.Floor(n + 1e-6);
}

double Move(IMyInventory s, IMyInventory d, Tgt t, double amt) {
  double moved = 0;
  for (int k = 0; k < 4 && amt > 0; k++) {
    if (!t.Frac) amt = Math.Floor(amt + 1e-6);
    if (amt <= 0) break;
    var it = s.FindItem(t.T);
    if (!it.HasValue) break;
    if (k == 0 && !s.CanTransferItemTo(d, t.T)) break;
    double a = Math.Min(amt, (double)it.Value.Amount), before = (double)d.GetItemAmount(t.T);
    s.TransferItemTo(d, it.Value, (MyFixedPoint)a);
    double m = (double)d.GetItemAmount(t.T) - before;
    if (m <= 0) break;
    moved += m; amt -= m; _moves++;
  }
  return moved;
}

IMyAssembler AmmoAsm() { foreach (var a in _asm) if (a.IsFunctional && a.Enabled && a.Mode == MyAssemblerMode.Assembly) return a; return null; }

void Produce() {
  bool any = false; foreach (var t in _t) if (t.Ammo) any = true;
  if (!ProduceAmmo || !any) { _prod = "off"; return; }
  if (_shipOS) { _prod = "deferred, ShipOS runs it"; return; }
  var a = AmmoAsm();
  if (a == null) { _prod = _asm.Count == 0 ? "no ship assembler" : "assembler off/busy"; return; }
  _prod = "on (" + a.CustomName + ")";
  _q.Clear(); foreach (var x in _asm) x.GetQueue(_q);
  foreach (var t in _t) {
    if (!t.Ammo) continue;
    if (!t.Tried) Resolve(a, t);
    if (!t.Ok) continue;
    double q = 0; foreach (var it in _q) if (it.BlueprintId == t.Id) q += (double)it.Amount;
    t.Queued = q;
    int n = QueueNeed(t.Target, t.All, q, _dock != null ? t.Base : 0);
    if (n > 0 && a.CanUseBlueprint(t.Id)) { a.AddQueueItem(t.Id, (MyFixedPoint)n); t.Queued += n; }
  }
}

bool TryBp(IMyAssembler a, string sub, Tgt t) {
  MyDefinitionId id;
  if (!MyDefinitionId.TryParse("MyObjectBuilder_BlueprintDefinition/" + sub, out id) || !a.CanUseBlueprint(id)) return false;
  t.Id = id; t.Bp = sub; t.Ok = true; return true;
}

// Same blueprint lookup as ShipOS: given name, Name, NameMagazine, then PositionNNNN_ prefixes.
void Resolve(IMyAssembler a, Tgt t) {
  t.Tried = true; t.Ok = false; var x = t.Sub;
  if (t.Bp.Length > 0 && TryBp(a, t.Bp, t)) return;
  if (TryBp(a, x, t) || TryBp(a, x + "Magazine", t)) return;
  for (int p = 10; p <= 300; p += 10) { var pre = "Position" + p.ToString("0000") + "_"; if (TryBp(a, pre + x, t) || TryBp(a, pre + x + "Magazine", t)) return; }
}

void Info(Tgt t) {
  try { var i = t.T.GetItemInfo(); t.Vol = i.Volume; t.Frac = i.UsesFractions; } catch (Exception) { t.Vol = 0; t.Frac = t.Type == "Ore" || t.Type == "Ingot"; }
}

void LoadCd() {
  var cd = Me.CustomData ?? "";
  var e = EnsureCd(cd);
  if (e != cd) Me.CustomData = e;
  _cd = Me.CustomData;
  var old = new Dictionary<string, Tgt>(); foreach (var t in _t) old[t.Key] = t;
  _t.Clear(); _tk.Clear(); _cfgWarn = "";
  foreach (var raw in _cd.Replace("\r", "").Split('\n')) {
    var l = raw.Trim(); if (l.Length == 0 || l[0] == '#') continue;
    int h = l.IndexOf(" #"); if (h > 0) l = l.Substring(0, h).Trim();
    int eq = l.IndexOf('='); if (eq < 1) { _cfgWarn += "! bad line: " + l + "\n"; continue; }
    var k = l.Substring(0, eq).Trim(); var v = l.Substring(eq + 1).Trim();
    if (k.IndexOf('/') >= 0) {
      string ty, sub, bp; double n;
      if (!ParseTarget(k, v, out ty, out sub, out n, out bp)) { _cfgWarn += "! bad target: " + l + "\n"; continue; }
      var key = Key(ty, sub);
      if (_tk.Contains(key)) { _cfgWarn += "! duplicate: " + k + "\n"; continue; }
      Tgt t; if (!old.TryGetValue(key, out t) || t.Bp != bp) t = new Tgt();
      t.Type = ty; t.Sub = sub; t.Target = n; t.Bp = bp; t.Key = key; t.Ammo = ty == "AmmoMagazine";
      t.T = new MyItemType("MyObjectBuilder_" + ty, sub); Info(t);
      _t.Add(t); _tk.Add(key); continue;
    }
    bool bv = v.ToLower() == "true" || v == "1" || v.ToLower() == "on" || v.ToLower() == "yes"; double dv;
    switch (k.ToLower()) {
      case "connector": ConName = v; break;
      case "basetag": BaseTag = v; break;
      case "lcdtag": LcdTag = v; break;
      case "ignoretag": IgnoreTag = v; break;
      case "autosync": AutoSync = bv; break;
      case "ammoincargo": AmmoInCargo = bv; break;
      case "unloadother": UnloadOther = bv; break;
      case "produceammo": ProduceAmmo = bv; break;
      case "pbscreen": PbScreen = bv; break;
      case "interval": if (double.TryParse(v, out dv) && dv >= 2) Interval = dv; else _cfgWarn += "! interval must be >= 2\n"; break;
      case "scrollseconds": if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dv) && dv >= 0.5) ScrollSec = dv; else _cfgWarn += "! scrollSeconds must be >= 0.5\n"; break;
      case "fontsize": float fv; if (float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out fv) && !float.IsNaN(fv) && !float.IsInfinity(fv) && fv >= 0) LcdFont = fv; else _cfgWarn += "! fontSize must be >= 0\n"; break;
      case "color": ColorName = v; break;
      default: _cfgWarn += "! unknown key: " + k + "\n"; break;
    }
  }
  _rescan = true; _cntT = -99;
}

// --- LOGIC BEGIN ---  (pure helpers; no game API, unit-tested)
static readonly string[] SetKeys = { "connector", "baseTag", "autoSync", "interval", "ammoInCargo", "unloadOther", "produceAmmo", "lcdTag", "ignoreTag", "pbScreen", "scrollSeconds", "fontSize", "color" };
static readonly string[] SetVals = { "", "", "true", "10", "true", "false", "false", "[ShipInv]", "[NoInv]", "true", "2", "0", "status" };
const string Tpl =
"# ShipInv 1.0.4 settings: key=value, lines starting with # are comments.\n" +
"# connector: part of the ship connector name to watch (blank = any locked connector)\n" +
"# baseTag: only use docked-grid cargo whose name contains this (blank = all its cargo)\n" +
"# autoSync: keep syncing every interval seconds while locked (false = once per lock + sync arg)\n" +
"# ammoInCargo: ammo the guns can't hold goes to cargo (false = guns only, rest goes back)\n" +
"# unloadOther: send items NOT listed below back to the base\n" +
"# produceAmmo: queue missing ammo on a ship assembler (never while ShipOS runs on this ship)\n" +
"# lcdTag: LCDs on this ship with this in the name show status. ignoreTag: blocks to skip\n" +
"# LCDs auto-fit the font to the panel width (fontSize 0 = auto) and scroll the item list (scrollSeconds).\n" +
"# An LCD can set fontSize or color in its own Custom Data to override the PB.\n" +
"# color=status|cyan|green|amber|orange|violet|purple|blue|none. Default status matches the BaseOS status LCD.\n" +
"# Black background, white headers, green ok, red low/bad, amber warn. Named colors accent header text only\n" +
"# and do not tint status colors or the background. none leaves the LCD colors alone.\n" +
"connector=\nbaseTag=\nautoSync=true\ninterval=10\nammoInCargo=true\nunloadOther=false\nproduceAmmo=false\nlcdTag=[ShipInv]\nignoreTag=[NoInv]\npbScreen=true\nscrollSeconds=2\nfontSize=0\ncolor=status\n" +
"#\n# Targets: Type/SubtypeId=amount. Remove the # in front of a line to use it.\n" +
"# The ship is topped up to the amount and anything above it goes back. 0 = always unload.\n" +
"# Types: Ore Ingot Component Ammo Tool ConsumableItem OxygenContainerObject GasContainerObject\n" +
"# Ammo amounts are totals (guns + cargo). Optional blueprint: Ammo/Name=400:BlueprintSubtype\n" +
"#Ingot/Iron=5000\n#Ingot/Nickel=1000\n#Ingot/Silicon=500\n#Ingot/Cobalt=300\n#Ingot/Silver=100\n#Ingot/Gold=50\n#Ingot/Magnesium=50\n#Ingot/Platinum=20\n#Ingot/Uranium=50\n" +
"#Component/SteelPlate=300\n#Component/InteriorPlate=100\n#Component/Construction=150\n#Component/MetalGrid=40\n#Component/Motor=40\n#Component/Computer=40\n#Component/Display=20\n#Component/BulletproofGlass=40\n#Component/PowerCell=20\n#Component/Thrust=20\n#Component/Reactor=10\n#Component/Medical=5\n#Component/Detector=5\n#Component/RadioCommunication=5\n#Component/SolarCell=20\n#Component/Superconductor=10\n#Component/GravityGenerator=5\n#Component/Explosives=10\n" +
"#Ammo/NATO_25x184mm=400\n#Ammo/Missile200mm=40\n#Ammo/AutocannonClip=60\n#Ammo/MediumCalibreAmmo=50\n#Ammo/LargeCalibreAmmo=20\n#Ammo/SmallRailgunAmmo=20\n#Ammo/LargeRailgunAmmo=10\n#Ammo/Torpedo_Heavy=10\n#Ammo/Torpedo_Piercing=10\n#Ammo/Torpedo_Seeking=2\n" +
"#Ore/Stone=0\n";

static readonly string[] HintItems = { "Ingot/Cobalt=300", "Ingot/Silver=100", "Ingot/Gold=50", "Ingot/Magnesium=50", "Ingot/Platinum=20", "Component/MetalGrid=40", "Component/Display=20", "Component/BulletproofGlass=40", "Component/PowerCell=20", "Component/Thrust=20", "Component/Reactor=10", "Component/Medical=5", "Component/Detector=5", "Component/RadioCommunication=5", "Component/SolarCell=20", "Component/Superconductor=10", "Component/GravityGenerator=5", "Component/Explosives=10" };
static readonly string[] HintAmmo = { "Ammo/Torpedo_Heavy=10", "Ammo/Torpedo_Piercing=10", "Ammo/Torpedo_Seeking=2" };

static string ItemKey(string k) {
  int eq = k.IndexOf('='); if (eq > 0) k = k.Substring(0, eq);
  var p = k.Split('/');
  if (p.Length != 2) return (k ?? "").Trim().ToLower();
  var ty = NormType(p[0].Trim());
  return ((ty ?? p[0].Trim()).ToLower()) + "/" + p[1].Trim().ToLower();
}

static string MigrateAutoCyan(string cd) {
  if (string.IsNullOrEmpty(cd)) return cd;
  var parts = cd.Replace("\r", "").Split('\n');
  bool changed = false;
  for (int i = 0; i < parts.Length; i++) {
    var line = parts[i];
    var l = line.Trim();
    if (l.Length == 0 || l[0] == '#' || (l[0] == '[' && l[l.Length - 1] == ']')) continue;
    int cmt = l.IndexOf(" #");
    var body = cmt > 0 ? l.Substring(0, cmt).Trim() : l;
    int eq = body.IndexOf('=');
    if (eq < 1) continue;
    if (!string.Equals(body.Substring(0, eq).Trim(), "color", StringComparison.OrdinalIgnoreCase)) continue;
    if (!string.Equals(body.Substring(eq + 1).Trim(), "cyan", StringComparison.OrdinalIgnoreCase)) continue;
    int eqRaw = line.IndexOf('=');
    if (eqRaw < 0) continue;
    int vs = eqRaw + 1;
    while (vs < line.Length && char.IsWhiteSpace(line[vs])) vs++;
    int ve = vs;
    while (ve < line.Length && !char.IsWhiteSpace(line[ve])) ve++;
    parts[i] = line.Substring(0, vs) + "status" + line.Substring(ve);
    changed = true;
  }
  return changed ? string.Join("\n", parts) : cd;
}

static string EnsureCd(string cd) {
  if ((cd ?? "").Trim().Length == 0) return Tpl;
  cd = MigrateAutoCyan(cd);
  var have = new HashSet<string>();
  var items = new HashSet<string>();
  foreach (var raw in cd.Replace("\r", "").Split('\n')) {
    var l = raw.Trim(); if (l.Length == 0) continue;
    var body = l[0] == '#' ? l.Substring(1).Trim() : l;
    int e = body.IndexOf('='); if (e < 1) continue;
    var k = body.Substring(0, e).Trim();
    if (l[0] != '#') have.Add(k.ToLower());
    if (k.IndexOf('/') >= 0) items.Add(ItemKey(k));
  }
  var add = "";
  for (int i = 0; i < SetKeys.Length; i++) if (!have.Contains(SetKeys[i].ToLower())) add += SetKeys[i] + "=" + SetVals[i] + "\n";
  foreach (var h in HintItems) if (!items.Contains(ItemKey(h))) add += "#" + h + "\n";
  foreach (var h in HintAmmo) if (!items.Contains(ItemKey(h))) add += "#" + h + "\n";
  if (add.Length == 0) return cd;
  return cd + (cd.EndsWith("\n") ? "" : "\n") + add;
}

static string NormType(string s) {
  switch ((s ?? "").Trim().ToLower()) {
    case "ore": return "Ore";
    case "ingot": return "Ingot";
    case "component": case "comp": return "Component";
    case "ammo": case "ammomagazine": return "AmmoMagazine";
    case "tool": case "physicalgunobject": return "PhysicalGunObject";
    case "consumable": case "consumableitem": return "ConsumableItem";
    case "oxygencontainerobject": return "OxygenContainerObject";
    case "gascontainerobject": return "GasContainerObject";
    case "datapad": return "Datapad";
    case "package": return "Package";
    case "physicalobject": return "PhysicalObject";
  }
  return null;
}

static bool ParseTarget(string k, string v, out string type, out string sub, out double n, out string bp) {
  type = sub = bp = ""; n = 0;
  var p = k.Split('/'); if (p.Length != 2) return false;
  type = NormType(p[0]); sub = p[1].Trim();
  if (type == null || sub.Length == 0 || sub.IndexOf(' ') >= 0) return false;
  int c = v.IndexOf(':'); if (c >= 0) { bp = v.Substring(c + 1).Trim(); v = v.Substring(0, c).Trim(); }
  return double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out n) && n >= 0;
}

static string Key(string type, string sub) {
  var t = type ?? ""; if (t.StartsWith("MyObjectBuilder_")) t = t.Substring(16);
  return t.ToLower() + "/" + (sub ?? "").ToLower();
}

// ShipOS has no API, so it is recognised by what it leaves behind: its name, its [Ammo] key
// ammoCheckSeconds= in Custom Data, or its "ShipOS  <state>" status in Echo / on the PB screen.
static bool IsShipOS(string name, string cd, string info, string screen) {
  if ((name ?? "").IndexOf("ShipOS", OI) >= 0) return true;
  foreach (var raw in (cd ?? "").Replace("\r", "").Split('\n')) { var l = raw.Trim(); if (l.Length > 0 && l[0] != '#' && l.StartsWith("ammoCheckSeconds=", OI)) return true; }
  if ((info ?? "").IndexOf("ShipOS  ", StringComparison.Ordinal) >= 0) return true;
  return (screen ?? "").StartsWith("ShipOS", StringComparison.Ordinal);
}

// ShipOS: ammo=NATO_25x184mm:500,Missile200mm/Bp:50  ->  natos_25x184mm=500 ...
static void ShipOSAmmo(string cd, Dictionary<string, double> o) {
  foreach (var raw in (cd ?? "").Replace("\r", "").Split('\n')) {
    var l = raw.Trim(); if (!l.StartsWith("ammo=", OI)) continue;
    foreach (var it in l.Substring(5).Split(',', ';')) {
      var kv = it.Split(':'); int n;
      if (kv.Length != 2 || !int.TryParse(kv[1].Trim(), out n)) continue;
      var nm = kv[0].Split('/')[0].Trim().ToLower(); if (nm.Length > 0) o[nm] = n;
    }
  }
}

// Spread amt over slots with room fits[i], as evenly as room allows (water fill).
static double[] Shares(double amt, double[] fits, bool frac) {
  var r = new double[fits.Length]; double left = amt;
  for (int pass = 0; pass < 8 && left > 1e-9; pass++) {
    int open = 0; for (int i = 0; i < fits.Length; i++) if (fits[i] - r[i] > 1e-9) open++;
    if (open == 0) break;
    double each = left / open; if (!frac) each = Math.Max(1, Math.Ceiling(each - 1e-9));
    for (int i = 0; i < fits.Length && left > 1e-9; i++) {
      double room = fits[i] - r[i]; if (room <= 1e-9) continue;
      double g = Math.Min(Math.Min(each, room), left); if (!frac) g = Math.Floor(g + 1e-9);
      r[i] += g; left -= g;
    }
  }
  return r;
}

static double[] Greedy(double amt, double[] fits, bool frac) {
  var r = new double[fits.Length]; double left = amt;
  for (int i = 0; i < fits.Length && left > 0; i++) { double g = Math.Min(fits[i], left); if (!frac) g = Math.Floor(g + 1e-9); r[i] = g; left -= g; }
  return r;
}

// Units to queue: target minus what the ship has, what is queued, and what the base can still give.
static int QueueNeed(double target, double have, double queued, double baseStock) {
  double n = target - have - queued - Math.Max(0, baseStock);
  return n >= 1 ? (int)Math.Floor(n) : 0;
}

static string Num(double v) {
  if (v >= 1e6) return (v / 1e6).ToString("0.##") + "M";
  if (v >= 1e4) return (v / 1e3).ToString("0.#") + "k";
  return v == Math.Floor(v) ? v.ToString("0") : v.ToString("0.##");
}

static string ShortType(string type) {
  if (string.Equals(type, "AmmoMagazine", StringComparison.OrdinalIgnoreCase)) return "Ammo";
  return type ?? "";
}

static string ItemLabel(string type, string sub, HashSet<string> clash) {
  if (string.Equals(type, "Ingot", StringComparison.OrdinalIgnoreCase) && string.Equals(sub, "Stone", StringComparison.OrdinalIgnoreCase)) return "Gravel";
  if (clash != null && sub != null && clash.Contains(sub.ToLower())) return ShortType(type) + " " + sub;
  return sub ?? "";
}

static string ItemLine(string type, string sub, double cur, double target, double ceil, double queued, bool docked, double baseAmt, bool ammo, bool produce, bool shipOS, bool tried, bool ok, HashSet<string> clash) {
  var sb = new StringBuilder();
  sb.Append(ItemLabel(type, sub, clash)).Append(' ').Append(Num(cur)).Append('/').Append(Num(target));
  if (ceil > target) sb.Append(" (ShipOS ").Append(Num(ceil)).Append(')');
  double hi = Math.Max(target, ceil);
  sb.Append(cur + 0.005 < target ? (docked && baseAmt < 0.01 ? " LOW, base empty" : " low") : cur > hi + 0.005 ? " over" : " ok");
  if (queued > 0 && produce && !shipOS) sb.Append(" +").Append(Num(queued)).Append('q');
  if (ammo && produce && !shipOS && tried && !ok) sb.Append(" NO BP");
  return sb.ToString();
}

static void BuildClash(List<Tgt> t, HashSet<string> clash) {
  clash.Clear();
  var seen = new Dictionary<string, string>();
  foreach (var x in t) {
    var s = (x.Sub ?? "").ToLower();
    string ty;
    if (seen.TryGetValue(s, out ty)) { if (!string.Equals(ty, x.Type, StringComparison.OrdinalIgnoreCase)) clash.Add(s); }
    else seen[s] = x.Type;
  }
}

static float FitFont(float availW, float lineW, float minFs, float maxFs) {
  if (lineW < 1) return maxFs;
  var fs = availW / lineW;
  if (fs < minFs) return minFs;
  if (fs > maxFs) return maxFs;
  return fs;
}

static int RowsFit(float availH, float lineH, float font) {
  int n = (int)Math.Floor(availH / Math.Max(1f, lineH * font));
  return n < 1 ? 1 : n;
}

static void StepScroll(ref int scroll, ref int hold, int over) {
  if (over <= 0) { scroll = 0; hold = 2; return; }
  if (hold > 0) hold--;
  else if (scroll >= over) { scroll = 0; hold = 2; }
  else if (++scroll >= over) hold = 2;
  if (scroll > over) scroll = over;
  if (scroll < 0) scroll = 0;
}

static void BuildPage(List<string> head, List<string> body, int rows, int scroll, List<string> into, out int over) {
  into.Clear();
  int h = head == null ? 0 : head.Count, b = body == null ? 0 : body.Count;
  if (rows < 1) rows = 1;
  int pin = h;
  if (b > 0 && rows > 1 && pin > rows - 1) pin = rows - 1;
  for (int i = 0; i < pin && i < h; i++) into.Add(head[i]);
  int vis = rows - into.Count;
  if (vis < 0) vis = 0;
  over = b > vis ? b - vis : 0;
  int sc = scroll;
  if (sc > over) sc = over;
  if (sc < 0) sc = 0;
  for (int i = 0; i < vis && sc + i < b; i++) into.Add(body[sc + i]);
}

static bool TryCd(string cd, string key, out string val) {
  val = "";
  if (string.IsNullOrEmpty(cd) || string.IsNullOrEmpty(key)) return false;
  foreach (var raw in cd.Replace("\r", "").Split('\n')) {
    var l = raw.Trim(); if (l.Length == 0 || l[0] == '#' || (l[0] == '[' && l[l.Length - 1] == ']')) continue;
    int h = l.IndexOf(" #"); if (h > 0) l = l.Substring(0, h).Trim();
    int eq = l.IndexOf('='); if (eq < 1) continue;
    if (!string.Equals(l.Substring(0, eq).Trim(), key, StringComparison.OrdinalIgnoreCase)) continue;
    val = l.Substring(eq + 1).Trim();
    return true;
  }
  return false;
}

static float ParseFontSize(string cd) {
  string v; float f;
  if (!TryCd(cd, "fontSize", out v)) return 0;
  if (float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f) && !float.IsNaN(f) && !float.IsInfinity(f) && f > 0) return f;
  return 0;
}

// BaseOS status LCD per-state colors (Readable.cs line 3).
static readonly Color CTx = Color.White, COk = new Color(0, 220, 80), CGo = new Color(255, 180, 40), CBad = new Color(255, 55, 55), CDim = new Color(130, 130, 130);

// Named themes accent header text only. Background is always black, like the BaseOS
// status LCD (Readable.cs Scr). status (the default) uses white headers. none leaves
// the LCD colors alone. Unknown names fall back to status.
static bool ThemeRGB(string name, out int r, out int g, out int b, out int R, out int G, out int B) {
  r=255;g=255;b=255;R=0;G=0;B=0;
  if(name==null)name="status";
  name=name.Trim().ToLower();
  if(name=="none")return false;
  if(name=="cyan"){r=0;g=230;b=220;}
  else if(name=="violet"){r=70;g=120;b=255;}
  else if(name=="purple"){r=150;g=80;b=255;}
  else if(name=="blue"){r=0;g=120;b=255;}
  else if(name=="green"){r=0;g=200;b=80;}
  else if(name=="amber"){r=255;g=160;b=30;}
  else if(name=="orange"){r=255;g=100;b=20;}
  return true;
}

static Color LineColor(string line, Color accent) {
  if (string.IsNullOrEmpty(line)) return accent;
  if (line[0] == '!' || line.IndexOf("NO BP", StringComparison.Ordinal) >= 0) return CBad;
  if (line.EndsWith(" low") || line.IndexOf(" LOW,", StringComparison.Ordinal) >= 0 || line.EndsWith(" low, base empty")) return CBad;
  if (line.EndsWith(" over") || line.IndexOf("paused", StringComparison.OrdinalIgnoreCase) >= 0 || line.IndexOf("not docked", StringComparison.Ordinal) >= 0 || line.StartsWith("Syncing")) return CGo;
  if (line.EndsWith(" ok")) return COk;
  if (line.StartsWith("No ") || line.StartsWith("assembler ")) return CBad;
  return accent;
}

static void ApplyDisplayColor(IMyTextSurface screen, string name) {
  int r,g,b,R,G,B;
  if(!ThemeRGB(name,out r,out g,out b,out R,out G,out B))return;
  var text=new Color(r,g,b); var background=new Color(R,G,B);
  screen.FontColor=text; screen.BackgroundColor=background; screen.ScriptBackgroundColor=background;
}

static string PickColor(string lcdCd, string pbCd, string fallback) {
  string name;
  if (TryCd(lcdCd, "color", out name) && name.Length > 0) return name;
  if (TryCd(pbCd, "color", out name) && name.Length > 0) return name;
  return string.IsNullOrEmpty(fallback) ? "status" : fallback;
}
// --- LOGIC END ---

void SplitAdd(List<string> dst, string text) {
  if (string.IsNullOrEmpty(text)) return;
  foreach (var l in text.Replace("\r", "").Split('\n')) if (l.Length > 0) dst.Add(l);
}

Vector2 TextArea(IMyTextSurface s) {
  var a = s.SurfaceSize;
  if (a.X < 1 || a.Y < 1) a = s.TextureSize;
  float pad = s.TextPadding;
  if (pad <= 0) pad = 2;
  if (pad > 50) pad = 50;
  float k = 1f - pad / 50f;
  return new Vector2(a.X * k, a.Y * k);
}

void MeasureLines(IMyTextSurface s, string font, List<string> a, List<string> b, out float maxW, out float lineH) {
  maxW = 1; lineH = 28;
  for (int pass = 0; pass < 2; pass++) {
    var list = pass == 0 ? a : b;
    if (list == null) continue;
    foreach (var line in list) {
      _ms.Clear().Append(line);
      var m = s.MeasureStringInPixels(_ms, font, 1f);
      if (m.X > maxW) maxW = m.X;
      if (m.Y > 0) lineH = m.Y;
    }
  }
}

void StepView(LcdView v, int over) {
  if (over <= 0) { v.Scroll = 0; return; }
  if (v.Next == 0) v.Next = _clock + ScrollSec;
  if (_clock >= v.Next) {
    v.Next += ScrollSec;
    if (v.Next < _clock) v.Next = _clock + ScrollSec;
    StepScroll(ref v.Scroll, ref v.Hold, over);
  }
  if (v.Scroll > over) v.Scroll = over;
  if (v.Scroll < 0) v.Scroll = 0;
}

void WriteSurf(IMyTextSurface s, string cd, long id) {
  if (string.IsNullOrEmpty(s.Font)) s.Font = "Monospace";
  ApplyDisplayColor(s, PickColor(cd, Me.CustomData, ColorName));
  s.ContentType = ContentType.SCRIPT;
  s.Script = "";
  var area = TextArea(s);
  float maxW, lineH;
  MeasureLines(s, s.Font, _head, _body, out maxW, out lineH);
  float fs = ParseFontSize(cd);
  if (fs <= 0) fs = LcdFont;
  if (fs <= 0) fs = FitFont(area.X, maxW, 0.5f, 1.5f);
  else {
    if (fs < 0.05f) fs = 0.05f;
    if (fs > 3f) fs = 3f;
  }
  s.FontSize = fs;
  int rows = RowsFit(area.Y, lineH, fs);
  int vis = rows > _head.Count ? rows - _head.Count : 0;
  int over = _body.Count > vis ? _body.Count - vis : 0;
  LcdView v;
  if (!_view.TryGetValue(id, out v)) { v = new LcdView(); _view[id] = v; }
  StepView(v, over);
  BuildPage(_head, _body, rows, v.Scroll, _page, out over);
  var sb = new StringBuilder();
  for (int i = 0; i < _page.Count; i++) { if (i > 0) sb.Append('\n'); sb.Append(_page[i]); }
  if (_page.Count > 0) sb.Append('\n');
  s.WriteText(sb.ToString());
  float lh = lineH * fs;
  var tex = s.TextureSize; var sur = s.SurfaceSize;
  if (sur.X < 1 || sur.Y < 1) sur = tex;
  float x = (tex.X - sur.X) / 2f + (sur.X - area.X) / 2f;
  float y = (tex.Y - sur.Y) / 2f + (sur.Y - area.Y) / 2f + lh * 0.5f;
  var acc = s.FontColor;
  using (var fr = s.DrawFrame()) {
    for (int i = 0; i < _page.Count; i++) {
      var sp = MySprite.CreateText(_page[i], "White", LineColor(_page[i], acc), fs, TextAlignment.LEFT);
      sp.Position = new Vector2(x, y);
      fr.Add(sp);
      y += lh;
    }
  }
}

void Draw() {
  BuildClash(_t, _clash);
  _head.Clear(); _body.Clear();
  _head.Add(_dock != null ? Ver + "  DOCKED " + _dock.OtherConnector.CubeGrid.CustomName : Ver + "  not docked");
  if (_dock != null) {
    if (_phase > 0 && _phase < 5) _head.Add("Syncing...");
    else if (_syncT >= 0) _head.Add("Last sync " + (int)(_clock - _syncT) + "s ago, " + _lastMoves + " moves" + (AutoSync ? "" : " (manual)"));
    else if (!AutoSync) _head.Add("autoSync off: run 'sync'");
  }
  _head.Add("Ammo production: " + _prod);
  if (_t.Count == 0) { _body.Add("No targets. Edit Custom Data:"); _body.Add("remove # before Type/Sub=amount"); }
  foreach (var x in _t) _body.Add(ItemLine(x.Type, x.Sub, x.Cur, x.Target, x.Ceil, x.Queued, _dock != null, x.Base, x.Ammo, ProduceAmmo, _shipOS, x.Tried, x.Ok, _clash));
  if (UnloadOther) _body.Add("Unloading unlisted items");
  SplitAdd(_body, _warn);
  SplitAdd(_body, _cfgWarn);
  SplitAdd(_body, _msg);
  var sb = new StringBuilder();
  for (int i = 0; i < _head.Count; i++) sb.Append(_head[i]).Append('\n');
  for (int i = 0; i < _body.Count; i++) sb.Append(_body[i]).Append('\n');
  var all = sb.ToString();
  Echo(all);
  _drawn = all;
  foreach (var l in _lcd) {
    var b = l as IMyTerminalBlock;
    WriteSurf(l, b != null ? b.CustomData : "", b != null ? b.EntityId : 0);
  }
  if (PbScreen) WriteSurf(Me.GetSurface(0), Me.CustomData, 0);
}
