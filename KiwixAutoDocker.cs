/*
 ================================================================
   AUTODOCKER - Space Engineers (bloc programmable)
 ================================================================
   Blocs nÃ©cessaires sur le vaisseau :
     - 1 Remote Control (tÃ©lÃ©commande)
     - 1 connecteur (ajoutez [Dock] dans son nom si vous en avez plusieurs)
     - des gyroscopes + des propulseurs dans les 6 directions
     - (optionnel) un Ã©cran LCD avec [Dock] dans son nom

   Commandes (argument du bloc programmable) :
     record  : Ã  faire UNE fois, vaisseau amarrÃ© -> mÃ©morise le dock
     dock    : rejoint le point d'approche, s'aligne puis s'amarre
     undock  : se dÃ©samarre et recule dans l'axe du connecteur
     stop    : arrÃªt d'urgence, rend la main au pilote

   Note : la station doit Ãªtre fixe (le dock est mÃ©morisÃ© en
   coordonnÃ©es monde). Le dock reste mÃ©morisÃ© aprÃ¨s rechargement.
 ================================================================
*/

// ---------------- RÃ©glages ----------------
const string TAG = "[Dock]";
const double APPROACH_DIST = 40;     // m : distance du point d'approche devant le connecteur
const double TRAVEL_SPEED = 50;      // m/s : vitesse de l'autopilote jusqu'au point d'approche
const double FINAL_SPEED = 3;        // m/s : vitesse max de l'approche finale / du recul
const double CREEP_SPEED = 0.6;      // m/s : vitesse dans les 3 derniers mÃ¨tres
const double DECEL = 1.0;            // m/sÂ² : freinage visÃ© (plus petit = plus doux)
const double ARRIVE_TOL = 1.0;       // m : tolÃ©rance de position au point d'approche
const double ALIGN_TOL_DEG = 1.5;    // Â° : tolÃ©rance d'alignement avant l'approche finale
const double FINAL_TIMEOUT = 180;    // s : abandon si pas amarrÃ© aprÃ¨s ce dÃ©lai

const bool RECHARGE_BATTERIES = true;        // batteries en "Recharger" une fois amarrÃ©
const bool STOCKPILE_TANKS = true;           // rÃ©servoirs en "Stocker" une fois amarrÃ©
const bool LOCK_LANDING_GEAR = true;         // verrouille les trains d'atterrissage
const bool THRUSTERS_OFF_WHEN_DOCKED = true;

// RÃ©glages fins (normalement pas besoin d'y toucher)
const double VEL_GAIN = 1.5;
const double LAT_GAIN = 0.6;
const double GYRO_GAIN = 4.0;
const double MAX_ROT = 1.5;          // rad/s
const double GYRO_SIGN = -1;         // mettre 1 si le vaisseau tourne dans le mauvais sens

// ---------------- Script ----------------
enum Phase { Idle, Travel, Align, Final, Undock }
readonly string[] PHASE_NAMES = { "Repos", "Trajet", "Alignement", "Approche finale", "DÃ©samarrage" };

IMyRemoteControl rc;
IMyShipConnector conn;
readonly List<IMyThrust> thrusters = new List<IMyThrust>();
readonly List<IMyGyro> gyros = new List<IMyGyro>();
readonly List<IMyBatteryBlock> batteries = new List<IMyBatteryBlock>();
readonly List<IMyGasTank> tanks = new List<IMyGasTank>();
readonly List<IMyLandingGear> gears = new List<IMyLandingGear>();
readonly List<IMyTextPanel> lcds = new List<IMyTextPanel>();
readonly double[] maxThrust = new double[6];

bool hasDock;
Vector3D dockPos, dockFwd, dockUp, dockOut;     // dock mÃ©morisÃ©
Vector3D target, holdFwd, holdUp, axisOut;      // consigne en cours
Phase phase = Phase.Idle;
double phaseTime, stableTime;
string status = "PrÃªt";

Vector3D ApproachPt { get { return dockPos + dockOut * APPROACH_DIST; } }

public Program()
{
    Load();
    FindBlocks();
    if (status == "PrÃªt")
        status = hasDock ? "PrÃªt (dock enregistrÃ©)" : "Amarrez-vous puis lancez 'record'";
    Display();
}

public void Save()
{
    Storage = hasDock
        ? string.Join(";", dockPos.ToString(), dockFwd.ToString(), dockUp.ToString(), dockOut.ToString())
        : "";
}

void Load()
{
    var p = Storage.Split(';');
    hasDock = p.Length == 4
        && Vector3D.TryParse(p[0], out dockPos) && Vector3D.TryParse(p[1], out dockFwd)
        && Vector3D.TryParse(p[2], out dockUp) && Vector3D.TryParse(p[3], out dockOut);
}

public void Main(string argument, UpdateType updateSource)
{
    if (!string.IsNullOrWhiteSpace(argument)) Command(argument.Trim().ToLower());
    else if ((updateSource & (UpdateType.Update1 | UpdateType.Update10)) != 0) Tick();
    Display();
}

// ---------------- Commandes ----------------
void Command(string cmd)
{
    if (!FindBlocks()) { string err = status; Stop(err); return; }
    switch (cmd)
    {
        case "record": Record(); break;
        case "dock": StartDock(); break;
        case "undock": StartUndock(); break;
        case "stop": Stop("ArrÃªt manuel"); break;
        default: status = "Commande inconnue : " + cmd; break;
    }
}

void Record()
{
    if (conn.Status != MyShipConnectorStatus.Connected)
    { status = "Il faut Ãªtre amarrÃ© pour enregistrer le dock"; return; }
    dockPos = rc.GetPosition();
    dockFwd = rc.WorldMatrix.Forward;
    dockUp = rc.WorldMatrix.Up;
    dockOut = conn.WorldMatrix.Backward;   // direction de sortie du connecteur
    hasDock = true;
    Save();
    status = "Dock enregistrÃ© !";
}

void StartDock()
{
    if (!hasDock) { status = "Aucun dock enregistrÃ©"; return; }
    if (conn.Status == MyShipConnectorStatus.Connected) { status = "DÃ©jÃ  amarrÃ©"; return; }
    PrepareFlight();
    holdFwd = dockFwd; holdUp = dockUp; axisOut = dockOut;

    double d = Vector3D.Distance(rc.GetPosition(), ApproachPt);
    if (d > 15)
    {
        rc.ClearWaypoints();
        rc.AddWaypoint(ApproachPt, "Approche dock");
        rc.FlightMode = FlightMode.OneWay;
        rc.Direction = Base6Directions.Direction.Forward;
        rc.SetCollisionAvoidance(true);
        rc.SetDockingMode(false);
        rc.SpeedLimit = (float)TRAVEL_SPEED;
        rc.SetAutoPilotEnabled(true);
        SetPhase(Phase.Travel);
    }
    else BeginAlign();
}

void StartUndock()
{
    if (conn.Status != MyShipConnectorStatus.Connected) { status = "Pas amarrÃ©"; return; }
    holdFwd = rc.WorldMatrix.Forward;
    holdUp = rc.WorldMatrix.Up;
    axisOut = conn.WorldMatrix.Backward;
    target = rc.GetPosition() + axisOut * APPROACH_DIST;
    PrepareFlight();
    conn.Disconnect();
    SetPhase(Phase.Undock);
}

void BeginAlign() { target = ApproachPt; SetPhase(Phase.Align); }
void BeginFinal() { target = dockPos; SetPhase(Phase.Final); }

// ---------------- Boucle ----------------
void Tick()
{
    if (rc == null || conn == null || !rc.IsFunctional) { Stop("Bloc manquant ou dÃ©truit"); return; }
    double dt = Runtime.TimeSinceLastRun.TotalSeconds;
    phaseTime += dt;
    Vector3D pos = rc.GetPosition();
    double speed = rc.GetShipSpeed();

    switch (phase)
    {
        case Phase.Travel:
        {
            double d = Vector3D.Distance(pos, ApproachPt);
            status = "Vers le point d'approche : " + d.ToString("0") + " m";
            if (d < 5) BeginAlign();
            else if (!rc.IsAutoPilotEnabled)
            {
                if (d < 20) BeginAlign();
                else Stop("Autopilote interrompu (obstacle ?)");
            }
            break;
        }
        case Phase.Align:
        {
            double ang = Rotate();
            Fly(target, FINAL_SPEED, false);
            double d = Vector3D.Distance(pos, target);
            status = "Alignement : " + ang.ToString("0.0") + "Â° / " + d.ToString("0.0") + " m";
            if (ang < ALIGN_TOL_DEG && d < ARRIVE_TOL && speed < 0.3) stableTime += dt; else stableTime = 0;
            if (stableTime > 1) BeginFinal();
            else if (phaseTime > 60) Stop("Alignement impossible");
            break;
        }
        case Phase.Final:
        {
            Rotate();
            Fly(dockPos, FINAL_SPEED, true);
            double d = Vector3D.Distance(pos, dockPos);
            status = "Approche finale : " + d.ToString("0.0") + " m";
            if (conn.Status == MyShipConnectorStatus.Connectable) conn.Connect();
            if (conn.Status == MyShipConnectorStatus.Connected) Docked();
            else if (phaseTime > FINAL_TIMEOUT) Stop("DÃ©lai dÃ©passÃ©, amarrage annulÃ©");
            else if (Vector3D.Dot(pos - dockPos, dockOut) < -2) Stop("Point d'amarrage dÃ©passÃ© !");
            break;
        }
        case Phase.Undock:
        {
            Rotate();
            Fly(target, FINAL_SPEED, true);
            double d = Vector3D.Distance(pos, target);
            status = "Recul : " + d.ToString("0.0") + " m";
            if (d < ARRIVE_TOL * 2 && speed < 0.5) Stop("DÃ©samarrÃ©, main au pilote");
            else if (phaseTime > FINAL_TIMEOUT) Stop("DÃ©lai dÃ©passÃ©");
            break;
        }
    }
}

void Docked()
{
    Release();
    if (LOCK_LANDING_GEAR) foreach (var g in gears) g.Lock();
    if (RECHARGE_BATTERIES) foreach (var b in batteries) b.ChargeMode = ChargeMode.Recharge;
    if (STOCKPILE_TANKS) foreach (var t in tanks) t.Stockpile = true;
    if (THRUSTERS_OFF_WHEN_DOCKED) foreach (var t in thrusters) t.Enabled = false;
    status = "AmarrÃ© !";
}

// ---------------- Pilotage ----------------
void Fly(Vector3D tgt, double maxSpeed, bool onAxis)
{
    Vector3D err = tgt - rc.GetPosition();
    Vector3D want;
    if (onAxis)
    {
        // Avance dans l'axe du connecteur + correction latÃ©rale
        Vector3D axis = -axisOut;
        double along = Vector3D.Dot(err, axis);
        Vector3D lat = err - axis * along;
        double lim = Math.Abs(along) < 3 ? Math.Min(maxSpeed, CREEP_SPEED) : maxSpeed;
        want = axis * (Math.Sign(along) * Brake(Math.Abs(along), lim)) + Cap(lat * LAT_GAIN, maxSpeed);
    }
    else
    {
        double d = err.Length();
        want = d > 0.01 ? err / d * Brake(d, maxSpeed) : Vector3D.Zero;
    }
    Vector3D acc = (want - rc.GetShipVelocities().LinearVelocity) * VEL_GAIN - rc.GetNaturalGravity();
    ApplyForce(acc * rc.CalculateShipMass().PhysicalMass);
}

double Brake(double d, double max) { return Math.Min(max, Math.Sqrt(2 * DECEL * d)); }

Vector3D Cap(Vector3D v, double max)
{
    double l = v.Length();
    return l > max ? v / l * max : v;
}

void ApplyForce(Vector3D force)
{
    MatrixD inv = MatrixD.Transpose(rc.WorldMatrix);
    Vector3D local = Vector3D.TransformNormal(force, inv);
    for (int i = 0; i < 6; i++) maxThrust[i] = 0;
    foreach (var t in thrusters) if (t.IsWorking) maxThrust[Dir(t, inv)] += t.MaxEffectiveThrust;
    foreach (var t in thrusters)
    {
        int i = Dir(t, inv);
        Vector3D ax = Base6Directions.GetVector((Base6Directions.Direction)i);
        double c = Vector3D.Dot(local, ax);
        t.ThrustOverridePercentage = (c > 0 && maxThrust[i] > 0) ? (float)Math.Min(1, c / maxThrust[i]) : 0f;
    }
}

int Dir(IMyThrust t, MatrixD inv)
{
    // Direction dans laquelle le propulseur pousse le vaisseau (repÃ¨re de la tÃ©lÃ©commande)
    return (int)Base6Directions.GetClosestDirection((Vector3)Vector3D.TransformNormal(t.WorldMatrix.Backward, inv));
}

double Rotate()
{
    MatrixD m = rc.WorldMatrix;
    Vector3D rot = Vector3D.Cross(m.Forward, holdFwd) + Vector3D.Cross(m.Up, holdUp);
    if (Vector3D.Dot(m.Forward, holdFwd) < 0) rot += m.Up;   // demi-tour
    rot *= GYRO_GAIN;
    if (rot.LengthSquared() > MAX_ROT * MAX_ROT) rot = Vector3D.Normalize(rot) * MAX_ROT;
    foreach (var g in gyros)
    {
        Vector3D l = Vector3D.TransformNormal(rot, MatrixD.Transpose(g.WorldMatrix)) * GYRO_SIGN;
        g.Pitch = (float)l.X;
        g.Yaw = (float)l.Y;
        g.Roll = (float)l.Z;
        g.GyroOverride = true;
    }
    return Math.Max(Angle(m.Forward, holdFwd), Angle(m.Up, holdUp));
}

double Angle(Vector3D a, Vector3D b)
{
    return Math.Acos(Math.Max(-1, Math.Min(1, Vector3D.Dot(a, b)))) * 180 / Math.PI;
}

// ---------------- Utilitaires ----------------
void SetPhase(Phase p)
{
    phase = p; phaseTime = 0; stableTime = 0;
    bool manual = p == Phase.Align || p == Phase.Final || p == Phase.Undock;
    if (manual) { rc.SetAutoPilotEnabled(false); rc.DampenersOverride = false; }
    Runtime.UpdateFrequency = p == Phase.Idle ? UpdateFrequency.None
        : (manual ? UpdateFrequency.Update1 : UpdateFrequency.Update10);
}

void PrepareFlight()
{
    foreach (var t in thrusters) { t.Enabled = true; t.ThrustOverridePercentage = 0f; }
    foreach (var g in gears) g.Unlock();
    foreach (var b in batteries) b.ChargeMode = ChargeMode.Auto;
    foreach (var t in tanks) t.Stockpile = false;
    rc.DampenersOverride = true;
}

void Release()
{
    foreach (var t in thrusters) t.ThrustOverridePercentage = 0f;
    foreach (var g in gyros) { g.Pitch = 0; g.Yaw = 0; g.Roll = 0; g.GyroOverride = false; }
    if (rc != null) { rc.SetAutoPilotEnabled(false); rc.DampenersOverride = true; }
    phase = Phase.Idle;
    Runtime.UpdateFrequency = UpdateFrequency.None;
}

void Stop(string msg) { Release(); status = msg; }

bool FindBlocks()
{
    var rcs = new List<IMyRemoteControl>();
    var cons = new List<IMyShipConnector>();
    GridTerminalSystem.GetBlocksOfType(rcs, b => b.IsSameConstructAs(Me));
    GridTerminalSystem.GetBlocksOfType(cons, b => b.IsSameConstructAs(Me));
    rc = rcs.Find(b => b.CustomName.Contains(TAG)) ?? (rcs.Count > 0 ? rcs[0] : null);
    conn = cons.Find(b => b.CustomName.Contains(TAG)) ?? (cons.Count > 0 ? cons[0] : null);
    GridTerminalSystem.GetBlocksOfType(thrusters, b => b.IsSameConstructAs(Me));
    GridTerminalSystem.GetBlocksOfType(gyros, b => b.IsSameConstructAs(Me));
    GridTerminalSystem.GetBlocksOfType(batteries, b => b.IsSameConstructAs(Me));
    GridTerminalSystem.GetBlocksOfType(tanks, b => b.IsSameConstructAs(Me));
    GridTerminalSystem.GetBlocksOfType(gears, b => b.IsSameConstructAs(Me));
    GridTerminalSystem.GetBlocksOfType(lcds, b => b.IsSameConstructAs(Me) && b.CustomName.Contains(TAG));

    if (rc == null) { status = "ERREUR : aucune tÃ©lÃ©commande (Remote Control)"; return false; }
    if (conn == null) { status = "ERREUR : aucun connecteur"; return false; }
    if (gyros.Count == 0) { status = "ERREUR : aucun gyroscope"; return false; }
    if (thrusters.Count == 0) { status = "ERREUR : aucun propulseur"; return false; }
    return true;
}

void Display()
{
    string txt = "=== AUTODOCKER ===\n"
        + "Phase : " + PHASE_NAMES[(int)phase] + "\n"
        + status + "\n"
        + (hasDock ? "Dock : enregistrÃ©" : "Dock : non enregistrÃ©");
    Echo(txt);
    var s = Me.GetSurface(0);
    s.ContentType = ContentType.TEXT_AND_IMAGE;
    s.WriteText(txt);
    foreach (var l in lcds) { l.ContentType = ContentType.TEXT_AND_IMAGE; l.WriteText(txt); }
}
