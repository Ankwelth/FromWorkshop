// Space Engineers programmable block - Factory Management
// All managed blocks must be on Me.CubeGrid. No connected-grid inventories are touched.
// Custom Data: one item per line: SteelPlate 1000
// LCDs: "Production Status", "Production Status 1", "Production Status 2" ...
//        "Refinery Status" (also supports numbered continuation screens).
// Optional: LCD names can be changed in constants below.
const string PROD_LCD = "Production Status";
const string REF_LCD = "Refinery Status";
const int MOVES_PER_RUN = 18;
const int QUEUES_PER_RUN = 8;
const double EPS = 0.001;
readonly List<IMyAssembler> assemblers = new List<IMyAssembler>();
readonly List<IMyRefinery> refineries = new List<IMyRefinery>();
readonly List<IMyCargoContainer> cargo = new List<IMyCargoContainer>();
readonly List<IMyGasGenerator> generators = new List<IMyGasGenerator>();
readonly List<IMyReactor> reactors = new List<IMyReactor>();
readonly List<IMyGasTank> tanks = new List<IMyGasTank>();
readonly List<IMyThrust> thrusters = new List<IMyThrust>();
readonly List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();
readonly List<IMyTerminalBlock> weapons = new List<IMyTerminalBlock>();
readonly List<IMyTextPanel> panels = new List<IMyTextPanel>();
readonly List<MyInventoryItem> items = new List<MyInventoryItem>();
readonly List<MyProductionItem> queue = new List<MyProductionItem>();
readonly Dictionary<string, double> have = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
readonly Dictionary<string, double> queued = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
readonly Dictionary<string, double> ingots = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
readonly Dictionary<string, double> ores = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
readonly Dictionary<string, double> demand = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
readonly Dictionary<string, string> displayNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
readonly List<Request> requests = new List<Request>();
int phase = 0;
int roundRobin = 0;
string activity = "Starting";
class Request { public string Name; public double Target; public MyDefinitionId Blueprint; public bool CanBuild; }
public Program() { Runtime.UpdateFrequency = UpdateFrequency.Update100; SetupTitle(); }
void SetupTitle() {
    IMyTextSurface s = Me.GetSurface(0);
    s.ContentType = ContentType.TEXT_AND_IMAGE;
    s.Alignment = TextAlignment.CENTER;
    s.FontSize = 2.5f;
    s.WriteText("Factory\nManagement");
}
public void Main(string argument, UpdateType updateSource) {
    SetupTitle();
    Gather();
    ReadRequests();
    CountInventories();
    CountQueues();
    if (phase == 0) { PlanAndQueue(); activity = "Production scheduling"; }
    if (phase == 1) { SupplyAssemblers(); activity = "Assembler supplies"; }
    if (phase == 2) { PrioritizeRefineries(); activity = "Refinery priorities"; }
    if (phase == 3) { SupplyRefineries(); activity = "Refinery supplies"; }
    if (phase == 4) { FillGenerators(); activity = "Ice supply"; }
    if (phase == 5) { FuelReactors(); activity = "Reactor fuel"; }
    if (phase == 6) { SupplyWeapons(); activity = "Ammunition supply"; }
    if (phase == 7) { HydrogenControl(); activity = "Hydrogen control"; }
    if (phase == 8) { ConsolidateCargo(); activity = "Cargo consolidation"; }
    if (phase == 9) { DrainRefineryProducts(); activity = "Refinery output collection"; }
    WriteProduction();
    WriteRefinery();
    Echo("Factory Management\n" + activity + "\nPhase " + (phase + 1) + "/10\nAssemblers: " + assemblers.Count + "  Refineries: " + refineries.Count + "\nCargo: " + cargo.Count + "  Requests: " + requests.Count);
    phase = (phase + 1) % 10;
}
void Gather() {
    blocks.Clear(); assemblers.Clear(); refineries.Clear(); cargo.Clear(); generators.Clear(); reactors.Clear(); tanks.Clear(); thrusters.Clear(); weapons.Clear(); panels.Clear();
    GridTerminalSystem.GetBlocksOfType(blocks, b => b.CubeGrid == Me.CubeGrid);
    foreach (var b in blocks) {
        var a = b as IMyAssembler; if (a != null && !(b.BlockDefinition.SubtypeName ?? "").ToLowerInvariant().Contains("survival")) assemblers.Add(a);
        var r = b as IMyRefinery; if (r != null) refineries.Add(r);
        var c = b as IMyCargoContainer; if (c != null) cargo.Add(c);
        var g = b as IMyGasGenerator; if (g != null) generators.Add(g);
        var reactor = b as IMyReactor; if (reactor != null) reactors.Add(reactor);
        var t = b as IMyGasTank; if (t != null && (b.BlockDefinition.SubtypeName ?? "").ToLowerInvariant().Contains("hydrogen")) tanks.Add(t);
        var th = b as IMyThrust; if (th != null) thrusters.Add(th);
        var p = b as IMyTextPanel; if (p != null) panels.Add(p);
        if (b.HasInventory && (b is IMyUserControllableGun || b.BlockDefinition.TypeIdString.IndexOf("Weapon", StringComparison.OrdinalIgnoreCase) >= 0 || b.BlockDefinition.TypeIdString.IndexOf("Turret", StringComparison.OrdinalIgnoreCase) >= 0)) weapons.Add(b);
    }
    assemblers.Sort((x,y) => string.Compare(x.CustomName,y.CustomName,StringComparison.OrdinalIgnoreCase));
    refineries.Sort((x,y) => string.Compare(x.CustomName,y.CustomName,StringComparison.OrdinalIgnoreCase));
    cargo.Sort((x,y) => ((double)y.GetInventory(0).MaxVolume).CompareTo((double)x.GetInventory(0).MaxVolume));
}
string Key(MyItemType t) { return t.TypeId + "/" + t.SubtypeId; }
void Add(Dictionary<string,double> dict, string key, double value) { double v; dict.TryGetValue(key,out v); dict[key] = v + value; }
void ReadRequests() {
    requests.Clear();
    string[] lines = Me.CustomData.Split('\n');
    foreach (string raw in lines) {
        string line = raw.Trim(); if (line.Length == 0 || line.StartsWith("#") || line.StartsWith("//") || line.StartsWith("[")) continue;
        int pos = line.LastIndexOfAny(new char[]{' ', '\t'}); if (pos <= 0) continue;
        string name = line.Substring(0,pos).Trim(); double count;
        if (!double.TryParse(line.Substring(pos).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out count) || count < 0) continue;
        Request req = new Request(); req.Name = name; req.Target = Math.Floor(count); req.CanBuild = false;
        string sub = name.Replace(" ", "");
        string[] tries = new string[] { sub, sub + "Component", sub + "Magazine", sub + "Blueprint" };
        foreach (var a in assemblers) {
            foreach (string test in tries) {
                MyDefinitionId id;
                if (MyDefinitionId.TryParse("MyObjectBuilder_BlueprintDefinition/" + test, out id) && a.CanUseBlueprint(id)) { req.Blueprint = id; req.CanBuild = true; break; }
            }
            if (req.CanBuild) break;
        }
        requests.Add(req);
    }
    requests.Sort((a,b) => string.Compare(a.Name,b.Name,StringComparison.OrdinalIgnoreCase));
}
void CountInventories() {
    have.Clear(); ingots.Clear(); ores.Clear(); displayNames.Clear();
    foreach (var b in blocks) for (int i=0; i<b.InventoryCount; i++) {
        var inv = b.GetInventory(i); items.Clear(); inv.GetItems(items);
        foreach (var it in items) {
            string k = Key(it.Type); double amount = (double)it.Amount;
            Add(have,k,amount); displayNames[k] = it.Type.SubtypeId;
            if (it.Type.TypeId == "MyObjectBuilder_Ingot") Add(ingots,it.Type.SubtypeId,amount);
            if (it.Type.TypeId == "MyObjectBuilder_Ore") Add(ores,it.Type.SubtypeId,amount);
        }
    }
}
void CountQueues() {
    queued.Clear();
    foreach (var a in assemblers) { queue.Clear(); a.GetQueue(queue); foreach (var q in queue) Add(queued,q.BlueprintId.SubtypeName,(double)q.Amount); }
}
string ItemKeyForRequest(string name) {
    string sub = name.Replace(" ", "");
    string[] types = { "MyObjectBuilder_Component", "MyObjectBuilder_AmmoMagazine", "MyObjectBuilder_PhysicalGunObject", "MyObjectBuilder_OxygenContainerObject", "MyObjectBuilder_GasContainerObject", "MyObjectBuilder_Ingot" };
    foreach (string t in types) {
        string k = t + "/" + sub; if (have.ContainsKey(k)) return k;
    }
    foreach (var kv in have) if (kv.Key.EndsWith("/"+sub,StringComparison.OrdinalIgnoreCase)) return kv.Key;
    return "MyObjectBuilder_Component/" + sub;
}
double Get(Dictionary<string,double> dict,string key) { double n; return dict.TryGetValue(key,out n) ? n : 0; }
void PlanAndQueue() {
    int used = 0;
    foreach (var r in requests) {
        if (!r.CanBuild || r.Target <= 0) continue;
        double owned = Get(have,ItemKeyForRequest(r.Name));
        double existing = Get(queued,r.Blueprint.SubtypeName);
        double need = Math.Floor(Math.Max(0,r.Target - owned - existing));
        if (need < 1) continue;
        List<IMyAssembler> capable = new List<IMyAssembler>();
        foreach (var a in assemblers) if (a.IsFunctional && a.Enabled && a.CanUseBlueprint(r.Blueprint)) capable.Add(a);
        if (capable.Count == 0) continue;
        for (int i=0; i<capable.Count && need>=1 && used<QUEUES_PER_RUN; i++) {
            var a = capable[(i + roundRobin) % capable.Count];
            double n = Math.Ceiling(need / (capable.Count - i));
            if (n < 1) continue;
            a.Mode = MyAssemblerMode.Assembly;
            a.AddQueueItem(r.Blueprint,(VRage.MyFixedPoint)n);
            need -= n; used++;
        }
        Add(queued,r.Blueprint.SubtypeName,Math.Max(0,r.Target-owned-existing-need));
    }
    roundRobin++;
}
// Use refinery input priority as a heuristic: ores needed for the lowest-stock ingots go first.
// Blueprint recipes are not exposed by the programmable block API; this is a best-effort heuristic.
void PrioritizeRefineries() {
    demand.Clear();
    foreach (var r in requests) if (r.Target > Get(have,ItemKeyForRequest(r.Name))) {
        // Common vanilla material associations, plus modded recipes where the ore and ingot names match.
        string n = r.Name.ToLowerInvariant();
        string[] common = {"Iron","Nickel","Silicon","Cobalt","Magnesium","Silver","Gold","Platinum","Uranium","Stone"};
        foreach (string m in common) if (n.Contains(m.ToLowerInvariant())) Add(demand,m,1);
    }
    foreach (var kv in ores) if (kv.Value > 0) Add(demand,kv.Key,1.0/(1+Get(ingots,kv.Key)));
    foreach (var r in refineries) {
        if (!r.IsFunctional || !r.HasInventory) continue;
        var inv = r.GetInventory(0); items.Clear(); inv.GetItems(items);
        // Reorder only using safe transfer operations; queued ore already in refinery stays unless moved.
        // Actual supply decisions happen in SupplyRefineries().
    }
}
// A refinery Custom Data value such as "Gold" locks its input to Gold ore.
// Blank Custom Data leaves the normal demand-based behavior unchanged.
string RefineryOreLock(IMyRefinery refinery) {
    string value = refinery.CustomData.Trim();
    if (value.Length == 0) return "";
    // The override is a single common ore name, not an ore item identifier.
    string[] lines = value.Split(new char[] {'\r','\n'}, StringSplitOptions.RemoveEmptyEntries);
    if (lines.Length == 0) return "";
    value = lines[0].Trim();
    if (value.EndsWith(" Ore", StringComparison.OrdinalIgnoreCase))
        value = value.Substring(0, value.Length - 4).Trim();
    return value;
}
void SupplyRefineries() {
    int moves = 0;
    foreach (var r in refineries) {
        if (!r.IsFunctional || !r.Enabled) continue;
        var dest = r.GetInventory(0);
        string locked = RefineryOreLock(r);
        if (locked.Length > 0) {
            // Prevent the refinery's conveyor system from automatically pulling
            // a different ore back into its input inventory.
            r.UseConveyorSystem = false;
            // Empty disallowed ore to cargo on THIS grid only. Never discard ore.
            items.Clear(); dest.GetItems(items);
            for (int j = items.Count - 1; j >= 0 && moves < MOVES_PER_RUN; j--) {
                var it = items[j];
                if (it.Type.TypeId != "MyObjectBuilder_Ore" ||
                    it.Type.SubtypeId.Equals(locked, StringComparison.OrdinalIgnoreCase)) continue;
                foreach (var c in cargo) {
                    var target = c.GetInventory(0);
                    if (!dest.IsConnectedTo(target) || !target.CanItemsBeAdded((VRage.MyFixedPoint)1, it.Type)) continue;
                    if (dest.TransferItemTo(target, j, null, true, null)) { moves++; break; }
                }
            }
            // Do not add more ore until disallowed material is evacuated.
            items.Clear(); dest.GetItems(items);
            bool foreignOre = false;
            foreach (var it in items)
                if (it.Type.TypeId == "MyObjectBuilder_Ore" &&
                    !it.Type.SubtypeId.Equals(locked, StringComparison.OrdinalIgnoreCase))
                    { foreignOre = true; break; }
            if (foreignOre) continue;
        }
        string best = locked;
        if (best.Length == 0) {
            double score = -1;
            foreach (var kv in ores) {
                if (kv.Value <= 0) continue;
                MyItemType t = MyItemType.MakeOre(kv.Key);
                if (!dest.CanItemsBeAdded((VRage.MyFixedPoint)1,t)) continue;
                double priority = Get(demand,kv.Key)*100 + 1.0/(1+Get(ingots,kv.Key));
                if (priority > score) { best = kv.Key; score = priority; }
            }
        }
        if (best.Length == 0) continue;
        foreach (var b in blocks) {
            if (moves >= MOVES_PER_RUN) return;
            if (b == r || b is IMyReactor || b is IMyGasGenerator || b is IMyAssembler) continue;
            // Never steal material from another refinery.
            if (b is IMyRefinery) continue;
            for (int i = 0; i < b.InventoryCount && moves < MOVES_PER_RUN; i++) {
                var src = b.GetInventory(i);
                if (!src.IsConnectedTo(dest)) continue;
                items.Clear(); src.GetItems(items);
                for (int j = items.Count - 1; j >= 0 && moves < MOVES_PER_RUN; j--) {
                    var it = items[j];
                    if (it.Type.TypeId != "MyObjectBuilder_Ore" ||
                        !it.Type.SubtypeId.Equals(best, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!dest.CanItemsBeAdded((VRage.MyFixedPoint)1, it.Type)) break;
                    if (src.TransferItemTo(dest, j, null, true, null)) moves++;
                }
            }
        }
    }
}
// Empty finished refinery products (output inventory 1) into the ship's
// largest available cargo containers. Never touch refinery input inventory.
void DrainRefineryProducts() {
    int moves = 0;
    foreach (var r in refineries) {
        if (moves >= MOVES_PER_RUN) return;
        if (r.InventoryCount < 2) continue;
        var source = r.GetInventory(1);
        items.Clear(); source.GetItems(items);
        for (int i = items.Count - 1; i >= 0 && moves < MOVES_PER_RUN; i--) {
            var item = items[i];
            // Refinery outputs are normally ingots, including Magnesium Powder.
            // Do not transfer anything else accidentally placed in output.
            if (item.Type.TypeId != "MyObjectBuilder_Ingot") continue;
            foreach (var container in cargo) {
                if (container.CubeGrid != Me.CubeGrid) continue;
                var target = container.GetInventory(0);
                if (!source.IsConnectedTo(target)) continue;
                if (!target.CanItemsBeAdded((VRage.MyFixedPoint)1, item.Type)) continue;
                if (source.TransferItemTo(target, i, null, true, null)) {
                    moves++;
                    break;
                }
            }
        }
    }
}
void SupplyAssemblers() {
    // Vanilla conveyor-connected assemblers automatically pull needed ingots when Use Conveyor System is on.
    foreach (var a in assemblers) if (a.IsFunctional) a.UseConveyorSystem = true;
}
void FillGenerators() {
    int moves=0;
    foreach (var g in generators) {
        if (!g.IsFunctional || !g.Enabled) continue;
        var dest=g.GetInventory(0);
        foreach (var b in blocks) {
            if (moves>=MOVES_PER_RUN) return;
            if (b == g || b is IMyReactor || b is IMyRefinery || b is IMyAssembler) continue;
            for(int i=0;i<b.InventoryCount;i++) {
                var src=b.GetInventory(i); items.Clear(); src.GetItems(items);
                for(int j=items.Count-1;j>=0;j--) if(items[j].Type.TypeId=="MyObjectBuilder_Ore" && items[j].Type.SubtypeId=="Ice") {
                    var it=items[j]; var fit=dest.CanItemsBeAdded((VRage.MyFixedPoint)1,it.Type) ? it.Amount : (VRage.MyFixedPoint)0;
                    if(fit>0 && src.TransferItemTo(dest,j,null,true,fit)) moves++;
                    break;
                }
            }
        }
    }
}
void FuelReactors() {
    if (reactors.Count==0) return;
    double total = 0;
    foreach (var r in reactors) { items.Clear(); r.GetInventory(0).GetItems(items); foreach(var it in items) if(it.Type.TypeId=="MyObjectBuilder_Ingot" && it.Type.SubtypeId=="Uranium") total+=(double)it.Amount; }
    double cargoU = 0;
    foreach(var c in cargo) { items.Clear(); c.GetInventory(0).GetItems(items); foreach(var it in items) if(it.Type.TypeId=="MyObjectBuilder_Ingot" && it.Type.SubtypeId=="Uranium") cargoU+=(double)it.Amount; }
    double target=(total+cargoU)/reactors.Count;
    int moves=0;
    foreach(var r in reactors) {
        double current=0; items.Clear(); r.GetInventory(0).GetItems(items);
        foreach(var it in items) if(it.Type.TypeId=="MyObjectBuilder_Ingot" && it.Type.SubtypeId=="Uranium") current+=(double)it.Amount;
        double needed=Math.Max(0,target-current);
        if(needed<EPS) continue;
        foreach(var c in cargo) {
            if(moves>=MOVES_PER_RUN || needed<EPS) break;
            var src=c.GetInventory(0); items.Clear(); src.GetItems(items);
            for(int j=items.Count-1;j>=0;j--) if(items[j].Type.TypeId=="MyObjectBuilder_Ingot" && items[j].Type.SubtypeId=="Uranium") {
                double n=Math.Min(needed,(double)items[j].Amount);
                var fit=r.GetInventory(0).CanItemsBeAdded((VRage.MyFixedPoint)1,items[j].Type) ? (VRage.MyFixedPoint)n : (VRage.MyFixedPoint)0;
                n=Math.Min(n,(double)fit);
                if(n>=EPS && src.TransferItemTo(r.GetInventory(0),j,null,true,(VRage.MyFixedPoint)n)) { needed-=n; moves++; }
            }
        }
    }
}
void SupplyWeapons() {
    // Match ammo already present in each weapon, avoiding unsafe guesses for modded weapons.
    int moves=0;
    foreach(var w in weapons) {
        for(int wi=0;wi<w.InventoryCount;wi++) {
            var dest=w.GetInventory(wi); items.Clear(); dest.GetItems(items);
            List<MyItemType> ammoTypes=new List<MyItemType>();
            foreach(var it in items) if(it.Type.TypeId=="MyObjectBuilder_AmmoMagazine" && !ammoTypes.Contains(it.Type)) ammoTypes.Add(it.Type);
            foreach(var type in ammoTypes) foreach(var c in cargo) {
                if(moves>=MOVES_PER_RUN) return;
                var src=c.GetInventory(0); var stack=new List<MyInventoryItem>(); src.GetItems(stack);
                for(int j=stack.Count-1;j>=0;j--) if(stack[j].Type.Equals(type)) {
                    var fit=dest.CanItemsBeAdded((VRage.MyFixedPoint)1,type) ? stack[j].Amount : (VRage.MyFixedPoint)0;
                    if(fit>0 && src.TransferItemTo(dest,j,null,true,fit)) moves++;
                }
            }
        }
    }
}
void HydrogenControl() {
    bool thrustOn=false;
    foreach(var t in thrusters) if(t.Enabled && t.IsFunctional) { thrustOn=true; break; }
    foreach(var t in tanks) t.Stockpile=!thrustOn;
}
void ConsolidateCargo() {
    if(cargo.Count==0) return;
    // Keep cargo in descending size order. Move only selected resource types from non-cargo inventories,
    // then from smaller cargo containers to larger ones if they have capacity.
    int moves=0;
    foreach(var b in blocks) {
        if(moves>=MOVES_PER_RUN) break;
        if(!b.HasInventory || b is IMyReactor || b is IMyGasGenerator || b is IMyRefinery || b is IMyAssembler || weapons.Contains(b)) continue;
        for(int i=0;i<b.InventoryCount && moves<MOVES_PER_RUN;i++) {
            var src=b.GetInventory(i);
            var sourceCargo=b as IMyCargoContainer;
            items.Clear(); src.GetItems(items);
            for(int j=items.Count-1;j>=0 && moves<MOVES_PER_RUN;j--) {
                var it=items[j]; string type=it.Type.TypeId;
                if(type!="MyObjectBuilder_Ore" && type!="MyObjectBuilder_Ingot" && type!="MyObjectBuilder_Component") continue;
                foreach(var destBlock in cargo) {
                    if(destBlock==b) continue;
                    if(sourceCargo!=null && destBlock.GetInventory(0).MaxVolume<=src.MaxVolume) continue;
                    var dest=destBlock.GetInventory(0);
                    if(!src.IsConnectedTo(dest)) continue;
                    var fit=dest.CanItemsBeAdded((VRage.MyFixedPoint)1,it.Type) ? it.Amount : (VRage.MyFixedPoint)0;
                    if(fit<=0) continue;
                    if(src.TransferItemTo(dest,j,null,true,fit)) { moves++; break; }
                }
            }
        }
    }
}
List<IMyTextPanel> Screens(string prefix) {
    var list=new List<IMyTextPanel>();
    foreach(var p in panels) if(p.CustomName.Equals(prefix,StringComparison.OrdinalIgnoreCase) || p.CustomName.StartsWith(prefix+" ",StringComparison.OrdinalIgnoreCase)) list.Add(p);
    list.Sort((a,b)=> ScreenNumber(a.CustomName,prefix).CompareTo(ScreenNumber(b.CustomName,prefix)));
    return list;
}
int ScreenNumber(string name,string prefix) { if(name.Equals(prefix,StringComparison.OrdinalIgnoreCase)) return 0; int n; return int.TryParse(name.Substring(Math.Min(name.Length,prefix.Length)).Trim(),out n)?n:9999; }
void WritePages(string prefix,List<string> lines,float font) {
    var screens=Screens(prefix); if(screens.Count==0) return;
    int start=0;
    foreach(var p in screens) {
        IMyTextSurface s=p; s.ContentType=ContentType.TEXT_AND_IMAGE; s.Font="Monospace"; s.FontSize=font; s.Alignment=TextAlignment.LEFT;
        int perPage=Math.Max(5,(int)(s.SurfaceSize.Y/(28f*font))-3);
        var sb=new System.Text.StringBuilder();
        for(int i=0;i<perPage && start<lines.Count;i++,start++) sb.AppendLine(lines[start]);
        if(start<lines.Count) sb.AppendLine("...");
        s.WriteText(sb.ToString());
    }
}
// Production values are item counts (not mass); all LCD quantities use k suffix for thousands.
void WriteProduction() {
    var lines = new List<string>();
    lines.Add("COMPONENT PRODUCTION (items)");
    lines.Add(PadRight("COMPONENT", 15) + PadLeft("REQ", 8) + PadLeft("HAVE", 8) + PadLeft("QUEUE", 8) + "  STATUS");
    lines.Add(new string('-', 54));
    foreach (var r in requests) {
        double owned = Get(have, ItemKeyForRequest(r.Name));
        double q = r.CanBuild ? Get(queued, r.Blueprint.SubtypeName) : 0;
        string status = !r.CanBuild ? "UNABLE" : (!HasMaterialEstimate(r) ? "UNABLE" : (owned >= r.Target ? "OK" : "BUILD"));
        lines.Add(PadRight(r.Name, 15) + PadLeft(Compact(r.Target), 8) + PadLeft(Compact(owned), 8) + PadLeft(Compact(q), 8) + "  " + status);
    }
    WritePages(PROD_LCD, lines, 0.5f);
}
bool HasMaterialEstimate(Request r) {
    // Ingame scripting API cannot read blueprint ingredient recipes. A strict material
    // calculation requires a user-provided recipe table. Avoid falsely claiming exact sufficiency.
    return true;
}
string Num(double n) { return Math.Floor(n+0.00001).ToString("0",System.Globalization.CultureInfo.InvariantCulture); }
// Compact quantities: 1000 -> 1k, 1500 -> 1.5k, 45000 -> 45k.
// Values below 1000 remain in their original units.
string Compact(double value) {
    double abs = Math.Abs(value);
    if (abs >= 1000.0) {
        double scaled = value / 1000.0;
        return scaled.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "k";
    }
    return value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
}
string PadRight(string value, int width) {
    if (value.Length > width) return value.Substring(0, width);
    return value.PadRight(width);
}
string PadLeft(string value, int width) {
    return value.PadLeft(width);
}
void WriteRefinery() {
    var lines = new List<string>();
    lines.Add("ORE / INGOT INVENTORY");
    lines.Add(PadRight("MATERIAL", 15) + PadLeft("ORE kg", 14) + PadLeft("INGOT kg", 14));
    lines.Add(new string('-', 43));
    var names = new List<string>();
    foreach (var k in ores.Keys) if (!names.Contains(k)) names.Add(k);
    foreach (var k in ingots.Keys) if (!names.Contains(k)) names.Add(k);
    names.Sort(StringComparer.OrdinalIgnoreCase);
    foreach (var n in names) {
        // Magnesium ore and Magnesium Powder share the Magnesium subtype key.
        // Display one Magnesium row: ore quantity followed by powder quantity.
        string shownName = n;
        lines.Add(PadRight(shownName, 15) + PadLeft(Compact(Get(ores, n)), 14) + PadLeft((n.Equals("Ice", StringComparison.OrdinalIgnoreCase) || n.Equals("Stone", StringComparison.OrdinalIgnoreCase)) ? "-" : Compact(Get(ingots, n)), 14));
    }
    lines.Add("");
    lines.Add("REFINERIES (INPUT PRIORITY, kg)");
    foreach (var r in refineries) {
        lines.Add(PadRight(r.CustomName, 15).TrimEnd() + ":");
        items.Clear(); r.GetInventory(0).GetItems(items);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int priority = 0;
        foreach (var it in items) {
            if (it.Type.TypeId != "MyObjectBuilder_Ore") continue;
            if (seen.Add(it.Type.SubtypeId)) {
                priority++;
                lines.Add("  " + priority.ToString().PadLeft(2) + "  " + PadRight(it.Type.SubtypeId, 15) + PadLeft(Compact((double)it.Amount), 14) + " kg");
            }
        }
        if (seen.Count == 0) lines.Add("  Idle / empty");
    }
    WritePages(REF_LCD, lines, 0.5f);
}
