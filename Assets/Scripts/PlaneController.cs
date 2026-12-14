using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Читает Input System (Action Map «Plane»: Pitch, Roll, Yaw, Throttle)
/// и раздаёт сигналы остальным модулям: стабилизатору, килю, крыльям, двигателю.
/// </summary>
[DisallowMultipleComponent]
public class PlaneController : MonoBehaviour
{
    [Header("Модули (заполняются автоматически, если пусто)")]
    public PlaneEngine engine;
    public AeroSurface elevator;    // Pitch → горизонтальный стабилизатор
    public AeroSurface rudder;      // Yaw → киль
    public AeroSurface leftWing;    // Roll → разница подъёмной силы на крыльях
    public AeroSurface rightWing;

    [Header("Сигналы управления")]
    [Range(-1f, 1f)] public float pitch;
    [Range(-1f, 1f)] public float roll;
    [Range(-1f, 1f)] public float yaw;
    [Range(0f, 1f)] public float throttle;

    [Header("Газ (положение рычага)")]
    public float throttleSpeed = 0.5f; // единиц в секунду

    [Header("Подстраховка")]
    public bool disableInput; // для автотестов: сигналы задаются напрямую

    [Header("Input System")]
    [Tooltip("Asset с Action Map «Plane» (если пусто — карта создаётся в коде)")]
    public InputActionAsset actions;

    InputActionMap map;
    InputAction pitchAction, rollAction, yawAction, throttleAction;

    void Awake()
    {
        ResolveModules();
        BuildInput();
    }

    void ResolveModules()
    {
        var surfaces = GetComponentsInChildren<AeroSurface>();
        foreach (var s in surfaces)
        {
            switch (s.type)
            {
                case AeroSurface.SurfaceType.HorizontalStabilizer:
                    if (elevator == null) elevator = s;
                    break;
                case AeroSurface.SurfaceType.VerticalFin:
                    if (rudder == null) rudder = s;
                    break;
                case AeroSurface.SurfaceType.Wing:
                    if (s.transform.position.x < 0f)
                    {
                        if (leftWing == null) leftWing = s;
                    }
                    else
                    {
                        if (rightWing == null) rightWing = s;
                    }
                    break;
            }
        }
        if (engine == null) engine = GetComponentInChildren<PlaneEngine>();
    }

    void BuildInput()
    {
        // Предпочитаем .inputactions с картой Plane; иначе создаём карту в коде
        if (actions != null)
        {
            var loaded = actions.FindActionMap("Plane");
            if (loaded != null)
            {
                map = loaded;
                pitchAction = map.FindAction("Pitch");
                rollAction = map.FindAction("Roll");
                yawAction = map.FindAction("Yaw");
                throttleAction = map.FindAction("Throttle");
                if (pitchAction != null && rollAction != null && yawAction != null && throttleAction != null)
                {
                    map.Enable();
                    return;
                }
            }
        }

        map = new InputActionMap("Plane");

        pitchAction = map.AddAction("Pitch", InputActionType.Value);
        pitchAction.AddCompositeBinding("1DAxis")
            .With("negative", "<Keyboard>/s")
            .With("positive", "<Keyboard>/w");

        rollAction = map.AddAction("Roll", InputActionType.Value);
        rollAction.AddCompositeBinding("1DAxis")
            .With("negative", "<Keyboard>/a")
            .With("positive", "<Keyboard>/d");

        yawAction = map.AddAction("Yaw", InputActionType.Value);
        yawAction.AddCompositeBinding("1DAxis")
            .With("negative", "<Keyboard>/q")
            .With("positive", "<Keyboard>/e");

        throttleAction = map.AddAction("Throttle", InputActionType.Value);
        throttleAction.AddCompositeBinding("1DAxis")
            .With("negative", "<Keyboard>/leftCtrl")
            .With("positive", "<Keyboard>/leftShift");

        map.Enable();
    }

    void Update()
    {
        if (!disableInput && map != null)
        {
            pitch = pitchAction.ReadValue<float>();
            roll = rollAction.ReadValue<float>();
            yaw = yawAction.ReadValue<float>();

            // Газ как положение рычага: Shift вверх, Ctrl вниз
            float throttleAxis = throttleAction.ReadValue<float>();
            throttle = Mathf.Clamp01(throttle + throttleAxis * throttleSpeed * Time.deltaTime);
        }

        // Раздача сигналов остальным модулям
        if (engine != null) engine.throttleInput = throttle;

        if (elevator != null) elevator.controlInput = pitch;
        if (rudder != null) rudder.controlInput = yaw;

        // Roll → разница подъёмной силы на крыльях
        if (leftWing != null) leftWing.controlInput = roll;
        if (rightWing != null) rightWing.controlInput = -roll;
    }
}
