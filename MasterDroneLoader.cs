/*
 MASTER DRONE LOADER (MDL)  -  simple version
 Fills a drone's cargo from tagged containers on the grid it is docked to, and unloads into tagged containers.
 Flight is not handled here.

 SETUP
 1. Put this script in a programmable block ON THE DRONE and compile. Custom Data is filled with every vanilla item.
 2. Name a connector with [Load] or [Unload]. Put the tag in the BASE connector's name (or the drone's own connector).
 3. On the base, name cargo containers  [Supply]  (pulled from when loading)  and  [Dest]  (unloaded into).
    Only cargo containers with those tags are used. Containers must be conveyor-connected to the connector.
 4. In Custom Data set a value for each item you want. Value is an amount (500, 2k, 1.5m)
    or a percentage of the drone's total cargo volume (25%). 0 = not used.
    Items are filled in the order listed, so with percentages over 100% the earlier items win.
 5. Dock. A [Load] connector loads the drone; an [Unload] connector unloads everything into [Dest] containers.

 DRONE CARGO = every cargo container on the drone plus the drone's connector inventories (switch Throw Out OFF).

 ARGUMENTS   load | unload | stop | refresh      (run to repeat a job while docked)

 DISPLAY     Programmable block screen, plus any text panel or cockpit with [MDL] in its name
             (cockpit: [MDL:1] picks screen number 1).
*/
// ================= DO NOT TOUCH BELOW THIS LINE =================
class Itm{public string N;public MyItemType Ty;public bool P,F;public float V,U,Hv,Av,Tg,sH,sA;}
static readonly string[] CAT={
"Components|Component|BulletproofGlass,Canvas,Computer,Construction,Detector,Display,Explosives,Girder,GravityGenerator,InteriorPlate,LargeTube,Medical,MetalGrid,Motor,PowerCell,RadioCommunication,Reactor,SmallTube,SolarCell,SteelPlate,Superconductor,Thrust,ZoneChip",
"Ore|Ore|Cobalt,Gold,Ice,Iron,Magnesium,Nickel,Organic,Platinum,Scrap,Silicon,Silver,Stone,Uranium",
"Ingots|Ingot|Cobalt,Gold,Iron,Magnesium,Nickel,Platinum,Scrap,Silicon,Silver,Stone,Uranium",
"Ammo|AmmoMagazine|AutocannonClip,FlareClip,LargeRailgunAmmo,Missile200mm,NATO_25x184mm,NATO_5p56x45mm,SmallRailgunAmmo,SemiAutoPistolMagazine,FullAutoPistolMagazine,ElitePistolMagazine,AutomaticRifleGun_Mag_20rd,PreciseAutomaticRifleGun_Mag_5rd,RapidFireAutomaticRifleGun_Mag_50rd,UltimateAutomaticRifleGun_Mag_30rd",
"Bottles|X|OxygenBottle@OxygenContainerObject,HydrogenBottle@GasContainerObject",
"Tools|PhysicalGunObject|WelderItem,Welder2Item,Welder3Item,Welder4Item,AngleGrinderItem,AngleGrinder2Item,AngleGrinder3Item,AngleGrinder4Item,HandDrillItem,HandDrill2Item,HandDrill3Item,HandDrill4Item,AutomaticRifleItem,PreciseAutomaticRifleItem,RapidFireAutomaticRifleItem,UltimateAutomaticRifleItem,SemiAutoPistolItem,FullAutoPistolItem,ElitePistolItem",
"Consumables|ConsumableItem|Medkit,Powerkit,ClangCola,CosmicCoffee"};
readonly MyIni ini=new MyIni();
readonly List<Itm> tg=new List<Itm>();
readonly Dictionary<MyItemType,Itm> tm=new Dictionary<MyItemType,Itm>();
Dictionary<MyItemType,List<IMyInventory>> pool=new Dictionary<MyItemType,List<IMyInventory>>();
Dictionary<MyItemType,List<IMyInventory>> sPool=new Dictionary<MyItemType,List<IMyInventory>>();
readonly List<IMyInventory> cargo=new List<IMyInventory>(),src=new List<IMyInventory>(),dst=new List<IMyInventory>();
readonly List<IMyCargoContainer> conts=new List<IMyCargoContainer>();
readonly List<IMyShipConnector> conns=new List<IMyShipConnector>();
readonly List<IMyTerminalBlock> found=new List<IMyTerminalBlock>();
readonly List<MyInventoryItem> items=new List<MyInventoryItem>();
readonly List<IMyTextSurface> surfs=new List<IMyTextSurface>();
readonly List<string> cfgErr=new List<string>();
readonly StringBuilder sb=new StringBuilder();
string lastCD=null,lastMode="",mode="",state="Idle",job="",note="";
bool docked,scanning;
int idleAge,scanI,scanK,discAge=99,idle,drawAge=99,sAge=99,cols=40,rows=1;
float cw,lh,freeTot;
string failMsg="";
public Program(){
Runtime.UpdateFrequency=UpdateFrequency.Update10;
if(!Me.CustomData.Contains("[Components]"))Me.CustomData=Template();}
string Template(){
var s=new StringBuilder();
s.Append("; MASTER DRONE LOADER\n; Connectors: put [Load] or [Unload] in the base connector name (or the drone connector name).\n; Base containers: [Supply] = pull from, [Dest] = unload into.\n; Value = amount (500, 2k, 1.5m) or % of drone cargo volume (25%). 0 = skip.\n; Items are filled in the order listed.\n\n");
foreach(var c in CAT){
var p=c.Split('|');
s.Append("["+p[0]+"]\n");
foreach(var tok in p[2].Split(','))s.Append(tok.Split('@')[0]+"=0\n");
s.Append("\n");}
return s.ToString();}
static bool Num(string s,out float v){
s=s.Trim().ToLower();float mul=1;
if(s.EndsWith("k")){mul=1000;s=s.Substring(0,s.Length-1);}
else if(s.EndsWith("m")){mul=1000000;s=s.Substring(0,s.Length-1);}
bool ok=float.TryParse(s,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out v);
v*=mul;return ok;}
static bool Parse(string s,out bool pct,out float v){
pct=false;v=0;s=s.Trim();
if(s.EndsWith("%")){pct=true;s=s.Substring(0,s.Length-1);}
return Num(s,out v)&&v>=0&&(!pct||v<=100);}
static string Fmt(float v){
if(v>=1000000f)return(v/1000000f).ToString("0.##")+"M";
if(v>=1000f)return(v/1000f).ToString("0.#")+"k";
return v.ToString("0.#");}
static string Bar(float f,int w){
int n=(int)(Math.Max(0,Math.Min(1,f))*w+0.5f);
return"["+new string('#',n)+new string('-',w-n)+"]";}
static bool Tag(string name,string tag){return name.ToLower().Contains(tag);}
void LoadConfig(){
cfgErr.Clear();tg.Clear();tm.Clear();
MyIniParseResult r;
if(!ini.TryParse(Me.CustomData,out r)){cfgErr.Add("Custom Data error: "+r.Error);return;}
foreach(var c in CAT){
var p=c.Split('|');
foreach(var tok in p[2].Split(',')){
var a=tok.Split('@');
string nm=a[0];
string v=ini.Get(p[0],nm).ToString("").Trim();
if(v==""||v=="0")continue;
bool pc;float f;
if(!Parse(v,out pc,out f)){if(cfgErr.Count<3)cfgErr.Add("Bad value: "+nm+"="+v);continue;}
if(f<=0)continue;
var ty=new MyItemType("MyObjectBuilder_"+(a.Length>1?a[1]:p[1]),nm);
var inf=ty.GetItemInfo();
var t=new Itm{N=nm,Ty=ty,P=pc,V=f,U=inf.Volume,F=inf.UsesFractions};
tg.Add(t);tm[ty]=t;}}
ResetScan();}
void ResetScan(){scanI=0;scanK=0;scanning=false;}
void Fin(string st){state=st;job="";idle=0;ResetScan();}
void Cmd(string a){
if(a=="stop"){job="";state="Idle";ResetScan();return;}
if(a=="refresh"){discAge=99;return;}
if(a=="load"||a=="unload"){job=a;ResetScan();idle=0;note="";state="Starting";discAge=99;return;}
note="Commands: load, unload, stop, refresh";}
void Discover(){
cargo.Clear();src.Clear();dst.Clear();
GridTerminalSystem.GetBlocksOfType(conts,b=>b.IsSameConstructAs(Me));
foreach(var c in conts)cargo.Add(c.GetInventory(0));
GridTerminalSystem.GetBlocksOfType(conns,c=>c.IsSameConstructAs(Me));
IMyShipConnector dock=null;string m="";
foreach(var c in conns){
cargo.Add(c.GetInventory(0));
if(c.Status!=MyShipConnectorStatus.Connected||c.OtherConnector==null)continue;
string n=c.CustomName+" "+c.OtherConnector.CustomName;
string mm=Tag(n,"[unload]")?"unload":Tag(n,"[load]")?"load":"";
if(dock==null||(m==""&&mm!="")){dock=c;m=mm;}}
docked=dock!=null;mode=docked?m:"";
if(docked){
var other=dock.OtherConnector;
GridTerminalSystem.SearchBlocksOfName("[Supply]",found);
foreach(var b in found)if(b is IMyCargoContainer&&b.IsSameConstructAs(other)&&!b.IsSameConstructAs(Me))src.Add(b.GetInventory(0));
GridTerminalSystem.SearchBlocksOfName("[Dest]",found);
foreach(var b in found)if(b is IMyCargoContainer&&b.IsSameConstructAs(other)&&!b.IsSameConstructAs(Me))dst.Add(b.GetInventory(0));}
string key=docked?(mode==""?"-":mode):"";
if(key!=lastMode){
lastMode=key;ResetScan();idle=0;note="";
if(key=="load"){job="load";state="Starting";}
else if(key=="unload"){job="unload";state="Starting";}
else{job="";state=docked?"Docked: no [Load]/[Unload] tag":"Idle";}}}
bool Scan(){
if(!scanning){scanning=true;sPool.Clear();foreach(var t in tg){t.sH=0;t.sA=0;}}
int nc=cargo.Count,tot=nc+src.Count;
while(scanI<tot){
if(Runtime.CurrentInstructionCount>18000)return false;
bool isC=scanI<nc;
var inv=isC?cargo[scanI]:src[scanI-nc];
items.Clear();inv.GetItems(items);
for(;scanK<items.Count;scanK++){
if(Runtime.CurrentInstructionCount>18000)return false;
var it=items[scanK];
Itm t;
if(!tm.TryGetValue(it.Type,out t))continue;
float a=(float)it.Amount;
if(isC)t.sH+=a;
else{
t.sA+=a;
List<IMyInventory> l;
if(!sPool.TryGetValue(t.Ty,out l))sPool[t.Ty]=l=new List<IMyInventory>();
if(l.Count==0||l[l.Count-1]!=inv)l.Add(inv);}}
scanK=0;scanI++;}
var sw=pool;pool=sPool;sPool=sw;
foreach(var t in tg){t.Hv=t.sH;t.Av=t.sA;}
scanI=0;scanK=0;scanning=false;
return true;}
float Vol(){float v=0;foreach(var i in cargo)v+=(float)i.CurrentVolume;return v;}
float Cap(){float v=0;foreach(var i in cargo)v+=(float)i.MaxVolume;return v;}
bool Done(){
foreach(var t in tg)if(t.Tg>0&&t.Hv<t.Tg-0.001f)return false;
return true;}
int FindIdx(IMyInventory inv,MyItemType ty,out MyFixedPoint a){
items.Clear();inv.GetItems(items);
for(int i=0;i<items.Count;i++)if(items[i].Type==ty){a=items[i].Amount;return i;}
a=0;return-1;}
void Resolve(){
float cap=Cap();
foreach(var t in tg){
t.Tg=t.P?(t.U>0?cap*t.V/100f/t.U:0):t.V;
if(!t.F)t.Tg=(float)Math.Floor(t.Tg+0.0001f);}}
bool Transfer(){
float[] free=new float[cargo.Count];
freeTot=0;failMsg="";
for(int i=0;i<cargo.Count;i++){free[i]=(float)(cargo[i].MaxVolume-cargo[i].CurrentVolume);freeTot+=free[i];}
bool progress=false;
foreach(var t in tg){
float need=t.Tg-t.Hv;
List<IMyInventory> l;
if(need<=0||!pool.TryGetValue(t.Ty,out l))continue;
foreach(var inv in l){
if(Runtime.CurrentInstructionCount>30000)return progress;
if(need<=0||freeTot<=0)break;
MyFixedPoint fa;
int ix=FindIdx(inv,t.Ty,out fa);
if(ix<0)continue;
float amt=Math.Min(need,(float)fa);
if(t.U>0)amt=Math.Min(amt,freeTot/t.U);
if(!t.F)amt=(float)Math.Floor(amt);
for(int d=0;d<cargo.Count&&amt>0;d++){
float fit=t.U>0?free[d]*0.999f/t.U:amt;
if(!t.F)fit=(float)Math.Floor(fit);
float a=Math.Min(amt,fit);
if(a<=0)continue;
MyFixedPoint q=a>=(float)fa-0.0005f?fa:(MyFixedPoint)a;
if(inv.TransferItemTo(cargo[d],ix,null,true,q)){
float qa=(float)q;
amt-=qa;need-=qa;t.Hv+=qa;fa-=q;free[d]-=qa*t.U;freeTot-=qa*t.U;progress=true;}
else if(failMsg=="")failMsg=t.N+" -> "+(d<conts.Count?"container "+(d+1):"connector")+" ("+Fmt(a)+")";}}}
return progress;}
void LoadStep(){
Resolve();
if(Done()){note="";Fin("Loaded");return;}
bool prog=Transfer();
if(Done()){note="";Fin("Loaded");return;}
if(prog){idle=0;return;}
if(++idle>=2){
string r="Nothing could be moved";
if(failMsg!="")r="Refused: "+failMsg;
else if(freeTot<=0.01f)r="Drone cargo full";
else{
foreach(var t in tg)if(t.Tg>0&&t.Hv<t.Tg-0.001f&&t.Av>0){r="No room for "+t.N;break;}
if(r=="Nothing could be moved")foreach(var t in tg)if(t.Tg>0&&t.Hv<t.Tg-0.001f&&t.Av<=0){r="Not in [Supply]: "+t.N;break;}}
note=r;Fin("Partial");}}
void UnloadStep(){
int left=0;
foreach(var inv in cargo)left+=inv.ItemCount;
if(left==0){note="";Fin("Unloaded");return;}
float before=Vol();
foreach(var inv in cargo){
if(inv.ItemCount==0)continue;
items.Clear();inv.GetItems(items);
for(int i=items.Count-1;i>=0;i--){
if(Runtime.CurrentInstructionCount>30000)return;
var amt=items[i].Amount;
foreach(var d in dst)if(inv.TransferItemTo(d,i,null,true,amt))break;}}
if(Vol()<before-0.0001f)idle=0;
else if(++idle>=3){note="[Dest] full or no conveyor link";Fin("Partial");}}
public void Main(string arg){
if(arg!="")Cmd(arg.Trim().ToLower());
string cd=Me.CustomData;
if(cd!=lastCD){lastCD=cd;LoadConfig();}
if(++discAge>=12&&!scanning){discAge=0;Discover();}
if(job!=""){
if(!docked)state="Waiting for dock";
else if(cargo.Count==0)state="No cargo on drone";
else if(job=="load"){
if(src.Count==0)state="No [Supply] container found";
else if(tg.Count==0)state="No items set";
else state="Loading";}
else{
if(dst.Count==0)state="No [Dest] container found";
else state="Unloading";}}
if(state=="Loading"&&job=="load"){if(Scan())LoadStep();}
else if(state=="Unloading"&&job=="unload")UnloadStep();
else if(job==""&&tg.Count>0){
if(scanning||idleAge>=30){if(Scan()){Resolve();idleAge=0;}}
else idleAge++;}
Echo("MDL: "+state+"  ("+Runtime.CurrentInstructionCount+" instr)");
if(++drawAge>=(job!=""?3:6)&&Runtime.CurrentInstructionCount<26000){drawAge=0;Draw();}}
void L(string s){sb.AppendLine(s);rows++;if(s.Length>cols)cols=s.Length;}
void Draw(){
sb.Clear();cols=36;rows=0;
float used=Vol(),cap=Cap();
float cf=cap>0?used/cap:0;
L("MASTER DRONE LOADER");
L("Status: "+state);
L("Dock: "+(docked?"YES ("+(mode==""?"no tag":mode)+")":"NO")+"   Supply "+src.Count+"  Dest "+dst.Count);
L("Cargo "+Bar(cf,14)+" "+(int)(cf*100)+"%  "+used.ToString("0.0")+"/"+cap.ToString("0.0")+" kL");
L("");
if(job=="unload"||state=="Unloaded"){
int left=0;foreach(var inv in cargo)left+=inv.ItemCount;
L("Stacks left in drone: "+left);}
else if(tg.Count>0){
L("ITEM            HAVE / TARGET     %  SUPPLY");
int n=0;
foreach(var t in tg){
if(t.Tg<=0)continue;
if(++n>16){L("+ more...");break;}
float f=t.Tg>0?t.Hv/t.Tg:1;
string nm=t.N.Length>14?t.N.Substring(0,14):t.N;
L(nm.PadRight(15)+(Fmt(t.Hv)+" / "+Fmt(t.Tg)).PadRight(15)+((int)(Math.Min(1,f)*100)+"%").PadRight(6)+(f<0.999f?Fmt(t.Av):""));}}
else L("No items set. Edit Custom Data.");
if(note!=""){L("");L(note);}
foreach(var e in cfgErr)L(e);
if(++sAge>=10){sAge=0;RebuildSurfs();}
Render();}
void RebuildSurfs(){
surfs.Clear();
if(Me.SurfaceCount>0)surfs.Add(Me.GetSurface(0));
GridTerminalSystem.SearchBlocksOfName("[MDL",found);
foreach(var b in found){
string n=b.CustomName;
if(!(n.Contains("[MDL]")||n.Contains("[MDL:"))||!b.IsSameConstructAs(Me))continue;
var tp=b as IMyTextPanel;
if(tp!=null){surfs.Add(tp);continue;}
var pr=b as IMyTextSurfaceProvider;
if(pr==null)continue;
int idx=0,p=n.IndexOf("[MDL:");
if(p>=0&&p+5<n.Length&&char.IsDigit(n[p+5]))idx=n[p+5]-'0';
if(idx<pr.SurfaceCount)surfs.Add(pr.GetSurface(idx));}}
void Render(){
if(surfs.Count==0)return;
if(cw<=0){
var m=surfs[0].MeasureStringInPixels(new StringBuilder("MMMMMMMMMMMMMMMMMMMM"),"Monospace",1f);
cw=m.X/20f;lh=m.Y;}
if(cw<=0||lh<=0)return;
string txt=sb.ToString();
foreach(var s in surfs){
if(Runtime.CurrentInstructionCount>38000)break;
s.ContentType=(VRage.Game.GUI.TextPanel.ContentType)1;
s.Font="Monospace";
s.Alignment=(VRage.Game.GUI.TextPanel.TextAlignment)0;
s.FontColor=new Color(120,195,255);
s.BackgroundColor=new Color(0,0,0);
Vector2 z=s.SurfaceSize;
float fs=Math.Min(z.X*0.92f/(cols*cw),z.Y*0.92f/(rows*lh));
s.FontSize=Math.Max(0.3f,Math.Min(fs,3f));
s.WriteText(txt);}}