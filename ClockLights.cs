// ClockLights 1.2.12 — analog LCD clock + day/night interior lights.
//
// Setup: drop this in a programmable block. Tag block names with brackets.
// Groups may use the same [Tag], or the bare name (DayNight, Clock, Sun,
// Grandfather; optional :N on Clock / Grandfather):
//   [Clock]         LCD, cockpit, or PB surface — draws the clock
//   [Clock:2]       use surface index 2 on a cockpit / PB
//   [Grandfather]   tall grandfather-clock display (also [Grandfather:N])
//   [DayNight]      interior / spot / offset lights to drive
//   [Sun]           the photocell: a Custom Turret Controller aimed at the sun
//                   (REQUIRED, shared with BaseOS 3.2.5+)
// Lights follow the day cycle; tint=true uses day/dusk/nightColor.
// Grandfather pendulum swings in real time, not clock time.
//
// Look (PB Custom Data, or the same keys on an LCD to override that one):
//   face=classic|roman|scifi   bezel=brass|wood (Roman)
//   color=cyan|green|amber|orange|violet|purple|blue|none  (names match BaseOS / Elevator)
//   RGB overrides (R,G,B or R,G,B,A), blank = default: bg= dial= accent= hands= second= text=
//   grandNum=R,G,B (or color=) for numerals; grandRot=0|90|180|270 for a sideways LCD
// [Clock] / [Grandfather] LCDs get a [ClockLights] section on scan (missing keys only).
// Blank keys inherit from the PB; on LCDs the color key is clockColor=.
//
// Photocell (required): a Custom Turret Controller tagged [Sun] (or [Sun:N], or group Sun)
// aimed at the sun. Rotor elevation (360 deg, most accurate) or a hinge (parks at night; a
// parked cell with the sun low is night, see stallEl). Reads GetShootDirection only; BaseOS
// 3.2.5+ can share the same cell. First noon teaches the azimuth offset, or send noon at
// local noon. No photocell: the clock stops, LCDs say NO PHOTOCELL, lights stay at night.
//
// Args: reload rescan reset noon
//
// Custom Data (written on first run; missing keys appended):

const string Ver = "ClockLights 1.2.12";
const string NoPhoto = "NO PHOTOCELL - tag a turret controller [Sun]";
const string Defaults =
    "dayLength=120\nhour12=true\nsurface=0\n"
    + "dawnHour=6\nduskHour=18\ndawnSpan=1\n"
    + "dayDim=0\nduskBright=0.85\nnightBright=0.35\n"
    + "tint=false\n"
    + "duskColor=255,160,60\nnightColor=255,140,50\ndayColor=255,220,180\n"
    + "smooth=2\nlearn=true\nstartHour=12\nintensity=1\nstallEl=15\n"
    + "face=classic\nbezel=brass\ncolor=\nbg=\ndial=\naccent=\nhands=\nsecond=\ntext=\ngrandNum=\ngrandRot=0\n";

float DayLength = 120f, DawnHour = 6f, DuskHour = 18f, DawnSpan = 1f;
float DayDim = 0f, DuskBright = 0.85f, NightBright = 0.35f, Smooth = 2f;
float StartHour = 12f, IntensityScale = 1f, StallEl = 15f;
bool Hour12 = true, Learn = true, Tint = false;
int DefaultSurface;
ClockMath.CLColor DuskCol = new ClockMath.CLColor(255, 160, 60);
ClockMath.CLColor NightCol = new ClockMath.CLColor(255, 140, 50);
ClockMath.CLColor DayCol = new ClockMath.CLColor(255, 220, 180);
int Face; // 0 classic, 1 roman, 2 scifi
string FaceName = "classic", ColorName = "", BezelName = "brass";
int GrandRot; // 0, 90, 180, 270
GXform _gx;

List<IMyTerminalBlock> _tmp = new List<IMyTerminalBlock>();
List<IMyBlockGroup> _grp = new List<IMyBlockGroup>();
List<IMyTextSurface> _clocks = new List<IMyTextSurface>();
List<IMyTerminalBlock> _clockBlk = new List<IMyTerminalBlock>();
List<IMyTextSurface> _grands = new List<IMyTextSurface>();
List<IMyTerminalBlock> _grandBlk = new List<IMyTerminalBlock>();
List<IMyLightingBlock> _lights = new List<IMyLightingBlock>();
List<IMyTurretControlBlock> _turrets = new List<IMyTurretControlBlock>();
StringBuilder _sb = new StringBuilder(192);
StringBuilder _tb = new StringBuilder(24);
IMyTextSurface _surf;
const float TextLine = ClockView.TextLine;

double _t, _scanT, _sinceNoon;
float _learnedDay, _noonOff, _curInt;
int _warm, _sunN = -1;
bool _hadNoon, _haveOff, _litInit, _photo, _jump, _nightSet, _resync;
readonly ClockMath.SunSync _sl = new ClockMath.SunSync();
readonly ClockMath.Stall _st = new ClockMath.Stall();
string _src = "boot", _sync = "", _cmd = "";
int _cmdN;
double _pendT; // real elapsed seconds for the grandfather pendulum
ClockMath.CLColor _curCol = new ClockMath.CLColor(255, 140, 50, 255);
const float Tick = 0.16f;
const int StoreVer = 129; // storage format marker (unchanged since 1.2.9)

public Program() {
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
    LoadCfg();
    LoadStore();
    if (_t <= 0) _t = ClockMath.WrapDay(StartHour * 3600.0);
    Scan();
}

public void Save() { SaveStore(); }

public void Main(string argument, UpdateType u) {
    double dt = Runtime.TimeSinceLastRun.TotalSeconds;
    if (dt <= 0 || dt > 2) dt = Tick;
    _pendT += dt;
    if (_pendT >= 2048) _pendT -= 2048;
    if (!string.IsNullOrWhiteSpace(argument)) Command(argument.Trim());
    if ((_scanT += dt) >= 5) Scan();
    TickTime(dt);
    TickLights(dt);
    DrawAll();
    Echo(Status());
}

void Command(string arg) {
    string a = arg.ToLower();
    _cmdN = 180;
    if (a == "reload") { LoadCfg(); Scan(); _cmd = "reloaded"; }
    else if (a == "rescan") { Scan(); _cmd = "rescanned"; }
    else if (a == "reset") {
        _learnedDay = 0; _hadNoon = false;
        _sinceNoon = 0; _haveOff = false; _noonOff = 0;
        _warm = 0; _sl.Restart(0f); _sl.ClearSide(); _st.Restart(); _nightSet = false; _resync = false; // re-arm the one-time sun snap
        if (!_photo) _t = ClockMath.WrapDay(StartHour * 3600.0); // placeholder only; with a photocell the hands wait, then jump to the sun's time
        _src = "reset"; _sync = "";
        _cmd = "learned day/noon cleared";
        SaveStore();
    }
    else if (a == "noon") {
        _t = 12 * 3600;
        _hadNoon = true; _sinceNoon = 0; _sync = "noon"; _sl.Snapped = true; _resync = false;
        float az;
        if (TryTurret(out az)) { _noonOff = 180f - az; _haveOff = true; }
        _cmd = "set to 12:00";
        SaveStore();
    }
    else _cmd = "args: reload, rescan, reset, noon";
}

void LoadCfg() {
    if (string.IsNullOrWhiteSpace(Me.CustomData))
        Me.CustomData = "# ClockLights 1.2.12\n# Tag LCDs [Clock], lights [DayNight],\n# and the photocell turret controller [Sun] (required)\n# (block names need [brackets]; a group may be [DayNight] or DayNight)\n# face=classic|roman|scifi  (also on an LCD to override)\n# bezel=brass|wood  (Roman only)\n# [Grandfather] LCD  grandNum=R,G,B  grandRot=0|90|180|270\n# color=cyan|green|amber|orange|violet|purple|blue  (same names as BaseOS / Gauges)\n# RGB: bg= dial= accent= hands= second= text=\n# tint=false  keep each light's color; tint=true uses day/dusk/nightColor\n# LCDs get a [ClockLights] section on scan; fill in a key to override\n# (on LCDs use clockColor= instead of color=).\n" + Defaults;
    else {
        var have = KV(Me.CustomData);
        var add = new StringBuilder();
        var lines = Defaults.Replace("\r", "").Split('\n');
        for (int i = 0; i < lines.Length; i++) {
            int eq = lines[i].IndexOf('=');
            if (eq > 0 && !have.ContainsKey(lines[i].Substring(0, eq).ToLower()))
                add.Append(lines[i]).Append('\n');
        }
        if (add.Length > 0) Me.CustomData = Me.CustomData.TrimEnd() + "\n" + add;
    }
    var d = KV(Me.CustomData);
    DayLength = ClampF(CfgF(d, "daylength", DayLength), 10f, 1440f);
    DawnHour = ClampF(CfgF(d, "dawnhour", DawnHour), 0f, 23.9f);
    DuskHour = ClampF(CfgF(d, "duskhour", DuskHour), 0.1f, 24f);
    DawnSpan = ClockMath.ClampSpan(DawnHour, DuskHour, CfgF(d, "dawnspan", DawnSpan));
    DayDim = ClampF(CfgF(d, "daydim", DayDim), 0f, 1f);
    DuskBright = ClampF(CfgF(d, "duskbright", DuskBright), 0f, 1f);
    NightBright = ClampF(CfgF(d, "nightbright", NightBright), 0f, 1f);
    Smooth = Math.Max(0.1f, CfgF(d, "smooth", Smooth));
    StartHour = ClampF(CfgF(d, "starthour", StartHour), 0f, 24f);
    IntensityScale = ClampF(CfgF(d, "intensity", IntensityScale), 0.1f, 10f);
    StallEl = ClampF(CfgF(d, "stallel", StallEl), 2f, 60f);
    DefaultSurface = (int)CfgF(d, "surface", DefaultSurface);
    Hour12 = CfgB(d, "hour12", Hour12);
    Learn = CfgB(d, "learn", Learn);
    Tint = ClockCfg.TintFrom(d);
    string src;
    ClockMath.CLColor c;
    if (d.TryGetValue("duskcolor", out src) && ClockMath.TryParseColor(src, out c)) DuskCol = c;
    if (d.TryGetValue("nightcolor", out src) && ClockMath.TryParseColor(src, out c)) NightCol = c;
    if (d.TryGetValue("daycolor", out src) && ClockMath.TryParseColor(src, out c)) DayCol = c;
    if (d.TryGetValue("face", out src)) { int f = ParseFace(src); if (f >= 0) Face = f; else Face = 0; }
    else Face = 0;
    FaceName = Face == 1 ? "roman" : (Face == 2 ? "scifi" : "classic");
    if (d.TryGetValue("color", out src)) ColorName = src.Trim().ToLower();
    else ColorName = "";
    BezelName = "brass";
    if (d.TryGetValue("bezel", out src) && src.Trim().Equals("wood", StringComparison.OrdinalIgnoreCase))
        BezelName = "wood";
    GrandRot = ParseGrandRot(d);
}

void Scan() {
    // Rebuild lists only. Learned day, noon offset, and _t stay put.
    _scanT = 0;
    _tmp.Clear(); _clocks.Clear(); _clockBlk.Clear(); _grands.Clear(); _grandBlk.Clear(); _lights.Clear();
    _turrets.Clear();
    GridTerminalSystem.GetBlocksOfType(_tmp, b => b != null && b.IsSameConstructAs(Me));
    for (int i = 0; i < _tmp.Count; i++)
        Collect(_tmp[i], _tmp[i].CustomName);
    _grp.Clear();
    GridTerminalSystem.GetBlockGroups(_grp, g => g != null && ClockTag.IsScanGroup(g.Name));
    for (int i = 0; i < _grp.Count; i++) {
        _tmp.Clear();
        _grp[i].GetBlocks(_tmp, b => b != null && b.IsSameConstructAs(Me));
        string gn = _grp[i].Name;
        for (int j = 0; j < _tmp.Count; j++)
            Collect(_tmp[j], gn, true);
    }
    EnsureLcdCds();
}

void Collect(IMyTerminalBlock b, string name) { Collect(b, name, false); }
void Collect(IMyTerminalBlock b, string name, bool fromGroup) {
    int idx;
    if (ClockTag.HasTag(name, "Clock", fromGroup, out idx)) {
        var p = b as IMyTextSurfaceProvider;
        if (p != null) {
            if (idx < 0) idx = DefaultSurface;
            if (idx >= 0 && idx < p.SurfaceCount) {
                var s = p.GetSurface(idx);
                if (s != null && !_clocks.Contains(s)) { _clocks.Add(s); _clockBlk.Add(b); }
            }
        }
    }
    if (ClockTag.HasTag(name, "Grandfather", fromGroup, out idx)) {
        var gp = b as IMyTextSurfaceProvider;
        if (gp != null) {
            if (idx < 0) idx = DefaultSurface;
            if (idx >= 0 && idx < gp.SurfaceCount) {
                var s = gp.GetSurface(idx);
                if (s != null && !_grands.Contains(s)) { _grands.Add(s); _grandBlk.Add(b); }
            }
        }
    }
    if (ClockTag.HasTag(name, "DayNight", fromGroup, out idx)) {
        var l = b as IMyLightingBlock;
        if (l != null && !_lights.Contains(l)) _lights.Add(l);
    }
    if (ClockTag.HasTag(name, "Sun", fromGroup, out idx)) {
        var tur = b as IMyTurretControlBlock;
        if (tur != null && !_turrets.Contains(tur)) _turrets.Add(tur);
    }
}

void TickTime(double dt) {
    // New or dropped [Sun] cell: re-learn rising/falling side. Keep time.
    if (_turrets.Count != _sunN) { _sunN = _turrets.Count; _warm = 0; _sl.Restart(0f); _st.Restart(); }
    Vector3D sun, up;
    float el, az;
    _photo = TurretVec(out sun, out up, out el);
    if (!_photo) { _src = NoPhoto; _warm = 0; _sl.Restart(0f); _st.Restart(); return; } // no photocell: time stops, nothing guesses
    _st.Feed(sun.X, sun.Y, sun.Z, el, dt, DaySec(), StallEl * (float)Math.PI / 180f);
    double shown = _t;
    _jump = false;
    if (_st.Night || _st.Frozen) Park(dt, el); // parked/stalled cell: never snap, never read azimuth
    else if (SunAz(sun, up, out az)) TickTurret(dt, el, az);
    else { _src = "sun overhead"; if (_haveOff || _sl.Snapped || _resync) FreeRun(dt); }
    bool dark = _st.Night || el < ClockMath.NightEl;
    if (!dark) _nightSet = false;
    else if (!_haveOff && !_sl.Snapped && !_resync) { // time unknown in the dark: hold midnight until the dawn snap
        if (!_nightSet) { _nightSet = true; _t = 0; _jump = true; }
        else _t = shown;
        _src += " - waiting for dawn";
    }
    double cand = _t;
    // Snap/noon may move hands back; everything else is forward-only.
    if (_jump) _t = ClockMath.WrapDay(cand);
    else {
        _t = ClockMath.HoldForward(shown, cand, dt, DaySec());
        if (ClockMath.WrapSigned(cand - shown) < 0) _src += " hold";
    }
}

// Parked/stalled cell: keep slope windows fed; free-run if time is known.
void Park(double dt, float el) {
    if (_warm < 8) { _warm++; _sl.Restart(el); } else { _sl.SlopeSec = ClockMath.StallWin(DaySec()); _sl.Feed(el, dt); }
    _sinceNoon += dt;
    if (_haveOff || _sl.Snapped || _resync) FreeRun(dt);
    _src = "sun turret el " + (el * 180f / (float)Math.PI).ToString("0") + (_st.Night ? "° (night, photocell parked)" : "° (photocell stalled)");
}

double Dl() { return ClockMath.DaylightSec(DayLength, DawnHour, DuskHour); }

void FreeRun(double dt) {
    double day = Math.Max(60.0, DaySec());
    _t = ClockMath.WrapDay(_t + dt * (86400.0 / day));
}

double DaySec() {
    float m = (Learn && _learnedDay > 1f) ? _learnedDay : DayLength;
    return Math.Max(60.0, m * 60.0);
}

// Catch up to a sun estimate; never back.
void NudgeForward(double est) {
    if (est < 0) return;
    _t = ClockMath.WrapDay(_t + ClockMath.NudgeAmount(ClockMath.WrapSigned(est - _t)));
}

void TickTurret(double dt, float el, float az) {
    // Elevation peak marks noon and learns the azimuth offset.
    if (_warm < 8) {
        _warm++;
        _sl.Restart(el);
        _src = "sun turret warmup";
        if (_haveOff || _resync) FreeRun(dt); // no known time yet otherwise: hands wait for the snap
        return;
    }
    _sl.SlopeSec = ClockMath.StallWin(DaySec());
    _sl.Feed(el, dt);
    double minCycle = DaySec() * 0.25;
    if (_sl.Flip && _sl.SidePrev > 0 && _sl.Side < 0 && el > 0.15f && (!_hadNoon || _sinceNoon > minCycle)) { // the flip itself, not any later tick
        _noonOff = 180f - az; _haveOff = true; _sl.Snapped = true;
        if (_hadNoon && _sinceNoon > minCycle && _sinceNoon < 1e8) MaybeLearn(_sinceNoon);
        _t = 12 * 3600.0; _jump = true; _resync = false;
        _sinceNoon = 0; _hadNoon = true; _sync = "noon";
    } else if (_haveOff && !_st.Ready) FreeRun(dt); // first stall window: azimuth not trusted yet
    else if (_haveOff) {
        float a = ClockMath.Norm360(az + _noonOff);
        _t = ClockMath.WrapDay((a / 360.0) * 86400.0);
        if (_sl.Conflict(_t, dt, el, DawnHour, DuskHour, Dl())) {
            // Offset PM while climbing (or AM while sinking) for a minute: stale, re-snap.
            _haveOff = false; _noonOff = 0; _hadNoon = false; _resync = true;
            _sl.Restart(el); _sl.ClearSide(); _sync = "resync";
        }
    } else {
        double T = Dl();
        int cr = _sl.Cross; // horizon crossing = dawn (rising) / dusk (falling), exactly
        if (cr != 0 && cr != (_sl.Side != 0 ? _sl.Side : _sl.SSide)) cr = 0;
        double snap = cr != 0 ? (cr > 0 ? DawnHour : DuskHour) * 3600.0 : _sl.TrySnap(el, DawnHour, DuskHour, T, _st, StallEl * (float)Math.PI / 180f);
        if (snap >= 0) { _t = snap; _jump = true; _sync = cr != 0 ? "horizon" : "sun"; _sl.Snapped = true; _sl.Anchored = cr != 0; _resync = false; }
        else if (_sl.Snapped) {
            FreeRun(dt);
            double rf = _sl.Refine(_t, el, DawnHour, DuskHour, T);
            if (rf >= 0) { _t = rf; _jump = true; _sync = "sun"; }
            else if (_sl.Conflict(_t, dt, el, DawnHour, DuskHour, Dl())) { _resync = true; _sl.Restart(el); _sl.ClearSide(); _sync = "resync"; } // snapped time contradicts the sun: snap again
            else if (el >= ClockMath.NightEl && _sl.SlopeOk && !_sl.Anchored) NudgeForward(ClockMath.SideClamp(ClockMath.TimeFromSlope(el, _sl.ElDot, DawnHour, DuskHour, T), _sl.SSide, DawnHour, DuskHour));
        }
        else if (_resync) FreeRun(dt);
    }
    _sinceNoon += dt;
    _src = "sun turret el " + (el * 180f / (float)Math.PI).ToString("0") + "°"
        + (_haveOff ? "" : _sl.Snapped ? " (await noon)" : " (syncing)");
}

void MaybeLearn(double realSec) {
    if (!Learn) return;
    float meas = (float)(realSec / 60.0);
    float next = ClockMath.LearnDay(_learnedDay, meas, DayLength);
    if (Math.Abs(next - _learnedDay) > 0.05f) {
        _learnedDay = next;
        SaveStore();
    }
}

bool TryTurret(out float az) {
    az = 0;
    Vector3D sun, up; float el;
    return TurretVec(out sun, out up, out el) && SunAz(sun, up, out az);
}

bool TurretVec(out Vector3D sun, out Vector3D up, out float el) {
    sun = Vector3D.Zero; up = Vector3D.Zero; el = 0;
    for (int i = 0; i < _turrets.Count; i++) {
        if (_turrets[i] == null || !_turrets[i].IsFunctional) continue;
        sun = _turrets[i].GetShootDirection();
        if (sun.LengthSquared() > 1e-6) break;
    }
    if (sun.LengthSquared() < 1e-6) return false;
    sun.Normalize();
    up = Up();
    el = (float)Math.Asin(MathHelper.Clamp(Vector3D.Dot(sun, up), -1, 1));
    return true;
}

bool SunAz(Vector3D sun, Vector3D up, out float az) {
    az = 0;
    Vector3D flat = sun - up * Vector3D.Dot(sun, up);
    if (flat.LengthSquared() < 1e-8) return false;
    flat.Normalize();
    Vector3D fwd = Me.WorldMatrix.Forward;
    Vector3D rf = fwd - up * Vector3D.Dot(fwd, up);
    if (rf.LengthSquared() < 1e-8) rf = Me.WorldMatrix.Right;
    rf = rf - up * Vector3D.Dot(rf, up);
    if (rf.LengthSquared() < 1e-8) return false;
    rf.Normalize();
    Vector3D right = Vector3D.Cross(up, rf);
    az = (float)(Math.Atan2(Vector3D.Dot(flat, right), Vector3D.Dot(flat, rf)) * 180.0 / Math.PI);
    return true;
}

Vector3D Up() {
    var cs = new List<IMyShipController>();
    GridTerminalSystem.GetBlocksOfType(cs, c => c != null && c.IsSameConstructAs(Me));
    for (int i = 0; i < cs.Count; i++) {
        Vector3D g = cs[i].GetNaturalGravity();
        if (g.LengthSquared() > 0.01) return -Vector3D.Normalize(g);
    }
    return Me.WorldMatrix.Up;
}

void TickLights(double dt) {
    float tgtI;
    ClockMath.CLColor tgtC;
    if (_photo) ClockMath.LightAt(_t, DawnHour, DuskHour, DawnSpan, DayDim, DuskBright, NightBright, DayCol, DuskCol, NightCol, out tgtI, out tgtC);
    else { tgtI = ClockMath.SafeLight(NightBright); tgtC = NightCol; } // no photocell: lights on, steady night level
    float k = 1f - (float)Math.Exp(-dt / Math.Max(0.1f, (double)Smooth));
    if (!_litInit) { _curInt = tgtI; _curCol = tgtC; _litInit = true; }
    else {
        _curInt = ClockMath.Lerp(_curInt, tgtI, k);
        _curCol = ClockMath.Lerp(_curCol, tgtC, k);
    }
    bool on = _curInt > 0.02f;
    Color col = ToC(_curCol);
    float inten = _curInt * IntensityScale;
    for (int i = 0; i < _lights.Count; i++) {
        var l = _lights[i];
        if (l == null) continue;
        if (on) {
            l.Enabled = true;
            if (Tint) l.Color = col;
            l.Intensity = inten;
        } else {
            l.Intensity = 0;
            l.Enabled = false;
        }
    }
}

// --- CLOCKVIEW BEGIN ---
public static class ClockView {
    public const float TextLine = 37f, OuterClassic = 1.06f, OuterRoman = 1.14f, OuterScifi = 1.08f;
    public static void Viewport(float texW, float texH, float surfW, float surfH, out float vx, out float vy, out float vw, out float vh) {
        vw = surfW >= 1f ? surfW : texW; vh = surfH >= 1f ? surfH : texH;
        float tw = texW >= 1f ? texW : vw, th = texH >= 1f ? texH : vh;
        if (vw < 1f) vw = 0f; if (vh < 1f) vh = 0f;
        vx = (tw - vw) * 0.5f; vy = (th - vh) * 0.5f;
    }
    public static void Layout(float vx, float vy, float vw, float vh, float outer, out float w, out float h, out float cx, out float cy, out float rad, out float bottom) {
        w = vw; h = vh; bottom = Math.Min(40f, h * 0.12f);
        cx = vx + w * 0.5f; cy = vy + (h - bottom) * 0.52f;
        rad = Math.Min(w * 0.46f, (h - bottom) * 0.42f);
        float maxR = Math.Min(Math.Min(cx - vx, vx + w - cx), Math.Min(cy - vy, vy + h - bottom - cy));
        if (outer > 0.01f) maxR /= outer;
        if (rad > maxR) rad = maxR;
        if (rad < 1f) rad = 1f;
    }
}
// --- CLOCKVIEW END ---

void DrawAll() {
    int ph = ClockMath.Phase(_t, DawnHour, DuskHour, DawnSpan);
    string digital = ClockMath.FormatTime(_t, Hour12);
    var pb = KV(Me.CustomData);
    for (int i = 0; i < _clocks.Count; i++) {
        var d = pb;
        var blk = i < _clockBlk.Count ? _clockBlk[i] : null;
        if (blk != null && blk != Me && !string.IsNullOrEmpty(blk.CustomData))
            d = Overlay(pb, ClockLcd.Parse(blk.CustomData));
        int face = Face;
        string fs;
        if (d.TryGetValue("face", out fs)) { int f = ParseFace(fs); if (f >= 0) face = f; }
        var pal = MakePal(face, d);
        if (!_photo) DrawNoPhoto(_clocks[i], pal);
        else DrawClock(_clocks[i], pal, face, ph, digital);
    }
    for (int i = 0; i < _grands.Count; i++) {
        var d = pb;
        var blk = i < _grandBlk.Count ? _grandBlk[i] : null;
        if (blk != null && blk != Me && !string.IsNullOrEmpty(blk.CustomData))
            d = Overlay(pb, ClockLcd.Parse(blk.CustomData));
        if (!_photo) DrawNoPhoto(_grands[i], MakePal(Face, d));
        else DrawGrandfather(_grands[i], d, ph);
    }
}

bool Prep(IMyTextSurface s, Color bg, out float vx, out float vy, out float vw, out float vh) {
    vx = vy = vw = vh = 0f;
    if (s == null) return false;
    s.ContentType = ContentType.SCRIPT;
    s.Script = "";
    s.ScriptBackgroundColor = bg;
    ClockView.Viewport(s.TextureSize.X, s.TextureSize.Y, s.SurfaceSize.X, s.SurfaceSize.Y, out vx, out vy, out vw, out vh);
    return vw >= 1f && vh >= 1f;
}

void DrawNoPhoto(IMyTextSurface s, FacePal pal) {
    float vx, vy, vw, vh;
    if (!Prep(s, pal.Bg, out vx, out vy, out vw, out vh)) return;
    _surf = s;
    string[] L = vw >= vh * 0.9f
        ? new[] { "NO PHOTOCELL", "tag a turret", "controller [Sun]" }
        : new[] { "NO", "PHOTO", "CELL", "tag a", "turret", "controller", "[Sun]" };
    int mx = 0;
    for (int i = 0; i < L.Length; i++) mx = Math.Max(mx, L[i].Length);
    float sc = Math.Min(Math.Min(1.4f, vw * 0.9f / (mx * 24f)), vh * 0.9f / (L.Length * TextLine));
    var frame = s.DrawFrame();
    frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", new Vector2(vx + vw * 0.5f, vy + vh * 0.5f), new Vector2(vw, vh), pal.Bg, null, TextAlignment.CENTER, 0f));
    float y0 = vy + vh * 0.5f - (L.Length - 1) * 0.5f * TextLine * sc;
    for (int i = 0; i < L.Length; i++)
        AddTextC(ref frame, L[i], vx + vw * 0.5f, y0 + i * TextLine * sc, i < (vw >= vh * 0.9f ? 1 : 3) ? new Color(255, 120, 40) : pal.Text, "Monospace", sc);
    frame.Dispose();
    _surf = null;
}

void DrawClock(IMyTextSurface s, FacePal pal, int face, int ph, string digital) {
    float vx, vy, vw, vh;
    if (!Prep(s, pal.Bg, out vx, out vy, out vw, out vh)) return;
    s.ScriptForegroundColor = pal.Text;
    _surf = s;
    var frame = s.DrawFrame();
    if (face == 1) DrawRoman(ref frame, vx, vy, vw, vh, pal, ph, digital);
    else if (face == 2) DrawScifi(ref frame, vx, vy, vw, vh, pal, ph, digital);
    else DrawFace(ref frame, vx, vy, vw, vh, pal, ph, digital);
    frame.Dispose();
    _surf = null;
}

void DrawFace(ref MySpriteDrawFrame frame, float vx, float vy, float vw, float vh, FacePal pal, int ph, string digital) {
    float w, h, cx, cy, rad, bottom;
    ClockView.Layout(vx, vy, vw, vh, ClockView.OuterClassic, out w, out h, out cx, out cy, out rad, out bottom);
    DrawBg(ref frame, vx, vy, w, h, pal);

    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(cx, cy), new Vector2(rad * 2.12f, rad * 2.12f), new Color(0, 0, 0, 80), null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(cx, cy), new Vector2(rad * 2.02f, rad * 2.02f), pal.Dial, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", new Vector2(cx, cy), new Vector2(rad * 2.04f, rad * 2.04f), pal.Rim, null, TextAlignment.CENTER, 0f));

    float tickOuter = rad * 0.92f;
    for (int i = 0; i < 12; i++) {
        bool major = (i % 3) == 0;
        float deg = i * 30f, dx, dy, rot;
        ClockMath.HandVector(deg, out dx, out dy, out rot);
        float len = major ? rad * 0.10f : rad * 0.06f;
        float th = major ? Math.Max(2.2f, rad * 0.025f) : Math.Max(1.4f, rad * 0.016f);
        float mid = tickOuter - len * 0.5f;
        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple",
            new Vector2(cx + dx * mid, cy + dy * mid), new Vector2(len, th), pal.Tick, null, TextAlignment.CENTER, rot));
    }
    for (int i = 0; i < 60; i++) {
        if (i % 5 == 0) continue;
        float deg = i * 6f, dx, dy, rot;
        ClockMath.HandVector(deg, out dx, out dy, out rot);
        float len = rad * 0.028f;
        float mid = tickOuter - len * 0.5f;
        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple",
            new Vector2(cx + dx * mid, cy + dy * mid), new Vector2(len, Math.Max(1f, rad * 0.01f)), pal.Minor, null, TextAlignment.CENTER, rot));
    }

    string[] nums = { "12", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11" };
    float nR = rad * 0.68f;
    float nScale = Math.Max(0.4f, rad / 140f);
    for (int i = 0; i < 12; i++) {
        float deg = i * 30f, dx, dy, rot;
        ClockMath.HandVector(deg, out dx, out dy, out rot);
        AddTextC(ref frame, nums[i], cx + dx * nR, cy + dy * nR, pal.Num, "Monospace", nScale);
    }

    DrawIcon(ref frame, cx + rad * 0.02f, cy - rad * 0.38f, rad * 0.16f, ph, pal);

    AddHand(ref frame, cx, cy, ClockMath.HourHandDeg(_t), rad * 0.52f, Math.Max(3.2f, rad * 0.045f), pal.Hand);
    AddHand(ref frame, cx, cy, ClockMath.MinuteHandDeg(_t), rad * 0.74f, Math.Max(2.2f, rad * 0.030f), pal.HandMin);
    AddHand(ref frame, cx, cy, ClockMath.SecondHandDeg(_t), rad * 0.82f, Math.Max(1.4f, rad * 0.016f), pal.Second);
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(cx, cy), new Vector2(rad * 0.08f, rad * 0.08f), pal.Hub, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(cx, cy), new Vector2(rad * 0.035f, rad * 0.035f), pal.Pin, null, TextAlignment.CENTER, 0f));

    DrawDigital(ref frame, vx, vy, w, h, cx, cy, rad, digital, pal);
}

void AddHand(ref MySpriteDrawFrame frame, float cx, float cy, float deg, float length, float thick, Color col) {
    float dx, dy, rot;
    ClockMath.HandVector(deg, out dx, out dy, out rot);
    var pos = XP(cx + dx * (length * 0.5f), cy + dy * (length * 0.5f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", pos, new Vector2(length, thick), col, null, TextAlignment.CENTER, rot + _gx.Rad));
}

void DrawIcon(ref MySpriteDrawFrame frame, float x, float y, float r, int ph, FacePal pal) {
    if (ph == 0) {
        var moon = (pal.Dial.R + pal.Dial.G + pal.Dial.B) > 400 ? new Color(130, 128, 118) : new Color(230, 230, 210);
        frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", XP(x, y), new Vector2(r * 2, r * 2), moon, null, TextAlignment.CENTER, _gx.Rad));
        frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", XP(x + r * 0.38f, y - r * 0.12f), new Vector2(r * 1.7f, r * 1.7f), new Color(pal.Dial.R, pal.Dial.G, pal.Dial.B, 255), null, TextAlignment.CENTER, _gx.Rad));
    } else {
        frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", XP(x, y), new Vector2(r * 2, r * 2), new Color(255, 210, 70), null, TextAlignment.CENTER, _gx.Rad));
        frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", XP(x - r * 0.22f, y - r * 0.22f), new Vector2(r * 0.7f, r * 0.7f), new Color(255, 240, 170), null, TextAlignment.CENTER, _gx.Rad));
    }
}

void DrawBg(ref MySpriteDrawFrame frame, float vx, float vy, float w, float h, FacePal pal) {
    frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple",
        new Vector2(vx + w * 0.5f, vy + h * 0.5f), new Vector2(w, h),
        pal.Bg, null, TextAlignment.CENTER, 0f));
}

float TextHalfH(string text, string font, float scale) {
    if (_surf != null && !string.IsNullOrEmpty(text)) {
        _tb.Clear();
        _tb.Append(text);
        Vector2 m = _surf.MeasureStringInPixels(_tb, font, scale);
        if (m.Y > 0.5f) return m.Y * 0.5f;
    }
    return TextLine * scale * 0.5f;
}

void AddTextC(ref MySpriteDrawFrame frame, string text, float x, float y, Color col, string font, float scale) {
    frame.Add(new MySprite(SpriteType.TEXT, text,
        new Vector2(x, y - TextHalfH(text, font, scale)), null, col, font, TextAlignment.CENTER, scale));
}

void DrawDigital(ref MySpriteDrawFrame frame, float vx, float vy, float w, float h, float cx, float cy, float rad, string digital, FacePal pal) {
    if (string.IsNullOrEmpty(digital)) return;
    float bot = vy + h, top = cy + rad, band = bot - top;
    float tScale = Math.Max(0.5f, Math.Min(w, 220f) / 180f);
    if (band > 1f) tScale = Math.Min(tScale, band / TextLine);
    if (digital.Length > 0) tScale = Math.Min(tScale, w * 0.98f / (digital.Length * 24f));
    if (tScale < 0.12f) tScale = 0.12f;
    float half = TextHalfH(digital, "Monospace", tScale);
    if (band > 1f && half * 2f > band) { tScale *= band / (half * 2f); half = TextHalfH(digital, "Monospace", tScale); }
    float ty = (top + bot) * 0.5f;
    if (ty - half < vy) ty = vy + half;
    if (ty + half > bot) ty = bot - half;
    AddTextC(ref frame, digital, cx, ty, pal.Text, "Monospace", tScale);
}

void DrawRoman(ref MySpriteDrawFrame frame, float vx, float vy, float vw, float vh, FacePal pal, int ph, string digital) {
    float w, h, cx, cy, rad, bottom;
    ClockView.Layout(vx, vy, vw, vh, ClockView.OuterRoman, out w, out h, out cx, out cy, out rad, out bottom);
    DrawBg(ref frame, vx, vy, w, h, pal);
    DrawBezel(ref frame, cx, cy, rad, pal);
    string[] nums = { "XII", "III", "VI", "IX" };
    float[] ndeg = { 0f, 90f, 180f, 270f };
    float nR = rad * 0.62f;
    float nH = Math.Max(16f, rad * 0.155f);
    for (int i = 0; i < 4; i++) {
        float dx, dy, rot;
        ClockMath.HandVector(ndeg[i], out dx, out dy, out rot);
        DrawRomanNum(ref frame, nums[i], cx + dx * nR, cy + dy * nR, nH, pal.Num);
    }
    DrawIcon(ref frame, cx, cy - rad * 0.28f, rad * 0.12f, ph, pal);
    AddSpadeHand(ref frame, cx, cy, ClockMath.HourHandDeg(_t), rad * 0.48f, Math.Max(2.4f, rad * 0.028f), pal.Hand);
    AddSpadeHand(ref frame, cx, cy, ClockMath.MinuteHandDeg(_t), rad * 0.70f, Math.Max(1.8f, rad * 0.020f), pal.HandMin);
    AddHand(ref frame, cx, cy, ClockMath.SecondHandDeg(_t) + 180f, rad * 0.16f, Math.Max(1.1f, rad * 0.010f), pal.Second);
    AddHand(ref frame, cx, cy, ClockMath.SecondHandDeg(_t), rad * 0.76f, Math.Max(1.1f, rad * 0.010f), pal.Second);
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(cx, cy), new Vector2(rad * 0.11f, rad * 0.11f), pal.Hub, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(cx, cy), new Vector2(rad * 0.07f, rad * 0.07f), pal.Pin, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", new Vector2(cx, cy), new Vector2(rad * 0.11f, rad * 0.11f), pal.Hub, null, TextAlignment.CENTER, 0f));
    DrawDigital(ref frame, vx, vy, w, h, cx, cy, rad, digital, pal);
}

void DrawBezel(ref MySpriteDrawFrame frame, float cx, float cy, float rad, FacePal pal) {
    Color mid = pal.Rim;
    Color dk = Shade(mid, 0.52f);
    Color lp = Shade(mid, 0.72f);
    Color hi = Shade(mid, 1.28f);
    var pos = XP(cx, cy);
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", pos, new Vector2(rad * 2.28f, rad * 2.28f), new Color(0, 0, 0, 90), null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", pos, new Vector2(rad * 2.22f, rad * 2.22f), dk, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", pos, new Vector2(rad * 2.16f, rad * 2.16f), mid, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", pos, new Vector2(rad * 2.10f, rad * 2.10f), hi, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", pos, new Vector2(rad * 2.05f, rad * 2.05f), mid, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", pos, new Vector2(rad * 1.99f, rad * 1.99f), lp, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", pos, new Vector2(rad * 1.94f, rad * 1.94f), dk, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", pos, new Vector2(rad * 1.88f, rad * 1.88f), pal.Dial, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", pos, new Vector2(rad * 1.88f, rad * 1.88f), dk, null, TextAlignment.CENTER, 0f));
    if (pal.Wood) {
        frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", pos, new Vector2(rad * 2.18f, rad * 2.18f), dk, null, TextAlignment.CENTER, 0f));
        frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", pos, new Vector2(rad * 2.12f, rad * 2.12f), hi, null, TextAlignment.CENTER, 0f));
        frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", pos, new Vector2(rad * 2.02f, rad * 2.02f), dk, null, TextAlignment.CENTER, 0f));
    } else {
        frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", pos, new Vector2(rad * 2.20f, rad * 2.20f), hi, null, TextAlignment.CENTER, 0f));
        frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", pos, new Vector2(rad * 2.07f, rad * 2.07f), dk, null, TextAlignment.CENTER, 0f));
    }
}

void AddSpadeHand(ref MySpriteDrawFrame frame, float cx, float cy, float deg, float length, float thick, Color col) {
    float dx, dy, rot;
    ClockMath.HandVector(deg, out dx, out dy, out rot);
    AddHand(ref frame, cx, cy, deg + 180f, length * 0.16f, thick * 0.9f, col);
    AddHand(ref frame, cx, cy, deg, length * 0.70f, thick, col);
    float sLen = length * 0.22f, sTh = thick * 2.5f, sMid = length * 0.78f;
    frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple",
        XP(cx + dx * sMid, cy + dy * sMid), new Vector2(sLen, sTh), col, null, TextAlignment.CENTER, rot + _gx.Rad));
    float tLen = length * 0.10f, tMid = length * 0.92f;
    frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple",
        XP(cx + dx * tMid, cy + dy * tMid), new Vector2(tLen, thick * 1.05f), col, null, TextAlignment.CENTER, rot + _gx.Rad));
}

void DrawScifi(ref MySpriteDrawFrame frame, float vx, float vy, float vw, float vh, FacePal pal, int ph, string digital) {
    float w, h, cx, cy, rad, bottom;
    ClockView.Layout(vx, vy, vw, vh, ClockView.OuterScifi, out w, out h, out cx, out cy, out rad, out bottom);
    DrawBg(ref frame, vx, vy, w, h, pal);
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(cx, cy), new Vector2(rad * 2.10f, rad * 2.10f), pal.Dial, null, TextAlignment.CENTER, 0f));
    var glow = new Color(pal.Rim.R, pal.Rim.G, pal.Rim.B, 50);
    frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", new Vector2(cx, cy), new Vector2(rad * 2.16f, rad * 2.16f), glow, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", new Vector2(cx, cy), new Vector2(rad * 2.08f, rad * 2.08f), pal.Rim, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", new Vector2(cx, cy), new Vector2(rad * 1.70f, rad * 1.70f), new Color(pal.Rim.R, pal.Rim.G, pal.Rim.B, 160), null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", new Vector2(cx, cy), new Vector2(rad * 1.14f, rad * 1.14f), new Color(pal.Rim.R, pal.Rim.G, pal.Rim.B, 120), null, TextAlignment.CENTER, 0f));
    float arcR = rad * 0.96f;
    for (int i = 0; i < 12; i++) {
        float deg = i * 30f, dx, dy, rot;
        ClockMath.HandVector(deg, out dx, out dy, out rot);
        float alen = rad * 0.14f;
        float ath = Math.Max(2.0f, rad * 0.030f);
        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple",
            new Vector2(cx + dx * arcR, cy + dy * arcR), new Vector2(ath, alen), pal.Tick, null, TextAlignment.CENTER, rot + (float)Math.PI * 0.5f));
    }
    float midR = rad * 0.88f;
    for (int i = 0; i < 12; i++) {
        float deg = i * 30f + 15f, dx, dy, rot;
        ClockMath.HandVector(deg, out dx, out dy, out rot);
        float len = rad * 0.04f;
        float mid = midR - len * 0.5f;
        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple",
            new Vector2(cx + dx * mid, cy + dy * mid), new Vector2(len, Math.Max(1.4f, rad * 0.014f)), pal.Minor, null, TextAlignment.CENTER, rot));
    }
    string[] nums = { "12", "3", "6", "9" };
    float[] ndeg = { 0f, 90f, 180f, 270f };
    float nR = rad * 0.66f;
    float nScale = Math.Max(0.42f, rad / 150f);
    for (int i = 0; i < 4; i++) {
        float dx, dy, rot;
        ClockMath.HandVector(ndeg[i], out dx, out dy, out rot);
        AddTextC(ref frame, nums[i], cx + dx * nR, cy + dy * nR, pal.Num, "Monospace", nScale);
    }
    DrawIcon(ref frame, cx + rad * 0.02f, cy - rad * 0.36f, rad * 0.13f, ph, pal);
    AddHand(ref frame, cx, cy, ClockMath.HourHandDeg(_t), rad * 0.50f, Math.Max(2.4f, rad * 0.032f), pal.Hand);
    AddDot(ref frame, cx, cy, ClockMath.HourHandDeg(_t), rad * 0.50f, rad * 0.028f, pal.Hand);
    AddHand(ref frame, cx, cy, ClockMath.MinuteHandDeg(_t), rad * 0.72f, Math.Max(1.6f, rad * 0.020f), pal.HandMin);
    AddDot(ref frame, cx, cy, ClockMath.MinuteHandDeg(_t), rad * 0.72f, rad * 0.022f, pal.HandMin);
    AddHand(ref frame, cx, cy, ClockMath.SecondHandDeg(_t), rad * 0.80f, Math.Max(1.2f, rad * 0.012f), pal.Second);
    AddDot(ref frame, cx, cy, ClockMath.SecondHandDeg(_t), rad * 0.80f, rad * 0.018f, pal.Second);
    frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", new Vector2(cx, cy), new Vector2(rad * 0.12f, rad * 0.12f), pal.Hub, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(cx, cy), new Vector2(rad * 0.05f, rad * 0.05f), pal.Hub, null, TextAlignment.CENTER, 0f));
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(cx, cy), new Vector2(rad * 0.022f, rad * 0.022f), pal.Pin, null, TextAlignment.CENTER, 0f));
    DrawDigital(ref frame, vx, vy, w, h, cx, cy, rad, digital, pal);
}

void AddDot(ref MySpriteDrawFrame frame, float cx, float cy, float deg, float length, float size, Color col) {
    float dx, dy, rot;
    ClockMath.HandVector(deg, out dx, out dy, out rot);
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", new Vector2(cx + dx * length, cy + dy * length), new Vector2(size * 2f, size * 2f), col, null, TextAlignment.CENTER, 0f));
}

struct FacePal {
    public Color Dial, Rim, Tick, Minor, Num, Hand, HandMin, Second, Hub, Pin, Text, Label, Bg;
    public bool HasBg, Wood;
}

FacePal MakePal(int face, Dictionary<string, string> d) {
    var p = DefPal(face);
    string v;
    if (d != null && d.TryGetValue("color", out v) && v.Length > 0) ApplyTheme(ref p, v);
    Over(d, "dial", ref p.Dial);
    Color acc = p.Rim;
    bool accentSet = Over(d, "accent", ref acc);
    if (accentSet) {
        p.Rim = acc; p.Tick = acc; p.Num = acc; p.Hub = acc;
        p.Minor = new Color(acc.R, acc.G, acc.B, 180);
    }
    if (Over(d, "hands", ref p.Hand)) p.HandMin = p.Hand;
    Over(d, "second", ref p.Second);
    if (Over(d, "text", ref p.Text))
        p.Label = new Color((byte)(p.Text.R * 200 / 255), (byte)(p.Text.G * 210 / 255), (byte)(p.Text.B * 230 / 255), p.Text.A);
    Color bg = p.Bg;
    if (Over(d, "bg", ref bg)) { p.Bg = bg; p.HasBg = true; }
    p.Wood = ClockPal.IsWood(d);
    if (face == 1) {
        var rim = ClockPal.RomanRim(d);
        p.Rim = ToC(rim);
        p.Hub = p.Rim;
    }
    return p;
}

static FacePal DefPal(int face) {
    var p = new FacePal();
    p.Bg = new Color(16, 18, 22);
    p.Pin = new Color(40, 40, 50);
    if (face == 1) {
        p.Dial = new Color(236, 226, 204);
        p.Rim = ToC(ClockPal.BrassRim);
        p.Tick = ToC(ClockPal.BrassRim);
        p.Minor = new Color(120, 96, 60, 200);
        p.Num = new Color(52, 38, 28);
        p.Hand = new Color(36, 28, 24);
        p.HandMin = new Color(42, 32, 28);
        p.Second = new Color(160, 36, 36);
        p.Hub = ToC(ClockPal.BrassRim);
        p.Pin = new Color(32, 24, 20);
        p.Text = new Color(236, 226, 204);
        p.Label = new Color(170, 150, 115);
    } else if (face == 2) {
        p.Dial = new Color(6, 16, 22, 200);
        p.Rim = new Color(0, 230, 220);
        p.Tick = new Color(0, 230, 220);
        p.Minor = new Color(0, 160, 170, 180);
        p.Num = new Color(180, 255, 250);
        p.Hand = new Color(180, 255, 250);
        p.HandMin = new Color(80, 220, 230);
        p.Second = new Color(255, 80, 140);
        p.Hub = new Color(0, 230, 220);
        p.Text = new Color(0, 230, 220);
        p.Label = new Color(0, 160, 170);
    } else {
        p.Dial = new Color(18, 22, 36, 220);
        p.Rim = new Color(230, 230, 236);
        p.Tick = new Color(220, 222, 230);
        p.Minor = new Color(160, 165, 180, 200);
        p.Num = new Color(240, 242, 248);
        p.Hand = new Color(245, 246, 250);
        p.HandMin = new Color(228, 230, 240);
        p.Second = new Color(255, 80, 70);
        p.Hub = new Color(250, 250, 255);
        p.Text = Color.White;
        p.Label = new Color(200, 210, 230);
    }
    return p;
}

static Color ThemeAccent(string name) {
    var c = ClockPal.ThemeAccent(name);
    return new Color(c.R, c.G, c.B);
}
static void ApplyTheme(ref FacePal p, string name) {
    name = name.Trim().ToLower();
    if (name.Length == 0 || name == "none") return;
    Color acc = ThemeAccent(name);
    p.Rim = acc; p.Tick = acc; p.Num = acc; p.Hub = acc; p.Text = acc;
    p.Minor = new Color(acc.R, acc.G, acc.B, 180);
    p.Label = new Color((byte)(acc.R * 2 / 3), (byte)(acc.G * 2 / 3), (byte)(acc.B * 2 / 3));
    p.Hand = new Color((byte)((acc.R + 510) / 3), (byte)((acc.G + 510) / 3), (byte)((acc.B + 510) / 3));
    p.HandMin = new Color((byte)((acc.R + 255) / 2), (byte)((acc.G + 255) / 2), (byte)((acc.B + 255) / 2));
}

static bool Over(Dictionary<string, string> d, string k, ref Color c) {
    string v; ClockMath.CLColor p;
    if (d == null || !d.TryGetValue(k, out v) || v.Length == 0 || !ClockMath.TryParseColor(v, out p)) return false;
    c = new Color(p.R, p.G, p.B, p.A);
    return true;
}
static Color Shade(Color c, float m) {
    int r = (int)(c.R * m + 0.5f), g = (int)(c.G * m + 0.5f), b = (int)(c.B * m + 0.5f);
    if (r < 0) r = 0; else if (r > 255) r = 255;
    if (g < 0) g = 0; else if (g > 255) g = 255;
    if (b < 0) b = 0; else if (b > 255) b = 255;
    return new Color(r, g, b, c.A);
}

static int ParseFace(string s) {
    if (string.IsNullOrEmpty(s)) return -1;
    s = s.Trim().ToLower();
    if (s == "roman") return 1;
    if (s == "scifi" || s == "sci-fi" || s == "sci_fi" || s == "hud") return 2;
    if (s == "classic") return 0;
    return -1;
}

static Dictionary<string, string> Overlay(Dictionary<string, string> a, Dictionary<string, string> b) {
    var d = new Dictionary<string, string>();
    foreach (var kv in a) d[kv.Key] = kv.Value;
    foreach (var kv in b) {
        if (kv.Value != null && kv.Value.Length > 0) d[kv.Key] = kv.Value;
    }
    return d;
}

void EnsureLcdCds() {
    var map = new Dictionary<long, IMyTerminalBlock>();
    var flags = new Dictionary<long, int>();
    int f;
    for (int i = 0; i < _clockBlk.Count; i++) {
        var b = _clockBlk[i];
        if (b == null || b == Me) continue;
        map[b.EntityId] = b;
        flags.TryGetValue(b.EntityId, out f);
        flags[b.EntityId] = f | 1;
    }
    for (int i = 0; i < _grandBlk.Count; i++) {
        var b = _grandBlk[i];
        if (b == null || b == Me) continue;
        map[b.EntityId] = b;
        flags.TryGetValue(b.EntityId, out f);
        flags[b.EntityId] = f | 2;
    }
    var ev = LcdEffective();
    foreach (var id in map.Keys) {
        var b = map[id];
        int bits = flags[id];
        string next = ClockLcd.Ensure(b.CustomData, (bits & 1) != 0, (bits & 2) != 0, ev);
        if (next != (b.CustomData ?? "")) b.CustomData = next;
    }
}

Dictionary<string, string> LcdEffective() {
    var ev = new Dictionary<string, string>();
    ev["face"] = FaceName ?? "";
    ev["bezel"] = BezelName ?? "";
    ev["color"] = ColorName ?? "";
    ev["bg"] = ev["dial"] = ev["accent"] = ev["hands"] = ev["second"] = ev["text"] = ev["grandnum"] = "";
    ev["grandrot"] = GrandRot.ToString();
    var pb = KV(Me.CustomData);
    string[] keys = { "bg", "dial", "accent", "hands", "second", "text", "grandnum", "grandrot", "color", "face", "bezel" };
    for (int i = 0; i < keys.Length; i++) {
        string v;
        if (pb.TryGetValue(keys[i], out v) && v.Length > 0) ev[keys[i]] = v;
    }
    ev["face"] = FaceName ?? ev["face"];
    ev["bezel"] = BezelName ?? ev["bezel"];
    ev["color"] = ColorName ?? ev["color"];
    ev["grandrot"] = GrandRot.ToString();
    return ev;
}

Color GrandNumColor(Dictionary<string, string> d) {
    Color n = new Color(52, 38, 28);
    string v;
    if (d != null && d.TryGetValue("color", out v) && v.Length > 0) {
        v = v.Trim().ToLower();
        if (v != "none") n = ThemeAccent(v);
    }
    Over(d, "grandnum", ref n);
    return n;
}

static int ParseGrandRot(Dictionary<string, string> d) {
    if (d == null) return 0;
    string s;
    if (!d.TryGetValue("grandrot", out s) || s.Length == 0) return 0;
    int n;
    if (!int.TryParse(s, out n)) return 0;
    n %= 360;
    if (n < 0) n += 360;
    return (n == 90 || n == 180 || n == 270) ? n : 0;
}

const float GrandAspect = 1.28f * 0.36f;
const float GrandMargin = 0.03f;

struct GXform {
    public float Ox, Oy, Cx, Cy, Cos, Sin, Rad;
}

Vector2 XP(float x, float y) {
    x += _gx.Ox; y += _gx.Oy;
    if (_gx.Rad == 0f) return new Vector2(x, y);
    float dx = x - _gx.Cx, dy = y - _gx.Cy;
    return new Vector2(_gx.Cx + dx * _gx.Cos - dy * _gx.Sin, _gx.Cy + dx * _gx.Sin + dy * _gx.Cos);
}

void SetupGrandXform(float vx, float vy, float sw, float sh, int rot, out float fitW, out float fitH) {
    float boxW = (rot == 90 || rot == 270) ? sh : sw;
    float boxH = (rot == 90 || rot == 270) ? sw : sh;
    float innerW = boxW * (1f - 2f * GrandMargin);
    float innerH = boxH * (1f - 2f * GrandMargin);
    fitH = innerH;
    fitW = fitH * GrandAspect;
    if (fitW > innerW) { fitW = innerW; fitH = fitW / GrandAspect; }
    if (fitW < 8f) fitW = 8f;
    if (fitH < 8f) fitH = 8f;
    _gx.Ox = vx + (sw - fitW) * 0.5f;
    _gx.Oy = vy + (sh - fitH) * 0.5f;
    _gx.Cx = vx + sw * 0.5f;
    _gx.Cy = vy + sh * 0.5f;
    _gx.Rad = rot * ((float)Math.PI / 180f);
    _gx.Cos = (float)Math.Cos(_gx.Rad);
    _gx.Sin = (float)Math.Sin(_gx.Rad);
}

void DrawGrandfather(IMyTextSurface s, Dictionary<string, string> d, int ph) {
    var pal = DefPal(1);
    pal.Num = GrandNumColor(d);
    pal.Bg = new Color(16, 18, 22);
    float vx, vy, vw, vh;
    if (!Prep(s, pal.Bg, out vx, out vy, out vw, out vh)) return;
    s.ScriptForegroundColor = pal.Num;
    int rot = ParseGrandRot(d);
    float fitW, fitH;
    SetupGrandXform(vx, vy, vw, vh, rot, out fitW, out fitH);
    var frame = s.DrawFrame();
    DrawBg(ref frame, vx, vy, vw, vh, pal);
    DrawGrandfatherFace(ref frame, new Vector2(fitW, fitH), pal, ph);
    _gx = new GXform();
    frame.Dispose();
}

void WBox(ref MySpriteDrawFrame frame, float x, float y, float ww, float hh, Color c) {
    frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", XP(x, y), new Vector2(ww, hh), c, null, TextAlignment.CENTER, _gx.Rad));
}

void WCirc(ref MySpriteDrawFrame frame, float x, float y, float ww, float hh, Color c) {
    frame.Add(new MySprite(SpriteType.TEXTURE, "Circle", XP(x, y), new Vector2(ww, hh), c, null, TextAlignment.CENTER, _gx.Rad));
}

void WRing(ref MySpriteDrawFrame frame, float x, float y, float ww, float hh, Color c) {
    frame.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", XP(x, y), new Vector2(ww, hh), c, null, TextAlignment.CENTER, _gx.Rad));
}

void AddStroke(ref MySpriteDrawFrame frame, float x1, float y1, float x2, float y2, float th, Color col) {
    float dx = x2 - x1, dy = y2 - y1;
    float len = (float)Math.Sqrt(dx * dx + dy * dy);
    if (len < 0.5f) return;
    float rot = (float)Math.Atan2(dy, dx);
    frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple",
        XP((x1 + x2) * 0.5f, (y1 + y2) * 0.5f), new Vector2(len, th), col, null, TextAlignment.CENTER, rot + _gx.Rad));
}

void DrawRomanNum(ref MySpriteDrawFrame frame, string s, float cx, float cy, float h, Color col) {
    if (string.IsNullOrEmpty(s)) return;
    float th = Math.Max(1.8f, h * 0.16f);
    float gap = h * 0.14f;
    float w = 0f;
    for (int i = 0; i < s.Length; i++) w += (s[i] == 'I' ? h * 0.22f : h * 0.70f);
    w += gap * Math.Max(0, s.Length - 1);
    float x = cx - w * 0.5f;
    float top = cy - h * 0.5f, bot = cy + h * 0.5f;
    for (int i = 0; i < s.Length; i++) {
        char ch = s[i];
        float cw = ch == 'I' ? h * 0.22f : h * 0.70f;
        float px = x + cw * 0.5f;
        if (ch == 'I')
            AddStroke(ref frame, px, top, px, bot, th, col);
        else if (ch == 'V') {
            AddStroke(ref frame, px - cw * 0.46f, top, px, bot, th, col);
            AddStroke(ref frame, px + cw * 0.46f, top, px, bot, th, col);
        } else if (ch == 'X') {
            AddStroke(ref frame, px - cw * 0.42f, top, px + cw * 0.42f, bot, th, col);
            AddStroke(ref frame, px + cw * 0.42f, top, px - cw * 0.42f, bot, th, col);
        }
        x += cw + gap;
    }
}

void DrawFinial(ref MySpriteDrawFrame frame, float x, float yBase, float s, Color stem, Color brass) {
    float stemH = s * 0.50f;
    float ball = s * 0.82f;
    WBox(ref frame, x, yBase - stemH * 0.5f, Math.Max(1.6f, s * 0.20f), stemH, stem);
    float by = yBase - stemH - ball * 0.32f;
    WCirc(ref frame, x, by, ball, ball, brass);
    WCirc(ref frame, x, by - ball * 0.45f, ball * 0.38f, ball * 0.38f, brass);
}

void DrawPilasters(ref MySpriteDrawFrame frame, float xL, float xR, float cy, float colH, float colW, float capY, float baseY, float capH, Color woodLt, Color woodDk) {
    WBox(ref frame, xL, cy, colW, colH, woodLt);
    WBox(ref frame, xR, cy, colW, colH, woodLt);
    float cw = colW * 1.30f;
    float ch = capH * 1.45f;
    WBox(ref frame, xL, capY, cw, ch, woodLt);
    WBox(ref frame, xR, capY, cw, ch, woodLt);
    WBox(ref frame, xL, baseY, cw, ch, woodDk);
    WBox(ref frame, xR, baseY, cw, ch, woodDk);
}

void DrawGrandfatherFace(ref MySpriteDrawFrame frame, Vector2 sz, FacePal pal, int ph) {
    float w = sz.X, h = sz.Y;
    float bodyH = h * 0.96f;
    float caseW = Math.Min(w * 0.88f, bodyH * 0.36f);
    float cx = w * 0.5f;
    float top = (h - bodyH) * 0.5f;
    float bot = top + bodyH;
    Color wood = new Color(18, 10, 8);
    Color woodDk = new Color(8, 5, 4);
    Color woodMd = new Color(28, 16, 12);
    Color woodLt = new Color(42, 24, 16);
    Color brass = pal.Hub;
    float bonnetW = caseW * 1.16f;
    float waistW = caseW * 0.88f;
    float baseW = caseW * 1.28f;
    float dR = caseW * 0.34f;
    float footH = Math.Max(3f, bodyH * 0.022f);
    float plinthH = bodyH * 0.072f;
    float merlonH = bodyH * 0.026f;
    float cornH = bodyH * 0.046f;
    float waistMoldH = bodyH * 0.042f;
    float hoodH = dR * 2.88f;
    float cornTop = top + merlonH * 1.55f + caseW * 0.150f;
    float hoodTop = cornTop + cornH;
    float hoodBot = hoodTop + hoodH;
    float waistY = hoodBot;
    float trunkTop = waistY + waistMoldH;
    float plinthTop = bot - footH - plinthH;
    float minTrunk = bodyH * 0.28f;
    float used = (hoodTop - top) + hoodH + waistMoldH + plinthH + footH;
    if (used + minTrunk > bodyH) {
        hoodH = Math.Max(dR * 2.20f, bodyH - (hoodTop - top) - waistMoldH - plinthH - footH - minTrunk);
        hoodBot = hoodTop + hoodH;
        waistY = hoodBot;
        trunkTop = waistY + waistMoldH;
    }
    float footW = baseW * 0.14f;
    WBox(ref frame, cx - baseW * 0.42f, bot - footH * 0.5f, footW, footH, woodDk);
    WBox(ref frame, cx + baseW * 0.42f, bot - footH * 0.5f, footW, footH, woodDk);
    WBox(ref frame, cx - baseW * 0.42f, bot - footH * 0.82f, footW * 0.70f, footH * 0.40f, woodMd);
    WBox(ref frame, cx + baseW * 0.42f, bot - footH * 0.82f, footW * 0.70f, footH * 0.40f, woodMd);
    float pH = plinthH / 3f;
    WBox(ref frame, cx, plinthTop + plinthH - pH * 0.5f, baseW, pH, woodDk);
    WBox(ref frame, cx, plinthTop + plinthH - pH * 1.5f, baseW * 0.92f, pH, wood);
    WBox(ref frame, cx, plinthTop + pH * 0.5f, baseW * 0.84f, pH, woodMd);
    WBox(ref frame, cx, plinthTop, baseW * 0.84f, Math.Max(2f, bodyH * 0.006f), woodLt);
    float trunkBot = plinthTop;
    float trunkH = Math.Max(8f, trunkBot - trunkTop);
    float trunkCy = (trunkTop + trunkBot) * 0.5f;
    float hoodCy = (hoodTop + hoodBot) * 0.5f;
    WBox(ref frame, cx, trunkCy, waistW, trunkH + 2f, wood);
    WBox(ref frame, cx, hoodCy, bonnetW, hoodH + 2f, wood);
    float capW = bonnetW * 1.10f;
    float c1 = cornH * 0.30f, c2 = cornH * 0.35f, c3 = cornH * 0.35f;
    WBox(ref frame, cx, cornTop + c1 * 0.5f, capW, c1, woodLt);
    WBox(ref frame, cx, cornTop + c1 + c2 * 0.5f, capW * 0.94f, c2, woodMd);
    WBox(ref frame, cx, cornTop + cornH - c3 * 0.5f, capW * 0.88f, c3, wood);
    float merW = capW * 0.125f;
    float merPitch = capW * 0.195f;
    for (int i = -2; i <= 2; i++) {
        float mh = merlonH * (i == 0 ? 1.55f : (Math.Abs(i) == 2 ? 1.22f : 1f));
        float mx = cx + i * merPitch;
        WBox(ref frame, mx, cornTop - mh * 0.5f, merW, mh, woodLt);
        WBox(ref frame, mx, cornTop - Math.Max(1.4f, mh * 0.14f) * 0.5f, merW * 1.10f, Math.Max(1.4f, mh * 0.14f), woodMd);
    }
    DrawFinial(ref frame, cx, cornTop - merlonH * 1.55f, caseW * 0.115f, woodLt, brass);
    DrawFinial(ref frame, cx - 2f * merPitch, cornTop - merlonH * 1.22f, caseW * 0.085f, woodLt, brass);
    DrawFinial(ref frame, cx + 2f * merPitch, cornTop - merlonH * 1.22f, caseW * 0.085f, woodLt, brass);
    float colW = caseW * 0.078f;
    float capH = Math.Max(3f, bodyH * 0.011f);
    float hxL = cx - bonnetW * 0.5f + colW * 0.58f;
    float hxR = cx + bonnetW * 0.5f - colW * 0.58f;
    DrawPilasters(ref frame, hxL, hxR, hoodCy, hoodH - capH * 2.2f, colW, hoodTop + capH, hoodBot - capH, capH, woodLt, woodDk);
    float glassW = Math.Min(waistW - colW * 2.55f, caseW * 0.52f);
    float frameW = glassW * 1.16f;
    float archR = frameW * 0.5f;
    float glassTop = trunkTop + archR + bodyH * 0.008f;
    float glassBot = trunkBot - bodyH * 0.014f;
    float glassH = Math.Max(8f, glassBot - glassTop);
    float glassCy = (glassTop + glassBot) * 0.5f;
    Color glass = new Color(22, 26, 30);
    WCirc(ref frame, cx, glassTop, frameW, frameW, woodLt);
    WBox(ref frame, cx, glassCy, frameW, glassH, woodLt);
    float inW = glassW * 1.06f;
    WCirc(ref frame, cx, glassTop, inW, inW, woodDk);
    WBox(ref frame, cx, glassCy, inW, glassH * 0.98f, woodDk);
    WCirc(ref frame, cx, glassTop, glassW, glassW, glass);
    WBox(ref frame, cx, glassCy, glassW, glassH * 0.94f, glass);
    WRing(ref frame, cx, glassTop, frameW, frameW, woodMd);
    float txL = cx - waistW * 0.5f + colW * 0.58f;
    float txR = cx + waistW * 0.5f - colW * 0.58f;
    DrawPilasters(ref frame, txL, txR, trunkCy, trunkH * 0.90f, colW, trunkTop + capH, trunkBot - capH, capH, woodLt, woodDk);
    float wm = waistMoldH / 4f;
    WBox(ref frame, cx, waistY + wm * 0.5f, bonnetW * 1.04f, wm, woodLt);
    WBox(ref frame, cx, waistY + wm * 1.5f, bonnetW * 0.98f, wm, woodMd);
    WBox(ref frame, cx, waistY + wm * 2.5f, (bonnetW + waistW) * 0.50f, wm, wood);
    WBox(ref frame, cx, waistY + wm * 3.5f, waistW * 1.08f, wm, woodDk);
    float chX1 = cx - glassW * 0.34f, chX2 = cx + glassW * 0.34f;
    float chTop = glassTop + 2f;
    float w1Y = glassTop + glassH * 0.28f, w2Y = glassTop + glassH * 0.44f;
    float chTh = Math.Max(1.2f, caseW * 0.012f);
    WBox(ref frame, chX1, (chTop + w1Y) * 0.5f, chTh, w1Y - chTop, new Color(160, 140, 90));
    WBox(ref frame, chX2, (chTop + w2Y) * 0.5f, chTh, w2Y - chTop, new Color(160, 140, 90));
    float wtW = caseW * 0.09f, wtH = caseW * 0.16f;
    WBox(ref frame, chX1, w1Y + wtH * 0.4f, wtW, wtH, pal.Hub);
    WCirc(ref frame, chX1, w1Y, wtW, wtW * 0.7f, pal.Hub);
    WBox(ref frame, chX2, w2Y + wtH * 0.4f, wtW, wtH, Shade(pal.Hub, 0.85f));
    WCirc(ref frame, chX2, w2Y, wtW, wtW * 0.7f, Shade(pal.Hub, 0.85f));
    float pivX, pivY, rodLen, bobR, ampDeg;
    ClockPendulum.Setup(cx, glassTop, glassBot, glassW, caseW, bodyH, out pivX, out pivY, out rodLen, out bobR, out ampDeg);
    float swing = ClockPendulum.Swing(_pendT, ampDeg);
    float midX, midY, bobX, bobY, rodRot;
    ClockPendulum.Pose(pivX, pivY, rodLen, swing, out midX, out midY, out bobX, out bobY, out rodRot);
    float rodTh = Math.Max(1.4f, caseW * 0.016f);
    frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple",
        XP(midX, midY), new Vector2(rodLen, rodTh), pal.Hub, null, TextAlignment.CENTER, rodRot + _gx.Rad));
    WCirc(ref frame, bobX, bobY, bobR * 2f, bobR * 2f, pal.Hub);
    WRing(ref frame, bobX, bobY, bobR * 1.36f, bobR * 1.36f, Shade(pal.Hub, 1.25f));
    WCirc(ref frame, bobX, bobY, bobR * 0.64f, bobR * 0.64f, Shade(pal.Hub, 0.7f));
    float capPad = capH * 2.2f;
    float innerTop = hoodTop + capPad;
    float innerBot = hoodBot - capPad;
    float dialCy = (innerTop + innerBot) * 0.5f + dR * 0.285f;
    float lunR = dR * 0.62f;
    float lunCy = dialCy - dR * 0.95f;
    var sky = ph == 0 ? new Color(10, 14, 28) : new Color(70, 125, 185);
    WCirc(ref frame, cx, lunCy, lunR * 2f, lunR * 2f, sky);
    var ip = pal; ip.Dial = sky;
    DrawIcon(ref frame, cx, lunCy - lunR * 0.45f, lunR * 0.26f, ph, ip);
    WRing(ref frame, cx, lunCy, lunR * 2.06f, lunR * 2.06f, pal.Hub);
    DrawBezel(ref frame, cx, dialCy, dR, pal);
    string[] nums = { "XII", "III", "VI", "IX" };
    float[] ndeg = { 0f, 90f, 180f, 270f };
    float nR = dR * 0.62f;
    float nH = Math.Max(12f, dR * 0.22f);
    for (int i = 0; i < 4; i++) {
        float dx, dy, rot;
        ClockMath.HandVector(ndeg[i], out dx, out dy, out rot);
        DrawRomanNum(ref frame, nums[i], cx + dx * nR, dialCy + dy * nR, nH, pal.Num);
    }
    AddSpadeHand(ref frame, cx, dialCy, ClockMath.HourHandDeg(_t), dR * 0.48f, Math.Max(1.8f, dR * 0.030f), pal.Hand);
    AddSpadeHand(ref frame, cx, dialCy, ClockMath.MinuteHandDeg(_t), dR * 0.70f, Math.Max(1.4f, dR * 0.022f), pal.HandMin);
    AddHand(ref frame, cx, dialCy, ClockMath.SecondHandDeg(_t) + 180f, dR * 0.14f, Math.Max(1.0f, dR * 0.012f), pal.Second);
    AddHand(ref frame, cx, dialCy, ClockMath.SecondHandDeg(_t), dR * 0.74f, Math.Max(1.0f, dR * 0.012f), pal.Second);
    WCirc(ref frame, cx, dialCy, dR * 0.11f, dR * 0.11f, pal.Hub);
    WCirc(ref frame, cx, dialCy, dR * 0.06f, dR * 0.06f, pal.Pin);
}

string Status() {
    _sb.Clear();
    _sb.Append(Ver).Append('\n');
    if (!_photo) _sb.Append(NoPhoto).Append("\nlights on (night level)\n");
    else _sb.Append(ClockMath.FormatTime(_t, Hour12)).Append("  ").Append(ClockMath.PhaseName(ClockMath.Phase(_t, DawnHour, DuskHour, DawnSpan))).Append('\n');
    if (_photo) _sb.Append(_src).Append('\n');
    float day = (Learn && _learnedDay > 1f) ? _learnedDay : DayLength;
    _sb.Append("day ").Append(day.ToString("0.0")).Append("m");
    if (Learn && _learnedDay > 1f) _sb.Append(" learned");
    if (_sync.Length > 0) _sb.Append("  last ").Append(_sync);
    _sb.Append('\n');
    _sb.Append("clocks ").Append(_clocks.Count)
        .Append("  grands ").Append(_grands.Count)
        .Append("  lights ").Append(_lights.Count)
        .Append("  photocell ").Append(!_photo ? "NONE" : _st.Night || _st.Frozen ? "stalled" : "ok")
        .Append('\n');
    _sb.Append("face ").Append(FaceName);
    if (Face == 1) _sb.Append("  bezel ").Append(BezelName);
    if (ColorName.Length > 0) _sb.Append("  color ").Append(ColorName);
    if (Tint) _sb.Append("  tint");
    if (GrandRot != 0) _sb.Append("  grandRot ").Append(GrandRot);
    _sb.Append('\n');
    if (_clocks.Count == 0) _sb.Append("tag LCDs or a group [Clock] / Clock\n");
    if (_lights.Count == 0) _sb.Append("tag lights or a group [DayNight] / DayNight\n");
    if (_cmdN > 0) { _cmdN--; if (_cmd.Length > 0) _sb.Append(_cmd).Append('\n'); }
    _sb.Append(Runtime.LastRunTimeMs.ToString("0.00")).Append(" ms");
    return _sb.ToString();
}

void SaveStore() {
    Storage = "v1;t=" + _t.ToString("G17") + ";day=" + _learnedDay.ToString("G17")
        + ";off=" + _noonOff.ToString("G17")
        + ";haveOff=" + (_haveOff ? "1" : "0") + ";hadNoon=" + (_hadNoon ? "1" : "0")
        + ";side=" + _sl.Side + ";v=" + StoreVer;
}

void LoadStore() {
    if (string.IsNullOrEmpty(Storage)) return;
    var parts = Storage.Split(';');
    int ver = 0, side = 0;
    for (int i = 0; i < parts.Length; i++) {
        int eq = parts[i].IndexOf('=');
        if (eq <= 0) continue;
        string k = parts[i].Substring(0, eq), v = parts[i].Substring(eq + 1);
        double d; float f; int n;
        if (k == "t" && double.TryParse(v, out d)) _t = ClockMath.WrapDay(d);
        else if (k == "day" && float.TryParse(v, out f)) _learnedDay = f;
        else if (k == "off" && float.TryParse(v, out f)) _noonOff = f;
        else if (k == "haveOff") _haveOff = v == "1";
        else if (k == "hadNoon") _hadNoon = v == "1";
        else if (k == "side" && int.TryParse(v, out n)) side = n;
        else if (k == "v" && int.TryParse(v, out n)) ver = n;
    }
    if (ClockMath.StoreStale(ver)) { _haveOff = false; _noonOff = 0; _hadNoon = false; }
    _sl.Side = _haveOff ? side : 0;
    if (_hadNoon) _sinceNoon = 1e9; // a noon right after a recompile is still the first one
}

static Dictionary<string, string> KV(string text) {
    var d = new Dictionary<string, string>();
    if (string.IsNullOrEmpty(text)) return d;
    var lines = text.Replace("\r", "").Split('\n');
    for (int i = 0; i < lines.Length; i++) {
        string line = lines[i].Trim();
        if (line.Length == 0 || line[0] == '#') continue;
        int eq = line.IndexOf('=');
        if (eq <= 0) continue;
        d[line.Substring(0, eq).Trim().ToLower()] = line.Substring(eq + 1).Trim();
    }
    return d;
}
static float CfgF(Dictionary<string, string> d, string k, float def) {
    string s; float f;
    return d.TryGetValue(k, out s) && float.TryParse(s, out f) ? f : def;
}
static bool CfgB(Dictionary<string, string> d, string k, bool def) {
    string s;
    if (!d.TryGetValue(k, out s)) return def;
    return s.Equals("true", StringComparison.OrdinalIgnoreCase) || s == "1" || s.Equals("yes", StringComparison.OrdinalIgnoreCase);
}
static float ClampF(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
static Color ToC(ClockMath.CLColor c) { return new Color(c.R, c.G, c.B, c.A); }

// --- CLOCKPEND BEGIN ---
public static class ClockPendulum {
    public const float PeriodSec = 2f;
    public const float AmpWanted = 12f;
    public const float Aspect = 1.28f * 0.36f;
    public const float Margin = 0.03f;

    public static float Swing(double elapsed, float ampDeg) {
        return ampDeg * (float)Math.Sin(elapsed * 2.0 * Math.PI / PeriodSec);
    }

    // Window interior (matches DrawGrandfatherFace glass).
    public static void Glass(float w, float h,
        out float cx, out float glassTop, out float glassBot, out float glassW, out float caseW, out float bodyH) {
        bodyH = h * 0.96f;
        caseW = Math.Min(w * 0.88f, bodyH * 0.36f);
        cx = w * 0.5f;
        float top = (h - bodyH) * 0.5f;
        float bot = top + bodyH;
        float waistW = caseW * 0.88f;
        float dR = caseW * 0.34f;
        float footH = Math.Max(3f, bodyH * 0.022f);
        float plinthH = bodyH * 0.072f;
        float merlonH = bodyH * 0.026f;
        float cornH = bodyH * 0.046f;
        float waistMoldH = bodyH * 0.042f;
        float hoodH = dR * 2.88f;
        float cornTop = top + merlonH * 1.55f + caseW * 0.150f;
        float hoodTop = cornTop + cornH;
        float hoodBot = hoodTop + hoodH;
        float waistY = hoodBot;
        float trunkTop = waistY + waistMoldH;
        float plinthTop = bot - footH - plinthH;
        float minTrunk = bodyH * 0.28f;
        float used = (hoodTop - top) + hoodH + waistMoldH + plinthH + footH;
        if (used + minTrunk > bodyH) {
            hoodH = Math.Max(dR * 2.20f, bodyH - (hoodTop - top) - waistMoldH - plinthH - footH - minTrunk);
            hoodBot = hoodTop + hoodH;
            waistY = hoodBot;
            trunkTop = waistY + waistMoldH;
        }
        float trunkBot = plinthTop;
        float colW = caseW * 0.078f;
        glassW = Math.Min(waistW - colW * 2.55f, caseW * 0.52f);
        float frameW = glassW * 1.16f;
        float archR = frameW * 0.5f;
        glassTop = trunkTop + archR + bodyH * 0.008f;
        glassBot = trunkBot - bodyH * 0.014f;
    }

    public static void Setup(float cx, float glassTop, float glassBot, float glassW, float caseW, float bodyH,
        out float pivX, out float pivY, out float rodLen, out float bobR, out float ampDeg) {
        float half = glassW * 0.5f;
        float archTop = glassTop - half;
        float glassH = Math.Max(8f, glassBot - glassTop);
        float glassCy = (glassTop + glassBot) * 0.5f;
        float inBot = glassCy + glassH * 0.47f;
        float margin = Math.Max(2f, glassW * 0.05f);
        bobR = Math.Max(3f, caseW * 0.082f);
        pivX = cx;
        pivY = archTop + Math.Max(2.5f, glassW * 0.07f);
        ampDeg = AmpWanted;
        float clearBot = inBot - margin - bobR - pivY;
        if (clearBot < 8f) clearBot = Math.Max(4f, inBot - bobR - pivY);
        float sideRoom = half - margin - bobR;
        if (sideRoom < 1f) sideRoom = Math.Max(0.5f, half - bobR);
        float ampRad = ampDeg * (float)Math.PI / 180f;
        float sn = (float)Math.Sin(ampRad);
        float cs = (float)Math.Cos(ampRad);
        float maxRodBot = clearBot / Math.Max(0.5f, cs);
        float maxRodSide = sn > 1e-4f ? sideRoom / sn : maxRodBot;
        rodLen = clearBot * 0.88f;
        if (rodLen > maxRodBot) rodLen = maxRodBot;
        if (rodLen > maxRodSide) rodLen = maxRodSide;
        if (rodLen < 8f) rodLen = Math.Min(8f, Math.Max(1f, maxRodBot));
        if (rodLen * sn > sideRoom && rodLen > 0.1f) {
            float maxS = sideRoom / rodLen;
            if (maxS < 0f) maxS = 0f;
            if (maxS > 1f) maxS = 1f;
            ampDeg = (float)(Math.Asin(maxS) * 180.0 / Math.PI);
        }
    }

    // swingDeg = 0 hangs down (+Y). SquareSimple is horizontal at rot 0.
    public static void Pose(float pivX, float pivY, float rodLen, float swingDeg,
        out float midX, out float midY, out float bobX, out float bobY, out float rodRot) {
        double rad = swingDeg * Math.PI / 180.0;
        float dx = (float)Math.Sin(rad);
        float dy = (float)Math.Cos(rad);
        rodRot = (float)(Math.PI / 2.0 - rad);
        midX = pivX + dx * rodLen * 0.5f;
        midY = pivY + dy * rodLen * 0.5f;
        bobX = pivX + dx * rodLen;
        bobY = pivY + dy * rodLen;
    }

    public static bool BobInside(float bobX, float bobY, float bobR,
        float cx, float glassTop, float glassBot, float glassW) {
        float half = glassW * 0.5f;
        float glassH = Math.Max(8f, glassBot - glassTop);
        float glassCy = (glassTop + glassBot) * 0.5f;
        float inBot = glassCy + glassH * 0.47f;
        float archTop = glassTop - half;
        const float eps = 0.05f;
        if (bobY + bobR > inBot + eps) return false;
        if (bobY - bobR < archTop - eps) return false;
        if (Math.Abs(bobX - cx) + bobR > half + eps) return false;
        if (bobY - bobR < glassTop) {
            float dx = bobX - cx, dy = bobY - glassTop;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (dist + bobR > half + eps) return false;
        }
        return true;
    }

    public static void Fit(float sw, float sh, int rot,
        out float fitW, out float fitH, out float ox, out float oy, out float rad) {
        float boxW = (rot == 90 || rot == 270) ? sh : sw;
        float boxH = (rot == 90 || rot == 270) ? sw : sh;
        float innerW = boxW * (1f - 2f * Margin);
        float innerH = boxH * (1f - 2f * Margin);
        fitH = innerH;
        fitW = fitH * Aspect;
        if (fitW > innerW) { fitW = innerW; fitH = fitW / Aspect; }
        if (fitW < 8f) fitW = 8f;
        if (fitH < 8f) fitH = 8f;
        ox = (sw - fitW) * 0.5f;
        oy = (sh - fitH) * 0.5f;
        rad = rot * ((float)Math.PI / 180f);
    }

    public static void Xform(float x, float y, float ox, float oy, float cx, float cy, float rad, out float xo, out float yo) {
        x += ox; y += oy;
        if (rad == 0f) { xo = x; yo = y; return; }
        float c = (float)Math.Cos(rad), sn = (float)Math.Sin(rad);
        float dx = x - cx, dy = y - cy;
        xo = cx + dx * c - dy * sn;
        yo = cy + dx * sn + dy * c;
    }

    public static bool OnSurface(float x, float y, float r, float sw, float sh) {
        return x - r >= -0.5f && y - r >= -0.5f && x + r <= sw + 0.5f && y + r <= sh + 0.5f;
    }
}
// --- CLOCKPEND END ---
// --- CLOCKCFG BEGIN ---
public static class ClockCfg {
    // Lights keep their color unless tint=true (true/1/yes). Default false.
    public static bool TintFrom(Dictionary<string, string> d) {
        string s;
        if (d == null || !d.TryGetValue("tint", out s) || string.IsNullOrEmpty(s)) return false;
        return s.Equals("true", StringComparison.OrdinalIgnoreCase) || s == "1" || s.Equals("yes", StringComparison.OrdinalIgnoreCase);
    }
}
// --- CLOCKCFG END ---
// --- CLOCKTAG BEGIN ---
public static class ClockTag {
    // Block names need [Tag] or [Tag:N]; groups may also use the bare tag.
    public static bool HasTag(string n, string tag, out int idx) {
        return HasTag(n, tag, false, out idx);
    }

    public static bool HasTag(string n, string tag, bool allowBare, out int idx) {
        idx = -1;
        if (string.IsNullOrEmpty(n) || string.IsNullOrEmpty(tag)) return false;
        if (TryBracket(n, tag, out idx)) return true;
        return allowBare && TryBare(n, tag, out idx);
    }

    public static bool IsScanGroup(string name) {
        if (string.IsNullOrEmpty(name)) return false;
        if (name.IndexOf('[') >= 0) return true;
        int idx;
        return TryBare(name, "Clock", out idx)
            || TryBare(name, "DayNight", out idx)
            || TryBare(name, "Sun", out idx)
            || TryBare(name, "Grandfather", out idx);
    }

    static bool TryBracket(string n, string tag, out int idx) {
        idx = -1;
        int i = n.IndexOf("[" + tag, StringComparison.OrdinalIgnoreCase);
        if (i < 0) return false;
        int end = n.IndexOf(']', i);
        if (end < 0) return false;
        return ParseHead(n.Substring(i + 1, end - i - 1), tag, out idx);
    }

    static bool TryBare(string n, string tag, out int idx) {
        return ParseHead(n.Trim(), tag, out idx);
    }

    // Exact tag or tag:index, not a longer word ([Clockwise]).
    static bool ParseHead(string inner, string tag, out int idx) {
        idx = -1;
        if (string.IsNullOrEmpty(inner)) return false;
        int col = inner.IndexOf(':');
        if (col > 0) {
            int v;
            if (int.TryParse(inner.Substring(col + 1).Trim(), out v)) idx = v;
        }
        string head = col > 0 ? inner.Substring(0, col) : inner;
        return head.Equals(tag, StringComparison.OrdinalIgnoreCase);
    }
}
// --- CLOCKTAG END ---
// --- CLOCKMATH BEGIN ---
public static class ClockMath {
    public struct CLColor {
        public byte R, G, B, A;
        public CLColor(int r, int g, int b, int a = 255) {
            R = (byte)ClampI(r); G = (byte)ClampI(g); B = (byte)ClampI(b); A = (byte)ClampI(a);
        }
        static int ClampI(int v) { return v < 0 ? 0 : (v > 255 ? 255 : v); }
    }

    public static readonly CLColor NightZen = new CLColor(8, 12, 28);
    public static readonly CLColor NightHor = new CLColor(16, 22, 42);
    public static readonly CLColor DawnZen = new CLColor(40, 30, 70);
    public static readonly CLColor DawnHor = new CLColor(255, 120, 50);
    public static readonly CLColor DayZen = new CLColor(40, 110, 190);
    public static readonly CLColor DayHor = new CLColor(140, 190, 230);
    public static readonly CLColor DuskZen = new CLColor(30, 20, 60);
    public static readonly CLColor DuskHor = new CLColor(255, 90, 40);

    // Night rule as BaseOS: elevation under 0.02 rad (1.15 deg).
    public const float NightEl = 0.02f;
    public static bool SunLow(float elRad) { return elRad < NightEl; }
    // Lights with no photocell: on, steady, never below 0.35.
    public static float SafeLight(float nightBright) { return nightBright > 0.35f ? nightBright : 0.35f; }

    public static double WrapDay(double t) {
        t %= 86400.0;
        if (t < 0) t += 86400.0;
        return t;
    }
    public static double WrapSigned(double t) {
        t %= 86400.0;
        if (t > 43200.0) t -= 86400.0;
        if (t < -43200.0) t += 86400.0;
        return t;
    }
    public static float Norm360(float d) {
        while (d < 0) d += 360f;
        while (d >= 360f) d -= 360f;
        return d;
    }

    public static float HourHandDeg(double t) {
        t = WrapDay(t);
        return (float)(((t / 3600.0) % 12.0) * 30.0);
    }
    public static float MinuteHandDeg(double t) {
        t = WrapDay(t);
        return (float)(((t / 60.0) % 60.0) * 6.0);
    }
    public static float SecondHandDeg(double t) {
        t = WrapDay(t);
        return (float)((t % 60.0) * 6.0);
    }

    public static void HandVector(float degFrom12, out float dx, out float dy, out float rot) {
        double rad = degFrom12 * Math.PI / 180.0;
        dx = (float)Math.Sin(rad);
        dy = (float)(-Math.Cos(rad));
        rot = (float)(rad - Math.PI / 2.0);
    }

    public static float ClampSpan(float dawn, float dusk, float span) {
        float day = dusk - dawn;
        if (day <= 0) day += 24f;
        float max = day * 0.49f;
        if (span < 0.05f) span = 0.05f;
        if (span > max) span = max;
        return span;
    }

    // 0 night, 1 dawn, 2 day, 3 dusk
    public static int Phase(double t, float dawnHour, float duskHour, float span) {
        span = ClampSpan(dawnHour, duskHour, span);
        float h = (float)(WrapDay(t) / 3600.0);
        if (h >= dawnHour && h < dawnHour + span) return 1;
        if (h >= duskHour - span && h < duskHour) return 3;
        if (h >= dawnHour + span && h < duskHour - span) return 2;
        return 0;
    }
    public static string PhaseName(int p) {
        return p == 1 ? "DAWN" : (p == 2 ? "DAY" : (p == 3 ? "DUSK" : "NIGHT"));
    }

    public static void LightAt(double t, float dawnHour, float duskHour, float span,
        float dayDim, float duskBright, float nightBright,
        CLColor dayC, CLColor duskC, CLColor nightC,
        out float intensity, out CLColor color) {
        span = ClampSpan(dawnHour, duskHour, span);
        float h = (float)(WrapDay(t) / 3600.0);
        float dawn0 = dawnHour, dawn1 = dawnHour + span;
        float dusk0 = duskHour - span, dusk1 = duskHour;
        if (h >= dawn0 && h < dawn1) {
            float x = (h - dawn0) / span;
            if (x < 0.5f) LerpLight(nightBright, nightC, duskBright, duskC, x * 2f, out intensity, out color);
            else LerpLight(duskBright, duskC, dayDim, dayC, (x - 0.5f) * 2f, out intensity, out color);
        } else if (h >= dusk0 && h < dusk1) {
            float x = (h - dusk0) / span;
            if (x < 0.5f) LerpLight(dayDim, dayC, duskBright, duskC, x * 2f, out intensity, out color);
            else LerpLight(duskBright, duskC, nightBright, nightC, (x - 0.5f) * 2f, out intensity, out color);
        } else if (h >= dawn1 && h < dusk0) {
            intensity = dayDim; color = dayC;
        } else {
            intensity = nightBright; color = nightC;
        }
    }

    static void LerpLight(float i0, CLColor c0, float i1, CLColor c1, float x, out float intensity, out CLColor color) {
        intensity = Lerp(i0, i1, x);
        color = Lerp(c0, c1, x);
    }

    public static void SkyColors(double t, float dawnHour, float duskHour, float span, out CLColor zenith, out CLColor horizon) {
        span = ClampSpan(dawnHour, duskHour, span);
        float h = (float)(WrapDay(t) / 3600.0);
        float dawn0 = dawnHour, dawn1 = dawnHour + span;
        float dusk0 = duskHour - span, dusk1 = duskHour;
        if (h >= dawn0 && h < dawn1) {
            float x = (h - dawn0) / span;
            if (x < 0.5f) { zenith = Lerp(NightZen, DawnZen, x * 2f); horizon = Lerp(NightHor, DawnHor, x * 2f); }
            else { zenith = Lerp(DawnZen, DayZen, (x - 0.5f) * 2f); horizon = Lerp(DawnHor, DayHor, (x - 0.5f) * 2f); }
        } else if (h >= dusk0 && h < dusk1) {
            float x = (h - dusk0) / span;
            if (x < 0.5f) { zenith = Lerp(DayZen, DuskZen, x * 2f); horizon = Lerp(DayHor, DuskHor, x * 2f); }
            else { zenith = Lerp(DuskZen, NightZen, (x - 0.5f) * 2f); horizon = Lerp(DuskHor, NightHor, (x - 0.5f) * 2f); }
        } else if (h >= dawn1 && h < dusk0) {
            zenith = DayZen; horizon = DayHor;
        } else {
            zenith = NightZen; horizon = NightHor;
        }
    }

    // Real-world seconds of daylight for a configured dayLength (minutes).
    public static double DaylightSec(float dayLengthMin, float dawnHour, float duskHour) {
        float span = duskHour - dawnHour;
        if (span <= 0f) span += 24f;
        if (dayLengthMin < 1f) dayLengthMin = 1f;
        return Math.Max(60.0, dayLengthMin * 60.0 * (span / 24f));
    }

    // Scale-free time from output (or elevation) and its slope.
    // raw ≈ A sin(πx), rawDot ≈ A π cos(πx) / daylightSec; A cancels.
    // x=0 at dawn, x=1 at dusk. Returns -1 if there is no signal.
    public static double TimeFromSlope(float raw, float rawDot, float dawnHour, float duskHour, double daylightSec) {
        if (raw < 0f) raw = 0f;
        if (daylightSec < 1) daylightSec = 1;
        if (raw < 1e-8f && Math.Abs(rawDot) < 1e-8f) return -1;
        double x = Math.Atan2(raw, rawDot * daylightSec / Math.PI) / Math.PI;
        if (x < 0) x = 0;
        if (x > 1) x = 1;
        float day = duskHour - dawnHour;
        if (day <= 0) day += 24f;
        return WrapDay((dawnHour + x * day) * 3600.0);
    }

    // Time of day from el and slope, whole day (A cancels). Below the horizon: depth + side
    // (bottom = midnight, rising ends at dawnHour, falling starts at duskHour).
    public static double TimeFromEl(float el, float dot, float dawnHour, float duskHour, double daylightSec) {
        if (el >= 0f) return TimeFromSlope(el, dot, dawnHour, duskHour, daylightSec);
        double span = duskHour - dawnHour; if (span <= 0) span += 24.0;
        double psi = Math.Atan2(-el, dot * Math.Max(1.0, daylightSec) / Math.PI);
        return WrapDay((dawnHour - psi / Math.PI * (24.0 - span)) * 3600.0);
    }

    // Shown time is over 4 h away from a sun clearly (20 deg) under the horizon.
    public static bool GrossConflict(double t, float el, float dot, float dawnHour, float duskHour, double daylightSec) {
        return el < -DeepEl && Math.Abs(WrapSigned(TimeFromEl(el, dot, dawnHour, duskHour, daylightSec) - t)) > 14400.0;
    }

    // Rising is before noon, falling after: keep slope time >= 30 min from noon on its side.
    public static double SideClamp(double est, int side, float dawn, float dusk) {
        double h = est / 3600.0, mid = (dawn + dusk) / 2.0;
        if (est < 0 || side == 0 || dusk <= dawn) return est;
        if (side > 0 && h > mid - 0.5 && h < dusk) return (mid - 0.5) * 3600.0;
        if (side < 0 && h >= dawn && h < mid + 0.5) return (mid + 0.5) * 3600.0;
        return est;
    }

    // Pull toward a slope time (err = est - t): forward only, 5 min dead band, over 3 h distrust.
    public static double NudgeAmount(double err) {
        if (err <= 300.0 || err > 10800.0) return 0;
        return err * (err > 1200.0 ? 0.25 : 0.08);
    }

    // Storage without v=128 or newer predates the photocell-only offset.
    public static bool StoreStale(int ver) { return ver < 128; }

    // True when a known time of day contradicts the sun's direction: AM while it sinks,
    // PM while it climbs. Ignores the hour either side of noon and midnight.
    public static bool SideConflict(double t, int side) {
        double h = WrapDay(t) / 3600.0;
        if (side > 0) return h > 13.0 && h < 23.0;
        if (side < 0) return h > 1.0 && h < 11.0;
        return false;
    }

    // Never run the displayed clock backwards: behind shown = keep advancing.
    public static double HoldForward(double shown, double candidate, double dt, double daySec) {
        if (WrapSigned(candidate - shown) < 0)
            return WrapDay(shown + dt * (86400.0 / Math.Max(60.0, daySec)));
        return WrapDay(candidate);
    }

    // Blend a measured cycle (minutes) into the learned day; reject outliers.
    public static float LearnDay(float prevMin, float measuredMin, float nominalMin) {
        float basis = prevMin > 1f ? prevMin : nominalMin;
        if (measuredMin < 20f || measuredMin > 600f) return basis > 1f ? basis : nominalMin;
        if (basis >= 30f) {
            float lo = basis * 0.8f, hi = basis * 1.2f;
            if (measuredMin < lo || measuredMin > hi) return basis;
        }
        if (prevMin > 1f) return prevMin * 0.55f + measuredMin * 0.45f;
        return measuredMin;
    }

    public static string FormatTime(double t, bool hour12) {
        t = WrapDay(t);
        int ih = (int)(t / 3600.0) % 24;
        int im = (int)((t / 60.0) % 60.0);
        int isec = (int)(t % 60.0);
        if (!hour12) return Pad(ih) + ":" + Pad(im) + ":" + Pad(isec);
        string ap = ih >= 12 ? "PM" : "AM";
        int h = ih % 12; if (h == 0) h = 12;
        return Pad(h) + ":" + Pad(im) + ":" + Pad(isec) + " " + ap;
    }
    static string Pad(int n) { return n < 10 ? "0" + n : n.ToString(); }

    public static float Lerp(float a, float b, float t) {
        if (t < 0) t = 0; if (t > 1) t = 1;
        return a + (b - a) * t;
    }
    public static CLColor Lerp(CLColor a, CLColor b, float t) {
        return new CLColor(
            (int)(Lerp(a.R, b.R, t) + 0.5f),
            (int)(Lerp(a.G, b.G, t) + 0.5f),
            (int)(Lerp(a.B, b.B, t) + 0.5f),
            (int)(Lerp(a.A, b.A, t) + 0.5f));
    }

    public static bool TryParseColor(string s, out CLColor c) {
        c = new CLColor(255, 255, 255);
        if (string.IsNullOrEmpty(s)) return false;
        var p = s.Split(',');
        if (p.Length < 3) return false;
        int r, g, b, a = 255;
        if (!int.TryParse(p[0].Trim(), out r) || !int.TryParse(p[1].Trim(), out g) || !int.TryParse(p[2].Trim(), out b))
            return false;
        if (p.Length > 3) int.TryParse(p[3].Trim(), out a);
        c = new CLColor(r, g, b, a);
        return true;
    }
    // Stall: Night = el still (0.2 deg / 30 s) under stallEl; Frozen = aim vector still.
    public const float StallMove = 0.0035f; // 0.2 deg
    // Under -20 deg only a 360 deg cell can point: a flat nadir is real night, not a parked hinge.
    public const float DeepEl = 0.35f;
    public static double StallWin(double daySec) { return Math.Max(30.0, 0.5 / (360.0 / Math.Max(60.0, daySec))); }
    public class Stall {
        public bool Night, Frozen, Ready;
        bool _init, _ed, _vd;
        double _age, _te, _tv, _x, _y, _z;
        float _el;
        public void Restart() { _init = Night = Frozen = Ready = _ed = _vd = false; _age = 0; }
        public void Feed(double x, double y, double z, float el, double dt, double daySec, float stallEl) {
            if (!_init) { _init = true; _x = x; _y = y; _z = z; _el = el; _age = _te = _tv = 0; return; }
            double win = StallWin(daySec);
            _age += dt; _te += dt; _tv += dt;
            if (Math.Abs(el - _el) >= StallMove) { _ed = false; _el = el; _te = 0; }
            else if (_te >= win) { _ed = true; _te = 0; }
            double dot = Math.Max(-1.0, Math.Min(1.0, x * _x + y * _y + z * _z));
            if (Math.Acos(dot) >= StallMove) { _vd = false; _x = x; _y = y; _z = z; _tv = 0; }
            else if (_tv >= win) { _vd = true; _tv = 0; }
            Ready = _age >= win;
            Frozen = _vd;
            Night = _ed && el < stallEl && el > -DeepEl;
        }
    }

    // Sun slope + rising/falling side (4 s windows, 3 votes), plus one-time slope snap.
    public class SunSync {
        public const double WinSec = 4, ConflictSec = 60;
        public const int SnapWins = 3, SnapAnyWins = 6;
        public int Side, SidePrev, Win, Cross, SlopeWin, SSide, Flat, SnapWin;
        public float ElDot, RDot;
        public bool Snapped, Flip, Anchored, Refined;
        public double SlopeSec = 30;
        public bool SlopeOk { get { return SSide != 0 && (Side == 0 || Side == SSide); } }
        double _wt, _mis, _st, _clk;
        float _ref, _pel;
        float[] _re = new float[5]; double[] _rt = new double[5];
        int _hold, _votes;

        public void Restart(float el) { _ref = _pel = _re[0] = el; _rt[0] = _clk; _wt = _st = 0; Win = SlopeWin = SSide = Flat = SnapWin = 0; Cross = 0; ElDot = RDot = 0; _hold = _votes = 0; _mis = 0; Snapped = Anchored = Refined = false; }
        public void ClearSide() { Side = SidePrev = 0; }

        public void Feed(float el, double dt) {
            Flip = false;
            Cross = _pel < 0f && el >= 0f ? 1 : (_pel >= 0f && el < 0f ? -1 : 0); _pel = el; // horizon crossing this tick
            _wt += dt; _st += dt; _clk += dt;
            // Slope over SlopeSec (30 s), not 4 s: a stepped rotor reads 0 in short windows, and 0
            // slope = noon. ElDot = steeper of the last window and the last 1-4 (RDot); SSide from it, 0 = still.
            if (_st >= SlopeSec) {
                for (int i = 4; i > 0; i--) { _re[i] = _re[i - 1]; _rt[i] = _rt[i - 1]; }
                _re[0] = el; _rt[0] = _clk; _st = 0; SlopeWin++;
                int n = SlopeWin < 4 ? SlopeWin : 4;
                float d1 = el - _re[1], dn = el - _re[n];
                RDot = dn / (float)(_rt[0] - _rt[n]);
                ElDot = d1 / (float)(_rt[0] - _rt[1]);
                float dc = d1;
                if (Math.Abs(RDot) > Math.Abs(ElDot)) { ElDot = RDot; dc = dn; }
                SSide = Math.Abs(dc) >= StallMove ? (dc > 0 ? 1 : -1) : 0;
                Flat = Math.Abs(d1) < StallMove ? Flat + 1 : 0;
            }
            if (_wt < WinSec) return;
            float d = el - _ref;
            _ref = el; _wt = 0; Win++;
            if (Math.Abs(d) <= 0.0005f) return;
            int s = d > 0 ? 1 : -1;
            if (s == _hold) _votes++;
            else { _hold = s; _votes = 1; }
            if (_votes >= 3 && s != Side) { SidePrev = Side; Side = s; Flip = true; }
        }

        // Once per arming: time from elevation + a trusted slope (it moved, agrees with any confirmed
        // side). Deep (under -20 deg) also when flat 60 s; near-peak fallback: no side, el above stallEl,
        // flat 90 s. Never on a parked/stalled cell or before one stall window. -1 = not yet.
        public double TrySnap(float el, float dawn, float dusk, double daylightSec, Stall st, float stallEl) {
            if (Snapped || Win < SnapWins || SlopeWin < 1 || !st.Ready || st.Night || st.Frozen) return -1;
            bool ok = SlopeOk || (el < -DeepEl && Flat >= 2) || (Side == 0 && el >= stallEl && Flat >= 3);
            if (!ok) return -1;
            double est = SideClamp(TimeFromEl(el, ElDot, dawn, dusk, daylightSec), SSide, dawn, dusk);
            if (est >= 0) { Snapped = true; SnapWin = SlopeWin; }
            return est;
        }

        // Once, 2 min after a snap, correct if over 15 min off (may go back). -1 = no.
        public double Refine(double t, float el, float dawn, float dusk, double daylightSec) {
            if (!Snapped || Anchored || Refined || SlopeWin - SnapWin < 4 || !SlopeOk) return -1;
            Refined = true;
            double est = SideClamp(TimeFromEl(el, RDot, dawn, dusk, daylightSec), SSide, dawn, dusk);
            return est >= 0 && Math.Abs(WrapSigned(est - t)) > 900.0 ? est : -1;
        }

        // True after displayed time contradicts the sun for ConflictSec.
        public bool Conflict(double t, double dt, float el = 0f, float dawn = 6f, float dusk = 18f, double dl = 3600) {
            if (Win < SnapWins || !(SideConflict(t, Side) || GrossConflict(t, el, ElDot, dawn, dusk, dl))) { _mis = 0; return false; }
            _mis += dt;
            return _mis >= ConflictSec;
        }
    }
}
// --- CLOCKMATH END ---
// --- CLOCKPAL BEGIN ---
public static class ClockPal {
    public static readonly ClockMath.CLColor BrassRim = new ClockMath.CLColor(138, 114, 74);
    // Dark walnut, same family as the grandfather case (lighter in game).
    public static readonly ClockMath.CLColor WoodRim = new ClockMath.CLColor(32, 18, 12);

    public static bool IsWood(Dictionary<string, string> d) {
        string v;
        return d != null && d.TryGetValue("bezel", out v) && v.Trim().Equals("wood", StringComparison.OrdinalIgnoreCase);
    }

    public static bool HasAccent(Dictionary<string, string> d) {
        string v;
        ClockMath.CLColor c;
        return d != null && d.TryGetValue("accent", out v) && !string.IsNullOrEmpty(v) && ClockMath.TryParseColor(v, out c);
    }

    // Roman bezel: accent= wins, else wood or brass. color= is ignored.
    public static ClockMath.CLColor RomanRim(Dictionary<string, string> d) {
        ClockMath.CLColor c;
        if (HasAccent(d) && ClockMath.TryParseColor(d["accent"], out c)) return c;
        return IsWood(d) ? WoodRim : BrassRim;
    }

    // Named accents, same RGB as Gauges + Radar 1.2 / ClockLights.
    // Unknown names (and "none") fall back to cyan, as in BaseOS.
    public static ClockMath.CLColor ThemeAccent(string name) {
        if (name == null) name = "";
        name = name.Trim().ToLower();
        if (name == "violet") return new ClockMath.CLColor(70, 120, 255);
        if (name == "purple") return new ClockMath.CLColor(150, 80, 255);
        if (name == "blue") return new ClockMath.CLColor(0, 120, 255);
        if (name == "green") return new ClockMath.CLColor(0, 200, 80);
        if (name == "amber") return new ClockMath.CLColor(255, 160, 30);
        if (name == "orange") return new ClockMath.CLColor(255, 100, 20);
        return new ClockMath.CLColor(0, 230, 220);
    }
}
// --- CLOCKPAL END ---
// --- CLOCKLCD BEGIN ---
public static class ClockLcd {
    public const string Section = "ClockLights";
    public const string Header =
        "[ClockLights]\n"
        + "# Per-LCD overrides. Fill in a value to override the PB for this screen.\n"
        + "# Leave blank to use the programmable block's setting.\n";
    public static readonly string[] ClockKeys = { "face", "bezel", "clockcolor", "bg", "dial", "accent", "hands", "second", "text" };
    public static readonly string[] GrandKeys = { "grandnum", "grandrot" };

    public static bool IsSection(string line, out string name) {
        name = "";
        if (string.IsNullOrEmpty(line)) return false;
        string t = line.Trim();
        if (t.Length < 3 || t[0] != '[' || t[t.Length - 1] != ']') return false;
        name = t.Substring(1, t.Length - 2).Trim();
        return name.Length > 0;
    }

    public static bool TryLineKey(string line, out string key, out string val, out bool commented) {
        key = ""; val = ""; commented = false;
        if (string.IsNullOrEmpty(line)) return false;
        string t = line.Trim();
        if (t.Length == 0) return false;
        if (t[0] == '#') { commented = true; t = t.Substring(1).Trim(); }
        if (t.Length == 0 || t[0] == '[') return false;
        int eq = t.IndexOf('=');
        if (eq <= 0) return false;
        key = t.Substring(0, eq).Trim().ToLower();
        val = t.Substring(eq + 1).Trim();
        return key.Length > 0;
    }

    public static bool HasSection(string cd) {
        if (string.IsNullOrEmpty(cd)) return false;
        var lines = cd.Replace("\r", "").Split('\n');
        for (int i = 0; i < lines.Length; i++) {
            string name;
            if (IsSection(lines[i], out name) && name.Equals(Section, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static string KeyLabel(string key) {
        if (key == "grandnum") return "grandNum";
        if (key == "grandrot") return "grandRot";
        if (key == "clockcolor") return "clockColor";
        return key;
    }

    static string LooseVal(string cd, string key) {
        if (string.IsNullOrEmpty(cd)) return null;
        var lines = cd.Replace("\r", "").Split('\n');
        string sec = "";
        string found = null;
        for (int i = 0; i < lines.Length; i++) {
            string name, k, val; bool com;
            if (IsSection(lines[i], out name)) { sec = name; continue; }
            if (sec.Length != 0) continue;
            if (!TryLineKey(lines[i], out k, out val, out com) || com) continue;
            if (k == key) found = val;
        }
        return found;
    }

    // Exclusive ClockLights keys safe to migrate from loose lines.
    // color is shared with BaseOS, so a loose color= is not assumed ours.
    public static bool IsExclusive(string key) {
        return key != "color" && (IsClockKey(key) || IsGrandKey(key));
    }
    public static bool IsClockKey(string key) {
        for (int i = 0; i < ClockKeys.Length; i++) if (ClockKeys[i] == key) return true;
        return false;
    }
    public static bool IsGrandKey(string key) {
        for (int i = 0; i < GrandKeys.Length; i++) if (GrandKeys[i] == key) return true;
        return false;
    }

    static HashSet<string> SectionKeys(string cd) {
        var have = new HashSet<string>();
        if (string.IsNullOrEmpty(cd)) return have;
        var lines = cd.Replace("\r", "").Split('\n');
        string sec = "";
        for (int i = 0; i < lines.Length; i++) {
            string name, k, val; bool com;
            if (IsSection(lines[i], out name)) { sec = name; continue; }
            if (!sec.Equals(Section, StringComparison.OrdinalIgnoreCase)) continue;
            if (TryLineKey(lines[i], out k, out val, out com)) have.Add(k == "color" ? "clockcolor" : k);
        }
        return have;
    }

    // Per-LCD overrides: [ClockLights] section if present, else loose keys. Empty inherits PB.
    public static Dictionary<string, string> Parse(string cd) {
        var d = new Dictionary<string, string>();
        if (string.IsNullOrEmpty(cd)) return d;
        bool has = HasSection(cd);
        var lines = cd.Replace("\r", "").Split('\n');
        string sec = "";
        for (int i = 0; i < lines.Length; i++) {
            string name, k, val; bool com;
            if (IsSection(lines[i], out name)) { sec = name; continue; }
            if (!TryLineKey(lines[i], out k, out val, out com) || com || val.Length == 0) continue;
            bool inOurs = sec.Equals(Section, StringComparison.OrdinalIgnoreCase);
            bool loose = sec.Length == 0;
            if (!(has ? inOurs : loose)) continue;
            if (k == "clockcolor") d["color"] = val;
            else if (k == "color" && d.ContainsKey("color")) continue; // clockColor wins
            else d[k] = val;
        }
        return d;
    }

    public static string Ensure(string cd, bool clock, bool grand, Dictionary<string, string> ev) {
        if (!clock && !grand) return cd ?? "";
        if (cd == null) cd = "";
        cd = Uncomment(cd);
        var have = SectionKeys(cd);
        var add = new StringBuilder();
        if (clock) AppendMissing(add, have, ClockKeys, ev, cd);
        if (grand) AppendMissing(add, have, GrandKeys, ev, cd);
        if (add.Length == 0) return cd;
        if (!HasSection(cd)) {
            string block = Header + add;
            if (cd.Trim().Length == 0) return block;
            return cd.TrimEnd() + "\n" + block;
        }
        return InsertIntoSection(cd, add.ToString());
    }

    // 1.2.3 and earlier wrote "# key=snapshot"; turn those into blank "key=" lines.
    public static string Uncomment(string cd) {
        if (string.IsNullOrEmpty(cd) || !HasSection(cd)) return cd ?? "";
        var lines = cd.Replace("\r", "").Split('\n');
        string sec = ""; bool changed = false;
        for (int i = 0; i < lines.Length; i++) {
            string name, k, val; bool com;
            if (IsSection(lines[i], out name)) { sec = name; continue; }
            if (!sec.Equals(Section, StringComparison.OrdinalIgnoreCase)) continue;
            if (lines[i].Trim().StartsWith("# Per-LCD overrides. Uncomment")) {
                lines[i] = "# Per-LCD overrides. Fill in a value to override the PB for this screen."; changed = true; continue;
            }
            if (lines[i].Trim().StartsWith("# Blank or commented = inherit")) {
                lines[i] = "# Leave blank to use the programmable block's setting."; changed = true; continue;
            }
            if (!TryLineKey(lines[i], out k, out val, out com) || !com) continue;
            if (k == "color") k = "clockcolor";
            if (!IsClockKey(k) && !IsGrandKey(k)) continue;
            lines[i] = KeyLabel(k) + "="; changed = true;
        }
        return changed ? string.Join("\n", lines) : cd;
    }

    static void AppendMissing(StringBuilder add, HashSet<string> have, string[] keys, Dictionary<string, string> ev, string cd) {
        for (int i = 0; i < keys.Length; i++) {
            string key = keys[i];
            if (have.Contains(key)) continue;
            string shown = "";
            if (ev != null) ev.TryGetValue(key, out shown);
            if (shown == null) shown = "";
            // Keep an existing loose exclusive override by writing it active in the section.
            if (IsExclusive(key)) {
                string loose = LooseVal(cd, key);
                if (loose != null && loose.Length > 0) {
                    add.Append(KeyLabel(key)).Append('=').Append(loose).Append('\n');
                    continue;
                }
            }
            add.Append(KeyLabel(key)).Append("=\n");
        }
    }

    static string InsertIntoSection(string cd, string add) {
        var lines = cd.Replace("\r", "").Split('\n');
        int start = -1, end = lines.Length;
        for (int i = 0; i < lines.Length; i++) {
            string name;
            if (!IsSection(lines[i], out name)) continue;
            if (start < 0 && name.Equals(Section, StringComparison.OrdinalIgnoreCase)) start = i;
            else if (start >= 0) { end = i; break; }
        }
        var sb = new StringBuilder();
        int last = end;
        while (last > 0 && lines[last - 1].Trim().Length == 0) last--;
        for (int i = 0; i < last; i++) sb.Append(lines[i]).Append('\n');
        sb.Append(add);
        for (int i = end; i < lines.Length; i++) sb.Append(lines[i]).Append('\n');
        string outp = sb.ToString();
        if (!outp.EndsWith("\n")) outp += "\n";
        return outp;
    }
}
// --- CLOCKLCD END ---

