// DFA v2
// --- USER CONFIGURATION SPACE & GLOBAL QUOTA MATRIX ---

// Design intent : Lightweight near zero performance impact for use on Docker Compose servers
// =========================================================================

// --- MASTER NETWORK INTERLOCK RULES ---
static bool enableGlobalMutualAid = true;  // Set to false to completely isolate group assets
static float LowStockThreshold = 0.20f;    // Triggers cargo assistance if stocks drop under 20%
private string myGroup = "dfa";				// Name YOUR group here
static string defaultGroupId = "dfa";       // Fallback name for players who can't be bothered to name their groups


// --- HYDROCHILL IRRIGATION SETTINGS ---
static int MIN_IRRIGATION_ICE = 500;          // Drop below this and the status screens will scream at you.

// --- CORE CROP CONFIGURATION PARAMETERS ---
// Outlines production targets when groups query baseline operations
public class FarmGroupProfile {  // Keep going down for quota settings
    public string GroupName;
    public long MasterTerminalId; // Yeah still more, its ok.
	public bool EnableMutualAid = enableGlobalMutualAid;
    
    // Core Registry Inventory strings, do not pull!
    public Dictionary<string, bool> EnabledCrops = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> TargetSeeds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> MaxFoodStock = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    public FarmGroupProfile(string name, long id) {  //Just a little more!
        GroupName = name;
        MasterTerminalId = id;
        
        // =================================================================
        // --- GLOBAL DEFAULT QUOTAS (EDIT THESE FOR BASELINE SQUAD USE) ---
        // =================================================================
        
        // --- FRUIT LINE ---
        EnabledCrops["Fruit"] = true;
        TargetSeeds["Fruit"]  = 40;
        MaxFoodStock["Fruit"] = 200;

        // --- GRAIN LINE ---
        EnabledCrops["Grain"] = true;
        TargetSeeds["Grain"]  = 40;
        MaxFoodStock["Grain"] = 300;

        // --- VEGETABLE LINE ---
        EnabledCrops["Veg"]   = true;
        TargetSeeds["Veg"]    = 40;
        MaxFoodStock["Veg"]   = 200;

        // --- MUSHROOM LINE ---
        EnabledCrops["Mush"]  = true;
        TargetSeeds["Mush"]   = 40;
        MaxFoodStock["Mush"]  = 150;
        
        // =================================================================
    } // Okay thats it, you're all set, go play!
} // No really, just technical code after this.

// =========================================================================
// --- SECTION 0.0: CORE LIST REGISTERS & GLOBAL OBJECT TRACKERS ---
// =========================================================================

// Independent list registers for the master execution loop
private List<IMyAssembler> cachedAssemblers = new List<IMyAssembler>();
private List<IMyTerminalBlock> cachedStorage = new List<IMyTerminalBlock>();
private List<IMyTerminalBlock> cachedReserve = new List<IMyTerminalBlock>();
private List<IMyTerminalBlock> cachedFood = new List<IMyTerminalBlock>();
private List<IMyTerminalBlock> cachedIrrigation = new List<IMyTerminalBlock>();
private List<IMyTerminalBlock> cachedLcdBlocks = new List<IMyTerminalBlock>();
private List<MyInventoryItem> _inventoryBuffer = new List<MyInventoryItem>();
private List<IMyTerminalBlock> dlisSeedVaults = new List<IMyTerminalBlock>();

// Dedicated tracking maps for isolated multi-grid cooperatives
private Dictionary<string, List<IMyAssembler>> groupAssemblers = new Dictionary<string, List<IMyAssembler>>(StringComparer.OrdinalIgnoreCase);
private HashSet<string> activeFarmGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

// Master network initialization markers
private string _cachedGroupTag = "";

// =========================================================================
// --- SECTION 1.0: GLOBAL CACHING & DATA SCRATCHPAD LAYER ---
// =========================================================================
private int _ticksSinceRefresh = 100;
private const int REFRESH_INTERVAL = 100;

// Pre-allocated collection buffers to maximize cross-frame server performance
private List<IMyTerminalBlock> _gridScratchpad = new List<IMyTerminalBlock>();
private List<MyProductionItem> _queueBuffer = new List<MyProductionItem>();
private System.Text.StringBuilder _textBuffer = new System.Text.StringBuilder(2048);

// Global State Toggles for optional system expansions
private const bool TRACK_HARVESTED_FOOD = true;
private const bool TRACK_IRRIGATION_ICE = true;
    
// =========================================================================
// --- SECTION 2.0: COOPERATIVE CONTROL & MASTER HANDSHAKE GATES ---
// =========================================================================
private void ExecuteFarmNetworkCycle(string argument, UpdateType updateSource) { 
    // Purely drives the frame-sliced cooperative scanner.
    _ticksSinceRefresh++;
    RunIncrementalNetworkScan();
}
private int _cycleTickCounter = 0;
private int _lastMeCustomDataHash = 0;
private string _networkSignature = "[DFA]";  // dont rename that, its for COOP mode to see the other terminals!
private bool _isMasterInstance = false;
private int _hierarchyCheckCounter = 10; // Forces check on tick 1
private bool _isFastBootScan = true;
// console scroll the logs
private Queue<string> _activityLog = new Queue<string>();
private void LogActivity(string message) {
    string stamp = DateTime.Now.ToString("HH:mm:ss");
    _activityLog.Enqueue($"[{stamp}] {message}");
    if (_activityLog.Count > 5) _activityLog.Dequeue(); // Keeps the last 5 events
}
private void RenderTerminalDisplay() {
    string gear = _isFastBootScan ? "Fast Boot" : "Eco Cruise";
    string state = _isScanning
        ? $"Scanning ({(_allBlocksCache.Count > 0 ? (_scanIndex * 100) / _allBlocksCache.Count : 0)}%)"
        : "Active / Standby";
    string groupsList = groupProfiles.Count > 0
        ? string.Join(", ", groupProfiles.Keys)
        : "Scanning...";

    Echo("=== [DFA] GREENHOUSE NETWORK ===");
    Echo($"STATE: {state} [{gear}]");
    Echo($"GROUPS ({groupProfiles.Count}): {groupsList}");
    Echo("--- RECENT ACTIVITY ---");
    if (_activityLog.Count == 0) {
        Echo("  (No recent actions)");
    } else {
        foreach (var entry in _activityLog) {
            Echo(entry);
        }
    }
}

// Auto start goes here, not in main.
public Program() {
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
	// non-negotiable functions at boot.
	if (Me.CustomName.IndexOf("DFA", StringComparison.OrdinalIgnoreCase) < 0) { Me.CustomName += " [DFA]"; }
	InitializeCustomData();
}
// Now we run main loop.
public void Main(string argument, UpdateType updateSource) {
	int currentDataHash = Me.CustomData.GetHashCode();
	if (currentDataHash != _lastMeCustomDataHash) {
		InitializeCustomData();
		_lastMeCustomDataHash = Me.CustomData.GetHashCode();
		_isFastBootScan = true;
		_isScanning = false; // Restart scan cleanly with new CustomData rules
	}
	if (argument.Equals("rename", StringComparison.OrdinalIgnoreCase)) {
    List<IMyTerminalBlock> gridBlocks = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(gridBlocks, b => b.CubeGrid == Me.CubeGrid);

    int plotsTagged = 0;
    int supportTagged = 0;
    string targetGroup = myGroup.ToLower();

    for (int i = 0; i < gridBlocks.Count; i++) {
        var block = gridBlocks[i];
        string name = block.CustomName;
        string cd = block.CustomData;

        // 1. Farm Plots: Scrub name to [EMPTY] and stamp clean Group/Role
        if (name.IndexOf("Farm Plot", StringComparison.OrdinalIgnoreCase) >= 0) {
            int bracketIndex = name.IndexOf('[');
            if (bracketIndex >= 0) name = name.Substring(0, bracketIndex).Trim();
            block.CustomName = $"{name} [EMPTY]";
            block.CustomData = $"[GreenhouseMachine]\ngroup={targetGroup}\nrole=farm\n";
            plotsTagged++;
            continue;
        }

        // 2. Support Blocks ([FARM-IN], [FARM-OUT], or existing [GreenhouseMachine])
        bool isFarmIn = name.IndexOf("[FARM-IN]", StringComparison.OrdinalIgnoreCase) >= 0;
        bool isFarmOut = name.IndexOf("[FARM-OUT]", StringComparison.OrdinalIgnoreCase) >= 0;
        bool isGhMachine = cd.IndexOf("[GreenhouseMachine]", StringComparison.OrdinalIgnoreCase) >= 0;

        if (isFarmIn || isFarmOut || isGhMachine) {
            string existingRole = GetCustomDataField(cd, "role=", "");
            if (string.IsNullOrEmpty(existingRole)) {
                if (isFarmIn) existingRole = "seedstorage";
                else if (isFarmOut) existingRole = "foodstorage";
            }
            if (!string.IsNullOrEmpty(existingRole)) {
                block.CustomData = $"[GreenhouseMachine]\ngroup={targetGroup}\nrole={existingRole.ToLower()}\n";
                supportTagged++;
            }
        }
    }

    LogActivity($"SUCCESS: Tagged {plotsTagged} plots and {supportTagged} support blocks to [{targetGroup}]!");
    return;
}
	// Start of Main's primary loop
    // 1. initialization and flow
	bool isRefreshCommand = argument.Equals("refresh", StringComparison.OrdinalIgnoreCase);
	if (isRefreshCommand) {
		_isFastBootScan = true;
		_isScanning = false;
		_wrapUpStage = 0;
	}

	// Fast-boot scans run every Update10 (0.16s); background eco scans run every 100 ticks (1.67s)
	if (string.IsNullOrEmpty(argument) && !(_isScanning && _isFastBootScan)) {
		if ((updateSource & (UpdateType.Once | UpdateType.Terminal)) == 0) {
			_cycleTickCounter++;
			if (_cycleTickCounter < 10) return; 
			_cycleTickCounter = 0;
		}
	}

    // --- PIECE 1: THE HIERARCHY EVALUATOR ---
    _hierarchyCheckCounter++;
    if (_hierarchyCheckCounter >= 10) {
        _hierarchyCheckCounter = 0;
        List<IMyProgrammableBlock> activeNetworkPBs = new List<IMyProgrammableBlock>();
        GridTerminalSystem.GetBlocksOfType(activeNetworkPBs, pb =>
            pb.IsFunctional &&
            pb.IsSameConstructAs(Me) &&
            pb.CustomName.IndexOf(_networkSignature, StringComparison.OrdinalIgnoreCase) >= 0
        );

        if (activeNetworkPBs.Count > 1) {
            activeNetworkPBs.Sort((x, y) => x.EntityId.CompareTo(y.EntityId));
            _isMasterInstance = (activeNetworkPBs[0].EntityId == Me.EntityId);
        } else {
            _isMasterInstance = true;
        }
    } 
	// --- PIECE 2: THE STANDBY GATE ---
	if (!_isMasterInstance) {
		LogActivity("COOPERATIVE HIERARCHY:\n[Sleeping] Connected grid master terminal is active.");
		return;
	}

	ExecuteFarmNetworkCycle(argument, updateSource);
	    ExecuteFarmNetworkCycle(argument, updateSource);
    RenderTerminalDisplay();
} // <-- CLOSES Main execution block

		private string ExtractCropTypeFromPlotName(IMyTerminalBlock farmPlot) {
    if (farmPlot == null) return null;
    
    string blockName = farmPlot.CustomName;
    int openBracket = blockName.IndexOf('[');
    int closeBracket = blockName.IndexOf(']');
    
    // Ensure both brackets exist and are in the correct order
    if (openBracket >= 0 && closeBracket > openBracket) {
        // Extract the string inside and strip outer whitespace
        string cropType = blockName.Substring(openBracket + 1, closeBracket - openBracket - 1).Trim();
        
        // Trap the initialization and end-point tags instantly
        if (cropType.Equals("empty", StringComparison.OrdinalIgnoreCase)) return "Empty";
        if (cropType.Equals("standby", StringComparison.OrdinalIgnoreCase)) return "Empty";
        if (cropType.Equals("idle", StringComparison.OrdinalIgnoreCase)) return "Empty";
        
        // Standardize capitalization to match your internal dictionary keys (e.g., "Grain", "Fruit")
        if (cropType.Equals("fruit", StringComparison.OrdinalIgnoreCase) || cropType.Equals("fruits", StringComparison.OrdinalIgnoreCase)) return "Fruit";
        if (cropType.Equals("grain", StringComparison.OrdinalIgnoreCase) || cropType.Equals("grains", StringComparison.OrdinalIgnoreCase)) return "Grain";
        if (cropType.Equals("veg", StringComparison.OrdinalIgnoreCase) ||
            cropType.Equals("vegetable", StringComparison.OrdinalIgnoreCase) ||
            cropType.Equals("vegetables", StringComparison.OrdinalIgnoreCase)) return "Veg";
        if (cropType.Equals("mush", StringComparison.OrdinalIgnoreCase) ||
            cropType.Equals("mushroom", StringComparison.OrdinalIgnoreCase) ||
            cropType.Equals("mushrooms", StringComparison.OrdinalIgnoreCase) ||
            cropType.Equals("spore", StringComparison.OrdinalIgnoreCase)) return "Mush";

        return cropType; // Returns custom modded crop strings exactly as written if matched
    }
    
    // If the block is tracked but completely lacks brackets, treat it as an uninitialized Empty state
    return "Empty"; 
}
    
void InitializeCustomData() {
    string fallbackGroup = string.IsNullOrWhiteSpace(myGroup) ? defaultGroupId : myGroup;
    myGroup = GetCustomDataField(Me.CustomData, "Group=", fallbackGroup);
    _cachedGroupTag = $"[{myGroup}]";

    // Generate defaults if CustomData is blank and apply active profile settings
    if (string.IsNullOrWhiteSpace(Me.CustomData)) {
        System.Text.StringBuilder configBuilder = new System.Text.StringBuilder();
        
        // Temporarily instantiate a default profile just to pull the baseline numbers cleanly
        var defaults = new FarmGroupProfile(myGroup, Me.EntityId);
        
        configBuilder.AppendLine("=== DFA GREENHOUSE CONFIG ===");
        configBuilder.AppendLine($"Group={myGroup}");
        configBuilder.AppendLine("Role=Storage");
        configBuilder.AppendLine($"EnableMutualAid={enableGlobalMutualAid}");
        configBuilder.AppendLine();
        configBuilder.AppendLine("--- TARGET SEEDS QUOTAS ---");
        configBuilder.AppendLine($"targetfruit={defaults.TargetSeeds["Fruit"]}");
        configBuilder.AppendLine($"targetgrain={defaults.TargetSeeds["Grain"]}");
        configBuilder.AppendLine($"targetveg={defaults.TargetSeeds["Veg"]}");
        configBuilder.AppendLine($"targetmush={defaults.TargetSeeds["Mush"]}");
        configBuilder.AppendLine();
        configBuilder.AppendLine("--- MAX FOOD STOCK QUOTAS ---");
        configBuilder.AppendLine($"maxfruit={defaults.MaxFoodStock["Fruit"]}");
        configBuilder.AppendLine($"maxgrain={defaults.MaxFoodStock["Grain"]}");
        configBuilder.AppendLine($"maxveg={defaults.MaxFoodStock["Veg"]}");
        configBuilder.AppendLine($"maxmush={defaults.MaxFoodStock["Mush"]}");
        
        Me.CustomData = configBuilder.ToString();
        LogActivity("CONFIG: Generated custom layout from script configuration defaults!");
     }
    if (!groupProfiles.ContainsKey(myGroup)) {
        groupProfiles[myGroup] = new FarmGroupProfile(myGroup, Me.EntityId);
    }
    ParseCustomDataToProfile(Me.CustomData, groupProfiles[myGroup]);
}


    // =====================================================================
    // STEP 2: STANDALONE INDEPENDENT METHODS
    // Paste: ALL remaining sections (1.5, 3.0, 4.0, 5.0, 6.0, 7.0) here.
    // They must sit OUTSIDE of Main, but INSIDE the Program class.
    // =====================================================================

// =========================================================================
// --- MODULE: SLEEPING TERMINAL PARSER ---
// =========================================================================

void UpdateDockedGroupQuotas() {
    // 1. Reuse global scratchpad to find all Programmable Blocks without allocating a new list or lambda delegate
    _gridScratchpad.Clear();
    GridTerminalSystem.GetBlocksOfType<IMyProgrammableBlock>(_gridScratchpad);

    // 2. Process each network terminal directly using index loops
    for (int i = 0; i < _gridScratchpad.Count; i++) {
        var pb = _gridScratchpad[i] as IMyProgrammableBlock;
        if (pb == null || !pb.IsFunctional || !pb.IsSameConstructAs(Me)) continue;

        // Check if the block possesses your network signature marker safely
        if (pb.CustomName.IndexOf("[DFA]", StringComparison.OrdinalIgnoreCase) < 0) continue;

        // Skip our own master block's internal logic strings
        if (pb.EntityId == Me.EntityId) continue;

        // Read the group name from the companion PB's Custom Data first
        string groupTag = GetCustomDataField(pb.CustomData, "Group=", "");
        if (string.IsNullOrEmpty(groupTag)) {
            groupTag = ExtractGroupTagFromBlock(pb.CustomName);
        }
        if (string.IsNullOrEmpty(groupTag) || groupTag.Equals("DFA", StringComparison.OrdinalIgnoreCase)) continue;

        // Fetch or create a dedicated network profile object for this group
        if (!groupProfiles.ContainsKey(groupTag)) {
            groupProfiles[groupTag] = new FarmGroupProfile(groupTag, pb.EntityId);
        }

        // Parse their CustomData config lines straight into the active matrix
        ParseCustomDataToProfile(pb.CustomData, groupProfiles[groupTag]);
    }
    
    _gridScratchpad.Clear(); // Clear shared buffer immediately when done
}

private void ParseCustomDataToProfile(string customData, FarmGroupProfile profile) {
    if (string.IsNullOrWhiteSpace(customData)) return;

    // Standardize text rows to destroy trailing return carriage hidden bugs
    string[] lines = customData.Replace("\r", "").Split('\n');
    foreach (var line in lines) {
        string trimmed = line.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("[")) continue;

        int eqIdx = trimmed.IndexOf('=');
        if (eqIdx == -1) continue;

        string key = trimmed.Substring(0, eqIdx).Trim().ToLower();
        string val = trimmed.Substring(eqIdx + 1).Trim().ToLower();

        // Dynamically assign target parameters based on user configurations
        if (key.StartsWith("target")) {
            string cropType = GetCropTypeFromKey(key, 6);
            int targetVal;
            if (!string.IsNullOrEmpty(cropType) && int.TryParse(val, out targetVal)) {
                profile.TargetSeeds[cropType] = targetVal;
            }
        }
        else if (key.StartsWith("max")) {
            string cropType = GetCropTypeFromKey(key, 3);
            int maxVal;
            if (!string.IsNullOrEmpty(cropType) && int.TryParse(val, out maxVal)) {
                profile.MaxFoodStock[cropType] = maxVal;
            }
        }
		else if (key == "enablemutualaid") {
            bool aidVal;
            if (bool.TryParse(val, out aidVal)) {
                profile.EnableMutualAid = aidVal;
            }
        }
    }
}

private string GetCropTypeFromKey(string key, int prefixLength) {
    string cropPart = key.Substring(prefixLength);
    if (cropPart.Contains("fruit")) return "Fruit";
    if (cropPart.Contains("grain")) return "Grain";
    if (cropPart.Contains("veg"))   return "Veg";
    if (cropPart.Contains("mush") || cropPart.Contains("spore")) return "Mush";
    return null;
}
// =========================================================================
// --- SECTION 3.0: SHARED AMNESTY PROTOCOL (MUTUAL AID) ---
// =========================================================================
void ManageResourceSharing() {
    // Creating a local copy forces the compiler to evaluate this dynamically at runtime
    bool dynamicMutualAidToggle = enableGlobalMutualAid; 
    if (!dynamicMutualAidToggle) return; 

    // 1. Tally network-wide totals to find who is starving
    foreach ( var groupTag in groupProfiles.Keys) {
        var profile = groupProfiles[groupTag];
        if (!profile.EnableMutualAid) continue; // <-- ADD THIS LINE (Line 367)
        
        foreach (var crop in profile.MaxFoodStock.Keys) {
            int currentFood = GetGroupFoodCount(groupTag, crop);
            int maxAllowed = profile.MaxFoodStock[crop];
            
            // Check if this specific module has dropped into a starvation crisis
            if (maxAllowed > 0 && ((float)currentFood / maxAllowed) <= LowStockThreshold) {
                TransferSurplusStocks(groupTag, crop, maxAllowed - currentFood);
            }
        }
    }
	// 2. Seed Mutual Aid (bootstraps new or pirate-damaged greenhouses)
    string[] seedCrops = { "Fruit", "Grain", "Veg", "Mush" };
    foreach (var groupTag in groupProfiles.Keys) {
        var profile = groupProfiles[groupTag];
        if (!profile.EnableMutualAid) continue;
        if (!storageGroups.ContainsKey(groupTag) || storageGroups[groupTag].Count == 0) continue;

        for (int c = 0; c < seedCrops.Length; c++) {
            string crop = seedCrops[c];
            if (!profile.EnabledCrops.ContainsKey(crop) || !profile.EnabledCrops[crop]) continue;

            int currentSeeds = GetGroupSeedCount(groupTag, crop);
            int targetSeeds = profile.TargetSeeds.ContainsKey(crop) ? profile.TargetSeeds[crop] : 0;
            int criticalFloor = Math.Max(2, (int)(targetSeeds * LowStockThreshold));

            if (targetSeeds > 0 && currentSeeds <= criticalFloor) {
                int deficit = targetSeeds - currentSeeds;
                foreach (var donorGroup in groupProfiles.Keys) {
                    if (donorGroup == groupTag) continue;
                    if (!groupProfiles[donorGroup].EnableMutualAid) continue;
                    if (!storageGroups.ContainsKey(donorGroup)) continue;

                    int donorSeeds = GetGroupSeedCount(donorGroup, crop);
                    int donorSafeMin = groupProfiles[donorGroup].TargetSeeds[crop] / 2;
                    int canDonate = donorSeeds - donorSafeMin;
                    if (canDonate <= 0) continue;

                    int shipped = PullSeedsFromContainerList(storageGroups[donorGroup], storageGroups[groupTag], GetSeedItemKeyword(crop), Math.Min(deficit, canDonate));
                    if (shipped > 0) {
                        LogActivity($"SEED AID: Shipped {shipped}x {crop} seeds from [{donorGroup}] to [{groupTag}]!");
                        deficit -= shipped;
                        if (deficit <= 0) break;
                    }
                }
            }
        }
    }
}// End Void ManageResourceSharing()

private void TransferSurplusStocks(string starvingGroup, string cropType, int deficitUnits) {
    // 2. Raid resource-flush groups to rescue the starving network
    foreach (var donorGroup in groupProfiles.Keys) {
        if (donorGroup == starvingGroup) continue;
        if (!groupProfiles[donorGroup].EnableMutualAid) continue; // <-- ADD THIS LINE (Line 384)
        var donorInventory = GetGroupFoodInventory(donorGroup, cropType);
        var targetInventory = GetGroupFoodInventory(starvingGroup, cropType);
        if (donorInventory == null || targetInventory == null || targetInventory.IsFull) continue;
        // Only pull items if the donor group actually has a healthy surplus to share
        int donorStock = GetGroupFoodCount(donorGroup, cropType);
        int donorMinSafe = (int)(groupProfiles[donorGroup].MaxFoodStock[cropType] * LowStockThreshold * 2);
        int availableToShare = donorStock - donorMinSafe;
        if (availableToShare <= 0) continue;
        int unitsToMove = Math.Min(deficitUnits, availableToShare);
        MoveFoodBetweenInventories(donorInventory, targetInventory, cropType, unitsToMove);
        LogActivity($"MUTUAL AID: Shipped {unitsToMove}x {cropType} from [{donorGroup}] to rescue [{starvingGroup}]!");
        break; 
    }
}


// --- SECTION 4.0: FRAME-SLICED GLOBAL INVENTORY SCANNER ---

private int _scanIndex = 0;
private bool _isScanning = false;
private const int BLOCKS_PER_FRAME = 250;

private List<IMyTerminalBlock> _allBlocksCache = new List<IMyTerminalBlock>();
private int _lastKnownBlockCount = 0;
private int _wrapUpStage = 0; // 0 = idle/scanning, 1..5 = staggered wrap-up steps

void RunIncrementalNetworkScan() {
    // 1. If we just completed a 100-tick rest cycle, reset trackers and pull all grid entities
    if (_wrapUpStage == 0) {
        if (!_isScanning) {
            StartBackgroundRescan();
            return;
        }

    // 2. Process our sliced chunk for this execution frame
    int chunkLimit = Math.Min(_scanIndex + BLOCKS_PER_FRAME, _allBlocksCache.Count);
        for (int i = _scanIndex; i < chunkLimit; i++) {
            var block = _allBlocksCache[i];
            if (block == null || !block.IsFunctional || !block.IsSameConstructAs(Me)) continue;

            string groupID = GetCustomDataField(block.CustomData, "group=", defaultGroupId);
            string machineRole = GetCustomDataField(block.CustomData, "role=", "");

            string blockName = block.CustomName;
            bool isModBlock = blockName.IndexOf("[FARM-IN]", StringComparison.OrdinalIgnoreCase) >= 0 || 
                               blockName.IndexOf("[FARM-OUT]", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isDlisSeedBox = block.HasInventory &&
                (blockName.IndexOf("[Seed]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 blockName.IndexOf("[Seeds]", StringComparison.OrdinalIgnoreCase) >= 0);
            if (isDlisSeedBox && !isModBlock && string.IsNullOrEmpty(machineRole)) {
                dlisSeedVaults.Add(block);
                continue;
            }
            if (string.IsNullOrEmpty(machineRole) && !isModBlock) continue;

            RouteBlockToNetworkGroup(groupID, machineRole, block);
        }

        _scanIndex = chunkLimit;

        if (_scanIndex >= _allBlocksCache.Count) {
            _wrapUpStage = 1; // Hand off to staggered wrap-up
        } else {
            return;
        }
    }
// 4. Staggered Wrap-Up State Machine (1 lightweight job per tick)
    switch (_wrapUpStage) {
        case 1: // Profiles & Quotas
            if (!groupProfiles.ContainsKey(myGroup)) {
                groupProfiles[myGroup] = new FarmGroupProfile(myGroup, Me.EntityId);
            }
            ParseCustomDataToProfile(Me.CustomData, groupProfiles[myGroup]);
            UpdateDockedGroupQuotas();
            _wrapUpStage = 2;
            break;

        case 2: // Container Sanitization & DLIS Seed Scavenging
            foreach (var groupID in groupProfiles.Keys) {
                SanitizeGroupContainers(groupID);
                ScavengeSeedsFromDlisVaults(groupID, groupProfiles[groupID]);
            }
            _wrapUpStage = 3;
            break;

        case 3: // Mutual Aid & Crop Plot Rotation
            ManageResourceSharing();
            foreach (var groupID in groupProfiles.Keys) {
                PaceCropRotation(groupID, groupProfiles[groupID]);
            }
            _wrapUpStage = 4;
            break;

        case 4: // Seed Assemblers & LCD Telemetry
            foreach (var groupID in groupProfiles.Keys) {
                if (groupAssemblers.ContainsKey(groupID)) {
                    var profile = groupProfiles[groupID];
                    var assemblers = groupAssemblers[groupID];
                    for (int j = 0; j < assemblers.Count; j++) {
                        ManageNetworkProductionLines(groupID, assemblers[j], profile);
                    }
                }
            }
            UpdateNetworkDisplayPanels();

            // Scan cycle completely finished—downshift to Eco Cruise
            _wrapUpStage = 0;
            _isScanning = false;
            _isFastBootScan = false;
            _ticksSinceRefresh = 0;
            break;
    }
} //END void RunIncrementalNetworkScan


private string GetCustomDataField(string customData, string prefix, string fallback) {
    if (string.IsNullOrWhiteSpace(customData)) return fallback;
    int idx = 0;
    while (idx < customData.Length) {
        int nextNewline = customData.IndexOf('\n', idx);
        int lineEnd = (nextNewline >= 0) ? nextNewline : customData.Length;

        int lineStart = idx;
        // Skip leading whitespace and carriage returns at the start of the line
        while (lineStart < lineEnd && (char.IsWhiteSpace(customData[lineStart]) || customData[lineStart] == '\r')) lineStart++;
        
        int actualEnd = lineEnd;
        // Trim trailing whitespace and carriage returns at the end of the line
        while (actualEnd > lineStart && (char.IsWhiteSpace(customData[actualEnd - 1]) || customData[actualEnd - 1] == '\r')) actualEnd--;

        int lineLength = actualEnd - lineStart;
        if (lineLength > 0 && customData[lineStart] != '[') {
            // Check if this specific cleaned line starts with your target prefix (e.g., "Group=" or "Role=")
            if (lineLength >= prefix.Length && string.Compare(customData, lineStart, prefix, 0, prefix.Length, StringComparison.OrdinalIgnoreCase) == 0) {
                int valStart = lineStart + prefix.Length;
                // Skip any accidental spaces between the '=' sign and the actual value
                while (valStart < actualEnd && char.IsWhiteSpace(customData[valStart])) valStart++;
                
                if (valStart < actualEnd) {
                    return customData.Substring(valStart, actualEnd - valStart);
                }
            }
        }
        idx = lineEnd + 1;
    }
    return fallback;
}

private bool IsSeedOrSporeItem(MyInventoryItem item) {
    string subStr = item.Type.SubtypeId.ToString();
    string typeStr = item.Type.TypeId.ToString();
    return typeStr.IndexOf("seed", StringComparison.OrdinalIgnoreCase) >= 0 ||
           subStr.IndexOf("seed", StringComparison.OrdinalIgnoreCase) >= 0 ||
           subStr.IndexOf("spore", StringComparison.OrdinalIgnoreCase) >= 0;
}

private bool IsHarvestedFoodItem(MyInventoryItem item) {
    if (IsSeedOrSporeItem(item)) return false;
    string subStr = item.Type.SubtypeId.ToString();
    return subStr.IndexOf("Fruit", StringComparison.OrdinalIgnoreCase) >= 0 ||
           subStr.IndexOf("Grain", StringComparison.OrdinalIgnoreCase) >= 0 ||
           subStr.IndexOf("Vegetable", StringComparison.OrdinalIgnoreCase) >= 0 ||
           subStr.IndexOf("Mushroom", StringComparison.OrdinalIgnoreCase) >= 0;
}

private string GetSeedItemKeyword(string cropType) {
    if (cropType.Equals("Fruit", StringComparison.OrdinalIgnoreCase)) return "Fruit";
    if (cropType.Equals("Grain", StringComparison.OrdinalIgnoreCase)) return "Grain";
    if (cropType.Equals("Veg", StringComparison.OrdinalIgnoreCase)) return "Vegetable";
    if (cropType.Equals("Mush", StringComparison.OrdinalIgnoreCase)) return "Mushroom";
    return cropType;
}

private void SanitizeGroupContainers(string groupID) {
    bool hasInBoxes = storageGroups.ContainsKey(groupID) && storageGroups[groupID].Count > 0;
    bool hasOutBoxes = foodGroups.ContainsKey(groupID) && foodGroups[groupID].Count > 0;
    if (!hasInBoxes && !hasOutBoxes) return;

    // Gather general cargo containers on the construct (excluding farm & seed boxes) for DLIS handoff
    _gridScratchpad.Clear();
    GridTerminalSystem.GetBlocksOfType<IMyCargoContainer>(_gridScratchpad, c =>
        c != null && c.IsFunctional && c.IsSameConstructAs(Me) &&
        c.CustomName.IndexOf("[FARM-IN]", StringComparison.OrdinalIgnoreCase) < 0 &&
        c.CustomName.IndexOf("[FARM-OUT]", StringComparison.OrdinalIgnoreCase) < 0 &&
        c.CustomName.IndexOf("[Seed]", StringComparison.OrdinalIgnoreCase) < 0 &&
        c.CustomName.IndexOf("[Seeds]", StringComparison.OrdinalIgnoreCase) < 0 &&
        c.CustomName.IndexOf("!manual", StringComparison.OrdinalIgnoreCase) < 0);

    // 1. Sanitize [FARM-IN] (Seed Storage): ONLY seeds/spores belong here
    if (hasInBoxes && _gridScratchpad.Count > 0) {
        var inBoxes = storageGroups[groupID];
        for (int b = 0; b < inBoxes.Count; b++) {
            var box = inBoxes[b];
            if (box == null || !box.HasInventory) continue;
            var srcInv = box.GetInventory(0);
            if (srcInv == null || srcInv.CurrentVolume == 0) continue;

            _inventoryBuffer.Clear();
            srcInv.GetItems(_inventoryBuffer);

            for (int i = _inventoryBuffer.Count - 1; i >= 0; i--) {
                var item = _inventoryBuffer[i];
                if (IsSeedOrSporeItem(item)) continue;

                for (int d = 0; d < _gridScratchpad.Count; d++) {
                    var destInv = _gridScratchpad[d].GetInventory(0);
                    if (destInv == null || destInv.IsFull || !srcInv.IsConnectedTo(destInv)) continue;

                    if (srcInv.TransferItemTo(destInv, item)) {
                        LogActivity($"SANITIZE [FARM-IN]: Evicted {item.Amount}x {item.Type.SubtypeId} to general cargo.");
                        break;
                    }
                }
            }
        }
    }

    // 2. Sanitize [FARM-OUT] (Food Storage): Seeds -> [FARM-IN], non-food -> general cargo
    if (hasOutBoxes) {
        var outBoxes = foodGroups[groupID];
        for (int b = 0; b < outBoxes.Count; b++) {
            var box = outBoxes[b];
            if (box == null || !box.HasInventory) continue;
            var srcInv = box.GetInventory(0);
            if (srcInv == null || srcInv.CurrentVolume == 0) continue;

            _inventoryBuffer.Clear();
            srcInv.GetItems(_inventoryBuffer);

            for (int i = _inventoryBuffer.Count - 1; i >= 0; i--) {
                var item = _inventoryBuffer[i];

                // Route stray seeds straight to [FARM-IN]
                if (IsSeedOrSporeItem(item) && hasInBoxes) {
                    var inBoxes = storageGroups[groupID];
                    for (int d = 0; d < inBoxes.Count; d++) {
                        var dest = inBoxes[d];
                        if (dest == null || !dest.HasInventory) continue;
                        var destInv = dest.GetInventory(0);
                        if (destInv == null || destInv.IsFull || !srcInv.IsConnectedTo(destInv)) continue;

                        if (srcInv.TransferItemTo(destInv, item)) {
                            LogActivity($"SANITIZE [FARM-OUT]: Moved stray {item.Amount}x {item.Type.SubtypeId} to [FARM-IN].");
                            break;
                        }
                    }
                    continue;
                }

                // Keep harvested crops/food
                if (IsHarvestedFoodItem(item)) continue;

                // Evict everything else (components, ingots, ores, tools, ice) to general cargo for DLIS
                for (int d = 0; d < _gridScratchpad.Count; d++) {
                    var destInv = _gridScratchpad[d].GetInventory(0);
                    if (destInv == null || destInv.IsFull || !srcInv.IsConnectedTo(destInv)) continue;

                    if (srcInv.TransferItemTo(destInv, item)) {
                        LogActivity($"SANITIZE [FARM-OUT]: Evicted {item.Amount}x {item.Type.SubtypeId} to general cargo.");
                        break;
                    }
                }
            }
        }
    }

    _gridScratchpad.Clear();
}


private int PullSeedsFromContainerList(List<IMyTerminalBlock> sourceBoxes, List<IMyTerminalBlock> destBoxes, string keyword, int maxNeeded) {
    int movedTotal = 0;
    for (int s = 0; s < sourceBoxes.Count && movedTotal < maxNeeded; s++) {
        var srcBlock = sourceBoxes[s];
        if (srcBlock == null || !srcBlock.HasInventory) continue;
        var srcInv = srcBlock.GetInventory(0);
        if (srcInv == null || srcInv.CurrentVolume == 0) continue;

        _inventoryBuffer.Clear();
        srcInv.GetItems(_inventoryBuffer);

        for (int i = _inventoryBuffer.Count - 1; i >= 0 && movedTotal < maxNeeded; i--) {
            var item = _inventoryBuffer[i];
            if (!IsSeedOrSporeItem(item)) continue;
            if (item.Type.SubtypeId.ToString().IndexOf(keyword, StringComparison.OrdinalIgnoreCase) < 0) continue;

            int avail = (int)item.Amount;
            int toMove = Math.Min(maxNeeded - movedTotal, avail);
            if (toMove <= 0) continue;

            for (int d = 0; d < destBoxes.Count; d++) {
                var destBlock = destBoxes[d];
                if (destBlock == null || !destBlock.HasInventory) continue;
                var destInv = destBlock.GetInventory(0);
                if (destInv == null || destInv.IsFull || !srcInv.IsConnectedTo(destInv)) continue;

                if (srcInv.TransferItemTo(destInv, item, (VRage.MyFixedPoint)toMove)) {
                    movedTotal += toMove;
                    break;
                }
            }
        }
    }
    return movedTotal;
}

private void ScavengeSeedsFromDlisVaults(string groupID, FarmGroupProfile profile) {
    if (dlisSeedVaults.Count == 0 || !storageGroups.ContainsKey(groupID) || storageGroups[groupID].Count == 0) return;

    string[] crops = { "Fruit", "Grain", "Veg", "Mush" };
    for (int c = 0; c < crops.Length; c++) {
        string crop = crops[c];
        if (!profile.EnabledCrops.ContainsKey(crop) || !profile.EnabledCrops[crop]) continue;

        int current = GetGroupSeedCount(groupID, crop);
        int target = profile.TargetSeeds.ContainsKey(crop) ? profile.TargetSeeds[crop] : 0;
        int needed = target - current;
        if (needed <= 0) continue;

        int pulled = PullSeedsFromContainerList(dlisSeedVaults, storageGroups[groupID], GetSeedItemKeyword(crop), needed);
        if (pulled > 0) {
            LogActivity($"SCAVENGE: Pulled {pulled}x {crop} seeds from DLIS vault for [{groupID}].");
        }
    }
}


// --- SECTION 5.0: TARGET ASSEMBLER & QUEUE CONTROL ENGINE ---
void ManageNetworkProductionLines(string groupID, IMyAssembler assembler, FarmGroupProfile profile) {
    if (assembler == null || !assembler.IsFunctional || profile == null) return;

    // 1. Fetch current production snapshot
    _queueBuffer.Clear();
    assembler.GetQueue(_queueBuffer);

    int queuedFruit = 0;
    int queuedGrain = 0;
    int queuedVeg = 0;
    int queuedMush = 0;

    for (int i = 0; i < _queueBuffer.Count; i++) {
        string bpSubtype = _queueBuffer[i].BlueprintId.SubtypeId.ToString();
        
        if (bpSubtype.IndexOf("fruit", StringComparison.OrdinalIgnoreCase) >= 0) 
            queuedFruit += (int)_queueBuffer[i].Amount;
        else if (bpSubtype.IndexOf("grain", StringComparison.OrdinalIgnoreCase) >= 0) 
            queuedGrain += (int)_queueBuffer[i].Amount;
        else if (bpSubtype.IndexOf("veg", StringComparison.OrdinalIgnoreCase) >= 0 || bpSubtype.IndexOf("vegetable", StringComparison.OrdinalIgnoreCase) >= 0) 
            queuedVeg += (int)_queueBuffer[i].Amount;
        else if (bpSubtype.IndexOf("mush", StringComparison.OrdinalIgnoreCase) >= 0 || bpSubtype.IndexOf("spore", StringComparison.OrdinalIgnoreCase) >= 0) 
            queuedMush += (int)_queueBuffer[i].Amount;
    }

        // 2. THE INDEPENDENT QUEUE GATEKEEPER (Wipes extra or disabled items)
    for (int i = _queueBuffer.Count - 1; i >= 0; i--) {
        string bpSubtype = _queueBuffer[i].BlueprintId.SubtypeId.ToString();
        
        // Updated front door filter to accept your active mod item names
        bool isSeedOrSpore = bpSubtype.IndexOf("seed", StringComparison.OrdinalIgnoreCase) >= 0 || 
                             bpSubtype.IndexOf("spore", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             bpSubtype.IndexOf("fruit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             bpSubtype.IndexOf("grain", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             bpSubtype.IndexOf("veg", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             bpSubtype.IndexOf("mush", StringComparison.OrdinalIgnoreCase) >= 0;
                             
        if (!isSeedOrSpore) continue;

        bool shouldRemove = false;
        string cropType = "";
        
        if (bpSubtype.IndexOf("fruit", StringComparison.OrdinalIgnoreCase) >= 0) {
            cropType = "Fruit";
            shouldRemove = !profile.EnabledCrops["Fruit"] || (GetGroupSeedCount(groupID, "Fruit") + queuedFruit) > profile.TargetSeeds["Fruit"];
        }
        else if (bpSubtype.IndexOf("grain", StringComparison.OrdinalIgnoreCase) >= 0) {
            cropType = "Grain";
            shouldRemove = !profile.EnabledCrops["Grain"] || (GetGroupSeedCount(groupID, "Grain") + queuedGrain) > profile.TargetSeeds["Grain"];
        }
        // Expanded to explicitly handle the full word "vegetable"
        else if (bpSubtype.IndexOf("veg", StringComparison.OrdinalIgnoreCase) >= 0 || bpSubtype.IndexOf("vegetable", StringComparison.OrdinalIgnoreCase) >= 0) {
            cropType = "Veg";
            shouldRemove = !profile.EnabledCrops["Veg"] || (GetGroupSeedCount(groupID, "Veg") + queuedVeg) > profile.TargetSeeds["Veg"];
        }
        // Expanded to explicitly handle the full word "mushroom"
        else if (bpSubtype.IndexOf("mush", StringComparison.OrdinalIgnoreCase) >= 0 || bpSubtype.IndexOf("spore", StringComparison.OrdinalIgnoreCase) >= 0) {
            cropType = "Mush";
            shouldRemove = !profile.EnabledCrops["Mush"] || (GetGroupSeedCount(groupID, "Mush") + queuedMush) > profile.TargetSeeds["Mush"];
        }

        if (shouldRemove && !string.IsNullOrEmpty(cropType)) {
            assembler.RemoveQueueItem(i, _queueBuffer[i].Amount);
        }
    }
	
    _queueBuffer.Clear();
    assembler.GetQueue(_queueBuffer);
		queuedFruit = 0; queuedGrain = 0; queuedVeg = 0; queuedMush = 0;
    for (int i = 0; i < _queueBuffer.Count; i++) {
        string bpSubtype = _queueBuffer[i].BlueprintId.SubtypeId.ToString();
        if (bpSubtype.IndexOf("fruit", StringComparison.OrdinalIgnoreCase) >= 0) {
            queuedFruit += (int)_queueBuffer[i].Amount;
        }
        else if (bpSubtype.IndexOf("grain", StringComparison.OrdinalIgnoreCase) >= 0) {
            queuedGrain += (int)_queueBuffer[i].Amount;
        }
        // FIXED: Expanded to capture full mod strings like "Vegetables"
        else if (bpSubtype.IndexOf("veg", StringComparison.OrdinalIgnoreCase) >= 0 || bpSubtype.IndexOf("vegetable", StringComparison.OrdinalIgnoreCase) >= 0) {
            queuedVeg += (int)_queueBuffer[i].Amount;
        }
        // FIXED: Expanded to capture full mod strings like "Mushrooms"
        else if (bpSubtype.IndexOf("mush", StringComparison.OrdinalIgnoreCase) >= 0 || bpSubtype.IndexOf("spore", StringComparison.OrdinalIgnoreCase) >= 0) {
            queuedMush += (int)_queueBuffer[i].Amount;
        }
    }


    // [Section 3]: The Priority Line (Your criticalNeedCrop line sits right here)
    string criticalNeedCrop = CalculateHighestPriorityCrop(groupID, profile);

    // 4. AUTO-QUEUE FEEDERS (Feeds shortfalls if crop is enabled)
    for (int k = 0; k < 4; k++) {
        string crop = "";
        int currentQueue = 0;
        
        if (k == 0) { crop = "Fruit"; currentQueue = queuedFruit; }
        else if (k == 1) { crop = "Grain"; currentQueue = queuedGrain; }
        else if (k == 2) { crop = "Veg"; currentQueue = queuedVeg; }
        else if (k == 3) { crop = "Mush"; currentQueue = queuedMush; }

        if (!profile.EnabledCrops.ContainsKey(crop) || !profile.EnabledCrops[crop]) continue;

        int totalActive = GetGroupSeedCount(groupID, crop) + currentQueue;
        int targetSeeds = profile.TargetSeeds.ContainsKey(crop) ? profile.TargetSeeds[crop] : 0;

        // FIXED: Seed assembly triggers purely based on seed targets, completely independent of food surplus max caps
        if (totalActive < targetSeeds) {
            // If there's a critical need overall, but THIS iteration isn't it, skip it ONLY IF the assembler is already busy
            if (criticalNeedCrop != null && crop != criticalNeedCrop && currentQueue > 0) {
                continue; 
            }
            QueueGroupSeedBlueprint(assembler, crop);
        }
    }

        // --- DLIS-STYLE LOGISTICS EXTRACTION ---
        if (storageGroups.ContainsKey(groupID) && storageGroups[groupID].Count > 0) {
            var destinationBins = storageGroups[groupID];
            
            // Check every inventory slot on the processor (Input, Output, etc.)
            for (int invIdx = 0; invIdx < assembler.InventoryCount; invIdx++) {
                var currentInventory = assembler.GetInventory(invIdx);
                if (currentInventory == null || currentInventory.CurrentVolume == 0) continue;
                
                _inventoryBuffer.Clear();
                currentInventory.GetItems(_inventoryBuffer);
                
                // Loop backward through items to handle indices safely, just like DLIS
                for (int i = _inventoryBuffer.Count - 1; i >= 0; i--) {
                    var item = _inventoryBuffer[i];
                    string subStr = item.Type.SubtypeId.ToString().ToLower();
                    string typeStr = item.Type.TypeId.ToString().ToLower(); // Extract the TypeID string too!
                    
                    // FIXED: Checks both TypeId and SubtypeId to capture modded agriculture items safely
                    bool isSeedOrSpore = typeStr.Contains("seed") || 
                                         subStr.Contains("seed") || 
                                         subStr.Contains("spore") ||
                                         subStr.Contains("mushroom") ||
                                         subStr.Contains("vegetable");
                                         
                    if (isSeedOrSpore) {
                        // Try to push it to the nearest available Greenhouse storage box
                        for (int b = 0; b < destinationBins.Count; b++) {
                            var targetBin = destinationBins[b];
                            if (targetBin == null || !targetBin.HasInventory) continue;
                            
                            var targetInv = targetBin.GetInventory(0);
                            if (targetInv == null || targetInv.IsFull) continue;
                            
                            // Execute the programmatic item shift
                            if (currentInventory.TransferItemTo(targetInv, item)) {
                                LogActivity($"LOGISTICS: Moved {item.Amount} x {item.Type.SubtypeId} to Storage.");
                                break; // Break the box loop, item moved successfully
                            }
                        }
                    }
                }
            }
		_inventoryBuffer.Clear();
	}
} // end void ManageNetworkProductionLines

private string CalculateHighestPriorityCrop(string groupID, FarmGroupProfile profile) {
    if (profile == null) return null;

    // 1. Calculate the raw plot infrastructure limits safely
    int totalPlots = farmGroups.ContainsKey(groupID) ? farmGroups[groupID].Count : 0;
    int enabledCount = 0;
    if (profile.EnabledCrops.ContainsKey("Fruit") && profile.EnabledCrops["Fruit"]) enabledCount++;
    if (profile.EnabledCrops.ContainsKey("Grain") && profile.EnabledCrops["Grain"]) enabledCount++;
    if (profile.EnabledCrops.ContainsKey("Veg") && profile.EnabledCrops["Veg"]) enabledCount++;
    if (profile.EnabledCrops.ContainsKey("Mush") && profile.EnabledCrops["Mush"]) enabledCount++;
    if (enabledCount <= 0) enabledCount = 1;

    int maxPlotsPerCrop = totalPlots / enabledCount;
    if (totalPlots % enabledCount != 0) maxPlotsPerCrop++; // Safe ceiling rounding

    // 2. Tally current plot footprints across the grid using index tracking
    int fruitPlots = 0; int grainPlots = 0; int vegPlots = 0; int mushPlots = 0;
    if (farmGroups.ContainsKey(groupID)) {
        var plotsList = farmGroups[groupID];
        for (int p = 0; p < plotsList.Count; p++) {
            if (plotsList[p] == null) continue;
            string tag = ExtractCropTypeFromPlotName(plotsList[p]);
            if (tag.Equals("Fruit", StringComparison.OrdinalIgnoreCase)) fruitPlots++;
            else if (tag.Equals("Grain", StringComparison.OrdinalIgnoreCase)) grainPlots++;
            else if (tag.Equals("Veg", StringComparison.OrdinalIgnoreCase)) vegPlots++;
            else if (tag.Equals("Mush", StringComparison.OrdinalIgnoreCase)) mushPlots++;
        }
    }

       string highestDeficitCrop = null;
    float maximumShortfallPercentage = -1.0f;

    // Count how many enabled crops are actually below their stock quota
    int starvingCount = 0;
    string[] allCrops = { "Fruit", "Grain", "Veg", "Mush" };
    for (int c = 0; c < allCrops.Length; c++) {
        string cName = allCrops[c];
        if (profile.EnabledCrops.ContainsKey(cName) && profile.EnabledCrops[cName]) {
            int maxQ = profile.MaxFoodStock.ContainsKey(cName) ? profile.MaxFoodStock[cName] : 0;
            if (maxQ > 0 && GetGroupFoodCount(groupID, cName) < maxQ) starvingCount++;
        }
    }

    int dynamicShare = (starvingCount > 0) ? (totalPlots / starvingCount) : totalPlots;
    if (starvingCount > 0 && totalPlots % starvingCount != 0) dynamicShare++;

    // 3. Evaluate priorities while forcing fair allocation compliance
    for (int i = 0; i < 4; i++) {
        string crop = "";
        int currentAssignedPlots = 0;

        if (i == 0) { crop = "Fruit"; currentAssignedPlots = fruitPlots; }
        else if (i == 1) { crop = "Grain"; currentAssignedPlots = grainPlots; }
        else if (i == 2) { crop = "Veg"; currentAssignedPlots = vegPlots; }
        else if (i == 3) { crop = "Mush"; currentAssignedPlots = mushPlots; }

        if (!profile.EnabledCrops.ContainsKey(crop) || !profile.EnabledCrops[crop]) continue;

        // DYNAMIC BALANCING GATE: Only cap plot share when MULTIPLE crops need stock
        if (starvingCount > 1 && currentAssignedPlots >= dynamicShare && totalPlots > starvingCount) continue;

        int currentStock = GetGroupFoodCount(groupID, crop);
        int maxAllowed = profile.MaxFoodStock.ContainsKey(crop) ? profile.MaxFoodStock[crop] : 0;
        if (maxAllowed <= 0) continue;

        float shortfallPct = (float)(maxAllowed - currentStock) / maxAllowed;

        if (shortfallPct > maximumShortfallPercentage) {
            maximumShortfallPercentage = shortfallPct;
            highestDeficitCrop = crop;
        }
    }

    return (maximumShortfallPercentage > 0.0f) ? highestDeficitCrop : null;
}

// =========================================================================
// --- SECTION 6.0: MULTI-GROUP LCD DIAGNOSTICS RENDERER ---
// =========================================================================
void UpdateNetworkDisplayPanels() {
    // 1. Process display strings independently per discovered farm network
    foreach (var groupID in groupProfiles.Keys) {
        var profile = groupProfiles[groupID];
        var lcdList = GetGroupDisplayBlocks(groupID);
        if (lcdList == null || lcdList.Count == 0) continue;

                // 2. Build out the centralized telemetry sheet row-by-row
        _textBuffer.Clear();
        _textBuffer.Append("=== GREENHOUSE SUITE ===\n");
        _textBuffer.Append("GROUP: [").Append(groupID.ToUpper()).Append("]\n");
        _textBuffer.Append("STATE: ").Append(profile.MasterTerminalId == Me.EntityId ? "ACTIVE HOST\n" : "CO-OP LINKED\n");
        
        // Check if this specific farm group has an active assembler mapped
        bool hasAssembler = groupAssemblers.ContainsKey(groupID) && groupAssemblers[groupID].Count > 0;
        if (!hasAssembler) {
            _textBuffer.Append("!!! WARNING: SEED ASSEMBLER OFFLINE !!!\n");
        } else {
            _textBuffer.Append("SEED ASSEMBLER: Online (Active: ").Append(groupAssemblers[groupID].Count).Append(")\n");
        }

        _textBuffer.Append("-----------------------------------\n");

        string[] crops = { "Fruit", "Grain", "Veg", "Mush" };
        foreach (var crop in crops) {
            if (!profile.EnabledCrops[crop]) {
                _textBuffer.Append(crop).Append(" LINE: [DISABLED]\n");
                continue;
            }

            int seedStock = GetGroupSeedCount(groupID, crop);
            int seedTarget = profile.TargetSeeds[crop];
            int foodStock = GetGroupFoodCount(groupID, crop);
            int foodMax = profile.MaxFoodStock[crop];

            // Render compact capacity readouts (no blank spacer lines between crops)
            _textBuffer.Append(crop).Append(" Seeds: ").Append(seedStock).Append(" / ").Append(seedTarget).Append("\n");
            if (TRACK_HARVESTED_FOOD) {
                _textBuffer.Append(crop).Append(" Stock: ").Append(foodStock).Append(" / Max: ").Append(foodMax).Append("\n");
            }
        }
        _textBuffer.Append("\n");


        // 3. Optional Environmental System Readouts
        if (TRACK_IRRIGATION_ICE) {
            int iceCount = GetGroupIceCount(groupID);
            _textBuffer.Append("Irrigation Ice: ").Append(iceCount).Append(" / Min: ").Append(MIN_IRRIGATION_ICE).Append("\n");
            if (iceCount < MIN_IRRIGATION_ICE) {
                _textBuffer.Append("!!! SYSTEM ALARM: ICE INVENTORY CRITICAL !!!\n");
            }
        }
		if (iceGroups.ContainsKey(groupID)) {
			for (int k = 0; k < iceGroups[groupID].Count; k++) {
				var irrBlock = iceGroups[groupID][k] as IMyFunctionalBlock;
				if (irrBlock != null && !irrBlock.Enabled) {
					irrBlock.Enabled = true;
					LogActivity($"WATCHDOG: Re-enabled [{irrBlock.CustomName}]");
				}
			}
		}

        string finishedTelemetryFrame = _textBuffer.ToString();

        // 4. Push frame to physical surfaces using lightweight type checks
        for (int i = 0; i < lcdList.Count; i++) {
            var block = lcdList[i];
            if (block == null || !block.IsFunctional) continue;

            var panel = block as IMyTextPanel;
            if (panel != null) {
                panel.ContentType = VRage.Game.GUI.TextPanel.ContentType.TEXT_AND_IMAGE;
                panel.WriteText(finishedTelemetryFrame);
                continue;
            }

            var provider = block as IMyTextSurfaceProvider;
            if (provider != null && provider.SurfaceCount > 0) {
                var surface = provider.GetSurface(0);
                surface.ContentType = VRage.Game.GUI.TextPanel.ContentType.TEXT_AND_IMAGE;
                surface.WriteText(finishedTelemetryFrame);
            }
        }
    }
} //End UpdateNetworkDisplayPanels


    // =========================================================================
// --- SECTION 7.0: PART 1 - CORE DICTIONARY NETWORKS ---
// =========================================================================
private Dictionary<string, FarmGroupProfile> groupProfiles = new Dictionary<string, FarmGroupProfile>(StringComparer.OrdinalIgnoreCase);
private Dictionary<string, List<IMyTerminalBlock>> storageGroups = new Dictionary<string, List<IMyTerminalBlock>>(StringComparer.OrdinalIgnoreCase);
private Dictionary<string, List<IMyTerminalBlock>> foodGroups = new Dictionary<string, List<IMyTerminalBlock>>(StringComparer.OrdinalIgnoreCase);
private Dictionary<string, List<IMyTerminalBlock>> iceGroups = new Dictionary<string, List<IMyTerminalBlock>>(StringComparer.OrdinalIgnoreCase);
private Dictionary<string, List<IMyTerminalBlock>> displayGroups = new Dictionary<string, List<IMyTerminalBlock>>(StringComparer.OrdinalIgnoreCase);
private Dictionary<string, List<IMyTerminalBlock>> farmGroups = new Dictionary<string, List<IMyTerminalBlock>>(StringComparer.OrdinalIgnoreCase);

void ClearGlobalNetworkMeters() {
	groupProfiles.Clear();
    storageGroups.Clear();
    foodGroups.Clear();
    iceGroups.Clear();
    displayGroups.Clear();
	farmGroups.Clear();
	dlisSeedVaults.Clear();
}

void RouteBlockToNetworkGroup(string groupID, string role, IMyTerminalBlock block) {
    if (block == null) return;

    // Direct Mod Intercept: Catch the Auto Harvest & Farm mod containers by name
    string blockName = block.CustomName;
    if (blockName.IndexOf("[FARM-IN]", StringComparison.OrdinalIgnoreCase) >= 0) {
        if (string.IsNullOrEmpty(groupID)) groupID = defaultGroupId;
        if (!storageGroups.ContainsKey(groupID)) storageGroups[groupID] = new List<IMyTerminalBlock>();
        storageGroups[groupID].Add(block);
        return; 
    }
    if (blockName.IndexOf("[FARM-OUT]", StringComparison.OrdinalIgnoreCase) >= 0) {
        if (string.IsNullOrEmpty(groupID)) groupID = defaultGroupId;
        if (!foodGroups.ContainsKey(groupID)) foodGroups[groupID] = new List<IMyTerminalBlock>();
        foodGroups[groupID].Add(block);
        return;
    }

    // Standard Fallback: Process via the CustomData roles parsed from your grid scan
    if (string.IsNullOrEmpty(groupID)) return;
    
    if (role.Equals("assembler", StringComparison.OrdinalIgnoreCase) && block is IMyAssembler) {
        if (!groupAssemblers.ContainsKey(groupID)) groupAssemblers[groupID] = new List<IMyAssembler>();
        groupAssemblers[groupID].Add(block as IMyAssembler);
    }
    else if (role.Equals("storage", StringComparison.OrdinalIgnoreCase) ||  //'storage' is legacy tag from older versions, keep it for compatiblity 
         role.Equals("seedstorage", StringComparison.OrdinalIgnoreCase)) { // This will be our tag moving forward however.
    if (!storageGroups.ContainsKey(groupID)) storageGroups[groupID] = new List<IMyTerminalBlock>();
    storageGroups[groupID].Add(block);
}
    else if (role.Equals("foodstorage", StringComparison.OrdinalIgnoreCase)) {
        if (!foodGroups.ContainsKey(groupID)) foodGroups[groupID] = new List<IMyTerminalBlock>();
        foodGroups[groupID].Add(block);
    }
    else if (role.Equals("irrigation", StringComparison.OrdinalIgnoreCase)) {
        if (!iceGroups.ContainsKey(groupID)) iceGroups[groupID] = new List<IMyTerminalBlock>();
        iceGroups[groupID].Add(block);
    }
    else if (role.Equals("ghdisplay", StringComparison.OrdinalIgnoreCase)) {
        if (!displayGroups.ContainsKey(groupID)) displayGroups[groupID] = new List<IMyTerminalBlock>();
        displayGroups[groupID].Add(block);
    }
    else if (role.Equals("farm", StringComparison.OrdinalIgnoreCase)) {
    if (string.IsNullOrEmpty(groupID)) groupID = defaultGroupId;
    if (!farmGroups.ContainsKey(groupID)) farmGroups[groupID] = new List<IMyTerminalBlock>();
    farmGroups[groupID].Add(block);
	}
} // <-- Closes RouteBlockToNetworkGroup cleanly
// =========================================================================
// --- SECTION 7.0: PART 2 - ITEM COUNTER FUNCTIONS ---

// UNIVERSAL READER: Counts any item style across any grouped list of blocks with zero heap allocations
int CountItemsInGroupCache(List<IMyTerminalBlock> blocks, string itemKeyword, bool excludeSeeds) {
    int count = 0;
    for (int b = 0; b < blocks.Count; b++) {
        if (blocks[b] == null || !blocks[b].HasInventory) continue;
        var inv = blocks[b].GetInventory(0);
        if (inv == null) continue;
        _inventoryBuffer.Clear();
        inv.GetItems(_inventoryBuffer);
        for (int i = 0; i < _inventoryBuffer.Count; i++) {
            string subStr = _inventoryBuffer[i].Type.SubtypeId.ToString();
            string typeStr = _inventoryBuffer[i].Type.TypeId.ToString();
            // FIXED: Check both the type string and subtype string to accurately identify modded seed items
            bool isSeed = typeStr.IndexOf("seed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         subStr.IndexOf("seed", StringComparison.OrdinalIgnoreCase) >= 0 || 
                         subStr.IndexOf("spore", StringComparison.OrdinalIgnoreCase) >= 0;
            if (excludeSeeds && isSeed) continue;
            if (subStr.IndexOf(itemKeyword, StringComparison.OrdinalIgnoreCase) >= 0) {
                count += (int)_inventoryBuffer[i].Amount;
            }
        }
    }
    return count;
}

int GetGroupSeedCount(string groupID, string cropType) {
    if (!storageGroups.ContainsKey(groupID)) return 0;
    
    string itemKeyword = cropType;
    if (cropType.Equals("Fruit", StringComparison.OrdinalIgnoreCase)) itemKeyword = "Fruit";
    else if (cropType.Equals("Grain", StringComparison.OrdinalIgnoreCase)) itemKeyword = "Grain";
    else if (cropType.Equals("Veg", StringComparison.OrdinalIgnoreCase)) itemKeyword = "Vegetable";
    else if (cropType.Equals("Mush", StringComparison.OrdinalIgnoreCase)) itemKeyword = "Mushroom";
    
    return CountItemsInGroupCache(storageGroups[groupID], itemKeyword, excludeSeeds: false);
}

// UNIVERSAL ROUTER: Pumps items cleanly from a single source inventory out into a cache of target bins
void RouteInventoryToDestination(IMyInventory sourceInv, List<IMyTerminalBlock> destinationBlocks, string itemKeyword) {
    if (sourceInv == null || sourceInv.CurrentVolume == 0 || destinationBlocks == null || destinationBlocks.Count == 0) return;
    
    _inventoryBuffer.Clear();
    sourceInv.GetItems(_inventoryBuffer);
    
    for (int i = 0; i < _inventoryBuffer.Count; i++) {
        var item = _inventoryBuffer[i];
        string subStr = item.Type.SubtypeId.ToString();
        
        if (subStr.IndexOf(itemKeyword, StringComparison.OrdinalIgnoreCase) < 0) continue;
        
        for (int b = 0; b < destinationBlocks.Count; b++) {
            var targetBin = destinationBlocks[b];
            if (targetBin == null || !targetBin.HasInventory) continue;
            
            var destInv = targetBin.GetInventory(0);
            if (destInv == null || destInv.IsFull) continue;
            
            sourceInv.TransferItemTo(destInv, item, item.Amount);
            LogActivity($"LOGISTICS: Moved {item.Amount} x {subStr} to Storage.");
            break;
        }
    }
}


//Inventory scan and log with zero heap allocations
int GetGroupFoodCount(string groupID, string cropType) {
    if (!foodGroups.ContainsKey(groupID)) return 0;
    int count = 0;
    var blocks = foodGroups[groupID];
    
    // Outer core blocks loop
    for (int b = 0; b < blocks.Count; b++) {
        if (blocks[b] == null) continue;
        var inv = blocks[b].GetInventory(0);
        if (inv == null) continue;
        
        _inventoryBuffer.Clear();
        inv.GetItems(_inventoryBuffer);
        
        // Inner item filter layer
        for (int i = 0; i < _inventoryBuffer.Count; i++) {
            string subStr = _inventoryBuffer[i].Type.SubtypeId.ToString();
            
            // Check if item contains planting modifiers to instantly skip them
            if (subStr.IndexOf("seed", StringComparison.OrdinalIgnoreCase) >= 0 || 
                subStr.IndexOf("spore", StringComparison.OrdinalIgnoreCase) >= 0) {
                continue;
            }

            // Clean, non-allocating comparison with the base target crop type
            if (subStr.IndexOf(cropType, StringComparison.OrdinalIgnoreCase) >= 0) {
                count += (int)_inventoryBuffer[i].Amount;
            }
        }
    } // Closes the container loop
    return count;
} // Closes the method wrapper

// Name Tag Extractor! Optimized for Auto Harvest & Farm compatibility.
private string ExtractGroupTagFromBlock(string blockName) {
    int startIdx = blockName.IndexOf("[");
    int endIdx = blockName.IndexOf("]");
    
    if (startIdx >= 0 && endIdx > startIdx + 1) {
        string tag = blockName.Substring(startIdx + 1, endIdx - startIdx - 1);
        
        // If the tag matches the mod's functional labels, return them directly
        if (tag.Equals("FARM-IN", StringComparison.OrdinalIgnoreCase)) return "FARM-IN";
        if (tag.Equals("FARM-OUT", StringComparison.OrdinalIgnoreCase)) return "FARM-OUT";
        
        return tag; 
    }
    return "";
}
private IMyInventory GetGroupFoodInventory(string groupID, string cropType) {
    if (!foodGroups.ContainsKey(groupID) || foodGroups[groupID].Count == 0) return null;
    for (int i = 0; i < foodGroups[groupID].Count; i++) {
        if (foodGroups[groupID][i] != null && foodGroups[groupID][i].HasInventory) {
            var inv = foodGroups[groupID][i].GetInventory(0);
            if (inv != null && !inv.IsFull) return inv;
        }
    }
    return null;
}

private void MoveFoodBetweenInventories(IMyInventory sourceInv, IMyInventory targetInv, string cropType, int amount) {
    if (sourceInv == null || targetInv == null || amount <= 0) return;
    List<MyInventoryItem> items = new List<MyInventoryItem>();
    sourceInv.GetItems(items);
    for (int i = 0; i < items.Count; i++) {
        if (items[i].Type.SubtypeId.ToString().ToLower().Contains(cropType.ToLower())) {
            sourceInv.TransferItemTo(targetInv, items[i], (VRage.MyFixedPoint)amount);
            break;
        }
    }
}

private void QueueGroupSeedBlueprint(IMyAssembler assembler, string cropType) {
    if (assembler == null) return;
    string exactSubtype = "";
    if (cropType.Equals("Fruit", StringComparison.OrdinalIgnoreCase)) exactSubtype = "Position0010_Seeds_Fruit";
    else if (cropType.Equals("Grain", StringComparison.OrdinalIgnoreCase)) exactSubtype = "Position0020_Seeds_Grain";
    else if (cropType.Equals("Veg", StringComparison.OrdinalIgnoreCase)) exactSubtype = "Position0030_Seeds_Vegetables";
    else if (cropType.Equals("Mush", StringComparison.OrdinalIgnoreCase)) exactSubtype = "Position0040_Spores_Mushrooms";
    
var blueprintId = MyDefinitionId.Parse($"MyObjectBuilder_BlueprintDefinition/{exactSubtype}");

    try { assembler.AddQueueItem(blueprintId, (VRage.MyFixedPoint)5); } catch { }
}

// Irrigation Ice inventory scanner with zero heap allocations
int GetGroupIceCount(string groupID) {
    if (!iceGroups.ContainsKey(groupID)) return 0;
    int count = 0;
    var blocks = iceGroups[groupID];
    
    for (int b = 0; b < blocks.Count; b++) {
        if (blocks[b] == null) continue;
        var inv = blocks[b].GetInventory(0);
        if (inv == null) continue;
        
        _inventoryBuffer.Clear();
        inv.GetItems(_inventoryBuffer);
        
        for (int i = 0; i < _inventoryBuffer.Count; i++) {
            // Direct comparison without allocations by checking the SubtypeId directly via IndexOf
            if (_inventoryBuffer[i].Type.SubtypeId.ToString().IndexOf("Ice", StringComparison.OrdinalIgnoreCase) >= 0) {
                count += (int)_inventoryBuffer[i].Amount;
            }
        }
    }
    return count;
}

List<IMyTerminalBlock> GetGroupDisplayBlocks(string groupID) {
    return displayGroups.ContainsKey(groupID) ? displayGroups[groupID] : new List<IMyTerminalBlock>();
}

private void StartBackgroundRescan() {
    _gridScratchpad.Clear();
    GridTerminalSystem.GetBlocks(_gridScratchpad);
    int currentCount = _gridScratchpad.Count;

    // If block count is unchanged and this isn't a forced Fast Boot / refresh,
    // skip the many-block slicing loop and jump straight to farm management!
    if (!_isFastBootScan && currentCount == _lastKnownBlockCount && _allBlocksCache.Count > 0) {
        _isScanning = true;
        _scanIndex = _allBlocksCache.Count;
        _wrapUpStage = 1;
        return;
    }

    // Otherwise, clear old lists and do a full sliced scan
    ClearGlobalNetworkMeters();
    groupAssemblers.Clear();

    _isScanning = true;
    _scanIndex = 0;
    _wrapUpStage = 0;
    _lastKnownBlockCount = currentCount;

    _allBlocksCache.Clear();
    _allBlocksCache.AddRange(_gridScratchpad);
} // <-- Closes StartBackgroundRescan


// The Crop Rotation Logic
private void PaceCropRotation(string groupID, FarmGroupProfile profile) {
    if (!farmGroups.ContainsKey(groupID) || farmGroups[groupID].Count == 0) return;

    var plots = farmGroups[groupID];

    // --- FAIR SHARE CEILING CALCULATIONS (SERVER-OPTIMIZED) ---
    int totalPlots = plots.Count;
    int enabledCropCount = 0;
    
    // Count how many crop types are actually turned on in the config profile
    if (profile.EnabledCrops.ContainsKey("Fruit") && profile.EnabledCrops["Fruit"]) enabledCropCount++;
    if (profile.EnabledCrops.ContainsKey("Grain") && profile.EnabledCrops["Grain"]) enabledCropCount++;
    if (profile.EnabledCrops.ContainsKey("Veg") && profile.EnabledCrops["Veg"]) enabledCropCount++;
    if (profile.EnabledCrops.ContainsKey("Mush") && profile.EnabledCrops["Mush"]) enabledCropCount++;
    
    // Fallback block safeguard to prevent any division-by-zero crashes
    if (enabledCropCount <= 0) enabledCropCount = 1;
    
    // Simple integer division ceiling: e.g., 8 plots / 4 crops = 2 plots max each
    int maxPlotsPerCrop = totalPlots / enabledCropCount;
    if (totalPlots % enabledCropCount != 0) maxPlotsPerCrop++; // Handle remainder rounding safely (e.g., 9 plots / 4 = 3 plots max)

    // Tally how many plots are currently physically assigned to each crop right now
    int currentFruitPlots = 0; int currentGrainPlots = 0; int currentVegPlots = 0; int currentMushPlots = 0;
    for (int idx = 0; idx < plots.Count; idx++) {
        if (plots[idx] == null) continue;
        string assignedType = ExtractCropTypeFromPlotName(plots[idx]);
        if (assignedType.Equals("Fruit", StringComparison.OrdinalIgnoreCase)) currentFruitPlots++;
        else if (assignedType.Equals("Grain", StringComparison.OrdinalIgnoreCase)) currentGrainPlots++;
        else if (assignedType.Equals("Veg", StringComparison.OrdinalIgnoreCase)) currentVegPlots++;
        else if (assignedType.Equals("Mush", StringComparison.OrdinalIgnoreCase)) currentMushPlots++;
    }

    // Gather what line currently has the highest demand
    string highDemandCrop = CalculateHighestPriorityCrop(groupID, profile);

    // --- CRITICAL BALANCING OVERRIDE ---
    // Only cap a crop to a 1/N share if MULTIPLE crops are currently in deficit!
    // If only ONE crop needs stock, let it claim as many [Empty] plots as it wants.
    int starvingCropCount = 0;
    if (profile.EnabledCrops.ContainsKey("Fruit") && profile.EnabledCrops["Fruit"] &&
        GetGroupFoodCount(groupID, "Fruit") < (profile.MaxFoodStock.ContainsKey("Fruit") ? profile.MaxFoodStock["Fruit"] : 0)) starvingCropCount++;
    if (profile.EnabledCrops.ContainsKey("Grain") && profile.EnabledCrops["Grain"] &&
        GetGroupFoodCount(groupID, "Grain") < (profile.MaxFoodStock.ContainsKey("Grain") ? profile.MaxFoodStock["Grain"] : 0)) starvingCropCount++;
    if (profile.EnabledCrops.ContainsKey("Veg") && profile.EnabledCrops["Veg"] &&
        GetGroupFoodCount(groupID, "Veg") < (profile.MaxFoodStock.ContainsKey("Veg") ? profile.MaxFoodStock["Veg"] : 0)) starvingCropCount++;
    if (profile.EnabledCrops.ContainsKey("Mush") && profile.EnabledCrops["Mush"] &&
        GetGroupFoodCount(groupID, "Mush") < (profile.MaxFoodStock.ContainsKey("Mush") ? profile.MaxFoodStock["Mush"] : 0)) starvingCropCount++;

    if (highDemandCrop != null && starvingCropCount > 1) {
        int dynamicShare = totalPlots / starvingCropCount;
        if (totalPlots % starvingCropCount != 0) dynamicShare++;

        bool cropIsOverCap = false;
        if (highDemandCrop.Equals("Fruit", StringComparison.OrdinalIgnoreCase) && currentFruitPlots >= dynamicShare) cropIsOverCap = true;
        else if (highDemandCrop.Equals("Grain", StringComparison.OrdinalIgnoreCase) && currentGrainPlots >= dynamicShare) cropIsOverCap = true;
        else if (highDemandCrop.Equals("Veg", StringComparison.OrdinalIgnoreCase) && currentVegPlots >= dynamicShare) cropIsOverCap = true;
        else if (highDemandCrop.Equals("Mush", StringComparison.OrdinalIgnoreCase) && currentMushPlots >= dynamicShare) cropIsOverCap = true;

        if (cropIsOverCap) {
            highDemandCrop = null; // Forces system to process Phase 2 / Standby safe modes safely
        }
    }

    // --- PHASE 1: IF DEMAND EXISTS, FIND AN EMPTY OR SURPLUS PLOT TO FILL IT ---
    if (highDemandCrop != null) {
        // Step A: First pass - Look for an absolutely [Empty] plot to put to work instantly
        for (int idx = 0; idx < plots.Count; idx++) {
            var plot = plots[idx];
            if (plot == null || !plot.IsFunctional) continue;

            string currentCrop = ExtractCropTypeFromPlotName(plot);
            if (currentCrop.Equals("Empty", StringComparison.OrdinalIgnoreCase)) {
                ApplyCropTagToBlock(plot, highDemandCrop);
                LogActivity($"INITIALIZATION: Assigned idle plot to high demand crop: [{highDemandCrop}]");
                return; // One plot adjustment per frame loop to keep simulation ticks light
            }
        }

        // Step B: Second pass - If no empty plots, hot-swap a plot whose quota is completely full
        for (int idx = 0; idx < plots.Count; idx++) {
            var plot = plots[idx];
            if (plot == null || !plot.IsFunctional) continue;

            string currentCrop = ExtractCropTypeFromPlotName(plot);
            if (currentCrop.Equals(highDemandCrop, StringComparison.OrdinalIgnoreCase) || currentCrop.Equals("Empty", StringComparison.OrdinalIgnoreCase)) continue;

            int currentStock = GetGroupFoodCount(groupID, currentCrop);
            int maxAllowed = profile.MaxFoodStock.ContainsKey(currentCrop) ? profile.MaxFoodStock[currentCrop] : 0;

            if (currentStock >= maxAllowed) {
                ApplyCropTagToBlock(plot, highDemandCrop);
                LogActivity($"ROTATION: Swapped surplus [{currentCrop}] plot over to meet demand: [{highDemandCrop}]");
                return; 
            }
        }
    }

    // --- PHASE 2: IF QUOTAS ARE SHUT DOWN, COOL OFF OVERPRODUCING PLOTS ---
    else {
        // If the entire network has achieved maximum quota targets, park any remaining active plots into [Empty]
        for (int idx = 0; idx < plots.Count; idx++) {
            var plot = plots[idx];
            if (plot == null || !plot.IsFunctional) continue;

            string currentCrop = ExtractCropTypeFromPlotName(plot);
            if (currentCrop.Equals("Empty", StringComparison.OrdinalIgnoreCase)) continue;

            int currentStock = GetGroupFoodCount(groupID, currentCrop);
            int maxAllowed = profile.MaxFoodStock.ContainsKey(currentCrop) ? profile.MaxFoodStock[currentCrop] : 0;

            if (currentStock >= maxAllowed) {
                ApplyCropTagToBlock(plot, "Empty");
                LogActivity($"STANDBY: Quotas completely filled. Parking plot into [Empty] safe mode.");
                return;
            }
        }
    }
}

// Global String Injection Helper to safely mutate terminal names without breaking string structures
private void ApplyCropTagToBlock(IMyTerminalBlock block, string newTag) {
    string oldName = block.CustomName;
    int openBracket = oldName.IndexOf('[');
    int closeBracket = oldName.IndexOf(']');
    
    // Translate internal keys ("Veg", "Mush", etc.) to what the mod expects
    string modCompliantTag = newTag;
    if (newTag.Equals("Fruit", StringComparison.OrdinalIgnoreCase)) modCompliantTag = "FRUIT";
    else if (newTag.Equals("Grain", StringComparison.OrdinalIgnoreCase)) modCompliantTag = "GRAIN";
    else if (newTag.Equals("Veg", StringComparison.OrdinalIgnoreCase)) modCompliantTag = "VEGETABLE";
    else if (newTag.Equals("Mush", StringComparison.OrdinalIgnoreCase)) modCompliantTag = "MUSHROOM";
    else if (newTag.Equals("Empty", StringComparison.OrdinalIgnoreCase)) modCompliantTag = "EMPTY";

    if (openBracket >= 0 && closeBracket > openBracket) {
        string baseName = oldName.Substring(0, openBracket).Trim();
        string restOfName = (closeBracket + 1 < oldName.Length) ? oldName.Substring(closeBracket + 1) : "";
        block.CustomName = $"{baseName} [{modCompliantTag}]{restOfName}";
    } else {
        block.CustomName = $"{oldName.Trim()} [{modCompliantTag}]";
    }
}
