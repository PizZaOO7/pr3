using UnityEngine;

/// <summary>
/// Аэродинамическая поверхность (крыло, горизонтальный стабилизатор, киль).
/// Силы считаются по скорости точки поверхности и прикладываются в её центре
/// через AddForceAtPosition в FixedUpdate. Руль меняет угол атаки поверхности
/// (а не прикладывает момент напрямую).
/// </summary>
[DisallowMultipleComponent]
public class AeroSurface : MonoBehaviour
{
    public enum SurfaceType
    {
        Wing,               // крыло (левое/правое)
        HorizontalStabilizer, // горизонтальный стабилизатор (руль высоты)
        VerticalFin         // киль (руль направления)
    }

    [Header("Тип поверхности")]
    public SurfaceType type = SurfaceType.Wing;

    [Header("Геометрия и профиль")]
    [Tooltip("Площадь поверхности, м^2")]
    public float area = 5.6f;
    [Tooltip("Наклон кривой C_L, 1/рад")]
    public float clSlope = 4.0f;
    [Tooltip("Угол нулевой подъёмной силы, град (у крыла отрицательный, у стабилизатора 0)")]
    public float zeroLiftAngle = -2f;
    [Tooltip("Базовый коэффициент сопротивления профиля")]
    public float cd0 = 0.012f;
    [Tooltip("Индукцированное сопротивление: CD += k * alpha^2")]
    public float inducedK = 0.07f;
    [Tooltip("Угол срыва от угла нулевой подъёмной силы, град")]
    public float stallAngle = 15f;
    [Tooltip("Дополнительное сопротивление на срыве")]
    public float stallDragBoost = 1.2f;

    [Header("Управление (отклонение руля, град)")]
    [Range(-1f, 1f)] public float controlInput;
    [Tooltip("Максимальное отклонение руля, град")]
    public float maxDeflection = 12f;
    [Tooltip("Инвертировать знак управления (для стабилизатора/киля)")]
    public bool invertControl;

    [Header("Текущее состояние (только чтение)")]
    [SerializeField] float alphaDeg;
    [SerializeField] float cl;
    [SerializeField] float cd;
    [SerializeField] bool stalled;

    Rigidbody body;
    Vector3 forceWorld;

    public float AlphaDeg => alphaDeg;
    public float Cl => cl;
    public float Cd => cd;
    public bool Stalled => stalled;
    public Vector3 LastForce => forceWorld;

    void Awake()
    {
        body = GetComponentInParent<Rigidbody>();
    }

    void FixedUpdate()
    {
        if (body == null) return;

        // Скорость воздуха относительно точки поверхности (без ветра = -скорость точки)
        Vector3 pointVelocity = body.GetPointVelocity(transform.position);
        Vector3 airVelocity = -pointVelocity;
        float speed = airVelocity.magnitude;
        forceWorld = Vector3.zero;

        if (speed < 0.5f)
        {
            alphaDeg = 0f;
            cl = 0f;
            cd = 0f;
            stalled = false;
            return;
        }

        // Угол атаки в локальной системе поверхности: Z — хорда (вперёд), Y — нормаль
        Vector3 airLocal = transform.InverseTransformDirection(airVelocity);
        // Направление движения поверхности сквозь воздух: +Z при обычном полёте
        // alpha = atan2(-v_y, v_z) для скорости точки; airLocal = -v → atan2(airLocal.y, -airLocal.z)
        float alphaRaw = Mathf.Atan2(airLocal.y, -airLocal.z) * Mathf.Rad2Deg;

        float sign = invertControl ? -1f : 1f;
        float deflection = controlInput * maxDeflection * sign;
        float alphaEff = alphaRaw + deflection;

        // Кривая C_L: линейный участок + реалистичный срыв после stallAngle
        float delta = alphaEff - zeroLiftAngle;
        float deltaRad = delta * Mathf.Deg2Rad;
        float clLinear = clSlope * deltaRad;

        float absDelta = Mathf.Abs(delta);
        stalled = absDelta > stallAngle;
        float clValue = clLinear;
        float cdValue = cd0 + inducedK * deltaRad * deltaRad;

        if (stalled)
        {
            // После ~15° от угла нулевой подъёмной силы C_L падает, а сопротивление растёт
            float over = absDelta - stallAngle;
            float fall = Mathf.Clamp01(1f - over / 25f);
            clValue = Mathf.Sign(clLinear) * Mathf.Abs(clLinear) * fall;
            cdValue += stallDragBoost * over * Mathf.Deg2Rad;
        }

        alphaDeg = alphaEff;
        cl = clValue;
        cd = cdValue;

        Vector3 flowDir = airVelocity / speed; // откуда дует воздух = направление сопротивления

        // Подъёмная сила перпендикулярна потоку — в плоскости нормали поверхности
        Vector3 liftDir = Vector3.ProjectOnPlane(transform.up, flowDir);
        if (liftDir.sqrMagnitude < 1e-6f)
        {
            // Поток вдоль нормали — подъёмной силы нет, остаётся только сопротивление
            forceWorld = flowDir * (0.5f * 1.225f * speed * speed * area * cdValue);
            body.AddForceAtPosition(forceWorld, transform.position, ForceMode.Force);
            return;
        }
        liftDir.Normalize();

        float q = 0.5f * 1.225f * speed * speed; // динамическое давление, rho = 1.225
        float lift = q * area * clValue;
        float drag = q * area * cdValue;

        forceWorld = liftDir * lift + flowDir * drag;
        body.AddForceAtPosition(forceWorld, transform.position, ForceMode.Force);
    }
}
