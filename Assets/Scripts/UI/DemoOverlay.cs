using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Modo demostracion: dibuja dentro del juego (tambien en el ejecutable) las tecnicas que normalmente no se ven.
//   [F1] mostrar u ocultar      [F3] comparar A* y Dijkstra hasta la salida      [F4] no recibir dano
public class DemoOverlay : MonoBehaviour
{
    const float Height = 0.18f;
    const float RedrawEvery = 0.1f;
    const float DemoZoom = 20f;

    bool visible;
    int searchMode;            // 0 apagado, 1 A*, 2 Dijkstra
    float nextRedraw;
    float nextSearch;

    // Dibujo en el suelo: una sola malla con colores por vertice.
    Mesh mesh;
    MeshRenderer meshRenderer;
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Color> colors = new List<Color>();
    readonly List<int> triangles = new List<int>();

    // Textos.
    GameObject canvasObject;
    RectTransform canvasRect;
    TextMeshProUGUI legend;
    readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>();
    readonly List<Vector3> labelPositions = new List<Vector3>();
    readonly List<string> labelTexts = new List<string>();
    readonly List<Color> labelColors = new List<Color>();

    // Busqueda comparada.
    readonly List<Vector2Int> exploredAStar = new List<Vector2Int>();
    readonly List<Vector2Int> exploredDijkstra = new List<Vector2Int>();
    List<Vector3> searchPath;

    float[] normalZoom;
    int normalZoomIndex;
    Transform player;

    void OnDestroy()
    {
        PlayerHealth.Invulnerable = false;
        if (mesh != null) Destroy(mesh);
        if (meshRenderer != null) Destroy(meshRenderer.gameObject);
    }

    void Update()
    {
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.f1Key.wasPressedThisFrame) SetVisible(!visible);
            if (visible && k.f3Key.wasPressedThisFrame)
            {
                searchMode = (searchMode + 1) % 3;
                nextSearch = 0f;
                nextRedraw = 0f;
            }

            if (visible && k.f4Key.wasPressedThisFrame)
            {
                PlayerHealth.Invulnerable = !PlayerHealth.Invulnerable;
                nextRedraw = 0f;
            }
        }

        if (!visible) return;

        bool show = !UIManager.uiOpen && Time.timeScale > 0f;
        canvasObject.SetActive(show);
        if (!show) return;

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found != null) player = found.transform;
        }

        if (Time.unscaledTime >= nextRedraw)
        {
            nextRedraw = Time.unscaledTime + RedrawEvery;
            Redraw();
        }
    }

    void LateUpdate()
    {
        if (!visible || canvasObject == null || !canvasObject.activeSelf) return;
        PlaceLabels();
    }

    void SetVisible(bool value)
    {
        visible = value;
        if (FogOfWar.Instance != null) FogOfWar.Instance.Suppressed = value;
        if (value && mesh == null) Build();
        if (meshRenderer != null) meshRenderer.enabled = value;
        if (canvasObject != null) canvasObject.SetActive(value);
        nextRedraw = 0f;
        Zoom(value);
    }

    // Aleja la camara para ver mas cueva mientras se explica.
    void Zoom(bool demo)
    {
        CaveCamera cam = CaveCamera.Instance;
        if (cam == null) return;

        if (demo)
        {
            normalZoom = cam.zoomSizes;
            normalZoomIndex = cam.zoomIndex;
            List<float> sizes = new List<float>(cam.zoomSizes) { DemoZoom };
            cam.zoomSizes = sizes.ToArray();
            cam.zoomIndex = sizes.Count - 1;
        }
        else if (normalZoom != null)
        {
            cam.zoomSizes = normalZoom;
            cam.zoomIndex = normalZoomIndex;
            normalZoom = null;
        }
    }

    void Build()
    {
        GameObject world = new GameObject("DemoWorld", typeof(MeshFilter), typeof(MeshRenderer));
        mesh = new Mesh { name = "DemoOverlay", indexFormat = IndexFormat.UInt32 };
        mesh.MarkDynamic();
        world.GetComponent<MeshFilter>().sharedMesh = mesh;
        meshRenderer = world.GetComponent<MeshRenderer>();
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;

        Material material = new Material(Shader.Find("Sprites/Default")) { renderQueue = 3900 };
        meshRenderer.sharedMaterial = material;

        canvasObject = new GameObject("Demo Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 15;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasRect = (RectTransform)canvasObject.transform;

        Image panel = UiKit.NewImage("Legend", canvasRect, UiArt.Panel(), new Color(1f, 1f, 1f, 0.93f), Image.Type.Sliced);
        UiKit.Place(panel.rectTransform, new Vector2(0f, 0.5f), new Vector2(32f, 20f), new Vector2(560f, 360f));
        panel.rectTransform.pivot = new Vector2(0f, 0.5f);

        legend = UiKit.NewText("Text", panel.transform, "", 16f, Color.white, TextAlignmentOptions.TopLeft);
        legend.textWrappingMode = TextWrappingModes.Normal;
        legend.richText = true;
        UiKit.Stretch(legend.rectTransform, 20f);
    }

    // --- Dibujo ----------------------------------------------------------------------------------

    static Color C(float r, float g, float b, float a = 1f)
    {
        return new Color(r, g, b, a);
    }

    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        int start = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        vertices.Add(d);
        for (int i = 0; i < 4; i++) colors.Add(color);

        triangles.Add(start);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
        triangles.Add(start);
        triangles.Add(start + 2);
        triangles.Add(start + 3);
    }

    void Line(Vector3 a, Vector3 b, float width, Color color, float y = Height)
    {
        a.y = b.y = y;
        Vector3 side = Vector3.Cross(Vector3.up, b - a).normalized * width * 0.5f;
        Quad(a - side, a + side, b + side, b - side, color);
    }

    void Circle(Vector3 center, float radius, float width, Color color)
    {
        const int segments = 28;
        Vector3 previous = center + new Vector3(radius, 0f, 0f);

        for (int i = 1; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            Vector3 next = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            Line(previous, next, width, color);
            previous = next;
        }
    }

    void Arrow(Vector3 from, Vector3 vector, float width, Color color)
    {
        if (vector.sqrMagnitude < 0.01f) return;

        Vector3 to = from + vector;
        Line(from, to, width, color);
        Vector3 back = -vector.normalized * 0.4f;
        Line(to, to + Quaternion.Euler(0f, 30f, 0f) * back, width, color);
        Line(to, to + Quaternion.Euler(0f, -30f, 0f) * back, width, color);
    }

    void Cell(Vector2Int cell, float size, Color color, float y)
    {
        Vector3 c = WorldGenerator.Instance.CoordToWorld(cell, y);
        float h = size * 0.5f;
        Quad(c + new Vector3(-h, 0f, -h), c + new Vector3(-h, 0f, h), c + new Vector3(h, 0f, h), c + new Vector3(h, 0f, -h), color);
    }

    void Path(List<Vector3> path, int from, float width, Color color, float y = Height)
    {
        if (path == null) return;
        for (int i = Mathf.Max(1, from + 1); i < path.Count; i++) Line(path[i - 1], path[i], width, color, y);
    }

    void Label(Vector3 world, string text, Color color)
    {
        labelPositions.Add(world);
        labelTexts.Add(text);
        labelColors.Add(color);
    }

    void Redraw()
    {
        if (WorldGenerator.Instance == null) return;

        vertices.Clear();
        colors.Clear();
        triangles.Clear();
        labelPositions.Clear();
        labelTexts.Clear();
        labelColors.Clear();

        string searchText = DrawSearch();
        DrawTerrain();
        DrawWaypoints();
        DrawBeasts();
        DrawBats();
        DrawCritters();
        DrawSpitters();
        DrawLandmarks();

        if (RockThreat.Active)
        {
            Circle(RockThreat.Point, RockThreat.DangerRadius, 0.18f, C(1f, 0.3f, 0.2f));
            Label(RockThreat.Point + Vector3.up, "IMPACTO PREVISTO", C(1f, 0.5f, 0.4f));
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);

        LevelDef level = Levels.Current;
        legend.text =
            "<color=#ffd36b>MODO DEMOSTRACIÓN  [F1]</color>\n" +
            "NIVEL " + level.number + ": " + level.techniques + "\n\n" +
            "<color=#ffe14a>AMARILLO</color>  WAYPOINTS Y RONDAS\n" +
            "<color=#4ad8ff>CIAN</color>  RUTA A* SUAVIZADA (GRIS: SIN SUAVIZAR)\n" +
            "<color=#ff6050>ROJO</color>  PERSECUCIÓN, VISTA E IMPACTOS\n" +
            "<color=#70ff90>VERDE</color>  VELOCIDAD Y ESPORAS (COSTO 4)\n" +
            "<color=#ff70d0>ROSA</color>  FUERZA DE STEERING\n\n" +
            "[F3] BÚSQUEDA: " + searchText + "\n" +
            "[F4] SIN DAÑO: " + (PlayerHealth.Invulnerable ? "SÍ" : "NO");
    }

    string DrawSearch()
    {
        if (searchMode == 0) return "APAGADA";

        ExtractionZone zone = ExtractionZone.Instance;
        if (player == null || zone == null) return "SIN SALIDA";

        if (Time.unscaledTime >= nextSearch)
        {
            nextSearch = Time.unscaledTime + 0.6f;
            exploredAStar.Clear();
            exploredDijkstra.Clear();

            List<Vector3> a = Pathfinder.Instance.Search(player.position, zone.transform.position, 1, true, exploredAStar);
            List<Vector3> d = Pathfinder.Instance.Search(player.position, zone.transform.position, 1, false, exploredDijkstra);
            searchPath = searchMode == 1 ? a : d;
        }

        List<Vector2Int> explored = searchMode == 1 ? exploredAStar : exploredDijkstra;
        Color fill = searchMode == 1 ? C(0.25f, 0.5f, 1f, 0.3f) : C(1f, 0.6f, 0.15f, 0.3f);
        foreach (Vector2Int cell in explored) Cell(cell, 0.86f, fill, 0.08f);

        Path(searchPath, 0, 0.22f, C(1f, 1f, 1f));
        Path(Pathfinder.Instance.Smooth(searchPath, 1), 0, 0.14f, C(0.3f, 1f, 0.5f), Height + 0.03f);

        return (searchMode == 1 ? "A*" : "DIJKSTRA") + " HASTA LA SALIDA. CELDAS EXPLORADAS: A* "
            + exploredAStar.Count + " / DIJKSTRA " + exploredDijkstra.Count;
    }

    void DrawTerrain()
    {
        WorldGenerator world = WorldGenerator.Instance;
        for (int x = 0; x < world.width; x++)
        {
            for (int y = 0; y < world.height; y++)
            {
                if (TerrainCosts.IsBlocked(x, y)) Cell(new Vector2Int(x, y), 0.9f, C(1f, 0.2f, 0.15f, 0.55f), 0.1f);
                else if (TerrainCosts.Cost(x, y) > 0) Cell(new Vector2Int(x, y), 0.9f, C(0.35f, 1f, 0.45f, 0.25f), 0.07f);
            }
        }
    }

    void DrawWaypoints()
    {
        Color link = C(1f, 0.85f, 0.2f, 0.28f);

        foreach (WaypointNetwork.Node node in WaypointNetwork.Nodes)
        {
            foreach (int other in node.links)
            {
                if (other > node.id) Line(node.position, WaypointNetwork.Nodes[other].position, 0.07f, link);
            }

            Circle(node.position, node.IsRoom ? 0.45f : 0.22f, 0.09f, C(1f, 0.85f, 0.2f, 0.85f));
        }
    }

    void DrawBeasts()
    {
        foreach (NPCMovement beast in NPCMovement.All)
        {
            Vector3 position = beast.transform.position;
            bool chasing = beast.state == NPCMovement.State.Chase;

            List<Vector3> route = beast.PatrolRoute;
            if (route != null)
            {
                for (int i = 0; i < route.Count; i++) Line(route[i], route[(i + 1) % route.Count], 0.16f, C(1f, 0.85f, 0.2f, 0.9f));
            }

            Path(beast.RawPath, 0, 0.07f, C(0.8f, 0.8f, 0.85f, 0.45f));

            List<Vector3> path = beast.CurrentPath;
            if (path != null && beast.CurrentPathIndex < path.Count)
            {
                Color color = chasing ? C(1f, 0.35f, 0.3f) : C(0.3f, 0.85f, 1f);
                Line(position, path[beast.CurrentPathIndex], 0.18f, color);
                Path(path, beast.CurrentPathIndex, 0.18f, color);
            }

            if (beast.sightRange > 0f) Circle(position, beast.sightRange, 0.05f, C(1f, 0.4f, 0.3f, 0.5f));

            string text = beast.name.Replace("Guardian ", "") + " · " + (beast.Lured ? "VA AL SEÑUELO (WAYPOINT)" : StateName(beast.state));
            if (beast.Replans > 0) text += " · REPLANIFICÓ " + beast.Replans;
            Label(position + Vector3.up * 2.4f, text, chasing ? C(1f, 0.55f, 0.5f) : Color.white);
        }
    }

    static string StateName(NPCMovement.State state)
    {
        switch (state)
        {
            case NPCMovement.State.Patrol: return "PATRULLA";
            case NPCMovement.State.Investigate: return "INVESTIGA";
            case NPCMovement.State.Chase: return "PERSIGUE (INTERCEPTA)";
            case NPCMovement.State.Search: return "RASTREA";
            case NPCMovement.State.Evade: return "ESQUIVA LA BOBINA";
            default: return "REPOSO";
        }
    }

    void DrawBats()
    {
        BatSwarm swarm = BatSwarm.Instance;
        if (swarm == null || swarm.Count == 0) return;

        for (int i = 0; i < swarm.Count; i++)
        {
            Vector3 p = swarm.BatPosition(i);
            p.y = 0f;
            Line(p, p + swarm.BatHeading(i) * 0.7f, 0.08f, C(0.75f, 0.6f, 1f, 0.8f));
        }

        Vector3 first = swarm.BatPosition(0);
        first.y = 0f;
        Circle(first, swarm.neighborRadius, 0.07f, C(0.4f, 1f, 0.5f, 0.8f));
        Circle(first, swarm.separationRadius, 0.07f, C(1f, 0.35f, 0.3f, 0.9f));
        Circle(swarm.Center, 0.4f, 0.12f, C(0.75f, 0.6f, 1f));
        Path(swarm.Route, swarm.RouteIndex, 0.08f, C(0.75f, 0.6f, 1f, 0.6f));

        BatSwarm.SwarmStats stats = swarm.Stats();
        Label(swarm.Center + Vector3.up * 3.2f, "FLOCKING " + swarm.Count + " · ALINEACIÓN " + stats.alignment.ToString("F2")
            + " · ASUSTADOS " + stats.scared, C(0.85f, 0.75f, 1f));
    }

    void DrawCritters()
    {
        foreach (GlowCritter critter in GlowCritter.All)
        {
            Vector3 position = critter.transform.position;
            Arrow(position, critter.Velocity * 0.6f, 0.12f, C(0.4f, 1f, 0.5f));
            Arrow(position, critter.Force * 0.2f, 0.1f, C(1f, 0.45f, 0.8f));
            Label(position + Vector3.up * 2f, critter.Mood, C(0.85f, 1f, 0.55f));
        }
    }

    void DrawSpitters()
    {
        foreach (Spitter spitter in Spitter.All)
        {
            Vector3 position = spitter.transform.position;
            Circle(position, Spitter.Range, 0.06f, C(0.7f, 1f, 0.3f, 0.4f));

            if (spitter.Shooting)
            {
                Circle(spitter.PlayerAtShot, 0.35f, 0.1f, Color.white);
                Arrow(spitter.PlayerAtShot, spitter.AimPoint - spitter.PlayerAtShot, 0.1f, C(1f, 0.45f, 0.8f));
                Line(position, spitter.AimPoint, 0.07f, C(0.7f, 1f, 0.3f));
            }

            Label(position + Vector3.up * 3f, spitter.Distracted ? "ENGAÑADO" : "DISPARO ANTICIPADO", C(0.8f, 1f, 0.4f));
        }
    }

    void DrawLandmarks()
    {
        foreach (Landmark landmark in Landmark.All)
        {
            Circle(landmark.transform.position, 3.2f, 0.07f, landmark.Discovered ? C(0.4f, 1f, 0.75f, 0.8f) : C(1f, 0.8f, 0.35f, 0.7f));
            Label(landmark.transform.position + Vector3.up * 3.2f, landmark.Title, C(1f, 0.85f, 0.45f));
        }
    }

    void PlaceLabels()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        while (labels.Count < labelPositions.Count)
        {
            TextMeshProUGUI t = UiKit.NewText("Label", canvasRect, "", 15f, Color.white);
            t.rectTransform.sizeDelta = new Vector2(520f, 22f);
            labels.Add(t);
        }

        for (int i = 0; i < labels.Count; i++)
        {
            bool on = i < labelPositions.Count;
            Vector3 screen = on ? cam.WorldToScreenPoint(labelPositions[i]) : Vector3.zero;
            on = on && screen.z > 0f;
            labels[i].enabled = on;
            if (!on) continue;

            labels[i].text = labelTexts[i];
            labels[i].color = labelColors[i];
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
            labels[i].rectTransform.anchorMin = labels[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            labels[i].rectTransform.anchoredPosition = local;
        }
    }
}
