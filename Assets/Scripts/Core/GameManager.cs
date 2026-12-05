using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public GameObject player;
    public GameObject enemy;
    public CinemachineCamera freecamera;

    public int enemies;
    public float minSpawnDistance = 15f;
    public float minEnemySeparation = 10f;

    // Tope de bestias vivas a la vez (contando refuerzos). Las cuevas grandes admiten mas.
    public int MaxAliveEnemies { get { return Levels.Current.roster.Length + 3; } }

    static readonly Vector2Int[] steps = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    struct SpawnCandidate
    {
        public Vector2Int cell;
        public int pathDistance;
    }

    GameObject playerInstance;
    List<GameObject> enemyInstances = new List<GameObject>();

    void OnEnable()
    {
        WorldRenderer.MapRendered += OnMapRendered;
    }

    void OnDisable()
    {
        WorldRenderer.MapRendered -= OnMapRendered;
    }

    void OnMapRendered()
    {
        // Capa de costos y bloqueos limpia antes de que nadie calcule caminos.
        TerrainCosts.Reset(WorldGenerator.Instance.width, WorldGenerator.Instance.height);
        RockThreat.Clear();

        SpawnPlayer();
        SpawnEnemies();
        BatSwarm.Respawn();
        RockPickup.SpawnPiles(6);
        PerkAltar.SpawnAltars(3);
        BiomeDecor.Spawn(RunState.CurrentBiome);
        LevelFeatures.Spawn(Levels.Current);
    }

    void SpawnPlayer()
    {
        Transform sp = WorldRenderer.Instance.PlayerSpawn;

        if (playerInstance == null)
        {
            playerInstance = Instantiate(player, sp.position, sp.rotation);
            freecamera.Follow = playerInstance.transform;
            return;
        }

        CharacterController playerController = playerInstance.GetComponent<CharacterController>();
        Vector3 previousPosition = playerInstance.transform.position;

        playerController.enabled = false;
        playerInstance.transform.SetPositionAndRotation(sp.position, sp.rotation);
        playerController.enabled = true;

        freecamera.OnTargetObjectWarped(playerInstance.transform, sp.position - previousPosition);
    }

    void SpawnEnemies()
    {
        Vector3 origin = WorldRenderer.Instance.PlayerSpawn.position;

        // Red de puntos de ruta de esta cueva: patrullas, puestos de guardia y rastreo de las bestias.
        WaypointNetwork.Rebuild();

        List<SpawnCandidate> candidates = ReachableSpawnCells(origin);
        List<Vector3> placed = new List<Vector3>();
        List<GameObject> updated = new List<GameObject>();
        HashSet<GameObject> reused = new HashSet<GameObject>();

        // Las bestias del nivel, mas las que anada el contrato.
        BeastFactory.ResetCounts();
        int totalEnemies = Mathf.Min(MaxAliveEnemies, Levels.Current.roster.Length + RunState.ExtraEnemies);
        for (int e = 0; e < totalEnemies; e++)
        {
            if (!TryGetEnemySpawn(candidates, placed, out Vector3 position))
            {
                Debug.LogWarning("El mapa no tiene espacio alcanzable para el enemigo " + e);
                continue;
            }

            placed.Add(position);
            GameObject instance = e < enemyInstances.Count ? enemyInstances[e] : null;
            if (instance == null)
            {
                instance = Instantiate(enemy, position, Quaternion.identity);
            }
            else
            {
                CharacterController controller = instance.GetComponent<CharacterController>();
                if (controller != null) controller.enabled = false;
                instance.transform.SetPositionAndRotation(position, Quaternion.identity);
                if (controller != null) controller.enabled = true;
                NPCMovement movement = instance.GetComponent<NPCMovement>();
                if (movement != null) movement.ResetForNewMap();
            }

            BeastFactory.Dress(instance, BeastFactory.Pick(false));

            updated.Add(instance);
            reused.Add(instance);
        }

        foreach (GameObject old in enemyInstances)
            if (old != null && !reused.Contains(old)) Destroy(old);
        enemyInstances = updated;
    }

    // Refuerzos que llegan cuando sube la alerta: aparecen lejos de Tika, por el camino mas largo.
    public void SpawnReinforcements(int count)
    {
        if (playerInstance == null || enemy == null) return;

        List<SpawnCandidate> candidates = ReachableSpawnCells(playerInstance.transform.position);
        List<Vector3> placed = new List<Vector3>();
        int alive = 0;
        foreach (GameObject existing in enemyInstances)
        {
            if (existing == null) continue;
            placed.Add(existing.transform.position);
            alive++;
        }

        // Los refuerzos respetan el tope: no se llena la cueva por mucho que suba la alerta.
        count = Mathf.Min(count, MaxAliveEnemies - alive);

        for (int i = 0; i < count; i++)
        {
            if (!TryGetEnemySpawn(candidates, placed, out Vector3 position)) continue;

            placed.Add(position);
            GameObject spawned = Instantiate(enemy, position, Quaternion.identity);
            BeastFactory.Dress(spawned, BeastFactory.Pick(true));
            enemyInstances.Add(spawned);
        }
    }

    // Una busqueda completa evita que un enemigo falte solo porque 200 intentos aleatorios
    // no encontraron una celda valida en una cueva estrecha.
    List<SpawnCandidate> ReachableSpawnCells(Vector3 origin)
    {
        int width = WorldGenerator.Instance.width;
        int height = WorldGenerator.Instance.height;
        List<SpawnCandidate> candidates = new List<SpawnCandidate>();
        if (!Pathfinder.Instance.TryGetNearestWalkable(WorldGenerator.Instance.WorldToCoord(origin), out Vector2Int start))
            return candidates;

        int[,] distance = new int[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                distance[x, y] = -1;

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        distance[start.x, start.y] = 0;

        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            candidates.Add(new SpawnCandidate { cell = cell, pathDistance = distance[cell.x, cell.y] });

            foreach (Vector2Int step in steps)
            {
                Vector2Int next = cell + step;
                if (next.x < 0 || next.x >= width || next.y < 0 || next.y >= height) continue;
                if (distance[next.x, next.y] >= 0 || !Pathfinder.Instance.IsWalkable(next)) continue;
                distance[next.x, next.y] = distance[cell.x, cell.y] + 1;
                queue.Enqueue(next);
            }
        }

        return candidates;
    }

    bool TryGetEnemySpawn(List<SpawnCandidate> candidates, List<Vector3> placed, out Vector3 position)
    {
        for (int pass = 0; pass < 3; pass++)
        {
            float minDistance = pass == 0 ? minSpawnDistance : pass == 1 ? Mathf.Max(10f, minSpawnDistance * 0.7f) : 6f;
            float separation = pass == 0 ? minEnemySeparation : pass == 1 ? Mathf.Max(6f, minEnemySeparation * 0.7f) : 4f;
            float bestScore = float.NegativeInfinity;
            Vector3 best = Vector3.zero;

            foreach (SpawnCandidate cell in candidates)
            {
                if (cell.pathDistance < minDistance) continue;
                Vector3 candidate = WorldGenerator.Instance.CoordToWorld(cell.cell, 1f);
                if (TooCloseToOthers(candidate, placed, separation)) continue;

                float score = cell.pathDistance + Random.value * 3f;
                if (score <= bestScore) continue;
                bestScore = score;
                best = candidate;
            }

            if (bestScore > float.NegativeInfinity)
            {
                position = best;
                return true;
            }
        }

        position = Vector3.zero;
        return false;
    }

    bool TooCloseToOthers(Vector3 candidate, List<Vector3> placed, float separation)
    {
        foreach (Vector3 other in placed)
        {
            if (Vector3.Distance(candidate, other) < separation) return true;
        }
        return false;
    }
}
