using UnityEngine;
using UnityEngine.InputSystem;

// Camara de la ciudad: una apertura cinematografica que muestra el gran salon y luego baja a seguir a Tika
// en tercera persona (perspectiva baja para que las torres impongan). Q/E giran en pasos de 45 grados y la rueda
// cambia el zoom. Mientras dura la apertura el jugador no puede moverse; cualquier tecla la salta.
public class CityCamera : MonoBehaviour
{
    // 0 durante la espera y sube a 1 mientras la camara baja hacia el jugador (la usa el HUD para las barras negras).
    public static float IntroProgress { get; private set; }
    public static bool IntroHolding { get; private set; }

    [Header("Encuadre")]
    public float fieldOfView = 43f;
    public float[] distances = { 22f, 30f, 42f };
    public int zoomIndex = 1;
    public float pitch = 32f;
    public float focusHeight = 1.6f;

    [Header("Colision")]
    public float cameraRadius = 0.5f;
    public float collisionPadding = 0.2f;
    // Si algo tapa por detras, la camara se levanta hasta tener al menos esta distancia (en vez de pegarse a Tika).
    public float comfortableDistance = 10f;

    [Header("Giro y seguimiento")]
    public float yawStep = 45f;
    public float yawSmoothTime = 0.2f;
    public float followSmoothTime = 0.15f;

    [Header("Apertura")]
    public float introHold = 4.2f;
    public float introBlend = 3.2f;
    // La barra inferior de la apertura ocupa 150 px; este encuadre deja a Tika por encima.
    public float introFieldOfView = 58f;
    public Vector3 introOffset = new Vector3(0f, 4f, -20f);
    public Vector3 introLookAt = new Vector3(0f, 2f, 0f);

    Camera cam;
    Transform player;
    PlayerMovement movement;

    float startTime;
    float blendStart;
    float targetYaw;
    float currentYaw;
    float yawVelocity;
    float distance;
    float armLength;
    float currentPitch;
    float pitchVelocity;
    Vector3 focus;
    Vector3 focusVelocity;
    Vector3 introPosition;
    Quaternion introRotation;
    bool movementReleased;

    void Start()
    {
        cam = Camera.main;
        if (cam == null) return;

        cam.orthographic = false;
        cam.fieldOfView = introFieldOfView;
        cam.nearClipPlane = 0.3f;

        startTime = Time.time;
        blendStart = introHold;
        distance = distances[Mathf.Clamp(zoomIndex, 0, distances.Length - 1)];
        currentPitch = pitch;
        IntroProgress = 0f;
        IntroHolding = true;
    }

    void OnDestroy()
    {
        IntroProgress = 1f;
        IntroHolding = false;
    }

    bool FindPlayer()
    {
        GameObject found = GameObject.FindGameObjectWithTag("Player");
        if (found == null) return false;

        player = found.transform;
        movement = found.GetComponent<PlayerMovement>();
        focus = player.position + Vector3.up * focusHeight;

        introPosition = focus + introOffset;
        introRotation = Quaternion.LookRotation(introLookAt - introPosition);

        if (movement != null) movement.enabled = false;
        return true;
    }

    void LateUpdate()
    {
        if (cam == null) return;
        if (player == null && !FindPlayer()) return;

        float t = Time.time - startTime;
        Keyboard keyboard = Keyboard.current;

        // Cualquier tecla salta la espera de la apertura.
        if (t < blendStart && t > 0.8f && keyboard != null && keyboard.anyKey.wasPressedThisFrame) blendStart = t;

        IntroHolding = t < blendStart;
        float k = IntroHolding ? 0f : Mathf.SmoothStep(0f, 1f, (t - blendStart) / introBlend);
        IntroProgress = k;

        if (!IntroHolding && !CityHud.VistaOpen) ReadInput(keyboard);

        if (movement != null && !movementReleased && k > 0.35f)
        {
            movement.enabled = true;
            movementReleased = true;
        }

        focus = Vector3.SmoothDamp(focus, player.position + Vector3.up * focusHeight, ref focusVelocity, followSmoothTime);
        currentYaw = Mathf.SmoothDampAngle(currentYaw, targetYaw, ref yawVelocity, yawSmoothTime);
        distance = Mathf.Lerp(distance, distances[Mathf.Clamp(zoomIndex, 0, distances.Length - 1)], Time.deltaTime * 6f);

        // De los angulos posibles, el mas bajo que deje la camara a una distancia comoda (o el que mas lejos llegue).
        float wanted = pitch;
        float longest = -1f;
        float enough = Mathf.Min(comfortableDistance, distance);

        for (int i = 0; i < 4; i++)
        {
            float candidate = Mathf.Lerp(pitch, 78f, i / 3f);
            float length = FreeLength(candidate);
            if (length > longest + 0.5f)
            {
                longest = length;
                wanted = candidate;
            }

            if (length >= enough) break;
        }

        currentPitch = Mathf.SmoothDamp(currentPitch, wanted, ref pitchVelocity, 0.2f);

        Quaternion followRotation = Quaternion.Euler(currentPitch, currentYaw, 0f);
        Vector3 armDirection = -(followRotation * Vector3.forward);

        // Brazo con colision: acortar hasta delante del obstaculo, incluso si esta a menos de 4 m.
        float allowed = FreeLength(currentPitch);

        // Al acercarse se corrige al instante (para no atravesar nada); al alejarse vuelve suavemente.
        armLength = allowed < armLength || armLength <= 0f ? allowed : Mathf.Lerp(armLength, allowed, Time.deltaTime * 4f);
        Vector3 followPosition = focus + armDirection * armLength;

        cam.fieldOfView = Mathf.Lerp(introFieldOfView, fieldOfView, k);
        cam.transform.SetPositionAndRotation(
            Vector3.Lerp(introPosition, followPosition, k),
            Quaternion.Slerp(introRotation, followRotation, k));
    }

    // Hasta donde puede estirarse el brazo con una inclinacion dada. Los topes invisibles (capa Ignore Raycast)
    // frenan a Tika pero no a la camara.
    float FreeLength(float armPitch)
    {
        Vector3 direction = -(Quaternion.Euler(armPitch, currentYaw, 0f) * Vector3.forward);

        if (Physics.SphereCast(focus, cameraRadius, direction, out RaycastHit hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return Mathf.Max(0f, hit.distance - collisionPadding);
        }

        return distance;
    }

    void ReadInput(Keyboard keyboard)
    {
        if (keyboard != null)
        {
            if (keyboard.qKey.wasPressedThisFrame) targetYaw -= yawStep;
            if (keyboard.eKey.wasPressedThisFrame) targetYaw += yawStep;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        float scroll = mouse.scroll.ReadValue().y;
        if (scroll > 0.1f) zoomIndex = Mathf.Max(0, zoomIndex - 1);
        else if (scroll < -0.1f) zoomIndex = Mathf.Min(distances.Length - 1, zoomIndex + 1);
    }
}
