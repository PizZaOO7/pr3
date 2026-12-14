using UnityEngine;

/// <summary>
/// Телеметрия (HUD): минимум 6 параметров + индикатор срыва и положение газа.
/// Формат вывода — OnGUI.
/// </summary>
[DisallowMultipleComponent]
public class PlaneHud : MonoBehaviour
{
    [Header("Модули")]
    public Rigidbody body;
    public PlaneEngine engine;
    public AeroSurface wing; // для индикатора срыва

    [Header("Состояние (сглаженное)")]
    [SerializeField] float speedMs;
    [SerializeField] float speedKmh;
    [SerializeField] float angleOfAttack;
    [SerializeField] float thrustKn;
    [SerializeField] float verticalSpeed;
    [SerializeField] float pitchDeg, rollDeg, yawDeg;
    [SerializeField] float gLoad = 1f;

    float gSmooth = 1f;
    Vector3 lastVelocity;

    void Awake()
    {
        if (body == null) body = GetComponentInParent<Rigidbody>();
        if (engine == null) engine = GetComponentInChildren<PlaneEngine>();
        if (wing == null)
        {
            var surfaces = GetComponentsInChildren<AeroSurface>();
            foreach (var s in surfaces)
                if (s.type == AeroSurface.SurfaceType.Wing) { wing = s; break; }
        }
        lastVelocity = body != null ? body.linearVelocity : Vector3.zero;
    }

    void FixedUpdate()
    {
        if (body == null) return;

        Vector3 v = body.linearVelocity;
        speedMs = v.magnitude;
        speedKmh = speedMs * 3.6f;
        verticalSpeed = v.y;

        // Перегрузка: полная, в ровном полёте ~1 g
        float dt = Mathf.Max(Time.fixedDeltaTime, 1e-5f);
        float gRaw = (v - lastVelocity).magnitude / dt / 9.81f;
        gSmooth = Mathf.Lerp(gSmooth, gRaw, 0.15f);
        gLoad = gSmooth;
        lastVelocity = v;

        // Угол атаки самогоолёта (по фюзеляжу)
        if (speedMs > 0.5f)
        {
            Vector3 airLocal = transform.InverseTransformDirection(-v);
            angleOfAttack = Mathf.Atan2(-airLocal.y, -airLocal.z) * Mathf.Rad2Deg;
        }
        else
        {
            angleOfAttack = 0f;
        }

        Vector3 e = transform.eulerAngles;
        pitchDeg = NormalizeAngle(e.x);
        rollDeg = NormalizeAngle(e.z);
        yawDeg = e.y;

        if (engine != null) thrustKn = engine.Thrust / 1000f;
    }

    static float NormalizeAngle(float a)
    {
        if (a > 180f) a -= 360f;
        return a;
    }

    void OnGUI()
    {
        const float w = 260f;
        GUILayout.BeginArea(new Rect(12, 12, w, 320), GUI.skin.box);

        GUILayout.Label("«Кукурузник» — телеметрия");
        GUILayout.Space(4);

        GUILayout.Label(string.Format("Скорость: {0:F1} м/с  ({1:F0} км/ч)", speedMs, speedKmh));
        GUILayout.Label(string.Format("Угол атаки: {0:F1}°", angleOfAttack));
        GUILayout.Label(string.Format("Тяга: {0:F2} кН", thrustKn));
        GUILayout.Label(string.Format("Верт. скорость: {0:F1} м/с", verticalSpeed));
        GUILayout.Label(string.Format("Крен: {0:F1}°  Тангаж: {1:F1}°  Курс: {2:F0}°", rollDeg, pitchDeg, yawDeg));
        GUILayout.Label(string.Format("Перегрузка: {0:F2} g", gLoad));

        GUILayout.Space(6);
        GUILayout.Label(string.Format("Газ: {0:F0}%", (engine != null ? engine.Throttle01 : 0f) * 100f));

        bool stall = wing != null && wing.Stalled;
        var prev = GUI.color;
        GUI.color = stall ? Color.red : Color.green;
        GUILayout.Label(stall ? "СРЫВ!" : "обдув нормален");
        GUI.color = prev;

        GUILayout.EndArea();
    }
}
