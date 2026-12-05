using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class WorldRenderer : MonoBehaviour
{
    public static WorldRenderer Instance { get; private set; }
    
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        CaveVisuals.SetBiome(RunState.CurrentBiome);
        CaveVisuals.Init(wallsMesh != null ? wallsMesh.GetComponent<MeshRenderer>() : null);
        ApplyMaterials();
    }

    // public GameObject wall;
    public GameObject floor;
    public GameObject mapParent;
    public GameObject Spawn;

    [Header("Malla de la cueva")]
    public float wallHeight = 3.5f;
    // Altura con la que se DIBUJAN los muros. Con 3.5 m y la camara inclinada, cada muro cercano tapaba 2.5 m de suelo
    // y los pasillos parecian estrechos. Las colisiones (rocas, vision) siguen usando wallHeight.
    public float visualWallHeight = 2f;
    Mesh wallCollision;
    public int roofPadding = 20;
    public int entranceClearRadius = 10;
    public MeshFilter roofMesh;
    public MeshFilter wallsMesh;
    public MeshCollider wallsMeshCollider;
    public Transform PlayerSpawn { get; private set; }
    public static event System.Action MapRendered;

    // Techo invisible a la altura de los muros: sin el, una roca lanzada en arco pasaba por encima de las paredes
    // y caia en otra zona de la cueva. Las paredes no tienen techo propio sobre el suelo, asi que es una losa unica.
    void BuildCeiling(int width, int height)
    {
        GameObject ceiling = new GameObject("Ceiling");
        ceiling.transform.SetParent(mapParent.transform, false);
        ceiling.transform.position = new Vector3(0f, wallHeight + 0.5f, 0f);
        ceiling.AddComponent<BoxCollider>().size = new Vector3(width, 1f, height);
    }

    void ApplyMaterials()
    {
        if (wallsMesh != null)
        {
            MeshRenderer walls = wallsMesh.GetComponent<MeshRenderer>();
            if (walls != null) walls.sharedMaterial = CaveVisuals.Wall;
        }

        if (roofMesh != null)
        {
            MeshRenderer roof = roofMesh.GetComponent<MeshRenderer>();
            if (roof != null)
            {
                roof.sharedMaterial = CaveVisuals.Roof;
                roof.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }

    // Atajo de depuracion: antes era la tecla Interact (E), que ahora gira la camara.
    void Update()
    {
        if (!UIManager.uiOpen && Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame)
        {
            WorldGenerator.Instance.Regenerate();
            NewMap();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClickSound();
        }
    }

    void Start()
    {
        NewMap();
    }

    public void NewMap()
    {
        ClearChildren();
        RenderMap(WorldGenerator.Instance.GetMap());
        MapRendered?.Invoke();
    }

    // El Motor cambio la rejilla: se rehacen muros, techo y colisiones sin tocar el resto de la cueva.
    public void Reshape()
    {
        int[,] map = WorldGenerator.Instance.GetMap();
        RoofMaker(map);
        WallsMaker(map);
        Physics.SyncTransforms();
    }

    void RenderMap(int[,] map)
    {
        int width = map.GetLength(0);
        int height = map.GetLength(1);

        if (map != null)
        {
            // int counter = 0;

            // for (int x = 0; x < width; x++)
            // {
            //     for (int y = 0; y < height; y++)
            //     {
            //         if (WorldGenerator.Instance.RenderedBorder(new Vector2Int(x, y)))
            //         {
            //             Vector3 poss = WorldGenerator.Instance.CoordToWorld(new Vector2Int(x,y), 1);
            //             Instantiate(wall, poss, Quaternion.identity, mapParent.transform);
            //             counter++;
            //         }
            //     }
            // }

            // Debug.Log("Paredes renderizadas: " + counter);

            RoofMaker(map);
            WallsMaker(map);
            BuildCeiling(width, height);
            GameObject f = Instantiate(floor, transform.position, Quaternion.identity, mapParent.transform);
            f.transform.localScale = new Vector3(width * 0.1f, 1, height * 0.1f);

            MeshRenderer floorRenderer = f.GetComponent<MeshRenderer>();
            if (floorRenderer != null) floorRenderer.sharedMaterial = CaveVisuals.FloorPlane(width, height);
            
            Vector3 inward = Vector3.zero; 
            switch (WorldGenerator.Instance.entranceSide)
            {
                case WorldGenerator.Side.Up:
                    inward = Vector3.back;
                    break;
                case WorldGenerator.Side.Left:
                    inward = Vector3.right;
                    break;
                case WorldGenerator.Side.Right:
                    inward = Vector3.left;
                    break;
                case WorldGenerator.Side.Down:
                    inward = Vector3.forward;
                    break;
            }
            Quaternion rot = Quaternion.LookRotation(inward);
            GameObject spawn = Instantiate(Spawn, WorldGenerator.Instance.CoordToWorld(WorldGenerator.Instance.entrancePoint, 0), rot, mapParent.transform);
            PlayerSpawn = spawn.transform.Find("SpawnPoint");
            CaveProps.DecorateSpawn(spawn.transform, wallHeight, visualWallHeight);

        }
    }

    bool NearEntrance(int x, int y)
    {
        Vector2Int entrance = WorldGenerator.Instance.entrancePoint;

        return Mathf.Max(Mathf.Abs(x - entrance.x), Mathf.Abs(y - entrance.y)) <= entranceClearRadius;
    }

    bool IsSolid(int[,] map, int x, int y)
    {
        int width = map.GetLength(0);
        int height = map.GetLength(1);

        if (x >= 0 && x < width && y >= 0 && y < height)
            return map[x, y] == 1;

        if (x < -roofPadding || x >= width + roofPadding || y < -roofPadding || y >= height + roofPadding)
            return false;

        return !NearEntrance(x, y);
    }

    void RoofMaker(int[,] map)
    {
        int width = map.GetLength(0);
        int height = map.GetLength(1);

        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

        for (int x = -roofPadding; x < width + roofPadding; x++)
        {
            for (int y = -roofPadding; y < height + roofPadding; y++)
            {
                if (!IsSolid(map, x, y))
                        continue;

                Vector3 c = WorldGenerator.Instance.CoordToWorld(new Vector2Int(x, y), visualWallHeight);

                int start = vertices.Count;

                vertices.Add(c + new Vector3(-0.5f, 0, -0.5f));
                vertices.Add(c + new Vector3(-0.5f, 0,  0.5f));
                vertices.Add(c + new Vector3( 0.5f, 0,  0.5f));
                vertices.Add(c + new Vector3( 0.5f, 0, -0.5f));

                triangles.Add(start + 0);
                triangles.Add(start + 1);
                triangles.Add(start + 2);

                triangles.Add(start + 0);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }
        }

        // Baldosas de 2 m en coordenadas de mundo.
        List<Vector2> uvs = new List<Vector2>(vertices.Count);
        foreach (Vector3 v in vertices)
        {
            uvs.Add(new Vector2(v.x, v.z) * 0.5f);
        }

        Mesh mesh = roofMesh.sharedMesh;
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = "Roof";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            roofMesh.sharedMesh = mesh;
        }
        mesh.Clear();

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    void WallsMaker(int[,] map)
    {
        int width = map.GetLength(0);
        int height = map.GetLength(1);

        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        List<Vector2> uvs = new List<Vector2>();

        // La textura de pared mide 4 m de ancho y cubre toda la altura.
        float tileWidth = PixelTextures.WallWidth / (float)PixelTextures.PixelsPerUnit;

        Vector2Int[] dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        Vector3 top = Vector3.up * visualWallHeight;
        // La textura no se aplasta: se usa solo su parte baja.
        float vTop = Mathf.Clamp01(visualWallHeight / wallHeight);

        for (int x = -roofPadding; x < width + roofPadding; x++)
        {
            for (int y = -roofPadding; y < height + roofPadding; y++)
            {
                if (!IsSolid(map, x, y))
                    continue;

                Vector3 c = WorldGenerator.Instance.CoordToWorld(new Vector2Int(x, y), 0);

                foreach (Vector2Int d in dirs)
                {
                    int nx = x + d.x;
                    int ny = y + d.y;

                    if (IsSolid(map, nx, ny))
                        continue;

                    Vector3 normal = new Vector3(d.x, 0, d.y);

                    Vector3 right = Vector3.Cross(Vector3.up, -normal);

                    Vector3 b = c + normal * 0.5f;

                    int start = vertices.Count;

                    vertices.Add(b - right * 0.5f);
                    vertices.Add(b - right * 0.5f + top);
                    vertices.Add(b + right * 0.5f + top);
                    vertices.Add(b + right * 0.5f);

                    // Un tramo recto de pared comparte la misma coordenada perpendicular: mismo desfase, textura continua.
                    int run = d.x != 0 ? x : y;
                    float offset = Mathf.Floor(PixelTextures.Hash(run, d.x * 2 + d.y, 17) * PixelTextures.WallWidth) / PixelTextures.WallWidth;
                    float u0 = Vector3.Dot(b - right * 0.5f, right) / tileWidth + offset;
                    float u1 = u0 + 0.5f / tileWidth;

                    uvs.Add(new Vector2(u0, 0f));
                    uvs.Add(new Vector2(u0, vTop));
                    uvs.Add(new Vector2(u1, vTop));
                    uvs.Add(new Vector2(u1, 0f));

                    triangles.Add(start + 0);
                    triangles.Add(start + 1);
                    triangles.Add(start + 2);

                    triangles.Add(start + 0);
                    triangles.Add(start + 2);
                    triangles.Add(start + 3);
                }
            }
        }

        Mesh mesh = wallsMesh.sharedMesh;
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = "Walls";
            wallsMesh.sharedMesh = mesh;
        }
        mesh.Clear();

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        // Malla de colision con la altura completa.
        if (wallCollision == null) wallCollision = new Mesh { name = "WallsCollision" };
        wallCollision.Clear();

        List<Vector3> tall = new List<Vector3>(vertices);
        for (int i = 0; i < tall.Count; i++)
        {
            if (tall[i].y > 0.01f) tall[i] = new Vector3(tall[i].x, wallHeight, tall[i].z);
        }

        wallCollision.indexFormat = mesh.indexFormat;
        wallCollision.SetVertices(tall);
        wallCollision.SetTriangles(triangles, 0);
        wallCollision.RecalculateBounds();

        wallsMeshCollider.sharedMesh = null;
        wallsMeshCollider.sharedMesh = wallCollision;
    }

    void ClearChildren()
    {
        for (int i = mapParent.transform.childCount - 1; i >= 0; i--)
        {
            Destroy(mapParent.transform.GetChild(i).gameObject);
        }
    }
}
