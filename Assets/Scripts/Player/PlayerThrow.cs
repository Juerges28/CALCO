using UnityEngine;

public class PlayerThrow : MonoBehaviour
{
    InputSystem_Actions inputActions;
    Collider playerCollider;
    Vector3[] trajectoryBuffer;
    float charge;
    bool charging;

    public Camera actualCamera;
    public GameObject throwablePrefab;
    public LineRenderer trajectoryLine;
    public LayerMask collisionMask = ~0;

    public float minForce = 5f;
    public float maxForce = 20f;
    public float chargeTime = 1.5f;
    public float launchAngle = 45f;
    public float originHeight = 1f;

    public int trajectoryPoints = 40;
    public float trajectoryStep = 0.05f;

    void Awake()
    {
        playerCollider = GetComponent<Collider>();
        // Horizonte de 5 s: con fuerza maxima la roca vuela ~3 s y la previsualizacion debe llegar hasta donde cae.
        trajectoryPoints = Mathf.Max(trajectoryPoints, 100);
        trajectoryBuffer = new Vector3[trajectoryPoints + 1];
        // Parabola de la bobina (manda sobre el valor del prefab).
        launchAngle = Coil.LaunchAngle;
    }

    void OnEnable()
    {
        inputActions = new InputSystem_Actions();
        inputActions.Enable();
    }

    void OnDisable()
    {
        inputActions.Disable();
        charging = false;
        if (trajectoryLine != null) trajectoryLine.enabled = false;
        ThrowPreview.Hide();
    }

    void Start()
    {
        actualCamera = Camera.main;
        trajectoryLine.enabled = false;
        ThrowPreview.StyleLine(trajectoryLine);
        RockInventory.Reset();
    }

    void Update()
    {
        DetectInput();
    }

    void DetectInput()
    {
        if (inputActions.Player.Throw.WasPressedThisFrame() && RockInventory.Count > 0)
        {
            charging = true;
            charge = 0f;
            trajectoryLine.enabled = true;
        }

        if (!charging) return;

        if (inputActions.Player.Throw.WasReleasedThisFrame())
        {
            Throw();
            charging = false;
            trajectoryLine.enabled = false;
            ThrowPreview.Hide();
            return;
        }

        Charge();
        DrawTrajectory();
    }

    void Charge()
    {
        charge = Mathf.Clamp01(charge + Time.deltaTime / chargeTime);
    }

    Vector3 ThrowOrigin()
    {
        return transform.position + Vector3.up * originHeight;
    }

    Vector3 LaunchVelocity()
    {
        Vector3 facing = new Vector3(transform.forward.x, 0, transform.forward.z).normalized;
        float angle = launchAngle * Mathf.Deg2Rad;
        float force = Mathf.Lerp(minForce, maxForce, charge);

        return (facing * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * force;
    }

    void DrawTrajectory()
    {
        Vector3 origin = ThrowOrigin();
        Vector3 velocity = LaunchVelocity();

        trajectoryBuffer[0] = origin;
        int count = 1;
        float endTime = trajectoryPoints * trajectoryStep;
        Vector3 previous = origin;

        for (int i = 1; i <= trajectoryPoints; i++)
        {
            float t = i * trajectoryStep;
            Vector3 point = Coil.Position(origin, velocity, t);

            if (Coil.Cast(previous, point, collisionMask, out RaycastHit hit))
            {
                trajectoryBuffer[count] = hit.point;
                count++;
                endTime = t;
                break;
            }

            trajectoryBuffer[count] = point;
            count++;
            previous = point;
        }

        trajectoryLine.positionCount = count;
        for (int i = 0; i < count; i++)
        {
            trajectoryLine.SetPosition(i, trajectoryBuffer[i]);
        }

        // Marca de aterrizaje y alcance del ruido que provocara el impacto.
        Throwable throwable = throwablePrefab != null ? throwablePrefab.GetComponent<Throwable>() : null;
        if (throwable != null)
        {
            float impactSpeed = (velocity + Coil.Gravity * endTime).magnitude;
            ThrowPreview.Show(trajectoryBuffer[count - 1], throwable.PredictRadius(impactSpeed));
        }
    }

    void Throw()
    {
        if (throwablePrefab == null) return;
        if (!RockInventory.TryTake()) return;

        GameObject thrown = Instantiate(throwablePrefab, ThrowOrigin(), Quaternion.identity);

        Collider thrownCollider = thrown.GetComponent<Collider>();
        if (thrownCollider != null) Physics.IgnoreCollision(thrownCollider, playerCollider);

        Rigidbody rb = thrown.GetComponent<Rigidbody>();
        if (rb != null) rb.linearVelocity = LaunchVelocity();

        // La IA predice donde caera: quien este debajo puede esquivarla.
        RockThreat.Announce(ThrowOrigin(), LaunchVelocity(), collisionMask);
    }
}
