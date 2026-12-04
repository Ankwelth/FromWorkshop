// =====================================================================
//  PLANETARY IMPACT GUIDANCE  v1.0
//  Space Engineers - programmable block script
// =====================================================================
//  Paste a GPS into this programmable block's Argument field and press
//  Run. The ship climbs out of the gravity well, travels around the
//  planet (outside the well) to the side the target is on, then dives
//  onto the target with forward thrust overridden to 100%.
//  Also handles planet -> planet, ground -> orbit, orbit -> ground and
//  targets in open space. Nearby ground targets get a direct pop-up
//  dive instead of the full trip out of the well.
//
//  SHIP REQUIREMENTS
//   * A Remote Control (or cockpit) facing the ship's nose. If there
//     are several, name the one to use in CONTROLLER_NAME below.
//   * Main thrusters that push the ship FORWARD (mounted at the back).
//     Use hydrogen or ion: atmospheric thrusters can't leave a planet.
//     Ships that lift on belly thrusters climb level, rockets nose-up.
//   * Gyroscopes. Side/lift thrusters are optional but sharpen aim.
//   * Everything on the same construct as this programmable block
//     (rotors/pistons are fine; ships docked by connector are ignored).
//     If it hangs on a merge block, release the merge block first.
//
//  ARGUMENTS
//   GPS:Name:X:Y:Z:   launch at that point (the GPS colour code is OK).
//                     Sending a new GPS mid-flight retargets.
//   abort             stop: overrides released, dampeners back on
// =====================================================================

// ----------------------------- SETTINGS ------------------------------
const string CONTROLLER_NAME = "";       // exact controller name to use; "" = first Remote Control found
const double MAX_SPEED = 100;            // world speed limit in m/s (vanilla 100). Raise it if you run a speed mod
const double TRAVEL_MARGIN = 3000;       // how far outside a gravity well (m) to fly when going around a planet
const double DIVE_ELEVATION_DEG = 70;    // the dive starts once the ship is at least this steep above the target
const double MIN_DIVE_ALTITUDE = 1500;   // never start a dive lower than this above the ground (m)
const double CLIMB_TILT_DEG = 0;         // 0 = climb straight up; e.g. 30 = lean toward the target while climbing
const double MAX_PLANET_RADIUS = 120000; // largest planet radius (m); safety bound for planets not detected yet
const double SPACE_TERMINAL_RANGE = 2000;  // no planet near the target: the attack run starts at this range (m).
                                           // Keep it under ~2500: a small moon's gravity starts ~2.5 km above its ground
const double NAV_CONSTANT = 4;           // proportional navigation gain (3..5)
const bool PREPARE_ON_LAUNCH = true;     // unlock landing gear, undock connectors, tanks off stockpile, batteries auto
// ---------------------------------------------------------------------

// Internal tuning - no need to touch.
const double SURFACE_BAND = 1.25;     // target below 1.25 x sea-level radius = ground target (dive from above)
const double KEEP_OUT = 1.15;         // planets count as solid out to 1.15 x sea-level radius (mountains)
const double LOS_HYSTERESIS = 2000;   // extra clearance (m) needed before leaving a go-around
const double VEL_GAIN = 0.8;          // velocity controller gain (1/s)
const double ALT_GAIN = 0.02;         // travel-altitude hold gain (1/s)
const double HEADING_BIAS = 0.5;      // m/s^2: keeps the nose on the travel direction while coasting
const double TURN_RATE_MAX = 3.0;     // rad/s
const double TURN_ACCEL = 1.5;        // rad/s^2, used to ease off rotation before the aim point
const double FULL_THRUST_ANGLE = 0.35; // rad (~20 deg): attack run goes 100% once the nose is this close to the aim
const double LIFTOFF_HEIGHT = 30;     // m: hold attitude while leaving the pad if a thruster group points up
const double STALL_TIME = 8;          // s without movement before the script gives up
const double CAUTION_STOP = 1500;     // m: near an undetected planet, keep the turning circle within this

enum Phase { Idle, Climb, Navigate, Terminal }

class Planet
{
    public Vector3D C;     // centre
    public double Rsl;     // sea-level radius
    public double Redge;   // radius where its gravity ends (0 = not measured yet)
}

const int FW = 0, BW = 1, LT = 2, RT = 3, UP = 4, DN = 5;
readonly Vector3D[] AXIS = {
    new Vector3D(0, 0, -1), new Vector3D(0, 0, 1),
    new Vector3D(-1, 0, 0), new Vector3D(1, 0, 0),
    new Vector3D(0, 1, 0), new Vector3D(0, -1, 0) };

Phase phase = Phase.Idle;
string mode = "", status = "", targetName = "";
Vector3D target;
List<Planet> planets = new List<Planet>();
Planet gravPlanet;
bool wasInGrav, gravKnown, newPlanet, liftoff, terminalPlanetKnown, goingAround;
double liftoffAlt, stallTime, aimError, pathLeft, displayTimer;

IMyShipController rc;
List<IMyThrust> thrusters = new List<IMyThrust>();
List<IMyGyro> gyros = new List<IMyGyro>();
List<IMyThrust>[] grp = new List<IMyThrust>[6];
double[] cap = new double[6];

MatrixD M;
Vector3D P, V, G;
double gMag, mass = 1, altSurface, dt;
bool inGrav;

public Program()
{
    for (int i = 0; i < 6; i++) grp[i] = new List<IMyThrust>();
    Load();
    if (phase != Phase.Idle)
    {
        if (FindBlocks())
        {
            gravKnown = false;
            SetPhase(phase);
            if (phase != Phase.Terminal) mode = "resuming";
            status = "Resumed after reload.";
        }
        else phase = Phase.Idle;
    }
    ShowStatus();
}

public void Save()
{
    if (phase == Phase.Idle) { Storage = ""; return; }
    var sb = new StringBuilder("IG1;");
    sb.Append((int)phase).Append(';').Append(targetName.Replace(";", ",")).Append(';');
    Vec(sb, target);
    sb.Append(planets.Count);
    foreach (var p in planets)
    {
        sb.Append(';');
        Vec(sb, p.C);
        sb.Append(Num(p.Rsl)).Append(';').Append(Num(p.Redge));
    }
    Storage = sb.ToString();
}

public void Main(string argument, UpdateType updateSource)
{
    if (!string.IsNullOrWhiteSpace(argument)) { Command(argument.Trim()); return; }
    if ((updateSource & (UpdateType.Update1 | UpdateType.Update10 | UpdateType.Update100)) == 0) { ShowStatus(); return; }
    if (phase == Phase.Idle) { Runtime.UpdateFrequency = UpdateFrequency.None; return; }
    Tick();
}

// ------------------------------ commands ------------------------------
void Command(string arg)
{
    string a = arg.ToLowerInvariant();
    if (a == "abort" || a == "stop" || a == "reset") { Abort("Stopped by command."); return; }
    string name;
    Vector3D pos;
    if (ParseGps(arg, out name, out pos)) { Launch(name, pos); return; }
    status = "Argument not understood.\nPaste a GPS like GPS:Name:X:Y:Z:\nor type abort.";
    ShowStatus();
}

void Launch(string name, Vector3D pos)
{
    status = "";
    if (!FindBlocks()) { ShowStatus(); return; }
    target = pos;
    targetName = name;
    gravPlanet = null;            // planets never move, so the map from earlier flights is kept
    gravKnown = false;
    goingAround = false;
    stallTime = 0;
    if (PREPARE_ON_LAUNCH) Prepare();
    rc.DampenersOverride = false;
    rc.HandBrake = false;
    dt = 1.0 / 6;
    ReadSensors();
    UpdatePlanets();
    liftoff = inGrav && altSurface < 50;
    liftoffAlt = altSurface;
    if (inGrav && cap[FW] / mass < gMag && cap[UP] / mass < gMag)
        status = "WARNING: thrust/weight is below 1 here.";
    SetPhase(inGrav ? Phase.Climb : Phase.Navigate);
    mode = inGrav ? "climbing out of gravity well" : "navigating";
    ShowStatus();
}

void Abort(string msg)
{
    foreach (var t in thrusters) if (!t.Closed) t.ThrustOverridePercentage = 0f;
    foreach (var g in gyros)
        if (!g.Closed) { g.Pitch = 0f; g.Yaw = 0f; g.Roll = 0f; g.GyroOverride = false; }
    if (rc != null && !rc.Closed) rc.DampenersOverride = true;
    phase = Phase.Idle;
    mode = "";
    Runtime.UpdateFrequency = UpdateFrequency.None;
    status = msg;
    ShowStatus();
}

void SetPhase(Phase p)
{
    phase = p;
    Runtime.UpdateFrequency = p == Phase.Terminal ? UpdateFrequency.Update1 : UpdateFrequency.Update10;
    if (p == Phase.Terminal)
    {
        terminalPlanetKnown = TargetPlanet() != null;
        mode = "ATTACK RUN - full forward thrust";
    }
}

// ------------------------------- blocks -------------------------------
bool FindBlocks()
{
    rc = null;
    var ctrls = new List<IMyShipController>();
    GridTerminalSystem.GetBlocksOfType(ctrls, b => b.IsSameConstructAs(Me) && b.CanControlShip);
    foreach (var c in ctrls)
    {
        if (CONTROLLER_NAME.Length > 0)
        {
            if (c.CustomName == CONTROLLER_NAME) { rc = c; break; }
            continue;
        }
        if (c is IMyRemoteControl) { rc = c; break; }
        if (rc == null) rc = c;
    }
    if (rc == null)
    {
        status = CONTROLLER_NAME.Length > 0 ? "ERROR: controller '" + CONTROLLER_NAME + "' not found."
                                            : "ERROR: no Remote Control or cockpit on this ship.";
        return false;
    }
    GridTerminalSystem.GetBlocksOfType(gyros, b => b.IsSameConstructAs(Me));
    GridTerminalSystem.GetBlocksOfType(thrusters, b => b.IsSameConstructAs(Me));
    for (int i = 0; i < 6; i++) grp[i].Clear();
    MatrixD m = rc.WorldMatrix;
    foreach (var t in thrusters)
    {
        Vector3D push = t.WorldMatrix.Backward;   // a thruster pushes opposite to its nozzle
        int best = -1;
        double bestDot = 0.9;
        for (int i = 0; i < 6; i++)
        {
            double d = Vector3D.Dot(push, Vector3D.TransformNormal(AXIS[i], m));
            if (d > bestDot) { bestDot = d; best = i; }
        }
        if (best >= 0) grp[best].Add(t);
    }
    if (gyros.Count == 0) { status = "ERROR: no gyroscopes on this ship."; return false; }
    if (grp[FW].Count == 0)
    {
        status = "ERROR: no thrusters push this ship forward.\nDoes the controller face the nose?";
        return false;
    }
    return true;
}

void Prepare()
{
    var gears = new List<IMyLandingGear>();
    GridTerminalSystem.GetBlocksOfType(gears, b => b.IsSameConstructAs(Me));
    foreach (var g in gears) { g.AutoLock = false; g.Unlock(); }
    var cons = new List<IMyShipConnector>();
    GridTerminalSystem.GetBlocksOfType(cons, b => b.IsSameConstructAs(Me));
    foreach (var c in cons) c.Disconnect();
    var tanks = new List<IMyGasTank>();
    GridTerminalSystem.GetBlocksOfType(tanks, b => b.IsSameConstructAs(Me));
    foreach (var t in tanks) t.Stockpile = false;
    var bats = new List<IMyBatteryBlock>();
    GridTerminalSystem.GetBlocksOfType(bats, b => b.IsSameConstructAs(Me));
    foreach (var b in bats) b.ChargeMode = ChargeMode.Auto;
    foreach (var t in thrusters) t.Enabled = true;
    foreach (var g in gyros) g.Enabled = true;
}

// ------------------------------ sensing -------------------------------
void ReadSensors()
{
    M = rc.WorldMatrix;
    P = rc.CenterOfMass;
    V = rc.GetShipVelocities().LinearVelocity;
    G = rc.GetNaturalGravity();
    gMag = G.Length();
    inGrav = gMag > 0.01;
    mass = Math.Max(rc.CalculateShipMass().PhysicalMass, 1f);
    altSurface = double.MaxValue;
    double e;
    if (inGrav && rc.TryGetPlanetElevation(MyPlanetElevation.Surface, out e)) altSurface = e;
    for (int i = 0; i < 6; i++)
    {
        double c = 0;
        foreach (var t in grp[i])
            if (!t.Closed && t.IsFunctional && t.Enabled) c += t.MaxEffectiveThrust;
        cap[i] = c;
    }
}

// Records every planet whose gravity well we touch, and measures where each well ends.
void UpdatePlanets()
{
    newPlanet = false;
    if (inGrav)
    {
        Vector3D c;
        if (rc.TryGetPlanetPosition(out c))
        {
            Planet p = null;
            foreach (var q in planets) if (Vector3D.DistanceSquared(q.C, c) < 1e6) { p = q; break; }
            double r = Vector3D.Distance(P, c);
            if (p == null)
            {
                double sl;
                double rsl = rc.TryGetPlanetElevation(MyPlanetElevation.Sealevel, out sl) ? r - sl
                                                                                         : Math.Min(r, MAX_PLANET_RADIUS);
                p = new Planet { C = c, Rsl = rsl, Redge = 0 };
                planets.Add(p);
                newPlanet = true;
            }
            if (gravKnown && !wasInGrav) p.Redge = r;   // just crossed into the well
            gravPlanet = p;
        }
    }
    else
    {
        if (gravKnown && wasInGrav && gravPlanet != null) gravPlanet.Redge = Vector3D.Distance(P, gravPlanet.C);
        gravPlanet = null;
    }
    wasInGrav = inGrav;
    gravKnown = true;
}

double EdgeRadius(Planet p)
{
    if (p.Redge > 0) return p.Redge;
    if (p == gravPlanet)
    {
        double r = Vector3D.Distance(P, p.C);
        if (r > p.Rsl * KEEP_OUT) return r * Math.Pow(gMag / (0.05 * 9.81), 1.0 / 7.0);   // g ~ 1/r^7 above the hills
    }
    return p.Rsl * 1.75;
}

// Planet the target belongs to (on its surface or inside its gravity well), if we know it yet.
Planet TargetPlanet()
{
    Planet best = null;
    double bestD = double.MaxValue;
    foreach (var p in planets)
    {
        double d = Vector3D.Distance(target, p.C);
        if (d < Math.Max(p.Rsl * SURFACE_BAND, EdgeRadius(p)) && d < bestD) { best = p; bestD = d; }
    }
    return best;
}

bool IsGroundTarget(Planet p) { return Vector3D.Distance(target, p.C) < p.Rsl * SURFACE_BAND; }

// Unit vector, or 'fallback' if v is (nearly) zero - never lets a NaN reach the gyros.
Vector3D Dir(Vector3D v, Vector3D fallback)
{
    double l = v.Length();
    return l > 1e-6 ? v / l : fallback;
}

// "Up" at the target (away from the planet centre).
Vector3D TargetUp(Planet p) { return Dir(target - p.C, Dir(P - p.C, Vector3D.Up)); }

// How steep the ship sits above the target, in degrees (90 = straight overhead).
double ElevationDeg(Planet p)
{
    Vector3D up = TargetUp(p);
    Vector3D toShip = P - target;
    double d = toShip.Length();
    if (d < 1) return 90;
    return Math.Asin(MathHelper.Clamp(Vector3D.Dot(up, toShip / d), -1, 1)) * 180 / Math.PI;
}

// First known planet that blocks the straight line a->b.
Planet Blocking(Vector3D a, Vector3D b, double extra)
{
    Planet best = null;
    double bestT = 2;
    Vector3D d = b - a;
    double dd = d.LengthSquared();
    foreach (var p in planets)
    {
        double rk = p.Rsl * KEEP_OUT + extra;
        double t = dd > 0 ? MathHelper.Clamp(Vector3D.Dot(p.C - a, d) / dd, 0, 1) : 0;
        if (Vector3D.DistanceSquared(a + d * t, p.C) < rk * rk && t < bestT) { best = p; bestT = t; }
    }
    return best;
}

// ------------------------------ main loop -----------------------------
void Tick()
{
    dt = Runtime.TimeSinceLastRun.TotalSeconds;
    if (dt <= 0 || dt > 2) dt = phase == Phase.Terminal ? 1.0 / 60 : 1.0 / 6;
    if (rc == null || rc.Closed || !rc.IsFunctional)
        if (!FindBlocks()) { Abort("Controller lost - aborted."); return; }
    ReadSensors();
    UpdatePlanets();
    if (phase == Phase.Terminal && newPlanet && !terminalPlanetKnown) SetPhase(Phase.Navigate);

    if (phase == Phase.Climb) Climb();
    else if (phase == Phase.Navigate) Navigate();
    else if (phase == Phase.Terminal) Terminal();
    if (phase == Phase.Idle) return;

    stallTime = V.LengthSquared() < 1 ? stallTime + dt : 0;
    if (stallTime > STALL_TIME)
    {
        Abort(phase == Phase.Terminal ? "Stopped during the attack run (impact?).\nOverrides released."
                                      : "Ship is not moving - check thrust and fuel.\nAborted.");
        return;
    }
    displayTimer -= dt;
    if (displayTimer <= 0) { displayTimer = 1; ShowStatus(); }
}

// Phase 1: straight up (or leaning, see CLIMB_TILT_DEG) until the gravity well ends.
void Climb()
{
    if (!inGrav) { SetPhase(Phase.Navigate); Navigate(); return; }
    Planet p = gravPlanet;
    if (p != null && TargetPlanet() == p && altSurface >= MIN_DIVE_ALTITUDE)
    {
        bool go = IsGroundTarget(p) ? DiveReady(p) : Blocking(P, target, 0) == null;
        if (go) { SetPhase(Phase.Terminal); Terminal(); return; }
    }
    mode = "climbing out of gravity well";
    Vector3D up = -G / gMag;
    Vector3D vDes = up * MAX_SPEED;
    double tilt = MathHelper.Clamp(CLIMB_TILT_DEG, 0, 60) * Math.PI / 180;
    if (tilt > 0 && altSurface > MIN_DIVE_ALTITUDE)
    {
        Vector3D h = target - P;
        h -= up * Vector3D.Dot(h, up);
        if (h.LengthSquared() > 1)
        {
            h.Normalize();
            vDes = (up * Math.Cos(tilt) + h * Math.Sin(tilt)) * MAX_SPEED;
        }
    }
    pathLeft = (p != null ? EdgeRadius(p) - Vector3D.Distance(P, p.C) : 0) + Vector3D.Distance(P, target);
    FlyVelocity(vDes, ClimbAxis(up));
}

int ClimbAxis(Vector3D up)
{
    if (liftoff)
    {
        if (altSurface - liftoffAlt > LIFTOFF_HEIGHT || altSurface > 200) liftoff = false;
        else
        {
            // leave the pad in the current attitude if some thruster group already points up and can lift
            int best = -1;
            double bd = 0.8;
            for (int i = 0; i < 6; i++)
            {
                if (cap[i] / mass < gMag * 1.1) continue;
                double d = Vector3D.Dot(Vector3D.TransformNormal(AXIS[i], M), up);
                if (d > bd) { bd = d; best = i; }
            }
            if (best >= 0) return best;
            liftoff = false;
        }
    }
    return cap[UP] > cap[FW] * 1.2 ? UP : FW;
}

// Phase 2: pick the route - go around a planet, cruise straight, or start the attack run.
void Navigate()
{
    Planet tp = TargetPlanet();
    if (tp != null && IsGroundTarget(tp))
    {
        if (DiveReady(tp)) { SetPhase(Phase.Terminal); Terminal(); return; }
        double rTravel = Math.Max(EdgeRadius(tp) + TRAVEL_MARGIN, Vector3D.Distance(target, tp.C) + DiveRoom());
        GoAround(tp, TargetUp(tp), rTravel, "flying to the target's side of the planet");
        return;
    }
    Planet blk = Blocking(P, target, goingAround ? LOS_HYSTERESIS : 0);
    if (blk != null) { GoAround(blk, TargetUp(blk), EdgeRadius(blk) + TRAVEL_MARGIN, "going around a planet"); return; }
    goingAround = false;
    double dist = Vector3D.Distance(P, target);
    if (tp != null || dist < SPACE_TERMINAL_RANGE) { SetPhase(Phase.Terminal); Terminal(); return; }
    Cruise(dist);
}

// Steep enough above a ground target, and either high enough to swing into the dive or already heading at it.
bool DiveReady(Planet p)
{
    if (ElevationDeg(p) < DIVE_ELEVATION_DEG || Vector3D.Distance(P, p.C) <= Vector3D.Distance(target, p.C)) return false;
    Vector3D los = target - P;
    double d = los.Length();
    return d >= 0.5 * DiveRoom() || Vector3D.Dot(V, los) > 0.9 * V.Length() * d;
}

// Height above a ground target the attack run needs to swing from cruise into the dive:
// a few turning radii at full speed plus ~10 s of flight. Matters on small moons and with speed mods.
double DiveRoom()
{
    double a = Math.Max(cap[FW] / mass, 1);
    return 3 * MAX_SPEED * MAX_SPEED / a + 10 * MAX_SPEED;
}

// Fly a great circle around planet p at radius rTravel, toward direction 'goal' (seen from its centre).
void GoAround(Planet p, Vector3D goal, double rTravel, string what)
{
    goingAround = true;
    mode = what;
    Vector3D r = P - p.C;
    double rl = r.Length();
    Vector3D rh = r / rl;
    Vector3D tang = goal - rh * Vector3D.Dot(goal, rh);
    if (tang.LengthSquared() < 1e-6)
    {   // target straight through the planet: any way round is equally short
        tang = V - rh * Vector3D.Dot(V, rh);
        if (tang.LengthSquared() < 1) tang = Vector3D.Cross(rh, M.Right);
        if (tang.LengthSquared() < 1e-6) tang = Vector3D.Cross(rh, M.Up);
    }
    tang = Vector3D.Normalize(tang);
    double vr = MathHelper.Clamp((rTravel - rl) * ALT_GAIN, -0.6 * MAX_SPEED, 0.6 * MAX_SPEED);
    double vt = Math.Sqrt(Math.Max(MAX_SPEED * MAX_SPEED - vr * vr, 0));
    double ang = Math.Acos(MathHelper.Clamp(Vector3D.Dot(rh, goal), -1, 1));
    pathLeft = ang * rTravel + Vector3D.Distance(p.C + goal * rTravel, target);
    FlyVelocity(tang * vt + rh * vr, FW);
}

// Straight line through space. Near a target whose planet hasn't been detected yet, keep speed
// low enough to dodge it: that planet (radius <= MAX_PLANET_RADIUS) lies within 2.25 radii of the target.
void Cruise(double dist)
{
    mode = "cruising to target";
    double v = MAX_SPEED;
    if (dist < 2.25 * MAX_PLANET_RADIUS)
    {
        double a = Math.Max(cap[FW] / mass * 0.5, 0.5);
        v = Math.Min(v, Math.Sqrt(2 * a * CAUTION_STOP));
        if (v < MAX_SPEED) mode = "approaching target (planet not detected yet)";
    }
    pathLeft = dist;
    FlyVelocity((target - P) / dist * v, FW);
}

// Phase 3: attack run. Proportional navigation + gravity compensation, forward thrust at 100%.
void Terminal()
{
    Vector3D R = target - P;
    double r = Math.Max(R.Length(), 1e-3);
    Vector3D Rh = R / r;
    double vc = Vector3D.Dot(V, Rh);
    Vector3D vPerp = V - Rh * vc;
    double tgo = r / Math.Max(vc, 0.25 * MAX_SPEED);
    Vector3D latThr = vPerp * (-NAV_CONSTANT / tgo) - (G - Rh * Vector3D.Dot(G, Rh));
    double A = cap[FW] / mass;
    double lat = latThr.Length();
    Vector3D heading = lat < A * 0.95 ? latThr + Rh * Math.Sqrt(A * A - lat * lat) : latThr + Rh * (A * 0.3);
    heading = Dir(heading, Rh);
    Aim(heading, FW);
    Thrust(heading * cap[FW], aimError < FULL_THRUST_ANGLE);
    pathLeft = r;
}

// ------------------------------ control -------------------------------
// Velocity hold: accelerate toward vDes, compensate gravity, point 'axis' along the needed thrust.
void FlyVelocity(Vector3D vDes, int axis)
{
    double aCmdMax = Math.Max(cap[axis] / mass - gMag, 1.0);
    Vector3D a = (vDes - V) * VEL_GAIN;
    double al = a.Length();
    if (al > aCmdMax) a *= aCmdMax / al;
    Vector3D aThr = a - G;
    Vector3D dirHint = vDes.LengthSquared() > 1 ? Vector3D.Normalize(vDes) : Vector3D.TransformNormal(AXIS[axis], M);
    Vector3D heading = aThr + dirHint * HEADING_BIAS;
    if (heading.LengthSquared() < 1e-9) heading = dirHint;
    Aim(Vector3D.Normalize(heading), axis);
    Thrust(aThr * mass, false);
}

// Rotate so the ship's local 'axis' points along world direction dir.
void Aim(Vector3D dir, int axis)
{
    Vector3D d = Vector3D.TransformNormal(dir, MatrixD.Transpose(M));
    double dl = d.Length();
    if (dl < 1e-9) { SetGyros(Vector3D.Zero); return; }
    d /= dl;
    Vector3D a = AXIS[axis];
    Vector3D ax = Vector3D.Cross(a, d);
    double s = ax.Length(), c = Vector3D.Dot(a, d);
    double ang = Math.Atan2(s, c);
    aimError = ang;
    Vector3D w;
    if (s < 1e-6)
    {
        if (c > 0) w = Vector3D.Zero;
        else w = Vector3D.Normalize(Vector3D.Cross(a, Math.Abs(a.Y) < 0.9 ? Vector3D.Up : Vector3D.Right)) * Math.PI;
    }
    else w = ax / s * ang;
    w *= Math.Min(5.0, 0.5 / Math.Max(dt, 1.0 / 60));
    double wl = w.Length();
    double wMax = Math.Min(TURN_RATE_MAX, Math.Sqrt(2 * TURN_ACCEL * ang));
    if (wl > wMax && wl > 0) w *= wMax / wl;
    SetGyros(Vector3D.TransformNormal(w, M));
}

// World angular velocity (rad/s) -> gyro overrides. Gyro axes are mirrored (Pitch/Yaw/Roll = -X/-Y/-Z).
void SetGyros(Vector3D wWorld)
{
    if (double.IsNaN(wWorld.X + wWorld.Y + wWorld.Z)) wWorld = Vector3D.Zero;
    foreach (var g in gyros)
    {
        if (g.Closed) continue;
        Vector3D l = Vector3D.TransformNormal(wWorld, MatrixD.Transpose(g.WorldMatrix));
        float p = (float)-l.X, y = (float)-l.Y, r = (float)-l.Z;
        if (Math.Abs(g.Pitch - p) > 1e-4f) g.Pitch = p;
        if (Math.Abs(g.Yaw - y) > 1e-4f) g.Yaw = y;
        if (Math.Abs(g.Roll - r) > 1e-4f) g.Roll = r;
        if (!g.GyroOverride) g.GyroOverride = true;
    }
}

// Split a world force (N) over the six thruster groups. fullForward = forward group at 100%.
void Thrust(Vector3D F, bool fullForward)
{
    if (double.IsNaN(F.X + F.Y + F.Z)) F = Vector3D.Zero;
    if (fullForward) { SetGroup(FW, cap[FW]); SetGroup(BW, 0); }
    else SetPair(FW, BW, Vector3D.Dot(F, M.Forward));
    SetPair(RT, LT, Vector3D.Dot(F, M.Right));
    SetPair(UP, DN, Vector3D.Dot(F, M.Up));
}

void SetPair(int pos, int neg, double f)
{
    if (f >= 0) { SetGroup(pos, f); SetGroup(neg, 0); }
    else { SetGroup(neg, -f); SetGroup(pos, 0); }
}

void SetGroup(int g, double force)
{
    float pct = cap[g] > 1 ? (float)MathHelper.Clamp(force / cap[g], 0, 1) : 0f;
    foreach (var t in grp[g])
        if (!t.Closed && t.ThrustOverridePercentage != pct) t.ThrustOverridePercentage = pct;
}

// ------------------------------- parsing ------------------------------
bool ParseGps(string s, out string name, out Vector3D pos)
{
    name = "";
    pos = Vector3D.Zero;
    int i = s.IndexOf("GPS:", StringComparison.OrdinalIgnoreCase);
    if (i < 0) return false;
    string[] f = s.Substring(i).Split(':');
    double x, y, z;
    if (f.Length < 5 || !Num(f[2], out x) || !Num(f[3], out y) || !Num(f[4], out z)) return false;
    name = f[1].Trim();
    pos = new Vector3D(x, y, z);
    return true;
}

// Culture-proof number parser (GPS strings always use '.', whatever the PC's language).
bool Num(string s, out double v)
{
    v = 0;
    s = s.Trim();
    int i = 0, n = s.Length;
    bool neg = false, any = false;
    if (i < n && (s[i] == '-' || s[i] == '\u2212')) { neg = true; i++; }
    else if (i < n && s[i] == '+') i++;
    while (i < n && s[i] >= '0' && s[i] <= '9') { v = v * 10 + (s[i] - '0'); i++; any = true; }
    if (i < n && (s[i] == '.' || s[i] == ','))
    {
        i++;
        double f = 0.1;
        while (i < n && s[i] >= '0' && s[i] <= '9') { v += (s[i] - '0') * f; f *= 0.1; i++; any = true; }
    }
    if (any && i < n && (s[i] == 'e' || s[i] == 'E'))
    {
        i++;
        bool en = false;
        int ex = 0;
        if (i < n && (s[i] == '-' || s[i] == '+')) { en = s[i] == '-'; i++; }
        if (i >= n) return false;
        while (i < n && s[i] >= '0' && s[i] <= '9') { ex = ex * 10 + (s[i] - '0'); i++; }
        v *= Math.Pow(10, en ? -ex : ex);
    }
    if (!any || i != n) return false;
    if (neg) v = -v;
    return true;
}

string Num(double d) { return ((long)Math.Round(d * 1000)).ToString(); }   // stored as integer millimetres

void Vec(StringBuilder sb, Vector3D v)
{
    sb.Append(Num(v.X)).Append(';').Append(Num(v.Y)).Append(';').Append(Num(v.Z)).Append(';');
}

void Load()
{
    string s = Storage;
    if (string.IsNullOrEmpty(s) || !s.StartsWith("IG1;", StringComparison.Ordinal)) return;
    try
    {
        string[] t = s.Split(';');
        int k = 1;
        phase = (Phase)int.Parse(t[k++]);
        targetName = t[k++];
        target = new Vector3D(Mm(t[k++]), Mm(t[k++]), Mm(t[k++]));
        int n = int.Parse(t[k++]);
        planets.Clear();
        for (int i = 0; i < n; i++)
        {
            var p = new Planet();
            p.C = new Vector3D(Mm(t[k++]), Mm(t[k++]), Mm(t[k++]));
            p.Rsl = Mm(t[k++]);
            p.Redge = Mm(t[k++]);
            planets.Add(p);
        }
    }
    catch (Exception) { phase = Phase.Idle; planets.Clear(); }
}

double Mm(string s)
{
    double v;
    if (!Num(s, out v)) throw new Exception("bad storage");
    return v / 1000;
}

// ------------------------------- display ------------------------------
string Km(double m) { return m >= 10000 ? (m / 1000).ToString("0.0") + " km" : m.ToString("0") + " m"; }

void ShowStatus()
{
    var sb = new StringBuilder();
    sb.Append("PLANETARY IMPACT GUIDANCE\n");
    if (phase == Phase.Idle) sb.Append("Idle. Paste a GPS into Argument\nand press Run.\n");
    else
    {
        sb.Append(phase.ToString().ToUpperInvariant()).Append(": ").Append(mode).Append('\n');
        sb.Append("Target: ").Append(targetName).Append('\n');
        sb.Append("Distance: ").Append(Km(Vector3D.Distance(P, target))).Append('\n');
        sb.Append("Speed: ").Append(V.Length().ToString("0")).Append(" m/s\n");
        sb.Append(inGrav && altSurface < 1e9 ? "Altitude: " + Km(altSurface) : "Gravity: none").Append('\n');
        double s = Math.Max(V.Length(), 1);
        sb.Append("ETA: ~").Append((pathLeft / Math.Max(s, MAX_SPEED * 0.5) / 60).ToString("0.0")).Append(" min\n");
        sb.Append("Planets mapped: ").Append(planets.Count).Append('\n');
    }
    if (status.Length > 0) sb.Append(status).Append('\n');
    string text = sb.ToString();
    Echo(text);
    if (Me.SurfaceCount > 0)
    {
        var surf = Me.GetSurface(0);
        surf.ContentType = ContentType.TEXT_AND_IMAGE;
        surf.WriteText(text);
    }
}
