// =====================================================================
//  ZIM Ship v2.3 - Zipper Inventory Manager (Zipper & co.)
//  Le VITAL et le COMBAT d'une grille : energie, reacteurs, O2/H2, glace,
//  armes, partage entre ZIM Ship allies.     Doc complete : LISEZMOI.md
// ---------------------------------------------------------------------
//  ZIM Ship marche seul (petit vaisseau) ou avec ZIM Master (base,
//  vaisseau-mere) : ZIM Master en DEPEND et ne touche jamais au vital.
//  INSTALLATION : coller dans un PB, Verifier, Executer. Reglages ecrits
//  dans la Custom Data de ce bloc. LANGUES : FR / EN ([General] Language)
//  Ne gere QUE sa propre grille (meme proprietaire ou faction).
//
//  PARTAGE AUTOMATIQUE entre deux grilles ZIM Ship reliees ([Sharing]) :
//   - O2/H2 : la grille en manque (sous NeedBelowPercent) passe ses propres
//     reservoirs en "Stockpile" tant qu'un allie est au-dessus de sa reserve
//     (30 %) ; arret a FillToPercent, au desamarrage, en combat, ou si l'allie
//     descend. Un reservoir par gaz reste toujours hors Stockpile (propulseurs,
//     moteurs H2, events continuent d'etre alimentes).
//   - glace : le donneur remplit les generateurs de l'allie (garde IceReserve).
//   - uranium / munitions : seulement a la main, argument "give".
//  BOUTEILLES O2/H2 ([Bottles]) : avec un Ship sur la grille, c'est lui (pas
//   le Master) qui les gere. Celles des cargos et des sorties d'assembleurs
//   vont dans un reservoir du bon gaz, sinon un generateur (place gardee pour
//   la glace), remplissage auto active ; une fois pleines, elles partent vers
//   un conteneur Bouteilles. Le niveau d'une bouteille n'est pas lisible par
//   script : "pleine" = FillSeconds dans un bloc capable de la remplir
//   (reservoir avec du gaz, generateur allume avec de la glace).
//  PARTAGE EQUITABLE : si le stock manque, chaque reacteur / generateur /
//  arme recoit sa part ; reequilibrage actif toutes les 30 s.
//
//  BLOCS : Locked (jamais touche)  Hidden (pas compte)  !manual  !backup
//  ECRANS : ZIM-ship  ZIM-power  ZIM-ship-debug   (+ ZIM-info / ZIM-log
//   si aucun ZIM Master sur la grille). Cockpit : etiquette + "@1".
//  CUSTOM DATA : [General] [Performance] [Priorities] [Power] [Reactors]
//   [Generators] [Bottles] [Weapons] [Supply] [Sharing] [Request] [Link] [Screens] [Debug]
//   [Request] : objets que le Master d'une base doit fournir, ex. Uranium=50
//   RESERVE VITALE : amarre a une base, le Ship demande en plus de quoi
//   remplir une fois ses reacteurs, generateurs et armes : le Master ne vide
//   donc jamais son carburant, sa glace ni ses munitions ([Supply]).
//  COMBAT : une tourelle a une cible OU une arme a consomme des munitions
//   (vanilla, WeaponCore, tourelles personnalisees).
//  ARGUMENTS : pause | resume | scan | reset | combat | request |
//   give <objet> <quantite> [grille] | dump | dump clear
// =====================================================================
const string SCRIPT = "S", VERSION = "2.3", DBG_LCD = "ZIM-ship-debug", ICE = "MyObjectBuilder_Ore/Ice";
const int NT = 3, T_VITAL = 0, T_COMBAT = 1, T_SCR = 2, DEF_BUDGET = 6000;
const double DEF_MAXMS = 0.3;
readonly string[] TIER_NAME = { "vital", "combat", "ecrans", "scan" };
readonly string[] LANG_CODES = { "EN", "FR" }, LANG_PB = { "", "Bloc " };
double vitalSec = 2, combatIdleSec = 15, combatHoldSec = 30, o2WarnPct = 20, h2WarnPct = 10, lastTargetAt = -1e9;
bool powOn = true, manageBackup = false, reaOn = true, genOn = true, weapOn = true, fairOn = true, shareOn = true, backupState = false, powerReady = false;
double backupOnPct = 25, backupOffPct = 80, fuelLarge = 100, fuelSmall = 25, iceAmount = 500, ammoPer = 20, rebalSec = 30;
double o2Res = 30, h2Res = 30, iceRes = 1000, o2Need = 50, h2Need = 50, fillTo = 90;
int topCons = 8, iceNeed = 0, reqSeq = 0;
double o2Pct = -1, h2Pct = -1, nextCount = 0, nextRb = 0, nextRbW = 0, nextIce = 0, nextStat = 0, nextReq = 0;
string reqStr = "", reqSent = null, ackStr = "", myName = "";
long reqTo = 0, connSig = -1;
double[] scrDue = new double[2], scrRef = { 5, 10 };
bool[] stk = new bool[3];
HashSet<long> stockIds = new HashSet<long>(), srcIds = new HashSet<long>();
Peer master = null;                           // Master actif d'une autre grille (pour [Request])
bool keepVital = true, keepOne = true, stopCombat = true;
double vitalFactor = 1, powSec = 8, nextPow = 0;
Dictionary<string, int> userReq = new Dictionary<string, int>();
Dictionary<string, double> vReact = new Dictionary<string, double>(), vGen = new Dictionary<string, double>(), vAmmo = new Dictionary<string, double>();
Dictionary<long, double> wVol = new Dictionary<long, double>();
double fuelSec = 6, nextFuel = 0, nextBottle = 0, fillSec = 20;
bool refillOn = true;
List<IMyTerminalBlock> bCont = new List<IMyTerminalBlock>();
List<IMyTerminalBlock> asmOut = new List<IMyTerminalBlock>();
Dictionary<long, double> bIn = new Dictionary<long, double>(), bOk = new Dictionary<long, double>();
readonly string[] kwBottles = { "Bottles", "Bouteilles", "Flaschen", "Botellas", "Bombole", "Garrafas", "Butle", "Баллоны" };
const int TG_MANUAL = 1, TG_LOCKED = 2, TG_HIDDEN = 4, TG_BACKUP = 8;
class BC { public string n, dn; public int t; public bool sk, el; public Sandbox.Game.EntityComponents.MyResourceSinkComponent s; }
Dictionary<long, BC> bcC = new Dictionary<long, BC>(), bcP = new Dictionary<long, BC>();
BC Info(IMyTerminalBlock b)
{
BC c;
long id = b.EntityId;
if (!bcC.TryGetValue(id, out c)) { if (!bcP.TryGetValue(id, out c)) c = new BC(); bcC[id] = c; }
string n = b.CustomName;
if (c.n != n)
{
c.n = n;
c.t = (Has(n, kwManual) ? TG_MANUAL : 0) | (Has(n, kwLocked) ? TG_LOCKED : 0) | (Has(n, kwHidden) ? TG_HIDDEN : 0) | (Has(n, kwBackup) ? TG_BACKUP : 0);
}
if (!c.sk)
{
c.sk = true;
if (b.Components.TryGet<Sandbox.Game.EntityComponents.MyResourceSinkComponent>(out c.s))
foreach (var r in c.s.AcceptedResources) if (r.SubtypeName == "Electricity") c.el = true;
if (c.el) c.dn = b.DefinitionDisplayNameText;
}
return c;
}
List<IMyTextSurface> sShip = new List<IMyTextSurface>(), sPow = new List<IMyTextSurface>(), sInfo = new List<IMyTextSurface>(), sLog = new List<IMyTextSurface>();
List<IMyTerminalBlock> tmpBlocks = new List<IMyTerminalBlock>(), counted = new List<IMyTerminalBlock>(), sources = new List<IMyTerminalBlock>(),
weapons = new List<IMyTerminalBlock>(), reactors = new List<IMyTerminalBlock>(), gens = new List<IMyTerminalBlock>();
List<IMyLargeTurretBase> turrets = new List<IMyLargeTurretBase>();
List<IMyShipConnector> conns = new List<IMyShipConnector>();
List<IMyGasTank> o2T = new List<IMyGasTank>(), h2T = new List<IMyGasTank>();
List<IMyBatteryBlock> powBat = new List<IMyBatteryBlock>();
List<IMyPowerProducer> powProd = new List<IMyPowerProducer>(), backups = new List<IMyPowerProducer>();
List<Sandbox.Game.EntityComponents.MyResourceSinkComponent> powSink = new List<Sandbox.Game.EntityComponents.MyResourceSinkComponent>();
List<IMyTerminalBlock> powSinkBlk = new List<IMyTerminalBlock>();
List<string> powSinkName = new List<string>(), powProdName = new List<string>();
List<MyInventoryItem> itmp = new List<MyInventoryItem>(), itmp2 = new List<MyInventoryItem>();
Dictionary<string, double> totals = new Dictionary<string, double>(), totalsNew = new Dictionary<string, double>(),
srcTot = new Dictionary<string, double>(), srcNew = new Dictionary<string, double>();
Dictionary<string, string> fuelOf = new Dictionary<string, string>();
Dictionary<string, double[]> prodG = new Dictionary<string, double[]>(), consG = new Dictionary<string, double[]>();
MyDefinitionId elecId;
double pNow, pMax, pBaseMax, cNow, batSt, batMax, batIn, batOut;
int batN;
readonly string[] kwLocked = { "Locked", "Verrouillé", "Verrouille", "Gesperrt", "Bloqueado", "Bloccato", "Zablokowany", "Заблокирован" };
readonly string[] kwHidden = { "Hidden", "Caché", "Cache", "Versteckt", "Oculto", "Nascosto", "Ukryty", "Скрыт" };
readonly string[] kwManual = { "!manual", "!manuel", "!manuale", "!ręczny", "!вручную" };
readonly string[] kwBackup = { "!backup", "!secours", "!reserve", "!notstrom", "!respaldo", "!riserva", "!reserva", "!rezerwa", "!резерв" };
readonly string[] lcdShip = { "ZIM-ship" }, lcdPower = { "ZIM-power", "ZIM-energie", "ZIM-energy", "ZIM-energia" },
lcdInfo = { "ZIM-info", "BIM-info" }, lcdLog = { "ZIM-log", "ZIM-journal", "BIM-log", "BIM-journal" };
const string T_ORE = "MyObjectBuilder_Ore", T_INGOT = "MyObjectBuilder_Ingot", T_COMP = "MyObjectBuilder_Component",
T_AMMO = "MyObjectBuilder_AmmoMagazine", T_OXY = "MyObjectBuilder_OxygenContainerObject", T_GAS = "MyObjectBuilder_GasContainerObject";
int budget = DEF_BUDGET, lang = 0, degLevel = 0, tick = 0, peakInstr = 0, cycles = 0, wait = 0;
double rescanSec = 60, clock = 0, lastScanAt = -1e9, avgMs = 0, maxAvgMs = DEF_MAXMS;
bool needScan = true, infoDirty = true, storeDirty = false, paused = false, sleepOn = true, combat = false, standby = false, langAuto = false;
int autoLang = -1;
string step = "-", echoCache = "";
Dictionary<string, string[]> TR = new Dictionary<string, string[]>();
string L(string k)
{
string[] v;
if (!TR.TryGetValue(k, out v)) return k;
return lang < v.Length && v[lang].Length > 0 ? v[lang] : v[0];
}
bool Over() { return Runtime.CurrentInstructionCount > budget; }
bool Gone(IMyTerminalBlock b) { if (b == null || b.Closed) { needScan = true; return true; } return false; }
bool Owned(IMyTerminalBlock b)
{
if (b.OwnerId == 0 || b.OwnerId == Me.OwnerId) return true;
string f = Me.GetOwnerFactionTag();
return f != "" && b.GetOwnerFactionTag() == f;
}
bool Has(string name, string[] kws)
{
foreach (var k in kws) if (name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) return true;
return false;
}
string Key(MyItemType t) { return t.TypeId + "/" + t.SubtypeId; }
string Sub(string key) { int i = key.IndexOf('/'); return i < 0 ? key : key.Substring(i + 1); }
string Short(string key) { return key.Replace("MyObjectBuilder_", ""); }
MyItemType Type(string key) { int i = key.IndexOf('/'); return new MyItemType(key.Substring(0, i), key.Substring(i + 1)); }
string Pad(string s, int n) { return s.Length > n - 1 ? s.Substring(0, n - 1) + " " : s.PadRight(n); }
bool Whole(MyItemType t) { return t.TypeId != T_ORE && t.TypeId != T_INGOT; }
int I(string s) { int v; return int.TryParse(s, out v) ? v : 0; }
string F(string[] p, int i) { return i < p.Length ? p[i] : ""; }
string Clean(string s) { return s.Replace('|', '/').Replace(';', ',').Replace('=', '-'); }
MyIni ini = new MyIni();
bool cfgDirty, cfgOk;
string lastCfg, cfgErrMsg;
string S(string sec, string key, string def)
{
if (!ini.ContainsKey(sec, key)) { ini.Set(sec, key, def); cfgDirty = true; return def; }
return ini.Get(sec, key).ToString(def);
}
bool B(string sec, string key, bool def) { return S(sec, key, def ? "true" : "false").Trim().ToLower() == "true"; }
double D(string sec, string key, double def)
{
double v;
return double.TryParse(S(sec, key, def.ToString()).Trim(), out v) ? v : def;
}
int DetectLang()
{
string n = Me.DefinitionDisplayNameText;
for (int i = LANG_PB.Length - 1; i > 0; i--) if (n.StartsWith(LANG_PB[i], StringComparison.OrdinalIgnoreCase)) return i;
return 0;
}
bool LoadConfig()
{
string cd = Me.CustomData;
if (cfgOk && cd == lastCfg) return false;
lastCfg = cd; cfgOk = true; infoDirty = true;
MyIniParseResult res;
if (!ini.TryParse(cd, out res)) { cfgErrMsg = L("cfgErr") + res.ToString(); return true; }
cfgErrMsg = null; cfgDirty = false;
string lg = S("General", "Language", "AUTO").Trim().ToUpper();
langAuto = lg == "AUTO" || lg.Length == 0;
if (langAuto && autoLang < 0) autoLang = DetectLang();
lang = langAuto ? autoLang : Math.Max(0, Array.IndexOf(LANG_CODES, lg));
budget = Math.Max(2000, Math.Min(40000, (int)D("Performance", "InstructionBudget", DEF_BUDGET)));
rescanSec = Math.Max(5, D("Performance", "RescanEverySeconds", 60));
maxAvgMs = Math.Max(0.05, D("Priorities", "MaxAvgMs", DEF_MAXMS));
sleepOn = B("Priorities", "Sleep", true);
linkOn = B("Link", "Enabled", true);
string tg = S("Link", "Tag", "ZIM").Trim();
if (tg.Length == 0) tg = "ZIM";
if (tg != tag || bl == null) { if (bl != null) IGC.DisableBroadcastListener(bl); tag = tg; bl = IGC.RegisterBroadcastListener(tag); }
linkTimeout = Math.Max(15, D("Link", "LinkTimeoutSeconds", 35));
annSec = Math.Max(3, D("Link", "AnnounceSeconds", 10));
cols = Math.Max(20, Math.Min(80, (int)D("Screens", "Columns", 42)));
font = S("Screens", "Font", "White").Trim();
if (font.Length == 0) font = "White";
dbgOn = B("Debug", "Enabled", false);
ReadConfig();
for (int i = 0; i < NT; i++) due[i] = Math.Min(due[i], clock + Interval(i));
if (cfgDirty) { Me.CustomData = ini.ToString(); lastCfg = Me.CustomData; }
ClearScr();
return true;
}
IEnumerator<bool>[] run = new IEnumerator<bool>[NT + 1];
double[] due = new double[NT];
int cur = -1;
bool noPre = false;
HashSet<string>[] wb = new HashSet<string>[NT + 2];
List<string>[] wp = new List<string>[NT + 2];
List<string> warnShown = new List<string>();
void InitSched()
{
for (int i = 0; i < NT + 2; i++) { wb[i] = new HashSet<string>(); wp[i] = new List<string>(); }
for (int i = 0; i <= NT; i++) mst[i] = new Dictionary<string, double[]>();
}
void Schedule()
{
int t = -1;
if (noPre && cur >= 0 && run[cur] != null) t = cur;
else if (run[NT] != null) t = NT;
else if (needScan) { AbortAll(); t = NT; }
else
{
for (int i = 0; i < NT; i++) if (run[i] != null || clock >= due[i]) { t = i; break; }
if (t < 0) { cur = -1; step = "-"; return; }
}
if (run[t] == null) { wb[t].Clear(); run[t] = (t == NT ? ScanAll() : Tier(t)).GetEnumerator(); }
cur = t;
if (!run[t].MoveNext()) { run[t].Dispose(); run[t] = null; Done(t); }
}
void AbortAll()
{
for (int i = 0; i <= NT; i++) if (run[i] != null) { run[i].Dispose(); run[i] = null; }
noPre = false; cur = -1;
}
void Done(int t)
{
if (t < NT) due[t] = clock + Interval(t);
Publish(t);
cur = -1;
if (storeDirty) { Storage = StorageString(); storeDirty = false; }
}
void Publish(int t)
{
var p = wp[t];
bool ch = p.Count != wb[t].Count;
if (!ch) foreach (var w in p) if (!wb[t].Contains(w)) { ch = true; break; }
if (ch) { p.Clear(); p.AddRange(wb[t]); infoDirty = true; }
warnShown = Warnings(-1);
}
void Warn(string w) { wb[cur >= 0 ? cur : NT + 1].Add(w); }
void WarnL(string w) { wb[NT + 1].Add(w); }
List<string> Warnings(int live)
{
var l = new List<string>();
if (cfgErrMsg != null) l.Add(cfgErrMsg);
for (int i = 0; i < wp.Length; i++)
foreach (var w in (i == live ? (IEnumerable<string>)wb[i] : wp[i])) if (!l.Contains(w)) l.Add(w);
return l;
}
void UpdateDegraded()
{
int up = avgMs > 2 * maxAvgMs ? 2 : avgMs > maxAvgMs ? 1 : 0;
int down = avgMs < 0.8 * maxAvgMs ? 0 : avgMs < 1.6 * maxAvgMs ? 1 : 2;
int lvl = degLevel;
if (up > lvl) lvl = up; else if (down < lvl) lvl = down;
if (lvl == degLevel) return;
if (degLevel == 0) { Log(L("degOn") + avgMs.ToString("0.00") + " ms", cWarn); Dbg("EVT", "-", "perf", "", "", "degraded on"); }
else if (lvl == 0) { Log(L("degOff"), cOk); Dbg("EVT", "-", "perf", "", "", "degraded off"); }
degLevel = lvl; infoDirty = true;
}
void SetFreq(bool awake)
{
bool busy = awake || needScan || !sleepOn || cur >= 0;
for (int i = 0; i <= NT; i++) if (run[i] != null) busy = true;
double nx = 1e9;
for (int i = 0; i < NT; i++) nx = Math.Min(nx, due[i] - clock);
var f = busy || nx < 1.8 ? UpdateFrequency.Update10 : UpdateFrequency.Update100;
if (Runtime.UpdateFrequency != f) Runtime.UpdateFrequency = f;
}
Dictionary<string, double[]>[] mst = new Dictionary<string, double[]>[NT + 1];
IEnumerable<bool> M(string n, IEnumerable<bool> e)
{
step = n;
if (!dbgOn) { foreach (var x in e) yield return x; yield break; }
var d = mst[cur < 0 ? NT : cur];
double[] st;
if (!d.TryGetValue(n, out st)) { st = new double[2]; d[n] = st; }
st[0] = 0; st[1] = 0;
using (var en = e.GetEnumerator())
while (true)
{
int i0 = Runtime.CurrentInstructionCount;
long t0 = DateTime.UtcNow.Ticks;
bool more = en.MoveNext();
st[0] += (DateTime.UtcNow.Ticks - t0) / 10000.0;
st[1] += Runtime.CurrentInstructionCount - i0;
if (!more) break;
yield return true;
}
}
List<string> logLines = new List<string>();
List<Color> logCols = new List<Color>();
void Log(string s, Color c)
{
logLines.Insert(0, DateTime.Now.ToString("HH:mm:ss") + " " + s);
logCols.Insert(0, c);
if (logLines.Count > 30) { logLines.RemoveAt(30); logCols.RemoveAt(30); }
}
const string DBG_HEAD = "heure;script;evt;tier;module;ms;instr;blocs;transferts;avgMs;degrade;combat;veille;igc_in;igc_out;erreurs;texte";
const string DBG_MARK = "\n---\n### ZIM-debug ###";
bool dbgOn = false;
List<string> dbg = new List<string>();
int transfers = 0, errors = 0, igcIn = 0, igcOut = 0, blockCount = 0;
void Dbg(string evt, string tier, string mod, string ms, string ins, string txt)
{
if (!dbgOn) return;
dbg.Add(string.Join(";", DateTime.Now.ToString("HH:mm:ss"), SCRIPT, evt, tier, mod, ms, ins, blockCount.ToString(), transfers.ToString(),
avgMs.ToString("0.000"), degLevel.ToString(), combat ? "1" : "0", standby ? "1" : "0", igcIn.ToString(), igcOut.ToString(), errors.ToString(), txt.Replace(';', ',')));
if (dbg.Count > 100) dbg.RemoveAt(0);
storeDirty = true;
}
void DbgCycle(int t)
{
if (dbgOn) foreach (var kv in mst[t]) Dbg("CYCLE", TIER_NAME[t], kv.Key, kv.Value[0].ToString("0.000"), ((int)kv.Value[1]).ToString(), "");
mst[t].Clear();
}
void Dump(bool clear)
{
if (clear) { dbg.Clear(); storeDirty = true; return; }
var sb = new StringBuilder(DBG_HEAD).Append('\n');
foreach (var l in dbg) sb.Append(l).Append('\n');
var ps = new List<IMyTextPanel>();
GridTerminalSystem.GetBlocksOfType<IMyTextPanel>(ps, b => b.IsSameConstructAs(Me) && b.CustomName.Contains(DBG_LCD));
if (ps.Count > 0) { foreach (var p in ps) { p.ContentType = ContentType.TEXT_AND_IMAGE; p.WriteText(sb.ToString()); } return; }
string cd = Me.CustomData;
int i = cd.IndexOf(DBG_MARK);
if (i >= 0) cd = cd.Substring(0, i);
Me.CustomData = cd.TrimEnd('\n') + DBG_MARK + "\n" + sb.ToString();
}
class Peer
{
public long adr, pb;
public char role = '?';
public bool stat, active, forced, combat, share, alive, noSort = false, noZim = false, ownM = false;
public int blocks, pw = -1, bat = -1, o2 = -1, h2 = -1, o2r = 30, h2r = 30, iceNeed, warns, seq = -1;
public string name = "?", warn1 = "", reqRaw = "", ack = "";
public double seen, ackAt = -1e9;
public IMyTerminalBlock blk;
public Dictionary<string, double> req = new Dictionary<string, double>(), have = new Dictionary<string, double>(),
haveNew = new Dictionary<string, double>(), excess = new Dictionary<string, double>();
public List<string[]> rq = new List<string[]>();
public List<IMyTerminalBlock> cargo = new List<IMyTerminalBlock>();
}
Dictionary<long, Peer> peers = new Dictionary<long, Peer>();
List<long> deadPeers = new List<long>();
IMyBroadcastListener bl;
string tag = "";
bool linkOn = true;
double linkTimeout = 35, annSec = 10, nextAnn = 0, nextChk = 0;
void Bc(string s) { if (!linkOn) return; IGC.SendBroadcastMessage(tag, "ZIM|1|" + s, TransmissionDistance.ConnectedConstructs); igcOut++; }
void Uc(long a, string s) { if (!linkOn) return; if (IGC.SendUnicastMessage(a, tag, "ZIM|1|" + s)) igcOut++; }
void Igc()
{
if (bl == null) return;
while (bl.HasPendingMessage) Rx(bl.AcceptMessage());
var u = IGC.UnicastListener;
while (u.HasPendingMessage) Rx(u.AcceptMessage());
}
void Rx(MyIGCMessage m)
{
var s = m.Data as string;
if (!linkOn || s == null || m.Source == IGC.Me) return;
var p = s.Split('|');
if (p.Length < 4 || p[0] != "ZIM") return;
if (p[1] != "1") { WarnL(L("badProto") + p[1]); return; }
igcIn++;
Peer pe;
if (!peers.TryGetValue(m.Source, out pe))
{
if (p[2] != "HELLO") return;
long id; long.TryParse(F(p, 4), out id);
var b = GridTerminalSystem.GetBlockWithId(id) as IMyTerminalBlock;
string ft = Me.GetOwnerFactionTag();
if (b == null || (b.OwnerId != Me.OwnerId && (ft == "" || b.GetOwnerFactionTag() != ft))) return;   // ZIM d'un autre joueur : ignore
pe = new Peer(); pe.adr = m.Source; pe.pb = id; pe.blk = b;
peers[m.Source] = pe;
pe.alive = true;
Log(L("peerNew") + Clean(F(p, 7)) + " (" + F(p, 3) + ")", cInfo);
Dbg("EVT", "-", "link", "", "", "peer+ " + F(p, 7));
PeerChanged();
}
pe.seen = clock;
switch (p[2])
{
case "HELLO":
pe.role = F(p, 3).Length > 0 ? F(p, 3)[0] : '?'; pe.stat = F(p, 5) == "1"; pe.blocks = I(F(p, 6)); pe.name = F(p, 7);
bool act = F(p, 8) == "1", fo = F(p, 9) == "1";
if (act != pe.active || fo != pe.forced) { pe.active = act; pe.forced = fo; PeerChanged(); }
break;
case "STATUS":
pe.pw = I(F(p, 3)); pe.bat = I(F(p, 4)); pe.o2 = I(F(p, 5)); pe.h2 = I(F(p, 6)); pe.combat = F(p, 7) == "1";
pe.share = F(p, 8) == "1"; pe.o2r = I(F(p, 9)); pe.h2r = I(F(p, 10)); pe.iceNeed = I(F(p, 11)); pe.warns = I(F(p, 12)); pe.warn1 = F(p, 13);
break;
default: OnMsg(pe, p); break;
}
}
void PeerCheck()
{
if (clock < nextChk) return;
nextChk = clock + 2;
deadPeers.Clear();
foreach (var kv in peers)
{
var p = kv.Value;
if (clock - p.seen > linkTimeout || p.blk == null || p.blk.Closed || GridTerminalSystem.GetBlockWithId(p.pb) == null) deadPeers.Add(kv.Key);
}
foreach (var k in deadPeers)
{
var p = peers[k];
peers.Remove(k);
Log(L("peerLost") + p.name, cWarn);
Dbg("EVT", "-", "link", "", "", "peer- " + p.name);
PeerChanged();
}
}
bool OnMyConstruct(Peer p) { return p.blk != null && p.blk.IsSameConstructAs(Me); }
Color cBg = new Color(4, 9, 16), cHead = new Color(0, 95, 170), cTitle = new Color(255, 255, 255), cText = new Color(205, 215, 225),
cDim = new Color(115, 125, 140), cOk = new Color(70, 220, 95), cWarn = new Color(255, 190, 0), cBad = new Color(255, 70, 60),
cInfo = new Color(80, 190, 255), cBarBg = new Color(35, 42, 55);
int cols = 42;
string font = "White";
Dictionary<IMyTextSurface, string> lastSig = new Dictionary<IMyTextSurface, string>();
Dictionary<IMyTextSurface, float[]> geom = new Dictionary<IMyTextSurface, float[]>();
void ClearScr() { lastSig.Clear(); geom.Clear(); }
StringBuilder sig = new StringBuilder(), msb = new StringBuilder(), esb = new StringBuilder();
class Ln { public string t = "", r = "", m = "", t2 = ""; public Color c, rc, bc, mc = Color.Gray; public float bar = -1f, mx = 0.72f; public bool head; }
List<Ln> lns = new List<Ln>();
Ln A(string t, Color c) { return A(t, c, "", c, -1f, c); }
Ln A(string t, Color c, string r, Color rc) { return A(t, c, r, rc, -1f, c); }
Ln A(string t, Color c, string r, Color rc, float bar, Color bc)
{
var x = new Ln();
x.t = t; x.c = c; x.r = r; x.rc = rc; x.bar = bar; x.bc = bc;
lns.Add(x);
return x;
}
void Head(string t) { var x = A(" " + t, cTitle); x.head = true; }
void Sub2(string t) { A(t, cInfo); }
Color FillCol(double f) { return f < 0.6 ? cOk : f < 0.85 ? cWarn : cBad; }
Color ChargeCol(double f) { return f > 0.5 ? cOk : f > 0.2 ? cWarn : cBad; }
void Bar(string label, double f, bool charge)
{
int half = (int)(cols * 0.45);
if (f < 0) { A(Pad(label, half), cText, "-", cDim); return; }
var c = charge ? ChargeCol(f) : FillCol(f);
A(Pad(label, half), cText, Math.Round(f * 100) + "%", c, (float)f, c);
}
int Rows(IMyTextSurface s) { return (int)Geo(s)[8]; }
float[] Geo(IMyTextSurface s)
{
float[] gm;
if (!geom.TryGetValue(s, out gm))
{
var r0 = new RectangleF((s.TextureSize - s.SurfaceSize) / 2f, s.SurfaceSize);
float p0 = Math.Max(4f, r0.Width * 0.02f), w0 = r0.Width - p0 * 2;
msb.Clear(); msb.Append("abcdefghijklmnopqrstuvwxyzABCDEFGHIJ0123456789");
Vector2 one = s.MeasureStringInPixels(msb, font, 1f);
one.X /= msb.Length;
if (one.X <= 0 || one.Y <= 0) one = new Vector2(17f, 30f);
float s0 = Math.Max(0.25f, Math.Min(1.5f, w0 / (one.X * cols))), l0 = one.Y * s0;
gm = new float[] { r0.X, r0.Y, r0.Width, r0.Height, p0, w0, s0, l0, Math.Max(1, (int)((r0.Height - p0 * 2) / l0)) };
geom[s] = gm;
}
return gm;
}
int Draw(IMyTextSurface s, int start)
{
float[] gm = Geo(s);
var vp = new RectangleF(gm[0], gm[1], gm[2], gm[3]);
float pad = gm[4], w = gm[5], sc = gm[6], lh = gm[7];
int rows = (int)gm[8];
int count = Math.Max(0, Math.Min(rows, lns.Count - start));
sig.Clear();
for (int i = start; i < start + count; i++)
{
var l = lns[i];
sig.Append(l.t).Append('|').Append(l.m).Append('|').Append(l.r).Append('|').Append(l.c.PackedValue)
.Append('|').Append(l.rc.PackedValue).Append('|').Append(l.mc.PackedValue).Append('|').Append((int)(l.bar * 100)).Append('|').Append(l.t2).Append('|').Append(l.mx).Append('\n');
}
string sg = sig.ToString(), old;
if (lastSig.TryGetValue(s, out old) && old == sg) return count;
lastSig[s] = sg;
s.ContentType = ContentType.SCRIPT;
s.Script = "";
s.ScriptBackgroundColor = cBg;
var f = s.DrawFrame();
if (cycles % 2 == 0) Rect(ref f, vp.X + 1, vp.Y + 1, 1, 1, Color.Transparent);
int n = 0;
for (int i = start; i < lns.Count && n < rows; i++, n++)
{
var ln = lns[i];
float y = vp.Y + pad + n * lh;
float cy = y + lh / 2f;
if (ln.head) Rect(ref f, vp.X + vp.Width / 2f, cy, vp.Width, lh * 0.95f, cHead);
if (ln.bar >= 0)
{
float bx = vp.X + pad + w * 0.45f, bw = w * 0.25f, bh = lh * 0.55f;
Rect(ref f, bx + bw / 2f, cy, bw, bh, cBarBg);
float fw = bw * Math.Max(0f, Math.Min(1f, ln.bar));
if (fw > 0.5f) Rect(ref f, bx + fw / 2f, cy, fw, bh, ln.bc);
}
if (ln.t.Length > 0) Txt(ref f, ln.t, vp.X + pad, y, ln.c, sc, TextAlignment.LEFT);
if (ln.m.Length > 0) Txt(ref f, ln.m, vp.X + pad + w * ln.mx, y, ln.mc, sc, TextAlignment.RIGHT);
if (ln.t2.Length > 0) Txt(ref f, ln.t2, vp.X + pad + w * 0.52f, y, ln.c, sc, TextAlignment.LEFT);
if (ln.r.Length > 0) Txt(ref f, ln.r, vp.X + pad + w, y, ln.rc, sc, TextAlignment.RIGHT);
}
f.Dispose();
return n;
}
void Rect(ref MySpriteDrawFrame f, float cx, float cy, float w, float h, Color c)
{
var sp = MySprite.CreateSprite("SquareSimple", new Vector2(cx, cy), new Vector2(w, h));
sp.Color = c;
f.Add(sp);
}
void Txt(ref MySpriteDrawFrame f, string t, float x, float y, Color c, float sc, TextAlignment al)
{
var sp = MySprite.CreateText(t, font, c, sc, al);
sp.Position = new Vector2(x, y);
f.Add(sp);
}
List<IMyTextSurface> Surfaces(string[] tags, bool allowProviders)
{
var res = new List<IMyTextSurface>();
var l = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType<IMyTextSurfaceProvider>(l, b => b.IsSameConstructAs(Me) && Has(b.CustomName, tags));
foreach (var b in l)
{
if (b is IMyTextPanel) { res.Add((IMyTextSurface)b); continue; }
if (!allowProviders) continue;
var p = (IMyTextSurfaceProvider)b;
int idx = 0;
int at = b.CustomData.IndexOf('@');
if (at >= 0 && at + 1 < b.CustomData.Length && char.IsDigit(b.CustomData[at + 1])) idx = b.CustomData[at + 1] - '0';
if (idx < p.SurfaceCount) res.Add(p.GetSurface(idx));
}
return res;
}
List<IMyTextPanel> Panels(string[] tags)
{
var l = new List<IMyTextPanel>();
GridTerminalSystem.GetBlocksOfType<IMyTextPanel>(l, b => b.IsSameConstructAs(Me) && Has(b.CustomName, tags));
l.Sort((x, y) => string.Compare(x.CustomName, y.CustomName, StringComparison.Ordinal));
return l;
}
string Num(double v)
{
if (v >= 1000000) return Math.Round(v / 1000000, 2) + "M";
if (v >= 10000) return Math.Round(v / 1000, 1) + "k";
return Math.Floor(v).ToString();
}
public Program()
{
InitSched();
MyDefinitionId.TryParse("MyObjectBuilder_GasProperties/Electricity", out elecId);
foreach (var line in TR_DATA.Split('\n'))
{
var p = line.Split('|');
if (p.Length < 2) continue;
var v = new string[p.Length - 1];
Array.Copy(p, 1, v, 0, v.Length);
TR[p[0]] = v;
}
LoadStorage();
ReleaseAll();
Runtime.UpdateFrequency = UpdateFrequency.Update10;
}
public void Save() { Storage = StorageString(); }
public void Main(string arg, UpdateType upd)
{
if ((upd & (UpdateType.Trigger | UpdateType.Terminal | UpdateType.Script)) != 0 && !string.IsNullOrWhiteSpace(arg)) Command(arg.Trim());
clock += Runtime.TimeSinceLastRun.TotalSeconds;
if (paused) { Igc(); Echo("ZIM Ship " + VERSION + "\n" + L("paused")); return; }
avgMs = avgMs * 0.98 + Runtime.LastRunTimeMs * 0.02;
tick++;
try
{
if (!cfgOk) LoadConfig();
Igc();
PeerCheck();
if (clock >= nextAnn) Announce();
if (clock >= nextStat) SendStatus();
SendReq(false);
if (stockIds.Count > 0 && !Docked()) { ReleaseAll(); Log(L("undock"), cInfo); }
UpdateDegraded();
if (wait > 0) wait--; else Schedule();
}
catch (Exception e)
{
errors++;
Log(L("error") + e.Message, cBad);
Dbg("ERR", cur >= 0 ? TIER_NAME[cur] : "-", step, "", "", e.Message);
AbortAll(); needScan = true; wait = 6;
}
if (infoDirty && due[T_SCR] > clock + 1) due[T_SCR] = clock + 1;
SetFreq(combat || stockIds.Count > 0);
int ic = Runtime.CurrentInstructionCount;
if (ic > peakInstr) peakInstr = ic;
if (tick % 6 == 0) EchoStatus();
Echo(echoCache);
}
void Command(string a0)
{
string a = a0.ToLower();
var w = a0.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
Dbg("CMD", "-", "-", "", "", a);
if (a == "pause") { paused = true; ReleaseAll(); }
else if (a == "resume" || a == "reprendre") paused = false;
else if (a == "scan" || a == "reset")
{
ReleaseAll(); fuelOf.Clear(); needScan = true; cfgOk = false; autoLang = -1; peakInstr = 0;
if (a == "reset") dbg.Clear();
Log(L(a), cInfo);
}
else if (a == "combat") { lastTargetAt = clock; due[T_COMBAT] = clock; }
else if (a == "request") SendReq(true);
else if (w.Length >= 3 && w[0].ToLower() == "give") Give(w);
else if (a == "dump") Dump(false);
else if (a == "dump clear") Dump(true);
Storage = StorageString();
}
void Announce()
{
if (lastScanAt < 0) { nextAnn = clock + 1; return; }
nextAnn = clock + annSec;
wb[NT + 1].Clear();
bool sb = false;
master = null;
foreach (var p in peers.Values)
{
if (p.role == 'S' && OnMyConstruct(p) && p.pb < Me.EntityId) sb = true;   // 2 Ship sur la meme grille : le plus petit n° gagne
if (p.role == 'M' && p.active && !OnMyConstruct(p)) master = p;
}
if (sb != standby)
{
standby = sb; infoDirty = true;
if (sb) ReleaseAll();
Log(sb ? L("standbyS") : "ZIM Ship OK", sb ? cWarn : cOk);
}
myName = Clean(Me.CubeGrid.CustomName);
Bc("HELLO|S|" + Me.EntityId + "|" + (Me.CubeGrid.IsStatic ? 1 : 0) + "|" + blockCount + "|" + myName + "|" + (standby ? 0 : 1) + "|0");
SendStatus();
Publish(NT + 1);
}
int Pc(double f) { return f < 0 ? -1 : (int)Math.Round(f * 100); }
void SendStatus()
{
bool ally = false;
foreach (var p in peers.Values) if (p.role == 'S' && !OnMyConstruct(p)) ally = true;
nextStat = clock + (ally ? 2 : annSec);
if (standby) return;
Bc("STATUS|" + Pc(pMax > 0 ? pNow / pMax : -1) + "|" + Pc(batMax > 0 ? batSt / batMax : -1) + "|" + Pc(o2Pct / 100) + "|" + Pc(h2Pct / 100)
+ "|" + (combat ? 1 : 0) + "|" + (shareOn ? 1 : 0) + "|" + (int)o2Res + "|" + (int)h2Res + "|" + iceNeed + "|" + warnShown.Count
+ "|" + (warnShown.Count > 0 ? Clean(warnShown[0]) : ""));
}
void SendReq(bool force)
{
if (standby || master == null) { reqSent = null; return; }
if (!force && reqStr == "" && reqSent == "") return;
if (!force && reqStr == reqSent && reqTo == master.adr && clock < nextReq) return;
reqSeq++; reqSent = reqStr; reqTo = master.adr; nextReq = clock + 30;
Uc(master.adr, "REQ|" + Me.EntityId + "|" + reqSeq + "|" + reqStr);
}
void PeerChanged() { nextAnn = clock; infoDirty = true; }
void OnMsg(Peer pe, string[] p)
{
if (p[2] == "ACK") { string a = F(p, 4); if (a != ackStr) { ackStr = a; infoDirty = true; } }
else if (p[2] == "GAVE")
{
Log(L("got") + F(p, 5) + " " + Name(F(p, 4)) + " <- " + F(p, 6), cOk);
Dbg("XFER", "-", "give", "", "", "recu " + F(p, 5) + " " + Sub(F(p, 4)) + " <- " + F(p, 6));
}
}
void Gave(Peer p, string key, double mv)
{
Log(L("gave") + Num(mv) + " " + Name(key) + " -> " + p.name, cInfo);
Dbg("XFER", "-", "give", "", "", "donne " + Num(mv) + " " + Sub(key) + " -> " + p.name);
Uc(p.adr, "GAVE|" + Me.EntityId + "|" + key + "|" + Num(mv) + "|" + myName);
}
double Interval(int t)
{
if (t == T_VITAL) return vitalSec;
if (t == T_COMBAT) return combat ? vitalSec : combatIdleSec;
return Math.Max(1, Math.Min(60, Math.Min(scrDue[0], scrDue[1]) - clock));
}
IEnumerable<bool> Tier(int t) { return t == T_VITAL ? TVital() : t == T_COMBAT ? TCombat() : TScreens(); }
IEnumerable<bool> ScanAll()
{
noPre = true;
if (LoadConfig()) yield return true;
foreach (var b in M("scan", Scan())) yield return b;
ScanAux();
lastScanAt = clock; needScan = false;
yield return true;
foreach (var b in M("stocks", Count())) yield return b;
nextCount = clock + 6;
noPre = false;
DbgCycle(NT);
}
IEnumerable<bool> TVital()
{
if (LoadConfig()) yield return true;
if (clock - lastScanAt >= rescanSec) needScan = true;
if (standby) yield break;
CheckCombat();
CheckDock();
Gas();
if (powOn && clock >= nextPow) { nextPow = clock + powSec; foreach (var b in M("energie", Power())) yield return b; }
if (clock >= nextCount) { foreach (var b in M("stocks", Count())) yield return b; nextCount = clock + 6; }
if (clock >= nextFuel)
{
nextFuel = clock + fuelSec;
bool rb = fairOn && clock >= nextRb;
if (rb) nextRb = clock + rebalSec;
if (reaOn) foreach (var b in M("reacteurs", Reactors(rb))) yield return b;
if (genOn) foreach (var b in M("O2/H2", Gens(rb))) yield return b;
}
if (clock >= nextBottle) { nextBottle = clock + 10; foreach (var b in M("bouteilles", Bottles())) yield return b; }
GasShare();
if (shareOn && clock >= nextIce) { nextIce = clock + 10; foreach (var b in M("glace", GiveIce())) yield return b; }
BuildReq();
DbgCycle(T_VITAL);
}
IEnumerable<bool> TCombat()
{
if (standby || !weapOn) yield break;
bool rb = fairOn && clock >= nextRbW;
if (rb) nextRbW = clock + rebalSec;
foreach (var b in M("armes", Weapons(rb))) yield return b;
BuildReq();
DbgCycle(T_COMBAT);
}
void ReadConfig()
{
vitalSec = Math.Max(1, D("Priorities", "VitalSeconds", 2));
combatIdleSec = Math.Max(vitalSec, D("Priorities", "CombatIdleSeconds", 15));
combatHoldSec = Math.Max(0, D("Priorities", "CombatHoldSeconds", 30));
fuelSec = Math.Max(vitalSec, D("Priorities", "FuelSeconds", 6));
o2WarnPct = D("Priorities", "O2WarnPercent", 20);
h2WarnPct = D("Priorities", "H2WarnPercent", 10);
powOn = B("Power", "Enabled", true);
manageBackup = B("Power", "ManageBackup", false);
backupOnPct = D("Power", "BackupOnBelowPercent", 25);
backupOffPct = D("Power", "BackupOffAbovePercent", 80);
topCons = Math.Max(1, (int)D("Power", "TopConsumers", 8));
powSec = Math.Max(2, D("Power", "RefreshSeconds", 8));
reaOn = B("Reactors", "Enabled", true);
fuelLarge = D("Reactors", "FuelLargeGrid", 100);
fuelSmall = D("Reactors", "FuelSmallGrid", 25);
genOn = B("Generators", "Enabled", true);
refillOn = B("Bottles", "Refill", true);
fillSec = Math.Max(5, D("Bottles", "FillSeconds", 20));
iceAmount = D("Generators", "IceAmount", 500);
weapOn = B("Weapons", "Enabled", true);
ammoPer = D("Weapons", "AmmoPerWeapon", 20);
fairOn = B("Supply", "FairShare", true);
rebalSec = Math.Max(10, D("Supply", "RebalanceSeconds", 30));
keepVital = B("Supply", "KeepVitalReserve", true);
vitalFactor = Math.Max(0, D("Supply", "VitalReserveFactor", 1));
shareOn = B("Sharing", "Enabled", true);
o2Res = D("Sharing", "O2ReservePercent", 30);
h2Res = D("Sharing", "H2ReservePercent", 30);
iceRes = D("Sharing", "IceReserve", 1000);
o2Need = D("Sharing", "O2NeedBelowPercent", 50);
h2Need = D("Sharing", "H2NeedBelowPercent", 50);
fillTo = D("Sharing", "FillToPercent", 90);
keepOne = B("Sharing", "KeepOneTank", true);
stopCombat = B("Sharing", "StopInCombat", true);
scrRef[0] = Math.Max(1, D("Screens", "RefreshShip", 5));
scrRef[1] = Math.Max(1, D("Screens", "RefreshPower", 10));
if (!ini.ContainsSection("Request")) { ini.AddSection("Request"); cfgDirty = true; }
var keys = new List<MyIniKey>();
ini.GetKeys("Request", keys);
userReq.Clear();
foreach (var k in keys) { int q = (int)ini.Get(k).ToDouble(0); if (q > 0) userReq[Clean(k.Name.Trim())] = q; }
BuildReq();
}
void BuildReq()
{
var sb = new StringBuilder();
foreach (var kv in userReq) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(';');
if (keepVital && vitalFactor > 0)
{
var all = new Dictionary<string, double>();
var src = new List<Dictionary<string, double>>();
if (reaOn) src.Add(vReact);
if (genOn) src.Add(vGen);
if (weapOn && ammoPer > 0) src.Add(vAmmo);
foreach (var d in src)
foreach (var kv in d) { double v; all.TryGetValue(kv.Key, out v); all[kv.Key] = v + kv.Value; }
foreach (var kv in all)
{
int q = (int)Math.Ceiling(kv.Value * vitalFactor);
if (q > 0) sb.Append(kv.Key).Append('=').Append(q).Append(';');
}
}
reqStr = sb.ToString();
}
IEnumerable<bool> Scan()
{
tmpBlocks.Clear();
GridTerminalSystem.GetBlocks(tmpBlocks);
var sw = bcP; bcP = bcC; bcC = sw; bcC.Clear();
int bc = 0;
counted.Clear(); sources.Clear(); weapons.Clear(); reactors.Clear(); gens.Clear(); turrets.Clear(); conns.Clear(); o2T.Clear(); h2T.Clear();
bCont.Clear(); asmOut.Clear();
powBat.Clear(); powProd.Clear(); powSink.Clear(); powSinkBlk.Clear(); powSinkName.Clear(); powProdName.Clear(); srcIds.Clear(); wVol.Clear();
for (int i = 0; i < tmpBlocks.Count; i++)
{
if (Over()) yield return true;
var b = tmpBlocks[i];
if (b.Closed || !b.IsSameConstructAs(Me)) continue;
bc++;
if (!Owned(b)) continue;
var bi = Info(b);
bool manual = (bi.t & TG_MANUAL) != 0, locked = (bi.t & TG_LOCKED) != 0;
if (b is IMyBatteryBlock) { powBat.Add((IMyBatteryBlock)b); continue; }
if (b is IMyPowerProducer) { powProd.Add((IMyPowerProducer)b); powProdName.Add(ProdGroup(b)); }
var sink = bi.s;
if (bi.el) { powSink.Add(sink); powSinkBlk.Add(b); powSinkName.Add(bi.dn); }
if (b is IMyLargeTurretBase) turrets.Add((IMyLargeTurretBase)b);
if (b is IMyShipConnector) conns.Add((IMyShipConnector)b);
if (b is IMyGasTank) { if (!manual) (GasOf((IMyGasTank)b, sink) == 2 ? h2T : o2T).Add((IMyGasTank)b); continue; }
if (!b.HasInventory) continue;
if ((bi.t & TG_HIDDEN) == 0) counted.Add(b);
if (manual) continue;
if (b is IMyReactor) { if (b.IsFunctional) reactors.Add(b); continue; }
if (b is IMyGasGenerator) { if (b.IsFunctional) gens.Add(b); continue; }
if (b is IMyUserControllableGun || (b is IMyConveyorSorter && !b.BlockDefinition.SubtypeId.Contains("Sorter")))
{
if (!locked && b.IsFunctional) weapons.Add(b);
continue;
}
if (!locked && b is IMyAssembler && b.InventoryCount > 1) asmOut.Add(b);
if (!locked && b is IMyCargoContainer && Has(b.CustomName, kwBottles)) bCont.Add(b);
if (!locked && (b is IMyCargoContainer || b is IMyShipConnector || b is IMyShipDrill || b is IMyCollector)) { sources.Add(b); srcIds.Add(b.EntityId); }
}
blockCount = bc;
tmpBlocks.Clear();
}
int GasOf(IMyGasTank t, Sandbox.Game.EntityComponents.MyResourceSinkComponent s)
{
if (s != null) foreach (var id in s.AcceptedResources) { if (id.SubtypeName == "Hydrogen") return 2; if (id.SubtypeName == "Oxygen") return 1; }
return t.BlockDefinition.SubtypeId.IndexOf("Hydrogen", StringComparison.OrdinalIgnoreCase) >= 0 ? 2 : 1;
}
void ScanAux()
{
sShip = Surfaces(lcdShip, true);
sShip.RemoveAll(s => s is IMyTerminalBlock && ((IMyTerminalBlock)s).CustomName.Contains(DBG_LCD));
sPow = Surfaces(lcdPower, true); sInfo = Surfaces(lcdInfo, true); sLog = Surfaces(lcdLog, true);
ClearScr();
scrDue[0] = scrDue[1] = clock;
connSig = -1; CheckDock();
}
IEnumerable<bool> Count()
{
totalsNew.Clear(); srcNew.Clear();
for (int i = 0; i < counted.Count; i++)
{
if (Over()) yield return true;
var b = counted[i];
if (Gone(b)) continue;
bool src = srcIds.Contains(b.EntityId);
for (int k = 0; k < b.InventoryCount; k++)
{
itmp.Clear(); b.GetInventory(k).GetItems(itmp);
foreach (var it in itmp)
{
string key = Key(it.Type);
double v;
totalsNew.TryGetValue(key, out v); totalsNew[key] = v + (double)it.Amount;
if (src) { srcNew.TryGetValue(key, out v); srcNew[key] = v + (double)it.Amount; }
}
}
}
var t = totals; totals = totalsNew; totalsNew = t;
t = srcTot; srcTot = srcNew; srcNew = t;
}
void CheckCombat()
{
bool tgt = false;
foreach (var tu in turrets) if (!Gone(tu) && tu.IsFunctional && tu.HasTarget) { tgt = true; break; }
foreach (var w in weapons)
{
if (Gone(w)) continue;
var inv = w.GetInventory(0);
if (inv == null) continue;
double v = (double)inv.CurrentVolume, pv;
if (wVol.TryGetValue(w.EntityId, out pv) && v < pv - 0.000001) tgt = true;
wVol[w.EntityId] = v;
}
if (tgt) lastTargetAt = clock;
bool now = tgt || clock - lastTargetAt < combatHoldSec;
if (now == combat) return;
combat = now; infoDirty = true; nextStat = clock;
Log(now ? L("combatOn") : L("combatOff"), now ? cBad : cOk);
Dbg("EVT", "vital", "combat", "", "", now ? "on" : "off");
if (now) due[T_COMBAT] = clock;
}
bool Docked()
{
foreach (var c in conns) if (!c.Closed && c.Status == MyShipConnectorStatus.Connected) return true;
return false;
}
void CheckDock()
{
long s = 0;
foreach (var c in conns)
{
if (Gone(c) || c.Status != MyShipConnectorStatus.Connected) continue;
s += 1000003;
if (c.OtherConnector != null) s ^= c.OtherConnector.EntityId;
}
if (s != connSig && connSig != -1) { nextAnn = clock; nextStat = clock; infoDirty = true; }
connSig = s;
}
double GasPct(List<IMyGasTank> l)
{
double s = 0, c = 0;
foreach (var t in l) { if (Gone(t) || !t.IsFunctional) continue; s += t.FilledRatio * t.Capacity; c += t.Capacity; }
return c > 0 ? s / c * 100 : -1;
}
void Gas()
{
double o = o2Pct, h = h2Pct;
o2Pct = GasPct(o2T); h2Pct = GasPct(h2T);
if (Math.Round(o) != Math.Round(o2Pct) || Math.Round(h) != Math.Round(h2Pct)) infoDirty = true;
if (o2Pct >= 0 && o2Pct < o2WarnPct) Warn(L("lowO2") + Math.Round(o2Pct) + "%");
if (h2Pct >= 0 && h2Pct < h2WarnPct) Warn(L("lowH2") + Math.Round(h2Pct) + "%");
}
IEnumerable<bool> Power()
{
prodG.Clear(); consG.Clear(); backups.Clear();
pNow = 0; pMax = 0; pBaseMax = 0; cNow = 0; batSt = 0; batMax = 0; batIn = 0; batOut = 0; batN = 0;
for (int i = 0; i < powBat.Count; i++)
{
var bb = powBat[i];
if (Gone(bb) || !bb.IsFunctional) continue;
batN++;
batSt += bb.CurrentStoredPower; batMax += bb.MaxStoredPower;
batIn += bb.CurrentInput; batOut += bb.CurrentOutput;
pNow += bb.CurrentOutput; pMax += bb.MaxOutput; pBaseMax += bb.MaxOutput;
}
for (int i = 0; i < powProd.Count; i++)
{
if (Over()) yield return true;
var p = powProd[i];
if (Gone(p) || !p.IsFunctional) continue;
Acc(prodG, powProdName[i], p.CurrentOutput, p.MaxOutput);
pNow += p.CurrentOutput; pMax += p.MaxOutput;
if ((Info(p).t & TG_BACKUP) != 0 && Owned(p)) backups.Add(p);
else pBaseMax += p.MaxOutput;
}
for (int i = 0; i < powSink.Count; i++)
{
if (Over()) yield return true;
if (Gone(powSinkBlk[i])) continue;
double cur = powSink[i].CurrentInputByType(elecId);
if (cur <= 0.000001) continue;
Acc(consG, powSinkName[i], cur, 0);
cNow += cur;
}
powerReady = true;
double batPct = batMax > 0 ? batSt / batMax * 100 : -1;
bool overload = pMax > 0 && pNow >= pMax * 0.97;
if (overload) Warn(L("overload"));
if (batPct >= 0 && batPct < 10 && batOut > batIn) Warn(L("lowBat") + " (" + Math.Round(batPct) + "%)");
if (manageBackup && backups.Count > 0)
{
bool anyOn = false;
foreach (var p in backups) if (p.Enabled) anyOn = true;
backupState = anyOn;
double baseLoad = pNow;
bool baseOverload = pBaseMax > 0 && baseLoad >= pBaseMax * 0.95;
bool turnOn, turnOff;
if (batPct >= 0)
{
turnOn = batPct < backupOnPct || baseOverload;
turnOff = batPct > backupOffPct && !baseOverload;
}
else
{
turnOn = baseOverload;
turnOff = pBaseMax > 0 && baseLoad < pBaseMax * 0.5;
}
bool want = backupState;
if (turnOn) want = true; else if (turnOff) want = false;
if (want != backupState)
{
foreach (var p in backups) p.Enabled = want;
backupState = want;
Log(want ? L("backupOn") : L("backupOff"), want ? cWarn : cOk);
}
}
}
void Acc(Dictionary<string, double[]> d, string k, double cur, double max)
{
double[] v;
if (!d.TryGetValue(k, out v)) { v = new double[3]; d[k] = v; }
v[0] += 1; v[1] += cur; v[2] += max;
}
string ProdGroup(IMyTerminalBlock b)
{
if (b is IMyReactor) return L("reactors");
if (b is IMySolarPanel) return L("solar");
string t = b.BlockDefinition.TypeIdString;
if (t.Contains("WindTurbine")) return L("wind");
if (t.Contains("HydrogenEngine")) return L("h2eng");
return b.DefinitionDisplayNameText;
}
IEnumerable<bool> Feed(List<IMyTerminalBlock> m, List<string> ks, List<double> tg, double top, bool rb, string what)
{
var done = new HashSet<string>();
for (int a = 0; a < m.Count; a++)
{
string key = ks[a];
if (!done.Add(key)) continue;
var t = Type(key);
bool whole = Whole(t);
double avail, need = 0, sumT = 0, sumH = 0, moved = 0;
srcTot.TryGetValue(key, out avail);
var ix = new List<int>();
var hv = new List<double>();
for (int i = a; i < m.Count; i++)
{
if (ks[i] != key || Gone(m[i])) continue;
double h = (double)m[i].GetInventory(0).GetItemAmount(t);
ix.Add(i); hv.Add(h); sumT += tg[i]; sumH += h;
if (h < tg[i] * top) need += tg[i] - h;
}
if (need <= 0 || sumT <= 0) continue;
if (!fairOn || avail >= need)
{
for (int j = 0; j < ix.Count; j++)
{
if (hv[j] < tg[ix[j]] * top) moved += Fill(t, m[ix[j]], tg[ix[j]] - hv[j]);
if (Over()) yield return true;
}
}
else
{
Warn(L("short") + Name(key) + L("fair"));
var goal = new double[ix.Count];
double pool = avail + sumH;
for (int j = 0; j < ix.Count; j++) { goal[j] = tg[ix[j]] * pool / sumT; if (whole) goal[j] = Math.Floor(goal[j]); }
for (int j = 0; j < ix.Count && avail > 0; j++)
if (hv[j] < goal[j] - 0.01) { double g = Fill(t, m[ix[j]], Math.Min(goal[j] - hv[j], avail)); hv[j] += g; avail -= g; moved += g; }
if (rb)
for (int j = 0; j < ix.Count; j++)
{
double ex = hv[j] - goal[j];
if (ex < (whole ? 1 : 0.05 * goal[j] + 0.01)) continue;
for (int q = 0; q < ix.Count && ex > 0.001; q++)
{
if (hv[q] >= goal[q] - 0.01) continue;
double mv = Move(m[ix[j]], m[ix[q]], t, Math.Min(ex, goal[q] - hv[q]));
hv[j] -= mv; hv[q] += mv; ex -= mv;
if (mv > 0) { Log(L("rebal") + Num(mv) + " " + Name(key), cInfo); Dbg("XFER", TIER_NAME[cur], what, "", "", "rebal " + Num(mv) + " " + Sub(key)); }
}
}
}
if (moved > 0) Log(L("loaded") + Num(moved) + " " + Name(key) + " (" + what + ")", cText);
yield return true;
}
}
IEnumerable<bool> Reactors(bool rb)
{
var m = new List<IMyTerminalBlock>(); var k = new List<string>(); var tg = new List<double>();
foreach (var r in reactors)
{
if (Gone(r) || !((IMyFunctionalBlock)r).Enabled) continue;
string sub = r.BlockDefinition.SubtypeId, fuel;
if (!fuelOf.TryGetValue(sub, out fuel))
{
fuel = null;
var inv = r.GetInventory(0);
itmp2.Clear(); inv.GetItems(itmp2);
if (itmp2.Count > 0) fuel = Key(itmp2[0].Type);
else foreach (var kv in srcTot)
{
if (kv.Value <= 0 || kv.Key.StartsWith(T_AMMO) || kv.Key.StartsWith(T_OXY) || kv.Key.StartsWith(T_GAS)) continue;
if (inv.CanItemsBeAdded(1, Type(kv.Key))) { fuel = kv.Key; break; }
}
if (fuel == null) continue;
fuelOf[sub] = fuel;
Log(L("fuel") + r.CustomName + " -> " + Name(fuel), cInfo);
}
m.Add(r); k.Add(fuel); tg.Add(r.CubeGrid.GridSize > 1f ? fuelLarge : fuelSmall);
}
Vital(vReact, k, tg);
return Feed(m, k, tg, 0.9, rb, L("reactors"));
}
IEnumerable<bool> Gens(bool rb)
{
var m = new List<IMyTerminalBlock>(); var k = new List<string>(); var tg = new List<double>();
double need = 0, ice;
foreach (var g in gens)
{
if (Gone(g) || !((IMyFunctionalBlock)g).Enabled) continue;
var inv = g.GetInventory(0);
string key = null;
itmp2.Clear(); inv.GetItems(itmp2);
foreach (var it in itmp2) if (it.Type.TypeId == T_ORE) { key = Key(it.Type); break; }
if (key == null)
{
if (inv.CanItemsBeAdded(1, Type(ICE))) key = ICE;
else foreach (var kv in srcTot) if (kv.Key.StartsWith(T_ORE) && kv.Value > 0 && inv.CanItemsBeAdded(1, Type(kv.Key))) { key = kv.Key; break; }
}
if (key == null) continue;
double h = (double)inv.GetItemAmount(Type(key));
if (key == ICE && h < iceAmount * 0.5) need += iceAmount - h;
m.Add(g); k.Add(key); tg.Add(iceAmount);
}
srcTot.TryGetValue(ICE, out ice);
iceNeed = (int)Math.Max(0, need - ice);
Vital(vGen, k, tg);
return Feed(m, k, tg, 0.5, rb, L("generators"));
}
IEnumerable<bool> Weapons(bool rb)
{
var m = new List<IMyTerminalBlock>(); var k = new List<string>(); var tg = new List<double>();
if (ammoPer <= 0) return Feed(m, k, tg, 1, rb, "");
var ammos = new List<string>();
foreach (var kv in srcTot) if (kv.Key.StartsWith(T_AMMO + "/") && kv.Value > 0) ammos.Add(kv.Key);
ammos.Sort((x, y) => srcTot[y].CompareTo(srcTot[x]));
foreach (var w in weapons)
{
if (Gone(w)) continue;
var inv = w.GetInventory(0);
if (inv == null) continue;
string key = null;
itmp2.Clear(); inv.GetItems(itmp2);
foreach (var it in itmp2) if (it.Type.TypeId == T_AMMO) { key = Key(it.Type); break; }
if (key == null) foreach (var am in ammos) if (inv.CanItemsBeAdded(1, Type(am))) { key = am; break; }
if (key == null) continue;
m.Add(w); k.Add(key); tg.Add(ammoPer);
}
Vital(vAmmo, k, tg);
return Feed(m, k, tg, 1, rb, L("weapons"));
}
void Vital(Dictionary<string, double> d, List<string> k, List<double> tg)
{
d.Clear();
for (int i = 0; i < k.Count; i++) { double v; d.TryGetValue(k[i], out v); d[k[i]] = v + tg[i]; }
}
double Fill(MyItemType t, IMyTerminalBlock b, double amt)
{
var inv = b.GetInventory(0);
double vol = 0;
try { vol = t.GetItemInfo().Volume; } catch { }
if (vol > 0) amt = Math.Min(amt, ((double)inv.MaxVolume - (double)inv.CurrentVolume) / vol);
if (Whole(t)) amt = Math.Floor(amt);
if (amt <= 0) return 0;
double moved = 0;
foreach (var s in sources)
{
if (Gone(s)) continue;
var si = s.GetInventory(0);
if (si == inv || (double)si.GetItemAmount(t) <= 0 || !si.CanTransferItemTo(inv, t)) continue;
itmp2.Clear(); si.GetItems(itmp2);
for (int j = itmp2.Count - 1; j >= 0 && moved < amt - 0.0001; j--)
{
if (itmp2[j].Type != t) continue;
double x = Math.Min(amt - moved, (double)itmp2[j].Amount);
if (Whole(t)) x = Math.Floor(x);
if (x > 0 && si.TransferItemTo(inv, j, null, true, (MyFixedPoint)x)) moved += x;
}
if (moved >= amt - 0.0001) break;
}
if (moved > 0)
{
string k = Key(t); double v;
srcTot.TryGetValue(k, out v); srcTot[k] = Math.Max(0, v - moved);
transfers++;
}
return moved;
}
IEnumerable<bool> Bottles()
{
var ice = Type(ICE);
double iceV = 0.00037;
try { iceV = ice.GetItemInfo().Volume; } catch { }
var racks = new List<IMyTerminalBlock>();
if (refillOn) { foreach (var t in o2T) racks.Add(t); foreach (var t in h2T) racks.Add(t); }
int nTank = racks.Count;
if (refillOn) racks.AddRange(gens);
int nIn = 0, nOut = 0;
var from = new List<IMyInventory>();
foreach (var b in sources) if (!Gone(b) && !bCont.Contains(b)) from.Add(b.GetInventory(0));
foreach (var b in asmOut) if (!Gone(b)) from.Add(b.GetInventory(1));
for (int k = 0; k < from.Count; k++)
{
var si = from[k];
if (si == null || si.ItemCount == 0) continue;
itmp2.Clear(); si.GetItems(itmp2);
for (int j = itmp2.Count - 1; j >= 0; j--)
{
var t = itmp2[j].Type;
if (t.TypeId != T_OXY && t.TypeId != T_GAS) continue;
var dst = refillOn ? racks : bCont;
for (int r = 0; r < dst.Count; r++)
{
var d = dst[r];
if (Gone(d)) continue;
var di = d.GetInventory(0);
if (!di.CanItemsBeAdded(1, t)) continue;
if (refillOn)
{
if (!((IMyFunctionalBlock)d).Enabled) continue;
if (r >= nTank && genOn)
{
double vol = 0.12;
try { vol = t.GetItemInfo().Volume; } catch { }
double keep = Math.Max(0, iceAmount - (double)di.GetItemAmount(ice)) * iceV;
if ((double)di.MaxVolume - (double)di.CurrentVolume - keep < vol) continue;
}
}
if (!si.CanTransferItemTo(di, t) || !si.TransferItemTo(di, j, null, true, null)) continue;
transfers++;
if (refillOn)
{
nIn++; bIn[d.EntityId] = clock;
var tk = d as IMyGasTank;
if (tk != null && !tk.AutoRefillBottles) tk.AutoRefillBottles = true;
var g = d as IMyGasGenerator;
if (g != null && !g.AutoRefill) g.AutoRefill = true;
}
else nOut++;
break;
}
}
if (Over()) yield return true;
}
bool waiting = false;
for (int r = 0; r < racks.Count; r++)
{
var b = racks[r];
if (Gone(b)) continue;
var inv = b.GetInventory(0);
long id = b.EntityId;
int nb = 0;
itmp2.Clear(); inv.GetItems(itmp2);
foreach (var it in itmp2) if (it.Type.TypeId == T_OXY || it.Type.TypeId == T_GAS) nb++;
if (nb == 0 || !CanFill(b, r < nTank, nb, inv, ice)) { bOk.Remove(id); continue; }
double t0, tIn;
if (!bOk.TryGetValue(id, out t0)) { bOk[id] = clock; continue; }
bIn.TryGetValue(id, out tIn);
if (clock - Math.Max(t0, tIn) < fillSec) continue;
if (bCont.Count == 0) { waiting = true; continue; }
for (int j = itmp2.Count - 1; j >= 0; j--)
{
var t = itmp2[j].Type;
if (t.TypeId != T_OXY && t.TypeId != T_GAS) continue;
foreach (var d in bCont)
{
if (Gone(d)) continue;
var di = d.GetInventory(0);
if (!di.CanItemsBeAdded(1, t) || !inv.CanTransferItemTo(di, t)) continue;
if (inv.TransferItemTo(di, j, null, true, null)) { nOut++; transfers++; break; }
}
}
if (Over()) yield return true;
}
if (waiting) Warn(L("noBotCont"));
if (nIn + nOut > 0) { Log(L("bottles") + nIn + " / " + L("bottlesOut") + nOut, cInfo); Dbg("XFER", "vital", "bouteilles", "", "", "in " + nIn + " out " + nOut); }
}
bool CanFill(IMyTerminalBlock b, bool tank, int nb, IMyInventory inv, MyItemType ice)
{
if (!((IMyFunctionalBlock)b).Enabled || !b.IsWorking) return false;
if (tank) { var tk = (IMyGasTank)b; return tk.AutoRefillBottles && tk.FilledRatio * tk.Capacity >= 150.0 * nb; }
var g = (IMyGasGenerator)b;
return g.AutoRefill && (double)inv.GetItemAmount(ice) >= 20.0 * nb;
}
double Move(IMyTerminalBlock f, IMyTerminalBlock to, MyItemType t, double amt)
{
var a = f.GetInventory(0); var b = to.GetInventory(0);
if (Whole(t)) amt = Math.Floor(amt);
if (amt <= 0 || !a.CanTransferItemTo(b, t)) return 0;
itmp2.Clear(); a.GetItems(itmp2);
double mv = 0;
for (int j = itmp2.Count - 1; j >= 0 && mv < amt - 0.001; j--)
{
if (itmp2[j].Type != t) continue;
double x = Math.Min(amt - mv, (double)itmp2[j].Amount);
if (Whole(t)) x = Math.Floor(x);
if (x > 0 && a.TransferItemTo(b, j, null, true, (MyFixedPoint)x)) mv += x;
}
if (mv > 0) { transfers++; if (wVol.ContainsKey(f.EntityId)) wVol[f.EntityId] = (double)a.CurrentVolume; }
return mv;
}
void GasShare()
{
for (int g = 1; g <= 2; g++)
{
double pct = g == 1 ? o2Pct : h2Pct;
var l = g == 1 ? o2T : h2T;
string dn = null;
if (shareOn && pct >= 0 && !(stopCombat && combat))
foreach (var p in peers.Values)
if (p.role == 'S' && p.share && !OnMyConstruct(p) && (g == 1 ? p.o2 > p.o2r + 2 : p.h2 > p.h2r + 2)) { dn = p.name; break; }
bool on = stk[g];
if (!on && dn != null && pct < (g == 1 ? o2Need : h2Need)) on = true;
else if (on && (dn == null || pct >= fillTo)) on = false;
if (on == stk[g]) continue;
string gas = g == 1 ? "O2" : "H2";
if (on)
{
IMyGasTank keep = null;
if (keepOne) foreach (var t in l) if (!Gone(t) && !t.Stockpile && (keep == null || t.Capacity < keep.Capacity)) keep = t;
int n = 0;
foreach (var t in l) if (!Gone(t) && !t.Stockpile && t != keep) { t.Stockpile = true; stockIds.Add(t.EntityId); n++; }
if (n == 0) continue;   // un seul reservoir : pas de remplissage depuis l'allie
}
else foreach (var t in l) if (!Gone(t) && stockIds.Remove(t.EntityId)) t.Stockpile = false;
stk[g] = on;
Log((on ? L("stockOn") + dn : L("stockOff")) + " " + gas + " " + Math.Round(pct) + "%", on ? cInfo : cOk);
Dbg("XFER", "vital", "gaz", "", "", gas + (on ? " stockpile on <- " + dn : " stockpile off") + " " + Math.Round(pct) + "%");
storeDirty = true; infoDirty = true;
}
}
void ReleaseAll()
{
foreach (var id in stockIds) { var t = GridTerminalSystem.GetBlockWithId(id) as IMyGasTank; if (t != null && !t.Closed) t.Stockpile = false; }
stockIds.Clear(); stk[1] = stk[2] = false;
storeDirty = true; infoDirty = true;
}
IEnumerable<bool> GiveIce()
{
double mine;
srcTot.TryGetValue(ICE, out mine);
foreach (var p in new List<Peer>(peers.Values))
{
if (p.role != 'S' || !p.share || p.iceNeed <= 0 || OnMyConstruct(p) || p.blk == null || p.blk.Closed) continue;
double amt = Math.Min(mine - iceRes, p.iceNeed);
if (amt < 1) break;
var gl = new List<IMyGasGenerator>();
GridTerminalSystem.GetBlocksOfType<IMyGasGenerator>(gl, b => b.IsSameConstructAs(p.blk) && Owned(b) && b.IsFunctional);
double mv = 0;
foreach (var g in gl) { if (mv >= amt) break; mv += Fill(Type(ICE), g, Math.Min(amt - mv, iceAmount)); }
if (mv > 0) { mine -= mv; p.iceNeed -= (int)mv; Gave(p, ICE, mv); }
yield return true;
}
}
void Give(string[] w)
{
double amt;
string key = FindKey(w[1]);
if (key == null || !double.TryParse(w[2], out amt) || amt <= 0) { Log(L("giveErr"), cBad); return; }
string g = w.Length > 3 ? string.Join(" ", w, 3, w.Length - 3) : "";
Peer to = null; int n = 0;
foreach (var p in peers.Values)
if (p.role == 'S' && !OnMyConstruct(p) && p.blk != null && (g == "" || p.name.IndexOf(g, StringComparison.OrdinalIgnoreCase) >= 0)) { to = p; n++; }
if (n != 1) { Log(L("giveNo"), cBad); return; }
var t = Type(key);
var dst = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(dst, b => b.IsSameConstructAs(to.blk) && Owned(b) && b.HasInventory
&& ((key.StartsWith(T_INGOT) && b is IMyReactor) || (key.StartsWith(T_AMMO) && b is IMyUserControllableGun) || b is IMyCargoContainer));
dst.Sort((x, y) => (x is IMyCargoContainer ? 1 : 0) - (y is IMyCargoContainer ? 1 : 0));   // machines d'abord
double mv = 0;
foreach (var b in dst)
{
if (mv >= amt - 0.001) break;
if (b is IMyCargoContainer || b.GetInventory(0).CanItemsBeAdded(1, t)) mv += Fill(t, b, amt - mv);
}
if (mv > 0) Gave(to, key, mv); else Log(L("giveErr"), cBad);
}
string FindKey(string n)
{
string best = null; int bs = 0;
foreach (var k in totals.Keys)
{
int s = string.Equals(Sub(k), n, StringComparison.OrdinalIgnoreCase) || string.Equals(Name(k), n, StringComparison.OrdinalIgnoreCase) ? 10
: Sub(k).IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0 ? 5 : 0;
if (s == 0) continue;
s += k.StartsWith(T_INGOT) ? 3 : k.StartsWith(T_ORE) ? 1 : 2;
if (s > bs) { bs = s; best = k; }
}
return best;
}
string P(int v) { return v < 0 ? "-" : v + "%"; }
string Name(string key)
{
string s = Pretty(Sub(key));
return key.StartsWith(T_ORE) ? L("oreF").Replace("{0}", s) : key.StartsWith(T_INGOT) ? L("ingotF").Replace("{0}", s) : s;
}
string Pretty(string s)
{
if (s.EndsWith("_Item")) s = s.Substring(0, s.Length - 5);
else if (s.EndsWith("Item") && s.Length > 4) s = s.Substring(0, s.Length - 4);
var sb = new StringBuilder();
for (int i = 0; i < s.Length; i++)
{
char c = s[i];
if (c == '_' || c == '-') { if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' '); continue; }
if (i > 0 && sb.Length > 0 && sb[sb.Length - 1] != ' ' && char.IsUpper(c))
{
char pc = s[i - 1];
if (char.IsLower(pc) || char.IsDigit(pc) || (char.IsUpper(pc) && i + 1 < s.Length && char.IsLower(s[i + 1]))) sb.Append(' ');
}
sb.Append(c);
}
return sb.ToString().Trim();
}
IEnumerable<bool> TScreens()
{
cycles++;
if (cycles % 40 == 0) ClearScr();
double f = degLevel > 0 ? 2 : 1;
bool mHere = false;
foreach (var p in peers.Values) if (p.role == 'M' && OnMyConstruct(p)) mHere = true;
if (infoDirty || clock >= scrDue[0])
{
infoDirty = false; scrDue[0] = clock + scrRef[0] * f;
step = "ship"; DrawShip(mHere);
yield return true;
if (!mHere && sLog.Count > 0)
{
lns.Clear();
Head(L("log"));
if (logLines.Count == 0) A(L("nothing"), cDim);
for (int i = 0; i < logLines.Count; i++) A(logLines[i], logCols[i]);
foreach (var s in sLog) Draw(s, 0);
yield return true;
}
}
if (clock >= scrDue[1]) { step = "power"; scrDue[1] = clock + scrRef[1] * f; DrawPower(); }
DbgCycle(T_SCR);
}
void DrawShip(bool mHere)
{
if (sShip.Count == 0 && (mHere || sInfo.Count == 0)) return;
lns.Clear();
Head("ZIM Ship " + VERSION + " - " + myName);
if (standby) A(L("standbyS"), cWarn);
Bar(L("power"), pMax > 0 ? pNow / pMax : -1, false);
Bar(L("batteries"), batMax > 0 ? batSt / batMax : -1, true);
Bar("O2" + (stk[1] ? " <<" : ""), o2Pct < 0 ? -1 : o2Pct / 100, true);
Bar("H2" + (stk[2] ? " <<" : ""), h2Pct < 0 ? -1 : h2Pct / 100, true);
A(L("combat"), cText, combat ? L("on") : L("off"), combat ? cBad : cDim);
A(L("reactors"), cText, reactors.Count.ToString(), cTitle);
A(L("generators"), cText, gens.Count + (iceNeed > 0 ? "  (-" + iceNeed + " ice)" : ""), iceNeed > 0 ? cWarn : cTitle);
A(L("weapons"), cText, weapons.Count + " (" + ammoPer + ")", cTitle);
Sub2(L("sharing") + (shareOn ? "" : " : " + L("off")));
foreach (var p in peers.Values)
if (p.role == 'S' && !OnMyConstruct(p)) A(" " + p.name, cText, "O2 " + P(p.o2) + "  H2 " + P(p.h2), p.share ? cOk : cDim);
Sub2(L("link"));
A(" " + L("master"), cText, master != null ? master.name : L("none"), master != null ? cOk : cDim);
if (reqStr.Length > 0 && master != null)
{
A(" " + L("requests"), cText);
foreach (var it in ackStr.Split(';'))
{
int e = it.IndexOf('=');
if (e <= 0) continue;
string st = it.Substring(e + 1);
string nm = it.Substring(0, e);
A("  " + (nm.IndexOf('/') > 0 ? Name(nm) : nm), cText, st, st == "ok" || st.StartsWith("+") ? cOk : cWarn);
}
}
A(L("perf"), cText, (degLevel > 0 ? L("degraded") + " " : "") + avgMs.ToString("0.00") + " ms", degLevel > 0 ? cWarn : cOk);
Sub2(L("warnings"));
if (warnShown.Count == 0) A(" " + L("noWarn"), cOk);
foreach (var w in warnShown) A(" ! " + w, cBad);
foreach (var s in sShip) Draw(s, 0);
if (!mHere) foreach (var s in sInfo) Draw(s, 0);
}
void DrawPower()
{
if (sPow.Count == 0 || !powerReady) return;
int half = (int)(cols * 0.45);
lns.Clear();
Head(L("power"));
double fr = pMax > 0 ? pNow / pMax : 0;
A(Pad(L("consumption"), half), cText, Pw(pNow), FillCol(fr), (float)fr, FillCol(fr));
A(L("capacity"), cText, Pw(pMax), cTitle);
if (batN > 0)
{
double bf = batMax > 0 ? batSt / batMax : 0;
A(Pad(batN + "x " + L("batteries"), half), cText, Math.Round(bf * 100) + "%", ChargeCol(bf), (float)bf, ChargeCol(bf));
A("  " + Pw2(batSt) + " / " + Pw2(batMax), cDim);
double net = batOut - batIn;
if (net > 0.001) A("  " + L("draining") + " -" + Pw(net), cWarn, L("autonomy") + " " + Dur(batSt / net), cWarn);
else if (net < -0.001) A("  " + L("charging") + " +" + Pw(-net), cOk, L("toFull") + " " + Dur((batMax - batSt) / -net), cOk);
}
if (manageBackup && backups.Count > 0) A(L("backup") + " (" + backups.Count + ")", cText, backupState ? L("on") : L("off"), backupState ? cWarn : cDim);
Sub2(L("producers"));
var pk = new List<string>(prodG.Keys);
pk.Sort((x, y) => prodG[y][2].CompareTo(prodG[x][2]));
if (batN > 0) A(Pad(batN + "x " + L("batteries"), half), cText, Pw(batOut), cTitle, (float)(pMax > 0 ? batOut / pMax : 0), cInfo);
foreach (var k in pk)
{
var v = prodG[k];
float pf = v[2] > 0 ? (float)(v[1] / v[2]) : 0f;
A(Pad((int)v[0] + "x " + k, half), cText, Pw(v[1]) + "/" + Pw(v[2]), cTitle, pf, FillCol(pf));
}
Sub2(L("consumers") + " (" + Pw(cNow) + ")");
var ck = new List<string>(consG.Keys);
ck.Sort((x, y) => consG[y][1].CompareTo(consG[x][1]));
for (int i = 0; i < ck.Count && i < topCons; i++)
{
var v = consG[ck[i]];
A(Pad((int)v[0] + "x " + ck[i], half), cText, Pw(v[1]), cWarn, cNow > 0 ? (float)(v[1] / cNow) : 0f, cWarn);
}
if (batIn > 0.001) A(Pad(L("batteries") + " (" + L("charging") + ")", half), cText, Pw(batIn), cOk, (float)(cNow > 0 ? batIn / cNow : 0), cOk);
foreach (var s in sPow) Draw(s, 0);
}
string Pw(double mw) { return mw >= 1000 ? (mw / 1000).ToString("0.00") + "GW" : mw >= 1 ? mw.ToString("0.0") + "MW" : (mw * 1000).ToString("0") + "kW"; }
string Pw2(double mwh) { return mwh >= 1000 ? (mwh / 1000).ToString("0.00") + "GWh" : mwh >= 1 ? mwh.ToString("0.0") + "MWh" : (mwh * 1000).ToString("0") + "kWh"; }
string Dur(double h) { if (h > 999) return "999h+"; int a = (int)h, m = (int)((h - a) * 60); return a > 0 ? a + "h" + m.ToString("00") : m + "min"; }
void EchoStatus()
{
var sb = esb; sb.Clear();
sb.Append("ZIM Ship ").Append(VERSION).Append(" [").Append(LANG_CODES[lang]).Append("]").Append(standby ? " " + L("standbyS") : "").Append("\n")
.Append(L("task")).Append(": ").Append(cur >= 0 ? TIER_NAME[cur] : "-").Append(" / ").Append(step).Append("\n")
.Append("O2 ").Append(P(Pc(o2Pct / 100))).Append("  H2 ").Append(P(Pc(h2Pct / 100))).Append(combat ? "  COMBAT" : "").Append("  ZIM: ").Append(peers.Count).Append("\n")
.Append("Avg ").Append(avgMs.ToString("0.000")).Append(" ms  Peak ").Append(peakInstr).Append(degLevel > 0 ? "  " + L("degraded") : "")
.Append(errors > 0 ? "  Err " + errors : "").Append("\n");
foreach (var w in warnShown) sb.Append("! ").Append(w).Append("\n");
if (logLines.Count > 0) sb.Append(logLines[0]);
echoCache = sb.ToString();
}
string StorageString()
{
var sb = new StringBuilder();
foreach (var id in stockIds) sb.Append("T|").Append(id).Append("\n");
foreach (var l in dbg) sb.Append("D|").Append(l).Append("\n");
return sb.ToString();
}
void LoadStorage()
{
if (string.IsNullOrEmpty(Storage)) return;
foreach (var line in Storage.Split('\n'))
{
long id;
if (line.StartsWith("T|") && long.TryParse(line.Substring(2), out id)) stockIds.Add(id);
else if (line.StartsWith("D|")) dbg.Add(line.Substring(2));
}
}
const string TR_DATA = @"title|ZIM Ship
paused|PAUSED (argument: resume)|EN PAUSE (argument : resume)
error|Script error: |Erreur script : 
cfgErr|Custom Data error: |Erreur dans la Custom Data : 
degOn|Script too heavy, degraded mode: |Script trop lourd, mode dégradé : 
degOff|Degraded mode off|Fin du mode dégradé
degraded|Degraded|Dégradé
combat|Combat|
combatOn|Combat mode: turret has a target|Mode combat : une tourelle a une cible
combatOff|Combat mode ended|Fin du mode combat
lowO2|Low oxygen: |Oxygène bas : 
lowH2|Low hydrogen: |Hydrogène bas : 
overload|POWER OVERLOAD!|SURCHARGE ÉLECTRIQUE !
lowBat|Low batteries|Batteries faibles
backup|Backup|Secours
backupOn|Backup generators ON|Générateurs de secours ALLUMÉS
backupOff|Backup generators off|Générateurs de secours éteints
fuel|Fuel: |Carburant : 
short|Not enough: |Pas assez : 
fair| (fair share)| (partage équitable)
rebal|Rebalanced |Rééquilibré 
loaded|Loaded |Chargé 
peerNew|ZIM found: |ZIM trouvé : 
peerLost|ZIM lost: |ZIM perdu : 
badProto|Other ZIM version, ignored: |Autre version de ZIM, ignorée : 
stockOn|Filling from ally: |Remplissage depuis l'allié : 
stockOff|Filling stopped: |Remplissage arrêté : 
undock|Undocked: tanks released|Désamarré : réservoirs libérés
bottles|Bottles to refill: |Bouteilles à remplir : 
bottlesOut|full, stored: |pleines rangées : 
noBotCont|No Bottles container: full bottles stay in tanks and generators|Pas de conteneur Bouteilles : les bouteilles pleines restent dans les réservoirs et générateurs
gave|Given |Donné 
got|Received |Reçu 
giveErr|give: item or amount not found|give : objet ou quantité introuvable
giveNo|give: no allied ZIM Ship docked (or name ambiguous)|give : aucun ZIM Ship allié amarré (ou nom ambigu)
standbyS|STANDBY: another ZIM Ship runs this grid|VEILLE : un autre ZIM Ship gère cette grille
power|Power|Énergie
consumption|Consumption|Consommation
capacity|Max capacity|Capacité max
batteries|Batteries|
producers|Producers|Producteurs
consumers|Consumers|Consommateurs
charging|Charging|Recharge
draining|Draining|Décharge
autonomy|Time left|Autonomie
toFull|Full in|Plein dans
on|ON|ALLUMÉ
off|off|éteint
solar|Solar panels|Panneaux solaires
wind|Wind turbines|Éoliennes
h2eng|H2 engines|Moteurs H2
reactors|Reactors|Réacteurs
generators|O2/H2 generators|Générateurs O2/H2
weapons|Weapons|Armes
sharing|Sharing (allied ZIM Ship)|Partage (ZIM Ship allié)
link|Link|Liaison
master|Master|Maître
none|none|aucun
requests|Requests|Demandes
warnings|Warnings|Alertes
noWarn|No problems|Aucun problème
log|Last actions|Dernières actions
nothing|Nothing yet|Rien pour l'instant
oreF|{0} Ore|{0} (minerai)
ingotF|{0} Ingot|{0} (lingot)
perf|Performance|
task|Task|Tâche
reset|Memory cleared.|Mémoire effacée.
scan|Rescan.|Nouveau scan.";