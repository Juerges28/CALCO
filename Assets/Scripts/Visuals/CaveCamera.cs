using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

// Camara de exploracion: angulo alto fijo (se ve el suelo entre las paredes), giro por pasos con Q/E,
// tres niveles de zoom con la rueda y sacudida al recibir dano. Reconfigura la FreeLook de la escena.
public class CaveCamera : MonoBehaviour
{
    public static CaveCamera Instance { get; private set; }

    [Header("Encuadre")]
    public float pitch = 64f;
    public float orbitRadius = 40f;
    public float[] zoomSizes = { 7f, 9f, 11.5f };
    public int zoomIndex = 1;
    public float zoomSpeed = 8f;

    [Header("Giro")]
    public float yawStep = 45f;
    public float startYaw = -45f;
    public float rotateSmoothTime = 0.18f;
    public bool mouseOrbit = false;

    [Header("Seguimiento")]
    public float followDamping = 0.25f;

    [Header("Sacudida")]
    public float shakeAmount = 0.35f;
    public float shakeDecay = 3f;

    CinemachineCamera vcam;
    CinemachineOrbitalFollow orbital;
    CinemachineInputAxisController axisController;

    float targetYaw;
    float currentYaw;
    float yawVelocity;
    float shake;
    float currentOrtho;

    public float TargetOrthoSize => zoomSizes[Mathf.Clamp(zoomIndex, 0, zoomSizes.Length - 1)];

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        PlayerHealth.Damaged += OnDamaged;
    }

    void OnDisable()
    {
        PlayerHealth.Damaged -= OnDamaged;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        vcam = FindFirstObjectByType<CinemachineCamera>();
        if (vcam == null) return;

        orbital = vcam.GetComponent<CinemachineOrbitalFollow>();
        axisController = vcam.GetComponent<CinemachineInputAxisController>();

        if (Camera.main != null) Camera.main.orthographic = true;

        targetYaw = startYaw;
        currentYaw = startYaw;
        currentOrtho = TargetOrthoSize;
        vcam.Lens.OrthographicSize = currentOrtho;

        if (orbital == null) return;

        orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
        orbital.Radius = orbitRadius;

        Unity.Cinemachine.TargetTracking.TrackerSettings tracker = orbital.TrackerSettings;
        tracker.PositionDamping = new Vector3(followDamping, followDamping, followDamping);
        orbital.TrackerSettings = tracker;

        InputAxis vertical = orbital.VerticalAxis;
        vertical.Range = new Vector2(pitch, pitch);
        vertical.Center = pitch;
        vertical.Value = pitch;
        InputAxis.RecenteringSettings recentering = vertical.Recentering;
        recentering.Enabled = false;
        vertical.Recentering = recentering;
        orbital.VerticalAxis = vertical;

        ApplyYaw();
        SetMouseOrbit(mouseOrbit);
    }

    // El mouse libre desorienta con una vista de mapa; por defecto se gira con Q/E.
    void SetMouseOrbit(bool enabled)
    {
        if (axisController == null) return;

        foreach (var controller in axisController.Controllers)
        {
            controller.Enabled = enabled;
        }
    }

    void OnDamaged()
    {
        shake = 1f;
    }

    static CaveCamera current;

    // Temblores del Motor y sobrecargas.
    public static void Shake(float amount)
    {
        if (current == null) current = FindFirstObjectByType<CaveCamera>();
        if (current != null) current.shake = Mathf.Max(current.shake, amount);
    }

    void Update()
    {
        if (vcam == null || orbital == null) return;

        if (!UIManager.uiOpen) ReadInput();

        currentYaw = Mathf.SmoothDampAngle(currentYaw, targetYaw, ref yawVelocity, rotateSmoothTime);
        ApplyYaw();

        currentOrtho = Mathf.Lerp(currentOrtho, TargetOrthoSize, Time.unscaledDeltaTime * zoomSpeed);
        vcam.Lens.OrthographicSize = currentOrtho;

        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * shakeDecay);
        float t = Time.time * 30f;
        orbital.TargetOffset = new Vector3(
            (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f,
            (Mathf.PerlinNoise(t, 5.1f) - 0.5f) * 2f,
            (Mathf.PerlinNoise(t, 9.7f) - 0.5f) * 2f) * (shake * shake * shakeAmount);
    }

    void ReadInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.qKey.wasPressedThisFrame) targetYaw -= yawStep;
            if (keyboard.eKey.wasPressedThisFrame) targetYaw += yawStep;
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll > 0.1f) ChangeZoom(-1);
            else if (scroll < -0.1f) ChangeZoom(1);
        }
    }

    void ChangeZoom(int direction)
    {
        int next = Mathf.Clamp(zoomIndex + direction, 0, zoomSizes.Length - 1);
        if (next == zoomIndex) return;

        zoomIndex = next;
        if (CaveAtmosphere.Instance != null) CaveAtmosphere.Instance.RefreshPixelation();
    }

    void ApplyYaw()
    {
        InputAxis horizontal = orbital.HorizontalAxis;
        horizontal.Value = Mathf.Repeat(currentYaw + 180f, 360f) - 180f;
        orbital.HorizontalAxis = horizontal;
    }
}
