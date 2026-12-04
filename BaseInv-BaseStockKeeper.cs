// BaseInv 1.0.4 — base stock keeper. Put it on a BASE Programmable Block (one per base).
// Counts this construct only (IsSameConstructAs: docked ships are ignored).
// Assemblers tagged [BaseInv] are queued to keep listed components and ammo up to the
// Custom Data targets. Untagged assemblers are never used, including BaR's group.
// If no assembler has the tag, BaseInv idles and shows "No [BaseInv] assembler".
// Tagged refineries are prioritized so they refine the ingot you are short on instead
// of sitting on Iron. Tagged O2/H2 generators are kept stocked with Ice, and tagged
// reactors with Uranium, pulled from base cargo. BaseInv never switches blocks on or
// off (BaseOS depot/alarms do that) and never touches batteries or hydrogen engines.
// Args: scan = rescan blocks | pause = stop queueing, ore moves and fuel feed | resume
// Custom Data: a commented template is written on first run. Missing setting keys are
//   added back; missing example target lines are appended as comments. Your values
//   and lines are never changed.
//   LCDs auto-fit FontSize to the panel width (0.5-1.5, fontSize=0) and scroll the item
//   list when it is taller than the panel. Header lines stay pinned. scrollSeconds (2)
//   is the step. An LCD may set fontSize or color in its own Custom Data to override.
//   color=status|cyan|green|amber|orange|violet|purple|blue|none. Default status matches
//   the BaseOS status LCD: black background, white headers, green ok, red low/bad, amber
//   warn. Named colors accent header text only and do not tint status colors or the background.
//   Targets: Type/SubtypeId=amount, e.g. Component/SteelPlate=5000 or Ammo/NATO_25x184mm=2000
//   Optional blueprint override: Ammo/Name=400:BlueprintSubtypeId
//   Optional ingot reserves: Ingot/Nickel=500 (Stone ingot is Gravel)

const string Ver = "BaseInv 1.0.4";
string LcdTag = "[BaseInv]", AsmTag = "[BaseInv]", RefTag = "[BaseInv]", GenTag = "[BaseInv]", RxTag = "[BaseInv]", IgnoreTag = "[NoInv]";
bool PbScreen = true, _pause, RfPull = true, RfPush = true;
double CheckSec = 5, IceKeep = 500, UKeep = 25, ScrollSec = 2;
float LcdFont; // 0 = auto-fit to surface width
string ColorName = "status";
int Batch = 20, OreBatch = 200, IceBatch = 200, UBatch = 5;
const StringComparison OI = StringComparison.OrdinalIgnoreCase;

public class Tgt {
  public string Type, Sub, Bp = "", Key;
  public double Target, Have, Queued;
  public bool Tried, Ok;
  public MyItemType T;
  public MyDefinitionId Id;
}

List<Tgt> _t = new List<Tgt>();
HashSet<string> _tk = new HashSet<string>();
List<IMyTerminalBlock> _blk = new List<IMyTerminalBlock>();
List<IMyInventory> _inv = new List<IMyInventory>(), _cargo = new List<IMyInventory>();
List<IMyAssembler> _asm = new List<IMyAssembler>();
List<IMyRefinery> _rf = new List<IMyRefinery>();
List<IMyGasGenerator> _gen = new List<IMyGasGenerator>();
List<IMyReactor> _rx = new List<IMyReactor>();
List<IMyTextSurface> _lcd = new List<IMyTextSurface>();
List<MyProductionItem> _q = new List<MyProductionItem>();
List<MyInventoryItem> _items = new List<MyInventoryItem>();
Dictionary<string, double> _haveI = new Dictionary<string, double>(), _needI = new Dictionary<string, double>(), _defI = new Dictionary<string, double>();
List<string> _prio = new List<string>();
bool _rescan = true;
int _phase, _cIdx;
double _clock, _next, _scanT = -99;
string _cd = null, _warn = "", _cfgWarn = "", _prod = "", _ref = "", _fuel = "", _drawn = "", _msg = "";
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
    if (a == "scan") { _rescan = true; foreach (var t in _t) t.Tried = false; _msg = "scan requested"; }
    else if (a == "pause") { _pause = true; _msg = "paused"; }
    else if (a == "resume") { _pause = false; _next = 0; _msg = "resumed"; }
    else _msg = "unknown arg '" + a + "' (scan|pause|resume)";
  }
  if (Me.CustomData != _cd) LoadCd();
  if (_rescan || _clock - _scanT > 30) Scan();
  if (_phase == 0 && _clock >= _next) { _phase = 1; _cIdx = 0; }
  if (_phase == 1 && CountStep()) { Produce(); Refine(); Feed(); _next = _clock + CheckSec; _phase = 0; }
  Draw();
}

bool Busy() { return Runtime.CurrentInstructionCount > Runtime.MaxInstructionCount * 0.4; }

bool Skip(IMyTerminalBlock b) { return IgnoreTag.Length > 0 && b.CustomName.IndexOf(IgnoreTag, OI) >= 0; }

void Scan() {
  _rescan = false; _scanT = _clock; _warn = "";
  _inv.Clear(); _cargo.Clear(); _asm.Clear(); _rf.Clear(); _gen.Clear(); _rx.Clear(); _lcd.Clear();
  _blk.Clear();
  GridTerminalSystem.GetBlocksOfType(_blk);
  foreach (var b in _blk) {
    if (b.Closed || !b.IsSameConstructAs(Me)) continue;
    if (LcdTag.Length > 0 && b is IMyTextPanel && b.CustomName.IndexOf(LcdTag, OI) >= 0) _lcd.Add((IMyTextSurface)b);
    var asm = b as IMyAssembler;
    if (asm != null && AsmTag.Length > 0 && b.CustomName.IndexOf(AsmTag, OI) >= 0 && !Skip(b)) _asm.Add(asm);
    var rf = b as IMyRefinery;
    if (rf != null && RefTag.Length > 0 && b.CustomName.IndexOf(RefTag, OI) >= 0 && !Skip(b)) _rf.Add(rf);
    var gen = b as IMyGasGenerator;
    if (gen != null && GenTag.Length > 0 && b.CustomName.IndexOf(GenTag, OI) >= 0 && !Skip(b)) _gen.Add(gen);
    var rx = b as IMyReactor;
    if (rx != null && RxTag.Length > 0 && b.CustomName.IndexOf(RxTag, OI) >= 0 && !Skip(b)) _rx.Add(rx);
    if (!b.HasInventory || Skip(b)) continue;
    for (int i = 0; i < b.InventoryCount; i++) _inv.Add(b.GetInventory(i));
    if (b is IMyCargoContainer) _cargo.Add(b.GetInventory(0));
  }
}

// Counts a few targets per run (big bases have many containers). True when all are counted.
bool CountStep() {
  do {
    if (_cIdx >= _t.Count) return true;
    var t = _t[_cIdx++];
    double n = 0; foreach (var i in _inv) n += (double)i.GetItemAmount(t.T);
    t.Have = n;
  } while (!Busy());
  return _cIdx >= _t.Count;
}

IMyAssembler PickAsm() {
  foreach (var a in _asm) if (!a.Closed && a.IsFunctional && a.Enabled && a.Mode == MyAssemblerMode.Assembly) return a;
  return null;
}

void Produce() {
  if (_pause) { _prod = "paused"; return; }
  var a = PickAsm();
  if (a == null) {
    _prod = _asm.Count == 0 ? "No " + (AsmTag.Length > 0 ? AsmTag : "assembler tag") + " assembler" : "assembler off or disassembly";
    return;
  }
  _prod = a.CustomName;
  _q.Clear(); foreach (var x in _asm) x.GetQueue(_q);
  foreach (var t in _t) {
    if (t.Type == "Ingot" || t.Type == "Ore") continue;
    if (!t.Tried) Resolve(a, t);
    if (!t.Ok) continue;
    double q = 0; foreach (var it in _q) if (it.BlueprintId == t.Id) q += (double)it.Amount;
    t.Queued = q;
    int n = QueueAmt(t.Target, t.Have, q, Batch);
    if (n > 0 && a.CanUseBlueprint(t.Id)) { a.AddQueueItem(t.Id, (MyFixedPoint)n); t.Queued += n; }
  }
}

bool TryBp(IMyAssembler a, string sub, Tgt t) {
  MyDefinitionId id;
  if (!MyDefinitionId.TryParse("MyObjectBuilder_BlueprintDefinition/" + sub, out id) || !a.CanUseBlueprint(id)) return false;
  t.Id = id; t.Bp = sub; t.Ok = true; return true;
}

// ShipOS lookup plus a Component suffix: Name, NameMagazine, NameComponent, then PositionNNNN_ prefixes.
void Resolve(IMyAssembler a, Tgt t) {
  t.Tried = true; t.Ok = false; var x = t.Sub;
  if (t.Bp.Length > 0 && TryBp(a, t.Bp, t)) return;
  if (TryBp(a, x, t) || TryBp(a, x + "Magazine", t) || TryBp(a, x + "Component", t)) return;
  for (int p = 10; p <= 300; p += 10) {
    var pre = "Position" + p.ToString("0000") + "_";
    if (TryBp(a, pre + x, t) || TryBp(a, pre + x + "Magazine", t) || TryBp(a, pre + x + "Component", t)) return;
  }
}

void CountIngots() {
  _haveI.Clear();
  foreach (var inv in _inv) {
    _items.Clear(); inv.GetItems(_items);
    foreach (var it in _items) {
      if (!it.Type.TypeId.EndsWith("Ingot")) continue;
      var s = it.Type.SubtypeId;
      double v; _haveI.TryGetValue(s, out v);
      _haveI[s] = v + (double)it.Amount;
    }
  }
  foreach (var t in _t) if (t.Type == "Ingot") _haveI[t.Sub] = t.Have;
}

void BuildPrio() {
  _needI.Clear(); _defI.Clear(); _prio.Clear();
  foreach (var t in _t) {
    if (t.Type == "Ingot") { double v; _needI.TryGetValue(t.Sub, out v); _needI[t.Sub] = v + t.Target; }
    else if (t.Type == "Component" || t.Type == "AmmoMagazine") AddNeed(t.Sub, ProdUnits(t.Target, t.Have, t.Queued), _needI);
  }
  foreach (var kv in _needI) {
    double have; _haveI.TryGetValue(kv.Key, out have);
    var d = kv.Value - have;
    _defI[kv.Key] = d;
    if (d >= 1) _prio.Add(kv.Key);
  }
  _prio.Sort((a, b) => _defI[b].CompareTo(_defI[a]));
}

string PickOre(IMyInventory input, bool allowCargo, out string ingot) {
  ingot = "";
  for (int pass = 0; pass < 2; pass++) {
    foreach (var ing in _prio) {
      var ore = pass == 0 ? OreOf(ing) : OreAlt(ing);
      if (ore.Length == 0) continue;
      var typ = new MyItemType("MyObjectBuilder_Ore", ore);
      if ((double)input.GetItemAmount(typ) > 0.01 || (allowCargo && Amt(_cargo, typ) > 0.01)) { ingot = ing; return ore; }
    }
  }
  return "";
}

void Refine() {
  CountIngots(); BuildPrio();
  var line = PrioLine(_prio, _defI);
  if (_pause) { _ref = "Refinery  paused" + PrioBlock(_prio, _defI); return; }
  if (_rf.Count == 0) { _ref = _prio.Count > 0 ? "No " + (RefTag.Length > 0 ? RefTag : "refinery tag") + " refinery" : ""; return; }
  _ref = "Refinery" + (_rf.Count > 1 ? "  (" + _rf.Count + ")" : "") + (line.Length > 0 ? PrioBlock(_prio, _defI) : "  stocked");
  foreach (var rf in _rf) {
    if (rf.Closed || !rf.IsFunctional || rf.InventoryCount < 1) continue;
    var input = rf.GetInventory(0);
    string ing;
    var ore = PickOre(input, RfPull, out ing);
    if (ore.Length == 0) continue;
    var typ = new MyItemType("MyObjectBuilder_Ore", ore);
    var have = (double)input.GetItemAmount(typ);
    if (have > 0.01) Front(input, typ);
    if (RfPush && have < 0.01) PushOther(input, typ);
    if (RfPull && (double)input.GetItemAmount(typ) < OreBatch) {
      var want = OreBatch - (double)input.GetItemAmount(typ);
      if (want > 0) Pull(input, typ, want);
    }
    if ((double)input.GetItemAmount(typ) > 0.01) Front(input, typ);
    if (Busy()) break;
  }
}

void Front(IMyInventory inv, MyItemType typ) {
  _items.Clear(); inv.GetItems(_items);
  if (_items.Count == 0 || _items[0].Type == typ) return;
  for (int i = 1; i < _items.Count; i++) {
    if (_items[i].Type != typ) continue;
    inv.TransferItemTo(inv, i, 0, true);
    return;
  }
}

void PushOther(IMyInventory inv, MyItemType keep) {
  if (_cargo.Count == 0) return;
  double left = OreBatch;
  for (int guard = 0; guard < 6 && left > 0.01; guard++) {
    _items.Clear(); inv.GetItems(_items);
    int idx = -1;
    for (int i = 0; i < _items.Count; i++) if (_items[i].Type != keep && _items[i].Type.TypeId.EndsWith("Ore")) { idx = i; break; }
    if (idx < 0) return;
    var it = _items[idx];
    var amt = Math.Min((double)it.Amount, left);
    double moved = 0;
    foreach (var c in _cargo) {
      if (amt <= 0.01) break;
      if (!inv.CanTransferItemTo(c, it.Type)) continue;
      var before = (double)inv.GetItemAmount(it.Type);
      inv.TransferItemTo(c, idx, null, true, (MyFixedPoint)amt);
      var got = before - (double)inv.GetItemAmount(it.Type);
      if (got > 0) { amt -= got; left -= got; moved += got; break; }
    }
    if (moved <= 0) return;
  }
}

void Pull(IMyInventory dst, MyItemType typ, double want) {
  foreach (var c in _cargo) {
    if (want <= 0.01) return;
    var have = (double)c.GetItemAmount(typ);
    if (have <= 0.01 || !c.CanTransferItemTo(dst, typ)) continue;
    _items.Clear(); c.GetItems(_items);
    for (int i = 0; i < _items.Count && want > 0.01; i++) {
      if (_items[i].Type != typ) continue;
      var a = Math.Min(want, (double)_items[i].Amount);
      var before = (double)dst.GetItemAmount(typ);
      c.TransferItemTo(dst, i, null, true, (MyFixedPoint)a);
      var got = (double)dst.GetItemAmount(typ) - before;
      want -= got;
      if (got <= 0) return;
    }
  }
}

double Amt(List<IMyInventory> l, MyItemType t) { double n = 0; foreach (var i in l) n += (double)i.GetItemAmount(t); return n; }

// Top up tagged generators with Ice and tagged reactors with Uranium. Never changes Enabled.
void Feed() {
  var ice = new MyItemType("MyObjectBuilder_Ore", "Ice");
  var ur = new MyItemType("MyObjectBuilder_Ingot", "Uranium");
  var sb = new StringBuilder();
  if (_gen.Count > 0) {
    double have = 0, after = 0; int n = 0;
    foreach (var g in _gen) {
      if (g.Closed || !g.IsFunctional || g.InventoryCount < 1) continue;
      n++; var inv = g.GetInventory(0);
      var h = (double)inv.GetItemAmount(ice); have += h;
      if (!_pause && h < IceKeep) Pull(inv, ice, Math.Min(IceBatch, IceKeep - h));
      after += (double)inv.GetItemAmount(ice);
    }
    sb.Append("Ice  ").Append(Num(_pause ? have : after)).Append('/').Append(Num(IceKeep * Math.Max(1, n))).Append("  (").Append(n).Append(" gen)");
    if (n == 0) sb.Clear();
  }
  if (_rx.Count > 0) {
    double have = 0, after = 0; int n = 0;
    foreach (var r in _rx) {
      if (r.Closed || !r.IsFunctional || r.InventoryCount < 1) continue;
      n++; var inv = r.GetInventory(0);
      var h = (double)inv.GetItemAmount(ur); have += h;
      if (!_pause && h < UKeep) Pull(inv, ur, Math.Min(UBatch, UKeep - h));
      after += (double)inv.GetItemAmount(ur);
    }
    if (n > 0) {
      if (sb.Length > 0) sb.Append('\n');
      sb.Append("Uranium  ").Append(Num(_pause ? have : after)).Append('/').Append(Num(UKeep * n)).Append("  (").Append(n).Append(" rx)");
    }
  }
  _fuel = sb.ToString();
}

void LoadCd() {
  var cd = Me.CustomData ?? "";
  var e = EnsureCd(cd);
  if (e != cd) Me.CustomData = e;
  _cd = Me.CustomData;
  var old = new Dictionary<string, Tgt>(); foreach (var t in _t) old[t.Key] = t;
  _t.Clear(); _tk.Clear(); _cfgWarn = "";
  foreach (var raw in _cd.Replace("\r", "").Split('\n')) {
    var l = raw.Trim(); if (l.Length == 0 || l[0] == '#' || (l[0] == '[' && l[l.Length - 1] == ']')) continue;
    int h = l.IndexOf(" #"); if (h > 0) l = l.Substring(0, h).Trim();
    int eq = l.IndexOf('='); if (eq < 1) { _cfgWarn += "! bad line: " + l + "\n"; continue; }
    var k = l.Substring(0, eq).Trim(); var v = l.Substring(eq + 1).Trim();
    string ty, sub, bp; double n;
    if (ParseTarget(k, v, out ty, out sub, out n, out bp)) {
      var key = Key(ty, sub);
      if (_tk.Contains(key)) { _cfgWarn += "! duplicate: " + k + "\n"; continue; }
      Tgt t; if (!old.TryGetValue(key, out t) || t.Bp != bp) t = new Tgt();
      t.Type = ty; t.Sub = sub; t.Target = n; t.Bp = bp; t.Key = key;
      t.T = new MyItemType("MyObjectBuilder_" + ty, sub);
      _t.Add(t); _tk.Add(key); continue;
    }
    bool bv = v.ToLower() == "true" || v == "1" || v.ToLower() == "on" || v.ToLower() == "yes"; double dv; int iv;
    switch (k.ToLower()) {
      case "lcdtag": LcdTag = v; break;
      case "assemblertag": AsmTag = v; break;
      case "refinerytag": RefTag = v; break;
      case "generatortag": GenTag = v; break;
      case "reactortag": RxTag = v; break;
      case "ignoretag": IgnoreTag = v; break;
      case "pbscreen": PbScreen = bv; break;
      case "refinerypull": RfPull = bv; break;
      case "refinerypush": RfPush = bv; break;
      case "checkseconds": if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dv) && dv >= 1) CheckSec = dv; else _cfgWarn += "! checkSeconds must be >= 1\n"; break;
      case "batchsize": if (int.TryParse(v, out iv) && iv >= 1) Batch = iv; else _cfgWarn += "! batchSize must be >= 1\n"; break;
      case "orebatch": if (int.TryParse(v, out iv) && iv >= 1) OreBatch = iv; else _cfgWarn += "! oreBatch must be >= 1\n"; break;
      case "icekeep": if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dv) && dv >= 0) IceKeep = dv; else _cfgWarn += "! iceKeep must be >= 0\n"; break;
      case "uraniumkeep": if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dv) && dv >= 0) UKeep = dv; else _cfgWarn += "! uraniumKeep must be >= 0\n"; break;
      case "icebatch": if (int.TryParse(v, out iv) && iv >= 1) IceBatch = iv; else _cfgWarn += "! iceBatch must be >= 1\n"; break;
      case "uraniumbatch": if (int.TryParse(v, out iv) && iv >= 1) UBatch = iv; else _cfgWarn += "! uraniumBatch must be >= 1\n"; break;
      case "scrollseconds": if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dv) && dv >= 0.5) ScrollSec = dv; else _cfgWarn += "! scrollSeconds must be >= 0.5\n"; break;
      case "fontsize": float fv; if (float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out fv) && !float.IsNaN(fv) && !float.IsInfinity(fv) && fv >= 0) LcdFont = fv; else _cfgWarn += "! fontSize must be >= 0\n"; break;
      case "color": ColorName = v; break;
      default: _cfgWarn += "! unknown key: " + k + "\n"; break;
    }
  }
  _rescan = true; _next = 0; _phase = 0;
}

// --- LOGIC BEGIN ---  (pure helpers; no game API, unit-tested)
static readonly string[] SetKeys = { "lcdTag", "pbScreen", "checkSeconds", "assemblerTag", "refineryTag", "generatorTag", "reactorTag", "ignoreTag", "batchSize", "refineryPull", "refineryPush", "oreBatch", "iceKeep", "uraniumKeep", "iceBatch", "uraniumBatch", "scrollSeconds", "fontSize", "color" };
static readonly string[] SetVals = { "[BaseInv]", "true", "5", "[BaseInv]", "[BaseInv]", "[BaseInv]", "[BaseInv]", "[NoInv]", "20", "true", "true", "200", "500", "25", "200", "5", "2", "0", "status" };
static readonly string[] CompSubs = { "Construction","MetalGrid","InteriorPlate","SteelPlate","Girder","SmallTube","LargeTube","Motor","Display","BulletproofGlass","Superconductor","Computer","Reactor","Thrust","GravityGenerator","Medical","RadioCommunication","Detector","Explosives","SolarCell","PowerCell","Canvas","ZoneChip" };
static readonly string[] AmmoSubs = { "NATO_25x184mm","AutocannonClip","Missile200mm","Missile200mmHoming","MediumCalibreAmmo","LargeCalibreAmmo","SmallRailgunAmmo","LargeRailgunAmmo","Torpedo","Torpedo_Heavy","Torpedo_Piercing","Torpedo_Seeking","NATO_5p56x45mm","InteriorTurret_Mag_100rd","FlareClip" };
const string RecTxt = "Construction:Iron=8;Girder:Iron=6;MetalGrid:Iron=12,Nickel=5,Cobalt=3;InteriorPlate:Iron=3;SteelPlate:Iron=21;SmallTube:Iron=5;LargeTube:Iron=30;Motor:Iron=20,Nickel=5;Display:Iron=1,Silicon=5;BulletproofGlass:Silicon=15;Computer:Iron=0.5,Silicon=0.2;Reactor:Stone=20,Iron=15,Silver=5;Thrust:Iron=30,Cobalt=10,Gold=1,Platinum=0.4;GravityGenerator:Iron=600,Cobalt=220,Silver=5,Gold=10;Medical:Iron=60,Nickel=70,Silver=20;RadioCommunication:Iron=8,Silicon=1;Detector:Iron=5,Nickel=15;Explosives:Silicon=0.5,Magnesium=2;SolarCell:Nickel=3,Silicon=6;PowerCell:Iron=10,Silicon=1,Nickel=2;Superconductor:Iron=10,Gold=2;Canvas:Iron=2,Silicon=35;NATO_25x184mm:Iron=40,Nickel=5,Magnesium=3;AutocannonClip:Iron=25,Nickel=3,Magnesium=2;Missile200mm:Iron=55,Nickel=7,Silicon=0.2,Uranium=0.1,Platinum=0.04,Magnesium=1.2;MediumCalibreAmmo:Iron=15,Nickel=2,Magnesium=1.2;LargeCalibreAmmo:Iron=60,Nickel=8,Magnesium=5,Uranium=0.1;SmallRailgunAmmo:Iron=4,Nickel=0.5,Silicon=5,Uranium=0.2;LargeRailgunAmmo:Iron=20,Nickel=3,Silicon=30,Uranium=1";

const string Tpl =
"# BaseInv 1.0.4 settings: key=value, lines starting with # are comments.\n" +
"# Put this on a BASE programmable block. It counts this construct only (docked ships are ignored)\n" +
"# and queues assemblers whose name contains assemblerTag. Untagged assemblers are never used.\n" +
"# If none are tagged it idles and shows \"No [BaseInv] assembler\". lcdTag: LCDs with this in the\n" +
"# name show status. ignoreTag: inventories to skip. checkSeconds: recount/queue interval.\n" +
"# batchSize: max of each item added to the assembler queue per check. pbScreen: also write the PB screen.\n" +
"# Refineries with refineryTag are prioritized for the ingot you are short on. Untagged ones are left alone.\n" +
"# refineryPull / refineryPush: move a little priority ore in and low-priority ore out (oreBatch per check).\n" +
"# Generators with generatorTag are kept stocked with Ice; reactors with reactorTag with Uranium.\n" +
"# BaseInv never switches blocks on or off (BaseOS depot/alarms do that).\n" +
"# LCDs auto-fit the font to the panel width (fontSize 0 = auto) and scroll the item list (scrollSeconds).\n" +
"# An LCD can set fontSize or color in its own Custom Data to override the PB.\n" +
"# color=status|cyan|green|amber|orange|violet|purple|blue|none. Default status matches the BaseOS status LCD.\n" +
"# Black background, white headers, green ok, red low/bad, amber warn. Named colors accent header text only\n" +
"# and do not tint status colors or the background. none leaves the LCD colors alone.\n" +
"[BaseInv]\n" +
"lcdTag=[BaseInv]\npbScreen=true\ncheckSeconds=5\nassemblerTag=[BaseInv]\nrefineryTag=[BaseInv]\ngeneratorTag=[BaseInv]\nreactorTag=[BaseInv]\nignoreTag=[NoInv]\nbatchSize=20\nrefineryPull=true\nrefineryPush=true\noreBatch=200\niceKeep=500\nuraniumKeep=25\niceBatch=200\nuraniumBatch=5\nscrollSeconds=2\nfontSize=0\ncolor=status\n" +
"#\n# Targets: Type/SubtypeId=amount. Remove the # in front of a line to use it.\n" +
"# Optional blueprint override: Ammo/Name=400:BlueprintSubtype\n" +
"# Known types: Component Ammo(=AmmoMagazine) Ingot Ore Tool ConsumableItem\n" +
"#Component/SteelPlate=5000\n#Component/Construction=2000\n#Component/InteriorPlate=2000\n#Component/MetalGrid=1000\n#Component/SmallTube=1000\n#Component/LargeTube=500\n#Component/Motor=500\n#Component/Computer=400\n#Component/Display=200\n#Component/BulletproofGlass=400\n#Component/Girder=500\n#Component/PowerCell=200\n#Component/Thrust=200\n#Component/Reactor=100\n#Component/Medical=50\n#Component/RadioCommunication=50\n#Component/Detector=50\n#Component/SolarCell=200\n#Component/Superconductor=100\n#Component/GravityGenerator=50\n#Component/Explosives=100\n" +
"#Ammo/NATO_25x184mm=2000\n#Ammo/Missile200mm=200\n#Ammo/AutocannonClip=400\n#Ammo/MediumCalibreAmmo=200\n#Ammo/LargeCalibreAmmo=80\n#Ammo/SmallRailgunAmmo=80\n#Ammo/LargeRailgunAmmo=40\n#Ammo/Torpedo_Heavy=20\n#Ammo/Torpedo_Piercing=20\n#Ammo/Torpedo_Seeking=10\n" +
"#Ingot/Iron=5000\n#Ingot/Nickel=500\n#Ingot/Silicon=500\n#Ingot/Cobalt=500\n#Ingot/Silver=200\n#Ingot/Gold=100\n#Ingot/Magnesium=100\n#Ingot/Platinum=50\n#Ingot/Uranium=50\n#Ingot/Stone=500\n";

static readonly string[] HintItems = { "Component/SteelPlate=5000", "Component/Construction=2000", "Component/InteriorPlate=2000", "Component/MetalGrid=1000", "Component/SmallTube=1000", "Component/LargeTube=500", "Component/Motor=500", "Component/Computer=400", "Component/Display=200", "Component/BulletproofGlass=400", "Component/Girder=500", "Component/PowerCell=200", "Component/Thrust=200", "Component/Reactor=100", "Component/Medical=50", "Component/RadioCommunication=50", "Component/Detector=50", "Component/SolarCell=200", "Component/Superconductor=100", "Component/GravityGenerator=50", "Component/Explosives=100", "Ammo/NATO_25x184mm=2000", "Ammo/Missile200mm=200", "Ammo/AutocannonClip=400", "Ammo/MediumCalibreAmmo=200", "Ammo/LargeCalibreAmmo=80", "Ammo/SmallRailgunAmmo=80", "Ammo/LargeRailgunAmmo=40", "Ammo/Torpedo_Heavy=20", "Ammo/Torpedo_Piercing=20", "Ammo/Torpedo_Seeking=10", "Ingot/Iron=5000", "Ingot/Nickel=500", "Ingot/Silicon=500", "Ingot/Cobalt=500", "Ingot/Silver=200", "Ingot/Gold=100", "Ingot/Magnesium=100", "Ingot/Platinum=50", "Ingot/Uranium=50", "Ingot/Stone=500" };

static string ItemKey(string k) {
  int eq = k.IndexOf('='); if (eq > 0) k = k.Substring(0, eq);
  var p = (k ?? "").Split('/');
  if (p.Length == 2) {
    var ty = NormType(p[0].Trim());
    return ((ty ?? p[0].Trim()).ToLower()) + "/" + p[1].Trim().ToLower();
  }
  var sub = p[0].Trim();
  var inferred = InferType(sub);
  if (inferred != null) return inferred.ToLower() + "/" + sub.ToLower();
  return sub.ToLower();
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
    if (k.IndexOf('/') >= 0 || InferType(k) != null) items.Add(ItemKey(k));
  }
  var add = "";
  for (int i = 0; i < SetKeys.Length; i++) if (!have.Contains(SetKeys[i].ToLower())) add += SetKeys[i] + "=" + SetVals[i] + "\n";
  foreach (var h in HintItems) if (!items.Contains(ItemKey(h))) add += "#" + h + "\n";
  if (add.Length == 0) return cd;
  return cd + (cd.EndsWith("\n") ? "" : "\n") + add;
}

static bool Has(string[] a, string s) {
  for (int i = 0; i < a.Length; i++) if (string.Equals(a[i], s, StringComparison.OrdinalIgnoreCase)) return true;
  return false;
}

static string InferType(string sub) {
  if (Has(AmmoSubs, sub)) return "AmmoMagazine";
  if (Has(CompSubs, sub)) return "Component";
  return null;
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
  }
  return null;
}

static bool ParseTarget(string k, string v, out string type, out string sub, out double n, out string bp) {
  type = sub = bp = ""; n = 0;
  var p = (k ?? "").Split('/');
  if (p.Length == 2) { type = NormType(p[0]); sub = p[1].Trim(); }
  else if (p.Length == 1) { sub = p[0].Trim(); type = InferType(sub); }
  else return false;
  if (type == null || sub.Length == 0 || sub.IndexOf(' ') >= 0) return false;
  int c = v.IndexOf(':'); if (c >= 0) { bp = v.Substring(c + 1).Trim(); v = v.Substring(0, c).Trim(); }
  return double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out n) && n >= 0;
}

static string Key(string type, string sub) {
  var t = type ?? ""; if (t.StartsWith("MyObjectBuilder_")) t = t.Substring(16);
  return t.ToLower() + "/" + (sub ?? "").ToLower();
}

// Units still to produce: the shortfall, or whatever is already queued if that is larger.
static double ProdUnits(double target, double have, double queued) {
  return Math.Max(Math.Max(0, target - have), queued);
}

// Units to queue: target minus what the base has and what is already queued, capped at batchSize.
static int QueueAmt(double target, double have, double queued, int batch) {
  double n = target - have - queued;
  if (n < 1) return 0;
  int need = (int)Math.Floor(n);
  if (batch > 0 && need > batch) need = batch;
  return need;
}

static string OreOf(string ingot) { return ingot ?? ""; }
static string OreAlt(string ingot) { return string.Equals(ingot, "Iron", StringComparison.OrdinalIgnoreCase) ? "Scrap" : ""; }

static Dictionary<string, List<KeyValuePair<string, double>>> _recs;
static Dictionary<string, List<KeyValuePair<string, double>>> Recs() {
  if (_recs != null) return _recs;
  _recs = new Dictionary<string, List<KeyValuePair<string, double>>>(StringComparer.OrdinalIgnoreCase);
  foreach (var rec in RecTxt.Split(';')) {
    int c = rec.IndexOf(':'); if (c < 1) continue;
    var list = new List<KeyValuePair<string, double>>();
    foreach (var part in rec.Substring(c + 1).Split(',')) {
      int e = part.IndexOf('='); double n;
      if (e < 1 || !double.TryParse(part.Substring(e + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out n)) continue;
      list.Add(new KeyValuePair<string, double>(part.Substring(0, e), n));
    }
    _recs[rec.Substring(0, c)] = list;
  }
  return _recs;
}

static void AddNeed(string sub, double units, Dictionary<string, double> need) {
  List<KeyValuePair<string, double>> rec;
  if (units <= 0 || !Recs().TryGetValue(sub, out rec)) return;
  foreach (var p in rec) {
    double v; need.TryGetValue(p.Key, out v);
    need[p.Key] = v + p.Value * units;
  }
}

static string PrioLine(List<string> prio, Dictionary<string, double> def) {
  if (prio == null || prio.Count == 0) return "";
  var sb = new StringBuilder();
  for (int i = 0; i < prio.Count && i < 4; i++) {
    if (i > 0) sb.Append(i == 1 ? " then " : ", ");
    sb.Append(prio[i]);
    double d; if (def != null && def.TryGetValue(prio[i], out d) && i == 0) sb.Append(" need ").Append(Num(d));
  }
  return sb.ToString();
}

static string PrioBlock(List<string> prio, Dictionary<string, double> def) {
  if (prio == null || prio.Count == 0) return "";
  var sb = new StringBuilder();
  sb.Append('\n').Append(prio[0]);
  double d; if (def != null && def.TryGetValue(prio[0], out d)) sb.Append(" need ").Append(Num(d));
  if (prio.Count > 1) {
    sb.Append('\n').Append("then ");
    int n = prio.Count < 4 ? prio.Count : 4;
    for (int i = 1; i < n; i++) { if (i > 1) sb.Append(", "); sb.Append(prio[i]); }
  }
  return sb.ToString();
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

static string ItemLine(string type, string sub, double have, double target, double queued, bool tried, bool ok, HashSet<string> clash) {
  var sb = new StringBuilder();
  sb.Append(ItemLabel(type, sub, clash)).Append(' ').Append(Num(have)).Append('/').Append(Num(target));
  if (queued > 0) sb.Append(" +").Append(Num(queued)).Append('q');
  if (!string.Equals(type, "Ingot", StringComparison.OrdinalIgnoreCase) && !string.Equals(type, "Ore", StringComparison.OrdinalIgnoreCase) && tried && !ok) sb.Append(" NO BP");
  else sb.Append(have + 0.005 < target ? " low" : " ok");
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

static float ParseFontSize(string cd) {
  string v; float f;
  if (!TryCd(cd, "fontSize", out v)) return 0;
  if (float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f) && !float.IsNaN(f) && !float.IsInfinity(f) && f > 0) return f;
  return 0;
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

static string Num(double v) {
  if (v >= 1e6) return (v / 1e6).ToString("0.##") + "M";
  if (v >= 1e4) return (v / 1e3).ToString("0.#") + "k";
  return v == Math.Floor(v) ? v.ToString("0") : v.ToString("0.##");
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
  _head.Add(_pause ? Ver + "  PAUSED" : Ver);
  if (_prod.Length > 0) _head.Add(_prod.StartsWith("No ") || _prod == "paused" || _prod.StartsWith("assembler ") ? _prod : "Assembler  " + _prod);
  SplitAdd(_head, _ref);
  SplitAdd(_head, _fuel);
  // drop a trailing empty header line if fuel/ref ended with a newline
  while (_head.Count > 1 && _head[_head.Count - 1].Length == 0) _head.RemoveAt(_head.Count - 1);
  if (_t.Count == 0) { _body.Add("No targets. Edit Custom Data:"); _body.Add("remove # before Type/Sub=amount"); }
  foreach (var t in _t) _body.Add(ItemLine(t.Type, t.Sub, t.Have, t.Target, t.Queued, t.Tried, t.Ok, _clash));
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
