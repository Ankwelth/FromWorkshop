// Orbit Leveler: keeps the ship's bottom facing the nearest planet.
// Needs: a cockpit or remote control (main cockpit preferred) and gyros on this grid.
// Arguments: on, off, toggle
const double Gain = 2.0;      // how hard it corrects tilt
const double MaxRate = 1.0;   // max correction speed, rad/s
const double YawScale = 0.05; // mouse yaw sensitivity while leveling
bool enabled = true;
IMyShipController ctrl;
List<IMyGyro> gyros = new List<IMyGyro>();
public Program() {
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
    var ctrls = new List<IMyShipController>();
    GridTerminalSystem.GetBlocksOfType(ctrls, b => b.CubeGrid == Me.CubeGrid);
    ctrl = ctrls.Find(c => c.IsMainCockpit) ?? (ctrls.Count > 0 ? ctrls[0] : null);
    GridTerminalSystem.GetBlocksOfType(gyros, g => g.CubeGrid == Me.CubeGrid);
}
public void Main(string arg, UpdateType src) {
    arg = (arg ?? "").ToLower().Trim();
    if (arg == "on") enabled = true;
    else if (arg == "off") enabled = false;
    else if (arg == "toggle") enabled = !enabled;
    if (ctrl == null || gyros.Count == 0) { Echo("Need a cockpit/remote and gyros."); return; }
    if (!enabled) { Release(); Echo("Leveler: OFF"); return; }
    // Which way is "down"? Gravity if we have it, otherwise toward the planet center.
    Vector3D down = ctrl.GetNaturalGravity();
    if (down.LengthSquared() < 1e-6) {
        Vector3D center;
        if (!ctrl.TryGetPlanetPosition(out center)) { Release(); Echo("Leveler: no planet nearby"); return; }
        down = center - ctrl.GetPosition();
    }
    down.Normalize();
    MatrixD m = ctrl.WorldMatrix;
    Vector3D axis = Vector3D.Cross(m.Down, down);
    double angle = Math.Atan2(axis.Length(), Vector3D.Dot(m.Down, down));
    if (axis.LengthSquared() < 1e-12) axis = angle > 1 ? m.Right : Vector3D.Zero; // upside-down edge case
    else axis.Normalize();
    // Correction rate (world angular velocity), capped
    double rate = Math.Min(angle * Gain, MaxRate);
    Vector3D w = axis * rate;
    // Let the pilot yaw with the mouse
    w += m.Down * ctrl.RotationIndicator.Y * YawScale;
    foreach (var g in gyros) {
        Vector3D local = Vector3D.TransformNormal(w, MatrixD.Transpose(g.WorldMatrix));
        g.GyroOverride = true;
        g.Pitch = -(float)local.X;
        g.Yaw   = -(float)local.Y;
        g.Roll  = -(float)local.Z;
    }
    Echo($"Leveler: ON\nTilt: {MathHelper.ToDegrees(angle):0.0}°");
}
void Release() {
    foreach (var g in gyros) { g.GyroOverride = false; g.Pitch = g.Yaw = g.Roll = 0; }
}