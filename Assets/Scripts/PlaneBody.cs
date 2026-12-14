using UnityEngine;

/// <summary>
/// Тело самолёта: явно задаёт центр масс и тензор инерции в Awake.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[DisallowMultipleComponent]
public class PlaneBody : MonoBehaviour
{
    [Header("Центр масс (локальные координаты, +Z — нос)")]
    public Vector3 centerOfMass = new Vector3(0f, -0.05f, 0.35f);

    [Header("Тензор инерции (Ixx — тангаж, Iyy — рыскание, Izz — крен)")]
    public Vector3 inertiaTensor = new Vector3(1250f, 1900f, 650f);

    Rigidbody body;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.centerOfMass = centerOfMass;
        body.inertiaTensor = inertiaTensor;
        body.inertiaTensorRotation = Quaternion.identity;
    }
}
