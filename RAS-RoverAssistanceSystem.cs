// RAS — Rover Assistance System
// -----------------------------
// 
// Работает сам по себе: находит все колёсные подвески и все кресла / пульты дистанционного
// управления на сетке программируемого блока, переименовывать ничего не нужно.
// 
// Пороги скорости для мощности и высоты: до LowSpeedKmh действует значение «на малой скорости»,
// от HighSpeedKmh и выше — «на высокой», между ними линейный переход.
// Руль по физике: допустимое боковое ускорение = g × запас устойчивости × SteerSafetyMargin, где
// запас устойчивости — меньшее из (полуколея / высота центра масс) и GripFactor. Радиус поворота
// при этом ускорении на текущей скорости даёт максимальный угол руля, от FullSteerAngleDeg до
// MinSteerAngleDeg. Чем выше и уже машина, тем раньше угол урезается.
// Жёсткость из веса: вес машины без колёс распределяется по колёсам по положению центра масс
// (груз сзади нагружает задние), жёсткость колеса = √(сила на колесо) / (c × √(масса колеса)) ×
// StrengthScale, c = StrengthFactorSmallGrid или StrengthFactorLargeGrid по размеру сетки. Корень
// из силы — потому что игра передаёт в физику квадрат ползунка Strength; c подобраны по
// константам скрипта DAS. Если подвеска кажется слишком жёсткой или мягкой, меняйте StrengthScale.
// Выключается аргументом weight.
// Мощность по скорости: Power колёс от PowerAtLowSpeedPercent до PowerAtHighSpeedPercent —
// меньше тяги на скорости, меньше срыва задней оси.
// Высота по скорости: Height колёс от HeightAtLowSpeedM до HeightAtHighSpeedM (метры), ниже
// кузов — ниже центр масс. По умолчанию выключено, чтобы не сбивать высоту, выставленную руками.
// Трение по осям: у колёс впереди центра масс FrontFrictionPercent, у остальных RearFrictionPercent.
// Задние держат лучше передних, поэтому первой срывается передняя ось: машина перестаёт
// поворачивать, но не разворачивается.
// Активная защита от заноса: занос распознаётся по углу между курсом и носом машины
// (SlipAngleDeg) или по вращению вокруг вертикали быстрее, чем следует из руля и скорости
// (запас YawRateToleranceDegPerSec). Пока занос держится и ещё SkidHoldSeconds после, тяга
// умножается на SkidPowerFactor, угол руля на SkidSteerFactor, трение задних колёс поднимается
// до SkidRearFrictionPercent. На экране: угол скольжения, вращение фактическое/допустимое,
// счётчик заносов и пометка ACTIVE. С защитой скрипт работает каждый тик. Пока пилот вращает
// машину мышью (пометка mouse), допустимым считается вращение как при полностью вывернутом руле
// на этой скорости; быстрее — занос.
// Подтормаживание: пока машина в заносе вращается быстрее допустимого, у передних колёс с внешней
// стороны поворота включается тормоз.
// Гироскопами скрипт не управляет.
// Активный крен: в повороте жёсткость внешних колёс поднимается на RollStrengthPerG процентов на
// каждый g бокового ускорения, начиная с RollStartG; после поворота возвращается прежняя.
// Стояночный тормоз: ручник включается, когда машиной перестают управлять. Снимаете его вы сами
// (клавиша P): скрипт ручник не снимает, чтобы пассажир, севший в кресло, не отпустил машину.
// Какие колёса рулевые, выбираете вы галочкой Steering в терминале колеса: скрипт её не трогает.
// Имена колёс: скрипт называет колёса по положению, чтобы в терминале было видно, где какое:
// «Wheel Front L», «Wheel Rear R»; при трёх осях Front / Mid / Rear, при большем числе Front-1,
// Front-2 … от носа и Rear-2, Rear-1 … от кормы. Своё имя колеса при этом теряется; выключается
// аргументом names или WheelNamingEnabled.
// Многоосная техника: при включённом MultiAxleSteering ось поворота проходит через центр масс
// (по нему же игра выбирает, в какую сторону рулит колесо). Самое дальнее от оси рулевое колесо
// поворачивается на полный угол, остальные на меньший, так что все колёса катятся вокруг общего
// центра; колесо у самой оси получает угол около нуля. «Инвертировать руль» скрипт снимает: он
// спорил бы с игрой. Выключено = у всех рулевых колёс один угол, инверсия не трогается.
// 
// Аргументы:
//   steer   - включить/выключить ограничение руля по физике
//   weight  - включить/выключить жёсткость подвески из веса
//   park    - включить/выключить автоматический стояночный тормоз
//   axle    - включить/выключить геометрию поворота для многоосной техники
//   names   - включить/выключить именование колёс по положению
//   power   - включить/выключить мощность по скорости
//   height  - включить/выключить высоту по скорости
//   grip    - включить/выключить трение по осям
//   skid    - включить/выключить активную защиту от заноса
//   brake   - включить/выключить подтормаживание в заносе
//   roll    - включить/выключить активный крен
//   rescan  - найти блоки заново прямо сейчас (иначе раз в 10 секунд)
// 
// Состояние показывается на экране программируемого блока и в его терминале.
// Числа задаются в начале скрипта, в секции «Настройки».
// 
// ---------- Настройки ----------

// Пороги скорости для мощности и высоты: до LowSpeedKmh действует значение «на малой
// скорости», от HighSpeedKmh и выше — «на высокой», между ними линейный переход.
float LowSpeedKmh = 20f;
float HighSpeedKmh = 90f;

// Ограничение руля по физике. Допустимое боковое ускорение = g × запас устойчивости ×
// SteerSafetyMargin, где запас устойчивости — меньшее из (полуколея / высота центра масс)
// и GripFactor (сцепление колёс с грунтом, в долях g). Радиус поворота при этом ускорении
// на текущей скорости даёт угол руля для самого дальнего рулевого колеса, не больше
// FullSteerAngleDeg и не меньше MinSteerAngleDeg. Без гравитации — полный угол.
float FullSteerAngleDeg = 30f;
float MinSteerAngleDeg = 8f;
float GripFactor = 0.7f;
float SteerSafetyMargin = 0.8f;

// Жёсткость подвески (Strength) из веса. Вес машины без колёс распределяется по колёсам по
// их положению относительно центра масс (модель плиты на одинаковых пружинах: баланс сил и
// моментов), и жёсткость колеса = √(сила на колесо, Н) / K × StrengthScale.
// Игра передаёт в физику квадрат ползунка Strength, так что для одинаковой просадки нужна
// жёсткость ∝ √силы. Пружина масштабируется массой колеса: K = c × √(масса колеса, кг),
// c = StrengthFactorSmallGrid для малой сетки и StrengthFactorLargeGrid для большой. Оба c
// получены из констант скрипта DAS, подобранных там опытным путём для колёс 3x3 и 5x5
// (они дают одно и то же c с точностью до процента), поэтому StrengthScale для подстройки.
// У подвески без колеса масса неизвестна, тогда делитель берётся из таблицы DAS.
// Меняется не быстрее StrengthChangePercentPerSecond.
bool StrengthByWeightEnabled = true;
float StrengthScale = 1f;
float StrengthFactorSmallGrid = 1.05f;
float StrengthFactorLargeGrid = 2.1f;
float StrengthChangePercentPerSecond = 10f;
float MinStrengthPercent = 5f;
float MaxStrengthPercent = 100f;

// Мощность колёс (Power) по скорости: меньше тяги на скорости — меньше срыва задней оси.
bool PowerBySpeedEnabled = true;
float PowerAtLowSpeedPercent = 100f;
float PowerAtHighSpeedPercent = 50f;

// Высота подвески (Height) по скорости, в метрах: ниже машина — ниже центр масс. Знак
// смотрите в терминале колеса: куда уходит кузов при том же значении ползунка «Высота».
// Выключено по умолчанию, чтобы не сбивать высоту, выставленную руками.
bool HeightBySpeedEnabled = false;
float HeightAtLowSpeedM = 0f;
float HeightAtHighSpeedM = -0.2f;

// Трение (Friction) по осям: у задних колёс выше, чтобы первой срывалась передняя ось —
// машина перестаёт поворачивать, но не разворачивается. Перёд и зад считаются от центра масс.
bool AxleFrictionEnabled = true;
float FrontFrictionPercent = 60f;
float RearFrictionPercent = 80f;

// Стояночный тормоз: ручник включается один раз, когда машиной перестают управлять.
// Снимает его только игрок: скрипт не отличает водителя от пассажира в кресле.
bool AutoParkEnabled = true;
bool SteerAssistEnabled = true;

// Какие колёса рулевые, решает игрок галочкой Steering в терминале; скрипт её не трогает.
// Многоосная техника. Сторону поворота каждого колеса игра выбирает сама по его положению
// относительно центра масс: колёса позади него рулят навстречу передним. Скрипт берёт ту же
// ось поворота — поперёк машины через центр масс — и масштабирует угол рулевых колёс: самое
// дальнее поворачивается на полный угол, остальные на меньший, так что все колёса катятся
// вокруг общего центра; колесо у самой оси получает угол около нуля. InvertSteer снимается,
// иначе он спорит с игрой. Выключено = у всех рулевых колёс один угол, InvertSteer не трогается.
bool MultiAxleSteering = true;

// Активная защита от заноса. Два признака: угол между курсом и носом машины больше
// SlipAngleDeg, или машина вращается вокруг вертикали быстрее, чем следует из руля и
// скорости, с запасом YawRateToleranceDegPerSec. Пока признак держится (и ещё SkidHoldSeconds
// после), тяга умножается на SkidPowerFactor, угол руля на SkidSteerFactor, трение задних
// колёс поднимается до SkidRearFrictionPercent. Ниже AntiSkidMinSpeedKmh не считается.
// С включённой защитой скрипт работает каждый тик, иначе каждый десятый.
bool AntiSkidEnabled = true;
float SlipAngleDeg = 10f;
float YawRateToleranceDegPerSec = 20f;
float AntiSkidMinSpeedKmh = 15f;
float SkidHoldSeconds = 0.5f;
float SkidPowerFactor = 0.3f;
float SkidSteerFactor = 0.6f;
float SkidRearFrictionPercent = 100f;
// Вращение мышью идёт через гироскопы и от руля не зависит, поэтому пока пилот вращает
// мышью (и ещё YawInputHoldSeconds после) допустимым считается вращение, какое колёса
// выдержали бы при полностью вывернутом руле на этой скорости. Быстрее — занос.
float YawInputHoldSeconds = 0.5f;

// Подтормаживание в заносе: пока машина вращается быстрее допустимого, у передних колёс
// с внешней стороны поворота включается тормоз (Brake). Внешняя сторона — по знаку вращения.
// Гироскопами скрипт не управляет: их переопределение из скрипта опрокидывало машину.
bool SkidBrakeEnabled = true;

// Активный крен: в повороте жёсткость (Strength) внешних колёс поднимается на
// RollStrengthPerG процентов на каждый g бокового ускорения, начиная с RollStartG.
// Основа — жёсткость из веса, а без неё та, что была перед поворотом; после него возвращается.
bool ActiveRollEnabled = true;
float RollStartG = 0.15f;
float RollStrengthPerG = 30f;

// Имена колёс по положению: оси считаются вдоль машины от носа кресла, стороны — по его
// правой руке. Две оси: Front / Rear; три: Front / Mid / Rear; больше: Front-1, Front-2 …
// от носа и Rear-2, Rear-1 … от кормы, средняя нечётная — Mid. Например «Wheel Front L».
// Имя пишется при каждом пересканировании, уже верное не трогается; своё имя колеса
// при этом теряется.
bool WheelNamingEnabled = true;
string WheelNamePrefix = "Wheel";

// Секунд между повторными поисками блоков (новые колёса, заменённое кресло).
const double RescanSeconds = 10;
// Секунд между обновлениями экрана.
const double StatusSeconds = 0.2;

// ---------- Состояние ----------

List<IMyMotorSuspension> wheels = new List<IMyMotorSuspension>();
List<IMyShipController> controllers = new List<IMyShipController>();
IMyShipController activeController;
double secondsSinceRescan = RescanSeconds;
// Ручник уже поставлен за то время, пока в машине никого нет.
bool brakeSetWhileEmpty;
float currentSteerAngleDeg;
float currentPowerPercent;
float currentHeightM;
double speedKmh;
// 0 на малой скорости, 1 на высокой, между ними линейно.
float speedFactor;
Vector3D centreOfMass;
MatrixD referenceMatrix;
// В порядке списка wheels: доля расстояния колеса от оси поворота к расстоянию самого
// дальнего рулевого колеса (0..1) и признак «впереди центра масс».
List<float> steerRatios = new List<float>();
List<bool> wheelIsFront = new List<bool>();
// Положение колеса вправо и вперёд от центра масс, метры, в порядке списка wheels.
List<double> wheelLateral = new List<double>();
List<double> wheelAhead = new List<double>();
// Геометрия машины: полуколея (до ближней стороны), высота центра масс над пятном контакта,
// метры; запас устойчивости = min(полуколея / высота, GripFactor); g в м/с².
double halfTrack;
double comHeight;
double stabilityFactor;
double gravity;
double safeTurnRadius;
// Жёсткость из веса: масса без колёс, нагрузка на колесо в тоннах и сглаженная жёсткость,
// в порядке списка wheels.
double sprungTonnes;
List<double> wheelLoads = new List<double>();
List<float> strengthByWeight = new List<float>();
// Колёса, которым тормоз включил скрипт.
HashSet<long> brakedByScript = new HashSet<long>();
// Активный крен: боковое ускорение в g (знак — по вращению), жёсткость колёс перед поворотом.
double lateralG;
bool rollActive;
List<float> strengthBeforeRoll = new List<float>();
float rollBoostPercent;
// Расстояние от оси поворота до самого дальнего рулевого колеса, метры.
double farthestFromPivot;
double secondsSinceStatus = StatusSeconds;
// Занос: измерения, состояние и значения Power/Friction колёс на момент начала заноса,
// чтобы вернуть их, когда занос кончится.
double slipAngleDeg;
double yawRateDegPerSec;
double expectedYawRateDegPerSec;
bool skidActive;
bool spinningNow;
bool pilotTurning;
double secondsSinceYawInput = 60;
double secondsSinceSkid;
int skidCount;
List<float> powerBeforeSkid = new List<float>();
List<float> frictionBeforeSkid = new List<float>();

public Program()
{
    ApplyUpdateFrequency();
    IMyTextSurface surface = Me.GetSurface(0);
    surface.ContentType = ContentType.TEXT_AND_IMAGE;
    surface.FontSize = 1.2f;
}

void ApplyUpdateFrequency()
{
    Runtime.UpdateFrequency = AntiSkidEnabled ? UpdateFrequency.Update1 : UpdateFrequency.Update10;
}

public void Save()
{
}

public void Main(string argument, UpdateType updateSource)
{
    if (!string.IsNullOrEmpty(argument))
    {
        HandleCommand(argument.Trim().ToLowerInvariant());
    }

    if ((updateSource & (UpdateType.Update1 | UpdateType.Update10)) == 0)
    {
        WriteStatus();
        return;
    }

    double dt = Runtime.TimeSinceLastRun.TotalSeconds;
    secondsSinceRescan += dt;
    if (secondsSinceRescan >= RescanSeconds)
    {
        Rescan();
    }

    activeController = FindActiveController();
    IMyShipController reference = activeController ?? FirstController();
    speedKmh = reference != null ? reference.GetShipSpeed() * 3.6 : 0;
    speedFactor = MathHelper.Clamp((float)((speedKmh - LowSpeedKmh) / (HighSpeedKmh - LowSpeedKmh)), 0f, 1f);
    if (reference != null)
    {
        centreOfMass = reference.CenterOfMass;
        referenceMatrix = reference.WorldMatrix;
        gravity = reference.GetNaturalGravity().Length();
        double unsprungKg = 0;
        foreach (IMyMotorSuspension wheel in wheels)
        {
            if (wheel.IsAttached && wheel.Top != null)
            {
                unsprungKg += wheel.Top.Mass;
            }
        }
        sprungTonnes = Math.Max(0, reference.CalculateShipMass().PhysicalMass - unsprungKg) / 1000.0;
    }

    UpdateSteeringLayout(reference);
    UpdateSkidState(reference, dt);
    if (SteerAssistEnabled)
    {
        ApplySteerLimit();
    }
    ApplyWheelTuning();
    ApplySkidBrakes();
    ApplySuspensionStrength(dt);
    if (AutoParkEnabled)
    {
        ApplyParkingBrake();
    }

    secondsSinceStatus += dt;
    if (secondsSinceStatus >= StatusSeconds)
    {
        secondsSinceStatus = 0;
        WriteStatus();
    }
}

// Курс берётся из горизонтальной скорости, вращение — из её угловой составляющей вокруг
// вертикали машины. Ожидаемое вращение: скорость * tan(угол руля) / расстояние до передней
// оси, где угол руля — доля нажатия A/D от текущего максимального угла.
void UpdateSkidState(IMyShipController reference, double dt)
{
    bool skidNow = false;
    slipAngleDeg = 0;
    yawRateDegPerSec = 0;
    expectedYawRateDegPerSec = 0;
    lateralG = 0;
    spinningNow = false;

    if (reference != null)
    {
        if (Math.Abs(reference.RotationIndicator.Y) > 0.01f)
        {
            secondsSinceYawInput = 0;
        }
        else
        {
            secondsSinceYawInput += dt;
        }
        pilotTurning = secondsSinceYawInput < YawInputHoldSeconds;

        MyShipVelocities velocities = reference.GetShipVelocities();
        Vector3D velocity = velocities.LinearVelocity;
        double longitudinal = Vector3D.Dot(velocity, referenceMatrix.Forward);
        double lateral = Vector3D.Dot(velocity, referenceMatrix.Right);
        yawRateDegPerSec = MathHelper.ToDegrees(Vector3D.Dot(velocities.AngularVelocity, referenceMatrix.Up));

        // Центростремительное ускорение: скорость вдоль машины на скорость вращения.
        // Положительное = поворот налево (вращение против часовой, если смотреть сверху).
        lateralG = Math.Abs(longitudinal) * MathHelper.ToRadians(yawRateDegPerSec) / 9.81;

        if (AntiSkidEnabled && speedKmh >= AntiSkidMinSpeedKmh)
        {
            slipAngleDeg = MathHelper.ToDegrees(Math.Atan2(Math.Abs(lateral), Math.Abs(longitudinal)));

            double steerInput = pilotTurning ? 1.0 : Math.Abs(reference.MoveIndicator.X);
            if (farthestFromPivot > 0.1 && steerInput > 0)
            {
                double steerRad = MathHelper.ToRadians(currentSteerAngleDeg) * steerInput;
                expectedYawRateDegPerSec = MathHelper.ToDegrees(Math.Abs(longitudinal) * Math.Tan(steerRad) / farthestFromPivot);
            }

            bool slipping = slipAngleDeg > SlipAngleDeg;
            spinningNow = Math.Abs(yawRateDegPerSec) > expectedYawRateDegPerSec + YawRateToleranceDegPerSec;
            skidNow = slipping || spinningNow;
        }
    }

    if (skidNow)
    {
        secondsSinceSkid = 0;
        if (!skidActive)
        {
            skidActive = true;
            skidCount++;
            RememberWheelsBeforeSkid();
        }
    }
    else if (skidActive)
    {
        secondsSinceSkid += dt;
        if (secondsSinceSkid >= SkidHoldSeconds)
        {
            skidActive = false;
            RestoreWheelsAfterSkid();
        }
    }
}

// Вращение положительное = поворот налево, внешняя сторона тогда правая (lateral > 0).
bool IsOuterWheel(int index)
{
    return index < wheelLateral.Count && wheelLateral[index] * yawRateDegPerSec > 0;
}

bool SpinningNow()
{
    return skidActive && spinningNow;
}

void ApplySkidBrakes()
{
    bool brakeNow = SkidBrakeEnabled && SpinningNow();
    for (int i = 0; i < wheels.Count; i++)
    {
        IMyMotorSuspension wheel = wheels[i];
        bool wantBrake = brakeNow && i < wheelIsFront.Count && wheelIsFront[i] && IsOuterWheel(i);
        if (wantBrake)
        {
            if (!wheel.Brake)
            {
                wheel.Brake = true;
            }
            brakedByScript.Add(wheel.EntityId);
        }
        else if (brakedByScript.Remove(wheel.EntityId) && wheel.Brake)
        {
            wheel.Brake = false;
        }
    }
}

// Одно место, которое пишет Strength: основа из веса (или, без неё, жёсткость перед
// поворотом, пока он длится) плюс прибавка активного крена внешним колёсам.
void ApplySuspensionStrength(double dt)
{
    double sideG = Math.Abs(lateralG);
    bool turning = ActiveRollEnabled && sideG >= RollStartG;
    if (turning && !rollActive)
    {
        strengthBeforeRoll.Clear();
        foreach (IMyMotorSuspension wheel in wheels)
        {
            strengthBeforeRoll.Add(wheel.Strength);
        }
        rollActive = true;
    }
    else if (rollActive && (!ActiveRollEnabled || sideG < RollStartG * 0.5))
    {
        rollActive = false;
        rollBoostPercent = 0;
        if (!StrengthByWeightEnabled)
        {
            for (int i = 0; i < wheels.Count && i < strengthBeforeRoll.Count; i++)
            {
                if (Math.Abs(wheels[i].Strength - strengthBeforeRoll[i]) > 0.5f)
                {
                    wheels[i].Strength = strengthBeforeRoll[i];
                }
            }
        }
    }
    rollBoostPercent = rollActive ? (float)(sideG * RollStrengthPerG) : 0f;

    if (StrengthByWeightEnabled)
    {
        UpdateStrengthByWeight(dt);
    }
    else
    {
        strengthByWeight.Clear();
    }

    if (!StrengthByWeightEnabled && !rollActive)
    {
        return;
    }

    for (int i = 0; i < wheels.Count; i++)
    {
        float baseStrength;
        if (i < strengthByWeight.Count)
        {
            baseStrength = strengthByWeight[i];
        }
        else if (rollActive && i < strengthBeforeRoll.Count)
        {
            baseStrength = strengthBeforeRoll[i];
        }
        else
        {
            continue;
        }

        bool outer = rollActive && i < wheelLateral.Count && wheelLateral[i] * lateralG > 0;
        float strength = MathHelper.Clamp(baseStrength + (outer ? rollBoostPercent : 0f), 0f, 100f);
        if (Math.Abs(wheels[i].Strength - strength) > 0.5f)
        {
            wheels[i].Strength = strength;
        }
    }
}

// Целевая жёсткость каждого колеса из его нагрузки; к цели идём не быстрее
// StrengthChangePercentPerSecond, чтобы подвеска не дёргалась при каждом толчке груза.
void UpdateStrengthByWeight(double dt)
{
    ComputeWheelLoads();
    if (wheelLoads.Count != wheels.Count)
    {
        strengthByWeight.Clear();
        return;
    }
    if (strengthByWeight.Count != wheels.Count)
    {
        strengthByWeight.Clear();
        foreach (IMyMotorSuspension wheel in wheels)
        {
            strengthByWeight.Add(wheel.Strength);
        }
    }

    double g = gravity > 0.1 ? gravity : 9.81;
    float maxStep = (float)(StrengthChangePercentPerSecond * dt);
    for (int i = 0; i < wheels.Count; i++)
    {
        double forceNewtons = wheelLoads[i] * 1000.0 * g;
        float target = (float)(Math.Sqrt(forceNewtons) / StrengthDivisor(wheels[i]) * StrengthScale);
        target = MathHelper.Clamp(target, MinStrengthPercent, MaxStrengthPercent);
        float current = strengthByWeight[i];
        strengthByWeight[i] = current + MathHelper.Clamp(target - current, -maxStep, maxStep);
    }
}

// Машина как жёсткая плита на одинаковых пружинах: нагрузка на колесо линейна по его
// положению (x вперёд, y вправо) относительно центра масс, load = d0 + a·x + b·y, а
// коэффициенты — из равновесия сил и моментов. Система 3×3; когда колёса стоят в одну
// линию, она вырождается, остаётся одна ось, а дальше равные доли.
void ComputeWheelLoads()
{
    int n = wheels.Count;
    wheelLoads.Clear();
    if (n == 0 || wheelAhead.Count != n || wheelLateral.Count != n)
    {
        return;
    }

    double sx = 0, sy = 0, sxx = 0, syy = 0, sxy = 0;
    for (int i = 0; i < n; i++)
    {
        double x = wheelAhead[i];
        double y = wheelLateral[i];
        sx += x;
        sy += y;
        sxx += x * x;
        syy += y * y;
        sxy += x * y;
    }

    // Уравнения: n·d0 + sx·a + sy·b = M; sx·d0 + sxx·a + sxy·b = 0; sy·d0 + sxy·a + syy·b = 0.
    double mass = sprungTonnes;
    double d0, a, b;
    double det = Det3(n, sx, sy, sx, sxx, sxy, sy, sxy, syy);
    if (Math.Abs(det) > 1e-6)
    {
        d0 = Det3(mass, sx, sy, 0, sxx, sxy, 0, sxy, syy) / det;
        a = Det3(n, mass, sy, sx, 0, sxy, sy, 0, syy) / det;
        b = Det3(n, sx, mass, sx, sxx, 0, sy, sxy, 0) / det;
    }
    else
    {
        double det2 = n * sxx - sx * sx;
        b = 0;
        if (Math.Abs(det2) > 1e-6)
        {
            d0 = mass * sxx / det2;
            a = -mass * sx / det2;
        }
        else
        {
            d0 = mass / n;
            a = 0;
        }
    }

    for (int i = 0; i < n; i++)
    {
        wheelLoads.Add(Math.Max(0, d0 + a * wheelAhead[i] + b * wheelLateral[i]));
    }
}

static double Det3(double m11, double m12, double m13, double m21, double m22, double m23, double m31, double m32, double m33)
{
    return m11 * (m22 * m33 - m23 * m32) - m12 * (m21 * m33 - m23 * m31) + m13 * (m21 * m32 - m22 * m31);
}

void RememberWheelsBeforeSkid()
{
    powerBeforeSkid.Clear();
    frictionBeforeSkid.Clear();
    foreach (IMyMotorSuspension wheel in wheels)
    {
        powerBeforeSkid.Add(wheel.Power);
        frictionBeforeSkid.Add(wheel.Friction);
    }
}

// Возврат нужен тем свойствам, которые скрипт сам по скорости не ведёт; остальные
// перепишет ближайший ApplyWheelTuning.
void RestoreWheelsAfterSkid()
{
    for (int i = 0; i < wheels.Count && i < powerBeforeSkid.Count; i++)
    {
        wheels[i].Power = powerBeforeSkid[i];
        wheels[i].Friction = frictionBeforeSkid[i];
    }
}

void HandleCommand(string command)
{
    switch (command)
    {
        case "steer":
            SteerAssistEnabled = !SteerAssistEnabled;
            break;
        case "park":
            AutoParkEnabled = !AutoParkEnabled;
            break;
        case "rescan":
            Rescan();
            break;
        case "axle":
            MultiAxleSteering = !MultiAxleSteering;
            break;
        case "power":
            PowerBySpeedEnabled = !PowerBySpeedEnabled;
            break;
        case "height":
            HeightBySpeedEnabled = !HeightBySpeedEnabled;
            break;
        case "grip":
            AxleFrictionEnabled = !AxleFrictionEnabled;
            break;
        case "skid":
            AntiSkidEnabled = !AntiSkidEnabled;
            if (!AntiSkidEnabled && skidActive)
            {
                skidActive = false;
                RestoreWheelsAfterSkid();
            }
            ApplyUpdateFrequency();
            break;
        case "brake":
            SkidBrakeEnabled = !SkidBrakeEnabled;
            break;
        case "roll":
            ActiveRollEnabled = !ActiveRollEnabled;
            break;
        case "weight":
            StrengthByWeightEnabled = !StrengthByWeightEnabled;
            break;
        case "names":
            WheelNamingEnabled = !WheelNamingEnabled;
            if (WheelNamingEnabled)
            {
                RenameWheels();
            }
            break;
    }
}

void Rescan()
{
    secondsSinceRescan = 0;
    wheels = Blocks.OnMyGrid<IMyMotorSuspension>(GridTerminalSystem, Me);
    controllers = Blocks.OnMyGrid<IMyShipController>(GridTerminalSystem, Me);
    // Списки «до заноса» и «до поворота» привязаны к порядку колёс, после пересканирования
    // они не совпадают с новым списком и вернуть по ним уже нечего.
    powerBeforeSkid.Clear();
    frictionBeforeSkid.Clear();
    strengthBeforeRoll.Clear();
    strengthByWeight.Clear();
    rollActive = false;
    if (WheelNamingEnabled)
    {
        RenameWheels();
    }
}

// Координаты сетки: ось колеса — его целая координата вдоль «вперёд» кресла, сторона — знак
// координаты вправо от середины всех колёс. Одинаковые имена (сдвоенные колёса) получают номер.
void RenameWheels()
{
    IMyShipController reference = FindActiveController() ?? FirstController();
    if (reference == null || wheels.Count == 0)
    {
        return;
    }

    Vector3I forward = Base6Directions.GetIntVector(reference.Orientation.Forward);
    Vector3I right = Base6Directions.GetIntVector(reference.Orientation.Left) * -1;

    List<int> axles = new List<int>();
    double rightSum = 0;
    foreach (IMyMotorSuspension wheel in wheels)
    {
        int ahead = Vector3I.Dot(wheel.Position, forward);
        if (!axles.Contains(ahead))
        {
            axles.Add(ahead);
        }
        rightSum += Vector3I.Dot(wheel.Position, right);
    }
    axles.Sort();
    axles.Reverse();
    double rightMiddle = rightSum / wheels.Count;

    Dictionary<string, int> used = new Dictionary<string, int>();
    foreach (IMyMotorSuspension wheel in wheels)
    {
        int axleIndex = axles.IndexOf(Vector3I.Dot(wheel.Position, forward));
        double toRight = Vector3I.Dot(wheel.Position, right) - rightMiddle;
        string side = toRight > 0.5 ? "R": (toRight < -0.5 ? "L": "C");
        string name = WheelNamePrefix + " "+ AxleName(axleIndex, axles.Count) + " "+ side;

        int count;
        used.TryGetValue(name, out count);
        count++;
        used[name] = count;
        if (count > 1)
        {
            name += " "+ count;
        }

        if (wheel.CustomName != name)
        {
            wheel.CustomName = name;
        }
    }
}

static string AxleName(int index, int total)
{
    if (total <= 1)
    {
        return "Axle";
    }
    if (total == 2)
    {
        return index == 0 ? "Front": "Rear";
    }
    if (total == 3)
    {
        return index == 0 ? "Front": (index == 1 ? "Mid": "Rear");
    }

    int half = total / 2;
    if (index < half)
    {
        return "Front-"+ (index + 1);
    }
    if (total % 2 == 1 && index == half)
    {
        return "Mid";
    }
    return "Rear-"+ (total - index);
}

// Положение колёс относительно центра масс в мировых координатах, потому что именно по нему
// игра выбирает сторону поворота; отсюда доля угла каждого рулевого колеса.
void UpdateSteeringLayout(IMyShipController reference)
{
    steerRatios.Clear();
    wheelIsFront.Clear();
    wheelLateral.Clear();
    wheelAhead.Clear();
    farthestFromPivot = 0;
    halfTrack = 0;
    comHeight = 0;
    stabilityFactor = 0;
    if (reference == null || wheels.Count == 0)
    {
        return;
    }

    List<double> fromPivot = new List<double>(wheels.Count);
    double farthest = 0;
    double leftMost = 0;
    double rightMost = 0;
    foreach (IMyMotorSuspension wheel in wheels)
    {
        // Положение колеса — само колесо, если оно на месте; оно ниже блока подвески.
        Vector3D wheelPosition = wheel.IsAttached && wheel.Top != null ? wheel.Top.GetPosition() : wheel.GetPosition();
        Vector3D offset = wheelPosition - centreOfMass;
        double aheadOfPivot = Vector3D.Dot(offset, referenceMatrix.Forward);
        double lateral = Vector3D.Dot(offset, referenceMatrix.Right);
        fromPivot.Add(Math.Abs(aheadOfPivot));
        wheelAhead.Add(aheadOfPivot);
        wheelIsFront.Add(aheadOfPivot > 0);
        wheelLateral.Add(lateral);
        if (wheel.Steering)
        {
            farthest = Math.Max(farthest, Math.Abs(aheadOfPivot));
        }
        leftMost = Math.Max(leftMost, -lateral);
        rightMost = Math.Max(rightMost, lateral);
        // Пятно контакта на радиус колеса ниже его центра.
        comHeight = Math.Max(comHeight, -Vector3D.Dot(offset, referenceMatrix.Up) + WheelRadius(wheel));
    }
    farthestFromPivot = farthest;
    halfTrack = leftMost > 0 && rightMost > 0 ? Math.Min(leftMost, rightMost) : Math.Max(leftMost, rightMost);
    if (comHeight > 0.01 && halfTrack > 0.01)
    {
        stabilityFactor = Math.Min(halfTrack / comHeight, GripFactor);
    }

    for (int i = 0; i < wheels.Count; i++)
    {
        IMyMotorSuspension wheel = wheels[i];
        float ratio = 1f;
        if (MultiAxleSteering)
        {
            if (farthest > 0)
            {
                ratio = (float)(fromPivot[i] / farthest);
            }
            if (wheel.InvertSteer)
            {
                wheel.InvertSteer = false;
            }
        }
        steerRatios.Add(ratio);
    }
}

// Радиус колеса по имени типа блока: ширина в блоках на половину размера блока сетки. Все
// штатные подвески (обычные, Offroad, Short, зеркальные) несут размер в имени.
// Неизвестный тип (мод) — по радиусу описанной сферы колеса, как делает DAS.
static double WheelRadius(IMyMotorSuspension wheel)
{
    string subtype = wheel.BlockDefinition.SubtypeName;
    bool small = wheel.CubeGrid.GridSizeEnum == MyCubeSize.Small;
    if (subtype.Contains("5x5")) return small ? 1.25 : 6.25;
    if (subtype.Contains("3x3")) return small ? 0.75 : 3.75;
    if (subtype.Contains("2x2")) return small ? 0.5 : 2.5;
    if (subtype.Contains("1x1")) return small ? 0.25 : 1.25;
    return wheel.IsAttached && wheel.Top != null ? wheel.Top.WorldVolume.Radius * 0.79 / MathHelper.Sqrt2 : 0;
}

// Делитель формулы жёсткости: c × √(масса колеса); без колеса — таблица DAS по размеру.
double StrengthDivisor(IMyMotorSuspension wheel)
{
    bool small = wheel.CubeGrid.GridSizeEnum == MyCubeSize.Small;
    if (wheel.IsAttached && wheel.Top != null && wheel.Top.Mass > 1f)
    {
        return (small ? StrengthFactorSmallGrid : StrengthFactorLargeGrid) * Math.Sqrt(wheel.Top.Mass);
    }
    bool big5x5 = wheel.BlockDefinition.SubtypeName.Contains("5x5");
    if (small)
    {
        return big5x5 ? 18.5 : 15.0;
    }
    return big5x5 ? 55.0 : 52.5;
}

IMyShipController FindActiveController()
{
    foreach (IMyShipController controller in controllers)
    {
        if (controller.IsUnderControl)
        {
            return controller;
        }
    }
    return null;
}

IMyShipController FirstController()
{
    return controllers.Count > 0 ? controllers[0] : null;
}

// Поворот с боковым ускорением a на скорости v идёт по радиусу v²/a; при повороте вокруг
// оси через центр масс самое дальнее рулевое колесо на расстоянии L стоит под углом
// atan(L / радиус). Ниже 1 м/с и без гравитации — полный угол.
void ApplySteerLimit()
{
    currentSteerAngleDeg = FullSteerAngleDeg;
    safeTurnRadius = 0;
    double speed = speedKmh / 3.6;
    if (gravity > 0.1 && stabilityFactor > 0 && farthestFromPivot > 0.1 && speed > 1)
    {
        double allowedAcceleration = gravity * stabilityFactor * SteerSafetyMargin;
        safeTurnRadius = speed * speed / allowedAcceleration;
        float safeAngleDeg = MathHelper.ToDegrees((float)Math.Atan(farthestFromPivot / safeTurnRadius));
        currentSteerAngleDeg = MathHelper.Clamp(safeAngleDeg, MinSteerAngleDeg, FullSteerAngleDeg);
    }
    float appliedAngleDeg = skidActive ? currentSteerAngleDeg * SkidSteerFactor : currentSteerAngleDeg;
    float angleRad = MathHelper.ToRadians(appliedAngleDeg);
    double tangent = Math.Tan(angleRad);

    for (int i = 0; i < wheels.Count; i++)
    {
        IMyMotorSuspension wheel = wheels[i];
        if (!wheel.Steering)
        {
            continue;
        }

        // Общий центр поворота: tan(угла) колеса пропорционален его расстоянию от оси поворота.
        float wheelAngle = angleRad;
        if (i < steerRatios.Count && steerRatios[i] < 1f)
        {
            wheelAngle = (float)Math.Atan(tangent * steerRatios[i]);
        }

        // Запись свойства терминала каждый тик засоряет терминал, поэтому неизменные значения пропускаем.
        if (Math.Abs(wheel.MaxSteerAngle - wheelAngle) > 0.001f)
        {
            wheel.MaxSteerAngle = wheelAngle;
        }
    }
}

// Мощность и высота одинаковы для всех колёс, трение зависит от того, впереди колесо
// центра масс или позади. Свойства пишутся только при заметном изменении.
void ApplyWheelTuning()
{
    currentPowerPercent = MathHelper.Lerp(PowerAtLowSpeedPercent, PowerAtHighSpeedPercent, speedFactor);
    currentHeightM = MathHelper.Lerp(HeightAtLowSpeedM, HeightAtHighSpeedM, speedFactor);

    for (int i = 0; i < wheels.Count; i++)
    {
        IMyMotorSuspension wheel = wheels[i];
        bool remembered = skidActive && i < powerBeforeSkid.Count;

        // Основа — значение по скорости, а без него то, что было у колеса до заноса. Текущее
        // значение колеса основой быть не может: множитель заноса снижал бы его каждый тик.
        if (PowerBySpeedEnabled || remembered)
        {
            float power = PowerBySpeedEnabled ? currentPowerPercent : powerBeforeSkid[i];
            if (skidActive)
            {
                power *= SkidPowerFactor;
            }
            if (Math.Abs(wheel.Power - power) > 0.5f)
            {
                wheel.Power = power;
            }
        }

        if (HeightBySpeedEnabled && Math.Abs(wheel.Height - currentHeightM) > 0.005f)
        {
            wheel.Height = currentHeightM;
        }

        bool isFront = i < wheelIsFront.Count && wheelIsFront[i];
        if (AxleFrictionEnabled || (skidActive && !isFront))
        {
            float friction = AxleFrictionEnabled
                ? (isFront ? FrontFrictionPercent : RearFrictionPercent)
                : (remembered ? frictionBeforeSkid[i] : wheel.Friction);
            if (skidActive && !isFront)
            {
                friction = Math.Max(friction, SkidRearFrictionPercent);
            }
            if (Math.Abs(wheel.Friction - friction) > 0.5f)
            {
                wheel.Friction = friction;
            }
        }
    }
}

void ApplyParkingBrake()
{
    bool pilotPresent = activeController != null;
    if (pilotPresent)
    {
        brakeSetWhileEmpty = false;
    }
    else if (!brakeSetWhileEmpty)
    {
        foreach (IMyShipController controller in controllers)
        {
            controller.HandBrake = true;
        }
        brakeSetWhileEmpty = true;
    }
}

bool HandBrakeOn()
{
    foreach (IMyShipController controller in controllers)
    {
        if (controller.HandBrake)
        {
            return true;
        }
    }
    return false;
}

int CountSteering()
{
    int count = 0;
    foreach (IMyMotorSuspension wheel in wheels)
    {
        if (wheel.Steering)
        {
            count++;
        }
    }
    return count;
}

void WriteStatus()
{
    StringBuilder sb = new StringBuilder();
    sb.AppendLine("RAS — Rover Assistance System");
    sb.AppendLine(string.Format("Speed: {0:0} km/h", speedKmh));
    sb.AppendLine(string.Format("Steer: {0} ({1:0}°{2})", SteerAssistEnabled ? "on": "off", currentSteerAngleDeg,
        safeTurnRadius > 0 ? string.Format(", R {0:0} m", safeTurnRadius) : ""));
    sb.AppendLine(string.Format("Mass: {0:0.0} t  CoM h {1:0.0} m  track/2 {2:0.0} m  SF {3:0.00}", sprungTonnes, comHeight, halfTrack, stabilityFactor));
    sb.AppendLine(string.Format("Park: {0}{1}", AutoParkEnabled ? "on": "off", HandBrakeOn() ? " [braked]": ""));
    sb.AppendLine(string.Format("Pilot: {0}", activeController != null ? activeController.CustomName : "none"));
    sb.AppendLine(string.Format("Wheels: {0} ({1} steering)  Seats: {2}", wheels.Count, CountSteering(), controllers.Count));
    sb.AppendLine(string.Format("Multi-axle: {0}  Names: {1}", MultiAxleSteering ? "on": "off", WheelNamingEnabled ? "on": "off"));
    sb.AppendLine(string.Format("Power: {0}  Height: {1}  Grip: {2}",
        PowerBySpeedEnabled ? string.Format("{0:0}%", currentPowerPercent) : "off",
        HeightBySpeedEnabled ? string.Format("{0:0.00} m", currentHeightM) : "off",
        AxleFrictionEnabled ? string.Format("F{0:0}/R{1:0}", FrontFrictionPercent, RearFrictionPercent) : "off"));
    sb.AppendLine(AntiSkidEnabled
        ? string.Format("Skid: slip {0:0}°  yaw {1:0}/{2:0}°/s  x{3}{4}{5}", slipAngleDeg, Math.Abs(yawRateDegPerSec),
            expectedYawRateDegPerSec + YawRateToleranceDegPerSec, skidCount, skidActive ? " ACTIVE": "", pilotTurning ? " mouse": "")
        : "Skid: off");
    string strengthRange = "off";
    if (StrengthByWeightEnabled && strengthByWeight.Count > 0)
    {
        float low = float.MaxValue;
        float high = float.MinValue;
        foreach (float value in strengthByWeight)
        {
            low = Math.Min(low, value);
            high = Math.Max(high, value);
        }
        strengthRange = string.Format("{0:0}..{1:0}%", low, high);
    }
    sb.AppendLine(string.Format("Strength: {0}  ESP: brake {1}  roll {2}", strengthRange,
        SkidBrakeEnabled ? (brakedByScript.Count > 0 ? "ON": "on") : "off",
        ActiveRollEnabled ? string.Format("{0:0.00}g +{1:0}%", Math.Abs(lateralG), rollBoostPercent) : "off"));
    sb.AppendLine("Args: steer park axle names power height grip weight skid brake roll rescan");

    string text = sb.ToString();
    Echo(text);
    Me.GetSurface(0).WriteText(text);
}
}
public static class Blocks
{
    // Returns every block of type T on the same grid as the programmable block.
    public static List<T> OnMyGrid<T>(IMyGridTerminalSystem gts, IMyProgrammableBlock me) where T : class, IMyTerminalBlock
    {
        var result = new List<T>();
        gts.GetBlocksOfType(result, b => b.CubeGrid == me.CubeGrid);
        return result;
    }
