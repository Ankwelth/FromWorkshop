const string SCRIPT_VERSION = "v1.0.2";
/* Mega-Base Safe Multi-LCD Companion
--- Daya's Lightweight Inventory Display (DLID) ---

=== QUICK SETUP ===
1. Load into a Programmable Block. Automatically adds [DLID] to its name.
2. Add [DLID] to any LCD Panel's name (or [DLID:0] for Cockpit/PB multi-screens).
3. Configure the LCD's Custom Data using the [DLID] header below.

=== LCD CUSTOM DATA OPTIONS ===
[DLID]
Vault = [Component], [Ingot]   (DLIS vault tags to scan; leave blank for all primary vaults)
Preset = VanillaIngots         (Optional: VanillaIngots | VanillaOres | VanillaComponents - auto-enables ShowZero)
Filter = Steel Plate, Motor    (Optional DLISFetch-style search; combines with Preset if both are used)
Title = INGOTS & METALS        (Optional custom header banner)
Mode = AutoPage                (Scroll | AutoPage | Static)
Page = 1                       (Page number when Mode = Static, for side-by-side LCD walls)
Speed = 2                      (Lines per cycle for Scroll, or cycles per flip for AutoPage)
Sort = Amount                  (Amount | Name)
ShowZero = false               (true = pin 0-count items from your Filter/Preset list)
Header = true                  (false = hide title/fill bar to maximize item lines)
*/

// === USER CONFIGURATION ===
int MAX_INSTRUCTIONS_PER_TICK = 15000; // Strict ceiling (SE hard limit is 50,000)
int TICKS_BETWEEN_FULL_SCANS = 3;      // Wait cycles (~1.6s each) after rendering before rescanning
bool SHOW_DIAGNOSTICS = false;         // Show phase and instruction telemetry in PB terminal
// ==========================================

enum EnginePhase { IdleWait, ScanningVaults, RenderingDisplays }
EnginePhase _phase = EnginePhase.ScanningVaults;

int _idleCounter = 0;
int _scanCursor = 0;
int _renderCursor = 0;
long _lastGridChecksum = 0;
bool _isCacheDirty = true;
int _lastActivePBs = 0;

List<CachedVault> _cachedVaults = new List<CachedVault>();
List<CachedDisplay> _cachedDisplays = new List<CachedDisplay>();
List<MyInventoryItem> _itemBuffer = new List<MyInventoryItem>();

Dictionary<string, Dictionary<MyItemType, double>> _buildingVaultTallies = new Dictionary<string, Dictionary<MyItemType, double>>(StringComparer.OrdinalIgnoreCase);
Dictionary<string, Dictionary<MyItemType, double>> _activeVaultTallies = new Dictionary<string, Dictionary<MyItemType, double>>(StringComparer.OrdinalIgnoreCase);
Dictionary<string, VolumeTracker> _buildingTagStats = new Dictionary<string, VolumeTracker>(StringComparer.OrdinalIgnoreCase);
Dictionary<string, VolumeTracker> _activeTagStats = new Dictionary<string, VolumeTracker>(StringComparer.OrdinalIgnoreCase);

Dictionary<MyItemType, ItemMeta> _itemMetaCache = new Dictionary<MyItemType, ItemMeta>();

List<DisplayRow> _rowBuffer = new List<DisplayRow>();
System.Text.StringBuilder _sb = new System.Text.StringBuilder();

static readonly string[] ALL_VAULT_TAGS = new[] {
	"[Component]", "[Ore]", "[Ingot]", "[Ice]", "[Gravel]",
	"[Food]", "[Seed]", "[Medical]", "[Ammo]", "[Equipment]", "[Overflow]"
};

static readonly string[] PRESET_INGOTS = new[] {
	"Cobalt Ingot", "Gold Ingot", "Iron Ingot", "Magnesium Ingot",
	"Nickel Ingot", "Platinum Ingot", "Silicon Ingot", "Silver Ingot", "Uranium Ingot"
};

static readonly string[] PRESET_ORES = new[] {
	"Cobalt Ore", "Gold Ore", "Iron Ore", "Magnesium Ore",
	"Nickel Ore", "Platinum Ore", "Scrap Ore", "Silicon Ore", "Silver Ore", "Uranium Ore"
};

static readonly string[] PRESET_COMPONENTS = new[] {
	"Bulletproof Glass", "Computer", "Construction", "Detector", "Display",
	"Explosives", "Girder", "Gravity Generator", "Interior Plate", "Large Tube",
	"Medical", "Metal Grid", "Motor", "Power Cell", "Radio Communication",
	"Reactor", "Small Tube", "Solar Cell", "Steel Plate", "Superconductor",
	"Thrust", "Zone Chip"
};

public Program() {
	Runtime.UpdateFrequency = UpdateFrequency.Update100;
	// Self Name Badging
    var pbScreen = Me.GetSurface(0);
    if (pbScreen != null) {
        pbScreen.ContentType = ContentType.TEXT_AND_IMAGE;
        pbScreen.Font = "Monospace";
        pbScreen.FontSize = 1.4f;
        pbScreen.Alignment = TextAlignment.CENTER;
        pbScreen.WriteText($"\nDLID {SCRIPT_VERSION}\nACTIVE", false);
    }
	InitStatsDict(_buildingTagStats);
	InitStatsDict(_activeTagStats);
	ResetBuildingTallies();
}

public void Main(string argument, UpdateType updateSource) {
	if (argument.Equals("reset", StringComparison.OrdinalIgnoreCase) || argument.Equals("clear", StringComparison.OrdinalIgnoreCase)) {
		_isCacheDirty = true;
		_itemMetaCache.Clear();
		_phase = EnginePhase.ScanningVaults;
		_scanCursor = 0;
		_renderCursor = 0;
		ResetBuildingTallies();
		Echo("Cache and item metadata cleared.");
		return;
	}

	if (Me.CustomName.IndexOf("DLID", StringComparison.OrdinalIgnoreCase) < 0) {
		Me.CustomName += " [DLID]";
	}

	List<IMyProgrammableBlock> activePBs = new List<IMyProgrammableBlock>();
	GridTerminalSystem.GetBlocksOfType(activePBs, pb =>
	pb.IsFunctional && pb.Enabled && pb.CubeGrid != null &&
	pb.CustomName.IndexOf("DLID", StringComparison.OrdinalIgnoreCase) >= 0);

	if (activePBs.Count != _lastActivePBs) _isCacheDirty = true;
	_lastActivePBs = activePBs.Count;

	if (activePBs.Count > 1) {
		activePBs.Sort((x, y) => x.EntityId.CompareTo(y.EntityId));
		if (activePBs[0].EntityId != Me.EntityId) {
			Echo("Cooperative Mode: Sleeping.");
			return;
		}
	}

	if (_phase == EnginePhase.ScanningVaults && _scanCursor == 0) {
		CheckAndRebuildCache();
	}

	if (_phase == EnginePhase.IdleWait) {
		_idleCounter++;
		if (_idleCounter >= TICKS_BETWEEN_FULL_SCANS) {
			_idleCounter = 0;
			_scanCursor = 0;
			ResetBuildingTallies();
			_phase = EnginePhase.ScanningVaults;
		}
	}
	else if (_phase == EnginePhase.ScanningVaults) {
		StepVaultScan();
	}
	else if (_phase == EnginePhase.RenderingDisplays) {
		StepDisplayRender();
	}

	if (SHOW_DIAGNOSTICS) {
		Echo($"Phase: {_phase} | Vaults: {_cachedVaults.Count} | LCDs: {_cachedDisplays.Count}");
	}
	Echo($"DLID Active [{_phase}] ({Runtime.CurrentInstructionCount}/{MAX_INSTRUCTIONS_PER_TICK} instr)");
}

// ==========================================
// 1. MULTI-TICK VAULT INVENTORY HARVESTER
// ==========================================
private void StepVaultScan() {
	int total = _cachedVaults.Count;
	if (total == 0) {
		CommitTallies();
		_renderCursor = 0;
		_phase = EnginePhase.RenderingDisplays;
		return;
	}

	while (_scanCursor < total) {
		if (Runtime.CurrentInstructionCount >= MAX_INSTRUCTIONS_PER_TICK) return;

		var vault = _cachedVaults[_scanCursor];
		_scanCursor++;

		if (vault.Cargo == null || !vault.Cargo.IsFunctional) {
			_isCacheDirty = true;
			continue;
		}

		IMyInventory inv = vault.Inventory;
		if (inv == null) continue;

		float curVol = (float)inv.CurrentVolume;
		float maxVol = (float)inv.MaxVolume;

		for (int t = 0; t < vault.MatchedTags.Count; t++) {
			string tag = vault.MatchedTags[t];
			var stat = _buildingTagStats[tag];
			stat.CurrentVolume += curVol;
			stat.MaxVolume += maxVol;

			Dictionary<MyItemType, double> ensureDict;
			if (!_buildingVaultTallies.TryGetValue(tag, out ensureDict)) {
				_buildingVaultTallies[tag] = new Dictionary<MyItemType, double>();
			}
		}

		if (curVol <= 0f) continue;

		_itemBuffer.Clear();
		inv.GetItems(_itemBuffer);

		for (int i = 0; i < _itemBuffer.Count; i++) {
			var item = _itemBuffer[i];
			MyItemType type = item.Type;
			if (!_itemMetaCache.ContainsKey(type)) {
				_itemMetaCache[type] = BuildItemMeta(type);
			}
			double amt = (double)item.Amount;

			for (int t = 0; t < vault.MatchedTags.Count; t++) {
				string tag = vault.MatchedTags[t];
				var dict = _buildingVaultTallies[tag];
				double existing;
				dict[type] = (dict.TryGetValue(type, out existing) ? existing : 0.0) + amt;
			}
		}
	}

	CommitTallies();
	_renderCursor = 0;
	_phase = EnginePhase.RenderingDisplays;
}

private void ResetBuildingTallies() {
	for (int i = 0; i < ALL_VAULT_TAGS.Length; i++) {
		string tag = ALL_VAULT_TAGS[i];
		if (!_buildingVaultTallies.ContainsKey(tag))
		_buildingVaultTallies[tag] = new Dictionary<MyItemType, double>();
		else
		_buildingVaultTallies[tag].Clear();

		_buildingTagStats[tag].CurrentVolume = 0f;
		_buildingTagStats[tag].MaxVolume = 0f;
	}
}

private void CommitTallies() {
	var tempTallies = _activeVaultTallies;
	_activeVaultTallies = _buildingVaultTallies;
	_buildingVaultTallies = tempTallies;

	var tempStats = _activeTagStats;
	_activeTagStats = _buildingTagStats;
	_buildingTagStats = tempStats;
}

// ==========================================
// 2. STAGGERED MULTI-LCD RENDERER
// ==========================================
private void StepDisplayRender() {
	int total = _cachedDisplays.Count;
	while (_renderCursor < total) {
		if (Runtime.CurrentInstructionCount >= MAX_INSTRUCTIONS_PER_TICK) return;

		var disp = _cachedDisplays[_renderCursor];
		_renderCursor++;

		if (disp.Block == null || !disp.Block.IsFunctional || disp.Surface == null) {
			_isCacheDirty = true;
			continue;
		}

		RenderSingleDisplay(disp);
	}

	_phase = EnginePhase.IdleWait;
}

private void RenderSingleDisplay(CachedDisplay disp) {
	Dictionary<MyItemType, double> merged = new Dictionary<MyItemType, double>();
	float curVol = 0f, maxVol = 0f;
	for (int t = 0; t < disp.TargetVaults.Count; t++) {
		string tag = disp.TargetVaults[t];
		VolumeTracker stat;
		if (_activeTagStats.TryGetValue(tag, out stat)) {
			curVol += stat.CurrentVolume;
			maxVol += stat.MaxVolume;
		}
		Dictionary<MyItemType, double> vaultItems;
		if (_activeVaultTallies.TryGetValue(tag, out vaultItems)) {
			foreach (var kvp in vaultItems) {
				double cur;
				merged[kvp.Key] = (merged.TryGetValue(kvp.Key, out cur) ? cur : 0.0) + kvp.Value;
			}
		}
	}
	_rowBuffer.Clear();
	if (disp.Filters.Count == 0) {
		foreach (var kvp in merged) {
			ItemMeta meta = _itemMetaCache[kvp.Key];
			_rowBuffer.Add(new DisplayRow { Name = meta.DisplayName, Amount = kvp.Value });
		}
	} else {
		HashSet<MyItemType> matchedTypes = new HashSet<MyItemType>();
		for (int f = 0; f < disp.Filters.Count; f++) {
			string filterToken = disp.Filters[f];
			bool foundAny = false;
			foreach (var kvp in merged) {
				ItemMeta meta = _itemMetaCache[kvp.Key];
				if (IsSmartItemMatch(filterToken, meta)) {
					foundAny = true;
					if (matchedTypes.Add(kvp.Key)) {
						_rowBuffer.Add(new DisplayRow { Name = meta.DisplayName, Amount = kvp.Value });
					}
				}
			}
			if (!foundAny && disp.ShowZero) {
				_rowBuffer.Add(new DisplayRow { Name = ToTitleCase(filterToken), Amount = 0.0 });
			}
		}

		if (disp.IncludeRest) {
			foreach (var kvp in merged) {
				if (matchedTypes.Add(kvp.Key)) {
					ItemMeta meta = _itemMetaCache[kvp.Key];
					_rowBuffer.Add(new DisplayRow { Name = meta.DisplayName, Amount = kvp.Value });
				}
			}
		}
	} //End Else
	if (disp.SortByName) {
		_rowBuffer.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
	} else {
		_rowBuffer.Sort((a, b) => {
			int cmp = b.Amount.CompareTo(a.Amount);
			return cmp != 0 ? cmp : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
		});
	}
	int maxLines = EstimateVisibleLines(disp.Surface);
	int lineChars = EstimateLineChars(disp.Surface);
	int nameColWidth = Math.Max(12, lineChars - 9);
	int headerLines = disp.ShowHeader ? 3 : 0;
	int bodyCapacity = Math.Max(1, maxLines - headerLines);
	int totalRows = _rowBuffer.Count;
	int totalPages = Math.Max(1, (int)Math.Ceiling((double)totalRows / bodyCapacity));
	int startIndex = 0;
	int currentPage = 1;
	if (disp.Mode == DisplayMode.Static) {
		currentPage = Math.Max(1, Math.Min(disp.StaticPage, totalPages));
		startIndex = (currentPage - 1) * bodyCapacity;
	} else if (disp.Mode == DisplayMode.AutoPage) {
		disp.TickAccumulator++;
		if (disp.TickAccumulator >= Math.Max(1, disp.Speed)) {
			disp.TickAccumulator = 0;
			disp.CurrentOffset++;
		}
		if (disp.CurrentOffset >= totalPages) disp.CurrentOffset = 0;
		currentPage = disp.CurrentOffset + 1;
		startIndex = disp.CurrentOffset * bodyCapacity;
	} else if (disp.Mode == DisplayMode.Scroll) {
		if (totalRows <= bodyCapacity) {
			disp.CurrentOffset = 0;
		} else {
			startIndex = disp.CurrentOffset % totalRows;
			disp.CurrentOffset = (disp.CurrentOffset + Math.Max(1, disp.Speed)) % totalRows;
		}
	}
	_sb.Clear();
	if (disp.ShowHeader) {
		string title = !string.IsNullOrEmpty(disp.CustomTitle)
		? disp.CustomTitle
		: (disp.TargetVaults.Count == ALL_VAULT_TAGS.Length ? "ALL VAULTS" : string.Join(" ", disp.TargetVaults));
		float pct = maxVol > 0f ? (curVol / maxVol) * 100f : 0f;
		if (disp.Mode == DisplayMode.Scroll && totalRows > bodyCapacity) {
			_sb.AppendLine($"{title} [{pct:F0}%] (SCROLL)");
		} else {
			_sb.AppendLine($"{title} [{pct:F0}%] P.{currentPage}/{totalPages}");
		}
		_sb.AppendLine(new string('-', lineChars));
	}
	if (totalRows == 0) {
		_sb.AppendLine("  (No matching items)");
	} else if (disp.Mode == DisplayMode.Scroll && totalRows > bodyCapacity) {
		for (int i = 0; i < bodyCapacity; i++) {
			int idx = (startIndex + i) % totalRows;
			var row = _rowBuffer[idx];
			_sb.AppendLine($"{Truncate(row.Name, nameColWidth).PadRight(nameColWidth)} {FormatQty(row.Amount),8}");
		}
	} else {
		int end = Math.Min(totalRows, startIndex + bodyCapacity);
		for (int i = startIndex; i < end; i++) {
			var row = _rowBuffer[i];
			_sb.AppendLine($"{Truncate(row.Name, nameColWidth).PadRight(nameColWidth)} {FormatQty(row.Amount),8}");
		}
	}
	disp.Surface.ContentType = ContentType.TEXT_AND_IMAGE;
	disp.Surface.Font = "Monospace";
	disp.Surface.WriteText(_sb.ToString(), false);
}
// ==========================================
// 3. ZERO-ALLOCATION CACHE & CONFIG PARSER
// ==========================================
private void CheckAndRebuildCache() {
	List<IMyCargoContainer> rawCargos = new List<IMyCargoContainer>();
	List<IMyTextSurfaceProvider> rawProviders = new List<IMyTextSurfaceProvider>();
	long checksum = 0;
	GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(null, b => {
		if (b.CubeGrid == null) return false;
		if (b is IMyCargoContainer) {
			rawCargos.Add((IMyCargoContainer)b);
			checksum ^= b.EntityId ^ ((long)b.CustomName.GetHashCode() << 16);
		}
		if (b is IMyTextSurfaceProvider && b.CustomName.IndexOf("[DLID", StringComparison.OrdinalIgnoreCase) >= 0) {
			rawProviders.Add((IMyTextSurfaceProvider)b);
			checksum ^= b.EntityId ^ ((long)b.CustomName.GetHashCode() << 8) ^ b.CustomData.GetHashCode();
		}
		return false;
	});
	if (!_isCacheDirty && checksum == _lastGridChecksum) return;
	_lastGridChecksum = checksum;
	_isCacheDirty = false;
	_cachedVaults.Clear();
	for (int i = 0; i < rawCargos.Count; i++) {
		var c = rawCargos[i];
		if (!c.IsFunctional || c.CustomName.IndexOf("!manual", StringComparison.OrdinalIgnoreCase) >= 0) continue;
		if (!string.IsNullOrWhiteSpace(c.CustomData)) continue;
		var matched = GetVaultTagsFromName(c.CustomName);
		if (matched.Count > 0) {
			_cachedVaults.Add(new CachedVault {
				Cargo = c,
				Inventory = c.GetInventory(0),
				MatchedTags = matched
			});
		}
	}
	Dictionary<string, int> oldOffsets = new Dictionary<string, int>();
	for (int i = 0; i < _cachedDisplays.Count; i++) {
		var d = _cachedDisplays[i];
		oldOffsets[$"{d.Block.EntityId}:{d.SurfaceIndex}"] = d.CurrentOffset;
	}
	_cachedDisplays.Clear();
	for (int i = 0; i < rawProviders.Count; i++) {
		var block = rawProviders[i] as IMyTerminalBlock;
		var provider = rawProviders[i];
		if (block == null || !block.IsFunctional || provider.SurfaceCount == 0) continue;
		int surfIdx = ParseSurfaceIndex(block.CustomName);
		if (surfIdx < 0 || surfIdx >= provider.SurfaceCount) surfIdx = 0;
		var surface = provider.GetSurface(surfIdx);
		if (surface == null) continue;
		var disp = ParseDisplayConfig(block, surface, surfIdx);
		int savedOffset;
		if (oldOffsets.TryGetValue($"{block.EntityId}:{surfIdx}", out savedOffset)) {
			disp.CurrentOffset = savedOffset;
		}
		_cachedDisplays.Add(disp);
	}
}
private CachedDisplay ParseDisplayConfig(IMyTerminalBlock block, IMyTextSurface surface, int surfIdx) {
	var disp = new CachedDisplay {
		Block = block,
		Surface = surface,
		SurfaceIndex = surfIdx,
		CustomTitle = null,
		Mode = DisplayMode.AutoPage,
		StaticPage = 1,
		Speed = 2,
		SortByName = false,
		ShowZero = false,
		ShowHeader = true,
		IncludeRest = false
	};
	bool explicitShowZero = false;
	string cd = (block.CustomData ?? "").Replace("\r", "");
	string[] lines = cd.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
	bool inSection = cd.IndexOf("[DLID]", StringComparison.OrdinalIgnoreCase) < 0;
	for (int i = 0; i < lines.Length; i++) {
		string line = lines[i].Trim();
		if (line.StartsWith("#") || line.StartsWith("//")) continue;
		if (line.StartsWith("[") && line.EndsWith("]")) {
			inSection = line.Equals("[DLID]", StringComparison.OrdinalIgnoreCase);
			continue;
		}
		if (!inSection) continue;
		int eq = line.IndexOf('=');
		if (eq < 0) continue;
		string key = line.Substring(0, eq).Trim().ToLower();
		string val = line.Substring(eq + 1).Trim();
		if (key == "vault" || key == "vaults") {
			string[] parts = val.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
			for (int p = 0; p < parts.Length; p++) {
				string norm = NormalizeVaultTag(parts[p]);
				if (!string.IsNullOrEmpty(norm) && !disp.TargetVaults.Contains(norm)) {
					disp.TargetVaults.Add(norm);
				}
			}
		} else if (key == "preset" || key == "presets") {
			string pNorm = val.Replace(" ", "").ToLower();
			string[] presetArr = null;
			if (pNorm.Contains("ingot")) presetArr = PRESET_INGOTS;
			else if (pNorm.Contains("ore")) presetArr = PRESET_ORES;
			else if (pNorm.Contains("comp")) presetArr = PRESET_COMPONENTS;
			if (presetArr != null) {
				for (int p = 0; p < presetArr.Length; p++) {
					if (!disp.Filters.Contains(presetArr[p])) disp.Filters.Add(presetArr[p]);
				}
				if (!explicitShowZero) disp.ShowZero = true;
			}
		} else if (key == "filter" || key == "items") {
			string[] parts = val.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
			for (int p = 0; p < parts.Length; p++) {
				string f = parts[p].Trim();
				if (!string.IsNullOrEmpty(f) && !disp.Filters.Contains(f)) disp.Filters.Add(f);
			}
		} else if (key == "title") {
			disp.CustomTitle = val;
		} else if (key == "mode") {
			if (val.Equals("scroll", StringComparison.OrdinalIgnoreCase)) disp.Mode = DisplayMode.Scroll;
			else if (val.Equals("static", StringComparison.OrdinalIgnoreCase)) disp.Mode = DisplayMode.Static;
			else disp.Mode = DisplayMode.AutoPage;
		} else if (key == "page") {
			int p;
			if (int.TryParse(val, out p)) disp.StaticPage = Math.Max(1, p);
		} else if (key == "speed") {
			int s;
			if (int.TryParse(val, out s)) disp.Speed = Math.Max(1, s);
		} else if (key == "sort") {
			disp.SortByName = val.Equals("name", StringComparison.OrdinalIgnoreCase);
		} else if (key == "showzero") {
			explicitShowZero = true;
			disp.ShowZero = val.Equals("true", StringComparison.OrdinalIgnoreCase);
		} else if (key == "header") {
			disp.ShowHeader = !val.Equals("false", StringComparison.OrdinalIgnoreCase);
		} else if (key == "includerest" || key == "showall") {
			disp.IncludeRest = val.Equals("true", StringComparison.OrdinalIgnoreCase);
		}
	}
	if (disp.TargetVaults.Count == 0) {
		disp.TargetVaults.AddRange(ALL_VAULT_TAGS);
	}
	return disp;
}
// ==========================================
// 4. DLIS-COMPATIBLE SMART ITEM MATCHER
// ==========================================
private ItemMeta BuildItemMeta(MyItemType type) {
	string rawType = type.TypeId.ToString().ToLower();
	string rawSub = type.SubtypeId.ToString();
	string cleanSubLower = rawSub.ToLower();
	string readable = SplitCamelCase(rawSub);
	if (rawType.Contains("ore") && !cleanSubLower.EndsWith("ore") && cleanSubLower != "ice" && cleanSubLower != "stone") {
		readable += " Ore";
	} else if (rawType.Contains("ingot") && !cleanSubLower.EndsWith("ingot")) {
		readable = cleanSubLower == "stone" ? "Gravel" : readable + " Ingot";
	}
	string scrubSub = cleanSubLower;
	if (scrubSub.EndsWith("ore")) scrubSub = scrubSub.Substring(0, scrubSub.Length - 3).Trim();
	if (scrubSub.EndsWith("ingot")) scrubSub = scrubSub.Substring(0, scrubSub.Length - 5).Trim();
	return new ItemMeta {
		DisplayName = readable,
		CleanType = rawType,
		CleanSubtype = cleanSubLower,
		FlatSubtype = scrubSub.Replace(" ", "").Replace("_", "").Replace("-", "")
	};
}
private bool IsSmartItemMatch(string userInputText, ItemMeta meta) {
	string rawInputLower = userInputText.Trim().ToLower();
	if (rawInputLower == "gravel" || rawInputLower == "gravel ingot") {
		return meta.CleanType.Contains("ingot") && (meta.CleanSubtype == "stone" || meta.CleanSubtype == "gravel");
	}
	if (rawInputLower.EndsWith("ore") && !meta.CleanType.Contains("ore")) return false;
	if (rawInputLower.EndsWith("ingot") && !meta.CleanType.Contains("ingot")) return false;
	if ((rawInputLower.EndsWith("component") || rawInputLower.EndsWith("plate")) && !meta.CleanType.Contains("component")) return false;
	string cleanInput = rawInputLower;
	if (cleanInput.EndsWith("ore")) cleanInput = cleanInput.Substring(0, cleanInput.Length - 3).Trim();
	if (cleanInput.EndsWith("ingot")) cleanInput = cleanInput.Substring(0, cleanInput.Length - 5).Trim();
	if (meta.CleanType.Contains("component")) {
		if (cleanInput.EndsWith("component")) cleanInput = cleanInput.Substring(0, cleanInput.Length - 9).Trim();
		if (cleanInput.EndsWith("plate") && !meta.CleanSubtype.EndsWith("plate")) cleanInput = cleanInput.Substring(0, cleanInput.Length - 5).Trim();
		if (cleanInput.EndsWith("tube") && !meta.CleanSubtype.EndsWith("tube")) cleanInput = cleanInput.Substring(0, cleanInput.Length - 4).Trim();
		string flatInput = cleanInput.Replace(" ", "").Replace("_", "").Replace("-", "");
		return meta.FlatSubtype.Contains(flatInput);
	}
	string flatFallback = cleanInput.Replace(" ", "").Replace("_", "").Replace("-", "");
	return meta.FlatSubtype.Equals(flatFallback);
}
// ==========================================
// 5. HELPERS & DATA STRUCTURES
// ==========================================
private void InitStatsDict(Dictionary<string, VolumeTracker> dict) {
	for (int i = 0; i < ALL_VAULT_TAGS.Length; i++) {
		dict[ALL_VAULT_TAGS[i]] = new VolumeTracker();
	}
}
private List<string> GetVaultTagsFromName(string name) {
    List<string> tags = new List<string>();
	string lower = name.ToLower();
	if (lower.Contains("[component]") || lower.Contains("[components]")) tags.Add("[Component]");
	if (lower.Contains("[ore]") || lower.Contains("[ores]")) tags.Add("[Ore]");
	if (lower.Contains("[ingot]") || lower.Contains("[ingots]")) tags.Add("[Ingot]");
	if (lower.Contains("[ice]")) tags.Add("[Ice]");
	if (lower.Contains("[gravel]")) tags.Add("[Gravel]");
	if (lower.Contains("[food]")) tags.Add("[Food]");
	if (lower.Contains("[seed]") || lower.Contains("[seeds]")) tags.Add("[Seed]");
	if (lower.Contains("[medical]") || lower.Contains("[med]")) tags.Add("[Medical]");
	if (lower.Contains("[ammo]")) tags.Add("[Ammo]");
	if (lower.Contains("[equipment]") || lower.Contains("[tools]") || lower.Contains("[weapons]")) tags.Add("[Equipment]");
	if (lower.Contains("[overflow]")) tags.Add("[Overflow]");
	return tags;
}
private string NormalizeVaultTag(string raw) {
	string t = raw.Trim().ToLower();
	if (!t.StartsWith("[")) t = "[" + t + "]";
	if (t == "[ores]") return "[Ore]";
	if (t == "[ingots]") return "[Ingot]";
	if (t == "[components]") return "[Component]";
	if (t == "[seeds]") return "[Seed]";
	if (t == "[med]") return "[Medical]";
	if (t == "[tools]" || t == "[weapons]") return "[Equipment]";
	if (t == "[ammos]") return "[Ammo]";
	for (int i = 0; i < ALL_VAULT_TAGS.Length; i++) {
		if (ALL_VAULT_TAGS[i].Equals(t, StringComparison.OrdinalIgnoreCase)) return ALL_VAULT_TAGS[i];
	}
	return null;
}
private int ParseSurfaceIndex(string name) {
	int idx = name.IndexOf("[DLID:", StringComparison.OrdinalIgnoreCase);
	if (idx < 0) return 0;
	int end = name.IndexOf(']', idx);
	if (end < 0) return 0;
	string numStr = name.Substring(idx + 6, end - (idx + 6)).Trim();
	int surf;
	return int.TryParse(numStr, out surf) ? surf : 0;
}
private int EstimateVisibleLines(IMyTextSurface surface) {
	float height = surface.SurfaceSize.Y;
	float fontSize = Math.Max(0.1f, surface.FontSize);
	float padding = surface.TextPadding / 100f;
	float usableHeight = height * (1f - padding * 2f);
	return Math.Max(3, (int)(usableHeight / (28.8f * fontSize)));
}
private int EstimateLineChars(IMyTextSurface surface) {
	float width = surface.SurfaceSize.X;
	float fontSize = Math.Max(0.1f, surface.FontSize);
	float padding = surface.TextPadding / 100f;
	float usableWidth = width * (1f - padding * 2f);
	return Math.Max(22, (int)(usableWidth / (18.8f * fontSize)));
}
private string FormatQty(double val) {
	if (val >= 1000000.0) return $"{val / 1000000.0:F2}M";
	if (val >= 10000.0) return $"{val / 1000.0:F1}k";
	return $"{val:N0}";
}
private string Truncate(string s, int max) {
	return s.Length <= max ? s : s.Substring(0, max - 1) + ".";
}
private string SplitCamelCase(string input) {
	if (string.IsNullOrEmpty(input)) return input;
	var sb = new System.Text.StringBuilder(input.Length + 6);
	char lastOut = '\0';
	for (int i = 0; i < input.Length; i++) {
		char c = input[i];
		if (c == '_' || c == ' ') {
			if (lastOut != ' ' && lastOut != '\0') { sb.Append(' '); lastOut = ' '; }
			continue;
		}
		if (i > 0 && lastOut != ' ') {
			char prev = input[i - 1];
			bool upperAfterLower = char.IsUpper(c) && char.IsLower(prev);
			bool digitTransition = char.IsDigit(c) != char.IsDigit(prev) && prev != '_' && prev != ' ';
			if (upperAfterLower || digitTransition) {
				sb.Append(' ');
				lastOut = ' ';
			}
		}
		sb.Append(c);
		lastOut = c;
	}
	return sb.ToString().Trim();
}
private string ToTitleCase(string input) {
	if (string.IsNullOrEmpty(input)) return input;
	return char.ToUpper(input[0]) + input.Substring(1);
}
enum DisplayMode { AutoPage, Scroll, Static }
class VolumeTracker { public float CurrentVolume = 0f; public float MaxVolume = 0f; }
class CachedVault { public IMyCargoContainer Cargo; public IMyInventory Inventory; public List<string> MatchedTags; }
struct ItemMeta { public string DisplayName; public string CleanType; public string CleanSubtype; public string FlatSubtype; }
struct DisplayRow { public string Name; public double Amount; }
class CachedDisplay {
	public IMyTerminalBlock Block;
	public IMyTextSurface Surface;
	public int SurfaceIndex;
	public string CustomTitle;
	public List<string> TargetVaults = new List<string>();
	public List<string> Filters = new List<string>();
	public DisplayMode Mode;
	public int StaticPage;
	public int Speed;
	public bool SortByName;
	public bool ShowZero;
	public bool ShowHeader;
	public bool IncludeRest;
	public int CurrentOffset = 0;
	public int TickAccumulator = 0;
}