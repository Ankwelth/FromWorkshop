const string Tg = "[Dash]", RTg = "[Radar]", LTg = "[Dash Radar]";
const string Ver = "Gauges + Radar 1.2.1";
int Surf, RSurf, ASurf, _n;
double _mph, _alt, _g, _twr, _h2p = -1, _bp = -1, _jp, _t, _lp = -99;
bool _ha, _fl, _pu, _wa, _nh, Alarm = true, Hz = true;
float PullUp = 5f, _hp, _hr;
int _ob, _hm, _en;
string _ex = "", _hk = "";
Vector2 _hv;
List<IMySoundBlock> _snd = new List<IMySoundBlock>();
float SpdMax = 225f, AltMax = 10000f, H2Warn = 25f, BatWarn = 20f, TwrWarn = 1.3f, TwrMax = 3f, RRange = 2000f, Sweep = 3f, _sa, _pa, CamR = 5000f, Cone = 30f, Keep = 5f;
bool Net = true, Rocks, Gg = true;
string NetCh = "Dash.Radar";
int NetMax = 30;
double _nt;
IMyBroadcastListener _nl;
List<IMyCameraBlock> _cam = new List<IMyCameraBlock>();
class Sr { public IMyMotorStator R; public int D = 1, C; public int[] K = new int[0], B = new int[0]; public List<Vector3D> F = new List<Vector3D>(); public List<IMyCameraBlock> G = new List<IMyCameraBlock>(); }
List<Sr> _sr = new List<Sr>();
Dictionary<IMyMotorStator, Sr> _sm = new Dictionary<IMyMotorStator, Sr>();
Sr[] _co = new Sr[0];
int[] _cx = new int[0];
double[] _ls = new double[0];
int[] _cg = new int[0];
float[] _aa = new float[0], _ap = new float[0];
float _ad = 1, _fd = 3;
double _w;
float SRpm = 5f;
int Rows = 3;
bool PbScr = true;
double _rT;
IMyShipController _c;
List<IMyThrust> _thr = new List<IMyThrust>();
List<IMyGasTank> _h2 = new List<IMyGasTank>();
List<IMyBatteryBlock> _bat = new List<IMyBatteryBlock>();
List<IMyJumpDrive> _jd = new List<IMyJumpDrive>();
List<IMyTerminalBlock> _src = new List<IMyTerminalBlock>();
List<IMyTextSurface> _sf = new List<IMyTextSurface>(), _s4 = new List<IMyTextSurface>(), _al = new List<IMyTextSurface>(), _rs = new List<IMyTextSurface>();
List<MyDetectedEntityInfo> _det = new List<MyDetectedEntityInfo>();
class Ct { public long I; public Vector3D P; public MyRelationsBetweenPlayerAndBlock R; public double T = -1e9, L = -1e9, H = -1e9, D; public bool C, A; public int Y; public Vector3D V; }
Dictionary<long, Ct> _ct = new Dictionary<long, Ct>();
static readonly Color Rd = new Color(255, 40, 40);
Color Gr, Bl, Cr, Su, Dim, Bg, BgC, HxL, Ol, Rg, Sw, Sh, Ye, Hl, Sk, Gd, RB;
string _th;
static readonly string[] Th = { "00E6DC00AAFFE1FAFF6EAABE283741121A22040810102442006E7800788C00FFF0FF5500FFB0000096A0003C78005A6E02060C", "4678FF50AAFFF0EBFF968CD22D264B1512230604121E0E463C28965A3CC8966EFFFF00C8FFB0006E50DC28147846288C04020E", "00C85000AAFFFFFFFFAAAAAA2D2D2D151515000000002810006428005A1E00FF5AFF5500FFB00000963C00321E00501E000301", "FFA01EFFC85AFFE1B4BE82463C260F1C12070A0602381E068C500F82460AFFAA28FFF0C8FFE678B46E1E5A320A784610080401", "FF6414FF9F57FFCEB3BE64443C1F101C0E070A05023818078C310D822808FF7525FFF0C8FFE650B4491C5A260B783412080301", "9650FFC896FFF0EBFFC58DD236284B1913230A0512271246862A96B83FC8F771FFFF5500FFB000CC53DC401A78542E8C07030E", "0078FF50B4FFE1F0FF8387D226374B121A23040B120E28460046AA145AD228B4FFFF5500FFB0000078DC14437828578C02080E" };
void Theme(string n) {
var s = Th[n == "violet" ? 1 : n == "green" ? 2 : n == "amber" ? 3 : n == "orange" ? 4 : n == "purple" ? 5 : n == "blue" ? 6 : 0]; var c = new Color[17];
for (int j = 0; j < 17; j++) c[j] = new Color(Hx2(s, j * 6), Hx2(s, j * 6 + 2), Hx2(s, j * 6 + 4));
Gr = c[0]; Bl = c[1]; Cr = c[2]; Su = c[3]; Dim = c[4]; Bg = c[5]; BgC = c[6]; HxL = c[7]; Ol = c[8]; Rg = c[9]; Sw = c[10]; Sh = c[11]; Ye = c[12]; Hl = c[13]; Sk = c[14]; Gd = c[15]; RB = c[16];
}
static int Hx2(string s, int i) { const string h = "0123456789ABCDEF"; return h.IndexOf(s[i]) * 16 + h.IndexOf(s[i + 1]); }
static readonly int[] I5 = { 0, 1, 2, 3, 4 }, I4 = { 0, 2, 3, 4 }, I1 = { 1 };
string[] _nm = new string[5], _un = new string[5], _vl = new string[5];
float[] _fv = new float[5], _ga = new float[5], _gb = new float[5], _sn = new float[0], _cs = new float[0];
Color[] _cl = new Color[5];
bool[] _lo = new bool[5];
int Nb = 200;
bool Hx = true, Gw = true;
class Ly { public Vector2 Z; public float R, T; public List<MySprite> H, O; public Vector2[] P; public MySprite[][] B; public string S; public int F; public Vector2 C; }
Dictionary<IMyTextSurface, Ly> _ly = new Dictionary<IMyTextSurface, Ly>();
Dictionary<IMyTextSurface, int> _fo = new Dictionary<IMyTextSurface, int>();
public Program() {
Ensure();
Scan();
Runtime.UpdateFrequency = UpdateFrequency.Update10;
}
public void Main(string arg, UpdateType u) {
var a = arg.Trim().ToLower();
float v;
if (a == "rescan") { Ensure(); _n = 60; }
else if (a.StartsWith("radar ") && float.TryParse(a.Substring(6), out v) && v > 0) RRange = v;
if (++_n >= 60) { Scan(); _n = 0; }
_t += Runtime.TimeSinceLastRun.TotalSeconds; _fl = _t * 4 % 2 < 1;
if (Gg) Draw();
if (_rs.Count > 0 || Net) { Radar(Runtime.TimeSinceLastRun.TotalSeconds); foreach (var s in _rs) DrawRadar(s); }
int nb = (_nh ? 1 : 0) | (_pu ? 2 : 0) | (_h2p >= 0 && _h2p < H2Warn ? 4 : 0) | (_bp >= 0 && _bp < BatWarn ? 8 : 0);
if (Alarm && ((nb & ~_ob) != 0 || _pu) && _t - _lp > 8) { _lp = _t; _ob = nb; _nh = false; foreach (var b in _snd) b.Play(); }
_ob &= nb;
}
void Ensure() {
string cd = Me.CustomData ?? "", add = "";
foreach (var l in "layout=auto\nradarRange=2000\nsweep=3\nkeep=5\ncamRange=5000\ncamCone=30\nscanRows=3\nscanRpm=5\nrocks=false\nnet=true\nnetCh=Dash.Radar\nnetMax=30\nspeedMax=225\naltMax=10000\nh2Warn=25\nbatWarn=20\ntwrWarn=1.3\ntwrMax=3\npb=true\ngauges=auto\nbars=200\nhex=true\nglow=true\npullUp=5\nalarm=true\nhorizon=true\ncolor=cyan\nface=bars".Split('\n'))
if (Cd(cd, l.Substring(0, l.IndexOf('='))) == null) add += l + "\n";
if (add.Length == 0) return;
if (cd.IndexOf("[Dash]") < 0) add = "[Dash]\n# " + Ver + "\n# layout auto/off; surface, radarSurface, altSurface=N override, -1 off\n# speedMax mph, altMax m, radarRange/camRange m, sweep/keep s, camCone deg, scanRpm max\n# color=cyan|green|amber|orange|violet|purple|blue\n" + add;
Me.CustomData = (cd.Trim().Length > 0 ? cd.Trim() + "\n\n" : "") + add;
}
string Cd(string cd, string k) {
foreach (var l in cd.Split('\n')) { var t = l.Trim(); if (t.StartsWith(k + "=", StringComparison.OrdinalIgnoreCase)) return t.Substring(k.Length + 1).Trim(); }
return null;
}
bool Bo(string k, bool d) { var v = (Cd(Me.CustomData, k) ?? "").ToLower(); return v == "" ? d : v == "true" || v == "1" || v == "on"; }
float Fl(string k, float d) { float v; return float.TryParse(Cd(Me.CustomData, k) ?? "", out v) ? v : d; }
bool Has(IMyTerminalBlock b, string t) { return b.CustomName.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0; }
void Scan() {
RRange = Math.Max(1f, Fl("radarRange", 2000)); Sweep = Math.Max(0.5f, Fl("sweep", 3));
SpdMax = Math.Max(1f, Fl("speedMax", 225)); AltMax = Math.Max(1f, Fl("altMax", 10000));
H2Warn = Fl("h2Warn", 25); BatWarn = Fl("batWarn", 20); TwrWarn = Fl("twrWarn", 1.3f); TwrMax = Math.Max(1.1f, Fl("twrMax", 3));
PbScr = Bo("pb", true); Gw = Bo("glow", true); Alarm = Bo("alarm", true); Hz = Bo("horizon", true); PullUp = Fl("pullUp", 5);
bool hx = Bo("hex", true); Nb = Math.Max(12, Math.Min(400, (int)Fl("bars", 200)));
var th = (Cd(Me.CustomData, "color") ?? "cyan").ToLower();
if (th != _th) { _th = th; Theme(th); _ly.Clear(); }
foreach (var y in _ly.Values) y.S = null;
if (_sn.Length != Nb || hx != Hx) { _ly.Clear(); Hx = hx; _sn = new float[Nb]; _cs = new float[Nb]; for (int i = 0; i < Nb; i++) { double an = -2.356194 + 4.712389 / Nb * (i + 0.5); _sn[i] = (float)Math.Sin(an); _cs[i] = (float)Math.Cos(an); } } Net = Bo("net", true); Rocks = Bo("rocks", false);
Keep = Math.Max(1f, Fl("keep", 5)); CamR = Math.Max(10f, Fl("camRange", 5000)); Cone = Math.Max(0f, Math.Min(45f, Fl("camCone", 30))); NetMax = (int)Fl("netMax", 30);
NetCh = Cd(Me.CustomData, "netCh") ?? "Dash.Radar";
if (_nl == null || _nl.Tag != NetCh) _nl = IGC.RegisterBroadcastListener(NetCh);
Func<IMyTerminalBlock, bool> me = b => b.IsSameConstructAs(Me);
GridTerminalSystem.GetBlocksOfType(_thr, b => me(b));
GridTerminalSystem.GetBlocksOfType(_h2, b => me(b) && b.BlockDefinition.SubtypeId.IndexOf("Hydrogen", StringComparison.OrdinalIgnoreCase) >= 0);
GridTerminalSystem.GetBlocksOfType(_bat, b => me(b));
GridTerminalSystem.GetBlocksOfType(_jd, b => me(b));
GridTerminalSystem.GetBlocksOfType(_src, b => me(b) && (b is IMyLargeTurretBase || b is IMyTurretControlBlock || b is IMySensorBlock && Has(b, RTg)));
GridTerminalSystem.GetBlocksOfType(_cam, b => me(b) && Has(b, RTg));
var rg = new List<IMyBlockGroup>(); var rb = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlockGroups(rg);
foreach (var g in rg) {
if (ScanMath.GKey(g.Name) != "radar") continue;
g.GetBlocks(rb, b => me(b) && (b is IMyCameraBlock || b is IMySensorBlock));
foreach (var b in rb) {
var c = b as IMyCameraBlock;
if (c != null) { if (!_cam.Contains(c)) _cam.Add(c); }
else if (!_src.Contains(b)) _src.Add(b);
}
}
GridTerminalSystem.GetBlocksOfType(_snd, b => me(b) && Has(b, Tg));
foreach (var c in _cam) c.EnableRaycast = true;
Rows = Math.Max(1, Math.Min(9, (int)Fl("scanRows", 3))); SRpm = Math.Max(0.1f, Math.Min(30f, Fl("scanRpm", 5)));
var ro = new List<IMyMotorStator>(); GridTerminalSystem.GetBlocksOfType(ro, b => me(b) && Has(b, "[Dash Scan]"));
var mc = new List<IMyMechanicalConnectionBlock>(); GridTerminalSystem.GetBlocksOfType(mc, b => me(b) && b.IsAttached && b.TopGrid != null);
var upg = new Dictionary<IMyCubeGrid, IMyMechanicalConnectionBlock>(); foreach (var b in mc) upg[b.TopGrid] = b;
_sr.Clear(); var nm = new Dictionary<IMyMotorStator, Sr>();
foreach (var r in ro) { Sr s; if (!_sm.TryGetValue(r, out s)) s = new Sr { R = r }; s.C = 0; s.F.Clear(); s.G.Clear(); nm[r] = s; _sr.Add(s); }
_sm = nm;
if (_cx.Length != _cam.Count) { _cx = new int[_cam.Count]; _ls = new double[_cam.Count]; }
_co = new Sr[_cam.Count]; _cg = new int[_cam.Count];
for (int i = 0; i < _cam.Count; i++) { var g = _cam[i].CubeGrid; IMyMechanicalConnectionBlock b; for (int d = 0; d < 9 && upg.TryGetValue(g, out b); d++) { var r = b as IMyMotorStator; Sr s; if (r != null && _sm.TryGetValue(r, out s)) { _co[i] = s; s.C++; break; } g = b.CubeGrid; } }
double cq = Math.Cos(Math.Max(5f, Cone) / 57.29578f);
for (int i = 0; i < _cam.Count; i++) { var s = _co[i]; if (s == null) continue; var ax = s.R.WorldMatrix.Up; var f = _cam[i].WorldMatrix.Forward; f = f - ax * Vector3D.Dot(f, ax); f = f.Length() > 0.1 ? Vector3D.Normalize(f) : ax; int j = 0; while (j < s.F.Count && Vector3D.Dot(f, s.F[j]) <= cq) j++; if (j == s.F.Count) { s.F.Add(f); s.G.Add(_cam[i]); } _cg[i] = j; }
foreach (var s in _sr) if (s.K.Length != s.F.Count) { s.K = new int[s.F.Count]; s.B = new int[s.F.Count]; }
var ct = new List<IMyShipController>();
GridTerminalSystem.GetBlocksOfType(ct, b => me(b) && b.CanControlShip);
IMyTextSurfaceProvider dp = null;
_c = null;
foreach (var c in ct) if (Has(c, "[ShipOS]") && c is IMyTextSurfaceProvider) dp = (IMyTextSurfaceProvider)c;
foreach (var c in ct) if (c.IsMainCockpit) { _c = c; if (dp == null) dp = c as IMyTextSurfaceProvider; }
if (_c == null) foreach (var c in ct) if (c.IsUnderControl) _c = c;
if (_c == null && ct.Count > 0) _c = ct[0];
if (dp == null) foreach (var c in ct) if (c is IMyCockpit) { dp = (IMyTextSurfaceProvider)c; break; }
int n = dp == null ? 0 : dp.SurfaceCount; bool big = n >= 4, au = (Cd(Me.CustomData, "layout") ?? "auto").ToLower() != "off";
Surf = (int)Fl("surface", au ? 0 : -1); RSurf = (int)Fl("radarSurface", au ? big ? 2 : 1 : -1); ASurf = (int)Fl("altSurface", au && big ? 3 : -1);
_sf.Clear(); _s4.Clear(); _al.Clear(); _rs.Clear(); _fo.Clear();
var tb = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType(tb, b => me(b) && b is IMyTextSurfaceProvider);
var gl = new List<IMyBlockGroup>(); var gb = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlockGroups(gl);
foreach (var g in gl) {
var gn = g.Name.Trim('[', ']', ' ').ToLower();
if (gn != "dash" && gn != "dash radar") continue;
g.GetBlocks(gb, b => me(b) && b is IMyTextPanel);
foreach (var b in gb) { Add(gn == "dash" ? _sf : _rs, (IMyTextSurface)b); Fo((IMyTextSurface)b, b, 0); }
}
var ck = new List<IMyTextSurfaceProvider>();
foreach (var b in tb) {
if (b is IMyCockpit && (Has(b, Tg) || b == dp)) { if (b != dp && au) ck.Add((IMyTextSurfaceProvider)b); continue; }
if (Has(b, Tg)) Use(_sf, b, "surface", Surf);
if (Has(b, LTg)) Use(_rs, b, "radarSurface", RSurf);
}
bool no = _sf.Count == 0;
L(dp, Surf, RSurf, ASurf);
foreach (var p in ck) { var cb = (IMyTerminalBlock)p; int m = p.SurfaceCount; L(p, Ci(cb, "surface", 0), Ci(cb, "radarSurface", m >= 4 ? 2 : 1), Ci(cb, "altSurface", m >= 4 ? 3 : -1)); }
if (no && PbScr) Pick(_sf, Me, 0);
var gv = (Cd(Me.CustomData, "gauges") ?? "auto").ToLower();
Gg = gv == "auto" || gv == "" ? _c != null : Bo("gauges", true);
if (!Gg) { foreach (var s in _sf.Concat(_s4).Concat(_al)) Add(_rs, s); _sf.Clear(); _s4.Clear(); _al.Clear(); }
foreach (var s in _sf.Concat(_s4).Concat(_al)) { _rs.Remove(s); Prep(s); }
foreach (var s in _al) _sf.Remove(s);
foreach (var s in _rs) Prep(s);
}
void Use(List<IMyTextSurface> l, IMyTerminalBlock b, string k, int d) {
int i; if (!int.TryParse(Cd(b == Me ? "" : b.CustomData, k) ?? "", out i)) i = b is IMyTextPanel || b == Me ? 0 : d;
Pick(l, (IMyTextSurfaceProvider)b, i);
}
void L(IMyTextSurfaceProvider p, int s0, int r, int a) {
if (p == null) return;
var t = new List<IMyTextSurface>(); Pick(t, p, a);
if (t.Count > 0) { Add(_al, t[0]); Pick(_s4, p, s0); } else Pick(_sf, p, s0);
Pick(_rs, p, r);
}
int Ci(IMyTerminalBlock b, string k, int d) { int i; return int.TryParse(Cd(b.CustomData, k) ?? "", out i) ? i : d; }
void Pick(List<IMyTextSurface> l, IMyTextSurfaceProvider p, int i) { if (p != null && i >= 0 && i < p.SurfaceCount) { var s = p.GetSurface(i); Add(l, s); Fo(s, (IMyTerminalBlock)p, i); } }
void Fo(IMyTextSurface s, IMyTerminalBlock b, int i) { var cd = b.CustomData ?? ""; var v = (Cd(cd, "face" + i) ?? Cd(cd, "face") ?? Cd(Me.CustomData, "face") ?? "").ToLower(); _fo[s] = v == "dial" ? 1 : v == "digital" ? 2 : 0; }
void Add(List<IMyTextSurface> l, IMyTextSurface s) { if (!l.Contains(s)) l.Add(s); }
void Prep(IMyTextSurface s) { s.ContentType = ContentType.SCRIPT; s.Script = ""; s.ScriptBackgroundColor = BgC; }
void Draw() {
_mph = _alt = _g = 0; _twr = -1; _ha = _pu = false; _ex = _hk = ""; _hm = 0;
if (_c != null) {
_mph = _c.GetShipSpeed() * 2.23694;
_g = _c.GetNaturalGravity().Length();
var m = _c.WorldMatrix; var v = _c.GetShipVelocities().LinearVelocity;
if (_g > 0.05) {
var d = Vector3D.Normalize(_c.GetNaturalGravity());
double vs = -Vector3D.Dot(v, d), h, ti = 999;
if (_c.TryGetPlanetElevation(MyPlanetElevation.Surface, out h) && vs < -0.5) ti = h / -vs;
_pu = ti < PullUp;
_ex = "V/S " + vs.ToString("+0;-0") + " m/s" + (ti < 99 ? "  TTI " + ti.ToString("0") + "s" : "");
_hm = 1; _hp = (float)(Math.Asin(Math.Max(-1, Math.Min(1, -Vector3D.Dot(d, m.Forward)))) * 57.3); _hr = (float)Math.Atan2(Vector3D.Dot(d, m.Right), -Vector3D.Dot(d, m.Up));
_hk = (int)_hp + "," + (int)(_hr * 57.3);
_ha = _c.TryGetPlanetElevation(MyPlanetElevation.Sealevel, out _alt);
double f = 0; var up = _c.WorldMatrix.Up;
foreach (var t in _thr) if (t.IsWorking && Vector3D.Dot(t.WorldMatrix.Backward, up) > 0.7) f += t.MaxEffectiveThrust;
_twr = f / (_c.CalculateShipMass().PhysicalMass * _g);
} else if (v.Length() > 1) {
double vf = Vector3D.Dot(v, m.Forward); var q = new Vector2((float)Vector3D.Dot(v, m.Right), -(float)Vector3D.Dot(v, m.Up));
_hm = vf > 0 ? 2 : 3;
_hv = vf > 0 ? q / (float)vf * 0.8f : q.Length() > 0.01f ? q / q.Length() : q;
if (_hv.Length() > 0.62f) _hv = _hv / _hv.Length() * 0.62f;
_hk = _hm + "" + (int)(_hv.X * 60) + "," + (int)(_hv.Y * 60);
}
}
double hc = 0, hm = 0, bc = 0, bm = 0, jc = 0, jm = 0;
foreach (var t in _h2) if (t.IsFunctional) { hc += t.FilledRatio * t.Capacity; hm += t.Capacity; }
foreach (var b in _bat) if (b.IsFunctional) { bc += b.CurrentStoredPower; bm += b.MaxStoredPower; }
foreach (var j in _jd) if (j.IsFunctional) { jc += j.CurrentStoredPower; jm += j.MaxStoredPower; }
_h2p = hm > 0 ? hc / hm * 100 : -1; _bp = bm > 0 ? bc / bm * 100 : -1; _jp = jm > 0 ? jc / jm * 100 : -1;
Set(0, "SPEED", "mph", ((int)_mph).ToString(), _mph / SpdMax, _mph < SpdMax * 0.75 ? Gr : _mph < SpdMax * 0.9 ? Ye : Rd, 0.75f, 0.9f, false);
if (_g > 0.05) Set(1, "ALT", _alt >= 10000 ? "km sea" : "m sea", !_ha ? "--" : _alt >= 10000 ? (_alt / 1000).ToString("0.0") : ((int)_alt).ToString(), _ha ? Math.Max(0, _alt / AltMax) : -1, _pu ? Rd : Bl, 2, 2, false);
else Set(1, "JUMP", "%", _jp < 0 ? "--" : ((int)_jp).ToString(), _jp / 100, _jp >= 99.9 ? Gr : Ye, 0.999f, 2, true);
Set(2, "H2", "%", _h2p < 0 ? "--" : ((int)_h2p).ToString(), _h2p / 100, Low(_h2p, H2Warn), H2Warn / 100f, H2Warn / 50f, true);
Set(3, "BATTERY", "%", _bp < 0 ? "--" : ((int)_bp).ToString(), _bp / 100, Low(_bp, BatWarn), BatWarn / 100f, BatWarn / 50f, true);
Set(4, "T/W", "x", _twr < 0 ? "--" : _twr.ToString("0.00"), _twr < 0 ? -1 : _twr / TwrMax, _twr < 1 ? Rd : _twr < TwrWarn ? Ye : Gr, 1f / TwrMax, TwrWarn / TwrMax, true);
_wa = _pu || _h2p >= 0 && _h2p < H2Warn || _bp >= 0 && _bp < BatWarn;
foreach (var s in _sf) Gs(s, I5);
foreach (var s in _s4) Gs(s, I4);
foreach (var s in _al) Gs(s, I1);
}
void Set(int i, string n, string u, string v, double f, Color c, float a, float b, bool lo) { _nm[i] = n; _un[i] = u; _vl[i] = v; _fv[i] = (float)f; _cl[i] = c; _ga[i] = a; _gb[i] = b; _lo[i] = lo; }
Color Low(double v, float w) { return v < w ? Rd : v < w * 2 ? Ye : Gr; }
static MySprite Sq(Vector2 p, Vector2 z, Color c, float r = 0) { var s = new MySprite(SpriteType.TEXTURE, "SquareSimple", p, z, c); s.RotationOrScale = r; return s; }
static Vector2 Dr(float a) { return new Vector2((float)Math.Sin(a), -(float)Math.Cos(a)); }
RectangleF Vp(IMyTextSurface s) { return new RectangleF((s.TextureSize - s.SurfaceSize) / 2f, s.SurfaceSize); }
Ly Lay(IMyTextSurface s, float hs) {
Ly l; var vp = Vp(s);
if (_ly.TryGetValue(s, out l) && l.Z == vp.Size) return l;
_ly[s] = l = new Ly { Z = vp.Size, H = new List<MySprite>() };
if (!Hx) return l;
hs *= (vp.Width + vp.Height) / 1024f;
float h = hs * 1.732f, z = hs * 0.97f;
l.H.Add(Sq(vp.Center, vp.Size, HxL));
for (int i = 0; i * 1.5f * hs < vp.Width + hs; i++)
for (float y = i % 2 * h / 2; y < vp.Height + h / 2; y += h)
for (int j = 0; j < 3; j++) l.H.Add(Sq(vp.Position + new Vector2(i * 1.5f * hs, y), new Vector2(z, z * 1.732f), BgC, j * 1.0472f));
return l;
}
void Gs(IMyTextSurface s, int[] ids) {
var l = Lay(s, 40); var vp = Vp(s);
int n = ids.Length, fc;
_fo.TryGetValue(s, out fc);
float st = 4.712389f / Nb;
if (l.P == null || l.P.Length != n || l.F != fc) {
int cols = 1, rows = n; l.F = fc; l.R = 0; l.S = null;
float W = vp.Width, H = vp.Height;
for (int c = 1; c <= n; c++) { int r = (n - 1 + c) / c; float q = Math.Min(W / c / 2.2f, H / r / (fc == 2 ? 1 : 1.95f)); if (q > l.R) { l.R = q; cols = c; rows = r; } }
float cw = W / cols, ch = H / rows, R = l.R;
l.C = new Vector2(cw, ch); l.T = R * 0.1f; l.P = new Vector2[n]; l.B = new MySprite[n][]; l.O = new List<MySprite>();
float T = l.T, w = Math.Max(1f, R * 0.012f);
for (int k = 0; k < n; k++) {
int r = k / cols, c = k % cols, inRow = Math.Min(cols, n - r * cols);
var p = l.P[k] = new Vector2(vp.X + (W - inRow * cw) / 2f + (c + 0.5f) * cw, vp.Y + (r + 0.5f) * ch + (fc == 2 ? 0 : R * 0.13f));
if (fc == 2) { l.O.Add(Sq(p - new Vector2(0, ch * 0.255f), new Vector2(cw * 0.6f, Math.Max(1f, ch * 0.012f)), Ol)); continue; }
for (int i = 0; i < 74; i++) { int j = i % 37; bool e = j > 35; float an = e ? (i < 37 ? -2.356194f : 2.356194f) : -2.356194f + 0.1309f * (j + 0.5f), q = e ? R : R + (i < 37 ? T : -T) / 2; l.O.Add(Sq(p + Dr(an) * q, e ? new Vector2(w, T + w) : new Vector2(q * 0.137f, w), Ol, an)); }
if (fc == 1) { l.B[k] = new MySprite[123]; for (int i = 0; i < 72; i++) { float an = -2.356194f + 0.0654498f * (i + 0.5f); l.B[k][i] = Sq(p + Dr(an) * R, new Vector2(R * 0.068f, T), Bg, an); } for (int i = 0; i < 51; i++) { bool mj = i % 5 == 0; float an = -2.356194f + 0.0942478f * i, tl = R * (mj ? 0.16f : 0.08f); l.B[k][72 + i] = Sq(p + Dr(an) * (R - T / 2 - R * 0.02f - tl / 2), new Vector2(Math.Max(1f, R * (mj ? 0.035f : 0.018f)), tl), Gr, an); } continue; }
l.B[k] = new MySprite[Nb];
for (int i = 0; i < Nb; i++) l.B[k][i] = Sq(p + new Vector2(_sn[i], -_cs[i]) * R, new Vector2(R * st * 0.5f, T), Bg, -2.356194f + st * (i + 0.5f));
}
}
var sg = "";
foreach (var id in ids) sg += _nm[id] + _vl[id] + (int)(_fv[id] * Nb) + _cl[id].PackedValue + (_cl[id] == Rd && _fv[id] >= 0 ? _fl + "" : "") + (id == 1 ? _ex : "") + ";";
if (ids == I1 && Hz) sg += _hk;
if (sg == l.S) return;
l.S = sg;
var f = s.DrawFrame();
foreach (var p in l.H) f.Add(p);
if (ids == I1 && Hz && _hm > 0 && fc < 2) Hor(ref f, l.P[0], l.R);
foreach (var p in l.O) f.Add(p);
for (int k = 0; k < n; k++) if (fc == 1) Dl(ref f, l, k, ids[k]); else if (fc == 2) Dg(ref f, l, k, ids[k]); else G(ref f, l, k, ids[k], st);
f.Dispose();
}
void G(ref MySpriteDrawFrame f, Ly l, int k, int id, float st) {
Vector2 c = l.P[k]; float R = l.R, T = l.T, fr = _fv[id], a = _ga[id], b = _gb[id];
bool on = fr >= 0, low = _lo[id];
Color col = Cc(id);
int lit = on ? (int)(Math.Min(1f, fr) * Nb + 0.5f) : 0;
if (Gw) for (int g = 0, gs = (Nb + 15) / 16; g < lit; g += gs) {
int m = Math.Min(gs, lit - g); float an = -2.356194f + st * (g + m / 2f);
f.Add(Sq(c + Dr(an) * R, new Vector2(R * st * m, T * 2.6f), col * 0.2f, an));
}
var bs = l.B[k];
for (int i = 0; i < Nb; i++) {
var sp = bs[i]; float p = (i + 0.5f) / Nb;
if (i < lit) sp.Color = col;
else if (on) sp.Color = Zc(low, p, a, b) * 0.16f;
f.Add(sp);
}
float sc = R / 62f; var v = _vl[id];
var t = MySprite.CreateText(v, "White", on ? Cr : Dim, v.Length > 4 ? sc * 0.9f : sc * 1.12f, TextAlignment.CENTER);
t.Position = c - new Vector2(0, R * 0.4f); f.Add(t);
t = MySprite.CreateText(_un[id], "White", on ? Su : Dim, sc * 0.4f, TextAlignment.CENTER);
t.Position = c + new Vector2(0, R * 0.14f); f.Add(t);
bool pu = id == 1 && _pu;
if (id == 1 && _ex != "") { t = MySprite.CreateText(_ex, "White", pu ? col : Su, sc * 0.34f, TextAlignment.CENTER); t.Position = c + new Vector2(0, R * 0.32f); f.Add(t); }
t = MySprite.CreateText(pu ? "PULL UP" : _nm[id], "White", Nc(id, col, on), sc * 0.42f, TextAlignment.CENTER);
t.Position = c + new Vector2(0, R * 0.62f); f.Add(t);
}
Color Cc(int id) { var c = _cl[id]; return c == Rd && _fv[id] >= 0 && !_fl ? c * 0.3f : c; }
Color Zc(bool lo, float p, float a, float b) { return lo ? (p < a ? Rd : p < b ? Ye : Gr) : (p < a ? Gr : p < b ? Ye : Rd); }
Color Nc(int id, Color col, bool on) { return id == 1 && _pu ? col : on ? (col == Bl ? Bl : Gr) : Dim; }
void Tx(ref MySpriteDrawFrame f, string s, Color c, float z, Vector2 p) { var t = MySprite.CreateText(s, "White", c, z, TextAlignment.CENTER); t.Position = p; f.Add(t); }
string Ux(int id) { return _un[id] + (id == 1 && _ex != "" ? "  " + _ex : ""); }
void Dl(ref MySpriteDrawFrame f, Ly l, int k, int id) {
Vector2 c = l.P[k]; float R = l.R, fr = _fv[id], sc = R / 62f;
bool on = fr >= 0, cr = on && _cl[id] == Rd; Color col = Cc(id), nd = on ? col : Dim;
var bs = l.B[k];
for (int i = 0; i < 72; i++) { var sp = bs[i]; if (on) sp.Color = Zc(_lo[id], (i + 0.5f) / 72, _ga[id], _gb[id]) * 0.3f; f.Add(sp); }
for (int i = 0; i < 51; i++) { var sp = bs[72 + i]; sp.Color = on ? Zc(_lo[id], i / 50f, _ga[id], _gb[id]) * (i % 5 == 0 ? 0.9f : 0.5f) : Dim; f.Add(sp); }
float an = -2.356194f + 4.712389f * (on ? Math.Min(1f, fr) : 0);
if (Gw && on) f.Add(Sq(c + Dr(an) * R * 0.33f, new Vector2(R * 0.12f, R * 0.95f), nd * 0.2f, an));
var v = _vl[id]; var u = Ux(id);
Tx(ref f, v, on ? cr ? col : Cr : Dim, v.Length > 4 ? sc * 0.5f : sc * 0.62f, c + new Vector2(0, R * 0.14f));
Tx(ref f, u, on ? Su : Dim, u.Length > 8 ? sc * 0.22f : sc * 0.3f, c + new Vector2(0, R * 0.47f));
Tx(ref f, id == 1 && _pu ? "PULL UP" : _nm[id], Nc(id, col, on), sc * 0.38f, c + new Vector2(0, R * 0.68f));
f.Add(Sq(c + Dr(an) * R * 0.33f, new Vector2(Math.Max(2f, R * 0.045f), R * 0.95f), nd, an));
f.Add(new MySprite(SpriteType.TEXTURE, "Circle", c, new Vector2(R * 0.18f), nd));
f.Add(new MySprite(SpriteType.TEXTURE, "Circle", c, new Vector2(R * 0.08f), BgC));
}
void Dg(ref MySpriteDrawFrame f, Ly l, int k, int id) {
Vector2 c = l.P[k], z = l.C; float vs = Math.Min(z.Y / 62f, z.X / 130f);
bool on = _fv[id] >= 0, cr = on && _cl[id] == Rd; Color col = Cc(id);
var v = _vl[id]; var u = Ux(id);
Tx(ref f, id == 1 && _pu ? "PULL UP" : _nm[id], Nc(id, col, on), vs * 0.38f, c - new Vector2(0, z.Y * 0.44f));
Tx(ref f, v, on ? cr ? col : Cr : Dim, v.Length > 4 ? vs * 0.85f : vs, c - new Vector2(0, z.Y * 0.24f));
Tx(ref f, u, on ? Su : Dim, Math.Min(vs * 0.34f, z.X * 0.045f / Math.Max(1, u.Length)), c + new Vector2(0, z.Y * 0.25f));
}
void Hor(ref MySpriteDrawFrame f, Vector2 c, float R) {
f.Add(MySprite.CreateClipRect(new Rectangle((int)(c.X - R * 0.68f), (int)(c.Y - R * 0.68f), (int)(R * 1.36f), (int)(R * 1.36f))));
var dc = Hl;
if (_hm == 1) {
float th = -_hr, k = R / 45f, w = Math.Max(1f, R * 0.01f); var n = new Vector2(-(float)Math.Sin(th), (float)Math.Cos(th)); var h = c + n * _hp * k;
f.Add(Sq(c, new Vector2(R * 1.4f), Sk * 0.12f));
f.Add(Sq(h + n * R * 1.5f, new Vector2(R * 3), Gd * 0.28f, th));
f.Add(Sq(h, new Vector2(R * 3, w * 1.5f), dc * 0.7f, th));
for (int L = -20; L <= 20; L += 10) if (L != 0) f.Add(Sq(c + n * (_hp - L) * k, new Vector2(R * (L % 20 == 0 ? 0.36f : 0.22f), w), dc * 0.45f, th));
f.Add(Sq(c - new Vector2(R * 0.17f, 0), new Vector2(R * 0.14f, w * 2), Cr * 0.7f));
f.Add(Sq(c + new Vector2(R * 0.17f, 0), new Vector2(R * 0.14f, w * 2), Cr * 0.7f));
f.Add(new MySprite(SpriteType.TEXTURE, "Circle", c, new Vector2(R * 0.035f), Cr * 0.7f));
} else {
var p = c + _hv * R; var cl = _hm == 2 ? dc : Ye;
f.Add(new MySprite(SpriteType.TEXTURE, "CircleHollow", p, new Vector2(R * 0.16f), cl));
f.Add(new MySprite(SpriteType.TEXTURE, "Circle", p, new Vector2(R * 0.04f), cl));
}
f.Add(MySprite.CreateClearClipRect());
}
string Km(double m) { return m >= 1000 ? (m / 1000).ToString("0.0") + " km" : m.ToString("0") + " m"; }
void Radar(double dt) {
_rT += dt;
foreach (var b in _src) {
if (!b.IsFunctional) continue;
var lt = b as IMyLargeTurretBase; var tc = b as IMyTurretControlBlock; var sn = b as IMySensorBlock;
if (lt != null && lt.HasTarget) AddCt(lt.GetTargetedEntity(), false);
else if (tc != null && tc.HasTarget) AddCt(tc.GetTargetedEntity(), false);
else if (sn != null) { _det.Clear(); sn.DetectedEntities(_det); foreach (var e in _det) AddCt(e, false); }
}
foreach (var s in _sr) for (int g = 0; g < s.B.Length; g++) s.B[g] = -1;
for (int i = 0; i < _cam.Count; i++) {
var cm = _cam[i]; if (!cm.IsWorking) continue;
var cp = cm.WorldMatrix.Translation;
foreach (var c in _ct.Values) if (c.C && _rT - c.L > 1 && cm.CanScan(c.P)) { var d = c.P - cp; AddCt(cm.Raycast(c.P + d / Math.Max(1, d.Length()) * 40), true); break; }
var o = _co[i];
if (o != null) {
if (cm.CanScan(CamR)) { int j = o.K[_cg[i]]++ % Rows; AddCt(cm.Raycast(CamR, Rows < 2 ? 0 : Cone * (2f * j / (Rows - 1) - 1), 0), true); _ls[i] = _rT; }
int q = _cg[i]; if (o.B[q] < 0) o.B[q] = 0; if (_rT - _ls[i] <= CamR / 1600 + 0.2) o.B[q]++;
continue;
}
for (int n = 0; n < 3 && cm.CanScan(CamR); n++) {
int k = _cx[i]++ * 7 % 25;
AddCt(cm.Raycast(CamR, Cone * (k % 5 / 2f - 1), Cone * (k / 5 / 2f - 1)), true);
}
}
if (_sr.Count > 0) Step();
if (Net) Link(dt);
var old = new List<long>();
foreach (var kv in _ct) if (_rT - kv.Value.T > Keep) old.Add(kv.Key);
foreach (var k in old) _ct.Remove(k);
var m = Rm();
var gc = _sr.Count > 0 ? _sr[0].G : null; int na = gc == null ? 0 : gc.Count;
if (na > 0) {
if (_aa.Length != na) { _aa = new float[na]; _ap = new float[0]; }
for (int i = 0; i < na; i++) { var v = gc[i].WorldMatrix.Forward; _aa[i] = (float)Math.Atan2(Vector3D.Dot(v, m.Right), Vector3D.Dot(v, m.Forward)); }
if (_ap.Length != na) _ap = (float[])_aa.Clone();
float dl = Wr(_aa[0] - _ap[0]); if (Math.Abs(dl) > 1e-4f) _ad = Math.Sign(dl);
_w = _w * 0.9 + Math.Abs(dl) / Math.Max(dt, 0.01) * 0.1;
_fd = (float)Math.Max(Sweep, Math.Min(60, 6.283185 / na / Math.Max(_w, 0.01)));
foreach (var c in _ct.Values) {
var d = c.P - m.Translation;
float b = (float)Math.Atan2(Vector3D.Dot(d, m.Right), Vector3D.Dot(d, m.Forward));
for (int i = 0; i < na; i++) { float q = Wr(b - _ap[i]), e = Wr(_aa[i] - _ap[i]); if (e >= 0 ? q >= -0.03f && q <= e + 0.03f : q <= 0.03f && q >= e - 0.03f) { c.H = _rT; break; } }
}
Array.Copy(_aa, _ap, na);
return;
}
if (_aa.Length > 0) _aa = new float[0];
_fd = Sweep;
_pa = _sa; _sa = (float)(_rT / Sweep % 1 * 6.283185);
float st = (_sa - _pa + 6.283185f) % 6.283185f;
foreach (var c in _ct.Values) {
var d = c.P - m.Translation;
float b = (float)Math.Atan2(Vector3D.Dot(d, m.Right), Vector3D.Dot(d, m.Forward));
if ((b - _pa + 12.56637f) % 6.283185f <= st) c.H = _rT;
}
}
static float Wr(float x) { return (x % 6.283185f + 9.424778f) % 6.283185f - 3.141593f; }
void Step() {
string e = "";
foreach (var s in _sr) {
var r = s.R;
int m = -1; foreach (var x in s.B) if (x >= 0 && (m < 0 || x < m)) m = x;
float v = ScanMath.Rpm(s.C, m, SRpm, Cone, Rows, CamR);
if (r.IsFunctional && r.IsAttached) {
float a = r.Angle, lo = r.LowerLimitRad, hi = r.UpperLimitRad;
if (lo > -6.3f && hi < 6.3f) { if (a > hi + 0.01f) a -= 6.283185f; if (a >= hi - 0.02f) s.D = -1; else if (a <= lo + 0.02f) s.D = 1; } else s.D = 1;
if (r.TargetVelocityRPM != s.D * v) r.TargetVelocityRPM = s.D * v;
}
if (e.Length > 0) e += "\n";
e += "Scan: " + r.CustomName + " cams " + s.C + " rpm " + v.ToString("0.00");
if (s.C == 0) e += "\nno [Radar] cameras on scan rotor";
}
if (e.Length > 0) Echo(e);
}
MatrixD Rm() { return _c != null ? _c.WorldMatrix : Me.WorldMatrix; }
Ct Get(long id) { Ct c; if (!_ct.TryGetValue(id, out c)) _ct[id] = c = new Ct { I = id }; return c; }
void AddCt(MyDetectedEntityInfo e, bool cam) {
if (e.IsEmpty() || e.EntityId == Me.CubeGrid.EntityId) return;
if (cam && e.Type != MyDetectedEntityType.SmallGrid && e.Type != MyDetectedEntityType.LargeGrid && !(Rocks && e.Type == MyDetectedEntityType.Asteroid)) return;
var c = Get(e.EntityId);
c.P = e.HitPosition ?? e.Position; c.R = e.Relationship; c.T = c.L = _rT; c.C |= cam; c.V = e.Velocity;
var y = e.Type;
c.Y = y == MyDetectedEntityType.Missile || y == MyDetectedEntityType.Meteor || y == MyDetectedEntityType.SmallGrid && e.BoundingBox.Size.Length() < 6 && c.V.Length() > 100 ? 3 : y == MyDetectedEntityType.LargeGrid ? 2 : y == MyDetectedEntityType.SmallGrid ? 1 : y == MyDetectedEntityType.Asteroid ? 4 : 0;
Foe(c);
}
void Foe(Ct c) { if (c.R == MyRelationsBetweenPlayerAndBlock.Enemies && !c.A) { c.A = true; _nh = true; } }
string V(Vector3D v) { return v.X.ToString("0") + "," + v.Y.ToString("0") + "," + v.Z.ToString("0"); }
void Link(double dt) {
while (_nl.HasPendingMessage) {
var d = _nl.AcceptMessage().Data as string;
if (d == null) continue;
var it = d.Split(';');
for (int i = 0; i < it.Length; i++) {
var q = it[i].Split(',');
long id; double x, y, z, a = 0; int rl = 1, ty = 0;
if (q.Length < 4 || !long.TryParse(q[0], out id) || !double.TryParse(q[1], out x) || !double.TryParse(q[2], out y) || !double.TryParse(q[3], out z)) continue;
if (i > 0 && (q.Length < 6 || !int.TryParse(q[4], out rl) || !double.TryParse(q[5], out a))) continue;
if (id == Me.CubeGrid.EntityId) continue;
if (q.Length > 6) int.TryParse(q[6], out ty);
var c = Get(id);
if (_rT - a < c.T) continue;
double t0 = c.T; c.T = _rT - a;
if (_rT - c.L > Keep) { var np = new Vector3D(x, y, z); if (t0 > -1e8 && c.T - t0 > 0.2) c.V = (np - c.P) / (c.T - t0); c.P = np; c.R = (MyRelationsBetweenPlayerAndBlock)rl; c.Y = ty; Foe(c); }
}
}
if ((_nt += dt) < 1) return;
_nt = 0;
var me = Me.CubeGrid.GetPosition();
var l = new List<Ct>();
foreach (var c in _ct.Values) if (_rT - c.L <= Keep) { c.D = Vector3D.DistanceSquared(c.P, me); l.Add(c); }
l.Sort((p, q) => p.D.CompareTo(q.D));
var sb = new StringBuilder(Me.CubeGrid.EntityId + "," + V(me) + ",1,0," + (Me.CubeGrid.GridSizeEnum == MyCubeSize.Large ? 2 : 1));
for (int i = 0; i < l.Count && i < NetMax; i++) sb.Append(';').Append(l[i].I).Append(',').Append(V(l[i].P)).Append(',').Append((int)l[i].R).Append(',').Append((_rT - l[i].L).ToString("0.0")).Append(',').Append(l[i].Y);
IGC.SendBroadcastMessage(NetCh, sb.ToString(), TransmissionDistance.AntennaRelay);
}
void DrawRadar(IMyTextSurface s) {
var vp = Vp(s);
var c = vp.Center;
float r = Math.Min(vp.Width, vp.Height) * 0.44f, sc = Math.Min(vp.Width, vp.Height) / 512f;
var g = Rg;
var f = s.DrawFrame();
f.Add(Sq(c, vp.Size, RB));
for (int i = 1; i <= 3; i++) { float rr = r * i / 3f, sl = rr * 0.135f; for (int j = 0; j < 48; j++) { float a = j * 0.1308997f; f.Add(Sq(c + Dr(a) * rr, new Vector2(sl, 1.5f * sc + 0.5f), g, a)); } }
f.Add(Sq(c, new Vector2(r * 2, 2), g));
f.Add(Sq(c, new Vector2(2, r * 2), g));
if (_aa.Length == 0) for (int i = 7; i >= 0; i--) {
float a = _sa - i * 0.07f;
f.Add(Sq(c + Dr(a) * r / 2, new Vector2(i == 0 ? 1.2f * sc + 0.8f : r * 0.08f, r), Sw * (i == 0 ? 1f : 0.32f - i * 0.04f), a));
}
if (_aa.Length > 0) { var aa = _aa[0];
if (Cone > 0) for (int j = -1; j < 2; j += 2) { float a = aa + j * Cone / 57.29578f; f.Add(Sq(c + Dr(a) * r / 2, new Vector2(1.2f * sc + 0.4f, r), Sw * 0.14f, a)); }
for (int i = 3; i >= 0; i--) { float a = aa - _ad * i * 0.07f; f.Add(Sq(c + Dr(a) * r / 2, new Vector2(i == 0 ? 1.2f * sc + 0.8f : r * 0.08f, r), Sw * (i == 0 ? 1f : 0.32f - i * 0.07f), a)); }
}
f.Add(new MySprite(SpriteType.TEXTURE, "Triangle", c, new Vector2(14, 18) * sc, Sh));
if ((_en > 0 || _wa) && _fl) f.Add(new MySprite(SpriteType.TEXTURE, "SquareHollow", c, vp.Size, Rd));
int en = 0; double near = -1; Ct tg = null; Vector2 tp = c; bool tv = false;
MatrixD m = Rm(); Vector3D me = m.Translation;
foreach (var ct in _ct.Values) {
Vector3D d = ct.P - me; double dist = d.Length();
bool foe = ct.R == MyRelationsBetweenPlayerAndBlock.Enemies;
if (foe) { en++; if (near < 0 || dist < near) { near = dist; tg = ct; tv = false; } }
bool loc = _rT - ct.L <= Keep;
if (!loc && dist > RRange || ct.Y == 4 && !Rocks) continue;
double x = Vector3D.Dot(d, m.Right), y = Vector3D.Dot(d, m.Forward), z = Vector3D.Dot(d, m.Up);
float k = (float)(r / RRange);
var p = new Vector2((float)x * k, -(float)y * k);
if (p.Length() > r) p = p / p.Length() * r;
var col = (foe ? new Color(255, 50, 50) : (ct.R == MyRelationsBetweenPlayerAndBlock.Owner || ct.R == MyRelationsBetweenPlayerAndBlock.FactionShare || ct.R == MyRelationsBetweenPlayerAndBlock.Friends) ? new Color(90, 255, 150) : new Color(255, 200, 0)) * (float)Math.Max(0.12, 1 - (_rT - ct.H) / _fd);
float sz = (z > 50 ? 16 : z < -50 ? 8 : 12) * sc * (loc ? 1 : 1.3f);
var zz = ct.Y == 3 ? new Vector2(sz * 0.45f, sz * 1.5f) : new Vector2(sz);
var sp = new MySprite(SpriteType.TEXTURE, ct.Y == 2 ? "SquareSimple" : ct.Y == 1 || ct.Y == 3 ? "Triangle" : ct.Y == 4 ? "CircleHollow" : "Circle", c + p, zz, col);
if (ct.Y == 3) sp.RotationOrScale = (float)Math.Atan2(Vector3D.Dot(ct.V, m.Right), Vector3D.Dot(ct.V, m.Forward));
f.Add(sp);
if (!loc && ct.Y != 4) { sp.Size = zz * 0.55f; sp.Color = BgC; f.Add(sp); }
if (tg == ct) { tp = c + p; tv = true; }
}
_en = en;
var t = MySprite.CreateText("RADAR " + Km(RRange) + (en > 0 ? "   " + en + " HOSTILE  " + Km(near) : ""), "White", en > 0 ? new Color(255, 50, 50) : Gr, 0.7f * sc, TextAlignment.LEFT);
t.Position = new Vector2(vp.X + 6 * sc, vp.Y + 4 * sc); f.Add(t);
if (tg != null) {
var rc = new Color(255, 50, 50);
if (tv) f.Add(new MySprite(SpriteType.TEXTURE, "SquareHollow", tp, new Vector2(28 * sc), rc));
var dd = tg.P - me; var mv = _c == null ? new Vector3D() : _c.GetShipVelocities().LinearVelocity;
t = MySprite.CreateText("TGT " + Km(near) + "\nCLS " + (-Vector3D.Dot(tg.V - mv, dd / Math.Max(1, dd.Length()))).ToString("+0;-0") + " m/s\nSIZE " + (tg.Y == 2 ? "L" : tg.Y == 1 ? "S" : tg.Y == 3 ? "MSL" : "?"), "White", rc, 0.6f * sc, TextAlignment.LEFT);
t.Position = new Vector2(vp.X + 6 * sc, vp.Y + vp.Height - 62 * sc); f.Add(t);
}
f.Dispose();
}

// --- SCANMATH BEGIN ---
public static class ScanMath {
public static string GKey(string n) { return (n ?? "").Trim('[', ']', ' ').ToLower(); }
public static float Rpm(int cams, int ready, float cap, float cone, int rows, float range) {
return cams > 0 ? Math.Min(cap, Math.Max(0.5f, cone) * Math.Max(1, ready) * 166.7f / (Math.Max(1, rows) * Math.Max(1f, range))) : cap;
}
}
// --- SCANMATH END ---
