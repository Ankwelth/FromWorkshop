/*
Kaien fly by with rotor manager and vtol script v2.0

custom data sample for son ship:

sonCode=1st     
stAName=Antenna fcs     
CockpitNameTag=R_FORWARD  
LCDNameTag=Text panel fcs     
CamerasNameTag=R_LIDAR
flyByDistance=0     
upMode=true     
flyByOffsetDirection=LEFT    
flyByForwardDistance=250     
flyByUpDistance=0    
dockingForward=FORWARD     
dockingUp=UP     
dockingLeftDistance=0
dockingUpDistance=-33.5
dockingForwardDistance=61.5    
dockingApproach=DOWN     
dockingApproachDistance=40 
dockingApproachDistanceLeft=0
dockingApproachDistanceUp=-53.5
dockingApproachDistanceForward=61.5
soundBlockNameTag=Sound Block fcs

custom data sample for mother ship

motherCode=1st 
stAName=Antenna fcs 
CockpitNameTag=Flight Seat 3 
LCDNameTag=LCD Panel fcs 
CamerasNameTag=R_LIDAR_OC 
homingTurretName=R_FORWARD_OC 
useTurretAsAimer=true 
ScanRange=15000 
liFcsSearchGroupName=Li-fcs-search-G 
liFcsLockGroupName=Li-fcs-lock-G 
macAV=0.005


*/

/*
===================== 【MEA】出品 —— FCS武器控制系统v6.0 ===================
【安装方法】
1、安装一个编程块，将此脚本复制进去，或者直接从工坊订阅脚本中使用。
2、按照下列【方块命名规则】填写好所需的方块

【使用方法】
编程块包含了一些指令用于控制，每一个指令都是一个特定的文字，例如“AIM”。你可以在驾驶舱的快捷栏中，将编程块拖拽到底部的快捷栏，并选择运行，这时候会提示输入指令，把这个指令输入进来即可对编程块进行控制。
指令包括（注意区分大小写）：
【ONOFF】 —— 火控雷达的总开关，开启时进入搜索状态，搜索到目标自动锁定，然后才能使用后续的瞄准和开火功能。如果你锁定了一个错误的目标，你可以再运行一次这个指令使它关闭，它会清空之前锁定的目标并重新进入搜索状态
【LOCK】 —— 精确锁定指令，这不是一个开关指令，而是一个一次性的指令。当下达这个指令的瞬间，程序会控制AccurateLockCamera这个摄像头单独向它的正前方发射一束激光，当激光碰撞到目标网格上的某个块，程序会立刻记录这个碰撞点。
这时打开自动瞄准，程序会瞄准这个记录的精确点而不是默认的目标中心。这个模式可以用来锁定敌人的武器或者应付形状不规则的敌人。这个锁定的碰撞点是会随着目标的运动和朝向改变而修正的。
当精确锁定发射的激光没有碰撞到目标，则判定失败，你可以再次执行精确锁定指令。当精确锁定成功，LCD上会显示。
【AIM】 —— 自动瞄准，这是一个常态开关，在系统关闭的时候你也可以打开它，这样一旦锁定到目标它会立即瞄准。
【FIRE】 —— 自动开火，也是一个常态开关。一旦已锁定目标进入设定的射程即刻触发开火定时块，每秒钟触发60次。因此请设定开火定时块的动作为，武器射击一次。
【SPEED】 —— 速度匹配，也是一个常态开关。当开启时，一旦有锁定目标，立刻控制飞船的推进器与目标进行速度匹配。无论自己是否指向目标，速度都可以有效匹配。在攻击匀速目标时，速度匹配一旦完成，与目标就处于相对静止状态，武器直射即可命中准心
【更新说明】
*/

//方块命名规则
string CockpitNameTag = "Cockpit"; 					//必须。一个，主控座椅或者远程控制块的名字，它的指向代表飞船的指向
string LCDNameTag = "FCS_LCD"; 							//必须。一个或多个，LCD面板的名字，它用来指示现在的状态
string AutoFireTimerNameTag = "FireTimer"; 			//非必须。一个，定时块的名字，将它的动作设定为武器射击一次，当程序启动自动开火并且目标进入射程时它会自动触发定时块来实现开火
string AccurateLockCameraNameTag = "Lock_Cam";		//非必须。一个，精确锁定用的摄像头的名字
string CamerasNameTag = "";							//非必须。数个，充当雷达的摄像头的名字，当你需要指定哪些摄像头用来充当锁定雷达的时候，请填写此名字，程序会寻找【包含】这个名字的所有摄像头，并不需要完全匹配。
//如果没有设定充当雷达的摄像头名字的时候，程序会按类型检索所有连接的摄像头，并排除精确锁定用摄像头（如果有的话）。
//不用担心摄像头的安装方向，程序会根据锁定目标的方位来使用合适的摄像头发射激光锁定。尽量让6个面都有摄像头，这样更不容易丢失，摄像头的数量越多对距离远的敌人锁定效果越好。
//建议：要锁定2000米距离内的目标，至少保证面对目标的那个面有5个以上摄像头
string GyroscopesNameTag = "";						//非必须。数个，瞄准用的陀螺仪的名字。当你设定了这个名字，程序会使用所有包含这个名字的陀螺仪，如果不设定，程序会按类型使用所有陀螺仪。这些陀螺仪用于自动瞄准目标
string ThrustsNameTag = "";							//非必须。数个，推进器名字。当你设定了这个名字，程序会使用所有包含这个名字的推进器，如果不设定，程序会按类型使用所有推进器。这些推进器用于与目标速度匹配
string soundBlockNameTag = "FCSFoundSound";
string homingTurretName = "R_FORWARD_OC";
string gcTargetPanelName = "LCD Panel GC Target";

// ========================== 可自定义的参数，这些参数你可以根据自己的需要来修改 ======================

double Weapon_1_BulletInitialSpeed = 400; //武器1，子弹初速度，加特林机枪的默认子弹初速度是400
double Weapon_1_BulletAcceleration = 0; //武器1，子弹加速度，加特林机枪默认子弹加速度是0
double Weapon_1_BulletMaxSpeed = 400; //武器1，子弹最大速度，加特林机枪默认最大速度是400

double Weapon_2_BulletInitialSpeed = 100; //武器2，子弹初速度，火箭弹默认初速度是100
double Weapon_2_BulletAcceleration = 600; //武器2，子弹加速度，火箭弹默认加速度是600
double Weapon_2_BulletMaxSpeed = 700; //武器2，子弹最大速度，火箭弹默认最大速度是700
double AutoFireRange = 950; //自动开火距离，根据激光碰撞点计算出的最小距离判定，当与目标距离小于这个值的时候自动一直触发开火定时块，因此需要设定开火定时块的动作为“武器组射击一次”
double ScanRange = 2000; //搜索阶段扫描距离，距离越大需要的摄像头越多，每个摄像头每秒钟可扫描2km距离
double AimRatio = 1; //瞄准力度，力度越大瞄准得越快，正常范围0到1，可以大于1
double maxAV = 1;
double QERatio = 1; //自动瞄准时QE按键的滚转力度，范围0到1
bool excludeFriendly = true;
bool useTurretAsAimer = false;
string liFcsSearchGroupName = "Li-fcs-search-G";
string liFcsLockGroupName = "Li-fcs-lock-G";
int AimOnConfig = 1;
string rulerProjectorName = "Projector Ruler";
double shipWidth = 100;
double shipHeight = 40;
double shipLength = 180;

//陀螺仪瞄准的PID控制系数
int Aim_PID_T = 5; //PID 采样周期（单位：帧），周期越小效果越好，但太小的周期会让积分系数难以发挥效果
double AimPID_P = 0.8; //比例系数：可以理解为整个PID控制的总力度，建议范围0到1.2，1是完全出力。
double AimPID_I = 3; //积分系数：增加这个系数会让静态误差增加（即高速环绕误差），但会减少瞄准的震荡。反之同理
double AimPID_D = 20; //微分系数：增加这个系数会减少瞄准的震荡幅度，但会加剧在小角度偏差时的震荡幅度。反之同理

// --------- 目标阵营选择，选中请设为true，不选中请设为false ---------
bool Target_Enemies = true; //是否锁定敌对目标
bool Target_NoOwnership = true; //是否锁定无人所属的目标
bool Target_Owner = true; //是否锁定自己归属的目标（包括自己）
bool Target_FactionShare = true; //是否锁定同盟派系
bool Target_Neutral = false; //是否锁定自然目标（小行星、星球）

// ========================= 自定义参数结束 ，以下是程序本体，不会使用的玩家请勿修改 ===================================

IMySoundBlock FoundSoundBlock;

//开关变量
bool ScanOnOff;
int AimOnOff;
bool AutoFireOnOff;
bool SpeedOnOff;
int WeaponType;
bool rulerOn = false;

int t;
bool init = false;
string Debug;

Vector3D flyByAimPosition = new Vector3D(0,0,0);
bool needFlyByAim = false;
List<IMyTerminalBlock> liFcsSearchList = new List<IMyTerminalBlock>();
List<IMyTerminalBlock> liFcsLockList = new List<IMyTerminalBlock>();
IMyTextPanel gcTargetPanel = null;
IMyTerminalBlock rulerProjector = null;
List<IMyTerminalBlock> rotors = new List<IMyTerminalBlock>();

Program()
{
Runtime.UpdateFrequency = UpdateFrequency.Update1;
}

int takeOffMode = 0;
long takeOffStart = 0;

void Main(string arguments, UpdateType updateType)
{
//初始化部分
Debug = "系统正常";
if(!init)
{
ProcessCustomConfiguration();
GetBlocks();
return;
}
if(notDocked()) NavigationInfoUpdata(true);//运动信息初更新
List<IMyTerminalBlock> welderList;

switch (arguments)
{
case ("ONOFF"):
ScanOnOff = !ScanOnOff;
if(!ScanOnOff)
{
HaveFoundTarget = false;
PlayAction(FoundSoundBlock, "StopSound");
PlayActionList(liFcsSearchList, "OnOff_Off");
PlayActionList(liFcsLockList, "OnOff_Off");
HaveAccurateLock = false;
LockTarget = new MyDetectedEntityInfo();
FoundObjectInfo = new MyDetectedEntityInfo();
AccurateLockPositionToTarget = new Vector3D();
} else {
PlayActionList(liFcsSearchList, "OnOff_On");
}
break;
case ("LOCK"):
AccurateLock();
break;
case ("AIM"):
if (AimOnOff == 0) AimOnOff = AimOnConfig;
else {
AimOnOff = 0;
SetGyroOverride(false);
}

break;
case ("FIRE"):
AutoFireOnOff = !AutoFireOnOff;
break;
case ("Weapon"):
WeaponType = (WeaponType == 0 ? 1 : 0);
break;
case ("SPEED"):
SpeedOnOff = !SpeedOnOff;
if (!SpeedOnOff) {
for (int i = 0; i < thrusters.Count; i++) {
PlayAction(thrusters[i], "OnOff_On");
thrusters[i].SetValue("Override", 0f);
}
}
break;
case ("FLYBY"):
if (sonCode == null) break;
flyByOn = !flyByOn;
if (flyByOn) {
isSetup = false;
dockingOn=false;
setDampenersOverride(Cockpit, false);
PlayActionList(thrusters, "OnOff_On");
turnOn = true;
PlayActionList(connectors, "OnOff_Off");
PlayActionList(landingGears, "OnOff_Off");
}
if (!flyByOn) {
setDampenersOverride(Cockpit, true);
for (int i = 0; i < thrusters.Count; i++) {
PlayAction(thrusters[i], "OnOff_On");
thrusters[i].SetValue("Override", 0f);
}
PlayActionList(connectors, "OnOff_On");
PlayActionList(landingGears, "OnOff_On");
SetGyroOverride(false);
}
break;
case ("FLYBYON"):
if (motherCode != null) {
isSetup = false;
IMyRadioAntenna ant = GridTerminalSystem.GetBlockWithName(stAName) as IMyRadioAntenna;
ant.TransmitMessage(motherCode+":FLYBYON");
}

break;
case ("DOCKING"):
if (sonCode == null) break;
dockingOn = !dockingOn;
if (dockingOn) {
flyByOn=false;
setDampenersOverride(Cockpit, false);
PlayActionList(thrusters, "OnOff_On");
turnOn = true;
PlayActionList(connectors, "OnOff_On");
PlayActionList(landingGears, "OnOff_On");
}
if (!dockingOn) {
for (int i = 0; i < thrusters.Count; i++) {
setDampenersOverride(Cockpit, true);
PlayAction(thrusters[i], "OnOff_On");
thrusters[i].SetValue("Override", 0f);
}
PlayActionList(connectors, "OnOff_On");
PlayActionList(landingGears, "OnOff_On");
SetGyroOverride(false);
}
break;
case ("DOCKINGON"):
if (motherCode != null) {
IMyRadioAntenna ant = GridTerminalSystem.GetBlockWithName(stAName) as IMyRadioAntenna;
ant.TransmitMessage(motherCode+":DOCKINGON");
}
break;
case ("LOADMISSILE"):
welderList = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType<IMyShipWelder> (welderList);
PlayActionList(welderList, "OnOff_On");
break;
case ("FIREMISSILE"):
welderList = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType<IMyShipWelder> (welderList);
PlayActionList(welderList, "OnOff_Off");
List<IMyTerminalBlock> timerList = new List<IMyTerminalBlock>();
GridTerminalSystem.SearchBlocksOfName("Timer Block Miss", timerList);
PlayActionList(timerList, "TriggerNow");
break;
case ("LOADMISSILEON"):
if (motherCode != null) {
IMyRadioAntenna ant = GridTerminalSystem.GetBlockWithName(stAName) as IMyRadioAntenna;
ant.TransmitMessage(motherCode+":LOADMISSILEON");
}
break;
case ("FIREMISSILEON"):
if (motherCode != null) {
IMyRadioAntenna ant = GridTerminalSystem.GetBlockWithName(stAName) as IMyRadioAntenna;
ant.TransmitMessage(motherCode+":FIREMISSILEON");
}
break;
case "DETRANSON":
if (motherCode != null) {
IMyRadioAntenna ant = GridTerminalSystem.GetBlockWithName(stAName) as IMyRadioAntenna;
ant.TransmitMessage(motherCode+":DETRANSON");
}
break;
case "TRANSON":
if (motherCode != null) {
IMyRadioAntenna ant = GridTerminalSystem.GetBlockWithName(stAName) as IMyRadioAntenna;
ant.TransmitMessage(motherCode+":TRANSON");
}
break;
case "RULER":
setRulerOnOff(!rulerOn);
break;
case "RESET":
init = false;
break;
case "TAKEOFF":
if (takeOffMode == 0) {
if (sonCode == null) break;
isApproach=true;
isSetup = false;
dockingOn=false;
setDampenersOverride(Cockpit, false);
turnOn = false;
PlayActionList(landingGears, "Unlock");
PlayActionList(landingGears, "OnOff_Off");
PlayActionList(connectors, "Unlock");
PlayActionList(connectors, "OnOff_Off");
takeOffStart = t;
takeOffMode = 1;
}
break;
default:
if (sonCode == null) break;
if(arguments != "") {
ParseMaintainSpeed(arguments);
}
break;
}

if (takeOffMode == 1 && t > takeOffStart + 60) {
PlayActionList(thrusters, "OnOff_On");
turnOn = true;
List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType<IMyReflectorLight>(blocks);
FilterSameGrid(Me.CubeGrid, ref blocks);
PlayActionList(blocks, "OnOff_On");
flyByOn = true;
ScanOnOff = true;
AimOnOff = 1;
AutoFireOnOff = true;
takeOffMode = 0;
}

t++;

if(ScanOnOff)
{
ActiveScan();
}

if(AimOnOff != 0 && HaveFoundTarget && ScanOnOff)
{
AimTarget();
} else {
SetGyroOverride(false);
}

if(AutoFireOnOff)
{
AutoFire();
}

if(HaveFoundTarget && SpeedOnOff)
{
SpeedMatch();
}
//输出指令和目标
//CustomDataEcho();

// 主循环控制速度
if (motherCode != null) {
sendSignal();
}
if (sonCode != null) {
if(notDocked()) MaintainSpeed();
}

ShowLCD();
if(notDocked()) NavigationInfoUpdata(false);//运动信息末更新
else {
if ( dockingOn && (notDocked() == false) ) {
PlayActionList(landingGears, "Lock");
PlayActionList(connectors, "Lock");
PlayActionList(thrusters, "OnOff_Off");
SetGyroOverride(false);
List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType<IMyReflectorLight>(blocks);
FilterSameGrid(Me.CubeGrid, ref blocks);
PlayActionList(blocks, "OnOff_Off");
turnOn = false;
dockingOn = false;
}
}

// turning
if (flyByOn || dockingOn || AimOnOff != 0) {
setRulerOnOff(false);
}
if (rulerOn) {
if (homingTurret!=null){
Vector3D direction;
Vector3D.CreateFromAzimuthAndElevation(homingTurret.Azimuth, homingTurret.Elevation, out direction);
if (Math.Abs(homingTurret.Azimuth) > 0.02f) {
SetGyroYaw(-30*homingTurret.Azimuth);
} else {
SetGyroYaw(0);
}
if (Math.Abs(homingTurret.Elevation) > 0.02f) {
SetGyroPitch(30*homingTurret.Elevation);
} else {
SetGyroPitch(0);
}
SetGyroOverride(true);
}
}


Main_RT(arguments, updateType);
Main_VT();
}

Vector3D CalculateTurretViewVector(IMyLargeTurretBase turret)
{
Vector3D direction;
Vector3D.CreateFromAzimuthAndElevation(turret.Azimuth, turret.Elevation, out direction);

return Vector3D.TransformNormal(direction, turret.WorldMatrix);
}

MyDetectedEntityInfo FoundObjectInfo;//被动搜索目标
MyDetectedEntityInfo LockTarget;//已锁定的目标
int ScanRecordTime;
int nowcamerai;
bool HaveFoundTarget;
bool HaveAccurateLock;
int offsetAngleCount = 0;
void ActiveScan()
{
if(!HaveFoundTarget)
{
var offset = (offsetAngleCount % 10 - 5) / 100d;
Vector3D direction;
if (homingTurret == null) {
direction = Vector3D.Normalize(Cockpit.WorldMatrix.Forward + offset * Cockpit.WorldMatrix.Up);
} else {
if (homingTurret.HasTarget) {
direction = CalculateTurretViewVector(homingTurret);
} else {
if (flyByOn) {
direction = Vector3D.Normalize(Cockpit.WorldMatrix.Forward + offset * Cockpit.WorldMatrix.Up);
} else {
if(useTurretAsAimer) {
direction = CalculateTurretViewVector(homingTurret);
} else {
direction = Vector3D.Normalize(Cockpit.WorldMatrix.Forward);
}
}
}
}

Vector3D aimPoint = Cockpit.GetPosition() + (direction * ScanRange);//计算瞄准点
List<IMyTerminalBlock> RightAngleCameras = GetRightAngleCameras(Cameras, aimPoint);//获取方向正确的摄像头数量
if(nowcamerai >= RightAngleCameras.Count)
{nowcamerai=0;}

double ScanSpeed = (RightAngleCameras.Count*2000)/(ScanRange*60);//每个循环可用于扫描的摄像头个数

if(ScanSpeed > 1)//每循环可扫描多个
{
for(int i = 1; i < ScanSpeed; i ++)
{
IMyCameraBlock camera = RightAngleCameras[nowcamerai] as IMyCameraBlock;
FoundObjectInfo = camera.Raycast(aimPoint);
offsetAngleCount ++;
nowcamerai += 1;
if(nowcamerai >= RightAngleCameras.Count)
{nowcamerai=0;}
}
}
else
{
if(t%Math.Round(1/ScanSpeed,0)==0)
{
IMyCameraBlock camera = RightAngleCameras[nowcamerai] as IMyCameraBlock;
FoundObjectInfo = camera.Raycast(aimPoint);
offsetAngleCount ++;
nowcamerai += 1;
}
}
if(!FoundObjectInfo.IsEmpty())
{
if (!excludeFriendly || IsNotFriendly(FoundObjectInfo)) {
ScanRecordTime = t;
LockTarget = FoundObjectInfo;
HaveFoundTarget = true;
PlayAction(FoundSoundBlock, "PlaySound");
PlayActionList(liFcsSearchList, "OnOff_Off");
PlayActionList(liFcsLockList, "OnOff_On");
}
}
}
else
{
Vector3D lidarHitPoint = LidarPointCaculate(MePosition,TargetPosition,TargetVelocity,TargetAcceleration);
double TargetDiameter = Vector3D.Distance(LockTarget.BoundingBox.Max, LockTarget.BoundingBox.Min);
lidarHitPoint = lidarHitPoint + (Vector3D.Normalize(TargetPosition-MePosition)*0.5*TargetDiameter);//考虑目标半径，锁定点顺自己与目标连线延伸一个目标半径

List<IMyTerminalBlock> RightAngleCameras = GetRightAngleCameras(Cameras, lidarHitPoint);//获取方向正确的摄像头数量
if(nowcamerai >= RightAngleCameras.Count)
{nowcamerai=0;}

double ScanSpeed = (RightAngleCameras.Count*2000)/((Vector3D.Distance(lidarHitPoint,MePosition))*60);//每个循环可用于扫描的摄像头个数
if(ScanSpeed > 1)//每循环可扫描多个
{
for(int i = 1; i < ScanSpeed; i ++)
{
IMyCameraBlock camera = RightAngleCameras[nowcamerai] as IMyCameraBlock;
FoundObjectInfo = camera.Raycast(lidarHitPoint);
nowcamerai += 1;
if(nowcamerai >= RightAngleCameras.Count)
{nowcamerai=0;}
}
}
else
{
if(t%Math.Round(1/ScanSpeed,0)==0)
{
IMyCameraBlock camera = RightAngleCameras[nowcamerai] as IMyCameraBlock;
FoundObjectInfo = camera.Raycast(lidarHitPoint);
nowcamerai += 1;
}
}
if(FoundObjectInfo.EntityId == LockTarget.EntityId)
{
LockTarget = FoundObjectInfo;
ScanRecordTime = t;

}
if(t - ScanRecordTime > 120)
{
LockTarget = new MyDetectedEntityInfo();
HaveFoundTarget = false;
PlayAction(FoundSoundBlock, "StopSound");
PlayActionList(liFcsSearchList, "OnOff_On");
PlayActionList(liFcsLockList, "OnOff_Off");
HaveAccurateLock = false;
AccurateLockPositionToTarget = new Vector3D();
}
// add by Kaien
if (flyByOn || dockingOn) {
if (Vector3D.Distance(Cockpit.CenterOfMass, LockTarget.Position) > ScanRange) {
// dismiss target when over scan range
LockTarget = new MyDetectedEntityInfo();
HaveFoundTarget = false;
PlayAction(FoundSoundBlock, "StopSound");
PlayActionList(liFcsSearchList, "OnOff_On");
PlayActionList(liFcsLockList, "OnOff_Off");
HaveAccurateLock = false;
AccurateLockPositionToTarget = new Vector3D();
}
}
// add by Kaien end
}
}

// --------------------- Movement information updating Function -----------------
// Updata MeShip and LockTarget Movement info,use this function twice,and first in Main() head and input true,than use it in Main() foot and input false
// 用于在主函数首尾各更新一次自己飞船运动状态和锁定目标的运动状态，此函数自动判断是否有目标锁定。头部运行传入true，尾部运行传入false，这是为了更新加速度信息
Vector3D MePosition;
Vector3D MeLastPosition;
Vector3D MeVelocity;
Vector3D MeLastVelocity;
Vector3D MeAcceleration;
Vector3D TargetPosition;
Vector3D TargetLastPosition;
Vector3D TargetVelocity;
Vector3D TargetLastVelecity;
Vector3D TargetAcceleration;
void NavigationInfoUpdata(bool before)
{
	MatrixD refLookAtMatrix = MatrixD.CreateLookAt(new Vector3D(), Cockpit.WorldMatrix.Forward, Cockpit.WorldMatrix.Up);
if(before)
{
MePosition = Cockpit.CenterOfMass;
MeVelocity = Cockpit.GetShipVelocities().LinearVelocity;
MeAcceleration = (MeVelocity-MeLastVelocity)*60;
if(HaveFoundTarget)
{
TargetPosition = LockTarget.Position;
TargetVelocity = LockTarget.Velocity;
TargetAcceleration = (TargetVelocity-TargetLastVelecity)*60;
}
else
{
TargetPosition = TargetVelocity = TargetAcceleration = new Vector3D();
}
}
else
{
MeLastPosition = Cockpit.CenterOfMass;
MeLastVelocity = Cockpit.GetShipVelocities().LinearVelocity;
if(HaveFoundTarget)
{
TargetLastPosition = TargetPosition;
TargetLastVelecity = TargetVelocity;
}
else
{
TargetLastPosition = TargetLastVelecity = new Vector3D();
}
}
}

// -------------- Exact Locking Function ----------------
Vector3D AccurateLockPositionToTarget;
void AccurateLock()
{
if(HaveFoundTarget && AccurateLockCamera != null)
{
AccurateLockCamera.ApplyAction("OnOff_On");
AccurateLockCamera.EnableRaycast = true;
MyDetectedEntityInfo AccLockTarget = AccurateLockCamera.Raycast(AccurateLockCamera.AvailableScanRange,0,0);

if(!AccLockTarget.IsEmpty())
{
Vector3D hitpos = new Vector3D();
Vector3D.TryParse((AccLockTarget.HitPosition.ToString()), out hitpos);
MatrixD TargetMainMatrix = LockTarget.Orientation;
MatrixD TargetLookAtMatrix = MatrixD.CreateLookAt(new Vector3D(0,0,0), TargetMainMatrix.Forward, TargetMainMatrix.Up);
AccurateLockPositionToTarget = Vector3D.TransformNormal(LockTarget.Position - hitpos, TargetLookAtMatrix);
HaveAccurateLock = true;
}
}
}
String aimDiffStr = "";
List<Vector3D> Aim_PID_Data = new List<Vector3D>();//PID的积分储存变量
void AimTarget()
{
	MatrixD refLookAtMatrix = MatrixD.CreateLookAt(new Vector3D(), Cockpit.WorldMatrix.Forward, Cockpit.WorldMatrix.Up);
if(HaveAccurateLock)
{
Vector3D posmove = Vector3D.TransformNormal(AccurateLockPositionToTarget, LockTarget.Orientation);
TargetPosition = TargetPosition - posmove;
}

Vector3D HitPosition = new Vector3D();
if(AimOnOff == 1)//预瞄模式
{
if(WeaponType == 0)
{HitPosition = HitPointCaculate(MePosition, MeVelocity, MeAcceleration, TargetPosition, TargetVelocity, TargetAcceleration, Weapon_1_BulletInitialSpeed,Weapon_1_BulletAcceleration,Weapon_1_BulletMaxSpeed);}
if(WeaponType == 1)
{HitPosition = HitPointCaculate(MePosition, MeVelocity, MeAcceleration, TargetPosition, TargetVelocity, TargetAcceleration, Weapon_2_BulletInitialSpeed,Weapon_2_BulletAcceleration,Weapon_2_BulletMaxSpeed);}
}
else if(AimOnOff == 2)//直瞄模式
{
HitPosition = TargetPosition;
}

Vector3D HitPositionToMe = Vector3D.Normalize(Vector3D.TransformNormal(HitPosition - MePosition, refLookAtMatrix));//打击点对于我的相对座标的归一化
  	//储存采样点
	if(Aim_PID_Data.Count < Aim_PID_T){
		for(int i = 0; i < Aim_PID_T; i ++){
			Aim_PID_Data.Add(new Vector3D());
		}
	}
	else{Aim_PID_Data.Remove(Aim_PID_Data[0]); Aim_PID_Data.Add(HitPositionToMe);}
	//获得采样点积分
	double X_I = 0;
	double Y_I = 0;
	foreach(Vector3D datapoint in Aim_PID_Data){
		X_I += datapoint.X;
		Y_I += datapoint.Y;
	}
	
	double YawValue = AimPID_P*(HitPositionToMe.X + (1/AimPID_I)*X_I + AimPID_D*(Aim_PID_Data[Aim_PID_T-1].X - Aim_PID_Data[0].X)/Aim_PID_T) * 60;
	double PitchValue = AimPID_P*(HitPositionToMe.Y + (1/AimPID_I)*Y_I + AimPID_D*(Aim_PID_Data[Aim_PID_T-1].Y - Aim_PID_Data[0].Y)/Aim_PID_T) * 60;
	SetGyroYaw(YawValue);
	SetGyroPitch(PitchValue);
	
aimDiffStr = Math.Round(AimRatio*HitPositionToMe.X*30 , 2)
+ " " + Math.Round(AimRatio*HitPositionToMe.Y*30, 2);
var x = Math.Asin(HitPositionToMe.X) * 3;
var y = Math.Asin(HitPositionToMe.Y) * 3;

float QEInput = Cockpit.RollIndicator;

if(flyByOn || dockingOn) {
var naturalGravity = Cockpit.GetNaturalGravity();
var naturalGravityLength = naturalGravity.Length();
naturalGravity = (naturalGravityLength > 0 ? naturalGravity / naturalGravityLength : new Vector3D(0,0,0));
if (naturalGravityLength > 0) {
// VTOL roll adjust
var forward = Cockpit.WorldMatrix.Forward;
var left = Cockpit.WorldMatrix.Left;

var vertialPlaneLaw = Vector3D.Normalize(new Vector3D(naturalGravity.Y * forward.Z - naturalGravity.Z * forward.Y,
naturalGravity.Z * forward.X - naturalGravity.X * forward.Z,
naturalGravity.X * forward.Y - naturalGravity.Y * forward.X));
var angle = Math.Asin(left.Dot(vertialPlaneLaw));
var diff = Math.PI / 2 + angle;
var leftOrRight = Math.Acos(left.Dot(naturalGravity));
if (leftOrRight > Math.PI / 2) {
diff = -diff;
}
// use roll to get side speed in gravity
Vector3D maintainSpeedToMe = Vector3D.TransformNormal(maintainSpeed - Cockpit.GetShipVelocities().LinearVelocity, refLookAtMatrix);
var sideRoll = maintainSpeedToMe.X * 0.01f; // radio, 10m/s mean 1 rad
if (sideRoll > 0.5f) sideRoll = 0.5f;
if (sideRoll < -0.5f) sideRoll = -0.5f;
if (Math.Abs(sideRoll) < 0.01f) sideRoll = 0; // speed to roll death zone
diff += sideRoll; // ?
// debugInfo = Math.Round(diff, 2) + "";
if (Math.Abs(diff) > 0.0001f) { // all roll death zone
SetGyroRoll(-QERatio*diff*20);
}
}
} else {
SetGyroRoll(-QERatio*QEInput*60);
}
SetGyroOverride(true);
}


void AutoFire()
{
if(FireTimer != null && HaveFoundTarget)
{
string hitpos = LockTarget.HitPosition.ToString();
Vector3D HitPosition = new Vector3D();
Vector3D.TryParse(hitpos, out HitPosition);

if(Vector3D.Distance(HitPosition,Cockpit.GetPosition()) <= AutoFireRange)
{
FireTimer.ApplyAction("TriggerNow");
}
}
}

void SpeedMatch()
{
Vector3 WASDInput = Cockpit.MoveIndicator; //按键输入增益

Vector3D TargetVelocity = new Vector3D();
Vector3D.TryParse((LockTarget.Velocity.ToString()), out TargetVelocity);

MatrixD refLookAtMatrix = MatrixD.CreateLookAt(new Vector3D(0,0,0), Cockpit.WorldMatrix.Forward, Cockpit.WorldMatrix.Up);
Vector3D TargetVelocityToMe = Vector3D.TransformNormal(TargetVelocity, refLookAtMatrix);
Vector3D MeVelocityToMe = Vector3D.TransformNormal(Cockpit.GetShipVelocities().LinearVelocity, refLookAtMatrix);

Vector3D maintainSpeedToMe = Vector3D.TransformNormal(TargetVelocity - Cockpit.GetShipVelocities().LinearVelocity, refLookAtMatrix);
   DimSpeedAll(maintainSpeedToMe,refLookAtMatrix);


}

void PlayAction(IMyTerminalBlock block, String action) {
if (block != null) {
block.GetActionWithName(action).Apply(block);
}
}

void PlayActionList(List<IMyTerminalBlock> blocks, String action) {
if(blocks == null) return;
for(int i = 0; i < blocks.Count; i ++)
{
blocks[i].GetActionWithName(action).Apply(blocks[i]);
}
}

void ShowLCD()
{
MatrixD refLookAtMatrix = MatrixD.CreateLookAt(new Vector3D(0,0,0), Cockpit.WorldMatrix.Forward, Cockpit.WorldMatrix.Up);

string br = "\n";

string info = "";
info += "----------------- MEA 火控雷达 --------------------" + br;
info += " 1、状态(OnOff): " + (ScanOnOff ? (HaveFoundTarget ? (HaveAccurateLock ? ("精确锁定" + LockTarget.Name) : ("锁定: " + LockTarget.Name) ):"搜索中"):" - ") + br;
info += " 2、自动瞄准(Aim): " + (AimOnOff==0 ? "   -   " : (AimOnOff == 1 ? "预瞄" : "直瞄" )) + "     自动射击(Fire): " + (AutoFireOnOff ? "开":" - ") + br;
info += " 3、武器(Weapon): " + (WeaponType==0 ? "1" : "2") + "            ExactLock：" + (HaveAccurateLock ? "开" : " - ") + br;
info += " 4、速度匹配(Speed): " + (SpeedOnOff ? "开" : " - ") + "     扫描距离： " + ScanRange + br;
if(!HaveFoundTarget)
{
info += "--------------------- 飞船信息 ---------------------" + br;
info += " 座标 " + distanceInfo + br;
info += " X: " + Math.Round(Cockpit.GetPosition().X,2) + br;
info += " Y: " + Math.Round(Cockpit.GetPosition().Y,2) + br;
info += " Z: " + Math.Round(Cockpit.GetPosition().Z,2) + br + br;
info += " 朝向" + br;
info += Vector3D.Round(Cockpit.WorldMatrix.Forward,2) + br + br;
info += " 航向  " + (rulerOn?"转":"") + "  伴飞:  " + (flyByOn ? "伴" : "") + (dockingOn ? "停" : "") + "    " + (motherCode!=null?"M: "+motherCode:"") + " " + (sonCode!=null?"S: "+sonCode:"") + br;
Vector3D MeVectorToMe = Vector3D.TransformNormal(Cockpit.GetShipVelocities().LinearVelocity, refLookAtMatrix);
info += ( MeVectorToMe.Z > 0 ? (" 后: " + Math.Round(MeVectorToMe.Z,2)) : (MeVectorToMe.Z < 0 ? (" 前: " + -Math.Round(MeVectorToMe.Z,2)): " 前后: 0")) + br;
info += ( MeVectorToMe.X > 0 ? (" 右: " + Math.Round(MeVectorToMe.X,2)) : (MeVectorToMe.X < 0 ? (" 左: " + -Math.Round(MeVectorToMe.X,2)): " 左右: 0")) + br;
info += ( MeVectorToMe.Y > 0 ? (" 上: " + Math.Round(MeVectorToMe.Y,2)) : (MeVectorToMe.Y < 0 ? (" 下: " + -Math.Round(MeVectorToMe.Y,2)): " 上下: 0")) + br;
}
else
{
info += "--------------------- 目标信息 ---------------------" + br;
info += " 直径: " + Math.Round(Vector3D.Distance(LockTarget.BoundingBox.Min, LockTarget.BoundingBox.Max),2) + br;
string hitpos = LockTarget.HitPosition.ToString();
Vector3D HitPosition = new Vector3D();
Vector3D.TryParse(hitpos, out HitPosition);
info += " 最近点距离: " + Math.Round(Vector3D.Distance(Cockpit.GetPosition(), HitPosition),2) + br + br;
info += " 方位" + br;
Vector3D TargetPositionToMe = Vector3D.TransformNormal(Cockpit.GetPosition()-LockTarget.Position, refLookAtMatrix);
info += ( TargetPositionToMe.Z > 0 ? (" 前: " + Math.Round(TargetPositionToMe.Z,2)) : (TargetPositionToMe.Z < 0 ? (" 后: " + -Math.Round(TargetPositionToMe.Z,2)): " 前后: 0")) + br;
info += ( TargetPositionToMe.X > 0 ? (" 左: " + Math.Round(TargetPositionToMe.X,2)) : (TargetPositionToMe.X < 0 ? (" 右: " + -Math.Round(TargetPositionToMe.X,2)): " 左右: 0")) + br;
info += ( TargetPositionToMe.Y > 0 ? (" 下: " + Math.Round(TargetPositionToMe.Y,2)) : (TargetPositionToMe.Y < 0 ? (" 上: " + -Math.Round(TargetPositionToMe.Y,2)): " 上下: 0")) + br + br;
info += " 速度: " + Math.Round(TargetVelocity.Length(),2) + "         " + "加速度: " + Math.Round(TargetAcceleration.Length(),2) + br;
Vector3D target_vector = new Vector3D();//目标速度
Vector3D.TryParse(LockTarget.Velocity.ToString(), out target_vector);
Vector3D TargetVectorToMe = Vector3D.TransformNormal(target_vector, refLookAtMatrix);
info += ( TargetVectorToMe.Z > 0 ? (" 后: " + Math.Round(TargetVectorToMe.Z,2)) : (TargetVectorToMe.Z < 0 ? (" 前: " + -Math.Round(TargetVectorToMe.Z,2)): " 前后: 0")) + br;
info += ( TargetVectorToMe.X > 0 ? (" 右: " + Math.Round(TargetVectorToMe.X,2)) : (TargetVectorToMe.X < 0 ? (" 左: " + -Math.Round(TargetVectorToMe.X,2)): " 左右: 0")) + br;
info += ( TargetVectorToMe.Y > 0 ? (" 上: " + Math.Round(TargetVectorToMe.Y,2)) : (TargetVectorToMe.Y < 0 ? (" 下: " + -Math.Round(TargetVectorToMe.Y,2)): " 上下: 0")) + br + br;
if (AimOnOff != 0) {
info += "转向误差: " + aimDiffStr + br;
}
if (gcTargetPanel != null) {
info += "目标位置已传输" + gcTargetPanel.GetPublicTitle();
}
}
info += distanceInfo + br;
info += debugInfo;

for(int i = 0; i < LCD.Count; i ++)
{
IMyTextPanel lcd = LCD[i] as IMyTextPanel;
lcd.WritePublicText(info);
}
}

//本编程块指令和信息输出，详见兼容性表
void CustomDataEcho()
{
	string ec = "Fire Control System" + "$";
	ec += "OnOff@Aim@Weapon@ExactLock@Fire@Speed" + "$";
	ec += LockTarget.EntityId + "@" + LockTarget.Name + "@" + Vector3D.Distance(LockTarget.BoundingBox.Max,LockTarget.BoundingBox.Min) + "@" + TargetPosition +"@" + TargetVelocity + "@" + TargetAcceleration + "@" +
	      LockTarget.Orientation.Forward + "@" + LockTarget.Orientation.Up + "@" + (t-ScanRecordTime) + "$";
	Me.CustomData = ec;
}

// 初始化方块的函数
IMyShipController Cockpit;
IMyCameraBlock AccurateLockCamera;
List<IMyTerminalBlock> Cameras;
List<IMyTerminalBlock> LCD;
IMyTerminalBlock FireTimer;
List<IMyTerminalBlock> Gyroscopes;
List<IMyTerminalBlock> Thrusts;
string[] ThrustField = null;
string[] gyroYawField = null;
string[] gyroPitchField = null;
string[] gyroRollField = null;
float[] gyroYawFactor = null;
float[] gyroPitchFactor = null;
float[] gyroRollFactor = null;
const float GYRO_FACTOR = 1f;


//功能性函数
IMyTerminalBlock getBlockByName(string name, bool same = true) {
List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();
GridTerminalSystem.SearchBlocksOfName(name, blocks);
if (same) FilterSameGrid(Me.CubeGrid, ref blocks);
if (blocks.Count > 0) return blocks[0];
return null;
}

List<IMyTerminalBlock> getBlockListByName(string name) {
List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();
GridTerminalSystem.SearchBlocksOfName(name, blocks);
FilterSameGrid(Me.CubeGrid, ref blocks);
return blocks;
}

void GetBlocks()
{
Cockpit = getBlockByName(CockpitNameTag) as IMyShipController;
if(Cockpit == null)
{Echo(CockpitNameTag  + "未找到");}

LCD = getBlockListByName(LCDNameTag);
if(LCD.Count < 1)
{Debug = LCDNameTag  + "未找到";}

FireTimer = getBlockByName(AutoFireTimerNameTag);
AccurateLockCamera = getBlockByName(AccurateLockCameraNameTag) as IMyCameraBlock;

Cameras = new List<IMyTerminalBlock>();

if(CamerasNameTag != "")
{
Cameras = getBlockListByName(CamerasNameTag);
FilterSameGrid(Me.CubeGrid, ref Cameras);
}
if(Cameras.Count < 1)
{
GridTerminalSystem.GetBlocksOfType<IMyCameraBlock> (Cameras);
FilterSameGrid(Me.CubeGrid, ref Cameras);
}
if(Cameras.Count < 1)
{Debug = "没有找到任何摄像头";}
for(int i = 0; i < Cameras.Count; i ++)
{
IMyCameraBlock camera = Cameras[i] as IMyCameraBlock;
camera.ApplyAction("OnOff_On");
camera.EnableRaycast = true;
}
//移除精确锁定用摄像头
for(int i = 0; i < Cameras.Count; i ++)
{
if(Cameras[i].CustomName == AccurateLockCameraNameTag)
{
Cameras.Remove(Cameras[i]);
}
}
Thrusts = new List<IMyTerminalBlock>();
if(ThrustsNameTag != "")
{
Thrusts = getBlockListByName(ThrustsNameTag);
}
else
{
GridTerminalSystem.GetBlocksOfType<IMyThrust> (Thrusts);
FilterSameGrid(Me.CubeGrid, ref Thrusts);
}
if(Thrusts.Count < 1)
{
Debug = "没有任何推进器";
}
else
{
ThrustField = new string[Thrusts.Count];
for(int i = 0; i < Thrusts.Count; i ++)
{
Base6Directions.Direction CockpitForward = Thrusts[i].WorldMatrix.GetClosestDirection(Cockpit.WorldMatrix.Forward);
Base6Directions.Direction CockpitUp = Thrusts[i].WorldMatrix.GetClosestDirection(Cockpit.WorldMatrix.Up);
Base6Directions.Direction CockpitLeft = Thrusts[i].WorldMatrix.GetClosestDirection(Cockpit.WorldMatrix.Left);
switch (CockpitForward)
{
case Base6Directions.Direction.Forward:
ThrustField[i] = "Forward";
break;
case Base6Directions.Direction.Backward:
ThrustField[i] = "Backward";
break;
}
switch (CockpitUp)
{
case Base6Directions.Direction.Forward:
ThrustField[i] = "Up";
break;
case Base6Directions.Direction.Backward:
ThrustField[i] = "Down";
break;
}
switch (CockpitLeft)
{
case Base6Directions.Direction.Forward:
ThrustField[i] = "Left";
break;
case Base6Directions.Direction.Backward:
ThrustField[i] = "Right";
break;
}

}
}




Gyroscopes = new List<IMyTerminalBlock>();
if(GyroscopesNameTag != "")
{
Gyroscopes = getBlockListByName(GyroscopesNameTag);
}
if(Gyroscopes.Count < 1)
{
GridTerminalSystem.GetBlocksOfType<IMyGyro> (Gyroscopes);
FilterSameGrid(Me.CubeGrid, ref Gyroscopes);
}
if(Gyroscopes.Count < 1)
{
Debug = "没有任何陀螺仪";
return;
}

if(Gyroscopes.Count > 0)
{
gyroYawField = new string[Gyroscopes.Count];
gyroPitchField = new string[Gyroscopes.Count];
gyroYawFactor = new float[Gyroscopes.Count];
gyroPitchFactor = new float[Gyroscopes.Count];
gyroRollField = new string[Gyroscopes.Count];
gyroRollFactor = new float[Gyroscopes.Count];
for (int i = 0; i < Gyroscopes.Count; i++)
{
Base6Directions.Direction gyroUp = Gyroscopes[i].WorldMatrix.GetClosestDirection(Cockpit.WorldMatrix.Up);
Base6Directions.Direction gyroLeft = Gyroscopes[i].WorldMatrix.GetClosestDirection(Cockpit.WorldMatrix.Left);
Base6Directions.Direction gyroForward = Gyroscopes[i].WorldMatrix.GetClosestDirection(Cockpit.WorldMatrix.Forward);

switch (gyroUp)
{
case Base6Directions.Direction.Up:
gyroYawField[i] = "Yaw";
gyroYawFactor[i] = GYRO_FACTOR;
break;
case Base6Directions.Direction.Down:
gyroYawField[i] = "Yaw";
gyroYawFactor[i] = -GYRO_FACTOR;
break;
case Base6Directions.Direction.Left:
gyroYawField[i] = "Pitch";
gyroYawFactor[i] = GYRO_FACTOR;
break;
case Base6Directions.Direction.Right:
gyroYawField[i] = "Pitch";
gyroYawFactor[i] = -GYRO_FACTOR;
break;
case Base6Directions.Direction.Forward:
gyroYawField[i] = "Roll";
gyroYawFactor[i] = -GYRO_FACTOR;
break;
case Base6Directions.Direction.Backward:
gyroYawField[i] = "Roll";
gyroYawFactor[i] = GYRO_FACTOR;
break;
}

switch (gyroLeft)
{
case Base6Directions.Direction.Up:
gyroPitchField[i] = "Yaw";
gyroPitchFactor[i] = GYRO_FACTOR;
break;
case Base6Directions.Direction.Down:
gyroPitchField[i] = "Yaw";
gyroPitchFactor[i] = -GYRO_FACTOR;
break;
case Base6Directions.Direction.Left:
gyroPitchField[i] = "Pitch";
gyroPitchFactor[i] = GYRO_FACTOR;
break;
case Base6Directions.Direction.Right:
gyroPitchField[i] = "Pitch";
gyroPitchFactor[i] = -GYRO_FACTOR;
break;
case Base6Directions.Direction.Forward:
gyroPitchField[i] = "Roll";
gyroPitchFactor[i] = -GYRO_FACTOR;
break;
case Base6Directions.Direction.Backward:
gyroPitchField[i] = "Roll";
gyroPitchFactor[i] = GYRO_FACTOR;
break;
}

switch (gyroForward)
{
case Base6Directions.Direction.Up:
gyroRollField[i] = "Yaw";
gyroRollFactor[i] = GYRO_FACTOR;
break;
case Base6Directions.Direction.Down:
gyroRollField[i] = "Yaw";
gyroRollFactor[i] = -GYRO_FACTOR;
break;
case Base6Directions.Direction.Left:
gyroRollField[i] = "Pitch";
gyroRollFactor[i] = GYRO_FACTOR;
break;
case Base6Directions.Direction.Right:
gyroRollField[i] = "Pitch";
gyroRollFactor[i] = -GYRO_FACTOR;
break;
case Base6Directions.Direction.Forward:
gyroRollField[i] = "Roll";
gyroRollFactor[i] = -GYRO_FACTOR;
break;
case Base6Directions.Direction.Backward:
gyroRollField[i] = "Roll";
gyroRollFactor[i] = GYRO_FACTOR;
break;
}
Gyroscopes[i].ApplyAction("OnOff_On");
SetGyroOverride(false);
}
}
FoundSoundBlock = getBlockByName(soundBlockNameTag) as IMySoundBlock;
findByGroup(liFcsSearchGroupName, liFcsSearchList);
findByGroup(liFcsLockGroupName, liFcsLockList);

InitSpeedControl();

init = true;
}

//计算碰撞点的函数，分别传入：飞船座标、飞船速度、飞船加速度、目标座标、目标速度、目标加速度、子弹初速度、子弹加速度、子弹末速度
Vector3D HitPointCaculate(Vector3D Me_Position, Vector3D Me_Velocity, Vector3D Me_Acceleration, Vector3D Target_Position, Vector3D Target_Velocity, Vector3D Target_Acceleration,
double Bullet_InitialSpeed, double Bullet_Acceleration, double Bullet_MaxSpeed)
{
//迭代算法
Vector3D HitPoint = new Vector3D();
Vector3D Smt = Target_Position - Me_Position;//发射点指向目标的矢量
Vector3D Velocity = Target_Velocity - Me_Velocity; //目标飞船和自己飞船总速度
Vector3D Acceleration = Target_Acceleration; //目标飞船和自己飞船总加速度

double AccTime = (Bullet_Acceleration == 0 ? 0 : (Bullet_MaxSpeed - Bullet_InitialSpeed)/Bullet_Acceleration);//子弹加速到最大速度所需时间
double AccDistance = Bullet_InitialSpeed*AccTime + 0.5*Bullet_Acceleration*AccTime*AccTime;//子弹加速到最大速度经过的路程

double HitTime = 0;

if(AccDistance < Smt.Length())//目标在炮弹加速过程外
{
HitTime = (Smt.Length() - Bullet_InitialSpeed*AccTime - 0.5*Bullet_Acceleration*AccTime*AccTime + Bullet_MaxSpeed*AccTime)/Bullet_MaxSpeed;
HitPoint = Target_Position + Velocity*HitTime + 0.5*Acceleration*HitTime*HitTime;
}
else//目标在炮弹加速过程内
{
double HitTime_Z = (-Bullet_InitialSpeed + Math.Pow((Bullet_InitialSpeed*Bullet_InitialSpeed + 2*Bullet_Acceleration*Smt.Length()),0.5))/Bullet_Acceleration;
double HitTime_F = (-Bullet_InitialSpeed - Math.Pow((Bullet_InitialSpeed*Bullet_InitialSpeed + 2*Bullet_Acceleration*Smt.Length()),0.5))/Bullet_Acceleration;
HitTime = (HitTime_Z > 0 ? (HitTime_F > 0 ? (HitTime_Z < HitTime_F ? HitTime_Z : HitTime_F) : HitTime_Z) : HitTime_F);
HitPoint = Target_Position + Velocity*HitTime + 0.5*Acceleration*HitTime*HitTime;
}
//迭代，仅迭代更新碰撞时间，每次迭代更新右5位数量级
for(int i = 0; i < 3; i ++)
{
if(AccDistance < Vector3D.Distance(HitPoint,Me_Position))//目标在炮弹加速过程外
{
HitTime = (Vector3D.Distance(HitPoint,Me_Position) - Bullet_InitialSpeed*AccTime - 0.5*Bullet_Acceleration*AccTime*AccTime + Bullet_MaxSpeed*AccTime)/Bullet_MaxSpeed;
HitPoint = Target_Position + Velocity*HitTime + 0.5*Acceleration*HitTime*HitTime;
}
else//目标在炮弹加速过程内
{
double HitTime_Z = (-Bullet_InitialSpeed + Math.Pow((Bullet_InitialSpeed*Bullet_InitialSpeed + 2*Bullet_Acceleration*Vector3D.Distance(HitPoint,Me_Position)),0.5))/Bullet_Acceleration;
double HitTime_F = (-Bullet_InitialSpeed - Math.Pow((Bullet_InitialSpeed*Bullet_InitialSpeed + 2*Bullet_Acceleration*Vector3D.Distance(HitPoint,Me_Position)),0.5))/Bullet_Acceleration;
HitTime = (HitTime_Z > 0 ? (HitTime_F > 0 ? (HitTime_Z < HitTime_F ? HitTime_Z : HitTime_F) : HitTime_Z) : HitTime_F);
HitPoint = Target_Position + Velocity*HitTime + 0.5*Acceleration*HitTime*HitTime;
}
}
return HitPoint;
}

//计算摄像头激光的碰撞点的函数，不同于普通子弹，激光发射瞬间是绝对的，不受自己飞船速度影响，且光速是默认的2000m/s。
//注意，似乎摄像头激光存在相对论效应。理论上我们应该先计算与目标距离，得出激光按2000速度照射所需的时间，再算出这段时间内目标会运动到的位置，从而往那个位置发射激光
//但实际测试发现，那个位置总是提前于目标很多，导致无法锁定。
Vector3D LidarPointCaculate(Vector3D Me_Position, Vector3D Target_Position, Vector3D Target_Velocity, Vector3D Target_Acceleration)
{
double time = Vector3D.Distance(Target_Position,Me_Position)/120000;
Vector3D HitPosition = Target_Position + time*Target_Velocity + 0.5*time*time*Target_Acceleration;
return HitPosition;
}

// 传入所有摄像头，计算与目标点角度正确的摄像头并返回
List<IMyTerminalBlock> GetRightAngleCameras(List<IMyTerminalBlock> blocks, Vector3D aimPoint) //返回传入座标是否在传入的这个摄像头范围内
{
List<IMyTerminalBlock> returnblocks = new List<IMyTerminalBlock>();
for(int i = 0; i < blocks.Count; i ++)
{
IMyCameraBlock camera = blocks[i] as IMyCameraBlock;
Vector3D aimVector = aimPoint - camera.WorldMatrix.Translation;
//double sideScale = Math.Tan((90 - 45) * Math.PI / 180); //计算摄像头范围，45的摄像头范围的角度，这里转换成弧度计算，默认45度是1，如果需要改就调用这个算法
double sideScale = 1;

Vector3D scaleLeft = sideScale * camera.WorldMatrix.Left;
Vector3D scaleUp = sideScale * camera.WorldMatrix.Up;

if (sideScale >= 0)
{
if (aimVector.Dot(camera.WorldMatrix.Forward + scaleLeft) >= 0 &&
aimVector.Dot(camera.WorldMatrix.Forward - scaleLeft) >= 0 &&
aimVector.Dot(camera.WorldMatrix.Forward + scaleUp) >= 0 &&
aimVector.Dot(camera.WorldMatrix.Forward - scaleUp) >= 0)
{
returnblocks.Add(blocks[i]);
}
}
else
{
if (aimVector.Dot(camera.WorldMatrix.Forward + scaleLeft) >= 0 ||
aimVector.Dot(camera.WorldMatrix.Forward - scaleLeft) >= 0 ||
aimVector.Dot(camera.WorldMatrix.Forward + scaleUp) >= 0 ||
aimVector.Dot(camera.WorldMatrix.Forward - scaleUp) >= 0)
{
returnblocks.Add(blocks[i]);
}
}
}
return returnblocks;
}

void SetThrustOverride(string Direction, float Value)
{
if(Direction == "All")
{
for(int i = 0; i < Thrusts.Count; i ++)
{
Thrusts[i].SetValueFloat("Override",Value);
}
}
else
{
for(int i = 0; i < Thrusts.Count; i ++)
{
if(ThrustField[i] == Direction)
{
Thrusts[i].SetValueFloat("Override",Value);
}
}
}
}

void SetGyroOverride(bool bOverride)
{
for (int i = 0; i < Gyroscopes.Count; i++)
{
if (((IMyGyro)Gyroscopes[i]).GyroOverride != bOverride)
{
Gyroscopes[i].ApplyAction("Override");
}
}
}

void SetGyroYaw(double yawRate)
{
for (int i = 0; i < Gyroscopes.Count; i++)
{
Gyroscopes[i].SetValue(gyroYawField[i], (float)yawRate * gyroYawFactor[i]);
}
}

void SetGyroPitch(double pitchRate)
{
for (int i = 0; i < Gyroscopes.Count; i++)
{
Gyroscopes[i].SetValue(gyroPitchField[i], (float)pitchRate * gyroPitchFactor[i]);
}
}

void SetGyroRoll(double rollRate)
{
for (int i = 0; i < Gyroscopes.Count; i++)
{
Gyroscopes[i].SetValue(gyroRollField[i], (float)rollRate * gyroRollFactor[i]);
}
}

// speed control start
List<IMyTerminalBlock> thrusters = null;
List<IMyTerminalBlock> forwardThrusters = new List<IMyTerminalBlock>();
List<IMyTerminalBlock> leftThrusters = new List<IMyTerminalBlock>();
List<IMyTerminalBlock> rightThrusters = new List<IMyTerminalBlock>();
List<IMyTerminalBlock> upThrusters = new List<IMyTerminalBlock>();
List<IMyTerminalBlock> downThrusters = new List<IMyTerminalBlock>();
List<IMyTerminalBlock> backwardThrusters = new List<IMyTerminalBlock>();
IMyLargeTurretBase homingTurret = null;
Vector3D maintainSpeed = new Vector3D(0,0,0);
MatrixD shipMatrix;
string debugInfo="";
string distanceInfo="";
int i = 0;

bool flyByOn=false;
string flyByOffsetDirection="LEFT";
double flyByDistance=100;
String motherCode=null;
String sonCode=null;
String stAName = "Antenna";
double flyByForwardDistance=0;
double flyByUpDistance=0;
bool upMode=false;
double dockingForwardDistance=-100;
double dockingLeftDistance=0;
double dockingUpDistance=-100;
string dockingForward="FORWARD";
string dockingUp="UP";
bool dockingOn=false;
string dockingApproach="DOWN";
double dockingApproachDistance=50;
double dockingApproachDistanceLeft=50;
double dockingApproachDistanceUp=50;
double dockingApproachDistanceForward=50;
bool isApproach=false;
List<IMyTerminalBlock> connectors = new List<IMyTerminalBlock>();
List<IMyTerminalBlock> landingGears = new List<IMyTerminalBlock>();

void GetThrusters() {
List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType<IMyThrust>(blocks);
FilterSameGrid(Me.CubeGrid, ref blocks);
if (blocks.Count == 0) {
Echo("Warning: Missing Thrusters.");
}
thrusters = blocks;
MatrixD refWorldMatrix = Cockpit.WorldMatrix;
for (int i = 0; i < thrusters.Count; i++){
Base6Directions.Direction thrusterDirection = refWorldMatrix.GetClosestDirection(thrusters[i].WorldMatrix.Backward);
switch (thrusterDirection){
case Base6Directions.Direction.Forward:
forwardThrusters.Add(thrusters[i]);
break;
case Base6Directions.Direction.Left:
leftThrusters.Add(thrusters[i]);
break;
case Base6Directions.Direction.Right:
rightThrusters.Add(thrusters[i]);
break;
case Base6Directions.Direction.Up:
upThrusters.Add(thrusters[i]);
break;
case Base6Directions.Direction.Down:
downThrusters.Add(thrusters[i]);
break;
case Base6Directions.Direction.Backward:
backwardThrusters.Add(thrusters[i]);
break;
}
}
}

// 工具类
void setDampenersOverride(IMyTerminalBlock controller, bool onOff) {
bool nowOnOff = controller.GetValue<bool>("DampenersOverride");
if (nowOnOff != onOff) {
PlayAction(controller, "DampenersOverride");
}
}

void FilterSameGrid<T>(IMyCubeGrid grid, ref List<T> blocks) where T: class, IMyTerminalBlock
{
List<T> filtered = new List<T>();
for (int i = 0; i < blocks.Count; i++)
{
if (blocks[i].CubeGrid == grid)
{
filtered.Add(blocks[i]);
}
}
if(filtered.Count == 0) return;
blocks = filtered;
}

public bool TestBoolValueForBlockList(List<IMyTerminalBlock> list, String name, bool value) {
for (var i=0;i<list.Count;i++){
if (name.Equals("IsConnected")) {
IMyShipConnector obj = (IMyShipConnector)list[i];
if (obj.Status.ToString().Equals("Connectable")) return false;
if (obj.Status.ToString().Equals("Connected")) return false;
}
if (name.Equals("IsLocked")) {
IMyLandingGear obj = (IMyLandingGear)list[i];
var builder = new StringBuilder();
obj.GetActionWithName("SwitchLock").WriteValue(obj, builder);

if (builder.ToString() == "Locked") return false;
}
}
return true;
}

bool IsNotFriendly(MyDetectedEntityInfo FoundObjectInfo)
{
//debugInfo = FoundObjectInfo.Type.ToString();
if (FoundObjectInfo.Type.ToString() == "Planet") return false;
var relationship = FoundObjectInfo.Relationship;
return (relationship != VRage.Game.MyRelationsBetweenPlayerAndBlock.FactionShare && relationship != VRage.Game.MyRelationsBetweenPlayerAndBlock.Owner);
}

public class CustomConfiguration
{
public IMyTerminalBlock configBlock;
public Dictionary<string, string> config;

public CustomConfiguration(IMyTerminalBlock block)
{
configBlock = block;
config = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}

public void Load()
{
ParseCustomData(configBlock, config);
}

public void Save()
{
WriteCustomData(configBlock, config);
}

public string Get(string key, string defVal = null)
{
return config.GetValueOrDefault(key.Trim(), defVal);
}

public void Get(string key, ref string res)
{
string val;
if (config.TryGetValue(key.Trim(), out val))
{
res = val;
}
}

public void Get(string key, ref int res)
{
int val;
if (int.TryParse(Get(key), out val))
{
res = val;
}
}

public void Get(string key, ref float res)
{
float val;
if (float.TryParse(Get(key), out val))
{
res = val;
}
}

public void Get(string key, ref double res)
{
double val;
if (double.TryParse(Get(key), out val))
{
res = val;
}
}

public void Get(string key, ref bool res)
{
bool val;
if (bool.TryParse(Get(key), out val))
{
res = val;
}
}
public void Get(string key, ref bool? res)
{
bool val;
if (bool.TryParse(Get(key), out val))
{
res = val;
}
}

public void Set(string key, string value)
{
config[key.Trim()] = value;
}

public static void ParseCustomData(IMyTerminalBlock block, Dictionary<string, string> cfg, bool clr = true)
{
if (clr)
{
cfg.Clear();
}

string[] arr = block.CustomData.Split(new char[] {'\r','\n'}, StringSplitOptions.RemoveEmptyEntries);
for (int i = 0; i < arr.Length; i++)
{
string ln = arr[i];
string va;

int p = ln.IndexOf('=');
if (p > -1)
{
va = ln.Substring(p + 1);
ln = ln.Substring(0, p);
}
else
{
va = "";
}
cfg[ln.Trim()] = va.Trim();
}
}

public static void WriteCustomData(IMyTerminalBlock block, Dictionary<string, string> cfg)
{
StringBuilder sb = new StringBuilder(cfg.Count * 100);
foreach (KeyValuePair<string, string> va in cfg)
{
sb.Append(va.Key).Append('=').Append(va.Value).Append('\n');
}
block.CustomData = sb.ToString();
}
}

void ProcessCustomConfiguration(){
CustomConfiguration cfg = new CustomConfiguration(Me);
cfg.Load();

cfg.Get("motherCode", ref motherCode);
cfg.Get("sonCode", ref sonCode);
cfg.Get("flyByOffsetDirection", ref flyByOffsetDirection);
cfg.Get("flyByDistance", ref flyByDistance);
cfg.Get("CockpitNameTag", ref CockpitNameTag);
cfg.Get("stAName", ref stAName);
cfg.Get("LCDNameTag", ref LCDNameTag);
cfg.Get("CamerasNameTag", ref CamerasNameTag);
cfg.Get("flyByForwardDistance", ref flyByForwardDistance);
cfg.Get("soundBlockNameTag", ref soundBlockNameTag);
cfg.Get("upMode", ref upMode);
cfg.Get("flyByUpDistance", ref flyByUpDistance);
cfg.Get("WeaponType", ref WeaponType);
cfg.Get("homingTurretName", ref homingTurretName);
cfg.Get("useTurretAsAimer", ref useTurretAsAimer);
cfg.Get("ScanRange", ref ScanRange);
cfg.Get("liFcsSearchGroupName", ref liFcsSearchGroupName);
cfg.Get("liFcsLockGroupName", ref liFcsLockGroupName);
cfg.Get("maxAV", ref maxAV);

cfg.Get("dockingForwardDistance", ref dockingForwardDistance);
cfg.Get("dockingLeftDistance", ref dockingLeftDistance);
cfg.Get("dockingUpDistance", ref dockingUpDistance);
cfg.Get("dockingForward", ref dockingForward);
cfg.Get("dockingUp", ref dockingUp);
cfg.Get("dockingApproach", ref dockingApproach);
cfg.Get("dockingApproachDistance", ref dockingApproachDistance);
cfg.Get("dockingApproachDistanceLeft", ref dockingApproachDistanceLeft);
cfg.Get("dockingApproachDistanceUp", ref dockingApproachDistanceUp);
cfg.Get("dockingApproachDistanceForward", ref dockingApproachDistanceForward);
cfg.Get("shipWidth", ref shipWidth);
cfg.Get("shipHeight", ref shipHeight);
cfg.Get("shipLength", ref shipLength);
}

void InitSpeedControl() {
GetThrusters();

List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();
homingTurret = getBlockByName(homingTurretName) as IMyLargeTurretBase;
if (homingTurret == null) {
GridTerminalSystem.GetBlocksOfType<IMyLargeTurretBase>(blocks);
FilterSameGrid(Me.CubeGrid, ref blocks);
homingTurret = (blocks.Count > 0 ? blocks[0] as IMyLargeTurretBase : null);
}

blocks = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType<IMyLandingGear>(blocks);
FilterSameGrid(Me.CubeGrid, ref blocks);
landingGears = blocks;

blocks = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType<IMyShipConnector>(blocks);
FilterSameGrid(Me.CubeGrid, ref blocks);
connectors = blocks;

gcTargetPanel = getBlockByName(gcTargetPanelName, false) as IMyTextPanel;

rulerProjector = getBlockByName(rulerProjectorName, false);

GridTerminalSystem.GetBlocksOfType<IMyMotorStator>(rotors, x => x.CubeGrid == Me.CubeGrid);
}

void setRulerOnOff(bool onOff) {
if (onOff) {
PlayAction(rulerProjector, "OnOff_On");
rulerOn = true;
} else {
PlayAction(rulerProjector, "OnOff_Off");
rulerOn = false;
}
}

double thrusterPercentX = 0;
double thrusterPercentY = 0;
double thrusterPercentZ = 0;
double lastSpeedX = 0;
double lastSpeedY = 0;
double lastSpeedZ = 0;
double[,] accleHis = new double[3,10];
int[] accleHisIdx = new int[3]{0,0,0};
double[] twRate = new double[3]{1d,1d,1d};

string DimSpeed(double speed, List<IMyTerminalBlock> incThrusters, List<IMyTerminalBlock> decThrusters, ref double dimPercent, double nowSpeed, double lastSpeed, bool isApprDir, double gravityDim, int dimIdx) {
string dr;

// limit thrusters when take off, otherwise they may burn the floor.
if (flyByOn && isApproach && isApprDir) {
if (speed > 0.2d) speed = 0.2d;
if (speed < - 0.2d) speed = -0.2d;
}

// 已知目标速度, 当前速度, 1/60秒前速度
// 已知当前维度的重力加速度分量
// 已知上一秒推力比
// 假设推力系数
// 求推力比

// 步骤 
// 求当前加速度
var nowA = (nowSpeed - lastSpeed) * 60;
var needA = (speed + nowSpeed - lastSpeed);

accleHis[dimIdx,accleHisIdx[dimIdx]] = needA;
accleHisIdx[dimIdx] = (accleHisIdx[dimIdx] + 1) % 10;
double accleHisAvg = 0;
int changeDirSum = 0;
double tester = 1;
for(int i = 0; i < 10; i ++) {
    if (tester * accleHis[dimIdx,i] < 0) {
        tester = -tester;
        changeDirSum += 1;
    } 
	accleHisAvg += Math.Abs(accleHis[dimIdx,i]);
}
accleHisAvg = accleHisAvg / 10d;
if (changeDirSum > 4 && twRate[dimIdx] > 2) {
	twRate[dimIdx] = twRate[dimIdx] * 0.95;
}else if (speed * gravityDim > 0 && twRate[dimIdx] > 0.02) {
    // 重力和需求方向相同 且 需求方向和上一秒加速相反 且 安全
	twRate[dimIdx] = twRate[dimIdx] * 0.95;	
} else if (t%2 == 0 && twRate[dimIdx] < 3){
	twRate[dimIdx] = twRate[dimIdx] * 1.1;
}
// 求目标加速度

var needAGra = needA - gravityDim;

double needPercent;
needPercent = needAGra * twRate[dimIdx];
if (Math.Abs(needPercent) > 1) {
   if (needPercent > 0) needPercent = 1;
   else needPercent = -1;
}
dr = " " + Math.Round(twRate[dimIdx],4) + " " + Math.Round(gravityDim,4);


// old method
double percentD;
double d;
double range = 0.1d;
double speedL = nowSpeed - lastSpeed + speed;
if (speedL >= 0) {
d = (1d - dimPercent) * (speedL * range );
percentD = dimPercent + d;
} else {
d = (-1d - dimPercent) * (-speedL * range );
percentD = dimPercent + d;
}
float percent = (float)percentD;



// 选择生效 true:旧方式 false:新方式
if (false) {
dimPercent = (3*dimPercent + percentD) / 4d;	
} else {
dimPercent = needPercent;
percent = (float)needPercent;	
}

if (percent == 0) {
for (int i = 0; i < incThrusters.Count; i++) {
incThrusters[i].SetValue("Override", 0f);
}
for (int i = 0; i < decThrusters.Count; i++) {
decThrusters[i].SetValue("Override", 0f);
}
} else if (percent > 0) {
for (int i = 0; i < incThrusters.Count; i++) {
incThrusters[i].SetValue("Override", incThrusters[i].GetMaximum<float>("Override") * percent);
}
if(Math.Abs(forwardMoveIndicator) < 0.01 && dimIdx == 1){
for (int i = 0; i < offGridThrust.Count; i++) {
offGridThrust[i].SetValue("Override", offGridThrust[i].GetMaximum<float>("Override") * percent);
}
}
for (int i = 0; i < decThrusters.Count; i++) {
decThrusters[i].SetValue("Override", 0f);
}
} else {
for (int i = 0; i < incThrusters.Count; i++) {
incThrusters[i].SetValue("Override", 0f);
}
for (int i = 0; i < decThrusters.Count; i++) {
decThrusters[i].SetValue("Override", decThrusters[i].GetMaximum<float>("Override") * (-percent));
}
}
return dr;
}

double maxTo(double src, double max) {
if(Math.Abs(src) > 1) {
if (src > 0) {
if (src > max) return max;
else return src;
} else {
if (src < -max) return -max;
else return src;
}
} else {
if(Math.Abs(src)>0.1)
return src>0?1:-1;
else return 0;
}
}

void sendSignal() {
MatrixD refWorldMatrix = Cockpit.WorldMatrix;
Vector3D currentPos = Cockpit.CubeGrid.GridIntegerToWorld(Cockpit.Position);
Vector3D speed = Cockpit.GetShipVelocities().LinearVelocity;

IMyRadioAntenna ant = GridTerminalSystem.GetBlockWithName(stAName) as IMyRadioAntenna;
if (i == 0) {
string message = motherCode + ":" + refWorldMatrix.M11+","+refWorldMatrix.M12+","+refWorldMatrix.M13+","+refWorldMatrix.M14+","+
refWorldMatrix.M21+","+refWorldMatrix.M22+","+refWorldMatrix.M23+","+refWorldMatrix.M24+","+
refWorldMatrix.M31+","+refWorldMatrix.M32+","+refWorldMatrix.M33+","+refWorldMatrix.M34+","+
refWorldMatrix.M41+","+refWorldMatrix.M42+","+refWorldMatrix.M43+","+refWorldMatrix.M44+","+
speed.X+","+speed.Y+","+speed.Z;
if (HaveFoundTarget) {
message += "," + LockTarget.Position.X + "," + LockTarget.Position.Y + "," + LockTarget.Position.Z;
}
ant.TransmitMessage(message);
}

if (gcTargetPanel != null) {
if (HaveFoundTarget) {
gcTargetPanel.WritePublicTitle("[T:" + LockTarget.Position.X + ":" + LockTarget.Position.Y + ":" + LockTarget.Position.Z + ":"
+ LockTarget.Velocity.X + ":" + LockTarget.Velocity.Y + ":" + LockTarget.Velocity.Z);
} else {
gcTargetPanel.WritePublicTitle("");
}
}

i = (i+1) % 40;
}

void MaintainSpeed() {
MatrixD refWorldMatrix = Cockpit.WorldMatrix;
MatrixD refLookAtMatrix = MatrixD.CreateLookAt(new Vector3D(0,0,0), refWorldMatrix.Forward, refWorldMatrix.Up);
Vector3D maintainSpeedToMe = Vector3D.TransformNormal(maintainSpeed - Cockpit.GetShipVelocities().LinearVelocity, refLookAtMatrix);

// 计算转向
if (flyByOn) {
if (HaveFoundTarget) {
// do nothing
} else if (homingTurret!=null && homingTurret.HasTarget){
Vector3D direction;
Vector3D.CreateFromAzimuthAndElevation(homingTurret.Azimuth, homingTurret.Elevation, out direction);
Vector3D worldDirection = Vector3D.TransformNormal(direction, homingTurret.WorldMatrix);
Vector3D myDirection = Vector3D.TransformNormal(worldDirection, refLookAtMatrix);
// debugInfo = direction.ToString();
SetGyroYaw(60 * AimRatio * myDirection.X);
SetGyroPitch(60 * AimRatio * myDirection.Y);
SetGyroOverride(true);
} else {
if (!isApproach) {
Vector3D shipDirectionToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Forward, refLookAtMatrix));
MatrixD refLookAtMatrixUp = MatrixD.CreateLookAt(new Vector3D(0,0,0), refWorldMatrix.Up, refWorldMatrix.Backward);
Vector3D shipRollToMe = new Vector3D(0,0,0);
if (upMode) {
shipRollToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Up, refLookAtMatrixUp));
} else {
switch(flyByOffsetDirection) {
case "LEFT":
shipRollToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Left, refLookAtMatrixUp));
break;
case "RIGHT":
shipRollToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Right, refLookAtMatrixUp));
break;
case "UP":
shipRollToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Up, refLookAtMatrixUp));
break;
case "DOWN":
shipRollToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Down, refLookAtMatrixUp));
break;
case "FORWARD":
shipRollToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Up, refLookAtMatrixUp));
break;
case "BACKWARD":
shipDirectionToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Backward, refLookAtMatrix));
shipRollToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Up, refLookAtMatrixUp));
break;
}
}
// debugInfo = -AimRatio*shipDirectionToMe.X + "";
if (needFlyByAim) {
Vector3D flyByAimPositionToMe = Vector3D.Normalize(Vector3D.TransformNormal(flyByAimPosition - MePosition, refLookAtMatrix));
SetGyroYaw(AimRatio*flyByAimPositionToMe.X*60);
SetGyroPitch(AimRatio*flyByAimPositionToMe.Y*60);
} else {
SetGyroYaw(AimRatio*shipDirectionToMe.X*60);
SetGyroPitch(AimRatio*shipDirectionToMe.Y*60);
}

var naturalGravity = Cockpit.GetNaturalGravity();
var naturalGravityLength = naturalGravity.Length();
naturalGravity = (naturalGravityLength > 0 ? naturalGravity / naturalGravityLength : new Vector3D(0,0,0));
if (naturalGravityLength > 0) {
// VTOL roll adjust
var forward = Cockpit.WorldMatrix.Forward;
var left = Cockpit.WorldMatrix.Left;

var vertialPlaneLaw = Vector3D.Normalize(new Vector3D(naturalGravity.Y * forward.Z - naturalGravity.Z * forward.Y,
naturalGravity.Z * forward.X - naturalGravity.X * forward.Z,
naturalGravity.X * forward.Y - naturalGravity.Y * forward.X));
var angle = Math.Asin(left.Dot(vertialPlaneLaw));
var diff = Math.PI / 2 + angle;
var leftOrRight = Math.Acos(left.Dot(naturalGravity));
if (leftOrRight > Math.PI / 2) {
diff = -diff;
}
// use roll to get side speed in gravity
// Vector3D maintainSpeedToMe = Vector3D.TransformNormal(maintainSpeed - Cockpit.GetShipVelocities().LinearVelocity, refLookAtMatrix);
var sideRoll = maintainSpeedToMe.X * 0.01f; // radio
if (sideRoll > 0.5f) sideRoll = 0.5f;
if (sideRoll < -0.5f) sideRoll = -0.5f;
if (Math.Abs(sideRoll) < 0.05f) sideRoll = 0;
diff += sideRoll; // ?
// debugInfo = Math.Round(diff, 2) + "";
if (Math.Abs(diff) > 0.0001f) { // death zone
SetGyroRoll(-QERatio*diff*60);
} else {
SetGyroRoll(-AimRatio*shipRollToMe.X);
}
} else {
SetGyroRoll(-AimRatio*shipRollToMe.X);
}
SetGyroOverride(true);
}

}
}

if(((flyByOn && isApproach) || dockingOn) && notDocked()) {
Vector3D shipDirectionToMe = new Vector3D(0,0,0);
switch(dockingForward) {
case "LEFT":
shipDirectionToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Left, refLookAtMatrix));
break;
case "RIGHT":
shipDirectionToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Right, refLookAtMatrix));
break;
case "UP":
shipDirectionToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Up, refLookAtMatrix));
break;
case "DOWN":
shipDirectionToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Down, refLookAtMatrix));
break;
case "FORWARD":
shipDirectionToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Forward, refLookAtMatrix));
break;
case "BACKWARD":
shipDirectionToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Backward, refLookAtMatrix));
break;
}
// debugInfo = shipDirectionToMe.ToString();
MatrixD refLookAtMatrixUp = MatrixD.CreateLookAt(new Vector3D(0,0,0), refWorldMatrix.Up, refWorldMatrix.Backward);
Vector3D shipRollToMe = new Vector3D(0,0,0);
switch(dockingUp) {
case "LEFT":
shipRollToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Left, refLookAtMatrixUp));
break;
case "RIGHT":
shipRollToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Right, refLookAtMatrixUp));
break;
case "UP":
shipRollToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Up, refLookAtMatrixUp));
break;
case "DOWN":
shipRollToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Down, refLookAtMatrixUp));
break;
case "FORWARD":
shipRollToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Forward, refLookAtMatrixUp));
break;
case "BACKWARD":
shipRollToMe = Vector3D.Normalize(Vector3D.TransformNormal(shipMatrix.Backward, refLookAtMatrixUp));
break;
}

SetGyroYaw(AimRatio*shipDirectionToMe.X);
SetGyroPitch(AimRatio*shipDirectionToMe.Y);
SetGyroRoll(-AimRatio*shipRollToMe.X);
SetGyroOverride(true);

}

// 计算速度
// Vector3D maintainSpeedToMe = Vector3D.TransformNormal(maintainSpeed - Cockpit.GetShipVelocities().LinearVelocity, refLookAtMatrix);
if (flyByOn || (dockingOn && notDocked())) {
 DimSpeedAll(maintainSpeedToMe,refLookAtMatrix);
 }
}

string DimSpeedAll(Vector3D maintainSpeedToMe, MatrixD refLookAtMatrix) {
string dr = "";
Vector3D nowSpeedToMe = Vector3D.TransformNormal(Cockpit.GetShipVelocities().LinearVelocity, refLookAtMatrix);
var naturalGravity = Cockpit.GetNaturalGravity();
var nrl = Cockpit.WorldMatrix.Right.Dot(naturalGravity);
var nud = Cockpit.WorldMatrix.Up.Dot(naturalGravity);
var nbf = Cockpit.WorldMatrix.Backward.Dot(naturalGravity);

DimSpeed(maintainSpeedToMe.X, rightThrusters, leftThrusters, ref thrusterPercentX, nowSpeedToMe.X, lastSpeedX, "LEFT".Equals(dockingApproach)||"RIGHT".Equals(dockingApproach), nrl,0);
lastSpeedX = nowSpeedToMe.X;
dr += DimSpeed(maintainSpeedToMe.Y, upThrusters, downThrusters, ref thrusterPercentY, nowSpeedToMe.Y, lastSpeedY, "UP".Equals(dockingApproach)||"DOWN".Equals(dockingApproach), nud,1);
lastSpeedY = nowSpeedToMe.Y;
DimSpeed(maintainSpeedToMe.Z, backwardThrusters, forwardThrusters, ref thrusterPercentZ, nowSpeedToMe.Z, lastSpeedZ, "FORWARD".Equals(dockingApproach)||"BACKWARD".Equals(dockingApproach), nbf,2);
//debugInfo = dr;
lastSpeedZ = nowSpeedToMe.Z;
return dr;
}

bool notDocked() {
bool isNotLocked = true;
isNotLocked = TestBoolValueForBlockList(landingGears, "IsLocked", false);
if (!isNotLocked) return false;
isNotLocked = TestBoolValueForBlockList(connectors, "IsConnected", false);
if (!isNotLocked) return false;
return true;
}

void ParseMaintainSpeed(string arguments) {
String[] kv = arguments.Split(':');
if (! kv[0].Equals(sonCode)) return;

String[] args = kv[1].Split(',');
List<IMyTerminalBlock> welderList;
switch(args[0]) {
case "FLYBYON":
if (motherCode != null) {
IMyRadioAntenna ant = GridTerminalSystem.GetBlockWithName(stAName) as IMyRadioAntenna;
ant.TransmitMessage(motherCode+":FLYBYON");
}
if (sonCode == null) break;
isSetup = false;
dockingOn=false;
setDampenersOverride(Cockpit, false);
PlayActionList(thrusters, "OnOff_On");
turnOn = true;
PlayActionList(landingGears, "Unlock");
PlayActionList(landingGears, "OnOff_Off");
PlayActionList(connectors, "Unlock");
PlayActionList(connectors, "OnOff_Off");
List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType<IMyReflectorLight>(blocks);
FilterSameGrid(Me.CubeGrid, ref blocks);
PlayActionList(blocks, "OnOff_On");
flyByOn = true;
ScanOnOff = true;
AimOnOff = 1;
AutoFireOnOff = true;
break;
case "DOCKINGON":
if (motherCode != null) {
IMyRadioAntenna ant = GridTerminalSystem.GetBlockWithName(stAName) as IMyRadioAntenna;
ant.TransmitMessage(motherCode+":DOCKINGON");
}
if (sonCode == null) break;
setDampenersOverride(Cockpit, false);
PlayActionList(thrusters, "OnOff_On");
turnOn = true;
PlayActionList(connectors, "OnOff_On");
PlayActionList(landingGears, "OnOff_On");
flyByOn = false;
ScanOnOff = false;
AimOnOff = 0;
AutoFireOnOff = false;
dockingOn = true;
break;
case ("LOADMISSILEON"):
if (motherCode != null) {
IMyRadioAntenna ant = GridTerminalSystem.GetBlockWithName(stAName) as IMyRadioAntenna;
ant.TransmitMessage(motherCode+":LOADMISSILEON");
}
if (sonCode == null) break;
welderList = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType<IMyShipWelder> (welderList);
PlayActionList(welderList, "OnOff_On");
break;
case ("FIREMISSILEON"):
if (motherCode != null) {
IMyRadioAntenna ant = GridTerminalSystem.GetBlockWithName(stAName) as IMyRadioAntenna;
ant.TransmitMessage(motherCode+":FIREMISSILEON");
}
if (sonCode == null) break;
welderList = new List<IMyTerminalBlock>();
GridTerminalSystem.GetBlocksOfType<IMyShipWelder> (welderList);
PlayActionList(welderList, "OnOff_Off");
List<IMyTerminalBlock> timerList = new List<IMyTerminalBlock>();
GridTerminalSystem.SearchBlocksOfName("Timer Block Miss", timerList);
PlayActionList(timerList, "TriggerNow");
ScanOnOff = false;
AimOnOff = 0;
AutoFireOnOff = false;
break;
case "DETRANSON":
if (motherCode != null) {
IMyRadioAntenna ant = GridTerminalSystem.GetBlockWithName(stAName) as IMyRadioAntenna;
ant.TransmitMessage(motherCode+":DETRANSON");
}
if (sonCode == null) break;
turnOn = false;
PlayActionList(connectors, "Unlock");
PlayActionList(connectors, "OnOff_Off");
PlayActionList(landingGears, "OnOff_On");
PlayActionList(landingGears, "Lock");
break;
case "TRANSON":
if (motherCode != null) {
IMyRadioAntenna ant = GridTerminalSystem.GetBlockWithName(stAName) as IMyRadioAntenna;
ant.TransmitMessage(motherCode+":TRANSON");
}
if (sonCode == null) break;
turnOn = false;
PlayActionList(connectors, "OnOff_On");
PlayActionList(connectors, "Lock");
PlayActionList(landingGears, "Unlock");
PlayActionList(landingGears, "OnOff_Off");
break;
default:
break;
}

if(args.Count() < 19) return;
shipMatrix = new MatrixD(Convert.ToDouble(args[0]),Convert.ToDouble(args[1]),Convert.ToDouble(args[2]),Convert.ToDouble(args[3]),
Convert.ToDouble(args[4]),Convert.ToDouble(args[5]),Convert.ToDouble(args[6]),Convert.ToDouble(args[7]),
Convert.ToDouble(args[8]),Convert.ToDouble(args[9]),Convert.ToDouble(args[10]),Convert.ToDouble(args[11]),
Convert.ToDouble(args[12]),Convert.ToDouble(args[13]),Convert.ToDouble(args[14]),Convert.ToDouble(args[15]));

MatrixD refWorldMatrix = Cockpit.WorldMatrix;
MatrixD refLookAtMatrix = MatrixD.CreateLookAt(new Vector3D(0,0,0), refWorldMatrix.Forward, refWorldMatrix.Up);
Vector3D shipPosition = new Vector3D(shipMatrix.M41, shipMatrix.M42, shipMatrix.M43);
Vector3D targetPosition = new Vector3D(0,0,0);

Vector3D myPosition = Cockpit.CubeGrid.GridIntegerToWorld(Cockpit.Position);
Vector3D myToShipPosition = myPosition - shipPosition;
MatrixD shipLookAtMatrix = MatrixD.CreateLookAt(new Vector3D(0,0,0), shipMatrix.Forward, shipMatrix.Up);
myToShipPosition = Vector3D.TransformNormal(myToShipPosition, shipLookAtMatrix);
distanceInfo=Math.Round(-myToShipPosition.X,2) + " " + Math.Round(myToShipPosition.Y,2) + " " + Math.Round(-myToShipPosition.Z,2);

targetPosition = calcApproach(myToShipPosition, shipPosition, ref isApproach);
// debugInfo = "debug 1 " + isApproach;
if (args.Count() >= 22) {
flyByAimPosition = new Vector3D(Convert.ToDouble(args[19]),Convert.ToDouble(args[20]),Convert.ToDouble(args[21]));
needFlyByAim = true;
} else {
needFlyByAim = false;
}

// 计算速度

if (flyByOn) {
if (!isApproach) {

switch(flyByOffsetDirection) {
case "LEFT":
targetPosition = shipPosition + shipMatrix.Left * flyByDistance + shipMatrix.Forward * flyByForwardDistance + shipMatrix.Up * flyByUpDistance;
break;
case "RIGHT":
targetPosition = shipPosition + shipMatrix.Right * flyByDistance + shipMatrix.Forward * flyByForwardDistance + shipMatrix.Up * flyByUpDistance;
break;
case "UP":
targetPosition = shipPosition + shipMatrix.Up * flyByDistance + shipMatrix.Forward * flyByForwardDistance + shipMatrix.Up * flyByUpDistance;
break;
case "DOWN":
targetPosition = shipPosition + shipMatrix.Down * flyByDistance + shipMatrix.Forward * flyByForwardDistance + shipMatrix.Up * flyByUpDistance;
break;
case "FORWARD":
targetPosition = shipPosition + shipMatrix.Forward * flyByDistance + shipMatrix.Up * flyByUpDistance;
break;
case "BACKWARD":
targetPosition = shipPosition + shipMatrix.Backward * flyByDistance + shipMatrix.Up * flyByUpDistance;
break;
}

}
}

if (dockingOn) {
if (isApproach) {
targetPosition = shipPosition + shipMatrix.Forward * dockingForwardDistance + shipMatrix.Left * dockingLeftDistance + shipMatrix.Up * dockingUpDistance;
// to maintain some speed when docking, modify the target position deeper.
double diffStop = 0.1d;
switch(dockingApproach) {
case "LEFT":
targetPosition -= shipMatrix.Left * diffStop;
break;
case "RIGHT":
targetPosition -= shipMatrix.Right * diffStop;
break;
case "UP":
targetPosition -= shipMatrix.Up * diffStop;
break;
case "DOWN":
targetPosition -= shipMatrix.Down * diffStop;
break;
case "FORWARD":
targetPosition -= shipMatrix.Forward * diffStop;
break;
case "BACKWARD":
targetPosition -= shipMatrix.Backward * diffStop;
break;
}
}
}

Vector3D diffPosition = targetPosition - myPosition;
Vector3D shipSpeed = new Vector3D(Convert.ToDouble(args[16]), Convert.ToDouble(args[17]), Convert.ToDouble(args[18]));

bool isClose = Math.Abs(myToShipPosition.X) < shipWidth && Math.Abs(myToShipPosition.Y) < shipHeight && Math.Abs(myToShipPosition.Z) < shipLength && (!isApproach);
Vector3D shipSpeedBaseShip = Vector3D.TransformNormal(shipSpeed, shipLookAtMatrix);
Vector3D targetPositionBaseShip = Vector3D.TransformNormal(targetPosition, shipLookAtMatrix);
Vector3D myPositionBaseShip = Vector3D.TransformNormal(myPosition, shipLookAtMatrix);
Vector3D diffPositionBaseShip = targetPositionBaseShip - myPositionBaseShip;

if (isClose) {
Vector3D m2s = myPosition - shipPosition;
m2s = Vector3D.TransformNormal(m2s, shipLookAtMatrix);
m2s = new Vector3D(m2s.X / shipWidth, m2s.Y / shipHeight, m2s.Z / shipLength);
m2s = Vector3D.TransformNormal(m2s, shipMatrix);
Base6Directions.Direction myToShipDir = shipMatrix.GetClosestDirection(m2s);
//debugInfo = myToShipDir.ToString();

switch (myToShipDir)
{
case Base6Directions.Direction.Forward:
diffPositionBaseShip.Z = Math.Min(diffPositionBaseShip.Z, 0);
break;
case Base6Directions.Direction.Backward:
diffPositionBaseShip.Z = Math.Max(diffPositionBaseShip.Z, 0);
break;
case Base6Directions.Direction.Left:
diffPositionBaseShip.X = Math.Min(diffPositionBaseShip.X, 0);
break;
case Base6Directions.Direction.Right:
diffPositionBaseShip.X = Math.Max(diffPositionBaseShip.X, 0);
break;
case Base6Directions.Direction.Down:
diffPositionBaseShip.Y = Math.Min(diffPositionBaseShip.Y, 0);
break;
case Base6Directions.Direction.Up:
diffPositionBaseShip.Y = Math.Max(diffPositionBaseShip.Y, 0);
break;
}
//debugInfo += displayVector3D(diffPositionBaseShip);

} else {
//debugInfo = "not close";
}

Vector3D aSpeed = new Vector3D(adjustSpeed(diffPositionBaseShip.X), adjustSpeed(diffPositionBaseShip.Y), adjustSpeed(diffPositionBaseShip.Z));
Vector3D mSpeedBaseShip = shipSpeedBaseShip + aSpeed;
maintainSpeed = Vector3D.TransformNormal(mSpeedBaseShip, shipMatrix);
}

string displayVector3D(Vector3D tar) {
return Math.Round(tar.X, 2) + ", " + Math.Round(tar.Y, 2) + ", " + Math.Round(tar.Z, 2);
}

double adjustSpeed(double distance) {
var speed = distance;
double abs = Math.Abs(speed);
double ret = 0;
if (abs > 100) ret = 10;
else ret = abs / 10;

if (speed > 0) return ret;
else return -ret;
}

Vector3D calcApproach(Vector3D myToShipPosition, Vector3D shipPosition, ref bool isApproach) {
MatrixD refWorldMatrix = Cockpit.WorldMatrix;
MatrixD shipLookAtMatrix = MatrixD.CreateLookAt(new Vector3D(0,0,0), shipMatrix.Forward, shipMatrix.Up);
Vector3D targetPosition = new Vector3D(0,0,0);
float delta = 2f;
Vector3D approachPos = shipPosition + shipMatrix.Forward * dockingApproachDistanceForward + shipMatrix.Left * dockingApproachDistanceLeft + shipMatrix.Up * dockingApproachDistanceUp;
Vector3D apToShip = Vector3D.TransformNormal(approachPos - shipPosition,shipLookAtMatrix);
//debugInfo = (myToShipPosition - apToShip).Length() + " ";

if (flyByOn) {
if (isApproach == false) return targetPosition;
if ((myToShipPosition - apToShip).Length() < delta) {
isApproach = false;
return targetPosition;
} else {
return approachPos;
}
}

if(dockingOn) {
if (isApproach == true) return targetPosition;
if ((myToShipPosition - apToShip).Length() < delta) {
isApproach = true;
return targetPosition;
} else {
return approachPos;
}
}
return targetPosition;
}

void findByGroup(string groupName, List<IMyTerminalBlock> blocks) {
var group = GridTerminalSystem.GetBlockGroupWithName(groupName);
if (group == null) return;
group.GetBlocks(blocks);
}


/*
/// Whip's Rotor Thruster Manager v29 - 11/22/17 ///
/________________________________________________
Description:

This code allows you to control your thrusters that are attached through rotors, connectors, or pistone!
________________________________________________
How do I use this?

1) Name a seat or remote on the main grid with the name tag "Reference"

2) Place a program block with this code

3) Attach your off-grid thrusters however you like.

4) Enjoy!

________________________________________________
Arguments

"on":
Toggles program control of rotor thrusters on

"off":
Toggles program control of rotor thrusters off

"toggle":
Toggles program control of rotor thrusters on/off

"dampeners_on":
Toggles dampener function of rotor thrust on

"dampeners_off":
Toggles dampener function of rotor thrust off

"dampeners_toggle" or "dampeners_switch":
Toggles dampener function of rotor thrust on/off

________________________________________________
Author's Notes

I hope y'all enjoy this code. I hope it makes VTOL and vector thrust craft more feasible :)

- Whiplash141
*/

//-----------------------------------------------
//         CONFIGURABLE VARIABLES
//-----------------------------------------------

const string controlSeatNameTag = "Reference";
//Name of the reference control seat

const string ignoredThrustNameTag = "Ignore";
//Name tag of thrusters that the code will ignore

bool ignoreThrustersOnConnectors = true;

bool turnOnRotorThrustersWhenDisabled = false;
//If you disable the code using arguments, this will control if the thrusters will default to the
//on or off state

bool useRotorThrustAsInertialDampeners = true;
//If the rotor thrusters will be treated as inertial dampeners

const double dampenerScalingFactor = 50;
//This controls how responsive the dampeners are. Higher numbers mean quicker response but
//can also lead to oscillations

const double fullBurnToleranceAngle = 30;
//Max angle (in degrees) that a thruster can be off axis of input direction and still
//receive maximum thrust output

const double maxThrustAngle = 90;
//Max angle (in degrees) that a thruster can deviate from the desired travel direction
//and still be controlled with movement keys

const double minDampeningAngle = 75;
//Minimum angle (in degrees) between a thruster's dampening direction and desired move direction
//that is allowed for dampener function

bool referenceIsOnSameGridAsProgram = true; //recommended setting: true
//The Churrosaur wanted this as boolean b/c he is crazy
//What's it do? It tells the code if it should ignore any references that are not on the same grid
//Why do you want this on? It stops the code from grabbing reference blocks on other grids.
//  this stops you from needing to rename yor reference blocks for each ship :)

//-----------------------------------------------
//         No touching below this line
//-----------------------------------------------
const double updatesPerSecond = 10;
//Number of updates per second
const double timeMaxCycle = 1 / updatesPerSecond;
double timeCurrentCycle = 0;
const double refreshInterval = 10;
double refreshTime = 141;
bool isSetup = false;
bool turnOn = true;

double maxThrustDotProduct = Math.Cos(maxThrustAngle * Math.PI / 180);
double minDampeningDotProduct = Math.Cos(minDampeningAngle * Math.PI / 180);
double fullBurnDotProduct = Math.Cos(fullBurnToleranceAngle * Math.PI / 180);

List<IMyShipController> referenceList = new List<IMyShipController>();
List<IMyThrust> offGridThrust = new List<IMyThrust>();
List<IMyThrust> onGridThrust = new List<IMyThrust>();

IMyShipController thisReferenceBlock = null;
Vector3D lastSpeedVector = new Vector3D(0,0,0);

void Main_RT(string argument, UpdateType updateType)
{
if ((updateType & (UpdateType.Update1 | UpdateType.Update10 | UpdateType.Update100)) == 0) //if not in an update loop
ProcessArgument(argument);

if ((updateType & UpdateType.Update1) == 0) //only runs bulk of logic when triggered by itself
return;

timeCurrentCycle += 1.0/60.0;
refreshTime += 1.0/60.0;

// if (!isSetup || refreshTime >= refreshInterval)
if (!isSetup )
{
isSetup = GrabBlocks();
refreshTime = 0;
}

if (!isSetup)
return;

if (timeCurrentCycle >= timeMaxCycle)
{
try
{
Echo("WMI Rotor Thruster\nManager... " + RunningSymbol() + "\n");

//Gets reference block that is under control
thisReferenceBlock = GetControlledShipController(referenceList);

Echo($"Off-Grid Thrusters: {offGridThrust.Count}");

var shipSpeed = thisReferenceBlock.GetShipSpeed();

var travelVec = thisReferenceBlock.GetShipVelocities().LinearVelocity;
if (travelVec.LengthSquared() > 0)
{
travelVec = Vector3D.Normalize(travelVec);
}

//Desired travel vector construction
var inputVec = thisReferenceBlock.MoveIndicator; //raw input vector
var desiredDirection = Vector3D.TransformNormal(inputVec, thisReferenceBlock.WorldMatrix); //world relative input vector
if (desiredDirection.LengthSquared() > 0)
{
desiredDirection = Vector3D.Normalize(desiredDirection);
}

// flyby adjust
var nowSpeed = Cockpit.GetShipVelocities().LinearVelocity;
if (flyByOn || dockingOn) {
var haveA = nowSpeed - lastSpeedVector;
var needA = maintainSpeed - haveA;
//desiredDirection = Vector3D.Normalize(needA);
Vector3D maintainSpeedChange = maintainSpeed - nowSpeed;
MatrixD refLookAtMatrix = MatrixD.CreateLookAt(new Vector3D(), Cockpit.WorldMatrix.Forward, Cockpit.WorldMatrix.Up); 
Vector3D maintainSpeedChangeToMe = Vector3D.TransformNormal(maintainSpeedChange, refLookAtMatrix); 
desiredDirection = maintainSpeedChange * 1; // ratio
//debugInfo = displayVector3D(maintainSpeedChangeToMe);
}
lastSpeedVector = nowSpeed;

bool dampenersOn = thisReferenceBlock.DampenersOverride;
dampenersOn = true; // use with flyby script only
if (onGridThrust.Count == 0)
{
dampenersOn = useRotorThrustAsInertialDampeners;
}

string codeStatus = turnOn ? "Enabled" : "Disabled";
string dampenerStatus = dampenersOn ? "Enabled" : "Disabled";

Echo($"Code status: {codeStatus}\nDampeners: {dampenerStatus}");

if(Math.Abs(forwardMoveIndicator) < 0.01 && (flyByOn||dockingOn)) {
//donothing
}else{
 CancelGravity(offGridThrust, onGridThrust, thisReferenceBlock);
}
ApplyThrust(offGridThrust, travelVec, shipSpeed, desiredDirection, dampenersOn, turnOn);
timeCurrentCycle = 0;
}
catch
{
isSetup = false;
}
}
}

void ProcessArgument(string arg)
{
switch( arg.ToLower() )
{
case "on":
turnOn = true;
break;
case "off":
turnOn = false;
break;
case "toggle":
turnOn = !turnOn;
break;
case "dampeners_on":
useRotorThrustAsInertialDampeners = true;
break;
case "dampeners_off":
useRotorThrustAsInertialDampeners = false;
break;
case "dampeners_toggle":
case "dampeners_switch":
useRotorThrustAsInertialDampeners = !useRotorThrustAsInertialDampeners;
break;
}
}

bool GrabBlocks()
{
//Grab our refererence blocks
if (referenceIsOnSameGridAsProgram)
GridTerminalSystem.GetBlocksOfType(referenceList, block => block.CubeGrid == Me.CubeGrid && block.CustomName.ToLower().Contains(controlSeatNameTag.ToLower()));
else
GridTerminalSystem.GetBlocksOfType(referenceList, block => block.CustomName.ToLower().Contains(controlSeatNameTag.ToLower()));

if (referenceList.Count == 0)
{
Echo($"[ERROR]: No remote or control seat with name tag '{controlSeatNameTag}' was found");
return false;
}

//Checks if thruster is attached via connector
if (!ignoreThrustersOnConnectors)
{
GridTerminalSystem.GetBlocksOfType(offGridThrust, block => block.CubeGrid != referenceList[0].CubeGrid && !block.CustomName.ToLower().Contains(ignoredThrustNameTag.ToLower()));
}
else //ignores any thrusters attached via connectors (this is helpful for docking and stuff)
{
var connectors = new List<IMyShipConnector>();
var connectorGrids = new List<IMyCubeGrid>();
GridTerminalSystem.GetBlocksOfType(connectors, block => block.CubeGrid != referenceList[0].CubeGrid);

foreach (IMyShipConnector thisConnector in connectors)
{
connectorGrids.Add(thisConnector.CubeGrid);
}

GridTerminalSystem.GetBlocksOfType(offGridThrust, block => block.CubeGrid != referenceList[0].CubeGrid && !connectorGrids.Contains(block.CubeGrid) && !block.CustomName.ToLower().Contains(ignoredThrustNameTag.ToLower()));
}

if (offGridThrust.Count == 0)
{
Echo("[ERROR]: No off grid thrusters found");
return false;
}

//Get number of on-grid thrusters to determine if dampeners should be turned on
GridTerminalSystem.GetBlocksOfType(onGridThrust, block => block.CubeGrid == referenceList[0].CubeGrid);
if (onGridThrust.Count == 0)
{
Echo("[INFO]: No on grid thrusters found");
}

return true;
}

IMyShipController GetControlledShipController(List<IMyShipController> SCs)
{
foreach (IMyShipController thisController in SCs)
{
if (thisController.IsUnderControl && thisController.CanControlShip)
return thisController;
}

return SCs[0];
}

List<IMyThrust> upwardThrusters = new List<IMyThrust>();

void CancelGravity(List<IMyThrust> offGridThrusters, List<IMyThrust> onGridThrusters, IMyShipController controller)
{
upwardThrusters.Clear();

var gravityVec = controller.GetNaturalGravity();
if (Vector3D.IsZero(gravityVec))
{
foreach (var block in offGridThrusters)
{
SetThrusterOverride(block, 0.0001f);
}
return;
}

var gravityVecNorm = Vector3D.Normalize(gravityVec);
double thrustSum = 0;
foreach (var block in offGridThrusters)
{
var dot = block.WorldMatrix.Forward.Dot(gravityVecNorm);
if (dot > 0)
{
upwardThrusters.Add(block);
thrustSum += dot * block.MaxEffectiveThrust;
}
else
{
SetThrusterOverride(block, 0f);
}
}

foreach (var block in onGridThrusters)
{
var dot = block.WorldMatrix.Forward.Dot(gravityVecNorm);
if (dot > 0)
thrustSum -= dot * block.CurrentThrust;
}

var mass = controller.CalculateShipMass().PhysicalMass;
var thrustProportion = (mass * gravityVec.Length()) / thrustSum;
Echo("Thrust: " + (thrustProportion * 100).ToString());
foreach (var block in upwardThrusters)
{
SetThrusterOverride(block, 100f * (float)thrustProportion);
}
}

void ApplyThrust(List<IMyThrust> thrusters, Vector3D travelVec, double speed, Vector3D desiredDirectionVec, bool dampenersOn, bool turnOn)
{
if (!turnOn || !notDocked())
{
foreach (IMyThrust thisThrust in thrusters)
{
// thisThrust.Enabled = turnOnRotorThrustersWhenDisabled;
SetThrusterOverride(thisThrust, 0.001f);
}
return;
}

foreach (IMyThrust thisThrust in thrusters)
{
var thrustDirection = thisThrust.WorldMatrix.Forward; //gets the direction that the thruster flame fires
float scale = -(float)thrustDirection.Dot(desiredDirectionVec); //projection of the thruster's direction onto the desired direction

if (scale > maxThrustDotProduct)
{
scale /= (float)fullBurnDotProduct; //scales it so that the thruster output ramps down after the fullBurnToleranceAngle is exceeded

//Dampener approximations
var velocityInThrustDirection = thrustDirection.Dot(travelVec) * speed;
double targetOverride = 0;

if (velocityInThrustDirection < 1)
targetOverride = velocityInThrustDirection * dampenerScalingFactor;
else
targetOverride = velocityInThrustDirection * Math.Abs(velocityInThrustDirection) * dampenerScalingFactor;

SetThrusterOverride(thisThrust, (float)Math.Max(scale * 100f, targetOverride + GetThrusterOverride(thisThrust)));
}

//Dampener approximations
//Checks if :
// - dampeners are allowed
// - thruster is opposing the motion of the vessel
// - Checks if thruster is within the dampening angle tolerance
else if (dampenersOn && thrustDirection.Dot(travelVec) > 0 && thrustDirection.Dot(desiredDirectionVec) <= minDampeningDotProduct)
{
var velocityInThrustDirection = thrustDirection.Dot(travelVec) * speed;
double targetOverride = 0;

if (velocityInThrustDirection < 1)
targetOverride = velocityInThrustDirection * dampenerScalingFactor;
else
targetOverride = velocityInThrustDirection * velocityInThrustDirection * dampenerScalingFactor;

SetThrusterOverride(thisThrust, (float)targetOverride + GetThrusterOverride(thisThrust));
}
else //disables thruster
{
//thisThrust.Enabled = false;
SetThrusterOverride(thisThrust, 0.0001f);
}
}
}

const float oneOverOneHundred = 1f / 100f;
void SetThrusterOverride(IMyThrust thruster, float overrideValue)
{
thruster.ThrustOverridePercentage = overrideValue * oneOverOneHundred;
thruster.Enabled = true;
}

float GetThrusterOverride(IMyThrust thruster)
{
return thruster.GetValue<float>("Override");
}

//Whip's Running Symbol Method v6
int runningSymbolVariant = 0;
string RunningSymbol()
{
runningSymbolVariant++;
string strRunningSymbol = "";

if (runningSymbolVariant == 0)
strRunningSymbol = "|";
else if (runningSymbolVariant == 1)
strRunningSymbol = "/";
else if (runningSymbolVariant == 2)
strRunningSymbol = "--";
else if (runningSymbolVariant == 3)
{
strRunningSymbol = "\\";
runningSymbolVariant = 0;
}

return strRunningSymbol;
}

/*
/// CHANGE LOG ///
v24
* Added ignoreThrustNameTag to allow users to ignore certain thrusters
* Added slow refresh rate warning
* Added more comments

v25
* Added dampenerScalingFactor to scale how fast dampeners react

v26
* Added a 10 second refresh interval to minimize lag on larger grids

v27
* Added argument support to the code to control various parts of the code
* Added Vector3D.TransformNormal instead of what I was doing
* Added gravity compensation

v29
* Changed code to ignore any grids with connectors on them when ignoreThrustersOnConnectors is set to true
* Removed need for timers!
* Added argument documentation
* Code no longer turns thrusters on or off
*/


// vtol start
double[] vt_forwardHis = new double[10];
int vt_forwardHisIdx = 0;
float forwardMoveIndicator;
void Main_VT()
{
List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();

float currentThrustForward = 0f;
float maxThrustForward = 0f;
float currentThrustBackward = 0f;
float maxThrustBackward = 0f;

IMyShipController remote = null;
string CockpitNameTag = "Fighter Cockpit Reference";

IMyMotorStator rotorLeft = null, rotorRight = null, rotorRear = null;

bool debug =false;

const string rotorLeftName = "Advanced Rotor Left";
const string rotorRightName = "Advanced Rotor Right";
const string rotorRearName = "Rotor Rear";

// How far the rotor will lean in forward direction
const float forwardAngle = 2.6f; // angle in rad
// How far the rotor will lean in backward direction
const float backwardAngle = 3f;
// How far the rear rotor will lean to the sides
const float rearAngle = 2.6f;

float targetAngleLeft, targetAngleRight, targetAngleRear;
float leftIndicator, rightIndicator;

string error;
StringBuilder sb = new StringBuilder();
MatrixD inverse;
Vector3D localLinearVelocity, localAngularVelocity;

const float maxAngularVelovityScale = 1;


error = "";

if(remote == null)
{
remote = getBlockByName(CockpitNameTag) as IMyShipController;
}
if(remote == null)
{
error += "Unable to find a remote control on the same grid as the programmable block.\n";
}

if(rotorLeft == null)
{
GridTerminalSystem.GetBlocksOfType<IMyMotorStator>(blocks, x => x.CubeGrid == Me.CubeGrid && x.CustomName == rotorLeftName);
if(blocks.Count > 0)
rotorLeft = blocks[0] as IMyMotorStator;
}
if(rotorLeft == null)
{
error += $"Unable to find a rotor with the name {rotorLeftName} on the same grid as the programmable block.\n";
}

if(rotorRight == null)
{
GridTerminalSystem.GetBlocksOfType<IMyMotorStator>(blocks, x => x.CubeGrid == Me.CubeGrid && x.CustomName == rotorRightName);
if(blocks.Count > 0)
rotorRight = blocks[0] as IMyMotorStator;
}
if(rotorRight == null)
{
error += $"Unable eto find a rotor with the name {rotorRightName} on the same grid as the programmable block.\n";
}

if(rotorRear == null)
{
GridTerminalSystem.GetBlocksOfType<IMyMotorStator>(blocks, x => x.CubeGrid == Me.CubeGrid && x.CustomName == rotorRearName);
if(blocks.Count > 0)
rotorRear = blocks[0] as IMyMotorStator;
}
if(rotorRear == null)
{
error += $"Unable eto find a rotor with the name {rotorRearName} on the same grid as the programmable block.\n";
}

if(error != "")
{
Echo(error);
return;
}

if(notDocked())
{
currentThrustForward = 0;
maxThrustForward = 0;
currentThrustBackward = 0;
maxThrustBackward = 0;

GridTerminalSystem.GetBlocksOfType<IMyThrust>(
blocks,
delegate(IMyTerminalBlock block)
{
if (block.CubeGrid != Me.CubeGrid) return false;
IMyThrust thruster = block as IMyThrust;
double dot = thruster.WorldMatrix.Forward.Dot(remote.WorldMatrix.Backward);
if(dot > 0.99)
{
currentThrustForward += thruster.CurrentThrust;
maxThrustForward += thruster.MaxThrust;
}
else if(dot < -0.99)
{
currentThrustBackward += thruster.CurrentThrust;
maxThrustBackward += thruster.MaxThrust;
}
return false;
});

if (flyByOn || dockingOn) {
double accleHisAvg = 0;
int changeDirSum = 0;
double tester = 1;
for(int i = 0; i < 10; i ++) {
    if (tester * accleHis[2,i] < 0) {
        tester = -tester;
        changeDirSum += 1;
    } 
	accleHisAvg += accleHis[2,i];
}
accleHisAvg = accleHisAvg / 10d;
forwardMoveIndicator = (float) -accleHisAvg/100;
} else {
double forwardNow = currentThrustForward/maxThrustForward - currentThrustBackward/maxThrustBackward;
vt_forwardHis[vt_forwardHisIdx] = forwardNow;
vt_forwardHisIdx = (vt_forwardHisIdx + 1) % 10;
double forwardAvg = 0;
for(int i = 0; i < 10; i++) {
forwardAvg += vt_forwardHis[i];
}
forwardAvg = forwardAvg / 10d;
forwardMoveIndicator = (float)forwardAvg;

}

if (flyByOn || dockingOn) {
if (Math.Abs(forwardMoveIndicator) < 0.05f) forwardMoveIndicator = 0; // dont change angle for small thrust
}

var shipVelocities = remote.GetShipVelocities();
inverse = MatrixD.Transpose(remote.WorldMatrix);
localAngularVelocity = Vector3D.TransformNormal(shipVelocities.AngularVelocity, inverse);
//localLinearVelocity = Vector3D.TransformNormal(shipVelocities.LinearVelocity, inverse);
float rotationY = (float) localAngularVelocity.Y / maxAngularVelovityScale; // >0 = turning left, <0 = turning right
if(rotationY > 1f)
rotationY = 1f;
else if(rotationY < -1f)
rotationY = -1f;
float rotationYABS = rotationY < 0f ? -rotationY : rotationY;
targetAngleRight = forwardMoveIndicator * (forwardMoveIndicator > 0 ? backwardAngle : forwardAngle) * (1f - rotationYABS)
+ rotationYABS * (rotationY * (rotationY > 0f ? backwardAngle : forwardAngle));
targetAngleLeft = -forwardMoveIndicator * (forwardMoveIndicator > 0 ? backwardAngle : forwardAngle) * (1f - rotationYABS)
+ rotationYABS * (rotationY * (rotationY < 0f ? backwardAngle : forwardAngle));
targetAngleRear = rotationY * rearAngle;


if(debug)
{
GridTerminalSystem.GetBlocksOfType<IMyTextPanel>(blocks, x => x.CubeGrid == Me.CubeGrid && x.CustomName.Contains("Debug"));
foreach(IMyTerminalBlock panel in blocks)
{
IMyTextPanel tp = panel as IMyTextPanel;
tp.WritePublicText($@"fThrust: {currentThrustForward:0.00} | {maxThrustForward:0.00}
bThrust: {currentThrustBackward:0.00} | {maxThrustBackward:0.00}
ratio: {forwardMoveIndicator:0.00}
Target angles: {targetAngleLeft:0.00} | {targetAngleRight:0.00}");
}
}

//add by Kaien
var naturalGravityLength = Cockpit.GetNaturalGravity().Length();
if (naturalGravityLength < 0.01f) {
targetAngleRight = 0;
targetAngleLeft = 0;
targetAngleRear = 0;
}

} else {
targetAngleRight = 0;
targetAngleLeft = 0;
targetAngleRear = 0;
}
//add by Kaien notDocked end

if(debug)
Echo(rotorLeftName);
rotorLeft.SetValue<float>("Velocity", OffsetToVelocity(targetAngleLeft - rotorLeft.Angle, 30, debug));
if(debug)
Echo(rotorRightName);
rotorRight.SetValue<float>("Velocity", OffsetToVelocity(targetAngleRight - rotorRight.Angle, 30, debug));
if(debug)
Echo(rotorRearName);
rotorRear.SetValue<float>("Velocity", OffsetToVelocity(targetAngleRear - rotorRear.Angle, 30, debug));
}

float OffsetToVelocity(float offset, float maxVelocity = 30, bool debug = true)
{
offset = (offset + (float)MathHelper.TwoPi) % (float)MathHelper.TwoPi;
if(offset > (float)MathHelper.Pi)
offset -= (float)MathHelper.TwoPi;
offset /= 0.3f;
if(offset > 1)
offset = 1;
else if (offset < -1)
offset = -1;
if(debug)
Echo($"offset: {offset}");
return maxVelocity * (offset * offset * offset);
}
