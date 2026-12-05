
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
[DefaultExecutionOrder(-100)]
public class WorldGenerator : MonoBehaviour
{    
    public static WorldGenerator Instance { get; private set; }
    
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Contratos: "Gran galeria" agranda la cueva; "Cueva del dia" fija la semilla. Awake corre antes que el resto.
        if (RunState.MapSize > 0)
        {
            width = RunState.MapSize;
            height = RunState.MapSize;
        }

        if (RunState.FixedSeed != null)
        {
            seed = RunState.FixedSeed;
            useRandomSeed = false;
            randomizeEveryRun = false;
        }
    }

    public int width;
    public int height;
    public float scale;
    public float offsetX;
    public float offsetY;
    [Range(0, 1)]
    public float threshold = 0.5f;

    public string seed;
    public bool useRandomSeed;

    // Si esta activo, cada expedicion genera una cueva nueva (se ignora la semilla fija de la escena).
    public bool randomizeEveryRun = true;
    public float radius;

    [Header("Rules")]
    public int smoothingIterations = 5;
    public int birthLimit = 4;
    public int deathLimit = 3;

    int[,] map;
    int[,] regionMap;
    int regionIndex;
    int[] parent;
    List<List<Vector2Int>> borderCells;
    public int digwidth;
    
    public enum Side
    {
        Up,
        Left,
        Right,
        Down
    }

    public Side entranceSide { get; private set; }
    public Vector2Int entrancePoint { get; private set; }

    System.Random pseudoRandom;

    void Start()
    {
        if (randomizeEveryRun && RunState.FixedSeed == null) useRandomSeed = true;

        radius = Mathf.Min(width, height) / 2f;
        radius -= radius * 0.1f;
        GenerateMap();        
    }

    void GenerateMap()
    {
        map = new int[width, height];
        RandomFillMap();

        for (int i = 0; i < smoothingIterations; i++)
        {
            SmoothMap();
        }

        EnsurePlayableArea();
        SealBoundary();

        FloodFill();
        SectionFusion();
        ChooseEntrance();
        ConnectEntrance();
        FloodFill();
        EnsureWideConnectivity();

    }

    // La fusion de regiones une el suelo celda a celda, pero un cuello de 1 o 2 celdas no deja pasar a nadie: el A*
    // necesita 3x3 libres. Aqui se ensanchan esos cuellos hasta que todas las zonas caminables quedan unidas.
    void EnsureWideConnectivity()
    {
        for (int pass = 0; pass < 24; pass++)
        {
            List<List<Vector2Int>> regions = WideRegions();
            regions.RemoveAll(region => region.Count < 4);
            if (regions.Count < 2) return;

            regions.Sort((a, b) => b.Count.CompareTo(a.Count));

            // Une la zona mas grande con la que tenga mas cerca.
            Vector2Int from = regions[0][0];
            Vector2Int to = regions[1][0];
            int best = int.MaxValue;

            for (int i = 1; i < regions.Count; i++)
            {
                foreach (Vector2Int a in regions[0])
                {
                    foreach (Vector2Int b in regions[i])
                    {
                        int distance = (a - b).sqrMagnitude;
                        if (distance >= best) continue;

                        best = distance;
                        from = a;
                        to = b;
                    }
                }
            }

            CarveWide(from, to, 2);
        }
    }

    bool IsWide(int x, int y)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                int nx = x + dx;
                int ny = y + dy;
                if (nx < 0 || nx >= width || ny < 0 || ny >= height || map[nx, ny] != 0) return false;
            }
        }

        return true;
    }

    // Zonas conectadas de celdas con espacio suficiente alrededor.
    List<List<Vector2Int>> WideRegions()
    {
        List<List<Vector2Int>> regions = new List<List<Vector2Int>>();
        bool[,] seen = new bool[width, height];
        Vector2Int[] steps = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (seen[x, y] || !IsWide(x, y)) continue;

                List<Vector2Int> region = new List<Vector2Int>();
                Queue<Vector2Int> queue = new Queue<Vector2Int>();
                queue.Enqueue(new Vector2Int(x, y));
                seen[x, y] = true;

                while (queue.Count > 0)
                {
                    Vector2Int cell = queue.Dequeue();
                    region.Add(cell);

                    foreach (Vector2Int step in steps)
                    {
                        Vector2Int next = cell + step;
                        if (next.x < 0 || next.x >= width || next.y < 0 || next.y >= height) continue;
                        if (seen[next.x, next.y] || !IsWide(next.x, next.y)) continue;

                        seen[next.x, next.y] = true;
                        queue.Enqueue(next);
                    }
                }

                regions.Add(region);
            }
        }

        return regions;
    }

    // Excava un pasillo de lado 2r+1 entre dos celdas sin romper el borde del mapa.
    void CarveWide(Vector2Int a, Vector2Int b, int r)
    {
        int steps = Mathf.Max(1, Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y)));

        for (int i = 0; i <= steps; i++)
        {
            Vector2Int center = Vector2Int.RoundToInt(Vector2.Lerp(a, b, i / (float)steps));

            for (int dx = -r; dx <= r; dx++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    int x = center.x + dx;
                    int y = center.y + dy;
                    if (x > 0 && x < width - 1 && y > 0 && y < height - 1) map[x, y] = 0;
                }
            }
        }
    }

    void EnsurePlayableArea()
    {
        int open = 0;
        int room = 0;
        for (int x = 1; x < width - 1; x++)
        {
            for (int y = 1; y < height - 1; y++)
            {
                if (map[x, y] != 0) continue;
                open++;
                bool clear = true;
                for (int dx = -1; dx <= 1 && clear; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        if (map[x + dx, y + dy] != 0) { clear = false; break; }
                if (clear) room++;
            }
        }

        if (open >= 100 && room >= 20) return;

        int cx = width / 2, cy = height / 2;
        for (int x = Mathf.Max(1, cx - 5); x <= Mathf.Min(width - 2, cx + 5); x++)
            for (int y = Mathf.Max(1, cy - 5); y <= Mathf.Min(height - 2, cy + 5); y++)
                map[x, y] = 0;
    }

    void SealBoundary()
    {
        for (int x = 0; x < width; x++)
        {
            map[x, 0] = 1;
            map[x, height - 1] = 1;
        }
        for (int y = 0; y < height; y++)
        {
            map[0, y] = 1;
            map[width - 1, y] = 1;
        }
    }

    void FloodFill()
    {
        regionIndex = 1;
        Queue<Vector2Int > query = new Queue<Vector2Int>();
        regionMap = new int[width , height];
        borderCells = new List<List<Vector2Int>>();
        borderCells.Add(new List<Vector2Int>());

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if(map[x, y] == 0 && regionMap[x, y] == 0)
                {
                    query.Enqueue(new Vector2Int(x,y));
                    regionMap[x, y] = regionIndex;
                    borderCells.Add(new List<Vector2Int>());
                    while(query.Count > 0)
                    {
                        Vector2Int actual = query.Dequeue();
                        regionMap[actual.x, actual.y] = regionIndex;
                        bool border = false;

                        for(int i = -1; i <= 1; i = i + 2)
                        {
                            if(actual.x + i < width && actual.x + i >= 0)
                            {
                                if (map[actual.x + i, actual.y] == 0 && regionMap[actual.x + i, actual.y] == 0)
                                {
                                    regionMap[actual.x + i, actual.y] = regionIndex;
                                    query.Enqueue(new Vector2Int(actual.x+i,actual.y));
                                }
                                if (map[actual.x + i, actual.y] == 1)
                                {
                                    border = true;
                                }
                            }                            
                        }
                        for(int j = -1; j <= 1; j = j + 2)
                        {
                            if(actual.y + j < height && actual.y + j >= 0)
                            {
                                if (map[actual.x, actual.y + j] == 0 && regionMap[actual.x, actual.y + j] == 0)
                                {
                                    regionMap[actual.x, actual.y + j] = regionIndex;
                                    query.Enqueue(new Vector2Int(actual.x,actual.y+j));
                                }
                                if (map[actual.x, actual.y + j] == 1)
                                {
                                    border = true;
                                }
                            }                            
                        }
                        if (border)
                        {
                            borderCells[regionIndex].Add(new Vector2Int(actual.x,actual.y));
                        }
                    }
                    regionIndex++;
                }
            }        
        }
        Debug.Log(regionIndex);
    }

    struct RegionEdge
    {
        public int regionA;
        public int regionB;
        public float distance;
        public Vector2Int cellA;
        public Vector2Int cellB;
    }

    void SectionFusion()
    {
        parent = new int[regionIndex];
        for (int i = 1; i <= regionIndex -1; i++)
        {
            parent[i] = i;
        }

        List<RegionEdge> edges = new List<RegionEdge>();

        for (int regionA = 1; regionA < regionIndex; regionA++)
        {
            for (int regionB = regionA + 1; regionB < regionIndex; regionB++)
            {
                float bestDistance = float.MaxValue;
                Vector2Int bestCellA = Vector2Int.zero;
                Vector2Int bestCellB = Vector2Int.zero;

                foreach (Vector2Int cellA in borderCells[regionA])
                {
                    foreach (Vector2Int cellB in borderCells[regionB])
                    {
                        float dist = Vector2.Distance(cellA, cellB);
                        
                        if (dist < bestDistance)
                        {
                            bestDistance = dist;
                            bestCellA = cellA;
                            bestCellB = cellB;
                        }
                    }
                }

                RegionEdge actual = new RegionEdge
                {
                    regionA = regionA,
                    regionB = regionB,
                    distance = bestDistance,
                    cellA = bestCellA,
                    cellB = bestCellB
                };                

                edges.Add(actual);
            }
        }

        edges = edges.OrderBy(e => e.distance).ToList();

        List<RegionEdge> chosenEdges = new List<RegionEdge>();

        foreach (RegionEdge edge in edges)
        {
            if (Find(edge.regionA) != Find(edge.regionB))
            {
                Union(edge.regionA, edge.regionB);
                chosenEdges.Add(edge);
            }
        }
        
        foreach (RegionEdge edge in chosenEdges)
        {
            CavePassage(edge.cellA, edge.cellB);
        }

    }

    void CavePassage(Vector2Int a, Vector2Int b)
    {
        int steps = Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));

        // Se excavan ambos extremos. Antes la boca inicial quedaba como pared y podia
        // dejar al jugador y a los enemigos buscando camino desde una celda cerrada.
        for (int i = 0; i <= steps; i++)
        {
            float t = steps == 0 ? 0f : i / (float)steps;
            Vector2Int roundCell = Vector2Int.RoundToInt(Vector2.Lerp(a, b, t));

            for (int d = -digwidth; d <= digwidth; d++)
            {
                for (int e = -digwidth; e <= digwidth; e++)
                {
                    int cx = roundCell.x + d;
                    int cy = roundCell.y + e;

                    if (cx < 0 || cx >= width || cy < 0 || cy >= height)
                        continue;

                    map[cx, cy] = 0;
                }
            }
        }
    }

    int Find(int i)
    {
        if (parent[i] == i)
        {
            return i;
        }
        else
        {
            return Find(parent[i]);
        }
    }

    void Union(int a, int b)
    {
        parent[Find(a)] = Find(b);
    }

    void RandomFillMap()
    {
        if (useRandomSeed)
        {
            seed = System.DateTime.Now.Ticks.ToString();
        }

        pseudoRandom = new System.Random(seed.GetHashCode());
        
        // Con semilla fija los desplazamientos tambien salen de la semilla (si no, la cueva seria siempre la misma).
        if (useRandomSeed || RunState.FixedSeed != null)
        {
            offsetX = pseudoRandom.Next(0, 999999);
            offsetY = pseudoRandom.Next(0, 999999);            
        }

        Vector2 center = new Vector2(width / 2f, height / 2f);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (x == 0 || x == width - 1 || y == 0 || y == height - 1)
                {
                    map[x, y] = 1;
                }
                
                float xCoord = (float)x / width * scale + offsetX;
                float yCoord = (float)y / height * scale + offsetY;
                float sample = Mathf.PerlinNoise(xCoord, yCoord);

                float distanceFromCenter = Vector2.Distance(new Vector2(x, y), center);

                if (distanceFromCenter > radius)
                {
                    map[x, y] = 1;
                }
                else
                {
                    map[x, y] = (sample > threshold) ? 0 : 1;
                }
            }
        }

    }

    void SmoothMap()
    {
        int[,] old = (int[,])map.Clone();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                int neighbourWallTiles = GetSurroundingWallCount(x, y, width, height, old);

                if (old[x,y] == 1)
                    map[x,y] = (neighbourWallTiles < deathLimit) ? 0 : 1;
                else
                    map[x,y] = (neighbourWallTiles > birthLimit) ? 1 : 0;

            }
        }
    }

    static int GetSurroundingWallCount(int gridX, int gridY, int width, int height, int[,] map)
    {
        int wallCount = 0;
        for (int neighbourX = gridX - 1; neighbourX <= gridX + 1; neighbourX++)
        {
            for (int neighbourY = gridY - 1; neighbourY <= gridY + 1; neighbourY++)
            {
                if (neighbourX >= 0 && neighbourX < width && neighbourY >= 0 && neighbourY < height)
                {
                    if (neighbourX != gridX || neighbourY != gridY)
                    {
                        wallCount += map[neighbourX, neighbourY];
                    }
                }
                else
                {
                    wallCount++;
                }
            }
        }

        return wallCount;
    }

    public int[,] GetMap()
    {
        return map;
    }

    public void Regenerate()
    {
        GenerateMap();
        Debug.Log(seed);
    }

    public Vector2Int GetDimensions()
    {
        return new Vector2Int(width,height);
    }

    void DebugAllCells()
    {
        string matriz = "";

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                matriz += map[x, y] + " ";
            }

            matriz += "\n";
        }

        Debug.Log(matriz);
    }

    // public bool RenderedBorder(Vector2Int cell)
    // {
    //     if (map[cell.x, cell.y] != 1)
    //         return false;

    //     for (int dx = -1; dx <= 1; dx++)
    //     {
    //         for (int dy = -1; dy <= 1; dy++)
    //         {
    //             if (dx == 0 && dy == 0)
    //                 continue;

    //             int nx = cell.x + dx;
    //             int ny = cell.y + dy;

    //             if (nx < 0 || nx >= width || ny < 0 || ny >= height)
    //                 continue;

    //             if (map[nx, ny] == 0)
    //                 return true;
    //         }
    //     }

    //     return false;
    // }

    public Vector3 CoordToWorld(Vector2Int coords, float y)
    {   
        return new Vector3(-width / 2f + coords.x + 0.5f, y, -height / 2f + coords.y + 0.5f);
    }
    
    public Vector2Int WorldToCoord(Vector3 world)
    {
        return new Vector2Int(Mathf.FloorToInt(world.x + width / 2f), Mathf.FloorToInt(world.z + height / 2f));
    }

    void ChooseEntrance()
    {
        int dir = pseudoRandom.Next(1, 5);
        Vector2Int point = entrancePoint;
        switch (dir)
        {
            case 1:
                entranceSide = Side.Up;
                point.x = width/2;
                point.y = height-1;
                break;
            case 2:
                entranceSide = Side.Left;
                point.x = 0;
                point.y = height/2;
                break;
            case 3:
                entranceSide = Side.Right;
                point.x = width-1;
                point.y = height/2;
                break;
            case 4:
                entranceSide = Side.Down;
                point.x = width/2;
                point.y = 0;
                break;
        }
        entrancePoint = point;
    }

    void ConnectEntrance()
    {
        float bestDistance = float.MaxValue;
        Vector2Int bestCell = entrancePoint;
        foreach (Vector2Int border in borderCells[1])
        {
            float dist = Vector2.Distance(entrancePoint, border);
            
            if (dist < bestDistance)
            {
                bestDistance = dist;
                bestCell = border;
            }
        }
        CavePassage(entrancePoint, bestCell);
    }

    void OnDrawGizmos()
    {
        Gizmos.DrawCube(CoordToWorld(entrancePoint, 0), new Vector3(1,1,1));       
    }
}
