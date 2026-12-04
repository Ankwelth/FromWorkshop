// ==================================================
// A.E.G.I.S. V1.0
// Automated Engagement, Guidance
// and Intelligence System
//
// Space Engineers 1
// Universal Radar and IFF Network
//
// A.E.G.I.S. V1.0 is an integrated radar, IFF and fleet intelligence system
// for Space Engineers 1. It features graphical contact tracking, DEFCON
// alarms, shared intelligence, central command, system health monitoring and
// installation diagnostics across seven optional LCDs. Designed for ships and
// stations using vanilla programmable blocks.
// ==================================================

// ==================================================
// CONFIGURATION
// ==================================================

const string VERSION = "1.0";
const string IFF_CHANNEL = "AEGIS_NETWORK_V1";

const double CAMERA_RANGE = 500;
const double CONTACT_TIMEOUT = 30;
const double IFF_INTERVAL = 1;

const int MAX_CONTACTS = 64;

const string RADAR_NAME = "[AEGIS] Radar";
const string INTEL_NAME = "[AEGIS] Intel";
const string REFERENCE_NAME = "[AEGIS] Reference";

const string TURRET_PREFIX = "[AEGIS] Detection";
const string CAMERA_PREFIX = "[AEGIS] Camera";
const string ANTENNA_NAME = "[AEGIS] Antenna";

// ==================================================
// SYSTEM BLOCKS
// ==================================================

IMyTextPanel radar;
IMyTextPanel intel;
IMyTextPanel tactical;
IMyShipController reference;
IMyRadioAntenna antenna;

IMyBroadcastListener iffListener;

List<IMyLargeTurretBase> turrets =
    new List<IMyLargeTurretBase>();

List<IMyCameraBlock> cameras =
    new List<IMyCameraBlock>();

List<IMyTerminalBlock> localBlocks =
    new List<IMyTerminalBlock>();

HashSet<long> localGridIds =
    new HashSet<long>();

// ==================================================
// USER CONFIGURATION
// ==================================================

MyIni config = new MyIni();

string configuredMode = "AUTO";
string operatingMode = "COMMAND";

string factionName = "UNKNOWN";
string factionTag = "NONE";

string friendlyFactions = "";
string neutralFactions = "";
string hostileFactions = "";

bool iffEnabled = true;
bool configValid = true;

double radarRange = 800;

// ==================================================
// CONTACT DATABASE
// ==================================================

class Contact
{
    public long EntityId;
    public double RemoteAge = 9999;
    public string RemoteClass = "UNKNOWN", RemoteNode = "";
    public Vector3D RelativeVelocity;
    public double Closing, CPA, TCPA;
    public string Movement = "UNKNOWN", Track = "LIVE";
    public List<Vector3D> History = new List<Vector3D>();
    public double HistoryTimer = 0;
    public bool Reacquired;

    public int ContactId;

    public long OwnerId;

    public string Name = "UNKNOWN";
    public string Faction = "UNKNOWN";
    public string FactionTag = "NONE";

    public string Classification = "UNKNOWN";
    public string SensorClassification = "UNKNOWN";
    public string IFFClassification = "UNKNOWN";

    public string GridType = "UNKNOWN";
    public string Source = "NONE";

    public string SensorSource = "NONE";

    public Vector3D Position;
    public Vector3D Velocity;

    public double Distance;
    public double Speed;
    public double Bearing;
    public double Elevation;

    public double Age;

    public double SensorAge = 9999;
    public double IFFAge = 9999;

    public bool HasSensor;
    public bool HasIFF;

    public Color DisplayColor;
}

Dictionary<long, Contact> contacts =
    new Dictionary<long, Contact>();

List<long> expiredContacts =
    new List<long>();

List<Contact> sortedContacts =
    new List<Contact>();

int nextContactId = 1;

// ==================================================
// SYSTEM VARIABLES
// ==================================================

float sweepAngle = 0;

double refreshTimer = 0;
double iffTimer = 0;

int turretHits = 0;
int cameraHits = 0;
int cameraScans = 0;
int ignoredHits = 0;

int iffTransmissions = 0;
int iffReceived = 0;
int iffRejected = 0;

int hostileCount = 0;
int friendlyCount = 0;
int ownedCount = 0;
int neutralCount = 0;
int unknownCount = 0;
int unownedCount = 0;
int iffContactCount = 0;

int scanIndex = 0;
int intelPage = 0;

string systemStatus = "INITIALIZING";
string iffStatus = "INITIALIZING";

float[] scanPitch =
{
    0, 0, 0, 5, -5,
    10, -10, 0, 0
};

float[] scanYaw =
{
    0, 5, -5, 0, 0,
    0, 0, 10, -10
};

// ==================================================
// COLORS
// ==================================================

Color background = new Color(0, 0, 0);
Color gridColor = new Color(20, 85, 65);

Color primary = new Color(40, 255, 150);
Color secondary = new Color(100, 160, 145);

Color hostileColor = new Color(255, 40, 40);
Color friendlyColor = new Color(40, 255, 80);
Color ownedColor = new Color(40, 150, 255);
Color neutralColor = new Color(255, 255, 255);
Color unknownColor = new Color(255, 210, 40);
Color unownedColor = new Color(255, 140, 20);

// ==================================================
// INITIALIZATION
// ==================================================

public Program()
{
    Runtime.UpdateFrequency =
        UpdateFrequency.Update10;

    iffListener =
        IGC.RegisterBroadcastListener(
            IFF_CHANNEL);

    netListener = IGC.RegisterBroadcastListener("AEGIS_INTEL_V1");
    commandListener = IGC.RegisterBroadcastListener("AEGIS_COMMAND_V1");
    Initialize();
}

void Initialize()
{
    LoadConfiguration();

    DiscoverBlocks();

    ConfigureDisplays();

    systemStatus = "SYSTEM ONLINE";
}

// ==================================================
// CUSTOM DATA
// ==================================================

void LoadConfiguration()
{
    config.Clear();

    MyIniParseResult result;

    if (!config.TryParse(
        Me.CustomData,
        out result))
    {
        configValid = false;

        iffStatus = "CONFIG ERROR";

        return;
    }

    configValid = true;

    configuredMode = config.Get(
        "AEGIS",
        "Mode")
        .ToString("AUTO")
        .Trim()
        .ToUpperInvariant();

    factionName = config.Get(
        "AEGIS",
        "FactionName")
        .ToString("UNKNOWN");

    factionTag = config.Get(
        "AEGIS",
        "FactionTag")
        .ToString("NONE")
        .Trim()
        .ToUpperInvariant();

    friendlyFactions = config.Get(
        "AEGIS",
        "FriendlyFactions")
        .ToString("");

    neutralFactions = config.Get(
        "AEGIS",
        "NeutralFactions")
        .ToString("");

    hostileFactions = config.Get(
        "AEGIS",
        "HostileFactions")
        .ToString("");

    iffEnabled = config.Get(
        "AEGIS",
        "IFFEnabled")
        .ToBoolean(true);

    radarRange = config.Get(
        "AEGIS",
        "RadarRange")
        .ToDouble(800);

    if (double.IsNaN(radarRange) ||
        double.IsInfinity(radarRange))
    {
        radarRange = 800;
    }

    radarRange = Math.Max(
        100,
        Math.Min(50000, radarRange));

    if (configuredMode != "AUTO" &&
        configuredMode != "COMMAND" &&
        configuredMode != "TRANSPONDER" && configuredMode != "RELAY")
    {
        configuredMode = "AUTO";
    }

    fleetRole = CleanText(config.Get("AEGIS","FleetRole").ToString("AUTO"),20).ToUpperInvariant();
    primaryCommand = config.Get("AEGIS","PrimaryCommand").ToBoolean(false);
    SaveConfiguration();
}

void SaveConfiguration()
{
    if (!configValid)
        return;

    config.Set(
        "AEGIS",
        "Mode",
        configuredMode);

    config.Set(
        "AEGIS",
        "FactionName",
        factionName);

    config.Set(
        "AEGIS",
        "FactionTag",
        factionTag);

    config.Set(
        "AEGIS",
        "FriendlyFactions",
        friendlyFactions);

    config.Set(
        "AEGIS",
        "NeutralFactions",
        neutralFactions);

    config.Set(
        "AEGIS",
        "HostileFactions",
        hostileFactions);

    config.Set(
        "AEGIS",
        "IFFEnabled",
        iffEnabled);

    config.Set(
        "AEGIS",
        "RadarRange",
        radarRange);

    config.Set("AEGIS","FleetRole",fleetRole);
    config.Set("AEGIS","PrimaryCommand",primaryCommand);
    Me.CustomData = config.ToString();
}

// ==================================================
// AUTOMATIC BLOCK DISCOVERY
// ==================================================

void DiscoverBlocks()
{
    setupPanel = null;
    commandPanel = null;
    healthPanel = null;
    network = null;
    radar = null;
    intel = null;
    tactical = null;
    reference = null;
    antenna = null;

    turrets.Clear();
    cameras.Clear();
    localBlocks.Clear();
    localGridIds.Clear();

    GridTerminalSystem.GetBlocksOfType(
        localBlocks,
        block =>
            block.IsSameConstructAs(Me));

    localGridIds.Add(
        Me.CubeGrid.EntityId);

    foreach (IMyTerminalBlock block
        in localBlocks)
    {
        localGridIds.Add(
            block.CubeGrid.EntityId);

        if (block.CustomName == "[AEGIS] Setup") setupPanel = block as IMyTextPanel;
        if (block.CustomName == "[AEGIS] Command") commandPanel = block as IMyTextPanel;
        if (block.CustomName == "[AEGIS] Health") healthPanel = block as IMyTextPanel;
        if (block.CustomName == "[AEGIS] Network") network = block as IMyTextPanel;
        if (block.CustomName == RADAR_NAME)
        {
            radar = block as IMyTextPanel;
        }

        if (block.CustomName == "[AEGIS] Tactical")
            tactical = block as IMyTextPanel;

        if (block.CustomName == INTEL_NAME)
        {
            intel = block as IMyTextPanel;
        }

        if (block.CustomName ==
            REFERENCE_NAME)
        {
            reference =
                block as IMyShipController;
        }

        if (block.CustomName ==
            ANTENNA_NAME)
        {
            antenna =
                block as IMyRadioAntenna;
        }

        if (block.CustomName.StartsWith(
            TURRET_PREFIX))
        {
            IMyLargeTurretBase turret =
                block as IMyLargeTurretBase;

            if (turret != null)
                turrets.Add(turret);
        }

        if (block.CustomName.StartsWith(
            CAMERA_PREFIX))
        {
            IMyCameraBlock camera =
                block as IMyCameraBlock;

            if (camera != null)
            {
                cameras.Add(camera);

                camera.EnableRaycast = true;
            }
        }
    }

    // Automatic controller fallback.

    if (reference == null)
    {
        foreach (IMyTerminalBlock block
            in localBlocks)
        {
            IMyShipController controller =
                block as IMyShipController;

            if (controller != null &&
                controller.CubeGrid ==
                    Me.CubeGrid)
            {
                reference = controller;

                break;
            }
        }
    }

    // Automatic antenna fallback.

    if (antenna == null)
    {
        foreach (IMyTerminalBlock block
            in localBlocks)
        {
            IMyRadioAntenna radio =
                block as IMyRadioAntenna;

            if (radio != null &&
                radio.CubeGrid == Me.CubeGrid)
            {
                antenna = radio;

                break;
            }
        }
    }

    DetermineOperatingMode();
    DiscoverAlarmBlocks();
    AuditSetup();
}

// ==================================================
// OPERATING MODE
// ==================================================

void DetermineOperatingMode()
{
    if (configuredMode == "AUTO")
    {
        if (radar != null ||
            intel != null || tactical != null || network != null || commandPanel != null)
        {
            operatingMode = "COMMAND";
        }
        else
        {
            operatingMode = "TRANSPONDER";
        }
    }
    else
    {
        operatingMode = configuredMode;
    }
}

// ==================================================
// LCD CONFIGURATION
// ==================================================

void ConfigureDisplays()
{
    if (setupPanel != null) { setupPanel.ContentType = ContentType.SCRIPT; setupPanel.Script = ""; setupPanel.ScriptBackgroundColor = background; }
    if (healthPanel != null) { healthPanel.ContentType = ContentType.SCRIPT; healthPanel.Script = ""; healthPanel.ScriptBackgroundColor = background; }
    if(commandPanel != null) { commandPanel.ContentType = ContentType.SCRIPT; commandPanel.Script = ""; commandPanel.ScriptBackgroundColor = background; }
    if(network != null) { network.ContentType = ContentType.SCRIPT; network.Script = ""; network.ScriptBackgroundColor = background; }
    if (tactical != null)
    {
        tactical.ContentType = ContentType.SCRIPT;
        tactical.Script = "";
        tactical.ScriptBackgroundColor = background;
    }
    if (radar != null)
    {
        radar.ContentType =
            ContentType.SCRIPT;

        radar.Script = "";

        radar.ScriptBackgroundColor =
            background;
    }

    if (intel != null)
    {
        intel.ContentType =
            ContentType.SCRIPT;

        intel.Script = "";

        intel.ScriptBackgroundColor =
            background;
    }
}

// ==================================================
// MAIN PROGRAM
// ==================================================

public void Main(
    string argument,
    UpdateType updateSource)
{
    ProcessCommand(argument);

    double elapsed =
        Runtime.TimeSinceLastRun.TotalSeconds;

    refreshTimer += elapsed;
    iffTimer += elapsed;

    if (refreshTimer >= 10)
    {
        DiscoverBlocks();

        ConfigureDisplays();

        refreshTimer = 0;
    }

    if (iffTimer >= IFF_INTERVAL)
    {
        BroadcastIFF();

        iffTimer = 0;
    }

    renderNow = RenderDue();
    if (operatingMode == "COMMAND" || operatingMode == "RELAY")
    {
        AgeContacts(elapsed);

        if (netSim) { DrainIFF(); }
        else if (simulation) UpdateSimulation(elapsed);
        else
        {
            ReceiveIFF();
            ScanTurrets();
            ScanCameras();
        }

        NetworkTick(elapsed);
        UpdateContactInformation();
        UpdateTracking(elapsed);
        UpdateAlarm(elapsed);

        sweepAngle += 0.08f;

        if (sweepAngle >= Math.PI * 2)
            sweepAngle = 0;

        if (renderNow) DrawRadar();

        if (renderNow) DrawIntel();
        if (renderNow) DrawTactical();
    }
    else
    {
        // Discard incoming messages while
        // operating as a transponder.

        int processed = 0;

        while (iffListener.HasPendingMessage &&
            processed < 32)
        {
            iffListener.AcceptMessage();

            processed++;
        }

        NetworkTick(elapsed);
        systemStatus = "TRANSPONDER MODE";
        UpdateAlarm(elapsed);
        if (renderNow) DrawTactical();
    }

    CommandTick(elapsed);
    HealthTick(elapsed);
    SetupTick(elapsed);
    if (renderNow) DrawNetwork();
    if (renderNow) DrawCommand();
    Diagnostics();
    Echo("COMMAND: " + CommandAuthority());
    Echo(commandFeedback);
}

// ==================================================
// COMMANDS
// ==================================================

void ProcessCommand(string argument)
{
    if (string.IsNullOrWhiteSpace(argument))
        return;

    argument = argument.Trim()
        .ToLowerInvariant();

    if (SetupCommand(argument)) return;
    if (HealthCommand(argument)) return;
    if (HandleCommand(argument)) return;
    switch (argument)
    {
        case "network test": if(operatingMode == "COMMAND") { StopSimulation(); ClearNetwork(); contacts.Clear(); netSim = true; netLoss = false; netTimer = 2; } break;
        case "network loss": netLoss = true; break;
        case "network resume": netLoss = false; netTimer = 2; break;
        case "network stop": netSim = false; netLoss = false; ClearNetwork(); break;
        case "network clear": ClearNetwork(); break;
        case "network next": netPage++; break;
        case "network previous": netPage = Math.Max(0,netPage-1); break;
        case "track test": netSim = false; ClearNetwork(); StartSimulation(); break;
        case "track loss": if (simulation) simulationLoss = true; break;
        case "track resume": if (simulation) simulationLoss = false; break;
        case "track stop": StopSimulation(); break;
        case "alarm mute":
            alarmMuted = true;
            break;
        case "alarm unmute":
            alarmMuted = false;
            break;
        case "alarm test":
            alarmTesting = true;
            break;
        case "alarm reset":
            alarmTesting = false;
            break;
        case "refresh":

            Initialize();

            break;

        case "clear":

            contacts.Clear();

            nextContactId = 1;

            intelPage = 0;

            break;

        case "iff on":

            iffEnabled = true;

            SaveConfiguration();

            break;

        case "iff off":

            iffEnabled = false;

            SaveConfiguration();

            break;

        case "range 800":

            radarRange = 800;

            SaveConfiguration();

            break;

        case "range 2000":

            radarRange = 2000;

            SaveConfiguration();

            break;

        case "range 5000":

            radarRange = 5000;

            SaveConfiguration();

            break;

        case "range 10000":

            radarRange = 10000;

            SaveConfiguration();

            break;

        case "range 25000":

            radarRange = 25000;

            SaveConfiguration();

            break;

        case "range 50000":

            radarRange = 50000;

            SaveConfiguration();

            break;

        case "intel next":

            intelPage++;

            break;

        case "intel previous":

            intelPage =
                Math.Max(0, intelPage - 1);

            break;
    }
}

// ==================================================
// IFF TRANSMITTER
// ==================================================

void BroadcastIFF()
{
    if (!configValid)
    {
        iffStatus = "CONFIG ERROR";

        return;
    }

    if (!iffEnabled)
    {
        iffStatus = "DISABLED";

        return;
    }

    if (antenna == null)
    {
        iffStatus = "ANTENNA MISSING";

        return;
    }

    if (!antenna.IsWorking)
    {
        iffStatus = "ANTENNA OFFLINE";

        return;
    }

    if (!antenna.EnableBroadcasting)
    {
        iffStatus = "BROADCAST OFF";

        return;
    }

    long gridId = Me.CubeGrid.EntityId;

    long ownerId = Me.OwnerId;

    string shipName =
        Me.CubeGrid.CustomName;

    string gridType =
        Me.CubeGrid.GridSizeEnum
            .ToString()
            .ToUpperInvariant();

    Vector3D position =
        Me.CubeGrid.WorldAABB.Center;

    Vector3D velocity =
        Vector3D.Zero;

    if (reference != null)
    {
        velocity =
            reference.GetShipVelocities()
                .LinearVelocity;
    }

    var header =
        new MyTuple<long, long>(
            gridId,
            ownerId);

    var identity =
        new MyTuple<
            string,
            string,
            string,
            string>(
                shipName,
                factionName,
                factionTag,
                gridType);

    var navigation =
        new MyTuple<Vector3D, Vector3D>(
            position,
            velocity);

    var packet =
        new MyTuple<
            MyTuple<long, long>,
            MyTuple<
                string,
                string,
                string,
                string>,
            MyTuple<Vector3D, Vector3D>>(
                header,
                identity,
                navigation);

    IGC.SendBroadcastMessage(
        IFF_CHANNEL,
        packet,
        TransmissionDistance
            .TransmissionDistanceMax);

    iffTransmissions++;

    iffStatus = "TRANSMITTING";
}

// ==================================================
// IFF RECEIVER
// ==================================================

void ReceiveIFF()
{
    int processed = 0;

    while (iffListener.HasPendingMessage &&
        processed < 32)
    {
        processed++;

        MyIGCMessage message =
            iffListener.AcceptMessage();

        if (!iffEnabled || !configValid)
            continue;

        if (message.Source == IGC.Me)
            continue;

        if (!(message.Data is MyTuple<
            MyTuple<long, long>,
            MyTuple<
                string,
                string,
                string,
                string>,
            MyTuple<Vector3D, Vector3D>>))
        {
            iffRejected++;

            continue;
        }

        var packet =
            (MyTuple<
                MyTuple<long, long>,
                MyTuple<
                    string,
                    string,
                    string,
                    string>,
                MyTuple<Vector3D, Vector3D>>)
            message.Data;

        long gridId = packet.Item1.Item1;

        long ownerId = packet.Item1.Item2;

        string shipName = packet.Item2.Item1;

        string receivedFaction =
            packet.Item2.Item2;

        string receivedTag =
            packet.Item2.Item3;

        string gridType =
            packet.Item2.Item4;

        Vector3D position =
            packet.Item3.Item1;

        Vector3D velocity =
            packet.Item3.Item2;

        if (gridId == 0 ||
            localGridIds.Contains(gridId))
        {
            continue;
        }

        if (!ValidVector(position) ||
            !ValidVector(velocity))
        {
            iffRejected++;

            continue;
        }

        if (gridType != "LARGE" &&
            gridType != "SMALL")
        {
            iffRejected++;

            continue;
        }

        Contact entry = GetOrCreateContact(
            gridId);

        if (entry == null)
            continue;

        entry.OwnerId = ownerId;

        entry.Name = CleanText(
            shipName,
            60);

        entry.Faction = CleanText(
            receivedFaction,
            60);

        entry.FactionTag = CleanText(
            receivedTag,
            12).ToUpperInvariant();

        entry.GridType =
            gridType + " GRID";

        entry.IFFClassification =
            ClassifyIFF(
                ownerId,
                entry.FactionTag);

        entry.HasIFF = true;

        entry.IFFAge = 0;

        // A recent physical sensor observation
        // takes priority over reported position.

        if (!entry.HasSensor ||
            entry.SensorAge > 2)
        {
            entry.Position = position;

            entry.Velocity = velocity;
        }

        entry.Age = 0;

        iffReceived++;
    }
}

// ==================================================
// IFF CLASSIFICATION
// ==================================================

string ClassifyIFF(
    long ownerId,
    string receivedTag)
{
    // Owner and faction values are reported
    // by the transmitting programmable block.
    // They are not authenticated.

    if (ownerId != 0 &&
        ownerId == Me.OwnerId)
    {
        return "OWNED";
    }

    if (string.IsNullOrWhiteSpace(
        receivedTag))
    {
        return "UNKNOWN";
    }

    if (receivedTag == "NONE" ||
        receivedTag == "UNKNOWN")
    {
        return "UNKNOWN";
    }

    if (ContainsFaction(
        hostileFactions,
        receivedTag))
    {
        return "HOSTILE";
    }

    if (factionTag != "NONE" &&
        factionTag != "UNKNOWN" &&
        receivedTag == factionTag)
    {
        return "FRIENDLY";
    }

    if (ContainsFaction(
        friendlyFactions,
        receivedTag))
    {
        return "FRIENDLY";
    }

    if (ContainsFaction(
        neutralFactions,
        receivedTag))
    {
        return "NEUTRAL";
    }

    return "UNKNOWN";
}

bool ContainsFaction(
    string list,
    string tag)
{
    if (string.IsNullOrWhiteSpace(list))
        return false;

    string[] entries = list.Split(
        new char[] { ',', ';' },
        StringSplitOptions.RemoveEmptyEntries);

    foreach (string entry in entries)
    {
        if (entry.Trim()
            .ToUpperInvariant() == tag)
        {
            return true;
        }
    }

    return false;
}

// ==================================================
// CONTACT DATABASE
// ==================================================

Contact GetOrCreateContact(long gridId)
{
    Contact entry;

    if (contacts.TryGetValue(
        gridId,
        out entry))
    {
        return entry;
    }

    if (contacts.Count >= MAX_CONTACTS)
        return null;

    entry = new Contact();

    entry.EntityId = gridId;

    entry.ContactId = nextContactId++;

    entry.DisplayColor = unknownColor;

    entry.Reacquired = lostIds.Remove(gridId);
    contacts.Add(
        gridId,
        entry);

    return entry;
}

// ==================================================
// TURRET DETECTION
// ==================================================

void ScanTurrets()
{
    foreach (IMyLargeTurretBase turret
        in turrets)
    {
        if (!turret.IsWorking)
            continue;

        MyDetectedEntityInfo result =
            turret.GetTargetedEntity();

        if (result.IsEmpty())
            continue;

        if (ProcessDetection(
            result,
            "TURRET"))
        {
            turretHits++;
        }
    }
}

// ==================================================
// CAMERA DETECTION
// ==================================================

void ScanCameras()
{
    float pitch = scanPitch[scanIndex];

    float yaw = scanYaw[scanIndex];

    bool scanned = false;

    foreach (IMyCameraBlock camera
        in cameras)
    {
        if (!camera.IsWorking)
            continue;

        if (!camera.CanScan(CAMERA_RANGE))
            continue;

        if (Math.Abs(pitch) >
            camera.RaycastConeLimit)
            continue;

        if (Math.Abs(yaw) >
            camera.RaycastConeLimit)
            continue;

        MyDetectedEntityInfo result =
            camera.Raycast(
                CAMERA_RANGE,
                pitch,
                yaw);

        scanned = true;

        cameraScans++;

        if (result.IsEmpty())
            continue;

        if (!result.HitPosition.HasValue)
            continue;

        double distance =
            Vector3D.Distance(
                camera.GetPosition(),
                result.HitPosition.Value);

        if (double.IsNaN(distance) ||
            double.IsInfinity(distance) ||
            distance > CAMERA_RANGE + 1)
        {
            ignoredHits++;

            continue;
        }

        if (ProcessDetection(
            result,
            "CAMERA"))
        {
            cameraHits++;
        }
    }

    // Advance the scan pattern only after
    // a camera actually performs a scan.

    if (scanned)
    {
        scanIndex++;

        if (scanIndex >= scanPitch.Length)
            scanIndex = 0;
    }
}

// ==================================================
// PROCESS PHYSICAL DETECTION
// ==================================================

bool ProcessDetection(
    MyDetectedEntityInfo result,
    string source)
{
    if (result.IsEmpty())
        return false;

    if (result.Type !=
            MyDetectedEntityType.LargeGrid &&
        result.Type !=
            MyDetectedEntityType.SmallGrid)
    {
        ignoredHits++;

        return false;
    }

    if (localGridIds.Contains(
        result.EntityId))
    {
        ignoredHits++;

        return false;
    }

    if (!ValidVector(result.Position) ||
        !ValidVector(result.Velocity))
    {
        ignoredHits++;

        return false;
    }

    Contact entry = GetOrCreateContact(
        result.EntityId);

    if (entry == null)
        return false;

    // Preserve the actual ship name
    // received through IFF.

    if (!entry.HasIFF)
    {
        entry.Name = CleanText(
            result.Name,
            60);
    }

    entry.Position = result.Position;

    entry.Velocity = result.Velocity;

    entry.GridType =
        result.Type ==
        MyDetectedEntityType.LargeGrid
        ? "LARGE GRID"
        : "SMALL GRID";

    entry.SensorClassification =
        GetClassification(
            result.Relationship.ToString());

    entry.SensorSource = source;

    entry.HasSensor = true;

    entry.SensorAge = 0;

    entry.Age = 0;

    return true;
}

// ==================================================
// SENSOR CLASSIFICATION
// ==================================================

string GetClassification(string relation)
{
    switch (relation)
    {
        case "Enemies":

            return "HOSTILE";

        case "FactionShare":
        case "Friends":

            return "FRIENDLY";

        case "Owner":

            return "OWNED";

        case "Neutral":

            return "NEUTRAL";

        case "NoOwnership":

            return "UNOWNED";

        default:

            return "UNKNOWN";
    }
}

// ==================================================
// CONTACT COLORS
// ==================================================

Color GetContactColor(
    string classification)
{
    switch (classification)
    {
        case "HOSTILE":

            return hostileColor;

        case "FRIENDLY":

            return friendlyColor;

        case "OWNED":

            return ownedColor;

        case "NEUTRAL":

            return neutralColor;

        case "UNOWNED":

            return unownedColor;

        default:

            return unknownColor;
    }
}

Color GetFadedColor(Contact entry)
{
    float freshness =
        1f - (float)(
            entry.Age / CONTACT_TIMEOUT);

    byte alpha = (byte)Math.Max(
        70,
        255 * freshness);

    return new Color(
        entry.DisplayColor.R,
        entry.DisplayColor.G,
        entry.DisplayColor.B,
        alpha);
}

// ==================================================
// CONTACT EXPIRATION
// ==================================================

void AgeContacts(double elapsed)
{
    expiredContacts.Clear();

    foreach (
        KeyValuePair<long, Contact> pair
        in contacts)
    {
        Contact entry = pair.Value;

        entry.Age += elapsed;

        entry.SensorAge += elapsed;

        entry.IFFAge += elapsed;
        entry.RemoteAge += elapsed;

        if (entry.SensorAge >
            CONTACT_TIMEOUT)
        {
            entry.HasSensor = false;
        }

        if (entry.IFFAge >
            CONTACT_TIMEOUT)
        {
            entry.HasIFF = false;

            entry.Faction = "UNKNOWN";

            entry.FactionTag = "NONE";
        }

        if (entry.Age > CONTACT_TIMEOUT ||
            localGridIds.Contains(
                entry.EntityId))
        {
            expiredContacts.Add(
                pair.Key);
        }
    }

    foreach (long id in expiredContacts)
    {
        if (lostIds.Count >= 128) lostIds.Clear();
        lostIds.Add(id);
        lastLost = contacts[id].Name;
        contacts.Remove(id);
    }
}

// ==================================================
// REFERENCE POSITION
// ==================================================

Vector3D GetOrigin()
{
    if (reference != null)
    {
        return reference.GetPosition();
    }

    return Me.GetPosition();
}

MatrixD GetOrientation()
{
    if (reference != null)
    {
        return reference.WorldMatrix;
    }

    return Me.WorldMatrix;
}

// ==================================================
// UPDATE CONTACT INFORMATION
// ==================================================

void UpdateContactInformation()
{
    hostileCount = 0;
    friendlyCount = 0;
    ownedCount = 0;
    neutralCount = 0;
    unknownCount = 0;
    unownedCount = 0;
    iffContactCount = 0;

    sortedContacts.Clear();

    Vector3D origin = GetOrigin();

    MatrixD orientation =
        GetOrientation();

    foreach (Contact entry
        in contacts.Values)
    {
        // Physical sensor classifications
        // take priority over IFF claims.

        if (entry.HasSensor)
        {
            entry.Classification =
                entry.SensorClassification;
        }
        else if (entry.HasIFF)
        {
            entry.Classification =
                entry.IFFClassification;
        }
        else if (entry.RemoteAge <= CONTACT_TIMEOUT) { entry.Classification = entry.RemoteClass; }
        else
        {
            entry.Classification =
                "UNKNOWN";
        }

        if (entry.HasSensor &&
            entry.HasIFF)
        {
            entry.Source =
                entry.SensorSource + "+IFF";
        }
        else if (entry.HasSensor)
        {
            entry.Source =
                entry.SensorSource;
        }
        else if (entry.HasIFF)
        {
            entry.Source = "IFF";
        }
        else
        {
            entry.Source = entry.RemoteAge <= CONTACT_TIMEOUT ? "NET:" + Shorten(entry.RemoteNode,12) : "MEMORY";
        }

        if (entry.HasIFF)
            iffContactCount++;

        entry.DisplayColor =
            GetContactColor(
                entry.Classification);

        Vector3D relative =
            entry.Position - origin;

        entry.Distance =
            relative.Length();

        entry.Speed =
            entry.Velocity.Length();

        double forward =
            Vector3D.Dot(
                relative,
                orientation.Forward);

        double right =
            Vector3D.Dot(
                relative,
                orientation.Right);

        double up =
            Vector3D.Dot(
                relative,
                orientation.Up);

        double bearing =
            Math.Atan2(right, forward)
            * 180 / Math.PI;

        if (bearing < 0)
            bearing += 360;

        entry.Bearing = bearing;

        double horizontal =
            Math.Sqrt(
                forward * forward +
                right * right);

        entry.Elevation =
            Math.Atan2(up, horizontal)
            * 180 / Math.PI;

        switch (entry.Classification)
        {
            case "HOSTILE":

                hostileCount++;

                break;

            case "FRIENDLY":

                friendlyCount++;

                break;

            case "OWNED":

                ownedCount++;

                break;

            case "NEUTRAL":

                neutralCount++;

                break;

            case "UNOWNED":

                unownedCount++;

                break;

            default:

                unknownCount++;

                break;
        }

        sortedContacts.Add(entry);
    }

    // Hostiles first, then nearest contacts.

    sortedContacts.Sort(
        (a, b) =>
        {
            bool aHostile =
                a.Classification ==
                    "HOSTILE";

            bool bHostile =
                b.Classification ==
                    "HOSTILE";

            if (aHostile != bHostile)
                return aHostile ? -1 : 1;

            return a.Distance.CompareTo(
                b.Distance);
        });

    if (hostileCount > 0)
    {
        systemStatus = "HOSTILE CONTACTS";
    }
    else if (contacts.Count > 0)
    {
        systemStatus = "CONTACTS DETECTED";
    }
    else
    {
        systemStatus = "SYSTEM ONLINE";
    }
}

// ==================================================
// GRAPHICAL RADAR
// ==================================================

void DrawRadar()
{
    if (radar == null)
        return;

    Vector2 size = radar.SurfaceSize;

    Vector2 offset =
        (radar.TextureSize - size) / 2f;

    Vector2 center = offset +
        new Vector2(
            size.X * 0.5f,
            size.Y * 0.53f);

    float radius =
        Math.Min(size.X, size.Y) * 0.34f;

    using (var frame = radar.DrawFrame())
    {
        frame.Add(new MySprite(
            SpriteType.TEXTURE,
            "SquareSimple",
            offset + size / 2f,
            size,
            background));

        DrawText(
            frame,
            "A.E.G.I.S.",
            offset + new Vector2(
                size.X / 2f,
                size.Y * 0.025f),
            primary,
            1.2f);

        DrawText(
            frame,
            "TACTICAL RADAR SYSTEM",
            offset + new Vector2(
                size.X / 2f,
                size.Y * 0.105f),
            secondary,
            0.55f);

        // Radar rings.

        for (int i = 1; i <= 4; i++)
        {
            float r = radius * i / 4f;

            frame.Add(new MySprite(
                SpriteType.TEXTURE,
                "CircleHollow",
                center,
                new Vector2(
                    r * 2,
                    r * 2),
                gridColor));
        }

        DrawLine(
            frame,
            center - new Vector2(radius, 0),
            center + new Vector2(radius, 0),
            gridColor,
            1);

        DrawLine(
            frame,
            center - new Vector2(0, radius),
            center + new Vector2(0, radius),
            gridColor,
            1);

        DrawText(
            frame,
            "FWD",
            center + new Vector2(
                0, -radius - 20),
            primary,
            0.55f);

        DrawText(
            frame,
            "AFT",
            center + new Vector2(
                0, radius + 4),
            secondary,
            0.55f);

        DrawText(
            frame,
            "P",
            center + new Vector2(
                -radius - 15, -8),
            secondary,
            0.55f);

        DrawText(
            frame,
            "S",
            center + new Vector2(
                radius + 15, -8),
            secondary,
            0.55f);

        // Animated radar sweep.

        for (int i = 0; i < 15; i++)
        {
            float angle =
                sweepAngle - i * 0.035f;

            Vector2 endpoint =
                center +
                new Vector2(
                    (float)Math.Cos(angle),
                    (float)Math.Sin(angle))
                * radius;

            Color sweepColor =
                new Color(
                    40,
                    255,
                    150,
                    (byte)(220 - i * 14));

            DrawLine(
                frame,
                center,
                endpoint,
                sweepColor,
                2);
        }

        // Own ship marker.

        frame.Add(new MySprite(
            SpriteType.TEXTURE,
            "Triangle",
            center,
            new Vector2(12, 18),
            primary));

        Vector3D origin =
            GetOrigin();

        MatrixD orientation =
            GetOrientation();

        foreach (Contact entry
            in sortedContacts)
        {
            Vector3D relative =
                entry.Position - origin;

            double forward =
                Vector3D.Dot(
                    relative,
                    orientation.Forward);

            double right =
                Vector3D.Dot(
                    relative,
                    orientation.Right);

            Vector2 markerOffset =
                new Vector2(
                    (float)(right / radarRange),
                    (float)(-forward / radarRange))
                * radius;

            bool outsideRange =
                markerOffset.Length() >
                    radius;

            if (outsideRange)
            {
                markerOffset =
                    Vector2.Normalize(
                        markerOffset)
                    * radius;
            }

            Vector2 marker =
                center + markerOffset;

            Color markerColor =
                GetFadedColor(entry);

            // Hollow marker for IFF-only
            // contacts or off-scale contacts.

            string markerType =
                !entry.HasSensor ||
                outsideRange
                ? "CircleHollow"
                : "Circle";

            frame.Add(new MySprite(
                SpriteType.TEXTURE,
                markerType,
                marker,
                new Vector2(12, 12),
                markerColor));

            DrawText(
                frame,
                entry.ContactId.ToString("000"),
                marker + new Vector2(0, 8),
                markerColor,
                0.45f);

            Vector3D rv = entry.RelativeVelocity;
            Vector2 arrow = new Vector2((float)Vector3D.Dot(rv, orientation.Right),
                (float)-Vector3D.Dot(rv, orientation.Forward));
            if (arrow.Length() > 0.5f)
            {
                Vector2 dir = Vector2.Normalize(arrow);
                Vector2 tip = marker + dir * 24f;
                Vector2 side = new Vector2(-dir.Y, dir.X);
                DrawLine(frame, marker, tip, markerColor, 2f);
                DrawLine(frame, tip, tip - dir * 7f + side * 4f, markerColor, 2f);
                DrawLine(frame, tip, tip - dir * 7f - side * 4f, markerColor, 2f);
            }
            string rangeText =
                FormatDistance(
                    entry.Distance);

            if (outsideRange)
                rangeText = ">" + rangeText;

            DrawText(
                frame,
                rangeText,
                marker + new Vector2(0, 23),
                markerColor,
                0.35f);
        }

        Color statusColor = alertColor;

        DrawText(
            frame,
            ((simulation || netSim) ? "SIM | " : "") + "DEFCON " + defconLevel + " | " + AlarmStatus(),
            offset + new Vector2(
                size.X / 2f,
                size.Y * 0.90f),
            statusColor,
            0.65f);

        string bottomStatus =
            "C:" + contacts.Count +
            " H:" + hostileCount +
            " IFF:" + iffContactCount +
            " | " +
            FormatDistance(radarRange);

        DrawText(
            frame,
            bottomStatus,
            offset + new Vector2(
                size.X / 2f,
                size.Y * 0.955f),
            statusColor,
            0.45f);
    }
}

// ==================================================
// MULTICOLORED INTELLIGENCE LCD
// ==================================================

void DrawIntel()
{
    if (intel == null)
        return;

    Vector2 size =
        intel.SurfaceSize;

    Vector2 offset =
        (intel.TextureSize - size) / 2f;

    float scale =
        Math.Min(
            size.X / 512f,
            size.Y / 512f);

    float left =
        offset.X + 12 * scale;

    float top =
        offset.Y + 8 * scale;

    float lineHeight =
        17 * scale;

    float fontSize =
        0.55f * scale;

    int contactsPerPage = 4;

    int totalPages = Math.Max(
        1,
        (sortedContacts.Count +
            contactsPerPage - 1)
        / contactsPerPage);

    if (intelPage >= totalPages)
        intelPage = 0;

    int firstContact =
        intelPage * contactsPerPage;

    using (var frame = intel.DrawFrame())
    {
        frame.Add(new MySprite(
            SpriteType.TEXTURE,
            "SquareSimple",
            offset + size / 2f,
            size,
            background));

        DrawText(
            frame,
            (simulation || netSim) ? "AEGIS INTEL [SIM]" : "A.E.G.I.S. INTEL",
            offset + new Vector2(
                size.X / 2,
                8 * scale),
            primary,
            0.85f * scale);

        float y = top + 32 * scale;

        IntelLine(
            frame,
            "DEFCON " + defconLevel + " | " + AlarmStatus(),
            left,
            ref y,
            alertColor,
            fontSize,
            lineHeight);

        IntelLine(
            frame,
            "IFF: " + iffStatus,
            left,
            ref y,
            iffStatus == "TRANSMITTING"
                ? friendlyColor
                : unknownColor,
            fontSize,
            lineHeight);

        IntelLine(
            frame,
            "CONTACTS: " +
            contacts.Count +
            "   IFF: " +
            iffContactCount,
            left,
            ref y,
            primary,
            fontSize,
            lineHeight);

        // Individually colored totals.

        IntelLine(
            frame,
            "HOSTILE: " + hostileCount,
            left,
            ref y,
            hostileColor,
            fontSize,
            lineHeight);

        IntelLine(
            frame,
            "FRIENDLY: " + friendlyCount,
            left,
            ref y,
            friendlyColor,
            fontSize,
            lineHeight);

        IntelLine(
            frame,
            "OWNED: " + ownedCount,
            left,
            ref y,
            ownedColor,
            fontSize,
            lineHeight);

        IntelLine(
            frame,
            "NEUTRAL: " + neutralCount,
            left,
            ref y,
            neutralColor,
            fontSize,
            lineHeight);

        IntelLine(
            frame,
            "UNKNOWN: " + unknownCount +
            "  UNOWNED: " + unownedCount,
            left,
            ref y,
            unknownColor,
            fontSize,
            lineHeight);

        IntelDivider(
            frame,
            left,
            y,
            size.X - 24 * scale);

        y += 6 * scale;

        if (sortedContacts.Count == 0)
        {
            IntelLine(
                frame,
                "NO CONTACTS DETECTED",
                left,
                ref y,
                primary,
                fontSize,
                lineHeight);
        }

        // Contact list.

        for (
            int i = firstContact;
            i < sortedContacts.Count &&
            i < firstContact + contactsPerPage;
            i++)
        {
            Contact entry =
                sortedContacts[i];

            Color color =
                GetFadedColor(entry);

            string verification =
                entry.HasSensor
                ? ""
                : "*";

            IntelLine(
                frame,
                "[" +
                entry.ContactId.ToString("000") +
                "] " +
                entry.Classification +
                verification +
                " | " +
                FormatDistance(
                    entry.Distance),
                left,
                ref y,
                color,
                fontSize,
                lineHeight);

            IntelLine(
                frame,
                "  " +
                Shorten(entry.Name, 30),
                left,
                ref y,
                color,
                fontSize,
                lineHeight);

            IntelLine(
                frame,
                "  FACTION: " +
                Shorten(
                    entry.Faction,
                    24),
                left,
                ref y,
                color,
                fontSize,
                lineHeight);

            IntelLine(
                frame,
                "  BRG:" +
                entry.Bearing.ToString("000") +
                " SPD:" +
                entry.Speed.ToString("0.0") +
                "m/s " +
                entry.Source,
                left,
                ref y,
                color,
                0.48f * scale,
                lineHeight);

            y += 3 * scale;
        }

        DrawText(
            frame,
            "* REMOTE / IFF UNVERIFIED",
            offset + new Vector2(
                size.X / 2,
                size.Y - 30 * scale),
            secondary,
            0.40f * scale);

        DrawText(
            frame,
            "PAGE " +
            (intelPage + 1) +
            "/" +
            totalPages +
            " | AEGIS V" +
            VERSION,
            offset + new Vector2(
                size.X / 2,
                size.Y - 16 * scale),
            primary,
            0.45f * scale);
    }
}

// ==================================================
// INTEL DRAWING HELPERS
// ==================================================

void IntelLine(
    MySpriteDrawFrame frame,
    string text,
    float x,
    ref float y,
    Color color,
    float scale,
    float lineHeight)
{
    MySprite sprite =
        MySprite.CreateText(
            text,
            "Monospace",
            color,
            scale,
            TextAlignment.LEFT);

    sprite.Position =
        new Vector2(x, y);

    frame.Add(sprite);

    y += lineHeight;
}

void IntelDivider(
    MySpriteDrawFrame frame,
    float x,
    float y,
    float width)
{
    DrawLine(
        frame,
        new Vector2(x, y),
        new Vector2(x + width, y),
        gridColor,
        1);
}

// ==================================================
// DIAGNOSTICS
// ==================================================

void Diagnostics()
{
    Echo("AEGIS V" + VERSION);
    Echo("NETWORK NODES: " + nodes.Count + " | " + NetStatus());
    Echo("SIMULATION: " + (simulation || netSim));
    Echo("LAST LOST: " + lastLost);
    Echo("TACTICAL: " + (tactical != null ? "ONLINE" : "NOT INSTALLED"));
    Echo("ALARM: " + AlarmStatus());
    Echo("SOUND BLOCKS: " + alarmBlocks.Count);
    Echo("WARNING LIGHTS: " + warningLights.Count);

    Echo("========================");

    Echo("MODE: " + operatingMode);

    Echo("SHIP: " +
        Me.CubeGrid.CustomName);

    Echo("FACTION: " + factionName);

    Echo("TAG: " + factionTag);

    Echo("OWNER ID: " + Me.OwnerId);

    Echo("------------------------");

    Echo("RADAR: " +
        (radar != null
            ? "ONLINE"
            : "NOT INSTALLED"));

    Echo("INTEL: " +
        (intel != null
            ? "ONLINE"
            : "NOT INSTALLED"));

    Echo("REFERENCE: " +
        (reference != null
            ? "CONNECTED"
            : "PB FALLBACK"));

    Echo("TURRETS: " + turrets.Count);

    Echo("CAMERAS: " + cameras.Count);

    Echo("------------------------");

    Echo("IFF STATUS: " + iffStatus);

    Echo("IFF SENT: " +
        iffTransmissions);

    Echo("IFF RECEIVED: " +
        iffReceived);

    Echo("IFF REJECTED: " +
        iffRejected);

    Echo("IFF CONTACTS: " +
        iffContactCount);

    if (antenna != null)
    {
        Echo("ANTENNA RANGE: " +
            FormatDistance(
                antenna.Radius));
    }

    Echo("------------------------");

    Echo("TURRET HITS: " + turretHits);

    Echo("CAMERA HITS: " + cameraHits);

    Echo("CAMERA SCANS: " + cameraScans);

    Echo("IGNORED: " + ignoredHits);

    Echo("------------------------");

    Echo("CONTACTS: " + contacts.Count);

    Echo("HOSTILE: " + hostileCount);

    Echo("FRIENDLY: " + friendlyCount);

    Echo("OWNED: " + ownedCount);

    Echo("NEUTRAL: " + neutralCount);

    Echo("UNKNOWN: " + unknownCount);

    Echo("UNOWNED: " + unownedCount);

    Echo("------------------------");

    Echo("RADAR RANGE: " +
        FormatDistance(radarRange));

    Echo("STATUS: " + systemStatus);

    foreach (Contact entry
        in sortedContacts)
    {
        Echo(
            entry.ContactId.ToString("000") +
            " | " +
            entry.Classification +
            " | " +
            entry.Name +
            " | " +
            FormatDistance(
                entry.Distance) +
            " | " +
            entry.Source);
    }
}

// ==================================================
// UTILITY FUNCTIONS
// ==================================================

bool ValidVector(Vector3D vector)
{
    return
        !double.IsNaN(vector.X) &&
        !double.IsNaN(vector.Y) &&
        !double.IsNaN(vector.Z) &&
        !double.IsInfinity(vector.X) &&
        !double.IsInfinity(vector.Y) &&
        !double.IsInfinity(vector.Z);
}

string CleanText(
    string text,
    int maximum)
{
    if (string.IsNullOrWhiteSpace(text))
        return "UNKNOWN";

    text = text.Replace(
        "\n", " ");

    text = text.Replace(
        "\r", " ");

    return Shorten(
        text.Trim(),
        maximum);
}

string Shorten(
    string text,
    int maximum)
{
    if (string.IsNullOrEmpty(text))
        return "UNKNOWN";

    if (text.Length <= maximum)
        return text;

    return text.Substring(
        0,
        maximum - 3) + "...";
}

string FormatDistance(double distance)
{
    if (distance >= 1000)
    {
        return
            (distance / 1000)
                .ToString("0.00") +
            "km";
    }

    return distance.ToString("0") +
        "m";
}

// ==================================================
// DRAW LINE
// ==================================================

void DrawLine(
    MySpriteDrawFrame frame,
    Vector2 start,
    Vector2 end,
    Color color,
    float thickness)
{
    Vector2 difference =
        end - start;

    float length =
        difference.Length();

    float rotation =
        (float)Math.Atan2(
            difference.Y,
            difference.X);

    MySprite line =
        new MySprite(
            SpriteType.TEXTURE,
            "SquareSimple",
            (start + end) / 2f,
            new Vector2(
                length,
                thickness),
            color);

    line.RotationOrScale =
        rotation;

    frame.Add(line);
}

// ==================================================
// DRAW TEXT
// ==================================================

void DrawText(
    MySpriteDrawFrame frame,
    string text,
    Vector2 position,
    Color color,
    float scale)
{
    MySprite sprite =
        MySprite.CreateText(
            text,
            "Monospace",
            color,
            scale,
            TextAlignment.CENTER);

    sprite.Position =
        position;

    frame.Add(sprite);
}

// ==================================================
// END BASE MODULE
// ==================================================

// ==================================================
// INTEGRATED ALARM SYSTEM
// ==================================================
List<IMySoundBlock> alarmBlocks = new List<IMySoundBlock>();
List<IMyLightingBlock> warningLights = new List<IMyLightingBlock>();
HashSet<long> playingAlarms = new HashSet<long>();
List<IMySoundBlock> previousAlarms = new List<IMySoundBlock>();
int defconLevel = 5;
bool alarmMuted = false;
bool alarmTesting = false;
bool alarmRequested = false;
Color alertColor = new Color(40, 255, 80);
double alarmRepeat = 0;

void DiscoverAlarmBlocks()
{
    previousAlarms.Clear();
    previousAlarms.AddRange(alarmBlocks);
    alarmBlocks.Clear();
    warningLights.Clear();
    GridTerminalSystem.GetBlocksOfType(alarmBlocks, b =>
        b.IsSameConstructAs(Me) && b.CustomName.StartsWith("[AEGIS] Alarm"));
    GridTerminalSystem.GetBlocksOfType(warningLights, b =>
        b.IsSameConstructAs(Me) && b.CustomName.StartsWith("[AEGIS] Warning"));
    foreach (var b in previousAlarms)
    {
        if (!alarmBlocks.Contains(b))
        {
            b.Stop();
            playingAlarms.Remove(b.EntityId);
        }
    }
}

string AlarmStatus()
{
    if (operatingMode != "COMMAND") return "STANDBY";
    if (alarmMuted) return "MUTED";
    if (alarmTesting) return "TEST";
    if (alarmRequested) return alarmBlocks.Count == 0 ? "NO SIREN" : "ALARM";
    return defconLevel == 5 ? "ALL CLEAR" : "HOSTILE";
}

void UpdateAlarm(double elapsed)
{
    double nearest = double.PositiveInfinity;
    bool command = operatingMode == "COMMAND";
    if (command)
        foreach (Contact c in contacts.Values)
            if (c.Classification == "HOSTILE")
                nearest = Math.Min(nearest, c.Distance);
    defconLevel = !command ? 5 : alarmTesting || nearest <= 300 ? 1 :
        nearest <= 800 ? 2 : nearest <= 2000 ? 3 :
        !double.IsInfinity(nearest) ? 4 : 5;
    alertColor = defconLevel == 1 ? hostileColor :
        defconLevel == 2 ? unownedColor : defconLevel == 3 ? unknownColor :
        defconLevel == 4 ? ownedColor : friendlyColor;
    float blink = defconLevel == 1 ? 0.3f : defconLevel == 2 ? 0.7f :
        defconLevel == 3 ? 1.5f : 0f;
    foreach (var light in warningLights)
    {
        light.Enabled = command;
        light.Color = alertColor;
        light.BlinkIntervalSeconds = blink;
        light.BlinkLength = 50f;
    }
    alarmRequested = command && !alarmMuted && defconLevel <= 2;
    alarmRepeat += elapsed;
    foreach (var alarm in alarmBlocks)
    {
        if (!alarmRequested)
        {
            if (playingAlarms.Remove(alarm.EntityId)) alarm.Stop();
            continue;
        }
        alarm.Enabled = true;
        if (!alarm.IsWorking)
        {
            playingAlarms.Remove(alarm.EntityId);
            continue;
        }
        if (playingAlarms.Add(alarm.EntityId) || alarmRepeat >= 60)
            alarm.Play();
    }
    if (alarmRepeat >= 60) alarmRepeat = 0;
}


// ==================================================
// TACTICAL LCD - V0.5.1
// ==================================================
void DrawTactical()
{
    if (tactical == null) return;
    Vector2 size = tactical.SurfaceSize;
    Vector2 offset = (tactical.TextureSize - size) / 2f;
    float scale = Math.Min(size.X / 512f, size.Y / 512f);
    float left = offset.X + (size.X - 512f * scale) / 2f + 14f * scale;
    float top = offset.Y + (size.Y - 512f * scale) / 2f;
    float y = top + 100f * scale;
    float line = 15f * scale;
    float font = 0.55f * scale;
    bool command = operatingMode == "COMMAND";
    Contact threat = null;
    if (command)
        foreach (Contact c in sortedContacts)
            if (c.Classification == "HOSTILE") { threat = c; break; }
    string readiness = !command ? "TRANSPONDER STANDBY" : alarmTesting ? "ALARM TEST" :
        defconLevel == 1 ? "CRITICAL ALERT" : defconLevel == 2 ? "HIGH ALERT" :
        defconLevel == 3 ? "ELEVATED ALERT" : defconLevel == 4 ? "HOSTILE DETECTED" : "NO HOSTILES DETECTED";
    int workingLights = 0, workingAlarms = 0;
    foreach (var b in warningLights) if (b.IsWorking) workingLights++;
    foreach (var b in alarmBlocks) if (b.IsWorking) workingAlarms++;
    using (var frame = tactical.DrawFrame())
    {
        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", offset + size / 2f, size, background));
        DrawText(frame, (simulation || netSim) ? "AEGIS TACTICAL [SIM]" : "A.E.G.I.S. TACTICAL", new Vector2(offset.X + size.X / 2f, top + 8f * scale), primary, 0.85f * scale);
        DrawText(frame, command ? "DEFCON " + defconLevel : "STANDBY", new Vector2(offset.X + size.X / 2f, top + 34f * scale), alertColor, 1.2f * scale);
        DrawText(frame, readiness, new Vector2(offset.X + size.X / 2f, top + 72f * scale), alertColor, font);
        IntelLine(frame, "HOSTILE: " + (command ? hostileCount : 0), left, ref y, hostileColor, font, line);
        IntelLine(frame, "FRIENDLY: " + (command ? friendlyCount : 0), left, ref y, friendlyColor, font, line);
        IntelLine(frame, "OWNED: " + (command ? ownedCount : 0), left, ref y, ownedColor, font, line);
        IntelLine(frame, "NEUTRAL: " + (command ? neutralCount : 0), left, ref y, neutralColor, font, line);
        IntelDivider(frame, left, y, 484f * scale); y += 6f * scale;
        IntelLine(frame, "PRIORITY THREAT", left, ref y, primary, font, line);
        if (threat != null)
        {
            IntelLine(frame, "ID " + threat.ContactId.ToString("000") + " | " + Shorten(threat.Name, 25), left, ref y, hostileColor, font, line);
            IntelLine(frame, "FACTION: " + Shorten(threat.Faction, 25), left, ref y, hostileColor, font, line);
            IntelLine(frame, "RANGE: " + FormatDistance(threat.Distance), left, ref y, hostileColor, font, line);
            IntelLine(frame, "BRG: " + threat.Bearing.ToString("000") + "  EL: " + threat.Elevation.ToString("+0;-0;0"), left, ref y, hostileColor, font, line);
            IntelLine(frame, "SPEED: " + threat.Speed.ToString("0.0") + " m/s", left, ref y, hostileColor, font, line);
            IntelLine(frame, "TRACK: " + threat.Track + " | " + threat.Source, left, ref y, hostileColor, font, line);
            IntelLine(frame, "CLOSING: " + threat.Closing.ToString("0.0") + " m/s", left, ref y, hostileColor, font, line);
            IntelLine(frame, "MOVE: " + threat.Movement, left, ref y, hostileColor, font, line);
            IntelLine(frame, "CPA: " + FormatDistance(threat.CPA) + " IN " + threat.TCPA.ToString("0") + "s", left, ref y, hostileColor, font, line);
            IntelLine(frame, "HISTORY: " + threat.History.Count + " SAMPLES", left, ref y, hostileColor, font, line);
        }
        else IntelLine(frame, "NO HOSTILE CONTACT", left, ref y, secondary, font, line);
        y = top + 350f * scale;
        IntelDivider(frame, left, y, 484f * scale); y += 6f * scale;
        IntelLine(frame, "WARNING SYSTEMS", left, ref y, primary, font, line);
        IntelLine(frame, "SIREN: " + (alarmMuted ? "MUTED" : alarmRequested ? (workingAlarms > 0 ? "REQUESTED" : "UNAVAILABLE") : "OFF"), left, ref y, alertColor, font, line);
        IntelLine(frame, "SOUND BLOCKS: " + workingAlarms + "/" + alarmBlocks.Count, left, ref y, primary, font, line);
        IntelLine(frame, "LIGHTS: " + workingLights + "/" + warningLights.Count + " WORKING", left, ref y, primary, font, line);
        IntelLine(frame, "IFF: " + iffStatus, left, ref y, primary, font, line);
        IntelLine(frame, "IFF CONTACTS: " + (command ? iffContactCount : 0), left, ref y, primary, font, line);
        IntelLine(frame, "LAST LOST: " + Shorten(lastLost, 25), left, ref y, secondary, font, line);
        DrawText(frame, "AEGIS V" + VERSION, new Vector2(offset.X + size.X / 2f, top + 488f * scale), secondary, 0.45f * scale);
    }
}

// V0.6 TRACKING AND LOCAL SIMULATION
bool simulation = false, simulationLoss = false;
double simTime = 0;
HashSet<long> lostIds = new HashSet<long>();
string lastLost = "NONE";
void UpdateTracking(double elapsed)
{
    Vector3D own = reference == null ? Vector3D.Zero : reference.GetShipVelocities().LinearVelocity;
    foreach (Contact c in contacts.Values)
    {
        Vector3D r = c.Position - GetOrigin();
        Vector3D v = c.Velocity - own;
        c.RelativeVelocity = v;
        c.Closing = c.Distance > 0.01 ? -Vector3D.Dot(r,v)/c.Distance : 0;
        c.Movement = c.Closing > 0.5 ? "APPROACHING" : c.Closing < -0.5 ? "DEPARTING" : "STEADY RANGE";
        double vv = v.LengthSquared();
        c.TCPA = vv > 0.01 ? Math.Max(0, -Vector3D.Dot(r,v)/vv) : 0;
        c.CPA = (r + v*c.TCPA).Length();
        c.Track = c.Age > 5 ? "STALE" : c.Reacquired ? "REACQUIRED" : c.HasSensor && c.SensorAge <= 5 ? "LIVE" : c.HasIFF && c.IFFAge <= 5 ? "IFF ONLY" : c.RemoteAge <= 5 ? "REMOTE" : "STALE";
        c.HistoryTimer += elapsed;
        if (c.Age <= 1 && (c.History.Count == 0 || c.HistoryTimer >= 1))
        {
            if (c.History.Count >= 12) c.History.RemoveAt(0);
            c.History.Add(c.Position);
            c.HistoryTimer = 0;
        }
    }
}
void StartSimulation()
{
    if (operatingMode != "COMMAND") return;
    contacts.Clear(); lostIds.Clear(); lastLost = "NONE";
    simulation = true; simulationLoss = false; simTime = 0;
}
void StopSimulation()
{
    if (!simulation) return;
    simulation = false; simulationLoss = false;
    contacts.Clear(); lostIds.Clear(); lastLost = "NONE";
}
void UpdateSimulation(double elapsed)
{
    int n = 0;
    while (iffListener.HasPendingMessage && n++ < 32) iffListener.AcceptMessage();
    if (simulationLoss) return;
    simTime += elapsed;
    MatrixD m = GetOrientation();
    Vector3D own = reference == null ? Vector3D.Zero : reference.GetShipVelocities().LinearVelocity;
    double t = simTime % 60;
    Contact c = GetOrCreateContact(-10001);
    if (c == null) return;
    c.Name = "SIMULATED CONTACT";
    c.Faction = "SIMULATION";
    c.GridType = "LARGE GRID";
    c.Position = GetOrigin() + m.Forward * (900 - 30*t) + m.Right * 100;
    c.Velocity = own - m.Forward * 30;
    c.HasSensor = true; c.SensorAge = 0; c.Age = 0;
    c.SensorClassification = "HOSTILE"; c.SensorSource = "SIM";
}

// V0.7 NETWORK: direct observations only; no rebroadcast loops.
IMyTextPanel network;
IMyBroadcastListener netListener;
class NetNode { public string Name, Mode; public Vector3D Position; public double Age; public int Count; }
Dictionary<long,NetNode> nodes = new Dictionary<long,NetNode>();
bool netSim, netLoss;
double netTimer;
int netPage;
void DrainIFF() { int n=0; while(iffListener.HasPendingMessage && n++<32) iffListener.AcceptMessage(); }
bool NetReady() { return configValid && iffEnabled && antenna != null && antenna.IsWorking && antenna.EnableBroadcasting; }
string NetStatus() { return netSim ? "SIMULATION" : NetReady() ? "ONLINE" : "OFFLINE"; }
void ClearNetwork() {
    nodes.Clear(); netPage=0;
    var remove = new List<long>();
    foreach(var c in contacts.Values) { c.RemoteAge=9999; if(!c.HasSensor && !c.HasIFF) remove.Add(c.EntityId); }
    foreach(long id in remove) contacts.Remove(id);
}
void NodeReport(long id,string name,string mode,Vector3D pos,int count) {
    if(!ValidVector(pos)) return;
    NetNode node;
    if(!nodes.TryGetValue(id,out node)) { if(nodes.Count>=64) return; node=new NetNode(); nodes.Add(id,node); }
    node.Name=CleanText(name,30); node.Mode=CleanText(mode,16); node.Position=pos; node.Count=count; node.Age=0;
}
void RemoteReport(long sender,long id,string name,string classification,string type,Vector3D pos,Vector3D vel) {
    NetNode node;
    if(!nodes.TryGetValue(sender,out node) || node.Age>10 || id==0 || localGridIds.Contains(id) || !ValidVector(pos) || !ValidVector(vel)) return;
    if(type!="LARGE GRID" && type!="SMALL GRID") return;
    if(classification!="HOSTILE" && classification!="NEUTRAL" && classification!="UNOWNED") classification="UNKNOWN";
    Contact c=GetOrCreateContact(id); if(c==null) return;
    c.RemoteAge=0; c.RemoteClass=classification; c.RemoteNode=node.Name;
    if(!c.HasSensor && !c.HasIFF) { c.Name=CleanText(name,60); c.GridType=type; c.Position=pos; c.Velocity=vel; c.Age=0; }
}
void NetworkTick(double elapsed) {
    foreach(var node in nodes.Values) node.Age+=elapsed;
    var old=new List<long>(); foreach(var pair in nodes) if(pair.Value.Age>300) old.Add(pair.Key); foreach(long id in old) nodes.Remove(id);
    int n=0;
    while(netListener.HasPendingMessage && n++<32) {
        var msg=netListener.AcceptMessage();
        if(netSim || simulation || !NetReady() || msg.Source==IGC.Me) continue;
        if(msg.Data is MyTuple<long,string,string,Vector3D,int>) {
            var h=(MyTuple<long,string,string,Vector3D,int>)msg.Data;
            if(!localGridIds.Contains(h.Item1)) NodeReport(msg.Source,h.Item2,h.Item3,h.Item4,h.Item5);
        } else if(operatingMode!="TRANSPONDER" && msg.Data is MyTuple<long,string,string,string,Vector3D,Vector3D>) {
            var t=(MyTuple<long,string,string,string,Vector3D,Vector3D>)msg.Data;
            RemoteReport(msg.Source,t.Item1,t.Item2,t.Item3,t.Item4,t.Item5,t.Item6);
        }
    }
    netTimer+=elapsed; if(netTimer<2) return; netTimer=0;
    if(netSim) {
        var o=GetOrigin(); var m=GetOrientation();
        if(!netLoss) { NodeReport(-201,"OBSERVATION ALPHA","RELAY",o+m.Forward*4200,2); RemoteReport(-201,-301,"SIM REMOTE HOSTILE","HOSTILE","LARGE GRID",o+m.Forward*650,Vector3D.Zero); RemoteReport(-201,-302,"SIM REMOTE NEUTRAL","NEUTRAL","SMALL GRID",o+m.Right*1200,Vector3D.Zero); }
        NodeReport(-202,"PATROL ONE","COMMAND",o+m.Right*2800,1);
        RemoteReport(-202,-302,"SIM REMOTE NEUTRAL","NEUTRAL","SMALL GRID",o+m.Right*1200,Vector3D.Zero);
        NodeReport(-203,"ORBITAL STATION","RELAY",o+m.Up*8000,0); return;
    }
    if(simulation || !NetReady()) return;
    int count=0; foreach(var c in contacts.Values) if(c.HasSensor && c.SensorAge<=2) count++;
    IGC.SendBroadcastMessage("AEGIS_INTEL_V1",new MyTuple<long,string,string,Vector3D,int>(Me.CubeGrid.EntityId,Me.CubeGrid.CustomName,operatingMode,GetOrigin(),count),TransmissionDistance.TransmissionDistanceMax);
    if(operatingMode=="TRANSPONDER") return;
    int sent=0;
    var eligible=new List<Contact>();
    foreach(var c in contacts.Values) if(c.HasSensor && c.SensorAge<=2) eligible.Add(c);
    eligible.Sort((a,b)=>a.EntityId.CompareTo(b.EntityId));
    int start=eligible.FindIndex(c=>c.EntityId>reportCursor); if(start<0) start=0;
    for(int i=0;i<eligible.Count && sent<16;i++) {
        var c=eligible[(start+i)%eligible.Count]; reportCursor=c.EntityId;
        IGC.SendBroadcastMessage("AEGIS_INTEL_V1",new MyTuple<long,string,string,string,Vector3D,Vector3D>(c.EntityId,c.Name,c.SensorClassification,c.GridType,c.Position,c.Velocity),TransmissionDistance.TransmissionDistanceMax); sent++;
    }
}
void DrawNetwork() {
    if(network==null) return;
    Vector2 size=network.SurfaceSize, offset=(network.TextureSize-size)/2f;
    float scale=Math.Min(size.X/512f,size.Y/512f), left=offset.X+12*scale, y=offset.Y+42*scale, line=18*scale, font=.55f*scale;
    int online=0,remote=0,local=0; foreach(var node in nodes.Values) if(node.Age<=10) online++;
    foreach(var c in contacts.Values) { if(c.HasSensor || c.HasIFF) local++; else if(c.RemoteAge<=30) remote++; }
    var list=new List<NetNode>(nodes.Values); list.Sort((a,b)=>a.Name.CompareTo(b.Name));
    int pages=Math.Max(1,(list.Count+3)/4); if(netPage>=pages) netPage=0;
    using(var frame=network.DrawFrame()) {
        frame.Add(new MySprite(SpriteType.TEXTURE,"SquareSimple",offset+size/2f,size,background));
        DrawText(frame,"AEGIS NETWORK"+(netSim?" [SIM]":""),offset+new Vector2(size.X/2,8*scale),primary,.85f*scale);
        IntelLine(frame,"STATUS: "+NetStatus(),left,ref y,primary,font,line);
        IntelLine(frame,"LOCAL: "+Shorten(Me.CubeGrid.CustomName,25),left,ref y,primary,font,line);
        IntelLine(frame,"ONLINE: "+online+"  OFFLINE: "+(nodes.Count-online),left,ref y,primary,font,line);
        IntelLine(frame,"LOCAL: "+local+"  REMOTE: "+remote,left,ref y,primary,font,line);
        IntelDivider(frame,left,y,size.X-24*scale); y+=8*scale;
        for(int i=netPage*4;i<list.Count && i<netPage*4+4;i++) {
            var node=list[i]; Color color=node.Age<=10?friendlyColor:hostileColor;
            IntelLine(frame,Shorten(node.Name,30)+" | "+(node.Age<=10?"ONLINE":"OFFLINE"),left,ref y,color,font,line);
            IntelLine(frame,node.Mode+" | "+FormatDistance(Vector3D.Distance(GetOrigin(),node.Position)),left,ref y,color,font,line);
            IntelLine(frame,"REPORTS: "+node.Count+"  AGE: "+node.Age.ToString("0.0")+"s",left,ref y,color,font,line); y+=6*scale;
        }
        DrawText(frame,"PAGE "+(netPage+1)+"/"+pages+" | V"+VERSION,offset+new Vector2(size.X/2,size.Y-20*scale),secondary,.45f*scale);
    }
}


// V0.9 CENTRAL COMMAND -- informational only, no flight or weapon control.
IMyTextPanel commandPanel;
IMyBroadcastListener commandListener;
string fleetRole="AUTO", commandFeedback="", receivedAlert="NONE";
bool primaryCommand;
double commandClock, commandTimer, alertAge=9999;
int commandPage, designatedId;
long designatedEntity;
class FleetMeta { public string Role; public bool Primary; public Vector3D Velocity, Forward; public double Age; public int Alert; }
Dictionary<long,FleetMeta> fleetMeta=new Dictionary<long,FleetMeta>();
Dictionary<long,bool> previousNodes=new Dictionary<long,bool>();
HashSet<long> previousHostiles=new HashSet<long>();
List<string> commandEvents=new List<string>();
bool commandWasSim;
int previousDefcon=5;
string EffectiveRole() { return fleetRole=="AUTO" ? (primaryCommand && operatingMode=="COMMAND" ? "COMMAND" : operatingMode) : fleetRole; }
void LogCommand(string value) {
    commandEvents.Insert(0,TimeSpan.FromSeconds(commandClock).ToString()+" "+value);
    if(commandEvents.Count>40) commandEvents.RemoveAt(40);
}
Contact DesignatedContact() { Contact c; return designatedEntity!=0 && contacts.TryGetValue(designatedEntity,out c) ? c : null; }
string ContactGPS(Contact c) {
    var p=c.Position; var culture=System.Globalization.CultureInfo.InvariantCulture;
    return "GPS:AEGIS "+c.ContactId.ToString("000")+":"+p.X.ToString("0.00",culture)+":"+p.Y.ToString("0.00",culture)+":"+p.Z.ToString("0.00",culture)+":";
}
bool HandleCommand(string a) {
    if(a=="command test") { ProcessCommand("network test"); commandPage=0; return true; }
    if(a=="command stop") { ProcessCommand("network stop"); return true; }
    if(a=="command next") { commandPage++; return true; }
    if(a=="command previous") { commandPage=Math.Max(0,commandPage-1); return true; }
    if(a=="command primary on" || a=="command primary off") { primaryCommand=a.EndsWith("on"); SaveConfiguration(); return true; }
    if(a=="command clear") { commandEvents.Clear(); return true; }
    if(a=="command release") { designatedEntity=0; designatedId=0; commandFeedback="DESIGNATION CLEARED"; return true; }
    if(a.StartsWith("command designate ")) {
        int id; if(int.TryParse(a.Substring(18),out id)) foreach(var c in contacts.Values) if(c.ContactId==id) { designatedEntity=c.EntityId; designatedId=id; commandFeedback="DESIGNATED "+id; LogCommand(commandFeedback); return true; }
        commandFeedback="CONTACT NOT FOUND"; return true;
    }
    if(a=="command gps") { var c=DesignatedContact(); commandFeedback=c==null?"NO LIVE DESIGNATION":(netSim||simulation?"SIM ONLY: ":"")+ContactGPS(c); return true; }
    return false;
}
string CommandAuthority() {
    if(netSim || simulation) return "SIMULATION";
    string name=primaryCommand && operatingMode=="COMMAND" ? Me.CubeGrid.CustomName : "NONE";
    int count=name=="NONE"?0:1;
    foreach(var pair in fleetMeta) { NetNode n; if(pair.Value.Primary && pair.Value.Age<=10 && nodes.TryGetValue(pair.Key,out n) && n.Age<=10 && n.Mode=="COMMAND") { name=n.Name; count++; } }
    return count>1?"MULTIPLE PRIMARY NODES":name;
}
void CommandTick(double elapsed) {
    commandClock+=Math.Max(0,elapsed); commandTimer+=elapsed; alertAge+=elapsed;
    bool sim=netSim||simulation;
    if(sim!=commandWasSim) { previousNodes.Clear(); previousHostiles.Clear(); fleetMeta.Clear(); commandEvents.Clear(); designatedEntity=0; designatedId=0; receivedAlert="NONE"; alertAge=9999; commandFeedback=""; commandWasSim=sim; }
    foreach(var m in fleetMeta.Values) m.Age+=elapsed;
    var expired=new List<long>(); foreach(var p in fleetMeta) if(p.Value.Age>300 || !nodes.ContainsKey(p.Key)) expired.Add(p.Key); foreach(long id in expired) fleetMeta.Remove(id);
    int processed=0;
    while(commandListener.HasPendingMessage && processed++<32) {
        var msg=commandListener.AcceptMessage(); NetNode n;
        if(sim || !NetReady() || msg.Source==IGC.Me || !nodes.TryGetValue(msg.Source,out n) || n.Age>10) continue;
        if(!(msg.Data is MyTuple<string,bool,Vector3D,Vector3D,int>)) continue;
        var t=(MyTuple<string,bool,Vector3D,Vector3D,int>)msg.Data;
        if(!ValidVector(t.Item3)||!ValidVector(t.Item4)||t.Item5<1||t.Item5>5) continue;
        fleetMeta[msg.Source]=new FleetMeta { Role=CleanText(t.Item1,20),Primary=t.Item2,Velocity=t.Item3,Forward=t.Item4,Alert=t.Item5,Age=0 };
    }
    if(commandTimer<2) return; commandTimer=0;
    if(netSim) foreach(var p in nodes) if(p.Value.Age<=10) fleetMeta[p.Key]=new FleetMeta {Role=p.Key==-201?"RECON":p.Key==-202?"PATROL":"RELAY",Velocity=GetOrientation().Forward*20,Forward=GetOrientation().Forward,Age=0,Alert=5};
    if(!sim && NetReady()) IGC.SendBroadcastMessage("AEGIS_COMMAND_V1",new MyTuple<string,bool,Vector3D,Vector3D,int>(EffectiveRole(),primaryCommand && operatingMode=="COMMAND",reference==null?Vector3D.Zero:reference.GetShipVelocities().LinearVelocity,GetOrientation().Forward,operatingMode=="TRANSPONDER"?5:defconLevel),TransmissionDistance.TransmissionDistanceMax);
    receivedAlert="NONE"; int best=5;
    foreach(var p in fleetMeta) { NetNode n; if(p.Value.Age<=10 && nodes.TryGetValue(p.Key,out n) && n.Age<=10 && p.Value.Alert<best) { best=p.Value.Alert; receivedAlert="D"+best+" "+n.Name; } }
    foreach(var p in nodes) { bool online=p.Value.Age<=10, old; if(!previousNodes.TryGetValue(p.Key,out old)||old!=online) LogCommand(p.Value.Name+(online?" ONLINE":" OFFLINE")); previousNodes[p.Key]=online; }
    expired.Clear(); foreach(var p in previousNodes) if(!nodes.ContainsKey(p.Key)) expired.Add(p.Key); foreach(long id in expired) previousNodes.Remove(id);
    var current=new HashSet<long>(); foreach(var c in contacts.Values) if(c.Classification=="HOSTILE") { current.Add(c.EntityId); if(!previousHostiles.Contains(c.EntityId)) LogCommand("HOSTILE "+c.ContactId.ToString("000")+" DETECTED"); }
    foreach(long id in previousHostiles) if(!current.Contains(id)) LogCommand("HOSTILE TRACK LOST"); previousHostiles=current;
    if(previousDefcon!=defconLevel) { LogCommand("DEFCON "+defconLevel); previousDefcon=defconLevel; }
}
void DrawCommand() {
    if(commandPanel==null) return;
    Vector2 size=commandPanel.SurfaceSize, offset=(commandPanel.TextureSize-size)/2f;
    float sc=Math.Min(size.X/512f,size.Y/512f), x=offset.X+12*sc,y=offset.Y+40*sc, line=19*sc,f=.52f*sc;
    var list=new List<long>(nodes.Keys); list.Sort((a,b)=>nodes[a].Name.CompareTo(nodes[b].Name));
    int pages=Math.Max(1,(list.Count+3)/4); if(commandPage>=pages) commandPage=0;
    using(var frame=commandPanel.DrawFrame()) {
        frame.Add(new MySprite(SpriteType.TEXTURE,"SquareSimple",offset+size/2f,size,background));
        DrawText(frame,"AEGIS COMMAND"+((netSim||simulation)?" [SIM]":""),offset+new Vector2(size.X/2,8*sc),primary,.8f*sc);
        IntelLine(frame,"PRIMARY: "+Shorten(CommandAuthority(),29),x,ref y,primary,f,line);
        IntelLine(frame,"DEFCON "+defconLevel+" | NET "+NetStatus(),x,ref y,alertColor,f,line);
        IntelLine(frame,"NET ALERT: "+Shorten(receivedAlert,28),x,ref y,receivedAlert=="NONE"?secondary:unknownColor,f,line);
        IntelDivider(frame,x,y,size.X-24*sc); y+=4*sc;
        IntelLine(frame,"FLEET | "+EffectiveRole()+" (LOCAL)",x,ref y,primary,f,line);
        for(int i=commandPage*4;i<list.Count && i<commandPage*4+4;i++) {
            long id=list[i]; var n=nodes[id]; FleetMeta m; bool fresh=fleetMeta.TryGetValue(id,out m)&&m.Age<=10&&n.Age<=10;
            Color color=n.Age<=10?friendlyColor:hostileColor;
            IntelLine(frame,Shorten(n.Name,18)+" "+(fresh?m.Role:n.Mode)+" "+(n.Age<=10?"ON":"OFF"),x,ref y,color,f,line);
            string nav="NAV N/A";
            if(fresh) { var o=GetOrientation(); double brg=Math.Atan2(Vector3D.Dot(m.Forward,o.Right),Vector3D.Dot(m.Forward,o.Forward))*180/Math.PI; if(brg<0)brg+=360; nav=m.Velocity.Length().ToString("0.0")+"m/s HDG "+brg.ToString("000"); }
            IntelLine(frame,FormatDistance(Vector3D.Distance(GetOrigin(),n.Position))+" | "+nav,x,ref y,color,f,line);
        }
        IntelDivider(frame,x,y,size.X-24*sc); y+=4*sc;
        var c=DesignatedContact();
        IntelLine(frame,c==null?(designatedEntity==0?"DESIGNATED: NONE":"DESIGNATED: LOST "+designatedId):"DESIGNATED: "+c.ContactId.ToString("000")+" "+c.Classification,x,ref y,c==null?secondary:c.DisplayColor,f,line);
        if(c!=null) IntelLine(frame,FormatDistance(c.Distance)+" "+c.Speed.ToString("0.0")+"m/s "+c.Track+" "+Shorten(c.Source,14),x,ref y,c.DisplayColor,f,line);
        IntelLine(frame,"EVENT LOG",x,ref y,primary,f,line);
        for(int i=0;i<commandEvents.Count && i<3;i++) IntelLine(frame,Shorten(commandEvents[i],43),x,ref y,secondary,.45f*sc,line);
        DrawText(frame,"PAGE "+(commandPage+1)+"/"+pages+" | V"+VERSION,offset+new Vector2(size.X/2,size.Y-18*sc),secondary,.45f*sc);
    }
}

// V0.9 performance and network health
IMyTextPanel healthPanel;
long reportCursor=long.MinValue;
bool renderNow, economyMode;
int renderCounter, peakInstructions;
double healthTimer, averageMs;
string healthFeedback="NORMAL";
bool RenderDue() {
    renderCounter++;
    int interval=economyMode?6:2;
    if(Runtime.LastRunTimeMs>5) interval=Math.Max(interval,6);
    if(renderCounter<interval) return false;
    renderCounter=0; return true;
}
bool HealthCommand(string a) {
    if(a=="health economy on") { economyMode=true; healthFeedback="ECONOMY"; return true; }
    if(a=="health economy off") { economyMode=false; healthFeedback="NORMAL"; return true; }
    if(a=="health reset") { peakInstructions=0; averageMs=0; return true; }
    if(a=="health test") { ProcessCommand("network test"); return true; }
    if(a=="health stop") { ProcessCommand("network stop"); return true; }
    return false;
}
void HealthTick(double elapsed) {
    averageMs=averageMs*.9+Runtime.LastRunTimeMs*.1;
    peakInstructions=Math.Max(peakInstructions,Runtime.CurrentInstructionCount);
    healthTimer+=elapsed;
    if(healthTimer<1) return; healthTimer=0;
    int online=0; foreach(var n in nodes.Values) if(n.Age<=10) online++;
    Echo("HEALTH: "+healthFeedback+" | "+averageMs.ToString("0.00")+"ms");
    if(healthPanel==null) return;
    Vector2 size=healthPanel.SurfaceSize, offset=(healthPanel.TextureSize-size)/2f;
    float sc=Math.Min(size.X/512f,size.Y/512f), x=offset.X+12*sc,y=offset.Y+48*sc,line=27*sc,f=.55f*sc;
    using(var frame=healthPanel.DrawFrame()) {
        frame.Add(new MySprite(SpriteType.TEXTURE,"SquareSimple",offset+size/2f,size,background));
        DrawText(frame,"AEGIS HEALTH"+((netSim||simulation)?" [SIM]":""),offset+new Vector2(size.X/2,8*sc),primary,.8f*sc);
        IntelLine(frame,"PROFILE: "+healthFeedback,x,ref y,primary,f,line);
        IntelLine(frame,"NETWORK: "+NetStatus(),x,ref y,primary,f,line);
        IntelLine(frame,"ONLINE: "+online+" / "+nodes.Count,x,ref y,online==nodes.Count?friendlyColor:unknownColor,f,line);
        IntelLine(frame,"CONTACTS: "+contacts.Count+" / "+MAX_CONTACTS,x,ref y,secondary,f,line);
        IntelLine(frame,"AVG RUNTIME: "+averageMs.ToString("0.00")+"ms",x,ref y,secondary,f,line);
        IntelLine(frame,"SAMPLED PEAK: "+peakInstructions,x,ref y,secondary,f,line);
        IntelLine(frame,"INSTR LIMIT: "+Runtime.MaxInstructionCount,x,ref y,secondary,f,line);
        IntelLine(frame,"AUTHORITY: "+Shorten(CommandAuthority(),24),x,ref y,primary,f,line);
        IntelLine(frame,"REPORTS: ROUND ROBIN",x,ref y,primary,f,line);
        DrawText(frame,"AEGIS V"+VERSION,offset+new Vector2(size.X/2,size.Y-20*sc),secondary,.45f*sc);
    }
}


// V1.0 installation audit (read-only)
IMyTextPanel setupPanel;
List<string> setupRows = new List<string>();
List<Color> setupColors = new List<Color>();
int setupPage, setupIssues;
double setupTimer = 2;
void SetupRow(string text, Color color) { setupRows.Add(text); setupColors.Add(color); }
void AuditType<T>(string name, bool prefix, bool expected, bool fallback) where T : class, IMyTerminalBlock {
    int matched=0, working=0, wrong=0;
    var candidates=new List<string>();
    foreach(var b in localBlocks) {
        bool match=prefix?b.CustomName.StartsWith(name):b.CustomName==name;
        if(match) { if(b is T) { matched++; if(b.IsWorking) working++; } else wrong++; }
        else if(b is T && candidates.Count<3) candidates.Add(b.CustomName);
    }
    string label=name.Substring(8);
    bool duplicate=!prefix && matched>1;
    if(wrong>0 || duplicate || (matched>0 && working<matched) || (expected && matched==0 && !fallback)) setupIssues++;
    string state=matched>0?(working==matched?"OK "+matched:"OFFLINE "+(matched-working)):fallback?"AUTO FALLBACK":expected?"MISSING":"OPTIONAL / ABSENT";
    SetupRow(label+": "+state,matched>0&&working==matched?friendlyColor:expected&&!fallback?unknownColor:secondary);
    if(wrong>0) SetupRow("  WRONG BLOCK TYPE: "+wrong,hostileColor);
    if(duplicate) SetupRow("  DUPLICATE EXACT NAME",unknownColor);
    if(matched==0 && candidates.Count>0) {
        SetupRow("  Rename candidate(s):",secondary);
        foreach(string c in candidates) SetupRow("  "+CleanText(c,42),unknownColor);
        SetupRow("  Use: "+name+(prefix?" 1":""),primary);
    }
}
void AuditSetup() {
    setupRows.Clear(); setupColors.Clear(); setupIssues=0;
    bool full=operatingMode=="COMMAND", scan=full||operatingMode=="RELAY";
    AuditType<IMyTextPanel>("[AEGIS] Radar",false,full,false);
    AuditType<IMyTextPanel>("[AEGIS] Intel",false,full,false);
    AuditType<IMyTextPanel>("[AEGIS] Tactical",false,full,false);
    AuditType<IMyTextPanel>("[AEGIS] Network",false,full,false);
    AuditType<IMyTextPanel>("[AEGIS] Command",false,full,false);
    AuditType<IMyTextPanel>("[AEGIS] Health",false,full,false);
    AuditType<IMyTextPanel>("[AEGIS] Setup",false,false,false);
    AuditType<IMyRadioAntenna>(ANTENNA_NAME,false,iffEnabled,antenna!=null);
    AuditType<IMyShipController>(REFERENCE_NAME,false,false,reference!=null);
    AuditType<IMyLargeTurretBase>(TURRET_PREFIX,true,false,false);
    AuditType<IMyCameraBlock>(CAMERA_PREFIX,true,false,false);
    AuditType<IMySoundBlock>("[AEGIS] Alarm",true,full,false);
    AuditType<IMyLightingBlock>("[AEGIS] Warning",true,full,false);
    if(scan && turrets.Count+cameras.Count==0) { setupIssues++; SetupRow("NO NAMED DETECTION SENSORS",unknownColor); }
    if(iffEnabled && antenna!=null && (!antenna.IsWorking || !antenna.EnableBroadcasting)) { setupIssues++; SetupRow("ANTENNA OFF / BROADCAST OFF",hostileColor); }
    if(!configValid) { setupIssues++; SetupRow("CUSTOM DATA CONFIG ERROR",hostileColor); }
}
bool SetupCommand(string a) {
    if(a=="setup next") { setupPage++; setupTimer=2; return true; }
    if(a=="setup previous") { setupPage=Math.Max(0,setupPage-1); setupTimer=2; return true; }
    if(a=="setup refresh") { Initialize(); setupTimer=2; return true; }
    return false;
}
void SetupTick(double elapsed) {
    setupTimer+=elapsed; if(setupTimer<2) return; setupTimer=0;
    Echo("SETUP: "+setupIssues+" checks flagged | "+(setupPanel==null?"LCD absent":"LCD connected"));
    if(setupPanel==null) return;
    int per=14, pages=Math.Max(1,(setupRows.Count+per-1)/per); if(setupPage>=pages) setupPage=0;
    Vector2 size=setupPanel.SurfaceSize, offset=(setupPanel.TextureSize-size)/2f;
    float sc=Math.Min(size.X/512f,size.Y/512f), x=offset.X+12*sc,y=offset.Y+88*sc;
    using(var frame=setupPanel.DrawFrame()) {
        frame.Add(new MySprite(SpriteType.TEXTURE,"SquareSimple",offset+size/2f,size,background));
        DrawText(frame,"AEGIS SETUP AUDIT",offset+new Vector2(size.X/2,8*sc),primary,.8f*sc);
        IntelLine(frame,"MODE: "+operatingMode,x,ref y,secondary,.5f*sc,22*sc);
        IntelLine(frame,"CHECKS FLAGGED: "+setupIssues,x,ref y,setupIssues==0?friendlyColor:unknownColor,.55f*sc,25*sc);
        for(int i=setupPage*per;i<setupRows.Count&&i<(setupPage+1)*per;i++) IntelLine(frame,Shorten(setupRows[i],46),x,ref y,setupColors[i],.48f*sc,23*sc);
        DrawText(frame,"PAGE "+(setupPage+1)+"/"+pages+" | V"+VERSION,offset+new Vector2(size.X/2,size.Y-20*sc),secondary,.45f*sc);
    }
}
