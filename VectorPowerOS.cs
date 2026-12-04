/*
VECTOR POWER OS v1.7.15 — Space Engineers Programmable Block
Live power HUD · auto generator control · jump drives · connected ships
By Rick Grinds · Public Domain (CC0)

QUICK START
  1. Paste into a Programmable Block and compile / run.
  2. Name any LCD, cockpit or text panel with a tag:
       [VPO]            main power HUD
       [VPO:detail]     output by source
       [VPO:reactors]   reactors
       [VPO:solar]      solar
       [VPO:h2]         hydrogen engines
       [VPO:wind]       wind
       [VPO:battery]    batteries
       [VPO:grids]      connected / docked ships
  3. Multi-screen blocks: put several tags in the name; screens map in order.
  4. Tag a reactor or H2 engine [VPO:ignore] to exclude it from auto management.
  5. Tags update automatically (no reload needed).

COMMANDS (argument to the PB)
  reload   save   boot   auto on|off   theme   tag <name>   pages   dump   help

NOTES
  DEMAND = non-battery load.  NET = battery flow (+charge / -discharge).
  GENERATION / HEADROOM count generators only; battery discharge is separate.
  Clock uses server-local time.
*/

const string VER = "1.7.15";
const string AUTHOR = "R.Grinds";

const double DrainEps = 1e-5;
const double DrainTau = 8.0;
const double DeficitConfirm = 15.0;
const double EtaSmooth = 0.12;
const double EtaHold = 10.0;
const double PersonaMin = 3.0, PersonaMax = 7.0;
const float CharW = 5.5f;
const int MaxDefers = 5;
const double MonitorTick = 1.0;
const double KgPerMWs = 0.0002;
const double BatIdleEps = 0.001;
const int BootSteps = 6;
const double BootTimeout = 8.0;
const int MaxSurfaces = 24;

// ── Theme ────────────────────────────────────────────────────────────────
class Theme
{
    public string Name;
    public Color Main, Acc, Dim, Bg, Ok, Warn, Amber, Blue, BlueDim, Glow;
    public Color PanelBg, PanelBorder, Green, GreenDim, Gold, Cyan;

    public static Theme Build(string name)
    {
        bool a = "Amber".Equals(name, StringComparison.OrdinalIgnoreCase);
        var t = new Theme();
        t.Name        = a ? "Amber" : "Mixed";
        t.Main        = a ? new Color(255, 160, 40)  : new Color(255, 176, 0);
        t.Acc         = a ? new Color(200, 160, 100) : new Color(150, 195, 220);
        t.Dim         = a ? new Color(50, 35, 20)    : new Color(30, 60, 80);
        t.Bg          = new Color(2, 4, 8);
        t.Ok          = new Color(80, 220, 130);
        t.Warn        = new Color(255, 70, 50);
        t.Amber       = new Color(255, 150, 40);
        t.Blue        = a ? new Color(200, 140, 60)  : new Color(60, 160, 220);
        t.BlueDim     = a ? new Color(40, 28, 12)    : new Color(10, 40, 60);
        t.Glow        = new Color(255, 220, 100);
        t.Green       = new Color(80, 220, 130);
        t.GreenDim    = new Color(30, 90, 60);
        t.PanelBg     = new Color(8, 12, 18);
        t.PanelBorder = a ? new Color(70, 50, 25)    : new Color(40, 60, 80);
        t.Gold        = new Color(255, 200, 80);
        t.Cyan        = a ? new Color(255, 200, 120) : new Color(120, 230, 255);
        return t;
    }
}
// ── MyIni ────────────────────────────────────────────────────────────────
class MyIni
{
    readonly Dictionary<string, Dictionary<string, string>> _d =
        new Dictionary<string, Dictionary<string, string>>();

    public void Clear() { _d.Clear(); }

    public bool TryParse(string text)
    {
        _d.Clear();
        if (string.IsNullOrEmpty(text)) return true;
        string cur = null;
        string norm = text.Replace("\r\n", "\n").Replace('\r', '\n');
        string[] lines = norm.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line[0] == ';' || line[0] == '#') continue;
            if (line[0] == '[')
            {
                int end = line.IndexOf(']');
                if (end < 0) continue;
                cur = line.Substring(1, end - 1).Trim();
                if (cur.Length == 0) cur = null;
                else if (!_d.ContainsKey(cur))
                    _d[cur] = new Dictionary<string, string>();
                continue;
            }
            int eq = line.IndexOf('=');
            if (eq <= 0 || cur == null) continue;
            string k = line.Substring(0, eq).Trim();
            string v = line.Substring(eq + 1).Trim();
            if (k.Length == 0) continue;
            _d[cur][k] = v;
        }
        return true;
    }

    public bool ContainsKey(string s, string k)
    {
        if (s == null || k == null) return false;
        Dictionary<string, string> sec;
        return _d.TryGetValue(s, out sec) && sec.ContainsKey(k);
    }

    public void Set(string s, string k, string v)
    {
        if (s == null || k == null) return;
        Dictionary<string, string> sec;
        if (!_d.TryGetValue(s, out sec))
        {
            sec = new Dictionary<string, string>();
            _d[s] = sec;
        }
        sec[k] = v ?? "";
    }
    public void Set(string s, string k, float v)
    { Set(s, k, v.ToString(System.Globalization.CultureInfo.InvariantCulture)); }
    public void Set(string s, string k, int v)
    { Set(s, k, v.ToString(System.Globalization.CultureInfo.InvariantCulture)); }
    public void Set(string s, string k, bool v) { Set(s, k, v ? "true" : "false"); }

    public Item Get(string s, string k)
    {
        Dictionary<string, string> sec;
        if (s != null && k != null && _d.TryGetValue(s, out sec))
        {
            string v;
            if (sec.TryGetValue(k, out v)) return new Item(v);
        }
        return new Item(null);
    }

    public override string ToString()
    {
        var sb = new System.Text.StringBuilder(256);
        foreach (var kv in _d)
        {
            sb.Append('[').Append(kv.Key).Append(']').Append('\n');
            foreach (var p in kv.Value)
                sb.Append(p.Key).Append('=').Append(p.Value).Append('\n');
            sb.Append('\n');
        }
        return sb.ToString();
    }

    public struct Item
    {
        readonly string _v;
        public Item(string v) { _v = v; }

        public float ToSingle(float def)
        {
            if (string.IsNullOrEmpty(_v)) return def;
            float r;
            return float.TryParse(_v, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out r) ? r : def;
        }
        public bool ToBoolean(bool def)
        {
            if (string.IsNullOrEmpty(_v)) return def;
            if (_v.Equals("true",  StringComparison.OrdinalIgnoreCase)) return true;
            if (_v.Equals("false", StringComparison.OrdinalIgnoreCase)) return false;
            bool r;
            return bool.TryParse(_v, out r) ? r : def;
        }
        public int ToInt32(int def)
        {
            if (string.IsNullOrEmpty(_v)) return def;
            int r;
            return int.TryParse(_v, System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out r) ? r : def;
        }
        public string ToString(string def)
        { return string.IsNullOrEmpty(_v) ? def : _v; }
    }
}

// ── Settings ─────────────────────────────────────────────────────────────
class Settings
{
    public string Tag = "[VPO]";
    public string ThemeName = "Mixed";
    public float SafeMargin = 0.04f;
    public string FontId = "White";
    public float DrawInterval = 0.20f;
    public float ScanInterval = 1.5f;
    public float LowBatFrac = 0.20f;
    public float CritBatFrac = 0.08f;
    public float HighLoadFrac = 0.85f;
    public float SurplusTarget = 0.15f;
    public float FuelWarnKg = 5f;
    public bool ShowBoot = true;
    public bool ShowFooter = true;
    public bool PersonaEnabled = true;
    public bool AutoPowerEnabled = true;
    public float AutoRampUpBatFrac = 0.45f;
    public float AutoRampDownBatFrac = 0.85f;
    public float AutoMinRunSeconds = 30.0f;
    public float AutoDeficitMinutes = 10.0f;
    public float AutoStageSeconds = 5.0f;
    public int ConfigVersion = 3;

    public void Load(MyIni i)
    {
        Tag = Gs(i, "Tags", "Tag", Tag);
        ThemeName = Gs(i, "Display", "Theme", ThemeName);
        SafeMargin = Gf(i, "Display", "SafeMargin", SafeMargin);
        FontId = Gs(i, "Display", "Font", FontId);
        DrawInterval = Gf(i, "Display", "DrawInterval_s", DrawInterval);
        ScanInterval = Gf(i, "Display", "ScanInterval_s", ScanInterval);
        LowBatFrac = Gf(i, "Alerts", "LowBatteryFrac", LowBatFrac);
        CritBatFrac = Gf(i, "Alerts", "CritBatteryFrac", CritBatFrac);
        HighLoadFrac = Gf(i, "Alerts", "HighLoadFrac", HighLoadFrac);
        SurplusTarget = Gf(i, "Alerts", "SurplusTarget", SurplusTarget);
        FuelWarnKg = Gf(i, "Alerts", "FuelWarnKg", FuelWarnKg);
        ShowBoot = Gb(i, "Display", "BootScreen", ShowBoot);
        ShowFooter = Gb(i, "Display", "ShowFooter", ShowFooter);
        PersonaEnabled = Gb(i, "Display", "Persona", PersonaEnabled);
        AutoPowerEnabled = Gb(i, "AutoPower", "Enabled", AutoPowerEnabled);
        AutoRampUpBatFrac = Gf(i, "AutoPower", "RampUpBatFrac", AutoRampUpBatFrac);
        AutoRampDownBatFrac = Gf(i, "AutoPower", "RampDownBatFrac", AutoRampDownBatFrac);
        AutoMinRunSeconds = Gf(i, "AutoPower", "MinRunSeconds", AutoMinRunSeconds);
        AutoDeficitMinutes = Gf(i, "AutoPower", "DeficitStartMinutes", AutoDeficitMinutes);
        AutoStageSeconds = Gf(i, "AutoPower", "StageSeconds", AutoStageSeconds);
        int prev = Gi(i, "Internal", "ConfigVersion", 0);
        if (prev < 2 &&
            Math.Abs(AutoRampUpBatFrac - 0.40f) < 0.001f &&
            Math.Abs(AutoRampDownBatFrac - 0.75f) < 0.001f)
        {
            AutoRampUpBatFrac = 0.45f;
            AutoRampDownBatFrac = 0.85f;
        }
        if (prev < 3 && Math.Abs(DrawInterval - 0.12f) < 0.001f) DrawInterval = 0.20f;
        ConfigVersion = 3;
    }

    public void Save(MyIni i)
    {
        i.Set("Tags", "Tag", Tag);
        i.Set("Display", "Theme", ThemeName);
        i.Set("Display", "SafeMargin", SafeMargin);
        i.Set("Display", "Font", FontId);
        i.Set("Display", "DrawInterval_s", DrawInterval);
        i.Set("Display", "ScanInterval_s", ScanInterval);
        i.Set("Display", "BootScreen", ShowBoot);
        i.Set("Display", "ShowFooter", ShowFooter);
        i.Set("Display", "Persona", PersonaEnabled);
        i.Set("Alerts", "LowBatteryFrac", LowBatFrac);
        i.Set("Alerts", "CritBatteryFrac", CritBatFrac);
        i.Set("Alerts", "HighLoadFrac", HighLoadFrac);
        i.Set("Alerts", "SurplusTarget", SurplusTarget);
        i.Set("Alerts", "FuelWarnKg", FuelWarnKg);
        i.Set("AutoPower", "Enabled", AutoPowerEnabled);
        i.Set("AutoPower", "RampUpBatFrac", AutoRampUpBatFrac);
        i.Set("AutoPower", "RampDownBatFrac", AutoRampDownBatFrac);
        i.Set("AutoPower", "MinRunSeconds", AutoMinRunSeconds);
        i.Set("AutoPower", "DeficitStartMinutes", AutoDeficitMinutes);
        i.Set("AutoPower", "StageSeconds", AutoStageSeconds);
        i.Set("Internal", "ConfigVersion", ConfigVersion);
    }

    static float  Gf(MyIni i, string s, string k, float d)
    { if (!i.ContainsKey(s, k)) { i.Set(s, k, d); return d; } return i.Get(s, k).ToSingle(d); }
    static bool   Gb(MyIni i, string s, string k, bool d)
    { if (!i.ContainsKey(s, k)) { i.Set(s, k, d); return d; } return i.Get(s, k).ToBoolean(d); }
    static string Gs(MyIni i, string s, string k, string d)
    { if (!i.ContainsKey(s, k)) { i.Set(s, k, d); return d; } return i.Get(s, k).ToString(d); }
    static int    Gi(MyIni i, string s, string k, int d)
    { if (!i.ContainsKey(s, k)) { i.Set(s, k, d); return d; } return i.Get(s, k).ToInt32(d); }
}

// ── Grid cache ───────────────────────────────────────────────────────────
class GridCache
{
    public readonly List<IMyBatteryBlock> Batteries = new List<IMyBatteryBlock>();
    public readonly List<IMyReactor> Reactors = new List<IMyReactor>();
    public readonly List<IMySolarPanel> Solars = new List<IMySolarPanel>();
    public readonly List<IMyPowerProducer> Producers = new List<IMyPowerProducer>();
    public readonly List<IMyGasTank> H2Tanks = new List<IMyGasTank>();
    public readonly List<IMyJumpDrive> JumpDrives = new List<IMyJumpDrive>();
    public readonly List<IMyReactor> AutoReactors = new List<IMyReactor>();
    public readonly List<IMyPowerProducer> AutoH2Engines = new List<IMyPowerProducer>();
    public readonly List<IMyPowerProducer> H2Engines = new List<IMyPowerProducer>();
    public readonly List<IMyPowerProducer> Winds = new List<IMyPowerProducer>();

    public double ReactMax, SolarMax, WindMax, EngMax;
    public int EngCount, WindCount;
    public bool Dirty = true;
    public int Fingerprint;
    public string TagBase = "vpo";
    public readonly List<string> ConnNames = new List<string>();
    public readonly List<double> ConnBatFrac = new List<double>();
    public readonly List<double> ConnMWh = new List<double>();
    public readonly List<int> ConnBatN = new List<int>();
    public readonly List<double> ConnGen = new List<double>();
    public readonly List<double> ConnBatNet = new List<double>();
    public readonly List<int> ConnReact = new List<int>();
    public readonly List<int> ConnEng = new List<int>();
    public readonly List<double> ConnH2 = new List<double>();
    public readonly List<int> ConnMode = new List<int>(); // 0 auto 1 rechg 2 disch
    public readonly List<int> ConnJumpR = new List<int>();
    public readonly List<int> ConnJumpT = new List<int>();
    public int ConnCount;

    readonly List<IMyGasTank> _allTanks = new List<IMyGasTank>();
    readonly List<IMyShipConnector> _conns = new List<IMyShipConnector>();
    readonly List<IMyBatteryBlock> _tmpBat = new List<IMyBatteryBlock>();
    readonly List<IMyPowerProducer> _tmpPr = new List<IMyPowerProducer>();
    readonly List<IMyReactor> _tmpR = new List<IMyReactor>();
    readonly List<IMyGasTank> _tmpH2 = new List<IMyGasTank>();
    readonly List<IMyJumpDrive> _tmpJ = new List<IMyJumpDrive>();
    IMyTerminalBlock _me;
    Func<IMyTerminalBlock, bool> _same;

    public void Refresh(MyGridProgram p, Settings cfg)
    {
        if (_same == null)
        {
            _me = p.Me;
            _same = b => b != null && !b.Closed && b.IsSameConstructAs(_me);
        }
        TagBase = (cfg.Tag ?? "[VPO]").Trim('[', ']').Trim().ToLowerInvariant();
        if (TagBase.Length == 0) TagBase = "vpo";

        Clear();
        var gts = p.GridTerminalSystem;
        gts.GetBlocksOfType(Batteries, _same);
        gts.GetBlocksOfType(Reactors,  _same);
        gts.GetBlocksOfType(Solars,    _same);
        gts.GetBlocksOfType(Producers, _same);
        gts.GetBlocksOfType(JumpDrives, _same);
        _allTanks.Clear();
        gts.GetBlocksOfType(_allTanks, _same);
        foreach (var t in _allTanks)
            if (t.BlockDefinition.SubtypeId.IndexOf("Hydro", StringComparison.OrdinalIgnoreCase) >= 0)
                H2Tanks.Add(t);

        foreach (var pr in Producers)
        {
            if (pr is IMyBatteryBlock || pr is IMyReactor || pr is IMySolarPanel) continue;
            string sub = pr.BlockDefinition.SubtypeId ?? "";
            string nm  = pr.DefinitionDisplayNameText ?? "";
            bool isEng = sub.IndexOf("Engine", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         nm.IndexOf("Hydrogen Engine", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isWnd = sub.IndexOf("Wind", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         nm.IndexOf("Wind", StringComparison.OrdinalIgnoreCase) >= 0;
            if (isEng)
            {
                EngCount++;
                H2Engines.Add(pr);
                EngMax += pr.MaxOutput;
                if (!Ignored(pr)) AutoH2Engines.Add(pr);
            }
            else if (isWnd)
            {
                WindCount++;
                Winds.Add(pr);
                WindMax += pr.MaxOutput;
            }
        }

        foreach (var r in Reactors)
        {
            if (r == null || r.Closed) continue;
            ReactMax += r.MaxOutput;
            if (!Ignored(r)) AutoReactors.Add(r);
        }
        foreach (var s in Solars)
        {
            if (s == null || s.Closed) continue;
            SolarMax += s.MaxOutput;
        }
        _conns.Clear();
        p.GridTerminalSystem.GetBlocksOfType(_conns, b => b != null && !b.Closed && b.IsSameConstructAs(_me));
        var seen = new HashSet<long>();
        foreach (var c in _conns)
        {
            if (c.Status != MyShipConnectorStatus.Connected || c.OtherConnector == null) continue;
            var og = c.OtherConnector.CubeGrid;
            if (og == null || og == _me.CubeGrid || seen.Contains(og.EntityId)) continue;
            seen.Add(og.EntityId);
            string nm = string.IsNullOrEmpty(og.CustomName) ? (og.DisplayName ?? "Grid") : og.CustomName;
            _tmpBat.Clear(); _tmpPr.Clear(); _tmpR.Clear(); _tmpH2.Clear(); _tmpJ.Clear();
            p.GridTerminalSystem.GetBlocksOfType(_tmpBat, b => b != null && !b.Closed && b.CubeGrid == og);
            p.GridTerminalSystem.GetBlocksOfType(_tmpPr, b => b != null && !b.Closed && b.CubeGrid == og && !(b is IMyBatteryBlock));
            p.GridTerminalSystem.GetBlocksOfType(_tmpR, b => b != null && !b.Closed && b.CubeGrid == og);
            p.GridTerminalSystem.GetBlocksOfType(_tmpH2, b => b != null && !b.Closed && b.CubeGrid == og
                && (b.BlockDefinition.SubtypeId ?? "").IndexOf("Hydro", StringComparison.OrdinalIgnoreCase) >= 0);
            p.GridTerminalSystem.GetBlocksOfType(_tmpJ, b => b != null && !b.Closed && b.CubeGrid == og);
            double bs = 0, bm = 0, bin = 0, bout = 0, g = 0, h2f = 0, h2c = 0;
            int mode = 0, engN = 0, jR = 0;
            for (int i = 0; i < _tmpBat.Count; i++) {
                var bb = _tmpBat[i]; bs += bb.CurrentStoredPower; bm += bb.MaxStoredPower;
                bin += bb.CurrentInput; bout += bb.CurrentOutput;
                if (bb.ChargeMode == ChargeMode.Discharge) mode = 2;
                else if (bb.ChargeMode == ChargeMode.Recharge && mode < 2) mode = 1;
            }
            for (int i = 0; i < _tmpPr.Count; i++) {
                g += _tmpPr[i].CurrentOutput;
                string sub = _tmpPr[i].BlockDefinition.SubtypeId ?? "";
                string dn = _tmpPr[i].DefinitionDisplayNameText ?? "";
                if (sub.IndexOf("Engine", StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Hydrogen Engine", StringComparison.OrdinalIgnoreCase) >= 0) engN++;
            }
            for (int i = 0; i < _tmpH2.Count; i++) { h2f += _tmpH2[i].FilledRatio; h2c++; }
            for (int i = 0; i < _tmpJ.Count; i++)
                if (_tmpJ[i].CurrentStoredPower >= _tmpJ[i].MaxStoredPower * 0.99) jR++;
            ConnNames.Add(nm.Length > 20 ? nm.Substring(0, 19) + "…" : nm);
            ConnBatFrac.Add(bm > 1e-6 ? bs / bm : 0);
            ConnMWh.Add(bs);
            ConnBatN.Add(_tmpBat.Count);
            ConnGen.Add(g);
            ConnBatNet.Add(bin - bout);
            ConnReact.Add(_tmpR.Count);
            ConnEng.Add(engN);
            ConnH2.Add(h2c > 0 ? h2f / h2c : -1);
            ConnMode.Add(mode);
            ConnJumpR.Add(jR);
            ConnJumpT.Add(_tmpJ.Count);
            ConnCount++;
            if (ConnCount >= 6) break;
        }
        Fingerprint = Batteries.Count + Reactors.Count + Solars.Count + Producers.Count
                    + JumpDrives.Count + H2Tanks.Count + EngCount + WindCount + ConnCount;
        Dirty = false;
    }

    void Clear()
    {
        Batteries.Clear(); Reactors.Clear(); Solars.Clear();
        Producers.Clear(); H2Tanks.Clear(); JumpDrives.Clear();
        AutoReactors.Clear(); AutoH2Engines.Clear();
        H2Engines.Clear(); Winds.Clear();
        ConnNames.Clear(); ConnBatFrac.Clear(); ConnMWh.Clear(); ConnBatN.Clear();
        ConnGen.Clear(); ConnBatNet.Clear(); ConnReact.Clear(); ConnEng.Clear();
        ConnH2.Clear(); ConnMode.Clear(); ConnJumpR.Clear(); ConnJumpT.Clear();
        EngCount = WindCount = ConnCount = 0;
        ReactMax = SolarMax = WindMax = EngMax = 0;
    }

    public bool Ignored(IMyTerminalBlock b)
    {
        string n = b.CustomName ?? "";
        return n.IndexOf(TagBase + ":ignore", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}

// ── Power snapshot ───────────────────────────────────────────────────────
struct PowerState
{
    public double OutMW, MaxMW, DemandMW, NetMW, Headroom;
    public double BatStored, BatMax, BatFrac, BatIn, BatOut;
    public double ReactOut, SolarOut, EngOut, WindOut;
    public double FuelKg, H2Frac;
    public double TteMin, TtfMin;
    public int BatN, ReactN, SolarN, EngN, WindN, ReactOn;
    public int BatCharging, BatDischarging, BatIdle;
    public int StateId;
    public int AutoReactorsOn, AutoReactorsTotal;
    public int AutoEnginesOn,  AutoEnginesTotal;
    public int JumpN, JumpCharging, JumpReady;
    public double JumpChargeFrac;
}

class FrameText
{
    public string BattState, BackupStatus, BackupLbl, LoadPct, HeadPct, NetMW;
    public string BatPctInt, BatStored, BatSub, GenPair, DemandMW;
    public string BatRow, FuelRow, GridRow;
    public Color BackupColor, BatStateColor;
}

// ── Persona ──────────────────────────────────────────────────────────────
class Persona
{
    public string Title = "SYSTEM";
    public string Body = "Power monitoring active.";
    public Color Color = Color.White;
    public int LastState = -1;
    public double SinceRot, NextRot = PersonaMin;
    public Random Rng = new Random();
    readonly List<int>[] _bag = new List<int>[8];

    static readonly string[][] Pools = new string[][]
    {
        new[] {
            "NO POWER|Nothing generating. Running on stored charge.",
            "NO POWER|No live sources. Bring a reactor online.",
            "NO POWER|Batteries only. Won't hold forever.",
        },
        new[] {
            "CRITICAL|Reserve nearly gone. Start a generator now.",
            "CRITICAL|Battery critically low. Need power now.",
            "CRITICAL|Approaching blackout. Get power online.",
        },
        new[] {
            "LOW POWER|Demand above supply. Bring a generator online.",
            "LOW POWER|Drawing more than we make. Reserve falling.",
            "LOW POWER|Net negative. Start a reactor or cut load.",
        },
        new[] {
            "CAUTION|Margin thinner than I'd like. Watching.",
            "CAUTION|Within limits. Heavy draw gets interesting.",
            "CAUTION|Holding steady. Prefer more headroom.",
        },
        new[] {
            "STABLE|Generation and demand matched.",
            "STABLE|All systems nominal.",
            "STABLE|Running clean. Reserve healthy.",
        },
        new[] {
            "STATUS|Reactors ahead of demand. Holding margin.",
            "STATUS|Headroom to spare. Good for industry.",
            "STATUS|Generation exceeds draw. Batteries charging.",
        },
        new[] {
            "LOW FUEL|Uranium running low. Schedule a refuel.",
            "LOW FUEL|Fuel stock low. Fine for now.",
            "LOW FUEL|Fuel thin. Top up reactors soon.",
        },
        new[] {
            "NO BATTERY|No battery banks. Load rides on generation.",
            "NO BATTERY|No storage. Any supply dip is a power dip.",
            "NO BATTERY|No batteries. Install storage soon.",
        },
    };

    static readonly string[] Greetings = {
        "Power systems online.", "Monitoring grid power.", "Power monitor active.",
    };
    static readonly string[] LowBatFlavor = { "Reserve getting thin.", "Battery on the low side." };
    static readonly string[] HighLoadFlavor = { "Generators working hard.", "Load high — watching." };
    static readonly string[] LowFuelFlavor = { "Reactor fuel running down.", "Uranium stock is low." };

    public void Rotate(PowerState s, Settings cfg, double dt)
    {
        Color = StateColor(s.StateId);
        SinceRot += dt;
        if (s.StateId == LastState && SinceRot < NextRot) return;
        SinceRot = 0;
        NextRot = PersonaMin + Rng.NextDouble() * (PersonaMax - PersonaMin);
        LastState = s.StateId;
        string entry = Pools[s.StateId][NextFromBag(s.StateId)];
        int bar = entry.IndexOf('|');
        Title = bar < 0 ? entry : entry.Substring(0, bar);
        string body = bar < 0 ? "" : entry.Substring(bar + 1);

        string flavor = "";
        if (s.StateId != 6 && s.StateId != 7)
        {
            if (s.BatMax > 0 && s.BatFrac < cfg.LowBatFrac && s.BatFrac > cfg.CritBatFrac)
                flavor = " " + LowBatFlavor[Rng.Next(LowBatFlavor.Length)];
            else if (s.MaxMW > 0 && s.OutMW / s.MaxMW >= cfg.HighLoadFrac)
                flavor = " " + HighLoadFlavor[Rng.Next(HighLoadFlavor.Length)];
            else if (s.ReactN > 0 && s.FuelKg < cfg.FuelWarnKg)
                flavor = " " + LowFuelFlavor[Rng.Next(LowFuelFlavor.Length)];
        }
        Body = body + flavor;
    }

    int NextFromBag(int state)
    {
        var bag = _bag[state];
        if (bag == null) { bag = new List<int>(); _bag[state] = bag; }
        if (bag.Count == 0)
        {
            int n = Pools[state].Length;
            for (int k = 0; k < n; k++) bag.Add(k);
            for (int k = n - 1; k > 0; k--)
            {
                int j = Rng.Next(k + 1);
                int t = bag[k]; bag[k] = bag[j]; bag[j] = t;
            }
        }
        int pick = bag[bag.Count - 1];
        bag.RemoveAt(bag.Count - 1);
        return pick;
    }

    public static Color StateColor(int state)
    {
        switch (state)
        {
            case 0: return new Color(255, 60, 60);
            case 1: return new Color(255, 40, 60);
            case 2: return new Color(255, 90, 60);
            case 3: return new Color(255, 150, 40);
            case 4: return new Color(70, 220, 120);
            case 5: return new Color(80, 220, 255);
            case 6: return new Color(255, 120, 40);
            case 7: return new Color(180, 160, 255);
            default: return new Color(255, 176, 0);
        }
    }

    public string BootGreeting() { return Greetings[Rng.Next(Greetings.Length)]; }
}

// ── Program ──────────────────────────────────────────────────────────────
readonly Settings Cfg = new Settings();
readonly GridCache Grid = new GridCache();
readonly MyIni Ini = new MyIni();
readonly Persona Voice = new Persona();
readonly FrameText Ft = new FrameText();
readonly List<MyInventoryItem> ItemBuf = new List<MyInventoryItem>();
readonly System.Text.StringBuilder SB = new System.Text.StringBuilder(1024);

readonly List<IMyTextSurface> Surfaces = new List<IMyTextSurface>();
readonly List<string> SurPages = new List<string>();
readonly List<string> SurNames = new List<string>();
readonly List<long> SurIds = new List<long>();
readonly HashSet<long> Ready = new HashSet<long>();
readonly HashSet<long> LiveIds = new HashSet<long>();
readonly List<long> ScratchIds = new List<long>();
readonly Dictionary<long, int> DeferCount = new Dictionary<long, int>();
readonly List<IMyTerminalBlock> SurBlocks = new List<IMyTerminalBlock>();
readonly List<string> ParsedPages = new List<string>();

readonly Dictionary<long, double> OnSince = new Dictionary<long, double>();
readonly HashSet<long> LiveUnits = new HashSet<long>();
readonly List<long> StaleUnits = new List<long>();

readonly string[] BootLabels = { "CONFIG", "GRID SCAN", "BATTERIES", "GENERATORS", "FUEL", "DISPLAYS" };
readonly string[] BootInfo = new string[BootSteps];

Theme T;
PowerState S;
bool booting = true;
double tScan, tDraw, cycle, _monitorT, _pbHold;
double prevStored = -1, _prevBatMax = -1, drainRate;
double _etaSmooth = double.PositiveInfinity;
double _etaShown = double.PositiveInfinity;
double _etaHoldT = 99;
int _prevBatN = -1, _lastSurCount = -1, _lastFp = -1;
double _lastSwitchAt = -999, _deficitSince = -1;
string _lastError = null;
double _errorT;

MySpriteDrawFrame frame;
bool frameOpen;
Vector2 off;
float W, H, U, CX0, CY0, CX1, CY1;

int bootStep;
double bootT, bootStepT, bootDisp, bootHold, bootDraw;
string bootGreeting = "";

public Program()
{
    try
    {
        LoadConfig();
        T = Theme.Build(Cfg.ThemeName);
        Grid.Refresh(this, Cfg);
        DiscoverSurfaces();
        ForceScriptMode();
        _lastSurCount = -1;
    }
    catch { }
    StartBoot();
}

public void Save() { }

public void Main(string arg, UpdateType src)
{
    if (!string.IsNullOrEmpty(arg) &&
        (src & (UpdateType.Trigger | UpdateType.Terminal | UpdateType.Script)) != 0)
        Cmd(arg);
    if (booting) { RunBoot(); return; }

    double dt = Math.Min(0.5, Math.Max(0.001, Runtime.TimeSinceLastRun.TotalSeconds));
    tScan += dt; tDraw += dt; cycle += dt; _monitorT += dt;
    if (_pbHold > 0) _pbHold -= dt;

    bool didScan = false;
    try
    {
        if (Grid.Dirty || tScan > Cfg.ScanInterval || Grid.Fingerprint != _lastFp)
        {
            tScan = 0; didScan = true;
            Grid.Refresh(this, Cfg);
            _lastFp = Grid.Fingerprint;
            PruneSurfaces();
            PruneOnSince();
        }
        SamplePower(dt, didScan);
        if (didScan)
        {
            DiscoverSurfaces();
            RefreshAutoCounts();
            if (Cfg.AutoPowerEnabled) AutoManage();
        }
        if (Surfaces.Count != _lastSurCount)
        {
            _lastSurCount = Surfaces.Count;
            ForceScriptMode();
            tDraw = Cfg.DrawInterval + 1.0;
        }
        if (Cfg.PersonaEnabled) Voice.Rotate(S, Cfg, dt);
        if (tDraw > Cfg.DrawInterval) { tDraw = 0; DrawAll(); }
        if (_lastError != null && cycle - _errorT > 30) _lastError = null;
    }
    catch (Exception ex)
    {
        _lastError = ex.GetType().Name + ": " + (ex.Message ?? "");
        _errorT = cycle;
        if (_pbHold <= 0) { Echo("VPO ERROR: " + _lastError); _pbHold = 8; }
    }
}

// ── Commands ─────────────────────────────────────────────────────────────
void Cmd(string raw)
{
    string a = raw.Trim();
    string lo = a.ToLowerInvariant();
    switch (lo)
    {
        case "reload":
            LoadConfig(); T = Theme.Build(Cfg.ThemeName);
            Grid.Dirty = true; booting = false;
            _lastSurCount = -1; _lastFp = -1; OnSince.Clear(); _deficitSince = -1;
            _lastError = null;
            try
            {
                Grid.Refresh(this, Cfg);
                DiscoverSurfaces();
                ForceScriptMode();
                PruneSurfaces();
                SamplePower(0.0, true);
                RefreshAutoCounts();
            }
            catch { }
            Runtime.UpdateFrequency = UpdateFrequency.Update10;
            tDraw = Cfg.DrawInterval + 1.0;
            _monitorT = MonitorTick + 1.0;
            DrawAll();
            Echo($"VECTOR POWER OS reloaded.\n  tag: {Cfg.Tag}\n  surfaces: {Surfaces.Count}");
            break;
        case "save":
            Ini.Clear(); Cfg.Save(Ini); Me.CustomData = Ini.ToString();
            Echo("Settings saved.");
            break;
        case "boot":
            booting = false; StartBoot(); break;
        case "help": case "?": PrintHelp(); break;
        case "pages": DumpPages(); break;
        case "dump": Dump(); break;
        case "theme":
            Cfg.ThemeName = "Amber".Equals(Cfg.ThemeName, StringComparison.OrdinalIgnoreCase) ? "Mixed" : "Amber";
            T = Theme.Build(Cfg.ThemeName);
            Ini.Set("Display", "Theme", Cfg.ThemeName);
            Me.CustomData = Ini.ToString();
            Echo("Theme: " + Cfg.ThemeName);
            break;
        case "auto on":
            Cfg.AutoPowerEnabled = true;
            Ini.Set("AutoPower", "Enabled", true);
            Me.CustomData = Ini.ToString();
            _deficitSince = -1;
            Echo("Auto power management ENABLED.");
            break;
        case "auto off":
            Cfg.AutoPowerEnabled = false;
            Ini.Set("AutoPower", "Enabled", false);
            Me.CustomData = Ini.ToString();
            _deficitSince = -1;
            Echo("Auto power management DISABLED.");
            break;
        default:
            if (lo.StartsWith("tag "))
            {
                Cfg.Tag = a.Substring(4).Trim();
                if (Cfg.Tag.Length == 0) Cfg.Tag = "[VPO]";
                Ini.Set("Tags", "Tag", Cfg.Tag);
                Me.CustomData = Ini.ToString();
                Grid.Dirty = true;
                Echo("Tag set to " + Cfg.Tag);
            }
            break;
    }
}

void PrintHelp()
{
    var sb = new System.Text.StringBuilder();
    sb.AppendLine("VECTOR POWER OS v" + VER);
    sb.AppendLine("Tag LCDs with " + Cfg.Tag);
    sb.AppendLine();
    sb.AppendLine("COMMANDS: reload save boot auto on|off theme tag pages dump help");
    sb.AppendLine();
    sb.AppendLine("PAGES");
    sb.AppendLine("  [VPO] main  [VPO:detail]  [VPO:reactors]  [VPO:solar]");
    sb.AppendLine("  [VPO:h2]  [VPO:wind]  [VPO:battery]  [VPO:grids]");
    sb.AppendLine();
    sb.AppendLine("Tag [VPO:ignore] to exclude a source from auto.");
    var s = Me.GetSurface(0);
    if (s != null)
    {
        s.ContentType = ContentType.TEXT_AND_IMAGE;
        s.Font = "Monospace";
        s.FontSize = 0.6f;
        s.WriteText(sb.ToString());
    }
    _pbHold = 12.0;
    Echo(sb.ToString());
}

void DumpPages()
{
    var sb = new System.Text.StringBuilder();
    sb.AppendLine("VECTOR POWER OS v" + VER + " PAGES");
    sb.AppendLine($"Tag      {Cfg.Tag}   base=\"{TagBase()}\"");
    sb.AppendLine($"Surfaces {Surfaces.Count}");
    sb.AppendLine("─────────────────────────────");
    if (Surfaces.Count == 0) sb.AppendLine("(no tagged surfaces found)");
    else
        for (int i = 0; i < Surfaces.Count; i++)
        {
            string nm = i < SurNames.Count ? SurNames[i] : "?";
            string pg = i < SurPages.Count ? SurPages[i] : "?";
            bool rd = i < SurIds.Count && Ready.Contains(SurIds[i]);
            if (nm.Length > 34) nm = nm.Substring(0, 33) + "…";
            sb.AppendLine($"#{i}  [{pg}]  {(rd ? "ready" : "settle")}");
            sb.AppendLine($"    \"{nm}\"");
        }
    var s = Me.GetSurface(0);
    if (s != null)
    {
        s.ContentType = ContentType.TEXT_AND_IMAGE;
        s.Font = "Monospace";
        s.FontSize = 0.5f;
        s.WriteText(sb.ToString());
    }
    _pbHold = 15.0;
    Echo(sb.ToString());
}

void Dump()
{
    var sb = new System.Text.StringBuilder();
    sb.AppendLine("VPO v" + VER + " DIAG");
    sb.AppendLine($"STATE {S.StateId} ({Voice.Title})  Out {S.OutMW:0.0}/{S.MaxMW:0.0}");
    sb.AppendLine($"Demand {S.DemandMW:0.0}  Net {S.NetMW:+0.0;-0.0}");
    sb.AppendLine($"Bat {S.BatFrac*100:0}% {S.BatN}u {BattStateStr()}  Fuel {S.FuelKg:0.0}kg");
    sb.AppendLine($"Jump {S.JumpReady}/{S.JumpN}  Auto {(Cfg.AutoPowerEnabled?"ON":"OFF")}  ETA {FmtEta(S.TteMin)}");
    sb.AppendLine($"Surfaces {Surfaces.Count}  Backup {BackupStr()}");
    var s = Me.GetSurface(0);
    if (s != null)
    {
        s.ContentType = ContentType.TEXT_AND_IMAGE;
        s.Font = "Monospace";
        s.FontSize = 0.55f;
        s.WriteText(sb.ToString());
    }
    _pbHold = 12.0;
    Echo(sb.ToString());
}

void WritePBMonitor()
{
    if (_pbHold > 0) return;
    var s = Me.GetSurface(0);
    if (s == null) return;
    try
    {
        if (s.ContentType != ContentType.TEXT_AND_IMAGE)
        {
            s.ContentType = ContentType.TEXT_AND_IMAGE;
            s.Font = "Monospace";
            s.FontSize = 0.55f;
        }
    }
    catch { }
    SB.Clear();
    SB.Append("VECTOR POWER OS v").Append(VER).Append("  ").Append(LocalTime()).AppendLine();
    SB.Append("STATUS  ").Append(string.IsNullOrEmpty(Voice.Title) ? "..." : Voice.Title).AppendLine();
    if (_lastError != null) SB.Append("ERROR   ").Append(_lastError).AppendLine();
    SB.AppendLine("─────────────────────────────");
    SB.AppendFormat("GEN {0:0.0}/{1:0.0}  DEM {2:0.0}  NET {3:+0.0;-0.0}\n", S.OutMW, S.MaxMW, S.DemandMW, S.NetMW);
    SB.AppendFormat("BAT {0:0}% {1} {2}  HEAD {3:0}%\n", S.BatFrac*100, FmtMWh(S.BatStored), BattStateStr(), S.Headroom*100);
    SB.AppendFormat("U {0:0.0}kg  JUMP {1}/{2}  AUTO {3}\n", S.FuelKg, S.JumpReady, S.JumpN, Cfg.AutoPowerEnabled?"ON":"OFF");
    SB.Append("BACKUP ").Append(BackupStr()).Append("  ETA ").Append(FmtEta(S.TteMin)).AppendLine();
    SB.Append("SUR ").Append(Surfaces.Count).Append("  ").AppendLine(Cfg.Tag);
    SB.AppendLine("reload boot save theme auto pages dump help");
    s.WriteText(SB.ToString());
}

// ── Config ───────────────────────────────────────────────────────────────
void LoadConfig()
{
    Ini.Clear();
    if (!Ini.TryParse(Me.CustomData)) Ini.Clear();
    Cfg.Load(Ini);
    Cfg.Save(Ini);
    string built = Ini.ToString();
    if (Me.CustomData != built) Me.CustomData = built;
}

string TagBase() { return (Cfg.Tag ?? "[VPO]").Trim('[', ']').Trim().ToLowerInvariant(); }

// ── Surface discovery ────────────────────────────────────────────────────
void DiscoverSurfaces()
{
    Surfaces.Clear(); SurPages.Clear(); SurIds.Clear(); SurNames.Clear();
    string baseTag = TagBase();
    if (baseTag.Length == 0) return;

    SurBlocks.Clear();
    var gts = GridTerminalSystem;
    gts.GetBlocksOfType(SurBlocks, b =>
        b != Me && b is IMyTextSurfaceProvider && !b.Closed && b.IsSameConstructAs(Me));

    foreach (var b in SurBlocks)
    {
        if (Surfaces.Count >= MaxSurfaces) break;
        if (!HasTag(b.CustomName, baseTag)) continue;
        var prov = b as IMyTextSurfaceProvider;
        if (prov == null || prov.SurfaceCount <= 0) continue;
        ParsePages(b.CustomName, baseTag, ParsedPages);
        for (int i = 0; i < prov.SurfaceCount; i++)
        {
            if (Surfaces.Count >= MaxSurfaces) break;
            var s = prov.GetSurface(i);
            if (s == null) continue;
            string pg = ParsedPages.Count == 0 ? "main"
                : (i < ParsedPages.Count ? ParsedPages[i] : ParsedPages[ParsedPages.Count - 1]);
            ForceScriptMode(s);
            Surfaces.Add(s);
            SurPages.Add(pg);
            SurNames.Add(b.CustomName ?? "");
            SurIds.Add((b.EntityId << 5) + (uint)i);
        }
    }
}

void ForceScriptMode() { for (int i = 0; i < Surfaces.Count; i++) ForceScriptMode(Surfaces[i]); }

bool ForceScriptMode(IMyTextSurface s)
{
    if (s == null) return false;
    try
    {
        if (s.ContentType != ContentType.SCRIPT)
        {
            s.ContentType = ContentType.SCRIPT;
            s.Script = "";
            s.ScriptBackgroundColor = new Color(4, 8, 14);
            return true;
        }
    }
    catch { }
    return false;
}

static bool HasTag(string name, string tag)
{
    if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(tag)) return false;
    string lo = name.ToLowerInvariant();
    int idx = 0;
    while (true)
    {
        int at = lo.IndexOf(tag, idx, StringComparison.Ordinal);
        if (at < 0) return false;
        int after = at + tag.Length;
        if (after >= lo.Length) return true;
        if (!char.IsLetterOrDigit(lo[after])) return true;
        idx = after;
    }
}

static void ParsePages(string name, string tag, List<string> outp)
{
    outp.Clear();
    if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(tag)) return;
    string lo = name.ToLowerInvariant();
    int idx = 0;
    while (true)
    {
        int at = lo.IndexOf(tag, idx, StringComparison.Ordinal);
        if (at < 0) break;
        if (at > 0 && char.IsLetterOrDigit(lo[at - 1])) { idx = at + tag.Length; continue; }
        int i = at + tag.Length;
        if (i >= name.Length) { outp.Add("main"); break; }
        if (char.IsLetterOrDigit(name[i])) { idx = i; continue; }
        if (name[i] == ']') i++;
        while (i < name.Length && name[i] == ' ') i++;
        if (i >= name.Length || name[i] != ':') { outp.Add("main"); idx = i; continue; }
        i++;
        while (i < name.Length && name[i] == ' ') i++;
        if (i >= name.Length) { outp.Add("main"); break; }
        int end = name.Length;
        for (int j = i; j < name.Length; j++)
        {
            char c = name[j];
            if (c == ' ' || c == ']' || c == '[' || c == '\n' || c == '\t') { end = j; break; }
        }
        if (end > i)
        {
            string p = name.Substring(i, end - i).Trim().ToLowerInvariant();
            if (p.Length > 0) outp.Add(p);
        }
        idx = end;
    }
}

void PruneSurfaces()
{
    if (Ready.Count == 0 && DeferCount.Count == 0) return;
    LiveIds.Clear();
    for (int i = 0; i < SurIds.Count; i++) LiveIds.Add(SurIds[i]);
    ScratchIds.Clear();
    foreach (var id in Ready) if (!LiveIds.Contains(id)) ScratchIds.Add(id);
    for (int i = 0; i < ScratchIds.Count; i++) { Ready.Remove(ScratchIds[i]); DeferCount.Remove(ScratchIds[i]); }
    ScratchIds.Clear();
    foreach (var kv in DeferCount) if (!LiveIds.Contains(kv.Key)) ScratchIds.Add(kv.Key);
    for (int i = 0; i < ScratchIds.Count; i++) DeferCount.Remove(ScratchIds[i]);
}

void PruneOnSince()
{
    if (OnSince.Count == 0) return;
    LiveUnits.Clear();
    for (int i = 0; i < Grid.AutoReactors.Count; i++)
    {
        var r = Grid.AutoReactors[i];
        if (r != null && !r.Closed) LiveUnits.Add(r.EntityId);
    }
    for (int i = 0; i < Grid.AutoH2Engines.Count; i++)
    {
        var e = Grid.AutoH2Engines[i];
        if (e != null && !e.Closed) LiveUnits.Add(e.EntityId);
    }
    StaleUnits.Clear();
    foreach (var kv in OnSince) if (!LiveUnits.Contains(kv.Key)) StaleUnits.Add(kv.Key);
    for (int i = 0; i < StaleUnits.Count; i++) OnSince.Remove(StaleUnits[i]);
}

// ── Power sampling ───────────────────────────────────────────────────────
void SamplePower(double dt, bool scanTick)
{
    double batStored = 0, batMax = 0, batIn = 0, batOut = 0;
    double genOut = 0, genMax = 0;
    int reactOn = 0, chg = 0, dis = 0, idle = 0;
    foreach (var b in Grid.Batteries)
    {
        if (b == null || b.Closed) continue;
        batStored += b.CurrentStoredPower;
        batMax += b.MaxStoredPower;
        batIn += b.CurrentInput;
        batOut += b.CurrentOutput;
        double inFlow = b.CurrentInput, outFlow = b.CurrentOutput;
        if (inFlow > outFlow && inFlow > BatIdleEps) chg++;
        else if (outFlow > inFlow && outFlow > BatIdleEps) dis++;
        else idle++;
    }
    genMax += Grid.ReactMax + Grid.SolarMax + Grid.WindMax + Grid.EngMax;
    double reactOut = 0, solarOut = 0, engOut = 0, windOut = 0;
    foreach (var r in Grid.Reactors)
    {
        if (r == null || r.Closed) continue;
        reactOut += r.CurrentOutput; genOut += r.CurrentOutput;
        if (r.Enabled && r.IsFunctional) reactOn++;
    }
    foreach (var s in Grid.Solars)
    {
        if (s == null || s.Closed) continue;
        solarOut += s.CurrentOutput; genOut += s.CurrentOutput;
    }
    foreach (var p in Grid.H2Engines)
    {
        if (p == null || p.Closed) continue;
        double o = p.CurrentOutput; genOut += o; engOut += o;
    }
    foreach (var p in Grid.Winds)
    {
        if (p == null || p.Closed) continue;
        double o = p.CurrentOutput; genOut += o; windOut += o;
    }
    double fuel = S.FuelKg;
    if (scanTick)
    {
        fuel = 0;
        foreach (var r in Grid.Reactors)
        {
            if (r == null || r.Closed) continue;
            var inv = r.GetInventory(0);
            if (inv == null) continue;
            ItemBuf.Clear();
            inv.GetItems(ItemBuf);
            for (int i = 0; i < ItemBuf.Count; i++)
            {
                var it = ItemBuf[i];
                if (it.Type.TypeId == "MyObjectBuilder_Ingot" && it.Type.SubtypeId == "Uranium")
                    fuel += (double)it.Amount;
            }
        }
    }
    double demand = genOut + batOut - batIn;
    if (demand < 0) demand = 0;
    double batFrac = batMax > 1e-6 ? batStored / batMax : 0;
    double net = batIn - batOut;

    if (Grid.Batteries.Count != _prevBatN || Math.Abs(batMax - _prevBatMax) > 1e-6)
    {
        prevStored = -1;
        _prevBatN = Grid.Batteries.Count;
        _prevBatMax = batMax;
    }
    if (prevStored >= 0 && dt > 0.05)
        drainRate += ((prevStored - batStored) / dt - drainRate) * (1.0 - Math.Exp(-dt / DrainTau));
    prevStored = batStored;

    double tte = double.PositiveInfinity, ttf = double.PositiveInfinity;
    if (drainRate > DrainEps && batStored > 0) tte = (batStored / drainRate) / 60.0;
    if (drainRate < -DrainEps && batMax > batStored) ttf = ((batMax - batStored) / -drainRate) / 60.0;
    if (!double.IsInfinity(tte) && tte > 0)
    {
        if (double.IsInfinity(_etaSmooth) || _etaSmooth <= 0) _etaSmooth = tte;
        else _etaSmooth = _etaSmooth * (1 - EtaSmooth) + tte * EtaSmooth;
    }
    else _etaSmooth = double.PositiveInfinity;
    _etaHoldT += dt;
    if (_etaHoldT >= EtaHold) { _etaHoldT = 0; _etaShown = QuantizeEta(_etaSmooth); }
    tte = _etaShown;

    double h2 = 0, h2c = 0;
    foreach (var t in Grid.H2Tanks)
    {
        if (t == null || t.Closed) continue;
        h2c += t.Capacity;
        h2 += t.FilledRatio * t.Capacity;
    }
    double h2Frac = h2c > 0 ? h2 / h2c : 0;
    int jN = 0, jChg = 0, jRdy = 0;
    double jSum = 0;
    foreach (var jd in Grid.JumpDrives)
    {
        if (jd == null || jd.Closed) continue;
        jN++;
        double frac = jd.MaxStoredPower > 1e-6 ? jd.CurrentStoredPower / jd.MaxStoredPower : 0;
        jSum += frac;
        if (frac >= 0.999) jRdy++;
        else if (frac > 0.01) jChg++;
    }

    S.OutMW = genOut; S.MaxMW = genMax; S.DemandMW = demand;
    S.BatStored = batStored; S.BatMax = batMax; S.BatFrac = batFrac;
    S.BatIn = batIn; S.BatOut = batOut;
    S.ReactOut = reactOut; S.SolarOut = solarOut; S.EngOut = engOut;
    S.WindOut = windOut;
    S.FuelKg = fuel;
    S.BatN = Grid.Batteries.Count; S.ReactN = Grid.Reactors.Count;
    S.SolarN = Grid.Solars.Count; S.EngN = Grid.EngCount; S.WindN = Grid.WindCount;
    S.ReactOn = reactOn;
    S.BatCharging = chg; S.BatDischarging = dis; S.BatIdle = idle;
    S.H2Frac = h2Frac; S.NetMW = net;
    S.Headroom = genMax > 1e-6 ? 1.0 - genOut / genMax : 0;
    S.TteMin = tte; S.TtfMin = ttf;
    S.JumpN = jN; S.JumpCharging = jChg; S.JumpReady = jRdy;
    S.JumpChargeFrac = jN > 0 ? jSum / jN : 0;
    ComputeState();
}

void ComputeState()
{
    bool crit = S.BatMax > 0 && S.BatFrac <= Cfg.CritBatFrac;
    bool low = S.BatMax > 0 && S.BatFrac <= Cfg.LowBatFrac;
    bool draining = S.NetMW < -0.05 || drainRate > DrainEps;
    bool overload = S.MaxMW > 0 && S.OutMW / S.MaxMW >= Cfg.HighLoadFrac;
    bool noHead = S.MaxMW > 0 && S.Headroom < Cfg.SurplusTarget;
    bool lowFuel = S.ReactN > 0 && S.FuelKg < Cfg.FuelWarnKg;

    if (S.MaxMW < 0.01)                          S.StateId = 0;
    else if (crit && draining)                   S.StateId = 1;
    else if (lowFuel)                            S.StateId = 6;
    else if (overload || (noHead && draining))   S.StateId = 2;
    else if (S.BatN == 0)                        S.StateId = 7;
    else if (low && draining)                    S.StateId = 2;
    else if (S.Headroom >= Cfg.SurplusTarget && S.BatFrac > Cfg.LowBatFrac)
        S.StateId = S.NetMW > 2 ? 5 : 4;
    else S.StateId = 3;
}

// ── Auto power ───────────────────────────────────────────────────────────
bool TrackUnit(IMyFunctionalBlock b)
{
    long id = b.EntityId;
    bool on = b.Enabled && b.IsFunctional;
    if (on) { if (!OnSince.ContainsKey(id)) OnSince[id] = cycle; }
    else OnSince.Remove(id);
    return on;
}

void CountUnits(out int rOn, out int rTotal, out int eOn, out int eTotal)
{
    rOn = 0; rTotal = 0; eOn = 0; eTotal = 0;
    for (int i = 0; i < Grid.AutoReactors.Count; i++)
    {
        var r = Grid.AutoReactors[i];
        if (r == null || r.Closed) continue;
        rTotal++; if (TrackUnit(r)) rOn++;
    }
    for (int i = 0; i < Grid.AutoH2Engines.Count; i++)
    {
        var e = Grid.AutoH2Engines[i];
        if (e == null || e.Closed) continue;
        eTotal++; if (TrackUnit(e)) eOn++;
    }
}

void RefreshAutoCounts()
{
    int ro, rt, eo, et;
    CountUnits(out ro, out rt, out eo, out et);
    S.AutoReactorsOn = ro; S.AutoReactorsTotal = rt;
    S.AutoEnginesOn = eo; S.AutoEnginesTotal = et;
}

bool TrySwitch(IMyFunctionalBlock b, bool on)
{
    if (b == null || b.Closed) return false;
    long id = b.EntityId;
    bool enabled = b.Enabled && b.IsFunctional;
    if (on)
    {
        if (enabled || !b.IsFunctional) return false;
        b.Enabled = true;
        OnSince[id] = cycle;
        return true;
    }
    if (!enabled) return false;
    double since;
    if (!OnSince.TryGetValue(id, out since)) { OnSince[id] = cycle; return false; }
    if (cycle - since < Cfg.AutoMinRunSeconds) return false;
    b.Enabled = false;
    OnSince.Remove(id);
    return true;
}

bool SwitchOne(bool on)
{
    // Prefer highest MaxOutput unit (reactors first, then H2)
    IMyFunctionalBlock best = null;
    double bestMax = -1;
    for (int i = 0; i < Grid.AutoReactors.Count; i++)
    {
        var r = Grid.AutoReactors[i];
        if (r == null || r.Closed || !r.IsFunctional) continue;
        bool enabled = r.Enabled;
        if (on == enabled) continue;
        if (on && !enabled && r.MaxOutput > bestMax) { best = r; bestMax = r.MaxOutput; }
        else if (!on && enabled && r.MaxOutput > bestMax) { best = r; bestMax = r.MaxOutput; }
    }
    if (best != null && TrySwitch(best, on)) return true;
    best = null; bestMax = -1;
    for (int i = 0; i < Grid.AutoH2Engines.Count; i++)
    {
        var e = Grid.AutoH2Engines[i];
        if (e == null || e.Closed || !e.IsFunctional) continue;
        bool enabled = e.Enabled;
        if (on == enabled) continue;
        if (on && !enabled && e.MaxOutput > bestMax) { best = e; bestMax = e.MaxOutput; }
        else if (!on && enabled && e.MaxOutput > bestMax) { best = e; bestMax = e.MaxOutput; }
    }
    if (best != null && TrySwitch(best, on)) return true;
    return false;
}

void AutoManage()
{
    if (S.BatMax <= 0) return;
    bool draining = Cfg.AutoDeficitMinutes > 0 &&
                    !double.IsInfinity(S.TteMin) && S.TteMin > 0 &&
                    S.TteMin < Cfg.AutoDeficitMinutes;
    if (draining) { if (_deficitSince < 0) _deficitSince = cycle; }
    else _deficitSince = -1;
    bool deficitOk = _deficitSince >= 0 && cycle - _deficitSince >= DeficitConfirm;
    bool needPower = S.BatFrac < Cfg.AutoRampUpBatFrac || deficitOk;
    bool offIsSafe = true;
    double drainOff = S.DemandMW - (S.SolarOut + S.WindOut);
    if (Cfg.AutoDeficitMinutes > 0 && drainOff > 1e-6)
        offIsSafe = S.BatStored / drainOff * 60.0 >= Cfg.AutoDeficitMinutes;
    bool haveEnough = S.BatFrac >= Cfg.AutoRampDownBatFrac && !draining && offIsSafe;

    int rOn, rTotal, eOn, eTotal;
    CountUnits(out rOn, out rTotal, out eOn, out eTotal);
    if (cycle - _lastSwitchAt >= Cfg.AutoStageSeconds)
    {
        bool switched = false;
        if (needPower && (rOn + eOn == 0 || S.NetMW < -0.5)) switched = SwitchOne(true);
        else if (haveEnough) switched = SwitchOne(false);
        if (switched) { _lastSwitchAt = cycle; CountUnits(out rOn, out rTotal, out eOn, out eTotal); }
    }
    S.AutoReactorsOn = rOn; S.AutoReactorsTotal = rTotal;
    S.AutoEnginesOn = eOn;  S.AutoEnginesTotal = eTotal;
}

// ── Formatting ───────────────────────────────────────────────────────────
static double QuantizeEta(double m)
{
    if (double.IsInfinity(m) || double.IsNaN(m) || m <= 0) return double.PositiveInfinity;
    if (m >= 180) return Math.Round(m / 60.0) * 60.0;
    if (m >= 60)  return Math.Round(m / 30.0) * 30.0;
    if (m >= 15)  return Math.Round(m / 5.0) * 5.0;
    if (m >= 5)   return Math.Round(m);
    return Math.Max(1.0, Math.Round(m));
}

static string FmtEta(double m)
{
    if (double.IsInfinity(m) || double.IsNaN(m) || m <= 0) return "—";
    if (m >= 1440) return (int)(m / 1440) + "d " + (int)(m % 1440 / 60) + "h";
    if (m >= 60)
    {
        int h = (int)(m / 60), mi = (int)(m % 60);
        return mi == 0 ? h + "h" : h + "h " + mi + "m";
    }
    return (int)m + "m";
}

static string FmtMW(double mw)
{
    if (mw == 0) return "0.00 MW";
    if (Math.Abs(mw) >= 1000) return (mw / 1000).ToString("0.00") + " GW";
    if (Math.Abs(mw) >= 1) return mw.ToString("0.00") + " MW";
    return (mw * 1000).ToString("0") + " kW";
}

static string FmtMWh(double wh)
{
    if (wh >= 1000) return (wh / 1000).ToString("0.00") + " GWh";
    if (wh >= 1) return wh.ToString("0.00") + " MWh";
    return (wh * 1000).ToString("0") + " kWh";
}

string LocalTime()
{
    DateTime n = DateTime.Now;
    int h = n.Hour;
    string ap = h >= 12 ? "PM" : "AM";
    if (h == 0) h = 12; else if (h > 12) h -= 12;
    return n.ToString("ddd MMM dd yyyy", System.Globalization.CultureInfo.InvariantCulture)
         + $"  {h}:{n.Minute:00} {ap}";
}

string BattStateStr()
{
    if (S.BatN == 0) return "NO BATTERY";
    if (drainRate > DrainEps) return "DRAINING";
    if (drainRate < -DrainEps && S.BatFrac < 0.995) return "CHARGING";
    return "STABLE";
}

Color BattStateColor()
{
    if (S.BatN == 0) return T.Dim;
    if (drainRate > DrainEps) return T.Amber;
    if (drainRate < -DrainEps && S.BatFrac < 0.995) return T.Green;
    return T.Main;
}

string BackupStr()
{
    if (!Cfg.AutoPowerEnabled) return "OFF";
    int total = S.AutoReactorsTotal + S.AutoEnginesTotal;
    if (total == 0) return "NO UNITS";
    if (S.AutoReactorsOn + S.AutoEnginesOn == 0) return "STANDBY";
    string s = "ONLINE";
    if (S.AutoReactorsTotal > 0) s += $"   R {S.AutoReactorsOn}/{S.AutoReactorsTotal}";
    if (S.AutoEnginesTotal > 0) s += $"   H2 {S.AutoEnginesOn}/{S.AutoEnginesTotal}";
    return s;
}

Color BackupColor()
{
    if (!Cfg.AutoPowerEnabled) return T.Dim;
    int total = S.AutoReactorsTotal + S.AutoEnginesTotal;
    if (total == 0) return T.Amber;
    if (S.AutoReactorsOn + S.AutoEnginesOn == 0) return T.Blue;
    return T.Green;
}

void RefreshFrameText()
{
    string bs = BattStateStr();
    Ft.BattState = bs;
    Ft.BatStateColor = BattStateColor();
    Ft.BackupColor = BackupColor();
    Ft.BackupStatus = BackupStr();
    Ft.BackupLbl = "BACKUP  " + Ft.BackupStatus;
    double loadFr = S.MaxMW > 1e-6 ? S.OutMW / S.MaxMW : 0;
    Ft.LoadPct = (loadFr * 100).ToString("0") + "%";
    Ft.HeadPct = (Cl(S.Headroom, 0, 1) * 100).ToString("0") + "%";
    Ft.NetMW = S.NetMW.ToString("+0.00;-0.00") + " MW";
    Ft.BatPctInt = S.BatMax <= 0 ? "N/A" : (S.BatFrac * 100).ToString("0") + "%";
    Ft.BatStored = S.BatMax <= 0 ? "—" : FmtMWh(S.BatStored);
    Ft.BatSub = S.BatMax <= 0 ? "NO BANKS" : Ft.BatStored + "  " + bs;
    Ft.GenPair = S.OutMW.ToString("0.00") + " / " + S.MaxMW.ToString("0.00") + " MW";
    Ft.DemandMW = S.DemandMW.ToString("0.00") + " MW";

    if (S.BatN > 0)
    {
        string row = (S.BatFrac * 100).ToString("0.0") + "%  " + bs;
        if (drainRate > DrainEps && S.TteMin > 0 && !double.IsInfinity(S.TteMin))
            row += " · " + FmtEta(S.TteMin);
        else if (drainRate < -DrainEps && S.TtfMin > 0 && !double.IsInfinity(S.TtfMin))
            row += " · " + FmtEta(S.TtfMin);
        Ft.BatRow = row;
    }
    else Ft.BatRow = "NONE";

    if (S.ReactN > 0)
    {
        string row = S.FuelKg.ToString("0.0") + " kg";
        if (S.ReactOut > 1e-6 && S.FuelKg > 0)
            row += " · " + FmtEta(S.FuelKg / (S.ReactOut * KgPerMWs) / 60.0);
        Ft.FuelRow = row + $"  ({S.ReactOn}/{S.ReactN} RTR)";
    }
    else Ft.FuelRow = "NO REACTORS";

    Ft.GridRow = $"{S.BatN} BAT · {S.ReactN} RTR · {S.SolarN} SOL · {S.EngN} ENG · {S.WindN} WND";
}

// ── Boot sequence ────────────────────────────────────────────────────────
void StartBoot()
{
    booting = true;
    bootStep = 0; bootT = 0; bootStepT = 1;
    bootDisp = 0; bootHold = 0; bootDraw = 0;
    _pbHold = 0;
    for (int i = 0; i < BootSteps; i++) BootInfo[i] = null;
    bootGreeting = Voice.BootGreeting();
    try
    {
        var pb = Me.GetSurface(0);
        if (pb != null)
        {
            pb.ContentType = ContentType.SCRIPT;
            pb.Script = "";
            pb.ScriptBackgroundColor = new Color(4, 8, 14);
        }
    }
    catch { }
    try { DrawBootAll(); } catch { }
    Runtime.UpdateFrequency = UpdateFrequency.Update1;
}

void RunBoot()
{
    double dt = Math.Min(0.25, Math.Max(0.001, Runtime.TimeSinceLastRun.TotalSeconds));
    bootT += dt; bootStepT += dt; bootDraw += dt; cycle += dt;
    try
    {
        double interval = Cfg.ShowBoot ? 0.22 : 0.0;
        while (bootStep < BootSteps && bootStepT >= interval)
        {
            bootStepT = 0;
            int step = bootStep;
            try { BootWork(step); } catch { BootInfo[step] = "ERROR"; }
            bootStep++;
        }
        double target = 100.0 * bootStep / BootSteps;
        if (!Cfg.ShowBoot) bootDisp = target;
        else
        {
            double gap = target - bootDisp;
            if (gap > 0) bootDisp += Math.Min(gap, Math.Max(12.0, gap * 4.0) * dt);
        }
        if (bootT > BootTimeout) { bootStep = BootSteps; bootDisp = 100.0; }
        bool full = bootStep >= BootSteps && bootDisp >= 99.9;
        if (full) bootHold += dt;
        bool done = full && (!Cfg.ShowBoot || bootHold > 0.7);
        if (!done && Cfg.ShowBoot && bootDraw > 0.06) { bootDraw = 0; DrawBootAll(); }
        if (done) FinishBoot();
    }
    catch { FinishBoot(); }
}

void BootWork(int step)
{
    switch (step)
    {
        case 0: LoadConfig(); T = Theme.Build(Cfg.ThemeName); BootInfo[0] = "OK"; break;
        case 1:
            Grid.Refresh(this, Cfg);
            ForceScriptMode();
            OnSince.Clear();
            BootInfo[1] = Grid.Producers.Count + " PRODUCERS";
            break;
        case 2: BootInfo[2] = Grid.Batteries.Count + " BATTERIES"; break;
        case 3: BootInfo[3] = Grid.Reactors.Count + " RTR  " + Grid.Solars.Count + " SOL"; break;
        case 4: SamplePower(0.0, true); BootInfo[4] = S.FuelKg.ToString("0.0") + " kg U"; break;
        default: BootInfo[5] = Surfaces.Count + " LCD"; break;
    }
}

void FinishBoot()
{
    booting = false;
    tDraw = 0;
    _lastSurCount = -1;
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
    try
    {
        Grid.Refresh(this, Cfg);
        ForceScriptMode();
        SamplePower(0.0, true);
        RefreshAutoCounts();
    }
    catch { }
    _monitorT = MonitorTick + 1.0;
    tScan = Cfg.ScanInterval + 1.0f;
    DrawAll();
}

// ── Render primitives ────────────────────────────────────────────────────
void OpenFrame(IMyTextSurface s) { CloseFrame(); frame = s.DrawFrame(); frameOpen = true; }
void CloseFrame() { if (!frameOpen) return; frameOpen = false; frame.Dispose(); }

void SafeArea()
{
    CX0 = W * Cfg.SafeMargin; CY0 = H * Cfg.SafeMargin;
    CX1 = W * (1f - Cfg.SafeMargin); CY1 = H * (1f - Cfg.SafeMargin);
}

void R(float x, float y, float w, float h, Color c)
{
    var sp = MySprite.CreateSprite("SquareSimple",
        new Vector2(off.X + x + w / 2f, off.Y + y + h / 2f), new Vector2(w, h));
    sp.Color = c; frame.Add(sp);
}

void TB(string t, float x, float y, float sc, Color c, TextAlignment al = TextAlignment.LEFT)
{
    var sp = MySprite.CreateText(t, Cfg.FontId, c, sc, al);
    sp.Position = new Vector2(off.X + x, off.Y + y);
    frame.Add(sp);
}

void Box(float x, float y, float w, float h, Color c, float t)
{ R(x, y, w, t, c); R(x, y + h - t, w, t, c); R(x, y, t, h, c); R(x + w - t, y, t, h, c); }

void Dot(float cx, float cy, float r, Color c) { R(cx - r, cy - r, r * 2, r * 2, c); }

void Rot(float x, float y, float w, float h, float rot, Color c)
{
    var sp = MySprite.CreateSprite("SquareSimple",
        new Vector2(off.X + x, off.Y + y), new Vector2(w, h));
    sp.Color = c; sp.RotationOrScale = rot; frame.Add(sp);
}

static double Cl(double v, double a, double b) { return Math.Max(a, Math.Min(b, v)); }

void Panel(float x, float y, float w, float h)
{
    R(x, y, w, h, T.PanelBg);
    Box(x, y, w, h, T.PanelBorder, U);
}

void Layout(IMyTextSurface s)
{
    Vector2 sz = s.SurfaceSize;
    off = (s.TextureSize - sz) / 2f;
    W = sz.X; H = sz.Y; U = Math.Min(W, H) / 512f;
}

// ── Arc gauge ────────────────────────────────────────────────────────────
void ArcGauge(float cx, float cy, float r, double fr, Color lit, Color offCol, int segs, bool glow = true)
{
    if (double.IsNaN(fr) || double.IsInfinity(fr)) fr = 0;
    fr = Cl(fr, 0, 1);
    const double startA = 150.0, sweepDeg = 240.0;
    float density = U > 1.5f ? 0.4f : (U > 1.0f ? 0.6f : 0.85f);
    int segsCap = Math.Max(18, (int)(36 * density));
    if (segs < 28) segs = 28;
    if (segs > segsCap) segs = segsCap;
    float tl = Math.Max(5.5f * U, r * 0.19f);
    float tw = Math.Max(1.9f * U, r * 0.062f);
    int litN = (int)Math.Round(fr * segs);
    if (fr > 0.001 && litN == 0) litN = 1;
    Color offTone = new Color((int)offCol.R, (int)offCol.G, (int)offCol.B);

    float orr = r + tl * 1.55f;
    int on = Math.Max(24, (int)(50 * density));
    for (int k = 0; k < on; k++)
    {
        double tt = (double)k / (on - 1), deg = startA + tt * sweepDeg;
        float a = (float)(deg * Math.PI / 180.0);
        float hh = k % 4 == 0 ? 2.1f * U : (k % 2 == 0 ? 1.35f * U : 0.8f * U);
        Rot(cx + (float)Math.Cos(a) * orr, cy + (float)Math.Sin(a) * orr,
            0.7f * U, hh, a + (float)(Math.PI / 2), new Color(T.Dim, 1.0f));
    }
    int ticks = Math.Max(16, (int)(34 * density));
    float tr = r + tl * 1.05f;
    for (int k = 0; k <= ticks; k++)
    {
        double tt = (double)k / ticks, deg = startA + tt * sweepDeg;
        float a = (float)(deg * Math.PI / 180.0);
        bool major = k % 8 == 0, medium = k % 2 == 0;
        float len = major ? 9.5f * U : (medium ? 5.5f * U : 3.0f * U);
        float ww = major ? 2.2f * U : (medium ? 1.4f * U : 0.9f * U);
        Color tc = major ? lit : (medium ? new Color(T.Acc, 0.85f) : new Color(T.Acc, 0.55f));
        Rot(cx + (float)Math.Cos(a) * tr, cy + (float)Math.Sin(a) * tr,
            ww, len, a + (float)(Math.PI / 2), tc);
    }
    int irn = Math.Max(12, (int)(24 * density));
    float ir = r * 0.58f;
    for (int k = 0; k < irn; k++)
    {
        double tt = (double)k / (irn - 1), deg = startA + tt * sweepDeg;
        float a = (float)(deg * Math.PI / 180.0);
        Dot(cx + (float)Math.Cos(a) * ir, cy + (float)Math.Sin(a) * ir, 0.5f * U, new Color(T.Dim, 0.85f));
    }
    for (int k = 0; k < segs; k++)
    {
        double tt = (double)k / (segs - 1), deg = startA + tt * sweepDeg;
        float a = (float)(deg * Math.PI / 180.0);
        Rot(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r,
            tw * 0.88f, tl * 0.92f, a + (float)(Math.PI / 2), offTone);
    }
    for (int k = 0; k < litN; k++)
    {
        double tt = (double)k / (segs - 1), deg = startA + tt * sweepDeg;
        float a = (float)(deg * Math.PI / 180.0);
        float px = cx + (float)Math.Cos(a) * r, py = cy + (float)Math.Sin(a) * r;
        float grad = 0.50f + 0.50f * ((float)k / Math.Max(1, litN - 1));
        Color c = new Color(
            (int)(lit.R * grad + 255 * (1 - grad) * 0.08f),
            (int)(lit.G * grad + 255 * (1 - grad) * 0.08f),
            (int)(lit.B * grad + 255 * (1 - grad) * 0.08f));
        if (glow && k == litN - 1)
        {
            Rot(px, py, tw * 2.0f, tl * 1.3f, a + (float)(Math.PI / 2), new Color(T.Glow, 0.4f));
            Rot(px, py, tw * 1.3f, tl * 1.15f, a + (float)(Math.PI / 2), T.Glow);
            continue;
        }
        Rot(px, py, tw, tl, a + (float)(Math.PI / 2), c);
    }
    for (int e = 0; e < 2; e++)
    {
        double deg = startA + e * sweepDeg;
        float a = (float)(deg * Math.PI / 180.0);
        float er = r + tl * 1.3f;
        Rot(cx + (float)Math.Cos(a) * er, cy + (float)Math.Sin(a) * er,
            2.0f * U, 4.5f * U, a + (float)(Math.PI / 2), lit);
    }
}

// ── Grad bar ─────────────────────────────────────────────────────────────
void GradBar(float x, float y, float w, float h, double fr, Color c, bool glow = false)
{
    if (double.IsNaN(fr) || double.IsInfinity(fr)) fr = 0;
    fr = Cl(fr, 0, 1);
    float pad = 1.3f * U;
    Box(x, y, w, h, new Color(T.Dim, 0.9f), 1.1f * U);
    float ix = x + pad * 1.5f, iy = y + pad * 1.5f;
    float iw = w - pad * 3f, ih = h - pad * 3f;
    R(ix, iy, iw, ih, new Color(T.Dim, 0.3f));
    int ticks = Math.Max(4, (int)(w / (12 * U)));
    for (int i = 0; i <= ticks; i++)
    {
        float tx = ix + iw * i / ticks;
        float th = i % 2 == 0 ? ih * 0.35f : ih * 0.18f;
        R(tx - 0.4f * U, iy, 0.8f * U, th, new Color(T.Acc, 0.35f));
    }
    float fw = iw * (float)fr;
    if (fr > 0 && fw < U) fw = U;
    if (fw > 0.05f * U)
    {
        R(ix, iy, fw, ih, c);
        R(ix, iy, fw, Math.Max(U, ih * 0.25f), new Color(255, 255, 255, 35));
        if (glow && fr > 0.02)
            R(ix + fw - 1.2f * U, iy - 0.4f * U, 2.5f * U, ih + 0.8f * U, new Color(T.Glow, 0.45f));
    }
}

// ── Source mix banner ────────────────────────────────────────────────────
void SourceMix(float x, float y, float w)
{
    double total = S.ReactOut + S.SolarOut + S.EngOut + S.WindOut + S.BatOut;
    string[] names = { "RTR", "SOL", "H2", "WND", "BAT" };
    double[] values = { S.ReactOut, S.SolarOut, S.EngOut, S.WindOut, S.BatOut };
    Color[] cols = { T.Main, new Color(255, 220, 80), T.Amber, T.Blue, new Color(100, 200, 140) };
    float[] widths = new float[5];
    if (total < 1e-6) for (int i = 0; i < 5; i++) widths[i] = w / 5f;
    else               for (int i = 0; i < 5; i++) widths[i] = w * (float)(values[i] / total);
    float banH = 14 * U, px = x;
    for (int i = 0; i < 5; i++)
    {
        float sw = widths[i];
        if (sw < 0.5f) { px += sw; continue; }
        Color col = cols[i];
        R(px, y, sw, banH, new Color(col, 0.30f));
        R(px, y, sw, 1.4f * U, col);
        R(px, y + banH - 1.4f * U, sw, 1.4f * U, col);
        R(px, y, U, banH, new Color(0f, 0f, 0f, 0.85f));
        px += sw;
    }
    float rowY = y + banH + 6 * U;
    px = x;
    for (int i = 0; i < 5; i++)
    {
        float sw = widths[i];
        if (sw < 0.5f) { px += sw; continue; }
        float cx = px + sw * 0.5f;
        Glyph(cx - 24 * U, rowY, cols[i], i);
        TB(names[i], cx - 6 * U, rowY, 0.50f * U, cols[i]);
        px += sw;
    }
}

void Glyph(float x, float y, Color c, int kind)
{
    float s = 4f * U;
    switch (kind)
    {
        case 0:
            Rot(x + s, y + s - 1.5f * U, 1.6f * U, s * 2f, (float)Math.PI / 2 + 0.7f, c);
            Rot(x + s, y + s - 1.5f * U, 1.6f * U, s * 2f, (float)Math.PI / 2 - 0.7f, c);
            R(x + s - 3f * U, y + s + 2f * U, 6f * U, U, c);
            break;
        case 1:
            Rot(x + s, y + s, 1.4f * U, s * 1.9f,  (float)Math.PI / 4, c);
            Rot(x + s, y + s, 1.4f * U, s * 1.9f, -(float)Math.PI / 4, c);
            break;
        case 2:
            Rot(x + s, y + s, 2f * U, s * 2f, (float)Math.PI / 4, c);
            break;
        case 3:
            R(x + 1.5f * U, y + s - 0.7f * U, s * 1.4f, 1.4f * U, c);
            Rot(x + s * 1.7f, y + s - 0.5f * U, 1.4f * U, 1.6f * U,  0.7f, c);
            Rot(x + s * 1.7f, y + s - 0.5f * U, 1.4f * U, 1.6f * U, -0.7f, c);
            break;
        case 4:
            R(x + s - 2f * U, y + s - 0.5f * U, 4f * U, U, c);
            R(x + s - 0.5f * U, y + s - 2f * U, U, 4f * U, c);
            break;
    }
}

// ── Page header ──────────────────────────────────────────────────────────
void PageHeader(float topY)
{
    float barH = 32 * U;
    R(CX0 + 2 * U, topY, 3.2f * U, barH, T.Main);
    R(CX0 + 7 * U, topY, 3.2f * U, barH, T.Main);
    float ts = 1.05f * U;
    TB("V-Power", CX0 + 16 * U, topY + ts * 10f, ts, T.Main);
    float cs = 0.55f * U;
    TB(LocalTime(), CX1 - 6 * U, topY + cs * 8f, cs, T.Acc, TextAlignment.RIGHT);
}

// ── Page dispatch ────────────────────────────────────────────────────────
void DrawAll()
{
    RefreshFrameText();
    if (_monitorT >= MonitorTick) { _monitorT = 0; WritePBMonitor(); }
    bool deferred = false;
    for (int i = 0; i < Surfaces.Count; i++)
    {
        var s = Surfaces[i];
        if (s == null) continue;
        long sid = i < SurIds.Count ? SurIds[i] : 0;
        int defers = 0;
        DeferCount.TryGetValue(sid, out defers);
        bool capReached = defers >= MaxDefers;
        bool mustDefer = false;
        if (!Ready.Contains(sid))
        {
            Ready.Add(sid);
            ForceScriptMode(s);
            mustDefer = true;
        }
        else if (ForceScriptMode(s)) mustDefer = true;
        else
        {
            Vector2 sz = s.SurfaceSize, tx = s.TextureSize;
            if (float.IsNaN(sz.X) || float.IsNaN(sz.Y) || sz.X < 32f || sz.Y < 32f ||
                float.IsNaN(tx.X) || float.IsNaN(tx.Y) || tx.X < 32f || tx.Y < 32f)
                mustDefer = true;
        }
        if (mustDefer && !capReached) { DeferCount[sid] = defers + 1; deferred = true; continue; }
        if (defers > 0) DeferCount.Remove(sid);
        string pg = i < SurPages.Count ? SurPages[i] : "main";
        try
        {
            switch (pg)
            {
                case "detail": case "mix":                    DrawDetail(s); break;
                case "reactors": case "reactor": case "rtr":  DrawReactors(s); break;
                case "solar": case "sol":                     DrawSolar(s); break;
                case "h2": case "hydrogen": case "engines": case "engine": DrawH2Engines(s); break;
                case "wind": case "wnd":                      DrawWind(s); break;
                case "battery": case "batteries": case "bat": DrawBattery(s); break;
                case "grids": case "ships": case "conn":      DrawGrids(s); break;
                default:                                      DrawMain(s); break;
            }
        }
        catch { }
        finally { CloseFrame(); }
    }
    if (deferred) tDraw = Cfg.DrawInterval + 1.0;
}

// ── Main HUD ─────────────────────────────────────────────────────────────
void DrawMain(IMyTextSurface s)
{
    Layout(s);
    OpenFrame(s);
    R(0, 0, W, H, T.Bg);
    SafeArea();
    float xL = CX0 + 6 * U, xR = CX1 - 6 * U, cw = xR - xL;
    PageHeader(CY0 + 2 * U);
    float banY = CY0 + 42 * U, banH = 50 * U;
    Panel(xL, banY, cw, banH);
    Color accent = Voice.Color;
    float pulse = Cfg.PersonaEnabled ? (float)(0.7 + 0.3 * Math.Sin(cycle * 2.5)) : 1f;
    R(xL + U, banY + U, 2.4f * U, banH - 2 * U, new Color(accent, pulse));
    TB(Voice.Title, xL + 12 * U, banY + 6 * U, 0.88f * U, accent);
    TB(Fit(Voice.Body, 0.52f * U, cw - 24f * U), xL + 12 * U, banY + 28 * U, 0.52f * U, new Color(T.Acc, 0.95f));

    float gTop = banY + banH + 20 * U;
    float gArea = Math.Min(H * 0.26f, 116 * U);
    float gr = Math.Max(30 * U, gArea * 0.5f);
    float gcy = gTop + gr + 4 * U;
    float colW = cw / 3f;
    float gx0 = xL + colW * 0.5f, gx1 = xL + colW * 1.5f, gx2 = xL + colW * 2.5f;

    ArcGauge(gx0, gcy, gr, S.MaxMW > 1e-6 ? S.OutMW / S.MaxMW : 0, T.Main, new Color(T.Dim, 0.35f), 40);
    TB("LOAD",     gx0, gcy - 16 * U, 0.56f * U, T.Main, TextAlignment.CENTER);
    TB(Ft.LoadPct, gx0, gcy + 2 * U,  1.12f * U, T.Main, TextAlignment.CENTER);
    TB("MIN", gx0 - gr * 0.88f, gcy + gr + 5 * U, 0.40f * U, new Color(T.Acc, 0.85f), TextAlignment.CENTER);
    TB("MAX", gx0 + gr * 0.88f, gcy + gr + 5 * U, 0.40f * U, new Color(T.Acc, 0.85f), TextAlignment.CENTER);

    ArcGauge(gx1, gcy, gr, S.BatFrac, S.BatMax <= 0 ? T.Dim : T.Main, new Color(T.Dim, 0.35f), 40);
    TB("BATTERY",   gx1, gcy - 16 * U, 0.56f * U, T.Main, TextAlignment.CENTER);
    TB(Ft.BatPctInt, gx1, gcy + 2 * U,  1.12f * U, T.Main, TextAlignment.CENTER);
    TB(Ft.BatSub,    gx1, gcy + gr + 5 * U, 0.42f * U, Ft.BatStateColor, TextAlignment.CENTER);

    ArcGauge(gx2, gcy, gr, Cl(S.Headroom, 0, 1), T.Green, new Color(T.GreenDim, 0.45f), 40);
    TB("HEADROOM", gx2, gcy - 16 * U, 0.56f * U, T.Green, TextAlignment.CENTER);
    TB(Ft.HeadPct, gx2, gcy + 2 * U,  1.12f * U, T.Green, TextAlignment.CENTER);
    TB(Ft.NetMW,   gx2, gcy + gr + 5 * U, 0.46f * U, new Color(T.Acc, 0.95f), TextAlignment.CENTER);

    float mixLabelY = gcy + gr + 22 * U;
    TB("SOURCE MIX", xL, mixLabelY, 0.54f * U, T.Main);
    float mixY = mixLabelY + 14 * U;
    SourceMix(xL, mixY, cw);

    float panelY = mixY + 36 * U;
    float panelH = 36 * U;
    float halfW = (cw - 6 * U) / 2f;

    Panel(xL, panelY, halfW, panelH);
    bool hasH2 = Grid.H2Tanks.Count > 0;
    Color h2c = hasH2 ? T.Cyan : T.Dim;
    R(xL + 6 * U, panelY + 6 * U, 3.0f * U, 9 * U, h2c);
    TB("HYDROGEN", xL + 14 * U, panelY + 11 * U, 0.46f * U, h2c);
    string h2Str = !hasH2 ? "NO TANKS" : (S.H2Frac >= 0.995 ? "FULL" : (S.H2Frac * 100).ToString("0") + "%");
    TB(h2Str, xL + halfW - 10 * U, panelY + 11 * U, 0.46f * U, h2c, TextAlignment.RIGHT);
    if (hasH2)
    {
        float bx = xL + 8 * U, by = panelY + 26 * U, bw = halfW - 16 * U;
        R(bx, by, bw, 5 * U, new Color(T.Dim, 0.55f));
        R(bx, by, bw * (float)Cl(S.H2Frac, 0, 1), 5 * U, T.Cyan);
    }

    float jdX = xL + halfW + 6 * U;
    Panel(jdX, panelY, halfW, panelH);
    R(jdX + 6 * U, panelY + 6 * U, 3.0f * U, 9 * U, T.Gold);
    TB("JUMP DRIVE", jdX + 14 * U, panelY + 11 * U, 0.46f * U, T.Gold);
    if (S.JumpN == 0)
        TB("NO DRIVES", jdX + halfW - 10 * U, panelY + 11 * U, 0.46f * U, T.Dim, TextAlignment.RIGHT);
    else
    {
        string js; Color jc;
        if (S.JumpReady == S.JumpN) { js = $"READY {S.JumpN} DRIVES"; jc = T.Green; }
        else if (S.JumpCharging > 0) { js = $"CHARGING {S.JumpChargeFrac * 100:0}%"; jc = T.Gold; }
        else { js = $"IDLE {S.JumpN} DRIVES"; jc = T.Acc; }
        TB(js, jdX + halfW - 10 * U, panelY + 11 * U, 0.42f * U, jc, TextAlignment.RIGHT);
        GradBar(jdX + 8 * U, panelY + 26 * U, halfW - 16 * U, 5 * U,
            S.JumpChargeFrac, S.JumpReady > 0 ? T.Green : T.Gold, true);
    }

    float footH = Cfg.ShowFooter ? 28 * U : 0f;
    float footY = CY1 - footH;
    float rowY = panelY + panelH + 6 * U;
    float rowsBot = footY - 4 * U;
    float rowH = Math.Max(4f, Math.Min(20 * U, (rowsBot - rowY) / 5f));
    Row(ref rowY, rowH, xL, xR, "GENERATION", Ft.GenPair,   T.Main, rowsBot);
    Row(ref rowY, rowH, xL, xR, "DEMAND",     Ft.DemandMW,  T.Main, rowsBot);
    Row(ref rowY, rowH, xL, xR, "BATTERY",    Ft.BatRow,    Ft.BatStateColor, rowsBot);
    Row(ref rowY, rowH, xL, xR, "URANIUM",    Ft.FuelRow,
        S.ReactN > 0 && S.FuelKg < Cfg.FuelWarnKg ? T.Warn : T.Main, rowsBot);
    Row(ref rowY, rowH, xL, xR, "GRID",       Ft.GridRow,   T.Acc, rowsBot);

    if (Cfg.ShowFooter)
    {
        Panel(xL, footY, cw, footH);
        R(xL + U, footY + U, 2.4f * U, footH - 2 * U, accent);
        TB(Ft.BackupLbl, xL + 12 * U, footY + footH * 0.5f - 5 * U, 0.56f * U, Ft.BackupColor);
        TB(Ft.GenPair, xR - 12 * U, footY + footH * 0.5f - 5 * U, 0.56f * U, T.Main, TextAlignment.RIGHT);
    }
    CloseFrame();
}

void Row(ref float y, float h, float xL, float xR, string label, string val, Color vc, float yMax)
{
    if (y + h > yMax) return;
    float sc = Math.Min(0.52f * U, h * 0.0275f);
    float ty = y + Math.Max(0f, (h - sc * 29f) * 0.5f - 0.5f * U);
    TB(label, xL + 2 * U, ty, sc, T.Main);
    TB(val, xR - 2 * U, ty, sc, vc, TextAlignment.RIGHT);
    R(xL, y + h - 0.8f * U, xR - xL, 0.7f * U, new Color(T.Dim, 0.9f));
    y += h;
}

// ── Source page helpers ──────────────────────────────────────────────────
void PageTitle(float xL, float xR, string title, string subtitle, Color accent, ref float y)
{
    float h = 44 * U;
    Panel(xL, y, xR - xL, h);
    R(xL + U, y + U, 2.4f * U, h - 2 * U, accent);
    TB(title, xL + 12 * U, y + 6 * U, 0.76f * U, accent);
    if (!string.IsNullOrEmpty(subtitle))
        TB(subtitle, xL + 12 * U, y + 24 * U, 0.46f * U, T.Acc);
    y += h + 16 * U;
}

void PageBigOutput(float xL, float xR, string label, double outMW, double maxMW, Color accent, ref float y)
{
    TB(label, xL, y, 0.50f * U, T.Acc);
    y += 16 * U;
    TB(FmtMW(outMW) + " / " + FmtMW(maxMW), xL, y, 1.15f * U, accent);
    double frac = maxMW > 1e-6 ? outMW / maxMW : 0;
    TB((frac * 100).ToString("0") + "%", xR, y + 4 * U, 0.62f * U, T.Acc, TextAlignment.RIGHT);
    y += 38 * U;
    GradBar(xL, y, xR - xL, 10 * U, frac, accent, true);
    y += 22 * U;
}

void InfoRow(float xL, float xR, string label, string val, Color vc, ref float y, float yLim)
{
    if (y + 20 * U > yLim) return;
    float h = 20 * U;
    TB(label, xL, y, 0.50f * U, T.Main);
    TB(val, xR, y, 0.50f * U, vc, TextAlignment.RIGHT);
    R(xL, y + h - 0.8f * U, xR - xL, 0.7f * U, new Color(T.Dim, 0.9f));
    y += h;
}

void BarRow(float xL, float xR, string label, string val, double frac, Color c, ref float y, float yLim)
{
    if (y + 34 * U > yLim) return;
    TB(label, xL, y, 0.50f * U, T.Acc);
    TB(val, xR, y, 0.50f * U, c, TextAlignment.RIGHT);
    y += 16 * U;
    GradBar(xL, y, xR - xL, 8 * U, frac, c, true);
    y += 20 * U;
}

void SourceFooter()
{
    if (!Cfg.ShowFooter) return;
    float xL = CX0 + 6 * U, xR = CX1 - 6 * U;
    float footH = 40 * U, footY = CY1 - footH;
    Panel(xL, footY, xR - xL, footH);
    R(xL + U, footY + U, 2.4f * U, footH - 2 * U, Voice.Color);
    TB(Voice.Title, xL + 12 * U, footY + footH * 0.5f - 7 * U, 0.70f * U, Voice.Color);
    TB(Fit(Voice.Body, 0.46f * U, (xR - xL) * 0.52f),
        xR - 12 * U, footY + footH * 0.5f - 7 * U, 0.46f * U, T.Acc, TextAlignment.RIGHT);
}

// ── Source pages ─────────────────────────────────────────────────────────
void DrawReactors(IMyTextSurface s)
{
    Layout(s); OpenFrame(s); R(0, 0, W, H, T.Bg); SafeArea(); PageHeader(CY0 + 2 * U);
    float xL = CX0 + 6 * U, xR = CX1 - 6 * U;
    float y = CY0 + 42 * U;
    float lim = CY1 - (Cfg.ShowFooter ? 44 * U : 4 * U);
    PageTitle(xL, xR, "REACTORS",
        $"{S.ReactN} {(S.ReactN == 1 ? "unit" : "units")}  ·  {S.ReactOn} online",
        T.Main, ref y);
    PageBigOutput(xL, xR, "OUTPUT", S.ReactOut, Grid.ReactMax, T.Main, ref y);
    Color fuelC = S.ReactN > 0 && S.FuelKg < Cfg.FuelWarnKg ? T.Warn : T.Main;
    InfoRow(xL, xR, "FUEL", S.FuelKg.ToString("0.0") + " kg U", fuelC, ref y, lim);
    if (S.ReactOut > 1e-6 && S.FuelKg > 0)
    {
        double rt = S.FuelKg / (S.ReactOut * KgPerMWs) / 60.0;
        InfoRow(xL, xR, "RUNTIME", FmtEta(rt),
            rt < 30 ? T.Warn : (rt < 120 ? T.Amber : T.Acc), ref y, lim);
    }
    if (S.ReactN > 0)
        InfoRow(xL, xR, "PER REACTOR", (S.FuelKg / S.ReactN).ToString("0.0") + " kg", T.Acc, ref y, lim);
    InfoRow(xL, xR, "ONLINE", $"{S.ReactOn} / {S.ReactN}", T.Acc, ref y, lim);
    InfoRow(xL, xR, "AUTO MANAGED",
        S.AutoReactorsTotal > 0
            ? $"{S.AutoReactorsOn}/{S.AutoReactorsTotal}  {(Cfg.AutoPowerEnabled ? "ENABLED" : "DISABLED")}"
            : "NONE TAGGED",
        Ft.BackupColor, ref y, lim);
    SourceFooter();
    CloseFrame();
}

void DrawSolar(IMyTextSurface s)
{
    Layout(s); OpenFrame(s); R(0, 0, W, H, T.Bg); SafeArea(); PageHeader(CY0 + 2 * U);
    float xL = CX0 + 6 * U, xR = CX1 - 6 * U;
    float y = CY0 + 42 * U;
    float lim = CY1 - (Cfg.ShowFooter ? 44 * U : 4 * U);
    Color acc = new Color(255, 220, 80);
    PageTitle(xL, xR, "SOLAR", $"{S.SolarN} {(S.SolarN == 1 ? "panel" : "panels")}", acc, ref y);
    PageBigOutput(xL, xR, "OUTPUT", S.SolarOut, Grid.SolarMax, acc, ref y);
    InfoRow(xL, xR, "CAPACITY USE",
        (Grid.SolarMax > 1e-6 ? S.SolarOut / Grid.SolarMax * 100 : 0).ToString("0") + "%",
        T.Acc, ref y, lim);
    double total = S.ReactOut + S.SolarOut + S.EngOut + S.WindOut + S.BatOut;
    InfoRow(xL, xR, "GRID SHARE",
        total > 1e-6 ? (S.SolarOut / total * 100).ToString("0") + "%" : "—", T.Acc, ref y, lim);
    if (S.SolarN > 0)
        InfoRow(xL, xR, "PER PANEL", FmtMW(S.SolarOut / S.SolarN), T.Acc, ref y, lim);
    SourceFooter();
    CloseFrame();
}

void DrawH2Engines(IMyTextSurface s)
{
    Layout(s); OpenFrame(s); R(0, 0, W, H, T.Bg); SafeArea(); PageHeader(CY0 + 2 * U);
    float xL = CX0 + 6 * U, xR = CX1 - 6 * U;
    float y = CY0 + 42 * U;
    float lim = CY1 - (Cfg.ShowFooter ? 44 * U : 4 * U);
    PageTitle(xL, xR, "H2 ENGINES", $"{S.EngN} {(S.EngN == 1 ? "engine" : "engines")}", T.Amber, ref y);
    PageBigOutput(xL, xR, "OUTPUT", S.EngOut, Grid.EngMax, T.Amber, ref y);
    bool hasH2 = Grid.H2Tanks.Count > 0;
    if (hasH2)
        BarRow(xL, xR, "HYDROGEN",
            S.H2Frac >= 0.995 ? "FULL" : (S.H2Frac * 100).ToString("0") + "%",
            S.H2Frac, T.Cyan, ref y, lim);
    InfoRow(xL, xR, "AUTO MANAGED",
        S.AutoEnginesTotal > 0
            ? $"{S.AutoEnginesOn}/{S.AutoEnginesTotal}  {(Cfg.AutoPowerEnabled ? "ENABLED" : "DISABLED")}"
            : "NONE TAGGED",
        Ft.BackupColor, ref y, lim);
    InfoRow(xL, xR, "FUEL", hasH2 ? "HYDROGEN TANKS" : "NO TANKS",
        hasH2 ? T.Cyan : T.Dim, ref y, lim);
    if (S.EngN > 0)
        InfoRow(xL, xR, "PER ENGINE", FmtMW(S.EngOut / S.EngN), T.Acc, ref y, lim);
    SourceFooter();
    CloseFrame();
}

void DrawWind(IMyTextSurface s)
{
    Layout(s); OpenFrame(s); R(0, 0, W, H, T.Bg); SafeArea(); PageHeader(CY0 + 2 * U);
    float xL = CX0 + 6 * U, xR = CX1 - 6 * U;
    float y = CY0 + 42 * U;
    float lim = CY1 - (Cfg.ShowFooter ? 44 * U : 4 * U);
    PageTitle(xL, xR, "WIND", $"{S.WindN} {(S.WindN == 1 ? "turbine" : "turbines")}", T.Blue, ref y);
    PageBigOutput(xL, xR, "OUTPUT", S.WindOut, Grid.WindMax, T.Blue, ref y);
    InfoRow(xL, xR, "CAPACITY USE",
        (Grid.WindMax > 1e-6 ? S.WindOut / Grid.WindMax * 100 : 0).ToString("0") + "%",
        T.Acc, ref y, lim);
    double total = S.ReactOut + S.SolarOut + S.EngOut + S.WindOut + S.BatOut;
    InfoRow(xL, xR, "GRID SHARE",
        total > 1e-6 ? (S.WindOut / total * 100).ToString("0") + "%" : "—", T.Acc, ref y, lim);
    if (S.WindN > 0)
        InfoRow(xL, xR, "PER TURBINE", FmtMW(S.WindOut / S.WindN), T.Acc, ref y, lim);
    SourceFooter();
    CloseFrame();
}

void DrawBattery(IMyTextSurface s)
{
    Layout(s); OpenFrame(s); R(0, 0, W, H, T.Bg); SafeArea(); PageHeader(CY0 + 2 * U);
    float xL = CX0 + 6 * U, xR = CX1 - 6 * U;
    float y = CY0 + 42 * U;
    float lim = CY1 - (Cfg.ShowFooter ? 44 * U : 4 * U);
    Color sc = Ft.BatStateColor;
    PageTitle(xL, xR, "BATTERY",
        $"{S.BatN} {(S.BatN == 1 ? "bank" : "banks")}  ·  {Ft.BattState}", sc, ref y);

    TB("CHARGE", xL, y, 0.50f * U, T.Acc);
    y += 16 * U;
    TB(S.BatMax <= 0 ? "N/A" : (S.BatFrac * 100).ToString("0.0") + "%", xL, y, 1.15f * U, sc);
    if (S.BatMax > 0)
        TB(FmtMWh(S.BatStored) + " / " + FmtMWh(S.BatMax),
            xR, y + 4 * U, 0.50f * U, T.Acc, TextAlignment.RIGHT);
    y += 38 * U;
    GradBar(xL, y, xR - xL, 10 * U, S.BatFrac, sc, true);
    y += 22 * U;

    InfoRow(xL, xR, "FLOW", Ft.NetMW, sc, ref y, lim);
    if (S.BatN > 0 && Math.Abs(drainRate) > DrainEps)
    {
        double rate = drainRate * 3600.0;
        InfoRow(xL, xR, "RATE", (rate > 0 ? "+" : "") + rate.ToString("0.00") + " MW",
            rate > 0 ? T.Amber : T.Green, ref y, lim);
    }
    InfoRow(xL, xR, "IN / OUT", $"{S.BatIn:0.00} / {S.BatOut:0.00} MW", T.Acc, ref y, lim);
    if (S.BatN > 0)
        InfoRow(xL, xR, "ACTIVE",
            $"CHG {S.BatCharging}   DIS {S.BatDischarging}   IDLE {S.BatIdle}",
            S.BatCharging > 0 ? T.Green : (S.BatDischarging > 0 ? T.Amber : T.Acc), ref y, lim);
    string etaVal = drainRate > DrainEps ? FmtEta(S.TteMin)
        : (drainRate < -DrainEps ? "CHARGING" : "STABLE");
    Color etaC = drainRate > DrainEps ? T.Amber : (drainRate < -DrainEps ? T.Green : T.Acc);
    InfoRow(xL, xR, "ETA", etaVal, etaC, ref y, lim);
    if (drainRate < -DrainEps && S.TtfMin > 0 && !double.IsInfinity(S.TtfMin))
        InfoRow(xL, xR, "TO FULL", FmtEta(S.TtfMin), T.Green, ref y, lim);
    if (S.BatN > 0)
    {
        double drainOff = S.DemandMW - (S.SolarOut + S.WindOut);
        if (drainOff > 1e-6)
        {
            double run = S.BatStored / drainOff * 60.0;
            InfoRow(xL, xR, "IF GEN FAIL", FmtEta(run),
                run < 5 ? T.Warn : (run < 30 ? T.Amber : T.Acc), ref y, lim);
        }
    }
    if (_deficitSince >= 0)
    {
        double remain = Math.Max(0, DeficitConfirm - (cycle - _deficitSince));
        InfoRow(xL, xR, "DEFICIT",
            remain > 0.5 ? $"TRIGGER {(int)Math.Ceiling(remain)}s" : "FIRING", T.Warn, ref y, lim);
    }
    SourceFooter();
    CloseFrame();
}

// ── Connected grids page ─────────────────────────────────────────────────
void DrawGrids(IMyTextSurface s)
{
    Layout(s); OpenFrame(s); R(0, 0, W, H, T.Bg); SafeArea(); PageHeader(CY0 + 2 * U);
    float xL = CX0 + 6 * U, xR = CX1 - 6 * U;
    float y = CY0 + 42 * U;
    float lim = CY1 - (Cfg.ShowFooter ? 40 * U : 6 * U);
    float sc1 = Math.Max(0.42f, Math.Min(0.58f, U * 0.9f));
    float sc2 = Math.Max(0.36f, Math.Min(0.48f, U * 0.75f));
    float sc3 = Math.Max(0.34f, Math.Min(0.44f, U * 0.7f));
    double totGen = 0, totNet = 0;
    for (int i = 0; i < Grid.ConnCount; i++) { totGen += Grid.ConnGen[i]; totNet += Grid.ConnBatNet[i]; }
    string sub = Grid.ConnCount == 0 ? "None docked"
        : Grid.ConnCount + " ships · gen " + FmtMW(totGen) + " · net " + totNet.ToString("+0.0;-0.0") + " MW";
    PageTitle(xL, xR, "CONNECTED GRIDS", sub, T.Cyan, ref y);
    if (Grid.ConnCount == 0)
    {
        TB("Dock a ship via connector to see power impact.", xL, y, sc2, T.Acc);
        SourceFooter(); CloseFrame(); return;
    }
    float rowNeed = 48 * U;
    int n = Math.Min(Grid.ConnCount, Math.Min(Grid.ConnNames.Count, Grid.ConnBatFrac.Count));
    for (int i = 0; i < n && y + rowNeed < lim; i++)
    {
        double bf = Grid.ConnBatFrac[i], mwh = Grid.ConnMWh[i], gen = Grid.ConnGen[i], net = Grid.ConnBatNet[i], h2 = Grid.ConnH2[i];
        int bn = Grid.ConnBatN[i], rn = Grid.ConnReact[i], en = Grid.ConnEng[i], md = Grid.ConnMode[i];
        int jR = Grid.ConnJumpR[i], jT = Grid.ConnJumpT[i];
        Color barC = bn == 0 ? T.Dim : (bf < 0.15 ? T.Warn : (bf < 0.4 ? T.Amber : T.Green));
        string st; Color stC;
        if (bn == 0) { st = "NO BAT"; stC = T.Dim; }
        else if (net < -0.05) { st = "PULLING"; stC = T.Amber; }
        else if (net > 0.05) { st = "SUPPLYING"; stC = T.Green; }
        else { st = "IDLE"; stC = T.Acc; }
        TB(Grid.ConnNames[i], xL, y, sc1, T.Main);
        TB(st, xR, y, sc1 * 0.92f, stC, TextAlignment.RIGHT);
        y += 16 * U;
        string mode = md == 2 ? "DISCHARGE" : (md == 1 ? "RECHARGE" : "AUTO");
        string line2 = bn > 0
            ? (bf * 100).ToString("0") + "%  ·  " + FmtMWh(mwh) + "  ·  " + mode
            : "no batteries";
        TB(line2, xL, y, sc2, bn == 0 ? T.Dim : T.Acc);
        y += 14 * U;
        string line3 = "";
        if (h2 >= 0) line3 += "H2 " + (h2 * 100).ToString("0") + "%";
        if (rn > 0) line3 += (line3.Length > 0 ? "   ·   " : "") + rn + " rtr";
        if (en > 0) line3 += (line3.Length > 0 ? "   ·   " : "") + en + " eng";
        if (jT > 0) line3 += (line3.Length > 0 ? "   ·   " : "") + "Jump " + jR + "/" + jT
            + (jR == jT ? " ready" : " charging");
        if (gen > 0.05) line3 += (line3.Length > 0 ? "   ·   " : "") + "gen " + FmtMW(gen);
        if (line3.Length > 0) { TB(line3, xL, y, sc3, T.Acc); y += 13 * U; }
        if (bn > 0) { GradBar(xL, y, xR - xL, Math.Max(4f * U, 6 * U), bf, barC, true); y += 12 * U; }
        else y += 5 * U;
    }
    SourceFooter();
    CloseFrame();
}

// ── Detail page ──────────────────────────────────────────────────────────
void DrawDetail(IMyTextSurface s)
{
    Layout(s); OpenFrame(s); R(0, 0, W, H, T.Bg); SafeArea();
    float xL = CX0 + 6 * U, xR = CX1 - 6 * U;
    float footH = Cfg.ShowFooter ? 44 * U : 4 * U;
    float yLim = CY1 - footH;
    PageHeader(CY0 + 2 * U);
    float y = CY0 + 42 * U;
    float rowH = Math.Min(24 * U, (yLim - y) / 14f);
    TB("OUTPUT BY SOURCE", xL, y, 0.56f * U, T.Main);
    y += 20 * U;
    DetailBar(ref y, rowH, xL, xR, "REACTORS",    S.ReactOut, S.MaxMW, T.Main, yLim);
    DetailBar(ref y, rowH, xL, xR, "SOLAR",       S.SolarOut, S.MaxMW, new Color(255, 220, 80), yLim);
    DetailBar(ref y, rowH, xL, xR, "H2 ENGINES",  S.EngOut,   S.MaxMW, T.Amber, yLim);
    DetailBar(ref y, rowH, xL, xR, "WIND",        S.WindOut,  S.MaxMW, T.Blue, yLim);
    DetailBar(ref y, rowH, xL, xR, "BATTERY OUT", S.BatOut,   S.MaxMW, new Color(100, 200, 140), yLim);
    y += 8 * U;
    if (y + 42 * U <= yLim)
    {
        TB("BATTERY", xL, y, 0.56f * U, T.Main);
        if (S.BatN > 0)
            TB($"{S.BatFrac * 100:0.0}%   {Ft.BattState}", xR, y, 0.54f * U, Ft.BatStateColor, TextAlignment.RIGHT);
        else TB("NO BANKS", xR, y, 0.50f * U, T.Dim, TextAlignment.RIGHT);
        y += 20 * U;
        if (S.BatN > 0)
        {
            TB($"ACTIVE  CHG {S.BatCharging}  DIS {S.BatDischarging}  IDLE {S.BatIdle}",
                xL, y, 0.44f * U, T.Acc);
            y += 22 * U;
        }
    }
    if (y + 20 * U <= yLim)
    {
        float dr = 3f * U;
        Dot(xL + dr + 2 * U, y + 6 * U, dr, Ft.BackupColor);
        TB("BACKUP POWER", xL + dr * 2 + 8 * U, y, 0.50f * U, T.Main);
        TB(Ft.BackupStatus, xR, y, 0.50f * U, Ft.BackupColor, TextAlignment.RIGHT);
        y += 20 * U;
    }
    if (Grid.H2Tanks.Count > 0 && y + 24 * U <= yLim)
    {
        TB("HYDROGEN", xL, y, 0.50f * U, T.Cyan);
        GradBar(xL + 100 * U, y + 2 * U, (xR - xL) - 160 * U, 12 * U, S.H2Frac, T.Cyan);
        TB((S.H2Frac * 100).ToString("0") + "%", xR, y, 0.48f * U, T.Cyan, TextAlignment.RIGHT);
        y += 24 * U;
    }
    if (Cfg.AutoPowerEnabled && y + 40 * U <= yLim)
    {
        TB("AUTO MANAGEMENT", xL, y, 0.50f * U, T.Green);
        y += 20 * U;
        string line = $"Reactors {S.AutoReactorsOn}/{S.AutoReactorsTotal}";
        if (S.AutoEnginesTotal > 0) line += $"   Engines {S.AutoEnginesOn}/{S.AutoEnginesTotal}";
        TB(line, xL, y, 0.44f * U, T.Acc);
        y += 20 * U;
    }
    if (S.JumpN > 0 && y + 60 * U <= yLim)
    {
        TB("JUMP DRIVES", xL, y, 0.50f * U, T.Gold);
        y += 20 * U;
        TB($"{S.JumpN} installed  ·  {S.JumpReady} ready  ·  {S.JumpCharging} charging",
            xL, y, 0.44f * U, T.Acc);
        y += 20 * U;
        GradBar(xL, y, xR - xL, 10 * U, S.JumpChargeFrac, S.JumpReady > 0 ? T.Green : T.Gold, true);
        y += 20 * U;
    }
    if (Cfg.ShowFooter)
    {
        float footY = CY1 - 40 * U;
        Panel(xL, footY, xR - xL, 40 * U);
        R(xL + U, footY + U, 2.4f * U, 40 * U - 2 * U, Voice.Color);
        TB(Voice.Title, xL + 12 * U, footY + 20 * U - 7 * U, 0.70f * U, Voice.Color);
        TB(Fit(Voice.Body, 0.46f * U, (xR - xL) * 0.52f),
            xR - 12 * U, footY + 20 * U - 7 * U, 0.46f * U, T.Acc, TextAlignment.RIGHT);
    }
    CloseFrame();
}

void DetailBar(ref float y, float h, float xL, float xR, string label, double mw, double max, Color c, float yBot)
{
    if (y + h > yBot) return;
    TB(label, xL, y, 0.44f * U, T.Acc);
    float bx = xL + 110 * U;
    float bw = (xR - xL) - 220 * U;
    float bh = Math.Max(5f * U, h * 0.55f);
    if (bw > 30 * U) GradBar(bx, y + 2 * U, bw, bh, max > 0 ? mw / max : 0, c);
    TB(FmtMW(mw), xR, y, 0.44f * U, T.Main, TextAlignment.RIGHT);
    y += h;
}

// ── Boot screen ──────────────────────────────────────────────────────────
void DrawBootAll()
{
    var pb = Me.GetSurface(0);
    if (pb != null) { try { DrawBoot(pb); } catch { } finally { CloseFrame(); } }
    foreach (var s in Surfaces)
    {
        if (s == null || s == pb) continue;
        try { DrawBoot(s); } catch { } finally { CloseFrame(); }
    }
}

void DrawBoot(IMyTextSurface s)
{
    Layout(s);
    OpenFrame(s);
    R(0, 0, W, H, T.Bg);
    SafeArea();
    float cx = (CX0 + CX1) / 2f;
    float pct = (float)Cl(bootDisp, 0, 100);
    float bl = 28 * U, bt = 2.2f * U, pad = 3 * U;
    R(CX0 + pad, CY0 + pad, bl, bt, T.Blue);
    R(CX0 + pad, CY0 + pad, bt, bl, T.Blue);
    R(CX1 - pad - bl, CY0 + pad, bl, bt, T.Main);
    R(CX1 - pad - bt, CY0 + pad, bt, bl, T.Main);
    R(CX0 + pad, CY1 - pad - bt, bl, bt, T.Main);
    R(CX0 + pad, CY1 - pad - bl, bt, bl, T.Main);
    R(CX1 - pad - bl, CY1 - pad - bt, bl, bt, T.Blue);
    R(CX1 - pad - bt, CY1 - pad - bl, bt, bl, T.Blue);
    TB("VECTOR POWER OS", cx, CY0 + 14 * U, 0.95f * U, T.Main, TextAlignment.CENTER);
    R(cx - 90 * U, CY0 + 42 * U, 180 * U, 1.5f * U, T.Amber);
    TB("v" + VER + "  ·  " + AUTHOR.ToUpper(), cx, CY0 + 50 * U, 0.42f * U, T.Acc, TextAlignment.CENTER);

    float rcy = (CY0 + CY1) / 2f + 6 * U;
    float rr = Math.Max(30 * U, Math.Min((CY1 - CY0) * 0.22f, (CX1 - CX0) * 0.28f));
    int N = 40, sweep = (int)(bootT * 22) % N;
    for (int k = 0; k < N; k++)
    {
        float ang = (float)(k * 2.0 * Math.PI / N - Math.PI / 2);
        float px = cx + (float)Math.Cos(ang) * rr;
        float py = rcy + (float)Math.Sin(ang) * rr;
        bool lit = (k + 0.5) / N * 100 <= pct;
        int d = (sweep - k + N) % N;
        Color tc = lit ? T.Main : T.BlueDim;
        if (d < 2) tc = T.Glow;
        Rot(px, py, 2.2f * U, Math.Max(7 * U, rr * 0.12f), ang + (float)(Math.PI / 2), tc);
    }
    TB(((int)pct) + "%", cx, rcy - 12 * U, 0.9f * U, T.Main, TextAlignment.CENTER);
    TB(pct >= 99.5f ? "ONLINE" : "BOOT", cx, rcy + 10 * U, 0.45f * U,
        pct >= 99.5f ? T.Ok : T.Acc, TextAlignment.CENTER);
    if (!string.IsNullOrEmpty(bootGreeting))
        TB(bootGreeting, cx, rcy + 30 * U, 0.36f * U, T.Acc, TextAlignment.CENTER);

    float barY = CY1 - 26 * U;
    float ly = barY - 70 * U;
    int start = Math.Max(0, Math.Min(BootSteps - 3, bootStep - 1));
    for (int j = 0; j < 3; j++)
    {
        int idx = start + j;
        if (idx >= BootSteps) break;
        bool done = idx < bootStep, cur = idx == bootStep;
        Color tc = done ? T.Blue : (cur ? T.Main : T.BlueDim);
        TB(done ? "OK" : (cur ? ">>" : "··"), CX0 + 14 * U, ly, 0.48f * U, done ? T.Ok : tc);
        TB(BootLabels[idx], CX0 + 40 * U, ly, 0.48f * U, tc);
        if (done && BootInfo[idx] != null)
            TB(BootInfo[idx], CX1 - 14 * U, ly, 0.42f * U, T.Main, TextAlignment.RIGHT);
        ly += 20 * U;
    }
    GradBar(CX0 + 14 * U, barY, (CX1 - CX0) - 28 * U, 12 * U, pct / 100.0, T.Main, true);
    CloseFrame();
}

// ── Fit text helper ──────────────────────────────────────────────────────
static string Fit(string t, float scale, float maxW)
{
    if (string.IsNullOrEmpty(t) || scale <= 0f || maxW <= 0f) return t;
    int maxChars = (int)(maxW / (scale * CharW));
    if (maxChars < 4) return "…";
    if (t.Length <= maxChars) return t;
    return t.Substring(0, maxChars - 1).TrimEnd() + "…";
}