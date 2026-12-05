using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Ambiente de la cueva: oscuridad total salvo la linterna del jugador, post-proceso y render pixelado.
public class CaveAtmosphere : MonoBehaviour
{
    public static CaveAtmosphere Instance { get; private set; }

    // La linterna del jugador. Los sprites (unlit) la usan para calcular su propia iluminacion.
    public static Light Lantern { get; private set; }

    [Header("Pixelado")]
    public bool pixelate = true;
    public int pixelsPerUnit = PixelTextures.PixelsPerUnit;

    [Header("Linterna")]
    public Color lanternColor = new Color(1f, 0.72f, 0.4f);
    public float lanternIntensity = 7f;
    public float lanternRange = 12f;
    public float lanternHeight = 2.2f;
    public float sneakRangeFactor = 0.75f;
    public float flickerAmount = 0.12f;

    [Header("Ambiente")]
    public Color ambientColor = new Color(0.07f, 0.065f, 0.12f);
    public Color backgroundColor = new Color(0.015f, 0.012f, 0.025f);

    [Header("Post-proceso")]
    public float vignetteIntensity = 0.42f;
    public float bloomIntensity = 0.55f;

    UniversalRenderPipelineAsset urp;
    bool urpCaptured;
    float originalRenderScale;
    int originalMsaa;
    UpscalingFilterSelection originalFilter;
    int lastScreenHeight;

    VolumeProfile profile;
    Vignette vignette;

    Transform player;
    PlayerMovement playerMovement;
    float currentRange;
    float flickerSeed;
    float damagePulse;

    void Awake()
    {
        Instance = this;

        // Luz y fondo del bioma de esta expedicion.
        BiomeDef biome = RunState.CurrentBiome;
        lanternColor = biome.lantern;
        ambientColor = biome.ambient;
        backgroundColor = biome.background;

        flickerSeed = Random.value * 100f;
        lanternRange += Upgrades.LanternRangeBonus;
        currentRange = lanternRange;
    }

    void OnEnable()
    {
        PlayerHealth.Damaged += OnDamaged;
    }

    void OnDisable()
    {
        PlayerHealth.Damaged -= OnDamaged;
    }

    void Start()
    {
        ApplyRenderSettings();
        BuildVolume();
        DisableLegacyLights();
        RefreshPixelation();
    }

    void OnDestroy()
    {
        RestorePipeline();

        if (profile != null) Destroy(profile);
        if (Instance == this) Instance = null;
        Lantern = null;
    }

    void ApplyRenderSettings()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambientColor;
        RenderSettings.fog = false;

        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = backgroundColor;
        }
    }

    // La escena trae un foco hijo de la camara y una luz direccional apagada: con una camara ortografica
    // lejana no iluminan nada util y rompen la oscuridad.
    void DisableLegacyLights()
    {
        Camera cam = Camera.main;
        Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        foreach (Light light in lights)
        {
            bool underCamera = cam != null && light.transform.IsChildOf(cam.transform);
            if (underCamera || light.type == LightType.Directional) light.enabled = false;
        }
    }

    void BuildVolume()
    {
        GameObject go = new GameObject("Cave Volume");
        go.transform.SetParent(transform, false);

        Volume volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.weight = 1f;

        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile = profile;

        vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(vignetteIntensity);
        vignette.smoothness.Override(0.55f);
        vignette.color.Override(Color.black);

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1f);
        bloom.intensity.Override(bloomIntensity);
        bloom.scatter.Override(0.6f);

        ColorAdjustments adjust = profile.Add<ColorAdjustments>(true);
        adjust.contrast.Override(10f);
        adjust.saturation.Override(-6f);

        // El perfil por defecto del proyecto trae desenfoque de movimiento y grano: no pegan con pixel art.
        MotionBlur motionBlur = profile.Add<MotionBlur>(true);
        motionBlur.intensity.Override(0f);

        FilmGrain grain = profile.Add<FilmGrain>(true);
        grain.intensity.Override(0f);
    }

    public void RefreshPixelation()
    {
        urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null) return;

        if (!urpCaptured)
        {
            urpCaptured = true;
            originalRenderScale = urp.renderScale;
            originalMsaa = urp.msaaSampleCount;
            originalFilter = urp.upscalingFilter;
        }

        if (!pixelate)
        {
            RestorePipeline();
            return;
        }

        float orthoSize = CaveCamera.Instance != null ? CaveCamera.Instance.TargetOrthoSize : 9f;
        float scale = Mathf.Clamp(orthoSize * 2f * pixelsPerUnit / Mathf.Max(1, Screen.height), 0.1f, 1f);

        urp.renderScale = scale;
        urp.upscalingFilter = UpscalingFilterSelection.Point;
        urp.msaaSampleCount = 1;
        lastScreenHeight = Screen.height;
    }

    void RestorePipeline()
    {
        if (urp == null || !urpCaptured) return;

        urp.renderScale = originalRenderScale;
        urp.upscalingFilter = originalFilter;
        urp.msaaSampleCount = originalMsaa;
    }

    float danger;
    float nextDangerCheck;
    float nearestBeast = 99f;

    // Cada 0.25 s mide la distancia a la bestia mas cercana (0 = lejos, 1 = encima).
    void UpdateDanger()
    {
        if (Time.time >= nextDangerCheck)
        {
            nextDangerCheck = Time.time + 0.25f;
            nearestBeast = 99f;

            if (player != null)
            {
                foreach (NPCMovement beast in FindObjectsByType<NPCMovement>(FindObjectsSortMode.None))
                {
                    Vector3 offset = beast.transform.position - player.position;
                    offset.y = 0f;
                    nearestBeast = Mathf.Min(nearestBeast, offset.magnitude);
                }
            }
        }

        danger = Mathf.MoveTowards(danger, Mathf.InverseLerp(11f, 3f, nearestBeast), Time.deltaTime * 2.5f);
    }

    void OnDamaged()
    {
        damagePulse = 1f;
    }

    void FindPlayer()
    {
        GameObject found = GameObject.FindGameObjectWithTag("Player");
        if (found == null) return;

        player = found.transform;
        playerMovement = found.GetComponent<PlayerMovement>();

        GameObject go = new GameObject("Lantern");
        go.transform.SetParent(player, false);
        go.transform.localPosition = Vector3.up * lanternHeight;

        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = lanternColor;
        light.intensity = lanternIntensity;
        light.range = lanternRange;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.95f;

        Lantern = light;
    }

    void LateUpdate()
    {
        if (pixelate && Screen.height != lastScreenHeight) RefreshPixelation();

        if (player == null) FindPlayer();
        if (Lantern == null) return;

        float slow = Mathf.PerlinNoise(Time.time * 3f, flickerSeed);
        float fast = Mathf.PerlinNoise(Time.time * 17f, flickerSeed + 7f);
        float flicker = 1f + (slow - 0.5f) * 2f * flickerAmount + (fast - 0.5f) * 0.05f;

        bool sneaking = playerMovement != null && playerMovement.isSneaking;
        float targetRange = Mathf.Max(2f, (lanternRange + RunState.LanternRangeAdd) * RunState.LanternFactor) * (sneaking ? sneakRangeFactor : 1f);
        currentRange = Mathf.Lerp(currentRange, targetRange, Time.deltaTime * 5f);

        damagePulse = Mathf.MoveTowards(damagePulse, 0f, Time.deltaTime * 2.2f);

        Lantern.range = currentRange * (1f + (slow - 0.5f) * 0.04f);
        Lantern.intensity = lanternIntensity * flicker * (1f - 0.7f * damagePulse * Mathf.Abs(Mathf.Sin(Time.time * 40f)));

        if (vignette != null)
        {
            // Latido de peligro: cuanto mas cerca una bestia, mas pulsa la viñeta (roja).
            UpdateDanger();
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * (4f + danger * 7f));
            float dangerIntensity = 0.22f * danger * beat;
            Color tint = Color.Lerp(Color.black, new Color(0.45f, 0f, 0f), Mathf.Max(damagePulse, danger * 0.55f * beat));

            vignette.color.value = tint;
            vignette.intensity.value = vignetteIntensity + 0.25f * damagePulse + dangerIntensity;
        }
    }
}
