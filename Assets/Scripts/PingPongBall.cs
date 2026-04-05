using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PingPongBall : MonoBehaviour
{
    [Header("Физические параметры")]
    [SerializeField] private float mass          = 0.0027f;
    [SerializeField] private float drag          = 0.04f;
    [SerializeField] private float angularDrag   = 0.02f;
    [SerializeField] private float bounciness    = 0.89f;

    [Header("Magnus effect")]
    [SerializeField] private float magnusFactor  = 0.00015f;
    [SerializeField] private float spinTransfer  = 0.6f;

    [Header("Отскок от стола")]
    [Tooltip("Tag объектов которые считаются столом.")]
    [SerializeField] private string tableTag     = "Table";
    [Tooltip("Коэффициент трения стола — влияет на spin при отскоке.")]
    [SerializeField] private float tableFriction = 0.25f;

    private Rigidbody _rb;
    private bool      _inFlight;
    public bool  InFlight  => _inFlight;
    public Vector3 Spin    => _rb.angularVelocity;
    public float SpinMagnitude => _rb.angularVelocity.magnitude;

    // Иницилизация
    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        SetupRigidbody();
    }

    void SetupRigidbody()
    {
        _rb.mass              = mass;
        _rb.linearDamping     = drag;
        _rb.angularDamping    = angularDrag;
        _rb.maxAngularVelocity = 400f;
        _rb.sleepThreshold    = 0.002f;
        _rb.interpolation     = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    // Физика полета
    void FixedUpdate()
    {
        if (!_inFlight) return;
        ApplyMagnusEffect();
    }

    //Magnus effect: вращающийся мяч отклоняется перпендикулярно
    void ApplyMagnusEffect()
    {
        if (_rb.linearVelocity.magnitude < 0.3f) return;

        Vector3 magnusForce = magnusFactor
            * Vector3.Cross(_rb.angularVelocity, _rb.linearVelocity);
        _rb.AddForce(magnusForce, ForceMode.Force);
    }

    // Отскок
    void OnCollisionEnter(Collision col)
    {
        if (col.gameObject.CompareTag(tableTag))
            HandleTableBounce(col);
    }

    void OnCollisionExit(Collision col)
    {
        _inFlight = true;
    }

    void HandleTableBounce(Collision col)
    {       
        _inFlight = false;

        ContactPoint contact = col.GetContact(0);
        Debug.DrawRay(contact.point, contact.normal * 0.5f, Color.red, 2f);

        Vector3 normal = contact.normal;
        if (Vector3.Dot(normal, Vector3.up) < 0)
            normal = -normal;
        Vector3 vel          = _rb.linearVelocity;
        float   verticalSpeed   = Vector3.Dot(vel, normal);        
        Vector3 verticalVel     = verticalSpeed * normal;          
        Vector3 horizontalVel   = vel - verticalVel;             
        Vector3 newVertical     = -verticalVel * bounciness;
        Vector3 newHorizontal   = horizontalVel * (1f - tableFriction * 0.3f);
        Vector3 spinContrib     = Vector3.Cross(_rb.angularVelocity, normal)
                                * spinTransfer * 0.01f;

        _rb.linearVelocity      = newVertical + newHorizontal + spinContrib;
        _rb.angularVelocity     = _rb.angularVelocity * (1f - tableFriction * 0.5f);
    }

    public void Launch(Vector3 velocity, Vector3 angularVelocity)
    {
        _rb.isKinematic     = false;
        _rb.linearVelocity  = velocity;
        _rb.angularVelocity = angularVelocity;
        _inFlight           = true;
    }
    public void ResetBall(Vector3 position)
    {
        _rb.isKinematic     = true;
        transform.position  = position;
        _rb.linearVelocity  = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _inFlight           = false;
        _rb.isKinematic     = false;
    }
}
