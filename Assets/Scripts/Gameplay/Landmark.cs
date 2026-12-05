using System.Collections.Generic;
using UnityEngine;

// Punto de referencia de la cueva. Pensado para entenderse sin leer:
//   1. Un haz de luz dorado lo delata desde lejos.
//   2. Un marco en el suelo senala la zona que importa.
//   3. Al llegar, el suelo de alrededor aparece en azul en el mapa (listo para calcar) y sobre el monumento
//      sale un lapiz con una barra que se llena al dibujar su entorno.
//   4. Cuando queda incluido, todo se vuelve verde y aparece un visto bueno.
public class Landmark : MonoBehaviour
{
    public static readonly List<Landmark> All = new List<Landmark>();

    public const float PayBonus = 0.15f;
    public const int MapRadius = 3;            // celdas alrededor que cuentan como "su entorno" (zona de 7x7)
    const float NeededCoverage = 0.5f;         // fraccion de ese suelo que hay que pintar
    const float DiscoverRadius = 3.4f;
    const int Pips = 5;

    public static readonly Color Gold = new Color(1f, 0.8f, 0.28f);
    public static readonly Color Done = new Color(0.4f, 1f, 0.6f);

    public int Kind { get; private set; }
    public string Title { get; private set; }
    public bool Discovered { get; private set; }
    public bool Included { get; private set; }
    public float Progress { get; private set; }   // 0..1 respecto a lo necesario
    public Vector2Int Cell { get; private set; }

    static readonly string[] Titles = { "ESTATUA", "POZO", "FÓSIL" };
    static readonly Sprite[] monuments = new Sprite[3];
    static Sprite beamSprite;
    static Sprite frameSprite;
    static Sprite checkSprite;

    SpriteRenderer beam;
    SpriteRenderer frame;
    SpriteRenderer badge;
    SpriteRenderer[] pips;
    Transform badgeRoot;
    Transform player;
    float nextCheck;

    public static Landmark Create(int kind, Vector3 position, Transform parent)
    {
        kind = kind % Titles.Length;

        GameObject go = new GameObject("Landmark " + kind);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, 0f, position.z);

        Landmark landmark = go.AddComponent<Landmark>();
        landmark.Kind = kind;
        landmark.Title = Titles[kind];
        landmark.Cell = WorldGenerator.Instance.WorldToCoord(position);
        landmark.Build();
        return landmark;
    }

    public static int DiscoveredCount
    {
        get
        {
            int n = 0;
            foreach (Landmark l in All)
            {
                if (l.Discovered) n++;
            }

            return n;
        }
    }

    // Cuantos puntos descubiertos quedaron dibujados en el mapa entregado.
    public static int CountIncluded(MapEvaluator.CellResult[,] result)
    {
        int included = 0;

        foreach (Landmark landmark in All)
        {
            if (!landmark.Discovered) continue;

            int floor = 0, painted = 0;
            for (int dx = -MapRadius; dx <= MapRadius; dx++)
            {
                for (int dy = -MapRadius; dy <= MapRadius; dy++)
                {
                    int x = landmark.Cell.x + dx;
                    int y = landmark.Cell.y + dy;
                    if (x < 0 || x >= result.GetLength(0) || y < 0 || y >= result.GetLength(1)) continue;

                    if (result[x, y] == MapEvaluator.CellResult.Correct) { floor++; painted++; }
                    else if (result[x, y] == MapEvaluator.CellResult.Missed) floor++;
                }
            }

            if (floor > 0 && painted >= floor * NeededCoverage) included++;
        }

        return included;
    }

    // Lo mismo, en vivo, sobre lo que el jugador lleva dibujado.
    float LiveProgress()
    {
        PlayerMap map = PlayerMap.Instance;
        if (map == null || map.ownMap == null) return 0f;

        int floor = 0, painted = 0;
        for (int dx = -MapRadius; dx <= MapRadius; dx++)
        {
            for (int dy = -MapRadius; dy <= MapRadius; dy++)
            {
                int x = Cell.x + dx;
                int y = Cell.y + dy;
                if (x < 0 || x >= map.width || y < 0 || y >= map.height || !map.IsTrueFloor(x, y)) continue;

                floor++;
                if (map.ownMap[x, y] == PlayerMap.Celdas.Piso) painted++;
            }
        }

        return floor == 0 ? 0f : Mathf.Clamp01(painted / (floor * NeededCoverage));
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    // --- Construccion ------------------------------------------------------------------------------

    SpriteRenderer NewSprite(string name, Transform parent, Sprite sprite, Color color, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    void Build()
    {
        SpriteRenderer monument = NewSprite("Monument", transform, Icon(Kind), Color.white, 3);
        monument.transform.localScale = Vector3.one * 2.1f;
        monument.transform.localPosition = new Vector3(0f, monument.sprite.bounds.extents.y * 2.1f, 0f);
        monument.gameObject.AddComponent<Billboard>();

        // Haz de luz: solo gira sobre el eje vertical, para que se vea como una columna.
        beam = NewSprite("Beam", transform, BeamArt(), Gold, 2);
        beam.transform.localScale = new Vector3(2.4f, 2.4f, 1f);
        FogOfWar.Raise(beam);
        beam.gameObject.AddComponent<UprightBillboard>();

        frame = NewSprite("Zone", transform, FrameArt(), Gold, 0);
        frame.transform.localPosition = new Vector3(0f, 0.09f, 0f);
        frame.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        // El marco coincide con las celdas que cuentan en el mapa.
        Vector3 cellCenter = WorldGenerator.Instance.CoordToWorld(Cell, 0.09f);
        frame.transform.position = cellCenter;
        frame.transform.localScale = Vector3.one * ((MapRadius * 2 + 1) / 7f);

        SpriteRenderer glow = NewSprite("Glow", transform, PixelSprites.Glow(), new Color(Gold.r, Gold.g, Gold.b, 0.6f), 1);
        glow.transform.localPosition = new Vector3(0f, 0.07f, 0f);
        glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        glow.transform.localScale = Vector3.one * 3f;

        // Insignia sobre el monumento: lapiz + barra de avance (aparece al descubrirlo).
        badgeRoot = new GameObject("Badge").transform;
        badgeRoot.SetParent(transform, false);
        badgeRoot.localPosition = new Vector3(0f, 5.2f, 0f);
        badgeRoot.gameObject.AddComponent<Billboard>();

        badge = NewSprite("Icon", badgeRoot, ItemIcons.Get("cartographer"), Color.white, 12);
        FitSize(badge, 1.2f);

        pips = new SpriteRenderer[Pips];
        for (int i = 0; i < Pips; i++)
        {
            pips[i] = NewSprite("Pip" + i, badgeRoot, UiArt.Solid(), Color.black, 12);
            FitSize(pips[i], 0.3f);
            pips[i].transform.localPosition = new Vector3((i - (Pips - 1) * 0.5f) * 0.38f, -0.95f, 0f);
        }

        badgeRoot.gameObject.SetActive(false);

        Light light = monument.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.82f, 0.45f);
        light.range = 6f;
        light.intensity = 3f;
        light.shadows = LightShadows.None;
    }

    // Escala un sprite para que mida `size` metros de lado mayor, sin importar sus pixeles por unidad.
    static void FitSize(SpriteRenderer sr, float size)
    {
        if (sr.sprite == null) return;
        Vector3 s = sr.sprite.bounds.size;
        sr.transform.localScale = Vector3.one * (size / Mathf.Max(0.01f, Mathf.Max(s.x, s.y)));
    }

    static Sprite Make(PixelCanvas c, Vector2 pivot)
    {
        Texture2D texture = c.ToTexture(TextureWrapMode.Clamp);
        return Sprite.Create(texture, new Rect(0, 0, c.width, c.height), pivot, 16f);
    }

    static Sprite BeamArt()
    {
        if (beamSprite != null) return beamSprite;

        const int w = 12, h = 56;
        PixelCanvas c = new PixelCanvas(w, h, false, Color.clear);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float side = 1f - Mathf.Abs(x - (w - 1) * 0.5f) / (w * 0.5f);
                float up = 1f - y / (float)h;
                c.Set(x, y, new Color(1f, 1f, 1f, side * side * up * 0.85f));
            }
        }

        beamSprite = Make(c, new Vector2(0.5f, 0f));
        return beamSprite;
    }

    // Marco discontinuo de 7x7 metros.
    static Sprite FrameArt()
    {
        if (frameSprite != null) return frameSprite;

        const int s = 112;
        PixelCanvas c = new PixelCanvas(s, s, false, Color.clear);
        for (int i = 0; i < s; i++)
        {
            bool corner = i < 24 || i >= s - 24;
            if (!corner && (i / 8) % 2 == 1) continue;

            for (int t = 0; t < 3; t++)
            {
                c.Set(i, t, Color.white);
                c.Set(i, s - 1 - t, Color.white);
                c.Set(t, i, Color.white);
                c.Set(s - 1 - t, i, Color.white);
            }
        }

        frameSprite = Make(c, new Vector2(0.5f, 0.5f));
        return frameSprite;
    }

    public static Sprite CheckArt()
    {
        if (checkSprite != null) return checkSprite;

        PixelCanvas c = new PixelCanvas(13, 11, false, Color.clear);
        Color ink = new Color(0.04f, 0.1f, 0.06f);
        int[,] path = { { 1, 5 }, { 2, 4 }, { 3, 3 }, { 4, 2 }, { 5, 3 }, { 6, 4 }, { 7, 5 }, { 8, 6 }, { 9, 7 }, { 10, 8 } };
        for (int i = 0; i < path.GetLength(0); i++) c.FillRect(path[i, 0] - 1, path[i, 1] - 1, 4, 4, ink);
        for (int i = 0; i < path.GetLength(0); i++) c.FillRect(path[i, 0], path[i, 1], 2, 2, Color.white);

        checkSprite = Make(c, new Vector2(0.5f, 0.5f));
        return checkSprite;
    }

    // Tres monumentos dibujados por codigo (estatua, pozo y craneo fosil); sirven tambien de icono en el mapa y el HUD.
    public static Sprite Icon(int kind)
    {
        kind = Mathf.Abs(kind) % 3;
        if (monuments[kind] != null) return monuments[kind];

        PixelCanvas c = new PixelCanvas(24, 32, false, Color.clear);
        Color stone = new Color(0.62f, 0.59f, 0.7f);
        Color dark = new Color(0.24f, 0.21f, 0.32f);
        Color light = new Color(0.85f, 0.82f, 0.92f);
        Color gold = new Color(1f, 0.82f, 0.35f);
        Color bone = new Color(0.95f, 0.9f, 0.72f);
        Color boneDark = new Color(0.68f, 0.6f, 0.46f);

        if (kind == 0)
        {
            c.FillRect(5, 0, 14, 4, dark);
            c.FillRect(7, 4, 10, 2, stone);
            c.FillRect(9, 6, 6, 14, stone);
            c.FillRect(9, 6, 2, 14, light);
            c.FillRect(6, 14, 3, 3, stone);
            c.FillRect(15, 15, 3, 8, stone);
            c.FillRect(9, 20, 6, 6, light);
            c.FillRect(10, 22, 1, 1, dark);
            c.FillRect(13, 22, 1, 1, dark);
            c.FillRect(15, 23, 5, 5, gold);
        }
        else if (kind == 1)
        {
            c.FillRect(3, 0, 18, 10, stone);
            c.FillRect(3, 0, 18, 2, dark);
            for (int x = 3; x < 21; x += 5) c.FillRect(x, 3, 1, 6, dark);
            c.FillRect(2, 10, 20, 3, light);
            c.FillRect(6, 11, 12, 2, new Color(0.2f, 0.75f, 0.95f));
            c.FillRect(4, 13, 2, 12, dark);
            c.FillRect(18, 13, 2, 12, dark);
            c.FillRect(1, 25, 22, 3, boneDark);
            c.FillRect(4, 28, 16, 2, boneDark);
            c.FillRect(11, 18, 2, 7, dark);
            c.FillRect(9, 15, 6, 4, gold);
        }
        else
        {
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 24; x++)
                {
                    float dx = (x - 11.5f) / 10f;
                    float dy = (y - 15f) / 10f;
                    if (dx * dx + dy * dy <= 1f) c.Set(x, y, dx - dy < -0.5f ? bone : boneDark);
                }
            }

            c.FillRect(7, 2, 10, 6, bone);
            for (int x = 8; x < 17; x += 3) c.FillRect(x, 2, 1, 4, dark);
            c.FillRect(5, 13, 5, 5, dark);
            c.FillRect(14, 13, 5, 5, dark);
            c.FillRect(6, 14, 2, 2, gold);
            c.FillRect(15, 14, 2, 2, gold);
            c.FillRect(11, 9, 2, 3, dark);
            c.FillRect(2, 22, 3, 7, bone);
            c.FillRect(19, 22, 3, 7, bone);
        }

        monuments[kind] = Make(c, new Vector2(0.5f, 0.5f));
        return monuments[kind];
    }

    // --- Estado ------------------------------------------------------------------------------------

    void Update()
    {
        Animate();

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;
            player = found.transform;
        }

        if (!Discovered)
        {
            Vector3 d = player.position - transform.position;
            d.y = 0f;
            if (d.magnitude <= DiscoverRadius) Discover();
            return;
        }

        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.25f;

        Progress = LiveProgress();
        bool now = Progress >= 1f;
        if (now != Included) SetIncluded(now);

        int lit = Mathf.FloorToInt(Progress * Pips + 0.001f);
        for (int i = 0; i < Pips; i++) pips[i].color = i < lit ? (Included ? Done : Gold) : new Color(0.1f, 0.08f, 0.14f);
    }

    void Discover()
    {
        Discovered = true;

        // El entorno devuelve ecos azules en el mapa: hay que trazarlo.
        if (PlayerMap.Instance != null) PlayerMap.Instance.Scan(Cell, MapRadius + 0.6f, true, 7, MapRadius + 0.6f);

        badgeRoot.gameObject.SetActive(true);
        ToolsHud.Toast("¡" + Title + "!   [M]");
        NoiseVisuals.Puff(transform.position + Vector3.up);
        Sfx.Play(Sfx.Discover);
    }

    void SetIncluded(bool value)
    {
        Included = value;

        badge.sprite = value ? CheckArt() : ItemIcons.Get("cartographer");
        badge.color = value ? Done : Color.white;
        FitSize(badge, value ? 1.5f : 1.2f);
        for (int i = 0; i < Pips; i++) pips[i].enabled = !value;

        if (value) Sfx.Play(Sfx.Success);
    }

    void Animate()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.6f + Kind * 2f);
        Color color = Included ? Done : Gold;

        // Pendiente: haz intenso. Incluido: se apaga a un hilo verde para no distraer.
        beam.color = new Color(color.r, color.g, color.b, Included ? 0.3f : 0.65f + 0.35f * pulse);
        frame.color = new Color(color.r, color.g, color.b, Discovered ? 0.95f : 0.4f + 0.25f * pulse);

        if (Discovered) badgeRoot.localPosition = new Vector3(0f, 5.2f + Mathf.Sin(Time.time * 3f) * 0.18f, 0f);
    }
}

// Mira a la camara girando solo sobre el eje vertical (haces de luz).
public class UprightBillboard : MonoBehaviour
{
    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam != null) transform.rotation = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);
    }
}
