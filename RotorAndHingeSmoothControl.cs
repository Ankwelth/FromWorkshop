// Rotor & Hinge Smooth Control -- Space Engineers 1 programmable block
// Version 1.0.1
// Paste this entire file into the PB editor. No mods or external libraries needed.
// Empty PB Custom Data is populated with a commented configuration.
//
// Run: set Solar Rotor 90       or: set "Hangar Hinges" -45
//      stop                    or: stop "Hangar Hinges"
//      reload                  or: help
// Names are exact, case-sensitive block/group names. Blocks take precedence;
// use set "group:Name" 90 to explicitly select a group.
// Angles are orientations, not a number of revolutions. Group members move
// independently to the same orientation; they are not mechanically synchronized.
//
// Custom Data uses TOML-ish sections [defaults], [group."Name"], [block."Name"],
// and [display]. See the generated template below for keys and units.
// Precedence: defaults -> commanded group settings -> individual block settings.
// Settings-only sections do not start movement. Custom Data edits reload live;
// invalid data is reported and the last valid configuration stays in use.
// Recompile resets targets; the next set/stop command adopts existing RPM.
//
// Direction is the sign of terminal RPM, not viewpoint-dependent CW/CCW.
// Limits are respected and never rewritten. Unreachable group commands are
// rejected before any member gets a new target. Fixed-direction paths are
// latched once: overshoot stops without reversing or requesting another turn.
// Shortest mode can correct overshoot, braking to zero before reversing.
//
// All script-written RPM changes are rate limited, including arrival, stop,
// retargeting, faults and live speed-cap reductions. A reduced cap is approached
// by braking, not an instantaneous clamp. The last step to zero is also limited.
// Velocity updates occur on simulation ticks, not mathematically continuously.
// Actual speed depends on torque, load, collisions and game physics: use adequate
// braking torque and conservative rates for heavy mechanisms. RotorLock is never
// toggled; locked/off/detached joints have their RPM setpoint ramped to zero.

const string ScriptVersion = "1.0.1";
const double DegreesPerRpmSecond = 6.0;
const string Template = @"# Rotor & Hinge Smooth Control
# Run: set ""Rotor Name"" 90   or   set ""Group Name"" -45
# Rates are RPM/second. Numbers must be finite and positive.
[defaults]
max_rpm = 5
acceleration = 2
deceleration = 2
tolerance_deg = 0.25
direction = ""shortest"" # shortest, positive, negative

# Group settings apply when that group is commanded.
# [group.""Hangar Hinges""]
# max_rpm = 1
# acceleration = 0.5
# deceleration = 0.5

# Individual settings override defaults and commanded-group settings.
# [block.""Left Hinge""]
# max_rpm = 0.5
# direction = ""positive""

[display]
block = """"          # optional LCD, cockpit, or other screen block
surfaces = ""all""    # all or a zero-based screen index
font_size = 0.65
";

readonly Dictionary<long, Joint> joints = new Dictionary<long, Joint>();
readonly List<IMyMotorStator> matches = new List<IMyMotorStator>();
readonly List<IMyMotorStator> scan = new List<IMyMotorStator>();
readonly List<IMyTextSurface> screens = new List<IMyTextSurface>();
readonly StringBuilder status = new StringBuilder();
Configuration config = new Configuration();
string lastData = null, configError = "";
string terminalStatus = "";
string notice = "Ready. Run: set <block or group name> <degrees>";
double displayTimer, elapsedSinceStep, uptime;
int configVersion, heartbeat;

public Program()
{
    if (string.IsNullOrWhiteSpace(Me.CustomData)) Me.CustomData = Template;
    LoadConfiguration();
    Runtime.UpdateFrequency = UpdateFrequency.Update1;
    DrawStatus();
}

public void Save() { }

public void Main(string argument, UpdateType updateSource)
{
    elapsedSinceStep += Math.Max(0, Runtime.TimeSinceLastRun.TotalSeconds);
    bool changed = Me.CustomData != lastData;
    if (changed) LoadConfiguration();
    bool command = !string.IsNullOrWhiteSpace(argument);
    if (command) HandleCommand(argument.Trim());
    // Manual/trigger calls must not invent a tick or accelerate twice.
    if ((updateSource & UpdateType.Update1) != 0)
    {
        double elapsed = elapsedSinceStep;
        elapsedSinceStep = 0;
        uptime += elapsed;
        double dt = Math.Max(0, Math.Min(elapsed, 0.1));
        foreach (Joint joint in joints.Values) Step(joint, dt, elapsed);
        displayTimer += dt;
    }
    if (command || changed || displayTimer >= 0.2)
    {
        displayTimer = 0;
        DrawStatus();
    }
    else
    {
        // Echo output belongs to this invocation. Re-emit the cached status on
        // intervening ticks so the terminal/mods never see an empty run's output.
        Echo(terminalStatus);
    }
}

void HandleCommand(string text)
{
    int split = text.IndexOf(' ');
    string verb = (split < 0 ? text : text.Substring(0, split)).ToLowerInvariant();
    string rest = split < 0 ? "" : text.Substring(split + 1).Trim();
    if (verb == "help")
    {
        notice = "set <name> <degrees> | stop [name] | reload\n"
            + "Names may be quoted. group:Name forces group lookup.\n"
            + "Configure [defaults], [block.\"Name\"], [group.\"Name\"], [display].";
        return;
    }
    if (verb == "reload") { LoadConfiguration(); notice = "Configuration reloaded."; return; }
    if (verb == "stop")
    {
        if (rest.Length == 0)
        {
            foreach (Joint joint in joints.Values) { joint.Active = false; joint.Fault = ""; }
            notice = "Braking all controlled joints to rest.";
        }
        else
        {
            string groupName;
            string error = Resolve(Unquote(rest), out groupName);
            if (error != null) { notice = error; return; }
            foreach (IMyMotorStator rotor in matches)
            {
                Joint joint = Adopt(rotor, groupName);
                joint.Active = false;
                joint.Fault = "";
            }
            notice = "Braking " + rest + " to rest.";
        }
        return;
    }
    double angle;
    int end = rest.LastIndexOf(' ');
    if (verb != "set" || end <= 0 || !Number(rest.Substring(end + 1), out angle))
    {
        notice = "Invalid command. Use: set <block or group name> <degrees>";
        return;
    }
    string name = Unquote(rest.Substring(0, end).Trim());
    string group, problem;
    problem = Resolve(name, out group);
    if (problem != null) { notice = problem; return; }
    // Preflight every member so a bad target cannot partially move a group.
    foreach (IMyMotorStator rotor in matches)
    {
        double goal;
        if (!Plan(rotor, Coordinate(rotor), angle, SettingsFor(rotor, group), out goal, out problem))
        {
            notice = rotor.CustomName + ": " + problem;
            return;
        }
    }
    foreach (IMyMotorStator rotor in matches)
    {
        Joint joint = Adopt(rotor, group);
        joint.Requested = angle;
        joint.Active = true;
        Replan(joint);
    }
    notice = "Set " + name + " to " + Format(angle) + " deg (" + matches.Count + " joints).";
}

string Resolve(string name, out string groupName)
{
    matches.Clear();
    groupName = "";
    bool forceGroup = name.StartsWith("group:", StringComparison.Ordinal);
    if (forceGroup) name = name.Substring(6);
    if (!forceGroup)
    {
        scan.Clear();
        GridTerminalSystem.GetBlocksOfType(scan);
        foreach (IMyMotorStator rotor in scan)
            if (!rotor.Closed && rotor.CustomName == name) matches.Add(rotor);
        if (matches.Count > 1) return "Ambiguous block name: " + name;
        if (matches.Count == 1) return null;
    }
    IMyBlockGroup group = GridTerminalSystem.GetBlockGroupWithName(name);
    if (group == null) return "No rotor, hinge or group named: " + name;
    group.GetBlocksOfType(matches, b => !b.Closed);
    if (matches.Count == 0) return "Group contains no rotors or hinges: " + name;
    groupName = name;
    return null;
}

Joint Adopt(IMyMotorStator rotor, string group)
{
    Joint joint;
    if (!joints.TryGetValue(rotor.EntityId, out joint))
    {
        joint = new Joint();
        joint.Rotor = rotor;
        joint.Current = joint.LastRaw = Coordinate(rotor);
        joints.Add(rotor.EntityId, joint);
    }
    joint.Group = group;
    joint.Settings = SettingsFor(rotor, group);
    // Refresh the sample before retargeting between scheduled ticks.
    double raw = Coordinate(rotor);
    joint.Current += Wrap(raw - joint.LastRaw);
    joint.LastRaw = raw;
    joint.Command = rotor.TargetVelocityRPM;
    return joint;
}

Settings SettingsFor(IMyMotorStator rotor, string group)
{
    Settings settings = config.Defaults.Copy();
    Section section;
    if (group.Length > 0 && config.Groups.TryGetValue(group, out section)) ApplyMotion(settings, section);
    if (config.Blocks.TryGetValue(rotor.CustomName, out section)) ApplyMotion(settings, section);
    return settings;
}

void Replan(Joint joint)
{
    joint.Settings = SettingsFor(joint.Rotor, joint.Group);
    joint.Version = configVersion;
    joint.Lower = joint.Rotor.LowerLimitDeg;
    joint.Upper = joint.Rotor.UpperLimitDeg;
    joint.Fault = "";
    if (joint.Active)
    {
        string problem;
        double goal;
        if (Plan(joint.Rotor, joint.Current, joint.Requested, joint.Settings, out goal, out problem))
        {
            joint.Goal = goal;
            joint.TravelSign = joint.Settings.Direction == "positive" ? 1
                : joint.Settings.Direction == "negative" ? -1 : Math.Sign(goal - joint.Current);
        }
        else joint.Fault = problem;
    }
}

void Step(Joint joint, double dt, double elapsed)
{
    IMyMotorStator rotor = joint.Rotor;
    if (rotor.Closed) { joint.Phase = "removed"; return; }
    double raw = Coordinate(rotor);
    double delta = Wrap(raw - joint.LastRaw);
    joint.Current += delta;
    joint.LastRaw = raw;
    joint.Measured = elapsed > 0 ? delta / (elapsed * DegreesPerRpmSecond) : 0;
    if (joint.Version != configVersion)
    {
        string oldDirection = joint.Settings.Direction;
        joint.Settings = SettingsFor(rotor, joint.Group);
        joint.Version = configVersion;
        // A display/rate edit must not relatch a fixed path after overshoot.
        if (oldDirection != joint.Settings.Direction) Replan(joint);
    }
    if (joint.Lower != rotor.LowerLimitDeg || joint.Upper != rotor.UpperLimitDeg)
    {
        joint.Current = raw; // Return to the terminal's finite-limit coordinate.
        Replan(joint);
    }
    string fault = joint.Fault;
    if (!rotor.IsAttached) fault = "no attached head";
    else if (!rotor.IsFunctional) fault = "damaged";
    else if (rotor.RotorLock) fault = "rotor locked";
    else if (!rotor.IsWorking) fault = "disabled or unpowered";

    double velocity = rotor.TargetVelocityRPM; // Adopt external setpoint edits without jumping.
    double desired = 0;
    double error = joint.Goal - joint.Current;
    Settings s = joint.Settings;
    bool passed = s.Direction != "shortest" && joint.TravelSign * error < -s.Tolerance;
    if (joint.Active && fault.Length == 0 && !passed)
    {
        double distance = Math.Max(0, Math.Abs(error) - s.Tolerance * 0.5);
        // Reserve one tick of travel; solve v*dt + v^2/(2*b) <= distance.
        double b = s.Deceleration;
        double safe = Math.Sqrt(b * b * dt * dt + 2 * b * distance / DegreesPerRpmSecond) - b * dt;
        safe = Math.Min(safe, distance / DegreesPerRpmSecond * 2); // Proportional arrival tail.
        double maximum = s.MaxRpm;
        float hardwareMax = rotor.GetMaximum<float>("Velocity");
        if (hardwareMax > 0 && !float.IsInfinity(hardwareMax)) maximum = Math.Min(maximum, hardwareMax);
        desired = Math.Sign(error) * Math.Min(maximum, safe);
        // Brake earlier when measured motion is ahead of the setpoint.
        double toward = joint.Measured * Math.Sign(error);
        if (toward > 0 && toward * toward / (2 * b) + toward * dt > distance / DegreesPerRpmSecond)
            desired = 0;
        if (Math.Abs(error) <= s.Tolerance) desired = 0;
    }
    // Do not cross zero in one step: reversals brake, then accelerate next tick.
    double next = Ramp(velocity, desired, s.Acceleration, s.Deceleration, dt);
    rotor.TargetVelocityRPM = (float)next;
    joint.Command = next;
    if (fault.Length > 0) joint.Phase = fault + (next == 0 ? "" : " / braking");
    else if (!joint.Active) joint.Phase = next == 0 ? "stopped" : "stopping";
    else if (passed) joint.Phase = next == 0 ? "overshot; run set again" : "overshot / braking";
    else if (next == 0 && Math.Abs(error) <= s.Tolerance && Math.Abs(joint.Measured) <= 0.02)
        joint.Phase = "holding";
    else if (Math.Abs(next) < Math.Abs(velocity)) joint.Phase = "decelerating";
    else if (Math.Abs(next) > Math.Abs(velocity)) joint.Phase = "accelerating";
    else joint.Phase = "cruising";
}

static double Ramp(double current, double desired, double acceleration, double deceleration, double dt)
{
    bool reverse = current * desired < 0;
    if (reverse) desired = 0;
    double rate = reverse || Math.Abs(desired) < Math.Abs(current) ? deceleration : acceleration;
    double step = rate * dt;
    return current + Math.Max(-step, Math.Min(step, desired - current));
}

static double Wrap(double angle)
{
    angle %= 360;
    if (angle > 180) angle -= 360;
    if (angle < -180) angle += 360;
    return angle;
}

static bool OpenLimit(double value, bool lower)
{
    return lower ? value <= -360.01 : value >= 360.01;
}

static double Coordinate(IMyMotorStator rotor)
{
    double raw = rotor.Angle * 180.0 / Math.PI;
    double lo = rotor.LowerLimitDeg, hi = rotor.UpperLimitDeg;
    // Some rotors report 350 degrees for -10. Map into finite travel limits.
    if (!OpenLimit(lo, true) && raw < lo - 0.01) raw += 360 * Math.Ceiling((lo - raw) / 360);
    if (!OpenLimit(hi, false) && raw > hi + 0.01) raw -= 360 * Math.Ceiling((raw - hi) / 360);
    return raw;
}

static bool Plan(IMyMotorStator rotor, double current, double angle, Settings s,
    out double goal, out string problem)
{
    double lo = rotor.LowerLimitDeg, hi = rotor.UpperLimitDeg;
    if (OpenLimit(lo, true)) lo = double.NegativeInfinity;
    if (OpenLimit(hi, false)) hi = double.PositiveInfinity;
    double orientation = Wrap(angle);
    double turns = (current - orientation) / 360;
    double nearest = orientation + Math.Round(turns) * 360;
    if (nearest >= lo - 0.0001 && nearest <= hi + 0.0001 && Math.Abs(nearest - current) <= s.Tolerance)
    {
        goal = nearest;
        problem = "";
        return true;
    }
    double n = s.Direction == "positive" ? Math.Ceiling(turns)
        : s.Direction == "negative" ? Math.Floor(turns) : Math.Round(turns);
    double minTurn = double.IsInfinity(lo) ? double.NegativeInfinity : Math.Ceiling((lo - orientation - 0.0001) / 360);
    double maxTurn = double.IsInfinity(hi) ? double.PositiveInfinity : Math.Floor((hi - orientation + 0.0001) / 360);
    if (s.Direction == "shortest") n = Math.Max(minTurn, Math.Min(maxTurn, n));
    goal = orientation + n * 360;
    problem = "";
    if (minTurn > maxTurn || n < minTurn || n > maxTurn)
    {
        problem = "target unreachable within travel limits in " + s.Direction + " direction";
        return false;
    }
    return true;
}

void LoadConfiguration()
{
    lastData = Me.CustomData ?? "";
    try
    {
        Configuration candidate = ParseConfiguration(lastData);
        config = candidate;
        configVersion++;
        configError = "";
    }
    catch (Exception e) { configError = "Custom Data: " + e.Message; }
}

static Configuration ParseConfiguration(string data)
{
    Configuration result = new Configuration();
    List<Section> sections = new List<Section>();
    Section current = null;
    string[] lines = data.Replace("\r", "").Split('\n');
    for (int i = 0; i < lines.Length; i++)
    {
        string line = WithoutComment(lines[i]).Trim();
        if (line.Length == 0) continue;
        if (line[0] == '[' && line.EndsWith("]"))
        {
            string header = line.Substring(1, line.Length - 2).Trim();
            current = new Section();
            if (header == "defaults" || header == "display") current.Kind = header;
            else if (header.StartsWith("block.") || header.StartsWith("group."))
            {
                int dot = header.IndexOf('.');
                current.Kind = header.Substring(0, dot);
                current.Name = Unquote(header.Substring(dot + 1).Trim());
                if (current.Name.Length == 0) throw new Exception("Empty section name at line " + (i + 1));
            }
            else throw new Exception("Unknown section at line " + (i + 1));
            foreach (Section previous in sections)
                if (previous.Kind == current.Kind && previous.Name == current.Name)
                    throw new Exception("Duplicate section at line " + (i + 1));
            sections.Add(current);
            continue;
        }
        int eq = line.IndexOf('=');
        if (current == null || eq <= 0) throw new Exception("Expected section/key = value at line " + (i + 1));
        string key = line.Substring(0, eq).Trim();
        string value = Unquote(line.Substring(eq + 1).Trim());
        if (current.Values.ContainsKey(key)) throw new Exception("Duplicate key at line " + (i + 1));
        current.Values.Add(key, value);
    }
    foreach (Section section in sections)
        if (section.Kind == "defaults") ApplyMotion(result.Defaults, section);
    foreach (Section section in sections)
    {
        if (section.Kind == "block" || section.Kind == "group")
        {
            ApplyMotion(result.Defaults.Copy(), section); // Validate unused overrides too.
            if (section.Kind == "block") result.Blocks.Add(section.Name, section);
            else result.Groups.Add(section.Name, section);
        }
        else if (section.Kind == "display")
        {
            foreach (var pair in section.Values)
            {
                if (pair.Key == "block") result.DisplayBlock = pair.Value;
                else if (pair.Key == "surfaces")
                {
                    int index;
                    if (pair.Value == "all") result.Surface = -1;
                    else if (int.TryParse(pair.Value, out index) && index >= 0) result.Surface = index;
                    else throw new Exception("display.surfaces must be all or a nonnegative integer");
                }
                else if (pair.Key == "font_size") result.FontSize = (float)Positive(pair.Key, pair.Value);
                else throw new Exception("Unknown display key: " + pair.Key);
            }
        }
    }
    return result;
}

static void ApplyMotion(Settings settings, Section section)
{
    foreach (var pair in section.Values)
    {
        switch (pair.Key)
        {
            case "max_rpm": settings.MaxRpm = Positive(pair.Key, pair.Value); break;
            case "acceleration": settings.Acceleration = Positive(pair.Key, pair.Value); break;
            case "deceleration": settings.Deceleration = Positive(pair.Key, pair.Value); break;
            case "tolerance_deg":
                settings.Tolerance = Positive(pair.Key, pair.Value);
                if (settings.Tolerance > 10) throw new Exception("tolerance_deg must be <= 10");
                break;
            case "direction":
                if (pair.Value != "shortest" && pair.Value != "positive" && pair.Value != "negative")
                    throw new Exception("direction must be shortest, positive or negative");
                settings.Direction = pair.Value;
                break;
            default: throw new Exception("Unknown motion key: " + pair.Key);
        }
    }
}

static bool Number(string text, out double value)
{
    return double.TryParse(text, System.Globalization.NumberStyles.Float,
        System.Globalization.CultureInfo.InvariantCulture, out value)
        && !double.IsNaN(value) && !double.IsInfinity(value) && Math.Abs(value) <= 1000000;
}

static double Positive(string key, string text)
{
    double value;
    if (!Number(text, out value) || value <= 0) throw new Exception(key + " must be finite, > 0 and <= 1000000");
    return value;
}

static string Unquote(string value)
{
    if (value.Length >= 2 && ((value[0] == '"' && value[value.Length - 1] == '"')
        || (value[0] == '\'' && value[value.Length - 1] == '\'')))
        return value.Substring(1, value.Length - 2);
    return value;
}

static string WithoutComment(string line)
{
    char quote = '\0';
    for (int i = 0; i < line.Length; i++)
    {
        char c = line[i];
        if (quote != '\0') { if (c == quote) quote = '\0'; }
        else if (c == '"' || c == '\'') quote = c;
        else if (c == '#' || c == ';') return line.Substring(0, i);
    }
    if (quote != '\0') throw new Exception("Unclosed quoted string");
    return line;
}

void DrawStatus()
{
    screens.Clear();
    if (Me.SurfaceCount > 0) screens.Add(Me.GetSurface(0));
    string displayProblem = "";
    if (config.DisplayBlock.Length > 0)
    {
        IMyTerminalBlock block = GridTerminalSystem.GetBlockWithName(config.DisplayBlock);
        IMyTextSurfaceProvider provider = block as IMyTextSurfaceProvider;
        IMyTextSurface panel = block as IMyTextSurface;
        if (provider != null)
        {
            if (config.Surface >= provider.SurfaceCount) displayProblem = "Display screen index out of range.";
            else for (int i = 0; i < provider.SurfaceCount; i++)
                if (config.Surface < 0 || i == config.Surface) AddScreen(provider.GetSurface(i));
        }
        else if (panel != null && config.Surface <= 0) AddScreen(panel);
        else displayProblem = "Display missing or has no selected screen: " + config.DisplayBlock;
    }
    status.Clear();
    status.Append("Rotor & Hinge Smooth Control v").Append(ScriptVersion).Append('\n').Append(notice).Append('\n');
    status.Append("Live ").Append("|/-\\"[heartbeat]).Append(" | uptime ").Append(Format(uptime)).Append(" s\n");
    heartbeat = (heartbeat + 1) % 4;
    if (configError.Length > 0) status.Append("! ").Append(configError).Append("\nLast valid settings retained.\n");
    if (displayProblem.Length > 0) status.Append("! ").Append(displayProblem).Append('\n');
    if (joints.Count == 0) status.Append("No controlled joints. Run a set command.\n");
    foreach (Joint joint in joints.Values)
    {
        status.Append('\n').Append(joint.Rotor.CustomName).Append(" : ").Append(joint.Phase).Append('\n');
        status.Append(Format(Wrap(joint.Current))).Append(" deg");
        if (joint.Active) status.Append(" -> ").Append(Format(joint.Requested))
            .Append(" (remaining ").Append(Format(joint.Goal - joint.Current)).Append(")");
        status.Append("\nRPM cmd ").Append(Format(joint.Command)).Append(" / measured ")
            .Append(Format(joint.Measured)).Append(" / max ").Append(Format(joint.Settings.MaxRpm));
        status.Append("\na ").Append(Format(joint.Settings.Acceleration)).Append(" / d ")
            .Append(Format(joint.Settings.Deceleration)).Append(" RPM/s / ").Append(joint.Settings.Direction).Append('\n');
    }
    terminalStatus = status.ToString();
    Echo(terminalStatus);
    foreach (IMyTextSurface screen in screens)
    {
        screen.ContentType = ContentType.TEXT_AND_IMAGE;
        screen.Font = "Monospace";
        screen.FontSize = config.FontSize;
        screen.Alignment = TextAlignment.LEFT;
        screen.TextPadding = 3;
        screen.WriteText(terminalStatus);
    }
}

void AddScreen(IMyTextSurface screen)
{
    if (!screens.Contains(screen)) screens.Add(screen);
}

static string Format(double value)
{
    return value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
}

class Settings
{
    public double MaxRpm = 5, Acceleration = 2, Deceleration = 2, Tolerance = 0.25;
    public string Direction = "shortest";
    public Settings Copy()
    {
        return new Settings { MaxRpm = MaxRpm, Acceleration = Acceleration,
            Deceleration = Deceleration, Tolerance = Tolerance, Direction = Direction };
    }
}

class Section
{
    public string Kind = "", Name = "";
    public readonly Dictionary<string, string> Values = new Dictionary<string, string>();
}

class Configuration
{
    public Settings Defaults = new Settings();
    public readonly Dictionary<string, Section> Blocks = new Dictionary<string, Section>();
    public readonly Dictionary<string, Section> Groups = new Dictionary<string, Section>();
    public string DisplayBlock = "";
    public int Surface = -1;
    public float FontSize = 0.65f;
}

class Joint
{
    public IMyMotorStator Rotor;
    public Settings Settings = new Settings();
    public string Group = "", Fault = "", Phase = "waiting";
    public bool Active;
    public int Version, TravelSign;
    public double Requested, Goal, Current, LastRaw, Command, Measured, Lower, Upper;
}
