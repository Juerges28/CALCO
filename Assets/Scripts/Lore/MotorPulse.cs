using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// El Motor Geologico: la IA corrupta que sigue "terraformando". Cada cierto tiempo reconfigura la cueva: cierra
// algunos pasos y abre otros. Antes avisa (temblor y marcas en el suelo: rojo se cierra, azul se abre). Al cambiar,
// lo dibujado en esas zonas se borra, las bestias recalculan sus rutas y hay que volver a explorar.
// Nunca encierra a Tika ni deja incomunicados la salida, los puntos de referencia o el botin.
public class MotorPulse : MonoBehaviour
{
    const float WarningSeconds = 6f;
    const int CloseRadius = 2;
    const int Closings = 2;
    const int Openings = 2;

    public float interval = 100f;

    class Change
    {
        public readonly List<Vector2Int> cells = new List<Vector2Int>();
        public int value;
    }

    static readonly Vector2Int[] steps = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    float cycleStart;
    bool running;
    Image fill;
    RectTransform gear;
    GameObject panel;

    public int Pulses { get; private set; }

    void Start()
    {
        cycleStart = Time.time;
        BuildHud();
    }

    void BuildHud()
    {
        if (Minimap.Instance == null) return;

        RectTransform hud = (RectTransform)Minimap.Instance.transform.parent;

        Image back = UiKit.NewImage("MotorPanel", hud, UiArt.Panel(), new Color(1f, 1f, 1f, 0.9f), Image.Type.Sliced);
        UiKit.Place(back.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(360f, 46f));
        panel = back.gameObject;

        Image icon = UiKit.NewImage("Gear", back.transform, CityTextures.Gear(), new Color(1f, 0.7f, 0.5f));
        icon.preserveAspect = true;
        gear = icon.rectTransform;
        UiKit.Place(gear, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(34f, 34f));
        gear.pivot = new Vector2(0.5f, 0.5f);

        Image track = UiKit.NewImage("Track", back.transform, UiArt.Solid(), CavePalette.Ink);
        UiKit.Place(track.rectTransform, new Vector2(0f, 0.5f), new Vector2(58f, 0f), new Vector2(286f, 14f));
        track.rectTransform.pivot = new Vector2(0f, 0.5f);

        fill = UiKit.NewImage("Fill", track.transform, UiArt.Solid(), new Color(1f, 0.55f, 0.3f));
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        UiKit.Stretch(fill.rectTransform, 2f);
    }

    readonly List<Image> mapMarks = new List<Image>();

    void MapMark(RectTransform host, Vector2Int cell, Color color)
    {
        float width = WorldGenerator.Instance.width;
        float height = WorldGenerator.Instance.height;

        Image image = UiKit.NewImage("MotorMapMark", host, UiArt.Solid(), color);
        image.raycastTarget = false;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(cell.x / width, cell.y / height);
        rect.anchorMax = new Vector2((cell.x + 1) / width, (cell.y + 1) / height);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        mapMarks.Add(image);
    }

    void ClearMapMarks()
    {
        foreach (Image image in mapMarks)
        {
            if (image != null) Destroy(image.gameObject);
        }

        mapMarks.Clear();
    }

    void OnDestroy()
    {
        if (panel != null) Destroy(panel);
        ClearMapMarks();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        float t = Mathf.Clamp01((Time.time - cycleStart) / interval);

        if (fill != null)
        {
            fill.fillAmount = running ? 1f : t;
            fill.color = running || t > 0.85f
                ? Color.Lerp(new Color(1f, 0.25f, 0.2f), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 10f))
                : new Color(1f, 0.55f, 0.3f);
            gear.localRotation = Quaternion.Euler(0f, 0f, Time.time * (running ? -260f : -30f));
        }

        if (!running && t >= 1f) StartCoroutine(Pulse());
    }

    // Para el modo demostracion y las pruebas.
    public void ForcePulse()
    {
        if (!running) StartCoroutine(Pulse());
    }

    IEnumerator Pulse()
    {
        running = true;

        List<Change> changes = Plan();
        if (changes.Count == 0)
        {
            cycleStart = Time.time;
            running = false;
            yield break;
        }

        ToolsHud.Toast("EL MOTOR GEOLÓGICO DESPIERTA: LA CUEVA VA A CAMBIAR");
        Sfx.Play(Sfx.Rumble);
        CaveCamera.Shake(0.55f);

        GameObject marks = new GameObject("MotorMarks");
        marks.transform.SetParent(transform, false);
        List<SpriteRenderer> sprites = new List<SpriteRenderer>();

        mapMarks.Clear();

        foreach (Change change in changes)
        {
            Color color = change.value == 1 ? new Color(1f, 0.3f, 0.2f) : new Color(0.35f, 0.9f, 1f);
            foreach (Vector2Int cell in change.cells)
            {
                sprites.Add(Mark(marks.transform, cell, color));

                // Los cambios suelen caer fuera de la vista: se marcan tambien en el minimapa y en el mapa grande.
                if (Minimap.Instance != null && Minimap.Instance.Content != null) MapMark(Minimap.Instance.Content, cell, color);
                if (EditorMap.Instance != null && EditorMap.Instance.Ready) MapMark(EditorMap.Instance.mapImage, cell, color);
            }
        }

        float start = Time.time;
        float nextRumble = start + 2.5f;

        while (Time.time - start < WarningSeconds)
        {
            float pulse = 0.35f + 0.35f * Mathf.Abs(Mathf.Sin((Time.time - start) * (2f + (Time.time - start))));
            foreach (SpriteRenderer sr in sprites)
            {
                Color c = sr.color;
                c.a = pulse;
                sr.color = c;
            }

            foreach (Image image in mapMarks)
            {
                if (image == null) continue;

                Color c = image.color;
                c.a = pulse + 0.2f;
                image.color = c;
                image.transform.SetAsLastSibling();
            }

            if (Time.time >= nextRumble)
            {
                nextRumble += 1.8f;
                Sfx.Play(Sfx.Rumble, 0.6f);
                CaveCamera.Shake(0.45f);
            }

            yield return null;
        }

        Destroy(marks);
        ClearMapMarks();
        Apply(changes);

        cycleStart = Time.time;
        running = false;
    }

    static SpriteRenderer Mark(Transform parent, Vector2Int cell, Color color)
    {
        GameObject go = new GameObject("Mark");
        go.transform.SetParent(parent, false);
        go.transform.position = WorldGenerator.Instance.CoordToWorld(cell, 0.12f);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = Vector3.one * (0.8f / UiArt.Solid().bounds.size.x);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = UiArt.Solid();
        sr.color = color;
        sr.sortingOrder = 4;
        FogOfWar.Raise(sr);
        return sr;
    }

    // --- Planificacion ---------------------------------------------------------------------------

    static Vector2Int PlayerCell()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        WorldGenerator world = WorldGenerator.Instance;
        Vector2Int cell = player != null ? world.WorldToCoord(player.transform.position) : world.entrancePoint;
        Pathfinder.Instance.TryGetNearestWalkable(cell, out Vector2Int walkable);
        return walkable;
    }

    // Lugares que no se tapan y que deben seguir siendo alcanzables.
    static List<Vector2Int> Important()
    {
        WorldGenerator world = WorldGenerator.Instance;
        List<Vector2Int> cells = new List<Vector2Int>();

        foreach (Landmark l in Landmark.All) cells.Add(l.Cell);
        foreach (MineralVein v in MineralVein.All) cells.Add(v.Cell);
        foreach (LootPickup loot in LootPickup.All) cells.Add(world.WorldToCoord(loot.transform.position));
        foreach (Spitter s in Spitter.All) cells.Add(world.WorldToCoord(s.transform.position));
        foreach (RockPickup p in FindObjectsByType<RockPickup>(FindObjectsSortMode.None)) cells.Add(world.WorldToCoord(p.transform.position));
        foreach (PerkAltar a in FindObjectsByType<PerkAltar>(FindObjectsSortMode.None)) cells.Add(world.WorldToCoord(a.transform.position));

        return cells;
    }

    static bool[,] Reachable(Vector2Int start, out int count)
    {
        WorldGenerator world = WorldGenerator.Instance;
        bool[,] seen = new bool[world.width, world.height];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        count = 0;

        queue.Enqueue(start);
        seen[start.x, start.y] = true;

        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            count++;

            foreach (Vector2Int step in steps)
            {
                Vector2Int next = cell + step;
                if (next.x < 0 || next.x >= world.width || next.y < 0 || next.y >= world.height) continue;
                if (seen[next.x, next.y] || !Pathfinder.Instance.IsWalkable(next)) continue;

                seen[next.x, next.y] = true;
                queue.Enqueue(next);
            }
        }

        return seen;
    }

    static float Distance(Vector2Int a, Vector2Int b)
    {
        return Vector2Int.Distance(a, b);
    }

    static bool BeastNear(Vector2Int cell, float radius)
    {
        foreach (NPCMovement beast in NPCMovement.All)
        {
            if (Distance(WorldGenerator.Instance.WorldToCoord(beast.transform.position), cell) < radius) return true;
        }

        return false;
    }

    List<Change> Plan()
    {
        List<Change> changes = new List<Change>();
        WorldGenerator world = WorldGenerator.Instance;
        int[,] map = world.GetMap();

        Vector2Int player = PlayerCell();
        Vector2Int door = world.entrancePoint;
        List<Vector2Int> important = Important();

        // Solo se exige conservar lo que hoy es alcanzable.
        bool[,] now = Reachable(player, out int before);
        List<Vector2Int> mustReach = new List<Vector2Int>();
        foreach (Vector2Int cell in important)
        {
            if (cell.x >= 0 && cell.x < world.width && cell.y >= 0 && cell.y < world.height && now[cell.x, cell.y]) mustReach.Add(cell);
        }

        if (Pathfinder.Instance.TryGetNearestWalkable(door, out Vector2Int exit) && now[exit.x, exit.y]) mustReach.Add(exit);

        // Cierres: de preferencia pasillos (un bloque ahi corta el paso de verdad). Los aceptados se dejan puestos
        // mientras se prueban los siguientes: dos cierres validos por separado podian aislar una zona juntos.
        for (int attempt = 0; attempt < 300 && Count(changes, 1) < Closings; attempt++)
        {
            Vector2Int c = new Vector2Int(Random.Range(3, world.width - 3), Random.Range(3, world.height - 3));
            if (!Pathfinder.Instance.IsWalkable(c)) continue;
            if (attempt < 200 && Pathfinder.Instance.IsWalkable(c, 2)) continue;
            if (Distance(c, player) < 11f || Distance(c, door) < 14f || BeastNear(c, 5f)) continue;
            if (important.Exists(i => Distance(i, c) < 5f)) continue;

            Change change = new Change { value = 1 };
            for (int dx = -CloseRadius; dx <= CloseRadius; dx++)
            {
                for (int dy = -CloseRadius; dy <= CloseRadius; dy++)
                {
                    Vector2Int cell = c + new Vector2Int(dx, dy);
                    if (map[cell.x, cell.y] == 0) change.cells.Add(cell);
                }
            }

            Set(map, change, 1);
            bool[,] after = Reachable(player, out int count);
            if (count < before - 50 || !mustReach.TrueForAll(m => after[m.x, m.y]))
            {
                Set(map, change, 0);
                continue;
            }

            changes.Add(change);
            before = Mathf.Min(before, count);
        }

        foreach (Change change in changes) Set(map, change, 0);

        // Aperturas: un tunel nuevo entre dos zonas que hoy separa la roca.
        for (int attempt = 0; attempt < 400 && Count(changes, 0) < Openings; attempt++)
        {
            Vector2Int a = new Vector2Int(Random.Range(3, world.width - 3), Random.Range(3, world.height - 3));
            if (!now[a.x, a.y] || Distance(a, door) < 12f) continue;

            Vector2Int b = a + Vector2Int.RoundToInt(Random.insideUnitCircle.normalized * Random.Range(6f, 10f));
            if (b.x < 3 || b.x >= world.width - 3 || b.y < 3 || b.y >= world.height - 3) continue;
            if (!Pathfinder.Instance.IsWalkable(b) || Distance(b, door) < 12f) continue;

            int rock = 0;
            Change change = new Change { value = 0 };
            int length = Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));

            for (int i = 0; i <= length; i++)
            {
                Vector2Int center = Vector2Int.RoundToInt(Vector2.Lerp(a, b, i / (float)length));
                if (map[center.x, center.y] == 1) rock++;

                for (int dx = -2; dx <= 2; dx++)
                {
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        int x = center.x + dx, y = center.y + dy;
                        if (x <= 0 || x >= world.width - 1 || y <= 0 || y >= world.height - 1) continue;

                        Vector2Int cell = new Vector2Int(x, y);
                        if (map[x, y] == 1 && !change.cells.Contains(cell) && !Overlaps(changes, cell)) change.cells.Add(cell);
                    }
                }
            }

            if (rock >= 3) changes.Add(change);
        }

        return changes;
    }

    static int Count(List<Change> changes, int value)
    {
        int n = 0;
        foreach (Change c in changes)
        {
            if (c.value == value) n++;
        }

        return n;
    }

    static bool Overlaps(List<Change> changes, Vector2Int cell)
    {
        foreach (Change c in changes)
        {
            if (c.cells.Contains(cell)) return true;
        }

        return false;
    }

    static void Set(int[,] map, Change change, int value)
    {
        foreach (Vector2Int cell in change.cells) map[cell.x, cell.y] = value;
    }

    // --- Cambio ----------------------------------------------------------------------------------

    void Apply(List<Change> changes)
    {
        WorldGenerator world = WorldGenerator.Instance;
        int[,] map = world.GetMap();
        Vector2Int player = PlayerCell();
        List<Vector2Int> changed = new List<Vector2Int>();

        foreach (Change change in changes)
        {
            // Si alguien se metio en la zona durante el aviso, ese bloque no cae.
            if (change.value == 1 && change.cells.Exists(c => Distance(c, player) < 2.5f || BeastNear(c, 2f))) continue;

            Set(map, change, change.value);

            // Cerrar un paso no debe dejar a Tika sin camino a la salida (pudo cruzar al otro lado durante el aviso).
            if (change.value == 1 && Pathfinder.Instance.TryGetNearestWalkable(world.entrancePoint, out Vector2Int exit))
            {
                bool[,] after = Reachable(PlayerCell(), out _);
                if (!after[exit.x, exit.y])
                {
                    Set(map, change, 0);
                    continue;
                }
            }

            changed.AddRange(change.cells);
        }

        if (changed.Count == 0) return;

        Pulses++;
        WorldRenderer.Instance.Reshape();
        TerrainCosts.Touch();
        WaypointNetwork.Rebuild();
        foreach (NPCMovement beast in NPCMovement.All) beast.OnCaveReshaped();

        if (PlayerMap.Instance != null) PlayerMap.Instance.Forget(changed);
        if (FogOfWar.Instance != null) FogOfWar.Instance.Forget(changed);

        for (int i = 0; i < changed.Count; i += 7) NoiseVisuals.Puff(world.CoordToWorld(changed[i], 0.5f));

        Sfx.Play(Sfx.Rumble);
        CaveCamera.Shake(1f);
        Corruption.Add(8f);
        ToolsHud.Toast("LA CUEVA SE REARMÓ: ESAS ZONAS SE BORRARON DE TU MAPA");
    }
}
