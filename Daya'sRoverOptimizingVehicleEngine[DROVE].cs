/* =========================================================================
--- xRove v1.3 — UNIVERSAL SPEED-PROPORTIONAL ROVER COMMAND MATRIX ---
Works out of the box for 4x4, 6x6, 8x8, 10x10, and larger grids!
All vehicle tuning is auto-generated in this PB's Custom Data on first run.

== 1. COCKPIT CONFIGURATION ==
[RoverSteer]
Role=Controller

== 2. GYROSCOPE STABILIZATION ==
[RoverSteer]
Role=Stabilizer

== 3. SUSPENSION AXLE TAGS (WHEEL CUSTOM DATA) ==
[RoverSteer]
axle:1          <- Front steering (100% active traction)
axle:2          <- Middle Axle Row A (Reduced friction to prevent turn-scrub)
axle:3          <- Middle Axle Row B (Reduced friction to prevent turn-scrub)
axle:4          <- Rear Anchor Axle (Boosted tracking friction to plant tail)
Ignore          <- Skips collision-bumper wheels so they don't skew wheelbase

== 4. PB RUN ARGUMENTS (HOTBAR COMMANDS) ==
mode / toggle   <- Switches between Mode=Dirt and Mode=Deck (saved to Custom Data)
dirt            <- Sets Mode=Dirt (Martian/planetary voxel terrain)
deck            <- Sets Mode=Deck (High-grip steel armor decks/ramps)
reload          <- Reloads PB Custom Data settings live without recompiling
========================================================================= */

// Internal tuning variables (populated from PB Custom Data on startup/reload)
bool _deckMode = false;
bool _partyMode = false;
float _parkBlend = 0.0f; // 0.0 = driving strength, 1.0 = fully settled park strength
double _maxSafeSpeed = 50.0;
bool _handbrakeRelax = true;
double _frontSkimSpeed = 68.0;

float _axle1MinStrength = 12.5f;
float _axle2MinStrength = 8.0f;
float _axle3MinStrength = 8.0f;
float _axle4MinStrength = 8.0f;

float _maxBaseSteer = 0.523f; // ~30 deg
float _minBaseSteer = 0.087f; // ~5 deg
float _midAxleSteerRatio = 0.35f;
float _maxGyroYawAssist = 3.5f;

float _minFriction = 40.0f;
float _maxFriction = 85.0f;
float _cruisePower = 40.0f;
float _boostPower = 100.0f;

const float HARD_STRENGTH = 25.0f;
const float SOFT_STRENGTH_BASE = 8.0f;
const float PIVOT_SPEED_THRESHOLD = 3.0f;
const float PIVOT_FRICTION_FLOOR = 0.45f;
const float MID_AXLE_FRICTION_SCALER = 0.5f;
const float MID_AXLE_FRICTION_MAX = 25.0f;
const float REAR_AXLE_FRICTION_SCALER = 1.45f;
const float REAR_AXLE_FRICTION_MIN = 50.0f;

List<IMyTerminalBlock> _tempGridList = new List<IMyTerminalBlock>();
List<IMyMotorSuspension> _roverWheels = new List<IMyMotorSuspension>();
List<IMyGyro> _stabilizers = new List<IMyGyro>();
List<IMyBatteryBlock> _gridBatteries = new List<IMyBatteryBlock>();
string _lastCustomData = null;

public Program() {
	Runtime.UpdateFrequency = UpdateFrequency.Update10;
	EnsureAndParseConfig(true);
}

public void Main(string argument, UpdateType updateSource) {
	// 1. Handle hotbar commands & live Custom Data edits
	if (!string.IsNullOrWhiteSpace(argument)) {
		string arg = argument.Trim().ToLower();
		if (arg == "deck") { _deckMode = true; SaveModeToCustomData(); }
		else if (arg == "dirt") { _deckMode = false; SaveModeToCustomData(); }
		else if (arg == "mode" || arg == "toggle") { _deckMode = !_deckMode; SaveModeToCustomData(); }
		else if (arg == "reload") { EnsureAndParseConfig(true); }
		else if (arg == "party") { _partyMode = !_partyMode; }
	} else if (Me.CustomData != _lastCustomData) {
		EnsureAndParseConfig(false);
	}

	IMyShipController controller = null;
	_roverWheels.Clear();
	_stabilizers.Clear();
	_gridBatteries.Clear();
	_tempGridList.Clear();
	GridTerminalSystem.GetBlocks(_tempGridList);

	// 2. First locate Controller so we can filter wheels strictly to the rover chassis
	for (int i = 0; i < _tempGridList.Count; i++) {
		var block = _tempGridList[i];
		if (block == null) continue;
		string data = block.CustomData;
		if (!string.IsNullOrEmpty(data) && data.Contains("[RoverSteer]")) {
			string role = ExtractKey(data, "Role=");
			if (string.Equals(role, "Controller", StringComparison.OrdinalIgnoreCase)) {
				controller = block as IMyShipController;
				break;
			}
		}
	}

	if (controller == null) {
		Echo("Error: Missing Seat Tagged with Role=Controller");
		return;
	}

	// 3. Gather rover wheels (excluding subgrid trailers & Ignore bumper wheels), gyros, batteries
	for (int i = 0; i < _tempGridList.Count; i++) {
		var block = _tempGridList[i];
		if (block == null) continue;

		var wheel = block as IMyMotorSuspension;
		if (wheel != null) {
			if (wheel.CubeGrid != controller.CubeGrid) continue;
			if (wheel.CustomData.IndexOf("Ignore", StringComparison.OrdinalIgnoreCase) >= 0 ||
					wheel.CustomName.IndexOf("!manual", StringComparison.OrdinalIgnoreCase) >= 0) continue;
			_roverWheels.Add(wheel);
			continue;
		}

		var battery = block as IMyBatteryBlock;
		if (battery != null && battery.IsSameConstructAs(Me)) {
			_gridBatteries.Add(battery);
			continue;
		}

		string data = block.CustomData;
		if (!string.IsNullOrEmpty(data) && data.Contains("[RoverSteer]")) {
			string role = ExtractKey(data, "Role=");
			if (string.Equals(role, "Stabilizer", StringComparison.OrdinalIgnoreCase)) {
				var gyro = block as IMyGyro;
				if (gyro != null) _stabilizers.Add(gyro);
			}
		}
	}

	// 4. Compute smooth speed curve scaling ratios
	double currentSpeed = controller.GetShipSpeed();
	double speedRatio = Math.Min(currentSpeed / Math.Max(_maxSafeSpeed, 5.0), 1.0);
	float dynamicMaxSteer = _maxBaseSteer - (float)(speedRatio * (_maxBaseSteer - _minBaseSteer));
	float dynamicGyroAssist = _maxGyroYawAssist * (float)(1.0 - (speedRatio * 0.85));

	// 5. Tally grid power load profiles
	float totalCurrentPowerMW = 0f;
	for (int i = 0; i < _gridBatteries.Count; i++) {
		if (_gridBatteries[i] != null) totalCurrentPowerMW += _gridBatteries[i].CurrentOutput;
	}

	// 6. Incline angle & traction metrics
	Vector3D gravityVec = controller.GetTotalGravity();
	Vector3D forwardVec = controller.WorldMatrix.Forward;
	double hillClimbFactor = 0.0;
	if (gravityVec.LengthSquared() > 0.0) {
		gravityVec.Normalize();
		hillClimbFactor = Math.Max(0.0, -forwardVec.Dot(gravityVec));
	}
	double pitchAngleDegrees = Math.Asin(hillClimbFactor) * (180.0 / Math.PI);
	bool isUserThrottling = controller.MoveIndicator.Z < -0.1f;
	bool isPowerStalled = isUserThrottling && currentSpeed < 0.5 && totalCurrentPowerMW > 0.05f;
	bool isClimbing = hillClimbFactor > 0.15 || (isUserThrottling && currentSpeed > 1.5 && currentSpeed < 12.0);
	if (isPowerStalled) isClimbing = false;

	float globalTargetFriction = isClimbing ? _maxFriction : (_minFriction + (float)(speedRatio * (_maxFriction - _minFriction)));
	float globalTargetPower = isClimbing ? _boostPower : (_cruisePower + (float)(speedRatio * (_boostPower - _cruisePower)));

	bool isUserSteeringInput = Math.Abs(controller.MoveIndicator.X) > 0.01f;
	float lowSpeedPivotFactor = 1.0f;
	if (isUserSteeringInput && currentSpeed < PIVOT_SPEED_THRESHOLD) {
		lowSpeedPivotFactor = (float)(currentSpeed / PIVOT_SPEED_THRESHOLD);
		if (lowSpeedPivotFactor < PIVOT_FRICTION_FLOOR) lowSpeedPivotFactor = PIVOT_FRICTION_FLOOR;
	}
	globalTargetFriction *= lowSpeedPivotFactor;

	if (_deckMode) {
		globalTargetFriction = Math.Min(90.0f, globalTargetFriction * 1.45f);
	}

	bool isParked = _handbrakeRelax && controller.HandBrake && currentSpeed < 0.5;
	if (isParked) {
		_parkBlend = Math.Min(1.0f, _parkBlend + 0.08f); // ~2.1s smooth settle
	} else {
		_parkBlend = Math.Max(0.0f, _parkBlend - 0.20f); // ~0.8s smooth air-ride rise!
	}

	// 7. Calculate true physical center and axle limits of the rover chassis
	double maxZ = double.MinValue;
	double minZ = double.MaxValue;
	for (int i = 0; i < _roverWheels.Count; i++) {
		double z = _roverWheels[i].Position.Z;
		if (z > maxZ) maxZ = z;
		if (z < minZ) minZ = z;
	}
	double gridLengthZ = Math.Max(maxZ - minZ, 1.0);
	double gridCenterZ = minZ + (gridLengthZ / 2.0);
	double halfLength = Math.Max(gridLengthZ / 2.0, 0.5);

	// 8. Actuate wheel arrays
	Vector3D gridRight = controller.CubeGrid.WorldMatrix.Right;
	for (int i = 0; i < _roverWheels.Count; i++) {
		var wheel = _roverWheels[i];
		if (wheel == null) continue;

		string wheelData = wheel.CustomData;
		string lowerTag = wheelData.ToLower();

		double relativeZ = wheel.Position.Z - gridCenterZ;
		float ackermannFactor = (float)(relativeZ / halfLength);
		if (Vector3D.Dot(gridRight, wheel.WorldMatrix.Right) < 0) {
			ackermannFactor = -ackermannFactor;
		}

		if (wheel.Steering) {
			float targetSteer = dynamicMaxSteer * Math.Abs(ackermannFactor);
			double relativeX = Math.Abs(wheel.Position.X);
			if (relativeX > 1.5) {
				targetSteer *= (float)(1.5 / relativeX);
			}
			if (lowerTag.Contains("axle:2") || lowerTag.Contains("axle:3")) {
				targetSteer *= _midAxleSteerRatio;
			}
			wheel.MaxSteerAngle = targetSteer;
		}

		// Determine axle floor from PB config (with optional per-wheel MinStrength= override)
		float wheelMinStrengthFloor = SOFT_STRENGTH_BASE;
		if (lowerTag.Contains("axle:1")) wheelMinStrengthFloor = _axle1MinStrength;
		else if (lowerTag.Contains("axle:2")) wheelMinStrengthFloor = _axle2MinStrength;
		else if (lowerTag.Contains("axle:3")) wheelMinStrengthFloor = _axle3MinStrength;
		else if (lowerTag.Contains("axle:4")) wheelMinStrengthFloor = _axle4MinStrength;

		string wheelOverride = ExtractKey(wheelData, "MinStrength=");
		float parsedWheelFloor;
		if (!string.IsNullOrEmpty(wheelOverride) && float.TryParse(wheelOverride, out parsedWheelFloor)) {
			wheelMinStrengthFloor = parsedWheelFloor;
		}

		float driveStrength;
		if (isClimbing) {
			driveStrength = Math.Max(HARD_STRENGTH, wheelMinStrengthFloor);
		} else {
			driveStrength = HARD_STRENGTH - (float)(speedRatio * (HARD_STRENGTH - 15.0f));
			driveStrength = Math.Max(driveStrength, wheelMinStrengthFloor);
		}

		if (_partyMode && isParked) {
			wheel.Strength = 3.0f; // Instant lowrider hydraulics bounce!
		} else if (_parkBlend > 0.0f) {
			float settledTarget = Math.Max(7.5f, wheelMinStrengthFloor * 0.75f);
			wheel.Strength = MathHelper.Lerp(driveStrength, settledTarget, _parkBlend);
		} else {
			wheel.Strength = driveStrength;
		}

		// Traction & high-speed front voxel-seam relief
		float curFric = globalTargetFriction;
		bool isLowSpeedTurnScrub = isUserSteeringInput && currentSpeed < 3.0;
		if (lowerTag.Contains("axle:1")) {
			if (_frontSkimSpeed > 0 && currentSpeed > _frontSkimSpeed) {
				float excess = MathHelper.Clamp((float)((currentSpeed - _frontSkimSpeed) / 15.0), 0.0f, 1.0f);
				curFric *= (1.0f - (0.22f * excess));
			}
			wheel.Friction = curFric;
		}
		else if (isClimbing) {
			wheel.Friction = curFric;
		}
		else if (lowerTag.Contains("axle:2") || lowerTag.Contains("axle:3")) {
			wheel.Friction = isLowSpeedTurnScrub ? 0f : Math.Min(curFric * MID_AXLE_FRICTION_SCALER, MID_AXLE_FRICTION_MAX);
		}
		else if (lowerTag.Contains("axle:4")) {
			wheel.Friction = Math.Max(curFric * REAR_AXLE_FRICTION_SCALER, REAR_AXLE_FRICTION_MIN);
		}
		else {
			wheel.Friction = curFric;
		}
	}
	// 9. Gyro stabilization assist
	float inputSteer = controller.MoveIndicator.X;
	bool isUserSteering = Math.Abs(inputSteer) > 0.01f;
	float groundSpeedSafetyClamp = MathHelper.Clamp((float)(currentSpeed / 8.0), 0.0f, 1.0f);
	float finalSafeGyroTorque = dynamicGyroAssist * groundSpeedSafetyClamp;
	for (int i = 0; i < _stabilizers.Count; i++) {
		var gyro = _stabilizers[i];
		if (gyro == null) continue;
		if (isUserSteering && currentSpeed >= 2.0) {
			gyro.GyroOverride = true;
			gyro.Yaw = -inputSteer * finalSafeGyroTorque;
			gyro.Roll = (float)controller.RollIndicator;
			gyro.Pitch = (float)controller.RotationIndicator.X;
		} else {
			gyro.GyroOverride = false;
		}
	}
	Echo("=== xRove v1.3 ===");
	Echo($"Traction Mode: {(_deckMode ? "DECK (Armor)" : "DIRT (Terrain)")}");
	Echo($"Active Wheels: {_roverWheels.Count} | Gyros: {_stabilizers.Count}");
	Echo($"Speed: {(currentSpeed * 3.6):F1} km/h ({currentSpeed:F1} m/s)");
	Echo($"Incline Pitch: {pitchAngleDegrees:F1}°");
	Echo($"Motor Power: {globalTargetPower:F0}%{(isParked ? " [PARK RELAX]" : "")}");
	Echo($"Gyro Assist: {dynamicGyroAssist:F2}");
}
private void EnsureAndParseConfig(bool forceWriteIfEmpty) {
	if (forceWriteIfEmpty && string.IsNullOrWhiteSpace(Me.CustomData)) {
		Me.CustomData = BuildDefaultConfig();
	}
	string data = Me.CustomData;
	if (string.IsNullOrWhiteSpace(data)) return;
	string modeVal = ExtractKey(data, "Mode=");
	if (!string.IsNullOrEmpty(modeVal)) {
		_deckMode = modeVal.Equals("Deck", StringComparison.OrdinalIgnoreCase);
	}
	_maxSafeSpeed = ReadDouble(data, "MaxSafeSpeed=", _maxSafeSpeed);
	_handbrakeRelax = ReadBool(data, "HandbrakeParkingRelax=", _handbrakeRelax);
	_frontSkimSpeed = ReadDouble(data, "FrontSkimSpeed=", _frontSkimSpeed);
	_axle1MinStrength = ReadFloat(data, "Axle1MinStrength=", _axle1MinStrength);
	_axle2MinStrength = ReadFloat(data, "Axle2MinStrength=", _axle2MinStrength);
	_axle3MinStrength = ReadFloat(data, "Axle3MinStrength=", _axle3MinStrength);
	_axle4MinStrength = ReadFloat(data, "Axle4MinStrength=", _axle4MinStrength);
	float maxDeg = ReadFloat(data, "MaxSteerDeg=", 30.0f);
	float minDeg = ReadFloat(data, "MinSteerDeg=", 5.0f);
	_maxBaseSteer = MathHelper.ToRadians(maxDeg);
	_minBaseSteer = MathHelper.ToRadians(minDeg);
	_midAxleSteerRatio = ReadFloat(data, "MidAxleSteerRatio=", _midAxleSteerRatio);
	_maxGyroYawAssist = ReadFloat(data, "MaxGyroYawAssist=", _maxGyroYawAssist);
	_minFriction = ReadFloat(data, "MinFriction=", _minFriction);
	_maxFriction = ReadFloat(data, "MaxFriction=", _maxFriction);
	_cruisePower = ReadFloat(data, "CruisePower=", _cruisePower);
	_boostPower = ReadFloat(data, "BoostPower=", _boostPower);
	_lastCustomData = Me.CustomData;
}
private void SaveModeToCustomData() {
	if (string.IsNullOrWhiteSpace(Me.CustomData)) {
		Me.CustomData = BuildDefaultConfig();
	}
	string target = _deckMode ? "Mode=Deck" : "Mode=Dirt";
	string data = Me.CustomData;
	int idx = data.IndexOf("Mode=", StringComparison.OrdinalIgnoreCase);
	if (idx != -1) {
		int lineEnd = data.IndexOf('\n', idx);
		string before = data.Substring(0, idx);
		string after = lineEnd == -1 ? "" : data.Substring(lineEnd);
		Me.CustomData = before + target + after;
	} else {
		Me.CustomData = target + "\n" + data;
	}
	_lastCustomData = Me.CustomData;
}
private string BuildDefaultConfig() {
	return
	"=== xRove CONFIG ===\n" +
	"Mode=Dirt\n" +
	"MaxSafeSpeed=50.0\n" +
	"HandbrakeParkingRelax=true\n" +
	"FrontSkimSpeed=68.0\n\n" +
	"--- AXLE MIN STRENGTH FLOORS ---\n" +
	"Axle1MinStrength=12.5\n" +
	"Axle2MinStrength=8.0\n" +
	"Axle3MinStrength=8.0\n" +
	"Axle4MinStrength=8.0\n\n" +
	"--- STEERING & GYRO TUNING ---\n" +
	"MaxSteerDeg=30.0\n" +
	"MinSteerDeg=5.0\n" +
	"MidAxleSteerRatio=0.35\n" +
	"MaxGyroYawAssist=3.5\n\n" +
	"--- TRACTION & POWER CURVES ---\n" +
	"MinFriction=40.0\n" +
	"MaxFriction=85.0\n" +
	"CruisePower=40.0\n" +
	"BoostPower=100.0";
}
private string ExtractKey(string data, string prefix) {
	int idx = data.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
	if (idx == -1) return null;
	int start = idx + prefix.Length;
	int end = data.IndexOf('\n', start);
	return (end == -1 ? data.Substring(start) : data.Substring(start, end - start)).Trim();
}
private float ReadFloat(string data, string prefix, float fallback) {
	string raw = ExtractKey(data, prefix);
	float val;
	return (!string.IsNullOrEmpty(raw) && float.TryParse(raw, out val)) ? val : fallback;
}
private double ReadDouble(string data, string prefix, double fallback) {
	string raw = ExtractKey(data, prefix);
	double val;
	return (!string.IsNullOrEmpty(raw) && double.TryParse(raw, out val)) ? val : fallback;
}
private bool ReadBool(string data, string prefix, bool fallback) {
	string raw = ExtractKey(data, prefix);
	bool val;
	return (!string.IsNullOrEmpty(raw) && bool.TryParse(raw, out val)) ? val : fallback;
}