// CONFIGURATION
string NAME = "SMGRad Regional Defense System R1", VERSION = "6.0", TITLE = "SMG RADAR";
string TAG  = "[SMGRad]";
string ANT_TAG = "";
string LASER_TAG = "";
int MAX_LASERS = 3;
bool   SAME_CONSTRUCT_ONLY = true;
int    MAX_CAMERAS = 20;
bool   RECALL_SETTINGS = true;
bool   AUTO_START      = true;
bool   TURN_ON_BLOCKS  = true;
string KEY_RADAR = "RadarScreen=";
string KEY_VIEW  = "RadarView=";
string KEY_COMBO = "RadarCombo=";
string KEY_DRONES = "DronesScreen=";
double MAX_RANGE  = 4000;
double RANGE_STEP = 500;
double RANGE_MIN  = 500;
double RANGE_MAX  = 20000;
double[] RANGE_CYCLE = { 2000, 3000, 4000, 6000 };
double MAX_RAYS_PER_SECOND = 30;
int    MAX_RAYS_PER_RUN    = 5;
double CONE_MARGIN_DEG     = 0.25;
bool   PATROL          = true;
bool   RECALL          = false;
string PATTERN         = "ORBIT";
double ORBIT_STEP      = 2000;
double ORBIT_MAX       = 10000;
double PATROL_ALTITUDE = 300;
double PATROL_SPEED    = 30;
bool   PATROL_SPACING  = true;
double ORDER_SECONDS   = 5;
string COMMS           = "ON";
string MISSION = "RECON";
double BROWSE_SECONDS = 4;
double BOOT_SECONDS = 10;
string gs_Browse = "";
double gd_BrowseT;
double BASE_RANGE      = 10000;
string[] g_Comms = { "ON", "PRS", "FRS" };
string[] g_Missions = { "RECON", "SENTRY", "RECALL_HOME", "FREEZE", "HIDE", "GUARD" };
long gl_GuardSrc;
int gi_Seq;
double QUIET_RANGE     = 200;
double RESCAN_SECONDS  = 10;
double KEEPALIVE_SECONDS = 300;
double DRONE_LOST_SECONDS = 60;
bool   SHOW_PATROL     = true;
double DRONE_HIT_SECONDS = 3;
string DRONE_LIST_TAG  = "[SMGRad Drones]";
int    MAX_CONTACTS           = 20;
double TRACK_REFRESH          = 1;
double TRACK_RANGE            = 10000;
bool   FRIENDS                = true;
double SCAN_RANGE             = 1000;
double SCAN_SECONDS           = 1;
double FEED_SECONDS           = 1;
double SHIP_ALTITUDE          = 1500;
double SHADOW_RANGE           = 10000;
double CONTACT_EXPIRE_SECONDS = 300;
double LIVE_SECONDS           = 3;
bool   IGNORE_OWN_GRID        = true;
double DOCKED_MARGIN          = 3;
double SEARCHLIGHT_PARK_SECONDS = 3;
string HITS_TAG            = "[SMGRad Hits]";
string KEY_HITS            = "HitsScreen=";
string HITS_FONT_KEY       = "SRadarHitsFont=";
bool   HITS_NAMES          = true;
double TOWARDS_US_DISTANCE = 200;
float  HITS_FONT_SIZE      = 0.9f;
float  HITS_PADDING        = 6f;
float  HITS_MIN_FONT_SIZE  = 0.5f;
Color  VMG_CLOSING_COLOR   = new Color( 60, 220, 60 );
Color  VMG_OPENING_COLOR   = new Color( 255, 60, 60 );
string ALERT_CLOSE_TAG      = "[SMGRad Close Alert]";
string ALERT_CONTACT_TAG    = "[SMGRad Contact Alert]";
double ALERT_CLOSE_DISTANCE = 300;
string ALERT_WHO            = "HOSTILE";
double ALERT_HOLD_SECONDS   = 15;
int    ALERT_BEEPS          = 3;
double ALERT_BEEP_SECONDS   = 0.5;
string KEY_SEG      = "SRadarSegment=";
int    SEGMENT_COLS = 2;
int    SEGMENT_ROWS = 2;
string NODE_KEY     = "SMGRAD";
string NODE_CHANNEL = "SRADAR_PICKET";
double NODE_TIMEOUT = 10;
double NODE_RECENT_SECONDS = 120;
double NODE_EXPIRE_SECONDS = 1800;
double NODE_LOW_BATTERY    = 20;
double NODE_CHECK_SECONDS  = 5;
Color  NODE_OK_COLOR    = new Color( 124, 245, 210 );
Color  NODE_ALERT_COLOR = new Color( 255, 60, 50 );
Color  NODE_OFF_COLOR   = new Color( 150, 150, 150 );
int    INFO_MODE     = 0;
bool   VIEW_DETAILED { get { return INFO_MODE == 1; } }
string[] g_Info = { "NORMAL", "DETAILED", "CLEAN", "DRONES", "CONTACTS", "QUIET", "HEIGHTS" };
int    VIEW_MODE     = 2;
bool   ZOOM_AUTO     = false;
double[] ZOOM_STEPS  = { 250, 500, 750, 1000, 1500, 2000, 2500, 3000, 4000, 5000, 6000, 8000, 10000, 12000, 15000, 20000,
						 25000, 30000, 40000, 50000 };
float  GRID_OPACITY  = 0.5f;
float  SPHERE_OPACITY = 0.2f;
float  EDGE_OPACITY  = 0.3f;
float  LABEL_OPACITY = 0.5f;
float  NAME_OPACITY  = 0.35f;
bool   SHOW_COMPASS  = true;
double VIEW_AZ_DEG   = 0;
double VIEW_ELEV_DEG = 28;
int    DRAW_EVERY    = 2;
bool   SHOW_TURRET_RANGES = true;
bool   SHOW_PATHS     = true;
bool   SHOW_GROUND    = true;
double TRAIL_SECONDS  = 2;
int    TRAIL_POINTS   = 8;
double COURSE_SECONDS = 30;
float  DIM_FACTOR     = 0.45f;
int    MAX_PATH_DOTS  = 40;
Color  TURRET_COLOR  = new Color( 150, 110, 40 );
Color  FG = new Color( 70, 230, 255 ), MID = new Color( 36, 150, 180 ), DIM = new Color( 16, 72, 90 );
Color  HOSTILE_COLOR = new Color( 255, 70, 60 ), FRIEND_COLOR = new Color( 90, 170, 255 ), NEUTRAL_COLOR = new Color( 235, 235, 235 );
Color  FAULT_COLOR = new Color( 255, 80, 60 );
class Contact {
	public long Id;
	public int Num, Miss;
	public Vector3D Pos, Vel;
	public double Seen, Ping, Radius, Dist, Bearing, Height, Vmg, TurretSeen = -1e9;
	public bool Node, Manual;
	public long PicketSrc;
	public double BasePing = -1e9;
	public bool Hostile, Friend, Towards, Client, Large;
	public string Name = "";
	public BoundingBoxD Box;
	public List<Vector3D> Trail = new List<Vector3D>();
	public double TrailT = -1e9;
}

class Display {
	public IMyTerminalBlock Block;
	public IMyTextSurface Sur;
	public int Mode;
	public int Seg;
	public bool Wide, Big, Combo = true;
	public Vector2 Size, Off, C;
	public float Rad, Lh, Ts, Lw, CharW, ListX, Hdr, Font;
	public Vector3D V, F, R, U;
	public double K, Bx, By, StaticRange = -1, StaticView = -1e9;
	public int View = -1;
	public bool StaticInfo, StaticPatrol;
	public int StaticOrbits;
	public List<MySprite> Static = new List<MySprite>();
}

List<IMyCameraBlock> g_Cams = new List<IMyCameraBlock>();
List<IMySearchlight> g_Lights = new List<IMySearchlight>();
List<IMyTerminalBlock> g_Turrets = new List<IMyTerminalBlock>();
List<IMyShipConnector> g_Docks = new List<IMyShipConnector>();
List<IMyTerminalBlock> g_Lists = new List<IMyTerminalBlock>();
List<IMyTextSurface> g_ListS = new List<IMyTextSurface>();
IMyRadioAntenna g_Ant;
int gi_TurretTargets, gi_HandOffs, gi_Dots;
bool gb_NorthSet;
Vector3D g_NorthRef = new Vector3D( 0, 1, 0 );
double gd_DispRange = 5000, gd_ZoomManual;
double gd_TurretSig = double.NaN;
class Link {
	public long Src;
	public IMyLaserAntenna L;
	public double Asked, OrbT = -1e9, TellT = -1e9, Far, LostT, LaserT = -1e9;
	public string Say;
	public bool Tell;
}

class Node {
	public string Ver = "-";
	public long Source, Grid;
	public bool Quiet;
	public int Fails;
	public bool CanDock;
	public IMyShipConnector Dock;
	public string Name = "";
	public Vector3D Pos;
	public float Range;
	public int Turrets, Targets, Status;
	public double Heard;
	public bool Online;
	public Vector3D Vel;
	public int Battery = -1;
	public List<Vector3D> Trail = new List<Vector3D>();
	public double TrailT = -1e9;
	public int Drone = -1;
	public double Agl = -1, Ordered = -1e9, Told = -1e9;
	public string Key;
	public double Speed;
	public int Orbit = -1;
	public string Assigned;
	public int Hp = -1;
	public string Text = "";
	public double HitUntil;
}

List<Node> g_Pickets = new List<Node>(), g_Drones = new List<Node>();
IMyBroadcastListener g_PicketListener, g_LinkListener;
List<Link> g_Links = new List<Link>();
List<IMyLaserAntenna> g_Lasers;
double gd_FeedT;
List<Contact> g_LightTargets = new List<Contact>();
List<double> g_LightIdle = new List<double>();
List<double> g_CamCos = new List<double>();
List<IMyTerminalBlock> g_ContactAlerts = new List<IMyTerminalBlock>();
IMyShipController g_Ctrl;
HashSet<long> g_OwnGrids = new HashSet<long>();
List<IMyCubeGrid> g_OwnGridList = new List<IMyCubeGrid>();
List<Display> g_Displays = new List<Display>();
List<Contact> g_Contacts = new List<Contact>();
List<MySprite> g_Dyn = new List<MySprite>();
class Alert {
	public IMyTerminalBlock Block;
	public double Dist;
	public bool Armed = true;
	public int Beeps;
	public double NextBeep;
}

List<Alert> g_CloseAlerts = new List<Alert>();
bool gb_Proximity, gb_Beeping, gb_NewPending;
double gd_ProxDist;
List<string> g_HitText = new List<string>(), g_HitShort = new List<string>(), g_HitVmg = new List<string>();
List<Color> g_HitCol = new List<Color>(), g_HitVmgCol = new List<Color>();
const int VMG_COL = 30, VMG_COL_SHORT = 18;
List<string> gs_Faults = new List<string>(), gs_Warnings = new List<string>(), gs_ScreenWarn = new List<string>();
StringBuilder g_Sb = new StringBuilder();
Vector3D g_Up = Vector3D.Up, g_Fwd = Vector3D.Forward, g_Right = Vector3D.Right, g_Origin;
bool gb_Running, gb_Gravity;
double gd_Now, gd_Budget, gd_Rate, gd_RateT, gd_AvgMs;
bool gb_ZoomNodes;
int gi_NextNum = 1, gi_Run, gi_Spin, gi_ExtraCams, gi_Rays, gi_RayOwn, gi_RateN, gi_Hunt, gi_PeakInstr, gi_Orders;
int gi_Working, gi_CamUp, gi_CamSide, gi_CamDown, gi_Orbits;
string gs_LightText = "", gs_ArgErr = "", gs_LastOwn = "", gs_FaultShort = "";
public Program(){
gb_Running=AUTO_START;
if(RECALL_SETTINGS){readStorage();}
setMission();
clampSettings();
updateZoom();
setColors();
setupPbScreen();
findBlocks();
if(g_Ant!=null&&COMMS=="ON"){g_Ant.Radius=Math.Min((float)BASE_RANGE+100,antMax());}
checkHealth();
g_PicketListener=IGC.RegisterBroadcastListener(NODE_CHANNEL+":"+NODE_KEY);
g_LinkListener=IGC.RegisterBroadcastListener(NODE_CHANNEL+"_LINK:"+NODE_KEY);
Runtime.UpdateFrequency=UpdateFrequency.Update10;
}
public void Save(){
Storage=string.Join("|","SRAD3",MAX_RANGE.ToString(),gb_Running?"1":"0",VIEW_AZ_DEG.ToString(),INFO_MODE.ToString(),
VIEW_MODE.ToString(),ZOOM_AUTO?"1":"0",gd_ZoomManual.ToString(),gb_NorthSet?"1":"0",g_NorthRef.X.ToString(),
g_NorthRef.Y.ToString(),g_NorthRef.Z.ToString(),SHOW_PATHS?"1":"0",SHOW_GROUND?"1":"0",gb_ZoomNodes?"1":"0",
PATROL?"1":"0",PATTERN,gi_Seq.ToString(),RECALL?"1":"0",COMMS,MISSION,FRIENDS?"1":"0");
}
private void readStorage(){
string[]d=Storage.Split('|');
if(d.Length<16||d[0]!="SRAD3"){return;}
double v,nx,ny,nz;
int n;
if(double.TryParse(d[1],out v)){MAX_RANGE=v;}
gb_Running=d[2]=="1";
if(double.TryParse(d[3],out v)){VIEW_AZ_DEG=v;}
if(int.TryParse(d[4],out n)&&n>=0&&n<g_Info.Length){INFO_MODE=n;}
if(int.TryParse(d[5],out n)&&n>=0&&n<=2){VIEW_MODE=n;}
ZOOM_AUTO=d[6]=="1";
if(double.TryParse(d[7],out v)&&v>=0){gd_ZoomManual=v;}
if(double.TryParse(d[9],out nx)&&double.TryParse(d[10],out ny)&&double.TryParse(d[11],out nz)){
gb_NorthSet=d[8]=="1";
g_NorthRef=new Vector3D(nx,ny,nz);
}
SHOW_PATHS=d[12]=="1";
SHOW_GROUND=d[13]=="1";
gb_ZoomNodes=d[14]=="1";
PATROL=d[15]=="1";
if(d.Length>16){PATTERN=d[16];}
if(d.Length>17){int.TryParse(d[17],out gi_Seq);}
if(d.Length>19&&Array.IndexOf(g_Comms,d[19])>=0){COMMS=d[19];}
if(d.Length>20&&Array.IndexOf(g_Missions,d[20])>=0){MISSION=d[20];}
RECALL=d.Length>18&&d[18]=="1";
if(RECALL){
MISSION="RECALL_HOME";
}else if(!PATROL&&Array.IndexOf(g_Missions,MISSION)<2){
MISSION="FREEZE";
}
if(d.Length>21){FRIENDS=d[21]=="1";}
}
private bool frs(){
return COMMS=="FRS"||MISSION=="HIDE"||MISSION=="GUARD";
}
private void setMission(){
PATROL=MISSION=="RECON"||MISSION=="SENTRY"||MISSION=="GUARD";
RECALL=MISSION=="RECALL_HOME";
}
private string seq(){
return gi_Seq+(MISSION=="GUARD"?"G":"");
}
private Color missionColor(string m){
return m=="GUARD"?new Color(255,160,40):m=="SENTRY"?new Color(255,230,60):m=="RECALL_HOME"?new Color(60,255,90):m=="FREEZE"?new Color(230,230,230):m=="HIDE"?new Color(190,120,255):m=="LAND_HERE"?new Color(60,230,200):new Color(90,170,255);
}
private int browseLeft(){
return(int)Math.Ceiling(BROWSE_SECONDS-(gd_Now-gd_BrowseT));
}
private void newMission(string m,Link to){
Link was=g_Links.Find(q=>q.Src==gl_GuardSrc);
if(was!=null&&was!=to){was.Say="GUARDOFF\n1";}
gl_GuardSrc=to!=null?to.Src:0;
MISSION=m;
gi_Seq++;
setMission();
for(int i=0;i<g_Pickets.Count;i++){g_Pickets[i].Ordered= -1e9;}
}
private void clampSettings(){
RANGE_MIN=Math.Max(100,RANGE_MIN);
RANGE_MAX=Math.Max(RANGE_MIN,RANGE_MAX);
MAX_RANGE=Math.Max(RANGE_MIN,Math.Min(RANGE_MAX,MAX_RANGE));
ORBIT_STEP=Math.Max(200,ORBIT_STEP);
ORBIT_MAX=Math.Max(ORBIT_STEP,ORBIT_MAX);
PATROL_ALTITUDE=Math.Max(20,PATROL_ALTITUDE);
PATROL_SPEED=Math.Max(1,Math.Min(100,PATROL_SPEED));
VIEW_AZ_DEG=(VIEW_AZ_DEG%360+360)%360;
VIEW_ELEV_DEG=Math.Max(5,Math.Min(80,VIEW_ELEV_DEG));
}
public void Main(string arg,UpdateType src){
if(arg.Trim().Length>0){
gs_ArgErr="";
string[]parts=arg.Split(',');
for(int i=0;i<parts.Length;i++){parseCommand(parts[i].Trim().ToUpper());}
clampSettings();
updateZoom();
}
if((src&UpdateType.Update10)!=0){tick();}
if(gi_Run%60==0){gi_PeakInstr=0;}
gi_PeakInstr=Math.Max(gi_PeakInstr,Runtime.CurrentInstructionCount);
gd_AvgMs=gd_AvgMs*0.95+Runtime.LastRunTimeMs*0.05;
string text=buildEcho();
Echo(text+gs_DroneLine);
if(gi_Run%6==0){Me.GetSurface(0).WriteText(text);}
}
Color gc_Fg,gc_Mid,gc_Dim;
private void setColors(){
gc_Fg=FG;
gc_Mid=MID;
gc_Dim=DIM;
}
private void tick(){
setColors();
double dt=Runtime.TimeSinceLastRun.TotalSeconds;
if(dt<=0||dt>2){dt=1.0/6;}
gd_Now+=dt;
gi_Run++;
if(gs_Browse.Length>0&&gd_Now-gd_BrowseT>=BROWSE_SECONDS){
string pick=gs_Browse;
gs_Browse="";
if(pick!=MISSION){
gs_ArgErr="";
parseCommand("MISSION:"+pick);
}
}
if(RESCAN_SECONDS>0&&gi_Run%(int)Math.Max(6,RESCAN_SECONDS*6)==1&&blockSig()!=gl_Sig){findBlocks();}
if(gi_Run%6==0){checkHealth();}
updateBasis();
gd_Budget=Math.Min(Math.Max(1,MAX_RAYS_PER_RUN),gd_Budget+MAX_RAYS_PER_SECOND*dt);
if(gb_Running){
readTurrets();
readPickets();
orderDrones();
}
sortContacts();
if(gi_Run%6==0){updateZoom();}
bool built=false;
for(int i=0;i<g_Displays.Count&& !built;i++){
if(stale(g_Displays[i])&& !g_Displays[i].Block.Closed){
buildStatic(g_Displays[i]);
built=true;
}
}
if(gb_Running&&gi_Working>0&& !built){
track();
scan();
}
if(gi_Run%2==0){aimLights();}
checkAlerts();
runBeeps();
g_Contacts.RemoveAll(c=>gd_Now-c.Seen>CONTACT_EXPIRE_SECONDS);
if(gd_Now-gd_RateT>=3){
double r=gi_RateN/(gd_Now-gd_RateT);
gd_Rate=gd_Rate==0?r:gd_Rate*0.5+r*0.5;
gi_RateN=0;
gd_RateT=gd_Now;
}
if(gi_Run%Math.Max(1,DRAW_EVERY)==0){draw();}
if(gi_Run%6==3){droneList();}
}
private void findBlocks(){
g_Cams.Clear();
g_CamCos.Clear();
g_ContactAlerts.Clear();
g_Docks.Clear();
g_Ant=null;
g_Lights.Clear();
g_Turrets.Clear();
g_LightIdle.Clear();
g_Ctrl=null;
gi_ExtraCams=0;
g_OwnGrids.Clear();
g_OwnGridList.Clear();
var found=new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(found,b=>{
if(g_OwnGrids.Add(b.CubeGrid.EntityId)){g_OwnGridList.Add(b.CubeGrid);}
return tagged(b)&&(!SAME_CONSTRUCT_ONLY||b.IsSameConstructAs(Me))||b is IMyShipConnector&&b.IsSameConstructAs(Me);
});
var screens=new List<IMyTerminalBlock>();
var alerts=new List<Alert>();
gs_ScreenWarn.Clear();
for(int i=0;i<found.Count;i++){
IMyTerminalBlock b=found[i];
if(has(b,ALERT_CLOSE_TAG)&&alertBlock(b,ALERT_CLOSE_TAG)){addAlert(alerts,b);}
if(has(b,ALERT_CONTACT_TAG)&&alertBlock(b,ALERT_CONTACT_TAG)){g_ContactAlerts.Add(b);}
if(b!=Me&&(b is IMyTextPanel||b is IMyTextSurfaceProvider)&&(has(b,TAG)||has(b,HITS_TAG)||has(b,DRONE_LIST_TAG))){screens.Add(b);}
IMyShipConnector dock=b as IMyShipConnector;
if(dock!=null&&b.IsSameConstructAs(Me)&& !dock.ThrowOut){g_Docks.Add(dock);}
if(!has(b,TAG)){continue;}
if(b is IMyCameraBlock){
addCam((IMyCameraBlock)b);
}else if(b is IMySearchlight){
IMySearchlight l=(IMySearchlight)b;
g_Lights.Add(l);
g_LightIdle.Add(gd_Now);
l.EnableIdleMovement=false;
l.TargetEnemy=l.TargetLockEnemy=l.TargetNeutrals=l.TargetFriends=false;
l.TargetSmallShips=l.TargetLargeShips=l.TargetStations=l.TargetCharacters=l.TargetMeteors=l.TargetRockets=false;
}else if(b is IMyLargeTurretBase||b is IMyTurretControlBlock){
g_Turrets.Add(b);
}
if(b is IMyRemoteControl&& !(g_Ctrl is IMyRemoteControl)){
g_Ctrl=(IMyShipController)b;
}else if(b is IMyShipController&&g_Ctrl==null){
g_Ctrl=(IMyShipController)b;
}
}
rotorCams();
var ra=claim<IMyRadioAntenna>(ANT_TAG,1);
g_Ant=ra.Count>0?ra[0]:null;
g_Lasers=claim<IMyLaserAntenna>(LASER_TAG,MAX_LASERS);
foreach(var a in g_Lasers){a.Range=a.GetProperty("Range").AsFloat().GetMaximum(a);}
g_CloseAlerts=alerts;
setupDisplays(screens);
gl_Sig=blockSig();
}
long gl_Sig;
List<IMyTerminalBlock>g_NoBlocks=new List<IMyTerminalBlock>();
private long blockSig(){
long sig=0;
GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(g_NoBlocks,b=>{
if(!g_OwnGrids.Contains(b.CubeGrid.EntityId)){sig+=b.CubeGrid.EntityId;}
if(tagged(b)){
sig+=b.EntityId^((long)b.CustomName.GetHashCode()<<24)^b.CustomData.GetHashCode();
}else if((b is IMyShipConnector||b is IMyRadioAntenna||b is IMyLaserAntenna||b is IMyCameraBlock)&&b.IsSameConstructAs(Me)){
sig+=b.EntityId;
}
return false;
});
return sig;
}
private bool tagged(IMyTerminalBlock b){
return has(b,TAG)||has(b,HITS_TAG)||has(b,DRONE_LIST_TAG)||has(b,ALERT_CLOSE_TAG)||has(b,ALERT_CONTACT_TAG);
}
private int rank(IMyTerminalBlock b){
return(b.IsWorking?4:0)+(b.CustomData.Contains("Claimed by SMGRad")?2:0)+(b.CubeGrid==Me.CubeGrid?1:0);
}
private List<T>claim<T>(string tag,int max)where T:class,IMyTerminalBlock{
var l=new List<T>();
GridTerminalSystem.GetBlocksOfType(l,b=>b.IsSameConstructAs(Me)&&(tag==""||has(b,tag)));
l.Sort((a,b)=>rank(b)-rank(a));
if(l.Count>max){l.RemoveRange(max,l.Count-max);}
foreach(T b in l){
if(!b.CustomData.Contains("Claimed by SMGRad")){addData(b,"//Claimed by SMGRad");}
}
return l;
}
private void addCam(IMyCameraBlock cam){
if(g_Cams.Contains(cam)){return;}
if(g_Cams.Count<MAX_CAMERAS){
g_Cams.Add(cam);
g_CamCos.Add(Math.Cos((Math.Min(cam.RaycastConeLimit,45f)-CONE_MARGIN_DEG)*Math.PI/180));
cam.EnableRaycast=true;
}else{
gi_ExtraCams++;
}
}
private void rotorCams(){
var m=new List<IMyMechanicalConnectionBlock>();
var c=new List<IMyCameraBlock>();
var g=new HashSet<long>();
GridTerminalSystem.GetBlocksOfType(m,b=>b.IsSameConstructAs(Me)&&b.TopGrid!=null);
int n;
do{
n=g.Count;
foreach(var b in m){
if(has(b,TAG)||g.Contains(b.CubeGrid.EntityId)){g.Add(b.TopGrid.EntityId);}
}
}while(g.Count>n);
GridTerminalSystem.GetBlocksOfType(c,b=>g.Contains(b.CubeGrid.EntityId));
c.ForEach(addCam);
}
private bool has(IMyTerminalBlock b,string tag){
return b.CustomName.IndexOf(tag,StringComparison.OrdinalIgnoreCase)>=0;
}
private void checkHealth(){
if(g_Cams.Exists(c=>c.Closed)||g_Lights.Exists(l=>l.Closed)||g_Ctrl!=null&&g_Ctrl.Closed||g_Displays.Exists(d=>d.Block.Closed)
||g_CloseAlerts.Exists(a=>a.Block.Closed)||g_ContactAlerts.Exists(a=>a.Closed)
||g_Turrets.Exists(a=>a.Closed)||g_Docks.Exists(a=>a.Closed)){
findBlocks();
}
gs_Faults.Clear();
gs_Warnings.Clear();
gs_FaultShort="";
gi_Working=gi_CamUp=gi_CamSide=gi_CamDown=0;
for(int i=0;i<g_Cams.Count;i++){
IMyCameraBlock cam=g_Cams[i];
if(TURN_ON_BLOCKS&&cam.IsFunctional&& !cam.Enabled){cam.Enabled=true;}
if(!cam.EnableRaycast){cam.EnableRaycast=true;}
if(!cam.IsWorking){continue;}
gi_Working++;
double dz=Vector3D.Dot(cam.WorldMatrix.Forward,g_Up);
if(dz>0.7){
gi_CamUp++;
}else if(dz< -0.7){
gi_CamDown++;
}else{
gi_CamSide++;
}
}
if(g_Cams.Count==0){
addFault("No cameras (add "+TAG+" to a rotor or to cameras)","NO CAMERAS");
}else if(gi_Working==0){
addFault("No working cameras (power or damage)","CAMS OFFLINE");
}else if(gi_CamSide<4||gi_CamUp==0){
gs_Warnings.Add("Cameras: "+gi_CamSide+" sideways, "+gi_CamUp+" up (want 4 and 1)");
}
if(g_Displays.Count==0){addFault("No screen (add "+TAG+" to an LCD's name, then run RESET)","NO SCREEN");}
if(g_Ant==null||g_Ant.Closed){gs_Warnings.Add("Missing: radio antenna");}
if(gi_ExtraCams>0){gs_Warnings.Add(gi_ExtraCams+" cameras over MAX_CAMERAS ignored");}
if(gi_Rays>2000){
gi_Rays/=2;
gi_RayOwn/=2;
}
if(gi_Rays>50&&gi_RayOwn*10>gi_Rays){addFault("Own ship / base blocks the cameras ("+gs_LastOwn+")","VIEW BLOCKED");}
gs_Warnings.AddRange(gs_ScreenWarn);
g_Pickets.RemoveAll(p=>gd_Now-p.Heard>NODE_EXPIRE_SECONDS&&p.Drone!=6&& !(frs()&&p.Drone>=0));
for(int i=0;i<g_Pickets.Count;i++){
Node p=g_Pickets[i];
double off=gd_Now-p.Heard;
bool online=off<=NODE_TIMEOUT;
if(p.Online&& !online){handOff(p.Source);}
p.Online=online;
if(off>NODE_TIMEOUT&&frs()&&p.Drone>=0){
}else if(off>NODE_TIMEOUT){
gs_Warnings.Add((p.Drone==6?"Drone '"+p.Name+"' landed, low battery (quiet) for ":"Node '"+p.Name+"' offline for ")+fmtAge(off));
}else if(gd_Now<p.HitUntil){
gs_Warnings.Add("Drone '"+p.Name+"' under attack, HP "+p.Hp+"%");
}else if(p.Status>0&&p.Hp<0){
gs_Warnings.Add("Node '"+p.Name+"' "+(p.Status==2?"under attack":"damaged"));
}
if(off<=NODE_TIMEOUT&&p.Battery>=0&&p.Battery<NODE_LOW_BATTERY){gs_Warnings.Add("Node '"+p.Name+"' battery "+p.Battery+"%");}
if(online&&p.Drone==10){gs_Warnings.Add("Drone '"+p.Name+"' critical damage, stopped, HP "+p.Hp+"%");}
if(online&&p.Drone==3){gs_Warnings.Add("Drone '"+p.Name+"' can't fly (no working remote control)");}
}
turretSig();
}
private void aimLights(){
gs_LightText="";
if(g_Lights.Count==0){return;}
g_LightTargets.Clear();
g_LightTargets.AddRange(g_Contacts);
for(int i=0;i<g_Lights.Count;i++){
IMySearchlight l=g_Lights[i];
if(l.Closed|| !l.IsFunctional){continue;}
if(l.EnableIdleMovement){l.EnableIdleMovement=false;}
if(g_LightTargets.Count==0){
if(g_LightIdle[i]<0){g_LightIdle[i]=gd_Now;}
if(!l.Enabled){continue;}
l.SetManualAzimuthAndElevation(0f,-(float)(Math.PI/2));
if(gd_Now-g_LightIdle[i]>=SEARCHLIGHT_PARK_SECONDS){l.Enabled=false;}
continue;
}
g_LightIdle[i]= -1;
if(!l.Enabled){l.Enabled=true;}
Contact c=g_LightTargets[i%g_LightTargets.Count];
Vector3D dir=predict(c)-l.GetPosition();
if(dir.LengthSquared()<1){continue;}
Vector3D local=Vector3D.TransformNormal(dir,MatrixD.Transpose(l.WorldMatrix));
double az,el;
Vector3D.GetAzimuthAndElevation(Vector3D.Normalize(local),out az,out el);
l.SetManualAzimuthAndElevation((float)az,(float)el);
gs_LightText+=(gs_LightText.Length>0?", ":"")+"#"+c.Num;
}
}
private void readTurrets(){
gi_TurretTargets=0;
for(int i=0;i<g_Turrets.Count;i++){
IMyTerminalBlock b=g_Turrets[i];
if(b.Closed|| !b.IsWorking){continue;}
IMyLargeTurretBase lt=b as IMyLargeTurretBase;
IMyTurretControlBlock tc=b as IMyTurretControlBlock;
if(lt!=null? !lt.HasTarget:tc==null|| !tc.HasTarget){continue;}
MyDetectedEntityInfo info=lt!=null?lt.GetTargetedEntity():tc.GetTargetedEntity();
if(info.IsEmpty()||isOwn(info)){continue;}
var ty=info.Type;
if(ty!=MyDetectedEntityType.LargeGrid&&ty!=MyDetectedEntityType.SmallGrid&&ty!=MyDetectedEntityType.CharacterHuman
&&ty!=MyDetectedEntityType.CharacterOther){continue;}
Contact c=updateContact(info);
if(c==null){continue;}
c.TurretSeen=gd_Now;
c.Ping=gd_Now;
c.Node=false;
gi_TurretTargets++;
}
}
private bool turretFed(Contact c){
return gd_Now-c.TurretSeen<LIVE_SECONDS;
}
private float turretRange(IMyTerminalBlock b){
IMyLargeTurretBase lt=b as IMyLargeTurretBase;
IMyTurretControlBlock tc=b as IMyTurretControlBlock;
return lt!=null?lt.Range:tc!=null?tc.Range:0;
}
private void turretSig(){
double sig=g_Turrets.Count;
for(int i=0;i<g_Turrets.Count;i++){
IMyTerminalBlock b=g_Turrets[i];
if(b.Closed|| !b.IsFunctional){continue;}
Vector3D p=toLocal(b.GetPosition());
sig+=(i+1)*(Math.Round(p.X/20)*7+Math.Round(p.Y/20)*13+Math.Round(turretRange(b))*3+1);
}
if(sig==gd_TurretSig){return;}
gd_TurretSig=sig;
for(int i=0;i<g_Displays.Count;i++){g_Displays[i].StaticRange= -1;}
}
private void turretRings(Display d){
if(!SHOW_TURRET_RANGES){return;}
for(int i=0;i<g_Turrets.Count;i++){
IMyTerminalBlock b=g_Turrets[i];
float rng=b.Closed|| !b.IsFunctional?0:turretRange(b);
if(rng>0){rangeRing(d,d.Static,toLocal(b.GetPosition()),rng,TURRET_COLOR,VIEW_DETAILED?fmtDist(rng):null,null);}
}
}
private void picketMarks(Display d){
bool blink=(int)(gd_Now*2)%2==0;
for(int i=0;i<g_Pickets.Count&&INFO_MODE!=4;i++){
Node p=g_Pickets[i];
double off=gd_Now-p.Heard;
bool online=off<=NODE_TIMEOUT,alert=online?(p.Drone==10||p.Drone==11||(p.Hp>=0?gd_Now<p.HitUntil:p.Status>0)):off<=NODE_RECENT_SECONDS&&p.Drone!=6&& !(frs()&&p.Drone>=0);
Color col=alert?(blink?NODE_ALERT_COLOR:shade(NODE_ALERT_COLOR,0.3f)):online?NODE_OK_COLOR:NODE_OFF_COLOR;
string note= !VIEW_DETAILED?null: !online?(p.Drone==6?"LOW BATT ":"OFFLINE ")+fmtAge(off):p.Status==2?"UNDER ATTACK":p.Status==1?"DAMAGED":null;
if(VIEW_DETAILED&&online&&p.Drone>=0){note=(note==null?"":note+" ")+droneState(p);}
if(VIEW_DETAILED&&online&&p.Battery>=0){note=(note==null?"":note+" ")+"BAT "+p.Battery+"%";}
if(VIEW_DETAILED&&online&&p.Hp>=0){note+=" HP "+p.Hp+"%";}
if(VIEW_DETAILED&&online){note=(note==null?"":note+" ")+"VER "+p.Ver;}
Vector3D at=picketPos(p);
if(SHOW_PATHS&&p.Trail.Count>0){
Color tc=shade(col,0.6f);
float sp=d.Lw*5,s=Math.Max(2f,d.Lw*2.2f);
gi_Dots=Math.Max(1,MAX_PATH_DOTS);
for(int k=1;k<p.Trail.Count;k++){dotted(scr(d,toLocal(p.Trail[k-1])),scr(d,toLocal(p.Trail[k])),sp,s,tc);}
dotted(scr(d,toLocal(p.Trail[p.Trail.Count-1])),scr(d,toLocal(at)),sp,s,tc);
}
rangeRing(d,g_Dyn,toLocal(at),p.Range,col,INFO_MODE==6?p.Name+" "+hgt(toLocal(at).Z)
:VIEW_DETAILED||INFO_MODE==3||INFO_MODE==5&&p.Targets>0?p.Name:null,note);
}
}
private void rangeRing(Display d,List<MySprite>L,Vector3D p,float rng,Color col,string name,string note){
Vector2 at;
if(d.View==1){
double cx=p.X/gd_DispRange,cy=p.Y/gd_DispRange,r=rng/gd_DispRange,z=INFO_MODE==6?p.Z/gd_DispRange:0;
Vector3D prev=new Vector3D(cx,cy+r,z);
for(int k=1;k<=40&&r>0;k++){
double a=k*Math.PI/20;
Vector3D q=new Vector3D(cx+Math.Sin(a)*r,cy+Math.Cos(a)*r,z);
line(L,proj(d,prev),proj(d,q),d.Lw,col*SPHERE_OPACITY);
prev=q;
}
at=proj(d,new Vector3D(cx,cy,z));
if(z!=0){line(L,proj(d,new Vector3D(cx,cy,0)),at,d.Lw,col*0.6f);}
}else{
float sc=d.Rad/(float)gd_DispRange;
at=d.C+flat(p)*sc;
if(rng>0){circle(L,at,rng*sc,40,d.Lw,col*SPHERE_OPACITY);}
}
float m=d.Lw*(col==TURRET_COLOR?6:9);
L.Add(new MySprite(SpriteType.TEXTURE,"SquareHollow",at,new Vector2(m*0.8f),col,null,TextAlignment.CENTER,0.785f));
if(name!=null){text(L,d,name,at.X,at.Y+m*0.6f,col==TURRET_COLOR||INFO_MODE==3?col:col*NAME_OPACITY,TextAlignment.CENTER,0.75f);}
if(note!=null){text(L,d,note,at.X,at.Y+m*0.6f+d.Lh*0.8f,col,TextAlignment.CENTER,0.7f);}
}
private void readPickets(){
if(g_PicketListener==null){return;}
int n=0;
while(g_PicketListener.HasPendingMessage&&n++ <30&& !budgetLow()){
MyIGCMessage msg=g_PicketListener.AcceptMessage();
string data=msg.Data as string;
if(data!=null){parsePicket(data,msg.Source);}
}
}
private void parsePicket(string data,long source){
string[]lines=data.Split('\n');
if(lines.Length<3||lines[0]!="SRP1"){return;}
string[]h=lines[2].Split(',');
long grid;
double x,y,z,rng;
int tur,tgt;
if(h.Length<7|| !long.TryParse(h[0],out grid)|| !double.TryParse(h[1],out x)|| !double.TryParse(h[2],out y)
|| !double.TryParse(h[3],out z)|| !double.TryParse(h[4],out rng)|| !int.TryParse(h[5],out tur)|| !int.TryParse(h[6],out tgt)){return;}
Node p=g_Pickets.Find(k=>k.Source==source);
if(p==null){
p=new Node();
p.Source=source;
g_Pickets.Add(p);
}
p.Name=lines[1];
p.Grid=grid;
p.Pos=new Vector3D(x,y,z);
p.Range=(float)rng;
p.Turrets=tur;
p.Targets=tgt;
int st;
p.Status=h.Length>7&&int.TryParse(h[7],out st)?st:0;
double pvx,pvy,pvz;
p.Vel=h.Length>10&&double.TryParse(h[8],out pvx)&&double.TryParse(h[9],out pvy)&&double.TryParse(h[10],out pvz)
?new Vector3D(pvx,pvy,pvz):Vector3D.Zero;
int bat;
p.Battery=h.Length>11&&int.TryParse(h[11],out bat)?bat: -1;
double agl;
p.Drone=h.Length>12&&int.TryParse(h[12],out bat)?bat: -1;
p.Agl=h.Length>13&&double.TryParse(h[13],out agl)?agl: -1;
p.CanDock=h.Length>14&&h[14]=="1";
if(h.Length>15&&int.TryParse(h[15],out bat)){
if(bat>=0&&p.Hp>=0&&bat<p.Hp){p.HitUntil=gd_Now+DRONE_HIT_SECONDS;}
p.Hp=bat;
}
if(h.Length>16){p.Text=h[16];}
p.Ver=h.Length>17?h[17]:"-";
if(p.Vel.LengthSquared()>1&&gd_Now-p.TrailT>=TRAIL_SECONDS){
p.Trail.Add(p.Pos);
p.TrailT=gd_Now;
if(p.Trail.Count>Math.Max(1,TRAIL_POINTS)){p.Trail.RemoveAt(0);}
}else if(p.Vel.LengthSquared()<=1){
p.Trail.Clear();
}
p.Heard=gd_Now;
for(int i=3;i<lines.Length;i++){
string[]f=lines[i].Split(',');
long id;
double px,py,pz,vx,vy,vz,r;
if(f.Length<11|| !long.TryParse(f[0],out id)|| !double.TryParse(f[3],out px)|| !double.TryParse(f[4],out py)
|| !double.TryParse(f[5],out pz)|| !double.TryParse(f[6],out vx)|| !double.TryParse(f[7],out vy)
|| !double.TryParse(f[8],out vz)|| !double.TryParse(f[9],out r)){continue;}
var type=f[1]=="L"?MyDetectedEntityType.LargeGrid:f[1]=="S"?MyDetectedEntityType.SmallGrid:MyDetectedEntityType.CharacterHuman;
var rel=f[2]=="H"?MyRelationsBetweenPlayerAndBlock.Enemies:f[2]=="F"?MyRelationsBetweenPlayerAndBlock.FactionShare
:MyRelationsBetweenPlayerAndBlock.Neutral;
BoundingBoxD box=BoundingBoxD.CreateFromSphere(new BoundingSphereD(new Vector3D(px,py,pz),Math.Max(1,r)));
var info=new MyDetectedEntityInfo(id,string.Join(",",f,10,f.Length-10),type,null,MatrixD.Identity,
new Vector3((float)vx,(float)vy,(float)vz),rel,box,0);
if(isOwn(info)){continue;}
Contact c=updateContact(info);
if(c==null){continue;}
c.TurretSeen=gd_Now;
c.Ping=gd_Now;
c.Node=true;
c.PicketSrc=source;
}
}
private void handOff(long source){
for(int i=0;i<g_Contacts.Count;i++){
Contact c=g_Contacts[i];
if(!c.Node||c.PicketSrc!=source){continue;}
c.Node=false;
c.TurretSeen= -1e9;
c.Ping= -1e9;
gi_HandOffs++;
}
}
private void orderDrones(){
g_Drones.Clear();
for(int i=0;i<g_Pickets.Count;i++){
Node p=g_Pickets[i];
if(p.Drone<0){continue;}
if((frs()&&p.Assigned!=null||p.Quiet||gd_Now-p.Heard<=DRONE_LOST_SECONDS)&&p.Drone!=6&&p.Drone!=10){
g_Drones.Add(p);
}else{
p.Orbit= -1;
}
}
g_Drones.Sort((a,b)=>a.Source.CompareTo(b.Source));
assignOrbits();
gs_Home=vec(g_Ant!=null&& !g_Ant.Closed?g_Ant.GetPosition():g_Origin)+","+vec(g_Up);
foreach(Node p in g_Pickets){
if(p.Drone<4||p.Drone==6||p.Drone>=8|| !p.CanDock||gd_Now-p.Heard>DRONE_LOST_SECONDS){
p.Dock=null;
}else if(p.Dock==null||p.Dock.Closed|| !usable(p.Dock)){
p.Dock=null;
double best=double.MaxValue;
foreach(IMyShipConnector c in g_Docks){
double dd=Vector3D.DistanceSquared(c.GetPosition(),p.Pos);
if(usable(c)&&c.Status!=MyShipConnectorStatus.Connected&& !g_Pickets.Exists(q=>q.Dock==c)&&dd<best){
best=dd;
p.Dock=c;
}
}
}
}
int orbits=g_Want.Length;
double[]lead=new double[orbits];
int[]rank=new int[orbits],flying=new int[orbits];
for(int i=0;i<g_Drones.Count;i++){
if(g_Drones[i].Orbit>=0&&g_Drones[i].Drone==1){flying[g_Drones[i].Orbit]++;}
}
for(int i=0;i<g_Drones.Count;i++){
Node p=g_Drones[i];
if(p.Orbit<0){continue;}
int o=p.Orbit,k=p.Drone==1?rank[o]++ : -1;
double gap=2*Math.PI/Math.Max(1,flying[o]),ang=orbitAngle(p);
if(k==0){lead[o]=ang;}
if(!picketLive(p)&& !p.Quiet&& !frs()||gd_Now-p.Ordered<ORDER_SECONDS){continue;}
if(p.Assigned==null){p.Assigned=uniqueName(p);}
int dir=PATTERN=="RANDOM1"&&o%2==1? -1:1;
double err=k<=0|| !PATROL_SPACING?0:(lead[o]-dir*k*gap-ang)*dir;
err-=2*Math.PI*Math.Floor((err+Math.PI)/(2*Math.PI));
p.Speed=PATROL_SPEED*(1+Math.Max(-0.25,Math.Min(0.25,err/gap*0.5)));
g_Sb.Clear().Append("SRC2\n").Append(p.Assigned).Append('\n');
if(RECALL){
g_Sb.Append("HOME\n").Append(frs()?1:0);
}else if(PATROL){
g_Sb.Append("PATROL\n").Append(vec(g_Origin)).Append(',').Append(vec(g_Up)).Append(',').Append(vec(g_Fwd)).Append(',')
.Append((o+1)*ORBIT_STEP).Append(',').Append(PATROL_ALTITUDE).Append(',').Append(p.Speed.ToString("0.0"))
.Append(',').Append(dir).Append(PATTERN=="RANDOM1"?",1":",0").Append(COMMS=="FRS"?",1,":",0,").Append(SHADOW_RANGE).Append(MISSION=="SENTRY"?",1,":",0,").Append(o);
}else{
g_Sb.Append("HOLD\n").Append(MISSION=="HIDE"?"1,":"0,").Append(frs()?1:0);
}
string home=docks(p);
g_Sb.Append('\n').Append(home).Append('\n').Append(seq());
tell(p,seq()+o+MISSION+PATTERN+COMMS+PATROL+RECALL+p.Assigned+home,g_Sb.ToString());
}
foreach(Node p in g_Pickets){
if(p.Drone==6){
tell(p,(RECALL?"H"+COMMS:"W")+docks(p),"SRC2\n"+p.Assigned+(RECALL?"\nHOME\n"+(frs()?1:0):"\nWAIT\n")+"\n"+docks(p)+"\n"+seq());
}
}
links();
if(gb_Hello){
if(COMMS=="ON"||g_Ant==null||gd_Up>=0&&gd_Now-gd_Up>0.3){
IGC.SendBroadcastMessage(NODE_CHANNEL+"_HELLO:"+NODE_KEY,"HELLO",TransmissionDistance.AntennaRelay);
gb_Hello=false;
}else{
gb_Want=true;
gd_Far=1e6;
}
}
if(COMMS!="ON"&&g_Ant!=null){
if(gb_Want&&gd_Up<0){
gd_Up=gd_Now;
g_Ant.Radius=Math.Min((float)gd_Far+500,antMax());
}else if(!gb_Want&&gd_Up>=0&&gd_Now-gd_Up>0.3){
gd_Up= -1;
g_Ant.Radius=(float)QUIET_RANGE;
}
}
gb_Want=false;
gd_Far=0;
}
double gd_Up= -1,gd_Far;
bool gb_Want,gb_Hello=true;
string gs_Home;
private IMyLaserAntenna freeLaser(bool on){
return g_Lasers.Find(a=> !a.Closed&&a.IsWorking&&(a.Status==MyLaserAntennaStatus.Connected)==on&& !g_Links.Exists(q=>q.L==a));
}
private void links(){
string tag=NODE_CHANNEL+"_VIEW:"+NODE_KEY;
while(g_LinkListener.HasPendingMessage){
MyIGCMessage m=g_LinkListener.AcceptMessage();
string[]l=(m.Data as string??"").Split('\n');
if(l.Length<3||l[0]!="SHIP"){continue;}
Link s=g_Links.Find(q=>q.Src==m.Source);
if(s==null){
s=new Link();
s.Src=m.Source;
g_Links.Add(s);
}
s.Asked=gd_Now;
string fl=l.Length>3?l[3]:"";
if(fl.Contains("G")){newMission("GUARD",s);}
if(fl.Contains("N")){newMission("RECON",null);}
if(fl.Contains("T")){newMission("SENTRY",null);}
if(fl.Contains("H")){newMission("RECALL_HOME",null);}
if(fl.Contains("C")){
s.LaserT=gd_Now;
if(s.L==null){
s.L=freeLaser(true);
s.LostT=gd_Now;
}
}
if(fl.Contains("L")&&COMMS=="ON"){
if(s.L==null){
s.L=freeLaser(false);
s.LostT=gd_Now;
}
IGC.SendUnicastMessage(s.Src,tag,"LASER\n"+(s.L==null?"":vec(s.L.GetPosition())));
}
if(COMMS=="ON"&&l.Length>3&&l[3].Contains("P")&&gd_Now-s.OrbT>10){
s.OrbT=gd_Now;
double r=ORBIT_MAX;
while(g_Ant!=null&&r>ORBIT_STEP&&Math.Sqrt(r*r+SHIP_ALTITUDE*SHIP_ALTITUDE)+200>g_Ant.Radius){r-=ORBIT_STEP;}
r=Math.Max(ORBIT_STEP,r-g_Links.IndexOf(s)*ORBIT_STEP);
IGC.SendUnicastMessage(s.Src,tag,"ORBIT\n"+vec(g_Origin)+","+vec(g_Up)+","+vec(g_Fwd)+","+r
+","+SHIP_ALTITUDE+","+PATROL_SPEED);
}
string[]f=l[1].Split(',');
long id;
double[]v=new double[7];
bool ok=f.Length>=9&&long.TryParse(f[0],out id);
for(int i=0;i<7&&ok;i++){ok=double.TryParse(f[i+2],out v[i]);}
if(ok){s.Far=Vector3D.Distance(g_Origin,new Vector3D(v[0],v[1],v[2]));}
if(ok&&COMMS!="ON"&& !fl.Contains("S")&& !fl.Contains("C")&&gd_Now-s.TellT>30){
s.TellT=gd_Now;
s.Tell=true;
}
if(!ok|| !long.TryParse(f[0],out id)||g_OwnGrids.Contains(id)){continue;}
var info=new MyDetectedEntityInfo(id,l[2],f[1]=="L"?MyDetectedEntityType.LargeGrid:MyDetectedEntityType.SmallGrid,null,MatrixD.Identity,
new Vector3((float)v[3],(float)v[4],(float)v[5]),MyRelationsBetweenPlayerAndBlock.FactionShare,
BoundingBoxD.CreateFromSphere(new BoundingSphereD(new Vector3D(v[0],v[1],v[2]),Math.Max(1,v[6]))),0);
Contact c=updateContact(info);
if(c==null){continue;}
c.TurretSeen=gd_Now;
c.Ping=gd_Now;
c.Node=true;
c.Client=true;
c.PicketSrc=m.Source;
}
g_Links.RemoveAll(k=>gd_Now-k.Asked>60);
foreach(Link k in g_Links){
if(k.Say==null){continue;}
if(COMMS=="ON"||gd_Up>=0&&gd_Now-gd_Up>0.3){
IGC.SendUnicastMessage(k.Src,tag,k.Say);
k.Say=null;
}else{
gb_Want=true;
gd_Far=Math.Max(gd_Far,k.Far);
}
}
foreach(Link k in g_Links){
if(k.L==null){continue;}
if(!k.L.Closed&&k.L.Status==MyLaserAntennaStatus.Connected){
k.LostT=gd_Now;
if(!k.L.IsPermanent){k.L.IsPermanent=true;}
}else if(k.L.Closed||gd_Now-k.LostT>(k.L.IsPermanent?8:30)){
k.L=null;
}
}
foreach(var a in g_Lasers){
if(!a.Closed&&a.IsPermanent&&a.Status!=MyLaserAntennaStatus.Connected&& !g_Links.Exists(k=>k.L==a)){
Vector3D q=a.GetPosition()+g_Up*1000;
a.SetTargetCoords("GPS:F:"+(int)q.X+":"+(int)q.Y+":"+(int)q.Z+":");
a.Connect();
}
}
if(COMMS!="ON"){
foreach(Link k in g_Links){
if(!k.Tell){continue;}
gb_Want=true;
gd_Far=Math.Max(gd_Far,k.Far);
if(gd_Up>=0&&gd_Now-gd_Up>0.3){
IGC.SendUnicastMessage(k.Src,tag,"SILENT\n"+COMMS);
k.Tell=false;
}
}
}
if(gd_Now-gd_FeedT<FEED_SECONDS|| !g_Links.Exists(k=>COMMS=="ON"||gd_Now-k.LaserT<5)){return;}
gd_FeedT=gd_Now;
StringBuilder b=new StringBuilder("SRV1\n").Append(vec(g_Origin)).Append(',').Append(gi_Orbits).Append(',').Append(ORBIT_STEP).Append(',').Append(PATROL_ALTITUDE)
.Append(',').Append(MAX_RANGE).Append(',').Append(PATROL?1:0).Append(',').Append(RECALL?1:0).Append(',').Append(COMMS).Append(',').Append(PATTERN).Append(',').Append(MISSION);
foreach(Contact c in g_Contacts){
b.Append("\nC,").Append(c.Num).Append(c.Hostile?",H":c.Client?",C":c.Friend?",F":",N").Append(c.Large?"L,":"S,").Append(vec(predict(c))).Append(',').Append(vec(c.Vel)).Append(',')
.Append(c.Radius.ToString("0")).Append(',').Append((gd_Now-c.Seen).ToString("0.0")).Append(',').Append(c.Id).Append(',').Append(c.Name.Replace(","," ").Replace("\n"," "));
}
foreach(Node p in g_Pickets){
b.Append("\nN,").Append(p.Drone).Append(',').Append(vec(picketPos(p))).Append(',').Append(p.Range).Append(',').Append((gd_Now-p.Heard).ToString("0"))
.Append(gd_Now<p.HitUntil?",1,":",0,").Append(p.Battery).Append(',').Append(p.Hp).Append(',').Append(p.Status).Append(',').Append(droneState(p)).Append(',').Append(p.Name.Replace(","," "));
}
string data=b.ToString();
foreach(Link k in g_Links){
if(COMMS!="ON"&&gd_Now-k.LaserT>=5){continue;}
if(IGC.SendUnicastMessage(k.Src,tag,data)){
k.Asked=gd_Now;
}
}
}
private bool usable(IMyShipConnector c){
return c.IsWorking&&Vector3D.Dot(c.WorldMatrix.Forward,g_Up)>0.9;
}
private string docks(Node p){
string s=gs_Home;
foreach(IMyShipConnector c in g_Docks){
if(p.Dock!=null?c==p.Dock:usable(c)&&c.Status!=MyShipConnectorStatus.Connected&& !g_Pickets.Exists(q=>q.Dock==c)){
s+=";"+vec(c.GetPosition())+","+vec(c.WorldMatrix.Forward)+","+c.CubeGrid.GridSize/2;
}
}
return s;
}
private float antMax(){
return g_Ant.GetProperty("Radius").AsFloat().GetMaximum(g_Ant);
}
private void tell(Node p,string k,string msg){
bool quiet=COMMS!="ON";
if(gd_Now-p.Ordered<ORDER_SECONDS||quiet&&k==p.Key&&p.Drone!=0&&gd_Now-p.Told<KEEPALIVE_SECONDS){return;}
if(quiet&&g_Ant!=null&&(gd_Up<0||gd_Now-gd_Up<0.3)
&&(gd_Now-p.Heard>10||Vector3D.Distance(p.Pos,g_Ant.GetPosition())>QUIET_RANGE-25)){
gb_Want=true;
gd_Far=Math.Max(gd_Far,Math.Max(Vector3D.Distance(p.Pos,g_Ant.GetPosition()),gd_Now-p.Heard<10?0:(p.Orbit+1)*ORBIT_STEP));
return;
}
p.Ordered=gd_Now;
if(IGC.SendUnicastMessage(p.Source,NODE_CHANNEL+"_CMD:"+NODE_KEY,msg)){
gi_Orders++;
p.Key=k;
p.Told=gd_Now;
p.Fails=0;
p.Quiet=frs();
}else if(quiet){
p.Ordered=gd_Now+25;
if(++p.Fails>=4){
p.Key=k;
p.Told=gd_Now;
p.Fails=0;
p.Quiet=false;
}
}
}
int[]g_Want=new int[0],g_Have=new int[0];
private void assignOrbits(){
int orbits=Math.Max(1,(int)(ORBIT_MAX/ORBIT_STEP+1e-6)),n=g_Drones.Count;
if(g_Want.Length!=orbits){
g_Want=new int[orbits];
g_Have=new int[orbits];
}
for(int k=0;k<orbits;k++){g_Want[k]=g_Have[k]=0;}
for(int i=0;i<n;i++){
int o= -1;
for(int k=0;k<orbits&&o<0;k++){
if(g_Want[k]<k+1){o=k;}
}
if(o<0){
o=0;
for(int k=1;k<orbits;k++){
if(g_Want[k]*(o+1)<g_Want[o]*(k+1)){o=k;}
}
}
g_Want[o]++;
}
for(int i=0;i<n;i++){
Node p=g_Drones[i];
if(p.Orbit>=orbits){p.Orbit= -1;}
if(p.Orbit>=0){g_Have[p.Orbit]++;}
}
for(int k=orbits-1;k>=0;k--){
for(int i=n-1;i>=0&&g_Have[k]>g_Want[k];i--){
if(g_Drones[i].Orbit!=k){continue;}
g_Drones[i].Orbit= -1;
g_Have[k]--;
}
}
gi_Orbits=0;
for(int i=0;i<n;i++){
Node p=g_Drones[i];
for(int k=0;k<orbits&&p.Orbit<0;k++){
if(g_Have[k]>=g_Want[k]){continue;}
p.Orbit=k;
p.Ordered= -1e9;
g_Have[k]++;
}
gi_Orbits=Math.Max(gi_Orbits,p.Orbit+1);
}
}
private string uniqueName(Node p){
string n=p.Name;
for(int t=1;n.Length==0||g_Pickets.Exists(q=>q!=p&&(q.Assigned==n||q.Assigned==null&&q.Name==n
&&(q.Drone<0||q.Source<p.Source)));t++){
n=callSign(p.Source+t*7919);
}
return n;
}
private string callSign(long id){
string[]w={"ALPHA","BRAVO","CHARLIE","DELTA","ECHO","FOXTROT","GOLF","HOTEL","INDIA","JULIET","KILO","LIMA","MIKE",
"NOVEMBER","OSCAR","PAPA","QUEBEC","ROMEO","SIERRA","TANGO","UNIFORM","VICTOR","WHISKEY","XRAY","YANKEE","ZULU"};
Random r=new Random(unchecked((int)(id^(id>>32))));
return w[r.Next(w.Length)]+"-"+r.Next(1,100).ToString("00");
}
private double orbitAngle(Node p){
Vector3D l=toLocal(picketPos(p));
return Math.Atan2(l.X,l.Y);
}
private string vec(Vector3D v){
return v.X.ToString("R")+","+v.Y.ToString("R")+","+v.Z.ToString("R");
}
private string droneState(Node p){
string[]s={"WAITING","PATROL","HOLD","NO RC","HOME","DOCKED","LANDED","LEAVING","FLEE","SHADOW","CRITICAL","ATTACK","GUARD"};
return(p.Drone>=0&&p.Drone<s.Length?s[p.Drone]:"?")+(p.Orbit>=0?" O"+(p.Orbit+1):"");
}
private void patrolRing(Display d){
if(!SHOW_PATROL|| !PATROL){return;}
Vector3D up=new Vector3D(0,0,d.View==1?PATROL_ALTITUDE:0);
for(int k=1;k<=Math.Max(1,gi_Orbits);k++){
double r=k*ORBIT_STEP;
Vector2 prev=scr(d,new Vector3D(0,r,0)+up);
for(int i=1;i<=64;i++){
double a=i*Math.PI/32;
Vector2 q=scr(d,new Vector3D(Math.Sin(a),Math.Cos(a),0)*r+up);
if(i%2==1){line(d.Static,prev,q,d.Lw,gc_Mid*GRID_OPACITY);}
prev=q;
}
prev=scr(d,new Vector3D(-0.7071,-0.7071,0)*r+up);
if(k==Math.Max(1,gi_Orbits)){text(d.Static,d,fmtDist(r),prev.X-d.CharW*0.35f,prev.Y-d.Lh*0.3f,gc_Mid*LABEL_OPACITY,TextAlignment.RIGHT,0.75f);}
}
}
private Vector3D picketPos(Node p){
return picketLive(p)?p.Pos+p.Vel*Math.Min(gd_Now-p.Heard,2):p.Pos;
}
private bool picketLive(Node p){
return gd_Now-p.Heard<=NODE_TIMEOUT;
}
private void addFault(string text,string code){
gs_Faults.Add(text);
if(gs_FaultShort.Length==0){gs_FaultShort=code;}
}
private void updateBasis(){
Vector3D sum=Vector3D.Zero;
int n=0;
for(int i=0;i<g_Cams.Count;i++){
if(g_Cams[i].IsFunctional){
sum+=g_Cams[i].GetPosition();
n++;
}
}
g_Origin=n>0?sum/n:Me.GetPosition();
MatrixD refM=Me.WorldMatrix;
Vector3D up=refM.Up;
gb_Gravity=false;
if(g_Ctrl!=null&& !g_Ctrl.Closed){
refM=g_Ctrl.WorldMatrix;
up=refM.Up;
Vector3D grav=g_Ctrl.GetNaturalGravity();
if(grav.LengthSquared()>0.01){
up= -Vector3D.Normalize(grav);
gb_Gravity=true;
}
}
Vector3D f=refM.Forward-up*Vector3D.Dot(refM.Forward,up);
if(f.LengthSquared()<0.01){f=refM.Up-up*Vector3D.Dot(refM.Up,up);}
if(f.LengthSquared()<0.01){f=Vector3D.CalculatePerpendicularVector(up);}
g_Up=up;
g_Fwd=Vector3D.Normalize(f);
g_Right=Vector3D.Cross(g_Fwd,g_Up);
}
private IMyCameraBlock pickCam(Vector3D target){
IMyCameraBlock best=null;
double most=0;
for(int i=0;i<g_Cams.Count;i++){
IMyCameraBlock cam=g_Cams[i];
if(!cam.IsWorking){continue;}
Vector3D to=target-cam.GetPosition();
double len=to.Length(),charge=cam.AvailableScanRange;
if(len<1||Vector3D.Dot(to,cam.WorldMatrix.Forward)<len*g_CamCos[i]||charge<len||charge<=most){continue;}
best=cam;
most=charge;
}
return best;
}
private bool budgetLow(){
return Runtime.CurrentInstructionCount>Runtime.MaxInstructionCount/2;
}
private MyDetectedEntityInfo fire(IMyCameraBlock cam,Vector3D target){
gd_Budget-=1;
gi_Rays++;
return cam.Raycast(target);
}
private void track(){
for(int i=0;i<g_Contacts.Count&&gd_Budget>=1&& !budgetLow();i++){
Contact c=g_Contacts[i];
bool fed=turretFed(c);
if(c.Dist>TRACK_RANGE||(fed? !c.Node||NODE_CHECK_SECONDS<=0||gd_Now-c.BasePing<NODE_CHECK_SECONDS
:gd_Now-c.Ping<TRACK_REFRESH*Math.Min(10,1+c.Miss))){continue;}
Vector3D p=predict(c);
if(c.Miss>0&& !fed){p+=huntOffset(c);}
Vector3D dir=p-g_Origin;
double dist=dir.Length();
if(dist<1){continue;}
Vector3D target=p+dir/dist*(c.Radius+30);
IMyCameraBlock cam=pickCam(target);
if(cam==null){continue;}
c.Ping=gd_Now;
c.BasePing=gd_Now;
gi_RateN++;
record(fire(cam,target),c);
}
}
double gd_ScanT;
string gs_Scan="nothing";
private void scan(){
if(!FRIENDS||gd_Now-gd_ScanT<SCAN_SECONDS){return;}
gd_ScanT=gd_Now;
foreach(IMyCameraBlock cam in g_Cams){
if(gd_Budget<1||budgetLow()|| !cam.IsWorking||cam.AvailableScanRange<SCAN_RANGE){continue;}
MyDetectedEntityInfo i=fire(cam,cam.GetPosition()+cam.WorldMatrix.Forward*SCAN_RANGE);
if(i.IsEmpty()){continue;}
gs_Scan=i.Name+" "+i.Type+" "+i.Relationship+(isOwn(i)?" (own)":"");
if((i.Type==MyDetectedEntityType.LargeGrid||i.Type==MyDetectedEntityType.SmallGrid)&& !isOwn(i)){record(i,null);}
}
}
private Vector3D huntOffset(Contact c){
gi_Hunt++;
double a=gi_Hunt*2.399963,z=(gi_Hunt*0.618034)%1.0*2-1,s=Math.Sqrt(1-z*z);
double r=Math.Min(1000,c.Radius+20+(gd_Now-c.Seen)*3)*Math.Sqrt((gi_Hunt*0.7548777)%1.0);
return(g_Fwd*(s*Math.Cos(a))+g_Right*(s*Math.Sin(a))+g_Up*z)*r;
}
private Vector3D predict(Contact c){
return c.Pos+c.Vel*Math.Min(gd_Now-c.Seen,60);
}
private void record(MyDetectedEntityInfo info,Contact c){
Contact k=null;
if(!info.IsEmpty()){
if(isOwn(info)){
gi_RayOwn++;
gs_LastOwn=info.Name;
}else{
var t=info.Type;
if(t==MyDetectedEntityType.LargeGrid||t==MyDetectedEntityType.SmallGrid||t==MyDetectedEntityType.CharacterHuman
||t==MyDetectedEntityType.CharacterOther){
if(c!=null&&c.Manual&&g_Contacts.Find(q=>q.Id==info.EntityId)==null){
c.Id=info.EntityId;
c.Box=info.BoundingBox;
c.Manual=false;
}
k=updateContact(info);
}
}
}
if(c!=null){c.Miss=k==c?0:c.Miss+1;}
}
private bool isOwn(MyDetectedEntityInfo info){
if(!IGNORE_OWN_GRID){return false;}
if(g_OwnGrids.Contains(info.EntityId)||g_Pickets.Exists(p=>p.Grid==info.EntityId)){return true;}
if(FRIENDS){return false;}
var t=info.Type;
var r=info.Relationship;
if(t!=MyDetectedEntityType.LargeGrid&&t!=MyDetectedEntityType.SmallGrid
||r!=MyRelationsBetweenPlayerAndBlock.Owner&&r!=MyRelationsBetweenPlayerAndBlock.FactionShare){return false;}
BoundingBoxD tb=info.BoundingBox;
for(int i=0;i<g_OwnGridList.Count;i++){
IMyCubeGrid g=g_OwnGridList[i];
if(g.Closed|| !g.WorldAABB.Inflate(DOCKED_MARGIN).Intersects(tb)){continue;}
BoundingBoxD local=new BoundingBoxD((new Vector3D(g.Min.X,g.Min.Y,g.Min.Z)-0.5)*g.GridSize,
(new Vector3D(g.Max.X,g.Max.Y,g.Max.Z)+0.5)*g.GridSize);
local=local.Inflate(DOCKED_MARGIN);
MyOrientedBoundingBoxD obb=MyOrientedBoundingBoxD.Create(local,g.WorldMatrix);
if(obb.Intersects(ref tb)){return true;}
}
return false;
}
private Contact updateContact(MyDetectedEntityInfo info){
var rel=info.Relationship;
bool hostile=rel==MyRelationsBetweenPlayerAndBlock.Enemies;
bool friend=rel==MyRelationsBetweenPlayerAndBlock.Owner||rel==MyRelationsBetweenPlayerAndBlock.FactionShare
||rel==MyRelationsBetweenPlayerAndBlock.Friends;
Contact c=g_Contacts.Find(k=>k.Id==info.EntityId)??g_Contacts.Find(k=>sameShip(k,info.BoundingBox));
bool isNew=c==null;
if(isNew){
if(g_Contacts.Count>=Math.Max(1,MAX_CONTACTS)){
Contact w=null;
foreach(Contact k in g_Contacts){
if(w==null||keep(k.Hostile,k.Seen)<keep(w.Hostile,w.Seen)){w=k;}
}
if(keep(w.Hostile,w.Seen)>=keep(hostile,gd_Now)){return null;}
g_Contacts.Remove(w);
}
c=new Contact();
c.Num=gi_NextNum++;
c.Ping=gd_Now;
g_Contacts.Add(c);
}
double r=(info.BoundingBox.Max-info.BoundingBox.Min).Length()/2;
if(isNew||info.EntityId==c.Id||r>c.Radius){
c.Id=info.EntityId;
c.Pos=info.Position;
c.Box=info.BoundingBox;
c.Radius=r;
c.Name=info.Name??"";
}else{
Vector3D drift=predict(c)-c.Pos;
c.Pos+=drift;
c.Box=new BoundingBoxD(c.Box.Min+drift,c.Box.Max+drift);
}
c.Vel=new Vector3D(info.Velocity.X,info.Velocity.Y,info.Velocity.Z);
c.Seen=gd_Now;
c.Hostile=hostile;
c.Friend=friend;
c.Large=info.Type==MyDetectedEntityType.LargeGrid;
c.Miss=0;
if(gd_Now-c.TrailT>=TRAIL_SECONDS){
c.Trail.Add(c.Pos);
c.TrailT=gd_Now;
if(c.Trail.Count>Math.Max(1,TRAIL_POINTS)){c.Trail.RemoveAt(0);}
}
if(isNew&&alertWho(c)){gb_NewPending=true;}
return c;
}
private double keep(bool hostile,double seen){
return(hostile?1e9:0)+seen;
}
private bool sameShip(Contact k,BoundingBoxD box){
Vector3D drift=predict(k)-k.Pos;
return new BoundingBoxD(k.Box.Min+drift,k.Box.Max+drift).Intersects(box);
}
private void sortContacts(){
Vector3D ownVel=g_Ctrl!=null&& !g_Ctrl.Closed?g_Ctrl.GetShipVelocities().LinearVelocity:Vector3D.Zero;
for(int i=0;i<g_Contacts.Count;i++){
Contact c=g_Contacts[i];
Vector3D rel=predict(c)-g_Origin,loc=toLocal(predict(c));
c.Dist=rel.Length();
c.Height=loc.Z;
c.Bearing=(Math.Atan2(loc.X,loc.Y)*180/Math.PI+360)%360;
c.Vmg=c.Dist>1? -Vector3D.Dot(c.Vel-ownVel,rel)/c.Dist:0;
c.Towards=c.Dist>1&& -Vector3D.Dot(c.Vel,rel)/c.Dist>1&&Vector3D.Cross(rel,Vector3D.Normalize(c.Vel)).Length()<TOWARDS_US_DISTANCE;
}
g_Contacts.Sort((a,b)=>a.Hostile!=b.Hostile?(a.Hostile? -1:1):a.Dist.CompareTo(b.Dist));
}
private int liveCount(){
int n=0;
for(int i=0;i<g_Contacts.Count;i++){
if(gd_Now-g_Contacts[i].Seen<LIVE_SECONDS){n++;}
}
return n;
}
private void parseCommand(string cmd){
if(cmd.Length==0){return;}
int colon=cmd.IndexOf(':');
string key=colon<0?cmd:cmd.Substring(0,colon).Trim(),val=colon<0?"":cmd.Substring(colon+1).Trim();
double v;
if(key=="UP"||key=="DOWN"){
MAX_RANGE+=key=="UP"?RANGE_STEP: -RANGE_STEP;
}else if(key=="RANGE"&&val.Length==0){
double next=RANGE_CYCLE[0];
for(int i=0;i<RANGE_CYCLE.Length;i++){
if(RANGE_CYCLE[i]>MAX_RANGE+1){
next=RANGE_CYCLE[i];
break;
}
}
MAX_RANGE=next;
}else if(key=="RANGE"&&double.TryParse(val,out v)){
MAX_RANGE=v;
}else if(key=="START"){
gb_Running=true;
}else if(key=="STOP"){
gb_Running=false;
}else if(key=="TOGGLE"){
gb_Running= !gb_Running;
}else if(key=="CLEAR"){
g_Pickets.RemoveAll(p=>gd_Now-p.Heard>NODE_TIMEOUT);
g_Contacts.Clear();
gi_NextNum=1;
gi_Rays=gi_RayOwn=0;
}else if(key=="RESET"){
findBlocks();
checkHealth();
}else if(key=="FRIENDS"){
FRIENDS=val=="ON"||val!="OFF"&& !FRIENDS;
}else if(key=="COMMS"){
int c=val.Length==0?(Array.IndexOf(g_Comms,COMMS)+1)%3:Array.IndexOf(g_Comms,val);
if(c<0){
gs_ArgErr="Bad argument: "+cmd+" (see the guide)";
return;
}
COMMS=g_Comms[c];
if(c==0&&g_Ant!=null){g_Ant.Radius=Math.Min((float)BASE_RANGE+100,antMax());}
if(c>0&&gd_Up<0){gd_Up=gd_Now;}
}else if(key=="MISSION"){
if(val=="HOME"){val="RECALL_HOME";}
if(val.Length==0){
gs_Browse=g_Missions[(Array.IndexOf(g_Missions,gs_Browse.Length>0?gs_Browse:MISSION)+1)%g_Missions.Length];
gd_BrowseT=gd_Now;
return;
}
gs_Browse="";
if(val.Length>0&&Array.IndexOf(g_Missions,val)<0){
gs_ArgErr="Bad argument: "+cmd+" (see the guide)";
return;
}
if(val=="GUARD"){
if(g_Links.Count==0){
gs_ArgErr="GUARD: no Client is subscribed";
return;
}
g_Links[0].Say="GUARD\n1";
newMission(val,g_Links[0]);
}else{
newMission(val,null);
}
}else if(key=="PATTERN"){
if(val.Length>0&&val!="ORBIT"&&val!="RANDOM1"){
gs_ArgErr="Bad argument: "+cmd+" (see the guide)";
return;
}
PATTERN=val.Length>0?val:PATTERN=="ORBIT"?"RANDOM1":"ORBIT";
for(int i=0;i<g_Pickets.Count;i++){g_Pickets[i].Ordered= -1e9;}
}else if(key=="VIEW"){
if(val.Length==0){
VIEW_MODE=VIEW_MODE==1?2:1;
}else if(val=="TOP"||val=="2D"){
VIEW_MODE=1;
}else if(val=="PERSPECTIVE"||val=="3D"){
VIEW_MODE=2;
}else if(val=="SCREEN"){
VIEW_MODE=0;
}else if(val=="NORMAL"||val=="DETAILED"){
INFO_MODE=val=="DETAILED"?1:0;
}else if(double.TryParse(val,out v)){
VIEW_AZ_DEG=v;
}else{
gs_ArgErr="Bad argument: "+cmd+" (see the guide)";
}
}else if(key=="INFO"){
int im=val.Length==0?(INFO_MODE+1)%g_Info.Length:Array.IndexOf(g_Info,val);
if(im<0){
gs_ArgErr="Bad argument: "+cmd+" (see the guide)";
}else{
INFO_MODE=im;
}
}else if(key=="ZOOM_IN"||key=="ZOOM_OUT"){
zoomStep(key=="ZOOM_IN"? -1:1);
}else if(key=="ZOOM_AUTO"){
ZOOM_AUTO=val=="ON"?true:val=="OFF"?false: !ZOOM_AUTO;
gd_ZoomManual=0;
gb_ZoomNodes=false;
}else if(key=="ZOOM"){
bool normal= !ZOOM_AUTO&&gd_ZoomManual<=0&& !gb_ZoomNodes;
ZOOM_AUTO=false;
gd_ZoomManual=0;
gb_ZoomNodes=val=="NODES"||val.Length==0&&normal;
}else if(key=="MARK"){
if(val=="CLEAR"){
g_Contacts.RemoveAll(k=>k.Manual);
}else if(!addMark(val)){
gs_ArgErr="Bad argument: "+cmd+" (see the guide)";
}
}else if(key=="LINES"){
if(val.Length==0){
int state=(SHOW_PATHS?0:2)+(SHOW_GROUND?0:1);
state=(state+1)%4;
SHOW_PATHS=state<2;
SHOW_GROUND=state%2==0;
}else if(val=="ON"||val=="OFF"){
SHOW_PATHS=SHOW_GROUND=val=="ON";
}else if(val=="PATHS"){
SHOW_PATHS=true;
SHOW_GROUND=false;
}else if(val=="GROUND"){
SHOW_PATHS=false;
SHOW_GROUND=true;
}else{
gs_ArgErr="Bad argument: "+cmd+" (see the guide)";
}
}else if(key=="NORTH"){
if(val=="SET"){
g_NorthRef=g_Fwd;
gb_NorthSet=true;
}else if(val=="RESET"||val.Length==0){
gb_NorthSet=false;
}else{
gs_ArgErr="Bad argument: "+cmd+" (see the guide)";
}
}else if(key=="ROTATE"){
if(val.Length==0){
VIEW_AZ_DEG+=90;
}else if(double.TryParse(val,out v)){
VIEW_AZ_DEG=v;
}else{
gs_ArgErr="Bad argument: "+cmd+" (see the guide)";
}
}else{
gs_ArgErr="Bad argument: "+cmd;
}
}
private bool addMark(string gps){
string[]f=gps.Split(':');
double x,y,z;
if(f.Length<5||f[0]!="GPS"|| !double.TryParse(f[2],out x)|| !double.TryParse(f[3],out y)|| !double.TryParse(f[4],out z)){return false;}
if(g_Contacts.Count>=Math.Max(1,MAX_CONTACTS)){
Contact w=null;
foreach(Contact k in g_Contacts){
if(w==null||keep(k.Hostile,k.Seen)<keep(w.Hostile,w.Seen)){w=k;}
}
g_Contacts.Remove(w);
}
Contact c=new Contact();
c.Num=gi_NextNum++;
c.Id= -c.Num;
c.Pos=new Vector3D(x,y,z);
c.Radius=50;
c.Box=BoundingBoxD.CreateFromSphere(new BoundingSphereD(c.Pos,50));
c.Name="MARK "+f[1];
c.Hostile=c.Manual=true;
c.Seen=gd_Now-LIVE_SECONDS-1;
c.Ping= -1e9;
g_Contacts.Add(c);
return true;
}
private void updateZoom(){
double dr=MAX_RANGE;
if(ZOOM_AUTO){
double far=0;
for(int i=0;i<g_Contacts.Count;i++){
far=Math.Max(far,g_Contacts[i].Dist);
}
for(int i=0;i<g_Pickets.Count;i++){
if(picketLive(g_Pickets[i])){far=Math.Max(far,Vector3D.Distance(g_Pickets[i].Pos,g_Origin)+g_Pickets[i].Range);}
}
if(far*1.08>MAX_RANGE){dr=niceUp(far*1.08);}
}else if(gb_ZoomNodes){
double far=0;
for(int i=0;i<g_Pickets.Count;i++){far=Math.Max(far,Vector3D.Distance(g_Pickets[i].Pos,g_Origin)+g_Pickets[i].Range);}
if(far*1.08>MAX_RANGE){dr=niceUp(far*1.08);}
}else if(gd_ZoomManual>0){
dr=gd_ZoomManual;
}else if(SHOW_PATROL&&PATROL&&gi_Orbits*ORBIT_STEP*1.08>dr){
dr=niceUp(gi_Orbits*ORBIT_STEP*1.08);
}
gd_DispRange=dr;
}
private double niceUp(double x){
for(int i=0;i<ZOOM_STEPS.Length;i++){
if(ZOOM_STEPS[i]>=x){return ZOOM_STEPS[i];}
}
return ZOOM_STEPS[ZOOM_STEPS.Length-1];
}
private void zoomStep(int dir){
double cur=gd_DispRange,pick=0;
for(int i=0;i<ZOOM_STEPS.Length;i++){
double s=ZOOM_STEPS[i];
if(dir<0&&s<cur*0.99){pick=s;}
if(dir>0&&s>cur*1.01){
pick=s;
break;
}
}
if(pick<=0){return;}
gd_ZoomManual=pick;
ZOOM_AUTO=false;
gb_ZoomNodes=false;
}
private int effView(Display d){
return VIEW_MODE==0?d.Mode:VIEW_MODE-1;
}
private void setupDisplays(List<IMyTerminalBlock>blocks){
List<Display>old=g_Displays;
List<IMyTerminalBlock>oldB=g_Lists;
List<IMyTextSurface>oldS=g_ListS;
g_Displays=new List<Display>();
g_Lists=new List<IMyTerminalBlock>();
g_ListS=new List<IMyTextSurface>();
for(int i=0;i<blocks.Count;i++){
IMyTerminalBlock b=blocks[i];
int count=b is IMyTextPanel?1:((IMyTextSurfaceProvider)b).SurfaceCount;
if(count<=0){continue;}
bool radar=has(b,TAG),hits=has(b,HITS_TAG),drones=has(b,DRONE_LIST_TAG),panel=b is IMyTextPanel,multi=radar&&count>1;
int ir= -1,ih= -1,id= -1,next=multi?1:0;
if(radar&&(count>1|| !hits&& !drones)){ir=screenIndex(b,KEY_RADAR,"0");}
if(hits){
ih=screenIndex(b,KEY_HITS,next.ToString());
next++;
}else if(multi){
ih=screenIndex(b,KEY_HITS,"");
}
if(drones){
id=screenIndex(b,KEY_DRONES,next.ToString());
}else if(multi){
id=screenIndex(b,KEY_DRONES,"");
}
if(ih>=0&&ih==ir){
gs_ScreenWarn.Add(b.CustomName+": "+KEY_HITS+" is the same screen as "+KEY_RADAR+", showing the Hits list");
ir= -1;
}
if(id>=0&&(id==ir||id==ih)){
gs_ScreenWarn.Add(b.CustomName+": "+KEY_DRONES+" is the same screen as another view, showing the drone list");
if(id==ir){ir= -1;}
if(id==ih){ih= -1;}
}
string view=customDataValue(b,KEY_VIEW);
Display rd=addDisplay(old,b,ir,view!=null&&view.Trim()=="3D"?1:0,count);
setSeg(rd,ir>=0?segIndex(b):0);
if(rd!=null){
string cv=customDataValue(b,KEY_COMBO);
if(cv==null&&rd.Sur.SurfaceSize.X>rd.Sur.SurfaceSize.Y*1.3f){addData(b,"// "+KEY_COMBO+"true");}
bool c=cv==null||cv.Trim().ToLower()!="false";
if(c!=rd.Combo){
rd.Combo=c;
rd.StaticRange= -1;
}
}
Display hd=addDisplay(old,b,ih,2,count);
if(hd!=null){hd.Font=hitsFontSize(b);}
if(id>=count){
gs_ScreenWarn.Add(b.CustomName+": it has no screen "+id+" (screens 0-"+(count-1)+")");
}else if(id>=0){
IMyTextSurface s=panel?(IMyTextSurface)b:((IMyTextSurfaceProvider)b).GetSurface(id);
g_Lists.Add(b);
g_ListS.Add(s);
s.ContentType=ContentType.SCRIPT;
s.Script="";
s.ScriptBackgroundColor=Color.Black;
}
}
for(int i=0;i<old.Count;i++){
Display d=old[i];
if(!d.Block.Closed&& !g_Displays.Exists(k=>k.Sur==d.Sur)&& !g_ListS.Contains(d.Sur)){d.Sur.ContentType=ContentType.NONE;}
}
for(int i=0;i<oldB.Count;i++){
IMyTextSurface s=oldS[i];
if(!oldB[i].Closed&& !g_ListS.Contains(s)&& !g_Displays.Exists(k=>k.Sur==s)){s.ContentType=ContentType.NONE;}
}
}
private Display addDisplay(List<Display>old,IMyTerminalBlock b,int idx,int mode,int count){
if(idx<0){return null;}
if(idx>=count){
gs_ScreenWarn.Add(b.CustomName+": it has no screen "+idx+" (screens 0-"+(count-1)+")");
return null;
}
IMyTextSurface s=b is IMyTextPanel?(IMyTextSurface)b:((IMyTextSurfaceProvider)b).GetSurface(idx);
Display d=old.Find(k=>k.Sur==s&&k.Mode==mode);
if(d==null){
d=new Display();
d.Block=b;
d.Sur=s;
d.Mode=mode;
s.ContentType=ContentType.SCRIPT;
s.Script="";
s.ScriptBackgroundColor=Color.Black;
}
g_Displays.Add(d);
return d;
}
private float hitsFontSize(IMyTerminalBlock b){
string val=customDataValue(b,HITS_FONT_KEY);
if(val==null){
addData(b,"//"+HITS_FONT_KEY+"Auto");
return 0;
}
float f;
if(val.Trim().ToUpper()=="AUTO"){return 0;}
if(float.TryParse(val,out f)&&f>0){return Math.Max(0.1f,Math.Min(10f,f));}
gs_ScreenWarn.Add(b.CustomName+": can't read '"+HITS_FONT_KEY+val+"', use e.g. "+HITS_FONT_KEY+"1.2 or Auto");
return 0;
}
private void setSeg(Display d,int seg){
if(d==null||d.Seg==seg){return;}
d.Seg=seg;
d.StaticRange= -1;
}
private int segIndex(IMyTerminalBlock b){
int max=Math.Max(1,SEGMENT_COLS)*Math.Max(1,SEGMENT_ROWS),n;
string val=customDataValue(b,KEY_SEG);
if(val==null){
addData(b,"//"+KEY_SEG+"0");
return 0;
}
if(int.TryParse(val.Trim(),out n)&&n>=0&&n<=max){return n;}
gs_ScreenWarn.Add(b.CustomName+": can't read '"+KEY_SEG+val+"', use 0 (whole picture) or 1 to "+max);
return 0;
}
private int screenIndex(IMyTerminalBlock b,string key,string def){
string val=customDataValue(b,key);
if(val!=null){
int n= -1;
if(val.Trim().Length==0||int.TryParse(val,out n)&&n>= -1){return n;}
gs_ScreenWarn.Add(b.CustomName+": can't read '"+key+val+"', use e.g. "+key+"0");
return-1;
}
addData(b,"// "+key+def);
return screenIndex(b,key,def);
}
private void addData(IMyTerminalBlock b,string line){
string data=b.CustomData;
b.CustomData=data+(data.Length==0||data.EndsWith("\n")?"":"\n")+line;
}
private string customDataValue(IMyTerminalBlock b,string key){
string[]lines=b.CustomData.Split('\n');
for(int i=0;i<lines.Length;i++){
string line=lines[i].TrimEnd('\r');
if(line.StartsWith("//")){line=line.Substring(2).TrimStart(' ','\t');}
if(line.StartsWith(key)){return line.Substring(key.Length);}
}
return null;
}
private void draw(){
if(gd_Now<BOOT_SECONDS){
foreach(Display d in g_Displays){
if(!d.Block.Closed){boot(d.Sur);}
}
for(int i=0;i<g_Lists.Count;i++){
if(!g_Lists[i].Closed){boot(g_ListS[i]);}
}
return;
}
bool hitsBuilt=false;
for(int i=0;i<g_Displays.Count;i++){
Display d=g_Displays[i];
if(d.Block.Closed||stale(d)){continue;}
if(d.Mode==2){
if(!hitsBuilt){
buildHits();
hitsBuilt=true;
}
drawHitsOn(d);
continue;
}
var f=d.Sur.DrawFrame();
f.AddRange(d.Static);
if(d.View==1){
contacts3D(d);
}else{
contacts2D(d);
}
f.AddRange(g_Dyn);
overlay(d);
f.AddRange(g_Dyn);
f.Dispose();
}
}
private string[]bootInfo(){
return new[]{"ANTENNA",g_Ant!=null&& !g_Ant.Closed?"1":"0","LASERS",g_Lasers.Count+"","CAMERAS",gi_Working+"/"+g_Cams.Count,"DRONES",g_Drones.Count+"","MISSION",MISSION};
}
private void boot(IMyTextSurface sf){
Display d=new Display();
d.Size=sf.SurfaceSize;
d.Off=(sf.TextureSize-sf.SurfaceSize)/2;
Vector2 one=sf.MeasureStringInPixels(g_Sb.Clear().Append('X'),"Monospace",1f);
float m=Math.Max(32,Math.Min(d.Size.X,d.Size.Y));
d.Ts=m/24f/Math.Max(1,one.Y);
d.Lh=one.Y*d.Ts;
d.CharW=one.X*d.Ts;
d.Lw=Math.Max(1f,m/320f);
string[]steps={"STARTING CORE SYSTEMS","LOADING SENSOR GRID","OPENING RADIO CHANNELS","CALIBRATING GYROS","SYNCING DRONE FLEET","SYSTEM READY"},info=bootInfo();
double t=gd_Now/BOOT_SECONDS*steps.Length;
int k=Math.Min(steps.Length-1,(int)t);
float done=(float)Math.Min(1,(k+Math.Min(1,(t-k)*1.6))/steps.Length),L=d.Lh,cx=d.Off.X+d.Size.X/2,cy=d.Off.Y+d.Size.Y/2-L*1.5f,
sc=Math.Min(2.2f,d.Size.X*0.8f/(11*d.CharW)),sub=Math.Min(1f,d.Size.X*0.85f/(23*d.CharW)),half=Math.Min(d.Size.X*0.42f,L*9);
g_Dyn.Clear();
Vector2 o=d.Off+new Vector2(d.Lw*3),s=d.Size-new Vector2(d.Lw*6),c=new Vector2(cx,cy-L*5.6f);
for(int i=0;i<4;i++){
Vector2 q=o+new Vector2(i%2*s.X,i/2*s.Y);
line(g_Dyn,q,q+new Vector2(i%2==0?L: -L,0),d.Lw*1.5f,gc_Fg);
line(g_Dyn,q,q+new Vector2(0,i<2?L: -L),d.Lw*1.5f,gc_Fg);
}
circle(g_Dyn,c,L*3,40,d.Lw*1.2f,gc_Fg);
circle(g_Dyn,c,L*1.5f,28,d.Lw,gc_Mid*0.6f);
line(g_Dyn,c-new Vector2(L*3,0),c+new Vector2(L*3,0),d.Lw,gc_Mid*0.4f);
line(g_Dyn,c-new Vector2(0,L*3),c+new Vector2(0,L*3),d.Lw,gc_Mid*0.4f);
float a=(float)(gd_Now*2.5);
for(int i=0;i<6;i++){
float b=a-i*0.09f;
line(g_Dyn,c,c+new Vector2((float)Math.Sin(b),-(float)Math.Cos(b))*L*3,d.Lw*1.5f,gc_Fg*(1f-i*0.16f));
}
line(g_Dyn,new Vector2(cx-half,cy-L*1.9f),new Vector2(cx+half,cy-L*1.9f),d.Lw*1.5f,gc_Fg);
text(g_Dyn,d,"SMG Defense",cx,cy-L*1.6f,gc_Fg,TextAlignment.CENTER,sc);
text(g_Dyn,d,"Regional Defense System",cx,cy-L*1.5f+L*sc,gc_Mid,TextAlignment.CENTER,sub);
line(g_Dyn,new Vector2(cx-half,cy+L*2.1f),new Vector2(cx+half,cy+L*2.1f),d.Lw*1.5f,gc_Fg);
text(g_Dyn,d,steps[k]+(k<steps.Length-1&&(int)(gd_Now*2)%2==0?" _":""),cx-half,cy+L*3.2f,gc_Mid,TextAlignment.LEFT,0.85f);
text(g_Dyn,d,(int)(done*100)+"%",cx+half,cy+L*3.2f,gc_Fg,TextAlignment.RIGHT,0.85f);
box(new Vector2(cx-half,cy+L*4.4f),new Vector2(cx+half,cy+L*5.3f),gc_Mid,d);
float w=(half*2-d.Lw*6)*done,y=cy+L*6.3f;
if(w>0){g_Dyn.Add(new MySprite(SpriteType.TEXTURE,"SquareSimple",new Vector2(cx-half+d.Lw*3+w/2,cy+L*4.85f),new Vector2(w,L*0.9f-d.Lw*6),gc_Fg));}
for(int i=0;i+1<info.Length;i+=2,y+=L){
text(g_Dyn,d,info[i],cx-half,y,gc_Mid,TextAlignment.LEFT,0.85f);
text(g_Dyn,d,info[i+1],cx+half,y,gc_Fg,TextAlignment.RIGHT,0.85f);
}
var f=sf.DrawFrame();
f.AddRange(g_Dyn);
f.Dispose();
}
private bool stale(Display d){
return d.Mode!=2&&(d.StaticRange!=gd_DispRange||d.StaticView!=VIEW_AZ_DEG||d.View!=effView(d)||d.StaticInfo!=VIEW_DETAILED||d.StaticPatrol!=PATROL||d.StaticOrbits!=gi_Orbits);
}
private void buildStatic(Display d){
IMyTextSurface s=d.Sur;
d.Size=s.SurfaceSize;
d.Off=(s.TextureSize-s.SurfaceSize)/2;
Vector2 vmin=d.Off,vmax=d.Off+d.Size;
if(d.Seg>0){
int cols=Math.Max(1,SEGMENT_COLS),rows=Math.Max(1,SEGMENT_ROWS),col=(d.Seg-1)%cols,row=(d.Seg-1)/cols;
d.Off-=new Vector2(col*d.Size.X,row*d.Size.Y);
d.Size=new Vector2(d.Size.X*cols,d.Size.Y*rows);
}
float m=Math.Max(32,Math.Min(d.Size.X,d.Size.Y));
g_Sb.Clear().Append('X');
Vector2 one=s.MeasureStringInPixels(g_Sb,"Monospace",1f);
d.Ts=m/24f/Math.Max(1,one.Y);
d.Lh=one.Y*d.Ts;
d.CharW=one.X*d.Ts;
d.Lw=Math.Max(1f,m/320f);
d.Hdr=d.Lh*2.4f;
d.Big= !d.Combo&&d.Size.X>d.Size.Y*1.3f;
float availH=d.Big?d.Size.Y:d.Size.Y-d.Hdr*2,gw=d.Size.X;
d.Wide=d.Combo&&d.Size.X>d.Size.Y*1.3f&&d.Size.X-availH*1.1f>d.CharW*26;
if(d.Wide){
gw=availH*1.1f;
d.ListX=d.Off.X+gw+d.CharW;
}
d.C=new Vector2(d.Off.X+gw/2,d.Off.Y+(d.Big?0:d.Hdr)+availH/2);
d.Static.Clear();
d.View=effView(d);
if(d.View==1){
static3D(d,gw,availH);
}else{
static2D(d,gw,availH);
}
if(d.Seg>0){d.Static.RemoveAll(sp=>offTile(sp,vmin,vmax));}
d.StaticRange=gd_DispRange;
d.StaticView=VIEW_AZ_DEG;
d.StaticInfo=VIEW_DETAILED;
d.StaticPatrol=PATROL;
d.StaticOrbits=gi_Orbits;
}
private bool offTile(MySprite sp,Vector2 vmin,Vector2 vmax){
if(sp.Type!=SpriteType.TEXTURE|| !sp.Position.HasValue|| !sp.Size.HasValue){return false;}
Vector2 p=sp.Position.Value;
float r=Math.Max(sp.Size.Value.X,sp.Size.Value.Y)/2;
return p.X+r<vmin.X||p.X-r>vmax.X||p.Y+r<vmin.Y||p.Y-r>vmax.Y;
}
private void static2D(Display d,float gw,float gh){
List<MySprite>L=d.Static;
d.Rad=Math.Min(gw,gh)/2*0.86f;
Vector2 c=d.C;
bool zoomed=gd_DispRange!=MAX_RANGE;
for(int k=1;k<=4;k++){
float r=d.Rad*k/4;
circle(L,c,r,k==4?64:40,k==4?d.Lw*1.2f:d.Lw,(k==4?(zoomed?gc_Mid:gc_Fg)*EDGE_OPACITY:gc_Dim)*GRID_OPACITY);
}
if(zoomed&&MAX_RANGE<gd_DispRange){
float r=d.Rad*(float)(MAX_RANGE/gd_DispRange);
circle(L,c,r,64,d.Lw*1.2f,gc_Fg*GRID_OPACITY*EDGE_OPACITY);
text(L,d,"CAMS",c.X-r*0.7071f-d.CharW*0.3f,c.Y+r*0.7071f,gc_Fg*LABEL_OPACITY,TextAlignment.RIGHT,0.8f);
}
line(L,c-new Vector2(d.Rad,0),c+new Vector2(d.Rad,0),d.Lw,gc_Dim*GRID_OPACITY);
line(L,c-new Vector2(0,d.Rad),c+new Vector2(0,d.Rad),d.Lw,gc_Dim*GRID_OPACITY);
for(int a=0;a<360;a+=10){
double t=(a-VIEW_AZ_DEG)*Math.PI/180;
Vector2 u=new Vector2((float)Math.Sin(t),-(float)Math.Cos(t));
line(L,c+u*d.Rad,c+u*(d.Rad*(a%30==0?1.06f:1.03f)),d.Lw,gc_Fg*(a%30==0?0.8f:0.4f));
}
Vector2 fu=flat(new Vector3D(0,1,0));
Vector2 fp=c+fu*(d.Rad*1.07f+d.Lh*0.6f);
fwdLabel(d,fp.X,fp.Y-d.Lh*0.5f);
turretRings(d);
patrolRing(d);
baseMark(L,d,c);
}
private void baseMark(List<MySprite>L,Display d,Vector2 c){
L.Add(new MySprite(SpriteType.TEXTURE,"SquareHollow",c,new Vector2(d.Lw*7),gc_Fg,null,TextAlignment.CENTER,0.785f));
L.Add(new MySprite(SpriteType.TEXTURE,"Circle",c,new Vector2(d.Lw*2),gc_Fg));
}
private void fwdLabel(Display d,float x,float y){
if(d.Seg>0){
text(d.Static,d,"FWD",x+d.CharW*0.8f,y,gc_Fg,TextAlignment.LEFT,0.9f);
}else{
text(d.Static,d,"FWD",x,y,gc_Fg,TextAlignment.CENTER,0.9f);
}
}
private void static3D(Display d,float gw,float gh){
List<MySprite>L=d.Static;
double az=VIEW_AZ_DEG*Math.PI/180,el=VIEW_ELEV_DEG*Math.PI/180,dist=2.8;
d.V=new Vector3D(-Math.Sin(az)*Math.Cos(el),-Math.Cos(az)*Math.Cos(el),Math.Sin(el))*dist;
d.F=Vector3D.Normalize(new Vector3D(0,0,0.3)-d.V);
d.R=Vector3D.Normalize(Vector3D.Cross(d.F,new Vector3D(0,0,1)));
d.U=Vector3D.Cross(d.R,d.F);
double x0=1e9,x1= -1e9,y0=1e9,y1= -1e9,x,y;
for(int lat=0;lat<=90;lat+=15){
for(int lon=0;lon<360;lon+=30){
double a=lat*Math.PI/180,o=lon*Math.PI/180;
raw(d,new Vector3D(Math.Cos(a)*Math.Sin(o),Math.Cos(a)*Math.Cos(o),Math.Sin(a)),out x,out y);
x0=Math.Min(x0,x);
x1=Math.Max(x1,x);
y0=Math.Min(y0,y);
y1=Math.Max(y1,y);
}
}
d.K=Math.Min(gw*0.9/(x1-x0),gh*0.86/(y1-y0));
d.Bx=(x0+x1)/2;
d.By=(y0+y1)/2;
double ds=Math.Min(1,MAX_RANGE/gd_DispRange);
bool zoomed=ds<1;
for(int k=1;k<=4;k++){
double r=k/4.0;
Vector3D prev=new Vector3D(0,r,0);
for(int i=1;i<=48;i++){
double t=i*Math.PI/24;
Vector3D p=new Vector3D(Math.Sin(t)*r,Math.Cos(t)*r,0);
line(L,proj(d,prev),proj(d,p),k==4?d.Lw*1.2f:d.Lw,(k==4?(zoomed?gc_Mid:gc_Fg)*EDGE_OPACITY:gc_Dim)*GRID_OPACITY);
prev=p;
}
}
if(zoomed){
Vector3D prev=new Vector3D(0,ds,0);
for(int i=1;i<=48;i++){
double t=i*Math.PI/24;
Vector3D p=new Vector3D(Math.Sin(t)*ds,Math.Cos(t)*ds,0);
line(L,proj(d,prev),proj(d,p),d.Lw*1.2f,gc_Fg*GRID_OPACITY*EDGE_OPACITY);
prev=p;
}
}
for(int a=0;a<360;a+=45){
double t=a*Math.PI/180;
line(L,proj(d,Vector3D.Zero),proj(d,new Vector3D(Math.Sin(t),Math.Cos(t),0)),d.Lw,gc_Dim*GRID_OPACITY);
}
turretRings(d);
patrolRing(d);
Vector2 tip=proj(d,new Vector3D(0,1.16,0)),bl=proj(d,new Vector3D(-0.08,1.01,0)),br=proj(d,new Vector3D(0.08,1.01,0));
Vector2 bm=(bl+br)/2,u=tip-bm;
L.Add(new MySprite(SpriteType.TEXTURE,"Triangle",(tip+bm)/2,new Vector2(Math.Max(d.Lw*3,(br-bl).Length()),Math.Max(d.Lw*2,u.Length())),
gc_Fg,null,TextAlignment.CENTER,(float)Math.Atan2(u.X,-u.Y)));
baseMark(L,d,proj(d,Vector3D.Zero));
for(int a=0;a<360;a+=10){
Vector3D v=new Vector3D(Math.Sin(a*Math.PI/180),Math.Cos(a*Math.PI/180),0);
line(L,proj(d,v),proj(d,v*(a%30==0?1.06:1.03)),d.Lw,gc_Fg*(a%30==0?0.7f:0.4f));
}
}
private void raw(Display d,Vector3D p,out double x,out double y){
Vector3D q=p-d.V;
double z=Math.Max(0.05,Vector3D.Dot(q,d.F));
x=Vector3D.Dot(q,d.R)/z;
y=Vector3D.Dot(q,d.U)/z;
}
private Vector2 proj(Display d,Vector3D p){
double x,y;
raw(d,p,out x,out y);
return d.C+new Vector2((float)(d.K*(x-d.Bx)),-(float)(d.K*(y-d.By)));
}
private Vector3D toLocal(Vector3D world){
Vector3D v=world-g_Origin;
return new Vector3D(Vector3D.Dot(v,g_Right),Vector3D.Dot(v,g_Fwd),Vector3D.Dot(v,g_Up));
}
private void contacts2D(Display d){
g_Dyn.Clear();
picketMarks(d);
compass(d);
ringLabels(d);
float scale=d.Rad/(float)gd_DispRange;
for(int i=0;i<g_Contacts.Count&&INFO_MODE!=3;i++){
Contact c=g_Contacts[i];
Vector3D w=predict(c),p=toLocal(w);
double hd=Math.Sqrt(p.X*p.X+p.Y*p.Y),k=hd>gd_DispRange?gd_DispRange/hd:1;
Vector2 at=d.C+flat(p)*(float)(k*scale);
float size=Math.Max(d.Lw*6,(float)c.Radius*2*scale);
bool outside=p.Length()>gd_DispRange;
if(!outside){paths(d,c);}
marker(d,c,at,size,outside,scr(d,toLocal(w+c.Vel))-scr(d,p));
label(d,c,at,size,p.Z);
}
}
private void contacts3D(Display d){
g_Dyn.Clear();
picketMarks(d);
compass(d);
ringLabels(d);
for(int i=0;i<g_Contacts.Count&&INFO_MODE!=3;i++){
Contact c=g_Contacts[i];
Vector3D w=predict(c),p=toLocal(w),n=p/gd_DispRange;
double len=n.Length();
if(len>1){n/=len;}
Vector2 at=proj(d,n),ground=proj(d,new Vector3D(n.X,n.Y,0));
Color col=shade(trackColor(c),0.6f);
if(SHOW_GROUND){
line(g_Dyn,ground,at,d.Lw,col);
line(g_Dyn,ground-new Vector2(d.CharW*0.4f,0),ground+new Vector2(d.CharW*0.4f,0),d.Lw,col);
}
float size=Math.Max(d.Lw*6,(float)(c.Radius*2/gd_DispRange*d.K/2.8));
if(len<=1){paths(d,c);}
marker(d,c,at,size,len>1,scr(d,toLocal(w+c.Vel))-scr(d,p));
label(d,c,at,size,p.Z);
}
}
private void marker(Display d,Contact c,Vector2 at,float size,bool outside,Vector2 dir){
Color col=trackColor(c);
bool moving=c.Vel.LengthSquared()>1&&dir.LengthSquared()>1e-6f;
string shape=moving?"Triangle":c.Friend&& !c.Client?"Circle":"SquareSimple";
float rot=moving?(float)Math.Atan2(dir.X,-dir.Y):c.Hostile||c.Client?(float)(Math.PI/4):0;
Vector2 sz=moving?new Vector2(size*0.8f,size*1.4f):c.Hostile||c.Client?new Vector2(size*0.75f,size*0.75f):new Vector2(size,size);
g_Dyn.Add(new MySprite(SpriteType.TEXTURE,shape,at,sz,col,null,TextAlignment.CENTER,rot));
if(c.Client||turretFed(c)){g_Dyn.Add(new MySprite(SpriteType.TEXTURE,"CircleHollow",at,new Vector2(size*2f,size*2f),c.Client?col:TURRET_COLOR));}
if(outside){g_Dyn.Add(new MySprite(SpriteType.TEXTURE,shape,at,sz*0.5f,Color.Black,null,TextAlignment.CENTER,rot));}
}
private Color trackColor(Contact c){
return gd_Now-c.Seen<LIVE_SECONDS?contactColor(c):shade(contactColor(c),DIM_FACTOR);
}
private void ringLabels(Display d){
double nb,lb=135;
if(SHOW_COMPASS&&northBearing(out nb)){
double best=1e9;
for(int j=0;j<4;j++){
double cand=nb+45+90*j,diff=Math.Abs(((cand-135)%360+540)%360-180);
if(diff<best){
best=diff;
lb=cand;
}
}
}
double b=lb*Math.PI/180;
Vector2 at=scr(d,new Vector3D(Math.Sin(b),Math.Cos(b),0)*gd_DispRange);
text(g_Dyn,d,fmtDist(gd_DispRange),at.X+d.CharW*0.35f,at.Y-d.Lh*0.3f,gc_Mid*LABEL_OPACITY,TextAlignment.LEFT,0.8f);
}
private void compass(Display d){
double nb;
if(!SHOW_COMPASS|| !northBearing(out nb)){return;}
string letters="NESW";
for(int k=0;k<4;k++){
double rel=((nb+k*90)%360+360)%360,b=(nb+k*90)*Math.PI/180;
Vector2 at=scr(d,new Vector3D(Math.Sin(b),Math.Cos(b),0)*gd_DispRange*(rel<12||rel>348?0.9:1.1));
text(g_Dyn,d,letters[k].ToString(),at.X,at.Y-d.Lh*0.45f,k==0?gc_Fg:gc_Mid,TextAlignment.CENTER,k==0?1f:0.85f);
}
}
private bool northBearing(out double deg){
deg=0;
if(!gb_Gravity){return false;}
Vector3D n=gb_NorthSet?g_NorthRef:new Vector3D(0,1,0);
n-=g_Up*Vector3D.Dot(n,g_Up);
if(n.LengthSquared()<0.0025){return false;}
deg=Math.Atan2(Vector3D.Dot(n,g_Right),Vector3D.Dot(n,g_Fwd))*180/Math.PI;
return true;
}
private Vector2 flat(Vector3D p){
double a=VIEW_AZ_DEG*Math.PI/180,c=Math.Cos(a),s=Math.Sin(a);
return new Vector2((float)(p.X*c-p.Y*s),-(float)(p.X*s+p.Y*c));
}
private Vector2 scr(Display d,Vector3D local){
if(d.View==1){return proj(d,local/gd_DispRange);}
return d.C+flat(local)*(d.Rad/(float)gd_DispRange);
}
private void paths(Display d,Contact c){
if(!SHOW_PATHS){return;}
Color col=shade(trackColor(c),0.8f);
float sp=d.Lw*5,s=Math.Max(2f,d.Lw*2.2f);
gi_Dots=Math.Max(1,MAX_PATH_DOTS);
Vector3D now=predict(c);
Vector2 a=Vector2.Zero;
for(int i=0;i<c.Trail.Count;i++){
Vector2 q=scr(d,toLocal(c.Trail[i]));
if(i>0){dotted(a,q,sp,s,col);}
a=q;
}
Vector2 here=scr(d,toLocal(now));
if(c.Trail.Count>0){dotted(a,here,sp,s,col);}
if(c.Vel.LengthSquared()>1){dotted(here,scr(d,toLocal(now+c.Vel*COURSE_SECONDS)),sp*1.8f,s,col);}
}
private void dotted(Vector2 a,Vector2 b,float spacing,float s,Color col){
Vector2 v=b-a;
float len=v.Length();
if(len<spacing){return;}
v/=len;
for(float x=spacing;x<=len&&gi_Dots>0&& !budgetLow();x+=spacing,gi_Dots--){
g_Dyn.Add(new MySprite(SpriteType.TEXTURE,"SquareSimple",a+v*x,new Vector2(s,s),col));
}
}
private void label(Display d,Contact c,Vector2 at,float size,double height){
if(INFO_MODE==2){return;}
Color col=trackColor(c);
float bx=at.X+size/2+d.CharW*0.3f,bw=(c.Num.ToString().Length+0.4f)*d.CharW*0.8f;
box(new Vector2(bx-d.CharW*0.15f,at.Y-d.Lh*0.45f),new Vector2(bx+bw-d.CharW*0.15f,at.Y+d.Lh*0.38f),col*0.8f,d);
text(g_Dyn,d,c.Num+(INFO_MODE==5?"":"  "+hgt(height)),at.X+size/2+d.CharW*0.3f,at.Y-d.Lh*0.45f,
col,TextAlignment.LEFT,0.8f);
if(VIEW_DETAILED){
text(g_Dyn,d,cut(c.Name,16)+" "+(int)Math.Round(c.Vel.Length())+"m/s",at.X+size/2+d.CharW*0.3f,
at.Y+d.Lh*0.3f,col,TextAlignment.LEFT,0.7f);
}
}
private void tag(Display d,string s,float x,float y,Color c,bool right){
float w=s.Length*d.CharW,a=right?x-w:x;
g_Dyn.Add(new MySprite(SpriteType.TEXTURE,"SquareSimple",new Vector2(a+w/2,y+d.Lh*0.5f),new Vector2(w+d.CharW*0.6f,d.Lh*1.05f),c*0.15f));
box(new Vector2(a-d.CharW*0.3f,y-d.Lh*0.02f),new Vector2(a+w+d.CharW*0.3f,y+d.Lh*1.03f),c*0.7f,d);
text(g_Dyn,d,s,x,y,c,right?TextAlignment.RIGHT:TextAlignment.LEFT);
}
private void box(Vector2 a,Vector2 b,Color c,Display d){
Vector2 p=new Vector2(b.X,a.Y),q=new Vector2(a.X,b.Y);
line(g_Dyn,a,p,d.Lw,c);
line(g_Dyn,p,b,d.Lw,c);
line(g_Dyn,b,q,d.Lw,c);
line(g_Dyn,q,a,d.Lw,c);
}
private string hgt(double h){
return(h>=0?"^":"v")+fmtDist(Math.Abs(h));
}
private void overlay(Display d){
g_Dyn.Clear();
float x0=d.Off.X+d.CharW*0.5f,x1=d.Off.X+d.Size.X-d.CharW*0.5f,y=d.Off.Y+d.Lh*0.2f;
Vector2 o=d.Off+new Vector2(d.Lw*3),s=d.Size-new Vector2(d.Lw*6);
for(int k=0;k<4;k++){
Vector2 c=o+new Vector2(k%2*s.X,k/2*s.Y);
line(g_Dyn,c,c+new Vector2(k%2==0?d.Lh: -d.Lh,0),d.Lw*1.5f,gc_Fg);
line(g_Dyn,c,c+new Vector2(0,k<2?d.Lh: -d.Lh),d.Lw*1.5f,gc_Fg);
}
if(!d.Big){
box(new Vector2(x0,y)-new Vector2(d.CharW*0.3f,d.Lh*0.1f),new Vector2(x1+d.CharW*0.3f,y+d.Lh*1.1f),gc_Mid*0.6f,d);
line(g_Dyn,new Vector2(x0,d.Off.Y+d.Lh*3.5f),new Vector2(x1,d.Off.Y+d.Lh*3.5f),d.Lw,gc_Mid*0.35f);
line(g_Dyn,new Vector2(x0,d.Off.Y+d.Size.Y-d.Lh*2.5f),new Vector2(x1,d.Off.Y+d.Size.Y-d.Lh*2.5f),d.Lw,gc_Mid*0.35f);
}
text(g_Dyn,d,TITLE+(d.View==1?" // 3D":""),x0,y,gc_Fg,TextAlignment.LEFT,1.1f);
text(g_Dyn,d,"RNG "+fmtDist(MAX_RANGE),x1,y,gc_Fg,TextAlignment.RIGHT,1.1f);
y+=d.Lh*1.2f;
bool fault=gs_Faults.Count>0;
tag(d,fault?gs_FaultShort:gb_Proximity?"PROX "+fmtDist(gd_ProxDist):gb_Running?"TRACKING":"STOPPED",x0,y,
fault||gb_Proximity?FAULT_COLOR:gc_Fg,false);
int patrolling=g_Drones.FindAll(p=>p.Drone==1).Count;
tag(d,"DRONES "+patrolling+"/"+g_Drones.Count,x1,y,gc_Fg,true);
if(ZOOM_AUTO||gb_ZoomNodes||gd_DispRange!=MAX_RANGE){
text(g_Dyn,d,"ZOOM "+fmtDist(gd_DispRange)+(ZOOM_AUTO?" AUTO":gb_ZoomNodes?" NODES":""),x0,y+d.Lh*1.15f,gc_Mid,TextAlignment.LEFT,0.85f);
}
text(g_Dyn,d,(PATROL?"ORBITS "+Math.Max(1,gi_Orbits)+" "+(int)PATROL_ALTITUDE+"m"+(PATTERN=="ORBIT"?"":" R1")+" "+COMMS+(MISSION=="RECON"?"":" "+MISSION):RECALL?"RECALLED "+COMMS:MISSION)
+(FRIENDS?" FRND":"")+(INFO_MODE>0?" "+g_Info[INFO_MODE]:""),
x1,y+d.Lh*1.15f,gc_Mid,TextAlignment.RIGHT,0.85f);
if(gs_Browse.Length>0){
Color bc=missionColor(gs_Browse);
text(g_Dyn,d,"< "+gs_Browse+" "+browseLeft()+" >",(x0+x1)/2,y+d.Lh*2.3f,(int)(gd_Now*2)%2==0?bc:bc*0.4f,TextAlignment.CENTER);
}
float yb=d.Off.Y+d.Size.Y-d.Lh*2.3f,xm=d.Off.X+d.Size.X*(d.Big?0.2f:0.5f);
text(g_Dyn,d,"RINGS "+fmtDist(gd_DispRange/4),xm,yb,gc_Mid,TextAlignment.CENTER);
if(PATROL){text(g_Dyn,d,"ORBITS "+fmtDist(ORBIT_STEP),xm,yb+d.Lh*1.1f,gc_Mid,TextAlignment.CENTER);}
text(g_Dyn,d,"CAMS "+gi_Working+"/"+g_Cams.Count,x0,yb,gi_Working<g_Cams.Count?FAULT_COLOR:gc_Mid,TextAlignment.LEFT);
text(g_Dyn,d,"CONTACTS "+g_Contacts.Count,x1,yb,gc_Mid,TextAlignment.RIGHT);
yb+=d.Lh*1.1f;
text(g_Dyn,d,"RAYS "+gd_Rate.ToString("0.0")+"/s",x0,yb,gc_Mid,TextAlignment.LEFT);
text(g_Dyn,d,"LIVE "+liveCount(),x1,yb,gc_Mid,TextAlignment.RIGHT);
if(!d.Wide){return;}
int cols=(int)((x1-d.ListX)/d.CharW);
float ly=d.Off.Y+d.Hdr+d.Lh*1.1f;
text(g_Dyn,d,"#  RANGE  HEIGHT AGE  NAME",d.ListX,ly,gc_Mid,TextAlignment.LEFT);
for(int i=0;i<g_Contacts.Count;i++){
ly+=d.Lh*1.1f;
if(ly+d.Lh>yb-d.Lh*1.2f){break;}
Contact c=g_Contacts[i];
double h=toLocal(predict(c)).Z,age=gd_Now-c.Seen;
string row=c.Num.ToString().PadRight(3)+fmtDist(c.Dist).PadRight(7)+((h>=0?"^":"v")+fmtDist(Math.Abs(h))).PadRight(7)
+(turretFed(c)?(c.Client?"SHIP":c.Node?"NODE":"TUR"):age<LIVE_SECONDS?"LIVE":(int)age+"s").PadRight(5)+c.Name;
text(g_Dyn,d,row.Length>cols?row.Substring(0,Math.Max(0,cols)):row,d.ListX,ly,age<LIVE_SECONDS?contactColor(c):shade(contactColor(c),0.6f),
TextAlignment.LEFT);
}
}
private void droneList(){
if(gd_Now<BOOT_SECONDS){return;}
for(int i=0;i<g_Lists.Count;i++){
if(g_Lists[i].Closed){continue;}
IMyTextSurface s=g_ListS[i];
Vector2 ch=s.MeasureStringInPixels(g_Sb.Clear().Append('X'),"Monospace",1f),at=(s.TextureSize-s.SurfaceSize)/2+s.SurfaceSize*0.03f;
IMyTextSurfaceProvider tp=g_Lists[i]as IMyTextSurfaceProvider;
bool small= !(g_Lists[i]is IMyTextPanel)&&tp!=null&&tp.SurfaceCount>1;
float k=Math.Min(1.2f,s.SurfaceSize.X*0.94f/((small?51:58)*ch.X)),end=at.Y+s.SurfaceSize.Y*0.94f-ch.Y*k;
if(small){at.Y+=ch.Y*k*0.4f;}
var f=s.DrawFrame();
f.Add(new MySprite(SpriteType.TEXT,"DRONE".PadRight(11)+"STATUS".PadRight(21)+(small?" BAT   HP  DIST M/S":" BAT   HP    DIST M/S VER"),at,null,gc_Mid,"Monospace",TextAlignment.LEFT,k));
foreach(Node p in g_Pickets){
if(p.Drone<0){continue;}
at.Y+=ch.Y*k;
if(at.Y>end){break;}
bool live=picketLive(p);
f.Add(new MySprite(SpriteType.TEXT,cut(p.Name,10).PadRight(11)+cut(p.Text,20).PadRight(21)+pct(p.Battery)+pct(p.Hp)
+(Vector3D.Distance(picketPos(p),g_Origin)/1000).ToString("0.0").PadLeft(5)+(small?"":"km")+(live?(int)p.Vel.Length():0).ToString().PadLeft(4)+(small?"":p.Ver.PadLeft(4)),
at,null,!live?NODE_OFF_COLOR:gd_Now<p.HitUntil||p.Drone==10||p.Drone==11?HOSTILE_COLOR:gc_Fg,"Monospace",TextAlignment.LEFT,k));
}
f.Dispose();
}
}
private string pct(int v){
return(v<0?"-":v+"%").PadLeft(4)+" ";
}
private void buildHits(){
g_HitText.Clear();
g_HitShort.Clear();
g_HitCol.Clear();
g_HitVmg.Clear();
g_HitVmgCol.Clear();
int n=g_Contacts.Count;
hitLine("RADAR HITS  "+n+(n==1?" contact":" contacts"),"HITS "+n,gc_Fg,"",gc_Fg);
hitLine("","",gc_Fg,"",gc_Fg);
hitLine("No  T  RANGE    BRG   HEIGHT  VMG   LAST","No T RANGE   BRG  VMG",gc_Mid,"",gc_Fg);
if(n==0){hitLine("  none","none",gc_Fg,"",gc_Fg);}
for(int i=0;i<n;i++){
Contact c=g_Contacts[i];
double age=gd_Now-c.Seen;
bool live=age<LIVE_SECONDS,arrow=c.Towards&&(int)gd_Now%2==0;
char sym=c.Hostile?'X':c.Client?'C':c.Friend?'F':'N';
string num=c.Num.ToString(),rng=fmtDist(c.Dist),brg=((int)Math.Round(c.Bearing)%360).ToString("000");
string hgt=(c.Height>=0?"^":"v")+fmtDist(Math.Abs(c.Height));
int v=(int)Math.Round(c.Vmg);
Color col=live?contactColor(c):shade(contactColor(c),0.55f);
Color vcol=v>0?VMG_CLOSING_COLOR:v<0?VMG_OPENING_COLOR:gc_Mid;
hitLine(num.PadRight(4)+sym+(arrow?"->":"  ")+rng.PadRight(9)+brg+"   "+hgt.PadRight(8)+"      "
+(turretFed(c)?(c.Client?"SHIP":c.Node?"NODE":"TURRET"):live?"LIVE":fmtAge(age)),
num.PadRight(3)+sym+(arrow?">":" ")+rng.PadRight(8)+brg+(turretFed(c)?(c.Node?"n":"t"):live?" ":"?")+" ",
col,v>0?"+"+v:v.ToString(),live?vcol:shade(vcol,0.55f));
if(HITS_NAMES&&c.Name.Length>0){hitLine("    "+cut(c.Name,34),"   "+cut(c.Name,18),col,"",gc_Fg);}
}
}
private void hitLine(string text,string shortText,Color col,string vmg,Color vmgCol){
g_HitText.Add(text);
g_HitShort.Add(shortText+new string(' ',vmg.Length));
g_HitCol.Add(col);
g_HitVmg.Add(vmg);
g_HitVmgCol.Add(vmgCol);
}
private void drawHitsOn(Display d){
IMyTextSurface s=d.Sur;
Vector2 pad=s.SurfaceSize*HITS_PADDING/100f,size=s.SurfaceSize-pad*2;
Vector2 pos=(s.TextureSize-s.SurfaceSize)/2f+pad;
Vector2 ch=s.MeasureStringInPixels(g_Sb.Clear().Append('X',10),"Monospace",1f);
ch.X/=10;
List<string>lines=g_HitText;
float scale;
if(d.Font>0){
scale=d.Font;
if(longest(lines)*ch.X*scale>size.X){lines=g_HitShort;}
}else{
scale=Math.Min(HITS_FONT_SIZE,size.X/(longest(lines)*ch.X));
if(scale<HITS_MIN_FONT_SIZE){
lines=g_HitShort;
scale=Math.Max(0.1f,Math.Min(HITS_FONT_SIZE,size.X/(longest(lines)*ch.X)));
}
}
float lh=ch.Y*scale;
int fit=(int)(size.X/(ch.X*scale)),rows=Math.Max(1,(int)(size.Y/lh)),row=0;
var frame=s.DrawFrame();
if(gb_Proximity){
string prox=gd_ProxDist.ToString("0"),warn="*** PROX WARNING "+prox+" m ***";
if(warn.Length>fit){warn="PROX "+prox+" m";}
hitSprite(frame,warn,pos+new Vector2(size.X/2f,0),scale,FAULT_COLOR,TextAlignment.CENTER);
row++;
}
for(int k=0;k<lines.Count&&row<rows;k++,row++){
Vector2 at=pos+new Vector2(0,row*lh);
if(row==rows-1&&k<lines.Count-1){
int more=0;
for(int j=k;j<g_HitVmg.Count;j++){
if(g_HitVmg[j].Length>0){more++;}
}
if(more>0){
hitSprite(frame,"+"+more+" more",at,scale,gc_Mid,TextAlignment.LEFT);
break;
}
}
hitSprite(frame,lines[k],at,scale,g_HitCol[k],TextAlignment.LEFT);
if(g_HitVmg[k].Length>0){
int col=lines==g_HitShort?VMG_COL_SHORT:VMG_COL;
hitSprite(frame,g_HitVmg[k],at+new Vector2(col*ch.X*scale,0),scale,g_HitVmgCol[k],TextAlignment.LEFT);
}
}
frame.Dispose();
}
private void hitSprite(MySpriteDrawFrame frame,string text,Vector2 at,float scale,Color col,TextAlignment align){
frame.Add(new MySprite(SpriteType.TEXT,text,at,null,col,"Monospace",align,scale));
}
private int longest(List<string>lines){
int n=1;
for(int i=0;i<lines.Count;i++){n=Math.Max(n,lines[i].Length);}
return n;
}
private string cut(string s,int len){
return s.Length>len?s.Substring(0,len):s;
}
private string fmtAge(double sec){
return sec>=60?(sec/60).ToString("0.0")+"min":sec.ToString("0")+"s";
}
private bool alertBlock(IMyTerminalBlock b,string tag){
if(b is IMyLightingBlock||b is IMySoundBlock||b is IMyTimerBlock){return true;}
gs_ScreenWarn.Add(b.CustomName+": "+tag+" only works on lights, sound blocks and timer blocks");
return false;
}
private void addAlert(List<Alert>list,IMyTerminalBlock b){
Alert al=g_CloseAlerts.Find(a=>a.Block==b);
if(al==null){
al=new Alert();
al.Block=b;
}
al.Dist=ALERT_CLOSE_DISTANCE;
string[]lines=b.CustomData.Split('\n');
for(int i=0;i<lines.Length;i++){
double v;
if(double.TryParse(lines[i].Trim(),out v)&&v>0){
al.Dist=v;
break;
}
}
list.Add(al);
}
private bool alertWho(Contact c){
string w=ALERT_WHO.ToUpper();
if(w.StartsWith("HOS")){return c.Hostile;}
if(w.StartsWith("ALL")){return true;}
return!c.Friend;
}
private void checkAlerts(){
gb_Proximity=false;
if(gb_NewPending){
gb_NewPending=false;
for(int i=0;i<g_ContactAlerts.Count;i++){fireBlock(g_ContactAlerts[i],null);}
}
if(g_CloseAlerts.Count==0){return;}
double nearest=double.MaxValue;
for(int i=0;i<g_Contacts.Count;i++){
Contact c=g_Contacts[i];
if(gd_Now-c.Seen<=ALERT_HOLD_SECONDS&&alertWho(c)){nearest=Math.Min(nearest,c.Dist);}
}
gd_ProxDist=nearest;
for(int i=0;i<g_CloseAlerts.Count;i++){
Alert al=g_CloseAlerts[i];
if(nearest<=al.Dist&&al.Armed){
al.Armed=false;
fireBlock(al.Block,al);
}else if(nearest>al.Dist*1.1){
al.Armed=true;
}
gb_Proximity|= !al.Armed;
}
}
private void fireBlock(IMyTerminalBlock b,Alert al){
if(b.Closed|| !b.IsFunctional){return;}
if(b is IMyLightingBlock){
((IMyLightingBlock)b).Enabled=true;
}else if(b is IMySoundBlock){
if(al!=null&&ALERT_BEEPS>1){
al.Beeps=ALERT_BEEPS+1;
al.NextBeep=gd_Now;
gb_Beeping=true;
}else{
((IMySoundBlock)b).Play();
}
}else if(b is IMyTimerBlock){
((IMyTimerBlock)b).StartCountdown();
}
}
private void runBeeps(){
if(!gb_Beeping){return;}
gb_Beeping=false;
for(int i=0;i<g_CloseAlerts.Count;i++){
Alert al=g_CloseAlerts[i];
if(al.Beeps<=0){continue;}
gb_Beeping=true;
if(gd_Now<al.NextBeep){continue;}
IMySoundBlock snd=al.Block as IMySoundBlock;
if(snd==null||snd.Closed){
al.Beeps=0;
continue;
}
snd.Stop();
if(--al.Beeps>0){snd.Play();}
al.NextBeep=gd_Now+ALERT_BEEP_SECONDS;
}
}
private Color contactColor(Contact c){
return c.Hostile?HOSTILE_COLOR:c.Friend?FRIEND_COLOR:NEUTRAL_COLOR;
}
private Color shade(Color c,float k){
return new Color((int)(c.R*k),(int)(c.G*k),(int)(c.B*k));
}
private string fmtDist(double m){
return m<1000?(int)m+"m":(m/1000).ToString("0.0")+"km";
}
private void line(List<MySprite>L,Vector2 a,Vector2 b,float w,Color c){
Vector2 v=b-a;
float len=v.Length();
if(len<0.5f){return;}
L.Add(new MySprite(SpriteType.TEXTURE,"SquareSimple",(a+b)/2,new Vector2(len+w*0.5f,w),c,null,TextAlignment.CENTER,
(float)Math.Atan2(v.Y,v.X)));
}
private void circle(List<MySprite>L,Vector2 c,float r,int n,float w,Color col){
Vector2 prev=c+new Vector2(0,-r);
for(int i=1;i<=n;i++){
double t=i*2*Math.PI/n;
Vector2 p=c+new Vector2((float)Math.Sin(t)*r,-(float)Math.Cos(t)*r);
line(L,prev,p,w,col);
prev=p;
}
}
private void text(List<MySprite>L,Display d,string t,float x,float y,Color c,TextAlignment al,float sc=1f){
MySprite sp=MySprite.CreateText(t,"Monospace",c,d.Ts*sc,al);
sp.Position=new Vector2(x,y);
L.Add(sp);
}
string gs_Title,gs_DroneLine="";
private string title(){
IMyTextSurface s=Me.GetSurface(0);
float w=s.MeasureStringInPixels(new StringBuilder("X"),s.Font,s.FontSize).X;
int cols=(int)(s.SurfaceSize.X*(1-s.TextPadding/50)/Math.Max(1,w));
string r="";
foreach(string l in new[]{"SMGRad","Regional Defense System R1","Base Script "+VERSION}){r+=new string(' ',Math.Max(0,(cols-l.Length)/2))+l+"\n";}
return r;
}
private string buildEcho(){
if(gs_Title==null){gs_Title=title();}
StringBuilder sb=g_Sb.Clear().Append(gs_Title);
sb.Append(gb_Running?"Running "+"|/-\\"[gi_Spin++ %4]:"Stopped").Append('\n');
for(int i=0;i<gs_Faults.Count;i++){sb.Append("Error: ").Append(gs_Faults[i]).Append('\n');}
if(gs_ArgErr.Length>0){sb.Append("Error: ").Append(gs_ArgErr).Append('\n');}
for(int i=0;i<gs_Warnings.Count;i++){sb.Append(gs_Warnings[i].StartsWith("Missing")?"":"Warn: ").Append(gs_Warnings[i]).Append('\n');}
sb.Append("Contacts: ").Append(g_Contacts.Count).Append(" (").Append(liveCount()).Append(" live)\n");
if(g_CloseAlerts.Count+g_ContactAlerts.Count>0){
sb.Append("Alerts: ").Append(g_CloseAlerts.Count).Append(" close").Append(gb_Proximity?" (PROX "+fmtDist(gd_ProxDist)+")":"")
.Append(", ").Append(g_ContactAlerts.Count).Append(" new contact\n");
}
sb.Append("Range: screens ").Append(fmtDist(MAX_RANGE)).Append(", lock rays to ").Append(fmtDist(TRACK_RANGE)).Append(", ")
.Append(gd_Rate.ToString("0.0")).Append(" rays/s\n");
if(gs_Browse.Length>0){sb.Append("Browsing: ").Append(gs_Browse).Append(", sets in ").Append(browseLeft()).Append(" s\n");}
sb.Append("Mission: ").Append(MISSION+", ").Append(PATROL?Math.Max(1,gi_Orbits)+" orbits "+fmtDist(ORBIT_STEP)+" apart, "+PATROL_ALTITUDE
+" m above the ground, "+PATROL_SPEED+" m/s, "+PATTERN+", comms "+COMMS:"comms "+COMMS)
.Append('\n');
if(g_Pickets.Count>0){
int live=0,alert=0,tgt=0;
for(int i=0;i<g_Pickets.Count;i++){
if(picketLive(g_Pickets[i])){
live++;
tgt+=g_Pickets[i].Targets;
if(g_Pickets[i].Status>0){alert++;}
}
}
sb.Append("Nodes: ").Append(live).Append(" online (").Append(alert).Append(" damaged / attacked), ").Append(g_Pickets.Count-live)
.Append(" offline, ").Append(tgt).Append(" targets, ").Append(gi_HandOffs).Append(" handed off\n");
}
gs_DroneLine="";
if(g_Drones.Count>0){
StringBuilder dl=new StringBuilder();
for(int i=0;i<g_Drones.Count;i++){
Node p=g_Drones[i];
dl.Append(i==0?"":", ").Append(p.Name).Append(" v").Append(p.Ver).Append(' ').Append(droneState(p)).Append(p.Agl>=0?" "+(int)p.Agl+"m":"")
.Append(p.Drone==1?" "+p.Speed.ToString("0")+"m/s":"").Append(p.Hp>=0?" HP"+p.Hp+"%":"");
}
gs_DroneLine=dl.ToString();
sb.Append("Drones: ").Append(g_Drones.Count).Append(" online; ").Append(gi_Orders).Append(" orders sent, ").Append(g_Docks.Count).Append(" connectors\n");
}
if(g_Lasers.Count>0){sb.Append("Lasers: ").Append(g_Lasers.Count).Append(", ").Append(g_Lasers.FindAll(a=>a.Status==MyLaserAntennaStatus.Connected).Count).Append(" connected\n");}
if(g_Links.Count>0){sb.Append("Clients: ").Append(g_Links.Count).Append('\n');}
if(g_Turrets.Count>0){sb.Append("Turrets: ").Append(g_Turrets.Count).Append(" (").Append(gi_TurretTargets).Append(" with a target)\n");}
if(g_Lights.Count>0){
sb.Append("Searchlights: ").Append(g_Lights.Count).Append(gs_LightText.Length>0?", pointing at "+gs_LightText:", idle").Append('\n');
}
double nbe;
sb.Append("Frame: ").Append(g_Ctrl!=null?g_Ctrl.CustomName:"programmable block")
.Append(g_Ctrl==null?", no gravity reading (tag a remote control "+TAG+" for the compass)":gb_Gravity?", in gravity":", no gravity");
if(northBearing(out nbe)){sb.Append(", north ").Append(((nbe+360)%360).ToString("000")).Append(gb_NorthSet?" (set)":"");}
sb.Append('\n');
sb.Append("Lines: track ").Append(SHOW_PATHS?"ON":"OFF").Append(", ground ").Append(SHOW_GROUND?"ON":"OFF")
.Append("; info ").Append(g_Info[INFO_MODE]).Append(FRIENDS?"; friends ON, last scan hit: "+gs_Scan:"").Append('\n');
sb.Append("Cams: ").Append(gi_Working).Append(" working (up ").Append(gi_CamUp).Append(", side ").Append(gi_CamSide)
.Append(", down ").Append(gi_CamDown).Append(")\n");
sb.Append("Load: ").Append(gd_AvgMs.ToString("0.00")).Append(" ms, peak ").Append(gi_PeakInstr).Append('/').Append(Runtime.MaxInstructionCount);
return sb.ToString();
}
private void setupPbScreen(){
IMyTextSurface s=Me.GetSurface(0);
s.ContentType=ContentType.TEXT_AND_IMAGE;
s.Font="Monospace";
s.FontSize=0.7f;
s.FontColor=gc_Fg;
s.BackgroundColor=Color.Black;
}
