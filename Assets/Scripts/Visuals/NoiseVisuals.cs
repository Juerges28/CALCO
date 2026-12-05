using System.Collections.Generic;
using UnityEngine;

public enum NoiseKind
{
    Impact,
    Step
}

// Hace visible el ruido: una onda en el suelo con el alcance real (el mismo radio con el que se alerta a los enemigos),
// polvo en los impactos, la burbuja de "?" sobre los enemigos que investigan y la previsualizacion del lanzamiento.
public static class NoiseVisuals
{
    public static bool showFootsteps = true;

    // Las ondas son orientativas: el alcance real de alerta es mayor. Se dibujan a una fraccion de ese radio
    // y con un tope, para que no llenen la pantalla (el alcance real no cambia).
    public static float impactVisualScale = 0.55f;
    public static float stepVisualScale = 0.3f;
    public static float maxVisualRadius = 5f;

    public static float VisualRadius(float realRadius, NoiseKind kind)
    {
        float scale = kind == NoiseKind.Step ? stepVisualScale : impactVisualScale;
        return Mathf.Min(realRadius * scale, maxVisualRadius);
    }

    // Un aro de 64 px mide 4 m de diametro (31 px de radio).
    const float RingDiameter = 3.9f;

    public static void Wave(Vector3 position, float radius, NoiseKind kind)
    {
        if (kind == NoiseKind.Step && !showFootsteps) return;

        GameObject go = new GameObject("NoiseWave");
        go.transform.position = new Vector3(position.x, 0.06f, position.z);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelSprites.Ring();
        sr.sortingOrder = 5;
        // El ruido se "oye": su onda se ve aunque caiga en la oscuridad.
        FogOfWar.Raise(sr);

        WaveFx fx = go.AddComponent<WaveFx>();
        fx.finalScale = VisualRadius(radius, kind) * 2f / RingDiameter;

        if (kind == NoiseKind.Impact)
        {
            fx.duration = 0.75f;
            fx.startAlpha = 0.95f;
            fx.color = new Color(1f, 0.88f, 0.55f);
        }
        else
        {
            fx.duration = 0.4f;
            fx.startAlpha = 0.14f;
            fx.color = new Color(0.7f, 0.8f, 1f);
        }
    }

    public static void Puff(Vector3 position)
    {
        GameObject go = new GameObject("DustPuff");
        go.transform.position = position;
        go.AddComponent<PuffFx>();
    }
}

public class WaveFx : MonoBehaviour
{
    public float finalScale = 1f;
    public float duration = 0.7f;
    public float startAlpha = 1f;
    public Color color = Color.white;

    SpriteRenderer sprite;
    float elapsed;

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);

        // Sale rapido y se frena al llegar al alcance maximo.
        float eased = 1f - (1f - t) * (1f - t);
        transform.localScale = Vector3.one * Mathf.Lerp(0.15f, finalScale, eased);

        Color c = color;
        c.a = startAlpha * Mathf.Pow(1f - t, 1.5f);
        sprite.color = c;

        if (t >= 1f) Destroy(gameObject);
    }
}

public class PuffFx : MonoBehaviour
{
    class Particle
    {
        public Transform transform;
        public SpriteRenderer sprite;
        public Vector3 velocity;
    }

    const float Life = 0.55f;

    readonly List<Particle> particles = new List<Particle>();
    float elapsed;
    Transform cam;

    void Awake()
    {
        for (int i = 0; i < 8; i++)
        {
            GameObject go = new GameObject("Dust");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * Random.Range(0.18f, 0.32f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelSprites.Pixel();
            sr.color = new Color(0.62f, 0.56f, 0.5f, 1f);
            sr.sortingOrder = 6;

            Vector2 dir = Random.insideUnitCircle.normalized;
            particles.Add(new Particle
            {
                transform = go.transform,
                sprite = sr,
                velocity = new Vector3(dir.x, Random.Range(1.2f, 2.6f), dir.y) * Random.Range(1f, 2.2f)
            });
        }
    }

    void Update()
    {
        if (cam == null && Camera.main != null) cam = Camera.main.transform;

        elapsed += Time.deltaTime;
        float t = elapsed / Life;

        foreach (Particle p in particles)
        {
            p.velocity += Vector3.down * 7f * Time.deltaTime;
            p.transform.position += p.velocity * Time.deltaTime;
            if (cam != null) p.transform.rotation = cam.rotation;

            Color c = p.sprite.color;
            c.a = Mathf.Clamp01(1f - t);
            p.sprite.color = c;
        }

        if (t >= 1f) Destroy(gameObject);
    }
}

// Burbuja sobre la cabeza del enemigo mientras investiga: "?" si oyo un ruido, "!" si te detecto a ti.
// Se anade sola a cada NPCMovement.
public class EnemyAlertIndicator : MonoBehaviour
{
    public float height = 3.4f;

    NPCMovement npc;
    SpriteRenderer icon;
    float shownAt;
    bool wasInvestigating;

    void Awake()
    {
        npc = GetComponent<NPCMovement>();

        GameObject go = new GameObject("AlertIcon");
        go.transform.SetParent(transform, false);
        go.AddComponent<Billboard>();

        icon = go.AddComponent<SpriteRenderer>();
        icon.sortingOrder = 20;
        icon.enabled = false;
    }

    void LateUpdate()
    {
        if (npc == null) return;

        bool investigating = npc.state == NPCMovement.State.Investigate || npc.state == NPCMovement.State.Chase || npc.state == NPCMovement.State.Search;

        if (investigating && !wasInvestigating) shownAt = Time.time;
        wasInvestigating = investigating;

        icon.enabled = investigating;
        if (!investigating) return;

        icon.sprite = npc.AlertedByPlayer ? PixelSprites.Exclaim() : PixelSprites.Question();

        // Pequeno rebote al aparecer y vaiven mientras dura.
        float age = Time.time - shownAt;
        float pop = age < 0.25f ? Mathf.Sin(age / 0.25f * Mathf.PI * 0.5f) * 1.25f : 1f;
        icon.transform.localScale = Vector3.one * 2.4f * pop;
        icon.transform.localPosition = new Vector3(0f, height + Mathf.Sin(Time.time * 6f) * 0.12f, 0f);
    }
}

// Previsualizacion de la roca mientras se carga el lanzamiento: linea punteada, marca de aterrizaje
// y el aro del ruido que hara al caer (el alcance real con el que despertara enemigos).
public class ThrowPreview : MonoBehaviour
{
    static ThrowPreview instance;
    static Material lineMaterial;

    SpriteRenderer reticle;
    SpriteRenderer ring;

    static ThrowPreview Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("Throw Preview");
                instance = go.AddComponent<ThrowPreview>();
                instance.Build();
            }

            return instance;
        }
    }

    void Build()
    {
        reticle = NewFlatSprite("Reticle", PixelSprites.Reticle(), new Color(1f, 0.82f, 0.4f, 0.95f));
        ring = NewFlatSprite("NoiseRange", PixelSprites.Ring(), new Color(1f, 0.82f, 0.4f, 0.55f));
        Hide();
    }

    SpriteRenderer NewFlatSprite(string name, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 4;
        FogOfWar.Raise(sr);
        return sr;
    }

    public static void Show(Vector3 landing, float noiseRadius)
    {
        ThrowPreview p = Instance;
        Vector3 ground = new Vector3(landing.x, 0.07f, landing.z);

        p.reticle.gameObject.SetActive(true);
        p.ring.gameObject.SetActive(true);

        p.reticle.transform.position = ground;
        p.ring.transform.position = ground + Vector3.down * 0.01f;
        p.ring.transform.localScale = Vector3.one * (NoiseVisuals.VisualRadius(noiseRadius, NoiseKind.Impact) * 2f / 3.9f);
        p.ring.transform.Rotate(0f, 0f, 20f * Time.deltaTime, Space.Self);
    }

    public static void Hide()
    {
        if (instance == null) return;

        instance.reticle.gameObject.SetActive(false);
        instance.ring.gameObject.SetActive(false);
    }

    // Linea de puntos ambar que se desvanece hacia el final.
    public static void StyleLine(LineRenderer line)
    {
        if (line == null) return;

        if (lineMaterial == null)
        {
            Texture2D dots = new Texture2D(4, 1, TextureFormat.RGBA32, false);
            dots.filterMode = FilterMode.Point;
            dots.wrapMode = TextureWrapMode.Repeat;
            dots.SetPixels32(new[]
            {
                new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 0), new Color32(255, 255, 255, 0)
            });
            dots.Apply(false);

            Shader shader = Shader.Find("Sprites/Default");
            lineMaterial = new Material(shader);
            lineMaterial.mainTexture = dots;
            lineMaterial.mainTextureScale = new Vector2(2f, 1f);
        }

        line.sharedMaterial = lineMaterial;
        FogOfWar.Raise(line);
        line.textureMode = LineTextureMode.Tile;
        line.alignment = LineAlignment.View;
        line.widthMultiplier = 0.16f;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.82f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.82f, 0.4f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.35f, 1f) });
        line.colorGradient = gradient;
    }
}
