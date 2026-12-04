// Generated from ZerothAngel's SEScripts version 1fee37d00657
// Modules: dronecontrol, emergencystop, reversethrust, redundancy, batterymonitor, smartundock, yawpitchauto, cruiser, seeker, pid, safemode, timerblockutils, safemodehandler, dockingmanager, dockinghandler, eventdriver, shipcontrol, thrustcontrol, gyrocontrol, shiporientation, commons

// MIT licensed. See https://github.com/ZerothAngel/SEScripts for raw code.

// !!! Leading whitespace stripped to save bytes !!!

// Begin configuration options

// Name of the group that should encompass everything relevant, which so far is:
//   Antennas, thrusters, gyros, beacons, batteries, spotlights, connectors,
//   flight seats, cockpits, remote controls, etc.
//   Plus the special timer blocks, if any ("Safe Mode", "Low Battery")
// In can include more than this, or even simply include the whole ship.
// If this group doesn't exist, the script will look at all blocks that
// are on the same grid as this script's programmable block.
const string SHIP_GROUP = "MyDrone";

const bool ABANDONMENT_ENABLED = true; // Set to false to disable abandonment check

// SmartUndock (ship-dependent)
const double SMART_UNDOCK_RTB_SPEED = 25.0; // In meters per second
const double AUTOPILOT_MIN_SPEED = 1.0; // In meters per second
const double AUTOPILOT_TTT_BUFFER = 5.0; // Time-to-target buffer, in seconds
const double AUTOPILOT_DISENGAGE_DISTANCE = 5.0; // In meters
const double AUTOPILOT_THRUST_DEAD_ZONE = 0.02; // Fraction of target speed

// EmergencyStop
const double EMERGENCY_STOP_MAX_GYRO_ERROR = 0.00175; // In radians

// RedundancyManager
const string REDUNDANCY_PREFIX = "Redundant";

// BatteryMonitor
const float BATTERY_THRESHOLD = 0.2f; // Battery low mark as a fraction, e.g. 0.2 = 20% remaining
const string LOW_BATTERY_NAME = "Low Battery";  // Name of optional timer block

// SmartUndock
const double SMART_UNDOCK_DISTANCE = 50.0; // In meters
const double SMART_UNDOCK_UNDOCK_SPEED = 5.0; // In meters per second

// SafeMode
const string EMERGENCY_STOP_NAME = "Safe Mode"; // Name of optional timer block
//const string EMERGENCY_STOP_NAME = "Emergency Stop"; // Old name
const string SAFE_MODE_NAME = "Safe Mode"; // Name of optional timer block
const string ABANDONMENT_TIMEOUT = "01:00"; // HH:MM[:SS]

// DockingManager
const bool TOUCH_ANTENNA = true;
const bool TOUCH_LANTENNA = false;
const bool TOUCH_BEACON = false;
const bool TOUCH_LIGHTS = true;
const bool TOUCH_TOOLS = true;
const bool TOUCH_OXYGEN = true;
const bool TOUCH_SENSORS = true;

// End configuration

// !!! CODE BEGINS HERE, EDIT AT YOUR OWN RISK !!!

public class MySafeModeHandler : SafeModeHandler
{
public void SafeMode(ZACommons commons, EventDriver eventDriver)
{
eventDriver.Schedule(1.0, (c,ed) =>
{
new EmergencyStop().SafeMode(c, ed);
});
}
}
public readonly EventDriver eventDriver = new EventDriver();
public readonly DockingManager dockingManager = new DockingManager();
public readonly SafeMode safeMode = new SafeMode(new MySafeModeHandler());
public readonly SmartUndock smartUndock = new SmartUndock();
public readonly ZAStorage myStorage = new ZAStorage();
private readonly ShipOrientation shipOrientation = new ShipOrientation();
private bool FirstRun = true;
Program()
{
Runtime.UpdateFrequency |= UpdateFrequency.Once;
}
void Main(string argument, UpdateType updateType)
{
var commons = new ShipControlCommons(this, updateType, shipOrientation,
shipGroup: SHIP_GROUP,
storage: myStorage);
if (FirstRun)
{
FirstRun = false;
myStorage.Decode(Storage);
shipOrientation.SetShipReference(commons, "Autopilot Reference");
dockingManager.Init(commons, eventDriver, safeMode,
new BatteryMonitor(),
new RedundancyManager());
smartUndock.Init(commons, eventDriver);
}
eventDriver.Tick(commons, argAction: () => {
dockingManager.HandleCommand(commons, eventDriver, argument);
safeMode.HandleCommand(commons, eventDriver, argument);
smartUndock.HandleCommand(commons, eventDriver, argument, () =>
{
dockingManager.ManageShip(commons, eventDriver, false);
});
},
postAction: () => {
smartUndock.Display(commons);
});
if (commons.IsDirty) Storage = myStorage.Encode();
}

public class EmergencyStop : SafeModeHandler
{
public void SafeMode(ZACommons commons, EventDriver eventDriver)
{
var shipControl = (ShipControlCommons)commons;
ZACommons.GetBlocksOfType<IMyShipController>(commons.Blocks).ForEach(controller => {
controller.DampenersOverride = true;
});
if (HaveWorkingThrusters(shipControl, Base6Directions.Direction.Forward) &&
HaveWorkingThrusters(shipControl, Base6Directions.Direction.Backward) &&
HaveWorkingThrusters(shipControl, Base6Directions.Direction.Left) &&
HaveWorkingThrusters(shipControl, Base6Directions.Direction.Right) &&
HaveWorkingThrusters(shipControl, Base6Directions.Direction.Up) &&
HaveWorkingThrusters(shipControl, Base6Directions.Direction.Down))
{
return;
}
eventDriver.Schedule(1.0, (c,ed) =>
{
var sc = (ShipControlCommons)c;
var forward = HaveWorkingThrusters2(sc, Base6Directions.Direction.Forward);
var backward = HaveWorkingThrusters2(sc, Base6Directions.Direction.Backward);
var up = HaveWorkingThrusters2(sc, Base6Directions.Direction.Up);
var left = HaveWorkingThrusters2(sc, Base6Directions.Direction.Left);
var right = HaveWorkingThrusters2(sc, Base6Directions.Direction.Right);
var down = HaveWorkingThrusters2(sc, Base6Directions.Direction.Down);
if (forward && backward && up &&
left && right && down)
{
return;
}
Base6Directions.Direction direction;
if (forward)
{
direction = Base6Directions.Direction.Forward;
}
else if (backward)
{
direction = Base6Directions.Direction.Backward;
}
else if (up)
{
direction = Base6Directions.Direction.Up;
}
else if (left)
{
direction = Base6Directions.Direction.Left;
}
else if (right)
{
direction = Base6Directions.Direction.Right;
}
else if (down)
{
direction = Base6Directions.Direction.Down;
}
else
{
return;
}
new ReverseThrust().Init(c, ed,
EMERGENCY_STOP_MAX_GYRO_ERROR,
thrusterDirection: direction);
});
}
private bool HaveWorkingThrusters(ShipControlCommons shipControl,
Base6Directions.Direction direction)
{
var found = false;
var overridden = new List<IMyThrust>();
var thrusters = shipControl.ThrustControl.GetThrusters(direction);
thrusters.ForEach(thruster =>
{
if (thruster.IsWorking)
{
if (thruster.GetValue<float>("Override") > 0.0f)
{
overridden.Add(thruster);
}
else
{
found = true;
}
}
});
overridden.ForEach(thruster =>
{
if (found)
{
thruster.Enabled = false;
}
else
{
thruster.SetValue<float>("Override", 0.0f);
found = true;
}
});
if (!found)
{
thrusters.ForEach(thruster =>
{
thruster.Enabled = true;
thruster.SetValue<float>("Override", 0.0f);
});
}
return found;
}
private bool HaveWorkingThrusters2(ShipControlCommons shipControl,
Base6Directions.Direction direction)
{
var found = false;
var thrusters = shipControl.ThrustControl.GetThrusters(direction);
thrusters.ForEach(thruster =>
{
if (thruster.IsWorking)
{
thruster.SetValue<float>("Override", 0.0f);
found = true;
}
});
return found;
}
}

public class ReverseThrust
{
private const uint FramesPerRun = 1;
private const double RunsPerSecond = 60.0 / FramesPerRun;
private readonly Seeker seeker = new Seeker(1.0 / RunsPerSecond);
private const uint SampleDelay = 60;
private Vector3D LastPosition;
private double MaxError;
private Base6Directions.Direction ThrusterDirection;
private bool Enabled;
private Vector3D TargetVector;
public void Init(ZACommons commons, EventDriver eventDriver,
double maxError,
Base6Directions.Direction thrusterDirection = Base6Directions.Direction.Forward)
{
MaxError = maxError;
ThrusterDirection = thrusterDirection;
var shipControl = (ShipControlCommons)commons;
var forward = shipControl.ShipBlockOrientation.TransformDirection(ThrusterDirection);
seeker.Init(shipControl,
shipUp: Base6Directions.GetPerpendicular(forward),
shipForward: forward);
var gyroControl = shipControl.GyroControl;
gyroControl.Reset();
gyroControl.EnableOverride(true);
LastPosition = shipControl.ReferencePoint;
Enabled = true;
shipControl.ThrustControl.Enable(false);
eventDriver.Schedule(SampleDelay, DetermineVelocity);
}
public void DetermineVelocity(ZACommons commons, EventDriver eventDriver)
{
if (!Enabled) return;
var shipControl = (ShipControlCommons)commons;
var velocity = (shipControl.ReferencePoint - LastPosition) /
((double)SampleDelay / 60.0);
TargetVector = -velocity;
var speed = TargetVector.Normalize();
if (speed > 0.1)
{
eventDriver.Schedule(FramesPerRun, Reorient);
}
else
{
var gyroControl = shipControl.GyroControl;
gyroControl.Reset();
gyroControl.EnableOverride(false);
shipControl.ThrustControl.Enable(true);
}
}
public void Reorient(ZACommons commons, EventDriver eventDriver)
{
if (!Enabled) return;
var shipControl = (ShipControlCommons)commons;
double yawPitchError;
var gyroControl = seeker.Seek(shipControl, TargetVector,
out yawPitchError);
if (yawPitchError < MaxError)
{
gyroControl.Reset();
shipControl.ThrustControl.Enable(true);
gyroControl.Reset();
gyroControl.EnableOverride(false);
}
else
{
eventDriver.Schedule(FramesPerRun, Reorient);
}
}
public void Reset(ZACommons commons)
{
var shipControl = (ShipControlCommons)commons;
var gyroControl = shipControl.GyroControl;
gyroControl.Reset();
gyroControl.EnableOverride(false);
shipControl.ThrustControl.Enable(true);
Enabled = false;
}
}

public class RedundancyManager : DockingHandler
{
private const double RunDelay = 3.0;
private const char COUNT_DELIMITER = ':';
private bool IsDocked = true;
public void PreDock(ZACommons commons, EventDriver eventDriver) { }
public void DockingAction(ZACommons commons, EventDriver eventDriver,
bool docked)
{
if (docked)
{
IsDocked = true;
}
else if (IsDocked)
{
IsDocked = false;
eventDriver.Schedule(RunDelay, DHRun);
}
}
public void DHRun(ZACommons commons, EventDriver eventDriver)
{
if (IsDocked) return;
Run(commons);
eventDriver.Schedule(RunDelay, DHRun);
}
public void Run(ZACommons commons)
{
foreach (var group in commons.GetBlockGroupsWithPrefix(REDUNDANCY_PREFIX))
{
var parts = group.Name.Split(new char[] { COUNT_DELIMITER }, 2);
var count = 1;
if (parts.Length == 2)
{
if (int.TryParse(parts[1], out count))
{
count = Math.Max(count, 1);
}
else
{
count = 1;
}
}
var running = 0;
var spares = new LinkedList<IMyFunctionalBlock>();
foreach (var block in group.Blocks)
{
var fblock = block as IMyFunctionalBlock;
if (fblock != null && fblock.CubeGrid == commons.Me.CubeGrid &&
fblock.IsFunctional)
{
if (fblock.IsWorking && fblock.Enabled)
{
running++;
}
else
{
spares.AddLast(fblock);
}
}
}
while (running < count && spares.First != null)
{
var block = spares.First.Value;
spares.RemoveFirst();
block.Enabled = true;
running++;
}
}
}
public void Init(ZACommons commons, EventDriver eventDriver)
{
eventDriver.Schedule(0.0, Run);
}
public void Run(ZACommons commons, EventDriver eventDriver)
{
Run(commons);
eventDriver.Schedule(RunDelay, Run);
}
}

public class BatteryMonitor : DockingHandler
{
public interface LowBatteryHandler
{
void LowBattery(ZACommons commons, EventDriver eventDriver,
bool started);
}
private const double RunDelay = 5.0;
private readonly LowBatteryHandler lowBatteryHandler;
private bool IsDocked = true;
private bool Triggered = false;
public BatteryMonitor(LowBatteryHandler lowBatteryHandler = null)
{
this.lowBatteryHandler = lowBatteryHandler;
}
public void PreDock(ZACommons commons, EventDriver eventDriver) { }
public void DockingAction(ZACommons commons, EventDriver eventDriver,
bool docked)
{
if (docked)
{
IsDocked = true;
}
else if (IsDocked)
{
Triggered = false;
IsDocked = false;
eventDriver.Schedule(RunDelay, Run);
}
}
public void Init(ZACommons commons, EventDriver eventDriver)
{
IsDocked = false;
eventDriver.Schedule(0.0, Run);
}
public void Run(ZACommons commons, EventDriver eventDriver)
{
if (IsDocked) return;
RunInternal(commons, eventDriver);
eventDriver.Schedule(RunDelay, Run);
}
private void RunInternal(ZACommons commons, EventDriver eventDriver)
{
var lowBattery = ZACommons.GetBlockWithName<IMyTimerBlock>(commons.Blocks, LOW_BATTERY_NAME);
if (lowBatteryHandler == null && lowBattery == null) return;
var batteries = ZACommons.GetBlocksOfType<IMyBatteryBlock>(commons.Blocks, battery => battery.IsFunctional && battery.Enabled);
if (batteries.Count == 0) return;
var currentStoredPower = 0.0f;
var maxStoredPower = 0.0f;
foreach (var block in batteries)
{
var battery = block as IMyBatteryBlock;
currentStoredPower += battery.CurrentStoredPower;
maxStoredPower += battery.MaxStoredPower;
}
var batteryPercent = currentStoredPower / maxStoredPower;
if (!Triggered && batteryPercent < BATTERY_THRESHOLD)
{
Triggered = true;
if (lowBatteryHandler != null) lowBatteryHandler.LowBattery(commons, eventDriver, true);
if (lowBattery != null) lowBattery.ApplyAction("Start");
}
else if (Triggered && batteryPercent >= BATTERY_THRESHOLD)
{
Triggered = false;
if (lowBatteryHandler != null) lowBatteryHandler.LowBattery(commons, eventDriver, false);
}
}
}

public class SmartUndock
{
private const uint FramesPerRun = 2;
private const double RunsPerSecond = 60.0 / FramesPerRun;
private const string UndockTargetKey = "SmartUndock_UndockTarget";
private const string ModeKey = "SmartUndock_Mode";
private const string BackwardKey = "SmartUndock_Backward";
private readonly YawPitchAutopilot autopilot = new YawPitchAutopilot();
private readonly Seeker seeker = new Seeker(1.0 / RunsPerSecond);
private Vector3D? UndockTarget = null;
private Vector3D UndockForward, UndockUp;
private Base6Directions.Direction? UndockBackward = null;
enum Modes : int { Idle=0, Undocking=1, Returning=2, Orienting=3 };
private Modes Mode = Modes.Idle;
public void Init(ZACommons commons, EventDriver eventDriver)
{
UndockTarget = null;
var previousTarget = commons.GetValue(UndockTargetKey);
if (previousTarget != null)
{
var parts = previousTarget.Split(';');
if (parts.Length == 7)
{
UndockTarget = new Vector3D(double.Parse(parts[0]),
double.Parse(parts[1]),
double.Parse(parts[2]));
var orientation = new QuaternionD(double.Parse(parts[3]),
double.Parse(parts[4]),
double.Parse(parts[5]),
double.Parse(parts[6]));
UndockForward = Transform(Vector3D.Forward, orientation);
UndockUp = Transform(Vector3D.Up, orientation);
}
}
UndockBackward = null;
var backwardString = commons.GetValue(BackwardKey);
if (backwardString != null)
{
UndockBackward = (Base6Directions.Direction)byte.Parse(backwardString);
}
Mode = Modes.Idle;
var modeString = commons.GetValue(ModeKey);
if (modeString != null)
{
Mode = (Modes)int.Parse(modeString);
switch (Mode)
{
case Modes.Idle:
break;
case Modes.Undocking:
if (UndockTarget != null && UndockBackward != null)
{
BeginUndock(commons, eventDriver);
}
else ResetMode(commons);
break;
case Modes.Returning:
if (UndockTarget != null)
{
BeginReturn(commons, eventDriver);
}
else ResetMode(commons);
break;
case Modes.Orienting:
if (UndockTarget != null)
{
ReorientStart(commons, eventDriver);
}
else ResetMode(commons);
break;
}
}
}
public void HandleCommand(ZACommons commons, EventDriver eventDriver,
string argument, Action preUndock = null)
{
argument = argument.Trim().ToLower();
if (argument == "smartundock")
{
if (preUndock != null) preUndock();
IMyShipConnector connected = null;
var connectors = ZACommons.GetBlocksOfType<IMyShipConnector>(commons.Blocks,
connector => connector.DefinitionDisplayNameText == "Connector"); // Avoid Ejectors
foreach (var connector in connectors)
{
if (connector.Status == MyShipConnectorStatus.Connected)
{
connected = connector;
break;
}
}
UndockTarget = null;
UndockBackward = null;
Vector3D forwardVector = Vector3D.Zero;
if (connected != null)
{
var other = connected.OtherConnector;
forwardVector = other.WorldMatrix.Forward;
UndockBackward = connected.Orientation.TransformDirection(Base6Directions.Direction.Backward);
}
foreach (var block in connectors)
{
var connector = (IMyShipConnector)block;
if (connector.Status == MyShipConnectorStatus.Connected) connector.ApplyAction("Unlock");
}
ZACommons.EnableBlocks(connectors, false);
var gears = ZACommons.GetBlocksOfType<IMyLandingGear>(commons.Blocks);
gears.ForEach(gear =>
{
if (gear.IsLocked) gear.ApplyAction("Unlock");
});
eventDriver.Schedule(1.0, (c, ed) =>
{
ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMyShipConnector>(c.Blocks, connector => connector.DefinitionDisplayNameText == "Connector"),
false); // Avoid Ejectors
});
if (connected != null)
{
eventDriver.Schedule(1.0, (c, ed) =>
{
var shipControl = (ShipControlCommons)c;
UndockTarget = shipControl.ReferencePoint + SMART_UNDOCK_DISTANCE * forwardVector;
UndockForward = shipControl.ReferenceForward;
UndockUp = shipControl.ReferenceUp;
BeginUndock(c, ed);
Mode = Modes.Undocking;
SaveMode(c);
SaveUndockTarget(c);
});
}
else SaveUndockTarget(commons);
}
else if (argument == "rtb")
{
if (UndockTarget == null) return;
BeginReturn(commons, eventDriver);
Mode = Modes.Returning;
SaveMode(commons);
}
else if (argument == "smartreset")
{
autopilot.Reset(commons);
ResetMode(commons);
}
}
public void ReorientStart(ZACommons commons, EventDriver eventDriver)
{
var shipControl = (ShipControlCommons)commons;
seeker.Init(shipControl,
shipUp: shipControl.ShipUp,
shipForward: shipControl.ShipForward);
shipControl.Reset(gyroOverride: true, thrusterEnable: null);
Mode = Modes.Orienting;
SaveMode(commons);
eventDriver.Schedule(0, Reorient);
}
public void Reorient(ZACommons commons, EventDriver eventDriver)
{
if (Mode != Modes.Orienting) return;
var shipControl = (ShipControlCommons)commons;
double yawPitchError, rollError;
seeker.Seek(shipControl, UndockForward, UndockUp,
out yawPitchError, out rollError);
if (yawPitchError < .005 && rollError < .01)
{
shipControl.Reset(gyroOverride: false, thrusterEnable: null);
ResetMode(commons);
}
else
{
eventDriver.Schedule(FramesPerRun, Reorient);
}
}
public void Display(ZACommons commons)
{
switch (Mode)
{
case Modes.Idle:
break;
case Modes.Undocking:
commons.Echo("SmartUndock: Undocking");
break;
case Modes.Returning:
commons.Echo("SmartUndock: Returning");
break;
case Modes.Orienting:
commons.Echo("SmartUndock: Orienting");
break;
}
}
private void BeginUndock(ZACommons commons, EventDriver eventDriver)
{
var shipControl = (ShipControlCommons)commons;
autopilot.Init(commons, eventDriver, (Vector3D)UndockTarget,
SMART_UNDOCK_UNDOCK_SPEED,
delay: 2.0,
localForward: shipControl.ShipBlockOrientation.TransformDirectionInverse((Base6Directions.Direction)UndockBackward),
doneAction: (c,ed) => {
ResetMode(c);
});
}
private void BeginReturn(ZACommons commons, EventDriver eventDriver)
{
autopilot.Init(commons, eventDriver, (Vector3D)UndockTarget,
SMART_UNDOCK_RTB_SPEED,
doneAction: ReorientStart);
}
private void ResetMode(ZACommons commons)
{
Mode = Modes.Idle;
SaveMode(commons);
}
private void SaveMode(ZACommons commons)
{
commons.SetValue(ModeKey, ((int)Mode).ToString());
}
private void SaveUndockTarget(ZACommons commons)
{
string value = null;
if (UndockTarget != null)
{
var orientation = QuaternionD.CreateFromForwardUp(UndockForward, UndockUp);
value = string.Format("{0};{1};{2};{3};{4};{5};{6}",
((Vector3D)UndockTarget).X,
((Vector3D)UndockTarget).Y,
((Vector3D)UndockTarget).Z,
orientation.X,
orientation.Y,
orientation.Z,
orientation.W);
}
commons.SetValue(UndockTargetKey, value);
value = null;
if (UndockBackward != null)
{
value = ((byte)UndockBackward).ToString();
}
commons.SetValue(BackwardKey, value);
}
private static Vector3D Transform(Vector3D value, QuaternionD rotation)
{
double num1 = rotation.X + rotation.X;
double num2 = rotation.Y + rotation.Y;
double num3 = rotation.Z + rotation.Z;
double num4 = rotation.W * num1;
double num5 = rotation.W * num2;
double num6 = rotation.W * num3;
double num7 = rotation.X * num1;
double num8 = rotation.X * num2;
double num9 = rotation.X * num3;
double num10 = rotation.Y * num2;
double num11 = rotation.Y * num3;
double num12 = rotation.Z * num3;
double num13 = (double)((double)value.X * (1.0 - (double)num10 - (double)num12) + (double)value.Y * ((double)num8 - (double)num6) + (double)value.Z * ((double)num9 + (double)num5));
double num14 = (double)((double)value.X * ((double)num8 + (double)num6) + (double)value.Y * (1.0 - (double)num7 - (double)num12) + (double)value.Z * ((double)num11 - (double)num4));
double num15 = (double)((double)value.X * ((double)num9 - (double)num5) + (double)value.Y * ((double)num11 + (double)num4) + (double)value.Z * (1.0 - (double)num7 - (double)num10));
Vector3D vector3;
vector3.X = num13;
vector3.Y = num14;
vector3.Z = num15;
return vector3;
}
}

public class YawPitchAutopilot
{
private const uint FramesPerRun = 2;
private const double RunsPerSecond = 60.0 / FramesPerRun;
private readonly Seeker seeker = new Seeker(1.0 / RunsPerSecond);
private readonly Cruiser cruiser = new Cruiser(1.0 / RunsPerSecond,
AUTOPILOT_THRUST_DEAD_ZONE);
private Vector3D AutopilotTarget;
private double AutopilotSpeed;
private bool AutopilotEngaged;
private Action<ZACommons, EventDriver> DoneAction = null;
private Base6Directions.Direction LocalForward;
public void Init(ZACommons commons, EventDriver eventDriver,
Vector3D target, double speed,
double delay = 1.0,
Action<ZACommons, EventDriver> doneAction = null,
Base6Directions.Direction localForward = Base6Directions.Direction.Forward)
{
if (!AutopilotEngaged)
{
AutopilotTarget = target;
AutopilotSpeed = speed;
AutopilotEngaged = true;
DoneAction = doneAction;
LocalForward = localForward;
eventDriver.Schedule(delay, Start);
}
}
public void Start(ZACommons commons, EventDriver eventDriver)
{
var shipControl = (ShipControlCommons)commons;
shipControl.Reset(gyroOverride: true, thrusterEnable: null);
var forward = shipControl.ShipBlockOrientation.TransformDirection(LocalForward);
seeker.Init(shipControl,
shipUp: Base6Directions.GetPerpendicular(forward),
shipForward: forward);
cruiser.Init(shipControl,
localForward: LocalForward);
eventDriver.Schedule(0, Run);
}
public void Run(ZACommons commons, EventDriver eventDriver)
{
if (!AutopilotEngaged)
{
Reset(commons);
return;
}
var shipControl = (ShipControlCommons)commons;
var targetVector = AutopilotTarget - shipControl.ReferencePoint;
var distance = targetVector.Normalize();
double yawPitchError;;
var gyroControl = seeker.Seek(shipControl, targetVector,
out yawPitchError);
var targetSpeed = Math.Min(distance / AUTOPILOT_TTT_BUFFER,
AutopilotSpeed);
targetSpeed = Math.Max(targetSpeed, AUTOPILOT_MIN_SPEED); // Avoid Zeno's paradox...
cruiser.Cruise(shipControl, targetSpeed);
if (distance < AUTOPILOT_DISENGAGE_DISTANCE)
{
Reset(commons);
if (DoneAction != null) DoneAction(commons, eventDriver);
}
else
{
eventDriver.Schedule(FramesPerRun, Run);
}
}
public void Reset(ZACommons commons)
{
var shipControl = (ShipControlCommons)commons;
shipControl.Reset(gyroOverride: false);
AutopilotEngaged = false;
}
}

public class Cruiser
{
private const double ThrustKp = 1.0;
private const double ThrustTi = 5.0;
private const double ThrustTd = 0.1;
private readonly PIDController thrustPID;
private readonly double ThrustDeadZone;
public Base6Directions.Direction LocalForward { get; private set; }
public Base6Directions.Direction LocalBackward { get; private set; }
public Cruiser(double dt, double thrustDeadZone)
{
thrustPID = new PIDController(dt);
thrustPID.Kp = ThrustKp;
thrustPID.Ti = ThrustTi;
thrustPID.Td = ThrustTd;
ThrustDeadZone = thrustDeadZone;
}
public void Init(ShipControlCommons shipControl,
Base6Directions.Direction localForward = Base6Directions.Direction.Forward)
{
LocalForward = localForward;
LocalBackward = Base6Directions.GetFlippedDirection(LocalForward);
thrustPID.Reset();
}
public bool Cruise(ShipControlCommons shipControl,
double targetSpeed,
Func<IMyThrust, bool> condition = null,
bool enableForward = true,
bool enableBackward = true)
{
var velocity = shipControl.LinearVelocity;
if (velocity != null)
{
Cruise(shipControl, targetSpeed, (Vector3D)velocity, condition,
enableForward, enableBackward);
}
return velocity != null;
}
public void Cruise(ShipControlCommons shipControl, double targetSpeed,
Vector3D velocity,
Func<IMyThrust, bool> condition = null,
bool enableForward = true,
bool enableBackward = true)
{
var forward3I = shipControl.Me.Position + Base6Directions.GetIntVector(shipControl.ShipBlockOrientation.TransformDirection(LocalForward));
var referenceForward = Vector3D.Normalize(shipControl.Me.CubeGrid.GridIntegerToWorld(forward3I) - shipControl.Me.GetPosition());
var speed = Vector3D.Dot(velocity, referenceForward);
var error = targetSpeed - speed;
var force = thrustPID.Compute(error);
var thrustControl = shipControl.ThrustControl;
if (Math.Abs(error) < ThrustDeadZone * targetSpeed)
{
thrustControl.Enable(LocalForward, false, condition);
thrustControl.Enable(LocalBackward, false, condition);
}
else if (force > 0.0)
{
thrustControl.Enable(LocalForward, enableForward, condition);
if (enableForward) thrustControl.SetOverride(LocalForward, force, condition);
thrustControl.Enable(LocalBackward, false, condition);
}
else
{
thrustControl.Enable(LocalForward, false, condition);
thrustControl.Enable(LocalBackward, enableBackward, condition);
if (enableBackward) thrustControl.SetOverride(LocalBackward, -force, condition);
}
}
}

public class Seeker
{
private const double AngleKp = 5.0;
private const double AngleTi = 0.0;
private const double AngleTd = 0.08;
private const double VelKp = 1.0;
private const double VelTi = 0.0;
private const double VelTd = 0.08;
private readonly PIDController yawPID, pitchPID, rollPID;
private readonly PIDController yawVPID, pitchVPID, rollVPID;
private Base6Directions.Direction ShipForward, ShipUp, ShipLeft;
public double ControlThreshold { get; set; }
public Seeker(double dt)
{
yawPID = new PIDController(dt);
pitchPID = new PIDController(dt);
rollPID = new PIDController(dt);
yawVPID = new PIDController(dt);
pitchVPID = new PIDController(dt);
rollVPID = new PIDController(dt);
ControlThreshold = 0.01;
}
public void Init(ShipControlCommons shipControl,
Base6Directions.Direction shipUp = Base6Directions.Direction.Up,
Base6Directions.Direction shipForward = Base6Directions.Direction.Forward)
{
ShipForward = shipForward;
ShipUp = shipUp;
ShipLeft = Base6Directions.GetLeft(ShipUp, ShipForward);
double maxVel = Math.PI / 4.0;
yawPID.Kp = AngleKp;
yawPID.Ti = AngleTi;
yawPID.Td = AngleTd;
yawPID.min = -maxVel;
yawPID.max = maxVel;
pitchPID.Kp = AngleKp;
pitchPID.Ti = AngleTi;
pitchPID.Td = AngleTd;
pitchPID.min = -maxVel;
pitchPID.max = maxVel;
rollPID.Kp = AngleKp / 2.0; // Don't ask
rollPID.Ti = AngleTi;
rollPID.Td = AngleTd;
rollPID.min = -maxVel;
rollPID.max = maxVel;
yawVPID.Kp = VelKp;
yawVPID.Ti = VelTi;
yawVPID.Td = VelTd;
yawVPID.min = -Math.PI;
yawVPID.max = Math.PI;
pitchVPID.Kp = VelKp;
pitchVPID.Ti = VelTi;
pitchVPID.Td = VelTd;
pitchVPID.min = -Math.PI;
pitchVPID.max = Math.PI;
rollVPID.Kp = VelKp / 2.0; // Don't ask
rollVPID.Ti = VelTi;
rollVPID.Td = VelTd;
rollVPID.min = -Math.PI;
rollVPID.max = Math.PI;
yawPID.Reset();
pitchPID.Reset();
rollPID.Reset();
yawVPID.Reset();
pitchVPID.Reset();
rollVPID.Reset();
}
public GyroControl Seek(ShipControlCommons shipControl,
Vector3D targetVector,
out double yawPitchError)
{
double rollError;
return _Seek(shipControl, targetVector, null,
out yawPitchError, out rollError);
}
public GyroControl Seek(ShipControlCommons shipControl,
Vector3D targetVector, Vector3D targetUp,
out double yawPitchError, out double rollError)
{
return _Seek(shipControl, targetVector, targetUp,
out yawPitchError, out rollError);
}
private GyroControl _Seek(ShipControlCommons shipControl,
Vector3D targetVector, Vector3D? targetUp,
out double yawPitchError, out double rollError)
{
var angularVelocity = shipControl.AngularVelocity;
if (angularVelocity == null)
{
yawPitchError = rollError = Math.PI;
return shipControl.GyroControl;
}
Vector3D referenceForward;
Vector3D referenceLeft;
Vector3D referenceUp;
GyroControl gyroControl;
if (shipControl.ShipUp == ShipUp && shipControl.ShipForward == ShipForward)
{
referenceForward = shipControl.ReferenceForward;
referenceLeft = shipControl.ReferenceLeft;
referenceUp = shipControl.ReferenceUp;
gyroControl = shipControl.GyroControl;
}
else
{
referenceForward = GetReferenceVector(shipControl, ShipForward);
referenceLeft = GetReferenceVector(shipControl, ShipLeft);
referenceUp = GetReferenceVector(shipControl, ShipUp);
gyroControl = new GyroControl();
gyroControl.Init(shipControl.Blocks,
shipUp: ShipUp,
shipForward: ShipForward);
}
targetVector = Vector3D.Normalize(targetVector);
var toLocal = MatrixD.Transpose(MatrixD.CreateWorld(Vector3D.Zero, referenceForward, referenceUp));
var localTarget = Vector3D.TransformNormal(-targetVector, toLocal);
var localVel = Vector3D.TransformNormal((Vector3D)angularVelocity, toLocal);
var yawError = Math.Atan2(localTarget.X, localTarget.Z);
var pitchError = Math.Atan2(localTarget.Y, localTarget.Z);
var desiredYawVel = yawPID.Compute(yawError);
var desiredPitchVel = pitchPID.Compute(pitchError);
double gyroYaw = 0.0;
if (Math.Abs(desiredYawVel) >= ControlThreshold)
{
gyroYaw = yawVPID.Compute(desiredYawVel - localVel.X);
}
double gyroPitch = 0.0;
if (Math.Abs(desiredPitchVel) >= ControlThreshold)
{
gyroPitch = pitchVPID.Compute(desiredPitchVel - localVel.Y);
}
gyroControl.SetAxisVelocity(GyroControl.Yaw, (float)gyroYaw);
gyroControl.SetAxisVelocity(GyroControl.Pitch, (float)gyroPitch);
yawPitchError = Math.Acos(MathHelperD.Clamp(Vector3D.Dot(targetVector, referenceForward), -1.0, 1.0));
if (targetUp != null)
{
localTarget = Vector3D.TransformNormal((Vector3D)targetUp, toLocal);
rollError = Math.Atan2(localTarget.X, localTarget.Y);
var desiredRollVel = rollPID.Compute(rollError);
double gyroRoll = 0.0;
if (Math.Abs(desiredRollVel) >= ControlThreshold)
{
gyroRoll = rollVPID.Compute(desiredRollVel - localVel.Z);
}
gyroControl.SetAxisVelocity(GyroControl.Roll, (float)gyroRoll);
rollError = Math.Abs(rollError);
}
else
{
rollError = 0.0;
}
return gyroControl;
}
private Vector3D GetReferenceVector(ShipControlCommons shipControl,
Base6Directions.Direction direction)
{
var offset = shipControl.Me.Position + Base6Directions.GetIntVector(direction);
return Vector3D.Normalize(shipControl.Me.CubeGrid.GridIntegerToWorld(offset) - shipControl.Me.GetPosition());
}
}

public class PIDController
{
public readonly double dt; // i.e. 1.0 / ticks per second
public double min { get; set; }
public double max { get; set; }
public double Kp { get; set; }
public double Ki
{
get { return m_Ki; }
set { m_Ki = value; }
}
private double m_Ki;
public double Ti
{
get { return m_Ki != 0.0 ? Kp / m_Ki : 0.0; }
set
{
if (value != 0.0)
{
Ki = Kp / value;
}
else Ki = 0.0;
}
}
public double Kd
{
get { return m_Kd; }
set { m_Kd = value; m_Kddt = m_Kd / dt; }
}
private double m_Kd, m_Kddt;
public double Td
{
get { return Kd / Kp; }
set { Kd = Kp * value; }
}
private double integral = 0.0;
private double lastError = 0.0;
public PIDController(double dt)
{
this.dt = dt;
min = -1.0;
max = 1.0;
}
public void Reset()
{
integral = 0.0;
lastError = 0.0;
}
public double Compute(double error)
{
var newIntegral = integral + error * dt;
var derivative = error - lastError;
lastError = error;
var CV = ((Kp * error) +
(m_Ki * newIntegral) +
(m_Kddt * derivative));
if (CV > max)
{
if (newIntegral <= integral) integral = newIntegral;
return max;
}
else if (CV < min)
{
if (newIntegral >= integral) integral = newIntegral;
return min;
}
integral = newIntegral;
return CV;
}
}

public class SafeMode : DockingHandler
{
private const double FastRunDelay = 1.0;
private const double SlowRunDelay = 5.0;
private readonly SafeModeHandler[] SafeModeHandlers;
private readonly TimeSpan AbandonmentTimeout = TimeSpan.Parse(ABANDONMENT_TIMEOUT);
private bool? IsControlled = null;
private bool IsDocked = true;
private TimeSpan AbandonedTime;
public bool Abandoned { get; private set; }
public SafeMode(params SafeModeHandler[] safeModeHandlers)
{
SafeModeHandlers = safeModeHandlers;
AbandonedTime = AbandonmentTimeout;
Abandoned = false;
}
public void PreDock(ZACommons commons, EventDriver eventDriver) { }
public void DockingAction(ZACommons commons, EventDriver eventDriver,
bool docked)
{
if (docked)
{
IsDocked = true;
}
else if (IsDocked)
{
IsControlled = null;
ResetAbandonment(eventDriver);
IsDocked = false;
eventDriver.Schedule(FastRunDelay, Fast);
eventDriver.Schedule(SlowRunDelay, Slow);
}
}
public void Init(ZACommons commons, EventDriver eventDriver)
{
IsControlled = null;
ResetAbandonment(eventDriver);
IsDocked = false;
eventDriver.Schedule(0.0, Fast);
eventDriver.Schedule(0.0, Slow);
}
public void HandleCommand(ZACommons commons, EventDriver eventDriver,
string argument)
{
var command = argument.Trim().ToLower();
if (command == "safemode")
{
TriggerSafeMode(commons, eventDriver);
}
}
public void Fast(ZACommons commons, EventDriver eventDriver)
{
if (IsDocked) return; // Don't bother if we're docked
var controllers = ZACommons.GetBlocksOfType<IMyShipController>(commons.Blocks, controller => IsValidController(controller));
var currentState = IsShipControlled(controllers);
if (IsControlled == null || (bool)IsControlled != currentState)
{
IsControlled = currentState;
if (!(bool)IsControlled)
{
var dampenersChanged = false;
foreach (var block in controllers)
{
var controller = (IMyShipController)block;
if (!controller.DampenersOverride)
{
controller.DampenersOverride = true;
dampenersChanged = true;
}
}
if (dampenersChanged)
{
TriggerSafeMode(commons, eventDriver, EMERGENCY_STOP_NAME);
}
}
}
if (currentState) ResetAbandonment(eventDriver);
if (ABANDONMENT_ENABLED)
{
if (!Abandoned && !currentState)
{
if (AbandonedTime <= eventDriver.TimeSinceStart)
{
TriggerSafeMode(commons, eventDriver);
}
}
}
eventDriver.Schedule(FastRunDelay, Fast);
}
public void Slow(ZACommons commons, EventDriver eventDriver)
{
if (IsDocked) return; // Don't bother if we're docked
var controllers = ZACommons.GetBlocksOfType<IMyShipController>(commons.Blocks, controller => IsValidController(controller));
if (!Abandoned)
{
if (controllers.Count == 0)
{
TriggerSafeMode(commons, eventDriver);
}
else
{
var nonRemote = false;
foreach (var block in controllers)
{
var remote = block as IMyRemoteControl;
if (remote == null)
{
nonRemote = true;
break;
}
}
if (!nonRemote)
{
TriggerIfNoAntenna(commons, eventDriver);
}
}
}
eventDriver.Schedule(SlowRunDelay, Slow);
}
private bool IsValidController(IMyShipController controller)
{
if (!controller.IsFunctional) return false;
if (controller is IMyRemoteControl) return true;
switch (controller.DefinitionDisplayNameText)
{
case "Flight Seat":
return true;
case "Control Station":
return true;
case "Cockpit":
return true;
case "Fighter Cockpit":
return true;
}
return false;
}
private bool IsShipControlled(IEnumerable<IMyShipController> controllers)
{
foreach (var controller in controllers)
{
if (controller.IsUnderControl)
{
return true;
}
}
return false;
}
private void ResetAbandonment(EventDriver eventDriver)
{
AbandonedTime = eventDriver.TimeSinceStart + AbandonmentTimeout;
Abandoned = false;
}
private void TriggerSafeMode(ZACommons commons, EventDriver eventDriver,
string timerBlockName = SAFE_MODE_NAME)
{
Abandoned = true; // No need to trigger any other condition until reset
for (var i = 0; i < SafeModeHandlers.Length; i++)
{
SafeModeHandlers[i].SafeMode(commons, eventDriver);
}
TimerBlockUtils.StartTimerBlockWithName(commons.Blocks, timerBlockName);
}
private void TriggerIfNoAntenna(ZACommons commons, EventDriver eventDriver)
{
var antennaFound = false;
foreach (var block in commons.Blocks)
{
var antenna = block as IMyRadioAntenna;
if (antenna != null && antenna.IsWorking && antenna.Enabled) // && antenna.IsBroadcasting)
{
antennaFound = true;
break;
}
var lantenna = block as IMyLaserAntenna;
if (lantenna != null && lantenna.IsWorking && lantenna.Enabled && lantenna.Status == MyLaserAntennaStatus.Connected)
{
antennaFound = true;
break;
}
}
if (!antennaFound) TriggerSafeMode(commons, eventDriver); // We're deaf...
}
public void TriggerIfUncontrolled(ZACommons commons, EventDriver eventDriver)
{
if (!Abandoned && IsControlled != null && !(bool)IsControlled)
{
TriggerSafeMode(commons, eventDriver);
}
}
}

public static class TimerBlockUtils
{
public static bool StartTimerBlockWithName(IEnumerable<IMyTerminalBlock> blocks, string name,
Func<IMyTimerBlock, bool> condition = null)
{
var timer = ZACommons.GetBlockWithName<IMyTimerBlock>(blocks, name);
if (timer != null && timer.Enabled && !timer.IsCountingDown &&
(condition == null || condition(timer)))
{
timer.StartCountdown();
return true;
}
return false;
}
}

public interface SafeModeHandler
{
void SafeMode(ZACommons commons, EventDriver eventDriver);
}

public class DockingManager
{
private const double RunDelay = 10.0;
private DockingHandler[] DockingHandlers;
private bool IsDocked;
public void Init(ZACommons commons, EventDriver eventDriver,
params DockingHandler[] dockingHandlers)
{
DockingHandlers = dockingHandlers;
var docked = IsConnectedAnywhere(commons.Blocks);
ManageShip(commons, eventDriver, docked);
}
public void HandleCommand(ZACommons commons, EventDriver eventDriver,
string argument)
{
var command = argument.Trim().ToLower();
switch (command)
{
case "dock":
DockStart(commons, eventDriver);
break;
case "undock":
UndockStart(commons, eventDriver);
break;
}
}
public void DockStart(ZACommons commons, EventDriver eventDriver)
{
ZACommons.ForEachBlockOfType<IMyShipConnector>(commons.Blocks,
connector =>
{
if (connector.IsFunctional &&
connector.DefinitionDisplayNameText == "Connector")
{
connector.Enabled = true;
}
});
for (var i = 0; i < DockingHandlers.Length; i++)
{
DockingHandlers[i].PreDock(commons, eventDriver);
}
eventDriver.Schedule(1.0, DockLock);
}
public void DockLock(ZACommons commons, EventDriver eventDriver)
{
bool connected = false;
ZACommons.ForEachBlockOfType<IMyShipConnector>(commons.Blocks,
connector =>
{
if (connector.IsFunctional &&
connector.DefinitionDisplayNameText == "Connector" &&
connector.Status == MyShipConnectorStatus.Connectable)
{
connector.ApplyAction("Lock");
connected = true;
}
});
if (connected)
{
eventDriver.Schedule(1.0, Docked);
}
}
public void Docked(ZACommons commons, EventDriver eventDriver)
{
ZACommons.ForEachBlockOfType<IMyLandingGear>(commons.Blocks,
gear =>
{
if (gear.IsFunctional && gear.IsWorking &&
gear.Enabled && !gear.IsLocked) gear.ApplyAction("Lock");
});
ManageShip(commons, eventDriver, true);
}
public void UndockStart(ZACommons commons, EventDriver eventDriver)
{
ManageShip(commons, eventDriver, false);
UndockDetach(commons, eventDriver);
}
public void UndockDetach(ZACommons commons, EventDriver eventDriver)
{
var connectors = ZACommons.GetBlocksOfType<IMyShipConnector>(commons.Blocks, connector => connector.DefinitionDisplayNameText == "Connector");
connectors.ForEach(connector =>
{
if (connector.Status == MyShipConnectorStatus.Connected) connector.ApplyAction("Unlock");
});
var gears = ZACommons.GetBlocksOfType<IMyLandingGear>(commons.Blocks);
gears.ForEach(gear =>
{
if (gear.IsLocked) gear.ApplyAction("Unlock");
});
eventDriver.Schedule(1.0, UndockDisable);
}
public void UndockDisable(ZACommons commons, EventDriver eventDriver)
{
ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMyShipConnector>(commons.Blocks, connector => connector.DefinitionDisplayNameText == "Connector"),
false);
}
public void ManageShip(ZACommons commons, EventDriver eventDriver,
bool docked)
{
if (!docked)
{
for (var i = 0; i < DockingHandlers.Length; i++)
{
DockingHandlers[i].DockingAction(commons, eventDriver, false);
}
}
ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMyThrust>(commons.Blocks), !docked);
ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMyGyro>(commons.Blocks), !docked);
var batteries = ZACommons.GetBlocksOfType<IMyBatteryBlock>(commons.Blocks);
foreach (var battery in batteries)
{
battery.OnlyRecharge = docked;
battery.OnlyDischarge = !docked;
}
if (!docked) ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMyReactor>(commons.Blocks), true);
if (TOUCH_ANTENNA)
{
ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMyRadioAntenna>(commons.Blocks), !docked);
if (!docked)
{
eventDriver.Schedule(2, (c,ed) =>
{
ZACommons.GetBlocksOfType<IMyRadioAntenna>(commons.Blocks).ForEach(antenna => antenna.SetValue<bool>("EnableBroadCast", true));
});
}
}
if (TOUCH_LANTENNA) ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMyLaserAntenna>(commons.Blocks), !docked);
if (TOUCH_BEACON) ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMyBeacon>(commons.Blocks), !docked);
if (TOUCH_LIGHTS) ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMyLightingBlock>(commons.Blocks), !docked);
if (TOUCH_TOOLS && docked) ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMyShipToolBase>(commons.Blocks), false);
if (TOUCH_OXYGEN)
{
ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMyGasGenerator>(commons.Blocks), !docked);
ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMyOxygenFarm>(commons.Blocks), !docked);
ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMyAirVent>(commons.Blocks,
vent => ((IMyAirVent)vent).Depressurize &&
vent.CustomName.IndexOf("[Intake]", ZACommons.IGNORE_CASE) >= 0), !docked);
var tanks = ZACommons.GetBlocksOfType<IMyGasTank>(commons.Blocks,
tank => tank.CustomName.IndexOf("[Excluded]", ZACommons.IGNORE_CASE) < 0);
tanks.ForEach(tank => tank.Stockpile = docked);
}
if (TOUCH_SENSORS) ZACommons.EnableBlocks(ZACommons.GetBlocksOfType<IMySensorBlock>(commons.Blocks), !docked);
if (docked)
{
for (var i = 0; i < DockingHandlers.Length; i++)
{
DockingHandlers[i].DockingAction(commons, eventDriver, true);
}
}
IsDocked = docked;
if (IsDocked)
{
eventDriver.Schedule(RunDelay, Sleep);
}
}
public void Sleep(ZACommons commons, EventDriver eventDriver)
{
if (!IsDocked) return;
if (!IsConnectedAnywhere(commons.Blocks))
{
ManageShip(commons, eventDriver, false);
}
else
{
eventDriver.Schedule(RunDelay, Sleep);
}
}
private static bool IsConnectedAnywhere(IEnumerable<IMyTerminalBlock> connectors)
{
foreach (var block in connectors)
{
var connector = block as IMyShipConnector;
if (connector != null && connector.Status == MyShipConnectorStatus.Connected)
{
return true;
}
}
return false;
}
}

public interface DockingHandler
{
void PreDock(ZACommons commons, EventDriver eventDriver);
void DockingAction(ZACommons commons, EventDriver eventDriver,
bool docked);
}

public class EventDriver
{
public struct FutureTickAction : IComparable<FutureTickAction>
{
public ulong When;
public Action<ZACommons, EventDriver> Action;
public FutureTickAction(ulong when, Action<ZACommons, EventDriver> action = null)
{
When = when;
Action = action;
}
public int CompareTo(FutureTickAction other)
{
return When.CompareTo(other.When);
}
}
public struct FutureTimeAction : IComparable<FutureTimeAction>
{
public TimeSpan When;
public Action<ZACommons, EventDriver> Action;
public FutureTimeAction(TimeSpan when, Action<ZACommons, EventDriver> action = null)
{
When = when;
Action = action;
}
public int CompareTo(FutureTimeAction other)
{
return When.CompareTo(other.When);
}
}
private const float TicksPerSecond = 60.0f;
private readonly LinkedList<FutureTickAction> TickQueue = new LinkedList<FutureTickAction>();
private readonly LinkedList<FutureTimeAction> TimeQueue = new LinkedList<FutureTimeAction>();
private ulong Ticks; // Not a reliable measure of time because of variable update frequency.
public TimeSpan TimeSinceStart { get; private set; }
public EventDriver()
{
TimeSinceStart = TimeSpan.FromSeconds(0);
}
private void KickTimer(ZACommons commons)
{
if (TickQueue.First != null)
{
commons.Program.Runtime.UpdateFrequency = UpdateFrequency.Update1;
}
else if (TimeQueue.First != null)
{
var next = (float)(TimeQueue.First.Value.When.TotalSeconds - TimeSinceStart.TotalSeconds);
if (next < (10.0f / TicksPerSecond))
{
commons.Program.Runtime.UpdateFrequency = UpdateFrequency.Update1;
}
else if (next < (100.0f / TicksPerSecond))
{
commons.Program.Runtime.UpdateFrequency = UpdateFrequency.Update10;
}
else
{
commons.Program.Runtime.UpdateFrequency = UpdateFrequency.Update100;
}
}
else
{
commons.Program.Runtime.UpdateFrequency = UpdateFrequency.None;
}
}
public void Tick(ZACommons commons, Action mainAction = null,
Action preAction = null,
Action argAction = null,
Action postAction = null)
{
Ticks++;
TimeSinceStart += commons.Program.Runtime.TimeSinceLastRun;
bool runMain = false;
if (preAction != null) preAction();
if (argAction != null && (commons.UpdateType & ~(UpdateType.Update1|UpdateType.Update10|UpdateType.Update100|UpdateType.Once)) != 0) argAction();
while (TickQueue.First != null &&
TickQueue.First.Value.When <= Ticks)
{
var action = TickQueue.First.Value.Action;
TickQueue.RemoveFirst();
if (action != null)
{
action(commons, this);
}
else
{
runMain = true;
}
}
while (TimeQueue.First != null &&
TimeQueue.First.Value.When <= TimeSinceStart)
{
var action = TimeQueue.First.Value.Action;
TimeQueue.RemoveFirst();
if (action != null)
{
action(commons, this);
}
else
{
runMain = true;
}
}
if (runMain && mainAction != null) mainAction();
if (postAction != null) postAction();
KickTimer(commons);
}
public void Schedule(ulong delay, Action<ZACommons, EventDriver> action = null)
{
var future = new FutureTickAction(Ticks + delay, action);
for (var current = TickQueue.First;
current != null;
current = current.Next)
{
if (future.CompareTo(current.Value) < 0)
{
TickQueue.AddBefore(current, future);
return;
}
}
TickQueue.AddLast(future);
}
public void Schedule(double seconds, Action<ZACommons, EventDriver> action = null)
{
var delay = Math.Max(seconds, 0.0);
var future = new FutureTimeAction(TimeSinceStart + TimeSpan.FromSeconds(delay), action);
for (var current = TimeQueue.First;
current != null;
current = current.Next)
{
if (future.CompareTo(current.Value) < 0)
{
TimeQueue.AddBefore(current, future);
return;
}
}
TimeQueue.AddLast(future);
}
}

public class ShipControlCommons : ZACommons
{
private readonly ShipOrientation shipOrientation;
public Base6Directions.Direction ShipUp
{
get { return shipOrientation.ShipUp; }
}
public Base6Directions.Direction ShipForward
{
get { return shipOrientation.ShipForward; }
}
public MyBlockOrientation ShipBlockOrientation
{
get { return shipOrientation.BlockOrientation; }
}
public ShipControlCommons(MyGridProgram program, UpdateType updateType,
ShipOrientation shipOrientation,
string shipGroup = null,
ZAStorage storage = null)
: base(program, updateType, shipGroup: shipGroup, storage: storage)
{
this.shipOrientation = shipOrientation;
}
public GyroControl GyroControl
{
get
{
if (m_gyroControl == null)
{
m_gyroControl = new GyroControl();
m_gyroControl.Init(Blocks,
shipUp: shipOrientation.ShipUp,
shipForward: shipOrientation.ShipForward);
}
return m_gyroControl;
}
}
private GyroControl m_gyroControl = null;
public ThrustControl ThrustControl
{
get
{
if (m_thrustControl == null)
{
m_thrustControl = new ThrustControl();
m_thrustControl.Init(Blocks,
shipUp: shipOrientation.ShipUp,
shipForward: shipOrientation.ShipForward);
}
return m_thrustControl;
}
}
private ThrustControl m_thrustControl = null;
public void Reset(bool gyroOverride = false,
bool? thrusterEnable = true,
Func<IMyThrust, bool> thrusterCondition = null)
{
GyroControl.Reset();
GyroControl.EnableOverride(gyroOverride);
ThrustControl.Reset(thrusterCondition);
if (thrusterEnable != null) ThrustControl.Enable((bool)thrusterEnable, thrusterCondition);
}
public Vector3D ReferencePoint
{
get
{
if (m_referencePoint == null)
{
m_referencePoint = ShipController != null ? ShipController.CenterOfMass : Me.GetPosition();
}
return (Vector3D)m_referencePoint;
}
}
private Vector3D? m_referencePoint = null;
public Vector3D ReferenceUp
{
get
{
if (m_referenceUp == null)
{
m_referenceUp = GetReferenceVector(shipOrientation.ShipUp);
}
return (Vector3D)m_referenceUp;
}
}
private Vector3D? m_referenceUp = null;
public Vector3D ReferenceForward
{
get
{
if (m_referenceForward == null)
{
m_referenceForward = GetReferenceVector(shipOrientation.ShipForward);
}
return (Vector3D)m_referenceForward;
}
}
private Vector3D? m_referenceForward = null;
public Vector3D ReferenceLeft
{
get
{
if (m_referenceLeft == null)
{
m_referenceLeft = GetReferenceVector(Base6Directions.GetLeft(shipOrientation.ShipUp, shipOrientation.ShipForward));
}
return (Vector3D)m_referenceLeft;
}
}
private Vector3D? m_referenceLeft = null;
private Vector3D GetReferenceVector(Base6Directions.Direction direction)
{
var offset = Me.Position + Base6Directions.GetIntVector(direction);
return Vector3D.Normalize(Me.CubeGrid.GridIntegerToWorld(offset) - Me.GetPosition());
}
public IMyShipController ShipController
{
get
{
if (m_shipController == null)
{
foreach (var block in Blocks)
{
var controller = block as IMyShipController;
if (controller != null && controller.IsFunctional)
{
m_shipController = controller;
break;
}
}
}
return m_shipController;
}
}
private IMyShipController m_shipController = null;
public Vector3D? LinearVelocity
{
get
{
return ShipController != null ?
ShipController.GetShipVelocities().LinearVelocity : (Vector3D?)null;
}
}
public Vector3D? AngularVelocity
{
get
{
return ShipController != null ?
ShipController.GetShipVelocities().AngularVelocity : (Vector3D?)null;
}
}
}

public class ThrustControl
{
private readonly Dictionary<Base6Directions.Direction, List<IMyThrust>> thrusters = new Dictionary<Base6Directions.Direction, List<IMyThrust>>();
private void AddThruster(Base6Directions.Direction direction, IMyThrust thruster)
{
var thrusterList = GetThrusters(direction); // collect must be null to modify original list
thrusterList.Add(thruster);
}
public void Init(IEnumerable<IMyTerminalBlock> blocks,
Func<IMyThrust, bool> collect = null,
Base6Directions.Direction shipUp = Base6Directions.Direction.Up,
Base6Directions.Direction shipForward = Base6Directions.Direction.Forward)
{
MyBlockOrientation shipOrientation = new MyBlockOrientation(shipForward, shipUp);
thrusters.Clear();
foreach (var block in blocks)
{
var thruster = block as IMyThrust;
if (thruster != null && thruster.IsFunctional &&
(collect == null || collect(thruster)))
{
var facing = thruster.Orientation.TransformDirection(Base6Directions.Direction.Forward); // Exhaust goes this way
var thrustDirection = Base6Directions.GetFlippedDirection(facing);
var shipDirection = shipOrientation.TransformDirectionInverse(thrustDirection);
AddThruster(shipDirection, thruster);
}
}
}
public List<IMyThrust> GetThrusters(Base6Directions.Direction direction,
Func<IMyThrust, bool> collect = null,
bool disable = false)
{
List<IMyThrust> thrusterList;
if (!thrusters.TryGetValue(direction, out thrusterList))
{
thrusterList = new List<IMyThrust>();
thrusters.Add(direction, thrusterList);
}
if (collect == null)
{
return thrusterList;
}
else
{
var result = new List<IMyThrust>();
foreach (var thruster in thrusterList)
{
if (collect(thruster))
{
result.Add(thruster);
}
else if (disable)
{
thruster.Enabled = false;
}
}
return result;
}
}
public void SetOverride(Base6Directions.Direction direction, bool enable = true,
Func<IMyThrust, bool> collect = null)
{
var thrusterList = GetThrusters(direction, collect, true);
thrusterList.ForEach(thruster =>
thruster.SetValue<float>("Override", enable ?
thruster.GetMaximum<float>("Override") :
0.0f));
}
public void SetOverride(Base6Directions.Direction direction, double percent,
Func<IMyThrust, bool> collect = null)
{
percent = Math.Max(percent, 0.0);
percent = Math.Min(percent, 1.0);
var thrusterList = GetThrusters(direction, collect, true);
thrusterList.ForEach(thruster =>
thruster.SetValue<float>("Override",
(float)(thruster.GetMaximum<float>("Override") * percent)));
}
public void Enable(Base6Directions.Direction direction, bool enable,
Func<IMyThrust, bool> collect = null)
{
var thrusterList = GetThrusters(direction, collect, true);
thrusterList.ForEach(thruster => thruster.Enabled = enable);
}
public void Enable(bool enable,
Func<IMyThrust, bool> collect = null)
{
foreach (var thrusterList in thrusters.Values)
{
thrusterList.ForEach(thruster =>
{
if (collect == null || collect(thruster)) thruster.Enabled = enable;
});
}
}
public void Reset(Func<IMyThrust, bool> collect = null)
{
foreach (var thrusterList in thrusters.Values)
{
thrusterList.ForEach(thruster =>
{
if (collect == null || collect(thruster)) thruster.SetValue<float>("Override", 0.0f);
});
}
}
}

public class GyroControl
{
public const int Yaw = 0;
public const int Pitch = 1;
public const int Roll = 2;
public readonly string[] AxisNames = new string[] { "Yaw", "Pitch", "Roll" };
public struct GyroAxisDetails
{
public int LocalAxis;
public int Sign;
public GyroAxisDetails(int localAxis, int sign)
{
LocalAxis = localAxis;
Sign = sign;
}
}
public struct GyroDetails
{
public IMyGyro Gyro;
public GyroAxisDetails[] AxisDetails;
public GyroDetails(IMyGyro gyro, Base6Directions.Direction shipUp,
Base6Directions.Direction shipForward)
{
Gyro = gyro;
AxisDetails = new GyroAxisDetails[3];
var shipLeft = Base6Directions.GetLeft(shipUp, shipForward);
SetAxisDetails(gyro, Yaw, shipUp);
SetAxisDetails(gyro, Pitch, shipLeft);
SetAxisDetails(gyro, Roll, shipForward);
}
private void SetAxisDetails(IMyGyro gyro, int axis,
Base6Directions.Direction axisDirection)
{
switch (gyro.Orientation.TransformDirectionInverse(axisDirection))
{
case Base6Directions.Direction.Up:
AxisDetails[axis] = new GyroAxisDetails(Yaw, -1);
break;
case Base6Directions.Direction.Down:
AxisDetails[axis] = new GyroAxisDetails(Yaw, 1);
break;
case Base6Directions.Direction.Left:
AxisDetails[axis] = new GyroAxisDetails(Pitch, -1);
break;
case Base6Directions.Direction.Right:
AxisDetails[axis] = new GyroAxisDetails(Pitch, 1);
break;
case Base6Directions.Direction.Forward:
AxisDetails[axis] = new GyroAxisDetails(Roll, 1);
break;
case Base6Directions.Direction.Backward:
AxisDetails[axis] = new GyroAxisDetails(Roll, -1);
break;
}
}
}
private readonly List<GyroDetails> gyros = new List<GyroDetails>();
public void Init(IEnumerable<IMyTerminalBlock> blocks,
Func<IMyGyro, bool> collect = null,
Base6Directions.Direction shipUp = Base6Directions.Direction.Up,
Base6Directions.Direction shipForward = Base6Directions.Direction.Forward)
{
gyros.Clear();
foreach (var block in blocks)
{
var gyro = block as IMyGyro;
if (gyro != null &&
gyro.IsFunctional && gyro.IsWorking && gyro.Enabled &&
(collect == null || collect(gyro)))
{
var details = new GyroDetails(gyro, shipUp, shipForward);
gyros.Add(details);
}
}
}
public void EnableOverride(bool enable)
{
gyros.ForEach(gyro => gyro.Gyro.GyroOverride = enable);
}
public void SetAxisVelocity(int axis, float velocity)
{
SetAxisVelocityRPM(axis, velocity * MathHelper.RadiansPerSecondToRPM);
}
public void SetAxisVelocityRPM(int axis, float rpmVelocity)
{
gyros.ForEach(gyro => gyro.Gyro.SetValue<float>(AxisNames[gyro.AxisDetails[axis].LocalAxis], gyro.AxisDetails[axis].Sign * rpmVelocity));
}
public void SetAxisVelocityFraction(int axis, float fraction)
{
SetAxisVelocityRPM(axis, 30.0f * fraction);
}
public void Reset()
{
gyros.ForEach(gyro => {
gyro.Gyro.SetValue<float>("Yaw", 0.0f);
gyro.Gyro.SetValue<float>("Pitch", 0.0f);
gyro.Gyro.SetValue<float>("Roll", 0.0f);
});
}
}

public class ShipOrientation
{
public Base6Directions.Direction ShipUp { get; private set; }
public Base6Directions.Direction ShipForward { get; private set; }
public MyBlockOrientation BlockOrientation
{
get
{
return new MyBlockOrientation(ShipForward, ShipUp);
}
}
public ShipOrientation()
{
ShipUp = Base6Directions.Direction.Up;
ShipForward = Base6Directions.Direction.Forward;
}
public void SetShipReference(IMyCubeBlock reference)
{
ShipUp = reference.Orientation.TransformDirection(Base6Directions.Direction.Up);
ShipForward = reference.Orientation.TransformDirection(Base6Directions.Direction.Forward);
}
public void SetShipReference(ZACommons commons, string groupName,
Func<IMyTerminalBlock, bool> condition = null)
{
var group = commons.GetBlockGroupWithName(groupName);
if (group != null)
{
foreach (var block in group.Blocks)
{
if (block.CubeGrid == commons.Me.CubeGrid &&
(condition == null || condition(block)))
{
SetShipReference(block);
return;
}
}
}
ShipUp = Base6Directions.Direction.Up;
ShipForward = Base6Directions.Direction.Forward;
}
public void SetShipReference<T>(IEnumerable<IMyTerminalBlock> blocks,
Func<T, bool> condition = null)
where T : IMyCubeBlock
{
var references = ZACommons.GetBlocksOfType<T>(blocks, condition);
if (references.Count > 0)
{
SetShipReference(references[0]);
}
else
{
ShipUp = Base6Directions.Direction.Up;
ShipForward = Base6Directions.Direction.Forward;
}
}
}

public class ZACommons
{
public const StringComparison IGNORE_CASE = StringComparison.CurrentCultureIgnoreCase;
public readonly MyGridProgram Program;
public readonly UpdateType UpdateType;
private readonly string ShipGroupName;
private readonly ZAStorage Storage;
public bool IsDirty { get; private set; }
public List<IMyTerminalBlock> AllBlocks
{
get
{
if (m_allBlocks == null)
{
m_allBlocks = new List<IMyTerminalBlock>();
Program.GridTerminalSystem.GetBlocks(m_allBlocks);
}
return m_allBlocks;
}
}
private List<IMyTerminalBlock> m_allBlocks = null;
public List<IMyTerminalBlock> Blocks
{
get
{
if (m_blocks == null)
{
if (ShipGroupName != null)
{
var group = GetBlockGroupWithName(ShipGroupName);
if (group != null) m_blocks = group.Blocks;
}
if (m_blocks == null)
{
m_blocks = new List<IMyTerminalBlock>();
foreach (var block in AllBlocks)
{
if (block.CubeGrid == Program.Me.CubeGrid) m_blocks.Add(block);
}
}
}
return m_blocks;
}
}
private List<IMyTerminalBlock> m_blocks = null;
public class BlockGroup
{
private readonly IMyBlockGroup MyBlockGroup;
public BlockGroup(IMyBlockGroup myBlockGroup)
{
MyBlockGroup = myBlockGroup;
}
public String Name
{
get { return MyBlockGroup.Name; }
}
public List<IMyTerminalBlock> Blocks
{
get
{
if (m_blocks == null)
{
m_blocks = new List<IMyTerminalBlock>();
MyBlockGroup.GetBlocks(m_blocks);
}
return m_blocks;
}
}
private List<IMyTerminalBlock> m_blocks = null;
}
public List<BlockGroup> Groups
{
get
{
if (m_groups == null)
{
var groups = new List<IMyBlockGroup>();
Program.GridTerminalSystem.GetBlockGroups(groups);
m_groups = new List<BlockGroup>();
groups.ForEach(group => m_groups.Add(new BlockGroup(group)));
}
return m_groups;
}
}
private List<BlockGroup> m_groups = null;
public Dictionary<string, BlockGroup> GroupsByName
{
get
{
if (m_groupsByName == null)
{
m_groupsByName = new Dictionary<string, BlockGroup>();
foreach (var group in Groups)
{
m_groupsByName.Add(group.Name.ToLower(), group);
}
}
return m_groupsByName;
}
}
private Dictionary<string, BlockGroup> m_groupsByName = null;
public ZACommons(MyGridProgram program, UpdateType updateType,
string shipGroup = null, ZAStorage storage = null)
{
Program = program;
UpdateType = updateType;
ShipGroupName = shipGroup;
Storage = storage;
IsDirty = false;
}
public BlockGroup GetBlockGroupWithName(string name)
{
BlockGroup group;
if (GroupsByName.TryGetValue(name.ToLower(), out group))
{
return group;
}
return null;
}
public List<BlockGroup> GetBlockGroupsWithPrefix(string prefix)
{
var result = new List<BlockGroup>();
foreach (var group in Groups)
{
if (group.Name.StartsWith(prefix, IGNORE_CASE)) result.Add(group);
}
return result;
}
public static List<T> GetBlocksOfType<T>(IEnumerable<IMyTerminalBlock> blocks,
Func<T, bool> collect = null)
{
var list = new List<T>();
foreach (var block in blocks)
{
if (block is T && (collect == null || collect((T)block))) list.Add((T)block);
}
return list;
}
public static T GetBlockWithName<T>(IEnumerable<IMyTerminalBlock> blocks, string name)
where T : IMyTerminalBlock
{
foreach (var block in blocks)
{
if(block is T && block.CustomName.Equals(name, IGNORE_CASE)) return (T)block;
}
return default(T);
}
public static List<IMyTerminalBlock> SearchBlocksOfName(IEnumerable<IMyTerminalBlock> blocks, string name, Func<IMyTerminalBlock, bool> collect = null)
{
var result = new List<IMyTerminalBlock>();
foreach (var block in blocks)
{
if (block.CustomName.IndexOf(name, IGNORE_CASE) >= 0 &&
(collect == null || collect(block)))
{
result.Add(block);
}
}
return result;
}
public static void ForEachBlockOfType<T>(IEnumerable<IMyTerminalBlock> blocks, Action<T> action)
{
foreach (var block in blocks)
{
if (block is T)
{
action((T)block);
}
}
}
public static void EnableBlocks(IEnumerable<IMyTerminalBlock> blocks, bool enabled)
{
foreach (var block in blocks)
{
block.SetValue<bool>("OnOff", enabled);
}
}
public IMyProgrammableBlock Me
{
get { return Program.Me; }
}
public Action<string> Echo
{
get { return Program.Echo; }
}
public void SetValue(string key, string value)
{
if (Storage != null)
{
if (!string.IsNullOrWhiteSpace(value))
{
Storage.Data[key] = value;
}
else
{
Storage.Data.Remove(key);
}
IsDirty = true;
}
}
public string GetValue(string key)
{
string value;
if (Storage != null && Storage.Data.TryGetValue(key, out value))
{
return value;
}
return null;
}
}
public class ZAStorage
{
private const char KEY_DELIM = '\\';
private const char PAIR_DELIM = '$';
private readonly string PAIR_DELIM_STR = new string(PAIR_DELIM, 1);
public readonly Dictionary<string, string> Data = new Dictionary<string, string>();
public string Encode()
{
var encoded = new List<string>();
foreach (var kv in Data)
{
ValidityCheck(kv.Key);
ValidityCheck(kv.Value);
var pair = new StringBuilder();
pair.Append(kv.Key);
pair.Append(KEY_DELIM);
pair.Append(kv.Value);
encoded.Add(pair.ToString());
}
return string.Join(PAIR_DELIM_STR, encoded);
}
public void Decode(string data)
{
Data.Clear();
var pairs = data.Split(PAIR_DELIM);
for (int i = 0; i < pairs.Length; i++)
{
var parts = pairs[i].Split(new char[] { KEY_DELIM }, 2);
if (parts.Length == 2)
{
Data[parts[0]] = parts[1];
}
}
}
private void ValidityCheck(string value)
{
if (value.IndexOf(KEY_DELIM) >= 0 ||
value.IndexOf(PAIR_DELIM) >= 0)
{
throw new Exception(string.Format("String '{0}' cannot be used by ZAStorage!", value));
}
}
}
