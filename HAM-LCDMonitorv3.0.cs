// HAM-Monitor v3.0 by Hamonous
// Sprite screens for assemblers, refineries, gas, power and cargo.
// Setup: put [HAM-LCD] in a screen's name, then type a command such as
// Production in that screen's Custom Data. Write Help for every command.
// Settings (tag, ignore word, names, stock limits) are in this
// programmable block's Custom Data.
#region HAM.Core v3.1
string CORE_LOCK_TAG = "[Locked]";
long _coreOwner;
void CoreInit()
{
_coreOwner = Me.OwnerId;
}
bool CoreInScope(IMyTerminalBlock b)
{
if (b == null) return false;
return CoreInScope(b, b.CustomName);
}
bool CoreInScope(IMyTerminalBlock b, string name)
{
if (b == null) return false;
if (!b.IsSameConstructAs(Me)) return false;
long o = b.OwnerId;
if (o != 0L && o != _coreOwner) return false;
return !name.Contains(CORE_LOCK_TAG);
}
static long CoreFingerprint(IMyInventory inv)
{
if (inv == null) return 0L;
long v = inv.CurrentVolume.RawValue & 0x0000FFFFFFFFFFFFL;
long c = ((long)(inv.ItemCount & 0xFFFF)) << 48;
return v | c;
}
const int CORE_FP_ROTATE = 4;
int _coreFpCursor;
void CoreFpRotate(int n, out int start, out int count)
{
if (n <= 0) { start = 0; count = 0; return; }
start = _coreFpCursor % n;
count = n < CORE_FP_ROTATE ? n : CORE_FP_ROTATE;
_coreFpCursor = (_coreFpCursor + count) & CORE_CURSOR_MASK;
}
const int CORE_CURSOR_MASK = 0x3FFFFFFF;
class CoreBudget
{
public double SoftMs = CORE_SRV_MEAN_MS * 0.25;
public double HardMs = CORE_SRV_MEAN_MS * 0.50;
public int Units = 1;
public int MinUnits = 1;
public int MaxUnits = 64;
public DateTime CooldownUntil = DateTime.MinValue;
public string Note = "";
public bool Cooling { get { return DateTime.UtcNow < CooldownUntil; } }
public int SecondsLeft
{ get { return (int)(CooldownUntil - DateTime.UtcNow).TotalSeconds; } }
public void ObserveMean(double meanMs)
{
if (meanMs > HardMs)
{
Units = Units >> 1;
if (Units < MinUnits) Units = MinUnits;
}
else if (meanMs < SoftMs)
{
if (Units < MaxUnits) Units++;
}
}
public int WarmRuns  = 3;
public int WarmSlice = 8;
int[] _warm;
public void WarmInit(int states) { _warm = new int[states]; }
public int Warming
{
get
{
int c = 0;
for (int i = 0; i < _warm.Length; i++) if (_warm[i] < WarmRuns) c++;
return c;
}
}
public int Slice(int n, int step)
{
if (step >= 0 && step < _warm.Length && _warm[step] < WarmRuns)
return n < WarmSlice ? n : WarmSlice;
int v = n * Units / MaxUnits;
return v < 1 ? 1 : v;
}
public void CreditWarm(int step, bool oneShot)
{
if (step < 0 || step >= _warm.Length) return;
if (_warm[step] >= WarmRuns) return;
_warm[step] += oneShot ? WarmRuns : 1;
}
public void Throttle(int seconds, string reason)
{
DateTime until = DateTime.UtcNow.AddSeconds(seconds);
if (until > CooldownUntil) CooldownUntil = until;
Units = MinUnits;
Note = reason;
}
}
const double CORE_SRV_MEAN_MS       = 1.0;
class CoreDispatch
{
readonly List<string> _regNames = new List<string>();
readonly List<Func<bool>> _regWork = new List<Func<bool>>();
string[] _names;
Func<bool>[] _work;
public int Step;
public int CycleStart;
public int Cycles;
public void Add(string name, Func<bool> work)
{
_regNames.Add(name);
_regWork.Add(work);
}
public void Seal(int cycleStart)
{
_names = _regNames.ToArray();
_work  = _regWork.ToArray();
CycleStart = cycleStart;
Step = 0;
}
public string[] Names { get { return _names; } }
public int Count { get { return _names.Length; } }
public bool Run()
{
if (!_work[Step]()) return false;
Step++;
if (Step < _work.Length) return false;
Step = CycleStart;
Cycles++;
return true;
}
public void Goto(int index)
{
if (index >= 0 && index < _work.Length) Step = index;
}
public void ResetCycles() { Cycles = 0; }
}
class CoreMeter
{
const int EWMA_WINDOW = 64;
readonly string[] _names;
readonly int _n;
public double WarnMs;
public int    Runs;
public int    OverWarn;
public double Worst;
public double Recent;
double _sum;
readonly int[]    _sRuns;
readonly int[]    _sOver;
readonly double[] _sMs;
readonly double[] _sWorst;
readonly int[]    _top;
readonly int      _sites;
public CoreMeter(string[] names, double warnMs, int sites)
{
_names   = names;
_n       = names.Length;
WarnMs   = warnMs;
_sites   = sites;
_sRuns   = new int[_n];
_sOver   = new int[_n];
_sMs     = new double[_n];
_sWorst  = new double[_n];
_top     = new int[3];
_icStep  = new int[_n];
_icUnit  = new int[_sites];
_icStuck = new int[_sites];
for (int q = 0; q < _sites; q++) _icUnit[q] = 1;
}
public double Mean { get { return Runs > 0 ? _sum / Runs : 0.0; } }
public void Sample(double ms, int step)
{
Runs++;
_sum   += ms;
Recent += (ms - Recent) / EWMA_WINDOW;
if (ms > Worst)  Worst = ms;
if (ms > WarnMs) OverWarn++;
if (step < 0 || step >= _n) return;
_sRuns[step]++;
_sMs[step] += ms;
if (ms > _sWorst[step]) _sWorst[step] = ms;
if (ms > WarnMs) _sOver[step]++;
}
public int IcHard;
public int IcLast;
public int IcPeak;
public int IcEntry;
public int FromScript;
readonly int[] _icStep;
public void IcBegin(int now, int hard, bool fromScript)
{
IcHard = hard;
if (now > IcEntry) IcEntry = now;
if (fromScript) FromScript++;
}
public void IcEnd(int now, int step)
{
IcLast = now;
if (now > IcPeak) IcPeak = now;
if (step >= 0 && step < _n && now > _icStep[step]) _icStep[step] = now;
}
public int CeilPct = 55;
readonly int[] _icUnit;
readonly int[] _icStuck;
int _icMark, _icSite;
bool _icMoved;
public int Unit(int site)  { return _icUnit[site];  }
public int Stuck(int site) { return _icStuck[site]; }
public void GuardBegin(int site, int now)
{
_icSite  = site;
_icMark  = now;
_icMoved = false;
}
public bool Room(int now)
{
int u = _icUnit[_icSite];
if (_icMoved)
{
int cost = now - _icMark;
if (cost > u) { u = cost; _icUnit[_icSite] = u; }
}
_icMark = now;
if (now + u + (u >> 1) <= IcHard * CeilPct / 100)
{ _icMoved = true; return true; }
if (!_icMoved && now + u <= IcHard)
{ _icStuck[_icSite]++; _icMoved = true; return true; }
return false;
}
public void IcReport(StringBuilder sb)
{
sb.Append(" | ic "); CoreNum(sb, IcLast, false);
sb.Append('/'); CoreNum(sb, IcPeak, false);
if (IcHard > 0)
{
sb.Append(" ("); CoreNum(sb, IcPeak * 100 / IcHard, false);
sb.Append("%)");
}
if (FromScript > 0 || IcEntry > 8)
{
sb.Append(" CALLED "); CoreNum(sb, FromScript, false);
sb.Append('/'); CoreNum(sb, IcEntry, false);
}
for (int q = 0; q < _sites; q++)
{
sb.Append(q == 0 ? " u " : "/");
CoreNum(sb, _icUnit[q], false);
}
for (int q = 0; q < _sites; q++)
{
if (_icStuck[q] == 0) continue;
sb.Append(" STUCK "); CoreNum(sb, _icStuck[q], false);
}
int w = 0;
for (int s = 1; s < _n; s++) if (_icStep[s] > _icStep[w]) w = s;
if (_icStep[w] > 0)
{
sb.Append(' ').Append(_names[w]).Append(' ');
CoreNum(sb, _icStep[w], false);
}
}
public void Reset()
{
Runs = 0; OverWarn = 0; Worst = 0; Recent = 0; _sum = 0;
for (int s = 0; s < _n; s++)
{ _sRuns[s] = 0; _sOver[s] = 0; _sMs[s] = 0; _sWorst[s] = 0; _icStep[s] = 0; }
IcPeak = 0; IcEntry = 0; FromScript = 0;
for (int q = 0; q < _sites; q++) { _icStuck[q] = 0; _icUnit[q] = 1; }
}
public void Report(StringBuilder sb)
{
sb.Append(" | runs ");     CoreNum(sb, Runs, true);
sb.Append(" | over-cap "); CoreNum(sb, OverWarn, false);
sb.Append(" | worst ");    CoreFixed(sb, Worst, 2);
double wmax = 0;
for (int s = 0; s < _n; s++) if (_sWorst[s] > wmax) wmax = _sWorst[s];
if (wmax != Worst) sb.Append('!');
sb.AppendLine("ms");
sb.Append("worst by step:");
int shown = 0;
for (int s = 0; s < _n; s++)
{
if (_sWorst[s] < CORE_SRV_MEAN_MS) continue;
sb.Append(' ').Append(_names[s]).Append(' ');
CoreFixed(sb, _sWorst[s], 2);
shown++;
}
if (shown == 0) sb.Append(" none >=1ms");
sb.AppendLine();
sb.Append("mean ");
CoreFixed(sb, Mean, 3);
sb.Append("ms / ");
CoreFixed(sb, CORE_SRV_MEAN_MS, 0);
sb.Append("ms | last~");
CoreNum(sb, EWMA_WINDOW, false);
sb.Append(' ');
CoreFixed(sb, Recent, 3);
sb.Append("ms | total ");
CoreFixed(sb, _sum, 1);
sb.AppendLine("ms");
if (_sum <= 0) return;
sb.Append("mean by step:");
for (int rank = 0; rank < 3; rank++)
{
int best = -1;
for (int s = 0; s < _n; s++)
{
if (_sMs[s] <= 0 || _sRuns[s] <= 0) continue;
bool taken = false;
for (int r = 0; r < rank; r++) if (_top[r] == s) taken = true;
if (taken) continue;
if (best < 0 || _sMs[s] > _sMs[best]) best = s;
}
if (best < 0) break;
_top[rank] = best;
sb.Append(' ').Append(_names[best]).Append(' ');
CoreNum(sb, (long)(_sMs[best] * 100.0 / _sum), false);
sb.Append('%');
sb.Append('@');
CoreFixed(sb, _sMs[best] / _sRuns[best], 3);
}
sb.AppendLine();
}
public void ReportOverCap(StringBuilder sb)
{
sb.Append("over-cap by step:");
for (int s = 0; s < _n; s++)
{
if (_sOver[s] == 0) continue;
sb.Append(' ').Append(_names[s]).Append(' ');
CoreNum(sb, _sOver[s], false);
sb.Append('/');
CoreNum(sb, _sRuns[s], false);
}
sb.AppendLine();
}
}
readonly CoreBudget _coreBudget = new CoreBudget();
const int CORE_COOLDOWN_SECONDS = 60;
bool CoreLimiterHold(string argument)
{
if (!string.IsNullOrEmpty(argument) && argument.StartsWith("GracefulShutDown"))
{
var parts = argument.Split(new[] { "::" }, StringSplitOptions.None);
int code;
if (parts.Length > 1 && int.TryParse(parts[1], out code))
{
if (code > 0) _coreBudget.Throttle(code, "kill in " + code.ToString() + "s");
else _coreBudget.Throttle(CORE_COOLDOWN_SECONDS,
code == -1 ? "runtime limit" :
code == -2 ? "average runtime" :
code == -3 ? "COMBINED limit" : "unknown code");
}
else _coreBudget.Throttle(CORE_COOLDOWN_SECONDS, "unparsed shutdown");
return true;
}
if (_coreBudget.Cooling)
{
_coreBudget.Units = _coreBudget.MinUnits;
return true;
}
return false;
}
static readonly char[] _coreDigits =
{ '0','1','2','3','4','5','6','7','8','9' };
static void CoreNum(StringBuilder sb, long value, bool commas)
{
if (value < 0) { sb.Append('-'); value = -value; }
if (value == 0) { sb.Append('0'); return; }
int start = sb.Length;
int digits = 0;
while (value > 0)
{
sb.Append(_coreDigits[value % 10]);
value /= 10;
digits++;
if (commas && value > 0 && (digits % 3) == 0) sb.Append(',');
}
int end = sb.Length - 1;
while (start < end)
{
char t = sb[start];
sb[start] = sb[end];
sb[end] = t;
start++;
end--;
}
}
static void CoreFixed(StringBuilder sb, double value, int decimals)
{
if (value < 0) { sb.Append('-'); value = -value; }
long scale = 1;
for (int i = 0; i < decimals; i++) scale *= 10;
long scaled = (long)(value * scale + 0.5);
CoreNum(sb, scaled / scale, false);
if (decimals <= 0) return;
sb.Append('.');
long frac = scaled % scale;
for (long d = scale / 10; d >= 1; d /= 10)
{
sb.Append(_coreDigits[(frac / d) % 10]);
if (d == 1) break;
}
}

#endregion
#region HAM-Monitor
const int dB = 0, ST_CLASSIFY = 1, ST_FINALIZE = 2, ST_NAMES = 3, ST_GATE = 4, ST_SAMPLE = 5, ST_LIST = 6, ST_RENDER = 7, ST_SCAN = 8;
const int eD = 0;
const int fA   = 1;
const int f7    = 2;
const int gJ     = 3;
const int gI     = 4;
const int f6    = 5;
const double h0 = 0.80;
const int ed   = 0;
const int bT = 30;
const int eX     = 600;
const int e6     = 300;
const int fz      = 4;
const int dy         = 16;
const double dq = 2.0;
const int  df         = 20;
const long eB = 5L * 1000000L;
const int aQ        = 4;
const int bs     = 16 * aQ;
const int dx = 16;
const float bJ      = 19f;
const float cp       = 165f;
const float dU       = 240f;
const float aK   = 0.38f;
const int dv = 64;
const int eg   = 32;
const int cs = 96;
const int dr = 600;
const int e4     = 48;
const int cY = 16;
const int ee = 1;
readonly CoreDispatch V = new CoreDispatch();
CoreMeter ac;
int Q = -1;
int Slice(int n) { return _coreBudget.Slice(n, Q); }
static readonly string[] gv = { "asm", "ref", "mix", "msg", "inv", "gas" };
readonly int[]    cn  = new int[KIND_COUNT];
readonly double[] g9    = new double[KIND_COUNT];
readonly double[] dj = new double[KIND_COUNT];
readonly int[]    e_  = new int[KIND_COUNT];
int a7 = -1;
long[] aS = new long[0];
const int ef = 30;
readonly int[] c4 = new int[KIND_COUNT];
DateTime[] aA = new DateTime[0];
bool[]     bh    = new bool[0];
int[]      bf     = new int[0];
DateTime[] a8   = new DateTime[0];
bool d4;
int  dI;
int  b0, _slotNot1, _topUps;
readonly StringBuilder z = new StringBuilder();
const int go = 3;
int eI;
const int a4 = 5;
readonly double[] fQ = new double[a4];
readonly int[]    fP = new int[a4];
int bX;
int aG   = 0;
int aU      = 0;
int aZ = -1;
int bv  = 0;
int cj = 0;
string cH = null;
const float e0 = 512f;
const float eT     = e0 / 2f;
const float eS     = e0 / 5f;
const float f3 = 0.6f;
const float bd = 2f;
const int   g1   = 8;
const float iG      = 256f;
const float f4      = 32f;
const float gG  = 0.75f;
const float ct   = 0.45f;
const float fE = 148f;
const float gN = 80f, T_BADGE = 50f, T_BDX = 23f, T_BDY = 16f;
const float ia = 0.70f, T_SUB = 0.48f, T_ITEM_NAME = 0.55f, T_ITEM_MAIN = 0.80f;
const string gY = "Button: Hydrogen Tank", B_O2TANK = "Button: Oxygen Tank", B_GEN = "Button: O2 Generator";
const string fU = "Button: Assembler", B_REF = "Button: Refinery", B_OFF = "Button: Power Off";
const string h3 = "IconHydrogen", G_O2 = "IconOxygen";
const string fV = "Button: Battery Icon", B_REA = "Button: Reactor Icon", B_NRG = "Button: Energy",
B_ENG = "Button: Hydrogen Engine", I_URA = "MyObjectBuilder_Ingot/Uranium",
B_CRG = "Button: Cargo", B_CON = "Button: Connector";
static readonly string[] hZ = { fV, fV + " Recharge", fV + " Discharge" };
static readonly string[] gD = { "Batteries", "Reactors", "Solar", "Wind", "Engines", "Cargo", "Inventories" };
static readonly string[] hI = { "No tanks", "No generators", "No batteries", "No reactors", "No solar", "No wind", "No engines", "No cargo", "No inventories" };
static readonly Color iF = new Color(255, 210, 90), C_WIND = new Color(150, 220, 255),
C_POW = new Color(255, 200, 40), C_LOW = new Color(255, 60, 40);
static readonly Color fX = new Color(110, 110, 110);
static readonly Color eV = new Color(235, 235, 235), C_SUB = new Color(210, 210, 210);
static readonly Color gZ = new Color(255, 140, 26), C_O2 = new Color(79, 168, 255);
const int   hX = 7;
const float cr   = 5f;
const float a5   = 2f;
const int   ez = 10;
const string cb = "[HAM-LCD]";
const float cV     = 43f;
const int   af   = 16;
const float cf   = 6.5f;
const float hF   = -85f;
const float hG   = -5f;
const float dS  = 0.45f;
const float hK   = 0.41f;
const float av = 0.5f;
const float cS = 0.65f;
const int   a2  = 17;
static readonly Color ey   = new Color(20, 20, 20);
static readonly Color bo = new Color(50, 50, 50);
static readonly Color eU    = new Color(90, 90, 90);
static readonly Color iE      = Color.White;
static readonly Color cT    = Color.Gold;
static readonly Color bb  = new Color(0, 255, 0);
static readonly Color b_ = new Color(255, 255, 0);
static readonly Color ds = new Color(255, 165, 0);
static readonly Color g0    = new Color(255, 0, 0);
const string OB       = "MyObjectBuilder_";
const string dA = "MyObjectBuilder_Ingot/";
const string h7   = "MyObjectBuilder_Ore/";
static readonly string[] dX = {
"MyObjectBuilder_Component/", "MyObjectBuilder_AmmoMagazine/",
"MyObjectBuilder_PhysicalGunObject/", "MyObjectBuilder_ConsumableItem/" };
readonly List<string>               bA  = new List<string>();
readonly HashSet<string>            bz  = new HashSet<string>();
readonly List<string>               aT  = new List<string>();
readonly Dictionary<string, string> ci     = new Dictionary<string, string>();
readonly List<string>               bP     = new List<string>();
readonly List<string>               dE    = new List<string>();
readonly Dictionary<string, string> du = new Dictionary<string, string>();
int dY;
void eR()
{
bA.Clear();
Me.GetSurface(0).GetSprites(bA);
for (int i = 0; i < bA.Count; i++)
{
string s = bA[i];
bz.Add(s);
if (!s.StartsWith(OB, StringComparison.Ordinal)) continue;
int hA = s.IndexOf('/');
if (hA <= OB.Length) continue;
string t = s.Substring(0, hA + 1);
if (aT.Contains(t)) continue;
int rank = e8(t);
int at = aT.Count;
while (at > 0 && e8(aT[at - 1]) > rank) at--;
aT.Insert(at, t);
}
bA.Clear();
}
int e8(string t)
{
for (int i = 0; i < dX.Length; i++) if (t == dX[i]) return i;
if (t == dA) return 90;
if (t == h7)   return 91;
return 50;
}
string bV(string id) { return bz.Contains(id) ? id : null; }
string gp(string bp)
{
if (bp.Length == 0) return null;
string bN;
if (ci.TryGetValue(bp, out bN)) return bN;
bN = hH(bp);
ci[bp] = bN;
if (bN == null) bP.Add(bp);
return bN;
}
string hH(string bp)
{
string h = bW(bp);
if (h != null) return h;
string aC = bp;
if (bp.StartsWith("Position", StringComparison.Ordinal))
{
int u = bp.IndexOf('_');
if (u > 0 && u < bp.Length - 1) aC = bp.Substring(u + 1);
}
if (aC.Length > 6 && aC.EndsWith("Recipe", StringComparison.Ordinal))
aC = aC.Substring(0, aC.Length - 6);
else if (aC.Length > 9 && aC.EndsWith("Blueprint", StringComparison.Ordinal))
aC = aC.Substring(0, aC.Length - 9);
if (aC.Length > 9 && aC.EndsWith("Component", StringComparison.Ordinal))
{
h = bW(aC.Substring(0, aC.Length - 9));
if (h != null) return h;
}
if (aC.Length > 8 && aC.EndsWith("Magazine", StringComparison.Ordinal))
{
h = bW(aC.Substring(0, aC.Length - 8));
if (h != null) return h;
}
if (aC != bp)
{
h = bW(aC);
if (h != null) return h;
}
return bW(aC + "Item");
}
string bW(string ba)
{
for (int i = 0; i < aT.Count; i++)
{
string n = aT[i] + ba;
if (bz.Contains(n)) return n;
}
return null;
}
const string eC = "Names";
const string ec = "Limits";
const int    cW = 32;
const string cO =
"[Monitor]\n" +
"; Screens with this in their name are drawn by HAM-Monitor.\n" +
"tag=[HAM-LCD]\n" +
"; Blocks with this in their name are ignored by HAM-Monitor.\n" +
"lockTag=[Locked]\n" +
"; true = still count the items in ignored containers.\n" +
"countLocked=false\n" +
"\n" +
"[Names]\n" +
"; Names shown on the screens, one per line: Subtype=Name,\n" +
"; or Type/Subtype=Name for one type only. Comments on their own lines.\n" +
"; Example: SteelPlate=Steel Plates\n" +
"\n" +
"[Limits]\n" +
"; Stock limits, shown as a bar with: Inventory bar\n" +
"; SteelPlate=50000 keeps at least 50000; SteelPlate=<50000 at most.\n";
static readonly string[] bM = {
"Ingot/Stone",                  "Gravel",
"Component/Construction",       "Construction Comp.",
"Component/Detector",           "Detector Comp.",
"Component/Medical",            "Medical Comp.",
"Component/RadioCommunication", "Radio-comm Comp.",
"Component/Reactor",            "Reactor Comp.",
"Component/Thrust",             "Thruster Comp.",
"Component/GravityGenerator",   "Gravity Comp.",
"Component/SmallTube",          "Small Steel Tube",
"Component/LargeTube",          "Large Steel Tube" };
readonly MyIni e9 = new MyIni();
readonly StringBuilder dk = new StringBuilder();
readonly Dictionary<string, string> c5  = new Dictionary<string, string>();
readonly Dictionary<string, string> dH   = new Dictionary<string, string>();
readonly Dictionary<string, string> cF = new Dictionary<string, string>();
readonly Dictionary<string, string> dh    = new Dictionary<string, string>();
readonly Dictionary<string, long> dF = new Dictionary<string, long>(), _limSub = new Dictionary<string, long>();
int dG;
string c7;
string cG = "";
int  cc;
int  bR;
int  dm;
int  c6, _nameLoads;
DateTime g_;
bool hO()
{
if (cc == 0)
{
string b9 = Me.CustomData;
if (b9.Length == 0) { Me.CustomData = cO; b9 = cO; }
if (b9 == c7) return true;
c7 = b9;
c5.Clear(); dH.Clear(); dF.Clear(); _limSub.Clear(); dG = 0;
cF.Clear(); dh.Clear(); c6 = 0;
bR = 0; dm = 0;
cc = 1;
return false;
}
int bC = 0;
ac.GuardBegin(f7, Runtime.CurrentInstructionCount);
string t = c7;
while (bR < t.Length)
{
if (bC >= Slice(cW)) return false;
if (!ac.Room(Runtime.CurrentInstructionCount)) return false;
int nl = t.IndexOf('\n', bR);
if (nl < 0) nl = t.Length;
hJ(t.Substring(bR, nl - bR).Trim());
bR = nl + 1;
bC++;
}
cc = 0;
_nameLoads++;
return true;
}
void hJ(string l)
{
if (l.Length == 0 || l[0] == ';' || l[0] == '#') return;
if (l[0] == '[') { dm = Eq(l, "[Names]") ? 1 : Eq(l, "[Limits]") ? 2 : 0; return; }
int q = l.IndexOf('=');
if (dm == 0 || q < 1) return;
string k = l.Substring(0, q).Trim(), v = l.Substring(q + 1).Trim();
if (v.Length == 0) return;
bool aD = k.IndexOf('/') >= 0;
if (dm == 1) { if (aD) c5[k] = v; else dH[k] = v; c6++; return; }
bool ij = v[0] == '<';
long n;
if (!long.TryParse(ij ? v.Substring(1).Trim() : v, out n) || n <= 0) return;
n *= 1000000;
if (ij) n = -n;
if (aD) dF[k] = n; else _limSub[k] = n;
dG++;
}
static readonly string[] eH = { "ores", "Ore/", "ingots", "Ingot/", "components", "Component/", "ammo", "AmmoMagazine/",
"tools", "PhysicalGunObject/", "bottles", "OxygenContainerObject/ GasContainerObject/",
"survival", "ConsumableItem/ SeedItem/ PhysicalObject/ -SpaceCredit" };
bool iC(string w, ax s)
{
for (int i = 0; i < eH.Length; i += 2)
if (Eq(w, eH[i]) || Eq(w + "s", eH[i]))
{
foreach (string a in eH[i + 1].Split(' '))
if (a[0] == '-') s.Exc.Add(a.Substring(1)); else s.Inc.Add(a);
return true;
}
return false;
}
long ho(string aD)
{
long n;
int sl = aD.IndexOf('/');
if (dF.TryGetValue(aD, out n) || _limSub.TryGetValue(sl >= 0 ? aD.Substring(sl + 1) : aD, out n)) return n;
return 0;
}
string cX(string aD)
{
string n;
if (cF.TryGetValue(aD, out n)) return n;
int sl = aD.IndexOf('/');
string ba = sl >= 0 ? aD.Substring(sl + 1) : aD;
if (!c5.TryGetValue(aD, out n) && !dH.TryGetValue(ba, out n)
)
{
n = null;
for (int i = 0; i < bM.Length; i += 2)
if (bM[i] == aD) { n = bM[i + 1]; break; }
if (n == null) n = ep(ba);
}
cF[aD] = n;
return n;
}
string BpName(string bp)
{
if (bp.Length == 0) return "";
string n;
if (dh.TryGetValue(bp, out n)) return n;
string bN = gp(bp);
n = bN != null ? cX(bN.Substring(OB.Length)) : ep(bp);
dh[bp] = n;
return n;
}
string ep(string s)
{
StringBuilder sb = dk;
sb.Clear();
for (int i = 0; i < s.Length; i++)
{
char c = s[i];
if (c == '_')
{
if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' ');
continue;
}
if (i > 0 && char.IsUpper(c) && sb.Length > 0 && sb[sb.Length - 1] != ' ')
{
char p = s[i - 1];
bool gU = i + 1 < s.Length && char.IsLower(s[i + 1]);
if (char.IsLower(p) || (char.IsUpper(p) && gU)) sb.Append(' ');
}
sb.Append(c);
}
return sb.ToString();
}
void LearnBp(Z m, IMyAssembler a, string bp)
{
IMyInventory iv = a.OutputInventory;
long fp = CoreFingerprint(iv);
if (m.LearnBp == bp && fp == m.KeyOut) return;
m.KeyOut = fp;
J.Clear();
iv.GetItems(J);
if (m.LearnBp != bp)
{
if (m.LearnBase == null) m.LearnBase = new List<MyItemType>();
else m.LearnBase.Clear();
for (int i = 0; i < J.Count; i++)
{
MyItemType ty = J[i].Type;
if (!m.LearnBase.Contains(ty)) m.LearnBase.Add(ty);
}
m.LearnBp = bp;
return;
}
MyItemType eP = default(MyItemType);
int d_ = 0;
for (int i = 0; i < J.Count; i++)
{
MyItemType ty = J[i].Type;
if (m.LearnBase.Contains(ty)) continue;
if (d_ == 0 || !ty.Equals(eP)) { eP = ty; d_++; }
}
for (int b = m.LearnBase.Count - 1; b >= 0; b--)
{
bool gg = false;
for (int i = 0; i < J.Count && !gg; i++)
if (J[i].Type.Equals(m.LearnBase[b])) gg = true;
if (!gg) m.LearnBase.RemoveAt(b);
}
if (d_ != 1) return;
string id = eP.TypeId + "/" + eP.SubtypeId;
string bN = bV(id);
ci[bp] = bN;
dh.Remove(bp);
bP.Remove(bp);
dY++;
if (bN == null) dE.Add(bp + " -> " + id.Substring(OB.Length));
}
class Z
{
public IMyAssembler Asm;
public IMyRefinery  Ref;
public string Name;
public string Wrap;
public string Short = "", Num = "";
public long FpIn = -1, FpOut = -1;
public int FpSkip;
public bool   Producing;
public string Blueprint = "";
public string Icon;
public string BpName = "";
public DateTime IdleAt = DateTime.MinValue;
public int    KeyPct    = -1;
public long   KeyRem    = long.MinValue;
public string KeyBp;
public uint[]   SlotId;
public long[]   SlotAmt;
public string[] SlotBp;
public int      SlotN = -1;
public uint     CurId;
public string   CurBp = "";
public long     CurAmt;
public bool     Finished;
public long     Start, LastAmt;
public int      Shown;
public string   Line1 = "", Line2 = "Idle";
public float    Scale1 = 0.5f, Scale2 = 0.5f;
public string Ore;
public string IngotKey  = "";
public string OreIcon, IngotIcon;
public string OreName = "";
public float  OreScale = 0.65f;
public string OreText   = "", IngotText = "";
public long   KeyOre    = long.MinValue;
public long   KeyIngot  = long.MinValue;
public string LearnBp;
public List<MyItemType> LearnBase;
public long   KeyOut = long.MinValue;
public int    Ver;
public bool   OnScreen;
}
const int aF = 0, KIND_REF = 1, KIND_HYB = 2, KIND_MSG = 3, KIND_INV = 4, KIND_GAS = 5, KIND_COUNT = 6;
const int gx = 9, K_TANK = 10, K_GEN = 11, K_BAT = 12, K_REA = 13, K_SOL = 14, K_WIN = 15, K_ENG = 16,
K_CRG = 17, K_INVB = 18;
struct ar
{
public IMyTextSurface Surf;
public ab Cfg;
public int    Kind;
public float  X0, Y0, VX, VY, W, H, TexW, TexH;
public string Msg;
public float  MsgScale, MsgX, MsgY;
}
class cq
{
public readonly List<int> E = new List<int>();
public bool On;
public int Cols, Rows, Per, Pages;
public float K = 1f, X0, Y0, W, H, BW, BH;
public int FixC;
public float FixK;
}
const int bq = 0xFFFFF;
static int Ent(int aj, int i0) { return (aj << 20) | (i0 < 0 ? bq : i0); }
class ax
{
public int Kind, Count = -1;
public readonly List<string> Inc = new List<string>(), Exc = new List<string>();
public int Sort;
public int Form;
public int Gas;
public bool Total;
public bool Opt;
public bool Bar, Below;
public int From, To, State, Cols, Fixed;
public bool ByNum, Hide;
public float Size;
public long Min;
public string Group;
public readonly List<int> Cand = new List<int>();
public int Slot;
public readonly List<int> Ent = new List<int>();
public readonly List<int> Match = new List<int>();
public int MatchN = -1, MatchLoads = -1;
}
class ab
{
public int Surf, Cycle = ez, Pin;
public string Msg;
public readonly List<ax> Sects = new List<ax>();
public bool HasInv;
public bool HasCrg, HasAll;
public bool HasState, Loading;
public readonly cq T = new cq(), L = new cq();
public int LBuilt = -1;
}
class a6
{
public string Cd;
public readonly List<ab> Screens = new List<ab>();
}
readonly List<IMyTerminalBlock> cB = new List<IMyTerminalBlock>();
readonly Dictionary<long, a6> b4 = new Dictionary<long, a6>();
string bB = cb, _tagCd;
int a0, _msgPanels, _cfgParses;
readonly List<IMyTerminalBlock> bt = new List<IMyTerminalBlock>();
int c0, _cfgEdits;
readonly List<IMyAssembler> eJ    = new List<IMyAssembler>();
class aX
{
public IMyInventory Inv;
public IMyTerminalBlock B;
public long Fp = -1;
public bool Force;
public int  Stamp, N;
public int[]  T = new int[8];
public long[] A = new long[8];
}
readonly List<IMyTerminalBlock> cA = new List<IMyTerminalBlock>();
class bK
{
public HashSet<long> Ids;
public long[] T = new long[0], FRaw = new long[0];
public string[] FStr = new string[0];
public int[] FVer = new int[0];
}
readonly List<bK> di = new List<bK>();
List<aX> bY = new List<aX>(), _invNew = new List<aX>();
readonly Dictionary<IMyInventory, aX> cm = new Dictionary<IMyInventory, aX>();
readonly List<IMyInventory> bZ = new List<IMyInventory>();
readonly Dictionary<MyItemType, int> fR = new Dictionary<MyItemType, int>();
readonly List<string> aB = new List<string>();
long[] bm = new long[64];
readonly List<MyInventoryItem> cI = new List<MyInventoryItem>();
bool bu;
int aR = 1, _invPos, _invStamp, _invBlocks, _invBlocksNew, _scanPos;
int ce, _lastSweepReads, _sweeps;
double d6;
DateTime dJ = DateTime.MinValue;
readonly List<string> a9 = new List<string>(), _typeIcon = new List<string>(), _typeWrap = new List<string>();
readonly List<int> et = new List<int>();
int[]    aV = new int[64], _fmtVer = new int[64];
long[]   ck = new long[64], _lim = new long[64];
string[] bQ = new string[64];
int co, _listLoads = -1, _listCursor;
readonly List<long> cE = new List<long>();
bool be;
static readonly string[] dt = { "Ore", "Ingot", "Component", "AmmoMagazine",
"PhysicalGunObject", "ConsumableItem", "OxygenContainerObject", "GasContainerObject" };
readonly List<IMyRefinery>  eM    = new List<IMyRefinery>();
class F
{
public IMyGasTank T;
public IMyGasGenerator G;
public IMyTerminalBlock X;
public IMyPowerProducer P;
public IMyBatteryBlock B;
public int Mode;
public bool Dim;
public double Out, Max, Sto, Cap;
public string Ic;
public long Fp = -1;
public int Skip;
public string Name, Wrap, Short = "", Num = "";
public bool H2, OnScreen, On, Stock;
public int Pm = -1, Ver;
public float Fill;
public long Ice = -1;
public string Pct = "", Amt = "", State = "";
}
class cg
{
public int Kind, Gas;
public readonly List<int> M = new List<int>();
}
readonly List<IMyGasTank>      c3 = new List<IMyGasTank>();
readonly List<IMyGasGenerator> dZ  = new List<IMyGasGenerator>();
readonly List<IMyPowerProducer> eL = new List<IMyPowerProducer>();
readonly List<F>[] az = { new List<F>(), new List<F>(), new List<F>(),
new List<F>(), new List<F>(), new List<F>(), new List<F>(),
new List<F>(), new List<F>() };
readonly List<IMyCargoContainer> eK = new List<IMyCargoContainer>();
readonly List<IMyTerminalBlock> d0 = new List<IMyTerminalBlock>();
bool cz, _allWanted, _allRe;
readonly List<IMyTerminalBlock> aM = new List<IMyTerminalBlock>();
readonly Dictionary<long, F> dl = new Dictionary<long, F>();
int aH = -1, _nameWatch, _fetchPhase, _topoChecks, _topoMoves, _renames;
long gR, _topoS, _topoRunS, _tagN, _tagS;
bool b8;
DateTime er;
readonly List<cg>   cl = new List<cg>();
static readonly MyItemType jl = MyItemType.MakeOre("Ice"), URA = MyItemType.MakeIngot("Uranium");
readonly List<ar> O = new List<ar>();
readonly Dictionary<long, Z> a1 = new Dictionary<long, Z>();
readonly List<Z> aL    = new List<Z>();
readonly List<Z> aN    = new List<Z>();
int cv, _refPanels, _hybPanels, _invPanels, _gasPanels;
int dD, _refNeed;
int ap;
readonly List<MyProductionItem> S      = new List<MyProductionItem>();
readonly List<MyInventoryItem>  aY  = new List<MyInventoryItem>();
readonly List<MyInventoryItem>  J = new List<MyInventoryItem>();
int aq;
int au;
int an;
DateTime es     = DateTime.MinValue;
DateTime bk = DateTime.MinValue;
bool d1;
bool aa;
bool hN()
{
if (bz.Count == 0) eR();
string b9 = Me.CustomData;
if (b9 != _tagCd)
{
_tagCd = b9;
string t = cb;
e9.Clear();
int ms = b9.IndexOf("[Monitor]"), me = ms < 0 ? -1 : b9.IndexOf("\n[", ms + 1);
if (ms >= 0 && e9.TryParse(b9.Substring(ms, (me < 0 ? b9.Length : me) - ms)))
{
string v = e9.Get("Monitor", "tag").ToString(cb).Trim();
if (v.Length > 2 && v[0] == '[' && v[v.Length - 1] == ']') t = v;
bu = e9.Get("Monitor", "countLocked").ToBoolean(false);
string lk = e9.Get("Monitor", "lockTag").ToString("").Trim();
CORE_LOCK_TAG = lk.Length > 0 ? lk : "[Locked]";
}
if (t != bB) { bB = t; b4.Clear(); }
}
if (_fetchPhase == 0)
{
eJ.Clear(); eM.Clear(); cB.Clear(); c3.Clear(); dZ.Clear(); eL.Clear(); eK.Clear(); d0.Clear();
b5 = 0;
bt.Clear();
GridTerminalSystem.SearchBlocksOfName(bB, cB);
GridTerminalSystem.GetBlocksOfType(eJ);
GridTerminalSystem.GetBlocksOfType(eM);
_fetchPhase = 1;
return false;
}
if (_fetchPhase == 1)
{
if (!_parseWarm)
{
_parseWarm = true;
cP(bB + "\nInventory ores bar 2\nProduction busy #1-3 cols 2 size 1 min 1 hideEmpty group:x", 1);
return false;
}
GridTerminalSystem.GetBlocksOfType(c3);
GridTerminalSystem.GetBlocksOfType(dZ);
GridTerminalSystem.GetBlocksOfType(eL);
if (cz) GridTerminalSystem.GetBlocksOfType(eK);
if (_allWanted) GridTerminalSystem.GetBlocksOfType(d0, b => b.HasInventory);
_fetchPhase = 2;
return false;
}
_fetchPhase = 0;
a1.Clear();
for (int i = 0; i < aL.Count; i++) a1[aL[i].Asm.EntityId] = aL[i];
for (int i = 0; i < aN.Count; i++) a1[aN[i].Ref.EntityId] = aN[i];
dl.Clear();
for (int g = 0; g < az.Length; g++)
for (int i = 0; i < az[g].Count; i++) dl[az[g][i].X.EntityId * 16 + g] = az[g][i];
O.Clear(); aL.Clear(); aN.Clear();
for (int i = 0; i < az.Length; i++) az[i].Clear();
cv = _refPanels = _hybPanels = _invPanels = _gasPanels = _msgPanels = a0 = 0;
aq = 0;
au   = 0;
an   = 0;
return true;
}
bool f8()
{
int nT = cB.Count, nA = eJ.Count, nR = eM.Count, nK = c3.Count;
int nG = dZ.Count, nP = eL.Count, nC = eK.Count, total = nT + nA + nR + nK + nG + nP + nC + d0.Count;
int start = aq;
ac.GuardBegin(eD, Runtime.CurrentInstructionCount);
while (aq < total)
{
if (aq - start >= (ap == 0 ? 1 : Slice(dv))) return false;
if (!ac.Room(Runtime.CurrentInstructionCount)) return false;
int k = aq++;
if (k < nT)
{
IMyTerminalBlock b = cB[k];
string ht = b.CustomName;
if (!CoreInScope(b, ht)) continue;
if (ht.IndexOf(bB, StringComparison.OrdinalIgnoreCase) < 0) continue;
IMyTextSurfaceProvider sp = b as IMyTextSurfaceProvider;
if (sp == null || sp.SurfaceCount == 0) continue;
a0++;
bt.Add(b);
string cd = b.CustomData;
if (cd.Trim().Length == 0) { cd = bB + "\n"; b.CustomData = cd; }
a6 c;
if (!b4.TryGetValue(b.EntityId, out c) || c.Cd != cd)
{
c = cP(cd, sp.SurfaceCount);
c.Cd = cd;
b4[b.EntityId] = c;
_cfgParses++;
}
for (int j = 0; j < c.Screens.Count; j++)
gm(sp.GetSurface(c.Screens[j].Surf), c.Screens[j]);
continue;
}
if (k < nT + nA)
{
IMyAssembler a = eJ[k - nT];
string name = a.CustomName;
if (!CoreInScope(a, name) || !a.IsFunctional) continue;
Z e;
if (!a1.TryGetValue(a.EntityId, out e) || e.Asm != a) e = new Z { Asm = a };
if (e.Name != name) { e.Name = name; eo(e); e.Wrap = cu(name, e.Short); }
aL.Add(e);
continue;
}
if (k >= nT + nA + nR)
{
int g = k - nT - nA - nR;
if (g >= nK + nG + nP)
{
int c = g - nK - nG - nP;
hY(c < nC ? eK[c] : d0[c - nC], c < nC);
continue;
}
IMyTerminalBlock gb = g < nK ? (IMyTerminalBlock)c3[g] : g < nK + nG ? (IMyTerminalBlock)dZ[g - nK] : eL[g - nK - nG];
string gn = gb.CustomName;
if (!CoreInScope(gb, gn) || !gb.IsFunctional) continue;
int pl = g < nK ? 0 : g < nK + nG ? 1 : gb is IMyBatteryBlock ? 2 : gb is IMyReactor ? 3 : gb is IMySolarPanel ? 4
: (gb.BlockDefinition.SubtypeId ?? "").IndexOf("Wind", StringComparison.OrdinalIgnoreCase) >= 0 ? 5 : 6;
F ge = hp(gb, pl, gn);
if (pl == 0)
{
ge.T = c3[g];
ge.H2 = (gb.BlockDefinition.SubtypeId ?? "").IndexOf("Hydrogen", StringComparison.OrdinalIgnoreCase) >= 0;
}
else if (pl == 1) ge.G = dZ[g - nK];
else { ge.P = (IMyPowerProducer)gb; ge.B = gb as IMyBatteryBlock; }
az[pl].Add(ge);
continue;
}
IMyRefinery r = eM[k - nT - nA];
string eQ = r.CustomName;
if (!CoreInScope(r, eQ) || !r.IsFunctional) continue;
Z re;
if (!a1.TryGetValue(r.EntityId, out re) || re.Ref != r) re = new Z { Ref = r };
if (re.Name != eQ) { re.Name = eQ; eo(re); re.Wrap = cu(eQ, re.Short); }
aN.Add(re);
}
return true;
}
int b5, _finPos;
bool f9()
{
bool aD = ap == 0;
if (b5 == 0)
{
aL.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
aN.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
for (int g = 0; g < az.Length; g++)
az[g].Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
cl.Clear(); di.Clear();
for (int i = 0; i < aL.Count; i++) aL[i].OnScreen = false;
for (int i = 0; i < aN.Count; i++) aN[i].OnScreen = false;
b5 = 1; _finPos = 0;
if (aD) return false;
}
while (_finPos < O.Count)
{
int i = _finPos++;
ar p = O[i];
if (p.Cfg != null) { hM(ref p); O[i] = p; }
if (aD || p.Surf.ContentType != ContentType.SCRIPT || p.Surf.Script != "")
fy(p.Surf);
if (aD) return false;
}
b5 = 0;
be = false;
for (int i = 0; i < O.Count; i++) if (O[i].Cfg != null && O[i].Cfg.HasInv) be = true;
bool cw = false, aw = false;
for (int i = 0; i < O.Count; i++)
if (O[i].Cfg != null) { cw |= O[i].Cfg.HasCrg; aw |= O[i].Cfg.HasAll; }
_allRe = cw && !cz || aw && !_allWanted;
cz = cw; _allWanted = aw;
dD = 0; _refNeed = 0;
for (int i = 0; i < aL.Count; i++) if (aL[i].OnScreen) dD++;
for (int i = 0; i < aN.Count; i++) if (aN[i].OnScreen) _refNeed++;
if (b7 == null) fW();
if (aS.Length < O.Count) aS = new long[O.Count];
for (int i = 0; i < aS.Length; i++) aS[i] = long.MinValue;
if (aA.Length < O.Count)
{
DateTime[] at = new DateTime[O.Count];
bool[] sh = new bool[O.Count];
for (int i = 0; i < at.Length; i++)
{
if (i < aA.Length) { at[i] = aA[i]; sh[i] = bh[i]; }
else at[i] = DateTime.MinValue;
}
aA = at; bh = sh;
}
if (bf.Length < O.Count)
{
int[] pg = new int[O.Count];
DateTime[] fl = new DateTime[O.Count];
for (int i = 0; i < pg.Length; i++)
{
if (i < bf.Length) { pg[i] = bf[i]; fl[i] = a8[i]; }
else fl[i] = DateTime.MinValue;
}
bf = pg; a8 = fl;
}
aq = 0;
au   = 0;
an   = 0;
a1.Clear();
if (aR == 0) aR = 1;
ap++;
aa   = _allRe;
bk = b8 ? DateTime.UtcNow.AddSeconds(bT) : DateTime.UtcNow;
er     = DateTime.UtcNow.AddSeconds(eX);
dl.Clear();
d1        = true;
return true;
}
void gm(IMyTextSurface s, ab U)
{
Vector2 hC = s.TextureSize, db = s.SurfaceSize;
ar p = new ar { Surf = s, Cfg = U,
TexW = hC.X, TexH = hC.Y, W = db.X, H = db.Y,
VX = (hC.X - db.X) / 2f, VY = (hC.Y - db.Y) / 2f };
if (U.Msg != null)
{
p.Kind = KIND_MSG; p.Msg = U.Msg; p.Cfg = null;
p.X0 = p.VX; p.Y0 = p.VY;
int bC = 1, longest = 0, run = 0;
for (int i = 0; i < U.Msg.Length; i++)
{
if (U.Msg[i] == '\n') { bC++; run = 0; continue; }
if (++run > longest) longest = run;
}
float f = bF(longest, p.W * 0.9f, 0.7f);
float iX = p.H * 0.8f / (bC * 30f);
p.MsgScale = f < iX ? f : iX;
p.MsgX = p.TexW / 2f - longest * bJ * p.MsgScale / 2f;
float th = bC * 30f * p.MsgScale;
p.MsgY = p.VY + (p.H > th + 20f ? (p.H - th) / 2f : 10f);
_msgPanels++;
}
O.Add(p);
}
void hM(ref ar p)
{
bool a = false, r = false, gs = false, tOn = false, lOn = false;
ab U = p.Cfg;
U.HasState = false;
List<ax> ss = U.Sects;
for (int s = 0; s < ss.Count; s++)
{
ax C = ss[s];
if (gu(C) == 1) tOn = true; else lOn = true;
if (C.Kind == KIND_INV)
{
C.Slot = 0;
if (C.Group != null && di.Count < 31)
{
em(C.Group);
di.Add(new bK { Ids = new HashSet<long>(d2) });
C.Slot = di.Count;
}
continue;
}
C.Ent.Clear(); C.Cand.Clear(); C.Fixed = 0;
if (C.State > 0) U.HasState = true;
if (C.Group != null) em(C.Group);
if (C.Kind >= K_TANK) { f5(C); gs = true; continue; }
List<Z> bE = C.Kind == aF ? aL : aN;
int fx = C.Count, ew = 0, da = 0;
for (int i = 0; i < bE.Count && (fx < 0 || ew < fx); i++)
{
Z m = bE[i];
if (!gB(m.Name, C) || C.Group != null && !d2.Contains((C.Kind == aF ? (IMyTerminalBlock)m.Asm : m.Ref).EntityId)
|| !fM(C, ++da, m.Num)) continue;
C.Cand.Add(Ent(C.Kind, i)); m.OnScreen = true; ew++;
}
if (C.State > 0) ca(C);
else
{
C.Ent.AddRange(C.Cand);
if (fx < 0 && ew == 0) fx = 1;
for (; ew < fx && !C.Hide; ew++) C.Ent.Add(Ent(C.Kind, -1));
}
if (C.Kind == aF) a = true; else r = true;
}
int d_ = (a ? 1 : 0) + (r ? 1 : 0) + (gs ? 1 : 0) + (U.HasInv ? 1 : 0);
p.Kind = d_ > 1 ? KIND_HYB : a ? aF : r ? KIND_REF : gs ? KIND_GAS : KIND_INV;
if (p.Kind == aF) cv++; else if (p.Kind == KIND_REF) _refPanels++;
else if (p.Kind == KIND_INV) _invPanels++; else if (p.Kind == KIND_GAS) _gasPanels++; else _hybPanels++;
float gw = p.W - 2f * cr, gh = p.H - 2f * cr;
float th = tOn ? (lOn ? gh / 2f : gh) : 0f;
p.X0 = p.VX + cr; p.Y0 = p.VY + cr;
cq t = U.T, l = U.L;
t.On = tOn; t.X0 = p.X0; t.Y0 = p.Y0;      t.W = gw; t.H = th;
l.On = lOn; l.X0 = p.X0; l.Y0 = p.Y0 + th; l.W = gw; l.H = gh - th;
U.LBuilt = -1;
dR(U);
}
void f5(ax C)
{
List<F> bE = az[C.Kind - K_TANK];
for (int g = 0; g < (C.Kind == K_TANK && C.Gas == 0 ? 2 : 1); g++)
{
if (!C.Total) break;
cg t = new cg { Kind = C.Kind, Gas = C.Kind == K_TANK ? (C.Gas == 0 ? g + 1 : C.Gas) : 0 };
for (int i = 0; i < bE.Count; i++)
if (eY(bE[i], C, t.Gas)) { t.M.Add(i); bE[i].OnScreen = true; }
if (t.M.Count == 0 && (C.Opt || C.Gas == 0 && C.Kind == K_TANK)) continue;
C.Ent.Add(Ent(gx, cl.Count));
cl.Add(t);
}
int ew = 0, da = 0;
C.Fixed = C.Ent.Count;
for (int i = 0; i < bE.Count && !(C.Total && C.Count < 0) && (C.Count < 0 || ew < C.Count); i++)
{
F g = bE[i];
if (!eY(g, C, C.Gas)) continue;
if (C.ByNum && g.Wrap == null) { cZ(g.Name, out g.Short, out g.Num); g.Wrap = cu(g.Name, g.Short); }
if (!fM(C, ++da, g.Num)) continue;
C.Cand.Add(Ent(C.Kind, i)); g.OnScreen = true; ew++;
}
if (C.State > 0) ca(C); else C.Ent.AddRange(C.Cand);
if (C.Ent.Count == 0 && !C.Opt && !C.Hide && C.State == 0) C.Ent.Add(Ent(C.Kind, -1));
}
bool eY(F e, ax C, int iZ)
{
if ((iZ == 1 && !e.H2) || (iZ == 2 && e.H2)) return false;
if (C.Group != null && !d2.Contains(e.X.EntityId)) return false;
for (int i = 0; i < C.Inc.Count; i++)
if (e.Name.IndexOf(C.Inc[i], StringComparison.OrdinalIgnoreCase) < 0) return false;
for (int i = 0; i < C.Exc.Count; i++)
if (e.Name.IndexOf(C.Exc[i], StringComparison.OrdinalIgnoreCase) >= 0) return false;
return true;
}
int gu(ax s) { return s.Form != 0 ? s.Form : (s.Kind == KIND_INV ? 2 : 1); }
void dR(ab U)
{
U.T.E.Clear(); U.L.E.Clear();
U.T.FixC = U.L.FixC = 0; U.T.FixK = U.L.FixK = 0f;
for (int i = 0; i < U.Sects.Count; i++)
{
ax x = U.Sects[i];
cq b = gu(x) == 1 ? U.T : U.L;
b.E.AddRange(x.Ent);
if (x.Cols > 0) b.FixC = x.Cols;
if (x.Size > 0) b.FixK = x.Size;
}
h4(U.T, eT, eS, f3);
h4(U.L, iG, f4, gG);
}
void h4(cq b, float cw, float ch, float c8)
{
if (!b.On) { b.Pages = 0; return; }
int n = b.E.Count, nn = n > 0 ? n : 1;
if (b.FixC > 0 || b.FixK > 0)
{
float k; int c, r;
if (b.FixK > 0) { k = b.FixK; c = (int)(b.W / (cw * k)); r = (int)(b.H / (ch * k)); }
else
{
c = b.FixC; r = (nn + c - 1) / c;
k = Math.Min(b.W / (c * cw), b.H / (r * ch));
if (k > bd) k = bd;
if (k < c8) { k = c8; r = (int)(b.H / (ch * k)); }
}
if (c < 1) c = 1;
if (r < 1) r = 1;
b.K = k; b.Cols = c; b.Rows = r; b.Per = c * r; b.Pages = (nn + b.Per - 1) / b.Per;
}
else g4(nn, b.W, b.H, cw, ch, c8, out b.K, out b.Cols, out b.Rows, out b.Per, out b.Pages);
b.BW = b.W / b.Cols; b.BH = b.H / b.Rows;
}
void g4(int n, float aw, float ah, float cw, float ch, float c8,
out float k, out int fd, out int fq, out int hz, out int bD)
{
float best = -1f;
int bc = 1, br = 1, bestEmpty = int.MaxValue;
for (int c = 1; c <= g1 && c <= n; c++)
{
int rr = (n + c - 1) / c;
float kk = aw / (c * cw), kh = ah / (rr * ch);
if (kh < kk) kk = kh;
if (kk > bd) kk = bd;
int hx = c * rr - n;
if (kk > best + 0.001f || (kk > best - 0.001f && hx < bestEmpty))
{ best = kk; bc = c; br = rr; bestEmpty = hx; }
}
if (best >= c8 - 0.001f) { k = best; fd = bc; fq = br; hz = n; bD = 1; return; }
k = c8;
fd = (int)(aw / (cw * c8) + 0.001f);
fq = (int)(ah / (ch * c8) + 0.001f);
if (fd < 1) fd = 1;
if (fq < 1) fq = 1;
hz = fd * fq;
bD = (n + hz - 1) / hz;
}
readonly Dictionary<int, string> gP = new Dictionary<int, string>();
string i8(int g, int n)
{
string m; int bi = g * 1000 + n;
if (!gP.TryGetValue(bi, out m)) { m = (g + 1).ToString() + "/" + n.ToString(); gP[bi] = m; }
return m;
}
int fN(ar p)
{
if (p.Cfg == null) return 0;
int t = p.Cfg.T.Pages, l = p.Cfg.L.Pages;
return t > l ? t : l;
}
ax h1(ax s)
{
ax c = new ax { Count = s.Count, Form = s.Form, Total = s.Total, From = s.From, To = s.To, ByNum = s.ByNum,
State = s.State, Cols = s.Cols, Size = s.Size, Hide = s.Hide, Group = s.Group };
c.Inc.AddRange(s.Inc); c.Exc.AddRange(s.Exc);
return c;
}
bool iH(string w, ax s)
{
bool fk = w[0] == '#';
string r = fk ? w.Substring(1) : w;
int d = r.IndexOf('-'), a, b;
if (d < 0) { if (!fk || !int.TryParse(r, out a)) return false; b = a; }
else if (!int.TryParse(r.Substring(0, d), out a) || !int.TryParse(r.Substring(d + 1), out b)) return false;
if (a < 1 || b < a) return false;
s.From = a; s.To = b; s.ByNum = fk;
return true;
}
bool fM(ax s, int da, string fk)
{
if (s.From == 0) return true;
int v = da;
if (s.ByNum && !int.TryParse(fk ?? "", out v)) return false;
return v >= s.From && v <= s.To;
}
readonly HashSet<long> d2 = new HashSet<long>();
readonly List<IMyTerminalBlock> eN = new List<IMyTerminalBlock>();
void em(string name)
{
d2.Clear();
IMyBlockGroup g = GridTerminalSystem.GetBlockGroupWithName(name);
if (g == null) return;
g.GetBlocks(eN);
for (int i = 0; i < eN.Count; i++) d2.Add(eN[i].EntityId);
eN.Clear();
}
readonly List<int> cJ = new List<int>();
bool ca(ax s)
{
cJ.Clear();
for (int j = 0; j < s.Fixed && j < s.Ent.Count; j++) cJ.Add(s.Ent[j]);
for (int j = 0; j < s.Cand.Count; j++)
{
int e = s.Cand[j], k = e >> 20, i = e & bq;
bool on, busy;
if (k == aF) { on = aL[i].Asm.Enabled; busy = aL[i].Producing; }
else if (k == KIND_REF) { on = aN[i].Ref.Enabled; busy = aN[i].Ore != null; }
else { on = az[k - K_TANK][i].On; busy = on; }
if (s.State == 3 ? !on : on && (s.State == 1) == busy) cJ.Add(e);
}
bool el = cJ.Count == s.Ent.Count;
for (int j = 0; el && j < cJ.Count; j++) el = cJ[j] == s.Ent[j];
if (el) return false;
s.Ent.Clear(); s.Ent.AddRange(cJ);
return true;
}
void g5(ab U)
{
bool ch = false;
for (int i = 0; i < U.Sects.Count; i++) if (U.Sects[i].State > 0) ch |= ca(U.Sects[i]);
if (ch) dR(U);
}
bool gB(string name, ax s)
{
for (int i = 0; i < s.Inc.Count; i++)
if (name.IndexOf(s.Inc[i], StringComparison.OrdinalIgnoreCase) < 0) return false;
for (int i = 0; i < s.Exc.Count; i++)
if (name.IndexOf(s.Exc[i], StringComparison.OrdinalIgnoreCase) >= 0) return false;
return true;
}
bool Eq(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
a6 cP(string cd, int count)
{
a6 c = new a6();
string ha = bB.Substring(0, bB.Length - 1);
int da = 0;
ab U = null;
while (da <= cd.Length)
{
int nl = cd.IndexOf('\n', da);
if (nl < 0) nl = cd.Length;
string a_ = cd.Substring(da, nl - da).Trim();
da = nl + 1;
if (a_.Length == 0 || a_[0] == ';' || a_[0] == '#') continue;
if (a_[0] == '[')
{
dW(c, U);
U = null;
if (a_[a_.Length - 1] != ']' ||
!a_.StartsWith(ha, StringComparison.OrdinalIgnoreCase)) continue;
string cQ = a_.Substring(ha.Length, a_.Length - ha.Length - 1).Trim();
int n = 0;
if (cQ.Length > 0 && (cQ[0] != '@' || !int.TryParse(cQ.Substring(1).Trim(), out n))) continue;
if (n >= 0 && n < count) U = new ab { Surf = n };
continue;
}
if (U != null && U.Msg == null) gE(U, a_);
}
dW(c, U);
if (c.Screens.Count == 0)
c.Screens.Add(new ab { Surf = 0, Msg = "HAM-Monitor\n\nAdd to Custom Data:\n" + bB +
"\nProduction" + hq });
return c;
}
static readonly string[] f2 = {
"", "HAM-Monitor help\n\nWrite  Help <topic>\n\nMachines   refineries, assemblers\nGas        tanks, generators\nPower      batteries, reactors\nCargo      containers\nInventory  items in storage\nOptions    1-3  group:  busy\nLayout     box  list  cols\nSetup      names, limits",
"Machines", "Machines\n\nRefineries        all refineries\nAssemblers        all assemblers\nProduction        both\nRefineries 4      four slots\nAssemblers +Tech  name has Tech\nAssemblers -Kit   name without Kit",
"Gas", "Gas\n\nHydrogen          hydrogen tanks\nOxygen            oxygen tanks\nTanks             both\nGenerators        O2/H2 generators\nHydrogen total    one summary tile\nHydrogen total 4  summary + 4 tanks",
"Power", "Power\n\nBatteries         batteries\nReactors          reactors\nSolar  Wind       panels, turbines\nEngines           hydrogen engines\nPower             all of them\nPower total       a tile per kind",
"Cargo", "Cargo\n\nCargo             containers\nCargo all         every block with items\nCargo total       one summary tile",
"Inventory", "Inventory\n\nInventory         every item\nInventory ores    or ingots, components,\n                  ammo, tools, bottles,\n                  survival\n+word  -word      include / leave out\nmin 1000          at least 1,000\nsort name         or sort amount\nbar               stock against limit\nbelow             only items short",
"Options", "Options (any line)\n\n1-3               first three\n#4-6              names ending 04-06\nbusy idle off     by state\nhideEmpty         no empty slots\npage 2            stay on page 2\ncycle 15          flip every 15 s\ngroup:Name        a group (put last)",
"Layout", "Layout\n\nbox  list         tiles or rows\ncols 3            three columns\nsize 1.5          bigger tiles\n[HAM-LCD @1]      the block's 2nd screen",
"Setup", "Setup (this PB's Custom Data)\n\n[Monitor]  tag=[LCD]\n           lockTag=[Locked]\n[Names]    SteelPlate=Plates\n[Limits]   SteelPlate=50000\n           SteelPlate=<50000\n           (= at most)\nArgument   rescan, help, stats\n           list" };
string gy()
{
if (!be) return "Add an Inventory screen first -\nthe item list comes from its scan.";
if (_sweeps == 0) return "Still scanning - try again in a moment.";
List<string> k = new List<string>(aB);
k.Sort();
string cd = Me.CustomData;
int a = e1(ref cd, eC, k, true), b = e1(ref cd, ec, k, false);
if (a + b == 0) return "Nothing new to add.";
Me.CustomData = cd;
return "Added " + a + " names and " + b + " limits.\n[Names]: remove the ; and edit.\n[Limits]: type a number after =.";
}
int e1(ref string cd, string h, List<string> k, bool names)
{
int i = cd.IndexOf("[" + h + "]");
if (i < 0) { cd = cd.TrimEnd() + "\n\n[" + h + "]\n"; i = cd.Length - h.Length - 3; }
int e = cd.IndexOf("\n[", i + 1);
if (e < 0) e = cd.Length;
string C = cd.Substring(i, e - i), g = null;
StringBuilder sb = new StringBuilder();
int n = 0;
foreach (string bi in k)
{
string ba = bi.Substring(bi.IndexOf('/') + 1);
if (C.Contains("\n" + bi + "=") || C.Contains(";" + bi + "=") ||
C.Contains("\n" + ba + "=") || C.Contains(";" + ba + "=")) continue;
string t = bi.Substring(0, bi.IndexOf('/'));
if (t != g) { g = t; sb.Append("\n; ").Append(t); }
sb.Append('\n');
if (names) sb.Append(';');
sb.Append(bi).Append('=');
if (names) sb.Append(cX(bi));
n++;
}
while (e > i && char.IsWhiteSpace(cd[e - 1])) e--;
if (n > 0) cd = cd.Substring(0, e) + sb + cd.Substring(e);
return n;
}
string eZ(string iS)
{
for (int i = 2; i < f2.Length; i += 2) if (Eq(iS, f2[i])) return f2[i + 1];
return f2[1];
}
const string hq = "\n\nWrite Help for\nall commands";
string d3;
DateTime cD;
void dW(a6 c, ab U)
{
if (U == null) return;
if (U.Msg == null && U.Sects.Count == 0)
U.Msg = "HAM-Monitor\n\nNo command under\n" + bB + "\n\ne.g. Production" + hq;
c.Screens.Add(U);
}
void gE(ab U, string a_)
{
string[] t = a_.Split(' ');
int v;
if (Eq(t[0], "cycle"))
{
if (t.Length > 1 && int.TryParse(t[1], out v) && v >= 0) U.Cycle = v;
return;
}
bool iW = Eq(t[0], "Assemblers"), rf = Eq(t[0], "Refineries"), prod = Eq(t[0], "Production");
bool inv = Eq(t[0], "Inventory");
int gk = Eq(t[0], "Hydrogen") ? 1 : Eq(t[0], "Oxygen") ? 2 : Eq(t[0], "Tanks") ? 3 : Eq(t[0], "Generators") ? 4 : 0;
int pk = Eq(t[0], "Batteries") ? K_BAT : Eq(t[0], "Reactors") ? K_REA : Eq(t[0], "Solar") ? K_SOL
: Eq(t[0], "Wind") ? K_WIN : Eq(t[0], "Engines") ? K_ENG : Eq(t[0], "Power") ? 1
: Eq(t[0], "Cargo") ? K_CRG : 0;
bool fS = false;
if (Eq(t[0], "Help")) { U.Msg = eZ(t.Length > 1 ? t[1] : ""); return; }
if (!iW && !rf && !prod && !inv && gk == 0 && pk == 0) {
U.Msg = "Unknown command:\n" + fY(a_, 24) + "\n\nCommands:\nRefineries Assemblers\nProduction Inventory\nHydrogen Oxygen Tanks\n"
+ "Generators Batteries\nReactors Solar Wind\nEngines Power Cargo\nHelp";
return;
}
ax s = new ax();
for (int i = 1; i < t.Length; i++)
{
string w = t[i];
if (w.Length == 0) continue;
if (Eq(w, "page"))
{
if (i + 1 < t.Length && int.TryParse(t[i + 1], out v) && v >= 1) { U.Pin = v; i++; }
}
else if (Eq(w, "box"))  s.Form = 1;
else if (Eq(w, "list")) s.Form = 2;
else if (Eq(w, "total")) s.Total = true;
else if (Eq(w, "all")) fS = true;
else if (Eq(w, "bar")) s.Bar = true;
else if (Eq(w, "below")) s.Below = true;
else if (inv && iC(w, s)) { }
else if (iH(w, s)) { }
else if (w.StartsWith("group:", StringComparison.OrdinalIgnoreCase))
{
s.Group = a_.Substring(a_.IndexOf(w, StringComparison.Ordinal) + 6).Trim();
break;
}
else if (Eq(w, "busy")) s.State = 1;
else if (Eq(w, "idle")) s.State = 2;
else if (Eq(w, "off")) s.State = 3;
else if (Eq(w, "hideEmpty")) s.Hide = true;
else if ((Eq(w, "cols") || Eq(w, "min")) && i + 1 < t.Length && int.TryParse(t[i + 1], out v) && v >= 1)
{ if (Eq(w, "cols")) s.Cols = v; else s.Min = v * 1000000L; i++; }
else if (Eq(w, "size") && i + 1 < t.Length)
{ float f; if (float.TryParse(t[++i], out f) && f > 0.2f) s.Size = f > bd ? bd : f; }
else if (Eq(w, "sort"))
{
if (i + 1 < t.Length) { i++; s.Sort = Eq(t[i], "name") ? 2 : Eq(t[i], "amount") ? 1 : 0; }
}
else if (w[0] == '+' && w.Length > 1) s.Inc.Add(w.Substring(1));
else if (w[0] == '-' && w.Length > 1) s.Exc.Add(w.Substring(1));
else if (int.TryParse(w, out v) && v >= 1) s.Count = v;
}
if (inv) { s.Kind = KIND_INV; U.Sects.Add(s); U.HasInv = true; return; }
if (gk > 0) { s.Kind = gk == 4 ? K_GEN : K_TANK; s.Gas = gk == 3 ? 0 : gk; U.Sects.Add(s); return; }
if (pk == K_CRG) { U.HasCrg |= !fS; U.HasAll |= fS; if (fS) pk = K_INVB; }
if (pk > 1) { s.Kind = pk; U.Sects.Add(s); return; }
if (pk == 1)
{
for (int k = K_BAT; k <= K_ENG; k++)
{
ax s2 = h1(s);
s2.Kind = k; s2.Opt = true;
U.Sects.Add(s2);
}
return;
}
if (rf || prod) { s.Kind = KIND_REF; U.Sects.Add(s); }
if (iW || prod)
{
ax s2 = s;
if (prod) s2 = h1(s);
s2.Kind = aF;
U.Sects.Add(s2);
}
}
bool h8()
{
if (bt.Count > 0)
{
if (c0 >= bt.Count) c0 = 0;
IMyTerminalBlock b = bt[c0++];
a6 c;
if (b.Closed || !b4.TryGetValue(b.EntityId, out c) || c.Cd != b.CustomData)
{
aa = true;
_cfgEdits++;
}
}
gC();
if (c7 != null && Me.CustomData != c7) aa = true;
DateTime now = DateTime.UtcNow;
if (ap == 0) aa = true;
if (!aa && now >= bk)
{
if (now >= er) aa = true;
else
{
int r = gO();
if (r == 0) return false;
if (r == 2) aa = true;
else bk = now.AddSeconds(bT);
}
}
if (aa)
{
_fetchPhase = 0;
V.Goto(dB);
return false;
}
if (d1) { d1 = false; return true; }
return now >= es;
}
bool g7()
{
g_ = DateTime.UtcNow;
int na = aL.Count, nm = na + aN.Count, total = nm;
for (int g = 0; g < az.Length; g++) total += az[g].Count;
ac.GuardBegin(fA, Runtime.CurrentInstructionCount);
int dO = 0;
while (au < total)
{
if (dO >= Slice(eg)) return false;
if (!ac.Room(Runtime.CurrentInstructionCount)) return false;
int k = au++;
if (k >= nm)
{
int j = k - nm, p = 0;
while (j >= az[p].Count) j -= az[p++].Count;
F e = az[p][j];
if (e.OnScreen && hr(e.P != null ? 3 : e.Ic != null ? 4 : 2, dO)) { au--; return false; }
if (e.OnScreen) { if (e.P != null) gM(e, p + K_TANK); else if (e.Ic != null) gK(e); else gL(e); dO++; }
continue;
}
Z m = k < na ? aL[k] : aN[k - na];
if (!m.OnScreen) continue;
if (hr(k < na ? 0 : 1, dO)) { au--; return false; }
dO++;
if (k < na) dV(m);
else        eh(m);
}
au = 0;
return true;
}
bool eq, _parseWarm;
void g8(ab U, int ay)
{
for (int b = 0; b < 2; b++)
{
cq d = b == 0 ? U.T : U.L;
if (!d.On || d.Per <= 0) continue;
int cK = (ay % Math.Max(d.Pages, 1)) * d.Per;
for (int j = cK; j < cK + d.Per && j < d.E.Count; j++)
{
int e = d.E[j], i = e & bq;
if (i != bq) h5(e >> 20, i);
}
}
}
bool g6()
{
int hw = 0;
DateTime now = DateTime.UtcNow;
while (hw < ee && an < O.Count)
{
int r = an;
ar p = O[an++];
if (p.Cfg != null && p.Cfg.HasState) g5(p.Cfg);
int ay = 0, bD = fN(p);
if (bD > 1)
{
ab U = p.Cfg;
if (U.Pin > 0) ay = (U.Pin < bD ? U.Pin : bD) - 1;
else
{
ay = bf[r];
if (ay >= bD) ay = 0;
if (U.Cycle > 0 && now >= a8[r])
{
if (a8[r] != DateTime.MinValue) ay = (ay + 1) % bD;
a8[r] = now.AddSeconds(U.Cycle);
}
bf[r] = ay;
}
}
long i3 = g3(p, ay);
bool el = i3 == aS[r];
bool gV = now >= aA[r];
if (el && !gV) { c4[p.Kind]++; continue; }
if (!eq && p.Cfg != null)
{
eq = true;
g8(p.Cfg, ay);
an--;
return false;
}
if (gV)
{
bh[r] = !bh[r];
aA[r] = now.AddSeconds(ef);
dI++;
}
d4 = bh[r];
if (el) e_[p.Kind]++;
aS[r] = i3;
hw++;
a7 = p.Kind;
gr(p, ay);
}
if (an < O.Count) return false;
an = 0;
es = DateTime.UtcNow.AddSeconds(ed);
return true;
}
bool h_()
{
if (!be) return true;
ac.GuardBegin(gJ, Runtime.CurrentInstructionCount);
if (aR == 1)
{
cA.Clear();
GridTerminalSystem.GetBlocksOfType(cA);
_invPos = 0; _invStamp++; _invNew.Clear(); _invBlocksNew = 0;
aR = 2;
return true;
}
if (aR == 2)
{
int n = 0, seen = 0;
while (_invPos < cA.Count)
{
if (n >= Slice(cs) || seen >= dr) return true;
if (!ac.Room(Runtime.CurrentInstructionCount)) return true;
IMyTerminalBlock b = cA[_invPos++];
seen++;
if (!b.HasInventory) continue;
n++;
string nm = b.CustomName;
if (!CoreInScope(b, nm) &&
!(bu && nm.Contains(CORE_LOCK_TAG) && CoreInScope(b, ""))) continue;
_invBlocksNew++;
for (int k = 0; k < b.InventoryCount; k++)
{
IMyInventory inv = b.GetInventory(k);
aX a3;
if (!cm.TryGetValue(inv, out a3)) { a3 = new aX { Inv = inv, B = b }; cm[inv] = a3; }
a3.Stamp = _invStamp;
_invNew.Add(a3);
}
}
bZ.Clear();
foreach (var kv in cm)
if (kv.Value.Stamp != _invStamp) bZ.Add(kv.Key);
for (int i = 0; i < bZ.Count; i++)
{
aX g = cm[bZ[i]];
for (int j = 0; j < g.N; j++) { bm[g.T[j]] -= g.A[j]; aV[g.T[j]] = ++co; }
cm.Remove(bZ[i]);
}
List<aX> sw = bY; bY = _invNew; _invNew = sw; _invNew.Clear();
_invBlocks = _invBlocksNew;
cA.Clear();
_scanPos = 0;
aR = 0;
return true;
}
int iY = 0, reads = 0, cnt = bY.Count;
while (cnt > 0 && iY < Slice(e4) && reads < Slice(cY))
{
if (!ac.Room(Runtime.CurrentInstructionCount)) break;
if (_scanPos >= cnt) _scanPos = 0;
aX a3 = bY[_scanPos++];
iY++;
if (a3.B.Closed)
{
for (int j = 0; j < a3.N; j++) { bm[a3.T[j]] -= a3.A[j]; aV[a3.T[j]] = ++co; }
a3.N = 0; a3.Fp = 0; a3.Force = false;
}
else
{
long fp = CoreFingerprint(a3.Inv);
if (fp != a3.Fp || a3.Force) { hL(a3, fp); reads++; }
}
if (_scanPos >= cnt)
{
int st, c;
CoreFpRotate(cnt, out st, out c);
for (int i = 0; i < c; i++) bY[(st + i) % cnt].Force = true;
DateTime now = DateTime.UtcNow;
if (dJ != DateTime.MinValue) d6 = (now - dJ).TotalSeconds;
dJ = now;
_lastSweepReads = ce + reads; ce = -reads;
_sweeps++;
_scanPos = 0;
break;
}
}
ce += reads;
return true;
}
void hL(aX r, long fp)
{
for (int j = 0; j < r.N; j++) { bm[r.T[j]] -= r.A[j]; aV[r.T[j]] = ++co; }
cI.Clear();
r.Inv.GetItems(cI);
int n = cI.Count;
if (r.T.Length < n) { int sz = r.T.Length; while (sz < n) sz *= 2; r.T = new int[sz]; r.A = new long[sz]; }
for (int j = 0; j < n; j++)
{
MyInventoryItem it = cI[j];
int ix;
if (!fR.TryGetValue(it.Type, out ix)) ix = hE(it.Type);
long a = it.Amount.RawValue;
r.T[j] = ix; r.A[j] = a;
bm[ix] += a;
aV[ix] = ++co;
}
r.N = n; r.Fp = fp; r.Force = false;
}
int hE(MyItemType t)
{
int ix = aB.Count;
fR[t] = ix;
string hD = t.TypeId;
string bi = (hD.StartsWith("MyObjectBuilder_") ? hD.Substring(16) : hD) + "/" + t.SubtypeId;
aB.Add(bi);
if (bm.Length <= ix)
{
int sz = bm.Length * 2;
long[] g = new long[sz]; long[] fr = new long[sz], lm = new long[sz]; int[] st = new int[sz], fv = new int[sz];
string[] fs = new string[sz];
for (int i = 0; i < bm.Length; i++)
{ g[i] = bm[i]; fr[i] = ck[i]; st[i] = aV[i]; fv[i] = _fmtVer[i]; fs[i] = bQ[i]; lm[i] = _lim[i]; }
bm = g; ck = fr; aV = st; _fmtVer = fv; bQ = fs; _lim = lm;
}
ck[ix] = -1; bQ[ix] = ""; _lim[ix] = ho(bi);
a9.Add(cX(bi));
_typeWrap.Add(de(a9[ix], a2));
_typeIcon.Add(bV(hD + "/" + t.SubtypeId));
string g2 = bi.Substring(0, bi.IndexOf('/'));
int rank = 7;
for (int i = 0; i < dt.Length; i++) if (dt[i] == g2) { rank = i; break; }
et.Add(rank);
return ix;
}
bool h9()
{
if (!be) return true;
if (_nameLoads != _listLoads)
{
_listLoads = _nameLoads;
for (int i = 0; i < aB.Count; i++) { a9[i] = cX(aB[i]); _typeWrap[i] = de(a9[i], a2); _lim[i] = ho(aB[i]); }
}
ac.GuardBegin(gI, Runtime.CurrentInstructionCount);
while (_listCursor < O.Count)
{
if (!ac.Room(Runtime.CurrentInstructionCount)) return false;
ab U = O[_listCursor++].Cfg;
if (U != null && U.HasInv) gq(U);
}
_listCursor = 0;
return true;
}
void gq(ab U)
{
if (_sweeps == 0 && (aR != 0 || bY.Count > 0))
{
if (U.Loading) return;
U.Loading = true;
for (int s = 0; s < U.Sects.Count; s++)
if (U.Sects[s].Kind == KIND_INV) { U.Sects[s].Ent.Clear(); U.Sects[s].Ent.Add(Ent(KIND_INV, -1)); }
dR(U);
return;
}
bool eO = U.LBuilt < 0 || U.Loading;
U.Loading = false;
for (int s = 0; s < U.Sects.Count; s++)
{
ax C = U.Sects[s];
if (C.Kind != KIND_INV) continue;
if (C.MatchN != aB.Count || C.MatchLoads != _listLoads) { gA(C); eO = true; }
for (int i = 0; i < C.Match.Count && !eO; i++)
if (aV[C.Match[i] & 0xFFFFF] > U.LBuilt) eO = true;
}
if (!eO) return;
U.LBuilt = co;
for (int s = 0; s < U.Sects.Count; s++)
{
ax C = U.Sects[s];
if (C.Kind != KIND_INV) continue;
cE.Clear();
long[] am = bm;
bK gi = f1(C.Slot);
if (gi != null) am = i7(gi);
for (int i = 0; i < C.Match.Count; i++)
{
int m = C.Match[i], ix = m & 0xFFFFF;
if (ix > 0x7FF) continue;
if (C.Below)
{
long L = _lim[ix];
if (L > 0 ? am[ix] < L : L < 0 && am[ix] * 10 >= -L * 9) cE.Add(gH(ix, C.Sort, am[ix]));
}
else if (am[ix] >= C.Min && (am[ix] > 0 || (m & (1 << 30)) != 0 && !C.Hide)) cE.Add(gH(ix, C.Sort, am[ix]));
}
cE.Sort();
int hk = C.Count > 0 && C.Count < cE.Count ? C.Count : cE.Count, fr0 = 0;
if (C.From > 0) { fr0 = C.From - 1; if (C.To < hk) hk = C.To; }
C.Ent.Clear();
for (int i = fr0; i < hk; i++) C.Ent.Add(Ent(KIND_INV, (int)(cE[i] & 0x7FF) | C.Slot << 12 | (C.Bar ? 0x40000 : 0)));
}
dR(U);
}
long gH(int ix, int iy, long a)
{
long v;
if (iy == 2)
{
v = 0;
string n = a9[ix];
for (int i = 0; i < 5; i++)
{
int c = i < n.Length ? n[i] : 0;
if (c >= 'a' && c <= 'z') c -= 32;
v = (v << 8) | (long)(c > 255 ? 255 : c);
}
}
else
{
if (a < 0) a = 0;
int e = 0;
while (a >= (1L << 34)) { a >>= 1; e++; }
v = ((1L << 40) - 1) - (((long)e << 34) | a);
}
long rk = iy == 0 ? et[ix] : 0;
return (rk << 51) | (v << 11) | (long)(ix & 0x7FF);
}
void jk(int ix)
{
if (ck[ix] == bm[ix]) return;
ck[ix] = bm[ix];
string f = ae(bm[ix] / 1000000.0);
if (f != bQ[ix]) { bQ[ix] = f; _fmtVer[ix]++; }
}
long[] i7(bK g)
{
int n = bm.Length;
if (g.T.Length != n)
{
g.T = new long[n]; g.FRaw = new long[n]; g.FStr = new string[n]; g.FVer = new int[n];
for (int i = 0; i < n; i++) g.FRaw[i] = -1;
}
for (int i = 0; i < n; i++) g.T[i] = 0;
for (int r = 0; r < bY.Count; r++)
{
aX a3 = bY[r];
if (a3.B.Closed || !g.Ids.Contains(a3.B.EntityId)) continue;
for (int j = 0; j < a3.N; j++) g.T[a3.T[j]] += a3.A[j];
}
return g.T;
}
bK f1(int sl) { return sl > 0 && sl <= di.Count ? di[sl - 1] : null; }
int i6(int sl, int ix)
{
bK g = f1(sl);
if (g == null || ix >= g.T.Length) { jk(ix); return _fmtVer[ix]; }
if (g.FRaw[ix] != g.T[ix])
{
g.FRaw[ix] = g.T[ix];
string f = ae(g.T[ix] / 1000000.0);
if (f != g.FStr[ix]) { g.FStr[ix] = f; g.FVer[ix]++; }
}
return g.FVer[ix];
}
void gA(ax C)
{
C.Match.Clear();
C.MatchN = aB.Count; C.MatchLoads = _listLoads;
for (int ix = 0; ix < aB.Count; ix++)
{
string bi = aB[ix], nm = a9[ix];
bool ok = C.Inc.Count == 0, exact = false;
for (int i = 0; i < C.Inc.Count; i++)
{
string w = C.Inc[i];
if (Eq(w, bi)) { ok = true; exact = true; break; }
if (bi.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0 ||
nm.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) ok = true;
}
for (int i = 0; ok && i < C.Exc.Count; i++)
if (bi.IndexOf(C.Exc[i], StringComparison.OrdinalIgnoreCase) >= 0 ||
nm.IndexOf(C.Exc[i], StringComparison.OrdinalIgnoreCase) >= 0) ok = false;
if (ok) C.Match.Add(exact ? ix | (1 << 30) : ix);
}
}
void gL(F e)
{
IMyTerminalBlock b = e.T != null ? (IMyTerminalBlock)e.T : e.G;
if (b.Closed) { aa = true; return; }
bool on = ((IMyFunctionalBlock)b).Enabled;
if (e.T != null)
{
double f = e.T.FilledRatio;
int pm = (int)(f * 1000 + 0.5);
bool st = e.T.Stockpile;
if (pm == e.Pm && on == e.On && st == e.Stock) return;
e.Pm = pm; e.On = on; e.Stock = st; e.Fill = (float)f;
string fm = on ? ((pm + 5) / 10).ToString() + "%" : "Off", ig = ae(f * e.T.Capacity) + " L";
e.Pct = fm; e.Amt = ig; e.Ver++;
return;
}
IMyInventory gi = e.G.GetInventory(0);
long fp = CoreFingerprint(gi), ice = e.Ice;
if (fp != e.Fp || ++e.Skip >= dy) { e.Fp = fp; e.Skip = 0; ice = (long)gi.GetItemAmount(jl); }
string hB = !on ? "Off" : ice <= 0 ? "No ice" : e.G.IsWorking ? "On" : "Idle";
if (ice == e.Ice && hB == e.State) return;
e.Ice = ice; e.State = hB; e.On = on;
e.Amt = ae(ice); e.Ver++;
}
void gM(F e, int aj)
{
if (e.X.Closed) { aa = true; return; }
bool on = e.P.Enabled;
double o = e.P.CurrentOutput, mx = e.P.MaxOutput, st = 0, c = 0;
long u = 0; int c9 = 0;
if (e.B != null) { st = e.B.CurrentStoredPower; c = e.B.MaxStoredPower; o = e.B.CurrentInput - o; c9 = (int)e.B.ChargeMode; }
else if (aj == K_REA)
{
IMyInventory ri = e.P.GetInventory(0);
long fp = CoreFingerprint(ri);
u = e.Ice;
if (fp != e.Fp || ++e.Skip >= dy) { e.Fp = fp; e.Skip = 0; u = (long)ri.GetItemAmount(URA); }
}
if (e.Pm >= 0 && on == e.On && c9 == e.Mode && u == e.Ice && o == e.Out && mx == e.Max && st == e.Sto && c == e.Cap) return;
e.Out = o; e.Max = mx; e.Sto = st; e.Cap = c; e.Ice = u;
float f; string m, sb, s2 = ""; bool il = !on;
if (e.B != null) { f = c > 0 ? (float)(st / c) : 0f; m = fK(f, o); sb = iU(st, c, "Wh"); s2 = Pw(st, "Wh"); }
else
{
f = mx > 0 ? (float)(o / mx) : 0f;
if (aj == K_REA) { il |= u <= 0; sb = "U " + ae(u); m = !on ? "Off" : u <= 0 ? "No fuel" : Pw(o, "W"); }
else { sb = "max " + Pw(mx, "W"); m = on ? Pw(o, "W") : "Off"; }
}
int pm = (int)(f * 200f);
if (pm == e.Pm && m == e.Pct && sb == e.Amt && on == e.On && c9 == e.Mode && il == e.Dim) return;
e.Pm = pm; e.Fill = f; e.Pct = m; e.Amt = sb; e.State = s2; e.On = on; e.Mode = c9; e.Dim = il;
e.Ver++;
}
F hp(IMyTerminalBlock b, int bE, string n)
{
F e;
if (!dl.TryGetValue(b.EntityId * 16 + bE, out e) || e.X != b) e = new F { X = b };
if (e.Name != n) { e.Name = n; e.Wrap = null; e.Ver++; }
e.OnScreen = false;
return e;
}
int gO()
{
if (aH == -1)
{
aM.Clear();
GridTerminalSystem.SearchBlocksOfName(bB, aM);
long tn = aM.Count, ts = 0;
for (int i = 0; i < aM.Count; i++) ts += iT(aM[i].EntityId);
bool hj = b8 && (tn != _tagN || ts != _tagS);
_tagN = tn; _tagS = ts;
aM.Clear();
if (hj) { _topoMoves++; return 2; }
aH = -2;
return 0;
}
if (aH == -2)
{
GridTerminalSystem.GetBlocksOfType(aM);
aH = 0; _topoRunS = 0;
return 0;
}
int end = aH + e6;
if (end > aM.Count) end = aM.Count;
for (; aH < end; aH++) _topoRunS += iT(aM[aH].EntityId);
if (aH < aM.Count) return 0;
long n = aM.Count;
aM.Clear(); aH = -1; _topoChecks++;
bool iP = b8 && (n != gR || _topoRunS != _topoS);
gR = n; _topoS = _topoRunS; b8 = true;
if (iP) { _topoMoves++; return 2; }
return 1;
}
static long iT(long x)
{
x ^= x >> 31; x *= 0x7FB5D329728EA185L;
return x ^ (x >> 27);
}
void gC()
{
int na = aL.Count, nr = na + aN.Count, t = nr;
for (int g = 0; g < az.Length; g++) t += az[g].Count;
for (int c = 0; c < fz && c < t; c++)
{
if (_nameWatch >= t) _nameWatch = 0;
int k = _nameWatch++;
IMyTerminalBlock b; string iA;
if (k < nr)
{
Z m = k < na ? aL[k] : aN[k - na];
b = k < na ? (IMyTerminalBlock)m.Asm : m.Ref; iA = m.Name;
}
else
{
int j = k - nr, p = 0;
while (j >= az[p].Count) j -= az[p++].Count;
b = az[p][j].X; iA = az[p][j].Name;
}
if (b.Closed || b.CustomName != iA) { aa = true; _renames++; return; }
}
}
void hY(IMyTerminalBlock b, bool ik)
{
if (!b.HasInventory) return;
string n = b.CustomName;
if (!CoreInScope(b, n) && !(bu && n.Contains(CORE_LOCK_TAG) && CoreInScope(b, ""))) return;
F e = hp(b, ik ? 7 : 8, n);
if (e.Ic == null)
e.Ic = ik || b is IMyCargoContainer ? B_CRG : b is IMyRefinery ? B_REF : b is IMyAssembler ? fU
: b is IMyReactor ? B_REA : b is IMyGasGenerator ? B_GEN : b is IMyShipConnector ? B_CON : B_CRG;
az[ik ? 7 : 8].Add(e);
}
void gK(F e)
{
IMyTerminalBlock b = e.X;
if (b.Closed) { aa = true; return; }
double c = 0, mx = 0;
for (int i = 0; i < b.InventoryCount; i++)
{
IMyInventory v = b.GetInventory(i);
c += (double)v.CurrentVolume; mx += (double)v.MaxVolume;
}
IMyFunctionalBlock fb = b as IMyFunctionalBlock;
bool on = fb == null || fb.Enabled;
if (e.Pm >= 0 && c == e.Out && mx == e.Max && on == e.On) return;
float f = mx > 0 ? (float)(c / mx) : 0f;
int pm = (int)(f * 200f);
if (pm != e.Pm || on != e.On || mx != e.Max) e.Ver++;
e.Out = c; e.Max = mx; e.On = on; e.Pm = pm; e.Fill = f;
}
readonly bool[] gQ = new bool[5];
bool hr(int s, int dO)
{
if (gQ[s]) return false;
if (dO > 0) return true;
gQ[s] = true;
return false;
}
string Pc(float f) { return ((int)(f * 100f + 0.5f)).ToString() + "%"; }
string iV(double c, double mx) { return ae(c * 1000) + "/" + ae(mx * 1000) + " L"; }
static Color dw(float f) { return f < 0.75f ? bb : f < 0.9f ? b_ : C_LOW; }
string fK(float f, double ir)
{
string pc = ((int)(f * 100f + 0.5f)).ToString() + "%";
return Math.Abs(ir) < 1e-4 ? pc : pc + (ir > 0 ? " +" : " ") + Pw(ir, "W");
}
static string Pw(double v, string u)
{
if (Math.Abs(v) < 1e-6) return "0 M" + u;
string p; double x = Sc(v, out p);
return N3(x) + p + u;
}
static string iU(double a, double b, string u)
{
if (b <= 0) return Pw(a, u);
string p; double y = Sc(b, out p);
return N3(a * y / b) + "/" + N3(y) + p + u;
}
static double Sc(double v, out string p)
{
double a = Math.Abs(v);
if (a >= 1000) { p = " G"; return v / 1000; }
if (a < 1) { p = " k"; return v * 1000; }
p = " M"; return v;
}
static string N3(double v)
{
double a = Math.Abs(v);
return a < 10 ? $"{v:0.00}" : a < 100 ? $"{v:0.0}" : $"{v:0}";
}
long g3(ar p, int ay)
{
long s = (long)ay << 40;
ab U = p.Cfg;
if (U == null) return s;
s = fJ(U.T, ay, s);
return fJ(U.L, ay, s * 7);
}
long fJ(cq b, int ay, long s)
{
if (!b.On) return s;
s += b.E.Count * 7919L;
int cK = b.Pages > 0 ? (ay % b.Pages) * b.Per : 0, end = cK + b.Per;
if (end > b.E.Count) end = b.E.Count;
for (int j = cK; j < end; j++)
{
int e = b.E[j], k = e >> 20, i = e & bq;
long v;
if (k == KIND_INV && i != bq)
v = ((i & 0x40000) != 0 ? _listLoads * 7919L : 0) + i6((i >> 12) & 0x1F, i & 0x7FF);
else v = i == bq ? (k == KIND_INV ? ei() : 1) : k == aF ? aL[i].Ver : k == KIND_REF ? aN[i].Ver
: k >= K_TANK ? az[k - K_TANK][i].Ver : ib(cl[i]);
s = s * 31 + e + v * 131;
}
return s;
}
void dV(Z m)
{
IMyAssembler a = m.Asm;
if (a.Closed)
{
m.Producing = false; m.Shown = 0;
m.Line1 = ""; m.Line2 = "Idle"; m.Scale2 = av;
m.Blueprint = ""; m.Icon = null; m.KeyPct = -1;
m.Ver++;
aa = true;
return;
}
bool bL = a.IsProducing;
if (!bL && m.Producing)
{
if (m.IdleAt == DateTime.MinValue) m.IdleAt = g_;
if ((g_ - m.IdleAt).TotalSeconds < dq) return;
}
else if (bL) m.IdleAt = DateTime.MinValue;
if (bL != m.Producing) m.Ver++;
m.Producing = bL;
if (!bL)
{
m.Shown = 0; m.SlotN = -1; m.CurId = 0; m.CurBp = ""; m.Finished = false;
if (m.KeyPct != -1)
{
m.Line1 = ""; m.Line2 = "Idle"; m.Scale2 = av;
m.KeyPct = -1;
}
return;
}
S.Clear();
a.GetQueue(S);
fC(m);
b0++;
string bp = m.CurBp;
if (bp != m.Blueprint)
{
m.Icon = gp(bp);
m.BpName = BpName(bp);
m.Blueprint = bp;
m.Ver++;
}
if (m.Icon == null && bp.Length > 0)
{
string ic;
if (ci.TryGetValue(bp, out ic) && ic != null) { m.Icon = ic; m.Ver++; }
else if (a.Mode == MyAssemblerMode.Assembly && bP.Contains(bp)) LearnBp(m, a, bp);
}
bool iw = a.Repeating;
bool cM;
float dM;
if (m.Finished && !iw) { cM = false; dM = 1f; }
else if (iw || m.Start <= eB) { cM = true; dM = a.CurrentProgress; }
else
{
cM = false;
dM = (float)((double)(m.Start - m.CurAmt) / m.Start);
}
dM = MathHelper.Clamp(dM, 0f, 1f);
int bj = (int)(dM * bs);
int shown = bj;
if (!cM && bj < m.Shown)
{
shown = m.Shown - dx;
if (shown < bj) shown = bj;
}
if (shown != m.Shown) { m.Shown = shown; m.Ver++; }
int fm = (int)(dM * 100f);
long fn = m.CurAmt;
if (m.Finished)
{
fn = 0L;
if (iw)
for (int i = 0; i < S.Count; i++)
if (S[i].BlueprintId.SubtypeName == bp) { fn = S[i].Amount.RawValue; break; }
}
if (fm == m.KeyPct && fn == m.KeyRem && bp == m.KeyBp) return;
m.KeyPct = fm; m.KeyRem = fn; m.KeyBp = bp;
fD(m, fm, fn);
m.Ver++;
}
void fC(Z m)
{
if (m.SlotId == null)
{
m.SlotId = new uint[df]; m.SlotAmt = new long[df]; m.SlotBp = new string[df];
}
int n = S.Count < df ? S.Count : df;
bool hR = S.Count > df;
int ev = -1, fin = -1;
if (m.SlotN >= 0)
{
for (int c = 0; c < n && ev < 0; c++)
{
uint id = S[c].ItemId;
for (int p = 0; p < m.SlotN; p++)
if (m.SlotId[p] == id)
{
if (S[c].Amount.RawValue < m.SlotAmt[p]) ev = c;
break;
}
}
if (ev < 0 && !hR)
for (int p = 0; p < m.SlotN && fin < 0; p++)
if (dT(n, m.SlotId[p]) < 0) fin = p;
}
uint jg = m.CurId;
if (ev >= 0)
{
m.CurId = S[ev].ItemId;
m.CurBp = S[ev].BlueprintId.SubtypeName;
m.CurAmt = S[ev].Amount.RawValue;
m.Finished = false;
if (ev > 0) _slotNot1++;
}
else if (fin >= 0)
{
m.CurId = 0; m.CurBp = m.SlotBp[fin]; m.CurAmt = 0; m.Finished = true;
}
else if (m.CurId != 0)
{
int i = dT(n, m.CurId);
if (i >= 0) m.CurAmt = S[i].Amount.RawValue;
else { m.CurId = 0; m.CurBp = ""; m.Finished = false; }
}
if (m.CurId == 0 && m.CurBp.Length == 0 && n > 0)
{
m.CurId = S[0].ItemId;
m.CurBp = S[0].BlueprintId.SubtypeName;
m.CurAmt = S[0].Amount.RawValue;
m.Finished = false;
}
if (m.CurId != jg) m.Start = m.CurAmt;
else if (m.CurAmt > m.LastAmt) { m.Start += m.CurAmt - m.LastAmt; _topUps++; }
m.LastAmt = m.CurAmt;
for (int c = 0; c < n; c++)
{
m.SlotId[c]  = S[c].ItemId;
m.SlotAmt[c] = S[c].Amount.RawValue;
m.SlotBp[c]  = S[c].BlueprintId.SubtypeName;
}
m.SlotN = n;
}
int dT(int n, uint id)
{
for (int c = 0; c < n; c++) if (S[c].ItemId == id) return c;
return -1;
}
void fD(Z m, int fm, long fn)
{
string name = m.BpName;
float s1 = bF(name.Length, cp, av);
if (s1 < aK) { s1 = aK; name = aI(name, bS(cp, s1)); }
m.Line1 = name; m.Scale1 = s1;
string i5 = fm.ToString() + "% (" + ae(fn / 1000000.0) + ")";
m.Line2 = i5; m.Scale2 = bF(i5.Length, cp, av);
}
void eh(Z m)
{
IMyRefinery r = m.Ref;
if (r.Closed)
{
m.Ore = null; m.IngotKey = "";
m.Ver++;
aa = true;
return;
}
long fi = CoreFingerprint(r.InputInventory), fo = CoreFingerprint(r.OutputInventory);
if (fi == m.FpIn && fo == m.FpOut && ++m.FpSkip < dy) return;
m.FpIn = fi; m.FpOut = fo; m.FpSkip = 0;
string cR = null;
string c_ = null;
MyFixedPoint eb = MyFixedPoint.Zero;
aY.Clear();
r.InputInventory.GetItems(aY);
for (int i = 0; i < aY.Count; i++)
{
MyItemType ty = aY[i].Type;
if (ty.TypeId.EndsWith("_Ore"))
{
cR       = ty.SubtypeId;
c_ = ty.TypeId;
eb    = aY[i].Amount;
break;
}
}
if (cR != m.Ore)
{
m.Ver++;
m.Ore = cR;
m.OreIcon  = cR == null ? null : bV(c_ + "/" + cR);
m.OreName  = cR == null ? "" : cX(c_.Substring(OB.Length) + "/" + cR);
m.OreScale = bF(m.OreName.Length, dU, cS);
if (m.OreScale < aK)
{
m.OreScale = aK;
m.OreName = aI(m.OreName, bS(dU, aK));
}
m.IngotKey = ""; m.IngotIcon = null;
m.KeyOre = long.MinValue; m.KeyIngot = long.MinValue;
}
if (cR == null) return;
string bj;
if (!du.TryGetValue(cR, out bj))
{
bj = bV(dA + cR) != null ? cR : null;
du[cR] = bj;
}
MyFixedPoint dn = MyFixedPoint.Zero, bAmt = MyFixedPoint.Zero;
string best = null;
J.Clear();
r.OutputInventory.GetItems(J);
for (int i = 0; i < J.Count; i++)
{
var cL = J[i];
if (!cL.Type.TypeId.EndsWith("_Ingot")) continue;
string s = cL.Type.SubtypeId;
if (s == bj) dn += cL.Amount;
if (cL.Amount > bAmt) { bAmt = cL.Amount; best = s; }
}
string ft = bj;
if (dn <= MyFixedPoint.Zero)
{
if (best != null)
{
ft = best;
for (int i = 0; i < J.Count; i++)
{
var cL = J[i];
if (cL.Type.SubtypeId == best && cL.Type.TypeId.EndsWith("_Ingot"))
dn += cL.Amount;
}
}
else if (m.IngotKey.Length > 0) ft = m.IngotKey;
}
string fT = ft ?? "";
if (fT != m.IngotKey)
{
m.IngotKey  = fT;
m.IngotIcon = ft == null ? null : bV(dA + ft);
m.KeyIngot  = long.MinValue;
m.Ver++;
}
if (eb.RawValue != m.KeyOre)
{
m.KeyOre = eb.RawValue;
string t = bU(eb);
if (t != m.OreText) { m.OreText = t; m.Ver++; }
}
if (dn.RawValue != m.KeyIngot)
{
m.KeyIngot = dn.RawValue;
string t = bU(dn);
if (t != m.IngotText) { m.IngotText = t; m.Ver++; }
}
}
const string en = "hammon3.0";
public void Save()
{
z.Clear();
z.AppendLine(en);
z.Append("cy=").Append(cj.ToString())
.Append('|').Append(aG.ToString())
.Append('|').Append(aU.ToString())
.Append('|').Append(aZ.ToString())
.Append('|').Append(bv.ToString()).AppendLine();
Storage = z.ToString();
z.Clear();
}
void gz()
{
if (string.IsNullOrEmpty(Storage)) return;
string[] bC = Storage.Split('\n');
if (bC.Length == 0 || !bC[0].StartsWith(en)) return;
for (int i = 1; i < bC.Length; i++)
{
string l = bC[i].Trim();
if (l.Length < 3) continue;
if (!l.StartsWith("cy=")) continue;
string[] c = l.Substring(3).Split('|');
int.TryParse(c[0], out cj);
if (c.Length >= 5)
{
int.TryParse(c[1], out aG);
int.TryParse(c[2], out aU);
if (!int.TryParse(c[3], out aZ)) aZ = -1;
int.TryParse(c[4], out bv);
}
}
}
public Program()
{
CoreInit();
V.Add("fetch",    hN);
V.Add("classify", f8);
V.Add("finalize", f9);
V.Add("names",    hO);
V.Add("gate",     h8);
V.Add("sample",   g7);
V.Add("list",     h9);
V.Add("render",   g6);
V.Add("scan",     h_);
V.Seal(ST_GATE);
ac = new CoreMeter(V.Names, h0, f6);
_coreBudget.WarmInit(V.Count);
_coreBudget.MinUnits = 4;
_coreBudget.MaxUnits = 20;
_coreBudget.Units    = 20;
gz();
Runtime.UpdateFrequency = UpdateFrequency.Update10;
}
public void Main(string argument, UpdateType dd)
{
ac.IcBegin(Runtime.CurrentInstructionCount,
Runtime.MaxInstructionCount,
(dd & UpdateType.Script) != 0);
if (bX > 0 && bX <= a4)
{
fQ[bX - 1] = Runtime.LastRunTimeMs;
fP[bX - 1] = ac.IcLast;
}
bX++;
if (Q >= 0)
{
double ms = Runtime.LastRunTimeMs;
ac.Sample(ms, Q);
_coreBudget.ObserveMean(ac.Recent);
if (Q == ST_RENDER && a7 >= 0)
{
cn[a7]++;
g9[a7] += ms;
if (ms > dj[a7]) dj[a7] = ms;
}
}
Q = -1;
a7    = -1;
if ((dd & UpdateType.Script) != 0)
{
if (!string.IsNullOrEmpty(argument)) cH = argument;
Runtime.UpdateFrequency |= UpdateFrequency.Once;
ac.IcEnd(Runtime.CurrentInstructionCount, Q);
return;
}
if (cH != null) { argument = cH; cH = null; }
if (!string.IsNullOrEmpty(argument) && argument.StartsWith("GracefulShutDown"))
{
var lp = argument.Split(new[] { "::" }, StringSplitOptions.None);
int lc;
if (lp.Length > 1 && int.TryParse(lp[1], out lc))
{
if (lc > 0) aG++; else aU++;
bv = lc;
}
else aU++;
aZ = cj;
Save();
}
if (CoreLimiterHold(argument))
{
e5();
ac.IcEnd(Runtime.CurrentInstructionCount, Q);
return;
}
if (eI < go)
{
eI++;
if (eI >= 2) e5();
ac.IcEnd(Runtime.CurrentInstructionCount, Q);
return;
}
string eu = (argument ?? "").Trim().ToLowerInvariant();
if (eu == "rescan") { _fetchPhase = 0; V.Goto(dB); }
else if (eu.StartsWith("help"))
{
d3 = eZ(eu.Length > 5 ? eu.Substring(5).Trim() : "");
cD = DateTime.UtcNow.AddSeconds(60);
}
else if (eu == "stats") { fa = !fa; d3 = null; bG = ""; }
else if (eu == "list") { d3 = gy(); cD = DateTime.UtcNow.AddSeconds(60); }
else if (eu == "reset")
{
ac.Reset();
V.ResetCycles();
for (int k = 0; k < KIND_COUNT; k++)
{ cn[k] = 0; g9[k] = 0; dj[k] = 0; e_[k] = 0; c4[k] = 0; }
dI = 0;
b0 = 0; _slotNot1 = 0; _topUps = 0;
}
else if (eu.Length > 0)
{
d1 = true;
for (int i = 0; i < aS.Length; i++) aS[i] = long.MinValue;
}
Q = V.Step;
if (V.Run()) cj++;
_coreBudget.CreditWarm(Q,
Q == dB || Q == ST_FINALIZE || Q == ST_NAMES);
e5();
ac.IcEnd(Runtime.CurrentInstructionCount, Q);
}
const int fB = 16;
string bG = "";
int d5;
bool fa;
void hs()
{
z.Append("HAM-Monitor v3.0");
}
void iD()
{
hs();
z.AppendLine().AppendLine();
if (ap == 0) z.AppendLine("Starting up - scanning the grid...");
else if (O.Count == 0) z.Append("No screens yet. Put ").Append(bB).AppendLine(" in a screen's name.");
else
{
z.Append("Screens: "); CoreNum(z, O.Count, false);
z.Append(" on "); CoreNum(z, a0, false);
z.AppendLine(a0 == 1 ? " block" : " blocks");
}
z.Append("CPU: "); CoreFixed(z, ac.Recent, 3);
z.Append(" ms per run (average "); CoreFixed(z, ac.Mean, 3);
z.AppendLine(" ms)");
if (_coreBudget.Cooling)
{
z.Append("Paused "); CoreNum(z, _coreBudget.SecondsLeft, false);
z.AppendLine("s to stay under the server's limit");
}
if (aG + aU > 0)
{
z.Append("Stopped by the server's PB limiter: "); CoreNum(z, aG + aU, false);
z.AppendLine(" times");
}
if (cG.Length > 0) z.Append("Custom Data error: ").AppendLine(cG);
z.AppendLine().Append("Arguments: help, stats, list, rescan");
}
void f_()
{
z.Append("render by panel:");
int fh = 0;
for (int k = 0; k < KIND_COUNT; k++)
{
if (cn[k] == 0 && c4[k] == 0) continue;
z.Append(fh == 0 ? " " : " | ").Append(gv[k]).Append(' ');
CoreNum(z, cn[k], false);
z.Append('@'); CoreFixed(z, cn[k] > 0 ? g9[k] / cn[k] : 0, 3);
z.Append('/'); CoreFixed(z, dj[k], 2);
z.Append(" same "); CoreNum(z, e_[k], false);
if (c4[k] > 0) { z.Append(" skip "); CoreNum(z, c4[k], false); }
fh++;
}
if (fh == 0) z.Append(" none yet");
z.Append(" | resync "); CoreNum(z, dI, false);
z.AppendLine();
z.Append("icons ");          CoreNum(z, bz.Count, false);
z.Append(" in ");            CoreNum(z, aT.Count, false);
z.Append(" types | bp ");    CoreNum(z, ci.Count, false);
z.Append(" miss ");          CoreNum(z, bP.Count, false);
z.Append(" learned ");       CoreNum(z, dY, false);
z.AppendLine();
for (int i = 0; i < bP.Count && i < 3; i++)
z.Append("  no icon: ").AppendLine(bP[i]);
for (int i = 0; i < dE.Count && i < 3; i++)
z.Append("  no art: ").AppendLine(dE[i]);
z.Append("slots: building past slot 1 "); CoreNum(z, _slotNot1, false);
z.Append('/');           CoreNum(z, b0, false);
z.Append(" | top-ups "); CoreNum(z, _topUps, false);
z.AppendLine();
z.Append("inventories "); CoreNum(z, bY.Count, false);
z.Append(" in ");          CoreNum(z, _invBlocks, false);
z.Append(" blocks | sweep "); CoreFixed(z, d6, 1);
z.Append("s, ");           CoreNum(z, _lastSweepReads, false);
z.Append(" read | sweeps "); CoreNum(z, _sweeps, false);
z.Append(" | types ");     CoreNum(z, aB.Count, false);
z.Append(bu ? " | locked on" : " | locked off");
if (!be) z.Append(" | idle (no Inventory screen)");
z.AppendLine();
z.Append("names own ");  CoreNum(z, c6, false);
z.Append(" | loads ");   CoreNum(z, _nameLoads, false);
z.Append(" | limits own "); CoreNum(z, dG, false);
if (cG.Length > 0) z.Append(" | ERROR ").Append(cG);
z.AppendLine();
}
void e5()
{
bool iM = _coreBudget.Cooling
|| (Q >= 0 && Q < ST_GATE)
|| bG.Length == 0;
if (d3 != null && DateTime.UtcNow < cD) { Echo(d3); return; }
if (!iM && ++d5 < fB)
{
Echo(bG);
return;
}
d5 = 0;
z.Clear();
if (!fa) { iD(); bG = z.ToString(); Echo(bG); return; }
hs();
ac.IcReport(z);
z.AppendLine();
z.Append("screens "); CoreNum(z, O.Count, false);
z.Append(" (asm ");  CoreNum(z, cv, false);
z.Append(" ref ");   CoreNum(z, _refPanels, false);
z.Append(" mix ");   CoreNum(z, _hybPanels, false);
z.Append(" inv ");   CoreNum(z, _invPanels, false);
z.Append(" gas ");   CoreNum(z, _gasPanels, false);
z.Append(" msg ");   CoreNum(z, _msgPanels, false);
z.Append(") | ").Append(bB).Append(' ');
CoreNum(z, a0, false);
z.Append(" blocks | cfg parses "); CoreNum(z, _cfgParses, false);
z.Append(" edits ");    CoreNum(z, _cfgEdits, false);
z.AppendLine();
z.Append("assemblers "); CoreNum(z, dD, false);
z.Append('/');           CoreNum(z, aL.Count, false);
z.Append(" | refineries "); CoreNum(z, _refNeed, false);
z.Append('/');           CoreNum(z, aN.Count, false);
z.Append(" | tanks ");   CoreNum(z, az[0].Count, false);
z.Append(" | generators "); CoreNum(z, az[1].Count, false);
z.Append(" | power");
for (int g = 2; g < 7; g++) { z.Append(' ').Append("brswe"[g - 2]); CoreNum(z, az[g].Count, false); }
z.Append(" | cargo "); CoreNum(z, az[7].Count, false);
z.Append('/'); CoreNum(z, az[8].Count, false);
z.Append(" | discoveries "); CoreNum(z, ap, false);
z.Append(" (checks "); CoreNum(z, _topoChecks, false);
z.Append(", moved "); CoreNum(z, _topoMoves, false);
z.Append(", renamed "); CoreNum(z, _renames, false); z.Append(')');
z.AppendLine();
if (ap > 0 && O.Count == 0)
z.Append("No screens found. Put ").Append(bB)
.AppendLine(" in a screen block's name.");
z.Append("passes "); CoreNum(z, cj, true);
z.Append(" | step ").Append(V.Names[V.Step]);
if (ap > 0)
{
int hh = (int)(bk - DateTime.UtcNow).TotalSeconds;
if (hh < 0) hh = 0;
z.Append(" | check in "); CoreNum(z, hh, false);
z.Append('s');
}
z.AppendLine();
if (_coreBudget.Cooling)
{
z.Append("*** THROTTLED "); CoreNum(z, _coreBudget.SecondsLeft, false);
z.Append("s ").Append(_coreBudget.Note).AppendLine(" ***");
}
if (aG > 0 || aU > 0)
{
z.Append("LIMITER "); CoreNum(z, aG, false); z.Append('r');
if (aU > 0) { z.Append('/'); CoreNum(z, aU, false); z.Append("w!"); }
z.Append(" last "); CoreNum(z, aZ, false);
z.Append(':');      CoreNum(z, bv, false);
z.AppendLine();
}
z.Append("gov ");
CoreNum(z, (long)_coreBudget.Units * 100 / _coreBudget.MaxUnits, false);
z.Append("% | warming "); CoreNum(z, _coreBudget.Warming, false);
z.Append('/');            CoreNum(z, V.Count, false);
z.AppendLine();
z.Append("boot");
for (int i = 0; i < a4; i++)
{
z.Append(i == 0 ? ' ' : '/');
CoreFixed(z, fQ[i], 2);
}
z.Append(" ic");
for (int i = 0; i < a4; i++)
{
z.Append(i == 0 ? ' ' : '/');
CoreNum(z, fP[i], false);
}
z.AppendLine();
ac.Report(z);
ac.ReportOverCap(z);
if (eI != 2) f_();
bG = z.ToString();
Echo(bG);
}
void f0(MySpriteDrawFrame D, ar p)
{
if (d4) D.Add(new MySprite());
var bg = MySprite.CreateSprite("SquareSimple",
new Vector2(p.TexW / 2f, p.TexH / 2f), new Vector2(p.TexW, p.TexH));
bg.Color = Color.Black;
D.Add(bg);
}
void gr(ar p, int ay)
{
using (var D = p.Surf.DrawFrame())
{
f0(D, p);
int bD = fN(p);
if (p.Kind == KIND_MSG)
{
string m = p.Msg ?? "";
int nl = m.IndexOf('\n');
al(D, nl < 0 ? m : m.Substring(0, nl), new Vector2(p.TexW / 2f, p.MsgY),
p.MsgScale, cT, TextAlignment.CENTER);
if (nl >= 0) al(D, m.Substring(nl + 1), new Vector2(p.MsgX, p.MsgY + 30f * p.MsgScale),
p.MsgScale, Color.White, TextAlignment.LEFT);
}
else
{
fZ(D, p);
eW(D, p.Cfg.T, ay, true);
eW(D, p.Cfg.L, ay, false);
}
al(D, bD > 1 ? i8(ay, bD) : "", new Vector2(p.X0 + 4f, p.Y0 + 2f),
0.35f, Color.Gray, TextAlignment.LEFT);
}
}
void eW(MySpriteDrawFrame D, cq b, int ay, bool hm)
{
if (!b.On) return;
int n = b.E.Count;
if (n == 0)
{
al(D, "No items", new Vector2(b.X0 + b.W / 2f, b.Y0 + b.H / 2f - 10f),
ct, Color.Gray, TextAlignment.CENTER);
return;
}
float k = b.K;
int cK = (ay % b.Pages) * b.Per, cells = b.Cols * b.Rows;
for (int j = 0; j < cells; j++)
{
float bx = b.X0 + (j % b.Cols) * b.BW, by = b.Y0 + (j / b.Cols) * b.BH;
var aO = new Vector2(bx + b.BW / 2f, by + b.BH / 2f);
cU(D, aO, b.BW, b.BH);
int r = cK + j;
if (r >= n) continue;
int e = b.E[r], aj = e >> 20, i = e & bq;
if (i == bq)
{
if (hm) eA(D, aO, e2(aj), k);
else al(D, e2(aj), new Vector2(bx + 10f * k, aO.Y - ct * k * 15f),
ct * k, Color.Gray, TextAlignment.LEFT);
if (aj == KIND_INV)
{
float f = ei() / 100f;
if (hm) Bar(D, aO.X - 70f * k, aO.Y + 22f * k, 140f * k, 5f * k, f, bb);
else e3(D, bx, aO.Y, b.BW, k, f, bb);
}
continue;
}
h5(aj, i);
if (hm) i_(D, bx + (b.BW - eT * k) / 2f, by + (b.BH - eS * k) / 2f, k);
else jn(D, bx, aO.Y, b.BW, k);
}
}
class dC
{
public string Icon, Icon2, Name, Wrap, Short, Num, Main, Sub, Sub2;
public Color MC, FC;
public float Fill;
public int Lvl = -1;
public bool Item, MainLeft;
public Color IC, BC;
public string Mach;
public bool SubLeft;
}
readonly dC _v = new dC();
void h5(int aj, int i)
{
dC v = _v;
v.Mach = null; v.SubLeft = false; v.Icon2 = null; v.Sub = ""; v.Sub2 = ""; v.Fill = -1; v.Lvl = -1; v.Num = ""; v.Item = false; v.MainLeft = false; v.IC = Color.White; v.BC = Color.White;
v.MC = cT; v.FC = bb;
if (aj == aF)
{
Z m = aL[i];
bool on = m.Producing;
v.Mach = fU; v.SubLeft = true;
v.Icon = on ? m.Icon : fU; v.Name = m.Name; v.Wrap = m.Wrap; v.Short = m.Short; v.Num = m.Num;
if (!on) v.IC = fX;
if (!m.Asm.Enabled) v.Icon2 = B_OFF;
v.Main = on ? m.Line2 : "Idle"; v.Sub = on ? m.Line1 : "";
v.Lvl = on ? m.Shown : 0; v.Fill = on ? (float)m.Shown / bs : 0f;
}
else if (aj == KIND_REF)
{
Z m = aN[i];
bool on = m.Ore != null;
v.Mach = B_REF;
v.Icon = on ? m.OreIcon : B_REF; v.Name = m.Name; v.Wrap = m.Wrap; v.Short = m.Short; v.Num = m.Num;
if (!on) v.IC = fX;
v.Icon2 = !m.Ref.Enabled ? B_OFF : string.IsNullOrEmpty(m.IngotKey) ? null : m.IngotIcon;
v.Main = on ? m.OreName : "Idle"; if (!on) v.MC = Color.Gray;
if (on) { v.Sub = m.OreText + " -> " + m.IngotText; v.Sub2 = m.IngotText; }
v.MainLeft = true;
}
else if (aj == KIND_INV)
{
bool lb = (i & 0x40000) != 0;
bK g = f1((i >> 12) & 0x1F);
i &= 0x7FF;
bool b9 = g != null && i < g.T.Length;
long am = b9 ? g.T[i] : bm[i];
string fs = (b9 ? g.FStr[i] : bQ[i]) ?? "";
v.Icon = _typeIcon[i]; v.Name = v.Short = a9[i]; v.Wrap = _typeWrap[i];
v.Main = fs; if (am <= 0) v.MC = Color.Gray;
v.Item = true;
long L = _lim[i];
if (lb && L != 0)
{
long a = L < 0 ? -L : L;
float f = (float)((double)am / a);
v.Main = fs + " / " + ae(a / 1000000.0);
v.Fill = f > 1f ? 1f : f;
v.FC = L < 0 ? dw(f) : gt(v.Fill);
}
}
else if (aj == gx)
{
cg t = cl[i];
double fc = 0, have = 0, o = 0, mx = 0, u = 0; int on = 0;
List<F> bE = az[t.Kind - K_TANK];
for (int j = 0; j < t.M.Count; j++)
{
F g = bE[t.M[j]];
if (g.T != null) { double c = g.T.Capacity; fc += c; have += c * g.Fill; }
else if (g.G != null) { if (g.Ice > 0) have += g.Ice; if (g.State == "On") on++; }
else { o += g.Out; mx += g.Max; have += g.Sto; fc += g.Cap; if (g.Ice > 0) u += g.Ice; }
}
string n = t.M.Count.ToString();
if (t.Kind == K_TANK)
{
float f = fc > 0 ? (float)(have / fc) : 0f;
fL(t.Gas == 1, true);
v.Name = (t.Gas == 1 ? "Hydrogen (" : "Oxygen (") + n + ")";
v.Main = ((int)(f * 100 + 0.5f)).ToString() + "%"; v.Sub = ae(have) + " L";
v.Fill = f;
}
else if (t.Kind == K_GEN)
{
v.Icon = B_GEN;
v.Name = "Generators (" + n + ")";
v.Main = on.ToString() + " on"; v.Sub = "Ice " + ae(have);
}
else if (t.Kind >= K_CRG)
{
float f = mx > 0 ? (float)(o / mx) : 0f;
v.Icon = B_CRG;
v.Name = gD[t.Kind - K_BAT] + " (" + n + ")";
v.Main = Pc(f); v.Sub = iV(o, mx);
v.Fill = f; v.FC = dw(f);
}
else
{
fO(t.Kind, 0, true);
v.Name = gD[t.Kind - K_BAT] + " (" + n + ")";
if (t.Kind == K_BAT)
{
float f = fc > 0 ? (float)(have / fc) : 0f;
v.Main = fK(f, o); v.Sub = iU(have, fc, "Wh"); v.Fill = f;
if (f < 0.2f) v.FC = C_LOW;
}
else
{
v.Main = Pw(o, "W"); v.Sub = t.Kind == K_REA ? "U " + ae(u) : "max " + Pw(mx, "W");
v.Fill = mx > 0 ? (float)(o / mx) : 0f;
}
}
v.Short = v.Wrap = v.Name;
}
else
{
F g = az[aj - K_TANK][i];
if (g.Wrap == null) { cZ(g.Name, out g.Short, out g.Num); g.Wrap = cu(g.Name, g.Short); }
v.Name = g.Name; v.Wrap = g.Wrap; v.Short = g.Short; v.Num = g.Num;
if (aj == K_TANK)
{
fL(g.H2, g.On);
v.Main = g.Pct; if (!g.On) v.MC = Color.Gray;
v.Sub = g.Stock ? "S " + g.Amt : g.Amt;
v.Fill = g.Fill;
}
else if (aj == K_GEN)
{
v.Icon = B_GEN;
if (!g.On) v.Icon2 = B_OFF;
v.Main = g.State; if (g.State != "On") v.MC = Color.Gray;
v.Sub = "Ice " + g.Amt;
}
else if (aj >= K_CRG)
{
v.Icon = g.Ic; if (!g.On) v.Icon2 = B_OFF;
v.Main = Pc(g.Fill); v.Sub = iV(g.Out, g.Max); v.Sub2 = ae(g.Out * 1000) + " L";
v.Fill = g.Fill; v.FC = dw(g.Fill);
}
else
{
fO(aj, g.Mode, g.On);
v.Main = g.Pct; v.Sub = g.Amt; v.Sub2 = g.State; v.Fill = g.Fill;
if (g.Dim) v.MC = Color.Gray;
if (aj == K_BAT && g.Fill < 0.2f) v.FC = C_LOW;
}
}
}
void fL(bool h2, bool on)
{
dC v = _v;
v.Icon = h2 ? gY : B_O2TANK;
v.Icon2 = on ? (h2 ? h3 : G_O2) : B_OFF;
v.BC = on ? (h2 ? gZ : C_O2) : Color.White;
v.FC = h2 ? gZ : C_O2;
}
void fO(int aj, int c9, bool on)
{
dC v = _v;
v.Icon = aj == K_BAT ? hZ[c9 < 0 || c9 > 2 ? 0 : c9] : aj == K_REA ? B_REA : aj == K_ENG ? B_ENG : B_NRG;
v.IC = aj == K_SOL ? iF : aj == K_WIN ? C_WIND : Color.White;
v.Icon2 = !on ? B_OFF : aj == K_REA ? I_URA : aj == K_ENG ? h3 : null;
v.BC = on && aj == K_ENG ? gZ : Color.White;
v.FC = aj == K_BAT ? bb : C_POW;
}
void i_(MySpriteDrawFrame D, float xs, float ys, float k)
{
dC v = _v;
float ch = eS * k, tr = xs + eT * k - 8f * k, tw = fE;
var c = new Vector2(xs + 50f * k, ys + ch / 2f);
if (v.Lvl >= 0) dQ(D, c, v.Lvl, k);
if (v.Icon != null) dg(D, v.Icon, c, new Vector2(gN * k, gN * k), v.IC);
if (v.Icon2 != null) dg(D, v.Icon2, c + new Vector2(T_BDX * k, T_BDY * k), new Vector2(T_BADGE * k, T_BADGE * k), v.BC);
al(D, v.Wrap, new Vector2(tr, ys + 7f * k), (v.Item ? T_ITEM_NAME : dS) * k, eV, TextAlignment.RIGHT);
al(D, v.Main, new Vector2(tr, ys + ch - 54f * k), bF(v.Main.Length, tw, v.Item ? T_ITEM_MAIN : ia) * k, v.MC, TextAlignment.RIGHT);
al(D, v.Sub, new Vector2(tr, ys + ch - 30f * k), bF(v.Sub.Length, tw, T_SUB) * k, C_SUB, TextAlignment.RIGHT);
if (v.Fill >= 0 && v.Lvl < 0) Bar(D, xs + 100f * k, ys + ch - 11f * k, tw * k, 5f * k, v.Fill, v.FC);
}
void jn(MySpriteDrawFrame D, float bx, float cy, float bw, float k)
{
dC v = _v;
float ts = ct * k, ih = f4 * k * 0.8f, ty = cy - ts * 15f, rx = bx + bw - 6f * k, cw = ts * bJ;
var hy = new Vector2(ih, ih);
string ic = v.Icon, cQ = null;
if (v.Mach != null) { ic = v.Mach; if (v.IC != fX) cQ = v.Icon; }
if (ic != null) dg(D, ic, new Vector2(bx + 6f * k + ih / 2f, cy), hy, v.IC);
if (v.Icon2 != null)
{
dg(D, v.Icon2, new Vector2(rx - ih / 2f, cy), hy, v.BC);
rx -= ih + 4f * k;
}
float nx = bx + 10f * k + ih;
float mw = ih + 4f * k;
if (v.SubLeft && cQ != null)
{
int ek = bS(rx - nx - mw, ts) - v.Main.Length - 2;
string nm = v.Name, it = v.Sub;
if (nm.Length + 1 + it.Length > ek)
nm = v.Num.Length > 0 ? v.Num : aI(v.Short, Math.Max(ek - 1 - Math.Min(it.Length, 8), 4));
int hd = ek - nm.Length - 1;
if (it.Length > hd) it = hd >= 4 ? fY(it, hd) : "";
al(D, nm, new Vector2(nx, ty), ts, eV, TextAlignment.LEFT);
float x0 = nx + nm.Length * cw + 4f * k;
dg(D, cQ, new Vector2(x0 + ih / 2f, cy), hy, Color.White);
al(D, it, new Vector2(x0 + mw, ty), ts, C_SUB, TextAlignment.LEFT);
al(D, v.Main, new Vector2(rx, ty), ts, v.MC, TextAlignment.RIGHT);
if (v.Fill >= 0) e3(D, bx, cy, bw, k, v.Fill, v.FC);
return;
}
int d7 = bS(rx - nx - (cQ != null ? mw : 0f), ts);
string name = v.Name, ba = v.Sub;
int nb = d7 - v.Main.Length - 1 - (ba.Length > 0 ? ba.Length + 1 : 0);
if (name.Length > nb)
{
if (v.Num.Length > 0) name = nb >= v.Num.Length + 6 ? aI(v.Short, nb) : v.Num;
if (name.Length > nb && ba.Length > 0)
{
ba = v.Sub2;
nb = d7 - v.Main.Length - 1 - (ba.Length > 0 ? ba.Length + 1 : 0);
}
if (name.Length > nb && cQ != null)
{
cQ = null; d7 = bS(rx - nx, ts);
nb = d7 - v.Main.Length - 1 - (ba.Length > 0 ? ba.Length + 1 : 0);
}
if (name.Length > nb && ba.Length > 0) { ba = ""; nb = d7 - v.Main.Length - 1; }
if (name.Length > nb) name = aI(name == v.Num ? name : v.Short, nb);
}
al(D, name, new Vector2(nx, ty), ts, eV, TextAlignment.LEFT);
if (v.MainLeft)
{
al(D, v.Main, new Vector2(nx + (name.Length + 1) * cw, ty), ts, v.MC, TextAlignment.LEFT);
al(D, ba, new Vector2(rx, ty), ts, C_SUB, TextAlignment.RIGHT);
}
else
{
al(D, ba, new Vector2(rx - (v.Main.Length + 1) * cw, ty), ts, C_SUB, TextAlignment.RIGHT);
al(D, v.Main, new Vector2(rx, ty), ts, v.MC, TextAlignment.RIGHT);
}
if (cQ != null)
{
int rc = v.MainLeft ? ba.Length : v.Main.Length + (ba.Length > 0 ? ba.Length + 1 : 0);
dg(D, cQ, new Vector2(rx - rc * cw - 4f * k - ih / 2f, cy), hy, Color.White);
}
if (v.Fill >= 0) e3(D, bx, cy, bw, k, v.Fill, v.FC);
}
string e2(int aj)
{
return aj == KIND_REF ? "No Refinery" : aj == aF ? "No Assembler"
: aj == KIND_INV ? "Scanning " + ei() + "%" : hI[aj - K_TANK];
}
int ei()
{
if (aR != 0) return cA.Count > 0 ? _invPos * 20 / cA.Count : 0;
return bY.Count > 0 ? 20 + _scanPos * 80 / bY.Count : 100;
}
void dg(MySpriteDrawFrame D, string id, Vector2 c, Vector2 db, Color jr)
{
var s = MySprite.CreateSprite(id, c, db);
s.Color = jr;
D.Add(s);
}
void Bar(MySpriteDrawFrame D, float x0, float y, float w, float h, float f, Color c)
{
if (f < 0) f = 0;
if (f > 1) f = 1;
var bg = MySprite.CreateSprite("SquareSimple", new Vector2(x0 + w / 2f, y), new Vector2(w, h));
bg.Color = bo; D.Add(bg);
var fg = MySprite.CreateSprite("SquareSimple", new Vector2(x0 + w * f / 2f, y), new Vector2(w * f, h));
fg.Color = c; D.Add(fg);
}
void e3(MySpriteDrawFrame D, float bx, float cy, float bw, float k, float f, Color c)
{
float x0 = bx + 10f * k + f4 * k * 0.8f;
Bar(D, x0, cy + 11f * k, bx + bw - 6f * k - x0, 3f * k, f, c);
}
static Color gt(float f)
{
return f < 0.5f ? new Color(255, (int)(510 * f), 0) : new Color((int)(510 * (1 - f)), 255, 0);
}
int ib(cg t)
{
int v = 0;
List<F> bE = az[t.Kind - K_TANK];
for (int i = 0; i < t.M.Count; i++) v += bE[t.M[i]].Ver;
return v;
}
string cu(string name, string ex)
{
string w = de(name, a2);
return w.Contains("..") && ex != name ? de(ex, a2) : w;
}
void eo(Z e) { cZ(e.Name, out e.Short, out e.Num); }
void cZ(string name, out string sh, out string fk)
{
string n = name;
int i;
while ((i = n.IndexOf('[')) >= 0)
{
int j = n.IndexOf(']', i);
if (j < 0) break;
n = n.Remove(i, j - i + 1);
}
n = n.Replace("  ", " ").Trim();
sh = n.Length > 0 ? n : name;
int sp = sh.LastIndexOf(' ');
string iq = sp >= 0 ? sh.Substring(sp + 1) : sh;
fk = hn(iq, 0) ? iq : "";
}
void fy(IMyTextSurface s)
{
s.ContentType = ContentType.SCRIPT;
s.Script = "";
s.ScriptBackgroundColor = Color.Black;
s.WriteText("", false);
}
void fZ(MySpriteDrawFrame D, ar p)
{
float x = p.VX + a5 / 2f, y = p.VY + a5 / 2f;
float x2 = p.VX + p.W - a5 / 2f, y2 = p.VY + p.H - a5 / 2f;
float cx = p.VX + p.W / 2f, cy = p.VY + p.H / 2f;
bO(D, new Vector2(cx, y),  new Vector2(p.W, a5));
bO(D, new Vector2(cx, y2), new Vector2(p.W, a5));
bO(D, new Vector2(x, cy),  new Vector2(a5, p.H));
bO(D, new Vector2(x2, cy), new Vector2(a5, p.H));
}
void bO(MySpriteDrawFrame D, Vector2 c, Vector2 db)
{
var l = MySprite.CreateSprite("SquareSimple", c, db);
l.Color = eU;
D.Add(l);
}
void cU(MySpriteDrawFrame D, Vector2 aO,
float iK, float iJ)
{
var bg = MySprite.CreateSprite("SquareSimple", aO,
new Vector2(iK - 4, iJ - 4));
bg.Color = ey;
D.Add(bg);
}
void eA(MySpriteDrawFrame D, Vector2 aO, string iO, float k)
{
al(D, iO, aO, av * k,
Color.Gray, TextAlignment.CENTER);
}
void al(MySpriteDrawFrame D, string hl, Vector2 hg,
float scale, Color iL, TextAlignment iI)
{
var i4 = MySprite.CreateText(hl, "Monospace", iL, scale, iI);
i4.Position = hg;
D.Add(i4);
}
Vector2[] b7;
Color[]   b6;
Color[]   cC;
void fW()
{
b7 = new Vector2[af];
float gS = 360f / af;
float gf = -90f;
for (int i = 0; i < af; i++)
{
float i2 = (float)(Math.PI / 180.0
* (gf + i * gS));
b7[i] = new Vector2(
(float)Math.Cos(i2) * cV,
(float)Math.Sin(i2) * cV);
}
b6 = new Color[af];
for (int i = 0; i < af; i++)
b6[i] = dz(af > 1
? (float)i / (af - 1) : 1f);
cC = new Color[af * aQ];
for (int i = 0; i < af; i++)
for (int q = 0; q < aQ; q++)
cC[i * aQ + q] =
b3(bo, b6[i], (float)q / aQ);
}
void dQ(MySpriteDrawFrame D, Vector2 aO, int dp, float k)
{
if (dp < 0) dp = 0;
if (dp > bs) dp = bs;
int aD = dp / aQ, part = dp % aQ;
var hS = new Vector2(cf * k, cf * k);
for (int i = 0; i < af; i++)
{
var hv = MySprite.CreateSprite("Circle", aO + b7[i] * k, hS);
if (i < aD) hv.Color = b6[i];
else if (i == aD && part > 0) hv.Color = cC[i * aQ + part];
else hv.Color = bo;
D.Add(hv);
}
}
Color dz(float t)
{
t = MathHelper.Clamp(t, 0f, 1f);
if (t < 0.33f)
return b3(bb, b_, t / 0.33f);
if (t < 0.66f)
return b3(b_, ds, (t - 0.33f) / 0.33f);
return b3(ds, g0, (t - 0.66f) / 0.34f);
}
Color b3(Color c1, Color c2, float t)
{
return new Color(
(int)Math.Round(c1.R + (c2.R - c1.R) * t),
(int)Math.Round(c1.G + (c2.G - c1.G) * t),
(int)Math.Round(c1.B + (c2.B - c1.B) * t));
}
string bU(MyFixedPoint ig)
{
double val = (double)ig;
if (val >= 1e9) return $"{val / 1e9:0.##}B";
if (val >= 1e6) return $"{val / 1e6:0.##}M";
if (val >= 1e3) return $"{val / 1e3:0.##}k";
return $"{val:0}";
}
float bF(int i1, float gj, float b1)
{
if (i1 <= 0) return b1;
float s = gj / (i1 * bJ);
return s < b1 ? s : b1;
}
int bS(float gj, float scale) { return (int)(gj / (scale * bJ)); }
string fY(string s, int d9)
{
if (s.Length <= d9) return s;
if (d9 <= 2) return s.Substring(0, d9 < 0 ? 0 : d9);
return s.Substring(0, d9 - 2).TrimEnd() + "..";
}
string de(string hl, int b1)
{
string bI = hl.Trim();
string l1 = e7(ref bI, b1);
if (bI.Length == 0) return l1;
string l2 = e7(ref bI, b1);
if (bI.Length > 0) l2 = aI(l2 + " " + bI, b1);
return l1 + "\n" + l2;
}
static bool hn(string s, int i)
{
int n = s.Length - i;
if (n <= 0 || n > 6) return false;
if (n <= 3) return true;
for (int j = i; j < s.Length; j++) if (s[j] >= '0' && s[j] <= '9') return true;
return false;
}
string aI(string s, int b1)
{
if (s.Length <= b1) return s;
int sp = s.LastIndexOf(' ');
if (sp > 0 && hn(s, sp + 1))
{
string iz = s.Substring(sp);
int ek = b1 - iz.Length;
if (ek >= 4) return fY(s.Substring(0, sp), ek) + iz;
}
return fY(s, b1);
}
string e7(ref string bI, int b1)
{
if (bI.Length <= b1) { string fS = bI; bI = ""; return fS; }
int hu = bI.LastIndexOf(' ', b1);
if (hu <= 0) hu = b1;
string a_ = bI.Substring(0, hu).TrimEnd();
bI = bI.Substring(hu).TrimStart();
return a_;
}
string ae(double v)
{
if (v < 100000.0)
{
dk.Clear();
CoreNum(dk, (long)v, true);
return dk.ToString();
}
return bU((MyFixedPoint)v);
}
#endregion