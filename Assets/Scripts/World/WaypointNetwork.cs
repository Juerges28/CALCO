using System.Collections.Generic;
using UnityEngine;

// Red de puntos de ruta de la cueva. Se coloca sobre el mapa generado: un nodo en el centro de cada sala amplia y
// otros repartidos por los pasillos, unidos entre si cuando se puede caminar de uno a otro sin pasar por un tercero.
// Las bestias la usan para comportarse distinto: rutas de ronda, puestos de guardia y rastreo tras perderte de vista.
// El A* de Pathfinder sigue encargandose de llegar de un nodo a otro; la red decide A DONDE ir.
public static class WaypointNetwork
{
    public class Node
    {
        public int id;
        public Vector2Int cell;
        public Vector3 position;
        public int openness;           // 1 = pasillo, 4 = sala grande
        public List<int> links = new List<int>();
        public List<int> linkCost = new List<int>();

        public bool IsRoom { get { return openness >= 3; } }
    }

    public static readonly List<Node> Nodes = new List<Node>();

    static readonly Vector2Int[] steps = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    const int RoomSpacing = 8;
    const int CorridorSpacing = 6;
    const int MaxNodes = 90;
    const int LinkSearchCells = 15;
    const int MaxLinksPerNode = 4;

    public static bool IsReady { get { return Nodes.Count > 0; } }

    // Reconstruye la red para el mapa actual (hay que llamarlo cada vez que se genera una cueva).
    public static void Rebuild()
    {
        Nodes.Clear();

        if (WorldGenerator.Instance == null || Pathfinder.Instance == null) return;

        WorldGenerator world = WorldGenerator.Instance;
        Pathfinder pathfinder = Pathfinder.Instance;
        int width = world.width;
        int height = world.height;

        List<Vector2Int> cells = new List<Vector2Int>();
        List<int> openness = new List<int>();

        for (int y = 1; y < height - 1; y++)
        {
            for (int x = 1; x < width - 1; x++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                if (!pathfinder.IsWalkable(cell)) continue;

                cells.Add(cell);
                openness.Add(Openness(pathfinder, cell));
            }
        }

        // Primero las salas (las celdas mas abiertas), luego se rellenan los huecos con nodos de pasillo.
        List<int> order = new List<int>();
        for (int i = 0; i < cells.Count; i++) order.Add(i);
        order.Sort((a, b) =>
        {
            int byOpen = openness[b].CompareTo(openness[a]);
            if (byOpen != 0) return byOpen;
            return PixelTextures.Hash(cells[a].x, cells[a].y, 7).CompareTo(PixelTextures.Hash(cells[b].x, cells[b].y, 7));
        });

        foreach (int i in order)
        {
            if (Nodes.Count >= MaxNodes) break;

            int spacing = openness[i] >= 3 ? RoomSpacing : CorridorSpacing;
            if (TooClose(cells[i], spacing)) continue;

            Nodes.Add(new Node
            {
                id = Nodes.Count,
                cell = cells[i],
                position = world.CoordToWorld(cells[i], 0f),
                openness = openness[i]
            });
        }

        LinkNodes(pathfinder, width, height);
    }

    // Mayor lado r tal que el cuadrado de (2r+1) celdas alrededor esta libre: mide lo amplio de la zona.
    static int Openness(Pathfinder pathfinder, Vector2Int cell)
    {
        int r = 1;
        while (r < 4 && pathfinder.IsWalkable(cell, r + 1)) r++;
        return r;
    }

    static bool TooClose(Vector2Int cell, int spacing)
    {
        foreach (Node node in Nodes)
        {
            if ((node.cell - cell).sqrMagnitude < spacing * spacing) return true;
        }

        return false;
    }

    // Une cada nodo con los vecinos alcanzables caminando (busqueda en anchura): asi un muro entre dos salas
    // cercanas no crea un enlace falso.
    static void LinkNodes(Pathfinder pathfinder, int width, int height)
    {
        Dictionary<Vector2Int, int> nodeAt = new Dictionary<Vector2Int, int>();
        foreach (Node node in Nodes) nodeAt[node.cell] = node.id;

        int[] distance = new int[width * height];

        foreach (Node node in Nodes)
        {
            for (int i = 0; i < distance.Length; i++) distance[i] = -1;

            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            queue.Enqueue(node.cell);
            distance[node.cell.y * width + node.cell.x] = 0;

            List<KeyValuePair<int, int>> found = new List<KeyValuePair<int, int>>();

            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                int d = distance[cell.y * width + cell.x];

                if (d > 0 && nodeAt.TryGetValue(cell, out int other))
                {
                    found.Add(new KeyValuePair<int, int>(other, d));
                    continue; // no se atraviesa un nodo: solo enlaza con el primero que encuentra por cada camino
                }

                if (d >= LinkSearchCells) continue;

                foreach (Vector2Int step in steps)
                {
                    Vector2Int next = cell + step;
                    if (next.x < 0 || next.x >= width || next.y < 0 || next.y >= height) continue;
                    if (distance[next.y * width + next.x] >= 0) continue;
                    if (!pathfinder.IsWalkable(next)) continue;

                    distance[next.y * width + next.x] = d + 1;
                    queue.Enqueue(next);
                }
            }

            found.Sort((a, b) => a.Value.CompareTo(b.Value));

            for (int i = 0; i < found.Count && node.links.Count < MaxLinksPerNode; i++)
            {
                AddLink(node, Nodes[found[i].Key], found[i].Value);
            }
        }
    }

    static void AddLink(Node a, Node b, int cost)
    {
        if (!a.links.Contains(b.id))
        {
            a.links.Add(b.id);
            a.linkCost.Add(cost);
        }

        if (!b.links.Contains(a.id))
        {
            b.links.Add(a.id);
            b.linkCost.Add(cost);
        }
    }

    // --- Consultas -----------------------------------------------------------------------------

    public static Node Nearest(Vector3 position)
    {
        Node best = null;
        float bestDistance = float.MaxValue;

        foreach (Node node in Nodes)
        {
            float d = (node.position - position).sqrMagnitude;
            if (d < bestDistance)
            {
                bestDistance = d;
                best = node;
            }
        }

        return best;
    }

    // Ruta de ronda: un paseo por el grafo sin volver sobre sus pasos, hasta cerrar un circuito corto.
    // Devuelve las posiciones en orden; la bestia las recorre una y otra vez (A* une cada par).
    public static List<Vector3> BuildRoute(Vector3 start, int stops)
    {
        List<Vector3> route = new List<Vector3>();
        Node current = Nearest(start);
        if (current == null) return route;

        int previous = -1;
        route.Add(current.position);

        for (int i = 1; i < stops; i++)
        {
            List<int> options = new List<int>();
            foreach (int link in current.links)
            {
                if (link != previous) options.Add(link);
            }

            if (options.Count == 0 && current.links.Count > 0) options.Add(current.links[0]);
            if (options.Count == 0) break;

            int next = options[Random.Range(0, options.Count)];
            previous = current.id;
            current = Nodes[next];
            route.Add(current.position);
        }

        return route;
    }

    // Puesto de guardia: la sala mas amplia dentro del radio indicado alrededor de un punto (o la mas cercana).
    public static Node BestRoomNear(Vector3 position, float radius)
    {
        Node best = null;
        float bestScore = float.MinValue;

        foreach (Node node in Nodes)
        {
            float d = Vector3.Distance(node.position, position);
            if (d > radius) continue;

            float score = node.openness * 10f - d;
            if (score > bestScore)
            {
                bestScore = score;
                best = node;
            }
        }

        return best ?? Nearest(position);
    }

    // Nodos vecinos de un nodo (para pasear alrededor de un puesto de guardia).
    public static List<Vector3> Around(Node node)
    {
        List<Vector3> points = new List<Vector3>();
        if (node == null) return points;

        points.Add(node.position);
        foreach (int link in node.links) points.Add(Nodes[link].position);
        return points;
    }

    // Los n nodos mas cercanos a un punto: donde buscar cuando se pierde el rastro de Tika.
    public static List<Vector3> NearestPoints(Vector3 position, int count)
    {
        List<Node> sorted = new List<Node>(Nodes);
        sorted.Sort((a, b) => (a.position - position).sqrMagnitude.CompareTo((b.position - position).sqrMagnitude));

        List<Vector3> points = new List<Vector3>();
        for (int i = 0; i < sorted.Count && i < count; i++) points.Add(sorted[i].position);
        return points;
    }

    // Un nodo cualquiera alejado de un punto: destino de las rondas largas del acechador.
    public static bool TryFarNode(Vector3 from, float minDistance, float maxDistance, out Vector3 result)
    {
        List<Node> candidates = new List<Node>();

        foreach (Node node in Nodes)
        {
            float d = Vector3.Distance(node.position, from);
            if (d >= minDistance && d <= maxDistance) candidates.Add(node);
        }

        if (candidates.Count == 0)
        {
            result = from;
            return false;
        }

        result = candidates[Random.Range(0, candidates.Count)].position;
        return true;
    }
}
