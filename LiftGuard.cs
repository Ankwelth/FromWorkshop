/*
 =====================================================================
   LIFTGUARD  v1.0   -   Lift / Attitude Limiter
 =====================================================================
 WHAT IT DOES
   - Reads the current thrust of every thruster (MaxEffectiveThrust).
     The script takes into account atmospheric density for both atmo and ion thrusters.
   - Works out how much thrust pushes up and to each side, compares that
     with mass x current gravity, and calculates the steepest pitch / bank
     the ship can hold before it starts sinking.
   - If the limiter is ON and you tilt past that angle, it takes over the
     gyros just long enough to push the ship back inside the limit.
   - Draws a fighter-HUD style display on any tagged LCD / cockpit screen with configuable info panels.

 SETUP
   1. Paste this into a Programmable Block on the ship -> Check Code -> OK.
   2. LCDs: put  [TILT]  in the LCD's name.
      Cockpit / multi-screen blocks: put  [TILT:n]  in the name, where n is
      the screen number (0 = first screen, 1 = second ...).
      Data-box-only screens:  [TILT2]  = 3 wide x 6 tall boxes
                              [TILT2B] = bigger boxes, 2 wide x 5 tall
      Big HUD, no data boxes: [TILT3]
      (also work as [TILT2:n] / [TILT2B:n] / [TILT3:n] on cockpit screens)
   3. Reference cockpit (optional): put  [TILT-CTRL]  in the name of the
      cockpit you fly from if you have multiple. Otherwise the Main Cockpit is used.
   4. Toolbar: drag the PB to your toolbar -> "Run" with one argument:
        toggle   - limiter on/off   (state is shown on the LCD)
        on / off - force a state
        rescan   - re-find blocks after building/renaming
   5. Data boxes: open the LCD's Custom Data. The script fills in every
      option - type a slot number after =] to choose what shows where.
      The slot numbers for that screen are listed at the top.
      A cockpit can have several tags, e.g. [TILT:0] [TILT2:1] - its
      Custom Data then gets a separate [Screen n] section per screen.
   6. Settings: open the Programmable Block's Custom Data. Every setting
      (thrusters used, limiter tuning, drill cutoff, north, display, tags)
      is listed there. Changes are picked up within a second.
   Blocks with  [TILT-IGNORE]  in their name are skipped.
   Every tag can be renamed in the Programmable Block's Custom Data.

=====================================================================*/

// =============================== SETTINGS ==============================
// These are the DEFAULTS. Change them in the Programmable Block's
// Custom Data, not here - the script writes them all in there for you.
//              key                      default        help
static readonly string[,] CFG = {
    { "#", "THRUSTERS COUNTED IN THE LIFT MATHS (excluded ones still fire)", "" },
    { "Include Atmo",            "true",  "" },
    { "Include Hydrogen",        "true",  "" },
    { "Include Ion",             "true",  "" },
    { "Include Prototech",       "true",  "" },
    { "#", "LIMITER", "" },
    { "Start Enabled",           "true",  "limiter on/off the first time the script runs" },
    { "Lift Reserve %",          "10",    "thrust kept spare at the limit angle" },
    { "Max Tilt °",              "75",    "never allow more tilt than this" },
    { "Min Tilt °",              "3",     "always allow at least this much tilt" },
    { "Gentle Rate °/s",         "20",    "max correction speed when you'd only DRIFT" },
    { "Max Rate °/s",            "57",    "max correction speed when you'd start SINKING" },
    { "Rate Ramp °/s per s",     "100",   "how fast the gyros ease in (lower = softer)" },
    { "Correct Gain",            "3",     "how hard it pushes back (lower if it overshoots)" },
    { "Lookahead s",             "0.3",   "reacts early if you are rotating fast" },
    { "#", "DRILL CUTOFF", "" },
    { "Drill Cutoff",            "true",  "turn running drills off when lift reserve is low" },
    { "Drill Cutoff Reserve %",  "15",    "cut drills at or below this lift reserve" },
    { "#", "HEADING / NORTH", "" },
    { "North GPS",               "",      "paste a GPS here and it becomes north (blank = use North Axis)" },
    { "North Axis",              "-Y",    "north when North GPS is blank: +X -X +Y -Y +Z -Z, or a vector like 0,-1,0 (-Y matches Whip's compass)" },
    { "#", "DISPLAY", "" },
    { "LCD Brightness",          "0.8",   "0.5-1.0  lower = less blurry glow" },
    { "Min Text Size",           "0.38",  "smallest text allowed - bigger = crisper" },
    { "Storage Text Size",       "0.8",   "storage list text (0.8 = same size as the MASS number)" },
    { "Pixel Snap",              "true",  "snap drawing to whole pixels (sharper edges)" },
    { "#", "TAGS (put these in block names)", "" },
    { "LCD Tag",                 "TILT",  "used as [TILT] [TILT:n] [TILT2] [TILT2B] [TILT3]" },
    { "Controller Tag",          "[TILT-CTRL]", "" },
    { "Ignore Tag",              "[TILT-IGNORE]", "" },
    { "Only Tagged Gyros",       "false", "true = only gyros with the Gyro Tag are used" },
    { "Gyro Tag",                "[TILT-GYRO]", "" },
    { "Only Tagged Thrusters",   "false", "true = only thrusters with the Thruster Tag are used" },
    { "Thruster Tag",            "[TILT-THR]", "" },
    { "#", "CONTROL DIRECTIONS (flip 1 / -1 if something moves the wrong way)", "" },
    { "Gyro Sign",               "-1",    "ship tilts FURTHER instead of correcting -> flip this" },
    { "Pilot Pitch Sign",        "-1",    "your pitch feels reversed during a correction -> flip" },
    { "Pilot Yaw Sign",          "1",     "" },
    { "Pilot Roll Sign",         "1",     "" },
    { "Pilot Pitch Gain",        "0.03",  "" },
    { "Pilot Yaw Gain",          "0.03",  "" },
    { "Pilot Roll Gain",         "0.8",   "" },
};

// live values (filled from Custom Data)
bool INCLUDE_ATMO_THRUSTERS, INCLUDE_HYDROGEN_THRUSTERS, INCLUDE_ION_THRUSTERS, INCLUDE_PROTOTECH_THRUSTERS;
bool START_ENABLED, DRILL_CUTOFF_ENABLED, PIXEL_SNAP, ONLY_TAGGED_GYROS, ONLY_TAGGED_THRUSTERS;
double LIFT_RESERVE, MAX_TILT_CAP, MIN_TILT_ALLOWED, GENTLE_RATE, MAX_CORRECT_RATE, RATE_RAMP,
       CORRECT_GAIN, LOOKAHEAD, DRILL_CUTOFF_RESERVE_PCT, GYRO_SIGN,
       PILOT_PITCH_SIGN, PILOT_YAW_SIGN, PILOT_ROLL_SIGN, PILOT_PITCH_GAIN, PILOT_YAW_GAIN, PILOT_ROLL_GAIN;
float LCD_BRIGHTNESS, MIN_TEXT_SIZE, STORAGE_TEXT_SIZE;
string LCD_TAG, CONTROLLER_TAG, IGNORE_TAG, GYRO_TAG, THRUSTER_TAG;
bool northGpsSet; Vector3D northPos, northAxis;
// =======================================================================


const int ATM = 0, H2 = 1, ION = 2, PRT = 3;
readonly string[] TNAME = { "ATMO", "H2", "ION", "PROTO" };
const double D2R = Math.PI / 180.0, R2D = 180.0 / Math.PI;

IMyShipController ctrl;
List<IMyThrust> thrusters = new List<IMyThrust>();
List<int> thrType = new List<int>();
List<IMyGyro> gyros = new List<IMyGyro>();
List<IMyBatteryBlock> bats = new List<IMyBatteryBlock>();
List<IMyPowerProducer> producers = new List<IMyPowerProducer>();
List<IMyGasTank> tanks = new List<IMyGasTank>();
List<IMyCargoContainer> cargos = new List<IMyCargoContainer>();
double batStored, batMax, batOut, batOutMax, pwrOut, pwrMax, h2Fill, h2Cap, o2Fill, o2Cap,
       cargoUsed, cargoMax, speed, vSpeed;
int h2Count, o2Count, drillsOn;
Dictionary<string, double> itemVol = new Dictionary<string, double>();
List<KeyValuePair<string, double>> storageList = new List<KeyValuePair<string, double>>();
List<MyInventoryItem> invItems = new List<MyInventoryItem>();
List<IMyShipDrill> drills = new List<IMyShipDrill>();
bool drillsCut;          // true while reserve is at/below the cutoff and drills were shut off
int drillsCutCount;
double reservePct = 100;

bool enabled, overriding, correcting, combinedLow, hasGrav, overweight, lowMargin, thrustReady, dampOn = true;
int tick;

// thrust pushing the ship toward each of its own directions (N, effective)
double Tu, Td, Tf, Tb, Tr, Tl;          // thrusters counted for lift
double aU, aD, aF, aB, aR, aL;          // every working thruster (for stopping)
double[] typeUp = new double[4], typeEff = new double[4];
int[] typeCount = new int[4];

double mass, gMag, maxMass, loadFrac, capNow, alt = -1;
double limDown, limUp, limLeft, limRight;   // rad - hold position (the limits used)
double altDown, altUp, altLeft, altRight;   // rad - beyond these you start sinking
double pOut, bOut;                          // last gyro command (for easing in/out)
double pitch, bank, tilt;                   // rad (pitch + = nose up, bank + = right wing down)
double heading, northDist; bool hdgValid;   // deg 0-360
double stopDist, stopTime; bool stopOk = true, stopHitsGround;
Vector3D W;                                  // world "up" (against gravity)

public Program()
{
    LoadConfig();
    enabled = Storage == "" ? START_ENABLED : Storage == "1";
    Scan();
    Runtime.UpdateFrequency = UpdateFrequency.Update1;
}

public void Save() { Storage = enabled ? "1" : "0"; }

public void Main(string argument, UpdateType src)
{
    if ((src & (UpdateType.Terminal | UpdateType.Trigger | UpdateType.Script | UpdateType.Mod)) != 0)
        Command(argument);
    if ((src & UpdateType.Update1) == 0) return;

    tick++;
    if (tick % 60 == 30 && LoadConfig()) Scan();
    if (tick % 600 == 0 || (ctrl == null && tick % 60 == 0) || (ctrl != null && ctrl.Closed)) Scan();

    if (ctrl == null || ctrl.Closed)
    {
        ReleaseGyros(); correcting = false; hdgValid = false;
        if (tick % 10 == 0) { DrawAll(); EchoStatus(); }
        return;
    }

    Vector3D grav = ctrl.GetNaturalGravity();
    gMag = grav.Length();
    hasGrav = gMag > 0.05;
    mass = ctrl.CalculateShipMass().PhysicalMass;
    dampOn = ctrl.DampenersOverride;

    if (!thrustReady || tick % 10 == 1) { UpdateThrust(); thrustReady = true; }
    if (tick % 60 == 5) UpdateInfo();

    if (hasGrav)
    {
        W = -grav / gMag;
        Attitude();
        Limits();
        UpdateHeading();
        if (tick % 10 == 1) DrillCheck();
    }
    else { drillsCut = false; hdgValid = false; }

    Vector3D lv = ctrl.GetShipVelocities().LinearVelocity;
    speed = lv.Length();
    vSpeed = hasGrav ? lv.Dot(W) : 0;
    if (tick % 10 == 2) UpdateStop(lv, grav);

    if (hasGrav && enabled) Control();
    else { ReleaseGyros(); correcting = false; combinedLow = false; pOut = bOut = 0; }

    if (tick % 10 == 0) { UpdateAlt(); DrawAll(); EchoStatus(); }
}

void Command(string a)
{
    a = (a ?? "").Trim().ToLower();
    if (a == "toggle") enabled = !enabled;
    else if (a == "on") enabled = true;
    else if (a == "off") enabled = false;
    else if (a == "rescan" || a == "refresh") { LoadConfig(); Scan(); }
    if (!enabled) { ReleaseGyros(); correcting = false; pOut = bOut = 0; }
    DrawAll();
}

// ======================= PB CUSTOM DATA SETTINGS =======================
string lastCfg;
Dictionary<string, string> cfg = new Dictionary<string, string>();

// returns true when the settings changed
bool LoadConfig()
{
    string cd = Me.CustomData ?? "";
    if (cd == lastCfg) return false;

    ReadPairs(cd, cfg);
    var add = new StringBuilder();
    bool empty = cfg.Count == 0;
    if (empty)
    {
        if (cd.Trim().Length > 0) add.Append(cd.TrimEnd()).Append("\n\n");
        add.Append("; ============== LIFTGUARD SETTINGS ==============\n");
        add.Append("; Change a value after =]  - it is picked up within a second.\n");
        add.Append("; Delete a line to put that setting back to its default.\n");
    }
    bool missing = false;
    for (int i = 0; i < CFG.GetLength(0); i++)
    {
        string k = CFG[i, 0];
        if (k == "#") { if (empty) add.Append("\n; ---- ").Append(CFG[i, 1]).Append(" ----\n"); continue; }
        if (cfg.ContainsKey(k.ToLower())) continue;
        missing = true;
        if (empty && CFG[i, 2] != "") add.Append("; ").Append(CFG[i, 2]).Append('\n');
        add.Append('[').Append(k).Append("=]").Append(CFG[i, 1]).Append('\n');
    }
    if (missing)
    {
        cd = empty ? add.ToString() : cd.TrimEnd() + "\n" + add.ToString();
        Me.CustomData = cd;
        ReadPairs(cd, cfg);
    }
    lastCfg = cd;

    INCLUDE_ATMO_THRUSTERS      = B("Include Atmo");
    INCLUDE_HYDROGEN_THRUSTERS  = B("Include Hydrogen");
    INCLUDE_ION_THRUSTERS       = B("Include Ion");
    INCLUDE_PROTOTECH_THRUSTERS = B("Include Prototech");
    START_ENABLED     = B("Start Enabled");
    LIFT_RESERVE      = Math.Max(0, N("Lift Reserve %")) / 100.0;
    MAX_TILT_CAP      = MathHelper.Clamp(N("Max Tilt °"), 1, 89);
    MIN_TILT_ALLOWED  = MathHelper.Clamp(N("Min Tilt °"), 0, MAX_TILT_CAP);
    GENTLE_RATE       = Math.Max(1, N("Gentle Rate °/s"));
    MAX_CORRECT_RATE  = Math.Max(1, N("Max Rate °/s"));
    RATE_RAMP         = Math.Max(1, N("Rate Ramp °/s per s"));
    CORRECT_GAIN      = Math.Max(0.1, N("Correct Gain"));
    LOOKAHEAD         = Math.Max(0, N("Lookahead s"));
    DRILL_CUTOFF_ENABLED     = B("Drill Cutoff");
    DRILL_CUTOFF_RESERVE_PCT = N("Drill Cutoff Reserve %");
    Vector3D gp;
    northGpsSet = ParseGps(S("North GPS"), out gp);
    northPos = gp;
    northAxis = ParseAxis(S("North Axis"));
    LCD_BRIGHTNESS    = (float)MathHelper.Clamp(N("LCD Brightness"), 0.3, 1.0);
    MIN_TEXT_SIZE     = (float)Math.Max(0.1, N("Min Text Size"));
    STORAGE_TEXT_SIZE = (float)Math.Max(0.2, N("Storage Text Size"));
    PIXEL_SNAP        = B("Pixel Snap");
    LCD_TAG        = S("LCD Tag");        if (LCD_TAG == "") LCD_TAG = "TILT";
    CONTROLLER_TAG = S("Controller Tag"); if (CONTROLLER_TAG == "") CONTROLLER_TAG = "[TILT-CTRL]";
    IGNORE_TAG     = S("Ignore Tag");     if (IGNORE_TAG == "") IGNORE_TAG = "[TILT-IGNORE]";
    ONLY_TAGGED_GYROS     = B("Only Tagged Gyros");
    GYRO_TAG              = S("Gyro Tag");
    ONLY_TAGGED_THRUSTERS = B("Only Tagged Thrusters");
    THRUSTER_TAG          = S("Thruster Tag");
    GYRO_SIGN        = Sign(N("Gyro Sign"));
    PILOT_PITCH_SIGN = Sign(N("Pilot Pitch Sign"));
    PILOT_YAW_SIGN   = Sign(N("Pilot Yaw Sign"));
    PILOT_ROLL_SIGN  = Sign(N("Pilot Roll Sign"));
    PILOT_PITCH_GAIN = N("Pilot Pitch Gain");
    PILOT_YAW_GAIN   = N("Pilot Yaw Gain");
    PILOT_ROLL_GAIN  = N("Pilot Roll Gain");
    SetColors();
    return true;
}

void ReadPairs(string cd, Dictionary<string, string> d)
{
    d.Clear();
    foreach (var raw in cd.Split('\n'))
    {
        string l = raw.Trim();
        if (!l.StartsWith("[")) continue;
        int e = l.IndexOf("=]");
        if (e < 1) continue;
        string v = l.Substring(e + 2).Replace("{", "").Replace("}", "").Trim();
        d[l.Substring(1, e - 1).Trim().ToLower()] = v;
    }
}

string Def(string key)
{
    for (int i = 0; i < CFG.GetLength(0); i++) if (CFG[i, 0] == key) return CFG[i, 1];
    return "";
}
string S(string key)
{
    string v;
    return cfg.TryGetValue(key.ToLower(), out v) ? v : Def(key);
}
double N(string key)
{
    double v;
    if (TryNum(S(key), out v)) return v;
    TryNum(Def(key), out v);
    return v;
}
bool B(string key)
{
    string v = S(key).ToLower();
    if (v == "true" || v == "yes" || v == "on" || v == "1" || v == "y") return true;
    if (v == "false" || v == "no" || v == "off" || v == "0" || v == "n") return false;
    return Def(key) == "true";
}
double Sign(double v) { return v < 0 ? -1 : 1; }

// number parser that accepts "0.8", "0,8", "10%" etc. on any PC language
bool TryNum(string s, out double r)
{
    r = 0;
    s = (s ?? "").Trim();
    if (s.Length == 0) return false;
    int i = 0; double sg = 1;
    if (s[0] == '-') { sg = -1; i++; } else if (s[0] == '+') i++;
    double v = 0, div = 1; bool dot = false, any = false;
    for (; i < s.Length; i++)
    {
        char c = s[i];
        if (c == '.' || c == ',') { if (dot) break; dot = true; continue; }
        if (c < '0' || c > '9') break;
        any = true;
        if (dot) { div *= 10; v += (c - '0') / div; } else v = v * 10 + (c - '0');
    }
    r = sg * v;
    return any;
}

bool ParseGps(string s, out Vector3D p)
{
    p = Vector3D.Zero;
    int i = (s ?? "").IndexOf("GPS:", StringComparison.OrdinalIgnoreCase);
    if (i < 0) return false;
    var a = s.Substring(i).Split(':');
    if (a.Length < 5) return false;
    double x, y, z;
    if (!TryNum(a[2], out x) || !TryNum(a[3], out y) || !TryNum(a[4], out z)) return false;
    p = new Vector3D(x, y, z);
    return true;
}

// accepts  -Y   +X   0,-1,0   or Whip's format  X:0 Y:-1 Z:0
Vector3D ParseAxis(string s)
{
    s = (s ?? "").Trim().ToUpper();
    double x, y, z;
    int ix = s.IndexOf("X:"), iy = s.IndexOf("Y:"), iz = s.IndexOf("Z:");
    if (ix >= 0 && iy >= 0 && iz >= 0 && TryNum(s.Substring(ix + 2), out x) && TryNum(s.Substring(iy + 2), out y)
        && TryNum(s.Substring(iz + 2), out z) && (x != 0 || y != 0 || z != 0))
        return Vector3D.Normalize(new Vector3D(x, y, z));
    var p = s.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
    if (p.Length == 3 && TryNum(p[0], out x) && TryNum(p[1], out y) && TryNum(p[2], out z) && (x != 0 || y != 0 || z != 0))
        return Vector3D.Normalize(new Vector3D(x, y, z));
    double sg = s.StartsWith("-") ? -1 : 1;
    char c = s.Length > 0 ? s[s.Length - 1] : 'Y';
    if (c == 'X') return new Vector3D(sg, 0, 0);
    if (c == 'Z') return new Vector3D(0, 0, sg);
    return new Vector3D(0, sg, 0);
}

// ============================== BLOCKS ===============================
void Scan()
{
    ReleaseGyros();

    var ctrls = new List<IMyShipController>();
    GridTerminalSystem.GetBlocksOfType(ctrls, b => b.IsSameConstructAs(Me) && !b.CustomName.Contains(IGNORE_TAG));
    ctrl = null;
    foreach (var c in ctrls) if (c.CustomName.Contains(CONTROLLER_TAG)) { ctrl = c; break; }
    if (ctrl == null) foreach (var c in ctrls) if (c.IsMainCockpit) { ctrl = c; break; }
    if (ctrl == null) foreach (var c in ctrls) if (c.CanControlShip) { ctrl = c; break; }
    if (ctrl == null && ctrls.Count > 0) ctrl = ctrls[0];

    GridTerminalSystem.GetBlocksOfType(thrusters, t => t.IsSameConstructAs(Me)
        && !t.CustomName.Contains(IGNORE_TAG)
        && (!ONLY_TAGGED_THRUSTERS || t.CustomName.Contains(THRUSTER_TAG)));
    thrType.Clear();
    foreach (var t in thrusters) thrType.Add(TypeOf(t));

    GridTerminalSystem.GetBlocksOfType(gyros, g => g.IsSameConstructAs(Me)
        && !g.CustomName.Contains(IGNORE_TAG)
        && (!ONLY_TAGGED_GYROS || g.CustomName.Contains(GYRO_TAG)));

    GridTerminalSystem.GetBlocksOfType(drills, d => d.IsSameConstructAs(Me) && !d.CustomName.Contains(IGNORE_TAG));

    GridTerminalSystem.GetBlocksOfType(bats, b => b.IsSameConstructAs(Me));
    GridTerminalSystem.GetBlocksOfType(producers, b => b.IsSameConstructAs(Me));
    GridTerminalSystem.GetBlocksOfType(tanks, b => b.IsSameConstructAs(Me));
    GridTerminalSystem.GetBlocksOfType(cargos, b => b.IsSameConstructAs(Me) && !b.CustomName.Contains(IGNORE_TAG));

    screens.Clear();
    lcdBlocks.Clear();
    var blocks = new List<IMyTerminalBlock>();
    var idxs = new List<int>(); var lays = new List<int>();
    GridTerminalSystem.GetBlocksOfType(blocks, b => b.IsSameConstructAs(Me) && b is IMyTextSurfaceProvider);
    foreach (var b in blocks)
    {
        ParseTags(b.CustomName, idxs, lays);
        if (idxs.Count == 0) continue;
        var p = (IMyTextSurfaceProvider)b;
        var g = new LcdBlock { B = b };
        for (int i = 0; i < idxs.Count; i++)
        {
            int idx = idxs[i];
            if (idx < 0 || idx >= p.SurfaceCount) continue;
            bool dup = false;
            foreach (var o in g.Scr) if (o.Idx == idx) dup = true;
            if (dup) continue;                         // same screen tagged twice - first tag wins
            var s = p.GetSurface(idx);
            s.ContentType = ContentType.SCRIPT;
            s.Script = "";
            s.ScriptBackgroundColor = Color.Black;
            g.Scr.Add(new LcdCfg(s, b, lays[i], idx));
        }
        if (g.Scr.Count == 0) continue;
        g.Scr.Sort((x, y) => x.Idx.CompareTo(y.Idx));
        ConfigBlock(g);
        lcdBlocks.Add(g);
        screens.AddRange(g.Scr);
    }
    thrustReady = false;
    UpdateInfo();
}

// [TILT] [TILT:n] = HUD    [TILT2] [TILT2:n] = 3x6 boxes    [TILT2B] [TILT2B:n] = 2x5 boxes
// [TILT3] [TILT3:n] = big HUD, no boxes.   A block can have several tags (one per screen).
void ParseTags(string name, List<int> idxs, List<int> lays)
{
    idxs.Clear(); lays.Clear();
    string open = "[" + LCD_TAG;
    int i = name.IndexOf(open);
    while (i >= 0)
    {
        int j = i + open.Length, lay = 0, idx = 0;
        if (j + 1 < name.Length && name[j] == '2' && (name[j + 1] == 'B' || name[j + 1] == 'b')) { lay = 2; j += 2; }
        else if (j < name.Length && name[j] == '2') { lay = 1; j++; }
        else if (j < name.Length && name[j] == '3') { lay = 3; j++; }
        if (j < name.Length)
        {
            if (name[j] == ']') { idxs.Add(0); lays.Add(lay); }
            else if (name[j] == ':')
            {
                int k = name.IndexOf(']', j);
                if (k > j + 1 && int.TryParse(name.Substring(j + 1, k - j - 1), out idx)) { idxs.Add(idx); lays.Add(lay); }
            }
        }
        i = name.IndexOf(open, i + 1);
    }
}

int TypeOf(IMyThrust t)
{
    string s = t.BlockDefinition.SubtypeId;
    if (s.IndexOf("Atmospheric", StringComparison.OrdinalIgnoreCase) >= 0) return ATM;
    if (s.IndexOf("Hydrogen", StringComparison.OrdinalIgnoreCase) >= 0) return H2;
    if (s.IndexOf("Prototech", StringComparison.OrdinalIgnoreCase) >= 0) return PRT;
    return ION;
}

bool Included(int t)
{
    switch (t)
    {
        case ATM: return INCLUDE_ATMO_THRUSTERS;
        case H2:  return INCLUDE_HYDROGEN_THRUSTERS;
        case ION: return INCLUDE_ION_THRUSTERS;
        default:  return INCLUDE_PROTOTECH_THRUSTERS;
    }
}

// ============================== PHYSICS ==============================
void UpdateThrust()
{
    var m = ctrl.WorldMatrix;
    Vector3D F = m.Forward, U = m.Up, R = m.Right;
    Tu = Td = Tf = Tb = Tr = Tl = 0;
    aU = aD = aF = aB = aR = aL = 0;
    for (int i = 0; i < 4; i++) { typeUp[i] = 0; typeEff[i] = 0; typeCount[i] = 0; }

    for (int i = 0; i < thrusters.Count; i++)
    {
        var t = thrusters[i];
        if (t.Closed || !t.IsWorking) continue;
        int ty = thrType[i];
        double eff = t.MaxEffectiveThrust;   // already scaled for air density at this thruster
        double rated = t.MaxThrust;
        typeCount[ty]++;
        if (rated > 0) typeEff[ty] += eff / rated;

        Vector3D dir = t.WorldMatrix.Backward;   // direction the thruster pushes the ship
        double u = dir.Dot(U) * eff, f = dir.Dot(F) * eff, r = dir.Dot(R) * eff;
        if (u > 0) aU += u; else aD -= u;
        if (f > 0) aF += f; else aB -= f;
        if (r > 0) aR += r; else aL -= r;

        if (!Included(ty)) continue;
        if (u > 0) { Tu += u; typeUp[ty] += u; } else Td -= u;
        if (f > 0) Tf += f; else Tb -= f;
        if (r > 0) Tr += r; else Tl -= r;
    }
}

void Attitude()
{
    var m = ctrl.WorldMatrix;
    double fw = m.Forward.Dot(W), uw = m.Up.Dot(W), rw = m.Right.Dot(W);
    pitch = Math.Atan2(fw, uw);
    bank  = Math.Atan2(-rw, uw);
    tilt  = Math.Acos(MathHelper.Clamp(uw, -1, 1));
}

void Limits()
{
    double weight = mass * gMag;
    double need = weight * (1 + LIFT_RESERVE);
    maxMass   = Tu / gMag;
    loadFrac  = maxMass > 1 ? mass / maxMass : 9.99;
    reservePct = Tu > 0 ? (Tu - weight) / Tu * 100.0 : -100;
    overweight = Tu < weight;
    lowMargin  = Tu < need;

    // Each side uses the up-thrust plus whichever thrusters swing toward
    // vertical as you tilt that way.
    limDown  = Lim(Tu, Tb, need);  // nose down -> rear-pushing thrusters help
    limUp    = Lim(Tu, Tf, need);  // nose up   -> forward-pushing thrusters help
    limRight = Lim(Tu, Tl, need);  // right wing down -> left-pushing help
    limLeft  = Lim(Tu, Tr, need);

    altDown = limDown; altUp = limUp; altRight = limRight; altLeft = limLeft;

    // Hold position: the thrusters on the tilted axis must also
    // cancel weight x sin(angle) or the ship drifts.
    if (!overweight)
    {
        limDown  = Math.Min(limDown,  Hold(Tb, need));
        limUp    = Math.Min(limUp,    Hold(Tf, need));
        limRight = Math.Min(limRight, Hold(Tl, need));
        limLeft  = Math.Min(limLeft,  Hold(Tr, need));
    }

    capNow = Cap(ctrl.WorldMatrix);
}

// Largest angle where A*cos(a) + B*sin(a) >= C
double Lim(double A, double B, double C)
{
    double lo = MIN_TILT_ALLOWED * D2R, hi = MAX_TILT_CAP * D2R;
    if (A <= 0 && B <= 0) return lo;
    double R = Math.Sqrt(A * A + B * B);
    double a = Math.Atan2(B, A);
    double l = R <= C ? a : a + Math.Acos(C / R);
    return Math.Max(lo, Math.Min(hi, l));
}

// Largest angle where side thrust B can cancel weight x sin(angle)
double Hold(double B, double C)
{
    double lo = MIN_TILT_ALLOWED * D2R, hi = MAX_TILT_CAP * D2R;
    double l = B >= C ? Math.PI / 2 : Math.Asin(B / C);
    return Math.Max(lo, Math.Min(hi, l));
}

// The most weight every axis can hold at once in the current orientation
double Cap(MatrixD m)
{
    double u = m.Up.Dot(W), f = m.Forward.Dot(W), r = m.Right.Dot(W);
    double c = double.MaxValue;
    c = Math.Min(c, Ax(u, Tu, Td));
    c = Math.Min(c, Ax(f, Tf, Tb));
    c = Math.Min(c, Ax(r, Tr, Tl));
    return c;
}
// weight this axis can hold: comp = how much of "up" lies along it
double Ax(double comp, double tPos, double tNeg)
{
    if (Math.Abs(comp) < 0.02) return double.MaxValue;
    return (comp > 0 ? tPos : tNeg) / Math.Abs(comp);
}

// ---- compass heading (0 = north, 90 = east) ----
void UpdateHeading()
{
    hdgValid = false;
    var m = ctrl.WorldMatrix;
    Vector3D n = northAxis;
    if (northGpsSet) { n = northPos - m.Translation; northDist = n.Length(); }
    Vector3D nH = n - W * n.Dot(W);
    if (nH.LengthSquared() < 1e-8) return;         // standing on north / at the pole
    nH.Normalize();
    Vector3D f = m.Forward - W * m.Forward.Dot(W);
    if (f.LengthSquared() < 0.02)                  // nose straight up/down - use the top of the ship
    {
        Vector3D t = pitch < 0 ? m.Up : m.Down;
        f = t - W * t.Dot(W);
    }
    if (f.LengthSquared() < 1e-8) return;
    f.Normalize();
    Vector3D e = Vector3D.Cross(nH, W);            // east
    heading = Math.Atan2(f.Dot(e), f.Dot(nH)) * R2D;
    if (heading < 0) heading += 360;
    hdgValid = true;
}

// ---- stopping distance: hardest braking the thrusters can do while ----
// ---- also holding the ship up against gravity                       ----
void UpdateStop(Vector3D v, Vector3D g)
{
    stopOk = true; stopDist = 0; stopTime = 0; stopHitsGround = false;
    double s = v.Length();
    if (s < 0.1) return;
    if (mass <= 0) { stopOk = false; return; }
    Vector3D d = -v / s;                           // braking direction
    var m = ctrl.WorldMatrix;
    double lo = 0, hi = double.MaxValue;
    StopAxis(d.Dot(m.Up), g.Dot(m.Up), aU, aD, ref lo, ref hi);
    StopAxis(d.Dot(m.Forward), g.Dot(m.Forward), aF, aB, ref lo, ref hi);
    StopAxis(d.Dot(m.Right), g.Dot(m.Right), aR, aL, ref lo, ref hi);
    if (hi <= 0.001 || hi < lo) { stopOk = false; return; }
    stopDist = s * s / (2 * hi);
    stopTime = s / hi;
    if (hasGrav && alt >= 0)
    {
        double drop = -(v / s).Dot(W) * stopDist;  // how far it still falls while stopping
        if (drop > alt) stopHitsGround = true;
    }
}

// thrust needed on one ship axis = mass x (a x dc - gc); find the largest a that fits
void StopAxis(double dc, double gc, double tPos, double tNeg, ref double lo, ref double hi)
{
    double A = mass * dc, Bv = -mass * gc;
    if (Math.Abs(A) < 1e-6)
    {
        if (Bv > tPos + 1 || Bv < -tNeg - 1) hi = -1;
        return;
    }
    double a1 = (tPos - Bv) / A, a2 = (-tNeg - Bv) / A;
    if (A > 0) { hi = Math.Min(hi, a1); lo = Math.Max(lo, a2); }
    else { hi = Math.Min(hi, a2); lo = Math.Max(lo, a1); }
}

// Turns off running drills when the vertical lift reserve is too low.
// Drills are NOT turned back on automatically - you switch them on again
// once you've dumped cargo or added thrust.
void DrillCheck()
{
    if (!DRILL_CUTOFF_ENABLED) { drillsCut = false; return; }
    if (reservePct > DRILL_CUTOFF_RESERVE_PCT) { drillsCut = false; return; }

    drillsCut = true;
    foreach (var d in drills)
    {
        if (d.Closed || !d.Enabled) continue;
        d.Enabled = false;
        drillsCutCount++;
    }
}

void UpdateAlt()
{
    double e;
    alt = (ctrl != null && ctrl.TryGetPlanetElevation(MyPlanetElevation.Surface, out e)) ? e : -1;
}

// ============================== CONTROL ==============================
void Control()
{
    var m = ctrl.WorldMatrix;
    Vector3D F = m.Forward, U = m.Up, R = m.Right;
    Vector3D av = ctrl.GetShipVelocities().AngularVelocity;
    double pRate = av.Dot(R), bRate = av.Dot(F);
    double pP = pitch + pRate * LOOKAHEAD, bP = bank + bRate * LOOKAHEAD;

    double pCmd = 0, bCmd = 0;   // rad/s, + = nose up / right wing down
    if (pP < -limDown) pCmd = CORRECT_GAIN * (-limDown - pP);
    else if (pP > limUp) pCmd = -CORRECT_GAIN * (pP - limUp);
    if (bP > limRight) bCmd = -CORRECT_GAIN * (bP - limRight);
    else if (bP < -limLeft) bCmd = CORRECT_GAIN * (-limLeft - bP);

    // Pitch AND bank together can be too much even if each alone is fine
    combinedLow = false;
    double need = mass * gMag * (1 + LIFT_RESERVE);
    if (pCmd == 0 && bCmd == 0 && capNow < need && Tu >= need && tilt > MIN_TILT_ALLOWED * D2R)
    {
        combinedLow = true;
        double k = CORRECT_GAIN * Math.Min(1.0, (need - capNow) / need * 10.0);
        pCmd = -k * pitch;
        bCmd = -k * bank;
    }

    // Gentle unless you are past the point where the ship would SINK
    bool sinking = pitch < -altDown || pitch > altUp || bank > altRight || bank < -altLeft || overweight;
    double cap = (sinking ? MAX_CORRECT_RATE : GENTLE_RATE) * D2R;   // °/s -> rad/s
    pCmd = MathHelper.Clamp(pCmd, -cap, cap);
    bCmd = MathHelper.Clamp(bCmd, -cap, cap);

    // Ease the command in/out so the gyros never kick
    pOut = Ease(pOut, pCmd);
    bOut = Ease(bOut, bCmd);
    pCmd = pOut; bCmd = bOut;

    correcting = Math.Abs(pCmd) > 1e-4 || Math.Abs(bCmd) > 1e-4;
    if (!correcting) { pOut = bOut = 0; ReleaseGyros(); return; }

    // keep pilot authority where it doesn't make things worse
    Vector2 ri = ctrl.RotationIndicator;
    double pIn = PILOT_PITCH_SIGN * ri.X * PILOT_PITCH_GAIN;
    double yIn = PILOT_YAW_SIGN * ri.Y * PILOT_YAW_GAIN;
    double rIn = PILOT_ROLL_SIGN * ctrl.RollIndicator * PILOT_ROLL_GAIN;
    pCmd = Blend(pCmd, pIn);
    bCmd = Blend(bCmd, rIn);

    Vector3D w = R * pCmd + F * bCmd - U * yIn;   // desired world angular velocity
    ApplyGyros(w);
}

double Ease(double from, double to)
{
    double step = RATE_RAMP * D2R / 60.0;   // per tick (60 ticks a second)
    if (to > from) return Math.Min(to, from + step);
    return Math.Max(to, from - step);
}

double Blend(double cmd, double pilot)
{
    if (cmd == 0) return pilot;
    if (Math.Sign(cmd) == Math.Sign(pilot)) return cmd + pilot;
    return cmd;
}

void ApplyGyros(Vector3D w)
{
    foreach (var g in gyros)
    {
        if (g.Closed || !g.IsFunctional) continue;
        Vector3D l = Vector3D.TransformNormal(w, MatrixD.Transpose(g.WorldMatrix));
        g.Pitch = (float)(GYRO_SIGN * l.X);
        g.Yaw   = (float)(GYRO_SIGN * l.Y);
        g.Roll  = (float)(GYRO_SIGN * l.Z);
        g.GyroOverride = true;
    }
    overriding = true;
}

void ReleaseGyros()
{
    if (!overriding) return;
    foreach (var g in gyros)
    {
        if (g.Closed) continue;
        g.Pitch = 0; g.Yaw = 0; g.Roll = 0;
        g.GyroOverride = false;
    }
    overriding = false;
}

// ============================== DISPLAY ==============================
List<MySprite> sp = new List<MySprite>();
Vector2 org; float sc;
Color GRN, DIM, AMB, RED, WHT;
void SetColors()
{
    GRN = Br(70, 255, 130); DIM = Br(30, 135, 70);
    AMB = Br(255, 190, 40); RED = Br(255, 60, 50);
    WHT = Br(215, 255, 225);
}
Color Br(int r, int g, int b)
{
    float k = Math.Max(0.3f, Math.Min(1f, LCD_BRIGHTNESS));
    return new Color((int)(r * k), (int)(g * k), (int)(b * k));
}
// attitude ball position/size for the screen being drawn
float adiX = 256, adiY = 196, adiR = 96, adiS = 1, pxDeg = 96 / 35f;
void SetAdi(float x, float y, float r, float s) { adiX = x; adiY = y; adiR = r; adiS = s; pxDeg = r / 35f; }
const TextAlignment TL = TextAlignment.LEFT, TC = TextAlignment.CENTER, TR = TextAlignment.RIGHT;

void DrawAll()
{
    foreach (var g in lcdBlocks) ConfigBlock(g);
    foreach (var scr in screens) Draw(scr);
}

void Draw(LcdCfg scr)
{
    var s = scr.S; cur = s;
    sp.Clear();
    var vp = new RectangleF((s.TextureSize - s.SurfaceSize) / 2f, s.SurfaceSize);
    sc = Math.Min(vp.Width, vp.Height) / 512f;
    bool flash = (tick / 15) % 2 == 0;

    // solid black backdrop over the whole screen (stops the washed-out grey look)
    sp.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", s.TextureSize / 2f, s.TextureSize, Color.Black, null, TC, 0));

    if (scr.Layout == 1 || scr.Layout == 2)
    {
        // data-box-only screen: fill the whole surface
        org = vp.Position;
        float dw = vp.Width / sc, dh = vp.Height / sc;
        float mg = scr.Layout == 2 ? 8 : 6, gp = scr.Layout == 2 ? 8 : 6;
        float cw = (dw - 2 * mg - (scr.Cols - 1) * gp) / scr.Cols;
        float ch = (dh - 2 * mg - (scr.Rows - 1) * gp) / scr.Rows;
        float k = Math.Min(cw / 162f, ch / 76f);
        DrawGrid(scr, mg, mg, cw, ch, gp, gp, k);
        Flush(s); return;
    }

    org = vp.Position + (vp.Size - new Vector2(512f * sc)) / 2f;
    bool big = scr.Layout == 3;
    DrawHeader(flash, big ? 1.25f : 1f);
    if (ctrl == null || ctrl.Closed)
    {
        Txt("NO SHIP CONTROLLER", 256, 220, 0.8f, RED, TC);
        Txt("add a cockpit or remote", 256, 260, 0.5f, DIM, TC);
        Flush(s); return;
    }

    if (big)
    {
        // [TILT3] - the HUD without data boxes, everything larger
        DrawHeadingTape(256, 58, 150, 3.4f, 1.3f);
        SetAdi(256, 274, 146, 1.3f);
        DrawAdi();
        DrawThrustTall(4, 106, 70, 314, 1.15f);
        DrawLoadTape(440, 128, 30, 262, 1.25f);
        DrawWarning(flash, 24, 432, 464, 40, 1.45f);
    }
    else
    {
        DrawHeadingTape(256, 46, 88, 2.6f, 1f);
        SetAdi(256, 196, 96, 1f);
        DrawAdi();
        DrawThrust();
        DrawLoadTape(414, 74, 28, 214, 1f);
        DrawWarning(flash, 56, 318, 400, 24, 1f);
        DrawGrid(scr, 6, 350, 162, 76, 7, 6, 1f);
    }
    Flush(s);
}

void Flush(IMyTextSurface s)
{
    var f = s.DrawFrame();
    f.AddRange(sp);
    f.Dispose();
}

void DrawHeader(bool flash, float s)
{
    Color c; string t;
    if (!enabled) { c = AMB; t = "LIM OFF"; }
    else if (ctrl == null || !hasGrav) { c = DIM; t = "LIM STBY"; }
    else if (correcting) { c = RED; t = "LIM ACTV"; }
    else { c = GRN; t = "LIM ARM"; }

    float bw = 140 * s, bh = 30 * s;
    if (enabled && correcting && flash) { Rect(8, 8, bw, bh, c); Txt(t, 8 + bw / 2, 8 + 4 * s, 0.65f * s, Color.Black, TC); }
    else { Box(8, 8, bw, bh, c, 2); Txt(t, 8 + bw / 2, 8 + 4 * s, 0.65f * s, c, TC); }

    Txt("LIFTGUARD", 256, 6 * s, 0.55f * s, GRN, TC);
    Txt("LIFT / ATT", 256, 24 * s, 0.42f * s, DIM, TC);
    Txt(hasGrav ? "G " + gMag.ToString("0.00") : "G ----", 504, 6 * s, 0.5f * s, GRN, TR);
    Txt(alt >= 0 ? "ALT " + FmtAlt(alt) : "ALT ----", 504, 25 * s, 0.42f * s, DIM, TR);
    Line(8, 46 * s, 504, 46 * s, 1, DIM);
}

// scrolling compass strip (cx = centre, y0 = top, half = half width, ppd = pixels per degree)
void DrawHeadingTape(float cx, float y0, float half, float ppd, float s)
{
    if (!hdgValid)
    {
        Txt(hasGrav ? "HDG ---" : "HDG  NO GRAV", cx, y0 + 8 * s, 0.42f * s, DIM, TC);
        return;
    }
    float bw = 23 * s;
    int start = (int)Math.Floor((heading - half / ppd) / 5) * 5;
    for (int d = start; d <= heading + half / ppd + 5; d += 5)
    {
        float x = cx + (float)((d - heading) * ppd);
        if (Math.Abs(x - cx) > half) continue;
        int dd = ((d % 360) + 360) % 360;
        bool major = dd % 10 == 0;
        Line(x, y0 + (major ? 22 : 26) * s, x, y0 + 32 * s, 2 * s, GRN);
        if (major && Math.Abs(x - cx) > bw + 5 * s) Txt(HdgLbl(dd), x, y0 + 5 * s, 0.36f * s, dd % 90 == 0 ? WHT : GRN, TC);
    }
    Line(cx - half - 4, y0 + 32 * s, cx + half + 4, y0 + 32 * s, 1, DIM);
    Rect(cx - bw, y0 + 3 * s, bw * 2, 18 * s, Color.Black);
    Box(cx - bw, y0 + 3 * s, bw * 2, 18 * s, WHT, 1);
    Txt(((int)Math.Round(heading) % 360).ToString("000"), cx, y0 + 4 * s, 0.42f * s, WHT, TC);
    Line(cx, y0 + 21 * s, cx, y0 + 34 * s, 2 * s, WHT);
}
string HdgLbl(int d)
{
    if (d == 0) return "N"; if (d == 90) return "E"; if (d == 180) return "S"; if (d == 270) return "W";
    return (d / 10).ToString("00");
}
string Card(double h)
{
    string[] c = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
    return c[((int)Math.Round(h / 45.0) % 8 + 8) % 8];
}

void DrawAdi()
{
    float sS = adiS, lw = 2 * sS;
    Vector2 C0 = new Vector2(adiX, adiY);
    Tex("CircleHollow", adiX, adiY, adiR * 2, adiR * 2, DIM);

    if (!hasGrav)
    {
        Txt("NO GRAV", adiX, adiY - 40 * sS, 0.7f * sS, AMB, TC);
        Txt("STANDBY", adiX, adiY + 20 * sS, 0.5f * sS, DIM, TC);
        DrawAircraft();
        return;
    }

    float pd = (float)(pitch * R2D), b = (float)bank;
    Vector2 h = new Vector2((float)Math.Cos(b), -(float)Math.Sin(b));   // along horizon
    Vector2 n = new Vector2((float)Math.Sin(b), (float)Math.Cos(b));    // screen "down" relative to horizon

    // pitch ladder
    for (int P = -90; P <= 90; P += 10)
    {
        float d = (pd - P) * pxDeg;
        if (Math.Abs(d) > adiR - 12 * sS) continue;
        Vector2 c = C0 + n * d;
        if (P == 0)
        {
            float half = (float)Math.Sqrt(adiR * adiR - d * d) - 4 * sS;
            LineV(c - h * half, c - h * 50 * sS, lw, GRN);
            LineV(c + h * 50 * sS, c + h * half, lw, GRN);
            continue;
        }
        float hl = 36 * sS, gap = 12 * sS;
        if (P > 0)
        {
            LineV(c + h * gap, c + h * hl, lw, GRN); LineV(c - h * gap, c - h * hl, lw, GRN);
            LineV(c + h * hl, c + h * hl + n * 6 * sS, lw, GRN); LineV(c - h * hl, c - h * hl + n * 6 * sS, lw, GRN);
        }
        else
        {
            for (int q = 0; q < 3; q++)
            {
                float a0 = gap + q * 9 * sS, a1 = a0 + 5 * sS;
                LineV(c + h * a0, c + h * a1, lw, GRN); LineV(c - h * a0, c - h * a1, lw, GRN);
            }
            LineV(c + h * 35 * sS, c + h * 35 * sS - n * 6 * sS, lw, GRN); LineV(c - h * 35 * sS, c - h * 35 * sS - n * 6 * sS, lw, GRN);
        }
        Vector2 lp = c + h * (hl + 12 * sS); Txt(Math.Abs(P).ToString(), lp.X, lp.Y - 7 * sS, 0.33f * sS, GRN, TC);
        lp = c - h * (hl + 12 * sS);         Txt(Math.Abs(P).ToString(), lp.X, lp.Y - 7 * sS, 0.33f * sS, GRN, TC);
    }

    // pitch limit lines
    LimLine(limUp * R2D, pd, h, n, C0, pitch > limUp);
    LimLine(-limDown * R2D, pd, h, n, C0, pitch < -limDown);

    // bank scale
    float rIn = adiR + 6 * sS;
    int[] ticks = { 0, 10, 20, 30, 45, 60, -10, -20, -30, -45, -60 };
    foreach (int t in ticks)
    {
        float a = t * (float)D2R, len = ((t % 30 == 0) ? 12 : 7) * sS;
        Vector2 dir = new Vector2((float)Math.Sin(a), -(float)Math.Cos(a));
        LineV(C0 + dir * rIn, C0 + dir * (rIn + len), lw, GRN);
    }
    BankLimit(limRight * R2D, 1, rIn, C0, bank > limRight);
    BankLimit(limLeft * R2D, -1, rIn, C0, bank < -limLeft);

    float bc = MathHelper.Clamp((float)(bank * R2D), -90, 90) * (float)D2R;
    Vector2 bd = new Vector2((float)Math.Sin(bc), -(float)Math.Cos(bc));
    Vector2 tp = C0 + bd * (rIn - 7 * sS);
    bool bankBad = bank > limRight || bank < -limLeft;
    Tex("Triangle", tp.X, tp.Y, 13 * sS, 11 * sS, bankBad ? RED : WHT, bc + (float)Math.PI);

    DrawAircraft();
}

void LimLine(double Pdeg, float pd, Vector2 h, Vector2 n, Vector2 C0, bool bad)
{
    float sS = adiS;
    float d = (float)((pd - Pdeg) * pxDeg);
    if (Math.Abs(d) > adiR - 6 * sS) return;
    Vector2 c = C0 + n * d;
    float chord = (float)Math.Sqrt(adiR * adiR - d * d) - 6 * sS;
    float half = Math.Min(64 * sS, chord);
    Color col = bad ? RED : AMB;
    for (float x = -half; x < half; x += 12 * sS) LineV(c + h * x, c + h * Math.Min(x + 7 * sS, half), 3 * sS, col);
    Vector2 lp = c + h * (half - 8 * sS) - n * 16 * sS;
    Txt("LIM", lp.X, lp.Y, 0.3f * sS, col, TC);
}

void BankLimit(double Ldeg, int side, float rIn, Vector2 C0, bool bad)
{
    if (Ldeg > 90) return;
    float sS = adiS;
    Color col = bad ? RED : AMB;
    for (double a = Ldeg + 5; a <= 90; a += 5)
    {
        float r = (float)(side * a * D2R);
        Vector2 dir = new Vector2((float)Math.Sin(r), -(float)Math.Cos(r));
        LineV(C0 + dir * (rIn + 1 * sS), C0 + dir * (rIn + 5 * sS), 2 * sS, col);
    }
    float rl = (float)(side * Ldeg * D2R);
    Vector2 dl = new Vector2((float)Math.Sin(rl), -(float)Math.Cos(rl));
    LineV(C0 + dl * (rIn - 2 * sS), C0 + dl * (rIn + 18 * sS), 3 * sS, col);
}

void DrawAircraft()
{
    float x = adiX, y = adiY, sS = adiS, t = 3 * sS;
    Line(x - 42 * sS, y, x - 16 * sS, y, t, WHT);
    Line(x - 16 * sS, y, x - 8 * sS, y + 9 * sS, t, WHT);
    Line(x - 8 * sS, y + 9 * sS, x, y, t, WHT);
    Line(x, y, x + 8 * sS, y + 9 * sS, t, WHT);
    Line(x + 8 * sS, y + 9 * sS, x + 16 * sS, y, t, WHT);
    Line(x + 16 * sS, y, x + 42 * sS, y, t, WHT);
}

void DrawThrust()
{
    Bracket(8, 60, 124, 246, DIM);
    Txt("LIFT THR", 70, 66, 0.45f, GRN, TC);
    for (int i = 0; i < 4; i++)
    {
        float y = 92 + i * 38;
        string val; Color col;
        ThrustVal(i, out val, out col);
        Txt(TNAME[i], 14, y, 0.42f, col, TL);
        Txt(val, 126, y, 0.42f, col, TR);
        if (typeCount[i] > 0)
            Txt("x" + typeCount[i] + " EFF " + (typeEff[i] / typeCount[i] * 100).ToString("0") + "%", 126, y + 16, 0.32f, DIM, TR);
    }
    Line(14, 248, 126, 248, 1, DIM);
    Txt("TOTAL", 14, 253, 0.4f, GRN, TL);
    Txt(FmtN(Tu), 126, 253, 0.4f, GRN, TR);
    double tw; Color twc; TwVal(out tw, out twc);
    Txt("T/W", 14, 276, 0.4f, twc, TL);
    Txt(hasGrav ? tw.ToString("0.00") : "--", 126, 276, 0.4f, twc, TR);
}

// narrow, tall thrust column for [TILT3] (name on one line, value under it)
void DrawThrustTall(float x, float y, float w, float h, float s)
{
    Bracket(x, y, w, h, DIM);
    Txt("LIFT", x + w / 2, y + 4 * s, 0.42f * s, GRN, TC);
    float yy = y + 26 * s, r = x + w - 5, l = x + 6;
    for (int i = 0; i < 4; i++)
    {
        string val; Color col;
        ThrustVal(i, out val, out col);
        Txt(TNAME[i], l, yy, 0.36f * s, col, TL);
        Txt(Fit(val, 0.44f * s, w - 10), r, yy + 14 * s, 0.44f * s, col, TR);
        if (typeCount[i] > 0)
            Txt(Fit("x" + typeCount[i] + " " + (typeEff[i] / typeCount[i] * 100).ToString("0") + "%", 0.3f * s, w - 10),
                r, yy + 30 * s, 0.3f * s, DIM, TR);
        yy += 40 * s;
    }
    Line(l, yy, r, yy, 1, DIM);
    yy += 4 * s;
    Txt("TOTAL", l, yy, 0.36f * s, GRN, TL);
    Txt(Fit(FmtN(Tu), 0.44f * s, w - 10), r, yy + 14 * s, 0.44f * s, GRN, TR);
    yy += 34 * s;
    double tw; Color twc; TwVal(out tw, out twc);
    Txt("T/W", l, yy, 0.36f * s, twc, TL);
    Txt(hasGrav ? tw.ToString("0.00") : "--", r, yy + 14 * s, 0.44f * s, twc, TR);
}

void ThrustVal(int i, out string val, out Color col)
{
    if (typeCount[i] == 0) { val = "--"; col = DIM; }
    else if (!Included(i)) { val = "OFF"; col = AMB; }
    else { val = FmtN(typeUp[i]); col = GRN; }
}
void TwVal(out double tw, out Color c)
{
    tw = (hasGrav && mass > 0) ? Tu / (mass * gMag) : 0;
    c = !hasGrav ? DIM : tw < 1 ? RED : tw < 1 + LIFT_RESERVE ? AMB : GRN;
}

void DrawLoadTape(float tx, float ty, float tw, float th, float s)
{
    Txt("LOAD", tx + tw / 2, ty - 20 * s, 0.4f * s, GRN, TC);
    Box(tx, ty, tw, th, DIM, 2);
    if (!hasGrav) { Txt("--", tx + tw / 2, ty + th + 6 * s, 0.5f * s, DIM, TC); return; }
    double lf = Math.Min(loadFrac, 1.25);
    float fh = (float)(lf / 1.25 * th);
    Color lc = LoadCol();
    if (fh > 4) Rect(tx + 4 * s, ty + th - fh, tw - 8 * s, fh - 3, lc);
    float y100 = ty + th - th / 1.25f, y80 = ty + th - 0.8f * th / 1.25f;
    Line(tx - 6 * s, y100, tx + tw + 6 * s, y100, 2, RED);
    Txt("100", tx + tw + 8 * s, y100 - 7 * s, 0.32f * s, RED, TL);
    Line(tx - 4 * s, y80, tx + tw + 4 * s, y80, 1, AMB);
    Txt("80", tx + tw + 8 * s, y80 - 7 * s, 0.32f * s, AMB, TL);
    Txt(Pct(loadFrac), tx + tw / 2, ty + th + 6 * s, 0.5f * s, lc, TC);
}

void DrawWarning(bool flash, float x, float y, float w, float h, float s)
{
    string m; Color c; bool fl = false;
    if (!hasGrav) { m = "NO GRAVITY - STANDBY"; c = DIM; }
    else if (overweight) { m = "OVERWEIGHT - CANNOT HOVER"; c = RED; fl = true; }
    else if (drillsCut) { m = "DRILLS CUT - RSV " + Math.Max(0, reservePct).ToString("0") + "%"; c = RED; fl = true; }
    else if (enabled && correcting && combinedLow) { m = "LIFT LOW - LEVELING"; c = RED; fl = true; }
    else if (enabled && correcting) { m = "TILT LIMIT - GYRO OVRD"; c = RED; fl = true; }
    else if (lowMargin) { m = "LIFT RESERVE LOW"; c = AMB; }
    else if (!enabled) { m = "LIMITER DISENGAGED"; c = AMB; }
    else { m = "LIFT NORMAL"; c = DIM; }

    float ty = y + (h - 18 * s) / 2, sz = 0.55f * s;
    m = Fit(m, sz, w - 8);
    if (fl && flash) { Rect(x, y, w, h, c); Txt(m, x + w / 2, ty, sz, Color.Black, TC); }
    else { Box(x, y, w, h, c, 1); Txt(m, x + w / 2, ty, sz, c, TC); }
}

// ============================ DATA BOXES =============================
// Every option the LCD Custom Data can use.
static readonly string[] OPT = { "Mass", "Max Lift Mass", "Load", "Tilt", "Pitch", "Bank",
    "Lift Reserve", "T/W", "Up Thrust", "Gravity", "Altitude", "Speed", "Vertical Speed",
    "Battery", "Battery Output", "Power Use", "Hydrogen", "Oxygen", "Cargo", "Drills",
    "Limiter", "Storage", "Heading", "Stopping Distance" };
const int OPT_STORAGE = 21, OPT_HEADING = 22, OPT_STOP = 23;
// default layout for the HUD ([TILT]): the original six boxes
static readonly int[] HUD_DEF = { 0, 1, 2, 3, 4, 5 };
// default layout for box-only screens ([TILT2] uses all 18, [TILT2B] the first 10)
static readonly int[] GRID_DEF = { 0, 1, 2, 3, 4, 5, 6, 7, 22, 11, 12, 23, 10, 13, 14, 16, 18, 20 };

class LcdCfg
{
    public IMyTextSurface S;
    public IMyTerminalBlock B;
    public int Idx;                                    // screen number inside the block
    public int Layout, Cols, Rows;                     // 0 = HUD 3x2, 1 = 3x6, 2 = 2x5, 3 = big HUD (none)
    public int[] Slot;                                 // option index per slot (-1 = empty)
    public int[] Span;                                 // rows covered (0 = covered by box above)
    public List<string> Filter = new List<string>();   // storage item filter
    public LcdCfg(IMyTextSurface s, IMyTerminalBlock b, int layout, int idx)
    {
        S = s; B = b; Layout = layout; Idx = idx;
        Cols = layout == 2 ? 2 : 3;
        Rows = layout == 0 ? 2 : layout == 1 ? 6 : layout == 2 ? 5 : 0;
        Slot = new int[Cols * Rows];
        Span = new int[Cols * Rows];
    }
}
// one block (LCD panel or cockpit) and every tagged screen on it
class LcdBlock
{
    public IMyTerminalBlock B;
    public List<LcdCfg> Scr = new List<LcdCfg>();
    public string Cd;                                  // custom data last handled
}
List<LcdCfg> screens = new List<LcdCfg>();
List<LcdBlock> lcdBlocks = new List<LcdBlock>();
IMyTextSurface cur;
StringBuilder mb = new StringBuilder();

string LayoutName(LcdCfg scr)
{
    string t = "[" + LCD_TAG;
    switch (scr.Layout)
    {
        case 1: return t + "2]  data boxes, 3 wide x 6 tall";
        case 2: return t + "2B]  big data boxes, 2 wide x 5 tall";
        case 3: return t + "3]  big HUD - no data boxes";
        default: return t + "]  HUD with 6 data boxes";
    }
}

const string HOW_TO =
"; Type a slot number after =] to show that item.\n" +
"; Leave it blank to hide it. Empty slots show their number.\n" +
"; Storage can join 2 or more slots stacked on top of each\n" +
"; other in one column (no gaps) into one tall list, and can\n" +
"; show only the items you name after the slots:\n";

// instructions for a block with only one tagged screen
string SingleHeader(LcdCfg scr)
{
    var sb = new StringBuilder();
    sb.Append("; ========== LIFTGUARD - DATA BOXES ==========\n");
    sb.Append("; This screen: ").Append(LayoutName(scr)).Append('\n');
    if (scr.Layout == 3) return sb.Append("; Nothing to set up on this screen.\n").ToString();
    sb.Append(HOW_TO);
    StorageExample(sb, scr);
    sb.Append("; Slot numbers on this screen:\n");
    SlotMap(sb, scr);
    sb.Append("; ===============================================\n");
    return sb.ToString();
}

// instructions at the top of a block with several tagged screens
string MultiHeader()
{
    return
"; ========== LIFTGUARD - DATA BOXES ==========\n" +
"; This block has more than one tagged screen, so each\n" +
"; screen has its own section below, starting with\n" +
"; [Screen n]  (n = the screen's number in the block's\n" +
"; screen list, 0 = the first one). Settings only affect\n" +
"; the screen whose section they are in.\n" +
HOW_TO +
";    [Storage=]2,5\n" +
";    [Storage=]2,5 iron stone\n" +
"; Slot numbers and examples for each screen are\n" +
"; listed at the top of its section.\n" +
"; ===============================================\n";
}

// instructions at the top of one screen's section
string SectionHeader(LcdCfg scr)
{
    var sb = new StringBuilder();
    sb.Append("; ---- ").Append(LayoutName(scr)).Append(" ----\n");
    if (scr.Layout == 3) return sb.ToString();
    sb.Append("; Slot numbers:\n");
    SlotMap(sb, scr);
    StorageExample(sb, scr);
    return sb.ToString();
}

void SlotMap(StringBuilder sb, LcdCfg scr)
{
    for (int r = 0; r < scr.Rows; r++)
    {
        sb.Append(";  ");
        for (int c = 0; c < scr.Cols; c++) sb.Append((r * scr.Cols + c + 1).ToString().PadLeft(4));
        sb.Append('\n');
    }
}
void StorageExample(StringBuilder sb, LcdCfg scr)
{
    if (scr.Layout == 3) return;
    string ex = "2," + (2 + scr.Cols);
    sb.Append(";    [Storage=]").Append(ex).Append("   (joins ").Append(ex.Replace(",", " + ")).Append(")\n");
    if (scr.Rows > 2)
    {
        // a whole column, e.g. 3,6,9,12,15,18
        var col = new StringBuilder();
        for (int r = 0; r < scr.Rows; r++) col.Append(r > 0 ? "," : "").Append(r * scr.Cols + scr.Cols);
        sb.Append(";    [Storage=]").Append(col).Append("   (the whole right column)\n");
    }
    sb.Append(";    [Storage=]").Append(ex).Append(" iron stone\n");
}

void ConfigBlock(LcdBlock g)
{
    string cd = g.B.CustomData ?? "";
    if (cd == g.Cd) return;
    string res = (g.Scr.Count == 1 && !HasSections(cd)) ? ConfigSingle(g.Scr[0], cd) : ConfigMulti(g, cd);
    if (res != cd) g.B.CustomData = res;
    g.Cd = res;
}

string ConfigSingle(LcdCfg scr, string cd)
{
    bool changed = false;
    string r = ScreenText(scr, cd, true, ref changed);
    return changed ? r : cd;
}

// splits the custom data into [Screen n] sections, fills in what's missing
string ConfigMulti(LcdBlock g, string cd)
{
    bool hdr = HasSections(cd), changed = !hdr;
    var pre = new StringBuilder();
    var secs = new Dictionary<int, string>();
    var order = new List<int>();
    var curSec = new StringBuilder();
    // old single-screen settings go to the [TILT] HUD screen if there is one, else the first screen
    LcdCfg old = g.Scr[0];
    foreach (var o in g.Scr) if (o.Layout == 0) { old = o; break; }
    int curN = hdr ? -1 : old.Idx;

    foreach (var line in cd.Split('\n'))
    {
        int n;
        if (IsSecHeader(line, out n)) { AddSec(secs, order, curN, curSec.ToString()); curN = n; curSec.Clear(); continue; }
        bool comment = line.TrimStart().StartsWith(";");
        if (curN < 0) { if (!comment && line.Trim().Length > 0) pre.Append(line.TrimEnd()).Append('\n'); }
        else if (hdr || !comment) curSec.Append(line.TrimEnd()).Append('\n');
    }
    AddSec(secs, order, curN, curSec.ToString());

    foreach (var scr in g.Scr)
    {
        string t;
        if (!secs.TryGetValue(scr.Idx, out t)) { t = ""; order.Add(scr.Idx); changed = true; }
        else if (!hdr && scr == old && t.Trim().Length > 0) t = SectionHeader(scr) + t;   // moved old settings
        secs[scr.Idx] = ScreenText(scr, t, false, ref changed);
    }
    if (!changed) return cd;

    order.Sort();
    var sb = new StringBuilder(MultiHeader());
    if (pre.Length > 0) sb.Append(pre);
    foreach (int n in order)
        sb.Append("\n[Screen ").Append(n).Append("]\n").Append(secs[n].Trim()).Append('\n');
    string res = sb.ToString();
    // parse the final text so every screen matches what was written
    foreach (var scr in g.Scr) { bool x = false; ScreenText(scr, SectionOf(res, scr.Idx), false, ref x); }
    return res;
}

void AddSec(Dictionary<int, string> secs, List<int> order, int n, string text)
{
    if (n < 0) return;
    string old;
    if (secs.TryGetValue(n, out old)) secs[n] = old + text;
    else { secs[n] = text; order.Add(n); }
}

string SectionOf(string cd, int want)
{
    var sb = new StringBuilder();
    int curN = -1;
    foreach (var line in cd.Split('\n'))
    {
        int n;
        if (IsSecHeader(line, out n)) { curN = n; continue; }
        if (curN == want) sb.Append(line).Append('\n');
    }
    return sb.ToString();
}

bool HasSections(string cd)
{
    int n;
    foreach (var line in cd.Split('\n')) if (IsSecHeader(line, out n)) return true;
    return false;
}

// a line like  [Screen 1]
bool IsSecHeader(string line, out int n)
{
    n = -1;
    string l = line.Trim();
    if (!l.StartsWith("[Screen", StringComparison.OrdinalIgnoreCase) || !l.EndsWith("]") || l.Contains("=]")) return false;
    return int.TryParse(l.Substring(7, l.Length - 8).Trim(), out n) && n >= 0;
}

// parses one screen's settings and adds any missing options; returns the (maybe) new text
string ScreenText(LcdCfg scr, string text, bool single, ref bool changed)
{
    if (scr.Layout == 3)
    {
        if (text.Trim().Length > 0) return text;
        changed = true;
        return single ? SingleHeader(scr) : SectionHeader(scr);
    }
    bool[] found = ParseCd(scr, text);
    bool any = false, missing = false;
    foreach (bool f in found) { if (f) any = true; else missing = true; }
    if (!missing) return text;
    changed = true;

    int n = scr.Cols * scr.Rows;
    int[] def = scr.Layout == 0 ? HUD_DEF : GRID_DEF;
    var sb = new StringBuilder();
    if (text.Trim().Length > 0) sb.Append(text.TrimEnd()).Append('\n');
    if (!any) sb.Append(single ? SingleHeader(scr) : SectionHeader(scr));
    for (int i = 0; i < OPT.Length; i++)
    {
        if (found[i]) continue;
        string slot = "";
        if (!any) for (int j = 0; j < def.Length && j < n; j++) if (def[j] == i) slot = (j + 1).ToString();
        sb.Append('[').Append(OPT[i]).Append("=]").Append(slot).Append('\n');
    }
    string r = sb.ToString();
    ParseCd(scr, r);
    return r;
}

bool[] ParseCd(LcdCfg scr, string cd)
{
    var found = new bool[OPT.Length];
    int n = scr.Cols * scr.Rows;
    for (int i = 0; i < n; i++) { scr.Slot[i] = -1; scr.Span[i] = 1; }
    scr.Filter.Clear();

    foreach (var raw in cd.Split('\n'))
    {
        string l = raw.Trim();
        if (!l.StartsWith("[")) continue;
        int e = l.IndexOf("=]");
        if (e < 1) continue;
        int oi = OptIndex(l.Substring(1, e - 1));
        if (oi < 0) continue;
        found[oi] = true;

        // accepts  2,5 iron   or   {2,5 iron}
        string rest = l.Substring(e + 2).Replace('{', ' ').Replace('}', ' ');
        var slots = new List<int>();
        bool words = false;
        foreach (var tok in rest.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            int v;
            if (!words && int.TryParse(tok, out v)) { if (v >= 1 && v <= n && !slots.Contains(v)) slots.Add(v); }
            else { words = true; if (oi == OPT_STORAGE) scr.Filter.Add(tok.ToUpper()); }
        }

        if (oi == OPT_STORAGE && slots.Count >= 2 && JoinStack(scr, slots, oi)) continue;
        foreach (int sl in slots) if (scr.Slot[sl - 1] < 0) scr.Slot[sl - 1] = oi;
    }
    return found;
}

// joins slots that sit directly on top of each other in one column
bool JoinStack(LcdCfg scr, List<int> slots, int oi)
{
    slots.Sort();
    int col = (slots[0] - 1) % scr.Cols, row0 = (slots[0] - 1) / scr.Cols;
    for (int i = 0; i < slots.Count; i++)
    {
        int s = slots[i] - 1;
        if (s % scr.Cols != col || s / scr.Cols != row0 + i || scr.Slot[s] >= 0) return false;
    }
    for (int i = 0; i < slots.Count; i++) { scr.Slot[slots[i] - 1] = oi; scr.Span[slots[i] - 1] = 0; }
    scr.Span[slots[0] - 1] = slots.Count;
    return true;
}

int OptIndex(string n)
{
    n = n.Trim();
    for (int i = 0; i < OPT.Length; i++)
        if (string.Equals(OPT[i], n, StringComparison.OrdinalIgnoreCase)) return i;
    return -1;
}

// ---- ship info (batteries, tanks, cargo ...) refreshed once a second ----
void UpdateInfo()
{
    batStored = batMax = batOut = batOutMax = 0;
    foreach (var b in bats)
    {
        if (b.Closed || !b.IsFunctional) continue;
        batStored += b.CurrentStoredPower; batMax += b.MaxStoredPower;
        if (b.Enabled) { batOut += b.CurrentOutput; batOutMax += b.MaxOutput; }
    }
    pwrOut = pwrMax = 0;
    foreach (var pp in producers)
    {
        if (pp.Closed || !pp.IsWorking) continue;
        pwrOut += pp.CurrentOutput; pwrMax += pp.MaxOutput;
    }
    h2Fill = h2Cap = o2Fill = o2Cap = 0; h2Count = o2Count = 0;
    foreach (var t in tanks)
    {
        if (t.Closed || !t.IsFunctional) continue;
        if (t.BlockDefinition.SubtypeId.IndexOf("Hydrogen", StringComparison.OrdinalIgnoreCase) >= 0)
        { h2Fill += t.FilledRatio * t.Capacity; h2Cap += t.Capacity; h2Count++; }
        else
        { o2Fill += t.FilledRatio * t.Capacity; o2Cap += t.Capacity; o2Count++; }
    }
    drillsOn = 0;
    foreach (var d in drills) if (!d.Closed && d.Enabled) drillsOn++;

    cargoUsed = cargoMax = 0;
    itemVol.Clear();
    foreach (var c in cargos)
    {
        if (c.Closed) continue;
        var inv = c.GetInventory(0);
        if (inv == null) continue;
        cargoMax += (double)inv.MaxVolume;
        cargoUsed += (double)inv.CurrentVolume;
        invItems.Clear();
        inv.GetItems(invItems);
        foreach (var it in invItems)
        {
            string n = ItemName(it.Type);
            double v = (double)it.Amount * it.Type.GetItemInfo().Volume, o;
            itemVol.TryGetValue(n, out o);
            itemVol[n] = o + v;
        }
    }
    storageList.Clear();
    foreach (var kv in itemVol) storageList.Add(kv);
    storageList.Sort((a, b) => b.Value.CompareTo(a.Value));
}

string ItemName(MyItemType t)
{
    string sub = t.SubtypeId, id = t.TypeId;
    if (id.EndsWith("_Ore")) return sub.ToUpper();
    if (id.EndsWith("_Ingot")) return sub == "Stone" ? "GRAVEL" : sub.ToUpper() + " INGOT";
    var sb = new StringBuilder();
    for (int i = 0; i < sub.Length; i++)
    {
        if (i > 0 && char.IsUpper(sub[i]) && char.IsLower(sub[i - 1])) sb.Append(' ');
        sb.Append(char.ToUpper(sub[i]));
    }
    return sb.ToString();
}

// ---- drawing a grid of boxes (k = text scale, 1 = HUD size) ----
void DrawGrid(LcdCfg scr, float x0, float y0, float cw, float ch, float gx, float gy, float k)
{
    int n = scr.Cols * scr.Rows;
    for (int i = 0; i < n; i++)
    {
        if (scr.Span[i] == 0) continue;                 // covered by the box above
        float x = x0 + (i % scr.Cols) * (cw + gx), y = y0 + (i / scr.Cols) * (ch + gy);
        float h = scr.Span[i] * ch + (scr.Span[i] - 1) * gy;
        int o = scr.Slot[i];
        if (o < 0)
        {
            Bracket(x, y, cw, h, DIM);
            Txt((i + 1).ToString(), x + cw / 2, y + h / 2 - 22 * k, 1.2f * k, DIM, TC);
            continue;
        }
        if (o == OPT_STORAGE) { DrawStorage(scr, x, y, cw, h, k); continue; }
        string label, val, sub; Color col;
        ItemInfo(o, out label, out val, out col, out sub);
        DataBox(x, y, cw, h, k, label, val, col, sub);
    }
}

void ItemInfo(int k, out string L, out string V, out Color C, out string S)
{
    bool g = hasGrav;
    L = OPT[k].ToUpper(); V = "--"; C = DIM; S = "";
    double f;
    double maxTilt = Math.Min(Math.Min(limUp, limDown), Math.Min(limLeft, limRight));
    switch (k)
    {
        case 0: V = FmtMass(mass); C = GRN; S = "CURRENT"; break;
        case 1: if (g) { V = FmtMass(maxMass); C = GRN; S = "AT " + gMag.ToString("0.00") + " m/s2"; } break;
        case 2:
            if (g)
            {
                V = Pct(loadFrac); C = LoadCol();
                S = "RSV " + Math.Max(0, reservePct).ToString("0") + "%" + (DRILL_CUTOFF_ENABLED ? " CUT " + DRILL_CUTOFF_RESERVE_PCT.ToString("0") + "%" : "");
            }
            break;
        case 3: if (g) { V = Deg(tilt); C = AngCol(tilt, maxTilt); S = "MAX " + Deg(maxTilt); } break;
        case 4:
            if (g)
            {
                V = (pitch >= 0 ? "+" : "-") + Deg(Math.Abs(pitch));
                C = AngCol(Math.Abs(pitch), pitch >= 0 ? limUp : limDown);
                S = "DN " + Deg(limDown) + " UP " + Deg(limUp);
            }
            break;
        case 5:
            if (g)
            {
                V = (bank >= 0 ? "R" : "L") + Deg(Math.Abs(bank));
                C = AngCol(Math.Abs(bank), bank >= 0 ? limRight : limLeft);
                S = "L " + Deg(limLeft) + "  R " + Deg(limRight);
            }
            break;
        case 6:
            if (g)
            {
                V = Math.Max(0, reservePct).ToString("0") + "%";
                C = (reservePct <= 0 || (DRILL_CUTOFF_ENABLED && reservePct <= DRILL_CUTOFF_RESERVE_PCT)) ? RED : reservePct < 25 ? AMB : GRN;
                S = DRILL_CUTOFF_ENABLED ? "DRILL CUT " + DRILL_CUTOFF_RESERVE_PCT.ToString("0") + "%" : "SPARE UP THRUST";
            }
            break;
        case 7:
            if (g && mass > 0)
            {
                f = Tu / (mass * gMag);
                V = f.ToString("0.00"); C = f < 1 ? RED : f < 1 + LIFT_RESERVE ? AMB : GRN; S = "THRUST/WEIGHT";
            }
            break;
        case 8: V = FmtN(Tu); C = GRN; S = g ? "NEED " + FmtN(mass * gMag) : "UP THRUST"; break;
        case 9: if (g) { V = (gMag / 9.81).ToString("0.00") + " g"; C = GRN; S = gMag.ToString("0.00") + " m/s2"; } break;
        case 10: if (alt >= 0) { V = FmtAlt(alt); C = GRN; S = "ABOVE SURFACE"; } break;
        case 11: V = speed.ToString("0.0"); C = GRN; S = "m/s  " + (speed * 3.6).ToString("0") + " km/h"; break;
        case 12:
            if (g)
            {
                V = (vSpeed >= 0 ? "+" : "") + vSpeed.ToString("0.0");
                C = vSpeed < -10 ? RED : vSpeed < -5 ? AMB : GRN;
                S = vSpeed >= 0 ? "m/s CLIMB" : "m/s SINK";
            }
            break;
        case 13:
            if (batMax > 0)
            {
                f = batStored / batMax; V = Pct(f); C = f < 0.2 ? RED : f < 0.4 ? AMB : GRN;
                S = batStored.ToString("0.0") + "/" + batMax.ToString("0.0") + " MWh";
            }
            else S = "NO BATTERIES";
            break;
        case 14:
            if (batOutMax > 0)
            {
                f = batOut / batOutMax; V = Pct(f); C = f > 0.9 ? RED : f > 0.7 ? AMB : GRN;
                S = batOut.ToString("0.00") + "/" + batOutMax.ToString("0.0") + " MW";
            }
            else S = "NO BATTERIES";
            break;
        case 15:
            if (pwrMax > 0)
            {
                f = pwrOut / pwrMax; V = Pct(f); C = f > 0.9 ? RED : f > 0.7 ? AMB : GRN;
                S = pwrOut.ToString("0.00") + "/" + pwrMax.ToString("0.0") + " MW";
            }
            else S = "NO POWER";
            break;
        case 16:
            if (h2Cap > 0) { f = h2Fill / h2Cap; V = Pct(f); C = f < 0.2 ? RED : f < 0.4 ? AMB : GRN; S = h2Count + " TANKS"; }
            else S = "NO TANKS";
            break;
        case 17:
            if (o2Cap > 0) { f = o2Fill / o2Cap; V = Pct(f); C = f < 0.2 ? RED : f < 0.4 ? AMB : GRN; S = o2Count + " TANKS"; }
            else S = "NO TANKS";
            break;
        case 18:
            if (cargoMax > 0)
            {
                f = cargoUsed / cargoMax; V = Pct(f); C = f > 0.95 ? RED : f > 0.8 ? AMB : GRN;
                S = cargoUsed.ToString("0.0") + "/" + cargoMax.ToString("0.0") + " kL";
            }
            else S = "NO CARGO";
            break;
        case 19:
            if (drills.Count > 0)
            {
                V = drillsOn + "/" + drills.Count; C = drillsCut ? RED : GRN;
                S = drillsCut ? "CUT - LOW LIFT" : "ON / TOTAL";
            }
            else S = "NO DRILLS";
            break;
        case 20:
            if (!enabled) { V = "OFF"; C = AMB; }
            else if (!hasGrav) { V = "STBY"; C = DIM; }
            else if (correcting) { V = "ACTIVE"; C = RED; }
            else { V = "ARMED"; C = GRN; }
            S = "RUN: toggle";
            break;
        case OPT_HEADING:
            if (hdgValid)
            {
                V = ((int)Math.Round(heading) % 360).ToString("000") + "°"; C = GRN;
                S = Card(heading) + (northGpsSet ? "  N=GPS " + FmtDist(northDist) : "");
            }
            else S = !g ? "NO GRAVITY" : northGpsSet ? "AT NORTH GPS" : "AT POLE";
            break;
        case OPT_STOP:
            if (ctrl == null) break;
            if (speed < 0.1) { V = "0 m"; C = GRN; S = "STOPPED"; }
            else if (!stopOk) { V = "---"; C = RED; S = "CAN'T STOP"; }
            else
            {
                V = FmtDist(stopDist);
                C = stopHitsGround ? RED : GRN;
                S = stopHitsGround ? "HITS GROUND" : "IN " + stopTime.ToString("0.0") + " s";
            }
            if (!dampOn && speed >= 0.1) { C = AMB; S = "DAMPENERS OFF"; }
            break;
    }
}

void DataBox(float x, float y, float w, float h, float k, string label, string val, Color vc, string sub)
{
    Bracket(x, y, w, h, DIM);
    float cy = y + (h - 76 * k) / 2;                    // centre the content in tall boxes
    Txt(Fit(label, 0.38f * k, w - 16 * k), x + 8 * k, y + 4 * k, 0.38f * k, DIM, TL);
    Txt(Fit(val, 0.8f * k, w - 8 * k), x + w / 2, cy + 22 * k, 0.8f * k, vc, TC);
    if (sub != "") Txt(Fit(sub, 0.35f * k, w - 8 * k), x + w / 2, y + h - 20 * k, 0.35f * k, DIM, TC);
}

void DrawStorage(LcdCfg scr, float x, float y, float w, float h, float k)
{
    Bracket(x, y, w, h, DIM);
    Txt(scr.Filter.Count > 0 ? "STORAGE (F)" : "STORAGE", x + 8 * k, y + 4 * k, 0.38f * k, DIM, TL);
    if (cargoMax <= 0) { Txt("NO CARGO", x + w / 2, y + 26 * k, 0.6f * k, DIM, TC); return; }

    double tf = cargoUsed / cargoMax;
    Txt(Pct(tf), x + w - 8 * k, y + 4 * k, 0.38f * k, tf > 0.95 ? RED : tf > 0.8 ? AMB : DIM, TR);

    float sz = STORAGE_TEXT_SIZE * k, rowH = TextH(sz), top = y + 20 * k, bottom = y + h - 3;
    int shown = 0;
    foreach (var kv in storageList)
    {
        if (scr.Filter.Count > 0 && !Match(kv.Key, scr.Filter)) continue;
        float ry = top + shown * rowH;
        if (ry + rowH > bottom) break;                    // doesn't fit - leave it off
        double pc = kv.Value / cargoMax * 100;
        string pct = pc < 1 ? "<1%" : pc.ToString("0") + "%";
        string name = Fit(kv.Key, sz, w - 16 * k - TextW(pct, sz) - 6 * k);
        Txt(name, x + 8 * k, ry, sz, GRN, TL);
        Txt(pct, x + w - 8 * k, ry, sz, GRN, TR);
        shown++;
    }
    if (shown == 0) Txt("EMPTY", x + w / 2, y + 26 * k, 0.6f * k, DIM, TC);
}

bool Match(string name, List<string> filter)
{
    foreach (var w in filter) if (name.Contains(w)) return true;
    return false;
}

// text measuring in the 512 design space
float TextW(string t, float size)
{
    mb.Clear().Append(t);
    return cur.MeasureStringInPixels(mb, "Monospace", Math.Max(size, MIN_TEXT_SIZE) * sc).X / sc;
}
float TextH(float size)
{
    mb.Clear().Append("0");
    return cur.MeasureStringInPixels(mb, "Monospace", Math.Max(size, MIN_TEXT_SIZE) * sc).Y / sc;
}
string Fit(string t, float size, float w)
{
    while (t.Length > 1 && TextW(t, size) > w) t = t.Substring(0, t.Length - 1).TrimEnd();
    return t;
}

Color LoadCol() { return loadFrac < 0.8 ? GRN : loadFrac < 1.0 ? AMB : RED; }
Color AngCol(double a, double lim) { return a > lim ? RED : a > lim * 0.85 ? AMB : GRN; }

// ---- drawing primitives (512 design space, scaled to the screen) ----
Vector2 P(float x, float y)
{
    Vector2 v = org + new Vector2(x, y) * sc;
    if (PIXEL_SNAP) { v.X = (float)Math.Round(v.X); v.Y = (float)Math.Round(v.Y); }
    return v;
}

void Rect(float x, float y, float w, float h, Color c)
{
    sp.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", P(x + w / 2, y + h / 2), new Vector2(w, h) * sc, c, null, TC, 0));
}
void Tex(string tex, float x, float y, float w, float h, Color c, float rot = 0)
{
    sp.Add(new MySprite(SpriteType.TEXTURE, tex, P(x, y), new Vector2(w, h) * sc, c, null, TC, rot));
}
void Line(float x1, float y1, float x2, float y2, float t, Color c)
{
    float dx = x2 - x1, dy = y2 - y1, len = (float)Math.Sqrt(dx * dx + dy * dy);
    if (len < 0.5f) return;
    float th = Math.Max(2f, (float)Math.Round(t * sc));   // never thinner than 2 real pixels
    sp.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", P((x1 + x2) / 2, (y1 + y2) / 2),
        new Vector2(len * sc, th), c, null, TC, (float)Math.Atan2(dy, dx)));
}
void LineV(Vector2 a, Vector2 b, float t, Color c) { Line(a.X, a.Y, b.X, b.Y, t, c); }
void Box(float x, float y, float w, float h, Color c, float t)
{
    Line(x, y, x + w, y, t, c); Line(x, y + h, x + w, y + h, t, c);
    Line(x, y, x, y + h, t, c); Line(x + w, y, x + w, y + h, t, c);
}
void Bracket(float x, float y, float w, float h, Color c)
{
    const float L = 12, t = 2;
    Line(x, y, x + L, y, t, c); Line(x, y, x, y + L, t, c);
    Line(x + w, y, x + w - L, y, t, c); Line(x + w, y, x + w, y + L, t, c);
    Line(x, y + h, x + L, y + h, t, c); Line(x, y + h, x, y + h - L, t, c);
    Line(x + w, y + h, x + w - L, y + h, t, c); Line(x + w, y + h, x + w, y + h - L, t, c);
}
void Txt(string s, float x, float y, float size, Color c, TextAlignment a)
{
    var t = MySprite.CreateText(s, "Monospace", c, Math.Max(size, MIN_TEXT_SIZE) * sc, a);
    t.Position = P(x, y);
    sp.Add(t);
}

// ---- formatting ----
string FmtMass(double kg)
{
    if (kg >= 1e6) return (kg / 1e6).ToString("0.00") + " kt";
    if (kg >= 1e4) return (kg / 1e3).ToString("0.0") + " t";
    if (kg >= 1e3) return (kg / 1e3).ToString("0.00") + " t";
    return kg.ToString("0") + " kg";
}
string FmtN(double n) { return n >= 1e6 ? (n / 1e6).ToString("0.00") + "MN" : (n / 1e3).ToString("0") + "kN"; }
string FmtAlt(double m) { return m >= 10000 ? (m / 1000).ToString("0.0") + "km" : m.ToString("0") + "m"; }
string FmtDist(double m) { return m >= 1000 ? (m / 1000).ToString("0.00") + " km" : m.ToString("0") + " m"; }
string Pct(double f) { return Math.Min(f * 100, 999).ToString("0") + "%"; }
string Deg(double r) { return (r * R2D).ToString("0") + "°"; }

void EchoStatus()
{
    Echo("LIFTGUARD - Lift / Attitude Limiter");
    Echo("Settings: this block's Custom Data");
    Echo("Limiter: " + (enabled ? "ON" : "OFF") + (correcting ? "  (correcting)" : ""));
    Echo("Controller: " + (ctrl == null ? "NONE FOUND" : ctrl.CustomName));
    Echo("Thrusters: " + thrusters.Count + "  Gyros: " + gyros.Count + "  Screens: " + screens.Count);
    Echo("Calc incl: " + (INCLUDE_ATMO_THRUSTERS ? "ATMO " : "") + (INCLUDE_HYDROGEN_THRUSTERS ? "H2 " : "")
         + (INCLUDE_ION_THRUSTERS ? "ION " : "") + (INCLUDE_PROTOTECH_THRUSTERS ? "PROTO" : ""));
    if (ctrl != null && hasGrav)
    {
        Echo("Mass " + FmtMass(mass) + " / max " + FmtMass(maxMass) + " (" + Pct(loadFrac) + ")");
        Echo("Lift reserve " + reservePct.ToString("0") + "%"
             + (DRILL_CUTOFF_ENABLED ? "  (drill cut at " + DRILL_CUTOFF_RESERVE_PCT.ToString("0") + "%, " + drills.Count + " drills)" : "  (drill cut off)"));
        if (drillsCut) Echo("DRILLS SHUT OFF - " + drillsCutCount + " switched off so far");
        Echo("Pitch lim DN " + Deg(limDown) + " UP " + Deg(limUp));
        Echo("Bank  lim L " + Deg(limLeft) + " R " + Deg(limRight));
        Echo("Heading " + (hdgValid ? heading.ToString("000") + " " + Card(heading) : "---")
             + (northGpsSet ? "  (north = GPS)" : "  (north = axis)"));
    }
    else if (ctrl != null) Echo("No natural gravity - standby");
    Echo("Args: toggle | on | off | rescan");
    Echo("Run time: " + Runtime.LastRunTimeMs.ToString("0.000") + " ms");
}