/* DSM v1.3
Daya's System Manager ' DSM '

=== HOW TO USE DSM ===
[DSM-auto]  Put in block names you want turned OFF when docked (thrusters, gyros, shields, etc.).
[DSM]       Put in Cockpits and LCDs. Configure screens in Custom Data under [DSM] (e.g. Screen0=Flight).
[APU]       Put in one or more backup Batteries to protect emergency ship power and top off in flight.
[landing]   Put in interior/exterior lights you want auto-saved and turned OFF while docked.
[reactor]   Put in custom modded power cores for automated reactor management.
[Dock]      Put in connectors that receive other craft so they don't trigger docked mode.

=== LCD SCREEN PROFILES (Block Custom Data) ===
[DSM]
Screen0=Flight   (Supports Screen0..Screen9 on multi-screen cockpits)

Available Profiles:
  Full    - Complete telemetry, tank levels, and power manifest.
  Flight  - Status, speed, braking distance, and active alerts.
  Tanks   - Hydrogen and Oxygen tank percentages.
  Power   - APU cell and main battery percentages.
  Mini    - Compact 2-line speed and APU readout.
  Bar     - Wide 2-line telemetry strip (Center align, Font ~3.0).
  (You can also combine profiles, e.g. Screen0=Tanks,Power)

=== PROGRAMMABLE BLOCK COMMANDS ===
1. tag-engines : Run with "tag-engines:Thruster,Ion" (or list keywords one per line in PB Custom Data
                 and run "tag-engines") to append [DSM-auto] to matching thrusters/power blocks.
2. standby     : Run with "standby" to toggle manual override mode (pauses all DSM block toggles).

=== PB CUSTOM DATA OPTIONS ===
[DSM_CONFIG]
IgnoreMergeGrids=true   (Set to false to trigger quarantine protection if grid merges in flight)
StationMode=false       (Auto-set on first run; set true on bases/carriers so docked craft don't trigger docked mode)

[DSM_THRUSTERS]
Azimuth = 10            (Dampener thrust multiplier for modded thrusters in braking distance math)

Configuration Tags */
const int REFRESH_INTERVAL = 100; // Recache blocks every 100 ticks to prevent lag
const double TIME_OFFSET = 0.0; // Adjust hours relative to UTC 
// World Times: 1 for CET, 9 for JST
// US Times -5.0 EST, -6 CST, -8 PST
// Script reads UTC and needs you to offset for your local time!
// Wont account for 'DST' Daylight STEALING Time..
// 
// Reactor Management Thresholds
const bool AUTO_BOOST_ON_OVERLOAD = true; // Set to true to engage automatic reactor boost at 95%+ power draw
const float REACTOR_ACTIVATE_BATTERY_PCT = 0.25f; // Spin up reactors if battery storage drops under 25%
const float REACTOR_DEACTIVATE_BATTERY_PCT = 0.95f; // Shutdown reactors once battery storage recovers to 95%
const string REACTOR_OVERRIDE_TAG = "[reactor]"; // Put this tag on ANY custom modded power core
const string LCD_TAG = "[DSM]"; // DSM used on Cockpits, Terminals, and Merge Blocks!
const string APU_TAG = "[APU]"; // We read this to keep the script and your ship running properly while docked and during undock.
const string CARRIER_DOCK_TAG = "[Dock]"; // Connectors with this tag receive smaller craft and won't trigger carrier dock mode
const string AUTO_TAG = "[DSM-auto]";
//
//
// END of Configuration tags
// You're done editing things, no normal user stuff below.

// 1. Timing, Flags and first run
// Global Variables & Scanner States "Sorting Room"
private int _scanIndex = 0;
private bool _isScanning = false;
private const int BLOCKS_PER_FRAME = 50; // Sweeps 25 blocks every 10 ticks
private HashSet<long> _whitelistedEntityIds = new HashSet<long>();
private bool _hasRegistrationManifest = false;
private IMyCubeGrid _myCachedGrid = null;
int _lastRecordedBlockCount = 0;
bool _wasDockedLastFrame = false;
List<IMyShipMergeBlock> _mergeBlocks = new List<IMyShipMergeBlock>();
List<IMyShipConnector> _connectors = new List<IMyShipConnector>();
List<IMyBatteryBlock> _mainBatteries = new List<IMyBatteryBlock>();
List<IMyGasTank> _hydroTanks = new List<IMyGasTank>();
List<IMyGasTank> _oxygenTanks = new List<IMyGasTank>();
List<IMyReactor> _reactors = new List<IMyReactor>();
List<IMyLightingBlock> _flightLights = new List<IMyLightingBlock>();
List<IMyPowerProducer> _hydrogenEngines = new List<IMyPowerProducer>();
List<IMyTerminalBlock> _gridScratchpad = new List<IMyTerminalBlock>();
List<IMyLandingGear> _landingGears = new List<IMyLandingGear>();
List<IMyGasGenerator> _gasGenerators = new List<IMyGasGenerator>();
List<IMyThrust> _thrusters = new List<IMyThrust>();
List<IMyAirVent> _airVents = new List<IMyAirVent>();
Dictionary<long, int> _stalledVentTicks = new Dictionary<long, int>();
Dictionary<string, double> _thrusterDampenerMults = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
Dictionary<IMyTextSurface, string> _assignedProfiles = new Dictionary<IMyTextSurface, string>();
List<IMyFunctionalBlock> _taggedAutomationBlocks = new List<IMyFunctionalBlock>();
IMyTerminalBlock _shieldBlock = null;
string _savedGridName = "";
List<IMyGravityGeneratorBase> _gravGens = new List<IMyGravityGeneratorBase>();
List<IMyRadioAntenna> _antennas = new List<IMyRadioAntenna>();
List<IMyBeacon> _beacons = new List<IMyBeacon>();
List<IMyBatteryBlock> _apuBatteries = new List<IMyBatteryBlock>();
IMyCockpit _referenceCockpit = null;
bool _stationMode = false;
int _displayTickCounter = 0;
bool _isQuarantined = false;
bool _ignoreMergeGrids = true;
bool _autoReactorsActive = false;
bool _isStandby = false;
string _lastAlertMessage = "";
// MEMORY SAVERS: Pre-allocates heap memory once to prevent Garbage Collection spikes
System.Text.StringBuilder _textBuffer = new System.Text.StringBuilder(1024);
Dictionary<IMyTextSurface, string> _lastScreenData = new Dictionary<IMyTextSurface, string>();
// 2. Refresh cycle..  Also I moved things.. okay a lot of things...
int _ticksSinceRefresh = REFRESH_INTERVAL; // Force refresh on first run
// Configure script to run automatically every 10 ticks (approx. 6 times a second)
public Program() {
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
    AttemptEmergencyRecovery();
    ParseThrusterMultipliers();
	//Self Name Badging
	var pbScreen = Me.GetSurface(0);
	if (pbScreen != null) {
		pbScreen.ContentType = ContentType.TEXT_AND_IMAGE;
		pbScreen.Font = "Monospace";
		pbScreen.FontSize = 1.4f;
		pbScreen.Alignment = TextAlignment.CENTER;
		pbScreen.WriteText("\nDSM v1.3\nACTIVE", false);
		if (Me.CustomName.IndexOf("DSM", StringComparison.OrdinalIgnoreCase) < 0) {
			Me.CustomName += " [DSM]";
		}
	}
}

// 3. Main
public void Main(string argument, UpdateType updateSource) {
    if (_myCachedGrid == null) {
        _myCachedGrid = Me.CubeGrid;
    }
    // REFACTORED TOPOLOGY CHECK: Keep grid targets updated dynamically
    if (Me.CubeGrid != _myCachedGrid) {
        Echo("ALERT: Grid topology shift detected. Re-locking manifest...");
        _myCachedGrid = Me.CubeGrid;
        //_ticksSinceRefresh = REFRESH_INTERVAL; // Force recache on next frame loop
        if (!Me.CubeGrid.IsStatic && !_ignoreMergeGrids) {
            _isQuarantined = true;
        }
    }

    if (argument.StartsWith("tag-engines", StringComparison.OrdinalIgnoreCase)) {
    string argKeywords = argument.Length > 12 ? argument.Substring(12) : "";
    ExecuteBulkEngineTagging(argKeywords);
    return; 
	}
	if (argument.Equals("standby", StringComparison.OrdinalIgnoreCase)) {
        _isStandby = !_isStandby;
        _lastAlertMessage = _isStandby ? "STANDBY: MANUAL OVERRIDE" : "";
        if (!_isStandby) {
            _lastRecordedBlockCount = -1;
            _ticksSinceRefresh = REFRESH_INTERVAL;
        }
        return;
    }
	if (argument.StartsWith("untag:", StringComparison.OrdinalIgnoreCase)) {
		string kw = argument.Substring(6).Trim();
		int removed = 0;
		List<IMyTerminalBlock> all = new List<IMyTerminalBlock>();
		GridTerminalSystem.GetBlocksOfType(all, b => b.CubeGrid == Me.CubeGrid && b.CustomName.Contains("[DSM-auto]"));
		for (int i = 0; i < all.Count; i++) {
			if (string.IsNullOrEmpty(kw) || all[i].CustomName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) {
				all[i].CustomName = all[i].CustomName.Replace(" [DSM-auto]", "").Replace("[DSM-auto]", "").Trim();
				removed++;
			}
		}
		_ticksSinceRefresh = REFRESH_INTERVAL;
		Echo($"Untagged [DSM-auto] from {removed} blocks.");
		return;
	}
	// 1. HIGH-PRIORITY: State Check and Power Grid Safety (Runs EVERY 10 ticks)
	bool isDocked = _isScanning ? _wasDockedLastFrame : CheckDockedState();
	bool justUndocked = !isDocked && _wasDockedLastFrame;
	if (justUndocked) {
		if (!string.IsNullOrWhiteSpace(_savedGridName) && Me.CubeGrid.CustomName != _savedGridName) {
			Me.CubeGrid.CustomName = _savedGridName;
		}
		ManageTaggedAutomation(false);
		ManageComms(false);
		ExecuteInstantLaunchOverrides();
	}
	bool justDocked = isDocked && !_wasDockedLastFrame;
	if (justDocked) {
		ManageTaggedAutomation(true);
		ManageComms(true);
	}
	_wasDockedLastFrame = isDocked; // Cache state for next 10-tick check

 // Cache state for next 10-tick check
    // Clear quarantine flag automatically if all connections are physically broken
    if (!CheckDockedState() && _isQuarantined) {
        _isQuarantined = false; 
    }

    // High Priority System toggle speeds here
    if (!_isStandby) {
        if (!isDocked || justUndocked || _ticksSinceRefresh >= REFRESH_INTERVAL - 1) {
            ManagePowerGrid(isDocked);
            if (!justUndocked) {
                ManageReactors(isDocked);
                ManageTaggedAutomation(isDocked);
            }
        }
    }

    // Throttle LCD updates to every 30 ticks (~0.5s) when docked or stationary; 10 ticks in active flight
    if (!_isScanning) {
        _displayTickCounter++;
        bool activeFlight = !isDocked && !_stationMode && _referenceCockpit != null && _referenceCockpit.GetShipSpeed() > 0.5;
        if (activeFlight || justUndocked || _displayTickCounter >= 3) {
            _displayTickCounter = 0;
            UpdateDiagnosticDisplays(GetApuChargePct(), isDocked);
        }
    }

    // 2. LOW-PRIORITY: Throttled Automation Gate (Runs ONLY once every 100 ticks)
_ticksSinceRefresh++;
if (_ticksSinceRefresh >= REFRESH_INTERVAL) {
			ParseThrusterMultipliers();
            List<IMyTerminalBlock> checkList = new List<IMyTerminalBlock>();
			GridTerminalSystem.GetBlocks(checkList);
			int currentBlockCount = checkList.Count;

			// IF HEALTHY & UNCHANGED: Bypass list clearance to preserve battery states and evaluate block deltas / merge connections for full grid re-registration.
			if (currentBlockCount == _lastRecordedBlockCount && _mainBatteries.Count > 0) {
				_ticksSinceRefresh = 0;
			}
			else if (!_isScanning) {
				ParseRegistrationManifest();
				EvaluateAutoRegistration(isDocked, currentBlockCount);
				ParseRegistrationManifest();  //Reloads those newly generated Entity IDs
				_isScanning = true;
				_scanIndex = 0;
				_lastRecordedBlockCount = currentBlockCount;
				ClearSystemLists();
				_gridScratchpad = checkList;
			}
        }
    
	if (_isScanning) {
		RunScanStep();
	}
	if (!_isStandby && !_isScanning && _ticksSinceRefresh == 0) {
        ManageTanks(isDocked);
        ManageLights(isDocked);
		ManageComms(isDocked);
        ManageGasGenerators(isDocked);
		ManageGravityGenerators(isDocked || _isQuarantined);
        UnstickStalledVents(isDocked);
    }
} //End of Main Loop

// 4. Docked State 
private bool CheckDockedState() {
    for (int i = 0; i < _connectors.Count; i++) {
        if (_connectors[i] != null && _connectors[i].Status == MyShipConnectorStatus.Connected) {
            return true;
        }
    }
    if (_ignoreMergeGrids) {
        bool effectiveStationMode = _stationMode || (!Me.CustomData.Contains("[DSM_CONFIG]") && Me.CubeGrid.IsStatic);
        if (!effectiveStationMode && Me.CubeGrid.IsStatic) return true;
        for (int i = 0; i < _mergeBlocks.Count; i++) {
            if (_mergeBlocks[i] != null && _mergeBlocks[i].IsConnected) {
                return true;
            }
        }
    }
    return false;
}
// 5. Power Grid Management system
private void ManagePowerGrid(bool isDocked) {
	if (!_isQuarantined) {
        for (int e = 0; e < _hydrogenEngines.Count; e++) {
            if (_hydrogenEngines[e] == null || !_hydrogenEngines[e].IsFunctional) continue;
            if (_hydrogenEngines[e].Enabled) _hydrogenEngines[e].Enabled = false;
        }
    }
// 5.1. Handle Main & APU Battery Pools
    float mainChargePct = GetMainBatteryPct();
    float apuMaxOut = 0f;
    for (int a = 0; a < _apuBatteries.Count; a++)
        if (_apuBatteries[a] != null && _apuBatteries[a].IsFunctional) apuMaxOut += _apuBatteries[a].MaxOutput;
    bool needCapacitorBuffer = isDocked && !_isQuarantined && (_apuBatteries.Count == 0 || apuMaxOut <= 0.5f);
    for (int i = 0; i < _mainBatteries.Count; i++) {
        if (_mainBatteries[i] == null || !_mainBatteries[i].IsFunctional) continue;
        bool holdAsBuffer = needCapacitorBuffer && i == 0;
        ChargeMode targetMode = (isDocked && !_isQuarantined && !holdAsBuffer) ? ChargeMode.Recharge : ChargeMode.Auto;
        if (_mainBatteries[i].ChargeMode != targetMode) {
            _mainBatteries[i].ChargeMode = targetMode;
        }
    }


        // 5.2. Smart APU Diagnostic, Recovery, & Quarantine Section
    if (_apuBatteries.Count > 0) {
        float apuChargePct = GetApuChargePct();

        // In flight: top off APU from main batteries below 80%, hold on Auto once >= 95%
        ChargeMode targetApuMode = ChargeMode.Auto;
        if (!isDocked && mainChargePct > 0.30f) {
            bool wasRecharging = _apuBatteries[0] != null && _apuBatteries[0].ChargeMode == ChargeMode.Recharge;
            if (apuChargePct < 0.80f || (wasRecharging && apuChargePct < 0.95f)) {
                targetApuMode = ChargeMode.Recharge;
            }
        }

        for (int a = 0; a < _apuBatteries.Count; a++) {
        var apu = _apuBatteries[a];
        if (apu == null || !apu.IsFunctional) continue;
        if (apu.ChargeMode != targetApuMode) apu.ChargeMode = targetApuMode;
        if (!apu.Enabled) apu.Enabled = true;
    }

        if (apuChargePct > 0.20f && !string.IsNullOrEmpty(Storage) && Storage.StartsWith("DSM_EMERGENCY_LOCKDOWN:")) {
            Echo("RECOVERY: Power restored above safety limits! Restoring grid profiles...");
            _lastAlertMessage = "";
            AttemptEmergencyRecovery();
            for (int c = 0; c < _connectors.Count; c++) {
                if (_connectors[c] != null && !_connectors[c].Enabled) _connectors[c].Enabled = true;
            }
        }

        if (isDocked) {
            // 5.2.A. Emergency Disconnect (ONLY if BOTH APU <= 5% AND Main Batteries <= 15%)
            if (apuChargePct <= 0.05f && mainChargePct <= 0.15f) {
                Echo("EMERGENCY: Power failure imminent. Disconnecting from grid!");
                _lastAlertMessage = "EMERGENCY: LOW POWER UNDOCK";
                BroadcastEmergency("DSM: [EMERGENCY] Battery depleted past safety limits! Severing umbilical cord!");
                string customDataPayload = "DSM_EMERGENCY_LOCKDOWN:";
                for (int b = 0; b < _mainBatteries.Count; b++) {
                    if (_mainBatteries[b] != null && _mainBatteries[b].ChargeMode != ChargeMode.Auto) {
                        _mainBatteries[b].ChargeMode = ChargeMode.Auto;
                    }
                }
                for (int g = 0; g < _landingGears.Count; g++) {
                    if (_landingGears[g] == null || !_landingGears[g].IsFunctional) continue;
                    if (!_landingGears[g].AutoLock) {
                        customDataPayload += _landingGears[g].EntityId.ToString() + ",";
                        _landingGears[g].AutoLock = true;
                    }
                }
                Storage = customDataPayload;
                for (int c = 0; c < _connectors.Count; c++) {
                    if (_connectors[c] != null && _connectors[c].Enabled) _connectors[c].Enabled = false;
                }
            }
            // 5.2.B. Critical Grid Quarantine (APU <= 10%)
            else if (apuChargePct <= 0.10f) {
                Echo("CRITICAL: Base is siphoning ship power! Low energy crisis!");
                _lastAlertMessage = "CRITICAL: GRID QUARANTINED";
                BroadcastEmergency("DSM: [CRITICAL] APU Battery critically low! Disconnect or spin up backup systems immediately!");
                for (int b = 0; b < _mainBatteries.Count; b++) {
                    if (_mainBatteries[b] != null && _mainBatteries[b].ChargeMode != ChargeMode.Auto) {
                        _mainBatteries[b].ChargeMode = ChargeMode.Auto;
                    }
                }
                for (int e = 0; e < _hydrogenEngines.Count; e++) {
                    if (_hydrogenEngines[e] != null && !_hydrogenEngines[e].Enabled) _hydrogenEngines[e].Enabled = true;
                }
                _isQuarantined = true;
                for (int r = 0; r < _reactors.Count; r++) {
                    if (_reactors[r] != null && !_reactors[r].Enabled) _reactors[r].Enabled = true;
                }
            }
            // 5.2.C. Warning: APU Low (10% - 20%)
            else if (apuChargePct <= 0.20f) {
                Echo("WARNING: APU Level Low! Charging via Onboard Reactors...");
                _lastAlertMessage = "WARNING: APU LOW (<20%)";
                BroadcastEmergency("DSM: [WARNING] APU Battery low! Activating primary reactor cores.");
                for (int r = 0; r < _reactors.Count; r++) {
                    if (_reactors[r] != null && !_reactors[r].Enabled) _reactors[r].Enabled = true;
                }
            } else {
                _lastAlertMessage = "";
            }
        }
    } // End if (_apuBatteries.Count > 0) 
}
// 6. Tank Management here (Updated to separate Hydro and O2 arrays)
private void ManageTanks( bool isDocked) {
    // 6.1. Set all Hydrogen Fuel Tanks to Stockpile mode when docked
    for (int i = 0; i < _hydroTanks.Count; i++) {
        if (_hydroTanks[i] == null || !_hydroTanks[i].IsFunctional) continue;
        if (_hydroTanks[i].Stockpile != isDocked) _hydroTanks[i].Stockpile = isDocked;
    }
    // 6.2. Set all Oxygen Life Support Tanks to Stockpile mode when docked
    for (int i = 0; i < _oxygenTanks.Count; i++) {
        if (_oxygenTanks[i] == null || !_oxygenTanks[i].IsFunctional) continue;
        if (_oxygenTanks[i].Stockpile != isDocked) _oxygenTanks[i].Stockpile = isDocked;
    }
}

// 7. Reactor Management (Pilot State-Saver + Smart Overload & Low-Power Boost)
private void ManageReactors(bool isDocked) {
    if (isDocked && !_isQuarantined) {
        _autoReactorsActive = false;
        for (int i = 0; i < _reactors.Count; i++) {
            var r = _reactors[i];
            if (r == null || !r.IsFunctional) continue;

            // Strip temporary boost tag if we docked mid-boost
            if (r.CustomData.Contains("DSM_FORCED:")) {
                r.CustomData = r.CustomData.Replace("\nDSM_FORCED:True", "").Replace("DSM_FORCED:True", "").Trim();
            }

            // Save pilot's manual On/Off state once before sleeping reactor at dock
            if (!r.CustomData.Contains("DSM_STATE:")) {
                string prefix = string.IsNullOrEmpty(r.CustomData) ? "" : "\n";
                r.CustomData += $"{prefix}DSM_STATE:{r.Enabled}";
            }
            if (r.Enabled) r.Enabled = false;
        }
        return;
    }
    // Undocked: Restore pilot's saved pre-dock state first
    for (int i = 0; i < _reactors.Count; i++) {
        var r = _reactors[i];
        if (r == null || !r.IsFunctional) continue;

        if (r.CustomData.Contains("DSM_STATE:")) {
            r.Enabled = r.CustomData.IndexOf("DSM_STATE:True", StringComparison.OrdinalIgnoreCase) >= 0;
            r.CustomData = r.CustomData
                .Replace("\nDSM_STATE:True", "")
                .Replace("\nDSM_STATE:False", "")
                .Replace("DSM_STATE:True", "")
                .Replace("DSM_STATE:False", "")
                .Trim();
        }
    }
    float totalCurrentOutput = 0f, totalMaxOutput = 0f;
    for (int b = 0; b < _mainBatteries.Count; b++) {
        if (_mainBatteries[b] == null || !_mainBatteries[b].IsFunctional) continue;
        totalCurrentOutput += _mainBatteries[b].CurrentOutput;
        totalMaxOutput += _mainBatteries[b].MaxOutput;
    }
    float chargePct = GetMainBatteryPct();
    float apuPct = _apuBatteries.Count > 0 ? GetApuChargePct() : 1.0f;
    bool gridIsOverloaded = AUTO_BOOST_ON_OVERLOAD && (totalMaxOutput > 0f) && ((totalCurrentOutput / totalMaxOutput) >= 0.95f);
    bool criticalLow = (chargePct <= REACTOR_ACTIVATE_BATTERY_PCT) || (apuPct <= 0.10f && chargePct < 0.30f);
    if (criticalLow || gridIsOverloaded) {
        _autoReactorsActive = true;
    } else if (_autoReactorsActive && !gridIsOverloaded && chargePct >= REACTOR_DEACTIVATE_BATTERY_PCT) {
        _autoReactorsActive = false;
        // Turn off ONLY reactors that DSM forced on; leave pilot-enabled reactors running
        for (int i = 0; i < _reactors.Count; i++) {
            var r = _reactors[i];
            if (r == null || !r.IsFunctional) continue;
            if (r.CustomData.Contains("DSM_FORCED:")) {
                r.Enabled = false;
                r.CustomData = r.CustomData.Replace("\nDSM_FORCED:True", "").Replace("DSM_FORCED:True", "").Trim();
            }
        }
    }
    // Engage any OFF reactors during emergency boost and tag them so DSM knows to release them later
    if (_autoReactorsActive) {
        for (int i = 0; i < _reactors.Count; i++) {
            var r = _reactors[i];
            if (r == null || !r.IsFunctional) continue;
            if (!r.Enabled) {
                if (!r.CustomData.Contains("DSM_FORCED:")) {
                    string prefix = string.IsNullOrEmpty(r.CustomData) ? "" : "\n";
                    r.CustomData += $"{prefix}DSM_FORCED:True";
                }
                r.Enabled = true;
            }
        }
    }
}
// 8. Lighting Management System (State-Saver Update)
private void ManageLights(bool isDocked) {
    for (int i = 0; i < _flightLights.Count; i++) {
        var light = _flightLights[i];
        if (light == null || !light.IsFunctional) continue;

        if (isDocked) {
            if (!light.CustomData.Contains("DSM_STATE:")) {
                string prefix = string.IsNullOrEmpty(light.CustomData) ? "" : "\n";
                light.CustomData += $"{prefix}DSM_STATE:{light.Enabled}";
                light.Enabled = false;
            }
        }
        else {
            if (light.CustomData.Contains("DSM_STATE:")) {
                light.Enabled = light.CustomData.IndexOf("DSM_STATE:True", StringComparison.OrdinalIgnoreCase) >= 0;
                light.CustomData = light.CustomData
                    .Replace("\nDSM_STATE:True", "")
                    .Replace("\nDSM_STATE:False", "")
                    .Replace("DSM_STATE:True", "")
                    .Replace("DSM_STATE:False", "")
                    .Trim();
            }
        }
    }
}

// 9. GRID REFRESH (Very Performance Optimizated)
//Scan in sections refresh method
//9.1 Clear Lists
private void ClearSystemLists() {
    _apuBatteries.Clear();
	_referenceCockpit = null;
    _mainBatteries.Clear();
	_mergeBlocks.Clear();
    _connectors.Clear();
    _hydrogenEngines.Clear();
    _hydroTanks.Clear();
    _oxygenTanks.Clear();
    _reactors.Clear();
	_gasGenerators.Clear();
    _flightLights.Clear();
    _landingGears.Clear();
	_antennas.Clear();
	_beacons.Clear();
	_thrusters.Clear();
	_airVents.Clear();
	_gravGens.Clear();
	_shieldBlock = null;
    _assignedProfiles.Clear(); // Cleanly wipes out old screen layout mappings
    _lastScreenData.Clear();
    _taggedAutomationBlocks.Clear();
}

//9.2 Run Scan Step
private void RunScanStep() {
    int limit = Math.Min(_scanIndex + BLOCKS_PER_FRAME, _gridScratchpad.Count);
    for (int i = _scanIndex; i < limit; i++) {
        var block = _gridScratchpad[i];
        if (block == null || !block.IsFunctional || block.CubeGrid != Me.CubeGrid) continue;
        
        // Pass the block down to your sorting logic
        SortBlockIntoSystem(block);
    }
    _scanIndex = limit;
    
    // Once it reaches the end of the ship, stop scanning and reset the timer
    if (_scanIndex >= _gridScratchpad.Count) {
        _isScanning = false;
        _ticksSinceRefresh = 0;
        
        // Run the final cockpit/sorting configurations that used to happen at the very end
        _reactors.Sort((x, y) => x.EntityId.CompareTo(y.EntityId));
        if (!_isQuarantined) {
            for (int c = 0; c < _connectors.Count; c++) {
                if (_connectors[c] != null) _connectors[c].Enabled = true;
            }
        }
		string displayName = _stationMode ? "STATION" : (!string.IsNullOrEmpty(_savedGridName) ? _savedGridName : Me.CubeGrid.CustomName);
        Echo($"=== DSM ({displayName}) ===");
        Echo($"State : {(_isStandby ? "STANDBY" : (_isQuarantined ? "QUARANTINED" : (CheckDockedState() ? "DOCKED" : (_stationMode ? "STATION" : "FLIGHT"))))}");
        Echo($"Registry: {_whitelistedEntityIds.Count} whitelisted devices");
        Echo($"Power  : {_mainBatteries.Count} Bat | {_apuBatteries.Count} APU | {_reactors.Count} Rct");
        Echo($"Propul : {_thrusters.Count} Thr | {_hydroTanks.Count} H2 | {_oxygenTanks.Count} O2 | {_gasGenerators.Count} Gen");
        Echo($"Systems: {_airVents.Count} Vents | {_gravGens.Count} Grav | {(_shieldBlock != null ? "Shield OK" : "No Shield")}");

    }
}

//9.3 The Sorting Room
private void SortBlockIntoSystem(IMyTerminalBlock block) {
		if (block == null || !block.IsFunctional || block.CubeGrid != Me.CubeGrid) return;
		// Instant numerical lookup replacing the expensive text string search
		if (_hasRegistrationManifest && !_whitelistedEntityIds.Contains(block.EntityId)) {
			return;
		}
		//Mod Reactor compatibility layer.
		if (block.CustomName.IndexOf(REACTOR_OVERRIDE_TAG, StringComparison.OrdinalIgnoreCase) >= 0) {
			var reactorCast = block as IMyReactor;
			if (reactorCast != null) {
				_reactors.Add(reactorCast);
				return; // Exit early, sorting task complete!
			}
		}
		//Gravity Generators Layer
		var grav = block as IMyGravityGeneratorBase;
		if (grav != null) {
			_gravGens.Add(grav);
		}
		// Deflector Shield Layer
		if (_shieldBlock == null &&
			block.BlockDefinition.SubtypeId.IndexOf("ShieldGeneratorBase", StringComparison.OrdinalIgnoreCase) >= 0) {
			_shieldBlock = block;
		}
		//Custom Tagged blocks we can turn off with auto
		if (block is IMyFunctionalBlock && block.CustomName.IndexOf(AUTO_TAG, StringComparison.OrdinalIgnoreCase) >= 0) {
			_taggedAutomationBlocks.Add((IMyFunctionalBlock)block);
		}
        // Route blocks to their respective lists based on type
        if (block is IMyShipMergeBlock) {
			_mergeBlocks.Add((IMyShipMergeBlock)block);
		}
		else if (block is IMyShipConnector) {
            // In StationMode, ignore connectors unless explicitly tagged [Umbilical]
            bool isReceiverDock = _stationMode
                ? block.CustomName.IndexOf("[Umbilical]", StringComparison.OrdinalIgnoreCase) < 0
                : block.CustomName.IndexOf(CARRIER_DOCK_TAG, StringComparison.OrdinalIgnoreCase) >= 0;

            if (!isReceiverDock) {
                _connectors.Add((IMyShipConnector)block);
            }
        }
        
        else if (block is IMyGasTank) {
			var tank = (IMyGasTank)block;
			// Checks the internal blueprint definition name to see if it's a hydrogen tank
			if (tank.BlockDefinition.SubtypeId.Contains("HydrogenTank")) {
				_hydroTanks.Add(tank);
			} else {
				_oxygenTanks.Add(tank);
			}
		}
		else if (block is IMyGasGenerator) {
			if (block.BlockDefinition.SubtypeId.IndexOf("Irrigation", StringComparison.OrdinalIgnoreCase) < 0 &&
				block.CustomName.IndexOf("Irrigation", StringComparison.OrdinalIgnoreCase) < 0) {
				_gasGenerators.Add((IMyGasGenerator)block);
			}
		}
        else if (block is IMyReactor) {
            _reactors.Add((IMyReactor)block);
        }
		else if (block is IMyRadioAntenna) {
			if (string.IsNullOrEmpty(block.CustomData) || block.CustomData.IndexOf("[DSM-keep]", StringComparison.OrdinalIgnoreCase) < 0) {
				_antennas.Add((IMyRadioAntenna)block);
			}
		}
		else if (block is IMyBeacon) {
			if (string.IsNullOrEmpty(block.CustomData) || block.CustomData.IndexOf("[DSM-keep]", StringComparison.OrdinalIgnoreCase) < 0) {
				_beacons.Add((IMyBeacon)block);
			}
		}
        else if (block is IMyPowerProducer && block.BlockDefinition.ToString().Contains("HydrogenEngine")) {
			_hydrogenEngines.Add((IMyPowerProducer)block);
		}
		else if (block is IMyAirVent) {
            _airVents.Add((IMyAirVent)block);
        }
        else if (block is IMyBatteryBlock) {
            var b = (IMyBatteryBlock)block;
            if (b.CustomName.IndexOf(APU_TAG, StringComparison.OrdinalIgnoreCase) >= 0) {
                _apuBatteries.Add(b);
            } else {
                _mainBatteries.Add(b);
            }
        }
        else if (block is IMyLightingBlock) {
            var l = (IMyLightingBlock)block;
            if (l is IMyReflectorLight || l.CustomName.IndexOf("[landing]", StringComparison.OrdinalIgnoreCase) >= 0) {
                _flightLights.Add(l);
            }
        }
		else if (block is IMyLandingGear) {
			_landingGears.Add((IMyLandingGear)block);
		}
		else if (block is IMyCockpit) {
			var cp = (IMyCockpit)block;
			if (cp.CanControlShip && (_referenceCockpit == null || cp.IsMainCockpit || cp.IsUnderControl)) {
				_referenceCockpit = cp;
			}
		}
		else if (block is IMyThrust) {
			_thrusters.Add((IMyThrust)block);
		}
		
// --- ZERO-ALLOCATION CUSTOM DATA LCD PARSING SECTION ---
// Reads CustomData directly using sequential index pointers to eliminate heap string allocations
if (!string.IsNullOrEmpty(block.CustomData) && block.CustomData.IndexOf("[DSM", StringComparison.OrdinalIgnoreCase) >= 0) {
    IMyTextPanel panel = block as IMyTextPanel;
    IMyCockpit cockpit = block as IMyCockpit;

    int currentIdx = 0;
    bool insideDsm = false;

    while (currentIdx < block.CustomData.Length) {
        int nextLineIdx = block.CustomData.IndexOf('\n', currentIdx);
        if (nextLineIdx == -1) nextLineIdx = block.CustomData.Length;

        // Peak at the line prefix without allocating a Substring string object
        if (block.CustomData.IndexOf("[", currentIdx, Math.Min(2, nextLineIdx - currentIdx), StringComparison.OrdinalIgnoreCase) == currentIdx) {
			int lineLen = nextLineIdx - currentIdx;
			if (lineLen > 0 && block.CustomData[currentIdx + lineLen - 1] == '\r') lineLen--;
			insideDsm = IsMatchingDsmHeader(block.CustomData, currentIdx, lineLen);
		}
        else if (insideDsm && nextLineIdx - currentIdx > 6 && block.CustomData.IndexOf("Screen", currentIdx, 6, StringComparison.OrdinalIgnoreCase) == currentIdx) {
            int eqIdx = block.CustomData.IndexOf('=', currentIdx, nextLineIdx - currentIdx);
            if (eqIdx >= 0) {
                int targetSurfaceIndex = 0;
                // Read the screen number character directly from the string memory space
                char screenNumChar = block.CustomData[currentIdx + 6];
                if (char.IsDigit(screenNumChar)) {
                    targetSurfaceIndex = (int)char.GetNumericValue(screenNumChar);
                }

				// Read the profile tag(s) after '=' (supports single tags like "Flight" or combined like "Tanks,Power")
				string rawTag = block.CustomData.Substring(eqIdx + 1, nextLineIdx - eqIdx - 1).Trim();
				string profileType = rawTag.Equals("Full", StringComparison.OrdinalIgnoreCase) ? "-Full" : rawTag;


                if (panel != null) {
                    panel.ContentType = ContentType.TEXT_AND_IMAGE;
                    _assignedProfiles[panel] = profileType;
                }
                else if (cockpit != null && targetSurfaceIndex < cockpit.SurfaceCount && targetSurfaceIndex >= 0) {
                    var surface = cockpit.GetSurface(targetSurfaceIndex);
                    surface.ContentType = ContentType.TEXT_AND_IMAGE;
                    _assignedProfiles[surface] = profileType;
                }
            }
        }

        currentIdx = nextLineIdx + 1;
    }
} // End of LCD CUSTOM DATA LCD PARSING SECTION ' if (!string.IsNullOrEmpty(block.CustomData) '

}// End of 9
// 10. modern IGC system automatically uses any available, active antenna 
private void BroadcastEmergency(string message) {
    IGC.SendBroadcastMessage("DSM_ALERTS", message, TransmissionDistance.AntennaRelay);
}
// 11. Critical Power warnings
private void AttemptEmergencyRecovery() {
    if (string.IsNullOrEmpty(Storage) || !Storage.StartsWith("DSM_EMERGENCY_LOCKDOWN:")) 
        return;
    Echo("RECOVERY: Emergency signature found in Custom Data. Processing overrides...");
    // Strip our tag and split the individual string IDs back out into an array
    string rawIds = Storage.Replace("DSM_EMERGENCY_LOCKDOWN:", "");
    string[] splitIds = rawIds.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
    // Grab every terminal block on the grid to hunt down our target matching IDs
    List<IMyTerminalBlock> allBlocks = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(allBlocks);
    foreach (var block in allBlocks) {
        var gear = block as IMyLandingGear;
        if (gear == null) continue;
        // If this gear's Entity ID is inside our emergency list, revert it safely
        if (Array.IndexOf(splitIds, gear.EntityId.ToString()) >= 0) {
            gear.AutoLock = false;
            Echo($"RECOVERY: Restored landing gear '{gear.CustomName}' to pilot profile settings.");
        }
    }
    
    // Clear out the CustomData string completely so this recovery routine only fires once
    Storage = "";
    Echo("RECOVERY: Black box logs cleared cleanly. Grid handshakes restored.");
}

// 12.0. telemetry and resource statistics
private void UpdateDiagnosticDisplays(float apuChargePct, bool isDocked) {
    // 1. Telemetry and Reference Blocks & Early Exit
    if (_assignedProfiles.Count == 0) return;

    // 2. Fetch formatted text blocks
    string flightData = GetFlightData(_referenceCockpit);
    string tankData = GetTankStats();
    string powerData = GetPowerStats(apuChargePct);
	string shieldData = _shieldBlock != null ? GetShieldStats() : "";
	
// 12.1. screen loop and tag routing

foreach (var surface in _assignedProfiles.Keys) {
    if (surface == null) continue;
	// Instantly retrieve the profile without searching through all ship blocks!
    string profileType = _assignedProfiles[surface];
	
    // Route the correct data layout based on name sub-strings
    string currentFrameText;
	if (profileType == "-Full" || string.IsNullOrWhiteSpace(profileType)) {
    currentFrameText = _shieldBlock != null
        ? $"{flightData}\n{tankData}\n{powerData}\n{shieldData}"
        : $"{flightData}\n{tankData}\n{powerData}";
	} else if (profileType.IndexOf("Mini", StringComparison.OrdinalIgnoreCase) >= 0) {
		currentFrameText = GetMiniStats(apuChargePct);
	} else if (profileType.IndexOf("Bar", StringComparison.OrdinalIgnoreCase) >= 0) {
		currentFrameText = GetBarStats(apuChargePct);
	} else {
		_textBuffer.Clear();
		if (profileType.IndexOf("Flight", StringComparison.OrdinalIgnoreCase) >= 0) _textBuffer.AppendLine(flightData);
		if (profileType.IndexOf("Tanks", StringComparison.OrdinalIgnoreCase) >= 0) _textBuffer.AppendLine(tankData);
		if (profileType.IndexOf("Power", StringComparison.OrdinalIgnoreCase) >= 0) _textBuffer.AppendLine(powerData);
		if (profileType.IndexOf("Shield", StringComparison.OrdinalIgnoreCase) >= 0 && _shieldBlock != null) _textBuffer.AppendLine(shieldData);
		currentFrameText = _textBuffer.Length > 0 ? _textBuffer.ToString().TrimEnd() : $"{flightData}\n{tankData}\n{powerData}";
	}
							 
// 12.2. delta hashing and physical display updates
		// Ensure the surface key exists in our tracking dictionary
		if (!_lastScreenData.ContainsKey(surface)) {
			_lastScreenData[surface] = "";
		}

		// DELTA CHECK: Skip update if text is identical to the last frame
		if (_lastScreenData[surface] == currentFrameText) continue;

		// Push data to the physical block only on a fresh text change
		surface.WriteText(currentFrameText);
		_lastScreenData[surface] = currentFrameText;
	} // End of screen loop
} // End of UpdateDiagnosticDisplays Method	

// 12.3
private string GetMiniStats(float apuChargePct) {
    _textBuffer.Clear();
    if (_stationMode || Me.CubeGrid.IsStatic) {
        _textBuffer.AppendLine("MODE: STATION");
    } else {
        float speed = _referenceCockpit != null ? (float)_referenceCockpit.GetShipSpeed() : 0f;
        _textBuffer.AppendLine($"SPD: {speed:F0} m/s");
    }
    _textBuffer.AppendLine($"APU: {(apuChargePct * 100f):F0}%");
    return _textBuffer.ToString();
}

//12.4
private string GetBarStats(float apuChargePct) {
    bool isStation = _stationMode || Me.CubeGrid.IsStatic;
    float batPct = GetMainBatteryPct() * 100f;
	float shd = GetShieldPct();
    string status = _isQuarantined ? "QUAR" : (isStation ? "STATION" : (CheckDockedState() ? "DOCKED" : "FLIGHT"));
	string shdTag = shd == -2f ? " | S:OFF" : (shd >= 0f ? $" | S:{shd:F0}%" : "");

    float h2 = GetTankPct(_hydroTanks);
    float o2 = GetTankPct(_oxygenTanks);

    _textBuffer.Clear();
    if (!string.IsNullOrEmpty(_lastAlertMessage)) {
        _textBuffer.AppendLine(_lastAlertMessage);
    } else if (isStation) {
        _textBuffer.AppendLine($"{status} | BAT {batPct:F0}% | APU {(apuChargePct * 100f):F0}%");
    } else {
        float speed = _referenceCockpit != null ? (float)_referenceCockpit.GetShipSpeed() : 0f;
        _textBuffer.AppendLine($"{status} | {speed:F0} m/s | BAT {batPct:F0}% | APU {(apuChargePct * 100f):F0}%");
    }

    if (isStation) {
        _textBuffer.Append($"H2 {(h2 >= 0f ? $"{h2:F0}%" : "N/A")} | O2 {(o2 >= 0f ? $"{o2:F0}%" : "N/A")}{shdTag}");
    } else {
        bool dampOn = _referenceCockpit != null && _referenceCockpit.DampenersOverride;
        float dist = GetStoppingDist(_referenceCockpit);
        string brk = !dampOn ? "OFF" : (status == "FLIGHT" && dist > 1f ? $"{dist:F0}m" : "--");
        _textBuffer.Append($"BRK {brk} | H2 {(h2 >= 0f ? $"{h2:F0}%" : "N/A")} | O2 {(o2 >= 0f ? $"{o2:F0}%" : "N/A")}{shdTag}");
    }
    return _textBuffer.ToString();
}

// 13 Get Flight Data
private float GetStoppingDist(IMyCockpit cockpit) {
    if (cockpit == null || !cockpit.DampenersOverride) return 0f;
    float currentSpeed = (float)cockpit.GetShipSpeed();
    string status = CheckDockedState() ? "DOCKED" : (_isQuarantined ? "QUARANTINED" : "FLIGHT");
    if (currentSpeed <= 0.5f || status != "FLIGHT") return 0f;
    Vector3D vel = cockpit.GetShipVelocities().LinearVelocity;
    Vector3D velDir = Vector3D.Normalize(vel);
    double retroForce = 0.0;
    for (int i = 0; i < _thrusters.Count; i++) {
        var t = _thrusters[i];
        if (t == null || !t.IsFunctional || !t.Enabled) continue;

        double align = Vector3D.Dot(t.WorldMatrix.Forward, velDir);
        if (align > 0.05) {
            double mult = 1.0;
            foreach (var kvp in _thrusterDampenerMults) {
                if (t.CustomName.IndexOf(kvp.Key, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.BlockDefinition.SubtypeId.IndexOf(kvp.Key, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.DefinitionDisplayNameText.IndexOf(kvp.Key, StringComparison.OrdinalIgnoreCase) >= 0) {
                    mult = kvp.Value;
                    break;
                }
            }
            retroForce += t.MaxEffectiveThrust * align * mult;
        }
    }
    double mass = cockpit.CalculateShipMass().TotalMass;
    if (mass > 0.0 && retroForce > 0.0) {
        Vector3D grav = cockpit.GetNaturalGravity();
        double gravAlongVel = Vector3D.Dot(grav, velDir);
        double netDecel = (retroForce / mass) - gravAlongVel;
        return netDecel > 0.05 ? (float)((currentSpeed * currentSpeed) / (2.0 * netDecel)) : 99999f;
    }
    return 0f;
}
private string GetFlightData(IMyCockpit cockpit) {
    _textBuffer.Clear();
    bool isStation = _stationMode || Me.CubeGrid.IsStatic;
    string status = _isQuarantined ? "QUARANTINED" : (isStation ? "STATION" : (CheckDockedState() ? "DOCKED" : "FLIGHT"));

    _textBuffer.AppendLine("=== SYSTEM TELEMETRY ===");
    _textBuffer.AppendLine($"STATUS : {status}");

    if (!isStation) {
        float currentSpeed = cockpit != null ? (float)cockpit.GetShipSpeed() : 0f;
        bool dampenersOn = cockpit != null && cockpit.DampenersOverride;
        float stoppingDist = GetStoppingDist(cockpit);
        _textBuffer.AppendLine($"SPEED  : {currentSpeed:F1} m/s");
        if (!dampenersOn) {
            _textBuffer.AppendLine("BRK DST: OFF");
        } else if (status == "FLIGHT" && stoppingDist > 1f) {
            _textBuffer.AppendLine($"BRK DST: {stoppingDist:F0} m");
        } else {
            _textBuffer.AppendLine("BRK DST: -- m");
        }
    }

    if (!string.IsNullOrEmpty(_lastAlertMessage)) {
        _textBuffer.AppendLine($"ALERT  : {_lastAlertMessage}");
    }
    return _textBuffer.ToString();
}
// 13.1. Tank Capacity Stats
private string GetTankStats() {
    _textBuffer.Clear();
    float totalHydro = 0f, maxHydro = 0f, totalO2 = 0f, maxO2 = 0f;
    for (int i = 0; i < _hydroTanks.Count; i++) {
        if (_hydroTanks[i] == null) continue;
        totalHydro += (float)(_hydroTanks[i].FilledRatio * _hydroTanks[i].Capacity);
        maxHydro += (float)_hydroTanks[i].Capacity;
    }
    for (int i = 0; i < _oxygenTanks.Count; i++) {
        if (_oxygenTanks[i] == null) continue;
        totalO2 += (float)(_oxygenTanks[i].FilledRatio * _oxygenTanks[i].Capacity);
        maxO2 += (float)_oxygenTanks[i].Capacity;
    }
    _textBuffer.AppendLine("=== TANK CAPACITIES ===");
    _textBuffer.AppendLine($"HYDROGEN : { (maxHydro > 0f ? (totalHydro / maxHydro) * 100f : 0f):F1}%");
    _textBuffer.AppendLine($"OXYGEN   : { (maxO2 > 0f ? (totalO2 / maxO2) * 100f : 0f):F1}%");
    return _textBuffer.ToString();
}
private float GetTankPct(List<IMyGasTank> tanks) {
    float total = 0f, max = 0f;
    for (int i = 0; i < tanks.Count; i++) {
        if (tanks[i] == null) continue;
        total += (float)(tanks[i].FilledRatio * tanks[i].Capacity);
        max += (float)tanks[i].Capacity;
    }
    return max > 0f ? (total / max) * 100f : -1f;
}
// 13.2. Battery & Power Stats
private float GetApuChargePct() {
    float stored = 0f, max = 0f;
    for (int i = 0; i < _apuBatteries.Count; i++) {
        var b = _apuBatteries[i];
        if (b == null || !b.IsFunctional) continue;
        stored += b.CurrentStoredPower;
        max += b.MaxStoredPower;
    }
    return max > 0f ? (stored / max) : 1.0f;
}

private float GetMainBatteryPct() {
    float currentPower = 0f, maxPower = 0f;
    for (int i = 0; i < _mainBatteries.Count; i++) {
        var b = _mainBatteries[i];
        if (b == null || !b.IsFunctional) continue;
        currentPower += b.CurrentStoredPower;
        maxPower += b.MaxStoredPower;
    }
    return maxPower > 0f ? (currentPower / maxPower) : 0f;
}

private string GetPowerStats(float apuChargePct) {
    _textBuffer.Clear();
    float mainPct = GetMainBatteryPct();
    _textBuffer.AppendLine("=== POWER MANIFEST ===");
    _textBuffer.AppendLine($"APU CELL : {(apuChargePct * 100f):F1}%");
    _textBuffer.AppendLine($"BATTERIES: {(mainPct * 100f):F1}%");
    return _textBuffer.ToString();
}


// 14. Auto tag Manager
private void ManageTaggedAutomation(bool isDocked) {
    bool targetState = !isDocked;
    for (int i = 0; i < _taggedAutomationBlocks.Count; i++) {
        if (_taggedAutomationBlocks[i] == null) continue;
        if (_taggedAutomationBlocks[i].Enabled != targetState) {
            _taggedAutomationBlocks[i].Enabled = targetState;
        }
    }
}

// 15. Bulk Tagger
private void ExecuteBulkEngineTagging(string argKeywords = "") {
    string rawInput = argKeywords;

    // Fallback to Custom Data only if no inline keywords were passed (e.g. just "tag-engines")
    if (string.IsNullOrWhiteSpace(rawInput)) {
        if (string.IsNullOrEmpty(Me.CustomData)) {
            Echo("ERROR: Use 'tag-engines:Thruster,Ion' or put keywords in CustomData!");
            return;
        }
        rawInput = Me.CustomData;
    }

    // Supports comma-separated inline args (tag-engines:Thruster,Ion) OR newline-separated CustomData
    string[] keywords = rawInput.Split(new[] { ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
    List<IMyTerminalBlock> allBlocks = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(allBlocks);

    int taggedCount = 0;

    // Sweep the grid safely
    for (int i = 0; i < allBlocks.Count; i++) {
        var block = allBlocks[i];
        if (block == null || block.CubeGrid != Me.CubeGrid) continue;

        // Safety: Only target functional thrust components or power blocks
        if (!(block is IMyThrust) && !(block is IMyPowerProducer)) continue;

        string currentName = block.CustomName;

        // Safety: Skip if already tagged
        if (currentName.IndexOf(AUTO_TAG, StringComparison.OrdinalIgnoreCase) >= 0) continue;

        // Match against keywords
        for (int k = 0; k < keywords.Length; k++) {
            string kw = keywords[k].Trim();
            if (string.IsNullOrEmpty(kw)) continue;

            if (currentName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) {
                block.CustomName = currentName + " " + AUTO_TAG;
                taggedCount++;
                break;
            }
        }
    }

    // Only wipe CustomData if we fell back to reading from it
    if (string.IsNullOrWhiteSpace(argKeywords)) {
        Me.CustomData = "";
    }

    _lastRecordedBlockCount = -1;
    _ticksSinceRefresh = REFRESH_INTERVAL;

    Echo($"SUCCESS: Bulk tagging complete! Appended {AUTO_TAG} to {taggedCount} blocks.");
    Echo("CLEANUP: Rebuilding ship registry and automation lists...");
}
// 16. Fast deployment after undocking for our auto tags.
private void ExecuteInstantLaunchOverrides() {
    Echo("EVENT TRIGGER: Undock detected! Energizing battery bus first...");

    // 1. Instant Battery Flip (Recharge -> Auto) — acts as capacitor before heavy loads wake
    for (int i = 0; i < _mainBatteries.Count; i++) {
        if (_mainBatteries[i] == null || !_mainBatteries[i].IsFunctional) continue;
        _mainBatteries[i].ChargeMode = ChargeMode.Auto;
    }

    // 2. Instant Tank Release (Stockpile OFF)
    for (int i = 0; i < _hydroTanks.Count; i++) {
        if (_hydroTanks[i] == null) continue;
        _hydroTanks[i].Stockpile = false;
    }

    // 3. Force an Instant Diagnostic Frame Update
    _ticksSinceRefresh = REFRESH_INTERVAL; // Force scanner recache on next step
}

// 17. Automated Ship Registry
private void AutoRegisterLocalGrid() {
    // 1. Build out our protected baseline headers (Enabled=true dropped entirely!)
    StringBuilder newConfig = new StringBuilder();
    newConfig.AppendLine("[DSM_CONFIG]");
    newConfig.AppendLine("// Configured by Auto-Registry Engine");
    newConfig.AppendLine($"IgnoreMergeGrids={_ignoreMergeGrids.ToString().ToLower()}");
    newConfig.AppendLine($"StationMode={Me.CubeGrid.IsStatic.ToString().ToLower()}");

    newConfig.AppendLine();
    newConfig.AppendLine("[DSM_REGISTRATION]");
    newConfig.AppendLine($"GridName={Me.CubeGrid.CustomName}");

    // 2. Scan every functional terminal block physically built on OUR grid piece
    List<IMyTerminalBlock> allBlocks = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocks(allBlocks);
    
    int registeredCount = 0;

    for (int i = 0; i < allBlocks.Count; i++) {
        var block = allBlocks[i];
        
        // STRICTOR BOUNDARY FILTER: Must match the current execution block grid layer
        if (block == null || block.CubeGrid != Me.CubeGrid || !block.IsFunctional) continue;

        string name = block.CustomName;
        bool shouldRegister =
            block is IMyBatteryBlock ||
            block is IMyCockpit ||
            block is IMyShipConnector ||
			block is IMyRadioAntenna ||
			block is IMyBeacon ||
            block is IMyShipMergeBlock ||
            (block is IMyGasGenerator &&
                block.BlockDefinition.SubtypeId.IndexOf("Irrigation", StringComparison.OrdinalIgnoreCase) < 0 &&
                block.CustomName.IndexOf("Irrigation", StringComparison.OrdinalIgnoreCase) < 0) ||
            block is IMyReactor ||
            block is IMyLandingGear ||
            block is IMyLightingBlock ||
            block is IMyThrust ||
            block is IMyGasTank ||
			block is IMyGravityGeneratorBase ||
			block.BlockDefinition.SubtypeId.IndexOf("ShieldGeneratorBase", StringComparison.OrdinalIgnoreCase) >= 0 ||
            block is IMyAirVent ||
			(block is IMyPowerProducer && block.BlockDefinition.ToString().Contains("HydrogenEngine")) ||
			name.IndexOf(APU_TAG, StringComparison.OrdinalIgnoreCase) >= 0 ||
			name.IndexOf(LCD_TAG, StringComparison.OrdinalIgnoreCase) >= 0 ||
			(!string.IsNullOrEmpty(block.CustomData) && block.CustomData.IndexOf(LCD_TAG, StringComparison.OrdinalIgnoreCase) >= 0) ||
			name.IndexOf(AUTO_TAG, StringComparison.OrdinalIgnoreCase) >= 0 ||
			name.IndexOf("[landing]", StringComparison.OrdinalIgnoreCase) >= 0 ||
			name.IndexOf(REACTOR_OVERRIDE_TAG, StringComparison.OrdinalIgnoreCase) >= 0;


        if (shouldRegister) {
            newConfig.AppendLine($"{block.EntityId} // Type: {block.DefinitionDisplayNameText} | Name: {name}");
            registeredCount++;
        }
    }
	// Preserve existing [DSM_THRUSTERS] section if user already configured one
		if (!string.IsNullOrEmpty(Me.CustomData)) {
			int thrIdx = Me.CustomData.IndexOf("[DSM_THRUSTERS]", StringComparison.OrdinalIgnoreCase);
			if (thrIdx >= 0) {
				newConfig.AppendLine();
				newConfig.Append(Me.CustomData.Substring(thrIdx).Trim());
			}
		}
    // 3. Commit whitelisted manifests safely to CustomData storage
    Me.CustomData = newConfig.ToString();
    Echo($"AUTO-REG: Successfully whitelisted {registeredCount} local ship devices!");
}

// ## Parse Thruster Multipliers
private void ParseThrusterMultipliers() {
    _thrusterDampenerMults.Clear();
    if (string.IsNullOrEmpty(Me.CustomData)) return;

    string[] lines = Me.CustomData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
    string currentSection = "";

    for (int i = 0; i < lines.Length; i++) {
        string line = lines[i].Trim();
        if (string.IsNullOrEmpty(line) || line.StartsWith("//")) continue;
        if (line.StartsWith("[")) { currentSection = line; continue; }

        int eq = line.IndexOf('=');
        if (eq <= 0) continue;
        string key = line.Substring(0, eq).Trim();
        string val = line.Substring(eq + 1).Trim();

        if (currentSection.Equals("[DSM_THRUSTERS]", StringComparison.OrdinalIgnoreCase)) {
            double mult;
            if (!string.IsNullOrEmpty(key) && double.TryParse(val, out mult) && mult > 0.0) {
                _thrusterDampenerMults[key] = mult;
            }
        } else if (currentSection.Equals("[DSM_CONFIG]", StringComparison.OrdinalIgnoreCase)) {
            bool parsedBool;
            if (key.Equals("IgnoreMergeGrids", StringComparison.OrdinalIgnoreCase) && bool.TryParse(val, out parsedBool)) {
                _ignoreMergeGrids = parsedBool;
            } else if (key.Equals("StationMode", StringComparison.OrdinalIgnoreCase) && bool.TryParse(val, out parsedBool)) {
                _stationMode = parsedBool;
            }
        }
    } // END For int i = 0
}
// ## Parse Registry
private void ParseRegistrationManifest() {
    _whitelistedEntityIds.Clear();
    _hasRegistrationManifest = Me.CustomData.Contains("[DSM_REGISTRATION]");
    if (!_hasRegistrationManifest) return;

    string[] lines = Me.CustomData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

    // 1. Read saved GridName for undock name restoration & blueprint detection
    for (int i = 0; i < lines.Length; i++) {
        string line = lines[i].Trim();
        if (line.StartsWith("GridName=", StringComparison.OrdinalIgnoreCase)) {
            _savedGridName = line.Substring(9).Trim();
            break;
        }
    }

    // 2. Load whitelisted Entity IDs belonging to this grid
    for (int i = 0; i < lines.Length; i++) {
        string line = lines[i].Trim();
        if (string.IsNullOrEmpty(line) || line.StartsWith("//") || line.StartsWith("[")) continue;
        string[] parts = line.Split('/');
        if (parts.Length == 0) continue;

        long id;
        if (long.TryParse(parts[0].Trim(), out id)) {
            var blockCheck = GridTerminalSystem.GetBlockWithId(id);
            if (blockCheck != null && blockCheck.CubeGrid == Me.CubeGrid) {
                _whitelistedEntityIds.Add(id);
            }
        }
    }
} // END ParseRegistrationManifest
// ## Manage Gas Generators
private void ManageGasGenerators(bool isDocked) {
    if (_gasGenerators.Count == 0) return;
    // Server Performance: When docked, let the station's umbilical supply gas completely
    if (isDocked) {
        for (int i = 0; i < _gasGenerators.Count; i++) {
            if (_gasGenerators[i] != null && _gasGenerators[i].Enabled) {
                _gasGenerators[i].Enabled = false;
            }
        }
        return;
    }

    // 1. Calculate Average Hydrogen Levels
    float totalHydroFilled = 0f;
    int activeHydroTanks = 0;
    for (int i = 0; i < _hydroTanks.Count; i++) {
        if (_hydroTanks[i] == null || !_hydroTanks[i].IsFunctional) continue;
        totalHydroFilled += (float)_hydroTanks[i].FilledRatio;
        activeHydroTanks++;
    }
    float avgHydroPct = activeHydroTanks > 0 ? (totalHydroFilled / activeHydroTanks) : 1f;

    // 2. Calculate Average Oxygen Levels
    float totalO2Filled = 0f;
    int activeO2Tanks = 0;
    for (int i = 0; i < _oxygenTanks.Count; i++) {
        if (_oxygenTanks[i] == null || !_oxygenTanks[i].IsFunctional) continue;
        totalO2Filled += (float)_oxygenTanks[i].FilledRatio;
        activeO2Tanks++;
    }
    float avgO2Pct = activeO2Tanks > 0 ? (totalO2Filled / activeO2Tanks) : 1f;

    // Survival pod / tankless outpost safety: leave generators enabled if no functional tanks exist
    if (activeHydroTanks == 0 && activeO2Tanks == 0) {
        for (int i = 0; i < _gasGenerators.Count; i++) {
            if (_gasGenerators[i] != null && !_gasGenerators[i].Enabled) _gasGenerators[i].Enabled = true;
        }
        return;
    }

    // 3. Smart Hysteresis Throttling Logic
    // Grab the current state from the first functional generator to prevent flip-flopping toggles
    bool currentlyRunning = false;
    for (int i = 0; i < _gasGenerators.Count; i++) {
        if (_gasGenerators[i] != null && _gasGenerators[i].IsFunctional) {
            currentlyRunning = _gasGenerators[i].Enabled;
            break;
        }
    }

    bool shouldBeEnabled = currentlyRunning;

    // TRIGGER SPIN-UP: If EITHER fuel system drops below 50%, kick on production
    if (avgHydroPct < 0.50f || avgO2Pct < 0.50f) {
        shouldBeEnabled = true;
    }
    // TRIGGER SHUTDOWN: Only sleep the generators if BOTH systems are comfortably topped off past 95%
    else if (avgHydroPct >= 0.95f && avgO2Pct >= 0.95f) {
        shouldBeEnabled = false;
    }

    // 4. Commit physical system adjustments smoothly
    for (int i = 0; i < _gasGenerators.Count; i++) {
        if (_gasGenerators[i] == null || !_gasGenerators[i].IsFunctional) continue;
        
        // Performance safeguard: Only update block property if state actually changed
        if (_gasGenerators[i].Enabled != shouldBeEnabled) {
            _gasGenerators[i].Enabled = shouldBeEnabled;
        }
    }
}
// ## Unstick Stalled Air Vents (Multiplayer 0.02% Pressurization Bug)
private void UnstickStalledVents(bool isDocked) {
    if (isDocked || _airVents.Count == 0) return;

    // When docked, DSM sets onboard O2 tanks to Stockpile=true, which intentionally blocks O2 flow unless external O2 is available
    for (int i = 0; i < _airVents.Count; i++) {
        var varVent = _airVents[i];
        if (varVent == null || !varVent.IsFunctional) continue;

        if (!varVent.Enabled || varVent.Depressurize || !varVent.CanPressurize) {
            _stalledVentTicks.Remove(varVent.EntityId);
            continue;
        }

        if (varVent.GetOxygenLevel() < 0.01f) {
            int count = 0;
            _stalledVentTicks.TryGetValue(varVent.EntityId, out count);
            count++;

            int resetThreshold = _stationMode ? 8 : 4;
            if (count >= resetThreshold) {
                varVent.Enabled = false;
                varVent.Enabled = true;
                _stalledVentTicks[varVent.EntityId] = 0;
            } else {
                _stalledVentTicks[varVent.EntityId] = count;
            }
        } else {
            _stalledVentTicks.Remove(varVent.EntityId);
        }
    }
}

private string GetShieldStats() {
    _textBuffer.Clear();
    _textBuffer.AppendLine("=== DEFLECTOR SHIELD ===");
    if (_shieldBlock == null || !_shieldBlock.IsFunctional) {
        _textBuffer.AppendLine("SHIELD : OFFLINE");
        return _textBuffer.ToString();
    }

    var func = _shieldBlock as IMyFunctionalBlock;
    string state = (func != null && !func.Enabled) ? "OFF (PILOT)" : "ONLINE";
    string info = _shieldBlock.DetailedInfo + "\n" + _shieldBlock.CustomInfo;
    string pctLine = "N/A";
    string capLine = "";

    int idx = info.IndexOf("Ship Shield:", StringComparison.OrdinalIgnoreCase);
    if (idx >= 0) {
        int end = info.IndexOf('\n', idx);
        string raw = (end >= 0 ? info.Substring(idx + 12, end - (idx + 12)) : info.Substring(idx + 12)).Trim();
        int slash = raw.IndexOf('/');
        if (slash > 0) {
            double cur = ParseShieldUnits(raw.Substring(0, slash));
            double max = ParseShieldUnits(raw.Substring(slash + 1));
            if (max > 0.0) {
                pctLine = $"{(cur / max) * 100.0:F1}%";
                capLine = raw;
            }
        }
    }

    _textBuffer.AppendLine($"STATUS : {state}");
    _textBuffer.AppendLine($"SHIELD : {pctLine}");
    if (!string.IsNullOrEmpty(capLine)) {
        _textBuffer.AppendLine($"STRGTH : {capLine}");
    }
    return _textBuffer.ToString();
}

private float GetShieldPct() {
    if (_shieldBlock == null || !_shieldBlock.IsFunctional) return -1f;
    var func = _shieldBlock as IMyFunctionalBlock;
    if (func != null && !func.Enabled) return -2f;

    string info = _shieldBlock.DetailedInfo + "\n" + _shieldBlock.CustomInfo;
    int idx = info.IndexOf("Ship Shield:", StringComparison.OrdinalIgnoreCase);
    if (idx >= 0) {
        int end = info.IndexOf('\n', idx);
        string raw = (end >= 0 ? info.Substring(idx + 12, end - (idx + 12)) : info.Substring(idx + 12)).Trim();
        int slash = raw.IndexOf('/');
        if (slash > 0) {
            double cur = ParseShieldUnits(raw.Substring(0, slash));
            double max = ParseShieldUnits(raw.Substring(slash + 1));
            if (max > 0.0) return (float)((cur / max) * 100.0);
        }
    }
    return -1f;
}

private double ParseShieldUnits(string token) {
    string[] parts = token.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
    double val;
    if (parts.Length == 0 || !double.TryParse(parts[0], out val)) return 0.0;
    if (parts.Length > 1) {
        if (parts[1].StartsWith("k")) val *= 1000.0;
        else if (parts[1].StartsWith("M")) val *= 1000000.0;
        else if (parts[1].StartsWith("G")) val *= 1000000000.0;
    }
    return val;
}

private void ManageGravityGenerators(bool isDockedOrQuarantined) {
    if (_gravGens.Count == 0 || _referenceCockpit == null) return;

    // 9.81 m/s² = 1.0g. Cutoff at ~0.25g (2.45 m/s²) where planetary gravity overpowers ship gravity
    double natGravG = _referenceCockpit.GetNaturalGravity().Length() / 9.81;
    bool shouldEnable = !isDockedOrQuarantined && natGravG < 0.25;

    for (int i = 0; i < _gravGens.Count; i++) {
        var g = _gravGens[i];
        if (g != null && g.IsFunctional && g.Enabled != shouldEnable) {
            g.Enabled = shouldEnable;
        }
    }
}

private void ManageComms(bool isDocked) {
    if (_stationMode) return;
    bool targetState = !isDocked;

    for (int i = 0; i < _antennas.Count; i++) {
        var ant = _antennas[i];
        if (ant != null && ant.IsFunctional && ant.Enabled != targetState) {
            ant.Enabled = targetState;
        }
    }
    for (int i = 0; i < _beacons.Count; i++) {
        var bcn = _beacons[i];
        if (bcn != null && bcn.IsFunctional && bcn.Enabled != targetState) {
            bcn.Enabled = targetState;
        }
    }
}

private void EvaluateAutoRegistration(bool isDocked, int currentBlockCount) {
    // 1. Never auto-register while docked, quarantined, or fused to a static station (unless brand-new empty PB)
    bool isBrandNewEmpty = string.IsNullOrWhiteSpace(Me.CustomData);
    if (isDocked || _isQuarantined || (Me.CubeGrid.IsStatic && !isBrandNewEmpty)) return;

    // 2. If a manifest already exists, check if this is a genuine new-blueprint rename (not a split/merge name)
    if (Me.CustomData.Contains("[DSM_REGISTRATION]")) {
        bool isSplitName =
            Me.CubeGrid.CustomName.StartsWith("Large Grid ") ||
            Me.CubeGrid.CustomName.StartsWith("Small Grid ") ||
            Me.CubeGrid.CustomName.StartsWith("Static Grid ");

        bool wasGenericName =
            string.IsNullOrEmpty(_savedGridName) ||
            _savedGridName.StartsWith("Large Grid ") ||
            _savedGridName.StartsWith("Small Grid ") ||
            _savedGridName.StartsWith("Static Grid ") ||
            _savedGridName.StartsWith("Subgrid");

        // Only wipe & re-register if user intentionally renamed a freshly pasted blueprint, OR ship grew/shrank by 10+ blocks in flight
        bool blueprintRenamed = !string.IsNullOrEmpty(_savedGridName) && !isSplitName && _savedGridName != Me.CubeGrid.CustomName && wasGenericName;
        int blockDelta = Math.Abs(currentBlockCount - _lastRecordedBlockCount);
        bool majorRemodel = _lastRecordedBlockCount > 0 && blockDelta >= 10;

        if (!blueprintRenamed && !majorRemodel) return;
    }

    AutoRegisterLocalGrid();
}

private bool IsMatchingDsmHeader(string data, int startIdx, int lineLen) {
    // Matches exact "[DSM]" OR "[DSM:MyGridName]" matching _savedGridName (or Me.CubeGrid.CustomName)
    if (lineLen == 5 && data.IndexOf("[DSM]", startIdx, 5, StringComparison.OrdinalIgnoreCase) == startIdx) {
        return true;
    }
    if (lineLen > 6 && data.IndexOf("[DSM:", startIdx, 5, StringComparison.OrdinalIgnoreCase) == startIdx && data[startIdx + lineLen - 1] == ']') {
        string targetGrid = data.Substring(startIdx + 5, lineLen - 6).Trim();
        string myGrid = !string.IsNullOrEmpty(_savedGridName) ? _savedGridName : Me.CubeGrid.CustomName;
        return targetGrid.Equals(myGrid, StringComparison.OrdinalIgnoreCase);
    }
    return false;
}