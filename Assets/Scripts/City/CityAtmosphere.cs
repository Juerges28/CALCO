using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Cielo, luz y post-proceso de Aurea al crepusculo: horizonte coral, planeta anillado, estrellas, bruma violeta,
// luz de luna fria y render pixelado (como en la cueva, para que ambas escenas compartan estetica).
public class CityAtmosphere : MonoBehaviour
{
    [Header("Pixelado")]
    public bool pixelate = true;
    public int verticalPixels = 432;

    [Header("Luz")]
    public Color moonlight = new Color(0.62f, 0.68f, 1f);
    public float moonlightIntensity = 1.15f;
    public Color ambientSky = new Color(0.30f, 0.33f, 0.58f);
    public Color ambientEquator = new Color(0.24f, 0.21f, 0.38f);
    public Color ambientGround = new Color(0.10f, 0.08f, 0.16f);
    public float shadowDistance = 110f;

    [Header("Bruma")]
    public Color fogColor = new Color(0.36f, 0.26f, 0.44f);
    public float fogDensity = 0.0034f;

    UniversalRenderPipelineAsset urp;
    float originalScale;
    int originalMsaa;
    float originalShadowDistance;
    UpscalingFilterSelection originalFilter;
    bool captured;
    int lastScreenHeight;

    VolumeProfile profile;
    Transform skyRoot;

    static Color Hex(string h) { return CavePalette.Hex(h); }

    void Start()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("7a4a6e");
            cam.farClipPlane = 2000f;
        }

        ApplyRenderSettings();
        BuildLight();
        BuildVolume();
        BuildSky();
        ApplyPipeline();
    }

    void OnDestroy()
    {
        RestorePipeline();
        if (profile != null) Destroy(profile);
    }

    void ApplyRenderSettings()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ambientSky;
        RenderSettings.ambientEquatorColor = ambientEquator;
        RenderSettings.ambientGroundColor = ambientGround;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;
    }

    void BuildLight()
    {
        GameObject go = new GameObject("Moonlight");
        go.transform.SetParent(transform, false);
        go.transform.rotation = Quaternion.Euler(36f, 24f, 0f);

        Light light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = moonlight;
        light.intensity = moonlightIntensity;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.85f;
        RenderSettings.sun = light;
    }

    void BuildVolume()
    {
        GameObject go = new GameObject("City Volume");
        go.transform.SetParent(transform, false);

        Volume volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;

        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile = profile;

        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.3f);
        vignette.smoothness.Override(0.6f);

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(0.9f);
        bloom.scatter.Override(0.7f);
        bloom.tint.Override(new Color(1f, 0.92f, 0.85f));

        ColorAdjustments adjust = profile.Add<ColorAdjustments>(true);
        adjust.contrast.Override(8f);
        adjust.saturation.Override(10f);

        MotionBlur motionBlur = profile.Add<MotionBlur>(true);
        motionBlur.intensity.Override(0f);

        FilmGrain grain = profile.Add<FilmGrain>(true);
        grain.intensity.Override(0f);
    }

    // --- Cielo -------------------------------------------------------------------------------------

    static Material SpriteMaterial(int queue)
    {
        Material m = new Material(Shader.Find("Sprites/Default"));
        m.renderQueue = queue;
        return m;
    }

    static Color SkyColor(Vector3 dir)
    {
        Color glow = Hex("e58a6e");
        Color low = Hex("7a4a6e");
        Color mid = Hex("3a2f6b");
        Color high = Hex("141a40");
        Color zenith = Hex("070a1f");
        Color below = Hex("2a2140");

        float e = dir.y;
        Color c;

        if (e < 0f) c = Color.Lerp(low, below, Mathf.Clamp01(-e * 3f));
        else if (e < 0.06f) c = Color.Lerp(glow, low, e / 0.06f);
        else if (e < 0.25f) c = Color.Lerp(low, mid, (e - 0.06f) / 0.19f);
        else if (e < 0.6f) c = Color.Lerp(mid, high, (e - 0.25f) / 0.35f);
        else c = Color.Lerp(high, zenith, Mathf.Clamp01((e - 0.6f) / 0.4f));

        // El resplandor se concentra detras del gran salon (norte).
        float north = Mathf.Pow(Mathf.Clamp01(dir.z * 0.5f + 0.5f), 3f) * Mathf.Exp(-Mathf.Max(0f, e) * 5f);
        c = Color.Lerp(c, glow, north * 0.55f);
        c.a = 1f;
        return c;
    }

    void BuildSky()
    {
        GameObject root = new GameObject("Sky");
        root.transform.SetParent(transform, false);
        skyRoot = root.transform;
        root.AddComponent<FollowCamera>();

        BuildDome(root.transform);
        BuildStars(root.transform);

        // Planeta anillado y luna sobre el gran salon.
        PlaceSkySprite(root.transform, "Planet", CityTextures.Planet(), new Vector3(0.32f, 0.36f, 0.88f), 0.85f, 1002, Color.white);
        PlaceSkySprite(root.transform, "Moon", CityTextures.Moon(), new Vector3(-0.58f, 0.3f, 0.76f), 1.5f, 1003, new Color(1f, 1f, 1f, 0.95f));

        // Nubes bajas teñidas por el resplandor, a la deriva muy lenta.
        GameObject clouds = new GameObject("Clouds");
        clouds.transform.SetParent(root.transform, false);
        clouds.AddComponent<SlowSpin>().degreesPerSecond = 0.35f;

        for (int i = 0; i < 9; i++)
        {
            float az = (i / 9f) * Mathf.PI * 2f + 0.3f;
            float el = Random.Range(0.07f, 0.2f);
            Vector3 dir = new Vector3(Mathf.Cos(az), el, Mathf.Sin(az)).normalized;
            Color tint = Color.Lerp(Hex("f0a58e"), Hex("a98fd0"), el * 4f);
            tint.a = 0.5f;
            PlaceSkySprite(clouds.transform, "Cloud", CityTextures.Clouds(), dir, Random.Range(2.2f, 3.6f), 1004, tint);
        }

        BuildMountains(root.transform);
    }

    void BuildDome(Transform parent)
    {
        const int rings = 24, sides = 48;
        MeshBuilder b = new MeshBuilder();
        int[,] grid = new int[rings + 1, sides + 1];

        for (int r = 0; r <= rings; r++)
        {
            float phi = Mathf.Lerp(-0.45f, 1f, r / (float)rings) * Mathf.PI * 0.5f;

            for (int s = 0; s <= sides; s++)
            {
                float theta = s / (float)sides * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(phi) * Mathf.Cos(theta), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Sin(theta));
                grid[r, s] = b.Vertex(dir * 800f, -dir, Vector2.zero, SkyColor(dir));
            }
        }

        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                b.Triangle(grid[r, s], grid[r + 1, s], grid[r + 1, s + 1], Vector3.zero);
                b.Triangle(grid[r, s], grid[r + 1, s + 1], grid[r, s + 1], Vector3.zero);
            }
        }

        MakeMeshObject("SkyDome", parent, b.ToMesh("SkyDome", true), 1000);
    }

    void BuildStars(Transform parent)
    {
        MeshBuilder b = new MeshBuilder();

        for (int i = 0; i < 650; i++)
        {
            float az = Random.value * Mathf.PI * 2f;
            float el = Mathf.Asin(Mathf.Lerp(0.1f, 1f, Mathf.Pow(Random.value, 0.8f)));
            Vector3 dir = new Vector3(Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(az));

            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 up = Vector3.Cross(dir, right).normalized;
            float size = Random.Range(1.1f, 2.6f);
            float alpha = Random.Range(0.35f, 1f);
            Color tint = Random.value < 0.2f ? new Color(1f, 0.9f, 0.7f, alpha) : new Color(0.85f, 0.92f, 1f, alpha);

            Vector3 center = dir * 770f;
            int a = b.Vertex(center - right * size - up * size, -dir, Vector2.zero, tint);
            int c = b.Vertex(center - right * size + up * size, -dir, Vector2.zero, tint);
            int d = b.Vertex(center + right * size + up * size, -dir, Vector2.zero, tint);
            int e = b.Vertex(center + right * size - up * size, -dir, Vector2.zero, tint);
            b.Triangle(a, c, d, Vector3.zero);
            b.Triangle(a, d, e, Vector3.zero);
        }

        MakeMeshObject("Stars", parent, b.ToMesh("Stars", true), 1001);
    }

    void PlaceSkySprite(Transform parent, string name, Sprite sprite, Vector3 direction, float scale, int queue, Color color)
    {
        Vector3 dir = direction.normalized;

        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = dir * 740f;
        go.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sharedMaterial = SpriteMaterial(queue);
    }

    // Dos cadenas de montanas lejanas (siluetas) que cierran el horizonte.
    void BuildMountains(Transform parent)
    {
        BuildRidge(parent, "FarMountains", 560f, 70f, 55f, Hex("3d2f66"), Hex("6a4a7e"), 1005, 11f);
        BuildRidge(parent, "NearMountains", 470f, 50f, 40f, Hex("20193d"), Hex("3c2c5c"), 1006, 37f);
    }

    void BuildRidge(Transform parent, string name, float radius, float baseHeight, float amplitude, Color bottom, Color top, int queue, float seed)
    {
        const int segments = 220;
        MeshBuilder b = new MeshBuilder();
        int prevLow = -1, prevHigh = -1, firstLow = -1, firstHigh = -1;

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float angle = t * Mathf.PI * 2f;

            // Dos octavas de ruido que cierran en circulo (se evalua sobre el seno/coseno del angulo).
            float n1 = Mathf.PerlinNoise(seed + Mathf.Cos(angle) * 2.2f, seed + Mathf.Sin(angle) * 2.2f);
            float n2 = Mathf.PerlinNoise(seed + 50f + Mathf.Cos(angle) * 7f, seed + 50f + Mathf.Sin(angle) * 7f);
            float height = baseHeight + (n1 * 0.7f + n2 * 0.3f) * amplitude;

            Vector3 p = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            int low = b.Vertex(p + Vector3.down * 80f, Vector3.up, Vector2.zero, bottom);
            int high = b.Vertex(p + Vector3.up * height, Vector3.up, Vector2.zero, top);

            if (i == 0)
            {
                firstLow = low;
                firstHigh = high;
            }
            else
            {
                b.Triangle(prevLow, prevHigh, high, Vector3.zero);
                b.Triangle(prevLow, high, low, Vector3.zero);
            }

            prevLow = low;
            prevHigh = high;
        }

        MakeMeshObject(name, parent, b.ToMesh(name, true), queue);
    }

    static void MakeMeshObject(string name, Transform parent, Mesh mesh, int queue)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;

        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = SpriteMaterial(queue);
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    // --- Pipeline ----------------------------------------------------------------------------------

    void ApplyPipeline()
    {
        urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null) return;

        if (!captured)
        {
            captured = true;
            originalScale = urp.renderScale;
            originalMsaa = urp.msaaSampleCount;
            originalFilter = urp.upscalingFilter;
            originalShadowDistance = urp.shadowDistance;
        }

        urp.shadowDistance = shadowDistance;

        if (!pixelate) return;

        urp.renderScale = Mathf.Clamp(verticalPixels / (float)Mathf.Max(1, Screen.height), 0.2f, 1f);
        urp.upscalingFilter = UpscalingFilterSelection.Point;
        urp.msaaSampleCount = 1;
        lastScreenHeight = Screen.height;
    }

    void RestorePipeline()
    {
        if (urp == null || !captured) return;

        urp.renderScale = originalScale;
        urp.upscalingFilter = originalFilter;
        urp.msaaSampleCount = originalMsaa;
        urp.shadowDistance = originalShadowDistance;
    }

    void Update()
    {
        if (pixelate && Screen.height != lastScreenHeight) ApplyPipeline();
    }
}

public class FollowCamera : MonoBehaviour
{
    void LateUpdate()
    {
        if (Camera.main != null) transform.position = Camera.main.transform.position;
    }
}

public class SlowSpin : MonoBehaviour
{
    public Vector3 axis = Vector3.up;
    public float degreesPerSecond = 6f;

    void Update()
    {
        transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}

public class Bobbing : MonoBehaviour
{
    public float amplitude = 0.5f;
    public float speed = 1.2f;

    Vector3 origin;

    void Start()
    {
        origin = transform.localPosition;
    }

    void Update()
    {
        transform.localPosition = origin + Vector3.up * (Mathf.Sin(Time.time * speed) * amplitude);
    }
}

// Motas de luz doradas que flotan alrededor de la camara: da vida al aire sin usar sistema de particulas.
public class CityMotes : MonoBehaviour
{
    public int count = 120;
    public float radius = 34f;
    public float maxHeight = 14f;
    public Color color = new Color(1f, 0.82f, 0.5f, 0.75f);

    class Mote
    {
        public Transform transform;
        public SpriteRenderer sprite;
        public Vector3 velocity;
        public float phase;
    }

    readonly List<Mote> motes = new List<Mote>();
    Transform cam;

    void Start()
    {
        for (int i = 0; i < count; i++)
        {
            GameObject go = new GameObject("Mote");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * Random.Range(0.1f, 0.22f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelSprites.Pixel();
            sr.color = color;

            Mote m = new Mote
            {
                transform = go.transform,
                sprite = sr,
                velocity = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.15f, 0.5f), Random.Range(-0.25f, 0.25f)),
                phase = Random.value * 10f
            };
            motes.Add(m);
            Respawn(m, true);
        }
    }

    void Respawn(Mote m, bool anywhere)
    {
        Vector3 center = cam != null ? cam.position : Vector3.zero;
        center.y = 0f;
        Vector2 ring = Random.insideUnitCircle * radius;
        m.transform.position = center + new Vector3(ring.x, anywhere ? Random.Range(0.3f, maxHeight) : Random.Range(0.2f, Mathf.Min(2f, maxHeight)), ring.y);
    }

    void Update()
    {
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        if (cam == null) return;

        foreach (Mote m in motes)
        {
            m.transform.position += m.velocity * Time.deltaTime;
            m.transform.rotation = cam.rotation;

            float twinkle = 0.55f + 0.45f * Mathf.Sin(Time.time * 2.2f + m.phase);
            Color c = color;
            c.a = color.a * twinkle;
            m.sprite.color = c;

            Vector3 flat = m.transform.position - cam.position;
            flat.y = 0f;
            if (m.transform.position.y > maxHeight + 2f || flat.magnitude > radius * 1.2f) Respawn(m, false);
        }
    }
}
