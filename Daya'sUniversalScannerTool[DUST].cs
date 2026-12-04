/* v1.2
   DUST - Daya's Universal Scanning Tool
   Tactile Component, Recipe Blueprint, Conveyor & Power Diagnostic Utility

   === DUST QUICK-START CHEATSHEET ===
   1. Load this script into a dedicated Programmable Block.
   2. Type an Argument into the Programmable Block and click [Run]:

      scan              -> Scans blocks tagged [ScanMe], [ScanCargo], [ScanMachine], or [ScanNet] on local construct.
      scan:<Name>       -> Directly inspects any local block matching <Name> (Type/Subtype, Inventory & Queue).
      scandeep          -> Same as 'scan', but reaches across locked Connectors to docked grids.
      scandeep:<Name>   -> Directly inspects any block matching <Name> across locked Connectors.
      net[:<Hub>]       -> Traces two-way conveyor connectivity from <Hub> (or [ScanNet] block) locally.
      netdeep[:<Hub>]   -> Traces two-way conveyor connectivity across locked Connectors to docked grids.
      power             -> Audits active power draw across the grid (including modded blocks).
      powerfull         -> Briefly wakes all blocks (6 ticks) to measure full-load draw, then restores states.

   3. Optional Block Name Tags (for 'scan' / 'scandeep' without :<Name>):
      [ScanMe]          -> Block TypeId and SubtypeId.
      [ScanCargo]       -> Inventory items (TypeId, SubtypeId, and quantity).
      [ScanMachine]     -> Queued Blueprint IDs in an Assembler or Refinery.
      [ScanNet]         -> Hub block for local conveyor traceroute.
      [ScanNetDeep]     -> Hub block for cross-connector conveyor traceroute.

   4. Open this Programmable Block's [Custom Data] box to read your generated report!
   =================================== */
private string _lastArgument = "";
private string _directScanFilter = "";
private bool _isPowerTestActive = false;
private int _powerTestTicks = 0;
private Dictionary<long, bool> _savedBlockStates = new Dictionary<long, bool>();

public Program() {
    Runtime.UpdateFrequency = UpdateFrequency.None;
    Echo("DUST v1.2 Ready.\nCommands: 'scan[:<Name>]', 'scandeep[:<Name>]',\n'net[:<Hub>]', 'netdeep[:<Hub>]', 'power', 'powerfull'.");
}

public void Main(string argument, UpdateType updateSource) {
    if (_isPowerTestActive) {
        _powerTestTicks++;
        if (_powerTestTicks >= 6) {
            CompleteFullPowerAudit();
        }
        return;
    }

    _lastArgument = (argument ?? "").Trim();
    _directScanFilter = "";

    if (_lastArgument.Length == 0) {
        Echo("No command given.\nUse: 'scan', 'scan:<Name>', 'power', or 'powerfull'.");
        return;
    }

    if (_lastArgument.Equals("powerfull", StringComparison.OrdinalIgnoreCase)) {
        StartFullPowerAudit();
        return;
    }

    if (_lastArgument.Equals("power", StringComparison.OrdinalIgnoreCase)) {
        var sb = new System.Text.StringBuilder();
        var allBlocks = new List<IMyTerminalBlock>();
        GridTerminalSystem.GetBlocks(allBlocks);
        int count = 0;
        AppendPowerDrawAudit(sb, allBlocks, ref count);
        Me.CustomData = sb.ToString();
        Echo("SUCCESS: Power draw report written to Custom Data!");
        return;
    }
    if (_lastArgument.StartsWith("scandeep", StringComparison.OrdinalIgnoreCase) ||
        _lastArgument.StartsWith("scan", StringComparison.OrdinalIgnoreCase)) {
        bool deep = _lastArgument.StartsWith("scandeep", StringComparison.OrdinalIgnoreCase);
        int colonIdx = _lastArgument.IndexOf(':');
        _directScanFilter = colonIdx >= 0 ? _lastArgument.Substring(colonIdx + 1).Trim() : "";
        ExecuteTactileScan(deep);
        return;
    }
	if (_lastArgument.StartsWith("net", StringComparison.OrdinalIgnoreCase)) {
		bool deep = _lastArgument.StartsWith("netdeep", StringComparison.OrdinalIgnoreCase);
		int colonIdx = _lastArgument.IndexOf(':');
		_directScanFilter = colonIdx >= 0 ? _lastArgument.Substring(colonIdx + 1).Trim() : "";

		var sb = new System.Text.StringBuilder();
		var allBlocks = new List<IMyTerminalBlock>();
		GridTerminalSystem.GetBlocks(allBlocks);
		int count = 0;
		AppendConveyorNetworkAudit(sb, allBlocks, ref count, deep);
		Me.CustomData = sb.ToString();
		Echo(count > 0 ? "SUCCESS: Conveyor audit written to Custom Data!" : "No matching inventory block found for conveyor audit.");
		return;
	}
    Echo($"Unknown command '{_lastArgument}'.\nValid: 'scan', 'scan:<Name>', 'power', 'powerfull'.");
}
// Tactile Scanner Module
private void ExecuteTactileScan(bool includeDocked = false)
{
	System.Text.StringBuilder sb = new System.Text.StringBuilder();
	sb.AppendLine("=================================================================");
	sb.AppendLine("===        UNIVERSAL GRID COMPONENT & BLUEPRINT REPORT        ===");
	sb.AppendLine($"=== Generated on: {DateTime.Now,-42} ===");
	sb.AppendLine("=================================================================");
	sb.AppendLine();
	List<IMyTerminalBlock> taggedBlocks = new List<IMyTerminalBlock>();
	GridTerminalSystem.GetBlocks(taggedBlocks);
	int scannedBlocksCount = 0;
	List<MyInventoryItem> invBuffer = new List<MyInventoryItem>();
	List<MyProductionItem> prodBuffer = new List<MyProductionItem>();
		for (int i = 0; i < taggedBlocks.Count; i++)
		{
		var block = taggedBlocks[i];
		if (block == null || (!includeDocked && !block.IsSameConstructAs(Me))) continue;
		string name = block.CustomName;
		bool matchesDirect = !string.IsNullOrEmpty(_directScanFilter) &&
							 name.IndexOf(_directScanFilter, StringComparison.OrdinalIgnoreCase) >= 0;
		bool hasScanMe = matchesDirect || name.IndexOf("[ScanMe]", StringComparison.OrdinalIgnoreCase) >= 0;
		bool hasScanCargo = matchesDirect || name.IndexOf("[ScanCargo]", StringComparison.OrdinalIgnoreCase) >= 0;
		bool hasScanMachine = (matchesDirect && block is IMyProductionBlock) ||
							  name.IndexOf("[ScanMachine]", StringComparison.OrdinalIgnoreCase) >= 0;


		if (!hasScanMe && !hasScanCargo && !hasScanMachine) continue;

		scannedBlocksCount++;
		string gridTag = (includeDocked && block.CubeGrid != Me.CubeGrid) ? $" [{block.CubeGrid.CustomName}]" : "";
		sb.AppendLine($"-----------------------------------------------------------------");
		sb.AppendLine($"Target Block: '{name}'{gridTag}");
		
// 1. [ScanMe] Execution Layer
string typeString = block.BlockDefinition.TypeIdString.Replace("MyObjectBuilder_", "");
string subtypeString = block.BlockDefinition.SubtypeName;
sb.AppendLine($"  • Block Type Class : {typeString}");
sb.AppendLine($"  • Block Subtype ID : {subtypeString}");

// 2. [ScanCargo] Execution Layer
if (hasScanCargo && block.HasInventory)
{
    sb.AppendLine("  • Inventory Contents Matrix:");
    HashSet<string> uniqueItems = new HashSet<string>();

    for (int invIdx = 0; invIdx < block.InventoryCount; invIdx++)
    {
        invBuffer.Clear();
        block.GetInventory(invIdx).GetItems(invBuffer);

        for (int k = 0; k < invBuffer.Count; k++)
        {
            var item = invBuffer[k];
            string itemType = item.Type.TypeId.ToString().Replace("MyObjectBuilder_", "");
            string itemSubtype = item.Type.SubtypeId.ToString();
            string quantity = ((double)item.Amount).ToString("N0");

            string itemLine = $"    -> SubtypeId: {itemSubtype,-20} | TypeId: {itemType,-15} | Qty: {quantity}";
            uniqueItems.Add(itemLine);
        }
    }

    if (uniqueItems.Count == 0) sb.AppendLine("    [Inventory is currently empty]");
    else
    {
        foreach (var line in uniqueItems) sb.AppendLine(line);
    }
}

// 3. [ScanMachine] Execution Layer (Blueprints)
if (hasScanMachine)
{
    var productionBlock = block as IMyProductionBlock;
    if (productionBlock != null)
    {
        sb.AppendLine("  • Active Production Blueprint Queue:");
        prodBuffer.Clear();
        productionBlock.GetQueue(prodBuffer);

        if (prodBuffer.Count == 0) sb.AppendLine("    [Production queue is currently empty]");
        else
        {
            for (int q = 0; q < prodBuffer.Count; q++)
            {
                var queueItem = prodBuffer[q];
                string bpType = queueItem.BlueprintId.TypeId.ToString().Replace("MyObjectBuilder_", "");
                string bpSubtype = queueItem.BlueprintId.SubtypeId.ToString();
                string count = ((double)queueItem.Amount).ToString("N0");

                sb.AppendLine($"    -> BlueprintSubtype: {bpSubtype,-20} | Class: {bpType,-15} | Remaining: {count}");
            }
        }
    }
    else
    {
        sb.AppendLine("  • [ScanMachine Warning] Block does not feature a production assembly queue layout.");
    }
	}
		sb.AppendLine();
	}
	if (scannedBlocksCount == 0)
	{
sb.AppendLine("SCAN NOTICE: No matching terminal blocks found with a valid [Scan...] tag.");
sb.AppendLine("Add a scan tag from the header cheatsheet to any block's name and recompile.");
}
Me.CustomData = sb.ToString();
Echo($"SUCCESS: Mapped {scannedBlocksCount} tagged target arrays.\nOpen Custom Data box to read report!");
}

private void AppendConveyorNetworkAudit(System.Text.StringBuilder sb, List<IMyTerminalBlock> allBlocks, ref int scannedBlocksCount, bool forceDeep = false) {
    IMyTerminalBlock rootBlock = null;
    bool isDeepScan = forceDeep;

    for (int i = 0; i < allBlocks.Count; i++) {
        var b = allBlocks[i];
        if (b == null || !b.IsSameConstructAs(Me) || !b.HasInventory) continue;

        if (!string.IsNullOrEmpty(_directScanFilter)) {
            if (b.CustomName.IndexOf(_directScanFilter, StringComparison.OrdinalIgnoreCase) >= 0) {
                rootBlock = b;
                break;
            }
            continue;
        }
        if (b.CustomName.IndexOf("[ScanNetDeep]", StringComparison.OrdinalIgnoreCase) >= 0) {
            rootBlock = b;
            isDeepScan = true;
            break;
        }
        if (b.CustomName.IndexOf("[ScanNet]", StringComparison.OrdinalIgnoreCase) >= 0) {
            rootBlock = b;
            break;
        }
    }

    if (rootBlock == null) return;
    scannedBlocksCount++;

    IMyInventory rootInv = rootBlock.GetInventory(rootBlock.InventoryCount - 1);
    List<string> disconnected = new List<string>();
    List<string> oneWay = new List<string>();
    int connectedCount = 0;

    for (int i = 0; i < allBlocks.Count; i++) {
        var b = allBlocks[i];
        if (b == null || b == rootBlock || !b.HasInventory) continue;
        if (!isDeepScan && !b.IsSameConstructAs(Me)) continue;

        IMyInventory targetIn = b.GetInventory(0);
        IMyInventory targetOut = b.GetInventory(b.InventoryCount - 1);

        bool canPushToTarget = rootInv.IsConnectedTo(targetIn);
        bool canPullFromTarget = targetOut.IsConnectedTo(rootInv);

        string gridTag = (isDeepScan && b.CubeGrid != rootBlock.CubeGrid) ? $" [{b.CubeGrid.CustomName}]" : "";
        string statusNote = (!b.IsFunctional ? " [DAMAGED/INCOMPLETE]" : "") + (!b.ShowInTerminal ? " [HIDDEN]" : "");

        if (!canPushToTarget && !canPullFromTarget) {
            disconnected.Add($"   - {b.CustomName}{gridTag}{statusNote}");
        } else if (canPushToTarget != canPullFromTarget) {
            string dir = canPushToTarget ? "Push-Only (Sorter blocks return)" : "Pull-Only (Sorter blocks input)";
            oneWay.Add($"   - {b.CustomName}{gridTag} ({dir}){statusNote}");
            connectedCount++;
        } else {
            connectedCount++;
        }
    }

    sb.AppendLine("=================================================================");
	string modeLabel = isDeepScan ? "DEEP / CROSS-CONNECTOR" : "LOCAL CONSTRUCT";
    sb.AppendLine($"=== CONVEYOR NETWORK AUDIT ({modeLabel}) FROM: '{rootBlock.CustomName}' ===");
    sb.AppendLine($"=== Two-Way Connected Inventories: {connectedCount,-27} ===");
    sb.AppendLine("=================================================================");

    sb.AppendLine($" • DISCONNECTED / UNREACHABLE ({disconnected.Count}):");
    if (disconnected.Count == 0) sb.AppendLine("   [None - Full grid connectivity!]");
    else foreach (var line in disconnected) sb.AppendLine(line);

    sb.AppendLine();
    sb.AppendLine($" • ONE-WAY SORTER PATHS ({oneWay.Count}):");
    if (oneWay.Count == 0) sb.AppendLine("   [None]");
    else foreach (var line in oneWay) sb.AppendLine(line);
    sb.AppendLine();
}

// Power Scanner
private void AppendPowerDrawAudit(System.Text.StringBuilder sb, List<IMyTerminalBlock> allBlocks, ref int scannedBlocksCount) {
    bool triggerFound = _lastArgument.Equals("power", StringComparison.OrdinalIgnoreCase);
    for (int i = 0; i < allBlocks.Count; i++) {
        var b = allBlocks[i];
        if (b != null && b.IsSameConstructAs(Me) && b.CustomName.IndexOf("[ScanPower]", StringComparison.OrdinalIgnoreCase) >= 0) {
            triggerFound = true;
            break;
        }
    }
    if (!triggerFound) return;
    scannedBlocksCount++;

    var consumers = new List<KeyValuePair<string, double>>();
    double totalKw = 0.0;

    for (int i = 0; i < allBlocks.Count; i++) {
        var b = allBlocks[i];
        if (b == null || !b.IsFunctional || !b.IsSameConstructAs(Me)) continue;

        double kw = ParseCurrentInputKw(b.DetailedInfo + "\n" + b.CustomInfo);
        if (kw > 0.001) {
            totalKw += kw;
            consumers.Add(new KeyValuePair<string, double>(b.CustomName, kw));
        }
    }

    consumers.Sort((a, b) => b.Value.CompareTo(a.Value));

    sb.AppendLine("=================================================================");
    sb.AppendLine($"=== POWER DRAW AUDIT (LOCAL CONSTRUCT)                        ===");
    sb.AppendLine($"=== Total Active Draw: {FormatPower(totalKw),-39} ===");
    sb.AppendLine("=================================================================");

    if (consumers.Count == 0) {
        sb.AppendLine("   [No active power consumers detected]");
    } else {
        for (int i = 0; i < consumers.Count; i++) {
            sb.AppendLine($"   {i + 1,2}. {FormatPower(consumers[i].Value),10} | {consumers[i].Key}");
        }
    }
    sb.AppendLine();
}

private double ParseCurrentInputKw(string info) {
    string[] keys = new[] { "Current Input:", "Input Power:", "Power Input:", "This generator draws:", "Required Input:", "Max Required Input:" };
	int idx = -1, keyLen = 0;
	for (int k = 0; k < keys.Length; k++) {
		idx = info.IndexOf(keys[k], StringComparison.OrdinalIgnoreCase);
		if (idx >= 0) {
			if (k == 4 && (info.IndexOf("Current Input:", StringComparison.OrdinalIgnoreCase) >= 0 ||
						   info.IndexOf("Power Input:", StringComparison.OrdinalIgnoreCase) >= 0)) {
				idx = -1;
				continue;
			}
			keyLen = keys[k].Length;
			break;
		}
	}
	if (idx < 0) return 0.0;
	int start = idx + keyLen;
	int end = info.IndexOf('\n', start);
	string valStr = (end >= 0 ? info.Substring(start, end - start) : info.Substring(start)).Trim();
    double mult = 1.0;
    if (valStr.EndsWith("GW", StringComparison.OrdinalIgnoreCase)) { mult = 1000000.0; valStr = valStr.Substring(0, valStr.Length - 2).Trim(); }
    else if (valStr.EndsWith("MW", StringComparison.OrdinalIgnoreCase)) { mult = 1000.0; valStr = valStr.Substring(0, valStr.Length - 2).Trim(); }
    else if (valStr.EndsWith("kW", StringComparison.OrdinalIgnoreCase)) { mult = 1.0; valStr = valStr.Substring(0, valStr.Length - 2).Trim(); }
    else if (valStr.EndsWith("W", StringComparison.OrdinalIgnoreCase)) { mult = 0.001; valStr = valStr.Substring(0, valStr.Length - 1).Trim(); }

    double parsed;
    return double.TryParse(valStr, out parsed) ? parsed * mult : 0.0;
}

private string FormatPower(double kw) {
    if (kw >= 1000000.0) return $"{(kw / 1000000.0):F2} GW";
    if (kw >= 1000.0) return $"{(kw / 1000.0):F2} MW";
    return $"{kw:F1} kW";
}

// Power Audit Subsystem
private void StartFullPowerAudit()
{
    _savedBlockStates.Clear();
    var allBlocks = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocks(allBlocks);

    for (int i = 0; i < allBlocks.Count; i++)
    {
        var func = allBlocks[i] as IMyFunctionalBlock;
        if (func == null || !func.IsFunctional || !func.IsSameConstructAs(Me)) continue;
        if (func is IMyProgrammableBlock || func is IMyShipConnector || func is IMyShipMergeBlock) continue;

        _savedBlockStates[func.EntityId] = func.Enabled;
        if (!func.Enabled) func.Enabled = true;
    }

    _isPowerTestActive = true;
    _powerTestTicks = 0;
    Runtime.UpdateFrequency = UpdateFrequency.Update1;
    Echo("POWER TEST RUNNING: Waking ship systems for 6 frames...");
}

private void CompleteFullPowerAudit()
{
    Runtime.UpdateFrequency = UpdateFrequency.None;
    _isPowerTestActive = false;

    var allBlocks = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocks(allBlocks);

    System.Text.StringBuilder sb = new System.Text.StringBuilder();
    sb.AppendLine("=================================================================");
    sb.AppendLine("===        FULL-LOAD POWER DRAW AUDIT (6-FRAME WAKE)          ===");
    sb.AppendLine($"=== Generated on: {DateTime.Now,-42} ===");
    sb.AppendLine("=================================================================");
    sb.AppendLine();

    int dummyCount = 0;
    _lastArgument = "power";
    AppendPowerDrawAudit(sb, allBlocks, ref dummyCount);
    _lastArgument = "";

    // Restore exact original On/Off states
    for (int i = 0; i < allBlocks.Count; i++)
    {
        var func = allBlocks[i] as IMyFunctionalBlock;
        if (func == null) continue;
        bool wasEnabled;
        if (_savedBlockStates.TryGetValue(func.EntityId, out wasEnabled) && func.Enabled != wasEnabled)
        {
            func.Enabled = wasEnabled;
        }
    }
    _savedBlockStates.Clear();

    Me.CustomData = sb.ToString();
    Echo("SUCCESS: Full-load power report written & block states restored!");
}
