using System.Collections.Generic;
using UnityEngine;

// Coloca en la cueva recien generada lo que es propio de cada nivel: esporas (costo en el A*), puntos de
// referencia, luciernagas, escupidores y derrumbes.
public static class LevelFeatures
{
    const int SporeCost = 4;
    const float SporeRadius = 2.2f;

    static GameObject root;
    static Sprite sporeSprite;

    public static void Spawn(LevelDef level)
    {
        if (root != null) Object.Destroy(root);
        root = new GameObject("LevelFeatures");

        if (WorldGenerator.Instance == null || Pathfinder.Instance == null) return;

        List<Vector3> used = SpawnLandmarks(level.landmarks);
        SpawnSpores(level.sporePatches, used);
        SpawnSpitters(level.spitters, used);
        SpawnCritters(level.critters);
        SpawnLoot(level, used);

        root.AddComponent<LootDrop>();
        root.AddComponent<MotorPulse>().interval = level.motorInterval;

        if (level.collapses) root.AddComponent<Collapses>();

        root.AddComponent<LevelIntro>().level = level;
    }

    static Vector3 Entrance
    {
        get { return WorldGenerator.Instance.CoordToWorld(WorldGenerator.Instance.entrancePoint, 0f); }
    }

    // Celda libre al azar, lejos de la entrada y separada de las ya usadas.
    static bool TryRandomSpot(float minFromEntrance, List<Vector3> others, float spacing, out Vector3 position)
    {
        WorldGenerator world = WorldGenerator.Instance;

        for (int attempt = 0; attempt < 200; attempt++)
        {
            Vector2Int cell = new Vector2Int(Random.Range(1, world.width - 1), Random.Range(1, world.height - 1));
            if (!Pathfinder.Instance.IsWalkable(cell)) continue;

            position = world.CoordToWorld(cell, 0f);
            if (Vector3.Distance(position, Entrance) < minFromEntrance) continue;

            bool close = false;
            foreach (Vector3 other in others)
            {
                if (Vector3.Distance(position, other) < spacing) { close = true; break; }
            }

            if (!close) return true;
        }

        position = Vector3.zero;
        return false;
    }

    // --- Esporas ---------------------------------------------------------------------------------

    // Se reparten sin tapar los puntos de referencia.
    static void SpawnSpores(int count, List<Vector3> avoid)
    {
        WorldGenerator world = WorldGenerator.Instance;
        List<Vector3> placed = new List<Vector3>(avoid);

        for (int i = 0; i < count; i++)
        {
            if (!TryRandomSpot(8f, placed, 7f, out Vector3 center)) break;
            placed.Add(center);

            Vector2Int middle = world.WorldToCoord(center);
            int r = Mathf.CeilToInt(SporeRadius);
            for (int dx = -r; dx <= r; dx++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    int x = middle.x + dx;
                    int y = middle.y + dy;
                    if (dx * dx + dy * dy > SporeRadius * SporeRadius) continue;
                    if (x < 0 || x >= world.width || y < 0 || y >= world.height || world.GetMap()[x, y] != 0) continue;

                    TerrainCosts.SetCost(x, y, SporeCost);
                }
            }

            GameObject patch = new GameObject("Spores");
            patch.transform.SetParent(root.transform, false);
            patch.transform.position = center + Vector3.up * 0.04f;
            patch.transform.rotation = Quaternion.Euler(90f, 0f, Random.Range(0, 4) * 90f);
            patch.transform.localScale = Vector3.one * (SporeRadius * 2.2f / 4f);

            SpriteRenderer sr = patch.AddComponent<SpriteRenderer>();
            sr.sprite = SporeArt();
            sr.sortingOrder = -1;
        }
    }

    static Sprite SporeArt()
    {
        if (sporeSprite != null) return sporeSprite;

        const int size = 64;
        PixelCanvas c = new PixelCanvas(size, size, false, Color.clear);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - 31.5f) / 31f;
                float dy = (y - 31.5f) / 31f;
                float d = dx * dx + dy * dy;
                float noise = PixelTextures.Hash(x / 3, y / 3, 41);
                if (d > 0.75f + noise * 0.25f) continue;

                // Motas sueltas: la mayor parte del suelo se sigue viendo debajo.
                float speck = PixelTextures.Hash(x, y, 43);
                if (speck > 0.5f && noise <= 0.86f) continue;

                Color color = noise > 0.86f && speck > 0.55f ? new Color(0.85f, 0.4f, 0.7f, 0.65f)
                    : noise > 0.55f ? new Color(0.3f, 0.62f, 0.34f, 0.4f)
                    : new Color(0.16f, 0.4f, 0.27f, 0.3f);
                c.Set(x, y, color);
            }
        }

        Texture2D texture = c.ToTexture(TextureWrapMode.Clamp);
        sporeSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
        return sporeSprite;
    }

    // --- Puntos de referencia y escupidores (en salas amplias) -----------------------------------

    // Nodos de sala de la red de waypoints, lejos de la entrada.
    static List<Vector3> Rooms(int minOpenness, float minFromEntrance)
    {
        List<Vector3> rooms = new List<Vector3>();
        foreach (WaypointNetwork.Node node in WaypointNetwork.Nodes)
        {
            if (node.openness >= minOpenness && Vector3.Distance(node.position, Entrance) >= minFromEntrance) rooms.Add(node.position);
        }

        return rooms;
    }

    // Escoge cada vez el candidato mas alejado de los ya elegidos, para repartirlos por toda la cueva.
    static bool TryFarthest(List<Vector3> candidates, List<Vector3> chosen, float minSpacing, out Vector3 best)
    {
        best = Vector3.zero;
        float bestScore = -1f;

        foreach (Vector3 candidate in candidates)
        {
            float nearest = Vector3.Distance(candidate, Entrance);
            foreach (Vector3 other in chosen) nearest = Mathf.Min(nearest, Vector3.Distance(candidate, other));

            if (nearest > bestScore)
            {
                bestScore = nearest;
                best = candidate;
            }
        }

        return bestScore >= minSpacing;
    }

    static List<Vector3> SpawnLandmarks(int count)
    {
        List<Vector3> chosen = new List<Vector3>();
        List<Vector3> rooms = Rooms(2, 10f);
        if (rooms.Count < count) rooms = Rooms(1, 8f);

        for (int i = 0; i < count; i++)
        {
            if (!TryFarthest(rooms, chosen, 5f, out Vector3 spot)) break;
            chosen.Add(spot);
            Landmark.Create(i, spot, root.transform);
        }

        return chosen;
    }

    static void SpawnSpitters(int count, List<Vector3> used)
    {
        if (count <= 0) return;

        List<Vector3> chosen = new List<Vector3>(used);
        List<Vector3> rooms = Rooms(2, 16f);
        if (rooms.Count == 0) rooms = Rooms(1, 14f);

        for (int i = 0; i < count; i++)
        {
            if (!TryFarthest(rooms, chosen, 4f, out Vector3 spot)) break;
            chosen.Add(spot);
            Spitter.Create(spot, root.transform);
        }
    }

    // Placas lejos de la entrada, pines repartidos y vetas pegadas a la roca.
    static void SpawnLoot(LevelDef level, List<Vector3> used)
    {
        List<Vector3> placed = new List<Vector3>(used);

        for (int i = 0; i < level.plates; i++)
        {
            if (!TryRandomSpot(18f, placed, 9f, out Vector3 spot) && !TryRandomSpot(10f, placed, 5f, out spot)) break;
            placed.Add(spot);
            LootPickup.Create(true, spot, root.transform);
        }

        WorldGenerator world = WorldGenerator.Instance;
        for (int i = 0; i < level.veins; i++)
        {
            bool found = false;
            Vector3 spot = Vector3.zero;

            for (int attempt = 0; attempt < 30 && !found; attempt++)
            {
                if (!TryRandomSpot(9f, placed, 7f, out spot)) break;
                found = !Pathfinder.Instance.IsWalkable(world.WorldToCoord(spot), 2);
            }

            if (!found) continue;
            placed.Add(spot);
            MineralVein.Create(spot, root.transform);
        }

        for (int i = 0; i < level.goldPins; i++)
        {
            if (!TryRandomSpot(7f, placed, 4f, out Vector3 spot)) break;
            placed.Add(spot);
            LootPickup.Create(false, spot, root.transform);
        }
    }

    static void SpawnCritters(int count)
    {
        List<Vector3> placed = new List<Vector3>();

        for (int i = 0; i < count; i++)
        {
            if (!TryRandomSpot(9f, placed, 9f, out Vector3 spot)) break;
            placed.Add(spot);
            GlowCritter.Create(spot, root.transform);
        }
    }
}

// Aviso con el consejo del nivel unos segundos despues de entrar (cuando ya paso el titulo).
public class LevelIntro : MonoBehaviour
{
    public LevelDef level;
    float showAt;
    bool shown;

    void Start()
    {
        showAt = Time.time + 6f;
    }

    void Update()
    {
        if (shown || level == null || Time.time < showAt) return;
        shown = true;
        ToolsHud.Toast(level.hint);
    }
}
