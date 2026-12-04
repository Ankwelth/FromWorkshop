// Proportional LCD scaling needed for dashboard and override margins and boot/log row gaps.
const string DefaultSettings = @"
PressureWaitSeconds=3
TransferHoldSeconds=3
OverrideConfirmSeconds=3
DoorTimeoutSeconds=30
InteriorLowOxygenPercent=90
AlarmRepeatSeconds=2
AlarmOnLowOxygen=true
AlarmOnOverride=true
ReadyLightRgb=255,255,255
CyclingLightRgb=245,185,66
FaultLightRgb=255,0,0
HeartbeatSeconds=2
StatusEventTtlSeconds=60
";

const string ManualText = @"
MUTHUR MULTI-AIRLOCK USER MANUAL

SETTINGS
Edit [SETTINGS] in this programmable block's Custom Data. Changes
take effect automatically, including during an active countdown.
Times are in seconds. The defaults are shown in the settings section.

  PressureWaitSeconds        Chamber vent wait before opening.
  TransferHoldSeconds        Pickup door hold before automatic exit.
  OverrideConfirmSeconds     Time to press Force again.
  DoorTimeoutSeconds         Maximum wait for a side to move.
  InteriorLowOxygenPercent   Room alarm threshold from 0 to 100.
  AlarmRepeatSeconds         Interval between alarm beeps.
  AlarmOnLowOxygen           Play the sound alarm for low room oxygen.
  AlarmOnOverride            Play the sound alarm for Force override.
  ReadyLightRgb              Ready color for chamber and room lights.
  CyclingLightRgb            Cycling color for chamber lights.
  FaultLightRgb              Fault or alert color for status lights.

Enter RGB values as three comma-separated integers from 0 to 255.
  HeartbeatSeconds           Interval between block discovery checks.
  StatusEventTtlSeconds      How long events stay in the FIFO.

PressureWaitSeconds and TransferHoldSeconds can be zero. Other times
must be positive. Missing keys and invalid values are restored to
their defaults.

SETUP
Put [Airlock] anywhere in the name of each door, vent, LCD, light, or
sound block you want this script to manage. Use blocks on the same
grid
as this programmable block. Use a different positive airlock
number for each chamber.

Copy the mapping after the block label into that block's Custom Data.
Use the same number for the doors, vent, and accessories of one
airlock.

  Inner door         AIRLOCK 1 INNER
  Outer door         AIRLOCK 1 OUTER
  Chamber vent      AIRLOCK 1 VENT

Each airlock needs at least one inner door and one outer door.
Other blocks are optional and their absence generates FIFO warnings.
Give all doors on the same side the same mapping and all
chamber vents the VENT mapping. The script moves each side together,
waits for every door, and switches all chamber vents together. The
script checks for changed bindings at the configured interval. The
programmable block's detailed info lists detected
airlocks and configuration problems. It also appends setup notes to
tagged blocks that don't already have them.

BUTTON COMMANDS
Inset Button Panels are optional. Anything that can run this
programmable block with a command below can trigger the airlock.
Examples include button panels, cockpit toolbars, timers, event
controllers, sensors, and other programmable blocks via TryRun.

  Cycle 1    Run one cycle. Close the open door, change the chamber
             vent mode, wait PressureWaitSeconds, then open the other
             door.
             If both doors are closed, pressurize mode cycles outward
             and depressurize mode cycles inward. With no chamber
             vent,
             Cycle opens the opposite side from the last side opened,
             defaulting outward at startup.
  Cycle 1 I  From inside the ship, pick up at the inner door and exit
             through the outer door.
  Cycle 1 O  From outside the ship, pick up at the outer door and exit
             through the inner door.
  Force 1    Press twice within OverrideConfirmSeconds to open both
             doors.
  Reset 1    Clear a held oxygen alert and recover the door interlock
             when every door on at least one side is fully closed and
             can be locked.
  Refresh    Scan for block and Custom Data changes immediately.

Three Inset Button Panels are recommended. Plain Cycle N works at
all three locations. The optional I and O suffixes tell the airlock
which side to open for pickup before it cycles to the opposite side.
In the terminal, select the Inset Button Panel and open Set Up Action.
For each slot, add this programmable block, choose Run, and enter
the argument shown below. Replace N with the airlock number.

  Button 1 (Cycle)   Use the argument for the panel location below.
  Button 2 (Reset)   Reset N
  Button 3 (Force)   Force N

  Pressurized interior   Cycle N I
  Inside the chamber     Cycle N
  Outside the airlock    Cycle N O

Directional transfers hold the pickup door open for
TransferHoldSeconds.
Press plain Cycle 1 again mid-cycle to skip the remaining timers and
finish at the original destination. The other door must still fully
close and lock before the destination opens. The chamber vent wait is
time-based. Oxygen readings don't determine when a cycle advances.

LCD LAYOUTS
To change the LCD palette, edit BG through DARKRED around line 174.
Tag the display block with [Airlock]. LCD mappings must be in the
[AIRLOCK] section of that block's Custom Data. Use one per surface.

  @0 AIRLOCK 1 STATUS
  @0 AIRLOCK 1 PANEL
  @0 AIRLOCK 1 COMPACT
  @0 AIRLOCK 1 PORTRAIT
  @0 AIRLOCK LOG

Copy the example for the layout you want. STATUS is the full generic
dashboard.
PANEL adds labels for the inset three-button display. COMPACT is a
single-row layout for wide, shallow displays. PORTRAIT is the tall
dashboard for screens such as the Automatons programmable block.
Surface numbers start at zero. Use @1 for the second surface.
On this programmable block, an @0 entry under [AIRLOCK] or [USERDATA]
reserves the main screen and suppresses the fallback splash.
An @0 entry under [USERDATA] takes priority and clears the screen
once so another script can use it.
LOG shows Last Error and the newest-first Echo events from the airlock
script. Use it on any supported display block. Set @N to the display
surface index and omit the airlock number.

Append 0, 90, 180, or 270 for a clockwise rotation. Omitting the angle
has the same effect as 0. Rotated screens use block lettering.

  @0 AIRLOCK 1 PORTRAIT 270

OPTIONAL LIGHTS AND ALARM
  Chamber light     AIRLOCK 1 LIGHT
  Room-side vent    AIRLOCK 1 INTERIOR_VENT
  Room light        AIRLOCK 1 INTERIOR_LIGHT
  Sound block       AIRLOCK 1 ALARM

The chamber light uses ReadyLightRgb when ready, CyclingLightRgb
during
a cycle, and FaultLightRgb for a fault or confirmed Force override.
The room-side vent
monitors the pressurized room beyond the inner door. The script reads
its oxygen level without changing the vent's settings.

Below InteriorLowOxygenPercent, the room lights use FaultLightRgb
and the LCD shows LOW INTERIOR OXYGEN. Confirmed Force also gives the
room lights their fault color. AlarmOnLowOxygen and AlarmOnOverride
independently enable the
sound alarm for those conditions. The lights still respond to both.
Leave the lights and sound block powered on. On the sound block,
select a short, non-looping beep. The script handles repetition.

If a room vent stops reporting during a low-oxygen alert, the alert
stays active until Reset or a valid reading at or above the threshold.
If a
working vent still reads low after Reset, the alert returns. A room
vent is optional. An unavailable reading alone won't start an alert.

PROGRAMMABLE BLOCK STATUS
Detailed Info shows how many airlocks were found, how many have an
active alarm, the last error, and recent events (newest first).
Events expire after StatusEventTtlSeconds. The queue keeps whole
entries within the Echo character budget. When a displayed
missing-component
error is fixed, the summary moves to another unresolved missing
component.

FAULT RECOVERY
For an interlock violation or confirmed Force override, close all
doors
on at least one side, then run Reset for that airlock. If the LCD
shows
CONFIGURATION ERROR, check the programmable block's detailed info.
Verify that both sides have doors with the same airlock number.
";

const string ScriptVersion = "2026.11.20.2156";
const double SplashSeconds = 6;
const double PlatformBootSeconds = 10;
const double ApplicationBootSeconds = 20;
const string INTERIOR_OXYGEN_WARNING = "LOW INTERIOR OXYGEN";
const int MAX_ECHO_CHARACTERS = 8000;
const int MAX_LAST_ERROR_CHARACTERS = 512;
const string STATUS_DIVIDER = "==============================";

const float LABEL_FONT = 2.70f;
const float LABEL_VERTICAL_OFFSET = -45f;
const float LABEL_RIGHT_MARGIN = 10f;
const float DIVIDER_WIDTH = 2f;
const float SCREEN_MARGIN = 10f;

const int IDLE = 0;
const int CLOSE_INNER = 1;
const int DEPRESSURIZE = 2;
const int OPEN_OUTER = 3;
const int CLOSE_OUTER = 4;
const int PRESSURIZE = 5;
const int OPEN_INNER = 6;
const int FAULT = 7;
const int TRANSFER_HOLD = 8;

Color BG = new Color(12, 23, 32);
Color PANEL = new Color(28, 48, 61);
Color BORDER = new Color(66, 94, 110);
Color WHITE = new Color(225, 239, 246);
Color MUTED = new Color(157, 183, 198);
Color GREEN = new Color(57, 217, 138);
Color YELLOW = new Color(245, 185, 66);
Color RED = new Color(255, 93, 101);
Color BLUE = new Color(65, 171, 225);
Color DARKRED = new Color(75, 12, 18);


class Airlock
{
 public int Number;

 public readonly DoorSide Inner = new DoorSide();
 public readonly DoorSide Outer = new DoorSide();
 public readonly List<IMyAirVent> ChamberVents = new List<IMyAirVent>();
 public IMyAirVent InteriorVent;
 public int InteriorVentCount;
 public float InteriorOxygen = -1f;
 public bool InteriorLowOxygen;
 public bool InteriorAlert { get { return OverrideActive || InteriorLowOxygen; } }
 public readonly List<IMySoundBlock> Alarms = new List<IMySoundBlock>();
 public readonly List<IMyLightingBlock> InteriorLights = new List<IMyLightingBlock>();

 public readonly List<IMyLightingBlock> Lights = new List<IMyLightingBlock>();
 public List<AirlockScreen> Screens = new List<AirlockScreen>();


 public int Phase = IDLE;
 public double Timer;

 public bool Armed;
 public double ArmTimer;

 public bool OverrideActive;
 public bool Completed;
 public bool LastOpenedOutside;
 public bool? TransferEntryInner;
 public bool FinishCycleEarly;

 public string FaultMessage = "";

 public bool Valid
 {
  get
  {
   return Inner.Doors.Count > 0 && Outer.Doors.Count > 0;
  }
 }
}

enum SideStatus { Closed, Opening, Open, Closing, PartOpen }

class DoorSide
{
 public readonly List<IMyDoor> Doors = new List<IMyDoor>();
 readonly HashSet<long> locked = new HashSet<long>();

 public bool LockSent { get { return locked.Count > 0; } }

 public SideStatus Status
 {
  get
  {
   bool allClosed = true;
   bool allOpen = true;
   bool opening = false;
   bool closing = false;
   foreach (IMyDoor door in Doors)
   {
    DoorStatus status = door.Status;
    allClosed &= status == DoorStatus.Closed;
    allOpen &= status == DoorStatus.Open;
    opening |= status == DoorStatus.Opening;
    closing |= status == DoorStatus.Closing;
   }
   if (allClosed) return SideStatus.Closed;
   if (allOpen) return SideStatus.Open;
   if (opening) return SideStatus.Opening;
   if (closing) return SideStatus.Closing;
   return SideStatus.PartOpen;
  }
 }

 public bool Enabled
 {
  get
  {
   foreach (IMyDoor door in Doors)
    if (door.Enabled) return true;
   return false;
  }
 }

 public float OpenRatio
 {
  get
  {
   float total = 0f;
   foreach (IMyDoor door in Doors)
    total += door.OpenRatio;
   return Doors.Count == 0 ? 0f : total / Doors.Count;
  }
 }

 public bool IsSameConstructAs(IMyTerminalBlock reference)
 {
  foreach (IMyDoor door in Doors)
   if (!door.IsSameConstructAs(reference)) return false;
  return true;
 }

 public bool KeepLocksFrom(DoorSide previous)
 {
  int matched = 0;
  foreach (IMyDoor door in Doors)
  {
   foreach (IMyDoor old in previous.Doors)
   {
    if (door.EntityId != old.EntityId)
     continue;
    matched++;
    if (previous.locked.Contains(door.EntityId))
     locked.Add(door.EntityId);
    break;
   }
  }
  return matched == Doors.Count && matched == previous.Doors.Count;
 }

 public void Lock(bool reissue = false)
 {
  foreach (IMyDoor door in Doors)
  {
   if ((locked.Add(door.EntityId) || reissue) && door.Enabled)
    door.Enabled = false;
  }
 }

 public void Unlock()
 {
  locked.Clear();
  foreach (IMyDoor door in Doors)
   if (!door.Enabled) door.Enabled = true;
 }

 public void OpenDoor()
 {
  foreach (IMyDoor door in Doors)
   if (door.Status != DoorStatus.Open && door.Status != DoorStatus.Opening)
    door.OpenDoor();
 }

 public void CloseDoor()
 {
  foreach (IMyDoor door in Doors)
   if (door.Status != DoorStatus.Closed)
    door.CloseDoor();
 }
}

enum LcdLayout { Status, Panel, Compact, Portrait, Log }

class AirlockScreen
{
 public IMyTextSurface Surface;
 public LcdLayout Layout;
 public int Rotation;
 public long BlockId;
 public int SurfaceIndex;
 public string LastFrame;
 public Vector2 LastSurfaceSize;
 public Vector2 LastTextureSize;
}

readonly List<string> configurationErrors = new List<string>();
readonly List<IMyTerminalBlock> taggedBlocks = new List<IMyTerminalBlock>();
readonly Dictionary<long, string> blockNames = new Dictionary<long, string>();
readonly Dictionary<long, string> blockCustomData = new Dictionary<long, string>();
double bindingCheckElapsed;
double elapsedSeconds;
string[] bootLines;
string bootFrame;
bool mainSurfaceMapped;
bool mainSurfaceReserved;
bool mainSurfaceUserReserved;
bool mainSurfaceReleased;
readonly AirlockScreen mainSurfaceFallback = new AirlockScreen();
double pressureWaitSeconds;
double transferHoldSeconds;
double overrideConfirmSeconds;
double doorTimeoutSeconds;
double interiorLowOxygenPercent;
double alarmRepeatSeconds;
bool alarmOnLowOxygen;
bool alarmOnOverride;
Color readyLightColor;
Color cyclingLightColor;
Color faultLightColor;
double heartbeatSeconds;
double statusEventTtlSeconds = 60;
string loadedSettingsData;
readonly List<StatusEvent> statusEvents = new List<StatusEvent>();
List<AirlockScreen> logScreens = new List<AirlockScreen>();
readonly System.Text.StringBuilder echoBuffer = new System.Text.StringBuilder();
string lastError = "NONE";
List<string> activeMissingHardware = new List<string>();
List<string> activeMissingAccessories = new List<string>();

class StatusEvent
{
 public string Text;
 public double Created;
}
Dictionary<long, IMySoundBlock> boundAlarms = new Dictionary<long, IMySoundBlock>();
readonly Dictionary<long, double> alarmLastPlay = new Dictionary<long, double>();

Dictionary<int, Airlock> airlocks =
 new Dictionary<int, Airlock>();

Dictionary<int, string> savedStates =
 new Dictionary<int, string>();


public Program()
{
 Runtime.UpdateFrequency =
  UpdateFrequency.Update10;

 LoadSettings();
 LoadSavedStates();
 CheckBindings(true);
 savedStates.Clear();
}

void EnsureSettings()
{
 string data = Me.CustomData;
 var lines = new List<string>(data.Split('\n'));
 for (int i = 0; i < lines.Count; i++)
 {
  if (!lines[i].Trim().Equals("[SETTINGS]", StringComparison.OrdinalIgnoreCase))
   continue;

  var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  int previousHeartbeatLine = -1;
  for (int j = i + 1; j < lines.Count; j++)
  {
   string line = lines[j].Trim();
   if (IsSectionHeader(line))
    break;
   if (line.StartsWith("#") || line.StartsWith(";"))
    continue;
   int equals = line.IndexOf('=');
   if (equals <= 0)
    continue;
   string key = line.Substring(0, equals).Trim();
   keys.Add(key);
   if (key.Equals("BindingCheckSeconds", StringComparison.OrdinalIgnoreCase))
    previousHeartbeatLine = j;
  }

  bool renamedHeartbeat = previousHeartbeatLine >= 0 && !keys.Contains("HeartbeatSeconds");
  if (renamedHeartbeat)
  {
   string previous = lines[previousHeartbeatLine];
   lines[previousHeartbeatLine] = "HeartbeatSeconds" + previous.Substring(previous.IndexOf('='));
   keys.Add("HeartbeatSeconds");
  }

  var additions = new List<string>();
  string suffix = data.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r" : "";
  foreach (string defaultLine in DefaultSettings.Trim('\r', '\n').Split('\n'))
  {
   string setting = defaultLine.Trim();
   int equals = setting.IndexOf('=');
   if (equals > 0 && !keys.Contains(setting.Substring(0, equals)))
    additions.Add(setting + suffix);
  }

  if (additions.Count > 0 || renamedHeartbeat)
  {
   lines.InsertRange(i + 1, additions);
   Me.CustomData = string.Join("\n", lines);
  }
  return;
 }

 string separator = data.Length == 0 ? "" :
  data.EndsWith("\n", StringComparison.Ordinal) ? "\n" : "\n\n";
 Me.CustomData = data + separator + "[SETTINGS]\n" +
  DefaultSettings.Trim('\r', '\n') + "\n";
}

bool IsSectionHeader(string line)
{
 return line.StartsWith("[", StringComparison.Ordinal) &&
  line.EndsWith("]", StringComparison.Ordinal);
}


void OrderProgrammableBlockSections()
{
 string data = Me.CustomData;
 string newline = data.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
 var owned = new string[3];
 var preserved = new System.Text.StringBuilder();
 bool hasUserData = false;
 int sectionStart = 0;
 int section = -1;
 for (int start = 0; start < data.Length;)
 {
  int end = data.IndexOf('\n', start);
  end = end < 0 ? data.Length : end + 1;
  string header = data.Substring(start, end - start).Trim().ToUpperInvariant();
  if (IsSectionHeader(header))
  {
   if (section < 0)
    preserved.Append(data, sectionStart, start - sectionStart);
   else
    owned[section] += data.Substring(sectionStart, start - sectionStart);
   sectionStart = start;
   section = header == "[SETTINGS]" ? 0 : header == "[AIRLOCK]" ? 1 : header == "[MANUAL]" ? 2 : -1;
   hasUserData |= header == "[USERDATA]";
  }
  start = end;
 }

 if (section < 0)
  preserved.Append(data, sectionStart, data.Length - sectionStart);
 else
  owned[section] += data.Substring(sectionStart);

 if (!string.IsNullOrEmpty(owned[1]) && !string.IsNullOrEmpty(owned[2]))
  owned[1] = owned[1].TrimEnd('\r', '\n') + newline + newline;

 if (!string.IsNullOrEmpty(owned[2]))
  owned[2] = owned[2].TrimEnd() + newline + newline;

 var ordered = new System.Text.StringBuilder();
 foreach (string body in owned)
 {
  if (string.IsNullOrEmpty(body))
   continue;
  ordered.Append(body);
  if (!body.EndsWith("\n", StringComparison.Ordinal))
   ordered.Append(newline);
 }
 ordered.Append(preserved);
 if (!hasUserData)
 {
  if (ordered.Length > 0 && ordered[ordered.Length - 1] != '\n')
   ordered.Append(newline);
  ordered.Append("[USERDATA]").Append(newline);
 }

 string updated = ordered.ToString();
 if (updated != data)
  Me.CustomData = updated;
}

void LoadSettings()
{
 string data = Me.CustomData;
 if (data == loadedSettingsData)
  return;

 EnsureSettings();
 EnsureManual();
 OrderProgrammableBlockSections();
 data = Me.CustomData;
 string[] lines = data.Split('\n');
 mainSurfaceReserved = false;
 mainSurfaceUserReserved = false;
 string displaySection = "";
 foreach (string raw in lines)
 {
  string line = raw.Trim();
  if (IsSectionHeader(line))
   displaySection = line.ToUpperInvariant();
  else if (line.StartsWith("@0", StringComparison.Ordinal) &&
   (line.Length == 2 || char.IsWhiteSpace(line[2])))
  {
   mainSurfaceReserved |= displaySection == "[AIRLOCK]";
   mainSurfaceUserReserved |= displaySection == "[USERDATA]";
  }
 }
 if (!mainSurfaceUserReserved)
  mainSurfaceReleased = false;
 var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
 var settingLines = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
 bool inSettings = false;
 for (int i = 0; i < lines.Length; i++)
 {
  string line = lines[i].Trim();
  if (IsSectionHeader(line))
  {
   if (inSettings)
    break;
   inSettings = line.Equals("[SETTINGS]", StringComparison.OrdinalIgnoreCase);
   continue;
  }

  if (!inSettings || line.StartsWith("#") || line.StartsWith(";"))
   continue;

  int equals = line.IndexOf('=');
  if (equals > 0)
  {
   string key = line.Substring(0, equals).Trim();
   values[key] = line.Substring(equals + 1).Trim();
   settingLines[key] = i;
  }
 }

 pressureWaitSeconds = ReadSetting(values, "PressureWaitSeconds", 3, 0, double.MaxValue, allowZero: true);
 transferHoldSeconds = ReadSetting(values, "TransferHoldSeconds", 3, 0, double.MaxValue, allowZero: true);
 overrideConfirmSeconds = ReadSetting(values, "OverrideConfirmSeconds", 3, 0, double.MaxValue, allowZero: false);
 doorTimeoutSeconds = ReadSetting(values, "DoorTimeoutSeconds", 30, 0, double.MaxValue, allowZero: false);
 interiorLowOxygenPercent = ReadSetting(values, "InteriorLowOxygenPercent", 90, 0, 100);
 alarmRepeatSeconds = ReadSetting(values, "AlarmRepeatSeconds", 2, 0, double.MaxValue, allowZero: false);
 alarmOnLowOxygen = ReadAlarmToggle(values, "AlarmOnLowOxygen");
 alarmOnOverride = ReadAlarmToggle(values, "AlarmOnOverride");
 readyLightColor = ReadLightColor(values, "ReadyLightRgb", Color.White);
 cyclingLightColor = ReadLightColor(values, "CyclingLightRgb", YELLOW);
 faultLightColor = ReadLightColor(values, "FaultLightRgb", Color.Red);
 heartbeatSeconds = ReadSetting(values, "HeartbeatSeconds", 2, 0, double.MaxValue, allowZero: false);
 statusEventTtlSeconds = ReadSetting(values, "StatusEventTtlSeconds", 60, 0, double.MaxValue, allowZero: false);

 bool repaired = false;
 foreach (var pair in settingLines)
 {
  string original = lines[pair.Value];
  int equals = original.IndexOf('=');
  string value = values[pair.Key];
  if (original.Substring(equals + 1).Trim() == value)
   continue;

  string suffix = original.EndsWith("\r", StringComparison.Ordinal) ? "\r" : "";
  lines[pair.Value] = original.Substring(0, equals + 1) + value + suffix;
  repaired = true;
 }

 if (repaired)
  Me.CustomData = string.Join("\n", lines);
 loadedSettingsData = Me.CustomData;
}

double ReadSetting(Dictionary<string, string> values, string key, double fallback,
 double minimum, double maximum, bool allowZero = true)
{
 string text;
 if (!values.TryGetValue(key, out text))
  return fallback;

 double value;
 if (double.TryParse(text, System.Globalization.NumberStyles.Float,
  System.Globalization.CultureInfo.InvariantCulture, out value) &&
  value >= minimum && value <= maximum && (allowZero || value != 0))
  return value;

 values[key] = fallback.ToString(System.Globalization.CultureInfo.InvariantCulture);
 RecordEvent("WRN", "Invalid setting " + key + "; restored default.");
 return fallback;
}

bool ReadAlarmToggle(Dictionary<string, string> values, string key)
{
 string text;
 if (!values.TryGetValue(key, out text))
  return true;

 bool value;
 if (bool.TryParse(text, out value))
  return value;

 values[key] = "true";
 RecordEvent("WRN", "Invalid setting " + key + "; restored default.");
 return true;
}

Color ReadLightColor(Dictionary<string, string> values, string key, Color fallback)
{
 string text;
 if (!values.TryGetValue(key, out text))
  return fallback;

 string[] components = text.Split(',');
 byte red, green, blue;
 if (components.Length == 3 &&
  byte.TryParse(components[0].Trim(), out red) &&
  byte.TryParse(components[1].Trim(), out green) &&
  byte.TryParse(components[2].Trim(), out blue))
  return new Color((int)red, (int)green, (int)blue);

 values[key] = fallback.R + "," + fallback.G + "," + fallback.B;
 RecordEvent("WRN", "Invalid setting " + key + "; restored default.");
 return fallback;
}

void EnsureManual()
{
 string data = Me.CustomData;
 string manual = ManualText.Trim('\r', '\n').Replace("\r\n", "\n");
 bool crlf = data.IndexOf("\r\n", StringComparison.Ordinal) >= 0;
 string newline = crlf ? "\r\n" : "\n";
 var lines = new List<string>(data.Split('\n'));

 for (int i = 0; i < lines.Count; i++)
 {
  if (!lines[i].Trim().Equals("[MANUAL]", StringComparison.OrdinalIgnoreCase))
   continue;

  int end = i + 1;
  while (end < lines.Count && !IsSectionHeader(lines[end].Trim()))
   end++;

  int bodyEnd = end;
  while (bodyEnd > i + 1 && string.IsNullOrWhiteSpace(lines[bodyEnd - 1]))
   bodyEnd--;

  var current = new System.Text.StringBuilder();
  for (int j = i + 1; j < bodyEnd; j++)
  {
   if (j > i + 1)
    current.Append('\n');
   current.Append(lines[j].TrimEnd('\r'));
  }

  if (current.ToString() == manual)
   return;

  bool atEnd = bodyEnd == lines.Count;
  lines.RemoveRange(i + 1, bodyEnd - i - 1);
  var replacement = new List<string>(manual.Split('\n'));
  if (crlf)
  {
   if (i == lines.Count - 1 && !lines[i].EndsWith("\r", StringComparison.Ordinal))
    lines[i] += "\r";
   for (int j = 0; j < replacement.Count; j++)
    replacement[j] += "\r";
  }

  if (atEnd)
   replacement.Add("");
  lines.InsertRange(i + 1, replacement);
  Me.CustomData = string.Join("\n", lines);
  return;
 }

 string separator = data.Length == 0 ? "" :
  data.EndsWith("\n", StringComparison.Ordinal) ? newline : newline + newline;
 Me.CustomData = data + separator + "[MANUAL]" + newline +
  manual.Replace("\n", newline) + newline;
}

public void Save()
{
 var sb = new System.Text.StringBuilder();

 foreach (var pair in airlocks)
 {
  Airlock a = pair.Value;

  string state = a.OverrideActive ?
   "O" : a.Phase == FAULT ? "F" :
   a.Phase == IDLE ? "0" : "R";

  sb.Append(a.Number);
  sb.Append(':');
  sb.Append(state);
  sb.Append(';');
 }

 Storage = sb.ToString();
}

void LoadSavedStates()
{
 savedStates.Clear();

 if (string.IsNullOrWhiteSpace(Storage))
  return;

 string[] entries = Storage.Split(';');

 foreach (string entry in entries)
 {
  string[] parts = entry.Split(':');

  if (parts.Length != 2)
   continue;

  int number;

  if (!int.TryParse(parts[0], out number))
   continue;

  if (number < 1)
   continue;

  savedStates[number] = parts[1];
 }
}


public void Main(string argument, UpdateType source)
{
 double dt =
  Runtime.TimeSinceLastRun.TotalSeconds;

 dt = Math.Max(0, Math.Min(1, dt));

 bool command =
  (source & (UpdateType.Terminal |
    UpdateType.Trigger |
    UpdateType.Script)) != 0;

 bool refresh = command && string.Equals(
  (argument ?? "").Trim(), "Refresh", StringComparison.OrdinalIgnoreCase);
 bindingCheckElapsed += dt;
 elapsedSeconds += dt;
 LoadSettings();
 if (refresh || bindingCheckElapsed >= heartbeatSeconds)
  CheckBindings(refresh);

 if (command)
  ProcessCommand(argument);

 UpdateBootDisplay();
 foreach (var pair in airlocks)
 {
  Airlock a = pair.Value;

  if (!a.Valid)
  {
   UpdateOutputs(a);
   continue;
  }

  if (!a.Inner.IsSameConstructAs(Me) ||
   !a.Outer.IsSameConstructAs(Me))
  {
   SetFault(a, "HARDWARE CHANGED");
   UpdateOutputs(a);
   continue;
  }

  if (a.Armed)
  {
   a.ArmTimer += dt;

   if (a.ArmTimer >= overrideConfirmSeconds)
   {
    a.Armed = false;
    a.ArmTimer = 0;
   }
  }

  if (!a.OverrideActive && !a.Armed)
  {
   if (a.Phase != IDLE &&
    a.Phase != FAULT)
   {
    ProcessCycle(a, dt);
   }

   if (a.Phase == IDLE)
    CheckIdleSafety(a);
  }

  UpdateOutputs(a);
 }

 WriteEchoReport();
 UpdateLogScreens();
 UpdateMainSurfaceFallback();
}


void BindBlock(IMyTerminalBlock block)
{
 var provider = block as IMyTextSurfaceProvider;
 var panel = block as IMyTextPanel;
 var boundSurfaces = new HashSet<int>();
 bool hardwareBound = false;

 string section = "";
 foreach (string line in block.CustomData.Split('\n'))
 {
  string trimmed = line.Trim();
  if (IsSectionHeader(trimmed))
  {
   section = trimmed;
   continue;
  }
  if (section.Equals("[USERDATA]", StringComparison.OrdinalIgnoreCase))
   continue;
  string[] parts = line.Trim().Split(
   new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
  if (parts.Length == 0)
   continue;

  bool display = parts[0].StartsWith("@", StringComparison.Ordinal);
  if (display && !section.Equals("[AIRLOCK]", StringComparison.OrdinalIgnoreCase))
   continue;
  int tagIndex = display ? 1 : 0;
  if (parts.Length <= tagIndex ||
   !parts[tagIndex].Equals("AIRLOCK", StringComparison.OrdinalIgnoreCase))
   continue;

  bool log = display && parts.Length > 2 &&
   parts[2].Equals("LOG", StringComparison.OrdinalIgnoreCase);
  int number = 0;
  if (log ? parts.Length > 4 :
   (parts.Length != tagIndex + 3 && !(display && parts.Length == tagIndex + 4)) ||
   !int.TryParse(parts[tagIndex + 1], out number) || number < 1)
  {
   ReportBindingError(block, line);
   continue;
  }

  string role = log ? "LOG" : parts[tagIndex + 2].ToUpperInvariant();
  if (display)
  {
   int index;
   int rotation = 0;
   int rotationIndex = log ? 3 : tagIndex + 3;
   if ((parts.Length > rotationIndex &&
     (!int.TryParse(parts[rotationIndex], out rotation) ||
     rotation < 0 || rotation > 270 || rotation % 90 != 0)) ||
    (!log && role != "PANEL" && role != "STATUS" && role != "COMPACT" && role != "PORTRAIT") ||
    !int.TryParse(parts[0].Substring(1), out index) || index < 0)
   {
    ReportBindingError(block, line);
    continue;
   }

   IMyTextSurface surface = null;
   if (panel != null && index == 0)
    surface = panel;
   else if (provider != null && index < provider.SurfaceCount)
    surface = provider.GetSurface(index);

   if (surface == null || !boundSurfaces.Add(index))
   {
    ReportBindingError(block, line);
    continue;
   }

   var screen = new AirlockScreen
   {
    Surface = surface,
    Layout = log ? LcdLayout.Log : role == "PANEL" ? LcdLayout.Panel :
     role == "COMPACT" ? LcdLayout.Compact :
     role == "PORTRAIT" ? LcdLayout.Portrait : LcdLayout.Status,
    Rotation = rotation,
    BlockId = block.EntityId,
    SurfaceIndex = index
   };
   if (block.EntityId == Me.EntityId && index == 0)
    mainSurfaceMapped = true;
   if (log)
    logScreens.Add(screen);
   else
    GetOrCreate(number).Screens.Add(screen);
   continue;
  }

  var door = block as IMyDoor;
  var vent = block as IMyAirVent;
  var light = block as IMyLightingBlock;
  var alarm = block as IMySoundBlock;
  bool validRole = ((role == "VENT" || role == "INTERIOR_VENT") && vent != null) ||
   ((role == "LIGHT" || role == "INTERIOR_LIGHT") && light != null) ||
   (role == "ALARM" && alarm != null) ||
   ((role == "INNER" || role == "OUTER") && door != null);
  if (hardwareBound || !validRole)
  {
   ReportBindingError(block, line);
   continue;
  }

  hardwareBound = true;
  Airlock airlock = GetOrCreate(number);
  switch (role)
  {
   case "INNER":
    airlock.Inner.Doors.Add(door);
    break;
   case "OUTER":
    airlock.Outer.Doors.Add(door);
    break;
   case "VENT":
    airlock.ChamberVents.Add(vent);
    break;
   case "LIGHT":
    airlock.Lights.Add(light);
    break;
   case "INTERIOR_VENT":
    airlock.InteriorVent = vent;
    airlock.InteriorVentCount++;
    break;
   case "INTERIOR_LIGHT":
    airlock.InteriorLights.Add(light);
    break;
   case "ALARM":
    airlock.Alarms.Add(alarm);
    boundAlarms[block.EntityId] = alarm;
    break;
  }
 }
}

void RecordEvent(string category, string message)
{
 if (category == "ERR")
  lastError = message;

 string text = "[" + category + "] " + message;
 for (int i = statusEvents.Count - 1; i >= 0; i--)
 {
  StatusEvent entry = statusEvents[i];
  if (elapsedSeconds - entry.Created >= statusEventTtlSeconds)
   statusEvents.RemoveAt(i);
  else if (entry.Text == text)
   return;
 }

 statusEvents.Insert(0, new StatusEvent { Text = text, Created = elapsedSeconds });
}

void UpdateBootDisplay()
{
 double applicationTime = elapsedSeconds - SplashSeconds - PlatformBootSeconds;
 if (applicationTime >= ApplicationBootSeconds)
 {
  bootLines = null;
  bootFrame = null;
  return;
 }

 if (elapsedSeconds < SplashSeconds)
 {
  bootLines = new[] { "MUTHUR / Multi-Airlock", "Application " + ScriptVersion };
  bootFrame = "BOOT|SPLASH";
  return;
 }

 int phase;
 string heading;
 string[] checks;
 if (applicationTime < 0)
 {
  phase = (int)((elapsedSeconds - SplashSeconds) / 2);
  heading = "MUTHUR PLATFORM BOOT";
  checks = new[]
  {
   "[ .. ] Initializing kernel",
   "[ .. ] Preparing memory and device bus",
   "[ OK ] Programmable block online",
   "[ OK ] Update heartbeat running",
   "[ OK ] Custom Data loaded"
  };
 }
 else
 {
  phase = (int)(applicationTime / 3);
  heading = "MULTI-AIRLOCK APPLICATION BOOT";
  int valid = 0, lights = 0, vents = 0, displays = 0;
  foreach (Airlock airlock in airlocks.Values)
  {
   if (airlock.Valid) valid++;
   lights += airlock.Lights.Count + airlock.InteriorLights.Count;
   vents += airlock.ChamberVents.Count;
   displays += airlock.Screens.Count;
  }

  bool doorsValid = valid > 0 && valid == airlocks.Count;
  int errors = configurationErrors.Count;
  checks = new[]
  {
   "[ .. ] Verifying airlock parameters",
   "[ OK ] Airlocks discovered: " + airlocks.Count,
   (doorsValid ? "[ OK ] " : "[ERR] ") +
    "Door configuration: " + valid + "/" + airlocks.Count + " valid",
   "[ OK ] Chamber vents found: " + vents,
   "[ OK ] Indicator lights found: " + lights,
   errors == 0 ? "[ OK ] LCD surfaces bound: " + displays : "[ERR] Block bindings: " + errors,
   doorsValid && errors == 0 ? "[ OK ] SYSTEM READY" : "[ERR] CHECK CONFIGURATION"
  };
 }

 var lines = new List<string> { heading, "Multi-Airlock " + ScriptVersion };
 for (int i = 0; i < checks.Length && i <= phase; i++)
  lines.Add(checks[i]);

 bootLines = lines.ToArray();
 bootFrame = "BOOT|" + string.Join("|", bootLines);
}

void WriteEchoReport()
{
 echoBuffer.Clear();
 for (int i = statusEvents.Count - 1; i >= 0; i--)
  if (elapsedSeconds - statusEvents[i].Created >= statusEventTtlSeconds)
   statusEvents.RemoveAt(i);

 if (bootLines != null)
 {
  foreach (string line in bootLines)
   echoBuffer.AppendLine(line);
  echoBuffer.Append("LAST ERROR: ").Append(lastError, 0, Math.Min(lastError.Length, 512));
  Echo(echoBuffer.ToString());
  return;
 }

 echoBuffer.AppendLine("MUTHUR MULTI-AIRLOCK STATUS");
 echoBuffer.AppendLine(STATUS_DIVIDER);
 int activeAlarms = 0;
 foreach (Airlock airlock in airlocks.Values)
 {
  if (ShouldSoundAlarm(airlock))
   activeAlarms++;
 }

 echoBuffer.AppendLine("Airlocks found: " + airlocks.Count);
 echoBuffer.AppendLine("Active alarms: " + activeAlarms);
 echoBuffer.AppendLine("LAST ERROR: " +
  lastError.Substring(0, Math.Min(lastError.Length, MAX_LAST_ERROR_CHARACTERS)));
 echoBuffer.AppendLine(STATUS_DIVIDER);

 for (int i = 0; i < statusEvents.Count; i++)
 {
  string text = statusEvents[i].Text;
  if (text.Length + 2 > MAX_ECHO_CHARACTERS - echoBuffer.Length)
  {
   statusEvents.RemoveRange(i, statusEvents.Count - i);
   break;
  }

  echoBuffer.AppendLine(text);
 }
 if (statusEvents.Count == 0)
  echoBuffer.AppendLine("No recent events.");

 Echo(echoBuffer.ToString());
}

void ReportBindingError(IMyTerminalBlock block, string line)
{
 string message = "LCD/block binding: " + block.CustomName + " | " + line.Trim();
 if (!configurationErrors.Contains(message))
  configurationErrors.Add(message);
}

Airlock GetOrCreate(int number)
{
 Airlock a;

 if (!airlocks.TryGetValue(number, out a))
 {
  a = new Airlock();
  a.Number = number;
  airlocks[number] = a;
 }

 return a;
}


void CheckBindings(bool force)
{
 bindingCheckElapsed = 0;
 taggedBlocks.Clear();
 GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(
  taggedBlocks, b => b.IsSameConstructAs(Me) &&
   b.CustomName.IndexOf("[Airlock]", StringComparison.OrdinalIgnoreCase) >= 0);

 bool changed = force || taggedBlocks.Count != blockNames.Count;
 foreach (IMyTerminalBlock block in taggedBlocks)
 {
  string name;
  string data;
  if (!blockNames.TryGetValue(block.EntityId, out name) ||
   name != block.CustomName ||
   !blockCustomData.TryGetValue(block.EntityId, out data) ||
   data != block.CustomData)
  {
   changed = true;
   break;
  }
 }

 if (!changed)
  return;

 blockNames.Clear();
 blockCustomData.Clear();
 foreach (IMyTerminalBlock block in taggedBlocks)
 {
  AppendBindingHelp(block);
  if (block.EntityId == Me.EntityId)
   OrderProgrammableBlockSections();
  blockNames[block.EntityId] = block.CustomName;
  blockCustomData[block.EntityId] = block.CustomData;
 }

 DiscoverAirlocks(force);
 RecordEvent("INFO", "Bindings scanned: " + airlocks.Count +
  " airlocks, " + taggedBlocks.Count + " tagged blocks.");
 foreach (string error in configurationErrors)
  RecordEvent("ERR", error);
}

void AppendBindingHelp(IMyTerminalBlock block)
{
 const string header = "# MUTHUR Airlock setup";
 const string unitSection = "[AIRLOCK]";
 const string displayHeader = "# MUTHUR Airlock mappings and LCD layouts";
 const string ventHeader = "# MUTHUR Airlock vent roles";
 const string lightHeader = "# MUTHUR Airlock light roles";
 const string alarmHeader = "# MUTHUR Airlock alarm sound selection";
 bool isDoor = block is IMyDoor;
 bool isVent = block is IMyAirVent;
 bool isLight = block is IMyLightingBlock;
 bool isAlarm = block is IMySoundBlock;
 var provider = block as IMyTextSurfaceProvider;
 bool hasDisplay = block is IMyTextPanel ||
  (provider != null && provider.SurfaceCount > 0);
 if (!isDoor && !isVent && !isLight && !isAlarm && !hasDisplay)
  return;

 string data = block.CustomData;
 bool addSetup = isDoor;
 bool addDisplaySetup = hasDisplay;
 bool addVentSetup = isVent;
 bool addLightSetup = isLight;
 bool addAlarmSetup = isAlarm;
 bool inUnitSection = false;
 foreach (string line in data.Split('\n'))
 {
  string trimmed = line.Trim();
  if (IsSectionHeader(trimmed))
   inUnitSection = trimmed.Equals(unitSection, StringComparison.OrdinalIgnoreCase);
  if (!inUnitSection)
   continue;
  if (trimmed.Equals(header, StringComparison.OrdinalIgnoreCase))
   addSetup = false;
  if (trimmed.Equals(displayHeader, StringComparison.OrdinalIgnoreCase))
   addDisplaySetup = false;
  if (trimmed.Equals(ventHeader, StringComparison.OrdinalIgnoreCase))
   addVentSetup = false;
  if (trimmed.Equals(lightHeader, StringComparison.OrdinalIgnoreCase))
   addLightSetup = false;
  if (trimmed.Equals(alarmHeader, StringComparison.OrdinalIgnoreCase))
   addAlarmSetup = false;
 }

 if (!addSetup && !addDisplaySetup && !addVentSetup && !addLightSetup && !addAlarmSetup)
  return;

 var help = new System.Text.StringBuilder();
 if (data.Length > 0)
 {
  if (!data.EndsWith("\n", StringComparison.Ordinal))
   help.AppendLine();
  help.AppendLine();
 }

 if (addSetup)
  help.AppendLine(header);
 if (addSetup && isDoor)
 {
  help.AppendLine("# Add one uncommented line for this door:");
  help.AppendLine("# AIRLOCK 1 INNER");
  help.AppendLine("# AIRLOCK 1 OUTER");
  help.AppendLine("# Replace 1 with the airlock number and choose the door's role.");
  help.AppendLine("# Doors on the same side can share the same mapping.");
 }

 if (addDisplaySetup)
 {
  if (addSetup)
   help.AppendLine();
  help.AppendLine(displayHeader);
  help.AppendLine("Uncomment one mapping per screen from the examples.");
  help.AppendLine();
  help.AppendLine("#@0 AIRLOCK 1 STATUS");
  help.AppendLine("#@0 AIRLOCK 1 PANEL");
  help.AppendLine("#@0 AIRLOCK 1 COMPACT");
  help.AppendLine("#@0 AIRLOCK 1 PORTRAIT");
  help.AppendLine("#@0 AIRLOCK LOG");
  if (provider != null && provider.SurfaceCount > 1)
   help.AppendLine("#@1 AIRLOCK LOG");
  help.AppendLine();
  help.AppendLine("# LOG: Last Error and recent programmable block events.");
  help.AppendLine("# STATUS: full-screen dashboard for a generic LCD.");
  help.AppendLine("# PANEL: dashboard with labels for the inset three-button panel.");
  help.AppendLine("# COMPACT: one row for doors and oxygen or the top-priority error.");
  help.AppendLine("# PORTRAIT: stacked layout for tall LCDs, e.g. Automatons main screen.");
  help.AppendLine("# Surface numbers start at zero. Use @1 for a second screen.");
  help.AppendLine("# Optional clockwise rotation: 0, 90, 180, or 270.");
  help.AppendLine();
  help.AppendLine("Example: @0 AIRLOCK 1 PORTRAIT 270");
 }

 if (addVentSetup)
 {
  if (addSetup || addDisplaySetup)
   help.AppendLine();
  help.AppendLine(ventHeader);
  help.AppendLine("# Add one uncommented line based on where this vent is located:");
  help.AppendLine("# Inside the airlock chamber, between the doors: AIRLOCK 1 VENT");
  help.AppendLine("# Pressurized room past the inner door: AIRLOCK 1 INTERIOR_VENT");
  help.AppendLine("# Chamber vents cycle together. The room vent is monitored only.");
  help.AppendLine("# Replace 1 with the number used by the INNER and OUTER doors.");
 }

 if (addLightSetup)
 {
  if (addSetup || addDisplaySetup || addVentSetup)
   help.AppendLine();
  help.AppendLine(lightHeader);
  help.AppendLine("# Add one uncommented line based on where this light is located:");
  help.AppendLine("# Inside the airlock chamber, between the doors: AIRLOCK 1 LIGHT");
  help.AppendLine("# Pressurized room past the inner door: AIRLOCK 1 INTERIOR_LIGHT");
  help.AppendLine("# Use the same airlock number. You can assign multiple room lights.");
 }

 if (addAlarmSetup)
 {
  if (addSetup || addDisplaySetup || addVentSetup || addLightSetup)
   help.AppendLine();
  help.AppendLine(alarmHeader);
  help.AppendLine("# Add this uncommented line: AIRLOCK 1 ALARM");
  help.AppendLine("# Use the same airlock number as the doors and vent.");
  help.AppendLine("# Power on the sound block and select a short, non-looping beep.");
  help.AppendLine("# The script repeats it during Force override or low room oxygen.");
 }

 {
  string newline = data.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
  string note = help.ToString().Trim('\r', '\n').Replace("\r\n", "\n");
  var lines = new List<string>(data.Split('\n'));
  for (int i = 0; i < lines.Count; i++)
  {
   if (!lines[i].Trim().Equals(unitSection, StringComparison.OrdinalIgnoreCase))
    continue;

   string suffix = newline == "\r\n" ? "\r" : "";
   if (i == lines.Count - 1 && suffix.Length > 0)
    lines[i] += suffix;
   lines.Insert(i + 1, note.Replace("\n", newline) + suffix);
   block.CustomData = string.Join("\n", lines);
   return;
  }

  string separator = data.Length == 0 ? "" :
   data.EndsWith("\n", StringComparison.Ordinal) ? newline : newline + newline;
  block.CustomData = data + separator + unitSection + newline +
   note.Replace("\n", newline) + newline;
 }
}

void DiscoverAirlocks(bool forceRedraw)
{
 Dictionary<int, Airlock> previous = airlocks;
 List<AirlockScreen> previousLogs = logScreens;
 logScreens = new List<AirlockScreen>();
 airlocks = new Dictionary<int, Airlock>();
 Dictionary<long, IMySoundBlock> previousAlarms = boundAlarms;
 boundAlarms = new Dictionary<long, IMySoundBlock>();
 configurationErrors.Clear();
 var missingHardware = new List<string>();
 var missingAccessories = new List<string>();

 mainSurfaceMapped = false;
 mainSurfaceFallback.LastFrame = null;
 foreach (IMyTerminalBlock block in taggedBlocks)
  BindBlock(block);

 if (!forceRedraw)
  RestoreFrameCache(logScreens, previousLogs);

 foreach (var pair in previousAlarms)
 {
  if (!boundAlarms.ContainsKey(pair.Key))
   StopAlarm(pair.Value);
 }

 foreach (var pair in airlocks)
 {
  Airlock a = pair.Value;

  Airlock old;

  if (previous.TryGetValue(
   a.Number, out old))
  {
   bool sameInner = a.Inner.KeepLocksFrom(old.Inner);
   bool sameOuter = a.Outer.KeepLocksFrom(old.Outer);
   a.Phase = old.Phase;
   a.Timer = old.Timer;
   a.Armed = old.Armed;
   a.ArmTimer = old.ArmTimer;
   a.OverrideActive = old.OverrideActive;
   a.Completed = old.Completed;
   a.LastOpenedOutside = old.LastOpenedOutside;
   a.InteriorLowOxygen = old.InteriorLowOxygen;
   a.TransferEntryInner = old.TransferEntryInner;
   a.FinishCycleEarly = old.FinishCycleEarly;
   a.FaultMessage = old.FaultMessage;

   if (!sameInner || !sameOuter ||
    old.Valid != a.Valid)
   {
    a.Armed = false;
    a.ArmTimer = 0;
    if (old.OverrideActive || (old.Phase != IDLE && old.Phase != FAULT))
    {
     a.OverrideActive = false;
     SetFault(a, "HARDWARE CHANGED");
    }
    else if (!old.Valid && old.FaultMessage != "HARDWARE CHANGED")
    {
     a.Phase = IDLE;
     a.FaultMessage = "";
    }
   }

   if (!forceRedraw)
    RestoreFrameCache(a.Screens, old.Screens);
  }
  else
  {
   string state;

   if (savedStates.TryGetValue(
    a.Number, out state))
   {
    if (state == "O")
    {
     a.OverrideActive = true;
     a.Phase = FAULT;
     a.FaultMessage =
      "OVERRIDE ACTIVATED";
    }
    else if (state == "F" ||
      state == "R")
    {
     a.Phase = FAULT;
     SetFault(a, "RESET AFTER RESTART");
    }
   }
  }

  if (!a.Valid)
  {
   List<string> missing = MissingHardware(a);
   if (a.FaultMessage != "HARDWARE CHANGED")
    SetFault(a, missing[0], report: false);

   foreach (string component in missing)
    missingHardware.Add("Airlock " + a.Number + " " + component);
  }
  CollectMissingAccessories(a, missingAccessories);
 }

 foreach (string warning in missingAccessories)
  if (!activeMissingAccessories.Contains(warning))
   RecordEvent("WRN", warning);
 activeMissingAccessories = missingAccessories;
 UpdateMissingHardwareErrors(missingHardware);
}

void UpdateMissingHardwareErrors(List<string> current)
{
 bool lastErrorResolved = activeMissingHardware.Contains(lastError) && !current.Contains(lastError);
 string previousLastError = lastError;
 foreach (string error in current)
 {
  if (!activeMissingHardware.Contains(error))
   RecordEvent("ERR", error);
 }

 if (lastErrorResolved && lastError == previousLastError)
  lastError = current.Count > 0 ? current[current.Count - 1] : "NONE";

 activeMissingHardware = current;
}

List<string> MissingHardware(Airlock a)
{
 var missing = new List<string>();
 if (a.Inner.Doors.Count == 0)
  missing.Add("MISSING INNER DOOR");
 if (a.Outer.Doors.Count == 0)
  missing.Add("MISSING OUTER DOOR");
 return missing;
}

void CollectMissingAccessories(Airlock a, List<string> warnings)
{
 string prefix = "Airlock " + a.Number + " missing ";
 if (a.ChamberVents.Count == 0) warnings.Add(prefix + "chamber vent");
 if (a.Screens.Count == 0) warnings.Add(prefix + "LCD");
 if (a.Lights.Count == 0) warnings.Add(prefix + "chamber light");
 if (a.InteriorVentCount == 0) warnings.Add(prefix + "room vent");
 if (a.InteriorLights.Count == 0) warnings.Add(prefix + "room light");
 if (a.Alarms.Count == 0) warnings.Add(prefix + "sound block");
}

void RestoreFrameCache(List<AirlockScreen> current, List<AirlockScreen> previous)
{
 foreach (AirlockScreen screen in current)
 {
  foreach (AirlockScreen old in previous)
  {
   if (screen.BlockId != old.BlockId || screen.SurfaceIndex != old.SurfaceIndex ||
    screen.Layout != old.Layout || screen.Rotation != old.Rotation)
    continue;

   screen.LastFrame = old.LastFrame;
   screen.LastSurfaceSize = old.LastSurfaceSize;
   screen.LastTextureSize = old.LastTextureSize;
   break;
  }
 }
}



void ProcessCommand(string argument)
{
 if (string.IsNullOrWhiteSpace(argument))
  return;

 string[] parts = argument.Trim().Split(
  new char[] { ' ', '\t' },
  StringSplitOptions.RemoveEmptyEntries);

 if (parts.Length < 2 || parts.Length > 3)
  return;

 string action = parts[0].ToUpperInvariant();
 string side = parts.Length == 3 ? parts[2].ToUpperInvariant() : "";
 if (parts.Length == 3 && (action != "CYCLE" || (side != "I" && side != "O")))
  return;

 int number;

 if (!int.TryParse(parts[1], out number))
  return;

 Airlock a;

 if (!airlocks.TryGetValue(number, out a))
  return;

 if (action != "RESET" && (!a.Valid ||
  !a.Inner.IsSameConstructAs(Me) || !a.Outer.IsSameConstructAs(Me)))
  return;

 if (action == "CYCLE")
 {
  if (a.Phase == IDLE &&
   !a.Armed &&
   !a.OverrideActive)
  {
   if (side.Length == 0)
    StartCycle(a);
   else
    StartTransfer(a, side == "I");

   if (a.Phase != FAULT)
    RecordEvent("INFO", "Airlock " + a.Number + " started " +
     (side.Length == 0 ? "a cycle." : "a directional transfer (" + side + ")."));
  }
  else if (side.Length == 0 && !a.Armed && !a.OverrideActive && a.Phase != FAULT)
  {
   if (!a.FinishCycleEarly)
    RecordEvent("INFO", "Airlock " + a.Number + " skipped remaining waits.");
   a.FinishCycleEarly = true;
  }
 }
 else if (action == "RESET")
 {
  if (!a.Armed)
  {
   RecordEvent("INFO", "Airlock " + a.Number + " reset requested.");
   ResetController(a);
  }
 }
 else if (action == "FORCE")
 {
  HandleOverride(a);
 }
}


void HandleOverride(Airlock a)
{
 if (a.OverrideActive)
  return;

 if (!a.Armed)
 {
  a.Armed = true;
  a.ArmTimer = 0;
  return;
 }

 a.Armed = false;
 a.ArmTimer = 0;
 a.OverrideActive = true;

 a.Phase = FAULT;
 a.FaultMessage = "OVERRIDE ACTIVATED";
 RecordEvent("WRN", "Airlock " + a.Number + " Force override activated.");
 a.TransferEntryInner = null;
 a.FinishCycleEarly = false;
 a.Timer = 0;
 a.Completed = false;

 a.Inner.Unlock();
 a.Outer.Unlock();

 a.Inner.OpenDoor();
 a.Outer.OpenDoor();
}


bool IsClosed(DoorSide d)
{
 return d.Status == SideStatus.Closed;
}

bool CheckInterlock(Airlock a, int requiredClosed = 1, DoorSide staysLocked = null)
{
 int closed = (IsClosed(a.Inner) ? 1 : 0) + (IsClosed(a.Outer) ? 1 : 0);
 bool bothUnlocked = (a.Inner.LockSent || a.Outer.LockSent) &&
  a.Inner.Enabled && a.Outer.Enabled;
 if (closed >= requiredClosed && !bothUnlocked &&
  (staysLocked == null || !staysLocked.Enabled))
  return true;

 SetFault(a, "INTERLOCK VIOLATION");
 return false;
}

bool WaitForDoor(Airlock a, DoorSide door, SideStatus target)
{
 if (door.Status == target)
  return true;

 if (a.Timer > doorTimeoutSeconds)
  SetFault(a, "INTERLOCK VIOLATION");

 return false;
}


void SetChamberVentMode(Airlock a, bool depressurize)
{
 foreach (IMyAirVent vent in a.ChamberVents)
 {
  if (!vent.IsSameConstructAs(Me))
   continue;
  if (vent.Depressurize != depressurize)
   vent.Depressurize = depressurize;
  if (!vent.Enabled)
   vent.Enabled = true;
 }
}

bool AllChamberVentsDepressurize(Airlock a)
{
 bool hasVent = false;
 foreach (IMyAirVent vent in a.ChamberVents)
 {
  if (!vent.IsSameConstructAs(Me))
   continue;
  hasVent = true;
  if (!vent.Depressurize)
   return false;
 }
 return hasVent || a.LastOpenedOutside;
}

string ChamberVentStatus(Airlock a)
{
 if (a.ChamberVents.Count == 0)
  return "VENT: OFFLINE";

 bool depressurize = a.ChamberVents[0].Depressurize;
 foreach (IMyAirVent vent in a.ChamberVents)
  if (vent.Depressurize != depressurize) return "VENT: MIXED";

 return depressurize ? "VENT: DEPRESSURIZE" : "VENT: PRESSURIZE";
}

void StartCycle(Airlock a)
{
 bool goOutside = !IsClosed(a.Inner) ||
  (IsClosed(a.Outer) && !AllChamberVentsDepressurize(a));
 BeginCycle(a, goOutside);
}

void StartTransfer(Airlock a, bool entryInner)
{
 if (!CheckInterlock(a))
  return;

 a.TransferEntryInner = entryInner;
 DoorSide entry = entryInner ? a.Inner : a.Outer;
 DoorSide other = entryInner ? a.Outer : a.Inner;
 if (IsClosed(entry))
 {
  BeginCycle(a, !entryInner);
  return;
 }

 other.Lock();
 if (!CheckInterlock(a, staysLocked: other))
  return;

 entry.Unlock();
 a.Timer = 0;
 a.Completed = false;
 if (entry.Status == SideStatus.Open)
 {
  a.Phase = TRANSFER_HOLD;
  return;
 }

 entry.OpenDoor();
 a.Phase = entryInner ? OPEN_INNER : OPEN_OUTER;
}

void BeginCycle(Airlock a, bool goOutside)
{
 if (!CheckInterlock(a))
  return;

 a.Timer = 0;
 a.Completed = false;

 DoorSide departure = goOutside ? a.Inner : a.Outer;
 DoorSide destination = goOutside ? a.Outer : a.Inner;

 destination.Lock();
 if (!CheckInterlock(a, staysLocked: destination))
  return;

 if (!IsClosed(departure))
 {
  departure.Unlock();
  departure.CloseDoor();
 }
 a.Phase = goOutside ? CLOSE_INNER : CLOSE_OUTER;
}


void BeginTransferExit(Airlock a)
{
 bool entryInner = a.TransferEntryInner.Value;
 a.TransferEntryInner = null;
 BeginCycle(a, entryInner);
}

void ProcessCycle(Airlock a, double dt)
{
 a.Timer += dt;
 if (!CheckInterlock(a))
  return;

 if (a.Phase == TRANSFER_HOLD)
 {
  if (a.FinishCycleEarly || a.Timer >= transferHoldSeconds)
   BeginTransferExit(a);
  return;
 }

 bool goOutside = a.Phase == CLOSE_INNER ||
  a.Phase == DEPRESSURIZE || a.Phase == OPEN_OUTER;
 DoorSide departure = goOutside ? a.Inner : a.Outer;
 DoorSide destination = goOutside ? a.Outer : a.Inner;

 switch (a.Phase)
 {
  case CLOSE_INNER:
  case CLOSE_OUTER:
   if (!WaitForDoor(a, departure, SideStatus.Closed))
    return;

   departure.Lock();
   SetChamberVentMode(a, goOutside);
   a.Timer = 0;
   a.Phase = goOutside ? DEPRESSURIZE : PRESSURIZE;
   if (a.FinishCycleEarly)
    goto case PRESSURIZE;
   break;

  case DEPRESSURIZE:
  case PRESSURIZE:
   SetChamberVentMode(a, goOutside);

   if ((!a.FinishCycleEarly && a.Timer < pressureWaitSeconds) ||
    !CheckInterlock(a, 2, departure))
    return;

   if (a.FinishCycleEarly && a.TransferEntryInner.HasValue)
   {
    BeginTransferExit(a);
    return;
   }

   a.Timer = 0;
   destination.Unlock();
   destination.OpenDoor();
   a.Phase = goOutside ? OPEN_OUTER : OPEN_INNER;
   break;

  case OPEN_OUTER:
  case OPEN_INNER:
   if (a.FinishCycleEarly && a.TransferEntryInner.HasValue)
   {
    BeginTransferExit(a);
    return;
   }

   if (!WaitForDoor(a, destination, SideStatus.Open))
    return;

   a.Timer = 0;
   a.LastOpenedOutside = goOutside;
   if (a.TransferEntryInner.HasValue)
    a.Phase = TRANSFER_HOLD;
   else
   {
    a.Phase = IDLE;
    a.Completed = true;
    RecordEvent("INFO", "Airlock " + a.Number + " cycle complete.");
    a.FinishCycleEarly = false;
   }
   break;
 }
}


void CheckIdleSafety(Airlock a)
{
 if (!CheckInterlock(a))
  return;

 if (a.Inner.Status == SideStatus.Open)
  a.LastOpenedOutside = false;
 else if (a.Outer.Status == SideStatus.Open)
  a.LastOpenedOutside = true;

 if (IsClosed(a.Inner))
  a.Inner.Lock();
 if (IsClosed(a.Outer))
  a.Outer.Lock();
}

void SetFault(Airlock a, string message, bool report = true)
{
 if (report && (a.Phase != FAULT || a.FaultMessage != message))
  RecordEvent("ERR", "Airlock " + a.Number + " " + message);

 a.Phase = FAULT;
 a.FaultMessage = message;
 a.TransferEntryInner = null;
 a.FinishCycleEarly = false;
 a.Timer = 0;
 a.Completed = false;
}

void ResetController(Airlock a)
{
 a.InteriorLowOxygen = false;

 if (!a.Valid || !a.Inner.IsSameConstructAs(Me) || !a.Outer.IsSameConstructAs(Me))
  return;

 if (!IsClosed(a.Inner) &&
  !IsClosed(a.Outer))
 {
  if (!a.OverrideActive)
   SetFault(a, "CLOSE ALL DOORS ON ONE SIDE");

  return;
 }

 if (IsClosed(a.Inner))
  a.Inner.Lock(reissue: true);
 if (IsClosed(a.Outer))
  a.Outer.Lock(reissue: true);
 if (!CheckInterlock(a))
  return;

 a.OverrideActive = false;
 a.Armed = false;
 a.ArmTimer = 0;

 a.Phase = IDLE;
 a.Timer = 0;
 a.FaultMessage = "";
 a.TransferEntryInner = null;
 a.FinishCycleEarly = false;
 a.Completed = false;
}


string GetStatus(Airlock a)
{
 if (!a.Valid)
  return "CONFIGURATION ERROR";

 if (a.OverrideActive)
  return "OVERRIDE ACTIVE";

 if (a.Phase == FAULT)
  return "FAULT";

 switch (a.Phase)
 {
  case TRANSFER_HOLD:
   return "ENTER AIRLOCK";

  case CLOSE_INNER:
   return "CLOSING INNER";

  case DEPRESSURIZE:
   return "DEPRESSURIZING";

  case OPEN_OUTER:
   return "OPENING OUTER";

  case CLOSE_OUTER:
   return "CLOSING OUTER";

  case PRESSURIZE:
   return "PRESSURIZING";

  case OPEN_INNER:
   return "OPENING INNER";
 }

 if (a.Inner.Status == SideStatus.Open)
  return "INSIDE OPEN";

 if (a.Outer.Status == SideStatus.Open)
  return "OUTSIDE OPEN";

 if (!IsClosed(a.Inner))
  return "INNER DOORS PART OPEN";
 if (!IsClosed(a.Outer))
  return "OUTER DOORS PART OPEN";

 return "BOTH CLOSED";
}

Color StatusColor(Airlock a)
{
 if (!a.Valid || a.Phase == FAULT)
  return RED;

 if (a.Phase != IDLE)
  return YELLOW;

 return GREEN;
}

float Clamp01(float value)
{
 return Math.Max(0f, Math.Min(1f, value));
}

float GetProgress(Airlock a)
{
 switch (a.Phase)
 {
  case CLOSE_INNER:
   return Clamp01(
    .25f * (1f - a.Inner.OpenRatio));

  case DEPRESSURIZE:
  case PRESSURIZE:
   return Clamp01(
    .25f + .5f *
    (pressureWaitSeconds > 0 ? (float)(a.Timer / pressureWaitSeconds) : 1f));

  case OPEN_OUTER:
   return Clamp01(
    .75f + .25f * a.Outer.OpenRatio);

  case CLOSE_OUTER:
   return Clamp01(
    .25f * (1f - a.Outer.OpenRatio));

  case OPEN_INNER:
   return Clamp01(
    .75f + .25f * a.Inner.OpenRatio);

  case FAULT:
   return 0f;

  default:
   return a.Completed ? 1f : 0f;
 }
}


void UpdateOutputs(Airlock a)
{
 Color lightColor = !a.Valid || a.OverrideActive || a.Phase == FAULT
  ? faultLightColor
  : a.Phase == IDLE ? readyLightColor : cyclingLightColor;

 UpdateLightColors(a.Lights, lightColor);

 a.InteriorOxygen = a.InteriorVentCount == 1 &&
  a.InteriorVent.IsSameConstructAs(Me) && a.InteriorVent.IsWorking
  ? a.InteriorVent.GetOxygenLevel()
  : -1f;
 if (a.InteriorOxygen >= 0f)
 {
  bool low = a.InteriorOxygen * 100f < interiorLowOxygenPercent;
  if (low != a.InteriorLowOxygen)
   RecordEvent(low ? "ERR" : "INFO", "Airlock " + a.Number +
    (low ? " LOW INTERIOR OXYGEN" : " interior oxygen recovered."));
  a.InteriorLowOxygen = low;
 }

 bool interiorAlert = a.InteriorAlert;
 UpdateLightColors(a.InteriorLights, interiorAlert ? faultLightColor : readyLightColor);
 UpdateAlarms(a.Alarms, ShouldSoundAlarm(a));

 if (a.Screens.Count == 0)
  return;

 bool showsDashboard = !a.Valid || (!a.Armed && !a.OverrideActive);
 string frame = (showsDashboard && a.InteriorLowOxygen ? "LOW|" : "") +
  GetFrameSignature(a);
 foreach (AirlockScreen screen in a.Screens)
 {
  if (mainSurfaceUserReserved && screen.BlockId == Me.EntityId && screen.SurfaceIndex == 0)
  {
   screen.LastFrame = null;
   continue;
  }
  IMyTextSurface surface = screen.Surface;
  Vector2 size = surface.SurfaceSize;
  Vector2 textureSize = surface.TextureSize;
  bool scriptMode = surface.ContentType == ContentType.SCRIPT && surface.Script == "";
  bool compact = screen.Layout == LcdLayout.Compact;
  bool showBoot = bootLines != null && a.Valid && a.Phase == IDLE &&
   !a.Armed && !a.OverrideActive && !a.InteriorLowOxygen;
  string screenFrame = showBoot ? bootFrame :
   compact && a.Valid && a.Armed ? "COMPACT FORCE CONFIRM" : frame;
  if (scriptMode && screen.LastFrame == screenFrame &&
   screen.LastSurfaceSize == size && screen.LastTextureSize == textureSize)
   continue;

  if (!scriptMode)
  {
   surface.ContentType = ContentType.SCRIPT;
   surface.Script = "";
  }

  lcdRotation = screen.Rotation;
  lcdCenter = textureSize / 2f;
  drawingSurface = surface;
  try
  {
   bool hasButtons = screen.Layout == LcdLayout.Panel;
   if (showBoot)
    DrawBootScreen(surface);
   else if (compact && a.Valid && (a.Armed || a.OverrideActive))
    DrawCompactOverride(surface, a);
   else if (a.Valid && a.Armed)
    DrawOverrideConfirmation(surface, a, hasButtons);
   else if (a.Valid && a.OverrideActive)
    DrawOverrideFault(surface, a, hasButtons);
   else if (compact)
    DrawCompact(surface, a);
   else if (screen.Layout == LcdLayout.Portrait)
    DrawPortrait(surface, a);
   else
    DrawDashboard(surface, a, hasButtons);
  }
  finally
  {
   lcdRotation = 0;
   drawingSurface = null;
  }

  screen.LastFrame = screenFrame;
  screen.LastSurfaceSize = size;
  screen.LastTextureSize = textureSize;
 }
}

bool ShouldSoundAlarm(Airlock a)
{
 return (alarmOnLowOxygen && a.InteriorLowOxygen) ||
  (alarmOnOverride && a.OverrideActive);
}

void UpdateAlarms(List<IMySoundBlock> alarms, bool alert)
{
 foreach (IMySoundBlock alarm in alarms)
 {
  if (!alert || !alarm.IsSameConstructAs(Me) || !alarm.IsWorking || !alarm.IsSoundSelected)
  {
   StopAlarm(alarm);
   continue;
  }

  double lastPlay;
  if (alarmLastPlay.TryGetValue(alarm.EntityId, out lastPlay) &&
   elapsedSeconds - lastPlay < alarmRepeatSeconds)
   continue;

  alarm.Play();
  alarmLastPlay[alarm.EntityId] = elapsedSeconds;
 }
}

void StopAlarm(IMySoundBlock alarm)
{
 if (alarmLastPlay.Remove(alarm.EntityId) && alarm.IsSameConstructAs(Me))
  alarm.Stop();
}

void UpdateLightColors(List<IMyLightingBlock> lights, Color color)
{
 foreach (IMyLightingBlock light in lights)
 {
  if (light.IsSameConstructAs(Me) && light.Color != color)
   light.Color = color;
 }
}

string GetFrameSignature(Airlock a)
{
 if (!a.Valid)
  return "CONFIG|" + a.FaultMessage + "|" +
   ChamberVentStatus(a);
 if (a.Armed)
  return "ARMED|" + RemainingTime(overrideConfirmSeconds, a.ArmTimer);
 if (a.OverrideActive)
  return "OVERRIDE";

 string timer = CycleCountdown(a);
 return a.Phase + "|" + a.FaultMessage + "|" +
  (int)a.Inner.Status + "|" + a.Inner.Enabled + "|" +
  (int)a.Outer.Status + "|" + a.Outer.Enabled + "|" +
  OxygenPercent(a) + "|" + ChamberVentStatus(a) + "|" +
  CycleProgressPercent(a) + "|" + timer;
}

int CycleProgressPercent(Airlock a)
{
 return (int)Math.Round(GetProgress(a) * 100);
}

string DashboardStatusDetail(Airlock a)
{
 return CycleCountdown(a) ??
  (a.Phase == FAULT ? a.FaultMessage : a.Phase == IDLE ? "READY" : "PLEASE WAIT");
}

string CycleCountdown(Airlock a)
{
 if (a.Phase == TRANSFER_HOLD)
  return RemainingTime(transferHoldSeconds, a.Timer);
 if (a.Phase == DEPRESSURIZE || a.Phase == PRESSURIZE)
  return RemainingTime(pressureWaitSeconds, a.Timer);
 return null;
}

string RemainingTime(double duration, double elapsed)
{
 return Math.Max(0, duration - elapsed).ToString("0.0") + "s";
}

int OxygenPercent(Airlock a)
{
 float total = 0f;
 foreach (IMyAirVent vent in a.ChamberVents)
  total += vent.GetOxygenLevel();
 return a.ChamberVents.Count == 0 ? -1 :
  (int)Math.Round(total * 100f / a.ChamberVents.Count);
}

int lcdRotation;
Vector2 lcdCenter;
IMyTextSurface drawingSurface;

Vector2 LcdSize(IMyTextSurface surface)
{
 Vector2 size = surface.SurfaceSize;
 return lcdRotation == 90 || lcdRotation == 270 ? new Vector2(size.Y, size.X) : size;
}

Vector2 RotateLcdPoint(Vector2 position)
{
 Vector2 offset = position - lcdCenter;
 switch (lcdRotation)
 {
  case 90:  return lcdCenter + new Vector2(-offset.Y, offset.X);
  case 180: return lcdCenter - offset;
  case 270: return lcdCenter + new Vector2(offset.Y, -offset.X);
  default:  return position;
 }
}

void AddLcdSprite(MySpriteDrawFrame frame, MySprite sprite)
{
 if (lcdRotation == 0)
 {
  frame.Add(sprite);
  return;
 }

 if (sprite.Type == SpriteType.TEXT)
 {
  DrawRotatedText(frame, sprite);
  return;
 }

 sprite.Position = RotateLcdPoint(sprite.Position.Value);
 sprite.RotationOrScale += lcdRotation * (float)Math.PI / 180f;
 frame.Add(sprite);
}

const string GlyphCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-.,:%!?/>";
readonly string[] glyphRows =
{
 "0E11111F111111", "1E11111E11111E", "0F10101010100F", "1E11111111111E",
 "1F10101E10101F", "1F10101E101010", "0F10101711110F", "1111111F111111",
 "0E04040404040E", "0702020212120C", "11121418141211", "1010101010101F",
 "111B1515111111", "11191513111111", "0E11111111110E", "1E11111E101010",
 "0E11111115120D", "1E11111E141211", "0F10100E01011E", "1F040404040404",
 "1111111111110E", "11111111110A04", "1111111515150A", "11110A040A1111",
 "11110A04040404", "1F01020408101F",
 "0E11131519110E", "040C040404040E", "0E11010204081F", "1E01010601111E",
 "02060A121F0202", "1F10101E01111E", "0E10101E11110E", "1F010204080808",
 "0E11110E11110E", "0E11110F01010E",
 "0000001F000000", "00000000000C0C", "00000000000C08", "000C0C000C0C00",
 "19190204081313", "04040404040004", "0E110204040004",
 "01010204081010", "10080402040810"
};

void DrawRotatedText(MySpriteDrawFrame frame, MySprite sprite)
{
 string text = sprite.Data;
 if (string.IsNullOrEmpty(text))
  return;

 Vector2 measured = drawingSurface.MeasureStringInPixels(text, sprite.FontId, sprite.RotationOrScale);
 Vector2 start = sprite.Position.Value;
 if (sprite.Alignment == TextAlignment.CENTER)
  start.X -= measured.X / 2f;
 else if (sprite.Alignment == TextAlignment.RIGHT)
  start.X -= measured.X;

 float cellWidth = measured.X / (text.Length * 6 - 1);
 float cellHeight = measured.Y * .72f / 7f;
 start.Y += measured.Y * .12f;
 for (int i = 0; i < text.Length; i++)
 {
  char letter = char.ToUpperInvariant(text[i]);
  if (letter == ' ')
   continue;

  int glyph = GlyphCharacters.IndexOf(letter);
  string rows = glyphRows[glyph < 0 ? GlyphCharacters.IndexOf('?') : glyph];
  for (int y = 0; y < 7; y++)
  {
   int high = rows[y * 2] == '1' ? 16 : 0;
   int bits = high + "0123456789ABCDEF".IndexOf(rows[y * 2 + 1]);
   int x = 0;
   while (x < 5)
   {
    if ((bits & (16 >> x)) == 0)
    {
     x++;
     continue;
    }
    int runStart = x++;
    while (x < 5 && (bits & (16 >> x)) != 0)
     x++;

    Vector2 position = start + new Vector2(
     (i * 6 + (runStart + x) / 2f) * cellWidth, (y + .5f) * cellHeight);
    Vector2 size = new Vector2((x - runStart) * cellWidth, cellHeight);
    if (lcdRotation == 90 || lcdRotation == 270)
     size = new Vector2(size.Y, size.X);
    frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple",
     RotateLcdPoint(position), size, sprite.Color));
   }
  }
 }
}

string FormatOxygenPercent(int oxygen)
{
 return oxygen < 0 ? "--" : oxygen + "%";
}

void ScreenGeometry(
 IMyTextSurface s,
 out Vector2 center,
 out float scale)
{
 Vector2 size = LcdSize(s);

 center = s.TextureSize / 2f;

 scale = Math.Min(
  size.X / 512f,
  size.Y / 512f);
}



void DrawOverrideConfirmation(
 IMyTextSurface s, Airlock a, bool hasButtons)
{
 Vector2 c;
 float sc;

 ScreenGeometry(s, out c, out sc);

 float remaining = (float)Math.Max(
  0, overrideConfirmSeconds - a.ArmTimer);

 using (var f = s.DrawFrame())
 {
  Rect(f, c, LcdSize(s), DARKRED);

  RectV(f, c, sc,
   0, -185, 480, 85, RED);

  TextV(f, c, sc,
   "WARNING",
   0, -214, 2f, WHITE);

  TextV(f, c, sc,
   "AIRLOCK " + a.Number + " OVERRIDE",
   0, -96, 1.45f, RED);

  TextV(f, c, sc,
   "ARE YOU SURE?",
   0, -30, 1.25f, WHITE);

  TextV(f, c, sc,
   hasButtons ? "PRESS FORCE AGAIN" : "PRESS FORCE AT CONTROL PANEL",
   0, 15, .98f, YELLOW);

  TextV(f, c, sc,
   "TO CONFIRM",
   0, 45, .98f, YELLOW);

  TextV(f, c, sc,
   RemainingTime(overrideConfirmSeconds, a.ArmTimer),
   0, 112, 1.8f, WHITE);

  RectV(f, c, sc,
   0, 175, 440, 18, PANEL);

  float v = Clamp01(
   remaining / (float)overrideConfirmSeconds);

  if (v > 0)
  {
   RectV(f, c, sc,
    -220 + 220 * v,
    175, 440 * v, 18, RED);
  }

  TextV(f, c, sc,
   "BOTH DOORS WILL OPEN",
   0, 224, .85f, WHITE);
 }
}


void DrawOverrideFault(
 IMyTextSurface s, Airlock a, bool hasButtons)
{
 Vector2 c;
 float sc;

 ScreenGeometry(s, out c, out sc);

 using (var f = s.DrawFrame())
 {
  Rect(f, c, LcdSize(s), DARKRED);

  RectV(f, c, sc,
   0, -180, 480, 95, RED);

  TextV(f, c, sc,
   "EMERGENCY",
   0, -212, 1.85f, WHITE);

  TextV(f, c, sc,
   "AIRLOCK " + a.Number,
   0, -110, 1.1f, WHITE);

  TextV(f, c, sc,
   "OVERRIDE ACTIVE",
   0, -65, 1.5f, RED);

  TextV(f, c, sc,
   "INTERLOCK DISABLED",
   0, -5, 1.1f, YELLOW);

  TextV(f, c, sc,
   "BOTH DOORS COMMANDED OPEN",
   0, 55, .95f, WHITE);

  TextV(f, c, sc,
   "FAULT STATE LATCHED",
   0, 120, .95f, RED);

  TextV(f, c, sc,
   hasButtons ? "CLOSE ONE SIDE, THEN RESET" :
    "CLOSE ONE SIDE, RESET AT CONTROL PANEL",
   0, 175, .88f, WHITE);

  if (hasButtons)
  {
   float resetRightX = (LcdSize(s).X / 2f - LABEL_RIGHT_MARGIN) / sc;
   DrawLabel(f, c, sc, "RESET >", resetRightX, 0, YELLOW, .4f);
  }

  TextV(f, c, sc,
   "MUTHUR - Airlock Interlock",
   0, 223, .74f, MUTED);
 }
}


void DrawCompactOverride(IMyTextSurface surface, Airlock a)
{
 Vector2 size = LcdSize(surface);
 Vector2 center = surface.TextureSize / 2f;
 float height = Math.Min(size.Y, size.X * .24f);
 float textWidth = size.X * .92f;

 using (var frame = surface.DrawFrame())
 {
  Rect(frame, center, size, DARKRED);
  Vector2 header = center - new Vector2(0, height * .33f);
  Rect(frame, header, new Vector2(textWidth, height * .28f), RED);
  DrawCompactText(surface, frame, header, a.Armed ? "WARNING" : "EMERGENCY",
   textWidth * .94f, height * .25f, WHITE);
  string title = "AIRLOCK " + a.Number + " OVERRIDE";
  DrawCompactText(surface, frame, center, a.Armed ? title : title + " ACTIVE",
   textWidth, height * .25f, WHITE);
  DrawCompactText(surface, frame, center + new Vector2(0, height * .33f),
   a.Armed ? "PRESS FORCE AGAIN TO CONFIRM" : "CLOSE ONE SIDE, THEN RESET",
   textWidth, height * .25f, YELLOW);
 }
}

void DrawCompact(IMyTextSurface surface, Airlock a)
{
 Vector2 size = LcdSize(surface);
 Vector2 center = surface.TextureSize / 2f;
 float rowHeight = Math.Min(size.Y, size.X * .18f);

 using (var frame = surface.DrawFrame())
 {
  Rect(frame, center, size, BG);
  if (a.InteriorLowOxygen || !a.Valid || a.Phase == FAULT)
  {
   string warning = a.InteriorLowOxygen ? INTERIOR_OXYGEN_WARNING :
    !a.Valid ? "CONFIGURATION ERROR" : a.FaultMessage;
   DrawCompactText(surface, frame, center, warning, size.X * .94f,
    rowHeight * .68f, RED);
   return;
  }

  bool cycling = a.Phase != IDLE;
  Vector2 rowCenter = center - new Vector2(0, cycling ? rowHeight * .08f : 0);
  DrawCompactDoor(surface, frame, rowCenter + new Vector2(-size.X * .32f, 0),
   size.X * .30f, rowHeight, "INNER", a.Inner);
  DrawCompactText(surface, frame, rowCenter, "O2 " + FormatOxygenPercent(OxygenPercent(a)),
   size.X * .28f, rowHeight * .62f, WHITE);
  DrawCompactDoor(surface, frame, rowCenter + new Vector2(size.X * .32f, 0),
   size.X * .30f, rowHeight, "OUTER", a.Outer);

  if (cycling)
  {
   Vector2 barCenter = center + new Vector2(0, rowHeight * .36f);
   float width = size.X * .92f;
   float height = rowHeight * .07f;
   float filled = width * CycleProgressPercent(a) / 100f;
   Rect(frame, barCenter, new Vector2(width, height), PANEL);
   if (filled > 0f)
    Rect(frame, barCenter - new Vector2((width - filled) / 2f, 0),
     new Vector2(filled, height), YELLOW);
  }
 }
}

void DrawCompactDoor(IMyTextSurface surface, MySpriteDrawFrame frame, Vector2 center,
 float width, float height, string label, DoorSide door)
{
 DrawCompactText(surface, frame, center - new Vector2(width * .17f, 0),
  label, width * .60f, height * .55f, WHITE);

 Vector2 icon = center + new Vector2(width * .33f, 0);
 float iconWidth = width * .30f;
 float iconHeight = height * .55f;
 SideStatus status = door.Status;
 bool open = status == SideStatus.Open || status == SideStatus.Opening;
 Color color = status == SideStatus.Open ? GREEN :
  status == SideStatus.Closed ? RED : YELLOW;
 Rect(frame, icon, new Vector2(iconWidth, iconHeight), BORDER);
 Rect(frame, icon, new Vector2(iconWidth * .90f, iconHeight * .86f), BG);

 float leafOffset = iconWidth * (open ? .35f : .22f);
 Vector2 leafSize = new Vector2(iconWidth * (open ? .17f : .41f), iconHeight * .76f);
 Rect(frame, icon - new Vector2(leafOffset, 0), leafSize, color);
 Rect(frame, icon + new Vector2(leafOffset, 0), leafSize, color);
}

void UpdateLogScreens()
{
 if (logScreens.Count == 0)
  return;

 var signature = new System.Text.StringBuilder(lastError);
 foreach (StatusEvent entry in statusEvents)
  signature.Append('\n').Append(entry.Text);
 string frameSignature = signature.ToString();

 foreach (AirlockScreen screen in logScreens)
 {
  if (mainSurfaceUserReserved && screen.BlockId == Me.EntityId && screen.SurfaceIndex == 0)
  {
   screen.LastFrame = null;
   continue;
  }
  IMyTextSurface surface = screen.Surface;
  Vector2 size = surface.SurfaceSize;
  Vector2 textureSize = surface.TextureSize;
  bool scriptMode = surface.ContentType == ContentType.SCRIPT && surface.Script == "";
  if (scriptMode && screen.LastFrame == frameSignature &&
   screen.LastSurfaceSize == size && screen.LastTextureSize == textureSize)
   continue;

  if (!scriptMode)
  {
   surface.ContentType = ContentType.SCRIPT;
   surface.Script = "";
  }

  lcdRotation = screen.Rotation;
  lcdCenter = textureSize / 2f;
  drawingSurface = surface;
  try
  {
   DrawActivityLog(surface);
  }
  finally
  {
   lcdRotation = 0;
   drawingSurface = null;
  }

  screen.LastFrame = frameSignature;
  screen.LastSurfaceSize = size;
  screen.LastTextureSize = textureSize;
 }
}

void DrawActivityLog(IMyTextSurface surface)
{
 Vector2 size = LcdSize(surface);
 Vector2 center = surface.TextureSize / 2f;
 Vector2 origin = center + new Vector2(-size.X * .46f, -size.Y * .45f);
 float width = size.X * .92f;
 Vector2 sample = surface.MeasureStringInPixels(
  "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789", "White", 1f);
 float scale = Math.Min(width / sample.X, size.Y * .20f / sample.Y);
 float pitch = sample.Y * scale + 2f;
 int rows = (int)(size.Y * .90f / pitch);

 using (var frame = surface.DrawFrame())
 {
  Rect(frame, center, size, BG);
  int row = 0;
  DrawLogEntry(surface, frame, origin, "LAST ERROR: " + lastError,
   width, scale, pitch, ref row, Math.Min(2, Math.Max(1, rows - 1)));

  foreach (StatusEvent entry in statusEvents)
  {
   if (row >= rows)
    break;
   DrawLogEntry(surface, frame, origin, entry.Text, width, scale, pitch, ref row, rows);
  }

  if (statusEvents.Count == 0 && row < rows)
   DrawBootLine(surface, frame, origin + new Vector2(0, row * pitch), "No recent events.", scale);
 }
}

void DrawLogEntry(IMyTextSurface surface, MySpriteDrawFrame frame, Vector2 origin,
 string text, float width, float scale, float pitch, ref int row, int rows)
{
 string remaining = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
 while (remaining.Length > 0 && row < rows)
 {
  int length = remaining.Length;
  if (surface.MeasureStringInPixels(remaining, "White", scale).X > width)
  {
   int low = 1;
   int high = remaining.Length;
   while (low < high)
   {
    int middle = (low + high + 1) / 2;
    if (surface.MeasureStringInPixels(remaining.Substring(0, middle), "White", scale).X <= width)
     low = middle;
    else
     high = middle - 1;
   }
   length = low;
   int space = remaining.LastIndexOf(' ', length - 1);
   if (space > 0)
    length = space;
  }

  DrawBootLine(surface, frame, origin + new Vector2(0, row++ * pitch),
   remaining.Substring(0, length), scale);
  remaining = remaining.Substring(length).TrimStart();
 }
}

void UpdateMainSurfaceFallback()
{
 if (Me.SurfaceCount == 0)
  return;

 var surface = Me.GetSurface(0);
 if (mainSurfaceUserReserved)
 {
  if (!mainSurfaceReleased)
  {
   surface.ContentType = ContentType.TEXT_AND_IMAGE;
   surface.ClearImagesFromSelection();
   surface.WriteText("");
   mainSurfaceFallback.LastFrame = null;
   mainSurfaceReleased = true;
  }
  return;
 }
 if (mainSurfaceMapped || mainSurfaceReserved)
  return;
 string frame = bootFrame ?? "SPLASH";
 Vector2 size = surface.SurfaceSize;
 Vector2 textureSize = surface.TextureSize;
 bool scriptMode = surface.ContentType == ContentType.SCRIPT && surface.Script == "";
 if (scriptMode && mainSurfaceFallback.LastFrame == frame &&
  mainSurfaceFallback.LastSurfaceSize == size &&
  mainSurfaceFallback.LastTextureSize == textureSize)
  return;

 if (!scriptMode)
 {
  surface.ContentType = ContentType.SCRIPT;
  surface.Script = "";
 }
 DrawBootScreen(surface);
 mainSurfaceFallback.LastFrame = frame;
 mainSurfaceFallback.LastSurfaceSize = size;
 mainSurfaceFallback.LastTextureSize = textureSize;
}

void DrawBootScreen(IMyTextSurface surface)
{
 Vector2 size = LcdSize(surface);
 Vector2 center = surface.TextureSize / 2f;
 Vector2 top = center - new Vector2(0, size.Y / 2f);
 var ink = new Color(170, 235, 210);
 float width = size.X * .84f;

 using (var frame = surface.DrawFrame())
 {
  Rect(frame, center, size, Color.Black);
  if (bootLines == null || elapsedSeconds < SplashSeconds)
  {
   DrawCompactText(surface, frame, top + new Vector2(0, size.Y * .23f),
    "MUTHUR", width, size.Y * .27f, ink);
   Rect(frame, top + new Vector2(0, size.Y * .43f),
    new Vector2(width, Math.Max(1f, size.Y * .005f)), ink);
   DrawCompactText(surface, frame, top + new Vector2(0, size.Y * .385f),
    "MULTI-UNIT / TIMED HEURISTIC / UTILITY ROUTER", width, size.Y * .035f, ink);
   DrawCompactText(surface, frame, top + new Vector2(0, size.Y * .55f),
    "Multi-Airlock", width, size.Y * .10f, ink);
   DrawCompactText(surface, frame, top + new Vector2(0, size.Y * .665f),
    "Application " + ScriptVersion, width, size.Y * .065f, ink);
   return;
  }

  bool shallow = size.X > size.Y * 3f;
  int rows = shallow ? 3 : 9;
  float rowHeight = size.Y * .88f / rows;
  Vector2 reference = surface.MeasureStringInPixels(
   "[ERR] Door configuration: 0000000000/0000000000 valid", "White", 1f);
  float scale = Math.Min(width / reference.X, rowHeight * .78f / reference.Y);
  Vector2 firstRow = top + new Vector2(-width / 2f, size.Y * .06f);
  float linePitch = reference.Y * scale + 2f;
  DrawBootLine(surface, frame, firstRow, bootLines[0], scale);

  int first = Math.Max(1, bootLines.Length - rows + 1);
  for (int i = first; i < bootLines.Length; i++)
   DrawBootLine(surface, frame, firstRow + new Vector2(0, (i - first + 1) * linePitch),
    bootLines[i], scale);
 }
}

void DrawBootLine(IMyTextSurface surface, MySpriteDrawFrame frame, Vector2 position,
 string text, float scale)
{
 bool error = text.StartsWith("[ERR]", StringComparison.Ordinal);
 bool ok = text.StartsWith("[ OK ]", StringComparison.Ordinal);
 if (!error && !ok)
 {
  var line = MySprite.CreateText(text, "White", Color.White, scale, TextAlignment.LEFT);
  line.Position = position;
  AddLcdSprite(frame, line);
  return;
 }

 int prefixEnd = text.IndexOf(']') + 1;
 string prefix = text.Substring(0, prefixEnd);
 string body = text.Substring(prefixEnd);
 float prefixWidth = surface.MeasureStringInPixels(prefix, "White", scale).X;
 var marker = MySprite.CreateText(prefix, "White", error ? Color.Red : new Color(0, 255, 0),
  scale, TextAlignment.LEFT);
 marker.Position = position;
 AddLcdSprite(frame, marker);
 var message = MySprite.CreateText(body, "White", Color.White, scale, TextAlignment.LEFT);
 message.Position = marker.Position.Value + new Vector2(prefixWidth, 0);
 AddLcdSprite(frame, message);
}

void DrawCompactText(IMyTextSurface surface, MySpriteDrawFrame frame, Vector2 center,
 string text, float maxWidth, float maxHeight, Color color)
{
 Vector2 measured = surface.MeasureStringInPixels(text, "White", 1f);
 if (measured.X <= 0f || measured.Y <= 0f)
  return;

 float scale = Math.Min(maxWidth / measured.X, maxHeight / measured.Y);
 var sprite = MySprite.CreateText(text, "White", color, scale, TextAlignment.CENTER);
 sprite.Position = center - new Vector2(0, measured.Y * scale / 2f);
 AddLcdSprite(frame, sprite);
}

void DrawPortrait(IMyTextSurface surface, Airlock a)
{
 Vector2 size = LcdSize(surface);
 Vector2 center = surface.TextureSize / 2f;
 Vector2 origin = center - size / 2f;
 float sx = size.X / 400f;
 float sy = size.Y / 500f;
 float fontScale = Math.Min(sx, sy);

 using (var frame = surface.DrawFrame())
 {
  Rect(frame, center, size, BG);
  DashRect(frame, origin, 1f, sx, sy, 200, 33.5f, 376, 43, PANEL);
  DashText(frame, origin, 1f, sx, sy, fontScale,
   "AIRLOCK " + a.Number + " CONTROL", 200, 20, .94f, WHITE);

  DashRect(frame, origin, 1f, sx, sy, 200, 98, 376, 66, PANEL);
  if (a.InteriorLowOxygen)
  {
   DrawCompactText(surface, frame, origin + new Vector2(200 * sx, 98 * sy),
    INTERIOR_OXYGEN_WARNING, 354 * sx, 44 * sy, RED);
  }
  else
  {
   DrawCompactText(surface, frame, origin + new Vector2(200 * sx, 85 * sy),
    GetStatus(a), 354 * sx, 33 * sy, StatusColor(a));
   string detail = DashboardStatusDetail(a);
   DrawCompactText(surface, frame, origin + new Vector2(200 * sx, 115 * sy),
    detail, 354 * sx, 21 * sy, MUTED);
  }

  if (a.Valid)
  {
   float doorSx = 183f * sx / 152f;
   float doorSy = 147f * sy / 126f;
   DashDoor(surface, frame, origin + new Vector2(103.5f * sx, 214.5f * sy),
    1f, doorSx, doorSy, Math.Min(doorSx, doorSy), 0, 0, "INNER", a.Inner);
   DashDoor(surface, frame, origin + new Vector2(296.5f * sx, 214.5f * sy),
    1f, doorSx, doorSy, Math.Min(doorSx, doorSy), 0, 0, "OUTER", a.Outer);
  }

  DashRect(frame, origin, 1f, sx, sy, 200, 337, 376, 78, PANEL);
  DashText(frame, origin, 1f, sx, sy, fontScale,
   "CHAMBER OXYGEN", 200, 306, .67f, MUTED);
  DashText(frame, origin, 1f, sx, sy, fontScale,
   FormatOxygenPercent(a.Valid ? OxygenPercent(a) : -1), 200, 331, 1.13f, WHITE);

  DashText(frame, origin, 1f, sx, sy, fontScale,
   "CYCLE PROGRESS", 200, 388, .67f, MUTED);
  DashRect(frame, origin, 1f, sx, sy, 200, 425, 376, 10, PANEL);
  float progress = a.Valid ? CycleProgressPercent(a) / 100f : 0f;
  if (progress > 0f)
   DashRect(frame, origin, 1f, sx, sy,
    12 + 188 * progress, 425, 376 * progress, 10, StatusColor(a));

  string vent = ChamberVentStatus(a);
  DashText(frame, origin, 1f, sx, sy, fontScale, vent, 200, 435, .63f, WHITE);
  DashRect(frame, origin, 1f, sx, sy, 200, 476, 376, 24, PANEL);
  DashText(frame, origin, 1f, sx, sy, fontScale,
   "MUTHUR - Airlock Interlock", 200, 465, .59f, MUTED);
 }
}

void DrawDashboard(
 IMyTextSurface s, Airlock a, bool hasButtons)
{
 Vector2 c;
 float sc;

 ScreenGeometry(s, out c, out sc);

 Vector2 size = LcdSize(s);

 float halfWidth = size.X / (2f * sc);
 float halfHeight = size.Y / (2f * sc);

 float gutter = SCREEN_MARGIN / sc;
 float labelRightX = halfWidth - LABEL_RIGHT_MARGIN / sc;
 float dividerX = halfWidth;
 if (hasButtons)
 {
  float labelFontSize = LABEL_FONT * sc;
  float labelWidth = Math.Max(
   s.MeasureStringInPixels("CYCLE", "White", labelFontSize).X,
   Math.Max(
    s.MeasureStringInPixels("RESET", "White", labelFontSize).X,
    s.MeasureStringInPixels("FORCE", "White", labelFontSize).X));
  dividerX = labelRightX - labelWidth / sc - gutter - DIVIDER_WIDTH / 2f;
 }

 float leftEdge = -halfWidth + gutter;
 float rightEdge = dividerX - gutter - (hasButtons ? DIVIDER_WIDTH / 2f : 0f);

 float sx = (rightEdge - leftEdge) / 480f;
 float sy = (2f * (halfHeight - gutter)) / 483f;
 float dashX = (leftEdge + rightEdge) / 2f;
 float dashY = 4.5f * sy;

 Vector2 dc =
  c + new Vector2(dashX, dashY) * sc;

 float fontScale = Math.Min(sx, sy);

 using (var f = s.DrawFrame())
 {
  Rect(f, c, size, BG);

  DashRect(f, dc, sc, sx, sy,
   0, -219, 480, 54, PANEL);

  DashText(f, dc, sc, sx, sy, fontScale,
   "AIRLOCK " + a.Number + " CONTROL",
   0, -235, 1.12f, WHITE);

  DashRect(f, dc, sc, sx, sy,
   0, -139, 480, 90, PANEL);

  if (a.InteriorLowOxygen)
  {
   DashText(f, dc, sc, sx, sy, fontScale,
    INTERIOR_OXYGEN_WARNING, 0, -158, 1.38f, RED);
  }
  else
  {
   DashText(f, dc, sc, sx, sy, fontScale,
    GetStatus(a), 0, -169, 1.38f, StatusColor(a));

   string sub = DashboardStatusDetail(a);

   DashText(f, dc, sc, sx, sy, fontScale,
    sub, 0, -125, .82f, MUTED);
  }

  if (a.Valid)
  {
   DashDoor(s, f, dc, sc, sx, sy, fontScale,
    -139, -8, "INNER", a.Inner);

   DashDoor(s, f, dc, sc, sx, sy, fontScale,
    139, -8, "OUTER", a.Outer);

   DashRect(f, dc, sc, sx, sy,
    0, -8, 116, 126, PANEL);

   DashText(f, dc, sc, sx, sy, fontScale,
    "OXYGEN",
    0, -47, .64f, MUTED);

   int oxygen = OxygenPercent(a);

   DashText(f, dc, sc, sx, sy, fontScale,
    FormatOxygenPercent(oxygen),
    0, -14, 1.25f, WHITE);

   DashRect(f, dc, sc, sx, sy,
    0, 30, 92, 12, BG);

   float fill = Clamp01(oxygen / 100f);

   if (fill > 0)
   {
    DashRect(f, dc, sc, sx, sy,
     -46 + 46 * fill,
     30, 92 * fill, 12, BLUE);
   }
  }

  DashText(f, dc, sc, sx, sy, fontScale,
   "CYCLE PROGRESS",
   0, 91, .75f, MUTED);

  DashRect(f, dc, sc, sx, sy,
   0, 134, 456, 20, PANEL);

  float progress =
   a.Valid ? CycleProgressPercent(a) / 100f : 0f;

  if (progress > 0)
  {
   DashRect(f, dc, sc, sx, sy,
    -228 + 228 * progress,
    134, 456 * progress, 20,
    StatusColor(a));
  }

  string mode = ChamberVentStatus(a);

  DashText(f, dc, sc, sx, sy, fontScale,
   mode, 0, 160, .82f, WHITE);

  DashRect(f, dc, sc, sx, sy,
   0, 216, 480, 42, PANEL);

  DashText(f, dc, sc, sx, sy, fontScale,
   "MUTHUR - Airlock Interlock",
   0, 204, .74f, MUTED);

  if (hasButtons)
  {
   RectV(f, c, sc,
    dividerX, 0,
    DIVIDER_WIDTH,
    2f * (halfHeight - gutter),
    BORDER);

   DrawLabel(f, c, sc,
    "CYCLE", labelRightX, -125, GREEN);

   DrawLabel(f, c, sc,
    "RESET", labelRightX, 0, YELLOW);

   DrawLabel(f, c, sc,
    "FORCE", labelRightX, 125, RED);
  }
 }
}


void DrawLabel(
 MySpriteDrawFrame f,
 Vector2 c,
 float sc,
 string label,
 float rightX,
 float y,
 Color color, float sizeMultiplier = 1f)
{
 var sprite = MySprite.CreateText(
  label,
  "White",
  color,
  LABEL_FONT * sizeMultiplier * sc,
  TextAlignment.RIGHT);

 sprite.Position =
  c + new Vector2(
   rightX,
   y + LABEL_VERTICAL_OFFSET * sizeMultiplier) * sc;

 AddLcdSprite(f, sprite);
}


void DashRect(
 MySpriteDrawFrame f,
 Vector2 c,
 float sc,
 float sx,
 float sy,
 float x,
 float y,
 float w,
 float h,
 Color color)
{
 Rect(f,
  c + new Vector2(x * sx, y * sy) * sc,
  new Vector2(w * sx, h * sy) * sc,
  color);
}

void DashText(
 MySpriteDrawFrame f,
 Vector2 c,
 float sc,
 float sx,
 float sy,
 float fs,
 string value,
 float x,
 float y,
 float font,
 Color color)
{
 var sprite = MySprite.CreateText(
  value,
  "White",
  color,
  font * fs * sc,
  TextAlignment.CENTER);

 sprite.Position =
  c + new Vector2(x * sx, y * sy) * sc;

 AddLcdSprite(f, sprite);
}


void DashDoor(
 IMyTextSurface surface,
 MySpriteDrawFrame f,
 Vector2 c,
 float sc,
 float sx,
 float sy,
 float fs,
 float x,
 float y,
 string name,
 DoorSide door)
{
 DashRect(f, c, sc, sx, sy,
  x, y, 152, 126, PANEL);

 const float headingFont = .76f;
 string heading = name + " DOOR";
 float headingY = y - 48;
 float statusY = y + 34;
 float headingHeight = surface.MeasureStringInPixels(
  heading, "White", headingFont * fs * sc).Y / (sy * sc);
 float graphicY = (headingY + headingHeight + statusY) / 2f;

 DashText(f, c, sc, sx, sy, fs,
  heading, x, headingY, headingFont, WHITE);

 SideStatus status = door.Status;
 bool open = status == SideStatus.Open || status == SideStatus.Opening;
 bool closed = status == SideStatus.Closed;

 Color color =
  open ? GREEN :
  closed ? RED : YELLOW;

 DashRect(f, c, sc, sx, sy,
  x, graphicY, 88, 49, BORDER);

 DashRect(f, c, sc, sx, sy,
  x, graphicY, 80, 41, BG);

 if (open)
 {
  DashRect(f, c, sc, sx, sy,
   x - 34, graphicY, 12, 39, GREEN);

  DashRect(f, c, sc, sx, sy,
   x + 34, graphicY, 12, 39, GREEN);
 }
 else
 {
  DashRect(f, c, sc, sx, sy,
   x - 20, graphicY, 38, 39, color);

  DashRect(f, c, sc, sx, sy,
   x + 20, graphicY, 38, 39, color);
 }

 string label;
 switch (status)
 {
  case SideStatus.Open: label = "OPEN"; break;
  case SideStatus.Closed: label = door.Enabled ? "CLOSED" : "LOCKED"; break;
  case SideStatus.Opening: label = "OPENING"; break;
  case SideStatus.PartOpen: label = "PART OPEN"; break;
  default: label = "CLOSING"; break;
 }

 DashText(f, c, sc, sx, sy, fs,
  label, x, statusY, .8f, color);
}


void Rect(
 MySpriteDrawFrame f,
 Vector2 pos,
 Vector2 size,
 Color color)
{
 AddLcdSprite(f, new MySprite(
  SpriteType.TEXTURE,
  "SquareSimple",
  pos,
  size,
  color));
}

void RectV(
 MySpriteDrawFrame f,
 Vector2 c,
 float sc,
 float x,
 float y,
 float w,
 float h,
 Color color)
{
 Rect(f,
  c + new Vector2(x, y) * sc,
  new Vector2(w, h) * sc,
  color);
}

void TextV(
 MySpriteDrawFrame f,
 Vector2 c,
 float sc,
 string value,
 float x,
 float y,
 float font,
 Color color)
{
 var sprite = MySprite.CreateText(
  value,
  "White",
  color,
  font * sc,
  TextAlignment.CENTER);

 sprite.Position =
  c + new Vector2(x, y) * sc;

 AddLcdSprite(f, sprite);
}
