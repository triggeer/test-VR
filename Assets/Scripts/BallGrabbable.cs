using System.Collections;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable))]
public class BallGrabbable : MonoBehaviour
{
    [Header("Физика мяча")]
    [SerializeField] private float mass           = 0.623f;
    [SerializeField] private float drag           = 0.05f;
    [SerializeField] private float angularDrag    = 0.2f;

    [Header("Бросок")]
    [SerializeField] private float minReleaseSpeed = 0.5f;
    [Tooltip("Множитель угловой скорости кисти → спин мяча")]
    [SerializeField] private float spinFactor      = 0.4f;
    [Tooltip("Максимальная угловая скорость мяча (рад/с).")]
    [SerializeField] private float maxAngularSpeed = 20f;

    [Header("Дуга-подсказка")]
    [Tooltip("LineRenderer для предиктивной дуги. Оставьте пустым, если не нужна.")]
    [SerializeField] private LineRenderer arcRenderer;
    [SerializeField] private int   arcSteps    = 30;
    [SerializeField] private float arcStepTime = 0.05f;
    [SerializeField] private VelocityBuffer externalBuffer;

    private Rigidbody          _rb;
    private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable _grab;
    private VelocityBuffer     _velBuffer;
    private XRNode             _holdingNode = XRNode.RightHand;
    private bool               _isHeld;

    // Иницилизация
    void Awake()
    {
        _rb   = GetComponent<Rigidbody>();
        _grab = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        SetupRigidbody();
        _velBuffer = gameObject.AddComponent<VelocityBuffer>();
    }

    void OnEnable()
    {
        _grab.selectEntered.AddListener(OnGrabbed);
        _grab.selectExited.AddListener(OnReleased);
    }

    void OnDisable()
    {
        _grab.selectEntered.RemoveListener(OnGrabbed);
        _grab.selectExited.RemoveListener(OnReleased);
    }

    // XRI
    private void OnGrabbed(SelectEnterEventArgs args)
    {
        _isHeld = true;

        if (args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor interactor)
        {
            bool isLeft = interactor.name.ToLower().Contains("left");
            _holdingNode = isLeft ? XRNode.LeftHand : XRNode.RightHand;
        }

        if (arcRenderer != null)
            arcRenderer.enabled = true;
    }

    private void OnReleased(SelectExitEventArgs args)
    {
        _isHeld = false;

        if (arcRenderer != null)
            arcRenderer.enabled = false;

        ApplyThrow();
    }

    // Бросок
    private void ApplyThrow()
    {
        Vector3 releaseVel = externalBuffer.GetWeightedVelocity();

        if (releaseVel.magnitude < minReleaseSpeed)
            return;

        _rb.isKinematic = false;
        _rb.linearVelocity  = releaseVel;

        // Спин
        if (InputDevices.GetDeviceAtXRNode(_holdingNode)
                        .TryGetFeatureValue(CommonUsages.deviceAngularVelocity,
                                            out Vector3 wristAngular))
        {
            _rb.angularVelocity = Vector3.ClampMagnitude(
                wristAngular * spinFactor, maxAngularSpeed
            );
        }
    }

    // Дуга
    void Update()
    {
        if (_isHeld && arcRenderer != null)
            DrawArc(_velBuffer.GetWeightedVelocity());
    }

    private void DrawArc(Vector3 startVel)
    {
        arcRenderer.positionCount = arcSteps;
        Vector3 pos = transform.position;
        Vector3 vel = startVel;

        for (int i = 0; i < arcSteps; i++)
        {
            arcRenderer.SetPosition(i, pos);
            vel += Physics.gravity * arcStepTime;
            pos += vel * arcStepTime;

            // Конец траектории
            if (Physics.Raycast(pos, vel.normalized, vel.magnitude * arcStepTime))
            {
                arcRenderer.positionCount = i + 1;
                break;
            }
        }
    }

    //настройка Rigidbody 
    private void SetupRigidbody()
{
    _rb.mass             = mass;
    _rb.linearDamping    = drag;
    _rb.angularDamping   = angularDrag;
    _rb.maxAngularVelocity = maxAngularSpeed;
    _rb.interpolation    = RigidbodyInterpolation.Interpolate;
    _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
    _rb.sleepThreshold   = 0.001f;
}
}
