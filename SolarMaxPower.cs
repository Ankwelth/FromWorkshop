// Generated from ZerothAngel's SEScripts version 427f2b6813b6
// Modules: solarmaxpower, solarrotorcontroller, eventdriver, commons

// MIT licensed. See https://github.com/ZerothAngel/SEScripts for raw code.

// !!! Leading whitespace stripped to save bytes !!!

// SolarRotorController aka Solar Max Power
const string MAX_POWER_GROUP_PREFIX = "SolarMaxPower"; // Prefix used for solar/rotor groups
const float SOLAR_ROTOR_MIN_ERROR = 0.005f; // As a fraction of theoretical max
// If you're using modded solar panels, set these values (both in MW)
const float SOLAR_PANEL_MAX_POWER_LARGE = 0.120f; // Max power of large panels
const float SOLAR_PANEL_MAX_POWER_SMALL = 0.030f; // Max power of small panels

// !!! CODE BEGINS HERE, EDIT AT YOUR OWN RISK !!!

private readonly EventDriver eventDriver = new EventDriver();
private readonly SolarRotorController rotorController = new SolarRotorController();
private readonly ZAStorage myStorage = new ZAStorage();
private bool FirstRun = true;
Program()
{
Runtime.UpdateFrequency |= UpdateFrequency.Once;
}
void Main(string argument, UpdateType updateType)
{
var commons = new ZACommons(this, updateType,
storage: myStorage);
if (FirstRun)
{
FirstRun = false;
myStorage.Decode(Storage);
rotorController.ConditionalInit(commons, eventDriver,
defaultActive: true);
}
eventDriver.Tick(commons, preAction: () => {
rotorController.HandleCommand(commons, eventDriver, argument);
},
postAction: () => {
rotorController.Display(commons);
});
if (commons.IsDirty) Storage = myStorage.Encode();
}

public class SolarRotorController
{
private const double RunDelay = 1.0;
private const string ActiveKey = "SolarRotorController_Active";
public struct SolarPanelDetails
{
public float MaxPowerOutput;
public float DefinedPowerOutput;
public SolarPanelDetails(ZACommons.BlockGroup group)
{
MaxPowerOutput = 0.0f;
DefinedPowerOutput = 0.0f;
foreach (var block in group.Blocks)
{
var panel = block as IMySolarPanel;
if (panel != null && panel.IsFunctional && panel.IsWorking)
{
MaxPowerOutput += panel.MaxOutput;
DefinedPowerOutput += panel.CubeGrid.GridSize == 2.5f ? SOLAR_PANEL_MAX_POWER_LARGE : SOLAR_PANEL_MAX_POWER_SMALL;
}
}
}
}
private readonly Dictionary<string, float> MaxPowers = new Dictionary<string, float>();
private bool Active = false;
private float TotalPower;
public void Init(ZACommons commons, EventDriver eventDriver)
{
Active = true;
SaveActive(commons);
MaxPowers.Clear();
TotalPower = 0.0f;
eventDriver.Schedule(0.0, Run);
}
public void ConditionalInit(ZACommons commons, EventDriver eventDriver,
bool defaultActive = false)
{
var activeValue = commons.GetValue(ActiveKey);
if (activeValue != null)
{
bool active;
if (Boolean.TryParse(activeValue, out active))
{
if (active) Init(commons, eventDriver);
return;
}
}
if (defaultActive) Init(commons, eventDriver);
}
public void Run(ZACommons commons, EventDriver eventDriver)
{
if (!Active) return;
TotalPower = 0.0f;
var solarGroups = commons.GetBlockGroupsWithPrefix(MAX_POWER_GROUP_PREFIX);
foreach (var group in solarGroups)
{
var rotor = GetRotor(group);
if (rotor == null)
{
commons.Echo(string.Format("Group {0} ignored; needs exactly 1 rotor", group.Name));
continue;
}
else if (rotor.CubeGrid != commons.Me.CubeGrid)
{
continue;
}
var solarPanelDetails = new SolarPanelDetails(group);
var currentMaxPower = solarPanelDetails.MaxPowerOutput;
float maxPower;
if (!MaxPowers.TryGetValue(group.Name, out maxPower)) maxPower = -100.0f;
var minError = solarPanelDetails.DefinedPowerOutput * SOLAR_ROTOR_MIN_ERROR;
var delta = currentMaxPower - maxPower;
MaxPowers[group.Name] = currentMaxPower;
if (delta > minError || currentMaxPower < minError /* failsafe */)
{
rotor.SetValue<bool>("OnOff", true);
}
else if (delta < -minError)
{
rotor.SetValue<bool>("OnOff", true);
rotor.ApplyAction("Reverse");
}
else
{
rotor.SetValue<bool>("OnOff", false);
}
TotalPower += currentMaxPower;
}
eventDriver.Schedule(RunDelay, Run);
}
public void HandleCommand(ZACommons commons, EventDriver eventDriver,
string argument)
{
argument = argument.Trim().ToLower();
if (argument == "pause")
{
Active = false;
SaveActive(commons);
var solarGroups = commons.GetBlockGroupsWithPrefix(MAX_POWER_GROUP_PREFIX);
solarGroups.ForEach(group => {
var rotor = GetRotor(group);
if (rotor != null) rotor.SetValue<bool>("OnOff", false);
});
}
else if (argument == "resume")
{
if (!Active) Init(commons, eventDriver);
}
}
public void Display(ZACommons commons)
{
if (Active)
{
commons.Echo(string.Format("Solar Max Power: {0}", ZACommons.FormatPower(TotalPower)));
}
else
{
commons.Echo("Solar Max Power: Paused");
}
}
private IMyMotorStator GetRotor(ZACommons.BlockGroup group)
{
var rotors = ZACommons.GetBlocksOfType<IMyMotorStator>(group.Blocks);
return rotors.Count == 1 ? rotors[0] : null;
}
private void SaveActive(ZACommons commons)
{
commons.SetValue(ActiveKey, Active.ToString());
}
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
Action selfAction = null,
Action preAction = null,
Action postAction = null)
{
Ticks++;
TimeSinceStart += commons.Program.Runtime.TimeSinceLastRun;
bool runMain = false;
if (selfAction != null) selfAction();
if (preAction != null && (commons.UpdateType & ~(UpdateType.Update1|UpdateType.Update10|UpdateType.Update100|UpdateType.Once)) != 0) preAction();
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
public static string FormatPower(float value)
{
if (value >= 1.0f)
{
return string.Format("{0:F2} MW", value);
}
else if (value >= 0.001)
{
return string.Format("{0:F2} kW", value * 1000f);
}
else
{
return string.Format("{0:F2} W", value * 1000000f);
}
}
public static bool StartTimerBlockWithName(IEnumerable<IMyTerminalBlock> blocks, string name,
Func<IMyTimerBlock, bool> condition = null)
{
var timer = GetBlockWithName<IMyTimerBlock>(blocks, name);
if (timer != null && timer.Enabled && !timer.IsCountingDown &&
(condition == null || condition(timer)))
{
timer.ApplyAction("Start");
return true;
}
return false;
}
public static bool IsConnectedAnywhere(IEnumerable<IMyTerminalBlock> connectors)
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
/* BROKEN 01.102
public static bool IsConnectedAnywhere(IEnumerable<IMyTerminalBlock> blocks)
{
return IsConnectedAnywhere(GetBlocksOfType<IMyShipConnector>(blocks));
}
*/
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
