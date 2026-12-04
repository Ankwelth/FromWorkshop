// Disclaimer: This script was vibe-coded with GPT-6 Luna to accompany Whip's Subgrid Thruster Manager
// (https://steamcommunity.com/sharedfiles/filedetails/?id=757123653).  It only controls rotors, not thrusters.  Feel free to republish
// this script with or without any modifications, as it belongs to no one.

// Setup: The script will search for rotors containing 'VTOL' (configurable below) and detect the strongest thrust angle of the grid attached
// to the head of each valid rotor.  This side will be considered the propulsion side.  Inputs from a control block (remote control, cockpit,
// etc.) with the same tag will rotate the propulsion to match the requested direction of thrust (NOTE: the script is not intended to account
// for left/right input, only up/down/forward/back—this means VTOL rotors should rotate around the craft's pitch axis).  When in gravity,
// the script will keep the propulsion facing downward and utilise 'surplus thrust' to respond to the pilot's input.  When in space, rotors
// will maintain their position until either inertia dampeners are enabled or pilot input is detected.

const string TAG = "VTOL";              // Tag used to identify rotors and controllers.
const double GRAVITY_DEADZONE = 0.05;   // Gravity weaker than this value is treated as zero gravity.
const double BRAKE_GAIN = 0.8;          // How strongly the script responds to momentum when dampeners are on and there’s no movement-key input. It scales with pitch-plane velocity: more velocity means more braking direction added to the desired thrust direction. Higher values make it react more strongly; lower values make it gentler.
const double MAX_BRAKE_ACCEL = 8.0;     // Caps the braking contribution at 8 m/s², so high speed won’t make the target direction swing excessively. Lower it for softer braking; raise it for stronger braking.
const double MAX_ROTOR_RPM = 16.0;      // The maximum rotor speed in RPM that the script commands.
const double ROTOR_RPM_PER_RAD = 8.0;   // The rotor’s commanded RPM is proportional to its angular error, measured in radians. For example, an error of 0.25 radians requests 8 RPM before the MAX_ROTOR_RPM cap applies. Higher values make it respond more aggressively; lower values make it approach the target more gently.
const double MIN_BRAKE_SPEED = 3.0;     // Minimum speed in m/s that thruster pods will respond to when braking.

// EDIT BELOW AT YOUR OWN RISK!

IMyShipController controller;
readonly List<IMyMotorStator> rotors = new List<IMyMotorStator>();
readonly List<IMyThrust> thrusters = new List<IMyThrust>();
int scanTicks = 0;

public Program()
{
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
    Scan();
}

public void Main(string argument, UpdateType updateSource)
{
    if (argument == "rescan" || controller == null || scanTicks++ >= 100)
    {
        scanTicks = 0;
        Scan();
    }

    if (controller == null || rotors.Count == 0)
    {
        Echo("VTOL aimer: tagged controller and rotors required.");
        StopRotors();
        return;
    }

Vector3D gravity = controller.GetNaturalGravity();
double gravityStrength = gravity.Length();

Vector3D forward = controller.WorldMatrix.Forward;
Vector3D up = controller.WorldMatrix.Up;
Vector3D velocity = controller.GetShipVelocities().LinearVelocity;

// Start with the force direction needed to counter gravity.
// In zero-g, this is zero.
Vector3D desiredForceDirection = Vector3D.Zero;

if (gravityStrength >= GRAVITY_DEADZONE)
    desiredForceDirection = -gravity;

// Add forward/back or up/down pilot input.
// Space Engineers reports forward as negative Z.
Vector3D input =
    forward * (-controller.MoveIndicator.Z) +
    up * controller.MoveIndicator.Y;

bool hasInput = input.LengthSquared() > 0.01;

if (hasInput)
{
    input.Normalize();
    desiredForceDirection += input * Math.Max(5.0, gravityStrength);
}
else if (controller.DampenersOverride)
{
    Vector3D pitchVelocity =
        forward * Vector3D.Dot(velocity, forward) +
        up * Vector3D.Dot(velocity, up);

    if (pitchVelocity.Length() >= MIN_BRAKE_SPEED)
    {
        Vector3D braking = -pitchVelocity * BRAKE_GAIN;
        double brakingAccel = braking.Length();

        if (brakingAccel > MAX_BRAKE_ACCEL)
            braking *= MAX_BRAKE_ACCEL / brakingAccel;

        desiredForceDirection += braking;
    }
}

// No gravity, no input, and no braking demand: hold the current rotor angles.
if (desiredForceDirection.LengthSquared() < 1e-6)
{
    StopRotors();
    Echo("VTOL aimer: no steering demand; rotor angles held.");
    return;
}

desiredForceDirection.Normalize();
AimPods(desiredForceDirection);

Echo("VTOL aimer active");
Echo("Tagged rotors: " + rotors.Count);
Echo("Pod thrusters found: " + thrusters.Count);
Echo("Gravity: " + gravityStrength.ToString("0.00") + " m/s²");

}

void Scan()
{
    controller = null;
    rotors.Clear();
    thrusters.Clear();

    var blocks = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocks(blocks);

    // Prefer the tagged controller the player is currently using.
    foreach (var block in blocks)
    {
        if (!block.CustomName.Contains(TAG))
            continue;

        var seat = block as IMyShipController;
        if (seat != null && seat.IsUnderControl)
        {
            controller = seat;
            break;
        }
    }

    // Otherwise use the first tagged controller found.
    if (controller == null)
    {
        foreach (var block in blocks)
        {
            if (!block.CustomName.Contains(TAG))
                continue;

            controller = block as IMyShipController;
            if (controller != null)
                break;
        }
    }

    foreach (var block in blocks)
    {
        if (!block.CustomName.Contains(TAG))
            continue;

        var rotor = block as IMyMotorStator;
        if (rotor != null && rotor.TopGrid != null)
            rotors.Add(rotor);
    }

    var allThrusters = new List<IMyThrust>();
    GridTerminalSystem.GetBlocksOfType(allThrusters);

    foreach (var rotor in rotors)
    {
        foreach (var thruster in allThrusters)
        {
            if (rotor.TopGrid != null &&
                thruster.CubeGrid.EntityId == rotor.TopGrid.EntityId)
            {
                thrusters.Add(thruster);
            }
        }
    }
}

void AimPods(Vector3D desiredForceDirection)
{
    foreach (var rotor in rotors)
    {
        if (!rotor.IsFunctional || rotor.TopGrid == null)
            continue;

        // Use the strongest functional thruster on this pod as its aiming reference.
        IMyThrust strongest = null;
        double strongestCapacity = 0;

        foreach (var thruster in thrusters)
        {
            if (!thruster.IsFunctional ||
                thruster.CubeGrid.EntityId != rotor.TopGrid.EntityId)
                continue;

            if (thruster.MaxEffectiveThrust > strongestCapacity)
            {
                strongestCapacity = thruster.MaxEffectiveThrust;
                strongest = thruster;
            }
        }

        if (strongest == null)
            continue;

        Vector3D axis = rotor.WorldMatrix.Down;
        Vector3D currentForce = strongest.WorldMatrix.Backward;

        Vector3D targetInPlane =
            desiredForceDirection -
            axis * Vector3D.Dot(desiredForceDirection, axis);

        Vector3D currentInPlane =
            currentForce - axis * Vector3D.Dot(currentForce, axis);

        if (targetInPlane.LengthSquared() < 1e-6 ||
            currentInPlane.LengthSquared() < 1e-6)
            continue;

        targetInPlane.Normalize();
        currentInPlane.Normalize();

        double sin = Vector3D.Dot(
            axis, Vector3D.Cross(currentInPlane, targetInPlane));
        double cos = Vector3D.Dot(currentInPlane, targetInPlane);
        double delta = Math.Atan2(sin, cos);

        double targetAngle = rotor.Angle + delta;
        targetAngle = Math.Max(rotor.LowerLimitRad,
                     Math.Min(rotor.UpperLimitRad, targetAngle));

        double rpm = (targetAngle - rotor.Angle) * ROTOR_RPM_PER_RAD;
        rpm = Math.Max(-MAX_ROTOR_RPM, Math.Min(MAX_ROTOR_RPM, rpm));
        rotor.TargetVelocityRPM = (float)rpm;
    }
}

void StopRotors()
{
    foreach (var rotor in rotors)
        rotor.TargetVelocityRPM = 0f;
}