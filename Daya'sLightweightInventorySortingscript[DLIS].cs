const string SCRIPT_VERSION = "v1.5.0"; /* Priority Tiers, Local Isolation & Stage-Machine Engine
 --- Daya's Lightweight Inventory Sorter (DLIS) ---

=== QUICK SETUP ===
1. Load this script into a Programmable Block. It will automatically add [DLIS] to its name.
2. Cooperative Mode: If multiple grids dock together running DLIS, they automatically detect each other and let only one run at a time.
   - Add "LocalGridOnly = true" to a PB's Custom Data to keep that ship's DLIS running independently when docked.
3. Execution Cycle: Runs automatically roughly every 16 seconds (dynamically paces across burst slices on mega-grids).

=== CARGO VAULT TAGS ===
Add tags to any Cargo Container's name (case-insensitive, brackets required). 
Supports multiple tags on one container without commas: e.g. "Large Cargo [Ingot][Ore]"

[Component] / [Components] - Grid parts and construction components
[Ore] / [Ores]             - Raw mined ores
[Ingot] / [Ingots]         - Refined metals
[Ice]                      - Ice (falls back to [Ore] if no [Ice] box exists)
[Gravel]                   - Stone gravel (falls back to [Ingot] if no [Gravel] box exists)
[Food]                     - Consumable rations
[Seed] / [Seeds]           - Hydroponic farm seeds and spores
[Medical] / [Med]          - Medkits and medical consumables
[Ammo]                     - Ammunition magazines and shells (falls back to [Equipment] if no [Ammo] box exists)
[Equipment] / [Tools] / [Weapons] - Hand tools, weapons, ammo, and bottles
[Overflow]                 - Fallback storage when primary vaults are full (auto-drains when space opens)

--- Priority Tiers & Construct Isolation ---
[Tag:N]  - Optional numeric priority (e.g. [Ore:1], [Ingot:2], [Overflow:1]; untagged defaults to 0).
           Fills lowest number first (0 -> 1 -> 2) and automatically drains upward when space opens.
[Local]  - Add to any container's name to prevent DLIS from moving its items across docked connectors.

Note: Boxes with Custom Data or foreign [Tags] (e.g. [PAM]) are skipped by general sorting.
      Explicit [DLISFetch] / [DLISPurge] commands still work on them unless !manual is present.

=== VEHICLE & SAFETY TAGS ===
Auto-Sweep - Untagged Connectors, Cockpits, and Cryo Rooms automatically empty into your vaults
             unless [DLISFetch], Custom Data, foreign [Tags], or !manual is present.
!manual    - Put anywhere in a block's name (no brackets) to make DLIS completely ignore that block.

=== LCD STATUS & SHORTAGE DISPLAYS ===
1. Add [DLISLCD] to any LCD Panel's name.
2. List vault tags to monitor in the LCD's Custom Data, one per line (e.g. [Component], [Ore], [Ingot], [Ice], [Overflow]).
3. Automatically displays stalled Assembler shortages, [DLISTargets] ingot deficits, and [Overflow] full warnings.

=== FETCH & PURGE SYSTEM (Custom Data) ===
Put these headers in any Cargo Container or Refinery's Custom Data (spaces around "=" supported):

[DLISFetch]
Steel Plate = 500
Iron Ingot = 1000
LocalOnly = true      (Optional: only pull stock from the same ship/construct)
IdleOverflow = true   (Optional on Refineries: only act as overflow when all priority ores are empty)

[DLISPurge]
- With [DLISFetch]: Clears unrequested items not listed in [DLISFetch].
- Standalone: Inventory cap—keeps listed items (e.g. "Gravel = 500") up to limit, clears the rest.
  
=== MACHINE AUTO-STOP ([DLISStop]) ===
Put [DLISStop] in any machine's Custom Data (e.g. Drills, Sifters, Refineries)
to automatically turn it off when stock hits a limit and resume when drained.

[DLISStop]
IceFillPct = 90       (Supports any vault tag: OreFillPct, IngotFillPct, GravelFillPct, etc.)
Iron Ingot = 50000    (Also supports exact ore or ingot amounts)
ResumePct = 85        (Optional: % of cap to drain down to before restarting, default 90)

=== SMART PRODUCTION & PB COMMANDS ===
- Refineries/Assemblers auto-empty outputs and prioritize basic/power ores if ingots drop below TARGET_MINIMUM_INGOTS.
- PB Arguments: "scan" (builds [DLISModBlueprints] template in PB Custom Data) | "clear" / "reset" (wipes shortage memory).
- Add [DLISTargets] (e.g. Iron = 5000) to PB Custom Data to track global ingot deficits on [DLISLCD].
(See Steam Workshop Discussions for full setup guides and item dictionary)


=== USER CONFIGURATION ===
 --- Stockpile Targets ---
The script monitors your refined metal reserves. 
If ANY of these baseline ingot levels drop below this target, it prioritizes basic ores (Stone, Iron, etc.) 
to restore your primary manufacturing supplies.   
 -- Refinery Throttling Targets --  */
 
int TARGET_MINIMUM_INGOTS = 5000; 
float REFINERY_VOLUME_TARGET_CAP = 0.20f;
// Percentages are done with this logic (0.20 = 20%).
float ORE_VOLUME_SCALE_FACTOR = 1.0f; //mod compatibility, leave at 1.0f for vanilla, or 1000f if you mod needs that.

// --- Processing Priority Orders ---
// Top of the list handles first. You can safely reorder these strings, just don't miss the punctuations!
List<string> NORMAL_ORE_PRIORITY = new List<string> { 
    "Uranium", "Platinum", "Gold", "Silver", "Magnesium", "Cobalt", "Nickel", "Silicon", "Iron", "Stone" 
};

List<string> LOW_STOCK_ORE_PRIORITY = new List<string> { 
    "Stone", "Iron", "Silicon", "Nickel", "Uranium", "Platinum", "Gold", "Silver", "Magnesium", "Cobalt" 
};
int MAX_INSTRUCTIONS_PER_CYCLE = 35000; // Soft ceiling out of SE's 50,000 hard limit
int MIN_COOLDOWN_TICKS = 2; // Minimum Update100 (~1.67s) rest ticks after a full pass finishes
bool SHOW_DIAGNOSTICS = false; // Set to true to display per-section instruction breakdown in PB terminal

// ==========================================
//       END OF USER CONFIGURATION SPACE
// ==========================================
int cycleCounter = 0;
int _sweepStage = 0;       // 0: Discovery/Dump, 1: Production/Refineries, 2: Fetch/Cargo Sweep, 3: LCD/Stop/Cooldown
int _sweepCursor = 0;
int _fetchCursor = 0;
int _burstSliceCount = 0;
int _lastActiveSorterCount = 0;
// 0. setup Cached data instead of scan every time
	List<CachedCargo> _cachedCargoContainers = new List<CachedCargo>();
	List<IMyTerminalBlock> _cachedFetchTargets = new List<IMyTerminalBlock>();
	List<IMyFunctionalBlock> _cachedStopMachines = new List<IMyFunctionalBlock>();
	List<IMyTextPanel> _cachedLcdPanels = new List<IMyTextPanel>();
	List<IMyAssembler> _cachedAssemblers = new List<IMyAssembler>();
	List<IMyTerminalBlock> _cachedDumpBlocks = new List<IMyTerminalBlock>();
	List<IMyRefinery> _allRefineries = new List<IMyRefinery>();												   
	int _cooldownRemaining = 0;
	System.Text.StringBuilder _sweepLog = new System.Text.StringBuilder();
	bool _overflowFullAlert = false;
	bool _isCacheDirty = true;
	List<MyInventoryItem> _itemBuffer = new List<MyInventoryItem>();
	List<MyInventoryItem> _fetchDestBuffer = new List<MyInventoryItem>();

	readonly string[] _assemblerCleanupTags = new[] { "[Component]", "[Ingot]", "[Ore]", "[Seed]", "[Food]" };
	readonly string[] _refineryCleanupTags = new[] { "[Ingot]", "Ingots" };
	readonly string[] _tagsFood      = new[] { "[food]" };
	readonly string[] _tagsSeed      = new[] { "[seed]", "[seeds]" };
	readonly string[] _tagsComponent = new[] { "[component]", "[components]" };
	readonly string[] _tagsOre       = new[] { "[ore]", "[ores]" };
	readonly string[] _tagsIngot     = new[] { "[ingot]", "[ingots]" };
	readonly string[] _tagsMedical   = new[] { "[medical]", "[med]" };
	readonly string[] _tagsEquipment = new[] { "[equipment]", "[tools]", "[weapons]" };
	readonly string[] _tagsAmmo      = new[] { "[ammo]" };
	readonly string[] _tagsGravel    = new[] { "[gravel]" };
	readonly string[] _tagsIce       = new[] { "[ice]" };

	bool _hasGravelVault = false;
	bool _hasIceVault = false;
	bool _hasAmmoVault = false;
	readonly List<string> _powerShortageOrePriority = new List<string> {
		"Uranium", "Silver", "Platinum", "Gold", "Magnesium", "Cobalt", "Nickel", "Silicon", "Iron", "Stone"
	};
	long _lastCargoIdChecksum = 0;
	List<MyProductionItem> _asmQueueBuffer = new List<MyProductionItem>();
	Dictionary<string, double> _productionShortfalls = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
	Dictionary<string, double> _actualIngotCounts = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
	Dictionary<string, double> _actualOreCounts = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
	Dictionary<string, Dictionary<string, double>> _modBlueprintCosts = new Dictionary<string, Dictionary<string, double>>(StringComparer.OrdinalIgnoreCase);
	bool _isModRegistryLoaded = false; // Ensures we only read the Custom Data box ONCE per compilation
// 0.1 Tracking counters
	Dictionary<string, VolumeTracker> tagStats = new Dictionary<string, VolumeTracker>(StringComparer.OrdinalIgnoreCase) {
		{ "[Component]", new VolumeTracker() },
		{ "[Ore]", new VolumeTracker() },
		{ "[Ingot]", new VolumeTracker() },
		{ "[Food]", new VolumeTracker() },
		{ "[Seed]", new VolumeTracker() },
		{ "[Medical]", new VolumeTracker() },
		{ "[Equipment]", new VolumeTracker() },
		{ "[Ammo]", new VolumeTracker() },
		{ "[Overflow]", new VolumeTracker() },
		{ "[Gravel]", new VolumeTracker() },
		{ "[Ice]", new VolumeTracker() } 
	};
// 1. Update Frequency and Name Badge
public Program() {
    Runtime.UpdateFrequency = UpdateFrequency.Update100; //do not edit this
	//Self Name Badging
	var pbScreen = Me.GetSurface(0);
    if (pbScreen != null) {
        pbScreen.ContentType = ContentType.TEXT_AND_IMAGE;
        pbScreen.Font = "Monospace";
        pbScreen.FontSize = 1.4f;
        pbScreen.Alignment = TextAlignment.CENTER;
        pbScreen.WriteText($"\nDLIS {SCRIPT_VERSION}\nACTIVE", false);
    }
}

// 2. Main execution entry point
public void Main(string argument, UpdateType updateSource) {
    // 2.1. Manual terminal reset command
    if (argument.Equals("clear", StringComparison.OrdinalIgnoreCase) || argument.Equals("reset", StringComparison.OrdinalIgnoreCase)) {
        _modBlueprintCosts.Clear();
        _productionShortfalls.Clear();
        _actualIngotCounts.Clear();
        _isModRegistryLoaded = false;
        Echo("MEMORY PURGED: All caches and stage cursors reset.");
        return;
    }
    if (argument.Equals("scan", StringComparison.OrdinalIgnoreCase)) { Storage = "scan"; }
    // 2.2. Auto-clear memory cell if the user wiped Custom Data completely
    if (string.IsNullOrWhiteSpace(Me.CustomData) && _isModRegistryLoaded && _modBlueprintCosts.Count > 0) {
        _modBlueprintCosts.Clear();
        _isModRegistryLoaded = false;
    }
	if (argument.Equals("scan", StringComparison.OrdinalIgnoreCase)) {
        GenerateCustomDataTemplate();
        return; // Immediately stops execution here so it fires in 1 single frame!
    }
// 3. COOPERATIVE CHECK & LIGHTWEIGHT AUTOMATED SELF-NAMING, dont edit this.
if (Me.CustomName.IndexOf("DLIS", StringComparison.OrdinalIgnoreCase) < 0) {
    Me.CustomName += " [DLIS]";
}
// 3.1 DLIS Timer & Minimum Cooldown Guard
if (_sweepStage == 0) {
    if (_cooldownRemaining > 0) {
        _cooldownRemaining--;
        return;
    }
    cycleCounter++;
    if (cycleCounter < 10) return;
    cycleCounter = 0;
}

// 3.2 Cooperative Multi-PB Arbitration
bool localGridOnly = IsLocalGridOnly();
List<IMyProgrammableBlock> activeSorters = new List<IMyProgrammableBlock>();
GridTerminalSystem.GetBlocksOfType(activeSorters, pb =>
    pb.IsFunctional &&
    pb.Enabled && 
    pb.CubeGrid != null &&
    pb.CustomName.IndexOf("DLIS", StringComparison.OrdinalIgnoreCase) >= 0 &&
    (!localGridOnly || pb.IsSameConstructAs(Me)) &&
    (pb.EntityId == Me.EntityId || !HasLocalGridOnlyFlag(pb.CustomData))
);
if (activeSorters.Count != _lastActiveSorterCount) { _isCacheDirty = true; }
_lastActiveSorterCount = activeSorters.Count;

if (activeSorters.Count > 1) {
    activeSorters.Sort((x, y) => x.EntityId.CompareTo(y.EntityId));
    if (activeSorters[0].EntityId != Me.EntityId) {
        _sweepStage = 0;
        _sweepCursor = 0;
        _fetchCursor = 0;
        _burstSliceCount = 0;
        Runtime.UpdateFrequency = UpdateFrequency.Update100;
        Echo("Cooperative Mode: Sleeping.");
        return;
    }
}
int iStart = Runtime.CurrentInstructionCount;

// 3.3 ZERO-ALLOCATION BLOCK DISCOVERY & UNIFIED CACHE CHECKSUM
if (_sweepStage == 0) {
    _allRefineries.Clear();
    _cachedAssemblers.Clear();
    _cachedDumpBlocks.Clear();
    List<IMyCargoContainer> cargoContainers = new List<IMyCargoContainer>();
    long currentChecksum = 0;

    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(null, b => {
        if (b.CubeGrid == null) return false;
        if (localGridOnly && !b.IsSameConstructAs(Me)) return false;
        string name = b.CustomName;
        string cd = b.CustomData;
        bool hasCd = !string.IsNullOrWhiteSpace(cd);
        if (b is IMyCargoContainer) {
            cargoContainers.Add((IMyCargoContainer)b);
            currentChecksum ^= b.EntityId ^ ((long)name.GetHashCode() << 16) ^ (hasCd ? cd.GetHashCode() : 0);
        } else if (b is IMyRefinery) {
            _allRefineries.Add((IMyRefinery)b);
            if (hasCd) currentChecksum ^= b.EntityId ^ cd.GetHashCode();
        } else if (b is IMyAssembler) {
            _cachedAssemblers.Add((IMyAssembler)b);
        } else if (b is IMyTextPanel && name.IndexOf("[DLISLCD]", StringComparison.OrdinalIgnoreCase) >= 0) {
            currentChecksum ^= b.EntityId ^ ((long)name.GetHashCode() << 8) ^ (hasCd ? cd.GetHashCode() : 0);
        } else if (!HasManualTag(name)) {
            bool hasFetchOrPurge = hasCd &&
                (cd.IndexOf("[DLISFetch]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 cd.IndexOf("[DLISPurge]", StringComparison.OrdinalIgnoreCase) >= 0);
            bool hasForeignBrackets = name.IndexOf('[') >= 0 && name.IndexOf(']') > name.IndexOf('[');
            bool isDumpTagged = name.IndexOf("[Dump]", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!hasFetchOrPurge &&
                ((b is IMyShipConnector) ||
                 (b is IMyCockpit && (isDumpTagged || (!hasCd && !hasForeignBrackets))))) {
                _cachedDumpBlocks.Add(b);
            }
        }
        if (hasCd && !HasManualTag(name)) {
            if (cd.IndexOf("[DLISFetch]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                cd.IndexOf("[DLISPurge]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                cd.IndexOf("[DLISStop]", StringComparison.OrdinalIgnoreCase) >= 0) {
                currentChecksum ^= b.EntityId ^ cd.GetHashCode();
            }
        }
        return false;
    });

    if (_isCacheDirty || _cachedCargoContainers.Count != cargoContainers.Count || currentChecksum != _lastCargoIdChecksum) {
        RebuildCargoCache(cargoContainers);
        _lastCargoIdChecksum = currentChecksum;
    }


// 4. Reset LCD content counters (only at the start of a fresh sweep)
    _sweepLog.Clear();
    _overflowFullAlert = false;
    foreach (var stats in tagStats.Values) {
        stats.CurrentVolume = 0f;
        stats.MaxVolume = 0f;
    }


// 5. Vehicle Dump Call

for (int dIdx = 0; dIdx < _cachedDumpBlocks.Count; dIdx++) {
    var dump = _cachedDumpBlocks[dIdx];
    if (dump == null || !dump.IsFunctional || HasManualTag(dump.CustomName)) continue;
    ProcessDumpInventory(dump);
} // END OF 5.

		_sweepStage = 1;
		// If Stage 0 already used heavy instructions (large grid discovery), yield cleanly to Stage 1
		if (Runtime.CurrentInstructionCount >= MAX_INSTRUCTIONS_PER_CYCLE * 0.55f) {
			_burstSliceCount++;
			Runtime.UpdateFrequency = UpdateFrequency.Update10;
			if (SHOW_DIAGNOSTICS) {
				LogLine($"[STAGE 0 -> 1] Discovery+Dump: {Runtime.CurrentInstructionCount - iStart} instr");
			}
			LogLine($"BURST Stage 0 [Discovery] — Pacing heavy grid ({Runtime.CurrentInstructionCount}/{Runtime.MaxInstructionCount} instr).");
			return;
		}
	}
// 6.0 Industrial Blocks handling							 
	if (_sweepStage == 1) {
		int iStage1Start = Runtime.CurrentInstructionCount;
// 6.1 Assembler Output Cleanout & Idle Check
		for (int a = 0; a < _cachedAssemblers.Count; a++) {
			var assembler = _cachedAssemblers[a];
			if (assembler == null || !assembler.IsFunctional || HasManualTag(assembler.CustomName) || !string.IsNullOrWhiteSpace(assembler.CustomData)) continue;
			bool isQueueEmpty = assembler.IsQueueEmpty;
			bool isProducing = assembler.IsProducing;
			for (int invIdx = 0; invIdx < assembler.InventoryCount; invIdx++) {
				IMyInventory asmInv = assembler.GetInventory(invIdx);
				if (asmInv == null || asmInv.CurrentVolume == 0) continue;
				float fillRatio = (float)asmInv.CurrentVolume / (float)asmInv.MaxVolume;
				if (invIdx == 0) {
															   
					if (!isQueueEmpty && isProducing) continue;
																						  
					if (isQueueEmpty && fillRatio > 0.05f) {
						MoveItemsToTaggedCargoFast(asmInv, _assemblerCleanupTags);
			 
																					   
					} else if (!isQueueEmpty && !isProducing && fillRatio > 0.50f) {
						MoveItemsToTaggedCargoFast(asmInv, _assemblerCleanupTags);
					}
		 
				} else {
					_itemBuffer.Clear();
					asmInv.GetItems(_itemBuffer);
					for (int i = _itemBuffer.Count - 1; i >= 0; i--) {
						string[] tags = GetPreferredTagsForItem(_itemBuffer[i]) ?? _assemblerCleanupTags;
						MoveSingleItemToTaggedCargoFast(asmInv, _itemBuffer[i], tags);
					}
				}
			}
		}
// 6.2 Refinery Output Cleanout & Auto-Stop Rules

_actualIngotCounts.Clear();
_actualOreCounts.Clear();
for (int i = 0; i < _cachedCargoContainers.Count; i++) {
    var box = _cachedCargoContainers[i];
	if (box.Cargo == null || !box.Cargo.IsFunctional) { _isCacheDirty = true; continue; }																					
    if (box.IsProtectedExternal || box.Inventory.CurrentVolume == 0) continue;
    if (!box.HoldsIngots && !box.HoldsOres && !box.HoldsGravel) continue;

    _itemBuffer.Clear();
    box.Inventory.GetItems(_itemBuffer);
    for (int j = 0; j < _itemBuffer.Count; j++) {
        var item = _itemBuffer[j];
        string typeIdStr = item.Type.TypeId.ToString();
        string sub = item.Type.SubtypeId.ToString();
        if (typeIdStr.EndsWith("_Ingot", StringComparison.OrdinalIgnoreCase)) {
            double cur;
            _actualIngotCounts[sub] = (_actualIngotCounts.TryGetValue(sub, out cur) ? cur : 0.0) + (double)item.Amount;
        } else if (typeIdStr.EndsWith("_Ore", StringComparison.OrdinalIgnoreCase)) {
            double cur;
            _actualOreCounts[sub] = (_actualOreCounts.TryGetValue(sub, out cur) ? cur : 0.0) + (double)item.Amount;
        }
    }
}
Func<string, double> getIngot = n => { double v; return _actualIngotCounts.TryGetValue(n, out v) ? v : 0.0; };
bool powerLow = getIngot("Uranium") < TARGET_MINIMUM_INGOTS || getIngot("Silver") < TARGET_MINIMUM_INGOTS;
bool baseLow = getIngot("Iron") < TARGET_MINIMUM_INGOTS || getIngot("Silicon") < TARGET_MINIMUM_INGOTS ||
               getIngot("Nickel") < TARGET_MINIMUM_INGOTS || getIngot("Cobalt") < TARGET_MINIMUM_INGOTS || getIngot("Gold") < TARGET_MINIMUM_INGOTS;
List<string> activePriority = powerLow ? _powerShortageOrePriority : (baseLow ? LOW_STOCK_ORE_PRIORITY : NORMAL_ORE_PRIORITY);

// 6.3 Refinery Ore Feeding & Load Balancing
		for (int r = 0; r < _allRefineries.Count; r++) {
			if (IsInstructionBudgetExceeded()) break;
			var refinery = _allRefineries[r];
			if (refinery == null || !refinery.IsFunctional || HasManualTag(refinery.CustomName)) continue;
    refinery.UseConveyorSystem = false;
    IMyInventory inputInv = refinery.GetInventory(0);
	if (inputInv == null) continue;
	if (!string.IsNullOrWhiteSpace(refinery.CustomData)) {
		if (!HasIdleOverflowFlag(refinery.CustomData) || inputInv.CurrentVolume > 0) continue;
	}
	IMyInventory outInv = refinery.GetInventory(1);
    if (outInv != null && outInv.CurrentVolume > 0) {
        _itemBuffer.Clear();
        outInv.GetItems(_itemBuffer);
        for (int i = _itemBuffer.Count - 1; i >= 0; i--) {
            string[] tags = GetPreferredTagsForItem(_itemBuffer[i]) ?? _refineryCleanupTags;
            MoveSingleItemToTaggedCargoFast(outInv, _itemBuffer[i], tags);
        }
    }
    float targetCapVol = (float)inputInv.MaxVolume * REFINERY_VOLUME_TARGET_CAP;
    float freeSpace = targetCapVol - (float)inputInv.CurrentVolume;
    if (freeSpace <= 0.001f) continue;
    for (int p = 0; p < activePriority.Count; p++) {
        if (freeSpace <= 0.001f || IsInstructionBudgetExceeded()) break;
        string oreName = activePriority[p];
        // Skip immediately if we already know from Section 6.2 that 0 of this ore exists in vaults!
        double totalOreAvailable;
        if (!_actualOreCounts.TryGetValue(oreName, out totalOreAvailable) || totalOreAvailable <= 0.0) continue;
        for (int sIdx = 0; sIdx < _cachedCargoContainers.Count; sIdx++) {
			if (IsInstructionBudgetExceeded()) break;								  
            var src = _cachedCargoContainers[sIdx];
			if (src.Cargo == null || !src.Cargo.IsFunctional) continue;													
            if (!src.HoldsOres || src.IsProtectedExternal || src.Inventory.CurrentVolume == 0) continue;
            _itemBuffer.Clear();
            src.Inventory.GetItems(_itemBuffer);
            for (int k = _itemBuffer.Count - 1; k >= 0; k--) {
                var item = _itemBuffer[k];
                if (item.Type.SubtypeId.ToString() != oreName || item.Type.TypeId.ToString().IndexOf("Ore") < 0) continue;
                float unitVol = (float)item.Type.GetItemInfo().Volume * ORE_VOLUME_SCALE_FACTOR;
                if (unitVol <= 0f) continue;
                MyFixedPoint amt = MyFixedPoint.Min((MyFixedPoint)(freeSpace / unitVol), item.Amount);
                if (amt > 0 && src.Inventory.TransferItemTo(inputInv, item, amt)) {
                    freeSpace -= (float)amt * unitVol;
                    if (freeSpace <= 0.001f) break;
                }
            }
            if (freeSpace <= 0.001f) break;
        }
    }
}// End 6.3 Refinery Ore Feeding & Load Balancing

		_sweepStage = 2;
		// Yield before Stage 2 if instructions are above 40% ceiling so container sweep starts fresh
		if (Runtime.CurrentInstructionCount >= MAX_INSTRUCTIONS_PER_CYCLE * 0.40f) {
			_burstSliceCount++;
			Runtime.UpdateFrequency = UpdateFrequency.Update10;
			if (SHOW_DIAGNOSTICS) {
				LogLine($"[STAGE 1 -> 2] Prod+Ref: {Runtime.CurrentInstructionCount - iStage1Start} instr (Total: {Runtime.CurrentInstructionCount})");
			}
			LogLine($"BURST Stage 1 [Production] — Pacing heavy grid ({Runtime.CurrentInstructionCount}/{Runtime.MaxInstructionCount} instr).");
			return;
		}
	}
// 7.0 PRIORITY REQUESTS & GRID-WIDE CONTAINER SWEEPER

	if (_sweepStage == 2) {
		int iStage2Start = Runtime.CurrentInstructionCount;						

// 7.1 Priority [DLISFetch] & [DLISPurge] Requests
ProcessOptionalInventoryRequests(_cachedFetchTargets);
		if (_fetchCursor > 0) {
			_burstSliceCount++;
			Runtime.UpdateFrequency = UpdateFrequency.Update10;
			if (SHOW_DIAGNOSTICS) {
				LogLine($"[STAGE 2 FETCH] Slice {_burstSliceCount}: {Runtime.CurrentInstructionCount - iStage2Start} instr (Total: {Runtime.CurrentInstructionCount})");
			}
			LogLine($"BURST Slice {_burstSliceCount} [Fetch {_fetchCursor}/{_cachedFetchTargets.Count}] — Heavy grid pacing active.");
			return;
		}
// 7.2 Main Grid-Wide Container Sweeper & LCD Stats Tally											   
int totalCached = _cachedCargoContainers.Count;
int startOffset = _sweepCursor;

int sweptThisCycle = 0; 
bool yieldedMidSweep = false;		   

		for (int c = startOffset; c < totalCached; c++) {
			if (sweptThisCycle >= 1 && IsInstructionBudgetExceeded()) {
				_sweepCursor = c;
				yieldedMidSweep = true;
				break;
			}


			var cached = _cachedCargoContainers[c];
    if (cached.Cargo == null || !cached.Cargo.IsFunctional) { _isCacheDirty = true; continue; }
    IMyInventory inv = cached.Inventory;
    if (inv == null) continue;

// Tally LCD stats once per container on this sweep pass
    if (cached.HoldsComponents) { tagStats["[Component]"].CurrentVolume += (float)inv.CurrentVolume; tagStats["[Component]"].MaxVolume += (float)inv.MaxVolume; }
    if (cached.HoldsOres)       { tagStats["[Ore]"].CurrentVolume       += (float)inv.CurrentVolume; tagStats["[Ore]"].MaxVolume       += (float)inv.MaxVolume; }
    if (cached.HoldsIngots)     { tagStats["[Ingot]"].CurrentVolume     += (float)inv.CurrentVolume; tagStats["[Ingot]"].MaxVolume     += (float)inv.MaxVolume; }
    if (cached.HoldsFood)       { tagStats["[Food]"].CurrentVolume      += (float)inv.CurrentVolume; tagStats["[Food]"].MaxVolume      += (float)inv.MaxVolume; }
    if (cached.HoldsSeeds)      { tagStats["[Seed]"].CurrentVolume      += (float)inv.CurrentVolume; tagStats["[Seed]"].MaxVolume      += (float)inv.MaxVolume; }
    if (cached.HoldsMedical)    { tagStats["[Medical]"].CurrentVolume   += (float)inv.CurrentVolume; tagStats["[Medical]"].MaxVolume   += (float)inv.MaxVolume; }
    if (cached.HoldsEquipment)  { tagStats["[Equipment]"].CurrentVolume += (float)inv.CurrentVolume; tagStats["[Equipment]"].MaxVolume += (float)inv.MaxVolume; }
	if (cached.HoldsAmmo)       { tagStats["[Ammo]"].CurrentVolume      += (float)inv.CurrentVolume; tagStats["[Ammo]"].MaxVolume      += (float)inv.MaxVolume; }
    if (cached.IsOverflow)      { tagStats["[Overflow]"].CurrentVolume  += (float)inv.CurrentVolume; tagStats["[Overflow]"].MaxVolume  += (float)inv.MaxVolume; }
    if (cached.HoldsGravel)     { tagStats["[Gravel]"].CurrentVolume    += (float)inv.CurrentVolume; tagStats["[Gravel]"].MaxVolume    += (float)inv.MaxVolume; }
    if (cached.HoldsIce)        { tagStats["[Ice]"].CurrentVolume       += (float)inv.CurrentVolume; tagStats["[Ice]"].MaxVolume       += (float)inv.MaxVolume; }
	
	
	
	
    if (inv.CurrentVolume == 0) continue;
    // 7.2.A Skip containers owned by DLISFetch/DLISPurge or external scripts (CustomData / foreign [tags])
    if (cached.IsProtectedExternal) continue;
	sweptThisCycle++;
    // 7.2.B Sweep items out of untagged boxes, [Overflow] bins, or misplaced vaults
    _itemBuffer.Clear();
    inv.GetItems(_itemBuffer);

		for (int i = _itemBuffer.Count - 1; i >= 0; i--) {
			MyInventoryItem item = _itemBuffer[i];
			string[] preferredTags = GetPreferredTagsForItem(item);
			if (preferredTags == null) continue;
			
			bool isAlreadyInValidVault = BoxMatchesTags(cached, preferredTags);
			
			if (!isAlreadyInValidVault && preferredTags == _tagsGravel && !_hasGravelVault && cached.HoldsIngots) {
				isAlreadyInValidVault = true;
			}
			if (!isAlreadyInValidVault && preferredTags == _tagsIce && !_hasIceVault && cached.HoldsOres) {
				isAlreadyInValidVault = true;
			}
			if (!isAlreadyInValidVault && preferredTags == _tagsAmmo && !_hasAmmoVault && cached.HoldsEquipment) {
				isAlreadyInValidVault = true;
			}

			if (isAlreadyInValidVault) {
				// Promote upward if a higher-priority tier (lower VaultPriority N) has space
				if (cached.VaultPriority > 0) {
					MoveSingleItemToTaggedCargoFast(inv, item, preferredTags, cached.VaultPriority - 1, cached.IsLocal);
				}
				continue;
			}
			
			MoveSingleItemToTaggedCargoFast(inv, item, preferredTags, int.MaxValue, cached.IsLocal);
		}
	}

// Yield immediately if container sweep yielded mid-grid (chain next 35k slice)
		if (yieldedMidSweep) {
			_burstSliceCount++;
							
			Runtime.UpdateFrequency = UpdateFrequency.Update10;
			if (SHOW_DIAGNOSTICS) {
				LogLine($"[STAGE 2 SWEEP] Slice {_burstSliceCount} ({_sweepCursor}/{totalCached}): {Runtime.CurrentInstructionCount - iStage2Start} instr (Total: {Runtime.CurrentInstructionCount})");
			}
			LogLine($"BURST Slice {_burstSliceCount} [{_sweepCursor}/{totalCached} boxes] — Heavy grid pacing active.");
			return;
		}

		_sweepCursor = 0;
		_sweepStage = 3;

		// If final sweep slice finished near ceiling, defer Stage 3 (LCDs + StopRules) to one clean tail tick
		if (IsInstructionBudgetExceeded()) {
			_burstSliceCount++;
							
			Runtime.UpdateFrequency = UpdateFrequency.Update10;
			if (SHOW_DIAGNOSTICS) {
				LogLine($"[STAGE 2 -> 3] Tail yield: {Runtime.CurrentInstructionCount} instr");
			}
			LogLine($"BURST Slice {_burstSliceCount} [Finalizing LCDs] — Heavy grid pacing active.");
			return;
		}
	}  // End if (_sweepStage == 2)
// 8.0 TELEMETRY, LCD PANELS & END-OF-CYCLE HOUSEKEEPING  


	int iStage3Start = Runtime.CurrentInstructionCount;

	if (!_isModRegistryLoaded) {
		ParseModRegistryFromCustomData();
	}
	CalculateProductionShortfalls(_cachedAssemblers);
// 8.1 [DLISLCD] Status Panels & Factory Shortfalls
	foreach (var panel in _cachedLcdPanels) {
		if (panel == null || !panel.IsFunctional) continue;
		string[] lines = panel.CustomData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		string output = "=== VAULT FILL LEVELS ===\n\n";
		if (_lastActiveSorterCount > 1) {
			output += "[COMBINED NETWORK VIEW]\n";
		}
		if (_overflowFullAlert) {
			output += "[!] WARNING: OVERFLOW FULL - USING UNTAGGED CARGO [!]\n";
		}
		output += "\n";
    foreach (var line in lines) {
		string displayTag = line.Trim();
		string lookupTag = NormalizeVaultTag(displayTag);
		if (tagStats.ContainsKey(lookupTag)) {
			var stats = tagStats[lookupTag];
            float pct = stats.MaxVolume > 0 ? (stats.CurrentVolume / stats.MaxVolume) * 100f : 0f;
            // Build a simple visual progress bar: [||||||....]
            int barSegments = (int)(pct / 10f);
            string bar = new string('|', barSegments) + new string('.', 10 - barSegments);
            output += $"{displayTag,-12} [{bar}] {pct,5:F1}%\n";
        } else {
            output += $"{line} (Tag Not Recognized)\n";
        }
   	} 
	if (_productionShortfalls.Count > 0) {
		string shortfallsText = "\n=== FACTORY SHORTAGES ===\n";
		bool shortageDetected = false;
		// Loop through every stalled item type we logged inside our new method
		foreach (var demand in _productionShortfalls) {
			// demand.Key is the item name, demand.Value is the amount remaining
			shortfallsText += $" • Stalled: {demand.Key,-16} x{demand.Value:N0}\n";
			shortageDetected = true;
		}
		if (shortageDetected) output += shortfallsText;
	}
            panel.WriteText(output);
            panel.ContentType = VRage.Game.GUI.TextPanel.ContentType.TEXT_AND_IMAGE;
        } // End "foreach panel in panels" loop
	// 8.2 End-of-Cycle Cooldown, PB Telemetry & Machine Auto-Stop
	ProcessMachineStopRules();

	int completedSlices = _burstSliceCount;
	_cooldownRemaining = MIN_COOLDOWN_TICKS + (completedSlices * 2);
	_burstSliceCount = 0;
	_sweepCursor = 0;
	_fetchCursor = 0;
	_sweepStage = 0;
	Runtime.UpdateFrequency = UpdateFrequency.Update100;

	if (SHOW_DIAGNOSTICS) {
		LogLine($"[STAGE 3] LCD+Stop: {Runtime.CurrentInstructionCount - iStage3Start} instr | Slices: {completedSlices} | Cooldown: {_cooldownRemaining}");
	}
	if (completedSlices > 0) {
		LogLine($"ACTIVE: Sorter sweep complete ({completedSlices} burst slices, cooldown {_cooldownRemaining} ticks).");
	} else {
		LogLine($"ACTIVE: Sorter awake ({Runtime.CurrentInstructionCount}/{Runtime.MaxInstructionCount} instr).");
	}
	if (_overflowFullAlert) {
		LogLine("[!] WARNING: [Overflow] vaults full — spilling into untagged cargo!");
	}
} // End Main
private bool IsInstructionBudgetExceeded() {
    return Runtime.CurrentInstructionCount >= MAX_INSTRUCTIONS_PER_CYCLE;
}
private void LogLine(string msg, bool clearFirst = false) {
    if (clearFirst) _sweepLog.Clear();
    _sweepLog.AppendLine(msg);
    Echo(_sweepLog.ToString().TrimEnd());
}
// 8.3 Normalize Vault Tags
private string NormalizeVaultTag(string rawTag) {
    string t = rawTag.Trim().ToLower();
    if (!t.StartsWith("[")) t = "[" + t + "]";
    if (t == "[ores]" || t == "[vault]") return "[Ore]";
    if (t == "[ingots]") return "[Ingot]";
    if (t == "[components]") return "[Component]";
    if (t == "[seeds]") return "[Seed]";
    if (t == "[med]") return "[Medical]";
    if (t == "[tools]" || t == "[weapons]") return "[Equipment]";
	if (t == "[ammos]") return "[Ammo]";
    return rawTag.Trim().StartsWith("[") ? rawTag.Trim() : "[" + rawTag.Trim() + "]";
}
// End 8
// 9.0 SPECIALTY TAG HANDLING & ITEM CLASSIFICATION
// 9.1 Dump Tag Handling (ProcessDumpInventory)
private void ProcessDumpInventory(IMyTerminalBlock dumpBlock) {
    for (int invIdx = 0; invIdx < dumpBlock.InventoryCount; invIdx++) {
        IMyInventory dumpInv = dumpBlock.GetInventory(invIdx);
        if (dumpInv == null || dumpInv.CurrentVolume == 0) continue;

        _itemBuffer.Clear();
        dumpInv.GetItems(_itemBuffer);

        for (int i = _itemBuffer.Count - 1; i >= 0; i--) {
            string[] tags = GetPreferredTagsForItem(_itemBuffer[i]);
            if (tags != null) MoveSingleItemToTaggedCargoFast(dumpInv, _itemBuffer[i], tags);
        }
    }
}
// 9.2 Gravel tag Handling (IsGravelItem)
private bool IsGravelItem(MyInventoryItem item) {
    string typeId = item.Type.TypeId.ToString();
    string subtypeId = item.Type.SubtypeId.ToString();
    return typeId.IndexOf("Ingot", StringComparison.OrdinalIgnoreCase) >= 0 &&
           (subtypeId.Equals("Stone", StringComparison.OrdinalIgnoreCase) ||
            subtypeId.Equals("Gravel", StringComparison.OrdinalIgnoreCase));
}
// 9.3 Preferred tag Handling (GetPreferredTagsForItem)
private string[] GetPreferredTagsForItem(MyInventoryItem item) {
    string typeId = item.Type.TypeId.ToString();
    string subtypeId = item.Type.SubtypeId.ToString();

    if (subtypeId.Equals("Ice", StringComparison.OrdinalIgnoreCase)) return _tagsIce;
    if (IsGravelItem(item)) return _tagsGravel;
    if (typeId.IndexOf("Seed", StringComparison.OrdinalIgnoreCase) >= 0 ||
        subtypeId.IndexOf("Seed", StringComparison.OrdinalIgnoreCase) >= 0 ||
        subtypeId.IndexOf("Spore", StringComparison.OrdinalIgnoreCase) >= 0) return _tagsSeed;
    if (typeId.IndexOf("Consumable", StringComparison.OrdinalIgnoreCase) >= 0)
        return (subtypeId.IndexOf("Medical", StringComparison.OrdinalIgnoreCase) >= 0 ||
                subtypeId.IndexOf("Kit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                subtypeId.IndexOf("Med", StringComparison.OrdinalIgnoreCase) >= 0) ? _tagsMedical : _tagsFood;
    if (typeId.IndexOf("Food", StringComparison.OrdinalIgnoreCase) >= 0 || subtypeId.IndexOf("Food", StringComparison.OrdinalIgnoreCase) >= 0) return _tagsFood;
    if (typeId.IndexOf("Ore", StringComparison.OrdinalIgnoreCase) >= 0) return _tagsOre;
    if (typeId.IndexOf("Ingot", StringComparison.OrdinalIgnoreCase) >= 0) return _tagsIngot;
    if (typeId.IndexOf("Component", StringComparison.OrdinalIgnoreCase) >= 0) return _tagsComponent;
	if (typeId.IndexOf("AmmoMagazine", StringComparison.OrdinalIgnoreCase) >= 0) return _tagsAmmo;
    if (typeId.IndexOf("PhysicalGunObject", StringComparison.OrdinalIgnoreCase) >= 0 ||
        typeId.IndexOf("GasContainerObject", StringComparison.OrdinalIgnoreCase) >= 0 ||
        typeId.IndexOf("Datapad", StringComparison.OrdinalIgnoreCase) >= 0 ||
        subtypeId.Equals("SpaceCredit", StringComparison.OrdinalIgnoreCase)) return _tagsEquipment;


    return null;
}
// 9.4 [!Manual] / Ignore Tag Handling (HasManualTag)
private bool HasManualTag(string name) {
    return name.IndexOf("!manual", StringComparison.OrdinalIgnoreCase) >= 0;
}
// 9.5 Cached Vault Tag Matcher
private bool BoxMatchesTags(CachedCargo box, string[] tags) {
    if (tags == _tagsOre) return box.HoldsOres;
    if (tags == _tagsIngot || tags == _refineryCleanupTags) return box.HoldsIngots;
    if (tags == _tagsComponent) return box.HoldsComponents;
    if (tags == _tagsIce) return box.HoldsIce;
    if (tags == _tagsGravel) return box.HoldsGravel;
    if (tags == _tagsFood) return box.HoldsFood;
    if (tags == _tagsSeed) return box.HoldsSeeds;
    if (tags == _tagsMedical) return box.HoldsMedical;
    if (tags == _tagsEquipment) return box.HoldsEquipment;
	if (tags == _tagsAmmo) return box.HoldsAmmo;

    for (int t = 0; t < tags.Length; t++) {
        if (box.Cargo.CustomName.IndexOf(tags[t], StringComparison.OrdinalIgnoreCase) >= 0) return true;
    }
    return false;
}

// 10.0 SMART TRANSFER & VAULT ROUTING
// 10.1 Batch Inventory Router (MoveItemsToTaggedCargoFast)
private void MoveItemsToTaggedCargoFast(IMyInventory sourceInv, string[] preferredTags) {
    if (sourceInv == null || sourceInv.CurrentVolume == 0) return;

    _itemBuffer.Clear();
    sourceInv.GetItems(_itemBuffer);

    for (int i = _itemBuffer.Count - 1; i >= 0; i--) {
        MoveSingleItemToTaggedCargoFast(sourceInv, _itemBuffer[i], preferredTags);
    }
}
// 10.2 Anti-Clog Smart Transfer (TryTransferSmart)
private bool TryTransferSmart(IMyInventory sourceInv, IMyInventory destInv, MyInventoryItem item) {
    if (destInv == null || sourceInv == destInv || destInv.IsFull) return false;
    if (!sourceInv.IsConnectedTo(destInv)) return false;
    // 10.2.A Fast path: try moving the entire stack first
    if (sourceInv.TransferItemTo(destInv, item)) return true;
    // 10.2.B Partial-fit fallback: if the stack is too big for remaining space, transfer whatever fits
    float unitVol = (float)item.Type.GetItemInfo().Volume;
    if (unitVol <= 0f) return false;

    float freeVol = (float)(destInv.MaxVolume - destInv.CurrentVolume);
    int maxFit = (int)(freeVol / unitVol);
    if (maxFit <= 0) return false;

    MyFixedPoint moveAmt = MyFixedPoint.Min((MyFixedPoint)maxFit, item.Amount);
    return moveAmt > 0 && sourceInv.TransferItemTo(destInv, item, moveAmt);
}
// 10.3 Multi-Tier Vault Fallback Router (MoveSingleItemToTaggedCargoFast)
private void MoveSingleItemToTaggedCargoFast(IMyInventory sourceInv, MyInventoryItem item, string[] preferredTags, int maxPriority = int.MaxValue, bool sourceIsLocal = false) {
    var sourceBlock = sourceInv.Owner as IMyTerminalBlock;

    // 10.3.A Primary Pass: Match against preferred vault tags via cached booleans (sorted 0 -> N)
    for (int i = 0; i < _cachedCargoContainers.Count; i++) {
        var cachedBox = _cachedCargoContainers[i];
        if (cachedBox.VaultPriority > maxPriority) break;
        if (cachedBox.Cargo == null || !cachedBox.Cargo.IsFunctional || cachedBox.Inventory == sourceInv) continue;
        if ((sourceIsLocal || cachedBox.IsLocal) && sourceBlock != null && !cachedBox.Cargo.IsSameConstructAs(sourceBlock)) continue;

        if (BoxMatchesTags(cachedBox, preferredTags)) {
            if (TryTransferSmart(sourceInv, cachedBox.Inventory, item)) return;
        }
    }
    // 10.3.B Typed Fallback Pass (Gravel -> [Ingot], Ice -> [Ore], Ammo -> [Equipment])
    string[] typedFallback = null;
    if (preferredTags == _tagsGravel) typedFallback = _tagsIngot;
    else if (preferredTags == _tagsIce) typedFallback = _tagsOre;
    else if (preferredTags == _tagsAmmo) typedFallback = _tagsEquipment;
    if (typedFallback != null) {
        for (int i = 0; i < _cachedCargoContainers.Count; i++) {
            var cachedBox = _cachedCargoContainers[i];
            if (cachedBox.VaultPriority > maxPriority) break;
            if (cachedBox.Cargo == null || !cachedBox.Cargo.IsFunctional || cachedBox.Inventory == sourceInv) continue;
            if (cachedBox.IsProtectedExternal) continue;
            if ((sourceIsLocal || cachedBox.IsLocal) && sourceBlock != null && !cachedBox.Cargo.IsSameConstructAs(sourceBlock)) continue;

            if (BoxMatchesTags(cachedBox, typedFallback)) {
                if (TryTransferSmart(sourceInv, cachedBox.Inventory, item)) return;
            }
        }
    }

    // If this was an upward priority promotion from an already-valid vault, never downgrade to [Overflow]
    if (maxPriority < int.MaxValue) return;

    // Allow [Overflow:N] to promote into lower-numbered [Overflow:0..N-1], while blocking equal/higher [Overflow]
    int maxOverflowPriority = int.MaxValue;
    if (sourceBlock != null && sourceBlock.CustomName.IndexOf("[overflow", StringComparison.OrdinalIgnoreCase) >= 0) {
        int ovPrio = 0;
        int ovIdx = sourceBlock.CustomName.IndexOf("[overflow:", StringComparison.OrdinalIgnoreCase);
        if (ovIdx >= 0) {
            int endIdx = sourceBlock.CustomName.IndexOf(']', ovIdx + 10);
            if (endIdx > ovIdx + 10) int.TryParse(sourceBlock.CustomName.Substring(ovIdx + 10, endIdx - (ovIdx + 10)).Trim(), out ovPrio);
        }
        if (ovPrio <= 0) return;
        maxOverflowPriority = ovPrio - 1;
    }

    // 10.3.C Fallback Pass 1: Any [Overflow] container (sorted 0 -> N)
    for (int i = 0; i < _cachedCargoContainers.Count; i++) {
        var cachedBox = _cachedCargoContainers[i];
        if (cachedBox.VaultPriority > maxOverflowPriority) break;
        if (cachedBox.Cargo == null || !cachedBox.Cargo.IsFunctional || cachedBox.Inventory == sourceInv) continue;
        if (cachedBox.IsProtectedExternal) continue;
        if ((sourceIsLocal || cachedBox.IsLocal) && sourceBlock != null && !cachedBox.Cargo.IsSameConstructAs(sourceBlock)) continue;

        if (cachedBox.IsOverflow) {
            if (TryTransferSmart(sourceInv, cachedBox.Inventory, item)) return;
        }
    }
    if (maxOverflowPriority < int.MaxValue) return;

    // 10.3.D Fallback Pass 2: Generic unassigned cargo boxes on the SAME construct (and flag Overflow Full)
    _overflowFullAlert = true;
    for (int i = 0; i < _cachedCargoContainers.Count; i++) {
        var cachedBox = _cachedCargoContainers[i];
        if (cachedBox.Cargo == null || !cachedBox.Cargo.IsFunctional || cachedBox.Inventory == sourceInv) continue;
        if (cachedBox.IsProtectedExternal) continue;
        if (sourceBlock != null && !cachedBox.Cargo.IsSameConstructAs(sourceBlock)) continue;

        string defStr = cachedBox.Cargo.BlockDefinition.ToString();
        if (defStr.IndexOf("Cockpit", StringComparison.OrdinalIgnoreCase) >= 0 ||
            defStr.IndexOf("Seat", StringComparison.OrdinalIgnoreCase) >= 0 ||
            defStr.IndexOf("Cryo", StringComparison.OrdinalIgnoreCase) >= 0) continue;

        if (!cachedBox.IsPrimaryVault && !cachedBox.IsOverflow) {
            if (TryTransferSmart(sourceInv, cachedBox.Inventory, item)) return;
        }
    }
} // End 10.3
//End 10

// 11.0 Cache and Volume Tracking
// 11.1 Cache functions
private bool IsLocalGridOnly() {
    return HasLocalGridOnlyFlag(Me.CustomData);
}

private static bool HasLocalGridOnlyFlag(string customData) {
    if (string.IsNullOrWhiteSpace(customData)) return false;
    string[] lines = customData.Replace("\r", "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
    for (int i = 0; i < lines.Length; i++) {
        string line = lines[i].Trim();
        if (line.StartsWith("localgridonly", StringComparison.OrdinalIgnoreCase)) {
            int eq = line.IndexOf('=');
            if (eq >= 0 && line.Substring(eq + 1).Trim().Equals("true", StringComparison.OrdinalIgnoreCase)) return true;
        }
    }
    return false;
}

private void RebuildCargoCache(List<IMyCargoContainer> rawContainers) {
    _cachedCargoContainers.Clear();
    _cachedFetchTargets.Clear();
    _cachedStopMachines.Clear();
    _cachedLcdPanels.Clear();
    _hasGravelVault = false;
    _hasIceVault = false;
    _hasAmmoVault = false;
    bool localGridOnly = IsLocalGridOnly();

    for (int i = 0; i < rawContainers.Count; i++) {
        var cargo = rawContainers[i];
        if (cargo == null || !cargo.IsFunctional || HasManualTag(cargo.CustomName)) continue;
        if (localGridOnly && !cargo.IsSameConstructAs(Me)) continue;
        var cached = new CachedCargo(cargo);
        _cachedCargoContainers.Add(cached);
        if (!cached.IsProtectedExternal) {
            if (cached.HoldsGravel) _hasGravelVault = true;
            if (cached.HoldsIce) _hasIceVault = true;
            if (cached.HoldsAmmo) _hasAmmoVault = true;
        }
    }

    // Sort ascending by VaultPriority (0, 1, 2...) so lowest N always fills first
    _cachedCargoContainers.Sort((a, b) => a.VaultPriority.CompareTo(b.VaultPriority));

    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(null, b => {
        if (b.CubeGrid == null || !b.IsFunctional) return false;
        if (localGridOnly && !b.IsSameConstructAs(Me)) return false;
        if (b is IMyTextPanel && b.IsSameConstructAs(Me) && b.CustomName.IndexOf("[DLISLCD]", StringComparison.OrdinalIgnoreCase) >= 0) {
            _cachedLcdPanels.Add((IMyTextPanel)b);
        }
        if (!HasManualTag(b.CustomName) && !string.IsNullOrWhiteSpace(b.CustomData)) {
            if (b.CustomData.IndexOf("[DLISFetch]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                b.CustomData.IndexOf("[DLISPurge]", StringComparison.OrdinalIgnoreCase) >= 0) {
                _cachedFetchTargets.Add(b);
            }
            if (b is IMyFunctionalBlock && b.CustomData.IndexOf("[DLISStop]", StringComparison.OrdinalIgnoreCase) >= 0) {
                _cachedStopMachines.Add((IMyFunctionalBlock)b);
            }
        }
        return false;
    });

    _isCacheDirty = false;
}

// 11.2 Volume Tracker
public class VolumeTracker { // so loud...
    public float CurrentVolume = 0f;
    public float MaxVolume = 0f;
}
// 11.3 Cached Cargo
public class CachedCargo {
    public IMyCargoContainer Cargo;
    public IMyInventory Inventory;
    public bool HoldsSeeds, HoldsFood, HoldsOres, HoldsIngots;
    public bool HoldsComponents, HoldsEquipment, HoldsAmmo, HoldsMedical, HoldsIce, HoldsGravel;
    public bool IsOverflow;
    public bool IsPrimaryVault;
    public bool IsProtectedExternal;
    public bool HasFetchTag;
    public bool IsLocal;
    public int VaultPriority = 0;

    public CachedCargo(IMyCargoContainer cargo) {
        Cargo = cargo;
        Inventory = cargo.GetInventory(0);
        string name = cargo.CustomName;
        bool hasForeignBrackets = false;
        bool hasAnyDlisTag = false;

        int pos = 0;
        while (pos < name.Length) {
            int open = name.IndexOf('[', pos);
            if (open < 0) break;
            int close = name.IndexOf(']', open + 1);
            if (close < 0) break;

            string token = name.Substring(open + 1, close - open - 1).Trim().ToLower();
            pos = close + 1;
            if (string.IsNullOrEmpty(token)) continue;

            if (token == "local") {
                IsLocal = true;
                hasAnyDlisTag = true;
                continue;
            }
            if (token == "dock") {
                hasAnyDlisTag = true;
                continue;
            }

            string baseTag = token;
            int parsedPrio = 0;
            int colon = token.IndexOf(':');
            if (colon >= 0) {
                baseTag = token.Substring(0, colon).Trim();
                int pVal;
                if (int.TryParse(token.Substring(colon + 1).Trim(), out pVal) && pVal >= 0) {
                    parsedPrio = pVal;
                } else {
                    hasForeignBrackets = true;
                    continue;
                }
            }

            bool matched = true;
            if (baseTag == "seed" || baseTag == "seeds") HoldsSeeds = true;
            else if (baseTag == "food") HoldsFood = true;
            else if (baseTag == "ore" || baseTag == "ores") HoldsOres = true;
            else if (baseTag == "ingot" || baseTag == "ingots") HoldsIngots = true;
            else if (baseTag == "component" || baseTag == "components") HoldsComponents = true;
            else if (baseTag == "equipment" || baseTag == "tools" || baseTag == "weapons") HoldsEquipment = true;
            else if (baseTag == "ammo") HoldsAmmo = true;
            else if (baseTag == "medical" || baseTag == "med") HoldsMedical = true;
            else if (baseTag == "ice") HoldsIce = true;
            else if (baseTag == "gravel") HoldsGravel = true;
            else if (baseTag == "overflow") IsOverflow = true;
            else matched = false;

            if (matched) {
                hasAnyDlisTag = true;
                if (parsedPrio > VaultPriority) VaultPriority = parsedPrio;
            } else {
                hasForeignBrackets = true;
            }
        }

        IsPrimaryVault = HoldsSeeds || HoldsFood || HoldsOres || HoldsIngots ||
                         HoldsComponents || HoldsEquipment || HoldsAmmo || HoldsMedical ||
                         HoldsIce || HoldsGravel;

        // Protect containers with CustomData or unrecognized [brackets] (e.g. [FARM-IN], [PAM])
        IsProtectedExternal = !string.IsNullOrWhiteSpace(cargo.CustomData) || (hasForeignBrackets && !hasAnyDlisTag);
        HasFetchTag = cargo.CustomData.IndexOf("[DLISFetch]", StringComparison.OrdinalIgnoreCase) >= 0;
    }
} // END public class CachedCargo

//End 11

// 12.0 HIGH-PERFORMANCE FETCH & PURGE LOGISTICS ENGINE

// 12.1 Main Fetch & Purge Burst-Mode Dispatcher (ProcessOptionalInventoryRequests)
private void ProcessOptionalInventoryRequests(List<IMyTerminalBlock> containers) {
	int count = containers.Count;
	if (count == 0) return;
	int startOffset = _fetchCursor;
	int processedThisTick = 0;

	for (int i = startOffset; i < count; i++) {
		if (processedThisTick >= 1 && IsInstructionBudgetExceeded()) {
			_fetchCursor = i;
			return;
		}
        var targetCargo = containers[i];
        if (targetCargo == null || !targetCargo.IsFunctional || HasManualTag(targetCargo.CustomName)) continue;
        IMyInventory destInv = targetCargo.GetInventory(0);
        if (destInv == null) continue;
        string customData = targetCargo.CustomData;
        if (string.IsNullOrWhiteSpace(customData)) continue;
        bool hasFetch = customData.IndexOf("[DLISFetch]", StringComparison.OrdinalIgnoreCase) >= 0;
        bool hasPurge = customData.IndexOf("[DLISPurge]", StringComparison.OrdinalIgnoreCase) >= 0;
        if (!hasFetch && !hasPurge) continue;
		processedThisTick++;
        string cleanCustomData = customData.Replace("\r", "");
        string[] configLines = cleanCustomData.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        // RUN PURGE FIRST (Makes Room for Fetch, and clears things)
            if (hasPurge) {
                bool skipInputPurge = false;
                if (hasFetch && HasIdleOverflowFlag(customData)) {
                    var fetchTargets = ParseConfigSection(configLines, "[DLISFetch]");
                    bool anyPriorityAvailable = false;
                    foreach (var kvp in fetchTargets) {
                        string lookupKey = kvp.Key.EndsWith(" ore")
                            ? kvp.Key.Substring(0, kvp.Key.Length - 4).Trim()
                            : kvp.Key;
                        double avail;
                        if (_actualOreCounts.TryGetValue(lookupKey, out avail) && avail > 0) {
                            anyPriorityAvailable = true;
                            break;
                        }
                    }
                    if (!anyPriorityAvailable) skipInputPurge = true;
                }
                if (!skipInputPurge) ExecuteContainerPurge(targetCargo, destInv, configLines, hasFetch);
                if (targetCargo.InventoryCount > 1) {
                    IMyInventory outInv = targetCargo.GetInventory(1);
                    if (outInv != null && outInv.CurrentVolume > 0) {
                        ExecuteContainerPurge(targetCargo, outInv, configLines, hasFetch);
                    }
                }
            }
        // RUN FETCH SECOND
        if (hasFetch && !destInv.IsFull) {
            ExecuteContainerFetch(targetCargo, destInv, configLines);
        }
    }
	_fetchCursor = 0;
}
// 12.2 [DLISPurge] High-Speed Container Purge Execution (ExecuteContainerPurge)
private void ExecuteContainerPurge(IMyTerminalBlock container, IMyInventory destInv, string[] lines, bool hasFetch) {
    var targets = ParseConfigSection(lines, "[DLISPurge]");
    _itemBuffer.Clear();
    destInv.GetItems(_itemBuffer);
    if (_itemBuffer.Count == 0) return;
    var fetchTargetsMap = ParseConfigSection(lines, "[DLISFetch]");
    bool hasPurgeSection = targets.Count > 0 || container.CustomData.Contains("[DLISPurge]");
    for (int i = _itemBuffer.Count - 1; i >= 0; i--) {
        var item = _itemBuffer[i];
        if (item == null) continue;
        int current = (int)(double)item.Amount;
        int allowed = current;
        // BINDING GATES: Safely look up keys case-insensitively from custom data maps
        string purgeKey = null;
		foreach (var k in targets.Keys) {
			if (IsSmartItemMatch(k, item)) { purgeKey = k; break; }
		}
		string fetchKey = null;
		foreach (var k in fetchTargetsMap.Keys) {
			if (IsSmartItemMatch(k, item)) { fetchKey = k; break; }
		}
		if (hasPurgeSection) {
																				   
			if (purgeKey != null) {
				allowed = targets[purgeKey];
			  																					  
			} else if (hasFetch && fetchKey != null) {
				allowed = fetchTargetsMap[fetchKey];
			  
																								 
			} else {
				allowed = 0;
			}
		} else if (hasFetch) {
            // If there's no purge tag present, default strictly to your fetch targets limits
            allowed = (fetchKey != null) ? fetchTargetsMap[fetchKey] : 0;
        }
        int itemsToMove = current - allowed;
        if (itemsToMove > 0) {
            DispatchPurgedItem(destInv, item, itemsToMove, container.EntityId);
        }
    }
} // END 12.2
// 12.3 [DLISFetch] High-Speed Warehouse Network Fetch (ExecuteContainerFetch)
private void ExecuteContainerFetch(IMyTerminalBlock container, IMyInventory destInv, string[] lines) {
    var targets = ParseConfigSection(lines, "[DLISFetch]");
    if (targets.Count == 0) return;
    _fetchDestBuffer.Clear();
    destInv.GetItems(_fetchDestBuffer);
	bool localOnly = HasLocalOnlyFlag(container.CustomData);
    foreach (var entry in targets) {
        string targetItemName = entry.Key;
        int targetQty = entry.Value;
        int currentCount = 0;
        for (int i = 0; i < _fetchDestBuffer.Count; i++) {
            if (IsSmartItemMatch(targetItemName, _fetchDestBuffer[i])) {
                currentCount += (int)(double)_fetchDestBuffer[i].Amount;
            }
        }
        int needed = targetQty - currentCount;
        if (needed <= 0) continue;
		for (int cIdx = _cachedCargoContainers.Count - 1; cIdx >= 0; cIdx--) {
            var srcBox = _cachedCargoContainers[cIdx];
            if (srcBox.Cargo == null || !srcBox.Cargo.IsFunctional || srcBox.Cargo.EntityId == container.EntityId) continue;
            if (!srcBox.IsPrimaryVault || srcBox.Inventory.CurrentVolume == 0) continue;
            if (srcBox.HasFetchTag) continue;
			if ((localOnly || srcBox.IsLocal) && !srcBox.Cargo.IsSameConstructAs(container)) continue;
            _itemBuffer.Clear();
            srcBox.Inventory.GetItems(_itemBuffer);
            for (int k = _itemBuffer.Count - 1; k >= 0; k--) {
                var vaultItem = _itemBuffer[k];
                if (IsSmartItemMatch(targetItemName, vaultItem)) {
                    int available = (int)(double)vaultItem.Amount;
                    int amtToMove = Math.Min(needed, available);
                    if (amtToMove <= 0) continue;

                    bool canTransfer = (container is IMyRefinery) || destInv.IsConnectedTo(srcBox.Inventory);
                    if (canTransfer && srcBox.Inventory.TransferItemTo(destInv, vaultItem, (MyFixedPoint)amtToMove)) {
                        needed -= amtToMove;
                    }
                }
                if (needed <= 0 || destInv.IsFull) break;
            }
            if (needed <= 0 || destInv.IsFull) break;
        }
		// If a [DLISFetch] refinery still needs ore, reclaim it from generic (non-fetch) refineries
        if (needed > 0 && !destInv.IsFull && container is IMyRefinery) {
            for (int rIdx = 0; rIdx < _allRefineries.Count; rIdx++) {
                var otherRef = _allRefineries[rIdx];
                if (otherRef == null || !otherRef.IsFunctional || otherRef.EntityId == container.EntityId) continue;
                if (HasManualTag(otherRef.CustomName)) continue;
				if (localOnly && !otherRef.IsSameConstructAs(container)) continue;
                if (!string.IsNullOrWhiteSpace(otherRef.CustomData) &&
                    otherRef.CustomData.IndexOf("[DLISFetch]", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                IMyInventory otherIn = otherRef.GetInventory(0);
                if (otherIn == null || otherIn.CurrentVolume == 0) continue;

                _itemBuffer.Clear();
                otherIn.GetItems(_itemBuffer);
                for (int k = _itemBuffer.Count - 1; k >= 0; k--) {
                    var refItem = _itemBuffer[k];
                    if (IsSmartItemMatch(targetItemName, refItem)) {
                        int available = (int)(double)refItem.Amount;
                        int amtToMove = Math.Min(needed, available);
                        if (amtToMove <= 0) continue;

                        if (otherIn.TransferItemTo(destInv, refItem, (MyFixedPoint)amtToMove)) {
                            needed -= amtToMove;
                        }
                    }
                    if (needed <= 0 || destInv.IsFull) break;
                }
                if (needed <= 0 || destInv.IsFull) break;
            }
        }
    }
}
// 12.4 Custom Data Config Section Parser (ParseConfigSection)
private Dictionary<string, int> ParseConfigSection(string[] lines, string headerTag) {
    var configMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    bool insideSection = false;
    for (int i = 0; i < lines.Length; i++) {
        string line = lines[i].Trim();
        if (string.IsNullOrEmpty(line)) continue;
        if (line.StartsWith("[")) {
            insideSection = line.Equals(headerTag, StringComparison.OrdinalIgnoreCase);
            continue;
        }
        if (insideSection) {
            int eqIdx = line.IndexOf('=');
            if (eqIdx == -1) continue;
            string itemName = line.Substring(0, eqIdx).Trim().ToLower();
            int amount = 0;
            if (int.TryParse(line.Substring(eqIdx + 1).Trim(), out amount)) {
                configMap[itemName] = amount;	
            }
        }
    }
    return configMap;
}
// 12.5 Warehouse Network Routing Dispatcher (DispatchPurgedItem)
private void DispatchPurgedItem(IMyInventory sourceInv, MyInventoryItem item, int amount, long skipEntityId) {
    MyFixedPoint finalAmount = (MyFixedPoint)amount;
    string[] preferredTags = GetPreferredTagsForItem(item);
    if (preferredTags != null) {
        for (int t = 0; t < preferredTags.Length; t++) {
            for (int i = 0; i < _cachedCargoContainers.Count; i++) {
                var box = _cachedCargoContainers[i];
                if (box.Cargo == null || !box.Cargo.IsFunctional || box.Cargo.EntityId == skipEntityId) continue;
                if (box.Cargo.CustomName.IndexOf(preferredTags[t], StringComparison.OrdinalIgnoreCase) >= 0) {
                    if (sourceInv.TransferItemTo(box.Inventory, item, finalAmount)) return;
                }
            }
        }
    }
    // Fallback to [Overflow] if primary vaults are full or item has no category
    for (int i = 0; i < _cachedCargoContainers.Count; i++) {
        var box = _cachedCargoContainers[i];
        if (box.Cargo == null || !box.Cargo.IsFunctional || box.Cargo.EntityId == skipEntityId) continue;
        if (box.IsOverflow && sourceInv.TransferItemTo(box.Inventory, item, finalAmount)) return;
    }
}
// 12.6 DLIS Fetch Idle Refinery handling
private bool HasIdleOverflowFlag(string customData) {
    if (string.IsNullOrWhiteSpace(customData)) return false;
    string[] lines = customData.Replace("\r", "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
    bool inFetch = false;
    foreach (string raw in lines) {
        string line = raw.Trim();
        if (line.StartsWith("[") && line.EndsWith("]")) {
            inFetch = line.Equals("[DLISFetch]", StringComparison.OrdinalIgnoreCase);
            continue;
        }
        if (inFetch && line.StartsWith("idleoverflow", StringComparison.OrdinalIgnoreCase)) return true;
    }
    return false;
}
// 12.7 DLIS Fetch Local Only handling
private bool HasLocalOnlyFlag(string customData) {
    if (string.IsNullOrWhiteSpace(customData)) return false;
    string[] lines = customData.Replace("\r", "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
    bool inFetch = false;
    foreach (string raw in lines) {
        string line = raw.Trim();
        if (line.StartsWith("[") && line.EndsWith("]")) {
            inFetch = line.Equals("[DLISFetch]", StringComparison.OrdinalIgnoreCase);
            continue;
        }
        if (inFetch && line.StartsWith("localonly", StringComparison.OrdinalIgnoreCase)) {
            int eq = line.IndexOf('=');
            if (eq < 0 || line.Substring(eq + 1).Trim().Equals("true", StringComparison.OrdinalIgnoreCase)) return true;
        }
    }
    return false;
}

//12 End
// 13 Assembler que data handling
private void CalculateProductionShortfalls(List<IMyAssembler> assemblers)
{
    // 13.1 Wipe the old shortage tracking list completely clean at the start of the cycle
    _productionShortfalls.Clear();
	bool factoryIsStalled = false;
    if (assemblers == null || assemblers.Count == 0) return;
    // 13.2 Loop through every assembler found on our grid construct
    for (int a = 0; a < assemblers.Count; a++) {
        IMyAssembler asm = assemblers[a];
        // 13.2.A Skip it if it's broken, turned off, or has our !manual ignore tag
        if (asm == null || !asm.IsFunctional || !asm.Enabled || HasManualTag(asm.CustomName) || !string.IsNullOrWhiteSpace(asm.CustomData)) continue;
        // 13.2.B If the queue is empty, this assembler is happy. Move to the next one.
        if (asm.IsQueueEmpty) continue;
        // 13.2.C Get physical Inventory Slot 0 (the raw material input side)
        IMyInventory inputInv = asm.GetInventory(0);
        if (inputInv == null) continue;
        // 13.2.D If it has work queued but its input inventory volume is practically empty (less than 0.001 Liters), it is stalled!
        if (!asm.IsProducing) {
		// 13.2.E Clear our local reusable script buffer and dump the assembler's active queue into it
		_asmQueueBuffer.Clear();
        asm.GetQueue(_asmQueueBuffer);       
// 13.3  Assembler Queue reading stuff
for (int q = 0; q < _asmQueueBuffer.Count; q++) {	
    if (q > 10) { break; }
    MyProductionItem queueItem = _asmQueueBuffer[q];
    string itemName = queueItem.BlueprintId.SubtypeId.ToString();
    double amountRemaining = (double)queueItem.Amount;
    // 13.3.A. Log the physical component shortage to display on the LCD
    _productionShortfalls[itemName] = (_productionShortfalls.ContainsKey(itemName) ? _productionShortfalls[itemName] : 0) + amountRemaining;
    // 13.3.B. NEW: Multiply out the component queue into raw ingot deficits
    if (_modBlueprintCosts.ContainsKey(itemName)) {
    var ingredients = _modBlueprintCosts[itemName];
		foreach (var ingredient in ingredients) {
			string ingotName = ingredient.Key;
			double totalIngotDeficit = ingredient.Value * amountRemaining;
			_productionShortfalls[ingotName] = (_productionShortfalls.ContainsKey(ingotName) ? _productionShortfalls[ingotName] : 0) + totalIngotDeficit;
		}
	}
}
			factoryIsStalled = true;
		}
	}
// 13.4 Data parser - Fixed to isolate targets from blueprints
if (factoryIsStalled && !string.IsNullOrWhiteSpace(Me.CustomData)) {
    string cleanMeData = Me.CustomData.Replace("\r", "");
    string[] lines = cleanMeData.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
    bool readingTargets = false;
    foreach (var line in lines) {
        string trimmed = line.Trim();
        // 13.4.A Toggle reading modes based on headers
        if (trimmed.Equals("[DLISTargets]", StringComparison.OrdinalIgnoreCase)) {
            readingTargets = true;
            continue;
        }
        if (trimmed.StartsWith("[") && !trimmed.Equals("[DLISTargets]", StringComparison.OrdinalIgnoreCase)) {
            readingTargets = false; 
            continue;
        }
        // 13.4.B Only process ingot stock targets if we are inside the target block
        if (readingTargets) {
            int eqIdx = trimmed.IndexOf('=');
            if (eqIdx == -1) continue;
            string ingotName = trimmed.Substring(0, eqIdx).Trim();
            double targetAmount = 0;
            if (!double.TryParse(trimmed.Substring(eqIdx + 1).Trim(), out targetAmount)) continue;
            // 13.4.C Safeguarded warehouse supply tracking
			double currentStock = _actualIngotCounts.ContainsKey(ingotName) ? _actualIngotCounts[ingotName] : 0.0;
			if (currentStock < targetAmount) {
				_productionShortfalls[ingotName] = targetAmount - currentStock;
			}
        }
    }
}
// 13.4.D Execute the template scanner if the user passed the scan argument command
if (Storage == "scan") {
    GenerateCustomDataTemplate();
}	
}//End 13

// 14. Custom Blueprint Dictionary Parser
private void ParseModRegistryFromCustomData() {
    string cd = Me.CustomData.Replace("\r", "");
    if (string.IsNullOrWhiteSpace(cd) || cd.IndexOf("[DLISModBlueprints]", StringComparison.OrdinalIgnoreCase) < 0) return;
    _modBlueprintCosts.Clear();
    _isModRegistryLoaded = true;
    string[] lines = cd.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
    foreach (var line in lines) {
        if (line.Contains("[DLISModBlueprints]")) continue;
        int eqIdx = line.IndexOf('=');
        if (eqIdx == -1) continue;
        string bpName = line.Substring(0, eqIdx).Trim();
        string ingredientsPart = line.Substring(eqIdx + 1).Trim();
        var costs = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        string[] pairs = ingredientsPart.Split(',');
        foreach (var pair in pairs) {
            int colonIdx = pair.IndexOf(':');
            if (colonIdx == -1) continue;
            string ingotName = pair.Substring(0, colonIdx).Trim();
            double cost = 0;
            if (double.TryParse(pair.Substring(colonIdx + 1).Trim(), out cost)) {
                costs[ingotName] = cost;
            }
        }
        if (costs.Count > 0) _modBlueprintCosts[bpName] = costs;
    }
} // End 14

// 15. AUTOMATED TEMPLATE GENERATOR (SCAN ENGINE)
// Scans active assembler queues and outputs a raw text blueprint
// configuration template into the Programmable Block's Custom Data.
private void GenerateCustomDataTemplate() {
    var scanTargets = new List<IMyAssembler>();
    GridTerminalSystem.GetBlocksOfType(scanTargets, b => b.IsFunctional && b.CubeGrid != null && string.IsNullOrWhiteSpace(b.CustomData));
    string existingData = Me.CustomData ?? "";
    var sb = new System.Text.StringBuilder();
    var addedBlueprints = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    if (!string.IsNullOrWhiteSpace(existingData)) {
        sb.AppendLine(existingData.TrimEnd());
    } else {
        sb.AppendLine("[DLISModBlueprints]");
    }
    var scanBuffer = new List<MyProductionItem>();
    foreach (var asm in scanTargets) {
        scanBuffer.Clear();
        asm.GetQueue(scanBuffer);
        for (int q = 0; q < scanBuffer.Count; q++) {
            string bpName = scanBuffer[q].BlueprintId.SubtypeId.ToString();
            if (existingData.IndexOf(bpName + "=", StringComparison.OrdinalIgnoreCase) < 0 && addedBlueprints.Add(bpName)) {
                sb.AppendLine($"{bpName}=Iron:0,Nickel:0,Silicon:0,Cobalt:0,Silver:0,Gold:0,Platinum:0,Uranium:0");
            }
        }
    }
    Me.CustomData = sb.ToString();
    Storage = "";
    Echo("SCAN REPORT GENERATED! Open Custom Data.");
} //End 15

// 16. SMART STRING MATCHING PARSER (Workshop Rule-Enforcement Pass)
private bool IsSmartItemMatch(string userInputText, MyInventoryItem gameItem) {
    string rawInputLower = userInputText.Trim().ToLower();
    string cleanType = gameItem.Type.TypeId.ToString().ToLower();
    string cleanSubtype = gameItem.Type.SubtypeId.ToString().ToLower();
    // Gravel alias (vanilla Gravel is TypeId = Ingot, SubtypeId = Stone)
    if (rawInputLower == "gravel" || rawInputLower == "gravel ingot") {
        return cleanType.Contains("ingot") && (cleanSubtype == "stone" || cleanSubtype == "gravel");
    }
    // RULE 1: STRICT TYPE PROTECTION GATES
    // If they explicitly typed "ore", block anything that isn't raw ore
    if (rawInputLower.EndsWith("ore") && !cleanType.Contains("ore")) return false;
    // If they explicitly typed "ingot", block anything that isn't refined bars/powder
    if (rawInputLower.EndsWith("ingot") && !cleanType.Contains("ingot")) return false;
    // If they explicitly typed "component" or "plate", block raw materials entirely
    if ((rawInputLower.EndsWith("component") || rawInputLower.EndsWith("plate")) && !cleanType.Contains("component")) return false;
    // RULE 2: UNIVERSAL STRING SCRUBBING
    string cleanInput = rawInputLower;
    if (cleanInput.EndsWith("ore")) cleanInput = cleanInput.Substring(0, cleanInput.Length - 3).Trim();
    if (cleanSubtype.EndsWith("ore")) cleanSubtype = cleanSubtype.Substring(0, cleanSubtype.Length - 3).Trim();
    if (cleanInput.EndsWith("ingot")) cleanInput = cleanInput.Substring(0, cleanInput.Length - 5).Trim();
    if (cleanSubtype.EndsWith("ingot")) cleanSubtype = cleanSubtype.Substring(0, cleanSubtype.Length - 5).Trim();
    // RULE 3: GRID COMPONENT LAYER
    if (cleanType.Contains("component")) {
        if (cleanInput.EndsWith("component")) cleanInput = cleanInput.Substring(0, cleanInput.Length - 9).Trim();
        if (cleanInput.EndsWith("plate") && !cleanSubtype.EndsWith("plate")) cleanInput = cleanInput.Substring(0, cleanInput.Length - 5).Trim();
        if (cleanInput.EndsWith("tube") && !cleanSubtype.EndsWith("tube")) cleanInput = cleanInput.Substring(0, cleanInput.Length - 4).Trim();
        string flatInput = cleanInput.Replace(" ", "").Replace("_", "").Replace("-", "");
        string flatSubtype = cleanSubtype.Replace(" ", "").Replace("_", "").Replace("-", "");
        return flatSubtype.Contains(flatInput);
    }
    // RULE 4: THE "READ THE MANUAL" UNIVERSAL FALLBACK
    string flatFallbackInput = cleanInput.Replace(" ", "").Replace("_", "").Replace("-", "");
	string flatFallbackSubtype = cleanSubtype.Replace(" ", "").Replace("_", "").Replace("-", "");
	return flatFallbackSubtype.Equals(flatFallbackInput);
} // End 16

// 17 DLIS Stop Engine
private void ProcessMachineStopRules() {
    if (_cachedStopMachines.Count == 0) return;
    for (int m = 0; m < _cachedStopMachines.Count; m++) {
        var machine = _cachedStopMachines[m];
        if (machine == null || !machine.IsFunctional || HasManualTag(machine.CustomName)) continue;
        string[] lines = machine.CustomData.Replace("\r", "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var stopLimits = ParseConfigSection(lines, "[DLISStop]");
        if (stopLimits.Count == 0) continue;
        bool shouldShutDown = false;
        bool allSafelyBelowResume = true;
        int resumePctVal;
        double resumeRatio = stopLimits.TryGetValue("resumepct", out resumePctVal)
            ? Math.Max(0.01, Math.Min(0.99, resumePctVal / 100.0))
            : 0.90;
        foreach (var kvp in stopLimits) {
            string key = kvp.Key; // Already lowercased by ParseConfigSection
            if (key == "resumepct") continue;
            int maxCap = kvp.Value;
            double currentAmount = 0.0;
            if (key.EndsWith("fillpct")) {
                string prefix = key.Substring(0, key.Length - 7).Trim();
                string targetTag = string.IsNullOrEmpty(prefix) ? "[Ore]" : NormalizeVaultTag(prefix);
                VolumeTracker stats;
                if (tagStats.TryGetValue(targetTag, out stats) && stats.MaxVolume > 0f) {
                    currentAmount = (stats.CurrentVolume / stats.MaxVolume) * 100f;
                }
            } else if (key == "gravel" || key == "gravel ingot") {
                _actualIngotCounts.TryGetValue("Stone", out currentAmount);
            } else if (key.EndsWith("ore")) {
                string cleanOre = key.Substring(0, key.Length - 3).Trim();
                _actualOreCounts.TryGetValue(cleanOre, out currentAmount);
            } else if (key.EndsWith("ingot")) {
                string cleanIngot = key.Substring(0, key.Length - 5).Trim();
                _actualIngotCounts.TryGetValue(cleanIngot, out currentAmount);
            } else {
                double ing = 0.0, ore = 0.0;
                _actualIngotCounts.TryGetValue(key, out ing);
                _actualOreCounts.TryGetValue(key, out ore);
                currentAmount = Math.Max(ing, ore);
            }
            if (currentAmount >= maxCap) shouldShutDown = true;
            if (currentAmount > maxCap * resumeRatio) allSafelyBelowResume = false;
        }
        if (shouldShutDown && machine.Enabled) {
            machine.Enabled = false;
        } else if (!shouldShutDown && allSafelyBelowResume && !machine.Enabled) {
            machine.Enabled = true;
        }
    }
} //End 17