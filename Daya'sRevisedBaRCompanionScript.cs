/*v2.1 ===========================================================
  DBaRc — DAYA'S BUILD AND REPAIR COMPANION
  QUICK SETUP GUIDE — LCD & BLOCK CONFIGURATION
 
 [SENTRY / WORKER CONFIGURATION]
 1. Add "[Sentry]" to a Build and Repair block
    -> Example: "Build and Repair System [Sentry]"
	Use more than one sentry for larger areas.
 2. Leave all extra BaR blocks with their standard names.
		Or any name you want, just dont have [Sentry] on it.

 [LCD STATUS DISPLAY CONFIGURATION]
 1. Place any LCD Panel, Text Panel, or Cockpit/Console block.
 2. Add "[DBaRc]" to the block's terminal name.
    -> Example: "Wide LCD Panel [DBaRc]"
 3. Open the block's CUSTOM DATA and configure the following settings:
 
    ShowTitle=true
    ShowTotals=true
    IgnoreMissing=false
    TextScale=0.8
    DisplayIndex=0
 
 * Note: For multi-screen blocks (like Cockpits or Programmable Blocks), 
   change 'DisplayIndex' to choose which internal screen renders the HUD.
   Ensure the target screen font is set to 'Monospace' for clean columns.

 = COOPERATIVE NETWORKING & GRID ISOLATION: =======================
 By default (GRID_SCOPE_MODE = 0), DBaRc manages your main grid plus
 attached rotors, hinges, and pistons, while stopping at connectors
 so docked ships run independently.
 - Add "[Dock]" or "!manual" to any hinge, rotor, or connector name
   to create a hard isolation boundary (even in Mode 2).
 - If multiple DBaRc PBs share the same active scope, they negotiate
   a master/slave election automatically.

 = USER CONFIGURATION =============================================
 Grid isolation mode for DBaRc:
   0 = Mechanical Subgrids (Default: rotors, hinges, pistons; stops at connectors & [Dock])
   1 = Strict Single Grid  (Only the exact grid this Programmable Block is mounted on)
   2 = Full Construct      (Includes connectors, unless tagged [Dock] or !manual)*/
private int GRID_SCOPE_MODE = 0;
// Enable environmental background defense checks (Turrets & Air Vents).
private bool _enableStructuralDefenses = false;
// Enable BaR secondaries when damage is detected here.
private bool _enableEmergencyTriggers = false;
/* === TROUBLESHOOTING / KNOWN MOD QUIRKS ===
   * BaR Projection Jam (External Mod Behavior):
     If the Nanobot Build and Repair units stay IDLE/SLEEPING despite an active
     projector, the mod's internal target scanner is likely jammed on an
     unbuildable projection block—NOT a DBaRc script bug. Common causes:
     1. Outdated repair blueprint overlapping newly retrofitted blocks (e.g., gravity drives).
     2. Projected ship blocks clipping into voxel ground or shipyard deck (note: if the
        grid is in Station mode or merged to a station, voxels will NOT block placement—the
        BaR will weld the ship straight into the ground until cut loose!).
     3. Missing components or unowned/disconnected grids outside the [Sentry] box.
     Fix: Re-blueprint the updated ship (Ctrl+B), reload & align the projector
     (0 remaining blocks when undamaged), and cycle the Projector Off -> On.
*/
// End of user configuration and readme cheatsheet.
// 
// Internal Script items, do not edit, not for normal user configuration.
private List<IMyTerminalBlock> _allGridBlocks = new List<IMyTerminalBlock>();
private List<IMyTerminalBlock> _scratchBlockList = new List<IMyTerminalBlock>();
private List<IMyShipWelder> _clusterBlocks = new List<IMyShipWelder>();
private List<long> _cachedAssemblers = new List<long>();
private List<long> _activeQueueTargets = new List<long>();
private List<IMyAirVent> _hullVents = new List<IMyAirVent>();
private List<IMyLargeTurretBase> _gridTurrets = new List<IMyLargeTurretBase>();
private IMyShipController _remoteOrCockpit = null;
private List<IMyTextSurface> _statusLCDs = new List<IMyTextSurface>();
private int _activeGraceTicks = 0;
private int _pulseTimer = 0;
private int _cachedBlockCount = 0;
private bool _isClusterActive = false;
private bool _emergencyWoken = false;
private List<IMyProgrammableBlock> _gridCompanions = new List<IMyProgrammableBlock>();
private System.Text.StringBuilder _lcdBuffer = new System.Text.StringBuilder();
private List<MyProductionItem> _asmQueueBuffer = new List<MyProductionItem>();
private double _coopWakeTimer = 0;
private double _elapsedTimeSim = 0;
private int _scanStep = 0;
public Program() {
	Runtime.UpdateFrequency = UpdateFrequency.Update100; // Triggers roughly every 1.6 seconds
	//Self Name Badging
	var pbScreen = Me.GetSurface(0);
	if (pbScreen != null) {
		pbScreen.ContentType = ContentType.TEXT_AND_IMAGE;
		pbScreen.Font = "Monospace";
		pbScreen.FontSize = 1.4f;
		pbScreen.Alignment = TextAlignment.CENTER;
		pbScreen.WriteText("\nDBaRc v2.1\nACTIVE", false);
	}
	RefreshGridCaches();
	 _cachedBlockCount = _allGridBlocks.Count;
	}
public void Main(string argument) 
{	
	// ==========================================
    // PHASE 1: TIMEKEEPING & MANUAL COMMANDS
    // ==========================================
    _elapsedTimeSim += Runtime.TimeSinceLastRun.TotalSeconds;
    // --- SENTRY CONTROL SAFETY GATE ---
    bool anySentryActive = false;
    for (int i = 0; i < _clusterBlocks.Count; i++) {
        var bar = _clusterBlocks[i];
        if (bar == null || bar.Closed || !bar.IsFunctional) {
            RefreshGridCaches();
            break;
        }
        if (IsSentry(bar) && bar.Enabled) {
            anySentryActive = true;
            break;
        }
    }

	if (!anySentryActive && _clusterBlocks.Count > 0) {
		for (int i = 0; i < _clusterBlocks.Count; i++) {
			var worker = _clusterBlocks[i] as IMyFunctionalBlock;
			if (worker != null && !IsSentry(worker) && worker.Enabled) worker.Enabled = false;
		}
		_isClusterActive = false;
		_emergencyWoken = false;
		_pulseTimer = 0;
		_scanStep = 0;
		UpdateLightweightLCD();
		Echo("SYSTEM PAUSED: All [Sentry] units are manually turned OFF.");
		return;
	}
    if (argument.Equals("wake", StringComparison.OrdinalIgnoreCase)) {
        ForceSystemWake();
        RefreshGridCaches();
    }
	
    // ==========================================
    // PHASE 2: FLEET & INFRASTRUCTURE DISCOVERY
    // ==========================================
    _gridCompanions.Clear();
    GridTerminalSystem.GetBlocksOfType<IMyProgrammableBlock>(_gridCompanions, pb =>
        pb.IsFunctional &&
        pb.Enabled && // FIX: Turned-off blocks are completely cast out of the election
        IsInScope(pb) &&
        pb.CustomName.IndexOf("DBaRc", StringComparison.OrdinalIgnoreCase) >= 0);

    // ==========================================
    // PHASE 3: SELF-IDENTITY & COMPLIANCE TAGGING
    // ==========================================
    bool nameCheck = Me.CustomName.IndexOf("DBaRc", StringComparison.OrdinalIgnoreCase) < 0;
    if (nameCheck) {
        Me.CustomName += " [DBaRc]";
    }
	// ==========================================
    // PHASE 4: MULTI-BLOCK ARBITRATION (CO-OP)
    // ==========================================
        _pulseTimer++; // Increment our background loop clock ticker

        // TOPOLOGY HEARTBEAT CHECK: Run a low-cost structure sanity sweep every ~1.6 seconds
        if (_pulseTimer % 10 == 0) {
            List<IMyTerminalBlock> activeValidationCheck = new List<IMyTerminalBlock>();
            GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(activeValidationCheck, b => IsInScope(b));
            
            // If blocks dropped (rover uncoupled), force an immediate hard cache reset!
            if (activeValidationCheck.Count != _allGridBlocks.Count) {
                Echo("HEARTBEAT: Structural detachment caught! Recalibrating local grid factory...");
                RefreshGridCaches();
                _allGridBlocks = activeValidationCheck;
                _cachedBlockCount = _allGridBlocks.Count;
            }
        }

        bool multiBlock = _gridCompanions.Count > 1;
        if (multiBlock) {
            _gridCompanions.Sort((x, y) => x.EntityId.CompareTo(y.EntityId));
            long masterId = _gridCompanions[0].EntityId;
            if (masterId != Me.EntityId) {
                _coopWakeTimer = _elapsedTimeSim + 5.0;
            }
        }

    // ==========================================
    // PHASE 5: COOPERATIVE STANDBY GATEWAY
    // ==========================================
    if (_elapsedTimeSim < _coopWakeTimer) {
    _isClusterActive = false;
    _pulseTimer = 0;
    UpdateLightweightLCD();
    return;
	}

    // ==========================================
    // PHASE 6: HEALTH CHANNELS & SAFETY CHECKS
    // ==========================================
    CheckEmergencyTriggers();

//'reference' to the 'reference' could not be found while the file for the 'reference' itself is still being created

    // PHASE 7: ADAPTIVE PULSE CLOCK
    // ==========================================
    int dynamicTargetDuration = 20; // Default sleep profile

    if (_emergencyWoken) {
        dynamicTargetDuration = 4;
    } else if (_isClusterActive) {
        dynamicTargetDuration = 6;
    } else if (_remoteOrCockpit != null && _remoteOrCockpit.IsFunctional) {
        double currentSpeed = _remoteOrCockpit.GetShipSpeed();
        if (currentSpeed > 20.0) { dynamicTargetDuration = 4; }
        else if (currentSpeed > 1.0) { dynamicTargetDuration = 8; }
    }

    UpdateLightweightLCD();
	
// 3. Gather local valid functional devices on this construct
  if (_clusterBlocks.Count == 0) return;
    var masterScanner = _clusterBlocks[0];
    var functionalMaster = masterScanner as IMyFunctionalBlock;
// 4. Standby Staged Pulse Logic (When cluster is not actively building)
    if (!_isClusterActive) {
        // STAGE 0: Check the Sentry immediately every tick. Only sleep if the grid is totally clear.
        if (_scanStep == 0) {
            // Instantly wake up the state machine if the Sentry detects work right now
            bool sentryFoundWork = false;
			for (int i = 0; i < _clusterBlocks.Count; i++) {
				if (!IsSentry(_clusterBlocks[i])) break;
				if (!_clusterBlocks[i].Enabled) continue;
				if (EvaluateMissingComponents(_clusterBlocks[i])) {
					sentryFoundWork = true;
					break;
				}
			}
			if (sentryFoundWork) {
                _isClusterActive = true;
                _emergencyWoken = false;
                _pulseTimer = 0;
                _activeGraceTicks = 6; // Set the 10-second active holding gate window here!
            }
            // Otherwise, wait for the standard timed pulse to do a deep infrastructure scan
            else if (_pulseTimer >= dynamicTargetDuration) {
                _pulseTimer = 0; 
                _scanStep = 2; // Progress to multi-block check stage
            }
            else {
                return; // No work found and timer isn't up, stay asleep
            }
        }

    // STAGE 2: Evaluation window. Scan for work using standard for-loops (zero-allocation)
    if (_scanStep == 2) {
        bool workFound = false;
        for (int i = 0; i < _clusterBlocks.Count; i++) {
            
            // FIX: Skip checking secondary blocks if they are currently powered down
            if (!_clusterBlocks[i].Enabled) continue;

            if (EvaluateMissingComponents(_clusterBlocks[i])) {
                workFound = true;
                break;
            }
        }
        if (workFound) {
            _isClusterActive = true;
            _emergencyWoken = false;
            _scanStep = 0;
        } else {
            _scanStep = 3;
        }
    }
    // STAGE 3: Cool down / Sleep mode.
    if (_scanStep == 3) {
        // power down secondary BaR workers
        for (int i = 1; i < _clusterBlocks.Count; i++) {
                var worker = _clusterBlocks[i] as IMyFunctionalBlock;
                if (worker == null) continue;
                // Check if this specific BaR is a sentry
                if (IsSentry(worker)) continue;
                // If it's just an extra BaR, let it rest
                if (worker.Enabled) { worker.Enabled = false; }
            }
        _scanStep = 0; // Return to Stage 0 monitor loop
        UpdateLightweightLCD();
        return;
    }
}// end if !_isClusterActive


    // ==========================================================
    // PHASE 8: ACTIVE CONSTRUCTION & AUTOMATED ASSEMBLER QUEUE
    // ==========================================================
    if (_isClusterActive) {
        // 1. ROBUST MULTI-BLOCK SCAN: Check if ANY block in the cluster still has active work
        bool stillHasWork = false;
        for (int i = 0; i < _clusterBlocks.Count; i++) {
            if (!_clusterBlocks[i].Enabled) continue;
            var inv = _clusterBlocks[i].GetInventory(0);
            if (EvaluateMissingComponents(_clusterBlocks[i]) || (inv != null && inv.CurrentVolume > 0)) {
                stillHasWork = true;
                break; // Early breakout: the instant work is found, stop scanning to preserve server sim-speed
            }
        }

        // 3. NETWORK CONTROL: Synchronize all secondary workers with the active work state
        for (int i = 1; i < _clusterBlocks.Count; i++) {
            var worker = _clusterBlocks[i] as IMyFunctionalBlock;
            if (worker == null) continue;
            // Check if this specific unit is an active eyes-on sector sentry
            if (IsSentry(worker)) continue;

            // Sync standard generic builders cleanly with the production queue demand
            if (worker.Enabled != stillHasWork) {
                worker.Enabled = stillHasWork;
            }
        }
		// 4. PRODUCTION ENGINE: Query each active block for missing parts to push down to the assembly line
        if (stillHasWork) {
            _cachedAssemblers.Clear();
            GridTerminalSystem.GetBlocksOfType<IMyAssembler>(_scratchBlockList, b => b.IsFunctional && ((IMyFunctionalBlock)b).Enabled && IsInScope(b));
            for (int a = 0; a < _scratchBlockList.Count; a++) {
                var asm = _scratchBlockList[a] as IMyAssembler;
                if (asm != null && !asm.CooperativeMode) _cachedAssemblers.Add(asm.EntityId);
            }
            _cachedAssemblers.Sort();

            if (_cachedAssemblers.Count > 0) {
                for (int i = 0; i < _clusterBlocks.Count; i++) {
                    // Only pull missing item profiles from blocks that are currently active and tracking work
                    if (_clusterBlocks[i].Enabled && EvaluateMissingComponents(_clusterBlocks[i])) {
                        PushMissingToProductionCache(_clusterBlocks[i], _cachedAssemblers);
                    }
                }
            }
        }

        // 5. CYCLE COMPLETION: Hold the system open to catch slow mod text updates (5-10s delay)
        if (!stillHasWork) {
            if (_activeGraceTicks > 0) {
                _activeGraceTicks--;
                stillHasWork = true; // Overrides the state flag to keep Phase 8 looping hot!
            } else {
                _isClusterActive = false;
                _scanStep = 0;
            }
        } else {
            _activeGraceTicks = 6; // Reset the window to 9.6s whenever active work is verified
        }
    }
    UpdateLightweightLCD();
} // End of Main Method
private void CheckEmergencyTriggers() {
	if (!_enableEmergencyTriggers) return;
    // --- TRIGGER A: BASE RETENTION LAYER ---
    // This is low-cost and stays active to watch your core list count.
    int currentBlocks = _allGridBlocks.Count;
    if (_cachedBlockCount > 0 && currentBlocks < _cachedBlockCount) {
        ForceSystemWake();
    }
    _cachedBlockCount = currentBlocks;
    // --- DEEP ENVIRONMENT SAFETY GATE ---
    // If disabled, the script instantly exits here, saving server memory.
    if (!_enableStructuralDefenses) return;

    // --- TRIGGER B: TURRET THREAT TRACKING ---
    for (int i = 0; i < _gridTurrets.Count; i++) {
        if (_gridTurrets[i].IsFunctional && _gridTurrets[i].HasTarget) {
            ForceSystemWake();
            return;
        }
    }

    // --- TRIGGER C: EXPLOSIVE DEPRESSURIZATION CHECK ---
    for (int i = 0; i < _hullVents.Count; i++) {
        var vent = _hullVents[i];
        if (vent.IsFunctional && vent.CanPressurize && !vent.Depressurize) {
            if (vent.GetOxygenLevel() < 0.01f) {
                ForceSystemWake();
                return;
            }
        }
    }
} // END void CheckEmergencyTriggers

private bool IsSentry(IMyTerminalBlock block) {
    return block != null && block.CustomName.IndexOf("[Sentry]", StringComparison.OrdinalIgnoreCase) >= 0;
}

// DO NOT edit this section, these are 'very' specific to Build and repair
private bool EvaluateMissingComponents(IMyShipWelder master) {
    if (master == null || !master.IsFunctional) return false;

    // 1. MISSING COMPONENTS CHECK: Stay awake if waiting on assembler production
    try {
        var missing = master.GetValue<Dictionary<VRage.Game.MyDefinitionId, int>>("BuildAndRepair.MissingComponents");
        if (missing != null && missing.Count > 0) return true;
    } catch { }

    // 2. GRINDING CHECK: Look for active grids in the mod's grinding queue
    try {
        var grindTargets = master.GetValue<List<IMySlimBlock>>("BuildAndRepair.PossibleGrindTargets");
        if (grindTargets != null && grindTargets.Count > 0) return true;
    } catch { }

    // 3. CUSTOMINFO CHECK: Mod writes live status and targets to CustomInfo (not DetailedInfo!)
    string info = master.CustomInfo;
    if (!string.IsNullOrEmpty(info)) {
        if (info.IndexOf("Welding", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (info.IndexOf("Current Target:", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (info.IndexOf("Missing", StringComparison.OrdinalIgnoreCase) >= 0) return true;
    }

    return false; // Total system clear, safe to sleep
}
// DO NOT edit this section, these are 'very' specific to Build and repair
private void PushMissingToProductionCache(IMyShipWelder master, List<long> targetAssemblers) {
    try {
        var missing = master.GetValue<Dictionary<VRage.Game.MyDefinitionId, int>>("BuildAndRepair.MissingComponents");
        var ensureQueued = master.GetValue<Func<IEnumerable<long>, VRage.Game.MyDefinitionId, int, int>>("BuildAndRepair.ProductionBlock.EnsureQueued");
        if (ensureQueued == null) return;

        // 1. HIGH-SPEED DIRECT DICTIONARY COUPLING
        if (missing != null && missing.Count > 0) {
            foreach (var item in missing) {
                if (item.Value > 0) {
                    // Create the Blueprint ID name from the dictionary element data to read the queue
                    _lcdBuffer.Clear();
                    _lcdBuffer.Append("MyObjectBuilder_BlueprintDefinition/").Append(item.Key.SubtypeName);
                    var blueprintId = VRage.Game.MyDefinitionId.Parse(_lcdBuffer.ToString());

                    // Create the Component ID name from the dictionary element data for the API injection target
                    _lcdBuffer.Clear();
                    _lcdBuffer.Append("MyObjectBuilder_Component/").Append(item.Key.SubtypeName);
                    var componentId = VRage.Game.MyDefinitionId.Parse(_lcdBuffer.ToString());

                    bool itemIsAlreadyInFlight = false;

                    // Loop through all physical assemblers on the grid construct (Your Loop Layout!)
                    for (int a = 0; a < _scratchBlockList.Count; a++) {
                        var asm = _scratchBlockList[a] as IMyProductionBlock;
                        if (asm == null || !asm.IsFunctional || !asm.Enabled) continue;

                        _asmQueueBuffer.Clear();
                        asm.GetQueue(_asmQueueBuffer);

                        for (int q = 0; q < _asmQueueBuffer.Count; q++) {
                            if (_asmQueueBuffer[q].BlueprintId == blueprintId) {
                                itemIsAlreadyInFlight = true;
                                break;
                            }
                        }
                        if (itemIsAlreadyInFlight) break;
                    }

                    // If it is already scheduled anywhere in the network, skip pushing a duplicate task
                    if (itemIsAlreadyInFlight) continue;

                    // FIX: Pass the correct Component ID type to the Build & Repair mod API delegate
                    ensureQueued(targetAssemblers, componentId, item.Value);
                }
            }
            return;
        }
		
        string info = master.CustomInfo;
        if (string.IsNullOrEmpty(info)) return;

        // ZERO ALLOCATION STREAM PARSER
        bool parsingItems = false;
        int lineStart = 0;
        while (lineStart < info.Length) {
            int lineEnd = info.IndexOf('\n', lineStart);
            if (lineEnd == -1) lineEnd = info.Length;
            // Extract line length cleanly without instantiating an intermediate sub-string object
            int lineLength = lineEnd - lineStart;
            if (lineLength <= 0){
                lineStart = lineEnd + 1;
                continue;
            }
            // High-performance trigger phrase detection matching directly within the main text buffer
            if (!parsingItems) {
                if (info.IndexOf("Missing Components:", lineStart, lineLength, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    info.IndexOf("Missing items:", lineStart, lineLength, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    info.IndexOf("Required:", lineStart, lineLength, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    parsingItems = true;
                    lineStart = lineEnd + 1;
                    continue;
                }
            }

            if (parsingItems) {
                // 1. END OF SECTION CHECK
                if (info.IndexOf("==", lineStart, lineLength, StringComparison.Ordinal) >= 0 || 
                    info.IndexOf("---", lineStart, lineLength, StringComparison.Ordinal) >= 0 || 
                    info.IndexOf("State:", lineStart, lineLength, StringComparison.OrdinalIgnoreCase) >= 0) 
                    break;
                // 2. SPLIT CHARACTER DETECTOR
                int splitIdx = info.IndexOf(':', lineStart, lineLength);
                if (splitIdx <= 0) splitIdx = info.LastIndexOf('x', lineStart + lineLength - 1, lineLength);
                if (splitIdx <= lineStart) {
                    lineStart = lineEnd + 1;
                    continue;
                }
                // 3. COMPONENT NAME INDEX EXTRACTION
                int compStart = lineStart;
                int compEnd = splitIdx - 1;
                // Move past initial whitespace loops on the line string
                while (compStart <= compEnd && char.IsWhiteSpace(info[compStart])) compStart++;
                
                // FIX: Strip the leading item bullet hyphen BEFORE reading the word boundary markers
                if (compStart <= compEnd && info[compStart] == '-') compStart++;
                
                // Clear any remaining spaces after the hyphen character layout
                while (compStart <= compEnd && char.IsWhiteSpace(info[compStart])) compStart++;
                while (compEnd >= compStart && char.IsWhiteSpace(info[compEnd])) compEnd--;

                if (compStart > compEnd) {
                    lineStart = lineEnd + 1;
                    continue;
                }
                
				// Extracts component name and parses the quantity string
                string compName = info.Substring(compStart, (compEnd - compStart) + 1);

                int amtStart = splitIdx + 1;
                int amtEnd = lineEnd - 1;
                while (amtStart <= amtEnd && char.IsWhiteSpace(info[amtStart])) amtStart++;
                while (amtEnd >= amtStart && char.IsWhiteSpace(info[amtEnd])) amtEnd--;

                if (amtStart > amtEnd) {
                    lineStart = lineEnd + 1;
                    continue;
                }
                string amtStr = info.Substring(amtStart, (amtEnd - amtStart) + 1);

                // Validates amount and checks assembler queues to prevent duplicates before calling ensureQueued
                int amount;
                if (int.TryParse(amtStr, out amount) && amount > 0) {
                    // Create the Blueprint ID to read what's currently in the queue
                    _lcdBuffer.Clear();
                    _lcdBuffer.Append("MyObjectBuilder_BlueprintDefinition/").Append(compName);
                    var blueprintId = VRage.Game.MyDefinitionId.Parse(_lcdBuffer.ToString());

                    // Create the Component ID type required by the Build & Repair API delegate
                    _lcdBuffer.Clear();
                    _lcdBuffer.Append("MyObjectBuilder_Component/").Append(compName);
                    var componentId = VRage.Game.MyDefinitionId.Parse(_lcdBuffer.ToString());

                    bool itemIsAlreadyInFlight = false;
                    for (int a = 0; a < _scratchBlockList.Count; a++) {
                        var asm = _scratchBlockList[a] as IMyProductionBlock;
                        if (asm == null || !asm.IsFunctional || !asm.Enabled) continue;

                        _asmQueueBuffer.Clear();
                        asm.GetQueue(_asmQueueBuffer);

                        for (int q = 0; q < _asmQueueBuffer.Count; q++) {
                            if (_asmQueueBuffer[q].BlueprintId == blueprintId) {
                                itemIsAlreadyInFlight = true;
                                break;
                            }
                        }
                        if (itemIsAlreadyInFlight) break;
                    }

                    if (itemIsAlreadyInFlight) {
                        lineStart = lineEnd + 1;
                        continue;
                    }

                    // FIX: Pass the correct Component ID type to the Build & Repair mod API delegate
                    ensureQueued(targetAssemblers, componentId, amount);
                }
            }
            lineStart = lineEnd + 1;
        }
    }
    catch { }
}

private void ForceSystemWake() {
    _emergencyWoken = true;
    _isClusterActive = true;
    _pulseTimer = 0;
}
private void RefreshGridCaches() {
	RebuildLocalGridSet();
    _clusterBlocks.Clear();
    List<IMyShipWelder> tempList = new List<IMyShipWelder>();
    
    // 1. GATHER BUILD & REPAIR BLOCKS (Universal size filter — catches BOTH large and small units)
    GridTerminalSystem.GetBlocksOfType<IMyShipWelder>(tempList, b => 
        b.IsFunctional && 
        IsInScope(b) && 
        b.BlockDefinition.SubtypeName.IndexOf("NanobotBuildAndRepairSystem", StringComparison.OrdinalIgnoreCase) >= 0
    );

    // 2. SORT MASTER SENTRY TO FRONT
    tempList.Sort((x, y) => {
        bool xIsSentry = x.CustomName.IndexOf("[Sentry]", StringComparison.OrdinalIgnoreCase) >= 0;
        bool yIsSentry = y.CustomName.IndexOf("[Sentry]", StringComparison.OrdinalIgnoreCase) >= 0;
        return yIsSentry.CompareTo(xIsSentry);
    });
    _clusterBlocks.AddRange(tempList);
	
	// 2.5 ENFORCE FLY MODE ON ALL CLUSTER UNITS
    for (int i = 0; i < _clusterBlocks.Count; i++) {
        try {
            if (_clusterBlocks[i].GetValue<long>("BuildAndRepair.Mode") != 2L) {
                _clusterBlocks[i].SetValue<long>("BuildAndRepair.Mode", 2L);
            }
        } catch { }
    }


    // 3. RESET TRACKING ARRAYS
    _cachedAssemblers.Clear();
    _hullVents.Clear();
    _gridTurrets.Clear();
    _statusLCDs.Clear();

    // 4. LOW-COST TRACKING SCAN (Always running)
    // Gather all PBs to track structural block counts cleanly without getting armor
    List<IMyTerminalBlock> baseBlockCounterList = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(baseBlockCounterList, b => IsInScope(b));
    _allGridBlocks = baseBlockCounterList;

    // Fetch Assemblers cleanly
    GridTerminalSystem.GetBlocksOfType<IMyAssembler>(_scratchBlockList, b => b.IsFunctional && ((IMyFunctionalBlock)b).Enabled && IsInScope(b));
    for (int i = 0; i < _scratchBlockList.Count; i++) {
        var assembler = _scratchBlockList[i] as IMyAssembler;
        if (assembler != null && !assembler.CooperativeMode) {
            _cachedAssemblers.Add(assembler.EntityId);
        }
    }

    // 5. OPTIONAL ENVIRONMENTAL SCAN LAYERS
    // These only run if the player manually turned on structural defenses!
    if (_enableStructuralDefenses) {
        GridTerminalSystem.GetBlocksOfType<IMyAirVent>(_hullVents, b => b.IsFunctional && IsInScope(b));
        GridTerminalSystem.GetBlocksOfType<IMyLargeTurretBase>(_gridTurrets, b => b.IsFunctional && IsInScope(b));
    }
// 6. GATHER FLIGHT CONTROLLERS & COCKPITS
    // We only fetch these if we don't have one cached yet to stay fast
    if (_remoteOrCockpit == null || !_remoteOrCockpit.IsFunctional) {
        List<IMyShipController> controllers = new List<IMyShipController>();
        GridTerminalSystem.GetBlocksOfType<IMyShipController>(controllers, b => b.IsFunctional && IsInScope(b));
        if (controllers.Count > 0) {
            _remoteOrCockpit = controllers[0];
        }
    }

    // 7. GATHER THE DIAGNOSTIC LCD / COCKPIT SCREEN [dbarc]
    List<IMyTerminalBlock> lcdBlocks = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(lcdBlocks, b =>
        b.IsFunctional &&
        IsInScope(b) &&
        b is IMyTextSurfaceProvider &&
        !(b is IMyProgrammableBlock) &&
        b.CustomName.IndexOf("[dbarc]", StringComparison.OrdinalIgnoreCase) >= 0
    );

    for (int b = 0; b < lcdBlocks.Count; b++) {
        var provider = lcdBlocks[b] as IMyTextSurfaceProvider;
        if (provider == null || provider.SurfaceCount == 0) continue;

        int targetIdx = 0;
        float textScale = 0.8f;

        string cd = lcdBlocks[b].CustomData;
        if (!string.IsNullOrEmpty(cd)) {
            int idxPos = cd.IndexOf("DisplayIndex=", StringComparison.OrdinalIgnoreCase);
            if (idxPos >= 0) {
                int valStart = idxPos + 13;
                int valEnd = cd.IndexOf('\n', valStart);
                if (valEnd < 0) valEnd = cd.Length;
                int parsedIdx;
                if (int.TryParse(cd.Substring(valStart, valEnd - valStart).Trim(), out parsedIdx)) {
                    targetIdx = parsedIdx;
                }
            }
            int scalePos = cd.IndexOf("TextScale=", StringComparison.OrdinalIgnoreCase);
            if (scalePos >= 0) {
                int valStart = scalePos + 10;
                int valEnd = cd.IndexOf('\n', valStart);
                if (valEnd < 0) valEnd = cd.Length;
                float parsedScale;
                if (float.TryParse(cd.Substring(valStart, valEnd - valStart).Trim(), out parsedScale)) {
                    textScale = parsedScale;
                }
            }
        }

        if (targetIdx < 0 || targetIdx >= provider.SurfaceCount) targetIdx = 0;
        var surface = provider.GetSurface(targetIdx);
        if (surface != null) {
            surface.ContentType = ContentType.TEXT_AND_IMAGE;
            surface.Font = "Monospace";
            surface.FontSize = textScale;
            _statusLCDs.Add(surface);
        }
    }

    // 8. FINAL CLEANUP
    _cachedAssemblers.Sort();
} // END of RefreshGridCaches Method
// LCD Update section
private void UpdateLightweightLCD()
{
    if (_statusLCDs.Count == 0) return;

    string stateText = _isClusterActive ? "WORKING" : "SLEEPING";
    if (_emergencyWoken) stateText = "EMERGENCY WAKE";
    if (_elapsedTimeSim < _coopWakeTimer) stateText = "FLEET STANDBY";

    _lcdBuffer.Clear(); 
    _lcdBuffer.AppendLine("=== DBaRc DIAGNOSTICS ===");
    var timeSpan = TimeSpan.FromSeconds(_pulseTimer * 1.6);
    _lcdBuffer.Append("Cycle Age    : ").Append(timeSpan.Minutes).Append("m ").Append(timeSpan.Seconds).AppendLine("s");
    _lcdBuffer.Append("System State : ").AppendLine(stateText);
    _lcdBuffer.AppendLine("-------------------------");
    _lcdBuffer.Append("Nanobot Units: ").AppendLine(_clusterBlocks.Count.ToString());
    _lcdBuffer.Append("Assemblers   : ").AppendLine(_cachedAssemblers.Count.ToString());
    _lcdBuffer.Append("Grid Scripts : ").AppendLine(_gridCompanions.Count.ToString());
    _lcdBuffer.AppendLine("-------------------------");

    // --- AUTOMATED HEALTH DIAGNOSTICS LAYER ---
    bool cooperativeMisconfigDetected = false;
    int masterAssemblerCount = 0;

    // Scan your pre-cached terminal blocks to check system compliance metrics
    for (int i = 0; i < _scratchBlockList.Count; i++) {
        var assembler = _scratchBlockList[i] as IMyAssembler;
        if (assembler != null && assembler.IsFunctional && assembler.Enabled) {
            if (!assembler.CooperativeMode) {
                masterAssemblerCount++;
            }
        }
    }

    // Master assembler and sentry discovery checks
    if (masterAssemblerCount == 0 && _cachedAssemblers.Count > 0) {
        _lcdBuffer.AppendLine("!!! PRODUCTION ALERTS !!!");
        _lcdBuffer.AppendLine(" • ERROR: No Master Assembler found!");
        cooperativeMisconfigDetected = true;
    }

    if (_clusterBlocks.Count == 0) {
        _lcdBuffer.AppendLine("!!! CONFIGURATION ALERTS !!!");
        _lcdBuffer.AppendLine(" • ERROR: No active Sentry units found!");
        cooperativeMisconfigDetected = true;
    }

    if (!cooperativeMisconfigDetected) {
        _lcdBuffer.AppendLine("FACTORY STATUS: Operational");
    }

    string finalOutput = _lcdBuffer.ToString();
    for (int i = 0; i < _statusLCDs.Count; i++) {
        if (_statusLCDs[i] != null) {
            _statusLCDs[i].WriteText(finalOutput, false);
        }
    }
}

private HashSet<IMyCubeGrid> _localGrids = new HashSet<IMyCubeGrid>();

private void RebuildLocalGridSet() {
    _localGrids.Clear();
    if (Me.CubeGrid == null) return;
    _localGrids.Add(Me.CubeGrid);
    if (GRID_SCOPE_MODE == 1) return;

    List<IMyMechanicalConnectionBlock> joints = new List<IMyMechanicalConnectionBlock>();
    GridTerminalSystem.GetBlocksOfType<IMyMechanicalConnectionBlock>(joints);

    List<IMyShipConnector> connectors = new List<IMyShipConnector>();
    if (GRID_SCOPE_MODE == 2) {
        GridTerminalSystem.GetBlocksOfType<IMyShipConnector>(connectors, c => c.Status == MyShipConnectorStatus.Connected);
    }

    bool added;
    do {
        added = false;
        for (int i = 0; i < joints.Count; i++) {
            var j = joints[i];
            if (j.TopGrid == null) continue;
            if (j.CustomName.IndexOf("[Dock]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                j.CustomName.IndexOf("!manual", StringComparison.OrdinalIgnoreCase) >= 0) continue;

            if (_localGrids.Contains(j.CubeGrid) && _localGrids.Add(j.TopGrid)) added = true;
            else if (_localGrids.Contains(j.TopGrid) && _localGrids.Add(j.CubeGrid)) added = true;
        }

        if (GRID_SCOPE_MODE == 2) {
            for (int i = 0; i < connectors.Count; i++) {
                var c = connectors[i];
                var other = c.OtherConnector;
                if (other == null) continue;
                if (c.CustomName.IndexOf("[Dock]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    c.CustomName.IndexOf("!manual", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    other.CustomName.IndexOf("[Dock]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    other.CustomName.IndexOf("!manual", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                if (_localGrids.Contains(c.CubeGrid) && _localGrids.Add(other.CubeGrid)) added = true;
                else if (_localGrids.Contains(other.CubeGrid) && _localGrids.Add(c.CubeGrid)) added = true;
            }
        }
    } while (added);
}

private bool IsInScope(IMyTerminalBlock b) {
    if (b == null || b.CubeGrid == null) return false;
    if (GRID_SCOPE_MODE == 1) return b.CubeGrid == Me.CubeGrid;
    return _localGrids.Contains(b.CubeGrid);
}