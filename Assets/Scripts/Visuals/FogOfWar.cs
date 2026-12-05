using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Niebla de guerra de la cueva:
//   - sin visitar: negro;
//   - ya visto: un recuerdo tenue (se recuerda la forma, no lo que se mueve);
//   - a la vista: Tika alumbra lo que tiene en linea de vision dentro del alcance de la linterna.
// El sonar atraviesa la niebla unos segundos. Las criaturas solo se dibujan mientras estan a la vista.
public class FogOfWar : MonoBehaviour
{
    public static FogOfWar Instance { get; private set; }

    // Unity ordena los transparentes primero por sortingOrder: la niebla va en FogOrder y lo que deba verse encima
    // (Tika, criaturas a la vista, avisos, haces) suma AboveFog a su orden.
    const int FogOrder = 500;
    const int AboveFog = 1000;

    const int Pad = 24;                 // margen alrededor del mapa (techo exterior y camara de entrada)
    const float MemoryShade = 0.72f;    // cuanto se oscurece lo recordado
    const float PingSeconds = 3.5f;

    // El modo demostracion la apaga para poder ver toda la cueva.
    public bool Suppressed { get; set; }

    int[,] map;
    int mapWidth, mapHeight, width, height;
    float[] shade;
    bool[] seen, visible, entrance;
    float[] pingUntil;
    Color32[] pixels;
    Texture2D texture;
    Material material;
    GameObject overlay;
    MeshRenderer overlayRenderer;
    Mesh mesh;
    Transform player;
    float nextVisibility;
    float nextScan;

    class Creature
    {
        public Renderer[] renderers;
        public Light[] lights;
    }

    readonly Dictionary<GameObject, Creature> creatures = new Dictionary<GameObject, Creature>();
    readonly List<GameObject> gone = new List<GameObject>();

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += OnCameraRendering;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnCameraRendering;
    }

    // Solo la camara del juego lleva niebla (la pestana Scene del editor se ve completa).
    void OnCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (overlayRenderer != null) overlayRenderer.forceRenderingOff = camera != Camera.main;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (overlay != null) Destroy(overlay);
        if (texture != null) Destroy(texture);
        if (material != null) Destroy(material);
        if (mesh != null) Destroy(mesh);
    }

    // Dibuja un sprite (o linea) por encima de la niebla: avisos, ondas de ruido y haces de referencia.
    public static void Raise(Renderer renderer)
    {
        if (renderer != null && renderer.sortingOrder < FogOrder) renderer.sortingOrder += AboveFog;
    }

    // --- Preparacion -----------------------------------------------------------------------------

    bool Ready()
    {
        WorldGenerator world = WorldGenerator.Instance;
        if (world == null || world.GetMap() == null || Camera.main == null) return false;
        if (map == world.GetMap() && width == world.width + Pad * 2) return true;

        if (overlay == null && !BuildOverlay()) return false;

        map = world.GetMap();
        mapWidth = world.width;
        mapHeight = world.height;
        width = mapWidth + Pad * 2;
        height = mapHeight + Pad * 2;

        int n = width * height;
        shade = new float[n];
        seen = new bool[n];
        visible = new bool[n];
        entrance = new bool[n];
        pingUntil = new float[n];
        pixels = new Color32[n];

        for (int i = 0; i < n; i++)
        {
            shade[i] = 1f;
            pixels[i] = new Color32(0, 0, 0, 255);
        }

        // La camara de entrada (fuera de la rejilla, junto a la boca) siempre esta iluminada.
        Vector2Int door = world.entrancePoint;
        int clear = WorldRenderer.Instance != null ? WorldRenderer.Instance.entranceClearRadius : 10;
        for (int gy = 0; gy < height; gy++)
        {
            for (int gx = 0; gx < width; gx++)
            {
                int x = gx - Pad, y = gy - Pad;
                bool outside = x < 0 || x >= mapWidth || y < 0 || y >= mapHeight;
                if (outside && Mathf.Max(Mathf.Abs(x - door.x), Mathf.Abs(y - door.y)) <= clear) entrance[gy * width + gx] = true;
            }
        }

        if (texture != null) Destroy(texture);
        texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false);

        material.SetTexture("_FogTex", texture);
        material.SetVector("_FogArea", new Vector4(-mapWidth / 2f - Pad, -mapHeight / 2f - Pad, 1f / width, 1f / height));

        // La niebla necesita saber donde esta cada pixel: se pide la textura de profundidad a la camara.
        Camera.main.GetUniversalAdditionalCameraData().requiresDepthTexture = true;
        nextVisibility = 0f;
        return true;
    }

    bool BuildOverlay()
    {
        Shader shader = Resources.Load<Shader>("Shaders/CalcoFog");
        if (shader == null || !shader.isSupported)
        {
            Debug.LogWarning("No se pudo cargar la niebla de guerra (Resources/Shaders/CalcoFog).");
            enabled = false;
            return false;
        }

        material = new Material(shader) { name = "CalcoFog" };

        mesh = new Mesh { name = "FogQuad" };
        mesh.vertices = new[] { new Vector3(0, 0), new Vector3(0, 1), new Vector3(1, 1), new Vector3(1, 0) };
        mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);

        overlay = new GameObject("FogOverlay", typeof(MeshFilter), typeof(MeshRenderer));
        overlay.GetComponent<MeshFilter>().sharedMesh = mesh;
        overlayRenderer = overlay.GetComponent<MeshRenderer>();
        overlayRenderer.sharedMaterial = material;
        overlayRenderer.sortingOrder = FogOrder;
        overlayRenderer.shadowCastingMode = ShadowCastingMode.Off;
        overlayRenderer.receiveShadows = false;
        return true;
    }

    // --- Visibilidad -----------------------------------------------------------------------------

    int Index(Vector2Int cell)
    {
        int gx = cell.x + Pad, gy = cell.y + Pad;
        if (gx < 0 || gx >= width || gy < 0 || gy >= height) return -1;
        return gy * width + gx;
    }

    bool IsFloor(int x, int y)
    {
        if (x >= 0 && x < mapWidth && y >= 0 && y < mapHeight) return map[x, y] == 0;
        int i = Index(new Vector2Int(x, y));
        return i >= 0 && entrance[i];
    }

    // Linea de Bresenham: una pared intermedia tapa la vista.
    bool Sees(Vector2Int from, int tx, int ty)
    {
        int x = from.x, y = from.y;
        int dx = Mathf.Abs(tx - x), dy = -Mathf.Abs(ty - y);
        int sx = x < tx ? 1 : -1, sy = y < ty ? 1 : -1;
        int error = dx + dy;

        while (x != tx || y != ty)
        {
            int twice = 2 * error;
            if (twice >= dy) { error += dy; x += sx; }
            if (twice <= dx) { error += dx; y += sy; }

            if ((x != tx || y != ty) && !IsFloor(x, y)) return false;
        }

        return true;
    }

    // Aplica `mark` a las celdas en linea de vision dentro del radio y a las paredes que las rodean.
    void Cast(Vector2Int origin, float radius, System.Action<int> mark)
    {
        int r = Mathf.CeilToInt(radius);

        for (int dy = -r; dy <= r; dy++)
        {
            for (int dx = -r; dx <= r; dx++)
            {
                if (dx * dx + dy * dy > radius * radius) continue;

                int x = origin.x + dx, y = origin.y + dy;
                if (!IsFloor(x, y) || !Sees(origin, x, y)) continue;

                for (int ox = -1; ox <= 1; ox++)
                {
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        int i = Index(new Vector2Int(x + ox, y + oy));
                        if (i >= 0) mark(i);
                    }
                }
            }
        }
    }

    // El sonar: lo que alcanza el pulso se ve a traves de la niebla unos segundos y queda recordado.
    public void Ping(Vector2Int origin, float radius)
    {
        if (map == null || visible == null) return;

        float until = Time.time + PingSeconds;
        Cast(origin, radius, i =>
        {
            pingUntil[i] = until;
            seen[i] = true;
        });
    }

    // Lo que el Motor rearmo vuelve a la oscuridad.
    public void Forget(List<Vector2Int> cells)
    {
        if (map == null || seen == null) return;

        foreach (Vector2Int cell in cells)
        {
            int i = Index(cell);
            if (i < 0) continue;

            seen[i] = false;
            pingUntil[i] = 0f;
        }
    }

    public bool IsVisible(Vector3 position)
    {
        if (Suppressed || map == null || WorldGenerator.Instance == null) return true;

        int i = Index(WorldGenerator.Instance.WorldToCoord(position));
        return i >= 0 && (visible[i] || entrance[i] || Time.time < pingUntil[i]);
    }

    public bool IsSeen(Vector3 position)
    {
        if (map == null || WorldGenerator.Instance == null) return true;

        int i = Index(WorldGenerator.Instance.WorldToCoord(position));
        return i >= 0 && (seen[i] || entrance[i]);
    }

    float SightRadius()
    {
        Light lantern = CaveAtmosphere.Lantern;
        return lantern == null ? 9f : Mathf.Clamp(lantern.range * 0.75f, 4f, 15f);
    }

    void UpdateVisibility()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;
            player = found.transform;

            SpriteRenderer body = player.GetComponentInChildren<SpriteRenderer>();
            if (body != null) Raise(body);
        }

        System.Array.Clear(visible, 0, visible.Length);

        Vector2Int cell = WorldGenerator.Instance.WorldToCoord(player.position);
        Cast(cell, SightRadius(), i =>
        {
            visible[i] = true;
            seen[i] = true;
        });
    }

    void LateUpdate()
    {
        if (!Ready()) return;

        if (overlay.activeSelf == Suppressed) overlay.SetActive(!Suppressed);

        if (Time.time >= nextVisibility)
        {
            nextVisibility = Time.time + 0.08f;
            UpdateVisibility();
        }

        // Transicion suave y subida a la textura solo si algo cambio.
        bool changed = false;
        float step = Time.deltaTime * 4f;

        for (int i = 0; i < shade.Length; i++)
        {
            float target = visible[i] || entrance[i] || Time.time < pingUntil[i] ? 0f : seen[i] ? MemoryShade : 1f;
            if (shade[i] == target) continue;

            shade[i] = Mathf.MoveTowards(shade[i], target, step);
            pixels[i].a = (byte)(shade[i] * 255f);
            changed = true;
        }

        if (changed)
        {
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        UpdateCreatures();
    }

    // --- Criaturas -------------------------------------------------------------------------------

    void Register(GameObject root)
    {
        if (creatures.ContainsKey(root)) return;

        creatures[root] = new Creature
        {
            renderers = root.GetComponentsInChildren<Renderer>(true),
            lights = root.GetComponentsInChildren<Light>(true)
        };

        foreach (Renderer renderer in creatures[root].renderers)
        {
            // Sombras y halos quedan bajo la niebla; el cuerpo y los avisos, por encima (solo se dibujan a la vista).
            if (!(renderer is SpriteRenderer) || renderer.name.Contains("Shadow") || renderer.name.Contains("Halo")) continue;
            Raise(renderer);
        }
    }

    void Scan()
    {
        foreach (NPCMovement beast in NPCMovement.All) Register(beast.gameObject);
        foreach (GlowCritter critter in GlowCritter.All) Register(critter.gameObject);
        foreach (Spitter spitter in Spitter.All) Register(spitter.gameObject);

        if (BatSwarm.Instance != null)
        {
            foreach (Transform bat in BatSwarm.Instance.transform) Register(bat.gameObject);
        }

        gone.Clear();
        foreach (GameObject key in creatures.Keys)
        {
            if (key == null) gone.Add(key);
        }

        foreach (GameObject key in gone) creatures.Remove(key);
    }

    void UpdateCreatures()
    {
        if (Time.time >= nextScan)
        {
            nextScan = Time.time + 0.5f;
            Scan();
        }

        foreach (KeyValuePair<GameObject, Creature> pair in creatures)
        {
            if (pair.Key == null) continue;

            foreach (Renderer renderer in pair.Value.renderers)
            {
                if (renderer != null) renderer.forceRenderingOff = !IsVisible(renderer.bounds.center);
            }

            if (pair.Value.lights.Length == 0) continue;

            bool lit = IsVisible(pair.Key.transform.position);
            foreach (Light light in pair.Value.lights)
            {
                if (light != null) light.enabled = lit;
            }
        }
    }
}
