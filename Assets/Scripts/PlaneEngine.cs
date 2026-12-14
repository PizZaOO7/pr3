using UnityEngine;

/// <summary>
/// Двигатель самолёта: тяга вдоль носа, плавный отклик на газ,
/// тяга падает с ростом скорости.
/// </summary>
[DisallowMultipleComponent]
public class PlaneEngine : MonoBehaviour
{
    [Header("Тяга")]
    [Tooltip("Максимальная тяга, Н (2–5 кН)")]
    public float maxThrust = 4200f;
    [Tooltip("Время отклика на изменение газа, с")]
    public float responseTime = 0.6f;
    [Tooltip("Скорость, при которой тяга падает до нуля, м/с")]
    public float thrustFalloffSpeed = 70f;

    [Header("Ввод")]
    [Range(0f, 1f)] public float throttleInput;

    [Header("Состояние (только чтение)")]
    [SerializeField] float thrust;

    Rigidbody body;

    public float Thrust => thrust;
    public float Throttle01 => Mathf.Clamp01(throttleInput);

    void Awake()
    {
        body = GetComponentInParent<Rigidbody>();
    }

    void FixedUpdate()
    {
        if (body == null) return;

        float target = Mathf.Clamp01(throttleInput) * maxThrust;

        // Тяга падает с ростом скорости
        float speed = body.linearVelocity.magnitude;
        target *= Mathf.Clamp01(1f - speed / thrustFalloffSpeed);

        // Плавный отклик на газ
        float rate = maxThrust / Mathf.Max(0.05f, responseTime);
        thrust = Mathf.MoveTowards(thrust, target, rate * Time.fixedDeltaTime);

        if (thrust > 0.01f)
        {
            // Прикладывается вдоль носа самолёта
            body.AddForce(transform.forward * thrust, ForceMode.Force);
        }
    }
}
