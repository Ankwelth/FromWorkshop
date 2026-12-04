bool IGNORE_ROTOR = false;

public Program()
{
	E.Init(s => Echo(s), GridTerminalSystem, Me);

	List<IMyBlockGroup> groups = new List<IMyBlockGroup>();
	GridTerminalSystem.GetBlockGroups(groups);
	var gr = groups.FirstOrDefault(g =>
	{
		List<IMyProgrammableBlock> pbs = new List<IMyProgrammableBlock>();
		g.GetBlocksOfType(pbs);
		return pbs.Contains(Me);
	});
	if (gr == null)
	{
		Runtime.UpdateFrequency = UpdateFrequency.None;
		E.Echo("Can't find hardware group containing this PB, stopping now.");
	}
	else
	{
		Guns = new List<IMyUserControllableGun>();
		gr.GetBlocksOfType(Guns);
		foreach (var g in Guns)
			g.Shoot = false;

		Stators = new List<IMyMotorStator>();
		gr.GetBlocksOfType(Stators);

		var tags = GetTagsValues(gr.Name);
		string minTicksTag;
		if (tags.TryGetValue("min-ticks", out minTicksTag))
			minTicks = int.Parse(minTicksTag);

		List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();
		gr.GetBlocksOfType<IMyShipWelder>(blocks);
		triggerTool = (IMyShipWelder)blocks.FirstOrDefault();

		gr.GetBlocksOfType<IMyTimerBlock>(blocks);
		triggerTimer = (IMyTimerBlock)blocks.FirstOrDefault();

		RefLineupBlock = triggerTimer ?? (IMyTerminalBlock)triggerTool ?? Me;

		foreach (var r in Stators.ToList())
			AddRotorsStack(r, Stators);

		// Rotors set to 0 RPM are structural; their state is the player's, not ours
		foreach (var r in Stators.Where(r => r.TargetVelocityRad == 0))
			_warning += $"WARNING: {r.CustomName} is set to 0 RPM, left alone as structural\n";

		Stators.RemoveAll(r => r.TargetVelocityRad == 0);

		foreach (var r in Stators)
			if (Math.Abs(Vector3D.Dot(r.WorldMatrix.Up, RefLineupBlock.WorldMatrix.Forward)) < 0.99)
				_warning += $"ERROR: {r.CustomName} axis is not along {RefLineupBlock.CustomName} forward\n";

		_firstStator = Stators.FirstOrDefault();
		if (_firstStator != null)
		{
			if (GetAxisOffset(RefLineupBlock, _firstStator) < MIN_AXIS_OFFSET)
			{
				Runtime.UpdateFrequency = UpdateFrequency.None;
				E.Echo($"Line-up block {RefLineupBlock.CustomName} is on the rotor axis, stopping now.");
				return;
			}
			foreach (var g in Guns.Where(g => GetAxisOffset(g, _firstStator) < MIN_AXIS_OFFSET).ToList())
			{
				_warning += $"WARNING: {g.CustomName} is on the rotor axis, ignored\n";
				Guns.Remove(g);
			}
		}

		string delayTag;
		tags.TryGetValue("delay", out delayTag);
		var subtypeDelays = new Dictionary<string, int>();
		foreach (var g in Guns)
		{
			int d;
			if (delayTag != null)
				d = int.Parse(delayTag);
			else
				SHOT_DELAYS_MS.TryGetValue(g.BlockDefinition.SubtypeId, out d);

			_preIgnitionTicks[g] = d * 0.06f;
			subtypeDelays[g.BlockDefinition.SubtypeId] = d;
		}
		if (subtypeDelays.Values.Distinct().Count() > 1)
			_warning += "WARNING: mixed shot delays, guns won't share a fire spot:\n" + string.Join("\n", subtypeDelays.Select(x => $"{x.Key}: {x.Value} ms")) + "\n";

		BuildGunGroups();

		foreach (var r in Stators)
			_noBrakeWarnings.Add($"WARNING: {r.CustomName} has zero braking torque, it will coast while off");

		_info = $"Trigger tool: {triggerTool?.CustomName}\nTriggerTimer tool: {triggerTimer?.CustomName}\nLine-up block: {RefLineupBlock.CustomName}\n" +
			$"Min salvo tick span: {minTicks}\nRotors: {Stators.Count}\nGuns: {Guns.Count}";

		Runtime.UpdateFrequency = UpdateFrequency.Update1;
	}
}

static Dictionary<string, int> SHOT_DELAYS_MS = new Dictionary<string, int> { { "LargeRailgun", 2000 }, { "SmallRailgun", 500 } };
static string[] SPINNER = { "|", "/", "--", "\\" };
const double ALIGN_TOLERANCE_RAD = 0.2;
const double MIN_AXIS_OFFSET = 0.1;
const double RESET_TOLERANCE_RAD = 0.01;
const float RAD_PER_TICK_TO_RPM = 60 * 60 / MathHelper.TwoPi;
const float RESET_SLOWDOWN = 10;

int minTicks;
int? trigStartAt;
Dictionary<IMyUserControllableGun, float> _preIgnitionTicks = new Dictionary<IMyUserControllableGun, float>();
Dictionary<IMyUserControllableGun, double> _prevPhase = new Dictionary<IMyUserControllableGun, double>();
Dictionary<IMyUserControllableGun, List<IMyMotorStator>> _rotorChains = new Dictionary<IMyUserControllableGun, List<IMyMotorStator>>();
List<IMyMotorStator> _groupRotors = new List<IMyMotorStator>();
List<List<IMyUserControllableGun>> _groupGuns = new List<List<IMyUserControllableGun>>();
List<string> _noBrakeWarnings = new List<string>();
List<float> _resetVelocities = new List<float>();
string _warning;
string _info;
bool _echoDetails;
bool _canResetRotors;
double _resetStep;
int _spinUntilTick;

List<IMyUserControllableGun> Guns;
IMyShipWelder triggerTool;
IMyTimerBlock triggerTimer;
List<IMyMotorStator> Stators;
IMyMotorStator _firstStator;
IMyTerminalBlock RefLineupBlock;

bool fireToggle = false;
bool fire = false;
void Main(string param)
{
	E.tick++;
	E.Echo(SPINNER[E.tick / 10 % SPINNER.Length]);			
	if (_echoDetails)
		E.Echo(_info);
	else
		E.Echo("run 'echo' for more info");

	if (_warning != null)
		E.Echo(_warning);

	for (int i = 0; i < Stators.Count; i++)
		if (Stators[i].BrakingTorque == 0)
			E.Echo(_noBrakeWarnings[i]);

	if (param == "echo")
		_echoDetails = !_echoDetails;

	if (param == "fire")
		fireToggle = !fireToggle;

	if (param == "fire.On")
		fireToggle = true;

	if (param == "fire.Off")
		fireToggle = false;

	if (param == "reset-rotors" && !resettingRotors && !IGNORE_ROTOR)
		StartRotorsReset();

	fire = (triggerTimer?.Enabled == true) || (triggerTool?.IsActivated == true) || fireToggle;

	if (triggerTimer?.Enabled == true)
		trigStartAt = trigStartAt ?? E.tick;
	else if (E.tick < trigStartAt + minTicks)
		fire = true;
	else
		trigStartAt = null;

	if (_firstStator == null)
		return;

	var axis = RefLineupBlock.WorldMatrix.Forward;
	if (!IGNORE_ROTOR)
	{
		if (resettingRotors)
			ResetRotors(axis);
		else if ((stabStartTick != 0) && (E.tick - stabStartTick > 60))
		{
			stabStartTick = 0;
			for (int i = 0; i < _groupRotors.Count; i++)
			{
				var r = _groupRotors[i];
				r.Enabled = false;
				r.TargetVelocityRPM = _resetVelocities[i];
				r.UpperLimitDeg = float.MaxValue;
				r.LowerLimitDeg = float.MinValue;
			}
		}
		else
			foreach (var r in Stators)
				r.Enabled = fire || E.tick < _spinUntilTick;
	}

	var speedMismatch = false;
	foreach (var gun in Guns)
		ActivateAlignedStuff(gun, axis, ref speedMismatch);

	if (speedMismatch)
		E.Echo("WARNING: rotors not at set speed, guns with pre-ignition hold fire");
}

void ActivateAlignedStuff(IMyUserControllableGun gun, Vector3D axis, ref bool speedMismatch)
{
	var setStep = GetSetStepPerTick(_rotorChains[gun], axis);
	var phase = GetPhase(gun, axis);
	double prevPhase;
	var hasPrevPhase = _prevPhase.TryGetValue(gun, out prevPhase);
	var stepPerTick = hasPrevPhase ? MathHelper.WrapAngle((float)(phase - prevPhase)) : 0;
	_prevPhase[gun] = phase;
	var preIgnitionTicks = _preIgnitionTicks[gun];
	var atSetSpeed = preIgnitionTicks == 0 || Math.Abs(stepPerTick - setStep) * preIgnitionTicks < ALIGN_TOLERANCE_RAD;
	if (fire && !atSetSpeed)
	{
		speedMismatch = true;
		if (_echoDetails)
			E.Echo($"{gun.CustomName}: {Math.Abs(stepPerTick) * RAD_PER_TICK_TO_RPM:f1} of {Math.Abs(setStep) * RAD_PER_TICK_TO_RPM:f1} RPM");
	}

	var lead = setStep * preIgnitionTicks;
	var pred = MathHelper.WrapAngle((float)(phase + lead));
	var dir = -Math.Sign(setStep);
	var halfStep = Math.Abs(setStep) / 2;
	// A fixed threshold crossed once per pass; comparing neighbour ticks misses passes when the measured step jitters
	var isClosestTick = setStep == 0 || hasPrevPhase && dir * pred <= halfStep && dir * MathHelper.WrapAngle((float)(prevPhase + lead)) > halfStep;

	if (Math.Abs(pred) >= ALIGN_TOLERANCE_RAD || !isClosestTick)
		return;

	if (_echoDetails)
		E.Echo(gun.CustomName + " is aligned!");

	if (!fire || !atSetSpeed)
		return;

	if (_echoDetails)
		E.Echo(gun.CustomName + " fires!");

	gun.ShootOnce();
	// A delayed shot leaves at the predicted phase only if the rotors keep spinning after fire is released
	_spinUntilTick = Math.Max(_spinUntilTick, E.tick + (int)Math.Ceiling(preIgnitionTicks) + 1);
}

double GetPhase(IMyTerminalBlock block, Vector3D axis)
{
	var center = _firstStator.GetPosition();
	var toBlock = Vector3D.Reject(block.GetPosition() - center, axis);
	var toRef = Vector3D.Reject(RefLineupBlock.WorldMatrix.Translation - center, axis);
	return Math.Atan2(Vector3D.Dot(Vector3D.Cross(toRef, toBlock), axis), Vector3D.Dot(toRef, toBlock));
}

static float GetSetStepPerTick(List<IMyMotorStator> rotorChain, Vector3D axis)
{
	double w = 0;
	foreach (var r in rotorChain)
		w -= r.TargetVelocityRad * Vector3D.Dot(r.WorldMatrix.Up, axis);

	return (float)(w / 60);
}

void BuildGunGroups()
{
	var allRotors = new List<IMyMotorStator>();
	GridTerminalSystem.GetBlocksOfType(allRotors, r => r.IsSameConstructAs(Me) && r.Top != null);
	var rotorsByTopGrid = new Dictionary<IMyCubeGrid, IMyMotorStator>();
	foreach (var r in allRotors)
		rotorsByTopGrid[r.Top.CubeGrid] = r;

	var axis = RefLineupBlock.WorldMatrix.Forward;
	var groupSteps = new List<float>();
	var missingRotors = new HashSet<IMyMotorStator>();
	foreach (var b in Guns)
	{
		var chain = new List<IMyMotorStator>();
		var unlisted = new List<IMyMotorStator>();
		var grid = b.CubeGrid;
		IMyMotorStator r;
		// Hinges and structural rotors are walked through but skipped; mechanical loops are cut by the walk length
		for (int i = 0; i < allRotors.Count && rotorsByTopGrid.TryGetValue(grid, out r); i++)
		{
			if (Stators.Contains(r))
			{
				chain.Add(r);
				// Only a rotor with a stack rotor below it is a missing link; ones below the stack, e.g. a turret base, are not ours
				missingRotors.UnionWith(unlisted);
				unlisted.Clear();
			}
			else if (r.TargetVelocityRad != 0 && !r.BlockDefinition.SubtypeId.Contains("Hinge"))
				unlisted.Add(r);

			grid = r.CubeGrid;
		}
		_rotorChains[b] = chain;
		if (chain.Count == 0)
		{
			_warning += $"WARNING: {b.CustomName} is not carried by spinning rotors, fires without spin prediction\n";
			continue;
		}
		var step = GetSetStepPerTick(chain, axis);
		var k = groupSteps.FindIndex(x => Math.Abs(x - step) < 1e-5f);
		if (k < 0)
		{
			k = groupSteps.Count;
			groupSteps.Add(step);
			_groupRotors.Add(chain[0]);
			_groupGuns.Add(new List<IMyUserControllableGun>());
		}
		// The reset aims the group by its first block; one on the rotor top itself doesn't sway like hinge-mounted ones
		_groupGuns[k].Insert(b.CubeGrid == _groupRotors[k].Top.CubeGrid ? 0 : _groupGuns[k].Count, b);
	}
	_resetStep = MathHelper.TwoPi / Math.Max(1, _groupGuns.Sum(x => x.Count));

	foreach (var r in missingRotors)
		_warning += $"ERROR: {r.CustomName} carries guns but is not in the group, its spin is ignored\n";

	var still = groupSteps.IndexOf(0);
	if (still >= 0)
		_warning += $"ERROR: {_groupGuns[still][0].CustomName} and {_groupGuns[still].Count - 1} more don't spin, rotors under them are set to 0 RPM\n";

	// Only counter-rotating groups on separate rotors have an offset between them to restore
	_canResetRotors = groupSteps.Count > 1 && still < 0;

	var groupRpms = groupSteps.Select(x => Math.Abs(x) * RAD_PER_TICK_TO_RPM).ToList();
	if (groupRpms.Count > 1 && groupRpms.Max() - groupRpms.Min() > 0.05f)
		_warning += "ERROR: gun groups spin at different speeds, their phase offsets will drift:\n" + string.Join("\n", _groupGuns.Select((x, i) => $"{x[0].CustomName}: {groupRpms[i]:f1} RPM")) + "\n";
}

static void AddRotorsStack(IMyMotorStator root, List<IMyMotorStator> output)
{
	if (!output.Contains(root))
		output.Add(root);

	if (root.Top != null)
	{
		var next = GetFirstAdjacent<IMyMotorStator>(root.Top);
		if (next != null)
			AddRotorsStack(next, output);
	}
}

double GetAxisOffset(IMyTerminalBlock b, IMyMotorStator s) => Vector3D.Reject(b.GetPosition() - s.GetPosition(), RefLineupBlock.WorldMatrix.Forward).Length();

bool resettingRotors;
int stabStartTick;
void StartRotorsReset()
{
	if (!_canResetRotors)
		return;

	resettingRotors = true;
	_resetVelocities.Clear();
	foreach (var r in _groupRotors)
	{
		_resetVelocities.Add(r.TargetVelocityRPM);
		r.TargetVelocityRPM /= RESET_SLOWDOWN;
		r.Enabled = true;
	}
}

void ResetRotors(Vector3D axis)
{
	E.Echo("Resetting rotors...");
	var done = true;
	for (int k = 0; k < _groupRotors.Count; k++)
	{
		var r = _groupRotors[k];
		var spacing = MathHelper.TwoPi / _groupGuns[k].Count;
		var offset = GetPhase(_groupGuns[k][0], axis) - k * _resetStep;
		offset -= spacing * Math.Round(offset / spacing);
		if (Math.Abs(offset) > RESET_TOLERANCE_RAD)
			done = false;

		// Phase turns opposite to rotor angle along Up (see GetSetStepPerTick)
		var target = MathHelper.WrapAngle((float)(r.Angle + offset * Math.Sign(Vector3D.Dot(r.WorldMatrix.Up, axis))));
		// Rewriting limits deactivates them, so only move them when the target really changed
		if (Math.Abs(MathHelper.WrapAngle(r.UpperLimitRad - target)) > RESET_TOLERANCE_RAD / 2)
		{
			r.UpperLimitRad = target;
			r.LowerLimitRad = target;
		}
	}

	if (done)
	{
		resettingRotors = false;
		stabStartTick = E.tick;
	}
}

static Vector3I[] neibs = { new Vector3I(1, 0, 0), new Vector3I(-1, 0, 0), new Vector3I(0, 1, 0), new Vector3I(0, -1, 0), new Vector3I(0, 0, 1), new Vector3I(0, 0, -1) };
public static T GetFirstAdjacent<T>(IMyCubeBlock b) where T : class, IMyTerminalBlock
{
	foreach (var shift in neibs)
	{
		var c = b.CubeGrid.GetCubeBlock(b.Position + shift);
		if ((c != null) && (c.FatBlock is T))
			return c.FatBlock as T;
	}
	return null;
}

static IEnumerable<string> GetTags(string name)
{
	return name.Trim().Split('[').Select(p => p.Trim(']'));
}

static Dictionary<string, string> GetTagsValues(string name)
{
	return GetTags(name).Where(x => x.Contains('=')).ToDictionary(x => x.Split('=')[0], x => x.Split('=')[1]);
}

public static class E
{
	static string debugTag = "";
	static Action<string> e;
	static IMyTextSurface p;
	static IMyTextSurface l;
	public static double T;
	public static int tick = 1;
	public static void Init(Action<string> echo, IMyGridTerminalSystem g, IMyProgrammableBlock me)
	{
		e = echo;
		p = me.GetSurface(0);
		p.ContentType = ContentType.TEXT_AND_IMAGE;
		p.WriteText("");
	}
	public static void Echo(string s) { if ((debugTag == "") || s.Contains(debugTag)) e(s); }

	static List<string> linesToLog = new List<string>();
	public static void DebugLog(string s)
	{
		p.WriteText($"{T:f2}({tick}): {s}\n", true);
		if (l != null)
		{
			linesToLog.Add(s);
			IMyTurretControlBlock b;
		}
	}
}