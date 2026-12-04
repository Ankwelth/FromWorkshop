// =====================================================================
//  ZIM Master v2.6 - Zipper Inventory Manager (Zipper & co.)
//  Logistique de la BASE ou du vaisseau-mere.  Doc complete : LISEZMOI.md
// ---------------------------------------------------------------------
//  DEPENDANCE : ZIM Master a besoin de ZIM Ship (Workshop) sur la meme
//  grille. Le Master ne touche JAMAIS reacteurs, generateurs O2/H2, armes,
//  reservoirs, batteries : c'est ZIM Ship. Sans Ship : simple alerte.
//  INSTALLATION : base = PB "ZIM Master" + PB "ZIM Ship" ; petit vaisseau =
//  ZIM Ship seul. Coller, Verifier, Executer : reglages dans Custom Data.
//  LANGUES : EN FR DE ES IT PT PL RU ([General] Language=AUTO / EN / FR...)
//
//  ROLE : tri, vidage des vaisseaux ZIM amarres (garde leurs [Request]),
//  ravitaillement, raffineries, autocraft/demontage, recettes, ecrans.
//  Grille amarree geree SEULEMENT si elle a un ZIM du meme proprietaire
//  ou de la meme faction (station neutre / autre joueur : jamais).
//  Blocs d'un autre joueur : geres seulement s'il les partage (faction ou
//  tous) ; [General] SharedBlocks=false pour les ignorer. ZIM-info montre
//  les raffineries et assembleurs ignores, et pourquoi.
//  2 Master relies : la grille statique gagne, puis le plus de blocs, puis
//  le plus petit n° de PB ; l'autre est en VEILLE (aucune logistique, mais il
//  continue d'apprendre les recettes en observant ses assembleurs).
//  Vaisseau-mere amarre (grille qui a son propre Master) : jamais vide, ses
//  conteneurs restent les siens ; il est seulement ravitaille ([Request]).
//
//  CONTENEURS : Ores Ingots Components Tools Ammo Bottles (toute langue)
//   Bouteilles : avec un ZIM Ship sur la grille, c'est lui qui les gere (il les
//   remplit dans les reservoirs puis les range dans les conteneurs Bottles).
//  BLOCS : Locked  Hidden  !manual  !learn  !learn+  !decraft  !craft
//  CONNECTEURS : [No Sorting] (pas vide)   [No ZIM] / [No IIM] (ignore)
//  ECRANS : ZIM-info ZIM-stock ZIM-log ZIM-debug ZIM-autocraft
//   (quotas dans la Custom Data du LCD : SteelPlate=5000 P ; A/D/P)
//   Le stock vise la quantite demandee : l'excedent est demonte des qu'il
//   depasse de DisassembleMarginPercent ([Autocraft] Disassemble=true ;
//   drapeau A = jamais demonter cet objet, D = toujours, munitions comprises)
//   ZIM-autocraft 1, 2, 3... : la liste continue d'un ecran a l'autre dans
//   l'ordre des numeros ; les quotas peuvent etre dans n'importe lequel
//   cockpit : etiquette dans le nom + "@1" dans sa Custom Data
//  CUSTOM DATA : [General] [Performance] [Priorities] [Sorting] [Keywords]
//   [Autocraft] [Refineries] [Recipes] [Names] [Docking] [Link] [Screens] [Debug]
//  ECONOMIE D'ENERGIE ([PowerSaving]) : raffineries et assembleurs de NOTRE
//   grille eteints quand ils n'ont rien a faire, ou quand un assembleur reste
//   bloque (file pleine mais pas de materiaux) ; rallumes des que du travail
//   arrive. Jamais : kits de survie, !manual, !learn, mode cooperatif, ni un
//   bloc eteint par le joueur. Argument "wake" : tout rallumer.
//  ARGUMENTS : pause | resume | scan | reset | master (forcer actif) |
//   auto | wake | dump | dump clear
// =====================================================================
const string SCRIPT = "M", VERSION = "2.6", DBG_LCD = "ZIM-debug", BP = "MyObjectBuilder_BlueprintDefinition/";
const int NT = 3, T_NORMAL = 0, T_SLOW = 1, T_SCR = 2, DEF_BUDGET = 10000;
const double DEF_MAXMS = 0.5;
readonly string[] TIER_NAME = { "normal", "lent", "ecrans", "scan" };
readonly string[] LANG_CODES = { "EN", "FR", "DE", "ES", "IT", "PT", "PL", "RU" };
readonly string[] LANG_PB = { "", "Bloc ", "Programmier", "Bloque", "Blocco", "Bloco", "Blok", "Програм" };
double normalSec = 8, slowSec = 45;
Color cDec = new Color(210, 120, 255);
double[] scrDue = new double[4], scrRef = { 5, 5, 15, 30 };
bool useDocked = true, sortOn = true, autoAssign = true, exclWelders = true, exclGrinders = false, exclDrills = false, emptyOther = false;
bool craftOn = true, decraftOn = true, splitCraft = true, showNoBP = false, serveReq = true, showAll = false;
double craftMargin = 0, decraftMargin = 0.05;
bool refOn = true; double refFill = 50; List<string> orePriority = new List<string>();
string[] kwNoSort = { "[No Sorting]" }, kwNoZim = { "[No ZIM]", "[No IIM]" };
bool forcedMe = false, hasShip = false, myStatic = false;
int vitalN = 0;
string masterName = "", quotaCd = null;
List<string[]> quotaLines = new List<string[]>();
const int TG_MANUAL = 1, TG_LOCKED = 2, TG_HIDDEN = 4, TG_LEARN = 8, TG_MANY = 16, TG_DECRAFT = 32, TG_CRAFTONLY = 64, TG_CAT = 128;
class BC { public string n; public int t; }
Dictionary<long, BC> bcC = new Dictionary<long, BC>(), bcP = new Dictionary<long, BC>();
int Tags(IMyTerminalBlock b)
{
BC c;
long id = b.EntityId;
if (!bcC.TryGetValue(id, out c)) { if (!bcP.TryGetValue(id, out c)) c = new BC(); bcC[id] = c; }
string n = b.CustomName;
if (c.n == n) return c.t;
c.n = n;
int v = (Has(n, kwManual) ? TG_MANUAL : 0) | (Has(n, kwLocked) ? TG_LOCKED : 0) | (Has(n, kwHidden) ? TG_HIDDEN : 0)
| (Has(n, kwLearn) ? TG_LEARN : 0) | (Has(n, kwLearnMany) ? TG_LEARN | TG_MANY : 0)
| (Has(n, kwDecraft) ? TG_DECRAFT : 0) | (Has(n, kwCraftOnly) ? TG_CRAFTONLY : 0);
for (int k = 0; k < 6; k++) if (Has(n, catKw[k])) v |= TG_CAT << k;
c.t = v;
return v;
}
Dictionary<long, double> tcVol = new Dictionary<long, double>();
int sortN = 0, craftN = 0;
bool saveOn = true;
double idleSec = 30, stuckSec = 20, retrySec = 60;
List<IMyTerminalBlock> saveM = new List<IMyTerminalBlock>();
Dictionary<long, int> offWhy = new Dictionary<long, int>();
Dictionary<long, double> offAt = new Dictionary<long, double>(), since = new Dictionary<long, double>();
Dictionary<string, double> lastIng = new Dictionary<string, double>();
double VK(IMyInventory i) { return (double)i.CurrentVolume + i.ItemCount * 1e-7; }
void Touch(IMyInventory i, double pre)
{
var ow = i.Owner;
double vo;
if (ow != null && tcVol.TryGetValue(ow.EntityId, out vo) && vo == pre) tcVol[ow.EntityId] = VK(i);
}
List<IMyTextSurface> sInfo = new List<IMyTextSurface>(), sLog = new List<IMyTextSurface>();
List<IMyTextPanel> pStock = new List<IMyTextPanel>(), pCraft = new List<IMyTextPanel>();
List<IMyTerminalBlock> tmpBlocks = new List<IMyTerminalBlock>(), counted = new List<IMyTerminalBlock>(), sources = new List<IMyTerminalBlock>(),
srcDock = new List<IMyTerminalBlock>();
List<IMyTerminalBlock>[] typeCont = new List<IMyTerminalBlock>[6];
List<IMyShipConnector> conns = new List<IMyShipConnector>();
List<IMyAssembler> asmManaged = new List<IMyAssembler>(), asmLearn = new List<IMyAssembler>(), asmTypes = new List<IMyAssembler>(), allAsm = new List<IMyAssembler>();
List<IMyRefinery> refineries = new List<IMyRefinery>();
List<MyInventoryItem> itmp = new List<MyInventoryItem>(), itmp2 = new List<MyInventoryItem>();
List<MyProductionItem> qtmp = new List<MyProductionItem>();
List<Peer> others = new List<Peer>();                         // ZIM sur d'autres grilles reliees
Dictionary<long, Peer> blkPeer = new Dictionary<long, Peer>();
Dictionary<IMyCubeGrid, Peer> gridPeer = new Dictionary<IMyCubeGrid, Peer>();
Dictionary<Peer, Dictionary<string, double>> keepLeft = new Dictionary<Peer, Dictionary<string, double>>();
long connSig = -1;
Dictionary<string, double> totals = new Dictionary<string, double>(), totalsNew = new Dictionary<string, double>();
HashSet<string> known = new HashSet<string>(), noBP = new HashSet<string>(), confirmed = new HashSet<string>();
Dictionary<string, string> recipes = new Dictionary<string, string>(), manualRecipes = new Dictionary<string, string>();
List<string> guessQueue = new List<string>();
Dictionary<string, double> yieldOf = new Dictionary<string, double>();
string asmSig = "";
bool requeue = true;
class Watch { public string bp = ""; public uint id; public double amt; public bool valid; public Dictionary<string, double> outp = new Dictionary<string, double>(); }
Dictionary<long, Watch> watch = new Dictionary<long, Watch>();
Dictionary<string, double> curOut = new Dictionary<string, double>();
Dictionary<string, string> itemStatus = new Dictionary<string, string>();
Dictionary<string, double> itemWant = new Dictionary<string, double>();
Dictionary<string, string[]> nameE = new Dictionary<string, string[]>(), nameO = new Dictionary<string, string[]>(),
nameI = new Dictionary<string, string[]>(), nameN = new Dictionary<string, string[]>(), nameM = new Dictionary<string, string[]>();
Dictionary<string, string> userNames = new Dictionary<string, string>(), nameCache = new Dictionary<string, string>();
readonly string[] TOOLS = { "Welder", "AngleGrinder", "HandDrill" };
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
if (f != "" && b.GetOwnerFactionTag() == f) return true;
return shareOk && b.GetUserRelationToOwner(Me.OwnerId, MyRelationsBetweenPlayerAndBlock.NoOwnership) == MyRelationsBetweenPlayerAndBlock.FactionShare;
}
int[] skipR = new int[4], skipA = new int[4];
bool shareOk = true;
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
for (int i = 0; i < 6; i++) typeCont[i] = new List<IMyTerminalBlock>();
InitText();
for (int c = 0; c < 6; c++) catKw[c] = CAT_DEF[c];
LoadStorage();
AddVanilla();
Runtime.UpdateFrequency = UpdateFrequency.Update10;
}
void AddVanilla()
{
foreach (var v in VANILLA)
{
int i = v.IndexOf('/');
foreach (var sb in v.Substring(i + 1).Split(',')) known.Add("MyObjectBuilder_" + v.Substring(0, i + 1) + sb);
}
}
public void Save() { Storage = StorageString(); }
public void Main(string arg, UpdateType upd)
{
if ((upd & (UpdateType.Trigger | UpdateType.Terminal | UpdateType.Script)) != 0 && !string.IsNullOrWhiteSpace(arg)) Command(arg.Trim());
clock += Runtime.TimeSinceLastRun.TotalSeconds;
if (paused) { Igc(); Echo(L("title") + " Master " + VERSION + "\n" + L("paused")); return; }
avgMs = avgMs * 0.98 + Runtime.LastRunTimeMs * 0.02;
tick++;
try
{
if (!cfgOk) LoadConfig();
Igc();
PeerCheck();
if (clock >= nextAnn) Announce();
UpdateDegraded();
if (wait > 0) wait--; else Schedule();
if (asmLearn.Count > 0) LearnPass(asmLearn);
if (tick % 18 == 0) LearnPass(allAsm);
}
catch (Exception e)
{
errors++;
Log(L("error") + e.Message, cBad);
Dbg("ERR", cur >= 0 ? TIER_NAME[cur] : "-", step, "", "", e.Message);
AbortAll(); needScan = true; wait = 6;
}
if (infoDirty && sInfo.Count > 0 && due[T_SCR] > clock + 1) due[T_SCR] = clock + 1;
bool fast = false;
foreach (var a in asmLearn) if (!a.Closed && a.IsProducing) fast = true;
SetFreq(fast);
int ic = Runtime.CurrentInstructionCount;
if (ic > peakInstr) peakInstr = ic;
if (tick % 6 == 0) EchoStatus();
Echo(echoCache);
}
void Command(string a0)
{
string a = a0.ToLower();
Dbg("CMD", "-", "-", "", "", a);
if (a == "pause") { paused = true; WakeAll(); }
else if (a == "wake" || a == "reveil" || a == "réveil") WakeAll();
else if (a == "resume" || a == "reprendre") paused = false;
else if (a == "reset")
{
known.Clear(); recipes.Clear(); noBP.Clear(); guessQueue.Clear(); confirmed.Clear(); yieldOf.Clear(); watch.Clear();
AddVanilla();
requeue = true; autoLang = -1; needScan = true; cfgOk = false; Log(L("reset"), cWarn);
}
else if (a == "scan")
{
noBP.Clear(); guessQueue.Clear();
requeue = true; autoLang = -1; needScan = true; cfgOk = false; peakInstr = 0;
Log(L("scan"), cInfo);
}
else if (a == "master" || a == "maitre" || a == "maître") { forcedMe = true; nextAnn = clock; Log(L("forcedOn"), cWarn); }
else if (a == "auto") { forcedMe = false; nextAnn = clock; Log(L("forcedOff"), cInfo); }
else if (a == "dump") Dump(false);
else if (a == "dump clear") Dump(true);
Storage = StorageString();
}
void Announce()
{
if (lastScanAt < 0) { nextAnn = clock + 1; return; }
nextAnn = clock + annSec;
wb[NT + 1].Clear();
Elect();
Bc("HELLO|M|" + Me.EntityId + "|" + (myStatic ? 1 : 0) + "|" + blockCount + "|" + Clean(Me.CubeGrid.CustomName) + "|" + (standby ? 0 : 1) + "|" + (forcedMe ? 1 : 0));
Publish(NT + 1);
}
bool Beats(bool f1, bool s1, int b1, long i1, bool f2, bool s2, int b2, long i2, bool useF)
{
if (useF && f1 != f2) return f1;
if (s1 != s2) return s1;
if (b1 != b2) return b1 > b2;
return i1 < i2;
}
void Elect()
{
myStatic = Me.CubeGrid.IsStatic;
int nf = forcedMe ? 1 : 0;
foreach (var p in peers.Values) if (p.role == 'M' && p.forced) nf++;
if (nf > 1) WarnL(L("twoForced"));
bool useF = nf == 1;
Peer win = null;
bool wf = forcedMe, ws = myStatic; int wbk = blockCount; long wi = Me.EntityId;
foreach (var p in peers.Values)
{
if (p.role != 'M' || !Beats(p.forced, p.stat, p.blocks, p.pb, wf, ws, wbk, wi, useF)) continue;
win = p; wf = p.forced; ws = p.stat; wbk = p.blocks; wi = p.pb;
}
bool sb = win != null;
masterName = sb ? win.name : Me.CubeGrid.CustomName;
if (sb == standby) return;
standby = sb; needScan = true; infoDirty = true;
if (sb) WakeAll();
Log(sb ? L("standby") + " - " + L("masterIs") + masterName : L("active"), sb ? cWarn : cOk);
Dbg("EVT", "-", "link", "", "", sb ? "standby" : "active");
}
bool Quiet() { return standby || clock < annSec + 3; }
void PeerChanged() { needScan = true; nextAnn = clock; infoDirty = true; }
void OnMsg(Peer pe, string[] p)
{
if (p[2] != "REQ") return;
pe.seq = I(F(p, 4));
string raw = F(p, 5);
if (raw == pe.reqRaw) return;
pe.reqRaw = raw; pe.rq.Clear(); pe.req.Clear();
foreach (var it in raw.Split(';'))
{
int eq = it.IndexOf('=');
if (eq <= 0) continue;
string n = it.Substring(0, eq).Trim(), k = Resolve(n);
int q = I(it.Substring(eq + 1).Trim());
pe.rq.Add(new[] { n, k, q.ToString() });
if (k != "") { double v; pe.req.TryGetValue(k, out v); pe.req[k] = v + q; }
}
Log(L("reqT") + pe.name + " (" + pe.rq.Count + ")", cInfo);
}
string Resolve(string n)
{
if (n.IndexOf('/') > 0) return n.StartsWith("MyObjectBuilder_") ? n : "MyObjectBuilder_" + n;
string best = ""; int bs = 0;
foreach (var k in known)
{
if (!string.Equals(Sub(k), n, StringComparison.OrdinalIgnoreCase) && !string.Equals(Name(k, false), n, StringComparison.OrdinalIgnoreCase)
&& !string.Equals(Name(k, true), n, StringComparison.OrdinalIgnoreCase)) continue;
int s = k.StartsWith(T_INGOT) ? 3 : k.StartsWith(T_ORE) ? 1 : 2;
if (s > bs) { bs = s; best = k; }
}
if (best != "") return best;
foreach (var kv in nameE) foreach (var t in kv.Value) if (string.Equals(t, n, StringComparison.OrdinalIgnoreCase)) return T_INGOT + "/" + kv.Key;
foreach (var kv in nameO) foreach (var t in kv.Value) if (string.Equals(t, n, StringComparison.OrdinalIgnoreCase)) return T_ORE + "/" + kv.Key;
return "";
}
double Interval(int t)
{
if (t == T_NORMAL) return normalSec * (degLevel >= 2 ? 2 : 1);
if (t == T_SLOW) return slowSec * (degLevel >= 1 ? 3 : 1);
double m = clock + 60;
for (int i = 0; i < 4; i++) m = Math.Min(m, scrDue[i]);
return Math.Max(1, m - clock);
}
IEnumerable<bool> Tier(int t) { return t == T_NORMAL ? TNormal() : t == T_SLOW ? TSlow() : TScreens(); }
IEnumerable<bool> ScanAll()
{
noPre = true;
if (LoadConfig()) yield return true;
foreach (var b in M("scan", Scan())) yield return b;
yield return true;
ScanAux();
lastScanAt = clock; needScan = false;
yield return true;
foreach (var b in M("stocks", Count())) yield return b;
noPre = false;
DbgCycle(NT);
}
IEnumerable<bool> TNormal()
{
if (LoadConfig()) yield return true;
CheckDocking();
foreach (var b in M("stocks", Count())) yield return b;
if (!Quiet())
{
if (sortOn) { yield return true; foreach (var b in M("tri", Sort())) yield return b; }
if (useDocked && serveReq) { yield return true; foreach (var b in M("ravitaillement", Resupply())) yield return b; }
if (refOn) { yield return true; foreach (var b in M("raffineries", Refine())) yield return b; }
if (saveOn) { yield return true; foreach (var b in M("economie", Saving())) yield return b; }
else if (offWhy.Count > 0) WakeAll();
}
DbgCycle(T_NORMAL);
}
IEnumerable<bool> TSlow()
{
if (LoadConfig()) yield return true;
if (clock - lastScanAt >= rescanSec) needScan = true;
if (!hasShip && vitalN > 0) Warn(L("noShip"));
craftN = CraftableCount();
if (Quiet()) yield break;
foreach (var b in M("recettes", Guess())) yield return b;
yield return true;
noPre = true;
if (craftOn && pCraft.Count > 0) foreach (var b in M("stocks", Count())) yield return b;
foreach (var b in M("autocraft", Craft())) yield return b;
noPre = false;
DbgCycle(T_SLOW);
}
IEnumerable<bool> TScreens()
{
cycles++;
if (cycles % 40 == 0) ClearScr();
double f = degLevel > 0 ? 2 : 1;
if (infoDirty || clock >= scrDue[0]) { step = "info"; DrawInfo(); scrDue[0] = clock + scrRef[0] * f; yield return true; }
if (clock >= scrDue[1]) { step = "log"; DrawLog(); scrDue[1] = clock + scrRef[1] * f; yield return true; }
if (clock >= scrDue[2]) { foreach (var b in M("stock", DrawStock())) yield return b; scrDue[2] = clock + scrRef[2] * f; yield return true; }
if (clock >= scrDue[3]) { step = "autocraft"; DrawCraft(); scrDue[3] = clock + scrRef[3] * f; }
DbgCycle(T_SCR);
}
void CheckDocking()
{
long s = 0;
foreach (var c in conns)
{
if (Gone(c) || c.Status != MyShipConnectorStatus.Connected) continue;
s += 1000003;
var o = c.OtherConnector;
if (o != null) s ^= o.EntityId;
}
if (s != connSig && connSig != -1 && useDocked) { needScan = true; nextAnn = clock; Log(L("dockChg"), cInfo); }
connSig = s;
}
void ReadConfig()
{
nameCache.Clear(); bcC.Clear(); bcP.Clear();
useDocked = B("General", "UseDockedGrids", true);
shareOk = B("General", "SharedBlocks", true);
normalSec = Math.Max(1, D("Priorities", "NormalSeconds", 8));
slowSec = Math.Max(5, D("Priorities", "SlowSeconds", 45));
sortOn = B("Sorting", "Enabled", true);
autoAssign = B("Sorting", "AutoAssignContainers", true);
exclWelders = B("Sorting", "ExcludeWelders", true);
exclGrinders = B("Sorting", "ExcludeGrinders", false);
exclDrills = B("Sorting", "ExcludeDrills", false);
emptyOther = B("Sorting", "EmptyModdedBlocks", false);
for (int c = 0; c < 6; c++)
{
var parts = new List<string>(CAT_DEF[c]);
foreach (var p in S("Keywords", CAT_CFG[c], "").Split(',')) if (p.Trim().Length > 0 && !parts.Contains(p.Trim())) parts.Add(p.Trim());
catKw[c] = parts.ToArray();
}
craftOn = B("Autocraft", "Enabled", true);
decraftOn = B("Autocraft", "Disassemble", true);
craftMargin = D("Autocraft", "CraftMarginPercent", 0) / 100.0;
decraftMargin = D("Autocraft", "DisassembleMarginPercent", 5) / 100.0;
splitCraft = B("Autocraft", "SplitBetweenAssemblers", true);
showNoBP = B("Autocraft", "ShowItemsWithoutRecipe", false);
showAll = B("Autocraft", "ShowAllItems", false);
saveOn = B("PowerSaving", "Enabled", true);
idleSec = Math.Max(5, D("PowerSaving", "IdleSeconds", 30));
stuckSec = Math.Max(5, D("PowerSaving", "StuckSeconds", 20));
retrySec = Math.Max(10, D("PowerSaving", "RetrySeconds", 60));
refOn = B("Refineries", "Enabled", true);
refFill = D("Refineries", "FillPercent", 50);
orePriority.Clear();
foreach (var p in S("Refineries", "OrePriority", "").Split(',')) if (p.Trim().Length > 0) orePriority.Add(p.Trim());
kwNoSort = new[] { S("Docking", "NoSortingTag", "[No Sorting]").Trim() };
kwNoZim = new[] { S("Docking", "NoZimTag", "[No ZIM]").Trim(), "[No IIM]" };
serveReq = B("Docking", "ServeRequests", true);
string[] rk = { "RefreshInfo", "RefreshLog", "RefreshStock", "RefreshAutocraft" };
double[] rd = { 5, 5, 15, 30 };
for (int i = 0; i < 4; i++) { scrRef[i] = Math.Max(1, D("Screens", rk[i], rd[i])); scrDue[i] = Math.Min(scrDue[i], clock + scrRef[i]); }
if (!ini.ContainsSection("Recipes")) { ini.AddSection("Recipes"); cfgDirty = true; }
manualRecipes.Clear();
var keys = new List<MyIniKey>();
ini.GetKeys("Recipes", keys);
foreach (var k in keys)
{
string bp = ini.Get(k).ToString("").Trim();
if (bp.Length == 0) continue;
if (!bp.StartsWith("MyObjectBuilder_")) bp = BP + bp;
string item = k.Name.Trim();
if (!item.StartsWith("MyObjectBuilder_")) item = "MyObjectBuilder_" + item;
manualRecipes[item] = bp;
}
if (!ini.ContainsSection("Names")) { ini.AddSection("Names"); cfgDirty = true; }
userNames.Clear(); keys.Clear();
ini.GetKeys("Names", keys);
foreach (var k in keys)
{
string nv = ini.Get(k).ToString("").Trim();
if (nv.Length > 0) userNames[k.Name.Trim().ToLower()] = nv;
}
}
IEnumerable<bool> Scan()
{
others.Clear(); gridPeer.Clear(); blkPeer.Clear(); hasShip = false;
foreach (var p in peers.Values)
{
p.noSort = false; p.noZim = false; p.ownM = false; p.cargo.Clear();
if (p.blk == null || p.blk.Closed) continue;
if (OnMyConstruct(p)) { if (p.role == 'S') hasShip = true; continue; }
others.Add(p);
}
GridTerminalSystem.GetBlocksOfType<IMyShipConnector>(conns, b => b.IsSameConstructAs(Me) && Owned(b));
foreach (var c in conns)
{
var o = c.OtherConnector;
if (c.Status != MyShipConnectorStatus.Connected || o == null) continue;
string cn = c.CustomName + " " + o.CustomName;
foreach (var p in others)
if (o.IsSameConstructAs(p.blk)) { if (Has(cn, kwNoSort)) p.noSort = true; if (Has(cn, kwNoZim)) p.noZim = true; }
}
foreach (var p in others)
foreach (var q in others)
if (q.role == 'M' && p.blk != null && q.blk != null && q.blk.IsSameConstructAs(p.blk)) { p.ownM = true; p.noSort = true; }
connSig = -1; CheckDocking();
yield return true;
tmpBlocks.Clear();
GridTerminalSystem.GetBlocks(tmpBlocks);
var swp = bcP; bcP = bcC; bcC = swp; bcC.Clear();
tcVol.Clear();
int bcn = 0;
counted.Clear(); sources.Clear(); srcDock.Clear(); asmManaged.Clear(); asmLearn.Clear(); asmTypes.Clear(); allAsm.Clear(); refineries.Clear(); saveM.Clear();
for (int c = 0; c < 6; c++) typeCont[c].Clear();
var survival = new List<IMyAssembler>();
vitalN = 0;
for (int k = 0; k < 4; k++) { skipR[k] = 0; skipA[k] = 0; }
for (int i = 0; i < tmpBlocks.Count; i++)
{
if (Over()) yield return true;
var b = tmpBlocks[i];
if (b.Closed) continue;
bool mine = b.IsSameConstructAs(Me);
if (mine) bcn++;
if (!b.HasInventory) continue;
int[] sk = b is IMyRefinery ? skipR : b is IMyAssembler ? skipA : null;
if (!Owned(b)) { if (sk != null) sk[0]++; continue; }   // jamais un bloc d'un autre joueur
Peer dp = null;
if (!mine)
{
if (!useDocked) { if (sk != null) sk[1]++; continue; }
if (!gridPeer.TryGetValue(b.CubeGrid, out dp))
{
foreach (var p in others) if (b.IsSameConstructAs(p.blk) && (dp == null || p.role == 'S')) dp = p;
gridPeer[b.CubeGrid] = dp;
}
if (dp == null || dp.noZim) { if (sk != null) sk[1]++; continue; }
}
string tid = b.BlockDefinition.TypeIdString;
int tg = Tags(b);
bool manual = (tg & TG_MANUAL) != 0, locked = (tg & TG_LOCKED) != 0, hidden = (tg & TG_HIDDEN) != 0;
if (b is IMyReactor || b is IMyGasGenerator || b is IMyGasTank || b is IMyUserControllableGun
|| (b is IMyConveyorSorter && !b.BlockDefinition.SubtypeId.Contains("Sorter")))
{
if (mine) { vitalN++; if (!hidden) counted.Add(b); }
continue;
}
if (!hidden) { counted.Add(b); if (dp != null) blkPeer[b.EntityId] = dp; }
if (b is IMyAssembler)
{
var a = (IMyAssembler)b;
if (!a.IsFunctional) { skipA[3]++; continue; }
allAsm.Add(a);
if ((tg & TG_LEARN) != 0) asmLearn.Add(a);
else if (manual) skipA[2]++;
else { if (b.BlockDefinition.SubtypeId.Contains("Survival")) survival.Add(a); else { asmManaged.Add(a); if (mine) saveM.Add(b); } }
continue;
}
if (b is IMyRefinery)
{
if (manual) skipR[2]++;
else if (!b.IsFunctional) skipR[3]++;
else { refineries.Add((IMyRefinery)b); if (mine && !b.BlockDefinition.SubtypeId.Contains("Survival")) saveM.Add(b); }
continue;
}
if (b is IMyConveyorSorter || b is IMyCockpit) continue;
if (tid.Contains("Parachute") || tid.Contains("Vending") || tid.Contains("SafeZone") || tid.Contains("Store") || tid.Contains("Contract")) continue;
if (exclWelders && b is IMyShipWelder) continue;
if (exclGrinders && b is IMyShipGrinder) continue;
if (exclDrills && b is IMyShipDrill) continue;
if (locked) continue;
bool isType = false, own = dp != null && dp.ownM;
for (int c = 0; c < 6; c++) if ((tg & (TG_CAT << c)) != 0) { if (!own) typeCont[c].Add(b); isType = true; }
if (isType)
{
if (!own) { blkPeer.Remove(b.EntityId); continue; }
if (b is IMyCargoContainer) dp.cargo.Add(b);
continue;
}
if (!emptyOther && !SafeSource(b)) continue;
if (dp == null) sources.Add(b);
else
{
srcDock.Add(b);
if (b is IMyCargoContainer) dp.cargo.Insert(0, b);
else if (b is IMyShipConnector) dp.cargo.Add(b);
}
}
blockCount = bcn;
tmpBlocks.Clear();
if (asmManaged.Count == 0) asmManaged.AddRange(survival);
foreach (var a in allAsm) AddAsmType(a);
var sg = new List<string>();
foreach (var a in asmTypes) sg.Add(a.BlockDefinition.SubtypeId);
sg.Sort();
string ns = string.Join(",", sg);
if (ns != asmSig) { if (asmSig != "") noBP.Clear(); asmSig = ns; requeue = true; }
}
bool SafeSource(IMyTerminalBlock b)
{
return b is IMyCargoContainer || b is IMyShipConnector || b is IMyCollector || b is IMyShipDrill || b is IMyShipGrinder || b is IMyShipWelder;
}
void AddAsmType(IMyAssembler a)
{
foreach (var t in asmTypes) if (t.BlockDefinition.SubtypeId == a.BlockDefinition.SubtypeId) return;
asmTypes.Add(a);
}
void ScanAux()
{
sInfo = Surfaces(lcdInfo, true); sLog = Surfaces(lcdLog, true);
pStock = Panels(lcdStock); pCraft = Panels(lcdCraft);
pCraft.Sort((x, y) => { int a = LastNum(x.CustomName), b = LastNum(y.CustomName); return a != b ? a.CompareTo(b) : string.Compare(x.CustomName, y.CustomName, StringComparison.Ordinal); });
ClearScr();
for (int i = 0; i < 4; i++) scrDue[i] = clock;
}
IEnumerable<bool> Count()
{
totalsNew.Clear();
foreach (var p in others) p.haveNew.Clear();
for (int i = 0; i < counted.Count; i++)
{
if (Over()) yield return true;
var b = counted[i];
if (Gone(b)) continue;
Peer dp;
blkPeer.TryGetValue(b.EntityId, out dp);
var dict = dp != null ? dp.haveNew : totalsNew;
for (int k = 0; k < b.InventoryCount; k++)
{
itmp.Clear();
b.GetInventory(k).GetItems(itmp);
foreach (var it in itmp)
{
string key = Key(it.Type);
double v;
dict.TryGetValue(key, out v);
dict[key] = v + (double)it.Amount;
if (!known.Contains(key))
{
known.Add(key); storeDirty = true;
if (Craftable(key) && !recipes.ContainsKey(key) && !guessQueue.Contains(key)) guessQueue.Add(key);
}
}
}
}
var sw = totals; totals = totalsNew; totalsNew = sw;
foreach (var p in others) { var t = p.have; p.have = p.haveNew; p.haveNew = t; }
}
double Amount(string key) { double v; return totals.TryGetValue(key, out v) ? v : 0; }
bool Craftable(string key) { return !key.StartsWith(T_ORE + "/") && !key.StartsWith(T_INGOT + "/"); }
int Cat(string typeId)
{
if (typeId == T_ORE) return 0;
if (typeId == T_INGOT) return 1;
if (typeId == T_COMP) return 2;
if (typeId == T_AMMO) return 4;
if (typeId == T_OXY || typeId == T_GAS) return 5;
return 3;
}
IEnumerable<bool> Sort()
{
var assigned = new HashSet<int>();
bool full = sortN++ % 5 == 0;
keepLeft.Clear();
foreach (var p in others) keepLeft[p] = new Dictionary<string, double>(p.req);
for (int s = 0; s < 2; s++)
{
var list = s == 0 ? sources : srcDock;
for (int i = 0; i < list.Count; i++)
{
var b = list[i];
if (Gone(b)) continue;
Peer dp = null;
Dictionary<string, double> keep = null;
if (s == 1)
{
blkPeer.TryGetValue(b.EntityId, out dp);
if (dp == null || dp.noSort || dp.noZim) continue;
keepLeft.TryGetValue(dp, out keep);
}
for (int k = 0; k < b.InventoryCount; k++)
{
var inv = b.GetInventory(k);
if (inv.ItemCount == 0) continue;
itmp.Clear(); inv.GetItems(itmp);
for (int j = itmp.Count - 1; j >= 0; j--)
{
if (Over()) { yield return true; if (b.Closed) break; itmp.Clear(); inv.GetItems(itmp); if (j >= itmp.Count) j = itmp.Count - 1; if (j < 0) break; }
var it = itmp[j];
double amt = -1, kl;
string key = Key(it.Type);
if (keep != null && keep.TryGetValue(key, out kl) && kl > 0)
{
double a = (double)it.Amount;
if (kl >= a) { keep[key] = kl - a; continue; }
keep[key] = 0; amt = a - kl;
}
MoveItem(b, inv, j, it.Type, assigned, amt);
}
}
}
}
for (int c = 0; c < 6; c++)
for (int i = 0; i < typeCont[c].Count; i++)
{
var b = typeCont[c][i];
if (Gone(b)) continue;
var inv = b.GetInventory(0);
if (inv.ItemCount == 0) continue;
double vo;
if (!full && tcVol.TryGetValue(b.EntityId, out vo) && vo == VK(inv)) continue;
bool ok = true;
itmp.Clear(); inv.GetItems(itmp);
for (int j = itmp.Count - 1; j >= 0; j--)
{
if (Over()) { yield return true; if (b.Closed) break; itmp.Clear(); inv.GetItems(itmp); if (j >= itmp.Count) j = itmp.Count - 1; if (j < 0) break; }
int ic = Cat(itmp[j].Type.TypeId);
if (typeCont[ic].Contains(b)) continue;
if (!MoveItem(b, inv, j, itmp[j].Type, assigned, -1)) ok = false;
}
if (ok && !b.Closed) tcVol[b.EntityId] = VK(inv); else tcVol.Remove(b.EntityId);
}
foreach (var r in refineries) { if (Over()) yield return true; if (!Gone(r)) EmptyInv(r, 1); }
foreach (var a in asmManaged)
{
if (Over()) yield return true;
if (Gone(a)) continue;
if (a.Mode == MyAssemblerMode.Assembly) { EmptyInv(a, 1); if (a.IsQueueEmpty) EmptyInv(a, 0); }
else EmptyInv(a, 0);   // en demontage, les lingots sortent dans l'inventaire d'entree
}
foreach (var a in asmLearn) { if (Over()) yield return true; if (!Gone(a)) EmptyInv(a, 1); }
}
void EmptyInv(IMyTerminalBlock b, int k)
{
var inv = b.GetInventory(k);
if (inv == null || inv.ItemCount == 0) return;
Unwatch(b);
itmp2.Clear(); inv.GetItems(itmp2);
for (int j = itmp2.Count - 1; j >= 0; j--) MoveItem(b, inv, j, itmp2[j].Type, null, -1);
}
bool MoveItem(IMyTerminalBlock from, IMyInventory inv, int idx, MyItemType t, HashSet<int> assigned, double amt)
{
int c = Cat(t.TypeId);
if (c == 5 && hasShip) return true;
var dest = FindDest(c, from, inv, t);
if (dest == null && autoAssign && assigned != null && !assigned.Contains(c))
{
assigned.Add(c);
if (AutoAssign(c, from)) dest = FindDest(c, from, inv, t);
}
if (dest == null) { Warn(L("noCont") + L("cat" + c)); return false; }
if (Whole(t) && amt > 0) amt = Math.Floor(amt);
if (amt == 0) return true;
double pre = VK(dest);
if (!inv.TransferItemTo(dest, idx, null, true, amt < 0 ? (MyFixedPoint?)null : (MyFixedPoint)amt)) return false;
transfers++;
Touch(dest, pre);
return true;
}
IMyInventory FindDest(int c, IMyTerminalBlock from, IMyInventory src, MyItemType t)
{
foreach (var d in typeCont[c])
{
if (d == from || Gone(d)) continue;
var di = d.GetInventory(0);
if (Full(di)) continue;
if (!src.CanTransferItemTo(di, t)) continue;
return di;
}
return null;
}
bool AutoAssign(int c, IMyTerminalBlock exclude)
{
IMyTerminalBlock best = null; double bestVol = double.MaxValue;
foreach (var b in sources)
{
if (b == exclude || !(b is IMyCargoContainer) || Gone(b)) continue;
double v = (double)b.GetInventory(0).CurrentVolume;
if (v < bestVol) { bestVol = v; best = b; }
}
if (best == null) return false;
best.CustomName = best.CustomName + " " + CAT_DEF[c][Math.Min(lang, CAT_DEF[c].Length - 1)];
sources.Remove(best);
typeCont[c].Add(best);
Log(L("assigned") + best.CustomName, cInfo);
return true;
}
bool Full(IMyInventory i) { return (double)i.CurrentVolume >= (double)i.MaxVolume * 0.98; }
double Pull(MyItemType t, IMyInventory to, double amount)
{
double moved = 0;
bool whole = Whole(t);
if (whole) amount = Math.Floor(amount);
if (amount <= 0) return 0;
for (int s = 0; s < 2; s++)
foreach (var b in s == 0 ? typeCont[Cat(t.TypeId)] : sources)
{
if (Gone(b)) continue;
var inv = b.GetInventory(0);
if (inv == to || (double)inv.GetItemAmount(t) <= 0 || !inv.CanTransferItemTo(to, t)) continue;
itmp2.Clear(); inv.GetItems(itmp2);
for (int j = itmp2.Count - 1; j >= 0; j--)
{
if (itmp2[j].Type != t) continue;
double a = Math.Min(amount - moved, (double)itmp2[j].Amount);
if (whole) a = Math.Floor(a);
if (a <= 0) break;
double pre = VK(inv);
if (inv.TransferItemTo(to, j, null, true, (MyFixedPoint)a)) { moved += a; transfers++; Touch(inv, pre); }
if (moved >= amount - 0.0001) return moved;
}
}
return moved;
}
IEnumerable<bool> Resupply()
{
var dem = new Dictionary<string, double>();
foreach (var p in others)
{
if (p.noZim) continue;
foreach (var r in p.rq) if (r[1] != "") { double n = Need(p, r), v; if (n <= 0) continue; dem.TryGetValue(r[1], out v); dem[r[1]] = v + n; }
}
foreach (var p in others)
{
if (p.noZim || p.rq.Count == 0) continue;
var ack = new StringBuilder();
foreach (var r in p.rq.ToArray())
{
if (Over()) yield return true;
string st;
if (r[1] == "") st = "?";
else
{
double need = Need(p, r);
if (need <= 0) st = "ok";
else if (p.cargo.Count == 0) st = "nocargo";
else
{
var t = Type(r[1]);
double avail = Amount(r[1]), d;
dem.TryGetValue(r[1], out d);
double give = d <= avail ? need : need * avail / d;
if (Whole(t)) give = Math.Floor(give);
double mv = 0;
foreach (var b in p.cargo)
{
if (mv >= give - 0.001) break;
if (!Gone(b)) mv += Pull(t, b.GetInventory(0), give - mv);
}
if (mv > 0)
{
Log(L("sent") + Num(mv) + " " + Name(r[1], false) + " -> " + p.name, cInfo);
Dbg("XFER", "normal", "ravitaillement", "", "", Num(mv) + " " + Sub(r[1]) + " -> " + p.name);
}
st = mv >= need - 0.001 ? "+" + Num(mv) : avail < 1 ? "none" : "short";
}
}
ack.Append(r[0]).Append('=').Append(st).Append(';');
}
string am = ack.ToString();
if (am != p.ack || clock - p.ackAt > 30) { p.ack = am; p.ackAt = clock; Uc(p.adr, "ACK|" + p.seq + "|" + am); }
}
}
double Need(Peer p, string[] r) { double h; p.have.TryGetValue(r[1], out h); return I(r[2]) - h; }
IEnumerable<bool> Refine()
{
if (refineries.Count == 0) yield break;
var st = new HashSet<string>();
for (int s = 0; s < 2; s++)
{
var l = s == 0 ? typeCont[0] : sources;
for (int i = 0; i < l.Count; i++)
{
if (Over()) yield return true;
if (i >= l.Count) break;
var b = l[i];
if (Gone(b)) continue;
var iv = b.GetInventory(0);
if (iv.ItemCount == 0) continue;
itmp2.Clear(); iv.GetItems(itmp2);
foreach (var it in itmp2) if (it.Type.TypeId == T_ORE) st.Add(Key(it.Type));
}
}
if (st.Count == 0) yield break;
var ores = new List<string>();
foreach (var p in orePriority) { string k = T_ORE + "/" + p; if (st.Contains(k) && !ores.Contains(k)) ores.Add(k); }
var rest = new List<string>();
foreach (var k in st) if (!ores.Contains(k)) rest.Add(k);
rest.Sort((x, y) => Amount(T_INGOT + "/" + Sub(x)).CompareTo(Amount(T_INGOT + "/" + Sub(y))));
ores.AddRange(rest);
for (int i = 0; i < refineries.Count; i++)
{
if (Over()) yield return true;
if (i >= refineries.Count) break;
var r = refineries[i];
bool ours = offWhy.ContainsKey(r.EntityId);
if (Gone(r) || (!r.Enabled && !ours)) continue;
var inv = r.GetInventory(0);
double max = (double)inv.MaxVolume, cur = (double)inv.CurrentVolume, target = max * refFill / 100.0;
if (cur >= target * 0.5) continue;
foreach (var k in ores)
{
var t = Type(k);
if (!inv.CanItemsBeAdded(1, t)) continue;   // minerai qu'elle ne sait pas traiter (glace...)
double vol = 0.00037;
try { vol = t.GetItemInfo().Volume; } catch { }
if (vol <= 0) vol = 0.00037;
double amt = Math.Floor((target - cur) / vol);
if (amt < 1) break;
if (ours) { Wake(r); ours = false; }
if (Pull(t, inv, amt) > 0) break;
}
}
}
IEnumerable<bool> Saving()
{
bool newMat = false;
foreach (var kv in totals)
{
if (!kv.Key.StartsWith(T_INGOT)) continue;
double o;
if (!lastIng.TryGetValue(kv.Key, out o) || kv.Value > o + 0.5) newMat = true;
lastIng[kv.Key] = kv.Value;
}
int nOff = 0, nOn = 0;
foreach (var b in saveM)
{
if (Over()) yield return true;
if (Gone(b)) continue;
var f = (IMyFunctionalBlock)b;
long id = b.EntityId;
int why;
bool ours = offWhy.TryGetValue(id, out why);
if (f.Enabled && ours) { offWhy.Remove(id); offAt.Remove(id); ours = false; storeDirty = true; }
if (!f.Enabled && !ours) { since.Remove(id); continue; }
var a = b as IMyAssembler;
if (a != null && a.CooperativeMode) { if (ours && Wake(b)) nOn++; since.Remove(id); continue; }
bool work = a == null ? b.GetInventory(0).ItemCount > 0 : !a.IsQueueEmpty;
if (ours)
{
double t0; offAt.TryGetValue(id, out t0);
if (work && (why == 1 || newMat || clock - t0 >= retrySec)) { if (Wake(b)) nOn++; }
else if (!work && why == 2) offWhy[id] = 1;
continue;
}
bool stuck = work && a != null && !a.IsProducing;
if (work && !stuck) { since.Remove(id); continue; }
double s0;
if (!since.TryGetValue(id, out s0)) { since[id] = clock; continue; }
if (clock - s0 < (stuck ? stuckSec : idleSec)) continue;
f.Enabled = false;
offWhy[id] = stuck ? 2 : 1; offAt[id] = clock; since.Remove(id);
storeDirty = true; nOff++;
}
if (nOff + nOn > 0) { Log(L("savLog") + "-" + nOff + " / +" + nOn, cInfo); Dbg("EVT", "normal", "economie", "", "", "off " + nOff + " on " + nOn); infoDirty = true; }
}
bool Wake(IMyTerminalBlock b)
{
if (!offWhy.Remove(b.EntityId)) return false;
offAt.Remove(b.EntityId);
var f = b as IMyFunctionalBlock;
if (f != null && !f.Closed) f.Enabled = true;
storeDirty = true;
return true;
}
void WakeAll()
{
if (offWhy.Count == 0) return;
foreach (var id in offWhy.Keys)
{
var f = GridTerminalSystem.GetBlockWithId(id) as IMyFunctionalBlock;
if (f != null && !f.Closed) f.Enabled = true;
}
offWhy.Clear(); offAt.Clear(); since.Clear();
storeDirty = true; infoDirty = true;
Log(L("savLog") + L("savWake"), cInfo);
}
IEnumerable<bool> Guess()
{
foreach (var kv in manualRecipes)
{
string cur;
if (!recipes.TryGetValue(kv.Key, out cur) || cur != kv.Value) { recipes[kv.Key] = kv.Value; noBP.Remove(kv.Key); storeDirty = true; }
if (!known.Contains(kv.Key)) { known.Add(kv.Key); storeDirty = true; }
}
if (asmTypes.Count == 0) yield break;
if (requeue)
{
requeue = false;
int n = 0;
var ks = new List<string>(known);   // copie : "known" peut changer pendant une pause
foreach (var k in ks)
{
if (++n % 50 == 0 && Over()) yield return true;
if (Craftable(k) && !recipes.ContainsKey(k) && !noBP.Contains(k) && !guessQueue.Contains(k)) guessQueue.Add(k);
}
}
while (guessQueue.Count > 0)
{
string key = guessQueue[0];
guessQueue.RemoveAt(0);
if (recipes.ContainsKey(key) || noBP.Contains(key)) continue;
string sub = Sub(key);
var names = new List<string> { sub };
foreach (var st in G_STRIP)
if (sub.Length > st.Length + 1 && sub.EndsWith(st))
{
string nb = sub.Substring(0, sub.Length - st.Length);
if (!names.Contains(nb)) names.Add(nb);
}
string found = null;
foreach (var pre in G_PRE)
{
foreach (var nm in names)
{
foreach (var sf in G_SUF)
{
if (Over()) yield return true;
string id = BP + pre + nm + sf;
if (CanCraft(id)) { found = id; break; }
}
if (found != null) break;
}
if (found != null) break;
}
for (int p = 10; p <= 200 && found == null; p += 5)
{
string pre = "Position" + p.ToString("0000") + "_";
foreach (var nm in names)
{
for (int si = 0; si < 3; si++)
{
if (Over()) yield return true;
string id = BP + pre + nm + G_SUF[si];
if (CanCraft(id)) { found = id; break; }
}
if (found != null) break;
}
}
if (found != null) { recipes[key] = found; Log(L("guessed") + Name(key, false), cOk); }
else noBP.Add(key);
storeDirty = true;
}
}
bool CanCraft(string bpId)
{
MyDefinitionId d;
try { if (!MyDefinitionId.TryParse(bpId, out d)) return false; } catch { return false; }
foreach (var a in asmTypes)
{
if (Gone(a)) continue;
try { if (a.CanUseBlueprint(d)) return true; } catch { }
}
return false;
}
void LearnPass(List<IMyAssembler> l)
{
for (int i = 0; i < l.Count; i++)
{
var a = l[i];
if (Gone(a)) continue;
Watch w;
if (!watch.TryGetValue(a.EntityId, out w)) { w = new Watch(); watch[a.EntityId] = w; }
if (!a.IsProducing || a.Mode != MyAssemblerMode.Assembly || a.Repeating) { w.valid = false; continue; }
qtmp.Clear(); a.GetQueue(qtmp);
if (qtmp.Count == 0) { w.valid = false; continue; }
var h = qtmp[0];
string bp = h.BlueprintId.ToString();
double y;
if (yieldOf.TryGetValue(bp, out y) && (Tags(a) & TG_LEARN) == 0) { w.valid = false; continue; }
OutSum(a, curOut);
if (w.valid && h.ItemId == w.id && bp == w.bp)
{
double du = w.amt - (double)h.Amount;
if (du > 0)
{
string inc = null; double di = 0; bool multi = false;
foreach (var kv in curOut)
{
double prev; w.outp.TryGetValue(kv.Key, out prev);
if (kv.Value > prev + 0.0001) { if (inc == null) { inc = kv.Key; di = kv.Value - prev; } else multi = true; }
}
if (inc != null && !multi) Learn(inc, bp, di / du, a);
}
}
w.bp = bp; w.id = h.ItemId; w.amt = (double)h.Amount;
var tt = w.outp; w.outp = curOut; curOut = tt;
w.valid = true;
}
}
void OutSum(IMyAssembler a, Dictionary<string, double> d)
{
d.Clear();
itmp2.Clear(); a.GetInventory(1).GetItems(itmp2);
foreach (var it in itmp2)
{
string k = Key(it.Type);
double v; d.TryGetValue(k, out v); d[k] = v + (double)it.Amount;
}
}
void Learn(string key, string bp, double ratio, IMyAssembler a)
{
if (manualRecipes.ContainsKey(key)) return;
ratio = ratio < 1.5 ? 1 : Math.Round(ratio);
string old;
bool isNew = !recipes.TryGetValue(key, out old) || old != bp || !confirmed.Contains(key);
var wrong = new List<string>();
foreach (var kv in recipes) if (kv.Value == bp && kv.Key != key) wrong.Add(kv.Key);
foreach (var wk in wrong) { recipes.Remove(wk); confirmed.Remove(wk); noBP.Add(wk); }
recipes[key] = bp; noBP.Remove(key); known.Add(key); confirmed.Add(key);
double oy;
if (!yieldOf.TryGetValue(bp, out oy) || ratio > oy) { yieldOf[bp] = ratio; isNew = true; }
if (!isNew) return;
storeDirty = true;
Log(L("learned") + Name(key, false) + (ratio != 1 ? " (x" + ratio + ")" : ""), cOk);
if (Has(a.CustomName, kwLearn) && !Has(a.CustomName, kwLearnMany))
{
string n = a.CustomName;
foreach (var k in kwLearn) n = n.Replace(" " + k, "").Replace(k, "");
a.CustomName = n.Trim();
}
}
void Unwatch(IMyTerminalBlock b) { Watch w; if (watch.TryGetValue(b.EntityId, out w)) w.valid = false; }
double Yield(string bp) { double y; return yieldOf.TryGetValue(bp, out y) && y >= 1 ? y : 1; }
IEnumerable<bool> Craft()
{
itemStatus.Clear(); itemWant.Clear();
var panels = pCraft;
if (panels.Count == 0 || !craftOn) yield break;
if (asmManaged.Count == 0) { Warn(L("noAsmAll")); yield break; }
var disp = new Dictionary<string, string>();
var subCount = SubCounts();
foreach (var k in known)
{
if (!Craftable(k)) continue;
if (!recipes.ContainsKey(k) && !showNoBP) continue;
disp[DispName(k, subCount).ToLower()] = k;
}
var cfg = (IMyTerminalBlock)panels[0];
var quotas = new Dictionary<string, Quota>();
var seen = new HashSet<string>();
var qsb = new StringBuilder();
foreach (var qp in panels) if (!Gone(qp)) qsb.Append(qp.CustomData).Append('\n');
string qcd = qsb.ToString();
if (qcd != quotaCd)
{
quotaCd = qcd; quotaLines.Clear();
foreach (var raw in qcd.Split('\n'))
{
string line = raw.Trim();
if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
int eq = line.IndexOf('=');
if (eq <= 0) continue;
string v0 = line.Substring(eq + 1);
int hc = v0.IndexOfAny(new[] { '#', ';' });
if (hc >= 0) v0 = v0.Substring(0, hc);
quotaLines.Add(new[] { line.Substring(0, eq).Trim().ToLower(), v0.Trim().ToUpper() });
}
}
foreach (var ql in quotaLines)
{
string name = ql[0];
seen.Add(name);
string key;
if (!disp.TryGetValue(name, out key) || quotas.ContainsKey(key)) continue;
string val = ql[1];
var q = new Quota();
string num = "";
foreach (char ch in val) { if (char.IsDigit(ch)) num += ch; else if (num.Length > 0) break; }
double w;
if (num.Length > 0 && double.TryParse(num, out w))
{
if (val.Contains("K")) w *= 1000;
q.want = w;
}
string flags = val.Replace("K", "");
q.a = flags.Contains("A"); q.d = flags.Contains("D"); q.p = flags.Contains("P");
quotas[key] = q;
}
var add = new List<string>();
foreach (var kv in disp) if (!seen.Contains(kv.Key)) add.Add(DispName(kv.Value, subCount) + "=    # " + Name(kv.Value, false));
if (add.Count > 0)
{
add.Sort();
string cd = cfg.CustomData;
if (cd.Trim().Length == 0) cd = "# " + L("quotaHelp");
cfg.CustomData = cd.TrimEnd('\n') + "\n" + string.Join("\n", add);
}
yield return true;
foreach (var a in asmManaged)
if (!Gone(a) && a.IsQueueEmpty && a.Mode == MyAssemblerMode.Disassembly && (Tags(a) & TG_DECRAFT) == 0) a.Mode = MyAssemblerMode.Assembly;
var qAsm = new Dictionary<string, double>();
var qDis = new Dictionary<string, double>();
foreach (var a in allAsm)
{
if (Gone(a)) continue;
qtmp.Clear(); a.GetQueue(qtmp);
var dict = a.Mode == MyAssemblerMode.Assembly ? qAsm : qDis;
foreach (var pi in qtmp)
{
string id = pi.BlueprintId.ToString();
double v; dict.TryGetValue(id, out v); dict[id] = v + (double)pi.Amount;
}
}
foreach (var kv in disp)
{
if (Over()) yield return true;
string key = kv.Value;
Quota q;
if (!quotas.TryGetValue(key, out q) || q.want < 0) { itemStatus[key] = "off"; continue; }
itemWant[key] = q.want;
string bp;
if (!recipes.TryGetValue(key, out bp)) { itemStatus[key] = "nobp"; continue; }
double have = Amount(key);
double inQ, inD, yl = Yield(bp);
qAsm.TryGetValue(bp, out inQ);
qDis.TryGetValue(bp, out inD);
inQ *= yl; inD *= yl;
string st = "ok";
if (have < q.want * (1 - craftMargin))
{
double need = Math.Ceiling((q.want - have - inQ) / yl);
if (need > 0) { if (QueueCraft(bp, need, q.p)) Log(L("queued") + need * yl + " " + Name(key, false), cWarn); }
st = "craft";
}
else if (have > q.want * (1 + decraftMargin) && !q.a && (q.d || (decraftOn && !key.StartsWith(T_AMMO))))
{
double extra = Math.Floor((have - q.want - inD) / yl);
if (extra > 0 && inD == 0) { if (QueueDecraft(bp, extra)) Log(L("queuedD") + extra * yl + " " + Name(key, false), cDec); }
st = "decraft";
}
itemStatus[key] = st;
}
}
class Quota { public double want = -1; public bool a, d, p; }
Dictionary<string, int> SubCounts()
{
var sc = new Dictionary<string, int>();
foreach (var k in known)
{
if (!Craftable(k)) continue;
int n; sc.TryGetValue(Sub(k), out n); sc[Sub(k)] = n + 1;
}
return sc;
}
string DispName(string key, Dictionary<string, int> subCount)
{
int n;
subCount.TryGetValue(Sub(key), out n);
return n > 1 ? Short(key) : Sub(key);
}
bool QueueCraft(string bpId, double amount, bool prio)
{
MyDefinitionId d;
if (!MyDefinitionId.TryParse(bpId, out d)) return false;
var ok = new List<IMyAssembler>();
foreach (var a in asmManaged)
{
if (Gone(a) || (Tags(a) & TG_DECRAFT) != 0) continue;
if (a.Mode == MyAssemblerMode.Disassembly && !a.IsQueueEmpty) continue;
bool can = false;
try { can = a.CanUseBlueprint(d); } catch { }
if (can) ok.Add(a);
}
if (ok.Count == 0) { Warn(L("noAsm") + bpId.Replace(BP, "")); return false; }
if (!splitCraft)
{
ok.Sort((x, y) => QueueSize(x).CompareTo(QueueSize(y)));
ok.RemoveRange(1, ok.Count - 1);
}
double per = Math.Ceiling(amount / ok.Count);
foreach (var a in ok)
{
if (amount <= 0) break;
double n = Math.Min(per, amount);
if (a.Mode != MyAssemblerMode.Assembly) a.Mode = MyAssemblerMode.Assembly;
a.CooperativeMode = false; a.Repeating = false;
if (prio) a.InsertQueueItem(0, d, n); else a.AddQueueItem(d, n);
Unwatch(a); Wake(a);
amount -= n;
}
return true;
}
bool QueueDecraft(string bpId, double amount)
{
MyDefinitionId d;
if (!MyDefinitionId.TryParse(bpId, out d)) return false;
IMyAssembler pick = null;
foreach (var a in asmManaged)
{
if (Gone(a) || (Tags(a) & TG_DECRAFT) == 0) continue;
bool can = false; try { can = a.CanUseBlueprint(d); } catch { }
if (can) { pick = a; break; }
}
if (pick == null)
foreach (var a in asmManaged)
{
if (Gone(a) || (Tags(a) & TG_CRAFTONLY) != 0 || !a.IsQueueEmpty) continue;
bool can = false; try { can = a.CanUseBlueprint(d); } catch { }
if (can) { pick = a; break; }
}
if (pick == null) return false;
if (pick.Mode != MyAssemblerMode.Disassembly)
{
if (!pick.IsQueueEmpty) return false;
pick.Mode = MyAssemblerMode.Disassembly;
}
pick.CooperativeMode = false; pick.Repeating = false;
pick.AddQueueItem(d, amount);
Unwatch(pick); Wake(pick);
return true;
}
double QueueSize(IMyAssembler a)
{
qtmp.Clear(); a.GetQueue(qtmp);
double s = 0; foreach (var q in qtmp) s += (double)q.Amount;
return s;
}
void Skipped(int[] s)
{
for (int k = 0; k < 4; k++)
if (s[k] > 0) A("  +" + s[k] + " " + L("skip" + k), cWarn);
}
string P(int v) { return v < 0 ? "-" : v + "%"; }
void DrawInfo()
{
infoDirty = false;
if (sInfo.Count == 0) return;
int half = (int)(cols * 0.45);
lns.Clear();
Head(L("title") + " Master " + VERSION);
A(L("role"), cText, standby ? L("standby") : forcedMe ? L("activeF") : L("active"), standby ? cWarn : cOk);
if (standby) A("  " + L("masterIs") + masterName, cWarn);
Sub2(L("containers"));
for (int c = 0; c < 6; c++)
{
double cu = 0, mx = 0;
foreach (var b in typeCont[c]) { if (Gone(b)) continue; var iv = b.GetInventory(0); cu += (double)iv.CurrentVolume; mx += (double)iv.MaxVolume; }
double fr = mx > 0 ? cu / mx : 0;
A(Pad(typeCont[c].Count + "x " + L("cat" + c), half), typeCont[c].Count > 0 ? cText : cDim, mx > 0 ? Math.Round(fr * 100) + "%" : "-", mx > 0 ? FillCol(fr) : cDim, (float)fr, FillCol(fr));
}
Sub2(L("machines"));
A(L("assemblers"), cText, asmManaged.Count + (asmLearn.Count > 0 ? " +" + asmLearn.Count + " learn" : ""), cTitle);
Skipped(skipA);
A(L("refineries"), cText, refineries.Count.ToString(), cTitle);
Skipped(skipR);
if (saveOn) A(L("saving"), cText, offWhy.Count + " " + L("off"), offWhy.Count > 0 ? cInfo : cDim);
A(L("recipesT"), cText, recipes.Count + " / " + craftN, cTitle);
Sub2(L("ships"));
if (peers.Count == 0) A(" " + L("nothing"), cDim);
foreach (var p in peers.Values)
{
bool here = OnMyConstruct(p);
string st = here ? L("here") : p.noZim ? "[No ZIM]" : p.ownM ? L("ownM") : p.noSort ? "[No Sorting]" : L("docked");
A(" " + p.role + " " + p.name, cText, st, here ? cDim : cInfo);
if (p.role == 'S')
A("   O2 " + P(p.o2) + "  H2 " + P(p.h2) + "  Bat " + P(p.bat) + (p.combat ? "  COMBAT" : ""), p.combat ? cBad : cDim);
if (p.warns > 0) A("   ! " + p.warn1 + (p.warns > 1 ? " (+" + (p.warns - 1) + ")" : ""), cWarn);
}
A(L("perf"), cText, (degLevel > 0 ? L("degraded") + " " : "") + avgMs.ToString("0.00") + " ms", degLevel > 0 ? cWarn : cOk);
Sub2(L("warnings"));
var ws = Warnings(-1);
if (ws.Count == 0) A(" " + L("noWarn"), cOk);
foreach (var w in ws) A(" ! " + w, cBad);
foreach (var s in sInfo) Draw(s, 0);
}
void DrawLog()
{
if (sLog.Count == 0) return;
lns.Clear();
Head(L("log"));
if (logLines.Count == 0) A(L("nothing"), cDim);
for (int i = 0; i < logLines.Count; i++) A(logLines[i], logCols[i]);
foreach (var s in sLog) Draw(s, 0);
}
IEnumerable<bool> DrawStock()
{
foreach (var p in pStock)
{
if (Gone(p)) continue;
lns.Clear();
string cd = p.CustomData;
if (cd.Trim().Length == 0) { cd = "# " + L("stockHelp") + "\n" + L("cat1") + "\n" + L("cat2") + "\n" + L("cat0") + "\n" + L("cat4"); p.CustomData = cd; }
var filters = new List<string>();
foreach (var l in cd.Split('\n')) if (l.Trim().Length > 0 && !l.Trim().StartsWith("#")) filters.Add(l.Trim());
if (filters.Count == 0) { Head("Stock"); A(L("stockHelp"), cDim); Draw(p, 0); continue; }
var secs = new List<List<string>>();
var plains = new List<bool>();
int total = 0;
foreach (var fl in filters)
{
int fc = CatFromName(fl);
var keys = new List<string>();
foreach (var kv in totals)
{
bool m = fc >= 0 ? Cat(kv.Key.Substring(0, kv.Key.IndexOf('/'))) == fc
: Sub(kv.Key).IndexOf(fl, StringComparison.OrdinalIgnoreCase) >= 0 || Name(kv.Key, false).IndexOf(fl, StringComparison.OrdinalIgnoreCase) >= 0;
if (m) keys.Add(kv.Key);
}
bool plain = fc >= 0;
keys.Sort((x, y) => string.Compare(Name(x, plain), Name(y, plain), StringComparison.OrdinalIgnoreCase));
secs.Add(keys); plains.Add(plain);
total += 1 + keys.Count;
}
bool two = total > Rows(p);
int nw = two ? Math.Max(6, (int)(cols * 0.48) - 7) : cols - 8;
for (int si = 0; si < filters.Count; si++)
{
Head(filters[si]);
var ks = secs[si];
bool pl = plains[si];
for (int j = 0; j < ks.Count; j += two ? 2 : 1)
{
double v1 = totals[ks[j]];
var ln = A(Pad(Name(ks[j], pl), nw), cText);
if (!two) { ln.r = Num(v1); ln.rc = v1 < 1 ? cBad : cOk; continue; }
ln.m = Num(v1); ln.mc = v1 < 1 ? cBad : cOk; ln.mx = 0.48f;
if (j + 1 < ks.Count) { double v2 = totals[ks[j + 1]]; ln.t2 = Pad(Name(ks[j + 1], pl), nw); ln.r = Num(v2); ln.rc = v2 < 1 ? cBad : cOk; }
}
}
Draw(p, 0);
if (Over()) yield return true;
}
}
void DrawCraft()
{
if (pCraft.Count == 0) return;
int nameW = Math.Max(8, (int)(cols * 0.46));
var items = new List<Ln>();
var keys = new List<string>(itemStatus.Keys);
keys.Sort((x, y) => string.Compare(Name(x, false), Name(y, false), StringComparison.OrdinalIgnoreCase));
foreach (var k in keys)
{
string st = itemStatus[k];
bool off = st == "off";
if (off && !showAll) continue;
double want;
bool hw = itemWant.TryGetValue(k, out want);
Color col = off ? cDim : st == "ok" ? cOk : st == "craft" ? cWarn : st == "decraft" ? cDec : cBad;
string stt = off ? "-" : st == "ok" ? L("stOK") : st == "craft" ? L("stCraft") : st == "decraft" ? L("stDecraft") : L("stNoBP");
double have = Amount(k);
var rl = new Ln();
rl.t = Pad(Name(k, false), nameW); rl.c = off ? cDim : cText; rl.r = stt; rl.rc = col;
rl.m = Num(have) + " / " + (hw ? Num(want) : "-"); rl.mc = off ? cDim : have >= want ? cOk : cWarn;
items.Add(rl);
}
int idx = 0, n = pCraft.Count;
for (int pi = 0; pi < n; pi++)
{
var p = pCraft[pi];
if (Gone(p)) continue;
bool last = pi == n - 1;
lns.Clear();
Head(L("title") + " - Autocraft" + (n > 1 ? "  " + (pi + 1) + "/" + n : ""));
var hl = A(L("item"), cDim, L("state"), cDim);
hl.m = L("haveWant"); hl.mc = cDim;
if (pi == 0 && standby) A(L("standby") + " - " + L("masterIs") + masterName, cWarn);
if (pi == 0 && items.Count == 0) A(L("noQuota"), cDim);
int room = Rows(p) - lns.Count - (last ? 1 : 0);
if (last && items.Count - idx > room) room--;                 // une ligne pour "+N"
for (int r = 0; r < room && idx < items.Count; r++, idx++) lns.Add(items[idx]);
if (last)
{
if (idx < items.Count) A("+" + (items.Count - idx) + L("moreScr"), cWarn);
A(L("quotaHelp"), cDim);
}
Draw(p, 0);
}
}
int CraftableCount() { int n = 0; foreach (var k in known) if (Craftable(k)) n++; return n; }
int LastNum(string s)
{
int e = s.Length;
while (e > 0 && !char.IsDigit(s[e - 1])) e--;
int b = e;
while (b > 0 && char.IsDigit(s[b - 1])) b--;
int v;
return e > b && int.TryParse(s.Substring(b, e - b), out v) ? v : 0;
}
void EchoStatus()
{
var sb = esb; sb.Clear();
sb.Append("ZIM Master ").Append(VERSION).Append(" [").Append(LANG_CODES[lang]).Append("]\n")
.Append(standby ? L("standby") + " - " + L("masterIs") + masterName : L("active")).Append("\n")
.Append(L("task")).Append(": ").Append(cur >= 0 ? TIER_NAME[cur] : "-").Append(" / ").Append(step).Append("\nZIM: ").Append(peers.Count)
.Append("  ").Append(recipes.Count).Append(" ").Append(L("recipes")).Append("\nAvg ").Append(avgMs.ToString("0.000")).Append(" ms  Peak ")
.Append(peakInstr).Append(degLevel > 0 ? "  " + L("degraded") : "").Append(errors > 0 ? "  Err " + errors : "").Append("\n");
foreach (var w in warnShown) sb.Append("! ").Append(w).Append("\n");
if (logLines.Count > 0) sb.Append(logLines[0]);
echoCache = sb.ToString();
}
string Pick(string[] v) { return lang < v.Length && v[lang].Length > 0 ? v[lang] : v[0]; }
string Name(string key, bool plain)
{
string ck = (plain ? "1" : "0") + key, res;
if (nameCache.TryGetValue(ck, out res)) return res;
res = MakeName(key, plain);
nameCache[ck] = res;
return res;
}
string MakeName(string key, bool plain)
{
string sub = Sub(key), ov;
if (userNames.TryGetValue(sub.ToLower(), out ov) || userNames.TryGetValue(Short(key).ToLower(), out ov)) return ov;
int sl = key.IndexOf('/');
string type = sl < 0 ? "" : key.Substring(0, sl);
string[] v;
if (type == T_ORE)
{
if (nameO.TryGetValue(sub, out v)) return Pick(v);
string el = nameE.TryGetValue(sub, out v) ? Pick(v) : Pretty(sub);
return plain ? el : L("oreF").Replace("{0}", el);
}
if (type == T_INGOT)
{
if (nameI.TryGetValue(sub, out v)) return Pick(v);
string el = nameE.TryGetValue(sub, out v) ? Pick(v) : Pretty(sub);
return plain ? el : L("ingotF").Replace("{0}", el);
}
if (nameN.TryGetValue(sub, out v)) return Pick(v);
if (nameM.TryGetValue(sub, out v)) return L(v[1]).Replace("{0}", v[0]);
string tn = ToolName(sub);
return tn ?? Pretty(sub);
}
string ToolName(string sub)
{
if (!sub.EndsWith("Item")) return null;
foreach (var b in TOOLS)
{
if (!sub.StartsWith(b) || sub.Length < b.Length + 4) continue;
string mid = sub.Substring(b.Length, sub.Length - b.Length - 4);
int tier = 1;
if (mid.Length > 0 && !int.TryParse(mid, out tier)) continue;
string bn = Pick(nameN[b]);
return tier <= 1 ? bn : L("tier" + Math.Min(tier, 4)).Replace("{0}", bn);
}
return null;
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
int CatFromName(string f)
{
for (int c = 0; c < 6; c++)
{
foreach (var k in catKw[c]) if (string.Equals(k, f, StringComparison.OrdinalIgnoreCase)) return c;
foreach (var t in TR["cat" + c]) if (string.Equals(t, f, StringComparison.OrdinalIgnoreCase)) return c;
}
return -1;
}
void InitText()
{
foreach (var line in TR_DATA.Split('\n'))
{
var p = line.TrimEnd('\r').Split('|');
if (p.Length < 2) continue;
var v = new string[p.Length - 1];
Array.Copy(p, 1, v, 0, v.Length);
TR[p[0]] = v;
}
foreach (var line in ITEM_DATA.Split('\n'))
{
var p = line.TrimEnd('\r').Split('|');
if (p.Length < 4) continue;
if (p[0] == "M") { nameM[p[1]] = new[] { p[2], p[3] }; continue; }
var v = new string[p.Length - 2];
Array.Copy(p, 2, v, 0, v.Length);
if (p[0] == "E") nameE[p[1]] = v;
else if (p[0] == "O") nameO[p[1]] = v;
else if (p[0] == "I") nameI[p[1]] = v;
else nameN[p[1]] = v;
}
}
string StorageString()
{
var sb = new StringBuilder();
foreach (var k in known) sb.Append("K|").Append(k).Append("\n");
foreach (var kv in recipes) sb.Append("R|").Append(kv.Key).Append("|").Append(kv.Value).Append("\n");
foreach (var k in noBP) sb.Append("N|").Append(k).Append("\n");
foreach (var k in confirmed) sb.Append("C|").Append(k).Append("\n");
foreach (var kv in yieldOf) sb.Append("Y|").Append(kv.Key).Append("|").Append(kv.Value).Append("\n");
if (forcedMe) sb.Append("F|1\n");
foreach (var kv in offWhy) sb.Append("P|").Append(kv.Key).Append('|').Append(kv.Value).Append('\n');
foreach (var l in dbg) sb.Append("D|").Append(l).Append("\n");
return sb.ToString();
}
void LoadStorage()
{
if (string.IsNullOrEmpty(Storage)) return;
foreach (var line in Storage.Split('\n'))
{
if (line.StartsWith("F|")) { forcedMe = true; continue; }
if (line.StartsWith("P|"))
{
var q = line.Split('|');
long id; int w;
if (q.Length >= 3 && long.TryParse(q[1], out id) && int.TryParse(q[2], out w)) { offWhy[id] = w; offAt[id] = 0; }
continue;
}
if (line.StartsWith("D|")) { dbg.Add(line.Substring(2)); continue; }
var p = line.Split('|');
if (p.Length < 2 || p[1].IndexOf('/') < 0) continue;
if (p[0] == "K") known.Add(p[1]);
else if (p[0] == "R" && p.Length >= 3) { recipes[p[1]] = p[2]; known.Add(p[1]); }
else if (p[0] == "N") noBP.Add(p[1]);
else if (p[0] == "C") confirmed.Add(p[1]);
else if (p[0] == "Y" && p.Length >= 3) { double y; if (double.TryParse(p[2], out y) && y >= 1) yieldOf[p[1]] = y < 1.5 ? 1 : Math.Round(y); }
}
}
readonly string[][] CAT_DEF = {
new[] { "Ores", "Minerais", "Erze", "Minerales", "Minerali", "Minérios", "Rudy", "Руда" },
new[] { "Ingots", "Lingots", "Barren", "Lingotes", "Lingotti", "Lingotes", "Sztabki", "Слитки" },
new[] { "Components", "Composants", "Komponenten", "Componentes", "Componenti", "Componentes", "Komponenty", "Компоненты" },
new[] { "Tools", "Outils", "Werkzeuge", "Herramientas", "Strumenti", "Ferramentas", "Narzędzia", "Инструменты" },
new[] { "Ammo", "Munitions", "Munition", "Munición", "Munizioni", "Munição", "Amunicja", "Боеприпасы", "Municion" },
new[] { "Bottles", "Bouteilles", "Flaschen", "Botellas", "Bombole", "Garrafas", "Butle", "Баллоны" } };
string[][] catKw = new string[6][];
readonly string[] CAT_CFG = { "Ores", "Ingots", "Components", "Tools", "Ammo", "Bottles" };
readonly string[] kwLocked = { "Locked", "Verrouillé", "Verrouille", "Gesperrt", "Bloqueado", "Bloccato", "Zablokowany", "Заблокирован" };
readonly string[] kwHidden = { "Hidden", "Caché", "Cache", "Versteckt", "Oculto", "Nascosto", "Ukryty", "Скрыт" };
readonly string[] kwManual = { "!manual", "!manuel", "!manuale", "!ręczny", "!вручную" };
readonly string[] kwLearnMany = { "!learn+", "!learnMany", "!apprendre+", "!lernen+", "!aprender+", "!impara+", "!naucz+", "!изучить+" };
readonly string[] kwLearn = { "!learn", "!apprendre", "!lernen", "!aprender", "!impara", "!naucz", "!изучить" };
readonly string[] kwDecraft = { "!decraft", "!disassemble", "!demonter", "!démonter", "!zerlegen", "!desmontar", "!smonta", "!demontuj", "!разобрать" };
readonly string[] kwCraftOnly = { "!craft", "!fabriquer", "!assemble-only", "!bauen", "!fabricar", "!produci", "!wytwarzaj", "!собирать" };
readonly string[] lcdInfo = { "ZIM-info", "BIM-info" };
readonly string[] lcdCraft = { "ZIM-autocraft", "ZIM-craft", "BIM-autocraft", "BIM-craft" };
readonly string[] lcdStock = { "ZIM-stock", "BIM-stock" };
readonly string[] lcdLog = { "ZIM-log", "ZIM-journal", "BIM-log", "BIM-journal" };
readonly string[] VANILLA = {
"Component/BulletproofGlass,Canvas,Computer,Construction,Detector,Display,Explosives,Girder,GravityGenerator,InteriorPlate,LargeTube,Medical,MetalGrid,Motor,PowerCell,RadioCommunication,Reactor,SmallTube,SolarCell,SteelPlate,Superconductor,Thrust",
"AmmoMagazine/NATO_25x184mm,Missile200mm,AutocannonClip,LargeCalibreAmmo,MediumCalibreAmmo,SmallRailgunAmmo,LargeRailgunAmmo,FlareClip,SemiAutoPistolMagazine,FullAutoPistolMagazine,ElitePistolMagazine,AutomaticRifleGun_Mag_20rds,PreciseAutomaticRifleGun_Mag_5rds,RapidFireAutomaticRifleGun_Mag_50rds,UltimateAutomaticRifleGun_Mag_30rds",
"PhysicalGunObject/WelderItem,Welder2Item,Welder3Item,Welder4Item,AngleGrinderItem,AngleGrinder2Item,AngleGrinder3Item,AngleGrinder4Item,HandDrillItem,HandDrill2Item,HandDrill3Item,HandDrill4Item,AutomaticRifleItem,PreciseAutomaticRifleItem,RapidFireAutomaticRifleItem,UltimateAutomaticRifleItem,SemiAutoPistolItem,FullAutoPistolItem,ElitePistolItem,BasicHandHeldLauncherItem,AdvancedHandHeldLauncherItem,FlareGunItem",
"OxygenContainerObject/OxygenBottle",
"GasContainerObject/HydrogenBottle",
"Datapad/Datapad" };
readonly string[] G_SUF = { "", "Component", "Magazine", "Blueprint", "_Blueprint", "BP", "_BP", "_Bp", "Bp", "Item", "_Item", "Ammo", "_Ammo" };
readonly string[] G_PRE = { "", "BP_", "Blueprint_", "bp_" };
readonly string[] G_STRIP = { "_Item", "Item", "_Magazine", "Magazine", "_Ammo", "Ammo", "_Mag", "Mag", "Component", "_Component" };
const string TR_DATA = @"title|ZIM - Zipper Inventory Manager
cat0|Ores|Minerais|Erze|Minerales|Minerali|Minérios|Rudy|Руда
cat1|Ingots|Lingots|Barren|Lingotes|Lingotti|Lingotes|Sztabki|Слитки
cat2|Components|Composants|Komponenten|Componentes|Componenti|Componentes|Komponenty|Компоненты
cat3|Tools/Misc|Outils/Divers|Werkzeuge|Herramientas|Strumenti|Ferramentas|Narzędzia|Инструменты
cat4|Ammo|Munitions|Munition|Munición|Munizioni|Munição|Amunicja|Боеприпасы
cat5|Bottles|Bouteilles|Flaschen|Botellas|Bombole|Garrafas|Butle|Баллоны
containers|Containers|Conteneurs|Container|Contenedores|Container|Contêineres|Kontenery|Контейнеры
skip0|other player, not shared|à un autre joueur, non partagé|anderer Spieler, nicht geteilt|de otro jugador, sin compartir|di un altro giocatore, non condiviso|de outro jogador, não partilhado|innego gracza, nieudostępnione|чужие, без общего доступа
skip1|on a grid without ZIM|sur une grille sans ZIM|auf einem Grid ohne ZIM|en una rejilla sin ZIM|su una griglia senza ZIM|numa grade sem ZIM|na siatce bez ZIM|на сетке без ZIM
skip2|named !manual|nommé !manuel|Name mit !manual|con !manual en el nombre|con !manuale nel nome|com !manual no nome|z !ręczny w nazwie|с !вручную в имени
skip3|damaged or unfinished|abîmé ou pas fini|beschädigt oder unfertig|dañado o sin terminar|danneggiato o incompleto|danificado ou incompleto|uszkodzone lub niedokończone|повреждены или не достроены
machines|Machines||Maschinen|Máquinas|Macchine|Máquinas|Maszyny|Машины
assemblers|Assemblers|Assembleurs|Fertiger|Ensambladoras|Assemblatori|Montadores|Montownie|Сборщики
refineries|Refineries|Raffineries|Raffinerien|Refinerías|Raffinerie|Refinarias|Rafinerie|Очистители
recipesT|Recipes|Recettes|Rezepte|Recetas|Ricette|Receitas|Receptury|Рецепты
warnings|Warnings|Alertes|Warnungen|Avisos|Avvisi|Alertas|Ostrzeżenia|Предупреждения
noWarn|No problems|Aucun problème|Keine Probleme|Sin problemas|Nessun problema|Sem problemas|Brak problemów|Проблем нет
log|Last actions|Dernières actions|Letzte Aktionen|Últimas acciones|Ultime azioni|Últimas ações|Ostatnie akcje|Последние действия
nothing|Nothing yet|Rien pour l'instant|Noch nichts|Nada por ahora|Ancora niente|Nada ainda|Na razie nic|Пока ничего
item|Item|Objet|Objekt|Objeto|Oggetto||Przedmiot|Предмет
haveWant|Have / Wanted|Stock / Voulu|Ist / Soll|Stock / Deseado|Scorta / Obiettivo|Estoque / Meta|Stan / Cel|Есть / Нужно
state|State|État|Status|Estado|Stato|Estado|Stan|Статус
stOK|OK
stCraft|Crafting|Fabrication|Baut|Fabricando|In produzione|Fabricando|Produkcja|Сборка
stDecraft|Dismantling|Démontage|Zerlegen|Desmontando|Smontaggio|Desmontando|Demontaż|Разборка
stNoBP|No recipe|Sans recette|Kein Rezept|Sin receta|Senza ricetta|Sem receita|Brak receptury|Нет рецепта
learned|Recipe learned: |Recette apprise : |Rezept gelernt: |Receta aprendida: |Ricetta appresa: |Receita aprendida: |Nauczono: |Рецепт изучен: 
guessed|Recipe found: |Recette trouvée : |Rezept gefunden: |Receta encontrada: |Ricetta trovata: |Receita encontrada: |Znaleziono recepturę: |Рецепт найден: 
noCont|No free container for: |Aucun conteneur libre pour : |Kein freier Container für: |Ningún contenedor libre para: |Nessun container libero per: |Nenhum contêiner livre para: |Brak wolnego kontenera: |Нет свободного контейнера: 
noAsm|No assembler can craft: |Aucun assembleur ne peut fabriquer : |Kein Fertiger kann bauen: |Ninguna ensambladora puede fabricar: |Nessun assemblatore può produrre: |Nenhum montador pode fabricar: |Żadna montownia nie wytworzy: |Никто не может собрать: 
cfgErr|Custom Data error: |Erreur dans la Custom Data : |Fehler in Custom Data: |Error en Custom Data: |Errore nei Custom Data: |Erro nos Custom Data: |Błąd w Custom Data: |Ошибка в Custom Data: 
queued|Queued: |Mis en file : |Eingereiht: |En cola: |In coda: |Na fila: |W kolejce: |В очереди: 
queuedD|Dismantle queued: |Démontage en file : |Zerlegen eingereiht: |Desmontaje en cola: |Smontaggio in coda: |Desmontagem na fila: |Demontaż w kolejce: |Разборка в очереди: 
assigned|New container: |Nouveau conteneur : |Neuer Container: |Nuevo contenedor: |Nuovo container: |Novo contêiner: |Nowy kontener: |Новый контейнер: 
paused|PAUSED (argument: resume)|EN PAUSE (argument : resume)|PAUSIERT (Argument: resume)|EN PAUSA (argumento: resume)|IN PAUSA (argomento: resume)|PAUSADO (argumento: resume)|WSTRZYMANO (argument: resume)|ПАУЗА (аргумент: resume)
known|known items|objets connus|bekannte Objekte|objetos conocidos|oggetti noti|itens conhecidos|znanych przedmiotów|известных предметов
recipes|recipes|recettes|Rezepte|recetas|ricette|receitas|receptur|рецептов
stockHelp|Custom Data: one filter per line (Ingots, Components, Ammo... or an item name)|Custom Data : un filtre par ligne (Lingots, Composants, Munitions... ou un nom d'objet)|Custom Data: ein Filter pro Zeile (Barren, Komponenten... oder ein Name)|Custom Data: un filtro por línea (Lingotes, Componentes... o un nombre)|Custom Data: un filtro per riga (Lingotti, Componenti... o un nome)|Custom Data: um filtro por linha (Lingotes, Componentes... ou um nome)|Custom Data: jeden filtr na linię (Sztabki, Komponenty... lub nazwa)|Custom Data: один фильтр на строку (Слитки, Компоненты... или название)
quotaHelp|Quotas: Custom Data -> Item=Amount [A/D/P]|Quotas : Custom Data -> Objet=Quantité [A/D/P]|Quoten: Custom Data -> Objekt=Menge [A/D/P]|Cuotas: Custom Data -> Objeto=Cantidad [A/D/P]|Quote: Custom Data -> Oggetto=Quantità [A/D/P]|Cotas: Custom Data -> Item=Quantidade [A/D/P]|Limity: Custom Data -> Przedmiot=Ilość [A/D/P]|Квоты: Custom Data -> Предмет=Кол-во [A/D/P]
noQuota|No quota set yet.|Aucun quota réglé pour l'instant.|Noch keine Quoten.|Aún no hay cuotas.|Nessuna quota impostata.|Nenhuma cota definida.|Brak ustawionych limitów.|Квоты не заданы.
noAsmAll|No usable assembler.|Aucun assembleur utilisable.|Kein nutzbarer Fertiger.|Ninguna ensambladora utilizable.|Nessun assemblatore utilizzabile.|Nenhum montador utilizável.|Brak dostępnej montowni.|Нет доступных сборщиков.
error|Script error: |Erreur script : |Skriptfehler: |Error del script: |Errore script: |Erro de script: |Błąd skryptu: |Ошибка скрипта: 
reset|Memory cleared.|Mémoire effacée.|Speicher gelöscht.|Memoria borrada.|Memoria cancellata.|Memória apagada.|Pamięć wyczyszczona.|Память очищена.
scan|Recipe search restarted.|Recherche des recettes relancée.|Rezeptsuche neu gestartet.|Búsqueda de recetas reiniciada.|Ricerca ricette riavviata.|Busca de receitas reiniciada.|Wyszukiwanie receptur wznowione.|Поиск рецептов перезапущен.
off|off|éteint|aus|apagado|spento|desligado|wył.|выкл
oreF|{0} Ore|{0} (minerai)|{0}erz|{0} (mineral)|{0} (minerale)|{0} (minério)|{0} (ruda)|{0} (руда)
ingotF|{0} Ingot|{0} (lingot)|{0}barren|{0} (lingote)|{0} (lingotto)|{0} (lingote)|{0} (sztabka)|{0} (слиток)
magF|{0} Magazine|Chargeur {0}|{0}-Magazin|Cargador {0}|Caricatore {0}|Carregador {0}|Magazynek {0}|Магазин {0}
rifleF|{0} Rifle|Fusil {0}|{0}-Gewehr|Rifle {0}|Fucile {0}|Rifle {0}|Karabin {0}|Винтовка {0}
pistolF|{0} Pistol|Pistolet {0}|{0}-Pistole|Pistola {0}|Pistola {0}|Pistola {0}|Pistolet {0}|Пистолет {0}
launcherF|{0} Rocket Launcher|Lance-roquettes {0}|{0}-Raketenwerfer|Lanzacohetes {0}|Lanciarazzi {0}|Lança-foguetes {0}|Wyrzutnia {0}|Ракетница {0}
tier2|Enhanced {0}|{0} améliorée|{0} Mk2|{0} Mk2|{0} Mk2|{0} Mk2|{0} Mk2|{0} Mk2
tier3|Proficient {0}|{0} experte|{0} Mk3|{0} Mk3|{0} Mk3|{0} Mk3|{0} Mk3|{0} Mk3
tier4|Elite {0}|{0} d'élite|{0} Elite|{0} Élite|{0} Elite|{0} Elite|{0} Elite|{0} Элит
degraded|Degraded|Dégradé
degOn|Script too heavy, degraded mode: |Script trop lourd, mode dégradé : 
degOff|Degraded mode off|Fin du mode dégradé
perf|Performance|
dockChg|Docking change, rescanning|Amarrage modifié, nouveau scan
task|Task|Tâche
role|Role|Rôle
active|Active Master|Master actif
activeF|Active Master (forced)|Master actif (forcé)
standby|STANDBY|VEILLE
masterIs|master = |maître = 
ships|ZIM grids|Grilles ZIM
here|this grid|cette grille
docked|docked|amarré
noShip|No ZIM Ship on this grid: reactors, O2/H2, weapons NOT managed|Pas de ZIM Ship sur cette grille : réacteurs, O2/H2, armes NON gérés
twoForced|Several Masters forced ('master'): forcing ignored|Plusieurs Master forcés ('master') : forçage ignoré
forcedOn|This Master is forced active|Ce Master est forcé actif
forcedOff|Automatic Master election|Élection automatique du Master
peerNew|ZIM found: |ZIM trouvé : 
peerLost|ZIM lost: |ZIM perdu : 
badProto|Other ZIM version, ignored: |Autre version de ZIM, ignorée : 
sent|Sent |Envoyé 
reqT|Request from |Demande de 
ownM|own Master, not emptied|Master propre, non vidé
saving|Power saving|Économie d'énergie
savLog|Power saving: |Économie d'énergie : 
savWake|all machines switched back on|toutes les machines rallumées
moreScr| more: add a ZIM-autocraft screen| de plus : ajoute un écran ZIM-autocraft";
const string ITEM_DATA = @"E|Iron|Iron|Fer|Eisen|Hierro|Ferro|Ferro|Żelazo|Железо
E|Nickel|Nickel|||Níquel|Nichel|Níquel|Nikiel|Никель
E|Cobalt|Cobalt||Kobalt|Cobalto|Cobalto|Cobalto|Kobalt|Кобальт
E|Magnesium|Magnesium|Magnésium||Magnesio|Magnesio|Magnésio|Magnez|Магний
E|Silicon|Silicon|Silicium|Silizium|Silicio|Silicio|Silício|Krzem|Кремний
E|Silver|Silver|Argent|Silber|Plata|Argento|Prata|Srebro|Серебро
E|Gold|Gold|Or||Oro|Oro|Ouro|Złoto|Золото
E|Platinum|Platinum|Platine|Platin|Platino|Platino|Platina|Platyna|Платина
E|Uranium|Uranium||Uran|Uranio|Uranio|Urânio|Uran|Уран
O|Stone|Stone|Pierre|Stein|Piedra|Pietra|Pedra|Kamień|Камень
O|Ice|Ice|Glace|Eis|Hielo|Ghiaccio|Gelo|Lód|Лёд
O|Scrap|Scrap Metal|Ferraille|Schrott|Chatarra|Rottami|Sucata|Złom|Металлолом
O|Organic|Organic|Organique|Organisch|Orgánico|Organico|Orgânico|Organiczne|Органика
I|Stone|Gravel|Gravier|Kies|Grava|Ghiaia|Cascalho|Żwir|Гравий
N|BulletproofGlass|Bulletproof Glass|Verre blindé|Panzerglas|Vidrio antibalas|Vetro antiproiettile|Vidro blindado|Szkło kuloodporne|Бронестекло
N|Canvas|Canvas|Toile|Leinwand|Lona|Tela|Lona|Płótno|Полотно
N|Computer|Computer|Ordinateur||Ordenador||Computador|Komputer|Компьютер
N|Construction|Construction Comp.|Comp. de construction|Baukomponente|Comp. de construcción|Comp. da costruzione|Comp. de construção|Komp. konstrukcyjny|Строит. компонент
N|Detector|Detector Comp.|Comp. détecteur|Detektorkomponente|Comp. detector|Comp. rilevatore|Comp. detector|Komp. detektora|Компонент детектора
N|Display|Display|Écran|Bildschirm|Pantalla|Schermo|Tela|Wyświetlacz|Дисплей
N|Explosives|Explosives|Explosifs|Sprengstoff|Explosivos|Esplosivi|Explosivos|Mat. wybuchowe|Взрывчатка
N|Girder|Girder|Poutrelle|Träger|Viga|Trave|Viga|Dźwigar|Балка
N|GravityGenerator|Gravity Comp.|Comp. de gravité|Schwerkraftkomp.|Comp. de gravedad|Comp. gravità|Comp. de gravidade|Komp. grawitacyjny|Гравитац. компонент
N|InteriorPlate|Interior Plate|Plaque intérieure|Innenplatte|Placa interior|Piastra interna|Placa interna|Płyta wewnętrzna|Внутр. пластина
N|LargeTube|Large Steel Tube|Grand tube d'acier|Großes Stahlrohr|Tubo de acero grande|Tubo d'acciaio grande|Tubo de aço grande|Duża rura stalowa|Большая труба
N|Medical|Medical Comp.|Comp. médical|Medizinkomponente|Comp. médico|Comp. medico|Comp. médico|Komp. medyczny|Мед. компонент
N|MetalGrid|Metal Grid|Grille métallique|Metallgitter|Rejilla metálica|Griglia metallica|Grade metálica|Siatka metalowa|Металл. решётка
N|Motor|Motor|Moteur|||Motore||Silnik|Мотор
N|PowerCell|Power Cell|Cellule d'énergie|Energiezelle|Célula de energía|Cella energetica|Célula de energia|Ogniwo zasilające|Энергоячейка
N|RadioCommunication|Radio-comm Comp.|Comp. radio|Funkkomponente|Comp. de radio|Comp. radio|Comp. de rádio|Komp. radiowy|Радиокомпонент
N|Reactor|Reactor Comp.|Comp. de réacteur|Reaktorkomponente|Comp. de reactor|Comp. reattore|Comp. de reator|Komp. reaktora|Компонент реактора
N|SmallTube|Small Steel Tube|Petit tube d'acier|Kleines Stahlrohr|Tubo de acero pequeño|Tubo d'acciaio piccolo|Tubo de aço pequeno|Mała rura stalowa|Малая труба
N|SolarCell|Solar Cell|Cellule solaire|Solarzelle|Célula solar|Cella solare|Célula solar|Ogniwo słoneczne|Солнечная ячейка
N|SteelPlate|Steel Plate|Plaque d'acier|Stahlplatte|Placa de acero|Piastra d'acciaio|Placa de aço|Płyta stalowa|Стальная пластина
N|Superconductor|Superconductor|Supraconducteur|Supraleiter||Superconduttore|Supercondutor|Nadprzewodnik|Сверхпроводник
N|Thrust|Thruster Comp.|Comp. de propulseur|Triebwerkskomp.|Comp. de propulsor|Comp. propulsore|Comp. de propulsor|Komp. silnika|Компонент двигателя
N|ZoneChip|Zone Chip|Puce de zone|Zonenchip|Chip de zona|Chip di zona|Chip de zona|Chip strefy|Чип зоны
N|NATO_25x184mm|Gatling Ammo Box|Munitions Gatling|Gatling-Munition|Munición Gatling|Munizioni Gatling|Munição Gatling|Amunicja Gatling|Патроны Гатлинга
N|Missile200mm|Rocket|Roquette|Rakete|Cohete|Razzo|Foguete|Rakieta|Ракета
N|AutocannonClip|Autocannon Mag.|Chargeur autocanon|Maschinenkanonen-Mag.|Cargador autocañón|Caricatore autocannone|Carregador autocanhão|Magazynek działka|Магазин автопушки
N|LargeCalibreAmmo|Artillery Shell|Obus d'artillerie|Artilleriegranate|Proyectil de artillería|Proiettile d'artiglieria|Projétil de artilharia|Pocisk artyleryjski|Артиллер. снаряд
N|MediumCalibreAmmo|Assault Cannon Shell|Obus canon d'assaut|Sturmkanonengranate|Proyectil cañón de asalto|Proiettile cannone d'assalto|Projétil canhão de assalto|Pocisk działa szturm.|Снаряд штурм. пушки
N|SmallRailgunAmmo|Small Railgun Sabot|Sabot petit railgun|Kleines Railgun-Geschoss|Sabot railgun pequeño|Sabot railgun piccolo|Sabot railgun pequeno|Pocisk małego railguna|Снаряд малой рельсы
N|LargeRailgunAmmo|Large Railgun Sabot|Sabot grand railgun|Großes Railgun-Geschoss|Sabot railgun grande|Sabot railgun grande|Sabot railgun grande|Pocisk dużego railguna|Снаряд большой рельсы
N|FlareClip|Flare Clip|Chargeur de fusées|Leuchtmagazin|Cargador de bengalas|Caricatore razzi|Carregador sinalizador|Magazynek flar|Магазин ракет
N|FlareGunItem|Flare Gun|Pistolet lance-fusées|Leuchtpistole|Pistola de bengalas|Pistola lanciarazzi|Pistola sinalizadora|Pistolet sygnałowy|Сигнальный пистолет
N|OxygenBottle|Oxygen Bottle|Bouteille d'oxygène|Sauerstoffflasche|Botella de oxígeno|Bombola d'ossigeno|Garrafa de oxigênio|Butla tlenowa|Кислородный баллон
N|HydrogenBottle|Hydrogen Bottle|Bouteille d'hydrogène|Wasserstoffflasche|Botella de hidrógeno|Bombola d'idrogeno|Garrafa de hidrogênio|Butla wodorowa|Водородный баллон
N|Datapad|Datapad|||||||Датапад
N|Medkit|Medkit|Kit médical||Botiquín|Medikit|Kit médico|Apteczka|Аптечка
N|Powerkit|Powerkit|Kit d'énergie|Energiekit|Kit de energía|Kit energia|Kit de energia|Zestaw energii|Энергокит
N|SpaceCredit|Space Credit|Crédit spatial|Space-Credit|Crédito espacial|Credito spaziale|Crédito espacial|Kredyt|Космокредит
N|Welder|Welder|Soudeuse|Schweißgerät|Soldadora|Saldatrice|Soldadora|Spawarka|Сварщик
N|AngleGrinder|Grinder|Meuleuse|Schleifer|Amoladora|Smerigliatrice|Esmerilhadeira|Szlifierka|Резак
N|HandDrill|Hand Drill|Foreuse|Handbohrer|Taladro|Trapano|Furadeira|Wiertarka|Ручной бур
M|SemiAutoPistolMagazine|S-10|magF
M|FullAutoPistolMagazine|S-20A|magF
M|ElitePistolMagazine|S-10E|magF
M|AutomaticRifleGun_Mag_20rds|MR-20|magF
M|PreciseAutomaticRifleGun_Mag_5rds|MR-8P|magF
M|RapidFireAutomaticRifleGun_Mag_50rds|MR-50A|magF
M|UltimateAutomaticRifleGun_Mag_30rds|MR-30E|magF
M|AutomaticRifleItem|MR-20|rifleF
M|PreciseAutomaticRifleItem|MR-8P|rifleF
M|RapidFireAutomaticRifleItem|MR-50A|rifleF
M|UltimateAutomaticRifleItem|MR-30E|rifleF
M|SemiAutoPistolItem|S-10|pistolF
M|FullAutoPistolItem|S-20A|pistolF
M|ElitePistolItem|S-10E|pistolF
M|BasicHandHeldLauncherItem|RO-1|launcherF
M|AdvancedHandHeldLauncherItem|PRO-1|launcherF";