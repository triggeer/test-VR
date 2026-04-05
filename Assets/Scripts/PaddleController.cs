using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
public class PaddleController : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private PingPongBall ball;
    [SerializeField] private XRNode       controllerNode = XRNode.RightHand;

    [Header("Удар")]
    [SerializeField] private float hitPowerFactor = 2.0f;
    [Tooltip("Максимальная скорость мяча после удара (м/с).")]
    [SerializeField] private float maxBallSpeed   = 18f;
    [Tooltip("Насколько сильно вращение ракетки передаётся мячу.")]
    [SerializeField] private float spinFactor     = 25f;
    [Tooltip("Минимальная скорость ракетки для засчитывания удара (м/с).")]
    [SerializeField] private float minHitSpeed    = 0.4f;

    [Header("Velocity buffer ракетки")]
    [SerializeField] private int bufferSize = 6;

    private readonly Queue<(Vector3 pos, float time)> _velBuffer = new();
    private Vector3 _prevPos;
    private float   _hitCooldown;
    private const float HitCooldownTime = 0.1f;

    // Инициализация
    void Start()
    {
        _prevPos = transform.position;
    }

    // Буфер скорости
    void Update()
    {
        _velBuffer.Enqueue((transform.position, Time.time));
        if (_velBuffer.Count > bufferSize)
            _velBuffer.Dequeue();
        _hitCooldown -= Time.deltaTime;
        _prevPos      = transform.position;
    }

    // Удар
    void OnCollisionEnter(Collision col)
    {
        if (!col.gameObject.TryGetComponent<PingPongBall>(out var hitBall)) return;
        if (_hitCooldown > 0f) return;

        _hitCooldown = HitCooldownTime;

        Vector3 paddleVelocity = GetPaddleVelocity();
        float   hitSpeed       = paddleVelocity.magnitude;

        if (hitSpeed < minHitSpeed) return;

        Vector3 paddleNormal  = transform.forward; 
        ContactPoint contact  = col.GetContact(0);

        Vector3 hitDirection  = Vector3.Lerp(
            paddleNormal,
            paddleVelocity.normalized,
            0.7f
        ).normalized;

        float   ballSpeed     = Mathf.Min(hitSpeed * hitPowerFactor, maxBallSpeed);
        Vector3 ballVelocity  = hitDirection * ballSpeed;
        Vector3 wristSpin = GetWristAngularVelocity();
        Vector3 ballSpin  = wristSpin * spinFactor
                          + Vector3.Cross(paddleVelocity, paddleNormal) * 0.5f;
        hitBall.Launch(ballVelocity, ballSpin);
    }

    // Вычисление скорости
    Vector3 GetPaddleVelocity()
    {
        if (_velBuffer.Count < 2) return Vector3.zero;

        var frames      = new List<(Vector3 pos, float time)>(_velBuffer);
        Vector3 weighted = Vector3.zero;
        float   totalW   = 0f;

        for (int i = 1; i < frames.Count; i++)
        {
            float dt = frames[i].time - frames[i - 1].time;
            if (dt <= 0f) continue;

            Vector3 vel    = (frames[i].pos - frames[i - 1].pos) / dt;
            float   weight = (float)(i * i);
            weighted      += vel * weight;
            totalW        += weight;
        }

        return totalW > 0f ? weighted / totalW : Vector3.zero;
    }

    Vector3 GetWristAngularVelocity()
    {
        var device = InputDevices.GetDeviceAtXRNode(controllerNode);
        device.TryGetFeatureValue(CommonUsages.deviceAngularVelocity, out Vector3 angular);
        return angular;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(transform.position, transform.forward * 0.15f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, -transform.forward * 0.15f);
    }
}
