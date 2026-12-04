bool autoTag = true;
bool fillSub = true;
int uMax = 100;
int iceMax = 5000;

string T_ORE = "[ore]";
string T_INGOT = "[ingot]";
string T_COMP = "[component]";
string T_AMMO = "[ammo]";
string T_TOOL = "[tool]";
string T_BTL = "[bottle]";
string T_IGN = "[ignored]";
string T_SPEC = "[special]";
string T_DISP = "[display]";

List<IMyTerminalBlock> _cnts = new List<IMyTerminalBlock>();
List<IMyTerminalBlock> _subs = new List<IMyTerminalBlock>();
List<IMyAssembler> _asms = new List<IMyAssembler>();
Dictionary<string, string> _learnedItems = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
int _clk = 0;

int cargoCount = 0;
int connectorCount = 0;
int cockpitCount = 0;
int refineryCount = 0;
int reactorCount = 0;
int gasGenCount = 0;
int assemblerCount = 0;

public Program()
{
    Runtime.UpdateFrequency = UpdateFrequency.Update100;
    LoadStorage();
}

public void Save()
{
    SaveStorage();
}

public void Main(string argument, UpdateType updateSource)
{
    _clk++;

    if (!string.IsNullOrWhiteSpace(argument))
    {
        ProcessCommand(argument.Trim());
    }

    if (_clk % 10 == 0 || _cnts.Count == 0)
    {
        RefGrid();
    }

    SortInv();

    if (fillSub)
    {
        ProcSub();
    }

    UpdDisp();
}

private void LoadStorage()
{
    string data = Me.CustomData;
    if (string.IsNullOrWhiteSpace(data)) return;
    string[] entries = data.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
    for (int i = 0; i < entries.Length; i++)
    {
        string[] parts = entries[i].Split(':');
        if (parts.Length == 2)
        {
            _learnedItems[parts[0].Trim()] = parts[1].Trim();
        }
    }
}

private void SaveStorage()
{
    System.Text.StringBuilder sb = new System.Text.StringBuilder();
    foreach (var kvp in _learnedItems)
    {
        sb.Append(kvp.Key + ":" + kvp.Value + ";");
    }
    Me.CustomData = sb.ToString();
}

private void ProcessCommand(string arg)
{
    if (arg.Equals("learn", StringComparison.OrdinalIgnoreCase))
    {
        LearnFromContainer();
    }
}

private void LearnFromContainer()
{
    List<IMyTerminalBlock> blks = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocksOfType<IMyCargoContainer>(blks);

    for (int i = 0; i < blks.Count; i++)
    {
        IMyTerminalBlock b = blks[i];
        string txt = (b.CustomName + " " + b.CustomData).ToLower();
        if (txt.Contains("[learn]"))
        {
            string targetTag = null;
            if (txt.Contains(T_ORE)) targetTag = T_ORE;
            else if (txt.Contains(T_INGOT)) targetTag = T_INGOT;
            else if (txt.Contains(T_COMP)) targetTag = T_COMP;
            else if (txt.Contains(T_AMMO)) targetTag = T_AMMO;
            else if (txt.Contains(T_TOOL)) targetTag = T_TOOL;
            else if (txt.Contains(T_BTL)) targetTag = T_BTL;
            else if (txt.Contains(T_SPEC)) targetTag = T_SPEC;

            if (targetTag != null)
            {
                IMyInventory inv = b.GetInventory();
                if (inv != null && inv.ItemCount > 0)
                {
                    List<MyInventoryItem> itms = new List<MyInventoryItem>();
                    inv.GetItems(itms);
                    for (int j = 0; j < itms.Count; j++)
                    {
                        string subId = itms[j].Type.SubtypeId.ToString();
                        _learnedItems[subId] = targetTag;
                    }
                }
            }
        }
    }
    SaveStorage();
}

private bool IsIgn(IMyTerminalBlock blk)
{
    string txt = (blk.CustomName + " " + blk.CustomData).ToLower();
    return txt.Contains(T_IGN);
}

private void RefGrid()
{
    _cnts.Clear();
    _subs.Clear();
    _asms.Clear();
    cargoCount = 0;
    connectorCount = 0;
    cockpitCount = 0;
    refineryCount = 0;
    reactorCount = 0;
    gasGenCount = 0;
    assemblerCount = 0;

    List<IMyTerminalBlock> blks = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(blks);

    for (int i = 0; i < blks.Count; i++)
    {
        IMyTerminalBlock b = blks[i];
        if (IsIgn(b)) continue;

        IMyCargoContainer c = b as IMyCargoContainer;
        IMyShipConnector con = b as IMyShipConnector;
        IMyShipController sc = b as IMyShipController;
        IMyRefinery refBlock = b as IMyRefinery;
        IMyReactor rea = b as IMyReactor;
        IMyGasGenerator gas = b as IMyGasGenerator;
        IMyAssembler asm = b as IMyAssembler;

        if (c != null)
        {
            _cnts.Add(b);
            cargoCount++;
            if (autoTag) AutoTag(c);
        }
        else if (con != null)
        {
            _cnts.Add(b);
            connectorCount++;
        }
        else if (sc != null)
        {
            _cnts.Add(b);
            cockpitCount++;
        }
        else if (refBlock != null)
        {
            refineryCount++;
        }
        else if (asm != null)
        {
            _asms.Add(asm);
            assemblerCount++;
        }
        else if (rea != null || gas != null)
        {
            _subs.Add(b);
            if (rea != null) reactorCount++;
            if (gas != null) gasGenCount++;
        }
    }
}

private void AutoTag(IMyCargoContainer c)
{
    if (!c.IsSameConstructAs(Me)) return;

    string nm = c.CustomName.ToLower();
    string dt = c.CustomData.ToLower();
    
    if (nm.Contains("[ship]") || nm.Contains("[miner]") || nm.Contains("[source]") ||
        dt.Contains("[ship]") || dt.Contains("[miner]") || dt.Contains("[source]")) 
    {
        return;
    }

    if (HasTag(nm) || HasTag(dt)) return;

    IMyInventory inv = c.GetInventory();
    if (inv == null || inv.ItemCount == 0) return;

    List<MyInventoryItem> itms = new List<MyInventoryItem>();
    inv.GetItems(itms);
    if (itms.Count <= 1) return;

    string tid = itms[0].Type.TypeId.ToString();
    string sid = itms[0].Type.SubtypeId.ToString();

    string inferredTag = GetTag(tid, sid);
    if (!string.IsNullOrEmpty(inferredTag))
    {
        c.CustomData = (c.CustomData + " " + inferredTag).Trim();
    }
}

private bool HasTag(string txt)
{
    return txt.Contains(T_ORE) || txt.Contains(T_INGOT) ||
           txt.Contains(T_COMP) || txt.Contains(T_AMMO) ||
           txt.Contains(T_TOOL) || txt.Contains(T_BTL) ||
           txt.Contains(T_SPEC) || txt.Contains(T_IGN);
}

private void SortInv()
{
    // 1. Sort standard containers, connectors, and cockpits
    for (int i = 0; i < _cnts.Count; i++)
    {
        IMyTerminalBlock src = _cnts[i];
        if (IsIgn(src)) continue;

        IMyInventory sInv = src.GetInventory();
        if (sInv == null || sInv.ItemCount == 0) continue;

        string sNm = (src.CustomName + " " + src.CustomData).ToLower();
        TransferSortedItems(sInv, sNm);
    }

    // 2. Pull strictly from Assembler OUTPUT inventories (never Input)
    for (int i = 0; i < _asms.Count; i++)
    {
        IMyAssembler asm = _asms[i];
        if (IsIgn(asm)) continue;

        // OutputInventory explicitly targets the finished goods slot (index 1)
        IMyInventory outInv = asm.OutputInventory;
        if (outInv == null || outInv.ItemCount == 0) continue;

        TransferSortedItems(outInv, "");
    }
}

private void TransferSortedItems(IMyInventory sInv, string sourceTags)
{
    List<MyInventoryItem> itms = new List<MyInventoryItem>();
    sInv.GetItems(itms);

    for (int j = itms.Count - 1; j >= 0; j--)
    {
        var itm = itms[j];
        string tid = itm.Type.TypeId.ToString();
        string sid = itm.Type.SubtypeId.ToString();

        string tTag = GetTag(tid, sid);
        if (string.IsNullOrEmpty(tTag)) continue;

        if (!string.IsNullOrEmpty(sourceTags) && sourceTags.Contains(tTag)) continue;

        IMyTerminalBlock dst = FindDst(tTag);
        if (dst != null)
        {
            IMyInventory dInv = dst.GetInventory();
            if (dInv != null)
            {
                sInv.TransferItemTo(dInv, j, stackIfPossible: true);
            }
        }
    }
}

private string GetTag(string tid, string sid)
{
    string learnedTag;
    if (_learnedItems.TryGetValue(sid, out learnedTag))
    {
        return learnedTag;
    }

    if (tid.IndexOf("Ore", StringComparison.OrdinalIgnoreCase) >= 0) return T_ORE;
    if (tid.IndexOf("Ingot", StringComparison.OrdinalIgnoreCase) >= 0) return T_INGOT;
    if (tid.IndexOf("Component", StringComparison.OrdinalIgnoreCase) >= 0) return T_COMP;
    if (tid.IndexOf("AmmoMagazine", StringComparison.OrdinalIgnoreCase) >= 0) return T_AMMO;
    if (tid.IndexOf("PhysicalGunObject", StringComparison.OrdinalIgnoreCase) >= 0) return T_TOOL;
    if (tid.IndexOf("OxygenContainerObject", StringComparison.OrdinalIgnoreCase) >= 0 || sid.IndexOf("Bottle", StringComparison.OrdinalIgnoreCase) >= 0) return T_BTL;
    return null;
}

private IMyTerminalBlock FindDst(string tag)
{
    for (int i = 0; i < _cnts.Count; i++)
    {
        IMyTerminalBlock c = _cnts[i];
        if (IsIgn(c)) continue;

        if (c is IMyShipController || c is IMyShipConnector) continue;

        string cTxt = (c.CustomName + " " + c.CustomData).ToLower();
        if (cTxt.Contains(tag))
        {
            IMyInventory inv = c.GetInventory();
            if (inv != null && !inv.IsFull) return c;
        }
    }
    return null;
}

private void ProcSub()
{
    for (int i = 0; i < _subs.Count; i++)
    {
        IMyTerminalBlock b = _subs[i];
        if (IsIgn(b)) continue;

        IMyInventory dInv = b.GetInventory();
        if (dInv == null || dInv.IsFull) continue;

        if (b is IMyReactor)
        {
            PullTB(dInv, "Ingot", "Uranium", uMax);
        }
        else if (b is IMyGasGenerator)
        {
            PullTB(dInv, "Ore", "Ice", iceMax);
        }
    }
}

private void PullTB(IMyInventory dInv, string type, string sub, int max)
{
    for (int i = 0; i < _cnts.Count; i++)
    {
        IMyTerminalBlock c = _cnts[i];
        if (IsIgn(c)) continue;

        IMyInventory sInv = c.GetInventory();
        if (sInv == null) continue;

        List<MyInventoryItem> itms = new List<MyInventoryItem>();
        sInv.GetItems(itms);

        for (int j = 0; j < itms.Count; j++)
        {
            string tid = itms[j].Type.TypeId.ToString();
            string sid = itms[j].Type.SubtypeId.ToString();

            string t;
            bool isLearnedMatch = _learnedItems.TryGetValue(sid, out t) && t.Contains(type.ToLower());

            if ((tid.IndexOf(type, StringComparison.OrdinalIgnoreCase) >= 0 || isLearnedMatch) && sid.IndexOf(sub, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                sInv.TransferItemTo(dInv, j, stackIfPossible: true);
                return;
            }
        }
    }
}

private string GenerateBar(double percent, int width)
{
    int filled = (int)((percent / 100.0) * width);
    if (filled > width) filled = width;
    if (filled < 0) filled = 0;
    string bar = "";
    for (int i = 0; i < width; i++)
    {
        bar += (i < filled) ? "█" : "░";
    }
    return "[" + bar + "]";
}

private void WriteDisplayToSurface(IMyTextSurface sfc, double usagePercent, string usedStr, string totalStr)
{
    string title = "INVENTORY PLUS";
    string storageLine = "Storage: " + usagePercent.ToString("0.#") + "%";
    string usedLine = "Used:  " + usedStr;
    string totalLine = "Total: " + totalStr;
    string cargoLine = "Cargo Containers : " + cargoCount;
    string connLine  = "Connectors       : " + connectorCount;
    string subLine   = "Sub-Blocks (R/G) : " + (reactorCount + gasGenCount);
    string learnLine = "Learned Items    : " + _learnedItems.Count;

    int width = title.Length;
    if (storageLine.Length > width) width = storageLine.Length;
    if (usedLine.Length > width) width = usedLine.Length;
    if (totalLine.Length > width) width = totalLine.Length;
    if (cargoLine.Length > width) width = cargoLine.Length;
    if (connLine.Length > width) width = connLine.Length;
    if (subLine.Length > width) width = subLine.Length;
    if (learnLine.Length > width) width = learnLine.Length;

    if (width < 28) width = 28;

    string bar = GenerateBar(usagePercent, Math.Max(10, width - 6));
    string barLine = bar;

    string h1 = new string('═', width);
    string borderTop = "╔" + h1 + "╗";
    string borderMid = "╠" + h1 + "╣";
    string borderBot = "╚" + h1 + "╝";

    Func<string, string> makeLine = (string content) => {
        return "║ " + content.PadRight(width - 2) + " ║";
    };

    Func<string, string> makeCenteredLine = (string content) => {
        int totalPad = width - content.Length;
        int leftPad = totalPad / 2;
        int rightPad = totalPad - leftPad;
        return "║" + new string(' ', leftPad) + content + new string(' ', rightPad) + "║";
    };

    Func<string, string> makeBarLine = (string bContent) => {
        int totalPad = width - bContent.Length;
        int leftPad = totalPad / 2;
        int rightPad = totalPad - leftPad;
        return "║" + new string(' ', leftPad) + bContent + new string(' ', rightPad) + "║";
    };

    sfc.ContentType = VRage.Game.GUI.TextPanel.ContentType.TEXT_AND_IMAGE;
    sfc.Font = "Monospace";
    sfc.FontSize = 0.8f;

    sfc.WriteText(
        borderTop + "\n" +
        makeCenteredLine(title) + "\n" +
        borderMid + "\n" +
        makeLine(storageLine) + "\n" +
        makeBarLine(barLine) + "\n" +
        makeLine(usedLine) + "\n" +
        makeLine(totalLine) + "\n" +
        borderMid + "\n" +
        makeLine(cargoLine) + "\n" +
        makeLine(connLine) + "\n" +
        makeLine(subLine) + "\n" +
        makeLine(learnLine) + "\n" +
        borderBot
    );
}

private void UpdDisp()
{
    double totalVol = 0;
    double usedVol = 0;

    for (int i = 0; i < _cnts.Count; i++)
    {
        IMyTerminalBlock c = _cnts[i];
        if (IsIgn(c)) continue;
        IMyInventory inv = c.GetInventory();
        if (inv != null)
        {
            totalVol += (double)inv.MaxVolume;
            usedVol += (double)inv.CurrentVolume;
        }
    }

    double usagePercent = totalVol > 0 ? (usedVol / totalVol) * 100 : 0;

    string totalStr = totalVol >= 1000000 ? (totalVol / 1000000).ToString("0.##") + " ML" : (totalVol >= 1000 ? (totalVol / 1000).ToString("0.##") + " kL" : totalVol.ToString("0.#") + " L");
    string usedStr = usedVol >= 1000000 ? (usedVol / 1000000).ToString("0.##") + " ML" : (usedVol >= 1000 ? (usedVol / 1000).ToString("0.##") + " kL" : usedVol.ToString("0.#") + " L");

    List<IMyTerminalBlock> allBlocks = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(allBlocks);

    bool updatedAnyDisplay = false;

    for (int i = 0; i < allBlocks.Count; i++)
    {
        IMyTerminalBlock blk = allBlocks[i];
        if (IsIgn(blk)) continue;

        string txt = (blk.CustomName + " " + blk.CustomData).ToLower();
        if (txt.Contains(T_DISP))
        {
            IMyTextSurfaceProvider provider = blk as IMyTextSurfaceProvider;
            if (provider != null && provider.SurfaceCount > 0)
            {
                for (int s = 0; s < provider.SurfaceCount; s++)
                {
                    WriteDisplayToSurface(provider.GetSurface(s), usagePercent, usedStr, totalStr);
                }
                updatedAnyDisplay = true;
            }
            else if (blk is IMyTextPanel)
            {
                WriteDisplayToSurface(blk as IMyTextPanel, usagePercent, usedStr, totalStr);
                updatedAnyDisplay = true;
            }
        }
    }

    if (!updatedAnyDisplay)
    {
        WriteDisplayToSurface(Me.GetSurface(0), usagePercent, usedStr, totalStr);
    }
}