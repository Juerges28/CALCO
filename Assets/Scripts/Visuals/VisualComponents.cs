using UnityEngine;

// Orienta un sprite con la rotacion de la camara (con camara ortografica es lo correcto, no mirar a su posicion).
public class Billboard : MonoBehaviour
{
    Transform cam;

    void LateUpdate()
    {
        if (cam == null)
        {
            if (Camera.main == null) return;
            cam = Camera.main.transform;
        }

        transform.rotation = cam.rotation;
    }
}

// Llama de antorcha: anima los frames del sprite y hace titilar la luz.
public class TorchFlicker : MonoBehaviour
{
    public Light torchLight;
    public SpriteRenderer flame;
    public SpriteRenderer halo;
    public Sprite[] frames;
    public float baseIntensity = 3f;
    public float haloAlpha = 0.35f;
    public float frameTime = 0.12f;

    float seed;
    float timer;
    int frame;

    void Awake()
    {
        seed = Random.value * 100f;
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= frameTime && frames != null && frames.Length > 0 && flame != null)
        {
            timer = 0f;
            frame = (frame + 1) % frames.Length;
            flame.sprite = frames[frame];
        }

        float n = Mathf.PerlinNoise(Time.time * 7f, seed);
        float k = 0.8f + n * 0.4f;

        if (torchLight != null) torchLight.intensity = baseIntensity * k;

        if (halo != null)
        {
            Color c = halo.color;
            c.a = haloAlpha * k;
            halo.color = c;
        }
    }
}

// Pulso lento de brillo para la zona de extraccion.
public class PulseGlow : MonoBehaviour
{
    public Light pulseLight;
    public SpriteRenderer glow;
    public float speed = 1.6f;
    public float baseIntensity = 4f;
    public float baseAlpha = 0.45f;
    public float scaleAmount = 0.08f;

    Vector3 baseScale;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    void Update()
    {
        float s = 0.5f + 0.5f * Mathf.Sin(Time.time * speed);

        if (pulseLight != null) pulseLight.intensity = baseIntensity * (0.75f + 0.5f * s);

        if (glow != null)
        {
            Color c = glow.color;
            c.a = baseAlpha * (0.6f + 0.4f * s);
            glow.color = c;
        }

        transform.localScale = baseScale * (1f + scaleAmount * s);
    }
}

public class RuneSpin : MonoBehaviour
{
    public float degreesPerSecond = 12f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World);
    }
}

// Ilumina un sprite a mano segun la linterna del jugador (los sprites son unlit, las luces de URP no les afectan).
// Fuera del alcance de la linterna o tras una pared el sprite se pierde en la oscuridad.
public class LightReceiver : MonoBehaviour
{
    public bool isPlayer;
    public float minBrightness = 0.18f;
    public float fadeSpeed = 10f;
    public Color shadowTint = new Color(0.11f, 0.09f, 0.17f, 1f);
    public Color litTint = new Color(1f, 0.94f, 0.84f, 1f);

    SpriteRenderer sprite;
    float brightness = 1f;
    float nextLineOfSight;
    bool blocked;

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        Light lantern = CaveAtmosphere.Lantern;
        if (sprite == null || lantern == null) return;

        Vector3 center = sprite.bounds.center;
        Vector3 source = lantern.transform.position;

        if (Time.time >= nextLineOfSight)
        {
            nextLineOfSight = Time.time + 0.1f;
            blocked = !isPlayer && IsBlocked(source, center);
        }

        float target = 0f;

        if (!blocked)
        {
            float t = Mathf.Clamp01(1f - Vector3.Distance(center, source) / Mathf.Max(0.01f, lantern.range));
            target = Mathf.Pow(t, 1.5f);
        }

        target = Mathf.Max(target, isPlayer ? Mathf.Max(minBrightness, 0.55f) : minBrightness);
        brightness = Mathf.MoveTowards(brightness, target, fadeSpeed * Time.deltaTime);

        Color c = Color.Lerp(shadowTint, litTint, brightness);
        c.a = sprite.color.a;
        sprite.color = c;
    }

    static bool IsBlocked(Vector3 from, Vector3 to)
    {
        if (WorldRenderer.Instance == null || WorldRenderer.Instance.wallsMeshCollider == null) return false;

        Vector3 delta = to - from;
        return WorldRenderer.Instance.wallsMeshCollider.Raycast(new Ray(from, delta.normalized), out _, delta.magnitude);
    }
}
