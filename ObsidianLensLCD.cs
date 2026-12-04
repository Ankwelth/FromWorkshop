// Obsidian Lens LCD's - made by Obbsession
// ----------------------------------------
// Shows every item on your base on tagged LCDs, with icons, grouped into:
// Ores, Ingots, Components, Tech, Prototech, Tools, Bottles, Ammo, Seeds,
// Foods, Consumables, Misc
// plus Power & Gas, production (Flow), Build & Repair, Fuel & Output and
// Safe Zone screens. Item lists show
// how fast each total is changing (+/- per minute) and mark ores being
// refined in green. Screens fit any LCD size and flip pages when needed.
// Ores, Ingots and Components keep a fixed order (Ice, Iron, Nickel ...);
// unlisted items follow. Vote reward items and plushies get their own "Vote
// Rewards" and "Vanity" sub-sections under Components, and modded ores,
// ingots and components a "Modded" one.
// 
// SETUP
//   1. Load this script into a programmable block on your base.
//   2. Add [Lens] to an LCD's name, followed by what it should show:
//        [Lens]                          every category
//        [Lens] Ingots                   only ingots
//        [Lens] Tech                     Space Credits, then Tech 2x-32x in order
//        [Lens] Prototech                Prototech parts (Frame, Panel ...)
//        [Lens] Ores Ingots              ores and ingots
//        [Lens] Components, Title=Parts  custom heading
//        [Lens] Tools Ammo Cols=2        force 2 columns
//        [Lens] Power                    power & gas (Gas works too)
//        [Lens] Flow                     every refinery and assembler
//        [Lens] FlowRefineries           refineries only
//        [Lens] FlowAssemblers           assemblers only
//        [Lens] Cargo=YourName           only what's in that cargo (any name)
//        [Lens] Repair                   Build and Repair systems + missing parts
//        [Lens] Fuel                     reactor fuel, generator ice, gas output
//        [Lens] SafeZone                 zone chips, time left, rules
//      Other scripts' tags can stay in the name: [LCD] [Lens] Ingots [Locked]
//      Split a long list over several LCDs by numbering them:
//        [Lens] Ores 1, [Lens] Ores 2 ...  share the ores evenly, 1 first
//      Border colour for one LCD (no spaces in the colour):
//        [Lens] Ingots Border=255,0,0   or Border=red / Border=off
//      One cargo on its own LCD: Cargo= followed by your cargo's name, any name
//      you like (put it last). E.g. a cargo called "Main Storage":
//        [Lens] Cargo=Main Storage       every inventory with "Main Storage" in its name
//        [Lens] Ingots, Cargo=Main Storage   only the ingots in it
//        [Lens] Cargo="Main Storage" Ingots   quotes: the name can go anywhere
//        If a block group has exactly that name, the group is used instead.
//      Cockpits, seats, buttons and other blocks with several screens: one
//      line per screen in the block's Custom Data (screens count from 0):
//        @0 [Lens] Power
//        @2 [Lens] Ingots
//   3. New LCDs are found on their own within RescanSeconds (default 20).
// 
// SETTINGS
//   Edit the [Obsidian Lens] section of the programmable block's Custom Data
//   (written on the first run): tag, page time, sorting, rates, colours, border, and
//   the performance limits. If your server's safe zone uses other upkeep
//   values, set ZoneChipsPerUpkeep and ZoneUpkeepMinutes. Set ServerLimitMs and InstructionLimit to your
//   server's programmable block limits. HideWords (default "sdx component") lists words
//   left out of item names, such as mod prefixes.
// 
// YOUR OWN CATEGORIES
//   Give modded or other items their own LCD. In Custom Data, under
//   [Obsidian Lens Categories], add Name=words found in the item names:
//        Plushies=Plushie
//        Shields=Components:Shield
//   "Components:" limits a word to that category. Matching items move out
//   of their normal category; show them with [Lens] Plushies. Up to 8,
//   one-word names.
// 
// ARGUMENTS
//   rescan   look for new blocks, LCDs and settings now
//   redraw   redraw every LCD now
// 
// Only blocks on the programmable block's own grid are counted (subgrids are
// optional); docked ships are never included.
// 
const string SCRIPT_NAME="Obsidian Lens LCD's",VERSION="v1.5.4",CREDIT=SCRIPT_NAME+" "+VERSION+"  |  made by Obbsession"
;string TAG="Lens";bool INCLUDE_SUBGRIDS,SORT_BY_AMOUNT,SHOW_EMPTY,SHOW_RATES=true,SHOW_REFINING=true,TILES=true,
PB_SCREEN=true,BORDER=true,drawBorder=true;double RESCAN_SECONDS=20,SUM_SECONDS=3,LCD_REFRESH_SECONDS=10,PAGE_SECONDS=8,
RATE_WINDOW_SECONDS=60,ZONE_MINUTES=60,SERVER_LIMIT_MS=1.0;int ZONE_CHIPS=1,INSTRUCTION_LIMIT=50000,MAX_SPRITES=150;string HIDE_WORDS="";
string[]hideWords=new string[0];Color BG=new Color(8,10,16),ACCENT=new Color(170,110,255),BORDER_COLOR=new Color(170,110,255),
drawBorderCol;float BORDER_WIDTH=3;int BorderSprites=>drawBorder?4:0;const double BUDGET_FRACTION=0.3,RATE_MIN_PER_MIN=1;const int
BLOCKS_PER_TICK=20,RESCAN_PER_TICK=300,BASE_CATS=12,MAX_CATS=20;const float CELL_MIN_WIDTH=220f,ROW_HEIGHT=30f,MAX_GROW=3.0f,
TILE_ASPECT=0.75f,ROW_SPREAD=1.8f,CELL_ASPECT=8f,MIN_SHRINK=0.7f,LINE_PX=28.8f;static readonly Color HEADER_BG=new Color(18,20,32),
TEXT=new Color(225,232,245),NAME=new Color(185,194,210),SUB=new Color(140,148,165),STRIPE=new Color(17,20,29),CARD=new Color
(20,23,33),TRACK=new Color(40,50,72),GOOD=new Color(80,220,120),WARN=new Color(235,200,80),BAD=new Color(225,80,80),POWER
=new Color(255,205,70),GAS=new Color(70,210,230);const string FONT="White";int CATS=BASE_CATS;List<string>CAT=new List<
string>{"Ores","Ingots","Components","Tech","Prototech","Tools","Bottles","Ammo","Seeds","Foods","Consumables","Misc"},CAT_KEY
=new List<string>{"ore","ingot","component","tech","prototech","tool","bottle","ammo","seed","food","consumable","misc"};
List<string[]>catWords=new List<string[]>();List<int[]>catOnly=new List<int[]>();static Color[]CustomCol={new Color(60,200,
170),new Color(240,120,160),new Color(170,220,70),new Color(230,180,90),new Color(110,180,255),new Color(255,130,100),new
Color(180,160,255),new Color(120,230,200),};List<Color>CatCol=new List<Color>{new Color(205,135,75),new Color(175,195,220),
new Color(80,150,255),new Color(190,120,255),new Color(90,220,255),new Color(240,200,70),new Color(70,210,230),new Color(
235,90,80),new Color(110,210,110),new Color(245,150,60),new Color(220,110,200),new Color(150,155,170),};static HashSet<
string>NotFood=new HashSet<string>{"Medkit","Powerkit","ClangCola","CosmicCoffee","RadiationKit"},VOTE=new HashSet<string>(
"adaptivedynocapacitor gammameshrefractor leaptube graphinegrid quantumcoprocessor zonechip".Split(' ')),VANITY=new HashSet<string>("sabiroidplushie engineerplushie".Split(' '));static string[][]ORDER={
"ice iron nickel cobalt silicon magnesium gold silver platinum uranium cryostone".Split(' '),"iron silicon nickel cobalt silver gold magnesium uranium platinum cryostone".Split(' '),(
"computer interiorplate smalltube girder construction steelplate display largetube bulletproofglass solarcell "+"radiocommunication motor powercell prototechframe prototechpanel prototechscrap detector metalgrid reactor "+
"superconductor explosives medical thrust gravitygenerator").Split(' '),};static HashSet<string>[]VANILLA={new HashSet<string>(
"stone iron nickel cobalt magnesium silicon silver gold platinum uranium ice scrap organic".Split(' ')),new HashSet<string>(
"stone iron nickel cobalt magnesium silicon silver gold platinum uranium scrap prototechscrap".Split(' ')),new HashSet<string>((
"construction metalgrid interiorplate steelplate girder smalltube largetube motor display bulletproofglass "+"superconductor computer reactor thrust gravitygenerator medical radiocommunication detector explosives solarcell powercell "
+"canvas zonechip").Split(' ')),};static string[]SUB_NAMES={"","VOTE REWARDS","VANITY","MODDED"};Dictionary<MyItemType,
int>rankOf=new Dictionary<MyItemType,int>();static Dictionary<string,string>NameFix=new Dictionary<string,string>{{
"MyObjectBuilder_Ingot/Stone","Gravel"},{"MyObjectBuilder_PhysicalObject/SpaceCredit","Space Credits"},{"MyObjectBuilder_AmmoMagazine/NATO_5p56x45mm"
,"5.56x45mm NATO"},{"MyObjectBuilder_AmmoMagazine/NATO_25x184mm","25x184mm NATO"},{
"MyObjectBuilder_AmmoMagazine/Missile200mm","200mm Missile"},{"MyObjectBuilder_Component/Construction","Construction Comp."},{"MyObjectBuilder_Component/Detector",
"Detector Comp."},{"MyObjectBuilder_Component/Medical","Medical Comp."},{"MyObjectBuilder_Component/Reactor","Reactor Comp."},{
"MyObjectBuilder_Component/Thrust","Thruster Comp."},{"MyObjectBuilder_Component/GravityGenerator","Gravity Comp."},{
"MyObjectBuilder_Component/RadioCommunication","Radio Comp."},};class Target{public IMyTextSurface Panel;public IMyTerminalBlock Block;public int Screen;public bool[]
Cats=new bool[MAX_CATS];public bool All,Power,Flow,Guessed,FlowRef,FlowAsm,Repair,Fuel,Zone;public string Cargo;public bool
Live=>Power||Flow||Repair||Fuel||Zone;public CargoView View;public string Title,Bad;public int Cols,LastData=-1,LastPage=-1,
PageCount=1,FitCols,FitData=-1,Part,Rank,Parts=1;public double LastDraw=-1e9;public bool Flip,BorderSet,BorderOn;public float
FitW,FitH;public int[]From=new int[MAX_CATS],To=new int[MAX_CATS];public Color BorderCol;}struct Line{public int Cat,Start,
End,Page,Sub;public bool Header,Cont;}List<Target>targets=new List<Target>();List<IMyTerminalBlock>invBlocks=new List<
IMyTerminalBlock>(),panelBuf=new List<IMyTerminalBlock>(),zones=new List<IMyTerminalBlock>(),nZones=new List<IMyTerminalBlock>();List<
IMyPowerProducer>powerBlocks=new List<IMyPowerProducer>();List<IMyGasTank>tanks=new List<IMyGasTank>();List<IMyGasGenerator>gens=new
List<IMyGasGenerator>();List<IMyShipWelder>barBlocks=new List<IMyShipWelder>(),nBar=new List<IMyShipWelder>();List<
IMyRefinery>refineries=new List<IMyRefinery>(),nRefineries=new List<IMyRefinery>();class RefState{public string Name,Short;public
MyItemType Ore;public bool HasOre;public int State;public double Fill;}List<RefState>refStates=new List<RefState>();List<
IMyAssembler>assemblers=new List<IMyAssembler>(),nAssemblers=new List<IMyAssembler>();class AsmState{public string Name,Short,Sprite
,Item;public int State;public bool Dis;public double Progress,Count;}List<AsmState>asmStates=new List<AsmState>();List<
MyProductionItem>queueBuf=new List<MyProductionItem>();Dictionary<string,string>bpSprite=new Dictionary<string,string>(),bpName=new
Dictionary<string,string>();Dictionary<MyItemType,int>refining=new Dictionary<MyItemType,int>();Dictionary<MyItemType,double>rates
=new Dictionary<MyItemType,double>(),snap=new Dictionary<MyItemType,double>();double snapTime=-1;int refSig;static string
[]GAS_NAME={"Hydrogen","Oxygen","Water"},GAS_ICON={"IconHydrogen","IconOxygen","MyObjectBuilder_Ore/Ice"};Dictionary<long
,int>gasOf=new Dictionary<long,int>();int GasOf(IMyGasTank tk){int k;if(gasOf.TryGetValue(tk.EntityId,out k))return k;
string id=tk.BlockDefinition.SubtypeId+" "+tk.DefinitionDisplayNameText+" "+tk.DetailedInfo;int nl=id.IndexOf('\n');if(nl>0)id
=id.Substring(0,nl);k=Has(id,"Water")?2:Has(id,"Hydrogen")||Has(id,"H2")?0:1;if(tk.DetailedInfo.Length>0)gasOf[tk.
EntityId]=k;return k;}static bool Has(string s,string w)=>s.IndexOf(w,StringComparison.OrdinalIgnoreCase)>=0;static string[]
POWER_GROUPS={"Elite Reactors","Fusion Reactors","Reactors","Hydrogen Engines","Solar Panels","Wind Turbines","Batteries","Other"};
const int PG=16;List<string>pgNames=new List<string>(POWER_GROUPS);double[]gOut=new double[PG],gMax=new double[PG];int[]
gCount=new int[PG],gOn=new int[PG];List<MyInventoryItem>itemBuf=new List<MyInventoryItem>();Dictionary<MyItemType,double>work=
new Dictionary<MyItemType,double>(),totals=new Dictionary<MyItemType,double>();List<MyItemType>[]lists=new List<MyItemType>
[MAX_CATS];class CargoView{public string Key;public int Blocks;public Dictionary<MyItemType,double>Work=new Dictionary<
MyItemType,double>(),Totals=new Dictionary<MyItemType,double>();public List<MyItemType>[]Lists=new List<MyItemType>[MAX_CATS];
public CargoView(string key){Key=key;for(int i=0;i<MAX_CATS;i++)Lists[i]=new List<MyItemType>();}}List<CargoView>views=new
List<CargoView>(),cargoOf=new List<CargoView>();List<IMyTerminalBlock>cargoBlk=new List<IMyTerminalBlock>(),groupBuf=new
List<IMyTerminalBlock>(),nPanels=new List<IMyTerminalBlock>();bool cargoDraw,summing,lastWasSum;Dictionary<MyItemType,string
>names=new Dictionary<MyItemType,string>(),spriteIds=new Dictionary<MyItemType,string>();Dictionary<char,float>charW=new
Dictionary<char,float>();HashSet<string>knownSprites;List<Line>lines=new List<Line>();StringBuilder sb=new StringBuilder();List<
IMyTerminalBlock>allBlocks=new List<IMyTerminalBlock>(),nInv=new List<IMyTerminalBlock>();List<IMyPowerProducer>nPower=new List<
IMyPowerProducer>();List<IMyGasTank>nTanks=new List<IMyGasTank>();List<IMyGasGenerator>nGens=new List<IMyGasGenerator>();List<MyItemType
>nameQueue=new List<MyItemType>();const int IDLE=0,RESCAN=1,SUM=2,NAMES=3,BUILD=4,FLOW=5;int phase=IDLE,sumIdx,scanIdx,
nameIdx,perTick,dataVer,drawIdx,lastSprites,ticks,peakInstr,lastInstr;double clock,lastRescan=-1e9,lastSum=-1e9,avgMs,peakMs;
public
 Program
(){for(int i=0;i<MAX_CATS;i++)lists[i]=new List<MyItemType>();perTick=BLOCKS_PER_TICK;LoadConfig();Runtime.
UpdateFrequency=UpdateFrequency.Update10;}public void
 Main
(string argument,UpdateType updateSource){fakeInstr=0;clock+=Runtime.TimeSinceLastRun.TotalSeconds;double last=Runtime.
LastRunTimeMs;if(ticks>30)avgMs=avgMs*0.95+last*0.05;peakMs=ticks>30?Math.Max(peakMs*0.995,last):0;string arg=(argument??"").Trim().
ToLower();if(arg=="rescan"){lastRescan=-1e9;cfgText=null;}if(arg=="redraw")foreach(var t in targets)t.LastData=-1;if(lastWasSum
){if(last>SERVER_LIMIT_MS*0.4)perTick=Math.Max(2,perTick*3/4);else if(last<SERVER_LIMIT_MS*0.25)perTick=Math.Min(80,
perTick+2);}lastWasSum=false;for(int i=0;i<stepPeak.Length;i++)stepPeak[i]*=0.995;if(lastStep>=0&&ticks>30){stepAvg[lastStep]=
stepAvg[lastStep]*0.9+last*0.1;stepPeak[lastStep]=Math.Max(stepPeak[lastStep],last);}int step=-1;if(phase==IDLE){if(clock-
lastRescan>=RESCAN_SECONDS){StartRescan();step=0;}else if(clock-lastSum>=SUM_SECONDS){phase=SUM;summing=true;sumIdx=0;work.Clear()
;foreach(var v in views)v.Work.Clear();}else if(PB_SCREEN&&clock-lastPbDraw>=1){DrawPbScreen();lastPbDraw=clock;step=5;}
else if(DrawNext())step=5;}else if(phase==RESCAN){RescanStep();step=0;}else if(phase==SUM){SumStep();lastWasSum=true;step=1;
}else if(phase==NAMES){NameStep();step=2;}else if(phase==BUILD){BuildLists();step=3;}else{FlowStep();step=4;}lastStep=
step;if(++ticks%6==0||arg.Length>0)EchoStatus();lastInstr=Instr();peakInstr=Math.Max(peakInstr*199/200,lastInstr);}bool
noCounter;int fakeInstr;int Instr(){if(!noCounter)try{return Runtime.CurrentInstructionCount;}catch(Exception){noCounter=true;}
return fakeInstr+=500;}int MaxInstr(){if(!noCounter)try{return Runtime.MaxInstructionCount;}catch(Exception){noCounter=true;}
return 50000;}bool HasBudget()=>Instr()<Math.Min(MaxInstr(),INSTRUCTION_LIMIT)*BUDGET_FRACTION;const string SEC=
"Obsidian Lens";MyIni ini=new MyIni();string cfgText,cfgError,cfgUnknown="";List<string>sectionBuf=new List<string>();static HashSet<
string>KnownKeys=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"Tag","IncludeSubgrids","PageSeconds","SortByAmount",
"ShowEmptyCategories","ShowRates","RateWindowSeconds","ShowRefining","Tiles","PbScreen","Background","Accent","Border","BorderColor",
"BorderWidth","ServerLimitMs","InstructionLimit","MaxSprites","RescanSeconds","UpdateSeconds","RefreshSeconds","ZoneChipsPerUpkeep",
"ZoneUpkeepMinutes","HideWords",};void LoadConfig(){string cd=Me.CustomData;if(cd==cfgText)return;cfgText=cd;cfgError=null;MyIniParseResult
res;if(!ini.TryParse(cd,out res)){cfgError="Custom Data "+res.ToString();return;}if(!ini.ContainsSection(SEC))ini.
AddSection(SEC);ini.SetSectionComment(SEC," "+SCRIPT_NAME+" settings - edit here, picked up within a few seconds.\n"+
" LCDs with [Tag] in their name are used: [Lens] Ingots, [Lens] Power, [Lens] Flow ...");TAG=Cfg("Tag","Lens","LCD name tag, without the brackets").ToString("Lens").Trim().Trim('[',']');if(TAG.Length==0)TAG=
"Lens";INCLUDE_SUBGRIDS=Cfg("IncludeSubgrids","false",
"also count rotor / piston / hinge parts of this base (docked ships never count)").ToBoolean(false);PAGE_SECONDS=Math.Max(2,Cfg("PageSeconds","8",
"seconds each page stays up when an LCD has more than one").ToDouble(8));SORT_BY_AMOUNT=Cfg("SortByAmount","false","false = A to Z, true = biggest amount first").ToBoolean(false)
;SHOW_EMPTY=Cfg("ShowEmptyCategories","false","show a category's heading even when it holds nothing").ToBoolean(false);
SHOW_RATES=Cfg("ShowRates","true","+2.1K/m / -800/m next to each item: how fast its total is changing").ToBoolean(true);
RATE_WINDOW_SECONDS=Math.Max(10,Cfg("RateWindowSeconds","60","rates are measured over this long").ToDouble(60));SHOW_REFINING=Cfg(
"ShowRefining","true","green marker on ores a refinery is working on").ToBoolean(true);TILES=Cfg("Tiles","true",
"a short list on a roomy LCD becomes big item cards").ToBoolean(true);PB_SCREEN=Cfg("PbScreen","true",
"run time, instructions and step costs on this programmable block's own screen").ToBoolean(true);BG=CfgColor("Background",new Color(8,10,16),"colours are R,G,B");ACCENT=CfgColor("Accent",new Color(
170,110,255),null);BORDER=Cfg("Border","true","frame around the edge of every screen").ToBoolean(true);BORDER_COLOR=
CfgColor("BorderColor",new Color(170,110,255),null);BORDER_WIDTH=(float)Math.Max(1,Math.Min(6,Cfg("BorderWidth","3",
"1 to 6 (px on a 512 px screen)").ToDouble(3)));string hw=Cfg("HideWords","sdx component",
"words left out of item names, e.g. mod prefixes (space separated)").ToString("").Trim();if(hw!=HIDE_WORDS){HIDE_WORDS=hw;hideWords=hw.Split(new[]{' ',','},StringSplitOptions.
RemoveEmptyEntries);names.Clear();rankOf.Clear();}SERVER_LIMIT_MS=Math.Max(0.1,Cfg("ServerLimitMs","1.0","\n Performance - set these to your server's programmable block limits.\n run-time limit per run (ms); inventory reading slows itself down to stay well under it"
).ToDouble(1.0));INSTRUCTION_LIMIT=Math.Max(5000,Cfg("InstructionLimit","50000","instruction limit per run").ToInt32(
50000));MAX_SPRITES=Math.Max(40,Math.Min(400,Cfg("MaxSprites","150",
"sprites per LCD frame; lower it if the top of a busy screen goes missing").ToInt32(150)));RESCAN_SECONDS=Math.Max(5,Cfg("RescanSeconds","20",
"how often to look for new / removed blocks, LCDs and settings").ToDouble(20));SUM_SECONDS=Math.Max(1,Cfg("UpdateSeconds","3","least seconds between inventory totals").ToDouble(3));
LCD_REFRESH_SECONDS=Math.Max(2,Cfg("RefreshSeconds","10","redraw an LCD at least this often even when nothing changed").ToDouble(10));
ZONE_CHIPS=Math.Max(1,Cfg("ZoneChipsPerUpkeep","1","\n Safe zone ([Lens] SafeZone) - change both if your server uses other values.\n zone chips the safe zone uses per upkeep"
).ToInt32(1));ZONE_MINUTES=Math.Max(1,Cfg("ZoneUpkeepMinutes","60","minutes between upkeeps").ToDouble(60));
LoadCategories();cfgUnknown="";catKeys.Clear();ini.GetKeys(SEC,catKeys);foreach(var key in catKeys)if(!KnownKeys.Contains(key.Name))
cfgUnknown+=key.Name+" ";sectionBuf.Clear();ini.GetSections(sectionBuf);foreach(string sec in sectionBuf)if(sec!=SEC&&sec!=CAT_SEC
&&(sec.IndexOf("Lens",StringComparison.OrdinalIgnoreCase)>=0||sec.IndexOf("Obsidian",StringComparison.OrdinalIgnoreCase)>=
0))cfgUnknown+="["+sec+"] ";string outText=ini.ToString();if(Squash(outText)!=Squash(cd)){Me.CustomData=outText;cfgText=
outText;}lastRescan=-1e9;dataVer++;}const string CAT_SEC="Obsidian Lens Categories";bool recat;string catSkipped="";List<
MyIniKey>catKeys=new List<MyIniKey>();void LoadCategories(){if(!ini.ContainsSection(CAT_SEC)){ini.AddSection(CAT_SEC);ini.
SetSectionComment(CAT_SEC," Your own categories: Name=words in the item names, comma separated.\n"+
" Matching items move out of their normal category; show them with [Lens] Name.\n"+" Limit a word to one category with Category:word.\n"+" Example:  Plushies=Plushie");}catKeys.Clear();ini.GetKeys(
CAT_SEC,catKeys);if(catKeys.Count==0){ini.Set(CAT_SEC,"Plushies","");ini.SetComment(CAT_SEC,"Plushies",
" Add your lines under this heading. To use this one, fill in:  Plushies=Plushie");}CAT.RemoveRange(BASE_CATS,CAT.Count-BASE_CATS);CAT_KEY.RemoveRange(BASE_CATS,CAT_KEY.Count-BASE_CATS);CatCol.
RemoveRange(BASE_CATS,CatCol.Count-BASE_CATS);catWords.Clear();catOnly.Clear();catSkipped="";catKeys.Clear();ini.GetKeys(CAT_SEC,
catKeys);foreach(var key in catKeys){if(CAT.Count>=MAX_CATS){catSkipped+=key.Name+" (more than 8)  ";continue;}string name=key.
Name.Trim();var words=new List<string>();var only=new List<int>();foreach(string raw in ini.Get(key).ToString().Split(',')){
string w=raw.Trim();int lim=-1,colon=w.IndexOf(':');if(colon>0){string ck=w.Substring(0,colon).Trim().ToLower();if(ck.EndsWith
("s")&&ck!="s")ck=ck.Substring(0,ck.Length-1);lim=CAT_KEY.IndexOf(ck);if(lim<0||lim>=BASE_CATS){catSkipped+=key.Name+
" (unknown category '"+w.Substring(0,colon)+"')  ";continue;}w=w.Substring(colon+1).Trim();}if(w.Length>0){words.Add(w);only.Add(lim);}}if(
name.Length==0||name.Contains(" ")){catSkipped+="'"+name+"' (name must be one word)  ";continue;}if(words.Count==0)continue;
string k=name.ToLower();if(k.EndsWith("s")&&k!="s")k=k.Substring(0,k.Length-1);if(CAT_KEY.Contains(k)){if(CAT_KEY.IndexOf(k)>=
BASE_CATS)catSkipped+=name+" (name used twice)  ";continue;}CatCol.Add(CustomCol[(CAT.Count-BASE_CATS)%CustomCol.Length]);CAT.Add
(name);CAT_KEY.Add(k);catWords.Add(words.ToArray());catOnly.Add(only.ToArray());}CATS=CAT.Count;recat=true;}static string
Squash(string t){var o=new StringBuilder(t.Length);foreach(char c in t)if(!char.IsWhiteSpace(c))o.Append(c);return o.ToString(
);}MyIniValue Cfg(string key,string def,string note){var v=ini.Get(SEC,key);if(!v.IsEmpty)return v;ini.Set(SEC,key,def);
if(note!=null)ini.SetComment(SEC,key,note);return ini.Get(SEC,key);}Color CfgColor(string key,Color def,string note){
string[]p=Cfg(key,def.R+","+def.G+","+def.B,note).ToString().Split(',');int r,g,b;if(p.Length==3&&int.TryParse(p[0].Trim(),out
r)&&int.TryParse(p[1].Trim(),out g)&&int.TryParse(p[2].Trim(),out b))return new Color(MathHelper.Clamp(r,0,255),
MathHelper.Clamp(g,0,255),MathHelper.Clamp(b,0,255));return def;}bool OnGrid(IMyTerminalBlock b)=>b.CubeGrid.EntityId==Me.CubeGrid
.EntityId||(INCLUDE_SUBGRIDS&&b.IsSameConstructAs(Me));void StartRescan(){LoadConfig();allBlocks.Clear();
GridTerminalSystem.GetBlocksOfType(allBlocks);nInv.Clear();nPanels.Clear();nPower.Clear();nTanks.Clear();nGens.Clear();nRefineries.Clear()
;nAssemblers.Clear();nBar.Clear();nZones.Clear();scanIdx=0;phase=RESCAN;}void RescanStep(){int n=0;while(scanIdx<
allBlocks.Count&&n++<RESCAN_PER_TICK&&HasBudget()){var b=allBlocks[scanIdx++];if(!OnGrid(b))continue;if(b.HasInventory)nInv.Add(b
);var p=b as IMyPowerProducer;if(p!=null){nPower.Add(p);continue;}var tk=b as IMyGasTank;if(tk!=null){nTanks.Add(tk);
continue;}var rf=b as IMyRefinery;if(rf!=null){nRefineries.Add(rf);continue;}var asm=b as IMyAssembler;if(asm!=null){nAssemblers
.Add(asm);continue;}var gn=b as IMyGasGenerator;if(gn!=null){nGens.Add(gn);continue;}var sw=b as IMyShipWelder;if(sw!=
null){if(sw.GetProperty("BuildAndRepair.CurrentTarget")!=null)nBar.Add(sw);continue;}if(b is IMySafeZoneBlock){nZones.Add(b)
;continue;}var sp=b as IMyTextSurfaceProvider;if(sp!=null&&sp.SurfaceCount>0&&b!=Me)nPanels.Add(b);}if(scanIdx<allBlocks.
Count)return;Swap(ref invBlocks,ref nInv);Swap(ref panelBuf,ref nPanels);Swap(ref powerBlocks,ref nPower);Swap(ref tanks,ref
nTanks);Swap(ref gens,ref nGens);Swap(ref refineries,ref nRefineries);Swap(ref assemblers,ref nAssemblers);Swap(ref barBlocks,
ref nBar);Swap(ref zones,ref nZones);allBlocks.Clear();SortByName(refineries);SortByName(assemblers);lastRescan=clock;phase
=IDLE;BuildTargets();}static void Swap<T>(ref T a,ref T b){T t=a;a=b;b=t;}Dictionary<long,string>nameKeys=new Dictionary<
long,string>();void SortByName<T>(List<T>list)where T:IMyTerminalBlock{if(list.Count<2)return;nameKeys.Clear();foreach(var b
in list){string n=b.CustomName;sb.Clear();for(int i=0;i<n.Length;){if(char.IsDigit(n[i])){int st=i;while(i<n.Length&&char.
IsDigit(n[i]))i++;if(i-st<8)sb.Append('0',8-(i-st));sb.Append(n,st,i-st);}else sb.Append(char.ToLowerInvariant(n[i++]));}
nameKeys[b.EntityId]=sb.ToString();}list.Sort((a,b)=>string.CompareOrdinal(nameKeys[a.EntityId],nameKeys[b.EntityId]));}void
BuildTargets(){var old=targets;targets=new List<Target>();foreach(var b in panelBuf){var sp=(IMyTextSurfaceProvider)b;string cd=b is
IMyTextPanel?"":b.CustomData;bool lines=cd.IndexOf("["+TAG,StringComparison.OrdinalIgnoreCase)>=0;foreach(string raw in lines?cd.
Split((char)10):new[]{"@0 "+b.CustomName}){string ln=raw.Trim();int sp1=ln.IndexOf(' '),n;if(ln.Length<2||ln[0]!='@'||sp1<0||
!int.TryParse(ln.Substring(1,sp1-1),out n)||n<0||n>=sp.SurfaceCount)continue;Target t=ParseTag(ln.Substring(sp1+1));if(t
==null)continue;t.Block=b;t.Screen=n;t.Panel=sp.GetSurface(n);foreach(var o in old)if(o.Block.EntityId==b.EntityId&&o.
Screen==n){t.LastDraw=o.LastDraw;t.PageCount=o.PageCount;break;}targets.Add(t);if(knownSprites==null){var l=new List<string>()
;t.Panel.GetSprites(l);knownSprites=new HashSet<string>(l);}}}if(drawIdx>=targets.Count)drawIdx=0;foreach(var t in
targets){if(t.Part==0||t.Live)continue;int below=0,parts=0;partsSeen.Clear();foreach(var o in targets)if(o.Part>0&&!o.Live&&!
partsSeen.Contains(o.Part)&&SameCats(o,t)){partsSeen.Add(o.Part);parts++;if(o.Part<t.Part)below++;}t.Rank=below;t.Parts=parts;}
BuildViews();}void BuildViews(){var old=views;views=new List<CargoView>();foreach(var t in targets){if(t.Cargo==null||t.Live)
continue;CargoView v=null;foreach(var o in views)if(string.Equals(o.Key,t.Cargo,StringComparison.OrdinalIgnoreCase)){v=o;break;}
if(v==null){foreach(var o in old)if(string.Equals(o.Key,t.Cargo,StringComparison.OrdinalIgnoreCase)){v=o;break;}if(v==null
)v=new CargoView(t.Cargo);views.Add(v);}t.View=v;}cargoBlk.Clear();cargoOf.Clear();foreach(var v in views){groupBuf.Clear
();var g=GridTerminalSystem.GetBlockGroupWithName(v.Key);if(g!=null)g.GetBlocks(groupBuf,b=>b.HasInventory&&OnGrid(b));
else foreach(var b in invBlocks)if(b.CustomName.IndexOf(v.Key,StringComparison.OrdinalIgnoreCase)>=0)groupBuf.Add(b);v.
Blocks=groupBuf.Count;foreach(var b in groupBuf){cargoBlk.Add(b);cargoOf.Add(v);}}}HashSet<int>partsSeen=new HashSet<int>();
static bool SameCats(Target a,Target b){for(int c=0;c<MAX_CATS;c++)if(a.Cats[c]!=b.Cats[c])return false;return string.Equals(a
.Cargo,b.Cargo,StringComparison.OrdinalIgnoreCase);}Target ParseTag(string name){int i=name.IndexOf("["+TAG,
StringComparison.OrdinalIgnoreCase);if(i<0)return null;int after=i+TAG.Length+1;if(after>=name.Length||(name[after]!=']'&&name[after]!=
':'))return null;int close=name.IndexOf(']',after);if(close<0)close=name.Length;var t=new Target();string inner=name[after]
==':'?name.Substring(after+1,close-after-1):"";foreach(string raw in TakeBorder(TakeCargo(inner+","+StripTags(name),t),t).
Split(',')){string part=raw.Trim();int ti=part.IndexOf("Title=",StringComparison.OrdinalIgnoreCase);if(ti>=0){t.Title=part.
Substring(ti+6).Trim();part=part.Substring(0,ti);}int ci=part.IndexOf("Cargo=",StringComparison.OrdinalIgnoreCase);if(ci>=0){
string cn=part.Substring(ci+6).Trim().Trim('"','“','”').Trim();if(cn.Length>0)t.Cargo=cn;part=part.Substring(0,ci);}foreach(
string word in part.Split(' ')){string w=word.Trim();if(w.Length==0)continue;if(w.StartsWith("Cols=",StringComparison.
OrdinalIgnoreCase)||w.StartsWith("Columns=",StringComparison.OrdinalIgnoreCase)){int n;if(int.TryParse(w.Substring(w.IndexOf('=')+1),out
n)&&n>0)t.Cols=Math.Min(n,8);continue;}int num;if(int.TryParse(w,out num)&&num>0&&num<100){t.Part=num;continue;}string k=
w.ToLower();if(k=="all"){t.All=true;continue;}if(k=="power"||k=="gas"){t.Power=true;continue;}if(k=="flow"||k=="refining"
){t.Flow=true;continue;}if(k=="repair"||k=="bar"||k=="buildandrepair"){t.Repair=true;continue;}if(k=="fuel"){t.Fuel=true;
continue;}if(k=="safezone"||k=="zone"||k=="safe"){t.Zone=true;continue;}string fk=k.StartsWith("flow")?k.Substring(4):k;if(fk.
StartsWith("refiner")){t.Flow=t.FlowRef=true;continue;}if(fk.StartsWith("assembler")){t.Flow=t.FlowAsm=true;continue;}if(k.
EndsWith("s")&&k!="s")k=k.Substring(0,k.Length-1);int c=CAT_KEY.IndexOf(k);if(c>=0)t.Cats[c]=true;else t.Bad=t.Bad==null?w:t.Bad
+" "+w;}}if(t.Flow&&!t.FlowRef&&!t.FlowAsm)t.FlowRef=t.FlowAsm=true;bool any=false;for(int c=0;c<CATS;c++)any|=t.Cats[c];
t.Guessed=!any&&!t.All;if(!any||t.All){t.All=true;for(int c=0;c<CATS;c++)t.Cats[c]=true;}return t;}string StripTags(
string name){sb.Clear();int depth=0;foreach(char c in name){if(c=='['){depth++;continue;}if(c==']'){if(depth>0)depth--;
continue;}if(depth==0)sb.Append(c);}return sb.ToString();}void SumStep(){int done=0;int total=invBlocks.Count+cargoBlk.Count;
while(sumIdx<total&&done<perTick&&HasBudget()){int i=sumIdx++;var b=i<invBlocks.Count?invBlocks[i]:cargoBlk[i-invBlocks.Count
];var into=i<invBlocks.Count?work:cargoOf[i-invBlocks.Count].Work;done++;if(b.Closed)continue;for(int n=0;n<b.
InventoryCount;n++){var inv=b.GetInventory(n);if(inv==null)continue;itemBuf.Clear();inv.GetItems(itemBuf);foreach(var it in itemBuf){
double prev;into.TryGetValue(it.Type,out prev);into[it.Type]=prev+(double)it.Amount;}}}if(sumIdx<total)return;nameQueue.Clear(
);foreach(var k in work.Keys)if(!names.ContainsKey(k))nameQueue.Add(k);nameIdx=0;phase=NAMES;}void NameStep(){while(
nameIdx<nameQueue.Count&&HasBudget())ItemName(nameQueue[nameIdx++]);if(nameIdx>=nameQueue.Count)phase=BUILD;}void BuildLists(){
bool changed=Rebuild(ref work,ref totals,lists,recat);foreach(var v in views)changed|=Rebuild(ref v.Work,ref v.Totals,v.
Lists,recat);recat=false;if(changed)dataVer++;summing=false;lastSum=clock;phase=FLOW;}bool Rebuild(ref Dictionary<MyItemType,
double>work,ref Dictionary<MyItemType,double>totals,List<MyItemType>[]lists,bool force){bool changed=force||work.Count!=totals
.Count;if(!changed)foreach(var kv in work){double v;if(!totals.TryGetValue(kv.Key,out v)||Math.Abs(v-kv.Value)>0.0005){
changed=true;break;}}Swap(ref totals,ref work);if(!changed)return false;var tot=totals;for(int c=0;c<CATS;c++)lists[c].Clear();
foreach(var kv in tot)if(kv.Value>=0.005)lists[CatOf(kv.Key)].Add(kv.Key);for(int c=0;c<CATS;c++){int cc=c;lists[c].Sort((a,b)
=>Order(a,b,cc,tot));}return true;}int Order(MyItemType a,MyItemType b,int c,Dictionary<MyItemType,double>tot){if(c==3)
return TechRank(a).CompareTo(TechRank(b));if(c<=2){int d=Rank(a,c).CompareTo(Rank(b,c));if(d!=0)return d;}return
SORT_BY_AMOUNT?tot[b].CompareTo(tot[a]):string.Compare(names[a],names[b],StringComparison.OrdinalIgnoreCase);}void FlowStep(){refining
.Clear();int sig=0;for(int i=0;i<refineries.Count;i++){var r=refineries[i];if(r.Closed)continue;if(i>=refStates.Count)
refStates.Add(new RefState());RefState st=refStates[i];st.Name=r.CustomName;st.State=!r.IsWorking?0:r.IsProducing?2:1;var input=r
.InputInventory;MyInventoryItem?ore=input!=null?input.GetItemAt(0):null;st.HasOre=ore.HasValue;if(st.HasOre)st.Ore=ore.
Value.Type;double max=input!=null?(double)input.MaxVolume:0;st.Fill=max>0?(double)input.CurrentVolume/max*100.0:0;if(st.State
==2&&st.HasOre){int n;refining.TryGetValue(st.Ore,out n);refining[st.Ore]=n+1;sig=sig*31+st.Ore.GetHashCode();}sig=sig*7+
st.State;}while(refStates.Count>refineries.Count)refStates.RemoveAt(refStates.Count-1);for(int i=0;i<assemblers.Count;i++)
{var a=assemblers[i];if(i>=asmStates.Count)asmStates.Add(new AsmState());AsmState st=asmStates[i];st.Name=a.CustomName;st
.Dis=!a.Closed&&a.Mode==MyAssemblerMode.Disassembly;st.Sprite=st.Item=null;st.Count=0;st.Progress=0;queueBuf.Clear();if(!
a.Closed&&a.IsWorking)a.GetQueue(queueBuf);if(a.Closed||!a.IsWorking)st.State=0;else if(queueBuf.Count>0){string bp=
queueBuf[0].BlueprintId.SubtypeName;st.Sprite=BlueprintSprite(bp);st.Item=bpName[bp];st.Count=(double)queueBuf[0].Amount;st.
State=a.IsProducing?2:1;st.Progress=a.IsProducing?Math.Max(0,Math.Min(100,a.CurrentProgress*100.0)):0;}else st.State=a.
IsProducing?3:1;sig=sig*7+st.State+(st.Dis?5:0);}while(asmStates.Count>assemblers.Count)asmStates.RemoveAt(asmStates.Count-1);
ShortenNames();bool changed=sig!=refSig;refSig=sig;if(snapTime<0){CopySnap();}else if(clock-snapTime>=RATE_WINDOW_SECONDS){double
mins=(clock-snapTime)/60.0;rates.Clear();foreach(var kv in totals){double before;snap.TryGetValue(kv.Key,out before);double
r=(kv.Value-before)/mins;if(Math.Abs(r)>=RATE_MIN_PER_MIN)rates[kv.Key]=r;}foreach(var kv in snap)if(!totals.ContainsKey(
kv.Key)&&kv.Value/mins>=RATE_MIN_PER_MIN)rates[kv.Key]=-kv.Value/mins;CopySnap();changed=true;}if(changed)dataVer++;phase=
IDLE;}static string[]BpTypes={"MyObjectBuilder_Component","MyObjectBuilder_AmmoMagazine","MyObjectBuilder_PhysicalGunObject"
,"MyObjectBuilder_OxygenContainerObject","MyObjectBuilder_GasContainerObject","MyObjectBuilder_ConsumableItem",
"MyObjectBuilder_Ingot","MyObjectBuilder_PhysicalObject","MyObjectBuilder_Datapad","MyObjectBuilder_SeedItem"};string BlueprintSprite(string bp
){string id;if(bpSprite.TryGetValue(bp,out id))return id;string sub=bp;int us=sub.IndexOf('_');if(sub.StartsWith(
"Position")&&us>0)sub=sub.Substring(us+1);string[]tries={sub,Strip(sub,"Component"),Strip(sub,"Magazine"),sub+"Item",Strip(sub,
"Blueprint")};id=null;string found=sub;foreach(string tt in BpTypes){foreach(string cand in tries)if(knownSprites!=null&&
knownSprites.Contains(tt+"/"+cand)){id=tt+"/"+cand;found=cand;break;}if(id!=null)break;}bpSprite[bp]=id;bpName[bp]=id!=null?ItemName
(MyItemType.Parse(id)):Prettify(found,false);return id;}static string Strip(string s,string end)=>s.EndsWith(end)&&s.
Length>end.Length?s.Substring(0,s.Length-end.Length):s;void CopySnap(){snap.Clear();foreach(var kv in totals)snap[kv.Key]=kv.
Value;snapTime=clock;}string RateText(double r)=>(r>0?"+":"-")+FormatAmount(Math.Abs(r))+"/m";int CatOf(MyItemType t){int b=
BaseCat(t);if(CATS==BASE_CATS)return b;string n=ItemName(t);for(int c=BASE_CATS;c<CATS;c++){string[]words=catWords[c-BASE_CATS]
;int[]only=catOnly[c-BASE_CATS];for(int i=0;i<words.Length;i++)if((only[i]<0||only[i]==b)&&(n.IndexOf(words[i],
StringComparison.OrdinalIgnoreCase)>=0||t.SubtypeId.IndexOf(words[i],StringComparison.OrdinalIgnoreCase)>=0))return c;}return b;}int
BaseCat(MyItemType t){if(Special(t)>0)return 2;switch(t.TypeId){case"MyObjectBuilder_Ore":return 0;case"MyObjectBuilder_Ingot":
return 1;case"MyObjectBuilder_Component":if(IsTech(t.SubtypeId))return 3;return t.SubtypeId.StartsWith("Prototech",
StringComparison.OrdinalIgnoreCase)?4:2;case"MyObjectBuilder_PhysicalGunObject":return 5;case"MyObjectBuilder_OxygenContainerObject":
case"MyObjectBuilder_GasContainerObject":return 6;case"MyObjectBuilder_AmmoMagazine":return 7;case"MyObjectBuilder_SeedItem"
:return 8;case"MyObjectBuilder_ConsumableItem":return NotFood.Contains(t.SubtypeId)?10:9;case
"MyObjectBuilder_PhysicalObject":return t.SubtypeId=="SpaceCredit"?3:11;default:return 11;}}static bool IsTech(string sub)=>sub.Length>4&&sub.StartsWith
("Tech")&&char.IsDigit(sub[4]);static string Key(string n)=>Squash(n).Replace(".","").ToLower();int Special(MyItemType t)
{string sub=t.SubtypeId.ToLower(),nm=Key(ItemName(t));return VOTE.Contains(sub)||VOTE.Contains(nm)?1:VANITY.Contains(sub)
||VANITY.Contains(nm)?2:0;}int Rank(MyItemType t,int cat){int k;if(rankOf.TryGetValue(t,out k))return k;string sub=t.
SubtypeId.ToLower(),nm=Key(ItemName(t));k=Array.IndexOf(ORDER[cat],sub);if(k<0)k=Array.IndexOf(ORDER[cat],nm);if(k<0)k=999;int sp
=Special(t);if(sp>0)k+=sp*1000;else if(k==999&&!VANILLA[cat].Contains(sub))k+=3000;rankOf[t]=k;return k;}static int
TechRank(MyItemType t){string sub=t.SubtypeId;if(sub=="SpaceCredit")return 0;if(!IsTech(sub))return 1000;int n=0;for(int i=4;i<
sub.Length&&char.IsDigit(sub[i]);i++)n=n*10+(sub[i]-'0');return n;}string SpriteId(MyItemType t){string s;if(!spriteIds.
TryGetValue(t,out s))spriteIds[t]=s=t.TypeId+"/"+t.SubtypeId;return s;}string ItemName(MyItemType t){string n;if(names.TryGetValue(
t,out n))return n;if(!NameFix.TryGetValue(SpriteId(t),out n))n=Hide(Prettify(t.SubtypeId,t.TypeId==
"MyObjectBuilder_PhysicalGunObject"));names[t]=n;return n;}string Hide(string n){if(hideWords.Length==0)return n;var o=new StringBuilder();foreach(string w
in n.Split(' ')){if(w.Length==0)continue;bool hide=false;foreach(string h in hideWords)if(string.Equals(w,h,
StringComparison.OrdinalIgnoreCase)){hide=true;break;}if(!hide)o.Append(o.Length>0?" ":"").Append(w);}return o.Length>0?o.ToString():n;}
string Prettify(string sub,bool tool){string prefix="";if(tool){if(sub.EndsWith("Item"))sub=sub.Substring(0,sub.Length-4);char
last=sub.Length>0?sub[sub.Length-1]:' ';if(last>='2'&&last<='4'&&sub.Length>1&&!char.IsDigit(sub[sub.Length-2])){prefix=last
=='2'?"Enhanced ":last=='3'?"Proficient ":"Elite ";sub=sub.Substring(0,sub.Length-1);}if(sub=="AngleGrinder")sub="Grinder"
;}var o=new StringBuilder(prefix);for(int i=0;i<sub.Length;i++){char c=sub[i];if(c=='_'){o.Append(' ');continue;}if(c==
'p'&&i>0&&i+1<sub.Length&&char.IsDigit(sub[i-1])&&char.IsDigit(sub[i+1])){o.Append('.');continue;}if(i>0&&char.IsUpper(c)&&
(char.IsLower(sub[i-1])||(i+1<sub.Length&&char.IsLower(sub[i+1])&&char.IsUpper(sub[i-1]))))o.Append(' ');else if(i>0&&
char.IsDigit(c)&&char.IsLetter(sub[i-1]))o.Append(' ');o.Append(c);}return o.ToString();}string FormatAmount(double a){if(a
>=1e9)return(a/1e9).ToString("0.0")+"B";if(a>=1e6)return(a/1e6).ToString("0.0")+"M";if(a>=1e4)return(a/1e3).ToString("0.0"
)+"K";if(a>=10||Math.Abs(a-Math.Round(a))<0.01)return a.ToString("#,0");return a.ToString("0.##");}float TextW(
IMyTextSurface s,string text){float w=0;for(int i=0;i<text.Length;i++){char c=text[i];float cw;if(!charW.TryGetValue(c,out cw)){sb.
Clear().Append(c,10);charW[c]=cw=s.MeasureStringInPixels(sb,FONT,1f).X/10f;}w+=cw;}return w*1.04f;}string Trim(IMyTextSurface
s,string text,float maxW,float scale){if(TextW(s,text)*scale<=maxW)return text;float dots=TextW(s,".."),w=0;int n=0;while
(n<text.Length){float cw=TextW(s,text[n].ToString());if((w+cw+dots)*scale>maxW)break;w+=cw;n++;}return n==0?"..":text.
Substring(0,n).TrimEnd()+"..";}bool DrawNext(){for(int k=0;k<targets.Count;k++){var t=targets[drawIdx];drawIdx=(drawIdx+1)%
targets.Count;if(t.Block.Closed)continue;int page=t.PageCount>1?(int)(clock/PAGE_SECONDS)%t.PageCount:0;bool live=t.Live;double
every=live?SUM_SECONDS:LCD_REFRESH_SECONDS;if((!live&&t.LastData!=dataVer)||page!=t.LastPage||clock-t.LastDraw>=every){
DrawPanel(t);return true;}}return false;}void DrawPanel(Target t){SetBorder(t);if(t.Power){DrawPower(t);return;}if(t.Flow){
DrawFlow(t);return;}if(t.Repair){DrawRepair(t);return;}if(t.Fuel){DrawFuel(t);return;}if(t.Zone){DrawZone(t);return;}if(t.View==
null){DrawItems(t);return;}var gl=lists;var gt=totals;lists=t.View.Lists;totals=t.View.Totals;cargoDraw=true;try{DrawItems(t
);}finally{lists=gl;totals=gt;cargoDraw=false;}}void DrawItems(Target t){IMyTextSurface s=t.Panel;s.ContentType=
ContentType.SCRIPT;s.Script="";s.ScriptBackgroundColor=BG;Vector2 sz=s.SurfaceSize,off=(s.TextureSize-sz)/2f;float u=Math.Min(sz.X,
sz.Y)/512f,pad=10f*u,gap=8f*u;float headH=40f*u,top=pad+headH+8f*u,footH=18f*u;float availH=sz.Y-top-pad-footH,cw=sz.X-pad
*2f;const float HDR_U=1.15f;float baseRh=ROW_HEIGHT*u,fullest;int cols=t.Cols;if(cols<=0){if(t.FitCols<=0||t.FitData!=
dataVer||t.FitW!=sz.X||t.FitH!=sz.Y){t.FitCols=PickCols(t,cw,gap,availH,u,HDR_U,baseRh);t.FitData=dataVer;t.FitW=sz.X;t.FitH=sz
.Y;}cols=t.FitCols;}float cellW=(cw-gap*(cols-1))/cols;int types=BuildLines(t,cols);int pages=Paginate(availH/(baseRh*
MIN_SHRINK),HDR_U,cols,out fullest);float k=FitK(fullest,availH,baseRh,cellW);float kRoom=fullest>0?Math.Min(MAX_GROW,availH/(
fullest*baseRh)):k;float kPitch=Math.Max(k,Math.Min(kRoom,k*ROW_SPREAD));float rt=baseRh*k;float rh=baseRh*kPitch,hh=rh*HDR_U;
float hb=Math.Min(hh,rt*HDR_U*1.2f)*0.84f;t.PageCount=pages;int page=pages>1?(int)(clock/PAGE_SECONDS)%pages:0;bool tiles=
false;if(TILES&&pages==1){int heads=0,rowsN=0,cells=0;foreach(var l in lines){if(l.Header){heads++;continue;}rowsN++;cells+=
Math.Max(0,Math.Min(cols,l.End-l.Start));}float spare=availH-(heads*hh+rowsN*rh);if(rowsN>0&&spare>availH*0.3f&&cells*6+
heads*5+10+BorderSprites<=MAX_SPRITES){tiles=true;hh=hb/0.84f*1.1f;int bestC=cols;float bestS=-1;for(int c=1;c<=Math.Min(6,
cells);c++){float w=(cw-gap*(c-1))/c;int rws=0;for(int k2=0;k2<CATS;k2++)if(t.Cats[k2]&&t.To[k2]>t.From[k2])rws+=(t.To[k2]-t.
From[k2]+c-1)/c;float th=Math.Min((availH-heads*hh)/Math.Max(1,rws),w*TILE_ASPECT);float sc=Math.Min(th,w/2.4f);if(sc>bestS+
0.5f){bestS=sc;bestC=c;}}if(bestC!=cols){cols=bestC;cellW=(cw-gap*(cols-1))/cols;BuildLines(t,cols);rowsN=0;foreach(var l in
lines)if(!l.Header)rowsN++;}rh=Math.Min((availH-heads*hh)/rowsN,cellW*TILE_ASPECT);}}var f=s.DrawFrame();try{t.Flip=!t.Flip;
if(t.Flip)f.Add(new MySprite());int spr=0;float used=0;foreach(var l in lines)if(l.Page==page)used+=l.Header?hh:rh;float y
=top+Math.Max(0f,(availH-used)/2f);int row=0;float its=rt*0.56f/LINE_PX,hts=hb*0.62f/LINE_PX;foreach(var l in lines){if(l
.Page!=page)continue;Color cc=CatCol[l.Cat];if(l.Header&&l.Sub>0){float ss=hts*0.8f,lx=pad+20f*u+TextW(s,SUB_NAMES[l.Sub]
)*ss;Text(ref f,off,SUB_NAMES[l.Sub],pad+12f*u,y+(hh-LINE_PX*ss)/2f,ss,cc,TextAlignment.LEFT);Box(ref f,off,lx,y+hh/2f,
Math.Max(0f,pad+cw-8f*u-lx),Math.Max(1f,u),new Color(cc.R/3,cc.G/3,cc.B/3));spr+=2;y+=hh;row=0;continue;}if(l.Header){float
bh=hb,hy=y+(hh-bh)/2f;Box(ref f,off,pad,hy,cw,bh,new Color(cc.R*22/100,cc.G*22/100,cc.B*22/100));Box(ref f,off,pad,hy,4f*u
,bh,cc);float lx=pad+12f*u;string hic=HeadingIcon(l.Cat);if(hic!=null){float isz=bh*0.86f;f.Add(new MySprite(SpriteType.
TEXTURE,hic,off+new Vector2(lx+isz/2f,hy+bh/2f),new Vector2(isz,isz),Color.White));lx+=isz+6f*u;spr++;}string label=CAT[l.Cat].
ToUpper()+(l.Cont?"  (cont.)":"");Text(ref f,off,label,lx,hy+(bh-LINE_PX*hts)/2f,hts,cc,TextAlignment.LEFT);int n=lists[l.Cat].
Count;Text(ref f,off,n+(n==1?" type":" types"),pad+cw-8f*u,hy+(bh-LINE_PX*hts*0.8f)/2f,hts*0.8f,SUB,TextAlignment.RIGHT);spr
+=4;y+=hh;row=0;continue;}var list=lists[l.Cat];if(l.End==l.Start){Text(ref f,off,"(none)",pad+12f*u,y+(rh-LINE_PX*its)/2f
,its,SUB,TextAlignment.LEFT);spr++;}else if(tiles){for(int c=0;c<cols&&l.Start+c<l.End;c++)spr+=DrawTile(ref f,s,off,list
[l.Start+c],l.Cat,pad+c*(cellW+gap),y,cellW,rh,u);}else{if(row%2==1){Box(ref f,off,pad,y,cw,rh,STRIPE);spr++;}for(int c=0
;c<cols&&l.Start+c<l.End;c++)spr+=DrawCell(ref f,s,off,list[l.Start+c],pad+c*(cellW+gap),y,cellW,rh,its,u,rt);}y+=rh;row
++;}if(lines.Count==0)Text(ref f,off,t.View!=null&&t.View.Blocks==0?"(no inventory named \""+t.Cargo+"\")":totals.Count==0
&&summing?"Counting items...":"(nothing here)",sz.X/2f,sz.Y/2f-14f*u,0.8f*u,SUB,TextAlignment.CENTER);spr+=DrawBorder(ref
f,off,sz,u);spr+=DrawFooter(ref f,s,off,sz,pad,footH,u);string right=types+(types==1?" item type":" item types")+(t.Parts
>1?"   screen "+(t.Rank+1)+"/"+t.Parts:"")+(pages>1?"   page "+(page+1)+"/"+pages:"");if(t.Guessed&&t.Bad!=null)right=
"unknown: "+t.Bad+" (see PB info)";spr+=DrawHeading(ref f,s,off,sz,pad,headH,u,t.Title??(t.View!=null?t.Cargo.ToUpper():t.All?
"BASE INVENTORY":HeadingFor(t)),right);lastSprites=spr;}finally{f.Dispose();}t.LastDraw=clock;t.LastData=dataVer;t.LastPage=page;}int
BuildLines(Target t,int cols){lines.Clear();int types=0;for(int c=0;c<CATS;c++)if(t.Cats[c])types+=lists[c].Count;int lo=types*t.
Rank/t.Parts,hi=types*(t.Rank+1)/t.Parts,at=0;for(int c=0;c<CATS;c++){if(!t.Cats[c])continue;int n=lists[c].Count;int from=
Math.Max(0,Math.Min(n,lo-at)),to=Math.Max(0,Math.Min(n,hi-at));at+=n;t.From[c]=from;t.To[c]=to;if(to==from&&(n>0||!
SHOW_EMPTY||t.Rank>0))continue;lines.Add(new Line{Cat=c,Header=true,Cont=from>0});if(to==from)lines.Add(new Line{Cat=c,Start=from,
End=to});var list=lists[c];for(int i=from;i<to;){int sub=c<=2?Rank(list[i],c)/1000:0,e=i;while(e<to&&(c<=2?Rank(list[e],c)/
1000:0)==sub)e++;if(sub>0)lines.Add(new Line{Cat=c,Header=true,Sub=sub});for(int r=i;r<e;r+=cols)lines.Add(new Line{Cat=c,
Start=r,End=e});i=e;}}return types;}float FitK(float fullest,float availH,float baseRh,float cellW){float k=fullest>0?Math.
Min(MAX_GROW,Math.Min(availH/(fullest*baseRh),cellW/(CELL_ASPECT*baseRh))):1f;return Math.Max(MIN_SHRINK,k);}int PickCols(
Target t,float cw,float gap,float availH,float u,float hdrU,float baseRh){int best=1;float bestScore=-1;for(int c=1;c<=6;c++){
float cellW=(cw-gap*(c-1))/c;if(c>1&&cellW<CELL_MIN_WIDTH*u*0.6f)break;float full;BuildLines(t,c);int p=Paginate(availH/(
baseRh*MIN_SHRINK),hdrU,c,out full);float score=FitK(full,availH,baseRh,cellW)/(1f+0.25f*(p-1));if(score>bestScore+0.01f){
bestScore=score;best=c;}if(Instr()>Math.Min(MaxInstr(),INSTRUCTION_LIMIT)*0.55)break;}return best;}int Paginate(float maxUnits,
float hdrU,int cols,out float fullest){int page=0,spr=0,row=0,budget=MAX_SPRITES-9-BorderSprites;float h=0;fullest=0;for(int
i=0;i<lines.Count;i++){Line l=lines[i];float lh=l.Header?hdrU:1f;int ls=l.Header?5:RowSprites(l,cols)+(row%2);float need=
lh,needS=ls;if(l.Header&&i+1<lines.Count){need+=1f;needS+=RowSprites(lines[i+1],cols);}if(h>0&&(h+need>maxUnits+0.01f||spr
+needS>budget)){page++;h=0;spr=0;if(!l.Header||l.Sub>0){lines.Insert(i,new Line{Cat=l.Cat,Header=true,Cont=true,Page=page
});h+=hdrU;spr+=5;i++;row=0;ls=RowSprites(l,cols);}}l.Page=page;lines[i]=l;h+=lh;spr+=ls;row=l.Header?0:row+1;fullest=
Math.Max(fullest,h);}return page+1;}int RowSprites(Line l,int cols){if(l.Header)return 5;var list=lists[l.Cat];int n=0;for(
int c=0;c<cols&&l.Start+c<l.End;c++){var t=list[l.Start+c];n+=3;if((SHOW_RATES&&!cargoDraw&&rates.ContainsKey(t))||(
SHOW_REFINING&&refining.ContainsKey(t)))n++;if(SHOW_REFINING&&refining.ContainsKey(t))n++;}return Math.Max(n,1);}int DrawCell(ref
MySpriteDrawFrame f,IMyTextSurface s,Vector2 off,MyItemType type,float x,float y,float w,float h,float ts,float u,float ih){int n=2;int
busy=0;float isz=Math.Min(h,ih);if(SHOW_REFINING)refining.TryGetValue(type,out busy);if(busy>0){Box(ref f,off,x,y+(h-isz*
0.8f)/2f,3f*u,isz*0.8f,GOOD);n++;}float ic=isz*0.82f;string id=SpriteId(type);float tx=x+5f*u;if(knownSprites==null||
knownSprites.Contains(id)){f.Add(new MySprite(SpriteType.TEXTURE,id,off+new Vector2(tx+ic/2f,y+h/2f),new Vector2(ic,ic),Color.White)
);n++;}tx+=ic+6f*u;float rx=x+w-6f*u;string amt=FormatAmount(totals[type]);float aw=TextW(s,amt)*ts;float ty=y+(h-LINE_PX
*ts)/2f;Text(ref f,off,amt,rx,ty,ts,TEXT,TextAlignment.RIGHT);double rate;string flow=null;Color flowCol=GOOD;if(
SHOW_RATES&&!cargoDraw&&rates.TryGetValue(type,out rate)){flow=RateText(rate);flowCol=rate>0?GOOD:BAD;}else if(busy>0)flow=busy>1?
"refining x"+busy:"refining";float fw=0;if(flow!=null){float fs=ts*0.72f;fw=TextW(s,flow)*fs+8f*u;Text(ref f,off,flow,rx-aw-8f*u,y+(
h-LINE_PX*fs)/2f,fs,flowCol,TextAlignment.RIGHT);n++;}string name=ItemName(type);float room=rx-aw-fw-10f*u-tx,nts=ts;
float nw=TextW(s,name)*ts;if(nw>room)nts=Math.Max(ts*0.8f,ts*room/nw);name=Trim(s,name,room,nts);Text(ref f,off,name,tx,y+(h-
LINE_PX*nts)/2f,nts,busy>0?GOOD:NAME,TextAlignment.LEFT);return n;}int DrawTile(ref MySpriteDrawFrame f,IMyTextSurface s,
Vector2 off,MyItemType type,int cat,float x,float y,float w,float h,float u){int n=4;float m=3f*u,ch=h-2f*m,cy=y+m;int busy=0;
if(SHOW_REFINING)refining.TryGetValue(type,out busy);Box(ref f,off,x,cy,w,ch,CARD);Box(ref f,off,x,cy,4f*u,ch,busy>0?GOOD:
CatCol[cat]);float ic=Math.Min(ch*0.7f,w*0.32f);string id=SpriteId(type);if(knownSprites==null||knownSprites.Contains(id)){f.
Add(new MySprite(SpriteType.TEXTURE,id,off+new Vector2(x+14f*u+ic/2f,cy+ch/2f),new Vector2(ic,ic),Color.White));n++;}float
tx=x+24f*u+ic,tw=x+w-12f*u-tx;double rate;string flow=null;Color flowCol=GOOD;if(SHOW_RATES&&!cargoDraw&&rates.TryGetValue
(type,out rate)){flow=RateText(rate);flowCol=rate>0?GOOD:BAD;}else if(busy>0)flow=busy>1?"refining x"+busy:"refining";
string name=ItemName(type),amt=FormatAmount(totals[type]);float ns=Math.Max(Fit(s,name,tw,ch*0.2f/LINE_PX),ch*0.13f/LINE_PX);
name=Trim(s,name,tw,ns);float asz=Fit(s,amt,tw,ch*0.36f/LINE_PX);float fs=flow!=null?Fit(s,flow,tw,ch*0.16f/LINE_PX):0f;
float block=LINE_PX*(ns+asz+fs),ty=cy+(ch-block)/2f;Text(ref f,off,name,tx,ty,ns,busy>0?GOOD:NAME,TextAlignment.LEFT);Text(
ref f,off,amt,tx,ty+LINE_PX*ns,asz,TEXT,TextAlignment.LEFT);if(flow!=null){Text(ref f,off,flow,tx,ty+LINE_PX*(ns+asz),fs,
flowCol,TextAlignment.LEFT);n++;}return n;}static string[]CatIcon={"MyObjectBuilder_Ore/Iron","MyObjectBuilder_Ingot/Iron",
"MyObjectBuilder_Component/SteelPlate","MyObjectBuilder_PhysicalObject/SpaceCredit","MyObjectBuilder_Component/PrototechFrame",
"MyObjectBuilder_PhysicalGunObject/WelderItem","MyObjectBuilder_OxygenContainerObject/OxygenBottle","MyObjectBuilder_AmmoMagazine/NATO_25x184mm","","",
"MyObjectBuilder_ConsumableItem/Medkit","MyObjectBuilder_Datapad/Datapad",};string HeadingIcon(int cat){string id=cat<CatIcon.Length?CatIcon[cat]:"";if(id.
Length>0&&(knownSprites==null||knownSprites.Contains(id)))return id;var list=lists[cat];for(int i=0;i<list.Count&&i<8;i++){id=
SpriteId(list[i]);if(knownSprites==null||knownSprites.Contains(id))return id;}return null;}int DrawHeading(ref MySpriteDrawFrame
f,IMyTextSurface s,Vector2 off,Vector2 sz,float pad,float headH,float u,string title,string right){float w=sz.X-pad*2f;
Box(ref f,off,pad,pad,w,headH,HEADER_BG);Box(ref f,off,pad,pad+headH,w,2f*u,ACCENT);float rts=headH*0.36f/LINE_PX;float rw=
TextW(s,right)*rts;Text(ref f,off,right,pad+w-10f*u,pad+(headH-LINE_PX*rts)/2f,rts,SUB,TextAlignment.RIGHT);float tts=headH*
0.6f/LINE_PX,room=w-rw-30f*u;float tw=TextW(s,title)*tts;if(tw>room)tts=Math.Max(tts*0.6f,tts*room/tw);title=Trim(s,title,
room,tts);Text(ref f,off,title,pad+10f*u,pad+(headH-LINE_PX*tts)/2f,tts,TEXT,TextAlignment.LEFT);return 4;}int DrawBorder(
ref MySpriteDrawFrame f,Vector2 off,Vector2 sz,float u){if(!drawBorder)return 0;float t=BORDER_WIDTH*u,i=2f*u,w=sz.X-i*2f,h
=sz.Y-i*2f;Box(ref f,off,i,i,w,t,drawBorderCol);Box(ref f,off,i,i+h-t,w,t,drawBorderCol);Box(ref f,off,i,i,t,h,
drawBorderCol);Box(ref f,off,i+w-t,i,t,h,drawBorderCol);return 4;}void SetBorder(Target t){drawBorder=t!=null&&t.BorderSet?t.BorderOn
:BORDER;drawBorderCol=t!=null&&t.BorderSet?t.BorderCol:BORDER_COLOR;}static Dictionary<string,Color>NamedColors=new
Dictionary<string,Color>(StringComparer.OrdinalIgnoreCase){{"red",new Color(230,60,60)},{"orange",new Color(255,150,40)},{"yellow"
,new Color(245,215,60)},{"green",new Color(70,220,110)},{"cyan",new Color(60,210,230)},{"blue",new Color(70,130,255)},{
"purple",new Color(170,110,255)},{"pink",new Color(240,110,200)},{"white",new Color(230,235,245)},{"grey",new Color(130,136,150)
},{"gray",new Color(130,136,150)},};string TakeCargo(string opts,Target t){int ci=opts.IndexOf("Cargo=",StringComparison.
OrdinalIgnoreCase),q=ci+6;if(ci<0||q>=opts.Length||(opts[q]!='"'&&opts[q]!='“'))return opts;int end=opts.IndexOfAny(new[]{'"','”'},q+1);
if(end<0)end=opts.Length;string cn=opts.Substring(q+1,end-q-1).Trim();if(cn.Length>0)t.Cargo=cn;return opts.Remove(ci,Math
.Min(opts.Length,end+1)-ci);}string TakeBorder(string opts,Target t){int bi=opts.IndexOf("Border=",StringComparison.
OrdinalIgnoreCase);if(bi<0)return opts;int e=bi+7,j=e;if(j<opts.Length&&char.IsDigit(opts[j])){int commas=0;while(j<opts.Length&&(char.
IsDigit(opts[j])||(opts[j]==','&&commas<2&&j+1<opts.Length&&char.IsDigit(opts[j+1]))))if(opts[j++]==',')commas++;}else while(j<
opts.Length&&char.IsLetter(opts[j]))j++;string v=opts.Substring(e,j-e);Color c;string[]p=v.Split(',');int r,g,b;if(v.Equals(
"off",StringComparison.OrdinalIgnoreCase)||v.Equals("none",StringComparison.OrdinalIgnoreCase)){t.BorderSet=true;t.BorderOn=
false;}else if(NamedColors.TryGetValue(v,out c)){t.BorderSet=t.BorderOn=true;t.BorderCol=c;}else if(p.Length==3&&int.TryParse
(p[0],out r)&&int.TryParse(p[1],out g)&&int.TryParse(p[2],out b)){t.BorderSet=t.BorderOn=true;t.BorderCol=new Color(
MathHelper.Clamp(r,0,255),MathHelper.Clamp(g,0,255),MathHelper.Clamp(b,0,255));}else t.Bad=t.Bad==null?"Border="+v:t.Bad+
" Border="+v;return opts.Remove(bi,j-bi);}int DrawFooter(ref MySpriteDrawFrame f,IMyTextSurface s,Vector2 off,Vector2 sz,float pad
,float footH,float u){float fs=footH*0.6f/LINE_PX,w=TextW(s,CREDIT)*fs,room=sz.X-pad*2f;if(w>room)fs*=room/w;Text(ref f,
off,CREDIT,sz.X/2f,sz.Y-pad-footH+(footH-LINE_PX*fs)/2f,fs,SUB,TextAlignment.CENTER);return 1;}int GroupOf(IMyPowerProducer
p){if(p is IMyBatteryBlock)return 6;if(p is IMySolarPanel)return 4;string dn=p.DefinitionDisplayNameText;if(dn.IndexOf(
"Elite",StringComparison.OrdinalIgnoreCase)>=0)return 0;if(dn.IndexOf("Fusion",StringComparison.OrdinalIgnoreCase)>=0)return 1;
if(p is IMyReactor&&p.BlockDefinition.SubtypeId.Contains("Generator"))return 2;string type=p.BlockDefinition.TypeIdString;
if(!(p is IMyReactor)){if(type.EndsWith("HydrogenEngine"))return 3;if(type.EndsWith("WindTurbine"))return 5;}int k=pgNames
.IndexOf(dn);if(k<0&&pgNames.Count<PG&&dn.Length>0){pgNames.Add(dn);k=pgNames.Count-1;}return k<0?7:k;}string Mw(double
mw)=>mw>=1000?(mw/1000).ToString("0.00")+" GW":mw>=1?mw.ToString("0.##")+" MW":(mw*1000).ToString("0")+" kW";string Litres
(double l)=>FormatAmount(l)+" L";string Span(double hours){if(hours>99*24)return"99d+";TimeSpan ts=TimeSpan.FromHours(
hours);return ts.TotalDays>=1?(int)ts.TotalDays+"d "+ts.Hours+"h":ts.TotalHours>=1?(int)ts.TotalHours+"h "+ts.Minutes+"m":ts.
Minutes+"m "+ts.Seconds+"s";}Color LoadColor(double pct)=>pct>=85?BAD:pct>=60?WARN:GOOD;Color FillColor(double pct)=>pct<25?BAD
:pct<60?WARN:GOOD;Color CountColor(int on,int all)=>on>=all?GOOD:on==0?BAD:WARN;void DrawPower(Target t){IMyTextSurface s
=t.Panel;s.ContentType=ContentType.SCRIPT;s.Script="";s.ScriptBackgroundColor=BG;Vector2 sz=s.SurfaceSize,off=(s.
TextureSize-sz)/2f;float u=Math.Min(sz.X,sz.Y)/512f,pad=10f*u,gap=8f*u;float headH=40f*u,top=pad+headH+8f*u,footH=18f*u;float
availH=sz.Y-top-pad-footH;for(int g=0;g<PG;g++){gOut[g]=gMax[g]=0;gCount[g]=gOn[g]=0;}double outAll=0,maxAll=0,stored=0,
storedMax=0,batIn=0,batOut=0;foreach(var p in powerBlocks){if(p.Closed)continue;int g=GroupOf(p);gOut[g]+=p.CurrentOutput;gMax[g]
+=p.MaxOutput;gCount[g]++;if(p.IsWorking)gOn[g]++;outAll+=p.CurrentOutput;maxAll+=p.MaxOutput;var b=p as IMyBatteryBlock;
if(b!=null){stored+=b.CurrentStoredPower;storedMax+=b.MaxStoredPower;batIn+=b.CurrentInput;batOut+=b.CurrentOutput;}}var
gAmt=new double[3];var gCap=new double[3];var gN=new int[3];int gensN=0,gensOn=0;foreach(var tk in tanks){if(tk.Closed)
continue;int k=GasOf(tk);gAmt[k]+=tk.Capacity*tk.FilledRatio;gCap[k]+=tk.Capacity;gN[k]++;}int tanksN=gN[0]+gN[1]+gN[2];foreach(
var gn in gens){if(gn.Closed)continue;gensN++;if(gn.IsWorking)gensOn++;}int groups=0;for(int g=0;g<PG;g++)if(gCount[g]>0)
groups++;int gasRows=(gN[0]>0?1:0)+(gN[1]>0?1:0)+(gN[2]>0?1:0)+(gensN>0?1:0);const float KPI=2.6f,HDR=1.15f,ROW=1.6f,GAP=0.35f
;bool wide=sz.X>sz.Y*1.6f&&gasRows>0;float colW=wide?(sz.X-pad*2f-gap)/2f:sz.X-pad*2f;float powerU=KPI+GAP+HDR+Math.Max(1
,groups)*ROW;float gasU=gasRows>0?HDR+gasRows*ROW:0f;float needU=wide?Math.Max(powerU,gasU):powerU+(gasRows>0?GAP+gasU:0f
);float U=Math.Max(ROW_HEIGHT*u*0.5f,Math.Min(Math.Min(availH/needU,colW/12f),ROW_HEIGHT*u*MAX_GROW));float bottom=sz.Y-
pad-footH;var f=s.DrawFrame();try{t.Flip=!t.Flip;if(t.Flip)f.Add(new MySprite());int spr=0;float x=pad,y=top;float kw=(colW
-2f*gap)/3f,kh=KPI*U;double loadPct=maxAll>0?outAll/maxAll*100.0:0;spr+=Kpi(ref f,s,off,x,y,kw,kh,u,"LOAD",Mw(outAll),
Math.Round(loadPct)+"% of "+Mw(maxAll),LoadColor(loadPct));if(storedMax>0){double bPct=stored/storedMax*100.0,net=batIn-
batOut;spr+=Kpi(ref f,s,off,x+kw+gap,y,kw,kh,u,"BATTERIES",Math.Round(bPct)+"%",stored.ToString("0.0")+" / "+storedMax.
ToString("0.0")+" MWh",FillColor(bPct));bool full=bPct>=99.5||(net>0.0005&&(storedMax-stored)/net<1.0/60.0);string label=net<-
0.0005?"EMPTY IN":net>0.0005&&!full?"FULL IN":"BATTERY FLOW";string value=net<-0.0005?Span(stored/-net):full?"Full":net>0.0005
?Span((storedMax-stored)/net):"Holding";spr+=Kpi(ref f,s,off,x+2f*(kw+gap),y,kw,kh,u,label,value,(net>=0?"+":"-")+Mw(Math
.Abs(net))+(net>=0?" charging":" draining"),net<-0.0005?WARN:net>0.0005?GOOD:POWER);}else{int on=0,all=0;for(int g=0;g<PG
;g++){on+=gOn[g];all+=gCount[g];}spr+=Kpi(ref f,s,off,x+kw+gap,y,kw,kh,u,"SPARE POWER",Mw(Math.Max(0,maxAll-outAll)),Math
.Round(100-loadPct)+"% free",LoadColor(loadPct));spr+=Kpi(ref f,s,off,x+2f*(kw+gap),y,kw,kh,u,"SOURCES ON",on+" / "+all,
all==0?"none found":on>=all?"all running":(all-on)+" offline",all==0?BAD:CountColor(on,all));}y+=(KPI+GAP)*U;spr+=Section(
ref f,s,off,x,y,colW,HDR*U,u,"POWER SOURCES",POWER,groups+(groups==1?" type":" types"),"IconEnergy");y+=HDR*U;if(groups==0)
{Text(ref f,off,"(no power blocks found)",x+12f*u,y+(ROW*U-LINE_PX*0.5f*u)/2f,0.5f*u,SUB,TextAlignment.LEFT);spr++;y+=ROW
*U;}for(int g=0;g<PG;g++){if(gCount[g]==0||y+ROW*U>bottom+1f)continue;double pct=gMax[g]>0?gOut[g]/gMax[g]*100.0:0;spr+=
SourceRow(ref f,s,off,x,y,colW,ROW*U,u,"IconEnergy",pgNames[g]+"  "+gOn[g]+"/"+gCount[g],Mw(gOut[g])+" / "+Mw(gMax[g]),pct,g==4||
g==5?GOOD:LoadColor(pct),CountColor(gOn[g],gCount[g]));y+=ROW*U;}if(gasRows>0){if(wide){x=pad+colW+gap;y=top;}else y+=GAP
*U;if(y+(HDR+ROW)*U<=bottom+1f){spr+=Section(ref f,s,off,x,y,colW,HDR*U,u,"GAS",GAS,tanksN+(tanksN==1?" tank":" tanks"),
"IconHydrogen");y+=HDR*U;for(int k=0;k<3;k++){if(gN[k]==0||y+ROW*U>bottom+1f)continue;double pct=gCap[k]>0?gAmt[k]/gCap[k]*100.0:0;spr
+=SourceRow(ref f,s,off,x,y,colW,ROW*U,u,GAS_ICON[k],GAS_NAME[k]+"  "+gN[k]+(gN[k]==1?" tank":" tanks"),Math.Round(pct)+
"%  "+Litres(gAmt[k]),pct,FillColor(pct),FillColor(pct));y+=ROW*U;}if(gensN>0&&y+ROW*U<=bottom+1f){double ice;totals.
TryGetValue(MyItemType.MakeOre("Ice"),out ice);spr+=SourceRow(ref f,s,off,x,y,colW,ROW*U,u,"MyObjectBuilder_Ore/Ice",
"O2/H2 Generators  "+gensOn+"/"+gensN,"Ice "+FormatAmount(ice),-1,GAS,CountColor(gensOn,gensN));y+=ROW*U;}}}spr+=DrawBorder(ref f,off,sz,u);
spr+=DrawFooter(ref f,s,off,sz,pad,footH,u);spr+=DrawHeading(ref f,s,off,sz,pad,headH,u,t.Title??"POWER & GAS",Mw(outAll)+
" load");lastSprites=spr;}finally{f.Dispose();}t.PageCount=1;t.LastDraw=clock;t.LastData=dataVer;t.LastPage=0;}int InfoRow(ref
MySpriteDrawFrame f,IMyTextSurface s,Vector2 off,float x,float y,float w,float h,float u,string icon,string name,string value,Color
valueCol,string note,string noteRight,Color noteCol,double barPct,Color barCol,Color strip){float ch=h*0.9f;Box(ref f,off,x,y,w,
ch,CARD);Box(ref f,off,x,y,4f*u,ch,strip);int n=5;float ic=0;if(icon!=null&&(knownSprites==null||knownSprites.Contains(
icon)||icon.StartsWith("Icon"))){ic=ch*0.5f;f.Add(new MySprite(SpriteType.TEXTURE,icon,off+new Vector2(x+12f*u+ic/2f,y+ch*
0.42f),new Vector2(ic,ic),Color.White));n++;}float tx=x+14f*u+(ic>0?ic+8f*u:0),rx=x+w-10f*u;float ts=ch*0.27f/LINE_PX,ns=ch*
0.21f/LINE_PX;float vs=Fit(s,value,(rx-tx)*0.45f,ts),vw=TextW(s,value)*vs;Text(ref f,off,value,rx,y+ch*0.08f,vs,valueCol,
TextAlignment.RIGHT);Text(ref f,off,Trim(s,name,rx-tx-vw-10f*u,ts),tx,y+ch*0.08f,ts,TEXT,TextAlignment.LEFT);float rw=0;if(noteRight.
Length>0){float rs=Fit(s,noteRight,(rx-tx)*0.45f,ns);rw=TextW(s,noteRight)*rs;Text(ref f,off,noteRight,rx,y+ch*0.44f,rs,
noteCol,TextAlignment.RIGHT);n++;}Text(ref f,off,Trim(s,note,rx-tx-rw-10f*u,ns),tx,y+ch*0.44f,ns,SUB,TextAlignment.LEFT);if(
barPct>=0){float by=y+ch*0.78f,bh=Math.Max(2f*u,ch*0.08f),bw=rx-tx;Box(ref f,off,tx,by,bw,bh,TRACK);float fw=bw*(float)Math.
Max(0,Math.Min(1,barPct/100.0));if(fw>0.5f){Box(ref f,off,tx,by,fw,bh,barCol);n++;}n++;}return n;}void LiveSetup(
IMyTextSurface s,out Vector2 sz,out Vector2 off,out float u,out float pad,out float gap,out float top,out float footH){s.ContentType=
ContentType.SCRIPT;s.Script="";s.ScriptBackgroundColor=BG;sz=s.SurfaceSize;off=(s.TextureSize-sz)/2f;u=Math.Min(sz.X,sz.Y)/512f;pad
=10f*u;gap=8f*u;top=pad+40f*u+8f*u;footH=18f*u;}void LiveDone(Target t){t.PageCount=1;t.LastDraw=clock;t.LastData=dataVer
;t.LastPage=0;}static readonly Color GRIND=new Color(230,150,40);Dictionary<MyItemType,int>missing=new Dictionary<
MyItemType,int>();List<KeyValuePair<MyItemType,int>>need=new List<KeyValuePair<MyItemType,int>>();int BarCount(IMyTerminalBlock b,
string id){ITerminalProperty p=b.GetProperty(id);if(p==null)return 0;var safe=p.As<MemorySafeList<IMySlimBlock>>();if(safe!=
null){var v=safe.GetValue(b);return v!=null?v.Count:0;}var plain=p.As<List<IMySlimBlock>>();if(plain!=null){var v=plain.
GetValue(b);return v!=null?v.Count:0;}return 0;}IMySlimBlock BarTarget(IMyTerminalBlock b,string id){ITerminalProperty p=b.
GetProperty(id);var t=p!=null?p.As<IMySlimBlock>():null;return t!=null?t.GetValue(b):null;}void BarMissing(IMyTerminalBlock b){
ITerminalProperty p=b.GetProperty("BuildAndRepair.MissingComponents");if(p==null)return;var safe=p.As<MemorySafeDictionary<MyDefinitionId
,int>>();if(safe!=null){var d=safe.GetValue(b);if(d!=null)foreach(var kv in d)AddMissing(kv.Key,kv.Value);return;}var
plain=p.As<Dictionary<MyDefinitionId,int>>();if(plain!=null){var d=plain.GetValue(b);if(d!=null)foreach(var kv in d)
AddMissing(kv.Key,kv.Value);}}void AddMissing(MyDefinitionId id,int n){if(n<=0)return;var t=new MyItemType(id.TypeId.ToString(),id
.SubtypeName);int old;if(!missing.TryGetValue(t,out old)||n>old)missing[t]=n;}string BarState(IMyTerminalBlock b)=>
InfoValue(b.DetailedInfo??"","State:");string SlimName(IMySlimBlock sl){var fat=sl.FatBlock as IMyTerminalBlock;return fat!=null?
fat.CustomName:Prettify(sl.BlockDefinition.SubtypeName,false);}void DrawRepair(Target t){IMyTextSurface s=t.Panel;Vector2
sz,off;float u,pad,gap,top,footH;LiveSetup(s,out sz,out off,out u,out pad,out gap,out top,out footH);float availH=sz.Y-top
-pad-footH,colW=sz.X-pad*2f,bottom=sz.Y-pad-footH;int on=0,all=0,welds=0,grinds=0;missing.Clear();foreach(var b in
barBlocks){if(b.Closed)continue;all++;if(b.IsWorking)on++;welds=Math.Max(welds,BarCount(b,"BuildAndRepair.PossibleTargets"));
grinds=Math.Max(grinds,BarCount(b,"BuildAndRepair.PossibleGrindTargets"));BarMissing(b);}need.Clear();need.AddRange(missing);
need.Sort((a,c)=>c.Value.CompareTo(a.Value));const float KPI=2.6f,HDR=1.15f,ROW=2f,MROW=1.4f,GAP=0.35f;float needU=KPI+GAP+
HDR+Math.Max(1,all)*ROW+GAP+HDR+Math.Max(1,need.Count)*MROW;float U=Math.Max(ROW_HEIGHT*u*0.45f,Math.Min(Math.Min(availH/
needU,colW/12f),ROW_HEIGHT*u*MAX_GROW));int capS=MAX_SPRITES-20-BorderSprites;var f=s.DrawFrame();try{t.Flip=!t.Flip;if(t.
Flip)f.Add(new MySprite());int spr=0;float x=pad,y=top,kw=(colW-2f*gap)/3f,kh=KPI*U;spr+=Kpi(ref f,s,off,x,y,kw,kh,u,
"SYSTEMS ON",on+" / "+all,all==0?"none found":on>=all?"all running":(all-on)+" off",all==0?BAD:CountColor(on,all));spr+=Kpi(ref f,s,
off,x+kw+gap,y,kw,kh,u,"TO WELD",welds.ToString(),welds==0?"all built":"blocks in range",welds==0?GOOD:WARN);spr+=Kpi(ref f
,s,off,x+2f*(kw+gap),y,kw,kh,u,"TO GRIND",grinds.ToString(),grinds==0?"nothing queued":"blocks in range",grinds==0?GAS:
WARN);y+=(KPI+GAP)*U;spr+=Section(ref f,s,off,x,y,colW,HDR*U,u,"SYSTEMS",GAS,all+(all==1?" system":" systems"));y+=HDR*U;if(
all==0){Text(ref f,off,"(no Build and Repair blocks found)",x+12f*u,y+(ROW*U-LINE_PX*0.5f*u)/2f,0.5f*u,SUB,TextAlignment.
LEFT);spr++;y+=ROW*U;}foreach(var b in barBlocks){if(b.Closed)continue;if(y+ROW*U>bottom+1f||spr+9>capS)break;IMySlimBlock
weld=BarTarget(b,"BuildAndRepair.CurrentTarget"),grind=BarTarget(b,"BuildAndRepair.CurrentGrindTarget");IMySlimBlock tgt=
weld??grind;string st;Color col;if(!b.IsWorking){st="OFF";col=BAD;}else if(weld!=null){st="WELDING";col=GOOD;}else if(grind
!=null){st="GRINDING";col=GRIND;}else if(welds>0&&need.Count>0){st="NEEDS PARTS";col=BAD;}else{st=BarState(b);st=string.
IsNullOrEmpty(st)?"IDLE":st.ToUpper();col=WARN;}double hp=-1;string note="no target",right="";if(tgt!=null){hp=tgt.MaxIntegrity>0?(
tgt.BuildIntegrity-tgt.CurrentDamage)/tgt.MaxIntegrity*100.0:0;note=(weld!=null?"> ":"x ")+SlimName(tgt);right=Math.Round(
hp)+"%";}spr+=InfoRow(ref f,s,off,x,y,colW,ROW*U,u,null,b.CustomName,st,col,note,right,SUB,hp,weld!=null?FillColor(hp):
GRIND,col);y+=ROW*U;}if(y+(GAP+HDR+MROW)*U<=bottom+1f){y+=GAP*U;spr+=Section(ref f,s,off,x,y,colW,HDR*U,u,
"MISSING COMPONENTS",need.Count>0?BAD:GOOD,need.Count>0?need.Count+(need.Count==1?" type":" types"):"");y+=HDR*U;if(need.Count==0)spr+=
SourceRow(ref f,s,off,x,y,colW,MROW*U,u,null,"Nothing missing","",-1,GOOD,GOOD);for(int i=0;i<need.Count;i++){if((y+2f*MROW*U>
bottom+1f||spr+14>capS)&&i<need.Count-1){Text(ref f,off,"+"+(need.Count-i)+" more",x+colW/2f,y+(MROW*U-LINE_PX*0.5f*u)/2f,0.5f
*u,SUB,TextAlignment.CENTER);spr++;break;}MyItemType it=need[i].Key;double have;totals.TryGetValue(it,out have);Color col
=have>=need[i].Value?WARN:BAD;spr+=SourceRow(ref f,s,off,x,y,colW,MROW*U,u,SpriteId(it),ItemName(it),"need "+FormatAmount
(need[i].Value)+"  |  have "+FormatAmount(have),-1,col,col,col);y+=MROW*U;}}spr+=DrawBorder(ref f,off,sz,u);spr+=
DrawFooter(ref f,s,off,sz,pad,footH,u);spr+=DrawHeading(ref f,s,off,sz,pad,40f*u,u,t.Title??"BUILD & REPAIR",on+" / "+all+" on");
lastSprites=spr;}finally{f.Dispose();}LiveDone(t);}class FuelGroup{public string Name,Sprite;public double Fuel,Lowest=double.
MaxValue,Out,Max;public int Count,On;}FuelGroup[]fuelG=new FuelGroup[PG];Dictionary<string,List<Vector2D>>fuelSamples=new
Dictionary<string,List<Vector2D>>();double SampleRate(string key,double amount){List<Vector2D>l;if(!fuelSamples.TryGetValue(key,
out l))fuelSamples[key]=l=new List<Vector2D>();if(l.Count==0||clock-l[l.Count-1].X>=2.0)l.Add(new Vector2D(clock,amount));
while(l.Count>2&&clock-l[1].X>=RATE_WINDOW_SECONDS)l.RemoveAt(0);double dt=l[l.Count-1].X-l[0].X;return dt<10.0?double.NaN:(
amount-l[0].Y)/dt*3600.0;}string LeftText(double fuel,double perHour){if(double.IsNaN(perHour))return"measuring...";if(perHour
>0.01)return"refuelling";if(perHour>-0.01)return fuel>0?"not burning":"empty";return"~"+Span(fuel/-perHour)+" left";}
Color LeftColor(double fuel,double perHour){if(fuel<=0)return BAD;if(double.IsNaN(perHour)||perHour>-0.01)return GOOD;double
h=fuel/-perHour;return h<1?BAD:h<6?WARN:GOOD;}double SumInv(IMyTerminalBlock b,string onlyType,ref string sprite){double
sum=0;for(int n=0;n<b.InventoryCount;n++){var inv=b.GetInventory(n);if(inv==null)continue;itemBuf.Clear();inv.GetItems(
itemBuf);foreach(var it in itemBuf){if(onlyType!=null&&it.Type.TypeId!=onlyType)continue;sum+=(double)it.Amount;if(sprite==null
)sprite=SpriteId(it.Type);}}return sum;}void DrawFuel(Target t){IMyTextSurface s=t.Panel;Vector2 sz,off;float u,pad,gap,
top,footH;LiveSetup(s,out sz,out off,out u,out pad,out gap,out top,out footH);float availH=sz.Y-top-pad-footH,colW=sz.X-pad
*2f,bottom=sz.Y-pad-footH;for(int i=0;i<PG;i++)fuelG[i]=null;double fuelAll=0,outAll=0,maxAll=0;int nG=0;foreach(var p in
powerBlocks){if(p.Closed||!p.HasInventory)continue;int pg=GroupOf(p);if(pg>=3&&pg<=6)continue;int g=pg;var fg=fuelG[g];if(fg==null)
{fuelG[g]=fg=new FuelGroup{Name=pgNames[g]};nG++;}double fuel=SumInv(p,null,ref fg.Sprite);fg.Fuel+=fuel;fg.Lowest=Math.
Min(fg.Lowest,fuel);fg.Out+=p.CurrentOutput;fg.Max+=p.MaxOutput;fg.Count++;if(p.IsWorking)fg.On++;fuelAll+=fuel;outAll+=p.
CurrentOutput;maxAll+=p.MaxOutput;}var gen=new FuelGroup{Name="O2/H2 Generators",Sprite="MyObjectBuilder_Ore/Ice"};foreach(var gn in
gens){if(gn.Closed)continue;string unused=null;double ice=SumInv(gn,"MyObjectBuilder_Ore",ref unused);gen.Fuel+=ice;gen.
Lowest=Math.Min(gen.Lowest,ice);gen.Count++;if(gn.IsWorking)gen.On++;}var gAmt=new double[3];var gCap=new double[3];foreach(
var tk in tanks){if(tk.Closed)continue;int k=GasOf(tk);gAmt[k]+=tk.Capacity*tk.FilledRatio;gCap[k]+=tk.Capacity;}double
fuelRate=SampleRate("Reactors",fuelAll),iceRate=SampleRate("Ice",gen.Fuel);var gRate=new double[3];for(int k=0;k<3;k++)gRate[k]=
SampleRate(GAS_NAME[k],gAmt[k]);const float KPI=2.6f,HDR=1.15f,ROW=2f,GAP=0.35f;int gasRows=(gCap[0]>0?1:0)+(gCap[1]>0?1:0)+(gCap[
2]>0?1:0);float needU=KPI+GAP+HDR+Math.Max(1,nG)*ROW+(gen.Count>0?GAP+HDR+ROW:0f)+(gasRows>0?GAP+HDR+gasRows*ROW:0f);
float U=Math.Max(ROW_HEIGHT*u*0.45f,Math.Min(Math.Min(availH/needU,colW/12f),ROW_HEIGHT*u*MAX_GROW));var f=s.DrawFrame();try{
t.Flip=!t.Flip;if(t.Flip)f.Add(new MySprite());int spr=0;float x=pad,y=top,kw=(colW-2f*gap)/3f,kh=KPI*U,h=ROW*U;spr+=Kpi(
ref f,s,off,x,y,kw,kh,u,"REACTOR FUEL",FormatAmount(fuelAll)+" kg",LeftText(fuelAll,fuelRate),LeftColor(fuelAll,fuelRate));
spr+=Kpi(ref f,s,off,x+kw+gap,y,kw,kh,u,"ICE IN GENERATORS",gen.Count>0?FormatAmount(gen.Fuel)+" kg":"None",gen.Count>0?
LeftText(gen.Fuel,iceRate):"no generators",gen.Count>0?LeftColor(gen.Fuel,iceRate):SUB);double loadPct=maxAll>0?outAll/maxAll*
100.0:0;spr+=Kpi(ref f,s,off,x+2f*(kw+gap),y,kw,kh,u,"REACTOR OUTPUT",Mw(outAll),Math.Round(loadPct)+"% of "+Mw(maxAll),
LoadColor(loadPct));y+=(KPI+GAP)*U;spr+=Section(ref f,s,off,x,y,colW,HDR*U,u,"REACTORS",POWER,nG+(nG==1?" type":" types"),
"IconEnergy");y+=HDR*U;if(nG==0){Text(ref f,off,"(no reactors found)",x+12f*u,y+(h-LINE_PX*0.5f*u)/2f,0.5f*u,SUB,TextAlignment.LEFT)
;spr++;y+=h;}foreach(var fg in fuelG){if(fg==null||y+h>bottom+1f)continue;double share=outAll>0?fg.Out/outAll:0;double
rate=double.IsNaN(fuelRate)?double.NaN:fuelRate*share;double pct=fg.Max>0?fg.Out/fg.Max*100.0:0;Color left=LeftColor(fg.Fuel
,rate);spr+=InfoRow(ref f,s,off,x,y,colW,h,u,fg.Sprite??"MyObjectBuilder_Ingot/Uranium",fg.Name+"  "+fg.On+"/"+fg.Count,
FormatAmount(fg.Fuel)+" kg",fg.Fuel>0?TEXT:BAD,Mw(fg.Out)+" / "+Mw(fg.Max)+"   lowest "+FormatAmount(fg.Lowest)+" kg",LeftText(fg.
Fuel,rate),left,pct,LoadColor(pct),fg.Lowest<=0?BAD:left);y+=h;}if(gen.Count>0&&y+(GAP+HDR)*U+h<=bottom+1f){y+=GAP*U;spr+=
Section(ref f,s,off,x,y,colW,HDR*U,u,"GENERATORS",GAS,gen.Count+(gen.Count==1?" generator":" generators"));y+=HDR*U;Color left=
LeftColor(gen.Fuel,iceRate);spr+=InfoRow(ref f,s,off,x,y,colW,h,u,gen.Sprite,gen.Name+"  "+gen.On+"/"+gen.Count,"Ice "+
FormatAmount(gen.Fuel),gen.Fuel>0?TEXT:BAD,"lowest "+FormatAmount(gen.Lowest)+" kg",LeftText(gen.Fuel,iceRate),left,-1,GAS,gen.
Lowest<=0?BAD:CountColor(gen.On,gen.Count));y+=h;}if(gasRows>0&&y+(GAP+HDR)*U+h<=bottom+1f){y+=GAP*U;spr+=Section(ref f,s,off,
x,y,colW,HDR*U,u,"GAS OUTPUT",GAS,"","IconHydrogen");y+=HDR*U;for(int g=0;g<3;g++){double amt=gAmt[g],max=gCap[g],rate=
gRate[g];if(max<=0||y+h>bottom+1f)continue;double pct=amt/max*100.0;string flow=double.IsNaN(rate)?"measuring...":Math.Abs(
rate)<1?"steady":(rate>0?"+":"-")+FormatAmount(Math.Abs(rate)/60.0)+" L/min";string when=double.IsNaN(rate)||Math.Abs(rate)<
1?"":rate>0?"full in "+Span((max-amt)/rate):"empty in "+Span(amt/-rate);spr+=InfoRow(ref f,s,off,x,y,colW,h,u,GAS_ICON[g]
,GAS_NAME[g]+" tanks",Math.Round(pct)+"%",FillColor(pct),flow,when,rate<-1?WARN:SUB,pct,FillColor(pct),FillColor(pct));y
+=h;}}spr+=DrawBorder(ref f,off,sz,u);spr+=DrawFooter(ref f,s,off,sz,pad,footH,u);spr+=DrawHeading(ref f,s,off,sz,pad,40f*
u,u,t.Title??"FUEL & OUTPUT",Mw(outAll)+" output");lastSprites=spr;}finally{f.Dispose();}LiveDone(t);}static readonly
MyItemType ZoneChip=new MyItemType("MyObjectBuilder_Component","ZoneChip");static string[][]ZoneRules={new[]{"SafeZoneDamageCb",
"Damage"},new[]{"SafeZoneShootingCb","Shooting"},new[]{"SafeZoneDrillingCb","Drilling"},new[]{"SafeZoneWeldingCb","Welding"},new
[]{"SafeZoneGrindingCb","Grinding"},new[]{"SafeZoneBuildingCb","Building"},new[]{"SafeZoneBuildingProjectionCb",
"Projections"},new[]{"SafeZoneVoxelHandCb","Voxel Hands"},new[]{"SafeZoneLandingGearCb","Landing Gear"},new[]{
"SafeZoneConvertToStationCb","Convert to Station"},};string InfoValue(string info,string label){int i=info.IndexOf(label);if(i<0)return null;i+=
label.Length;int e=info.IndexOf('\n',i);return(e<0?info.Substring(i):info.Substring(i,e-i)).Trim();}double ParseMinutes(
string s){if(string.IsNullOrEmpty(s))return-1;if(s.IndexOf(':')>0){double total=0,v;foreach(string part in s.Split(':')){if(!
double.TryParse(part.Trim(),out v))return-1;total=total*60+v;}return total/60.0;}double mins=0,num;bool any=false;string
digits="";for(int i=0;i<=s.Length;i++){char c=i<s.Length?s[i]:' ';if(char.IsDigit(c)||c=='.'){digits+=c;continue;}if(digits.
Length==0)continue;double.TryParse(digits,out num);digits="";int j=i;while(j<s.Length&&s[j]==' ')j++;char un=j<s.Length?char.
ToLower(s[j]):'m';mins+=un=='h'?num*60:un=='s'?num/60.0:un=='d'?num*1440:num;any=true;}return any?mins:-1;}int SzBool(
IMyTerminalBlock b,string id){ITerminalProperty p=b.GetProperty(id);var t=p!=null?p.As<bool>():null;if(t==null)return-1;try{return t.
GetValue(b)?1:0;}catch{return-1;}}float SzFloat(IMyTerminalBlock b,string id){ITerminalProperty p=b.GetProperty(id);var t=p!=
null?p.As<float>():null;if(t==null)return-1;try{return t.GetValue(b);}catch{return-1;}}Color LeftCol(double mins)=>mins<0||
mins<360?BAD:mins<1440?WARN:GOOD;void DrawZone(Target t){IMyTextSurface s=t.Panel;Vector2 sz,off;float u,pad,gap,top,footH;
LiveSetup(s,out sz,out off,out u,out pad,out gap,out top,out footH);float availH=sz.Y-top-pad-footH,colW=sz.X-pad*2f,bottom=sz.Y-
pad-footH;int nz=0,chipsIn=0;double minLeft=double.MaxValue;foreach(var z in zones)if(!z.Closed)nz++;var left=new double[nz
];var chips=new int[nz];var next=new double[nz];var states=new string[nz];var live=new IMyTerminalBlock[nz];int k=0;
foreach(var z in zones){if(z.Closed)continue;live[k]=z;string info=z.DetailedInfo??"";var inv=z.GetInventory(0);chips[k]=inv!=
null?(int)inv.GetItemAmount(ZoneChip):0;int parsed;if(chips[k]==0&&int.TryParse(InfoValue(info,"Zone Chips:")??"",out parsed
))chips[k]=parsed;chipsIn+=chips[k];states[k]=InfoValue(info,"Safe Zone:");next[k]=ParseMinutes(InfoValue(info,
"Next Upkeep:"));bool on=states[k]!=null&&states[k].StartsWith("Enabled",StringComparison.OrdinalIgnoreCase);left[k]=!on?-1:(next[k]>=
0?next[k]:0)+Math.Floor(chips[k]/(double)ZONE_CHIPS)*ZONE_MINUTES;if(left[k]>=0)minLeft=Math.Min(minLeft,left[k]);k++;}
double total;totals.TryGetValue(ZoneChip,out total);double spare=Math.Max(0,total-chipsIn);const float KPI=2.6f,HDR=1.15f,ROW=
2f,GAP=0.35f,RULE=1.3f;float rulesU=nz>0?GAP+HDR+(ZoneRules.Length+1)/2*RULE:0f;float restU=GAP+HDR+Math.Max(1,nz)*ROW+
rulesU;float U=Math.Max(ROW_HEIGHT*u*0.45f,Math.Min(Math.Min(availH/(KPI+restU),colW/12f),ROW_HEIGHT*u*MAX_GROW));float kpiU=
Math.Min(KPI*1.6f,Math.Max(KPI,availH/U-restU));var f=s.DrawFrame();try{t.Flip=!t.Flip;if(t.Flip)f.Add(new MySprite());int
spr=0;float x=pad,y=top,kw=(colW-2f*gap)/3f,kh=kpiU*U;bool none=minLeft==double.MaxValue;spr+=Kpi(ref f,s,off,x,y,kw,kh,u,
"ZONE CHIPS",chipsIn.ToString(),nz==0?"no safe zone found":nz==1?"in the safe zone":"in "+nz+" zones",chipsIn>0?GAS:BAD);spr+=Kpi(
ref f,s,off,x+kw+gap,y,kw,kh,u,"TIME LEFT",none?"--":Span(minLeft/60.0),none?"zone not running":ZONE_CHIPS+" chip / "+
ZONE_MINUTES+" min",none?BAD:LeftCol(minLeft));double spareHours=Math.Floor(spare/ZONE_CHIPS)*ZONE_MINUTES/60.0;spr+=Kpi(ref f,s,off
,x+2f*(kw+gap),y,kw,kh,u,"SPARE CHIPS",FormatAmount(spare),spare>0?"+"+Span(spareHours)+" in cargo":"none in cargo",spare
>0?GOOD:WARN);y+=(kpiU+GAP)*U;spr+=Section(ref f,s,off,x,y,colW,HDR*U,u,nz==1?"SAFE ZONE BLOCK":"SAFE ZONE BLOCKS",GAS,nz
>1?nz+" blocks":"");y+=HDR*U;if(nz==0){Text(ref f,off,"(no safe zone block found)",x+12f*u,y+(ROW*U-LINE_PX*0.5f*u)/2f,
0.5f*u,SUB,TextAlignment.LEFT);spr++;y+=ROW*U;}for(int i=0;i<nz;i++){if(y+ROW*U>bottom+1f)break;var z=live[i];var fb=z as
IMyFunctionalBlock;string st=states[i]??"Unknown";Color col;if(fb!=null&&!fb.Enabled){st="BLOCK OFF";col=BAD;}else if(!z.IsWorking){st=
"NO POWER";col=BAD;}else if(st.StartsWith("Enabled",StringComparison.OrdinalIgnoreCase)){st="ENABLED";col=GOOD;}else if(st.
StartsWith("Initializing",StringComparison.OrdinalIgnoreCase)){st="STARTING";col=WARN;}else if(st.StartsWith("Inactive",
StringComparison.OrdinalIgnoreCase)){st="INACTIVE";col=GRIND;}else{st=st.ToUpper();col=BAD;}float radius=SzFloat(z,"SafeZoneSlider");
string note=chips[i]+(chips[i]==1?" chip":" chips")+(next[i]>=0?"   next upkeep "+Span(next[i]/60.0):"")+(radius>0?
"   radius "+Math.Round(radius)+" m":"");string right=left[i]>=0?"~"+Span(left[i]/60.0)+" left":chips[i]==0?"no chips":"";double
barPct=next[i]>=0?(1-next[i]/ZONE_MINUTES)*100.0:-1;spr+=InfoRow(ref f,s,off,x,y,colW,ROW*U,u,SpriteId(ZoneChip),z.CustomName,
st,col,note,right,LeftCol(left[i]),barPct,GAS,col);y+=ROW*U;}if(nz>0&&y+rulesU*U<=bottom+1f){var z=live[0];y+=GAP*U;spr+=
Section(ref f,s,off,x,y,colW,HDR*U,u,nz>1?"RULES - "+z.CustomName.ToUpper():"RULES INSIDE THE ZONE",GAS,"");y+=HDR*U;float tw=(
colW-gap)/2f,th=RULE*U*0.85f,rs=th*0.42f/LINE_PX;for(int r=0;r<ZoneRules.Length;r++){float tx=x+(r%2)*(tw+gap),ty=y+(r/2)*
RULE*U;int v=SzBool(z,ZoneRules[r][0]);Color c=v<0?SUB:v==1?GOOD:BAD;string word=v<0?"?":v==1?"ALLOWED":"BLOCKED";Box(ref f,
off,tx,ty,tw,th,CARD);Box(ref f,off,tx,ty,4f*u,th,c);float ws=rs*0.85f,ww=TextW(s,word)*ws;Text(ref f,off,word,tx+tw-8f*u,
ty+(th-LINE_PX*ws)/2f,ws,c,TextAlignment.RIGHT);Text(ref f,off,Trim(s,ZoneRules[r][1],tw-ww-26f*u,rs),tx+12f*u,ty+(th-
LINE_PX*rs)/2f,rs,TEXT,TextAlignment.LEFT);spr+=4;}}spr+=DrawBorder(ref f,off,sz,u);spr+=DrawFooter(ref f,s,off,sz,pad,footH,u)
;spr+=DrawHeading(ref f,s,off,sz,pad,40f*u,u,t.Title??"SAFE ZONE",none?"not running":Span(minLeft/60.0)+" left");
lastSprites=spr;}finally{f.Dispose();}LiveDone(t);}const float F_HDR=1.15f,F_ROW=1.45f,F_GAP=0.35f;List<int>flowLines=new List<int>
(),flowPages=new List<int>();bool flowRef=true,flowAsm=true;int FlowItems(int ln,int cols){int list=ln/100000,first=ln%
100000;return Math.Min(cols,(list==0?refStates.Count:asmStates.Count)-first);}int FlowEntry(int ln,int k,int cols,bool down){
int list=ln/100000,first=ln%100000,n=list==0?refStates.Count:asmStates.Count;if(!down)return first+k<n?first+k:-1;int rows=
(n+cols-1)/cols,idx=k*rows+first/cols;return idx<n?idx:-1;}bool flowNoIcon;int FlowRowSprites(int list,int i,bool compact
){if(!compact)return 6;int ic=flowNoIcon?0:1;if(list==0){var r=refStates[i];return 2+(r.HasOre?1+ic:0)+(r.State!=2?1:0);}
var a=asmStates[i];return 3+(a.Sprite!=null?ic:0)+(a.State==2?1:0);}int FlowLayout(int cols,float capU,out float maxU){
flowLines.Clear();flowPages.Clear();if(flowRef){flowLines.Add(-1);if(refStates.Count==0)flowLines.Add(-10);for(int i=0;i<
refStates.Count;i+=cols)flowLines.Add(i);}if(flowAsm&&(asmStates.Count>0||!flowRef)){flowLines.Add(-2);if(asmStates.Count==0)
flowLines.Add(-11);for(int i=0;i<asmStates.Count;i+=cols)flowLines.Add(100000+i);}int capS=MAX_SPRITES-7-BorderSprites,spr=0;
float units=0;maxU=0;for(int i=0;i<flowLines.Count;i++){int ln=flowLines[i];bool hdr=ln<0&&ln>-10;float lu=hdr?F_HDR:F_ROW,
gapU=hdr&&units>0?F_GAP:0;int ls=hdr?5:ln<=-10?1:0;if(ln>=0)for(int k=0;k<FlowItems(ln,cols);k++)ls+=FlowRowSprites(ln/
100000,ln%100000+k,cols>1);float needU=gapU+lu+(hdr?F_ROW:0);int needS=ls+(hdr?(cols>1?4:6):0);if(flowPages.Count==0||units+
needU>capU+0.001f||spr+needS>capS){maxU=Math.Max(maxU,units);flowPages.Add(i);units=0;spr=0;gapU=0;if(!hdr){units=F_HDR;spr=5
;}}units+=gapU+lu;spr+=ls;}maxU=Math.Max(maxU,units);return flowPages.Count;}void DrawFlow(Target t){IMyTextSurface s=t.
Panel;s.ContentType=ContentType.SCRIPT;s.Script="";s.ScriptBackgroundColor=BG;Vector2 sz=s.SurfaceSize,off=(s.TextureSize-sz)
/2f;float u=Math.Min(sz.X,sz.Y)/512f,pad=10f*u,gap=8f*u;float headH=40f*u,top=pad+headH+8f*u,footH=18f*u;float availH=sz.
Y-top-pad-footH,fullW=sz.X-pad*2f;flowRef=t.FlowRef;flowAsm=t.FlowAsm;int refOn=0,asmOn=0;foreach(var r in refStates)if(r
.State==2)refOn++;foreach(var a in asmStates)if(a.State>=2)asmOn++;float minU=ROW_HEIGHT*u*0.6f,growU=ROW_HEIGHT*u*
MAX_GROW,maxUnits;int maxC=Math.Max(1,Math.Min(3,(int)(fullW/(CELL_MIN_WIDTH*u))));maxC=Math.Min(maxC,Math.Max(1,Math.Max(
flowRef?refStates.Count:0,flowAsm?asmStates.Count:0)));int cols=1;float best=-1;int bestPg=int.MaxValue;bool noIcon=false;for(
int c=1;c<=maxC;c++)for(int ni=0;ni<(c>1?2:1);ni++){flowNoIcon=ni==1;int pg=FlowLayout(c,availH/minU,out maxUnits);float cw
=(fullW-gap*(c-1))/c;float size=Math.Max(minU,Math.Min(Math.Min(availH/maxUnits,cw/(c>1?7f:12f)),growU));if(pg<bestPg||(
pg==bestPg&&!flowNoIcon&&size>best*1.02f)){best=size;bestPg=pg;cols=c;noIcon=flowNoIcon;}if(pg==1)break;}flowNoIcon=noIcon
;int pages=FlowLayout(cols,availH/minU,out maxUnits);float colW=(fullW-gap*(cols-1))/cols;float U=Math.Max(minU,Math.Min(
Math.Min(availH/maxUnits,colW/(cols>1?7f:12f)),growU)),rh=F_ROW*U;bool compact=cols>1,down=pages==1;int page=pages>1?(int)(
clock/PAGE_SECONDS)%pages:0;int from=flowPages[page],to=page+1<pages?flowPages[page+1]:flowLines.Count;float hdrU=flowLines[
from]>=0?F_HDR:0;int nRows=0;for(int i=from;i<to;i++){int ln=flowLines[i];bool hdr=ln<0&&ln>-10;if(hdr)hdrU+=(i>from?F_GAP:0
)+F_HDR;else nRows++;}float rp=nRows>0?Math.Max(rh,Math.Min(rh*ROW_SPREAD,(availH-hdrU*U)/nRows)):rh;float ch=Math.Min(rp
,rh*1.25f);float pageH=hdrU*U+nRows*rp;var f=s.DrawFrame();try{t.Flip=!t.Flip;if(t.Flip)f.Add(new MySprite());int spr=0;
float y=top+Math.Max(0,(availH-pageH)/2f);if(flowLines[from]>=0){spr+=FlowHeading(ref f,s,off,pad,y,fullW,F_HDR*U,u,flowLines
[from]/100000,refOn,asmOn);y+=F_HDR*U;}for(int i=from;i<to;i++){int ln=flowLines[i];if(ln<=-10){Text(ref f,off,ln==-10?
"(no refineries on this grid)":"(no assemblers on this grid)",pad+12f*u,y+(rp-LINE_PX*0.5f*u)/2f,0.5f*u,SUB,TextAlignment.LEFT);spr++;y+=rp;}else if(
ln<0){if(i>from)y+=F_GAP*U;spr+=FlowHeading(ref f,s,off,pad,y,fullW,F_HDR*U,u,-ln-1,refOn,asmOn);y+=F_HDR*U;}else{int list
=ln/100000;for(int k=0;k<cols;k++){int e=FlowEntry(ln,k,cols,down);if(e<0)continue;float x=pad+k*(colW+gap);float cy=y+(
rp-ch)/2f;if(list==0)spr+=RefineryRow(ref f,s,off,x,cy,colW,ch,u,refStates[e],compact,flowNoIcon);else spr+=AssemblerRow(
ref f,s,off,x,cy,colW,ch,u,asmStates[e],compact,flowNoIcon);}y+=rp;}}spr+=DrawBorder(ref f,off,sz,u);spr+=DrawFooter(ref f,
s,off,sz,pad,footH,u);string refTxt=refOn+(refOn==1?" refinery":" refineries"),asmTxt=asmOn+(asmOn==1?" assembler":
" assemblers");spr+=DrawHeading(ref f,s,off,sz,pad,headH,u,t.Title??(!flowAsm?"REFINERY FLOW":!flowRef?"ASSEMBLER FLOW":"ITEM FLOW"),
(!flowAsm?refTxt:!flowRef?asmTxt:refTxt+", "+asmTxt)+" working"+(pages>1?"   "+(page+1)+"/"+pages:""));lastSprites=spr;}
finally{f.Dispose();}t.PageCount=pages;t.LastDraw=clock;t.LastData=dataVer;t.LastPage=page;}int nameSig;List<string>nameBuf=new
List<string>(),shortBuf=new List<string>();Dictionary<string,int>dupCount=new Dictionary<string,int>();void ShortenNames(){
int sig=refStates.Count*31+asmStates.Count;foreach(var r in refStates)sig=sig*31+r.Name.GetHashCode();foreach(var a in
asmStates)sig=sig*31+a.Name.GetHashCode();if(sig==nameSig)return;nameSig=sig;nameBuf.Clear();foreach(var r in refStates)nameBuf.
Add(r.Name);Shorten();for(int i=0;i<refStates.Count;i++)refStates[i].Short=shortBuf[i];nameBuf.Clear();foreach(var a in
asmStates)nameBuf.Add(a.Name);Shorten();for(int i=0;i<asmStates.Count;i++)asmStates[i].Short=shortBuf[i];}void Shorten(){for(int
i=0;i<nameBuf.Count;i++){string n=StripTags(nameBuf[i]).Trim();nameBuf[i]=n.Length>0?n:nameBuf[i];}shortBuf.Clear();
dupCount.Clear();for(int i=0;i<nameBuf.Count;i++){string n=nameBuf[i];if((i>0&&nameBuf[i-1]==n)||(i+1<nameBuf.Count&&nameBuf[i+1
]==n)){int k;dupCount.TryGetValue(n,out k);dupCount[n]=++k;shortBuf.Add(n.Substring(n.LastIndexOf(' ')+1)+" "+k);continue
;}int lcp=0;if(i>0)lcp=Lcp(n,nameBuf[i-1]);if(i+1<nameBuf.Count)lcp=Math.Max(lcp,Lcp(n,nameBuf[i+1]));int sp=lcp>0&&lcp<n
.Length?n.LastIndexOf(' ',lcp-1):-1;int prev=sp>0?n.LastIndexOf(' ',sp-1):-1;shortBuf.Add(prev>=0?n.Substring(prev+1):n);
}}static int Lcp(string a,string b){int n=Math.Min(a.Length,b.Length),i=0;while(i<n&&a[i]==b[i])i++;return i;}int
FlowHeading(ref MySpriteDrawFrame f,IMyTextSurface s,Vector2 off,float x,float y,float w,float h,float u,int list,int refOn,int
asmOn){if(list==0)return Section(ref f,s,off,x,y,w,h,u,"REFINERIES",CatCol[0],refOn+" / "+refStates.Count+" working",
"MyObjectBuilder_Ore/Iron");return Section(ref f,s,off,x,y,w,h,u,"ASSEMBLERS",CatCol[2],asmOn+" / "+asmStates.Count+" working",
"MyObjectBuilder_Component/SteelPlate");}int RefineryRow(ref MySpriteDrawFrame f,IMyTextSurface s,Vector2 off,float x,float y,float w,float h,float u,RefState
r,bool compact=false,bool noIcon=false){Color sc=r.State==2?GOOD:r.State==1?WARN:BAD;string st=r.State==2?"REFINING":r.
State==1?(r.HasOre?"WAITING":"IDLE"):"OFF";string value=compact?(r.State==2?"":st):r.HasOre?ItemName(r.Ore)+"  "+st:st;return
SourceRow(ref f,s,off,x,y,w,h,u,r.HasOre&&!noIcon?SpriteId(r.Ore):null,r.Short??r.Name,value,r.HasOre?r.Fill:-1,r.State==2?GOOD:
WARN,sc,sc,true,!compact);}int AssemblerRow(ref MySpriteDrawFrame f,IMyTextSurface s,Vector2 off,float x,float y,float w,
float h,float u,AsmState a,bool compact=false,bool noIcon=false){bool dis=a.Dis&&a.State>=2;Color sc=a.State>=2?GOOD:a.State
==1?WARN:BAD;string st=dis?"DISASSEMBLING":a.State==2?"BUILDING":a.State==3?"ASSISTING":a.State==1?(a.Item!=null?"WAITING"
:"IDLE"):"OFF";string value=a.Item!=null?a.Item+(a.Count>=2?" x"+FormatAmount(a.Count):"")+(compact&&a.State==2||dis?"":
"  "+st):st;return SourceRow(ref f,s,off,x,y,w,h,u,noIcon?null:a.Sprite,a.Short??a.Name,value,a.State==2?a.Progress:-1,dis?
BAD:GOOD,sc,sc,true,!compact);}int Kpi(ref MySpriteDrawFrame f,IMyTextSurface s,Vector2 off,float x,float y,float w,float h
,float u,string label,string value,string sub,Color col){Box(ref f,off,x,y,w,h,CARD);Box(ref f,off,x,y,4f*u,h,col);float
tx=x+12f*u,tw=w-18f*u;float ls=Fit(s,label,tw,h*0.2f/LINE_PX),vs=Fit(s,value,tw,h*0.4f/LINE_PX),ss=Fit(s,sub,tw,h*0.19f/
LINE_PX);Text(ref f,off,label,tx,y+h*0.08f,ls,SUB,TextAlignment.LEFT);Text(ref f,off,value,tx,y+h*0.3f,vs,col,TextAlignment.
LEFT);Text(ref f,off,sub,tx,y+h*0.92f-LINE_PX*ss,ss,TEXT,TextAlignment.LEFT);return 5;}int Section(ref MySpriteDrawFrame f,
IMyTextSurface s,Vector2 off,float x,float y,float w,float h,float u,string label,Color cc,string note,string icon=null){float hy=y+h*
0.08f,bh=h*0.84f,ts=h*0.52f/LINE_PX;Box(ref f,off,x,hy,w,bh,new Color(cc.R*22/100,cc.G*22/100,cc.B*22/100));Box(ref f,off,x,
hy,4f*u,bh,cc);float lx=x+12f*u;int n=4;if(icon!=null){float isz=bh*0.86f;f.Add(new MySprite(SpriteType.TEXTURE,icon,off+
new Vector2(lx+isz/2f,hy+bh/2f),new Vector2(isz,isz),Color.White));lx+=isz+6f*u;n++;}Text(ref f,off,label,lx,hy+(bh-LINE_PX
*ts)/2f,ts,cc,TextAlignment.LEFT);Text(ref f,off,note,x+w-8f*u,hy+(bh-LINE_PX*ts*0.8f)/2f,ts*0.8f,SUB,TextAlignment.RIGHT
);return n;}int SourceRow(ref MySpriteDrawFrame f,IMyTextSurface s,Vector2 off,float x,float y,float w,float h,float u,
string icon,string name,string value,double barPct,Color barCol,Color strip,Color?valueCol=null,bool slim=false,bool track=
true){int n=slim?2:3;float ch=h*0.88f;if(slim)Box(ref f,off,x,y,w,ch,new Color(CARD.R+strip.R*12/100,CARD.G+strip.G*12/100,
CARD.B+strip.B*12/100));else Box(ref f,off,x,y,w,ch,CARD);if(!slim)Box(ref f,off,x,y,4f*u,ch,strip);float ic=ch*0.62f;if(
icon!=null&&(knownSprites==null||knownSprites.Contains(icon)||icon.StartsWith("Icon"))){f.Add(new MySprite(SpriteType.
TEXTURE,icon,off+new Vector2(x+12f*u+ic/2f,y+ch/2f),new Vector2(ic,ic),Color.White));n++;}float tx=x+20f*u+ic,rx=x+w-10f*u;
float ts=ch*(barPct>=0?0.34f:0.4f)/LINE_PX;float ty=barPct>=0?y+ch*0.12f:y+(ch-LINE_PX*ts)/2f;float vs=Fit(s,value,(rx-tx)*
0.5f,ts),vw=value.Length>0?TextW(s,value)*vs:0;if(vw>0){Text(ref f,off,value,rx,ty,vs,valueCol??TEXT,TextAlignment.RIGHT);n
++;}Text(ref f,off,Trim(s,name,rx-tx-vw-10f*u,ts),tx,ty,ts,NAME,TextAlignment.LEFT);if(barPct>=0){float by=y+ch*0.68f,bh=
Math.Max(2f*u,ch*0.13f),bw=rx-tx;if(track){Box(ref f,off,tx,by,bw,bh,TRACK);n++;}float fw=bw*(float)Math.Max(0,Math.Min(1,
barPct/100.0));if(fw>0.5f){Box(ref f,off,tx,by,fw,bh,barCol);n++;}}return n;}float Fit(IMyTextSurface s,string text,float maxW
,float maxScale){float w=TextW(s,text)*maxScale;return w>maxW&&w>0?maxScale*maxW/w:maxScale;}string HeadingFor(Target t){
sb.Clear();for(int c=0;c<CATS;c++)if(t.Cats[c])sb.Append(sb.Length>0?" & ":"").Append(CAT[c].ToUpper());return sb.ToString
();}void Box(ref MySpriteDrawFrame f,Vector2 off,float x,float y,float w,float h,Color c)=>f.Add(new MySprite(SpriteType.
TEXTURE,"SquareSimple",off+new Vector2(x+w/2f,y+h/2f),new Vector2(w,h),c));void Text(ref MySpriteDrawFrame f,Vector2 off,string
text,float x,float y,float scale,Color c,TextAlignment al){var sp=MySprite.CreateText(text,FONT,c,scale,al);sp.Position=off+
new Vector2(x,y);f.Add(sp);}static string[]STEP_NAMES={"Rescan","Inventory","Item names","Lists","Flow","Draw LCD"};double[
]stepAvg=new double[6],stepPeak=new double[6];int lastStep=-1;double lastPbDraw=-1e9;bool pbFlip;Color LoadCol(double
frac)=>frac<0.3?GOOD:frac<0.7?WARN:BAD;bool noPbScreen;void DrawPbScreen(){IMyTextSurface s=Me.SurfaceCount>0?Me.GetSurface(
0):null;noPbScreen=s==null;if(noPbScreen)return;s.ContentType=ContentType.SCRIPT;s.Script="";s.ScriptBackgroundColor=BG;
Vector2 sz=s.SurfaceSize,off=(s.TextureSize-sz)/2f;bool two=sz.X>sz.Y*1.3f;float u=Math.Min(sz.X/512f,sz.Y/(two?310f:520f)),pad
=12f*u;float W=sz.X-pad*2f,colW=two?(W-pad)/2f:W;double lastMs=Runtime.LastRunTimeMs;int instrLimit=Math.Min(MaxInstr(),
INSTRUCTION_LIMIT);float ls=0.5f*u,big=1.4f*u;float v=u*Math.Max(1f,Math.Min(1.5f,(sz.Y-pad*2f)/(u*(two?286f:496f))));var f=s.DrawFrame()
;try{pbFlip=!pbFlip;if(pbFlip)f.Add(new MySprite());float x=pad,y=pad+50f*v,rx=x+colW;Text(ref f,off,"RUN TIME",x,y,ls,
ACCENT,TextAlignment.LEFT);y+=20f*v;Text(ref f,off,lastMs.ToString("0.000")+" ms",x,y,big,LoadCol(lastMs/SERVER_LIMIT_MS),
TextAlignment.LEFT);Text(ref f,off,"limit "+SERVER_LIMIT_MS.ToString("0.0#"),rx,y+18f*u,ls,SUB,TextAlignment.RIGHT);y+=44f*v;Text(ref
f,off,"avg "+avgMs.ToString("0.000"),x,y,ls,SUB,TextAlignment.LEFT);Text(ref f,off,"peak "+peakMs.ToString("0.000"),rx,y,
ls,LoadCol(peakMs/SERVER_LIMIT_MS),TextAlignment.RIGHT);y+=28f*v;double frac=(double)lastInstr/instrLimit;Text(ref f,off,
"INSTRUCTIONS",x,y,ls,ACCENT,TextAlignment.LEFT);y+=20f*v;Text(ref f,off,lastInstr.ToString("N0"),x,y,big,LoadCol(frac),TextAlignment.
LEFT);Text(ref f,off,"of "+instrLimit.ToString("N0"),rx,y+18f*u,ls,SUB,TextAlignment.RIGHT);y+=44f*v;Box(ref f,off,x,y,colW,
10f*u,TRACK);if(frac>0)Box(ref f,off,x,y,Math.Max(2f*u,colW*(float)Math.Min(1,frac)),10f*u,LoadCol(frac));y+=16f*v;Text(ref
f,off,(frac*100).ToString("0.0")+"%",x,y,ls,SUB,TextAlignment.LEFT);Text(ref f,off,"peak "+peakInstr.ToString("N0"),rx,y,
ls,LoadCol((double)peakInstr/instrLimit),TextAlignment.RIGHT);y+=32f*v;if(two){x=pad+colW+pad;rx=x+colW;y=pad+50f*v;}Text(
ref f,off,"STEPS",x,y,ls,ACCENT,TextAlignment.LEFT);Text(ref f,off,"avg / peak ms",rx,y,ls,SUB,TextAlignment.RIGHT);y+=22f*
v;for(int i=0;i<STEP_NAMES.Length;i++){Text(ref f,off,STEP_NAMES[i],x,y,ls,TEXT,TextAlignment.LEFT);Text(ref f,off,
stepAvg[i].ToString("0.00")+" / "+stepPeak[i].ToString("0.00"),rx,y,ls,LoadCol(stepPeak[i]/SERVER_LIMIT_MS),TextAlignment.RIGHT
);y+=20f*v;}Box(ref f,off,x,y+3f*u,colW,Math.Max(1f,1f*u),TRACK);y+=9f*v;bool near=avgMs>SERVER_LIMIT_MS*0.8||peakInstr>
instrLimit*0.8;Text(ref f,off,"State",x,y,ls,TEXT,TextAlignment.LEFT);Text(ref f,off,cfgError!=null?"Settings error":near?
"Near limit":summing?"Counting":"Running",rx,y,ls,cfgError!=null||near?BAD:GOOD,TextAlignment.RIGHT);y+=20f*v;Text(ref f,off,
"Next count / rescan",x,y,ls,TEXT,TextAlignment.LEFT);Text(ref f,off,Math.Ceiling(Math.Max(0,SUM_SECONDS-(clock-lastSum)))+"s / "+Math.
Ceiling(Math.Max(0,RESCAN_SECONDS-(clock-lastRescan)))+"s",rx,y,ls,SUB,TextAlignment.RIGHT);float fy=sz.Y-pad-36f*u;Box(ref f,
off,pad,fy-4f*u,W,Math.Max(1f,1f*u),TRACK);string counts=targets.Count+(targets.Count==1?" LCD   ":" LCDs   ")+invBlocks.
Count+" inventories   "+totals.Count+" item types";Text(ref f,off,counts,pad,fy,Math.Min(0.45f*u,Fit(s,counts,W,0.45f*u)),SUB
,TextAlignment.LEFT);Text(ref f,off,"Run #"+ticks.ToString("N0"),pad,fy+18f*u,0.45f*u,ACCENT,TextAlignment.LEFT);
SetBorder(null);DrawBorder(ref f,off,sz,u);Box(ref f,off,pad,pad,W,40f*u,HEADER_BG);Box(ref f,off,pad,pad+40f*u,W,2f*u,ACCENT);
Text(ref f,off,"OBSIDIAN LENS",pad+12f*u,pad+(40f*u-LINE_PX*0.8f*u)/2f,0.8f*u,TEXT,TextAlignment.LEFT);Text(ref f,off,
VERSION,pad+W-12f*u,pad+(40f*u-LINE_PX*ls)/2f,ls,SUB,TextAlignment.RIGHT);}finally{f.Dispose();}}void EchoStatus(){sb.Clear();
sb.Append(SCRIPT_NAME).Append(' ').Append(VERSION).Append('\n');if(cfgError!=null)sb.Append("!! Settings not read - ").
Append(cfgError).Append('\n');sb.Append("made by Obbsession\n\n");int instrLimit=Math.Min(MaxInstr(),INSTRUCTION_LIMIT);sb.
Append("Run time: ").Append(avgMs.ToString("0.000")).Append(" ms avg, ").Append(peakMs.ToString("0.000")).Append(
" peak (limit ").Append(SERVER_LIMIT_MS.ToString("0.0#")).Append(")\n");sb.Append("Instructions: ").Append(peakInstr.ToString("N0")).
Append(" peak of ").Append(instrLimit.ToString("N0")).Append('\n');if(avgMs>SERVER_LIMIT_MS*0.8||peakInstr>instrLimit*0.8)sb.
Append("!! close to the server limit\n");sb.Append("Reading ").Append(perTick).Append(" inventories per tick\n\n");sb.Append(
"Power blocks: ").Append(powerBlocks.Count).Append("   tanks: ").Append(tanks.Count).Append('\n');sb.Append("Refineries: ").Append(
refineries.Count).Append("   assemblers: ").Append(assemblers.Count).Append('\n');sb.Append("Build & Repair: ").Append(barBlocks.
Count).Append("   safe zones: ").Append(zones.Count).Append('\n');sb.Append("Inventories: ").Append(invBlocks.Count).Append(
'\n');sb.Append("Item types: ").Append(totals.Count).Append(summing?" (counting...)":"").Append('\n');sb.Append("LCDs: ").
Append(targets.Count).Append("   last frame ").Append(lastSprites).Append(" sprites\n");if(noPbScreen)sb.Append(
"PB screen: this block has no screen\n");if(noCounter)sb.Append("Instructions: not given by this server, estimating\n");if(targets.Count==0)sb.Append("\nAdd ["
).Append(TAG).Append("] to an LCD's name, e.g. [").Append(TAG).Append("] Ingots\n");sb.Append(
"\nSettings: this PB's Custom Data\n");if(cfgUnknown.Length>0)sb.Append("!! Not used: ").Append(cfgUnknown).Append("\n   (category lines go under [").Append(
CAT_SEC).Append("])\n");if(CATS==BASE_CATS&&catSkipped.Length==0)sb.Append("Your categories: none yet\n");else{sb.Append(
"Your categories:");for(int c=BASE_CATS;c<CATS;c++)sb.Append("\n  ").Append(CAT[c]).Append(" - ").Append(lists[c].Count).Append(lists[c].
Count==1?" item type":" item types");if(catSkipped.Length>0)sb.Append("\n  skipped: ").Append(catSkipped);sb.Append('\n');}
int tagged=0;foreach(var t in targets)if(!t.All&&!t.Live)for(int c=BASE_CATS;c<CATS;c++)if(t.Cats[c]){tagged++;break;}if(
CATS>BASE_CATS&&tagged==0)sb.Append("  (no LCD shows them yet - name one [").Append(TAG).Append("] ").Append(CAT[BASE_CATS])
.Append(")\n");foreach(var v in views)sb.Append("Cargo \"").Append(v.Key).Append("\": ").Append(v.Blocks).Append(v.Blocks
==1?" inventory\n":" inventories\n");foreach(var t in targets)if(t.Bad!=null)sb.Append("\n").Append(t.Block.CustomName).
Append(":\n  ignored words: ").Append(t.Bad).Append('\n');Echo(sb.ToString());}
