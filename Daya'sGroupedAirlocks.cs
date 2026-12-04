/* = DAL v2.1 ======================================================
DAL — DAYA'S AUTOMATED AIRLOCK LOGIC

Ensure your Airlock components match the group tags below.
Open the CUSTOM DATA box of EACH individual block in your airlock 
and paste the matching configuration blocks below to manage 
active parameters. 

Try to avoid generic names on your groups.  
Let's say "Example" turns into 'EXA' you can do other ways..
Or you can do your entire grid name and then the specific group.
And then I simply have 'AL' at the end here out of habit, its short for Airlock.
You can entirely omit that if you like

====================================================================
	CRITICAL CONFIGURATION RULE: NO SPACES IN GROUP NAMES!
	Always use a period (.), hyphen (-), or underscore (_) as a divider.
====================================================================

FOR THE OUTER DOOR:
  [Airlock]
  Group=EXA.PortAL
  Role=outerdoor

FOR THE INNER DOOR:
  [Airlock]
  Group=EXA.PortAL
  Role=innerdoor

FOR PRESSURIZATION VENT:
  [Airlock]
  Group=EXA.PortAL
  Role=Vent
  
====================================================================
    HANGAR BAY SETUP (NO INNER DOORS OR VENTS REQUIRED)
====================================================================

FOR HANGAR DOORS:
[Hangar]
Group=EXA.MainBay

FOR SHARED HANGAR VENTS OR HAZARD LIGHTS (OPTIONAL):
Supports comma-separated groups if one room shares multiple doors!
[Hangar]
Group=EXA.MainBay,EXA.SideBay
Role=Vent

[Hangar]
Group=EXA.MainBay,EXA.SideBay
Role=Light

====================================================================

FOR THE BUTTON:
	configure the button to 'run' a command on the program block for this script.
	That command is actually the group name.
	EXA.PortAL
	and then it will ask you what you wish to call that command, cycle is fine or doors...
	the name is entirely up to you.

[DEVICE TERMINAL TAG IDENTIFIERS]
The script maps local multi-zone airlock compartments using localized
text strings. Group your hardware elements by matching the brackets:

Role=OuterDoor -> The gate to space or unpressurized zones.
Role=InnerDoor -> The bulkhead into the safe pressurized cabin.
Role=Vent      -> The chamber air vent handling atmosphere levels.
Role=Light     -> Room status light (add 'Hazard' & 'Timeout=10' for strobes).
Role=ALDisplay -> Shows the status of the group on an LCD or cockpit screen.

[REGULAR DOORS & AUTO-CLOSER]
Unmarked doors auto-close after 5 seconds.
Add [Ignore] or -ignore to keep a door open permanently.
Add Delay=15 (seconds) to set a custom auto-close timer.

==================================================================*/
// [GLOBAL CONFIGURATION PANEL] - Keep this right at the top
const int FAILSAFE_TIMEOUT_TICKS = 30; // (Ticks at Update10: 30 = ~5 seconds)
const int PRESSURIZATION_DELAY_TICKS = 12; // (Ticks at Update10: 12 = ~2 seconds)
const int AUTO_CLOSE_LIMIT_TICKS = 30; // (Ticks at Update10: 30 = ~5 seconds)

// 0. Initialization
public AutoDoorCloserModule Closer; 
private List<IModule> _activeSystems = new List<IModule>();
public Program() {
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
    Closer = new AutoDoorCloserModule(this);
    _activeSystems.Add(Closer);
    _activeSystems.Add(new AdvancedAirlockEngine(this));
    _activeSystems.Add(new HangarBayModule(this));
}
// 1. Main 
public void Main(string arg, UpdateType src) {
    for (int i = 0; i < _activeSystems.Count; i++) {
        _activeSystems[i].Update(arg, src);
    }
}
public interface IModule { void Update(string arg, UpdateType src); }

// 2: AUTOMATIC DOOR CLOSER MODULE
public class AutoDoorCloserModule : IModule {
    private MyGridProgram _p;
    private List<IMyDoor> _allDoors = new List<IMyDoor>();
	private List<IMyDoor> _doorScratch = new List<IMyDoor>();
	private int _lastKnownBlockCount = 0;
    private Dictionary<IMyDoor, int> _doorTimers = new Dictionary<IMyDoor, int>();
	private Dictionary<IMyDoor, int> _customCloseLimits = new Dictionary<IMyDoor, int>();
    
    // 2.1 User configuration: 30 ticks at Update10 = roughly 5 seconds
    private const int CLOSE_DELAY_TICKS = 30; 

    public AutoDoorCloserModule( MyGridProgram gridProgram) {
    _p = gridProgram;
    RefreshDoorCache();
	}

    // 2.2 Gathers doors on the grid. We exclude any doors tagged as Airlocks.
public void RefreshDoorCache() {
    _allDoors.Clear();
    _doorTimers.Clear();
    _customCloseLimits.Clear();

    List<IMyDoor> scratchList = new List<IMyDoor>();
    _p.GridTerminalSystem.GetBlocksOfType<IMyDoor>(scratchList);

    for (int i = 0; i < scratchList.Count; i++) {
        IMyDoor door = scratchList[i];

        if (door.CustomData.IndexOf("[Ignore]", StringComparison.OrdinalIgnoreCase) >= 0 ||
            door.CustomData.IndexOf("-ignore", StringComparison.OrdinalIgnoreCase) >= 0 ||
            door.CustomData.IndexOf("[Hangar]", StringComparison.OrdinalIgnoreCase) >= 0 ||
            door.CustomData.IndexOf("[Airlock]", StringComparison.OrdinalIgnoreCase) >= 0) {
            continue;
        }

        // Check for optional custom delay (e.g. Delay=15 for 15 seconds)
        int delayIdx = door.CustomData.IndexOf("Delay=", StringComparison.OrdinalIgnoreCase);
        if (delayIdx >= 0) {
            int start = delayIdx + 6;
            int end = door.CustomData.IndexOf('\n', start);
            if (end == -1) end = door.CustomData.Length;
            int seconds = 0;
            if (int.TryParse(door.CustomData.Substring(start, end - start).Trim(), out seconds) && seconds > 0) {
                _customCloseLimits[door] = seconds * 6; // 6 ticks per second at Update10
            }
        }

        _allDoors.Add(door);
    }
}

// 3. Update Loop
    public void Update(string command, UpdateType source) {
		// 3.1 If a block count changes on the ship, quietly update our door tracking list
		_doorScratch.Clear();
		_p.GridTerminalSystem.GetBlocksOfType<IMyDoor>(_doorScratch);

		if (_doorScratch.Count != _lastKnownBlockCount) {
			_lastKnownBlockCount = _doorScratch.Count;
			RefreshDoorCache();
		}

        // 3.2 Loop through all regular doors and check if they are left open
        for (int i = 0; i < _allDoors.Count; i++) {
            IMyDoor door = _allDoors[i];
            if (door == null) continue;

            if (door.Status == DoorStatus.Open) {
				int openTicks = 0;
				_doorTimers.TryGetValue(door, out openTicks);
				openTicks++;

				int targetLimit = CLOSE_DELAY_TICKS;
				int customLimit;
				if (_customCloseLimits.TryGetValue(door, out customLimit)) {
					targetLimit = customLimit;
				}

				if (openTicks >= targetLimit) {
					door.CloseDoor();
					openTicks = 0; // Reset
				}
				_doorTimers[door] = openTicks;
			} else {
                // 3.3 If the door is closed, closing, or opening, clear its timer
                if (_doorTimers.ContainsKey(door)) {
                    _doorTimers[door] = 0;
                }
            }
        }
    }
}


																			
// 4: AIRLOCK / HANGAR STORAGE OBJECT

public class AirlockGroup {
    public string Name;
    
    // 4.1 Multi-block lists supporting full Hangar clusters
    public List<IMyAirVent> Vents = new List<IMyAirVent>();
    public List<IMyDoor> InnerDoors = new List<IMyDoor>();
    public List<IMyDoor> OuterDoors = new List<IMyDoor>();
    public List<IMyFunctionalBlock> Lights = new List<IMyFunctionalBlock>();
    public List<IMyTextSurface> Displays = new List<IMyTextSurface>();
    public Dictionary<IMyTerminalBlock, bool> IsHazardAlarm = new Dictionary<IMyTerminalBlock, bool>();

    // 4.2 Allocation-free physical tracking states 
	public int MaxStrobeTicks = -1; // -1 means infinite flash (default)
	public int VacuumStrobeCounter = 0;
    public int ProgressState = 0;
    public int TimeoutCounter = 0;
    public int DelayCounter = 0;
    public float LastPressure = -1f;

    public AirlockGroup(string name) { 
        Name = name; 
    }
}

	
																			
// 5. ADVANCED AIRLOCK / HANGAR ENGINE MODULE

public class AdvancedAirlockEngine : IModule {
    private MyGridProgram _p;
    
    // 5.1 Persistent dictionaries and cache lists to prevent garbage tracking allocation
	private List<IMyTerminalBlock> _totalGridCountScratch = new List<IMyTerminalBlock>();
    private Dictionary<string, AirlockGroup> _airlockGroups = new Dictionary<string, AirlockGroup>(StringComparer.OrdinalIgnoreCase);
    private List<IMyTerminalBlock> _allBlocksCache = new List<IMyTerminalBlock>();
	private bool _strobeToggle = false;
    
    // 5.2 Performance background scanner state trackers
    private int _lastKnownBlockCount = 0;
    private int _scanIndex = 0;
    private bool _isScanning = false;
    private const int BLOCKS_PER_FRAME = 100; 
	private int _autoScanTimer = 0;
    
    // 5.3 Configuration timing metrics matching your system parameters
    private const int FAILSAFE_TIMEOUT_TICKS = 30;
    private const int PRESSURIZATION_DELAY_TICKS = 12;

    public AdvancedAirlockEngine( MyGridProgram gridProgram) {
    _p = gridProgram;
    StartBackgroundRescan();
	}

// 6. Upgrade Loop? wait.. 
    public void Update(string argument, UpdateType source) {
        // 6.1. Monitor for structural grid changes
        _totalGridCountScratch.Clear();
		_p.GridTerminalSystem.GetBlocks(_totalGridCountScratch);
		int currentCount = _totalGridCountScratch.Count;
		if (currentCount != _lastKnownBlockCount && !_isScanning) {
			StartBackgroundRescan();
		}

		_autoScanTimer++;
		if (_autoScanTimer >= 180) {
		_autoScanTimer = 0;
		if (!_isScanning) {
        StartBackgroundRescan();
		}
		}
        // 6.2. Perform one silent background scan block segment if needed
        if (_isScanning) {
            RunScanStep();
        }

        // 6.3. Command execution routing
		if (! _isScanning && ! string. IsNullOrEmpty( argument)) {
		if (string.Equals(argument, "scan", StringComparison.OrdinalIgnoreCase) || 
			string.Equals(argument, "refresh", StringComparison.OrdinalIgnoreCase)) {
			StartBackgroundRescan();
		} else {
			TriggerAirlockCycle( argument);
		}
		}

        // 6.4. Continual automation looping
        if ((source & (UpdateType.Update1 | UpdateType.Update10 | UpdateType.Update100)) != 0) {
            ProcessActiveAirlocks();
        }
    }

// 7 Background scanner MAGIC!
    private void StartBackgroundRescan() {
    _isScanning = true;
	_scanIndex = 0;
	_airlockGroups.Clear();
	_allBlocksCache.Clear();
	// 7.1 Reuse our new class-level scratch list instead of creating targetedScratch
	_totalGridCountScratch.Clear();
	_p.GridTerminalSystem.GetBlocksOfType<IMyAirVent>(_totalGridCountScratch);
	_allBlocksCache.AddRange(_totalGridCountScratch);
	
	_totalGridCountScratch.Clear();
	_p. GridTerminalSystem.GetBlocksOfType< IMyButtonPanel>( _totalGridCountScratch);
	_allBlocksCache. AddRange( _totalGridCountScratch);

	_totalGridCountScratch.Clear();
	_p.GridTerminalSystem.GetBlocksOfType<IMyDoor>(_totalGridCountScratch);
	_allBlocksCache.AddRange(_totalGridCountScratch);
	
	_totalGridCountScratch.Clear();
	_p.GridTerminalSystem.GetBlocksOfType<IMyLightingBlock>(_totalGridCountScratch);
	_allBlocksCache.AddRange(_totalGridCountScratch);
	
	_totalGridCountScratch.Clear();
	_p.GridTerminalSystem.GetBlocksOfType<IMyTextPanel>(_totalGridCountScratch);
	_allBlocksCache.AddRange(_totalGridCountScratch);
	
	_totalGridCountScratch.Clear();
	_p.GridTerminalSystem.GetBlocksOfType<IMyCockpit>(_totalGridCountScratch);
	_allBlocksCache.AddRange(_totalGridCountScratch);

    _totalGridCountScratch.Clear(); // Empty our persistent list
	_p.GridTerminalSystem.GetBlocks(_totalGridCountScratch); // Fill it safely
	_lastKnownBlockCount = _totalGridCountScratch.Count;
	    _p.Echo($"[Airlock] Grid updated. Indexing {_allBlocksCache.Count} targeted blocks...");
}

// 8. COMMAND ROUTING & RECOVERY LOGIC
    void TriggerAirlockCycle(string groupTag) {
        AirlockGroup group;
        if (!_airlockGroups.TryGetValue(groupTag, out group)) return;
        if (group.InnerDoors.Count == 0 || group.OuterDoors.Count == 0 || group.Vents.Count == 0) {
            _p.Echo($"[Error] Group {groupTag} is missing critical blocks!");
            return;
        }

        // 8.1 PHYSICAL STATE RECOVERY (Directly adapted from your original design)
        // We look at index [0] (the first door) to read the physical status of the room
        IMyDoor primaryInner = group.InnerDoors[0];
        IMyDoor primaryOuter = group.OuterDoors[0];
        IMyAirVent primaryVent = group.Vents[0];

        // 8.2 If the script just booted up and everything is sealed, recover safely
/*	    if (group.ProgressState == 0 && primaryInner.Status == DoorStatus.Closed && primaryOuter.Status == DoorStatus.Closed) {
            // Open the inner doors safely to default to base-access mode
            for (int i = 0; i < group.InnerDoors.Count; i++) {
                group.InnerDoors[i].Enabled = true;
                group.InnerDoors[i].OpenDoor();
            }
            for (int i = 0; i < group.OuterDoors.Count; i++) {
                group.OuterDoors[i].Enabled = false;
                group.OuterDoors[i].CloseDoor();
            }
            for (int i = 0; i < group.Vents.Count; i++) group.Vents[i].Depressurize = false;
            ToggleGroupLights(group, false);
            return; 
        } 
*/

        // 8.3 Otherwise, run your standard cycling flip logic across all blocks in the lists
        ToggleGroupLights(group, true);
        bool openingOutside = (!primaryOuter.Enabled || primaryInner.Status == DoorStatus.Open || primaryInner.Status == DoorStatus.Opening);

        if (openingOutside) {
			for (int i = 0; i < group.InnerDoors.Count; i++) { group.InnerDoors[i].Enabled = true; group.InnerDoors[i].CloseDoor(); }
            group.ProgressState = 2; // Depressurizing to go out
            for (int i = 0; i < group.Vents.Count; i++) group.Vents[i].Depressurize = true;
        } else {
			for (int i = 0; i < group.OuterDoors.Count; i++) { group.OuterDoors[i].Enabled = true; group.OuterDoors[i].CloseDoor(); }
            group.ProgressState = 1; // Pressurizing to come in
            for (int i = 0; i < group.Vents.Count; i++) group.Vents[i].Depressurize = false;
        }

        group.TimeoutCounter = 0;
        group.DelayCounter = 0;
        group.LastPressure = primaryVent.GetOxygenLevel();
    }

    
																				
// 9. ZERO-ALLOCATION PARSER & SORTER HELPERS
    private void RunScanStep() {
        int limit = Math.Min(_scanIndex + BLOCKS_PER_FRAME, _allBlocksCache.Count);
        
        for (int i = _scanIndex; i < limit; i++) {
            IMyTerminalBlock block = _allBlocksCache[i];
            if (block == null || block.CubeGrid != _p.Me.CubeGrid) continue;

            string groupName, role;
            if (TryExtractAirlockConfig(block.CustomData, out groupName, out role)) {
                AirlockGroup airlock;
                if (!_airlockGroups.TryGetValue(groupName, out airlock)) {
                    airlock = new AirlockGroup(groupName);
                    _airlockGroups[groupName] = airlock;
                }
                SortBlockIntoRole(block, role, airlock);
            }
        }
	// 9.1 
        _scanIndex = limit;
        if (_scanIndex >= _allBlocksCache.Count) {
			_isScanning = false;  // dont remove or it sits in always scanning mode...
			_totalGridCountScratch.Clear(); // Empty our persistent list
			_p.GridTerminalSystem.GetBlocks(_totalGridCountScratch); // Fill it safely
			_lastKnownBlockCount = _totalGridCountScratch.Count;
			((Program)_p).Closer.RefreshDoorCache();
            _p.Echo($"[Scanner] Initialization complete. Mapped {_airlockGroups.Count} groups.");
        }
    }

// 10. Airlock Config Extractor
    private bool TryExtractAirlockConfig(string customData, out string group, out string role) {
        group = null; role = null;
        if (customData.IndexOf("[Airlock]", StringComparison.OrdinalIgnoreCase) == -1) return false;

        // Custom string line-scanning loops to strictly prevent server GC string allocations
        int startPos = 0;
        while (startPos < customData.Length) {
            int endPos = customData.IndexOf('\n', startPos);
            if (endPos == -1) endPos = customData.Length;

            int lineLen = endPos - startPos;
            if (lineLen > 0) {
                // Look for tags directly without using Split()
                if (lineLen > 6 && customData.IndexOf("Group=", startPos, 6, StringComparison.OrdinalIgnoreCase) != -1) {
                    group = customData.Substring(startPos + 6, lineLen - 6).Trim();
                } else if (lineLen > 5 && customData.IndexOf("Role=", startPos, 5, StringComparison.OrdinalIgnoreCase) != -1) {
                    role = customData.Substring(startPos + 5, lineLen - 5).Trim();
                }
            }
            startPos = endPos + 1;
        }
        return (!string.IsNullOrEmpty(group) && !string.IsNullOrEmpty(role));
    }

// 11. Role Sorting "Sorting Room"
    private void SortBlockIntoRole(IMyTerminalBlock block, string role, AirlockGroup airlock) {
        if (block is IMyAirVent && string.Equals(role, "Vent", StringComparison.OrdinalIgnoreCase)) airlock.Vents.Add((IMyAirVent)block);
        else if (block is IMyDoor && string.Equals(role, "InnerDoor", StringComparison.OrdinalIgnoreCase)) airlock.InnerDoors.Add((IMyDoor)block);
        else if (block is IMyDoor && string.Equals(role, "OuterDoor", StringComparison.OrdinalIgnoreCase)) {
			airlock.OuterDoors.Add((IMyDoor) block);
		}
        else if (block is IMyFunctionalBlock && string.Equals(role, "Light", StringComparison.OrdinalIgnoreCase)) {
			airlock.Lights.Add((IMyFunctionalBlock)block);
			// Flag if block is tagged as a hazard tracker and parse optional timeout values
			bool hasHazardTag = block.CustomData.IndexOf("Hazard", StringComparison.OrdinalIgnoreCase) >= 0;
			airlock.IsHazardAlarm[block] = hasHazardTag;
			int timeoutIdx = block.CustomData.IndexOf("Timeout=", StringComparison.OrdinalIgnoreCase);
			if (timeoutIdx >= 0) {
				int start = timeoutIdx + 8;
				int end = block.CustomData.IndexOf('\n', start);
			if (end == -1) end = block.CustomData.Length;
				int seconds = 0;
			if (int.TryParse(block.CustomData.Substring(start, end - start).Trim(), out seconds)) {
				airlock.MaxStrobeTicks = seconds * 6;
			}
			}
		}

        else if (string.Equals(role, "ALDisplay", StringComparison.OrdinalIgnoreCase)) {
    if (block is IMyTextSurface) {
        airlock.Displays.Add((IMyTextSurface)block);
    }
    else if (block is IMyTextSurfaceProvider) {
        var provider = block as IMyTextSurfaceProvider;
        if (provider != null && provider.SurfaceCount > 0) {
            airlock.Displays.Add(provider.GetSurface(0));
        }
    }
}
    }

// 12. Lighting configuration
    private void ToggleGroupLights(AirlockGroup group, bool turnOn) {
    VRageMath.Color emergencyRed = new VRageMath.Color(255, 0, 0);
    VRageMath.Color standbyWhite = new VRageMath.Color(255, 255, 255);

        // Binary Switch: Is the oxygen density inside the chamber under a safe 5% threshold?
		bool isVacuum = group.Vents.Count > 0 && group.Vents[0].GetOxygenLevel() < 0.05f;


    for (int i = 0; i < group.Lights.Count; i++) {
        var light = group.Lights[i] as IMyLightingBlock;
        if (light == null) continue;

        bool isDedicatedHazard = false;
        group.IsHazardAlarm.TryGetValue(light, out isDedicatedHazard);

        // Check A: Dedicated Hazard Lights (Motion Strobe Switch)
        if (isDedicatedHazard) {
            light.Color = emergencyRed;
            light.Enabled = turnOn; // Flashes furiously while system is moving/active
        }
        // Check B: Normal Room Lights (Atmospheric Vacuum Switch)
        else {
            // Vacuum is ON = Red warning. Vacuum is OFF = Safe white standby.
            light.Color = isVacuum ? emergencyRed : standbyWhite;
            light.Enabled = true;
        }
    }
}
// 13. CORE RUNTIME AUTOMATION LOOP
// Who is on first, what is on second!
    private void ProcessActiveAirlocks() {
        foreach (var kvp in _airlockGroups) {
			AirlockGroup group = kvp.Value;
			ToggleGroupLights(group, group.ProgressState != 0 && _strobeToggle);
			
			if (group.ProgressState == 0) {
				float currentPressure = group.Vents.Count > 0 ? group.Vents[0].GetOxygenLevel() : 0f;
				string pressureText = (currentPressure * 100f).ToString("F0");
				UpdateDisplays(group, $"=== {group.Name.ToUpper()} ===\n\nSTATUS: READY\nPRESSURE: {pressureText}%");
				continue;
			}
		
		
			
			if (group.InnerDoors.Count == 0 || group.OuterDoors.Count == 0 || group.Vents.Count == 0) {
            continue; // Skip this group safely until it is fully set up
        }
    // 13.1 INITIALIZATION / BOOT RECOVERY ---
			if (group.ProgressState == 0) {
			bool innerClosed = true;
			bool outerClosed = true;
				foreach (var d in group.InnerDoors) if (d.Status != DoorStatus.Closed) innerClosed = false;
				foreach (var d in group.OuterDoors) if (d.Status != DoorStatus.Closed) outerClosed = false;
			// If a brand new airlock is fully sealed on both sides, safely default to base-access mode
				if (innerClosed && outerClosed) {
					foreach (var d in group.OuterDoors) d.Enabled = false; // Keep outer dead
					foreach (var d in group.InnerDoors) {
						d.Enabled = true;   // Wake up inner
						d.OpenDoor();      // Open to base
					}
				foreach (var v in group.Vents) v.Depressurize = false; // Keep room filled
			ToggleGroupLights(group, false);
				}
			}
	// 13.2 MECHANICAL CLOSURE & TRACKING ---
			bool doorsSealed = true;
			bool jam = false;
			// We only monitor the doors that are supposed to be closing based on the loop direction
			var activeClosingDoors = (group.ProgressState == 2) ? group.InnerDoors : group.OuterDoors;
						
			foreach (var d in activeClosingDoors) {
				if (d.Status != DoorStatus.Closed) {
					doorsSealed = false;
					// ~5 seconds at Update10 to trigger the warning message
					if (group.TimeoutCounter > 30) jam = true; 
				}
			}

			if (!doorsSealed) {
				// 30-second absolute timeout to abort a stuck closing sequence (180 ticks)
				if (group.TimeoutCounter > 180) {
				// Restore power AND physically open the active doors so the player is released
				for (int i = 0; i < activeClosingDoors.Count; i++) {
					activeClosingDoors[i].Enabled = true;
					activeClosingDoors[i].OpenDoor(); // Release them safely
				}
				group.ProgressState = 0; // Return system to neutral idle
				continue; // Move on to next airlock group
				}
    
				UpdateDisplays(group, jam ? "WARNING\nSTAND CLEAR\nDOOR OBSTRUCTED" : "=== CYCLING ===\n\nSECURING CHAMBER...");
				group.TimeoutCounter++;
				continue; 
			}

			// The moment they seal, we power down ONLY the doors that just finished moving
			// We check index 0. If it's still enabled, this is our one-time trigger frame!
			if (activeClosingDoors.Count > 0 && activeClosingDoors[0].Enabled) {
				for (int i = 0; i < activeClosingDoors.Count; i++) {
				activeClosingDoors[i].Enabled = false;
				}
			}

	// 13.3 ISOLATION STEP (EXECUTES ONCE ON RECOVERY) ---
		// The moment they seal, we power down ONLY the doors that just finished moving
		// foreach (var d in activeClosingDoors) d.Enabled = false;  Faulty  moved to 13.6
	// 13.4 GAS TRANSFER & STALL SYSTEM ---
group.TimeoutCounter++; // Keep tracking time for the gas phase
bool targetPressureMet = true;
foreach (var v in group.Vents) {
    // If heading out (State 2), we check for Depressurized status OR if oxygen level drops below 5%
    if (group.ProgressState == 2) {
        if (v.Status != VentStatus.Depressurized && v.GetOxygenLevel() > 0.05f) {
            targetPressureMet = false;
        }
    } else {
        // If coming in (State 1), we wait for Pressurized status
        if (v.Status != VentStatus.Pressurized) {
            targetPressureMet = false;
        }
    }
}

// 13.5 Intentional stall check: Calculate a ceiling based on how many blocks are in the system
	int stallCeilingTicks = 10 + (group.Vents.Count * 10) + (group.OuterDoors.Count * 10);
	bool stallDetected = group.TimeoutCounter >= stallCeilingTicks;
	// Smart O2 Tank Override
	if (group.ProgressState == 2) {
		_totalGridCountScratch.Clear();
		_p.GridTerminalSystem.GetBlocksOfType<IMyGasTank>(_totalGridCountScratch);
		bool tanksFull = false;
    for (int t = 0; t < _totalGridCountScratch.Count; t++) {
		var tank = _totalGridCountScratch[t] as IMyGasTank;
        if (tank != null && tank.DefinitionDisplayNameText.IndexOf("Oxygen", StringComparison.OrdinalIgnoreCase) >= 0) {
            if (tank.FilledRatio >= 0.99) tanksFull = true;
        }
    }
    if (tanksFull) {
        // Update the tiny screens with a punchy message before jumping states
        UpdateDisplays(group, "=== WARNING ===\n\n  O2 TANKS FULL!\n  CANNOT VENT");
        stallDetected = true; 
    }
}
	if (!targetPressureMet && !stallDetected) {
		float currentPressure = group.Vents.Count > 0 ? group.Vents[0].GetOxygenLevel() : 0f;
		UpdateDisplays(group, $"=== CYCLING ===\n\nPRESSURE: {(currentPressure * 100f).ToString("F0")}%\n\nPLEASE WAIT...");
		continue; // Wait for the next tick
	}


// 13.6 HANGARS (ONE-SIDED DESTINATION ACTIVATION)
	// If we reach this point, either the pressure is perfect OR the stall check saved us from being trapped
	foreach (var d in activeClosingDoors) d.Enabled = false;

var destinationDoors = (group.ProgressState == 2) ? group.OuterDoors : group.InnerDoors;
foreach (var d in destinationDoors) {
    d.Enabled = true; // Power up ONLY the destination side
    d.OpenDoor(); // Command it to move open
}

// 13.7 Turn off warning lights, clear trackers, and go back to happy standby
	ToggleGroupLights(group, false);
		IMyAirVent primaryVent = group.Vents[0];
        bool isVacuum = primaryVent.GetOxygenLevel() < 0.95f;

        // 13.7.1. ACTIVE CYCLING STATE: Always flash furiously, reset the idle tracking timer
        if (group.ProgressState != 0) {
            ToggleGroupLights(group, _strobeToggle);
            group.VacuumStrobeCounter = 0;
        } 
        // 13.7.2. IDLE VACUUM STATE: Evaluate custom player thresholds
        else if (isVacuum) {
            // If MaxStrobeTicks is -1, it flashes forever. Otherwise, check if we are under the limit.
            bool underTimeoutLimit = (group.MaxStrobeTicks == -1) || (group.VacuumStrobeCounter < group.MaxStrobeTicks);
            
            if (underTimeoutLimit) {
                ToggleGroupLights(group, _strobeToggle); // Keep flashing
                group.VacuumStrobeCounter++;           // Advance the countdown ticker
            } else {
                ToggleGroupLights(group, false);         // Time's up! Shut down the alarm.
            }
        } 
        // 13.7.3. SAFE PRESSURIZED STATE: Reset counters and turn lights off
        else {
            ToggleGroupLights(group, false);
            group.VacuumStrobeCounter = 0;
        }
		
		// LEAVE IT ALONE!
        group.ProgressState = 0;  //Do not remove, this will simply cause a logic loop error.
		// LEAVE IT ALONE!
        } // foreach (var kvp in _airlockGroups)
    } // END of 13!  yes.. tahts long, dont eat this!

// 14. Update Displays
    private void UpdateDisplays(AirlockGroup group, string message) {
        for (int i = 0; i < group.Displays.Count; i++) {
            var surface = group.Displays[i];
            surface.ContentType = VRage.Game.GUI.TextPanel.ContentType.TEXT_AND_IMAGE;
            surface.WriteText(message);
        }
    }
}

// ============================================================================
// 15. DEDICATED HANGAR BAY MODULE
// ============================================================================
public class HangarGroup {
    public string Name;
    public List<IMyDoor> Doors = new List<IMyDoor>();
    public List<IMyAirVent> Vents = new List<IMyAirVent>();
    public List<IMyLightingBlock> Lights = new List<IMyLightingBlock>();
    public HashSet<IMyLightingBlock> HazardLights = new HashSet<IMyLightingBlock>();
    public int State = 0; // 0 = Idle, 1 = Closing, 2 = Venting to Open
}

public class HangarBayModule : IModule {
    private MyGridProgram _p;
    private Dictionary<string, HangarGroup> _groups = new Dictionary<string, HangarGroup>(StringComparer.OrdinalIgnoreCase);
    private List<IMyTerminalBlock> _scratch = new List<IMyTerminalBlock>();
    private int _lastBlockCount = 0;
    private int _scanTimer = 0;
    private bool _strobe = false;
	private HashSet<IMyAirVent> _depressurizeVents = new HashSet<IMyAirVent>();
	private HashSet<IMyLightingBlock> _activeLights = new HashSet<IMyLightingBlock>();


    public HangarBayModule(MyGridProgram gridProgram) {
        _p = gridProgram;
        ScanGrid();
    }
	
public void Update(string arg, UpdateType src) {
        // Rescan on grid block count change or every ~30s (180 ticks)
        _scratch.Clear();
        _p.GridTerminalSystem.GetBlocks(_scratch);
        if (_scratch.Count != _lastBlockCount || ++_scanTimer >= 180) {
            _lastBlockCount = _scratch.Count;
            _scanTimer = 0;
            ScanGrid();
        }

        // Handle button / manual group commands
        if (!string.IsNullOrEmpty(arg)) {
            if (string.Equals(arg, "scan", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(arg, "refresh", StringComparison.OrdinalIgnoreCase)) {
                ScanGrid();
				((Program)_p).Closer.RefreshDoorCache();
            } else {
                HandleHangarCommand(arg.Trim());
            }
        }

        // Run active cycles & shared vent/light states
        if ((src & (UpdateType.Update1 | UpdateType.Update10 | UpdateType.Update100)) != 0) {
            _strobe = !_strobe;
            ProcessHangars();
        }
    }

    private void HandleHangarCommand(string rawArg) {
        string groupName = rawArg;
        string mode = "";
        if (!_groups.ContainsKey(rawArg)) {
            int colon = rawArg.LastIndexOf(':');
            if (colon >= 0) {
                groupName = rawArg.Substring(0, colon).Trim();
                mode = rawArg.Substring(colon + 1).Trim();
            }
        }
        HangarGroup hg;
		if (!_groups.TryGetValue(groupName, out hg) || hg.Doors.Count == 0) return;
		IMyDoor primary = hg.Doors[0];
		bool isClosed = (primary.Status == DoorStatus.Closed || primary.Status == DoorStatus.Closing);
		bool wantOpen = mode.Equals("Open", StringComparison.OrdinalIgnoreCase) || (mode == "" && isClosed);
		bool wantClose = mode.Equals("Close", StringComparison.OrdinalIgnoreCase) || (mode == "" && !isClosed);
        if (wantOpen && (isClosed || hg.State == 1)) {
            // Opening: if no vents exist, open immediately; otherwise vent first
            if (hg.Vents.Count == 0) {
                for (int i = 0; i < hg.Doors.Count; i++) {
                    hg.Doors[i].Enabled = true;
                    hg.Doors[i].OpenDoor();
                }
                hg.State = 0;
            } else {
                hg.State = 2; // Venting before opening
            }
        } else if (wantClose && (!isClosed || hg.State == 2)) {
            // Closing: seal doors right away
            for (int i = 0; i < hg.Doors.Count; i++) {
                hg.Doors[i].Enabled = true;
                hg.Doors[i].CloseDoor();
            }
            hg.State = 1; // Waiting for doors to finish closing
        }
    }

private void ProcessHangars() {
		_depressurizeVents.Clear();
		_activeLights.Clear();
        foreach (var kvp in _groups) {
            HangarGroup hg = kvp.Value;
            if (hg.Doors.Count == 0) continue;

            bool anyDoorNotClosed = false;
            for (int i = 0; i < hg.Doors.Count; i++) {
                if (hg.Doors[i].Status != DoorStatus.Closed) {
                    anyDoorNotClosed = true;
                    break;
                }
            }

            // State 2: Depressurizing bay before opening doors
            if (hg.State == 2) {
                for (int i = 0; i < hg.Vents.Count; i++) _depressurizeVents.Add(hg.Vents[i]);
                for (int i = 0; i < hg.Lights.Count; i++) _activeLights.Add(hg.Lights[i]);

                float o2 = hg.Vents.Count > 0 ? hg.Vents[0].GetOxygenLevel() : 0f;
                if (o2 <= 0.05f) {
                    for (int i = 0; i < hg.Doors.Count; i++) {
                        hg.Doors[i].Enabled = true;
                        hg.Doors[i].OpenDoor();
                    }
                    hg.State = 0;
                }
            }
            // State 1: Closing doors, keep vents/lights active until fully sealed
            else if (hg.State == 1) {
                if (anyDoorNotClosed) {
                    for (int i = 0; i < hg.Vents.Count; i++) _depressurizeVents.Add(hg.Vents[i]);
                    for (int i = 0; i < hg.Lights.Count; i++) _activeLights.Add(hg.Lights[i]);
                } else {
                    hg.State = 0;
                }
            }
            // State 0 (Idle): If doors are open, keep shared vents depressurized & lights active
            else if (anyDoorNotClosed) {
                for (int i = 0; i < hg.Vents.Count; i++) _depressurizeVents.Add(hg.Vents[i]);
                for (int i = 0; i < hg.Lights.Count; i++) _activeLights.Add(hg.Lights[i]);
            }
        }

        // Apply final states across all shared vents and lights without group conflicts
        foreach (var kvp in _groups) {
            HangarGroup hg = kvp.Value;
            for (int i = 0; i < hg.Vents.Count; i++) {
                hg.Vents[i].Depressurize = _depressurizeVents.Contains(hg.Vents[i]);
            }
            for (int i = 0; i < hg.Lights.Count; i++) {
				var light = hg.Lights[i];
				bool isHazard = hg.HazardLights.Contains(light);
				if (_activeLights.Contains(light)) {
					light.Color = new VRageMath.Color(255, 0, 0);
					light.Enabled = isHazard ? true : _strobe;
				} else {
					light.Color = new VRageMath.Color(255, 255, 255);
					light.Enabled = !isHazard;
				}
			}
        }
    }

    private void ScanGrid() {
        _groups.Clear();
        _scratch.Clear();
        _p.GridTerminalSystem.GetBlocks(_scratch);

        for (int i = 0; i < _scratch.Count; i++) {
            IMyTerminalBlock b = _scratch[i];
            if (b == null || b.CubeGrid != _p.Me.CubeGrid) continue;
            if (b.CustomData.IndexOf("[Hangar]", StringComparison.OrdinalIgnoreCase) == -1) continue;

            string groupLine = null;
            string role = "Door";

            string[] lines = b.CustomData.Split('\n');
            for (int l = 0; l < lines.Length; l++) {
                string line = lines[l].Trim();
                if (line.StartsWith("Group=", StringComparison.OrdinalIgnoreCase))
                    groupLine = line.Substring(6).Trim();
                else if (line.StartsWith("Role=", StringComparison.OrdinalIgnoreCase))
                    role = line.Substring(5).Trim();
            }

            if (string.IsNullOrEmpty(groupLine)) continue;

            // Supports comma-separated groups on shared vents/lights (e.g. Group=Bay1,Bay2)
            string[] groupNames = groupLine.Split(',');
            for (int g = 0; g < groupNames.Length; g++) {
                string gName = groupNames[g].Trim();
                if (string.IsNullOrEmpty(gName)) continue;

                HangarGroup hg;
                if (!_groups.TryGetValue(gName, out hg)) {
                    hg = new HangarGroup { Name = gName };
                    _groups[gName] = hg;
                }

                if (b is IMyDoor && string.Equals(role, "Door", StringComparison.OrdinalIgnoreCase))
                    hg.Doors.Add((IMyDoor)b);
                else if (b is IMyAirVent && string.Equals(role, "Vent", StringComparison.OrdinalIgnoreCase))
                    hg.Vents.Add((IMyAirVent)b);
                else if (b is IMyLightingBlock && string.Equals(role, "Light", StringComparison.OrdinalIgnoreCase)) {
					var lightBlock = (IMyLightingBlock)b;
					hg.Lights.Add(lightBlock);
					if (b.CustomData.IndexOf("Hazard", StringComparison.OrdinalIgnoreCase) >= 0) {
						hg.HazardLights.Add(lightBlock);
					}
				}
            }
        }
		_p.Echo($"[Hangar] Mapped {_groups.Count} hangar group(s).");
		((Program)_p).Closer.RefreshDoorCache();
    }
}