#region AIR CAR SUPER CONTROL--BY 无用的拉杆

// ========== Thruster Groups / 推进器分组 ==========
string ForwardGroupName = "Forward";
string AftGroupName     = "Aft";
string UpGroupName      = "Up";
string DownGroupName    = "Down";
string LeftGroupName    = "Left";
string RightGroupName   = "Right";

// ========== Cockpit / 驾驶舱 ==========
string CockpitTag = "Reference";

// ========== Cockpit Direction / 驾驶舱方向 ==========
bool InvertForward   = true;
bool InvertLeftRight = false;

// ========== Sensitivity / 灵敏度 ==========
float TurnSensitivity = 10f;

// ========== Assist Features / 辅助功能 ==========
bool  EnableDamping     = false;
float DampingFactor     = 5f;
bool  EnableGravityComp = false;

// ========== Min Altitude Protection / 最低高度保护 ==========
bool  EnableMinAltitude  = false;
float SafeAltitude       = 15f;
float ShipMass           = 100000f;
float HoverSafetyFactor  = 1.2f;
float LiftStrength       = 100f;

// ========== Camera Downward Raycast / 摄像头向下测距 ==========
bool   EnableCameraRaycast = true;
string CameraGroupName     = "CameraDown";
float  CameraMaxRange      = 500f;

// ========== Sound Alarm / 音效警报 ==========
bool   EnableSoundAlarm = true;
string AlarmSoundTag    = "Alarm";

// ========== Gyro / 陀螺仪 ==========
string GyroGroupName = "GyroControl";
bool   EnableGravityAlignWhenControlled = false;
const float GravityAlignResponse = 100f;
const float GravityAlignDamping  = 0.25f;

// ========== Display Layout / 屏幕布局 ==========
// Per-surface display modes are read from the CURRENT COCKPIT'S CustomData.
// 每个 surface 的显示模式从当前驾驶舱方块的 CustomData 读取。
//
// Format / 格式:  comma / space / newline separated digits, one digit per surface index
// 用逗号/空格/换行分隔数字，每个数字对应一个 surface 索引
//
// Value meaning / 数字含义:
//   0 = Off / 关闭
//   1 = HUD (artificial horizon) / 人工地平线
//   2 = LCD (thruster % panel) / 推进器百分比
//   3 = Comms (entertainment) / 娱乐屏
//
// Rules / 规则:
//   - Array length = how many surfaces are active / 数组长度 = 激活的屏数
//   - Surfaces not listed in the array are NOT drawn / 未列出的屏不绘制
//   - Values 4-9 are treated as 0 (Off) / 4~9 按 0（关闭）处理
//   - Lines starting with '#' or '//' are treated as comments / '#' '//' 行注释
//
// Examples / 示例:
//   CustomData = "0,1,2,3"  → screen0=OFF, screen1=HUD, screen2=LCD, screen3=COMMS
//   CustomData = "1,2,3"    → screen0=HUD, screen1=LCD, screen2=COMMS
//   CustomData = "0 3 1 2"  → screen0=OFF, screen1=COMMS, screen2=HUD, screen3=LCD
//   CustomData = "1,1"      → screen0=HUD, screen1=HUD
//   CustomData = ""         → fall back to SurfaceModes default below / 回退到下面的默认值
//
// If the cockpit's CustomData is empty, the fallback below is used.
// 如果驾驶舱 CustomData 为空，则使用下面的默认回退。
int[] SurfaceModes = { 0, 1, 2, 3 };

bool EnableLcd   = true;   // Master switch for LCD / LCD 总开关
bool EnableHud   = true;   // Master switch for HUD / HUD 总开关
bool EnableComms = true;   // Master switch for Comms / Comms 总开关
bool LcdFillMode = true;   // Fill entire surface / 填充模式

// ========== Runtime Screen Modes (parsed from CustomData) / 运行时屏幕模式 ==========
int[]  _customModes        = null;   // Parsed from current cockpit's CustomData / 从当前驾驶舱 CustomData 解析
string _lastCustomData     = null;   // Last raw CustomData string / 上次原始 CustomData
IMyShipController _lastCustomDataCockpit = null;   // Cockpit the cache belongs to / 缓存对应的驾驶舱

// ========== Runtime State / 运行时状态 ==========
List<IMyShipController> cockpitList = new List<IMyShipController>();
IMyShipController currentCockpit = null;

List<IMyThrust> forwardThrusters = new List<IMyThrust>();
List<IMyThrust> aftThrusters     = new List<IMyThrust>();
List<IMyThrust> upThrusters      = new List<IMyThrust>();
List<IMyThrust> downThrusters    = new List<IMyThrust>();
List<IMyThrust> leftThrusters    = new List<IMyThrust>();
List<IMyThrust> rightThrusters   = new List<IMyThrust>();
List<IMyThrust> allThrusters     = new List<IMyThrust>();

List<IMyGyro>        gyros       = new List<IMyGyro>();
List<IMySoundBlock>  alarmSounds = new List<IMySoundBlock>();
List<IMyCameraBlock> cameras     = new List<IMyCameraBlock>();

int   _tick                 = 0;
int   _refreshCounter       = 0;
bool  strafeLock            = false;
bool  altitudeAlert         = false;
float currentAltitude       = -1f;
float currentCameraAltitude = -1f;
float currentHoverPercent   = 0f;
float _lastCameraAltitude   = -1f;

double _runtimeTime    = 0;
bool   _lastAlarmState = false;

float outForward = 0f, outAft = 0f, outUp = 0f, outDown = 0f, outLeft = 0f, outRight = 0f;

SciFiLcd   _lcd;
SciFiHud   _hud;
SciFiComms _comms;

Program()
{
    Runtime.UpdateFrequency = UpdateFrequency.Update1;
    _lcd   = new SciFiLcd(this);
    _hud   = new SciFiHud(this);
    _comms = new SciFiComms(this);
    RefreshAll();
}

void Main(string argument, UpdateType updateType)
{
    if ((updateType & (UpdateType.Trigger | UpdateType.Terminal | UpdateType.Script)) != 0)
    {
        switch (argument.ToLower())
        {
            case "k":        EnableGravityAlignWhenControlled = !EnableGravityAlignWhenControlled; break;
            case "refresh":  RefreshAll(); ForceReloadCustomData(); break;
            case "damp":     EnableDamping = !EnableDamping; break;
            case "grav":     EnableGravityComp = !EnableGravityComp; break;
            case "height":   EnableMinAltitude = !EnableMinAltitude; break;
            case "camera":   EnableCameraRaycast = !EnableCameraRaycast; break;
            case "flip":     InvertForward = !InvertForward; break;
            case "fliplr":   InvertLeftRight = !InvertLeftRight; break;
            case "lcd":      EnableLcd = !EnableLcd; break;
            case "hud":      EnableHud = !EnableHud; break;
            case "comms":    EnableComms = !EnableComms; break;
            case "alarm":    EnableSoundAlarm = !EnableSoundAlarm; break;
            case "lcdfit":   LcdFillMode = !LcdFillMode; break;

            // Temporary runtime overrides (do NOT modify CustomData) / 临时覆盖（不改 CustomData）
            case "s0o": SetSurfaceMode(0, 0); break;
            case "s0h": SetSurfaceMode(0, 1); break;
            case "s0l": SetSurfaceMode(0, 2); break;
            case "s0c": SetSurfaceMode(0, 3); break;
            case "s1o": SetSurfaceMode(1, 0); break;
            case "s1h": SetSurfaceMode(1, 1); break;
            case "s1l": SetSurfaceMode(1, 2); break;
            case "s1c": SetSurfaceMode(1, 3); break;
            case "s2o": SetSurfaceMode(2, 0); break;
            case "s2h": SetSurfaceMode(2, 1); break;
            case "s2l": SetSurfaceMode(2, 2); break;
            case "s2c": SetSurfaceMode(2, 3); break;
            case "s3o": SetSurfaceMode(3, 0); break;
            case "s3h": SetSurfaceMode(3, 1); break;
            case "s3l": SetSurfaceMode(3, 2); break;
            case "s3c": SetSurfaceMode(3, 3); break;
            case "s4o": SetSurfaceMode(4, 0); break;
            case "s4h": SetSurfaceMode(4, 1); break;
            case "s4l": SetSurfaceMode(4, 2); break;
            case "s4c": SetSurfaceMode(4, 3); break;
            case "s5o": SetSurfaceMode(5, 0); break;
            case "s5h": SetSurfaceMode(5, 1); break;
            case "s5l": SetSurfaceMode(5, 2); break;
            case "s5c": SetSurfaceMode(5, 3); break;
        }
    }

    if ((updateType & UpdateType.Update1) != 0)
    {
        _runtimeTime += Runtime.TimeSinceLastRun.TotalSeconds;

        HandleGyroControl();

        _tick++;
        if (_tick % 6 == 0) HandleThrusters();
        if (_tick % 3 == 0) DrawScreens();
        HandleAlarm();

        _refreshCounter++;
        if (_refreshCounter >= 60)
        {
            _refreshCounter = 0;
            EchoInfo();
        }

        if (_tick >= 600)
        {
            _tick = 0;
            RefreshAll();
        }
    }
}

// Force reload CustomData on next DrawScreens / 强制下次重读 CustomData
void ForceReloadCustomData()
{
    _lastCustomData = null;
    _lastCustomDataCockpit = null;
}

// Parse a CustomData string into surface mode array / 解析 CustomData 为屏幕模式数组
// Returns null if nothing valid was found / 无有效内容返回 null
int[] ParseModes(string text)
{
    if (string.IsNullOrEmpty(text)) return null;

    var list = new List<int>();
    int i = 0, n = text.Length;
    while (i < n)
    {
        char c = text[i];

        // Comment: '#' or '//' skip to end of line / 注释跳过
        if (c == '#' || (c == '/' && i + 1 < n && text[i + 1] == '/'))
        {
            while (i < n && text[i] != '\n') i++;
            continue;
        }

        // Separators and whitespace / 分隔符和空白
        if (c == ',' || c == ';' || c == ' ' || c == '\t' || c == '\r' || c == '\n')
        {
            i++;
            continue;
        }

        // Digits: each single digit is one mode value / 每个数字字符单独解析
        if (c >= '0' && c <= '9')
        {
            int v = c - '0';
            if (v > 3) v = 0;   // Only 0-3 are valid; other digits → 0 (Off) / 4-9 按 0 处理
            list.Add(v);
            i++;
            continue;
        }

        // Any other character is ignored / 其它字符忽略
        i++;
    }

    if (list.Count == 0) return null;
    return list.ToArray();
}

// Refresh the parsed mode array from current cockpit's CustomData / 从当前驾驶舱 CustomData 刷新模式
void RefreshCockpitCustomModes()
{
    if (currentCockpit == null)
    {
        _customModes = null;
        _lastCustomData = null;
        _lastCustomDataCockpit = null;
        return;
    }

    // Cockpit changed → force reload / 驾驶舱变了 → 强制重读
    if (currentCockpit != _lastCustomDataCockpit)
    {
        _lastCustomDataCockpit = currentCockpit;
        _lastCustomData = null;
    }

    string data = currentCockpit.CustomData ?? "";
    if (data == _lastCustomData) return;   // unchanged / 没变
    _lastCustomData = data;

    var parsed = ParseModes(data);
    _customModes = (parsed != null && parsed.Length > 0) ? parsed : null;
}

// Runtime override: set a surface mode (until CustomData changes) / 临时覆盖
void SetSurfaceMode(int index, int mode)
{
    if (index < 0) return;

    if (_customModes == null)
    {
        int len = (SurfaceModes != null) ? SurfaceModes.Length : 0;
        _customModes = new int[Math.Max(len, index + 1)];
        for (int i = 0; i < _customModes.Length; i++)
            _customModes[i] = (i < len) ? SurfaceModes[i] : 0;
    }
    else if (index >= _customModes.Length)
    {
        var n = new int[index + 1];
        for (int i = 0; i < n.Length; i++)
            n[i] = (i < _customModes.Length) ? _customModes[i] : 0;
        _customModes = n;
    }
    _customModes[index] = mode;
}

// Human-readable mode name / 模式名称
string ModeName(int mode)
{
    switch (mode)
    {
        case 1: return "HUD";
        case 2: return "LCD";
        case 3: return "COMMS";
        default: return "OFF";
    }
}

void RefreshAll()
{
    cockpitList.Clear();
    GridTerminalSystem.GetBlocksOfType(cockpitList,
        b => GridTerminalSystem.CanAccess(b) && b.CanControlShip);

    allThrusters.Clear();
    GridTerminalSystem.GetBlocksOfType(allThrusters,
        t => GridTerminalSystem.CanAccess(t) && t.IsFunctional);

    GetGroup(ForwardGroupName, forwardThrusters);
    GetGroup(AftGroupName,     aftThrusters);
    GetGroup(UpGroupName,      upThrusters);
    GetGroup(DownGroupName,    downThrusters);
    GetGroup(LeftGroupName,    leftThrusters);
    GetGroup(RightGroupName,   rightThrusters);

    gyros.Clear();
    var g = GridTerminalSystem.GetBlockGroupWithName(GyroGroupName);
    if (g != null) g.GetBlocksOfType(gyros, b => GridTerminalSystem.CanAccess(b) && !b.Closed);
    else GridTerminalSystem.GetBlocksOfType(gyros, b => GridTerminalSystem.CanAccess(b) && !b.Closed);
    foreach (var gy in gyros) gy.GyroOverride = true;

    cameras.Clear();
    var camGroup = GridTerminalSystem.GetBlockGroupWithName(CameraGroupName);
    if (camGroup != null)
        camGroup.GetBlocksOfType(cameras, b => GridTerminalSystem.CanAccess(b) && !b.Closed && b.IsFunctional);
    else
        GridTerminalSystem.GetBlocksOfType(cameras,
            b => GridTerminalSystem.CanAccess(b) && !b.Closed && b.IsFunctional && b.CustomName.Contains(CameraGroupName));
    foreach (var cam in cameras)
    {
        if (cam == null || cam.Closed) continue;
        cam.EnableRaycast = true;
    }
    _lastCameraAltitude = -1f;

    alarmSounds.Clear();
    GridTerminalSystem.GetBlocksOfType(alarmSounds,
        s => GridTerminalSystem.CanAccess(s) && !s.Closed && s.CustomName.Contains(AlarmSoundTag));
    foreach (var s in alarmSounds)
    {
        if (s == null || s.Closed) continue;
        s.Stop();
        s.Enabled = false;
    }
    _lastAlarmState = false;

    ClearOrphans();
    ForceReloadCustomData();
}

void GetGroup(string groupName, List<IMyThrust> target)
{
    target.Clear();
    if (string.IsNullOrEmpty(groupName)) return;

    var group = GridTerminalSystem.GetBlockGroupWithName(groupName);
    if (group != null)
    {
        group.GetBlocksOfType(target, t => GridTerminalSystem.CanAccess(t) && t.IsFunctional);
        if (target.Count > 0) return;
    }
    GridTerminalSystem.GetBlocksOfType(target,
        t => GridTerminalSystem.CanAccess(t) && t.IsFunctional && t.CustomName.Contains(groupName));
}

void ClearOrphans()
{
    var assigned = new HashSet<IMyThrust>();
    foreach (var t in forwardThrusters) assigned.Add(t);
    foreach (var t in aftThrusters)     assigned.Add(t);
    foreach (var t in upThrusters)      assigned.Add(t);
    foreach (var t in downThrusters)    assigned.Add(t);
    foreach (var t in leftThrusters)    assigned.Add(t);
    foreach (var t in rightThrusters)   assigned.Add(t);

    foreach (var t in allThrusters)
    {
        if (t == null || t.Closed) continue;
        if (!assigned.Contains(t))
        {
            t.ThrustOverridePercentage = 0f;
            t.Enabled = true;
        }
    }
}

IMyShipController SelectController()
{
    if (cockpitList.Count == 0) return null;

    var named = new List<IMyShipController>();
    foreach (var c in cockpitList)
        if (c.CustomName.Contains(CockpitTag)) named.Add(c);
    var list = named.Count > 0 ? named : cockpitList;

    IMyShipController main = null, active = null;
    foreach (var c in list)
    {
        if (c == null || c.Closed) continue;
        if (c.IsMainCockpit) { main = c; break; }
        if (active == null && c.IsUnderControl) active = c;
    }
    return main ?? active ?? list[0];
}

float MeasureHeight(IMyShipController controller)
{
    double elevation;
    if (controller.TryGetPlanetElevation(MyPlanetElevation.Surface, out elevation))
        return (float)elevation;
    return -1f;
}

float MeasureHeightByCamera()
{
    if (cameras.Count == 0) return -1f;

    for (int i = 0; i < cameras.Count; i++)
    {
        var cam = cameras[i];
        if (cam == null || cam.Closed || !cam.Enabled || !cam.IsFunctional) continue;

        double scanRange = Math.Min((double)CameraMaxRange, cam.AvailableScanRange);
        if (scanRange < 1.0) continue;
        if (!cam.CanScan(scanRange)) continue;

        MyDetectedEntityInfo info = cam.Raycast(scanRange);
        if (info.IsEmpty() || !info.HitPosition.HasValue)
        {
            _lastCameraAltitude = -1f;
            return -1f;
        }

        Vector3D hit = info.HitPosition.Value;
        float d = (float)Vector3D.Distance(cam.GetPosition(), hit);
        if (d < 0f) d = 0f;
        _lastCameraAltitude = d;
        return d;
    }

    return _lastCameraAltitude;
}

float ComputeHoverPercent(IMyShipController controller)
{
    if (ShipMass <= 0) return 0f;

    var gravity = controller.GetNaturalGravity();
    if (gravity.LengthSquared() < 0.01) return 0f;

    float requiredForce = ShipMass * (float)gravity.Length();
    float maxUpForce = 0f;

    foreach (var t in upThrusters)
    {
        if (t == null || t.Closed || !t.IsWorking || !t.Enabled) continue;
        float dot = (float)t.WorldMatrix.Forward.Dot(Vector3D.Normalize(gravity));
        if (dot > 0f) maxUpForce += dot * t.MaxEffectiveThrust;
    }

    if (maxUpForce < 0.01f) return 0f;
    return Math.Min(100f, requiredForce / maxUpForce * 100f);
}

void HandleThrusters()
{
    currentCockpit = SelectController();
    if (currentCockpit == null) return;

    var worldMatrix = currentCockpit.WorldMatrix;
    var velocity    = currentCockpit.GetShipVelocities().LinearVelocity;
    var localVel    = Vector3D.TransformNormal(velocity, MatrixD.Invert(worldMatrix));
    var move        = currentCockpit.MoveIndicator;
    float roll      = currentCockpit.RollIndicator;
    bool adActive   = Math.Abs(move.X) > 0.05f;
    strafeLock = adActive;

    float pFwd = 0f, pAft = 0f, pUp = 0f, pDown = 0f, pLeft = 0f, pRight = 0f;

    float zInput = InvertForward ? -move.Z : move.Z;
    if (zInput > 0.01f) pFwd = zInput * 100f;
    else if (zInput < -0.01f) pAft = -zInput * 100f;

    if (move.Y > 0.01f) pUp = move.Y * 100f;
    else if (move.Y < -0.01f) pDown = -move.Y * 100f;

    if (!adActive)
    {
        float rollInput = InvertLeftRight ? -roll : roll;
        if (rollInput > 0.01f) pLeft = rollInput * 100f;
        else if (rollInput < -0.01f) pRight = -rollInput * 100f;
    }

    if (EnableGravityComp && upThrusters.Count > 0)
    {
        var gravity = currentCockpit.GetNaturalGravity();
        if (gravity.LengthSquared() > 0.01)
        {
            var gravityDir = Vector3D.Normalize(gravity);
            float mass = currentCockpit.CalculateShipMass().PhysicalMass;
            float requiredForce = (float)(mass * gravity.Length());

            float maxUpForce = 0f;
            foreach (var t in upThrusters)
            {
                if (!t.IsWorking) continue;
                float dot = (float)t.WorldMatrix.Forward.Dot(gravityDir);
                if (dot > 0f) maxUpForce += dot * t.MaxEffectiveThrust;
            }
            if (maxUpForce > 0.01f)
                pUp = Math.Max(pUp, Math.Min(100f, requiredForce / maxUpForce * 100f));
        }
    }

    if (EnableDamping)
    {
        float d = DampingFactor;
        if (Math.Abs(move.Z) < 0.01f)
        {
            float zVel = (float)localVel.Z;
            if (InvertForward) zVel = -zVel;
            if (zVel > 0.1f) pAft = Math.Max(pAft, Math.Min(100f, zVel * d));
            else if (zVel < -0.1f) pFwd = Math.Max(pFwd, Math.Min(100f, -zVel * d));
        }
        if (Math.Abs(move.Y) < 0.01f)
        {
            float yVel = (float)localVel.Y;
            if (yVel > 0.1f) pDown = Math.Max(pDown, Math.Min(100f, yVel * d));
            else if (yVel < -0.1f) pUp = Math.Max(pUp, Math.Min(100f, -yVel * d));
        }
        if (!adActive && Math.Abs(roll) < 0.01f)
        {
            float xVel = (float)localVel.X;
            if (InvertLeftRight) xVel = -xVel;
            if (xVel > 0.1f) pLeft = Math.Max(pLeft, Math.Min(100f, xVel * d));
            else if (xVel < -0.1f) pRight = Math.Max(pRight, Math.Min(100f, -xVel * d));
        }
    }

    altitudeAlert = false;
    currentHoverPercent = ComputeHoverPercent(currentCockpit);

    if (EnableMinAltitude)
    {
        float camH = EnableCameraRaycast ? MeasureHeightByCamera() : -1f;
        currentCameraAltitude = camH;

        if (camH > 0)
            currentAltitude = camH;
        else
            currentAltitude = MeasureHeight(currentCockpit);

        if (currentAltitude > 0 && currentAltitude < SafeAltitude)
        {
            altitudeAlert = true;

            float baseThrust = Math.Min(100f, currentHoverPercent * HoverSafetyFactor);
            float t = MathHelper.Clamp(1f - currentAltitude / Math.Max(SafeAltitude, 0.01f), 0f, 1f);
            float protectionThrust = baseThrust + (LiftStrength - baseThrust) * t;
            protectionThrust = MathHelper.Clamp(protectionThrust, 0f, 100f);

            pUp = Math.Max(pUp, protectionThrust);
            pDown = 0f;
        }
    }
    else
    {
        currentCameraAltitude = -1f;
        currentAltitude = -1f;
    }

    outForward = pFwd; outAft = pAft; outUp = pUp; outDown = pDown; outLeft = pLeft; outRight = pRight;

    ApplyGroup(forwardThrusters, pFwd);
    ApplyGroup(aftThrusters, pAft);
    ApplyGroup(upThrusters, pUp);
    ApplyGroup(downThrusters, pDown);

    if (adActive)
    {
        foreach (var t in leftThrusters)  { if (t == null || t.Closed) continue; t.ThrustOverridePercentage = 0f; t.Enabled = false; }
        foreach (var t in rightThrusters) { if (t == null || t.Closed) continue; t.ThrustOverridePercentage = 0f; t.Enabled = false; }
    }
    else
    {
        foreach (var t in leftThrusters)  { if (t == null || t.Closed) continue; t.Enabled = true; t.ThrustOverridePercentage = MathHelper.Clamp(pLeft, 0f, 100f) * 0.01f; }
        foreach (var t in rightThrusters) { if (t == null || t.Closed) continue; t.Enabled = true; t.ThrustOverridePercentage = MathHelper.Clamp(pRight, 0f, 100f) * 0.01f; }
    }
}

void ApplyGroup(List<IMyThrust> group, float percent)
{
    float v = MathHelper.Clamp(percent, 0f, 100f) * 0.01f;
    foreach (var t in group)
    {
        if (t == null || t.Closed) continue;
        t.ThrustOverridePercentage = v;
    }
}

void HandleAlarm()
{
    if (alarmSounds.Count == 0) { _lastAlarmState = false; return; }

    bool shouldEnable = EnableSoundAlarm && altitudeAlert;
    if (shouldEnable == _lastAlarmState) return;
    _lastAlarmState = shouldEnable;

    foreach (var s in alarmSounds)
    {
        if (s == null || s.Closed) continue;
        if (shouldEnable) { s.Enabled = true; s.Play(); }
        else             { s.Stop();       s.Enabled = false; }
    }
}

void HandleGyroControl()
{
    if (gyros.Count == 0) return;

    var controller = currentCockpit;
    if (controller == null && cockpitList.Count > 0) controller = cockpitList[0];
    if (controller == null) return;

    Vector3D gravity = controller.GetNaturalGravity();
    MatrixD refFrame = controller.WorldMatrix;

    Vector3 rotation = new Vector3(0, controller.MoveIndicator.X * TurnSensitivity, 0);

    Vector3 localGravity = Vector3D.TransformNormal(gravity, MatrixD.Invert(refFrame));
    MyShipVelocities currentVel = controller.GetShipVelocities();
    Vector3 localAngularVel = Vector3.TransformNormal(currentVel.AngularVelocity, Matrix.Invert(refFrame));
    float maxDampMul = GravityAlignResponse * GravityAlignDamping;
    Vector3 dampCurve = localAngularVel * Vector3.Abs(localAngularVel) * maxDampMul;
    Vector3 torque = Vector3.Zero;
    bool controlled = controller.IsUnderControl;

    if (controlled)
    {
        if (EnableGravityAlignWhenControlled)
        {
            Vector3 alignVec = Vector3.ClampToSphere(localGravity * 1000, 1) * GravityAlignResponse;
            float rollFix = alignVec.Y > 0 ? (alignVec.X < 0 ? -1 : 1) : alignVec.X;
            Vector3 rollAngleDist = new Vector3(alignVec.Z, 0, -rollFix) + dampCurve;
            torque = Vector3.TransformNormal(rollAngleDist + rotation * 180, refFrame);
        }
        else
        {
            torque = Vector3.TransformNormal(rotation * 180 + dampCurve, refFrame);
        }
    }
    else
    {
        if (gravity.LengthSquared() > 0.01)
        {
            Vector3 alignVec = Vector3.ClampToSphere(localGravity * 1000, 1) * GravityAlignResponse;
            float rollFix = alignVec.Y > 0 ? (alignVec.X < 0 ? -1 : 1) : alignVec.X;
            Vector3 rollAngleDist = new Vector3(alignVec.Z, 0, -rollFix) + dampCurve;
            torque = Vector3.TransformNormal(rollAngleDist, refFrame);
        }
        else
        {
            torque = Vector3.TransformNormal(dampCurve, refFrame);
        }
    }

    foreach (var block in gyros)
    {
        if (block == null || block.Closed) continue;
        Vector3 gyroLocalTorque = Vector3.TransformNormal(torque, Matrix.Invert(block.WorldMatrix));
        block.SetValueFloat("Yaw",   gyroLocalTorque.Y);
        block.SetValueFloat("Roll",  gyroLocalTorque.Z);
        block.SetValueFloat("Pitch", -gyroLocalTorque.X);
    }
}

// Render all screens per CustomData modes / 按 CustomData 中的模式绘制所有屏幕
void DrawScreens()
{
    if (currentCockpit == null) currentCockpit = SelectController();
    if (currentCockpit == null) return;

    RefreshCockpitCustomModes();   // Refresh from CustomData / 从 CustomData 刷新

    var provider = currentCockpit as IMyTextSurfaceProvider;
    if (provider == null) return;

    int[] modes = (_customModes != null && _customModes.Length > 0) ? _customModes : SurfaceModes;
    if (modes == null || modes.Length == 0) return;

    int sc = provider.SurfaceCount;
    int n = Math.Min(modes.Length, sc);

    for (int i = 0; i < n; i++)
    {
        int mode = modes[i];
        if (mode == 0) continue;

        var surface = provider.GetSurface(i);
        if (surface == null) continue;

        switch (mode)
        {
            case 1: if (EnableHud)   _hud.Draw(surface);   break;
            case 2: if (EnableLcd)   _lcd.Draw(surface);   break;
            case 3: if (EnableComms) _comms.Draw(surface); break;
        }
    }
}

void EchoInfo()
{
    Echo("=== Grouped Thrusters / 分组推进器 ===");
    Echo($"Cockpit / 驾驶舱: {currentCockpit?.CustomName ?? "None/无"}");
    Echo($"Fwd/Aft / 前后: {forwardThrusters.Count} / {aftThrusters.Count}");
    Echo($"Up/Down / 上下: {upThrusters.Count} / {downThrusters.Count}");
    Echo($"Left/Right / 左右: {leftThrusters.Count} / {rightThrusters.Count}");
    Echo($"All thrusters / 全部: {allThrusters.Count}");
    Echo($"Gyros / 陀螺仪: {gyros.Count}");
    Echo($"Strafe lock / 左右锁定: {(strafeLock ? "Yes / 是" : "No / 否")}");
    Echo($"Fwd invert / 前后反转: {(InvertForward ? "On / 开" : "Off / 关")}");
    Echo($"LR invert / 左右反转: {(InvertLeftRight ? "On / 开" : "Off / 关")}");
    Echo($"Sensitivity / 灵敏度: {TurnSensitivity:N1}");
    Echo($"Damping / 阻尼: {(EnableDamping ? "On" : "Off")} | Gravity comp / 重力补偿: {(EnableGravityComp ? "On" : "Off")}");
    Echo($"Gravity align(K) / 重力对齐: {(EnableGravityAlignWhenControlled ? "On" : "Off")}");
    string altText = currentAltitude > 0 ? $"{currentAltitude:N1}m" : "Space/Unknown";
    string protText = !EnableMinAltitude ? "Off"
        : (altitudeAlert ? $"Active (below {SafeAltitude:N0}m)" : $"Armed (below {SafeAltitude:N0}m)");
    Echo($"Min alt / 最低高度: {protText} | Current: {altText}");
    string camText = !EnableCameraRaycast ? "Off"
        : (cameras.Count == 0 ? "On (no cameras)"
                              : $"On ({cameras.Count}, {(currentCameraAltitude > 0 ? currentCameraAltitude.ToString("N1") + "m" : "no hit")})");
    Echo($"Camera raycast / 摄像头测距: {camText}");
    Echo($"Mass / 质量: {ShipMass:N0} kg | Hover / 悬停: {currentHoverPercent:N1}%");
    string alarmText = !EnableSoundAlarm ? "Off"
        : (alarmSounds.Count == 0 ? "On (no sound blocks)" : $"On ({alarmSounds.Count})");
    Echo($"Sound alarm / 音效警报: {alarmText}");

    // Screen layout from CustomData / 来自 CustomData 的屏幕布局
    int[] modes = (_customModes != null && _customModes.Length > 0) ? _customModes : SurfaceModes;
    string layout = "";
    if (modes != null)
        for (int i = 0; i < modes.Length; i++)
            layout += (i > 0 ? ", " : "") + $"{i}:{ModeName(modes[i])}";
    Echo($"Surface modes / 屏幕模式: [{layout}]");
    string src = !string.IsNullOrEmpty(_lastCustomData)
        ? "CustomData / 驾驶舱自定义数据"
        : "Script default (CustomData empty) / 脚本默认（自定义数据为空）";
    Echo($"  Source / 来源: {src}");
    Echo($"  Master / 总开关: HUD={(EnableHud ? "On" : "Off")}, LCD={(EnableLcd ? "On" : "Off")}, COMMS={(EnableComms ? "On" : "Off")}");

    Echo("Args: K/damp/grav/height/camera/flip/fliplr/lcd/hud/comms/alarm/lcdfit/refresh");
    Echo("      Temp override / 临时覆盖: s0o s0h s0l s0c ... s5o s5h s5l s5c  (CustomData changes will reset it)");
    Echo("      Cockpit CustomData example / 驾驶舱 CustomData 示例: 0,1,2,3  (0=off,1=HUD,2=LCD,3=Comms)");
}

// ============================================================
//                    Sci-Fi Status LCD / 科幻状态屏
// ============================================================
class SciFiLcd
{
    static readonly Color BG        = new Color(4, 8, 16);
    static readonly Color GRID      = new Color(0, 30, 45);
    static readonly Color PANEL     = new Color(10, 22, 36);
    static readonly Color CYAN      = new Color(0, 220, 255);
    static readonly Color CYAN_DIM  = new Color(0, 100, 120);
    static readonly Color GREEN     = new Color(0, 255, 140);
    static readonly Color MAGENTA   = new Color(255, 40, 180);
    static readonly Color ORANGE    = new Color(255, 130, 30);
    static readonly Color RED       = new Color(255, 40, 40);
    static readonly Color WHITE     = new Color(220, 240, 255);
    static readonly Color DIM       = new Color(45, 65, 85);
    static readonly Color BAR_BG    = new Color(18, 28, 42);

    const string Font = "Monospace";

    Program _p;
    double _animTime = 0;
    Dictionary<IMyTextSurface, double> _animTimes = new Dictionary<IMyTextSurface, double>();

    Vector2 _origin = Vector2.Zero;
    float _sx = 1f, _sy = 1f, _si = 1f;

    public SciFiLcd(Program p) { _p = p; }

    public void Draw(IMyTextSurface surface)
    {
        double dt = _p.Runtime.TimeSinceLastRun.TotalSeconds;
        if (dt < 0 || dt > 0.2) dt = 0;
        double t;
        if (!_animTimes.TryGetValue(surface, out t)) t = 0;
        t += dt;
        if (t > 3600) t -= 3600;
        _animTimes[surface] = t;
        _animTime = t;

        surface.ContentType = ContentType.SCRIPT;
        surface.Script = "";
        surface.ScriptBackgroundColor = BG;

        Vector2 texSize  = surface.TextureSize;
        Vector2 surfSize = surface.SurfaceSize;
        Vector2 topLeft  = (texSize - surfSize) * 0.5f;

        if (_p.LcdFillMode)
        {
            _origin = topLeft;
            _sx = surfSize.X / 512f;
            _sy = surfSize.Y / 512f;
        }
        else
        {
            float s = Math.Min(surfSize.X, surfSize.Y) / 512f;
            Vector2 contentSize = new Vector2(512f * s, 512f * s);
            _origin = topLeft + (surfSize - contentSize) * 0.5f;
            _sx = s;
            _sy = s;
        }
        _si = Math.Min(_sx, _sy);

        using (var f = surface.DrawFrame())
        {
            DrawGrid(f);
            DrawOuterFrame(f);
            DrawTitleBar(f);
            DrawThrusters(f);
            DrawAltimeter(f);
            DrawStatusCards(f);
            DrawBottomBar(f);
            DrawScanLine(f);
            if (_p.altitudeAlert) DrawAlertOverlay(f);
        }
    }

    Vector2 P(float x, float y) => _origin + new Vector2(x * _sx, y * _sy);

    void Rect(MySpriteDrawFrame f, float x, float y, float w, float h, Color col)
    {
        f.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", P(x, y), new Vector2(w * _sx, h * _sy), col, null, TextAlignment.CENTER, 0));
    }

    void Icon(MySpriteDrawFrame f, string icon, float x, float y, float w, float h, Color col, float rot = 0)
    {
        f.Add(new MySprite(SpriteType.TEXTURE, icon, P(x, y), new Vector2(w * _si, h * _si), col, null, TextAlignment.CENTER, rot));
    }

    void Text(MySpriteDrawFrame f, string text, float x, float y, Color col, float size, TextAlignment align = TextAlignment.LEFT)
    {
        f.Add(new MySprite(SpriteType.TEXT, text, P(x, y), null, col, Font, align, size * _si));
    }

    void DrawGrid(MySpriteDrawFrame f)
    {
        for (float x = 0; x <= 512; x += 32) Rect(f, x, 256, 1, 512, GRID);
        for (float y = 0; y <= 512; y += 32) Rect(f, 256, y, 512, 1, GRID);
    }

    void DrawOuterFrame(MySpriteDrawFrame f)
    {
        bool alert = _p.altitudeAlert;
        float blink = (float)(Math.Sin(_animTime * 8) * 0.5 + 0.5);
        Color edge   = alert ? Color.Lerp(RED, ORANGE, blink) : CYAN_DIM;
        Color corner = alert ? Color.Lerp(RED, ORANGE, blink) : CYAN;

        float m = 8, len = 28;
        Rect(f, 256, m, 512 - 2 * m, 1, edge);
        Rect(f, 256, 512 - m, 512 - 2 * m, 1, edge);
        Rect(f, m, 256, 1, 512 - 2 * m, edge);
        Rect(f, 512 - m, 256, 1, 512 - 2 * m, edge);
        Rect(f, m + len / 2, m, len, 3, corner);
        Rect(f, m, m + len / 2, 3, len, corner);
        Rect(f, 512 - m - len / 2, m, len, 3, corner);
        Rect(f, 512 - m, m + len / 2, 3, len, corner);
        Rect(f, m + len / 2, 512 - m, len, 3, corner);
        Rect(f, m, 512 - m - len / 2, 3, len, corner);
        Rect(f, 512 - m - len / 2, 512 - m, len, 3, corner);
        Rect(f, 512 - m, 512 - m - len / 2, 3, len, corner);
    }

    void DrawTitleBar(MySpriteDrawFrame f)
    {
        Rect(f, 256, 32, 496, 36, PANEL);
        Rect(f, 256, 51, 496, 1, CYAN);

        Icon(f, "Hexagon", 28, 32, 22, 22, CYAN);
        Text(f, "SUBGRID THRUSTER CONTROL", 48, 32, CYAN, 1.0f);

        string status;
        Color statusC;
        if (_p.altitudeAlert) { status = "ALERT"; statusC = RED; }
        else if (!_p.EnableMinAltitude) { status = "STANDBY"; statusC = ORANGE; }
        else { status = "ONLINE"; statusC = GREEN; }

        float blink = (float)(Math.Sin(_animTime * 4) * 0.5 + 0.5);
        Color dotC = Color.Lerp(statusC, DIM, 0.35f * blink);
        Icon(f, "Circle", 442, 32, 10, 10, dotC);
        Text(f, status, 490, 32, statusC, 0.85f, TextAlignment.RIGHT);
        Text(f, "v1.0", 454, 32, CYAN_DIM, 0.75f, TextAlignment.RIGHT);
    }

    float GroupThrustPercent(List<IMyThrust> group)
    {
        float cur = 0f, max = 0f;
        for (int i = 0; i < group.Count; i++)
        {
            var t = group[i];
            if (t == null || t.Closed) continue;
            cur += t.CurrentThrust;
            max += t.MaxEffectiveThrust;
        }
        if (max < 0.01f) return 0f;
        float p = cur / max * 100f;
        if (p < 0f) p = 0f;
        if (p > 100f) p = 100f;
        return p;
    }

    void DrawThrusters(MySpriteDrawFrame f)
    {
        DrawThrusterRow(f, 0, "FWD", "前推", GroupThrustPercent(_p.forwardThrusters), _p.forwardThrusters.Count, CYAN);
        DrawThrusterRow(f, 1, "AFT", "后推", GroupThrustPercent(_p.aftThrusters),     _p.aftThrusters.Count,     CYAN);
        DrawThrusterRow(f, 2, "UP",  "上推", GroupThrustPercent(_p.upThrusters),      _p.upThrusters.Count,      GREEN);
        DrawThrusterRow(f, 3, "DWN", "下推", GroupThrustPercent(_p.downThrusters),    _p.downThrusters.Count,    GREEN);
        DrawThrusterRow(f, 4, "LFT", "左推", GroupThrustPercent(_p.leftThrusters),    _p.leftThrusters.Count,    MAGENTA);
        DrawThrusterRow(f, 5, "RGT", "右推", GroupThrustPercent(_p.rightThrusters),   _p.rightThrusters.Count,   MAGENTA);
    }

    void DrawThrusterRow(MySpriteDrawFrame f, int row, string label, string cn, float percent, int count, Color color)
    {
        float y = 84 + row * 60;
        bool active = count > 0;

        Rect(f, 104, y, 188, 48, PANEL);
        Rect(f, 13, y, 3, 48, active ? color : DIM);
        Icon(f, "Hexagon", 30, y, 20, 20, active ? color : DIM);

        Text(f, label, 46, y - 8, active ? WHITE : DIM, 0.85f);
        Text(f, cn,   98, y - 8, active ? color : DIM, 0.7f);
        Text(f, $"x{count}", 192, y - 8, active ? CYAN_DIM : DIM, 0.65f, TextAlignment.RIGHT);

        Rect(f, 118, y + 12, 148, 8, BAR_BG);
        float w = Math.Max(0, Math.Min(148, 148 * percent / 100f));
        if (w > 0.5f)
        {
            Rect(f, 118 - 74 + w / 2, y + 12, w, 8, color);
            Rect(f, 118 - 74 + w / 2, y + 12, w, 3, Color.Lerp(color, WHITE, 0.4f));
        }

        Text(f, $"{percent,3:0}%", 192, y + 12, active ? color : DIM, 0.85f, TextAlignment.RIGHT);
    }

    void DrawAltimeter(MySpriteDrawFrame f)
    {
        float x    = 268;
        float topY = 100;
        float botY = 408;
        float height = botY - topY;

        Text(f, "ALTITUDE", x, 74, CYAN, 0.9f, TextAlignment.CENTER);
        Text(f, "高度",     x, 88, CYAN_DIM, 0.72f, TextAlignment.CENTER);

        Rect(f, x, (topY + botY) / 2, 44, height + 10, PANEL);
        Rect(f, x, (topY + botY) / 2, 30, height, new Color(15, 25, 40));

        float h = _p.currentAltitude > 0 ? _p.currentAltitude : 0f;
        float safeH = _p.SafeAltitude;
        float maxH = Math.Max(Math.Max(safeH * 1.5f, h * 1.2f), 20f);

        if (h > 0 && maxH > 0)
        {
            float fillH = Math.Min(1f, h / maxH) * height;
            Color fillC = _p.altitudeAlert ? ORANGE : (_p.EnableMinAltitude ? GREEN : CYAN_DIM);
            Rect(f, x, botY - fillH / 2, 26, fillH, fillC);
            if (fillH > 3)
                Rect(f, x, botY - fillH + 1, 30, 2, Color.Lerp(fillC, WHITE, 0.5f));
        }

        for (int i = 1; i < 5; i++)
        {
            float ry = botY - height * i / 5f;
            Rect(f, x + 22, ry, 6, 1, CYAN_DIM);
            Rect(f, x - 22, ry, 6, 1, CYAN_DIM);
        }

        if (_p.EnableMinAltitude && safeH > 0)
        {
            float sy = botY - Math.Min(1f, safeH / maxH) * height;
            Rect(f, x, sy, 52, 2, MAGENTA);
            Icon(f, "Circle", x - 30, sy, 6, 6, MAGENTA);
            Text(f, $"{safeH:0}m", x - 38, sy, MAGENTA, 0.68f, TextAlignment.RIGHT);
            Text(f, "SAFE", x + 30, sy, MAGENTA, 0.62f);
        }

        string hText = _p.currentAltitude > 0 ? $"{_p.currentAltitude:0.0}" : "---";
        Color hColor = _p.altitudeAlert ? ORANGE : WHITE;
        Text(f, hText, x - 6, 432, hColor, 2.0f, TextAlignment.CENTER);
        Text(f, "m", x + 48, 432, hColor, 1.0f);
    }

    void DrawStatusCards(MySpriteDrawFrame f)
    {
        float x = 418;
        float w = 168;
        float h = 84;

        DrawCard(f, x, 88 + h / 2, w, h, "HOVER", "悬停推力",
            $"{_p.currentHoverPercent:0.0}%", _p.currentHoverPercent > 90 ? ORANGE : GREEN, true);

        DrawCard(f, x, 88 + h + 6 + h / 2, w, h, "MASS", "载具质量",
            $"{_p.ShipMass / 1000f:0.0}t", CYAN, false);

        string stText;
        Color stColor;
        if (!_p.EnableMinAltitude) { stText = "STANDBY"; stColor = CYAN; }
        else if (_p.altitudeAlert) { stText = "ALERT"; stColor = RED; }
        else { stText = "ARMED"; stColor = GREEN; }
        DrawCard(f, x, 88 + (h + 6) * 2 + h / 2, w, h, "STATUS", "保护状态", stText, stColor, false);

        DrawCard(f, x, 88 + (h + 6) * 3 + h / 2, w, h, "GYRO", "陀螺仪",
            $"{_p.gyros.Count}", CYAN, false);
    }

    void DrawCard(MySpriteDrawFrame f, float x, float y, float w, float h,
                  string title, string cn, string value, Color valueC, bool withBar)
    {
        Rect(f, x, y, w, h, PANEL);
        Rect(f, x - w / 2 + 2, y, 3, h, valueC);

        Text(f, title, x - w / 2 + 10, y - h / 2 + 14, CYAN_DIM, 0.75f);
        Text(f, cn,    x + w / 2 - 8,  y - h / 2 + 14, CYAN_DIM, 0.65f, TextAlignment.RIGHT);

        if (withBar)
        {
            Text(f, value, x, y - 6, valueC, 1.4f, TextAlignment.CENTER);
            Rect(f, x, y + 20, w - 20, 5, BAR_BG);
            float bw = (w - 20) * Math.Min(100f, _p.currentHoverPercent) / 100f;
            if (bw > 0.5f)
            {
                Rect(f, x - (w - 20) / 2 + bw / 2, y + 20, bw, 5, valueC);
                Rect(f, x - (w - 20) / 2 + bw / 2, y + 20, bw, 2, Color.Lerp(valueC, WHITE, 0.4f));
            }
        }
        else
        {
            Text(f, value, x, y + 12, valueC, 1.5f, TextAlignment.CENTER);
        }
    }

    void DrawBottomBar(MySpriteDrawFrame f)
    {
        Rect(f, 256, 484, 496, 24, PANEL);
        Rect(f, 256, 472, 496, 1, CYAN_DIM);

        float x = 40;
        float y = 484;
        DrawStatusDot(f, ref x, y, "REV",  _p.InvertForward);
        DrawStatusDot(f, ref x, y, "ROLL", _p.InvertLeftRight);
        DrawStatusDot(f, ref x, y, "DAMP", _p.EnableDamping);
        DrawStatusDot(f, ref x, y, "GRAV", _p.EnableGravityComp);
        DrawStatusDot(f, ref x, y, "ALGN", _p.EnableGravityAlignWhenControlled);

        Text(f, $"SENS {_p.TurnSensitivity:0.0}", 490, y, CYAN_DIM, 0.7f, TextAlignment.RIGHT);
    }

    void DrawStatusDot(MySpriteDrawFrame f, ref float x, float y, string label, bool on)
    {
        Color col = on ? GREEN : DIM;
        Icon(f, "Circle", x, y, 6, 6, col);
        Text(f, label, x + 7, y, col, 0.68f);
        x += 84;
    }

    void DrawScanLine(MySpriteDrawFrame f)
    {
        float range = 466f - 60f;
        float y = 60f + (float)((_animTime * 55.0) % range);
        Rect(f, 256, y, 488, 1, new Color(0, 220, 255, 160));
        Rect(f, 256, y + 3, 488, 2, new Color(0, 220, 255, 60));
        Rect(f, 256, y + 7, 488, 3, new Color(0, 220, 255, 20));
    }

    void DrawAlertOverlay(MySpriteDrawFrame f)
    {
        float blink = (float)(Math.Sin(_animTime * 10) * 0.5 + 0.5);
        if (blink < 0.3f) return;

        Color aC = Color.Lerp(RED, ORANGE, blink);
        float m = 8, len = 44;
        Rect(f, m + len / 2, m, len, 5, aC);
        Rect(f, m, m + len / 2, 5, len, aC);
        Rect(f, 512 - m - len / 2, m, len, 5, aC);
        Rect(f, 512 - m, m + len / 2, 5, len, aC);
        Rect(f, m + len / 2, 512 - m, len, 5, aC);
        Rect(f, m, 512 - m - len / 2, 5, len, aC);
        Rect(f, 512 - m - len / 2, 512 - m, len, 5, aC);
        Rect(f, 512 - m, 512 - m - len / 2, 5, len, aC);

        Text(f, "! ALTITUDE WARNING !", 256, 42, aC, 1.05f, TextAlignment.CENTER);
    }
}

// ============================================================
//                    Flight HUD / 飞行 HUD
// ============================================================
class SciFiHud
{
    static readonly Color BG       = new Color(0, 4, 6);
    static readonly Color LIME     = new Color(0, 255, 120);
    static readonly Color LIME_DIM = new Color(0, 120, 60);
    static readonly Color AMBER    = new Color(255, 180, 0);
    static readonly Color RED      = new Color(255, 60, 40);
    static readonly Color WHITE    = new Color(220, 240, 220);
    static readonly Color DIM      = new Color(30, 60, 50);
    static readonly Color CYAN     = new Color(0, 200, 255);
    static readonly Color CYAN_DIM = new Color(0, 90, 120);
    static readonly Color BOX_BG   = new Color(0, 15, 10);

    const string Font = "Monospace";

    Program _p;
    double _animTime = 0;
    Dictionary<IMyTextSurface, double> _animTimes = new Dictionary<IMyTextSurface, double>();

    Vector2 _origin = Vector2.Zero;
    float _sx = 1f, _sy = 1f, _si = 1f;

    public SciFiHud(Program p) { _p = p; }

    public void Draw(IMyTextSurface surface)
    {
        var ctrl = _p.currentCockpit;
        if (ctrl == null) return;

        double dt = _p.Runtime.TimeSinceLastRun.TotalSeconds;
        if (dt < 0 || dt > 0.2) dt = 0;
        double t;
        if (!_animTimes.TryGetValue(surface, out t)) t = 0;
        t += dt;
        if (t > 3600) t -= 3600;
        _animTimes[surface] = t;
        _animTime = t;

        surface.ContentType = ContentType.SCRIPT;
        surface.Script = "";
        surface.ScriptBackgroundColor = BG;

        Vector2 texSize  = surface.TextureSize;
        Vector2 surfSize = surface.SurfaceSize;
        Vector2 topLeft  = (texSize - surfSize) * 0.5f;

        if (_p.LcdFillMode)
        {
            _origin = topLeft;
            _sx = surfSize.X / 512f;
            _sy = surfSize.Y / 512f;
        }
        else
        {
            float s = Math.Min(surfSize.X, surfSize.Y) / 512f;
            Vector2 contentSize = new Vector2(512f * s, 512f * s);
            _origin = topLeft + (surfSize - contentSize) * 0.5f;
            _sx = s;
            _sy = s;
        }
        _si = Math.Min(_sx, _sy);

        MatrixD wm    = ctrl.WorldMatrix;
        MatrixD invWm = MatrixD.Invert(wm);
        Vector3D gravityW = ctrl.GetNaturalGravity();
        bool hasGrav = gravityW.LengthSquared() > 0.01;
        Vector3D upW;
        if (hasGrav) upW = Vector3D.Normalize(-gravityW);
        else upW = wm.Up;

        Vector3D fwdW = wm.Forward;

        double pitchDeg = MathHelper.ToDegrees(Math.Asin(MathHelper.Clamp(fwdW.Dot(upW), -1, 1)));
        Vector3D upLocal = Vector3D.TransformNormal(upW, invWm);
        double rollDeg = MathHelper.ToDegrees(Math.Atan2(upLocal.X, upLocal.Y));

        Vector3D worldN = new Vector3D(0, 0, 1);
        Vector3D fwdHoriz = fwdW - upW * fwdW.Dot(upW);
        Vector3D nHoriz = worldN - upW * worldN.Dot(upW);
        double headingDeg = 0;
        if (fwdHoriz.LengthSquared() > 0.01 && nHoriz.LengthSquared() > 0.01)
        {
            fwdHoriz = Vector3D.Normalize(fwdHoriz);
            nHoriz   = Vector3D.Normalize(nHoriz);
            Vector3D eHoriz = Vector3D.Cross(upW, nHoriz);
            headingDeg = (MathHelper.ToDegrees(Math.Atan2(fwdHoriz.Dot(eHoriz), fwdHoriz.Dot(nHoriz))) + 360) % 360;
        }

        double speed = ctrl.GetShipSpeed();
        float gravMag = hasGrav ? (float)gravityW.Length() : 0f;

        using (var f = surface.DrawFrame())
        {
            DrawGrid(f);
            DrawHorizon(f, pitchDeg, rollDeg);
            DrawCrosshair(f);
            DrawPitchLadder(f, pitchDeg, rollDeg);
            DrawSpeedTape(f, speed);
            DrawAltitudeTape(f, _p.currentAltitude);
            DrawHeadingTape(f, headingDeg);
            DrawRollIndicator(f, rollDeg);
            DrawVelocityVector(f, invWm, ctrl);
            DrawGravityInfo(f, gravMag, upLocal);
            DrawTopBar(f, pitchDeg, rollDeg, headingDeg);
        }
    }

    Vector2 P(float x, float y) => _origin + new Vector2(x * _sx, y * _sy);

    void Rect(MySpriteDrawFrame f, float x, float y, float w, float h, Color col)
    {
        f.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", P(x, y), new Vector2(w * _sx, h * _sy), col, null, TextAlignment.CENTER, 0));
    }

    void RectRot(MySpriteDrawFrame f, float x, float y, float w, float h, Color col, float rotRad)
    {
        f.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", P(x, y), new Vector2(w * _sx, h * _sy), col, null, TextAlignment.CENTER, rotRad));
    }

    void Icon(MySpriteDrawFrame f, string icon, float x, float y, float w, float h, Color col, float rot = 0)
    {
        f.Add(new MySprite(SpriteType.TEXTURE, icon, P(x, y), new Vector2(w * _si, h * _si), col, null, TextAlignment.CENTER, rot));
    }

    void Text(MySpriteDrawFrame f, string text, float x, float y, Color col, float size, TextAlignment align = TextAlignment.LEFT)
    {
        f.Add(new MySprite(SpriteType.TEXT, text, P(x, y), null, col, Font, align, size * _si));
    }

    void DrawGrid(MySpriteDrawFrame f)
    {
        for (float x = 64; x <= 448; x += 64) Rect(f, x, 256, 1, 384, new Color(0, 20, 12));
        for (float y = 64; y <= 448; y += 64) Rect(f, 256, y, 384, 1, new Color(0, 20, 12));
    }

    void DrawHorizon(MySpriteDrawFrame f, double pitchDeg, double rollDeg)
    {
        float ppd = 5f;
        float rollRad = (float)(rollDeg * Math.PI / 180.0);
        float baseY = 256f + (float)(pitchDeg * ppd);

        if (baseY > 20 && baseY < 492)
        {
            RectRot(f, 256, baseY, 380, 2, LIME, rollRad);
            RectRot(f, 256, baseY - 4, 380, 1, LIME_DIM, rollRad);
            RectRot(f, 256, baseY + 4, 380, 1, LIME_DIM, rollRad);
            RectRot(f, 256, baseY, 40, 3, BG, rollRad);
        }
    }

    void DrawPitchLadder(MySpriteDrawFrame f, double pitchDeg, double rollDeg)
    {
        float ppd = 5f;
        float rollRad = (float)(rollDeg * Math.PI / 180.0);
        float baseY = 256f + (float)(pitchDeg * ppd);

        int[] ticks = { -60, -45, -30, -20, -15, -10, -5, 5, 10, 15, 20, 30, 45, 60 };
        foreach (int p in ticks)
        {
            float y = baseY - (float)(p * ppd);
            if (y < 40 || y > 472) continue;

            bool major = Math.Abs(p) % 10 == 0;
            float halfW = major ? 50 : 25;
            Color col = major ? LIME : LIME_DIM;
            float thickness = major ? 1.5f : 1f;

            float dx = (float)(Math.Cos(rollRad) * halfW);
            float dy = (float)(Math.Sin(rollRad) * halfW);

            float lcx = 256 - dx / 2;
            float lcy = y - dy / 2;
            RectRot(f, lcx, lcy, halfW, thickness, col, rollRad);
            float rcx = 256 + dx / 2;
            float rcy = y + dy / 2;
            RectRot(f, rcx, rcy, halfW, thickness, col, rollRad);

            if (major)
            {
                float lx = 256 - dx - 14;
                float ly = y - dy;
                Text(f, Math.Abs(p).ToString(), lx, ly, col, 0.65f, TextAlignment.RIGHT);
            }
        }
    }

    void DrawCrosshair(MySpriteDrawFrame f)
    {
        float cx = 256, cy = 256;
        float inner = 10, len = 20;

        Rect(f, cx, cy - inner - len / 2, 2, len, LIME);
        Rect(f, cx, cy + inner + len / 2, 2, len, LIME);
        Rect(f, cx - inner - len / 2, cy, len, 2, LIME);
        Rect(f, cx + inner + len / 2, cy, len, 2, LIME);
        Icon(f, "Circle", cx, cy, 4, 4, LIME);
    }

    void DrawSpeedTape(MySpriteDrawFrame f, double speed)
    {
        float x = 90;
        float y0 = 256;
        float ppu = 3f;
        float boxW = 90, boxH = 34;

        int baseSpeed = (int)(Math.Floor(speed / 10.0) * 10);
        for (int s = baseSpeed - 40; s <= baseSpeed + 40; s += 10)
        {
            if (s < 0) continue;
            float y = y0 + (float)((speed - s) * ppu);
            if (y < 100 || y > 412) continue;

            bool major = (s % 50 == 0);
            Rect(f, x - 10, y, major ? 20 : 12, 1, major ? LIME : LIME_DIM);
            Text(f, s.ToString(), x - 20, y, major ? LIME : LIME_DIM, major ? 0.7f : 0.55f, TextAlignment.RIGHT);
        }

        Rect(f, x + 18, y0, boxW, boxH, BOX_BG);
        Rect(f, x + 18 - boxW / 2, y0, 2, boxH, LIME);
        Rect(f, x + 18 + boxW / 2, y0, 2, boxH, LIME);
        Rect(f, x + 18, y0 - boxH / 2, boxW, 2, LIME);
        Rect(f, x + 18, y0 + boxH / 2, boxW, 2, LIME);

        Text(f, $"{speed:0.0}", x + 18, y0 - 5, LIME, 1.0f, TextAlignment.CENTER);
        Text(f, "m/s", x + 18, y0 + 10, LIME_DIM, 0.55f, TextAlignment.CENTER);
    }

    void DrawAltitudeTape(MySpriteDrawFrame f, float alt)
    {
        float x = 422;
        float y0 = 256;
        float ppu = 2.5f;
        float boxW = 90, boxH = 34;

        bool valid = alt > 0;
        float displayAlt = valid ? alt : 0;

        if (valid)
        {
            int baseAlt = (int)(Math.Floor(displayAlt / 20) * 20);
            for (int a = baseAlt - 80; a <= baseAlt + 80; a += 20)
            {
                if (a < 0) continue;
                float y = y0 + (float)((displayAlt - a) * ppu);
                if (y < 100 || y > 412) continue;

                bool major = (a % 100 == 0);
                Rect(f, x + 10, y, major ? 20 : 12, 1, major ? LIME : LIME_DIM);
                Text(f, a.ToString(), x + 20, y, major ? LIME : LIME_DIM, major ? 0.7f : 0.55f);
            }
        }

        Color boxEdge = _p.altitudeAlert ? AMBER : LIME;
        Rect(f, x - 18, y0, boxW, boxH, BOX_BG);
        Rect(f, x - 18 - boxW / 2, y0, 2, boxH, boxEdge);
        Rect(f, x - 18 + boxW / 2, y0, 2, boxH, boxEdge);
        Rect(f, x - 18, y0 - boxH / 2, boxW, 2, boxEdge);
        Rect(f, x - 18, y0 + boxH / 2, boxW, 2, boxEdge);

        string altText = valid ? $"{alt:0.0}" : "---";
        Text(f, altText, x - 18, y0 - 5, boxEdge, 1.0f, TextAlignment.CENTER);
        Text(f, "m", x - 18, y0 + 10, LIME_DIM, 0.55f, TextAlignment.CENTER);

        if (valid && _p.EnableMinAltitude && _p.SafeAltitude > 0)
        {
            float sy = y0 + (displayAlt - _p.SafeAltitude) * ppu;
            if (sy > 100 && sy < 412)
            {
                Rect(f, x + 25, sy, 30, 2, new Color(255, 40, 180));
                Icon(f, "Circle", x + 45, sy, 5, 5, new Color(255, 40, 180));
                Text(f, "SAFE", x + 55, sy, new Color(255, 40, 180), 0.55f);
            }
        }
    }

    void DrawHeadingTape(MySpriteDrawFrame f, double headingDeg)
    {
        float y = 60;
        float ppd = 3f;

        Rect(f, 256, y, 300, 26, BOX_BG);
        Rect(f, 256, y - 13, 300, 1, LIME_DIM);
        Rect(f, 256, y + 13, 300, 1, LIME_DIM);

        string[] cardinals = { "N", "E", "S", "W" };
        for (int d = -30; d <= 30; d += 5)
        {
            double rawDeg = headingDeg + d;
            int tickDeg = ((int)Math.Round(rawDeg / 5.0) * 5 + 720) % 360;
            float tx = 256 + d * ppd;
            if (tx < 116 || tx > 396) continue;

            bool major    = tickDeg % 30 == 0;
            bool cardinal = tickDeg % 90 == 0;

            Rect(f, tx, y + (major ? 8 : 6), 1, major ? 10 : 6, major ? LIME : LIME_DIM);

            if (cardinal)
            {
                string name = cardinals[tickDeg / 90];
                Text(f, name, tx, y - 4, AMBER, 0.75f, TextAlignment.CENTER);
            }
            else if (major)
            {
                Text(f, tickDeg.ToString(), tx, y - 2, LIME, 0.55f, TextAlignment.CENTER);
            }
        }

        Icon(f, "Triangle", 256, y + 4, 10, 8, LIME, (float)Math.PI);
        Text(f, $"{headingDeg:000}°", 256, y + 24, LIME, 0.9f, TextAlignment.CENTER);
    }

    void DrawRollIndicator(MySpriteDrawFrame f, double rollDeg)
    {
        float cx = 256, cy = 256;
        float radius = 180;
        float arcSpan = 60;

        for (int a = -30; a <= 30; a += 5)
        {
            float rad = (float)((a - 90) * Math.PI / 180.0);
            float px = cx + (float)(Math.Cos(rad) * radius);
            float py = cy + (float)(Math.Sin(rad) * radius);
            bool major = (a % 10 == 0);
            if (major) Icon(f, "Circle", px, py, 6, 6, LIME);
            else       Icon(f, "Circle", px, py, 3, 3, LIME_DIM);
        }

        double clampRoll = MathHelper.Clamp(rollDeg, -arcSpan, arcSpan);
        float rollRad = (float)((clampRoll - 90) * Math.PI / 180.0);
        float ix = cx + (float)(Math.Cos(rollRad) * (radius - 12));
        float iy = cy + (float)(Math.Sin(rollRad) * (radius - 12));
        Icon(f, "Triangle", ix, iy, 12, 10, AMBER, rollRad + (float)Math.PI / 2);
    }

    void DrawVelocityVector(MySpriteDrawFrame f, MatrixD invWm, IMyShipController ctrl)
    {
        Vector3D velW = ctrl.GetShipVelocities().LinearVelocity;
        if (velW.LengthSquared() < 1.0) return;

        Vector3D velL = Vector3D.TransformNormal(velW, invWm);
        if (velL.Z >= -0.01) return;

        float fovScale = 256f / (float)Math.Tan(MathHelper.ToRadians(30));
        float px = 256 + (float)(velL.X / -velL.Z) * fovScale;
        float py = 256 - (float)(velL.Y / -velL.Z) * fovScale;

        if (px < 20 || px > 492 || py < 20 || py > 492) return;

        Icon(f, "CircleHollow", px, py, 14, 14, CYAN);
        Icon(f, "Circle", px, py, 4, 4, CYAN);
        Rect(f, px - 12, py, 6, 1, CYAN);
        Rect(f, px + 12, py, 6, 1, CYAN);
        Rect(f, px, py - 12, 1, 6, CYAN);
        Rect(f, px, py + 12, 1, 6, CYAN);
    }

    void DrawGravityInfo(MySpriteDrawFrame f, float gravMag, Vector3D upLocal)
    {
        float x = 20;
        float y = 430;

        Rect(f, x + 70, y, 140, 70, BOX_BG);
        Rect(f, x + 70, y - 35, 140, 1, CYAN_DIM);
        Rect(f, x + 70, y + 35, 140, 1, CYAN_DIM);

        Text(f, "GRAVITY", x + 8,   y - 26, CYAN_DIM, 0.6f);
        Text(f, "重力",    x + 132, y - 26, CYAN_DIM, 0.6f, TextAlignment.RIGHT);

        string gText = gravMag > 0.01f ? $"{gravMag:0.00} m/s²" : "0.00 m/s²";
        Text(f, gText, x + 70, y - 6, CYAN, 0.9f, TextAlignment.CENTER);

        string gLabel = gravMag > 0.01f ? $"{gravMag / 9.81f:0.00} g" : "No grav";
        Text(f, gLabel, x + 70, y + 14, CYAN_DIM, 0.7f, TextAlignment.CENTER);

        float arrowX = x + 130;
        float arrowY = y + 26;
        if (Math.Abs(upLocal.X) > 0.1 || Math.Abs(upLocal.Y) > 0.1)
        {
            float ang = (float)Math.Atan2(upLocal.X, upLocal.Y);
            Icon(f, "Triangle", arrowX, arrowY, 14, 14, CYAN, ang);
        }
        else
        {
            Icon(f, "Circle", arrowX, arrowY, 10, 10, CYAN_DIM);
        }
    }

    void DrawTopBar(MySpriteDrawFrame f, double pitchDeg, double rollDeg, double headingDeg)
    {
        float y = 20;

        Text(f, $"HDG {headingDeg:000}", 20, y, LIME, 0.75f);
        Text(f, $"PITCH {pitchDeg:+00.0;-00.0;00.0}", 160, y, LIME, 0.75f);
        Text(f, $"ROLL {rollDeg:+00.0;-00.0;00.0}", 320, y, LIME, 0.75f);

        string altState;
        Color altC;
        if (!_p.EnableMinAltitude) { altState = "ALT STANDBY"; altC = CYAN_DIM; }
        else if (_p.altitudeAlert) { altState = "ALT ALERT"; altC = RED; }
        else { altState = "ALT ARMED"; altC = LIME; }
        Text(f, altState, 490, y, altC, 0.65f, TextAlignment.RIGHT);

        float blink = (float)(Math.Sin(_animTime * 4) * 0.5 + 0.5);
        Icon(f, "Circle", 490, y + 18, 8, 8, Color.Lerp(altC, DIM, 0.4f * blink));
    }
}

// ============================================================
//                    Comms & Entertainment / 通讯娱乐屏
// ============================================================
class SciFiComms
{
    static readonly Color BG           = new Color(4, 8, 16);
    static readonly Color GRID         = new Color(0, 30, 45);
    static readonly Color PANEL        = new Color(10, 22, 36);
    static readonly Color PANEL2       = new Color(14, 28, 42);
    static readonly Color CYAN         = new Color(0, 220, 255);
    static readonly Color CYAN_DIM     = new Color(0, 100, 120);
    static readonly Color GREEN        = new Color(0, 255, 140);
    static readonly Color MAGENTA      = new Color(255, 40, 180);
    static readonly Color MAGENTA_DIM  = new Color(120, 20, 90);
    static readonly Color ORANGE       = new Color(255, 130, 30);
    static readonly Color RED          = new Color(255, 40, 40);
    static readonly Color WHITE        = new Color(220, 240, 255);
    static readonly Color DIM          = new Color(45, 65, 85);
    static readonly Color BAR_BG       = new Color(18, 28, 42);

    const string Font = "Monospace";

    struct Contact
    {
        public string Name;
        public string Initial;
        public string Status;
        public float  Signal;
        public Color  Color;
    }

    struct Track
    {
        public string Title;
        public string Artist;
        public string Genre;
        public int    Duration;
    }

    Contact[] _contacts = new Contact[]
    {
        new Contact { Name = "SARAH K.",   Initial = "SK", Status = "ONLINE",  Signal = 0.92f, Color = GREEN },
        new Contact { Name = "MARCUS-07",  Initial = "M7", Status = "ONLINE",  Signal = 0.87f, Color = GREEN },
        new Contact { Name = "AI-7 NEXUS", Initial = "AI", Status = "ONLINE",  Signal = 0.99f, Color = CYAN },
        new Contact { Name = "DR. VOSS",   Initial = "DV", Status = "AWAY",    Signal = 0.45f, Color = ORANGE },
        new Contact { Name = "KLENN",      Initial = "KL", Status = "BUSY",    Signal = 0.68f, Color = ORANGE },
        new Contact { Name = "UNKNOWN",    Initial = "??", Status = "OFFLINE", Signal = 0.0f,  Color = DIM },
    };

    Track[] _tracks = new Track[]
    {
        new Track { Title = "NEBULA DRIFT",  Artist = "Synthwave Collective", Genre = "SYNTH",      Duration = 215 },
        new Track { Title = "DARK MATTER",   Artist = "Void Ensemble",        Genre = "AMBIENT",    Duration = 342 },
        new Track { Title = "PHOTON STREAM", Artist = "Laser Pulse",          Genre = "TECHNO",     Duration = 187 },
        new Track { Title = "STELLAR WIND",  Artist = "Cosmic Chill",         Genre = "CHILL",      Duration = 268 },
        new Track { Title = "QUANTUM ECHO",  Artist = "Wave Function",        Genre = "ELECTRONIC", Duration = 229 },
    };

    Program _p;
    double _animTime = 0;
    Dictionary<IMyTextSurface, double> _animTimes = new Dictionary<IMyTextSurface, double>();

    Vector2 _origin = Vector2.Zero;
    float _sx = 1f, _sy = 1f, _si = 1f;

    public SciFiComms(Program p) { _p = p; }

    public void Draw(IMyTextSurface surface)
    {
        double dt = _p.Runtime.TimeSinceLastRun.TotalSeconds;
        if (dt < 0 || dt > 0.2) dt = 0;
        double t;
        if (!_animTimes.TryGetValue(surface, out t)) t = 0;
        t += dt;
        if (t > 3600) t -= 3600;
        _animTimes[surface] = t;
        _animTime = t;

        surface.ContentType = ContentType.SCRIPT;
        surface.Script = "";
        surface.ScriptBackgroundColor = BG;

        Vector2 texSize  = surface.TextureSize;
        Vector2 surfSize = surface.SurfaceSize;
        Vector2 topLeft  = (texSize - surfSize) * 0.5f;

        if (_p.LcdFillMode)
        {
            _origin = topLeft;
            _sx = surfSize.X / 512f;
            _sy = surfSize.Y / 512f;
        }
        else
        {
            float s = Math.Min(surfSize.X, surfSize.Y) / 512f;
            Vector2 contentSize = new Vector2(512f * s, 512f * s);
            _origin = topLeft + (surfSize - contentSize) * 0.5f;
            _sx = s;
            _sy = s;
        }
        _si = Math.Min(_sx, _sy);

        using (var f = surface.DrawFrame())
        {
            DrawGrid(f);
            DrawOuterFrame(f);
            DrawTitleBar(f);
            DrawContacts(f);
            DrawMusicPlayer(f);
            DrawEntertainmentTiles(f);
            DrawScanLine(f);
        }
    }

    Vector2 P(float x, float y) => _origin + new Vector2(x * _sx, y * _sy);

    void Rect(MySpriteDrawFrame f, float x, float y, float w, float h, Color col)
    {
        f.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", P(x, y), new Vector2(w * _sx, h * _sy), col, null, TextAlignment.CENTER, 0));
    }

    void Icon(MySpriteDrawFrame f, string icon, float x, float y, float w, float h, Color col, float rot = 0)
    {
        f.Add(new MySprite(SpriteType.TEXTURE, icon, P(x, y), new Vector2(w * _si, h * _si), col, null, TextAlignment.CENTER, rot));
    }

    void Text(MySpriteDrawFrame f, string text, float x, float y, Color col, float size, TextAlignment align = TextAlignment.LEFT)
    {
        f.Add(new MySprite(SpriteType.TEXT, text, P(x, y), null, col, Font, align, size * _si));
    }

    void DrawGrid(MySpriteDrawFrame f)
    {
        for (float x = 0; x <= 512; x += 32) Rect(f, x, 256, 1, 512, GRID);
        for (float y = 0; y <= 512; y += 32) Rect(f, 256, y, 512, 1, GRID);
    }

    void DrawOuterFrame(MySpriteDrawFrame f)
    {
        float m = 8, len = 28;
        Rect(f, 256, m, 512 - 2 * m, 1, CYAN_DIM);
        Rect(f, 256, 512 - m, 512 - 2 * m, 1, CYAN_DIM);
        Rect(f, m, 256, 1, 512 - 2 * m, CYAN_DIM);
        Rect(f, 512 - m, 256, 1, 512 - 2 * m, CYAN_DIM);
        Rect(f, m + len / 2, m, len, 3, MAGENTA);
        Rect(f, m, m + len / 2, 3, len, MAGENTA);
        Rect(f, 512 - m - len / 2, m, len, 3, MAGENTA);
        Rect(f, 512 - m, m + len / 2, 3, len, MAGENTA);
        Rect(f, m + len / 2, 512 - m, len, 3, MAGENTA);
        Rect(f, m, 512 - m - len / 2, 3, len, MAGENTA);
        Rect(f, 512 - m - len / 2, 512 - m, len, 3, MAGENTA);
        Rect(f, 512 - m, 512 - m - len / 2, 3, len, MAGENTA);
    }

    void DrawTitleBar(MySpriteDrawFrame f)
    {
        Rect(f, 256, 32, 496, 36, PANEL);
        Rect(f, 256, 51, 496, 1, MAGENTA);

        Icon(f, "CircleHollow", 28, 32, 20, 20, MAGENTA);
        Text(f, "COMMS & ENTERTAINMENT", 48, 32, MAGENTA, 0.95f);

        float blink = (float)(Math.Sin(_animTime * 3) * 0.5 + 0.5);
        Color dotC = Color.Lerp(GREEN, DIM, 0.4f * blink);
        Icon(f, "Circle", 442, 32, 8, 8, dotC);
        Text(f, "LINK OK", 490, 32, GREEN, 0.7f, TextAlignment.RIGHT);
        Text(f, "SIGNAL",  454, 32, CYAN_DIM, 0.6f, TextAlignment.RIGHT);
    }

    void DrawContacts(MySpriteDrawFrame f)
    {
        float x1 = 8, x2 = 248;
        float y1 = 56, y2 = 300;
        float cx = (x1 + x2) / 2;
        float w = x2 - x1;
        float h = y2 - y1;

        Rect(f, cx, (y1 + y2) / 2, w, h, PANEL);
        Rect(f, cx, y1 + 1, w, 1, CYAN);

        Icon(f, "CircleHollow", x1 + 14, y1 + 14, 12, 12, CYAN);
        Text(f, "CONTACTS", x1 + 26, y1 + 14, CYAN, 0.75f);
        Text(f, "联系人",    x2 - 6,  y1 + 14, CYAN_DIM, 0.65f, TextAlignment.RIGHT);

        float cy = y1 + 34;
        float rowH = 42;
        for (int i = 0; i < _contacts.Length; i++)
        {
            var c = _contacts[i];
            bool online = c.Signal > 0.1f;

            float rowY = cy + i * rowH + rowH / 2;
            if (rowY + rowH / 2 > y2 - 4) break;

            Rect(f, cx, rowY, w - 12, rowH - 4, PANEL2);
            Rect(f, x1 + 6, rowY, 2, rowH - 8, c.Color);

            Color avatarC = online ? c.Color : DIM;
            Icon(f, "Hexagon", x1 + 24, rowY, 24, 24, avatarC);
            Text(f, c.Initial, x1 + 24, rowY - 2, BG, 0.6f, TextAlignment.CENTER);

            Text(f, c.Name, x1 + 42, rowY - 8, online ? WHITE : DIM, 0.7f);

            Color statusC = c.Status == "ONLINE" ? GREEN : c.Status == "OFFLINE" ? DIM : ORANGE;
            Text(f, c.Status, x1 + 42, rowY + 8, statusC, 0.5f);

            float sigBaseX = x2 - 58;
            for (int b = 0; b < 5; b++)
            {
                float barH = 3 + b * 2.5f;
                float by = rowY + 8 - barH / 2;
                float bx = sigBaseX + b * 9;
                Color barC = c.Signal > (b + 1) * 0.2f ? CYAN : DIM;
                Rect(f, bx, by, 5, barH, barC);
            }

            if (online)
            {
                float blink = (float)(Math.Sin(_animTime * 3 + i * 1.5) * 0.5 + 0.5);
                Icon(f, "Circle", x2 - 8, rowY - 12, 5, 5, Color.Lerp(statusC, DIM, 0.5f * blink));
            }
        }
    }

    void DrawMusicPlayer(MySpriteDrawFrame f)
    {
        float x1 = 260, x2 = 504;
        float y1 = 56, y2 = 300;
        float cx = (x1 + x2) / 2;
        float w = x2 - x1;

        Rect(f, cx, (y1 + y2) / 2, w, y2 - y1, PANEL);
        Rect(f, cx, y1 + 1, w, 1, MAGENTA);

        Icon(f, "Circle", x1 + 14, y1 + 14, 10, 10, MAGENTA);
        Text(f, "NOW PLAYING", x1 + 26, y1 + 14, MAGENTA, 0.75f);
        Text(f, "正在播放",    x2 - 6,  y1 + 14, MAGENTA_DIM, 0.65f, TextAlignment.RIGHT);

        int trackIdx = (int)(_animTime / 30) % _tracks.Length;
        var track = _tracks[trackIdx];

        float discY = y1 + 78;
        float pulse = (float)(Math.Sin(_animTime * 2) * 0.5 + 0.5);
        Icon(f, "Circle", cx, discY, 70 + pulse * 12, 70 + pulse * 12, MAGENTA_DIM);
        Icon(f, "Circle", cx, discY, 56, 56, PANEL);

        float rot = (float)(_animTime * 1.5);
        Icon(f, "Hexagon", cx, discY, 40, 40, MAGENTA, rot);
        Icon(f, "Hexagon", cx, discY, 30, 30, PANEL, -rot * 0.7f);
        Icon(f, "Circle",  cx, discY, 10, 10, WHITE);

        Text(f, track.Title,  cx, y1 + 140, MAGENTA, 0.95f, TextAlignment.CENTER);
        Text(f, track.Artist, cx, y1 + 156, CYAN_DIM, 0.6f, TextAlignment.CENTER);
        Text(f, track.Genre,  cx, y1 + 170, MAGENTA_DIM, 0.5f, TextAlignment.CENTER);

        float prog = (float)((_animTime % 30) / 30.0);
        float barY = y1 + 190;
        Rect(f, cx, barY, w - 40, 4, BAR_BG);
        float fillW = (w - 40) * prog;
        if (fillW > 0.5f)
        {
            Rect(f, cx - (w - 40) / 2 + fillW / 2, barY, fillW, 4, MAGENTA);
            Rect(f, cx - (w - 40) / 2 + fillW / 2, barY, fillW, 2, Color.Lerp(MAGENTA, WHITE, 0.5f));
            Icon(f, "Circle", cx - (w - 40) / 2 + fillW, barY, 6, 6, WHITE);
        }

        int curSec = (int)(prog * track.Duration);
        Text(f, $"{curSec / 60}:{curSec % 60:00}",              x1 + 22, barY + 14, MAGENTA_DIM, 0.55f);
        Text(f, $"{track.Duration / 60}:{track.Duration % 60:00}", x2 - 22, barY + 14, MAGENTA_DIM, 0.55f, TextAlignment.RIGHT);

        float specY = y2 - 20;
        int bars = 24;
        float bw = (w - 40) / bars;
        for (int i = 0; i < bars; i++)
        {
            float phase = (float)(_animTime * 4 + i * 0.6);
            float amp = Math.Abs((float)Math.Sin(phase)) * 0.7f + Math.Abs((float)Math.Sin(phase * 1.7 + i * 0.3)) * 0.3f;
            float barH = 4 + amp * 24;
            float bx = x1 + 20 + i * bw + bw / 2;
            Rect(f, bx, specY - barH / 2, bw - 1.5f, barH, Color.Lerp(MAGENTA_DIM, MAGENTA, amp));
        }
    }

    void DrawEntertainmentTiles(MySpriteDrawFrame f)
    {
        float y1 = 308, y2 = 504;
        float x1 = 8, x2 = 504;
        float gap = 6;
        float cellW = (x2 - x1 - gap) / 2;
        float cellH = (y2 - y1 - gap) / 2;

        string[] titles = { "ARCHIVE", "GAMES", "VIDEO", "RADIO" };
        string[] subs   = { "档案", "游戏", "视频", "广播" };
        string[] stats  = { "1,247 FILES", "3 ACTIVE", "12 RECORDS", "SIGNAL 87%" };
        Color[] cols    = { CYAN, GREEN, MAGENTA, ORANGE };
        string[] icons  = { "SquareHollow", "CircleHollow", "SemiCircle", "Triangle" };

        for (int i = 0; i < 4; i++)
        {
            int row = i / 2;
            int col = i % 2;
            float cx = x1 + col * (cellW + gap) + cellW / 2;
            float cy = y1 + row * (cellH + gap) + cellH / 2;

            Rect(f, cx, cy, cellW, cellH, PANEL);
            Rect(f, cx - cellW / 2 + 2, cy, 3, cellH - 4, cols[i]);
            Rect(f, cx, cy - cellH / 2 + 2, cellW - 4, 1, cols[i]);

            Icon(f, icons[i], cx - cellW / 2 + 28, cy - cellH / 2 + 28, 20, 20, cols[i]);

            Text(f, titles[i], cx - cellW / 2 + 46, cy - cellH / 2 + 22, cols[i], 0.7f);
            Text(f, subs[i],   cx - cellW / 2 + 46, cy - cellH / 2 + 36, DIM, 0.55f);

            Text(f, stats[i], cx, cy + cellH / 2 - 12, cols[i], 0.6f, TextAlignment.CENTER);

            float blink = (float)(Math.Sin(_animTime * 2 + i) * 0.5 + 0.5);
            Icon(f, "Circle", cx + cellW / 2 - 12, cy - cellH / 2 + 12, 6, 6, Color.Lerp(cols[i], DIM, 0.4f * blink));
        }
    }

    void DrawScanLine(MySpriteDrawFrame f)
    {
        float range = 466f - 60f;
        float y = 60f + (float)((_animTime * 55.0) % range);
        Rect(f, 256, y, 488, 1, new Color(255, 40, 180, 120));
        Rect(f, 256, y + 3, 488, 2, new Color(255, 40, 180, 50));
    }
}

#endregion