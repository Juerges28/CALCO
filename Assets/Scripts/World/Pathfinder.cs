using System.Collections.Generic;
using UnityEngine;

public class Pathfinder : MonoBehaviour
{
    public static Pathfinder Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public int clearance = 1;
    public int searchRadius = 6;
    public int randomPointTries = 30;

    static readonly Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    class MinHeap
    {
        List<int> nodes = new List<int>();
        List<int> priorities = new List<int>();

        public int Count
        {
            get { return nodes.Count; }
        }

        public void Push(int node, int priority)
        {
            nodes.Add(node);
            priorities.Add(priority);

            int child = nodes.Count - 1;
            while (child > 0)
            {
                int parentIndex = (child - 1) / 2;
                if (priorities[parentIndex] <= priorities[child])
                    break;

                Swap(parentIndex, child);
                child = parentIndex;
            }
        }

        public int Pop()
        {
            int top = nodes[0];
            int last = nodes.Count - 1;

            nodes[0] = nodes[last];
            priorities[0] = priorities[last];
            nodes.RemoveAt(last);
            priorities.RemoveAt(last);

            int parentIndex = 0;
            while (true)
            {
                int left = parentIndex * 2 + 1;
                int right = left + 1;
                int smallest = parentIndex;

                if (left < nodes.Count && priorities[left] < priorities[smallest])
                    smallest = left;
                if (right < nodes.Count && priorities[right] < priorities[smallest])
                    smallest = right;
                if (smallest == parentIndex)
                    break;

                Swap(parentIndex, smallest);
                parentIndex = smallest;
            }

            return top;
        }

        void Swap(int a, int b)
        {
            int node = nodes[a];
            nodes[a] = nodes[b];
            nodes[b] = node;

            int priority = priorities[a];
            priorities[a] = priorities[b];
            priorities[b] = priority;
        }
    }

    public bool IsWalkable(Vector2Int cell)
    {
        return IsWalkable(cell, clearance);
    }

    // Con un margen mayor solo pasan los cuerpos grandes por zonas amplias: un bruto no cabe por un tunel estrecho.
    public bool IsWalkable(Vector2Int cell, int clearance)
    {
        int[,] map = WorldGenerator.Instance.GetMap();
        int width = WorldGenerator.Instance.width;
        int height = WorldGenerator.Instance.height;

        for (int dx = -clearance; dx <= clearance; dx++)
        {
            for (int dy = -clearance; dy <= clearance; dy++)
            {
                int nx = cell.x + dx;
                int ny = cell.y + dy;

                if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                    return false;

                if (map[nx, ny] != 0 || TerrainCosts.IsBlocked(nx, ny))
                    return false;
            }
        }

        return true;
    }

    public bool TryGetNearestWalkable(Vector2Int cell, out Vector2Int result)
    {
        return TryGetNearestWalkable(cell, out result, clearance);
    }

    public bool TryGetNearestWalkable(Vector2Int cell, out Vector2Int result, int clearance)
    {
        cell.x = Mathf.Clamp(cell.x, 0, WorldGenerator.Instance.width - 1);
        cell.y = Mathf.Clamp(cell.y, 0, WorldGenerator.Instance.height - 1);

        for (int r = 0; r <= searchRadius; r++)
        {
            for (int dx = -r; dx <= r; dx++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r)
                        continue;

                    Vector2Int candidate = new Vector2Int(cell.x + dx, cell.y + dy);
                    if (IsWalkable(candidate, clearance))
                    {
                        result = candidate;
                        return true;
                    }
                }
            }
        }

        result = cell;
        return false;
    }

    public bool TryGetRandomPoint(Vector3 center, float radius, out Vector3 point)
    {
        for (int i = 0; i < randomPointTries; i++)
        {
            Vector2 offset = Random.insideUnitCircle * radius;
            Vector3 candidate = center + new Vector3(offset.x, 0, offset.y);
            Vector2Int cell = WorldGenerator.Instance.WorldToCoord(candidate);

            if (IsWalkable(cell))
            {
                point = WorldGenerator.Instance.CoordToWorld(cell, 0);
                return true;
            }
        }

        point = center;
        return false;
    }

    public List<Vector3> FindPath(Vector3 from, Vector3 to)
    {
        return FindPath(from, to, clearance);
    }

    // Distancia recorrida por el camino (en metros), o -1 si no hay camino.
    public static float PathLength(List<Vector3> path)
    {
        if (path == null || path.Count == 0) return -1f;

        float length = 0f;
        for (int i = 1; i < path.Count; i++) length += Vector3.Distance(path[i - 1], path[i]);
        return length;
    }

    public List<Vector3> FindPath(Vector3 from, Vector3 to, int clearance)
    {
        return Search(from, to, clearance, true, null);
    }

    // La busqueda completa. Sin heuristica es Dijkstra (mismo costo de camino, muchas mas celdas exploradas);
    // en `visited`, si se pasa, quedan las celdas expandidas en orden (para dibujarlas en el modo demostracion).
    public List<Vector3> Search(Vector3 from, Vector3 to, int clearance, bool useHeuristic, List<Vector2Int> visited)
    {
        WorldGenerator world = WorldGenerator.Instance;
        int width = world.width;
        int height = world.height;

        if (!TryGetNearestWalkable(world.WorldToCoord(from), out Vector2Int start, clearance))
            return null;
        if (!TryGetNearestWalkable(world.WorldToCoord(to), out Vector2Int goal, clearance))
            return null;

        int total = width * height;
        int[] gScore = new int[total];
        int[] cameFrom = new int[total];
        bool[] closed = new bool[total];

        for (int i = 0; i < total; i++)
        {
            gScore[i] = int.MaxValue;
            cameFrom[i] = -1;
        }

        int startIndex = start.y * width + start.x;
        int goalIndex = goal.y * width + goal.x;

        MinHeap open = new MinHeap();
        gScore[startIndex] = 0;
        open.Push(startIndex, useHeuristic ? Heuristic(start, goal) : 0);

        while (open.Count > 0)
        {
            int current = open.Pop();

            if (closed[current])
                continue;
            closed[current] = true;
            if (visited != null) visited.Add(new Vector2Int(current % width, current / width));

            if (current == goalIndex)
                return BuildPath(cameFrom, goalIndex, width);

            int cx = current % width;
            int cy = current / width;

            foreach (Vector2Int dir in directions)
            {
                int nx = cx + dir.x;
                int ny = cy + dir.y;

                if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                    continue;

                int neighbour = ny * width + nx;
                if (closed[neighbour])
                    continue;

                Vector2Int neighbourCell = new Vector2Int(nx, ny);
                if (!IsWalkable(neighbourCell, clearance))
                    continue;

                // Entrar en una celda cuesta 1, mas lo que anada el terreno (esporas): el camino barato las rodea.
                int tentative = gScore[current] + 1 + TerrainCosts.Cost(nx, ny);
                if (tentative < gScore[neighbour])
                {
                    gScore[neighbour] = tentative;
                    cameFrom[neighbour] = current;
                    open.Push(neighbour, tentative + (useHeuristic ? Heuristic(neighbourCell, goal) : 0));
                }
            }
        }

        return null;
    }

    // Suavizado ("tirar de la cuerda"): salta los nodos intermedios mientras haya paso recto y limpio entre dos puntos,
    // asi el recorrido deja de ser en escalera de 90 grados.
    public List<Vector3> Smooth(List<Vector3> path, int clearance)
    {
        if (path == null || path.Count < 3) return path;

        List<Vector3> result = new List<Vector3> { path[0] };
        int anchor = 0;

        for (int i = 2; i < path.Count; i++)
        {
            if (ClearLine(path[anchor], path[i], clearance)) continue;

            anchor = i - 1;
            result.Add(path[anchor]);
        }

        result.Add(path[path.Count - 1]);
        return result;
    }

    bool ClearLine(Vector3 a, Vector3 b, int clearance)
    {
        int steps = Mathf.CeilToInt(Vector3.Distance(a, b) / 0.25f);

        for (int i = 0; i <= steps; i++)
        {
            Vector2Int cell = WorldGenerator.Instance.WorldToCoord(Vector3.Lerp(a, b, steps == 0 ? 0f : i / (float)steps));
            if (!IsWalkable(cell, clearance) || TerrainCosts.Cost(cell.x, cell.y) > 0) return false;
        }

        return true;
    }

    int Heuristic(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    List<Vector3> BuildPath(int[] cameFrom, int goalIndex, int width)
    {
        List<Vector3> path = new List<Vector3>();
        int current = goalIndex;

        while (current != -1)
        {
            Vector2Int cell = new Vector2Int(current % width, current / width);
            path.Add(WorldGenerator.Instance.CoordToWorld(cell, 0));
            current = cameFrom[current];
        }

        path.Reverse();
        return path;
    }
}
