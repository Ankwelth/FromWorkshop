// Khjin's Navigation Autopilot Script v1.0
//
// Usage Guide:
//
// 1. Add a programmable block and paste this script.
// 2. Create a block group and name it "NAS".
// 3. In the block group include at least:
//      - 1 forward facing camera with FCAM in its name.
//      - 1 downward facing camera with DCAM in its name.
//      - 1 remote control
//      - 1 sensor preferably at the bottom of the ship
// Optional:
//      - 1 text panel for the status updates
// 4. In the ship's cockpit, add run actions for the
//    programmable block running this script:
//    - Run "covermode" to activate CoverMode
//    - Run "hovermode" to activate HoverMode
//    - Run "cruisemode" to activate CruiseMode
//    - Run "autolandmode" to activate AutolandMode
//    - Run "pin" to pin current location
//    - Run "usepinned_onoff" to toggle using pin for HoverMode or AutolandMode
//    Check out the special commands section for special stuff.
//
// 5. Check the CONFIGURATION below for things you might need to adjust.
//
// ============
// MODE ACTIONS
// ============
//
// This a new feature added in NAS v1.1:
// This allows you to perform a block's or group's action without the need
// for an additioonal timer block or script etc.
//
// How to use:
//
// 1. You need to register a mode action in the Custom Data of the 
//    programmable block using this format:
//
//    <blockname>:<on|during|after>:<mode command>:<action name>:<data>
//
//    Where:
//    blockname - the name of the block or block group you want to apply the action
//    <on|during|after> - [on] is when mode is activate, [during] is when mode is 
//                active, [after] is when mode is done.
//    <mode command> - the modes (autolandmode, cuisemode, hovermode etc.) in which
//                you want the action to run.
//    action name - the name of the action you want to run. There is a TON of actions
//                you can run. Search the net for "space engineers action list" and 
//                you'll see what I mean.
//    data - currently, only the PlaySound action for sound block supports this. I will
//                add more in the future
//
//    Example:
//              Landing Gears:after:autoland:Lock:
//              Flight FM:during:cruisemode:PlaySound:Smooth Jazz Music
//
//    Note: The PlaySound action is the only action supported to have [data] as of NAS v1.1
//
// 2. In the programmable block, run "initialize" to update the action list.
//
// ================
// SPECIAL COMMANDS
// ================
// I will add more to this list, but I have a lot of IRL stuff going on so... will add slowly.
//
//  - Run "playsound:<sound block name>:<sound name>" to play a specific sound from a
//    soundblock! Now you can blast a horn or play your inflight music... ahhhh...
//
//============================================
// CONFIGURATION  CONFIGURATION  CONFIGURATION
//============================================
//
// Tag name for the block group for this script.
private string SCRIPT_GROUP = "NAS";

// Tag name for default front-facing camera for hovering.
private string CAM_HOVERING = "FCAM";

// Tag name for default down-facing camera for landing.
private string CAM_LANDING = "DCAM";

// The maximum cruising speed the script
// will try to keep.
private const float MAX_CRUISE_SPEED = 98.0f;

// The maximum speed that autopilot will run
private const float MAX_AUTOPILOT_SPEED = 100.0f;

// The elevation of the remote control block which
// the script will consider as landed.
// This must be adjusted to the elevation shown on
// the HUD while the ship is landed on the ground
// and the remote control is in use.
private const double LANDING_HEIGHT = 5.0;

// Ship will move to this height first before
// final landing when using a camera autoland.
private const double PRELANDING_HEIGHT = 300.0;

// Ship will hover to this height above the
// target during hover mode.
private const double HOVER_HEIGHT = 300.0;

// Ship will hover to this height during CoverMode
// This is max unless you are using modded sensors.
private const double COVER_HEIGHT = 45.0;

// The scanning distance for the raycast.
// You won't need more than this unless you
// wanna "land" a missile on a base. :)
private const double RAYCAST_DISTANCE = 3000.0;

//============================================
// DO NOT EDIT BEYOND THIS POINT
//============================================
//
private IMyBlockGroup easGroup = null;
private IMyRemoteControl autopilotRemote = null;
private IMySensorBlock coverSensor = null;
private IMyTextPanel scriptDisplay = null;

private State currentState;
private Event currentEvent;

private int updateTickCount = 50;
private bool foundBlocks = false;

private Vector3D pinnedLocation = new Vector3D();
private bool hasPinnedLocation = false;
private bool usingPinnedLocation = false;

private bool autoPathing = false;
private IMyCameraBlock scanningCamera = null;
private Queue<Vector3D> waypoints = new Queue<Vector3D>();
private List<IMyThrust> forwardThrusters = new List<IMyThrust>();

private const string SCRIPT_VERSION = "1.1";

// <blockname>:<on|during|after>:<mode>:action:data
private List<ModeAction> modeActions = new List<ModeAction>();

private enum State
{
    Unknown,
    Standby,
    Initializing,
    Covering,
    Hovering,
    Cruising,
    Autolanding
};

private enum Event
{
    Unknown,
    Standby,
    Initialize,
    ToggleCoverMode,
    ToggleHoverMode,
    ToggleCruiseMode,
    ToggleAutolandMode
};

private enum ModeState
{ 
    Unknown,
    On,
    During,
    After
}

private struct ModeAction
{
    public string blockName;
    public State state;
    public ModeState modeState;
    public string actionName;
    public string data;
}

Program()
{
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
    PostEvent(Event.Initialize);
}

void Main(string arg, UpdateType updateType)
{
    // Only run the full code when our script triggers it.
    if ((updateType & (UpdateType.Trigger | UpdateType.Terminal)) != 0)
    {
        ProcessUserInput(arg);
        return;
    }

    // Update the block group only every 50 ticks.
    if (updateTickCount >= 50)
    {
        foundBlocks = GetScriptBlocks();
        updateTickCount = 0;
    }
    else
    {
        updateTickCount++;
    }

    Log("[ NAS v" + SCRIPT_VERSION + ", Online ]", append: false);
    Log("");
    Log("Status: " + currentState.ToString());

    if (hasPinnedLocation)
    {
        Log("Has Pinned: Yes");
    }
    else
    {
        Log("Has Pinned: No");
    }

    if (usingPinnedLocation)
    {
        Log("Using Pinned: Yes");
    }
    else
    {
        Log("Using Pinned: No");
    }

    Log("Mode Actions: " + modeActions.Count);

    if (foundBlocks)
    {
        // Handle the events
        ProcessEvent(currentEvent);

        // Perform the actions
        DoAction(currentState);
    }
    else
    {
        Log("Error: No NAS group found.");
    }

    PrintLog(scriptDisplay);
}

private void SwitchToStandbyMode()
{
    currentState = State.Standby;
}

private void SwitchToInitializeMode()
{
    currentState = State.Initializing;
}

private void SwitchToCruiseMode()
{
    if (currentState != State.Cruising)
    {
        SetAutopilotOff();
        forwardThrusters.Clear();
        GetForwardThrusters();
        currentState = State.Cruising;
        PerformActions(ModeState.On, currentState);
    }
    else
    {
        PerformActions(ModeState.After, currentState);
        SwitchToStandbyMode();
    }
}

private void SwitchToCoverMode()
{
    if (currentState != State.Covering)
    {
        if (coverSensor != null)
        {
            SetAutopilotOff();

            // Setup the cover sensor
            coverSensor.DetectOwner = true;
            coverSensor.DetectPlayers = true;
            coverSensor.DetectSmallShips = true;
            coverSensor.DetectLargeShips = true;
            coverSensor.DetectEnemy = false;
            coverSensor.DetectNeutral = false;
            coverSensor.DetectFriendly = false;
            coverSensor.DetectStations = false;
            coverSensor.DetectSubgrids = false;
            coverSensor.DetectAsteroids = false;
            coverSensor.DetectFloatingObjects = false;

            // Increase sensor range
            coverSensor.LeftExtend = float.MaxValue;
            coverSensor.RightExtend = float.MaxValue;
            coverSensor.FrontExtend = float.MaxValue;
            coverSensor.BackExtend = float.MaxValue;
            coverSensor.TopExtend = float.MaxValue;
            coverSensor.BottomExtend = float.MaxValue;

            currentState = State.Covering;
            PerformActions(ModeState.On, currentState);
        }
        else
        {
            Log("Error: No cover sensor found.");
            SwitchToStandbyMode();
        }
    }
    else
    {
        PerformActions(ModeState.After, currentState);
        SwitchToStandbyMode();
    }
}

private void SwitchToHoverMode()
{
    if (currentState != State.Hovering)
    {
        SetAutopilotOff();
        autoPathing = false;
        scanningCamera = null;
        currentState = State.Hovering;
        PerformActions(ModeState.On, currentState);
    }
    else
    {
        SwitchToStandbyMode();
    }
}

private void SwitchToAutolandMode()
{
    if (currentState != State.Autolanding)
    {
        SetAutopilotOff();
        autoPathing = false;
        scanningCamera = null;
        currentState = State.Autolanding;
        PerformActions(ModeState.On, currentState);
    }
    else
    {
        SwitchToStandbyMode();
    }
}

private void ActionStandby()
{
    SetAutopilotOff();

    // Mark that we are not autopathing
    autoPathing = false;

    // Clear any waypoints
    waypoints.Clear();

    // Reset raycast on any non-default cameras
    if (scanningCamera != null &&
        !scanningCamera.CustomName.Contains(CAM_HOVERING) &&
        !scanningCamera.CustomName.Contains(CAM_LANDING))
    {
        scanningCamera.EnableRaycast = false;
    }

    // Reset any forward thrust override
    foreach (IMyThrust thruster in forwardThrusters)
    {
        thruster.ThrustOverride = 0.0f;
    }

    // Lower sensor range since we are not covering
    coverSensor.LeftExtend = float.MinValue;
    coverSensor.RightExtend = float.MinValue;
    coverSensor.FrontExtend = float.MinValue;
    coverSensor.BackExtend = float.MinValue;
    coverSensor.TopExtend = float.MinValue;
    coverSensor.BottomExtend = float.MinValue;
}

private void ActionInitialize()
{
    // Get the pinned locations
    SetAutopilotOff();
    if (autopilotRemote.CustomData != null && autopilotRemote.CustomData != "")
    {
        Vector3D.TryParse(autopilotRemote.CustomData, out pinnedLocation);
        hasPinnedLocation = true;
    }

    // Get all the actions
    ParseActions();

    PostEvent(Event.Standby);
}

private void ActionCoverMode()
{
    if (coverSensor != null)
    {
        MyDetectedEntityInfo owner = coverSensor.LastDetectedEntity;
        if (!owner.IsEmpty())
        {
            SetAutopilotOff();
            Vector3D coverPosition = GetPositionAboveInGravity(owner.Position, COVER_HEIGHT, autopilotRemote);
            autopilotRemote.AddWaypoint(coverPosition, "Cover Waypoint");
            SetAutoPilotOn();
        }

        PerformActions(ModeState.During, currentState);
    }
    else
    {
        Log("Error: No cover sensor found.");
    }
}

private void ActionCruiseMode()
{
    double shipSpeed = autopilotRemote.GetShipSpeed();

    if (shipSpeed < (MAX_CRUISE_SPEED - 2))
    {
        foreach (IMyThrust thruster in forwardThrusters)
        {
            thruster.ThrustOverridePercentage += 0.1f;
        }
    }
    else if (shipSpeed >= MAX_CRUISE_SPEED)
    {
        foreach (IMyThrust thruster in forwardThrusters)
        {
            if ((thruster.ThrustOverridePercentage - 0.1f) <= 0)
            {
                thruster.ThrustOverride = 1.0f;
            }
            else
            {
                thruster.ThrustOverridePercentage -= 0.1f;
            }
        }
    }

    PerformActions(ModeState.During, currentState);
}

private void ActionHoverMode()
{
    if (waypoints.Count == 0 && autoPathing == false)
    {
        if (usingPinnedLocation)
        {
            Vector3D hoverPosition = GetPositionAboveInGravity(pinnedLocation, HOVER_HEIGHT, autopilotRemote);
            waypoints.Enqueue(hoverPosition);
            autoPathing = true;
        }
        else
        {
            bool usedDefault = false;
            MyDetectedEntityInfo entity = new MyDetectedEntityInfo();
            if (ScanLocation(out entity, out usedDefault, State.Hovering))
            {
                if (!entity.IsEmpty())
                {
                    Vector3D scannedPosition = (Vector3D)entity.HitPosition;
                    Vector3D hoverPosition = GetPositionAboveInGravity(scannedPosition, HOVER_HEIGHT, autopilotRemote);
                    waypoints.Enqueue(hoverPosition);
                    autoPathing = true;
                }
            }
        }
    }
    else
    {
        if (!autopilotRemote.IsAutoPilotEnabled)
        {
            if (waypoints.Count > 0)
            {
                autopilotRemote.ClearWaypoints();
                autopilotRemote.AddWaypoint(waypoints.Dequeue(), "Hover Waypoint");
                SetAutoPilotOn();
            }
        }

        if (!autopilotRemote.IsAutoPilotEnabled && waypoints.Count == 0)
        {
            PostEvent(Event.Standby);
            PerformActions(ModeState.After, currentState);
        }

        PerformActions(ModeState.During, currentState);
    }
}

private void ActionAutolandMode()
{
    if (waypoints.Count == 0 && autoPathing == false)
    {
        if (usingPinnedLocation)
        {
            Vector3D prelandingPosition = GetPositionAboveInGravity(pinnedLocation, PRELANDING_HEIGHT, autopilotRemote);
            Vector3D landingPosition = GetPositionAboveInGravity(pinnedLocation, LANDING_HEIGHT, autopilotRemote);
            waypoints.Enqueue(prelandingPosition);
            waypoints.Enqueue(landingPosition);
            autoPathing = true;
        }
        else
        {
            bool usedDefault = false;
            MyDetectedEntityInfo entity = new MyDetectedEntityInfo();
            if (ScanLocation(out entity, out usedDefault, State.Autolanding))
            {
                if(!entity.IsEmpty())
                { 
                    Vector3D scannedPosition = (Vector3D)entity.HitPosition;

                    if(!usedDefault)
                    { 
                        Vector3D prelandingPosition = GetPositionAboveInGravity(scannedPosition, PRELANDING_HEIGHT, autopilotRemote);
                        waypoints.Enqueue(prelandingPosition);
                    }

                    Vector3D landingPosition = GetPositionAboveInGravity(scannedPosition, LANDING_HEIGHT, autopilotRemote);
                    waypoints.Enqueue(landingPosition);
                    autoPathing = true;
                }
            }
        }
    }
    else
    {
        if(!autopilotRemote.IsAutoPilotEnabled)
        {
            if(waypoints.Count > 0)
            { 
                autopilotRemote.ClearWaypoints();
                autopilotRemote.AddWaypoint(waypoints.Dequeue(), "Landing Waypoint");
                SetAutoPilotOn();
            }
        }

        if(!autopilotRemote.IsAutoPilotEnabled && waypoints.Count == 0)
        {
            PostEvent(Event.Standby);
            PerformActions(ModeState.After, currentState);
        }

        PerformActions(ModeState.During, currentState);
    }
}

private void PostEvent(Event newEvent)
{
    currentEvent = newEvent;
}

private void ProcessUserInput(string args)
{
    if (args != null)
    {
        if (args.Trim().ToLower() == "initialize")
        {
            PostEvent(Event.Initialize);
        }
        else if (args.Trim().ToLower() == "covermode")
        {
            PostEvent(Event.ToggleCoverMode);
        }
        else if (args.Trim().ToLower() == "hovermode")
        {
            PostEvent(Event.ToggleHoverMode);
        }
        else if (args.Trim().ToLower() == "cruisemode")
        {
            PostEvent(Event.ToggleCruiseMode);
        }
        else if (args.Trim().ToLower() == "autolandmode")
        {
            PostEvent(Event.ToggleAutolandMode);
        }
        else if (args.Trim().ToLower() == "pin")
        {
            PinLocation();
        }
        else if (args.Trim().ToLower() == "usepinned_onoff")
        {
            UsePinnedLocation();
        }
        else if (args.Trim().ToLower().StartsWith("playsound:"))
        {
            ParsePlaySound(args);
        }
        else
        {
            // Do nothing    
        }
    }
}

private void ProcessEvent(Event runEvent)
{
    switch (runEvent)
    {
        case Event.Standby:
            SwitchToStandbyMode();
            break;
        case Event.Initialize:
            SwitchToInitializeMode();
            break;
        case Event.ToggleCoverMode:
            SwitchToCoverMode();
            break;
        case Event.ToggleHoverMode:
            SwitchToHoverMode();
            break;
        case Event.ToggleCruiseMode:
            SwitchToCruiseMode();
            break;
        case Event.ToggleAutolandMode:
            SwitchToAutolandMode();
            break;
        default:
            break;
    }

    PostEvent(Event.Unknown);
}

private void DoAction(State runState)
{
    switch (runState)
    {
        case State.Standby:
            ActionStandby();
            break;
        case State.Initializing:
            ActionInitialize();
            break;
        case State.Covering:
            ActionCoverMode();
            break;
        case State.Hovering:
            ActionHoverMode();
            break;
        case State.Cruising:
            ActionCruiseMode();
            break;
        case State.Autolanding:
            ActionAutolandMode();
            break;
        default:
            break;
    }
}

private bool ScanLocation(out MyDetectedEntityInfo entity, out bool usedDefault, State state)
{
    entity = new MyDetectedEntityInfo();
    usedDefault = false;

    // Only get the scanning camera once per mode or if it's not working.
    if(scanningCamera == null || !scanningCamera.IsWorking)
    { 
        scanningCamera = GetScanningCamera(state, out usedDefault);
    }

    if(scanningCamera != null)
    { 
        scanningCamera.EnableRaycast = true;
        if(scanningCamera.EnableRaycast)
        { 
            double scanRange = RAYCAST_DISTANCE;
            if(scanningCamera.RaycastDistanceLimit > 0 && scanRange > scanningCamera.RaycastDistanceLimit)
            { 
                scanRange = scanningCamera.RaycastDistanceLimit;
            }

            if(scanningCamera.CanScan(scanRange))
            { 
                entity = scanningCamera.Raycast(scanRange, 0.0f, 0.0f);
                if(!entity.IsEmpty())
                {
                    return true;
                }
                else
                {
                    Log("No path found in range:");
                    Log(scanRange.ToString() + "meters");
                    return false;
                }
            }
            else
            {
                Log("Scan path in:");
                Log(scanningCamera.TimeUntilScan(scanRange) / 1000 + "seconds");
                return false;
            }
        }
        else
        {
            Log("Raycast is disabled in the world.");
            return false;
        }
    }

    Log("No scanning camera available.");
    return false;
}

private IMyCameraBlock GetScanningCamera(State state, out bool isDefaultCam)
{
    List<IMyCameraBlock> cameras = new List<IMyCameraBlock>();
    easGroup.GetBlocksOfType<IMyCameraBlock>(cameras);
    isDefaultCam = false;

    // Let's check for any active cameras first
    foreach (IMyCameraBlock camera in cameras)
    { 
        if(camera.IsActive)
        { 
            return camera;    
        }
    }

    // We got here? Check for a default camera
    foreach (IMyCameraBlock camera in cameras)
    {
        if(camera.IsWorking)
        { 
            if(state == State.Hovering && camera.CustomName.Contains(CAM_HOVERING))
            {
                isDefaultCam = true;
                return camera;
            }
            else if (state == State.Autolanding && camera.CustomName.Contains(CAM_LANDING))
            {
                isDefaultCam = true;
                return camera;
            }
        }
    }

    return null;
}

private void GetForwardThrusters()
{
    Func<IMyThrust, bool> collect = delegate (IMyThrust thruster)
    {
        if(thruster.IsFunctional && thruster.IsWorking &&
           thruster.Orientation.Forward == Base6Directions.GetFlippedDirection(autopilotRemote.Orientation.Forward))
            return true;
        else
            return false;
    };

    GridTerminalSystem.GetBlocksOfType<IMyThrust>(forwardThrusters, collect);
}

private void PinLocation()
{
    if (autopilotRemote != null)
    {
        pinnedLocation = autopilotRemote.GetPosition();
        autopilotRemote.CustomData = pinnedLocation.ToString();
        hasPinnedLocation = true;
    }
}

private void UsePinnedLocation()
{
    if (usingPinnedLocation)
    {
        usingPinnedLocation = false;
    }
    else
    {
        if (hasPinnedLocation)
        {
            usingPinnedLocation = true;
        }
        else
        {
            usingPinnedLocation = false;
        }
    }
}

private void SetAutoPilotOn()
{
    if(!autopilotRemote.IsAutoPilotEnabled)
    {
        autopilotRemote.SetAutoPilotEnabled(true);
    }
}

private void SetAutopilotOff()
{
    if (autopilotRemote.IsAutoPilotEnabled)
    {
        autopilotRemote.SetAutoPilotEnabled(false);
    }
    autopilotRemote.ClearWaypoints();
}

private bool GetScriptBlocks()
{
    List<IMyBlockGroup> blockGroups = new List<IMyBlockGroup>();
    GetBlockGroupsWithNameContaining(SCRIPT_GROUP, blockGroups);
    foreach (IMyBlockGroup blockGroup in blockGroups)
    {
        easGroup = blockGroup;
        break;
    }

    if (blockGroups.Count == 0)
    {
        return false;
    }

    List<IMyTerminalBlock> terminalBlocks = new List<IMyTerminalBlock>();
    easGroup.GetBlocks(terminalBlocks);
    foreach (IMyTerminalBlock terminalBlock in terminalBlocks)
    {
        if (terminalBlock is IMyRemoteControl)
        {
            autopilotRemote = terminalBlock as IMyRemoteControl;
            autopilotRemote.Direction = Base6Directions.Direction.Forward;
            autopilotRemote.FlightMode = FlightMode.OneWay;
            autopilotRemote.SetCollisionAvoidance(false);
            autopilotRemote.SetDockingMode(true);
            autopilotRemote.SpeedLimit = float.MaxValue;
        }
        else if (terminalBlock is IMySensorBlock)
        {
            coverSensor = terminalBlock as IMySensorBlock;
        }
        else if (terminalBlock is IMyTextPanel)
        {
            scriptDisplay = terminalBlock as IMyTextPanel;
        }
        else if (terminalBlock is IMyCameraBlock)
        {
            IMyCameraBlock camera = terminalBlock as IMyCameraBlock;
            if(camera.CustomName.Contains(CAM_HOVERING) || 
               camera.CustomName.Contains(CAM_LANDING))
            { 
                camera.EnableRaycast = true;
            }
        }
    }

    return true;
}

private void PerformActions(ModeState modeState, State state)
{ 
    foreach(ModeAction modeAction in modeActions)
    { 
        if(modeAction.modeState == modeState && modeAction.state == state)
        { 
            IMyTerminalBlock block = GridTerminalSystem.GetBlockWithName(modeAction.blockName);
            if(block != null)
            { 
                PerformAction(block, modeAction);
            }
            else
            { 
                IMyBlockGroup blockGroup = GridTerminalSystem.GetBlockGroupWithName(modeAction.blockName);
                if(blockGroup != null)
                { 
                    List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();
                    blockGroup.GetBlocks(blocks);
                    foreach(IMyTerminalBlock currBlock in blocks)
                    { 
                        PerformAction(currBlock, modeAction);
                    }
                }
            }
        }
    }
}

private void PerformAction(IMyTerminalBlock block, ModeAction modeAction)
{
    if (block is IMySoundBlock && modeAction.actionName == "PlaySound")
    {
        IMySoundBlock soundBlock = block as IMySoundBlock;
        soundBlock.SelectedSound = modeAction.data;
        if (soundBlock.IsSoundSelected)
        {
            soundBlock.Play();
        }
    }
    else
    {
        if (block.HasAction(modeAction.actionName))
        {
            block.ApplyAction(modeAction.actionName);
        }
    }
}

private void ParseActions()
{ 
    if(Me.CustomData != null && Me.CustomData != "")
    { 
        modeActions.Clear();
        string[] lines = Me.CustomData.Split('\n');
        foreach(string line in lines)
        { 
            string[] parts = line.Trim().Split(':');
            if(parts.Length == 5)
            {
                // <blockname>:<on|during|after>:<mode>:action:data
                ModeAction modeAction = new ModeAction();

                // Parse the block name
                modeAction.blockName = parts[0];

                // Parse the mode state
                if (parts[1] == "on")
                {
                    modeAction.modeState = ModeState.On;
                }
                else if (parts[1] == "during")
                {
                    modeAction.modeState = ModeState.During;
                }
                else if (parts[1] == "after")
                {
                    modeAction.modeState = ModeState.After;
                }
                else
                {
                    modeAction.state = State.Unknown;
                }

                // Parse the state
                if (parts[2] == "cruisemode")
                { 
                    modeAction.state = State.Cruising;
                }
                else if (parts[2] == "autolandmode")
                { 
                    modeAction.state = State.Autolanding;
                }
                else if (parts[2] == "hovermode")
                { 
                    modeAction.state = State.Hovering;
                }
                else if (parts[2] == "covermode")
                { 
                    modeAction.state = State.Covering;
                }
                else
                { 
                    modeAction.state = State.Unknown;
                }

                // Parse action
                modeAction.actionName = parts[3];

                // Parse data
                modeAction.data = parts[4];

                modeActions.Add(modeAction);
            }
        }
    }
}

private void ParsePlaySound(string args)
{ 
    string[] sections = args.Split(':');
    if(sections.Length == 3)
    { 
        IMySoundBlock soundBlock = GridTerminalSystem.GetBlockWithName(sections[1]) as IMySoundBlock;    
        if(soundBlock != null)
        { 
            soundBlock.SelectedSound = sections[2];
            if(soundBlock.IsSoundSelected)
            { 
                soundBlock.Play();    
            }
        }
    }
}

// Khjin's Script Utility Library v1.0
// Collection of handy functions

private string _debugLog = string.Empty;
private string _lcdLog = string.Empty;
private void Log(string message, bool newline = true, bool append = true)
{
    if (append)
    {
        if (newline)
        {
            _debugLog += "\n" + message;
            _lcdLog += "\n" + " " + message;
        }
        else
        {
            _debugLog += message;
            _lcdLog += " " + message;
        }
    }
    else
    {
        _debugLog = message;
        _lcdLog = " " + message;
    }
}

private void PrintLog(IMyTextPanel panel = null)
{
    Echo(_debugLog);

    if (panel != null)
    {
        if(panel.GetPublicText() != _lcdLog)
        { 
            panel.WritePublicText(_lcdLog);
            panel.ShowPublicTextOnScreen();
        }
    }
}

private void ClearLog()
{
    _debugLog = string.Empty;
}

public void GetBlocksWithNameContaining(string text, List<IMyTerminalBlock> foundBlocks)
{
    Func<IMyTerminalBlock, bool> collect = delegate (IMyTerminalBlock terminalBlock)
    {
        if (terminalBlock.CustomName.Contains(text))
            return true;
        else
            return false;
    };

    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(foundBlocks, collect);
}

public void GetBlocksWithNameContaining(string text, List<IMyTerminalBlock> foundBlocks, IMyBlockGroup blockGroup)
{
    Func<IMyTerminalBlock, bool> collect = delegate (IMyTerminalBlock terminalBlock)
    {
        if (terminalBlock.CustomName.Contains(text))
            return true;
        else
            return false;
    };

    blockGroup.GetBlocksOfType<IMyTerminalBlock>(foundBlocks, collect);
}

public void GetBlocksWithCustomDataContaining(string text, List<IMyTerminalBlock> foundBlocks)
{
    Func<IMyTerminalBlock, bool> collect = delegate (IMyTerminalBlock terminalBlock)
    {
        if (terminalBlock.CustomData == null)
        {
            terminalBlock.CustomData = string.Empty;
        }
        if (terminalBlock.CustomData.Contains(text))
            return true;
        else
            return false;
    };

    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(foundBlocks, collect);
}

public void GetBlocksWithCustomDataContaining(string text, List<IMyTerminalBlock> foundBlocks, IMyBlockGroup blockGroup)
{
    Func<IMyTerminalBlock, bool> collect = delegate (IMyTerminalBlock terminalBlock)
    {
        if (terminalBlock.CustomData == null)
        {
            terminalBlock.CustomData = string.Empty;
        }
        if (terminalBlock.CustomData.Contains(text))
            return true;
        else
            return false;
    };

    blockGroup.GetBlocksOfType<IMyTerminalBlock>(foundBlocks, collect);
}

private void GetBlockGroupsWithNameContaining(string text, List<IMyBlockGroup> foundGroups)
{
    Func<IMyBlockGroup, bool> collect = delegate (IMyBlockGroup terminalBlock)
    {
        if (terminalBlock.Name.Contains(text))
            return true;
        else
            return false;
    };

    GridTerminalSystem.GetBlockGroups(foundGroups, collect);
}

private Vector3D GetPositionAboveInGravity(Vector3D refPos, double distFromReference, IMyShipController controller)
{
    double offset = (distFromReference / 10.0) * -1;
    Vector3D hoverPosition = refPos + controller.GetTotalGravity() * offset;
    return hoverPosition;
}

private Vector3D GetPositionBelowInGravity(Vector3D refPos, double distFromReference, IMyShipController controller)
{
    double offset = (distFromReference / 10.0) * -1;
    Vector3D hoverPosition = refPos - controller.GetTotalGravity() * offset;
    return hoverPosition;
}

public Vector3D GetPositionFromTarget(Vector3D refPos, Vector3D targetPos, double distFromTarget = 0)
{
    Vector3D positionFromTarget = new Vector3D(0, 0, 0);
    double length = (refPos - targetPos).Length();
    double percent = 1.0;
    if (distFromTarget > 0)
    {
        percent = distFromTarget / length;
    }
    positionFromTarget = targetPos + percent * (refPos - targetPos);
    return positionFromTarget;
}

private bool TryParseToGpsFormat(string vectorFormat, string gpsName, out string gpsFormat)
{
    bool result = true;
    gpsFormat = string.Empty;
    try
    {
        vectorFormat = vectorFormat.Replace(" ", ":");
        vectorFormat = vectorFormat.Replace("}", "");
        string[] sections = vectorFormat.Split(':');
        double xVal = Math.Round(double.Parse(sections[1].Trim()), 2);
        double yVal = Math.Round(double.Parse(sections[3].Trim()), 2);
        double zVal = Math.Round(double.Parse(sections[5].Trim()), 2);
        gpsFormat = string.Format("GPS:{0}:{1}:{2}:{3}:", gpsName, xVal, yVal, zVal);
    }
    catch
    {
        result = false;
    }
    return result;
}

private bool TryParseToVectorFormat(string gpsFormat, out string vectorFormat)
{
    bool result = true;
    vectorFormat = string.Empty;
    try
    {
        string[] sections = gpsFormat.Split(':');
        double xVal = Math.Round(double.Parse(sections[2].Trim()), 2);
        double yVal = Math.Round(double.Parse(sections[3].Trim()), 2);
        double zVal = Math.Round(double.Parse(sections[4].Trim()), 2);
        vectorFormat = string.Format("{{X:{0} Y:{1} Z:{2}}}", xVal, yVal, zVal);
    }
    catch
    {
        result = false;
    }
    return result;
}

private string[] _spinners = { "--", "\\", "|", "/" };
private int _spinnerIndex = 0;
private string Spinner
{
    get
    {
        if (_spinnerIndex >= _spinners.Length)
            _spinnerIndex = 0;
        return _spinners[_spinnerIndex++];
    }
}

private string[] _dots = { "", ".", "..", "..." };
private int _dotIndex = 0;
private string Dots
{
    get
    {
        if (_dotIndex >= _dots.Length)
            _dotIndex = 0;
        return _dots[_dotIndex++];
    }
}