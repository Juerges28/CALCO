using System.Collections.Generic;
using UnityEngine;

// Un punto de interes de la ciudad. La logica de vender mapas y comprar herramientas aun no existe:
// los puntos con accion None solo muestran su nombre y descripcion.
public class CityPoint
{
    public enum Action
    {
        None,
        Expedition,
        Vista,
        Sell,
        Shop,
        Smuggle
    }

    public static readonly List<CityPoint> All = new List<CityPoint>();

    public string title;
    public string description;
    public Vector3 position;
    public float radius;
    public Action action;

    // Altura sobre el punto a la que flota su nombre en pantalla.
    public float labelHeight = 8f;

    public CityPoint(string title, string description, Vector3 position, float radius, Action action)
    {
        this.title = title;
        this.description = description;
        this.position = position;
        this.radius = radius;
        this.action = action;
        All.Add(this);
    }
}

// Construye Aurea, la ciudad de la superficie, por codigo: un gran salon de marmol con cupula y esfera armilar
// al fondo de una plaza con rosa de los vientos, una avenida de farolas y estandartes que baja hasta la boca de
// la cueva, torres con ventanas encendidas y un taller. Todo texturizado en pixel art a 16 px por metro.
public class CityBuilder : MonoBehaviour
{
    public static readonly Vector3 PlayerStart = new Vector3(0f, 0f, -74f);

    [Header("Ritmo en Aurea")]
    public float cityMoveSpeed = 9f;

    const float TowerTile = 6f;

    Transform root;
    Transform colliders;
    readonly System.Random rng = new System.Random(2026);

    Material paving, pavingDark, marble, facade, facadeWarm, brass, dome, banner, water, roof, cliff, voidMat, amber, crystal;
    readonly List<Vector3> lampPositions = new List<Vector3>();
    PlayerMovement cityMovement;
    float originalMoveSpeed;

    void Awake()
    {
        CityPoint.All.Clear();

        root = new GameObject("Aurea").transform;
        colliders = new GameObject("Colliders").transform;
        colliders.SetParent(root, false);

        // La ciudad usa la roca de la cueva para el acantilado: siempre con la paleta de amatista, no la de la ultima cueva.
        CaveVisuals.SetBiome(Biomes.Default);

        BuildMaterials();
        BuildGround();
        BuildMonument();
        BuildPools();
        BuildHall();
        BuildTowerRows();
        BuildTowerLookout();
        BuildAvenueBuildings();
        BuildCartographersGuild();
        BuildWorkshop();
        BuildLamps();
        BuildBanners();
        BuildGate();
        BuildSkyline();
        BuildBounds();
        BuildPoints();
        PreparePlayer();
    }

    void OnDestroy()
    {
        if (cityMovement != null) cityMovement.speed = originalMoveSpeed;
        NoiseVisuals.showFootsteps = true;
        CityPoint.All.Clear();
    }

    // --- Materiales -------------------------------------------------------------------------------

    static void SetEmission(Material m, Texture2D map, Color color)
    {
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color);
        if (map != null && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", map);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
    }

    static Material Emissive(string name, Color color, float intensity)
    {
        Material m = CaveVisuals.Create(name, Texture2D.whiteTexture, color * 0.25f);
        SetEmission(m, null, color * intensity);
        return m;
    }

    void BuildMaterials()
    {
        paving = CaveVisuals.Create("Paving", CityTextures.Paving(), Color.white);
        pavingDark = CaveVisuals.Create("PavingDark", CityTextures.Paving(33), new Color(0.5f, 0.52f, 0.68f));
        marble = CaveVisuals.Create("Marble", CityTextures.Marble(), Color.white);

        Texture2D emission;
        Texture2D facadeTexture = CityTextures.Facade(7, out emission);
        facade = CaveVisuals.Create("Facade", facadeTexture, Color.white);
        SetEmission(facade, emission, new Color(2.4f, 1.8f, 1.1f));

        Texture2D warmEmission;
        Texture2D warmTexture = CityTextures.Facade(19, out warmEmission);
        facadeWarm = CaveVisuals.Create("FacadeWarm", warmTexture, new Color(1f, 0.88f, 0.78f));
        SetEmission(facadeWarm, warmEmission, new Color(2.6f, 1.7f, 0.9f));

        Texture2D brassTexture = CityTextures.Brass();
        brass = CaveVisuals.Create("Brass", brassTexture, Color.white);
        SetEmission(brass, brassTexture, new Color(0.22f, 0.16f, 0.06f));

        dome = CaveVisuals.Create("Dome", CityTextures.DomeTiles(), Color.white);
        banner = CaveVisuals.Create("Banner", CityTextures.Banner(), Color.white);

        Texture2D waterTexture = CityTextures.Water();
        water = CaveVisuals.Create("Water", waterTexture, Color.white);
        SetEmission(water, waterTexture, new Color(0.55f, 0.95f, 1.1f));

        roof = CaveVisuals.Create("CityRoof", PixelTextures.Roof(), new Color(0.9f, 0.9f, 1f));
        cliff = CaveVisuals.Wall;
        voidMat = CaveVisuals.Create("Void", Texture2D.blackTexture, Color.black);
        amber = Emissive("Amber", new Color(1f, 0.72f, 0.3f), 3.2f);
        crystal = Emissive("Crystal", new Color(0.45f, 0.95f, 1f), 3.6f);
    }

    // --- Utilidades -------------------------------------------------------------------------------

    void Solid(Vector3 center, Vector3 size)
    {
        GameObject go = new GameObject("Collider");
        go.transform.SetParent(colliders, false);
        go.transform.position = center;
        go.AddComponent<BoxCollider>().size = size;
    }

    static Vector2 Tile(float x, float y) { return new Vector2(x, y); }

    // Torre con retranqueos: cada tramo mide multiplos de 6 m de alto y 4 m de ancho, para que las ventanas cuadren.
    void AddTower(MeshBatch body, MeshBatch caps, MeshBatch trim, float x, float z, float width, float depth, float height, bool spire)
    {
        float baseHeight = Mathf.Min(height, 18f);
        AddBlock(body, caps, trim, x, z, width, depth, 0f, baseHeight);

        float y = baseHeight;
        float w = width;
        float d = depth;

        while (y < height - 0.1f)
        {
            w -= 4f;
            d -= 4f;
            if (w < 4f || d < 4f) break;

            float h = Mathf.Min(12f, height - y);
            AddBlock(body, caps, trim, x, z, w, d, y, h);
            y += h;
        }

        if (spire)
        {
            MeshBatch single = new MeshBatch();
            single.Add(CityMeshes.Cone(1.4f, 9f, 4, 1f), new Vector3(x, y + 0.6f, z));
            single.Build("Spire", root, brass);
        }
    }

    void AddBlock(MeshBatch body, MeshBatch caps, MeshBatch trim, float x, float z, float w, float d, float y0, float h)
    {
        Vector3 center = new Vector3(x, y0 + h * 0.5f, z);
        body.AddBox(center, new Vector3(w, h, d), Tile(4f, TowerTile));
        caps.AddBox(new Vector3(x, y0 + h + 0.25f, z), new Vector3(w + 0.4f, 0.5f, d + 0.4f), Tile(2f, 2f));
        trim.AddBox(new Vector3(x, y0 + h - 0.15f, z), new Vector3(w + 0.7f, 0.3f, d + 0.7f), Tile(1f, 1f));
        Solid(center, new Vector3(w, h, d));
    }

    // --- Suelo ------------------------------------------------------------------------------------

    void BuildGround()
    {
        // Meseta enorme que se pierde en la bruma hasta las montanas.
        MeshBatch ground = new MeshBatch();
        ground.AddBox(new Vector3(0f, -0.4f, 0f), new Vector3(1100f, 0.6f, 1100f), Tile(2f, 2f));
        ground.Build("Plateau", root, pavingDark, false);

        MeshBatch slabs = new MeshBatch();
        slabs.AddBox(new Vector3(0f, -0.15f, 0f), new Vector3(72f, 0.3f, 72f), Tile(2f, 2f));
        slabs.AddBox(new Vector3(0f, -0.15f, -68.5f), new Vector3(18f, 0.3f, 65f), Tile(2f, 2f));
        slabs.AddBox(new Vector3(0f, -0.15f, -107f), new Vector3(18f, 0.3f, 12f), Tile(2f, 2f));
        slabs.Build("Plaza", root, paving, false);

        // Filetes de laton que recorren la plaza y la avenida.
        MeshBatch inlay = new MeshBatch();
        inlay.AddBox(new Vector3(0f, 0.02f, 34.8f), new Vector3(70f, 0.05f, 0.4f), Tile(1f, 1f));
        inlay.AddBox(new Vector3(-34.8f, 0.02f, 0f), new Vector3(0.4f, 0.05f, 70f), Tile(1f, 1f));
        inlay.AddBox(new Vector3(34.8f, 0.02f, 0f), new Vector3(0.4f, 0.05f, 70f), Tile(1f, 1f));
        inlay.AddBox(new Vector3(-17.5f, 0.02f, -34.8f), new Vector3(35f, 0.05f, 0.4f), Tile(1f, 1f));
        inlay.AddBox(new Vector3(17.5f, 0.02f, -34.8f), new Vector3(35f, 0.05f, 0.4f), Tile(1f, 1f));
        inlay.AddBox(new Vector3(-8.5f, 0.02f, -68.5f), new Vector3(0.4f, 0.05f, 65f), Tile(1f, 1f));
        inlay.AddBox(new Vector3(8.5f, 0.02f, -68.5f), new Vector3(0.4f, 0.05f, 65f), Tile(1f, 1f));
        inlay.Build("Inlay", root, brass, false);

        // Rosa de los vientos de 16 m en el centro de la plaza.
        GameObject rose = new GameObject("CompassRose");
        rose.transform.SetParent(root, false);
        rose.transform.position = new Vector3(0f, 0.04f, 0f);
        rose.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        SpriteRenderer sr = rose.AddComponent<SpriteRenderer>();
        sr.sprite = CityTextures.CompassRose();
        sr.color = new Color(1f, 1f, 1f, 0.95f);
        sr.sortingOrder = -2;
    }

    // --- Monumento central ------------------------------------------------------------------------

    void BuildMonument()
    {
        MeshBatch stone = new MeshBatch();
        stone.Add(CityMeshes.Cylinder(3.6f, 0.9f, 28, 1f, 1f), Vector3.zero);
        stone.AddBox(new Vector3(0f, 1.7f, 0f), new Vector3(3.2f, 1.6f, 3.2f), Tile(1f, 1f));
        stone.Build("MonumentBase", root, marble);
        Solid(new Vector3(0f, 2f, 0f), new Vector3(7.2f, 4f, 7.2f));

        MeshBatch metal = new MeshBatch();
        metal.Add(CityMeshes.Frustum(1.05f, 0.45f, 18f, Tile(1f, 1f)), new Vector3(0f, 2.5f, 0f));
        metal.Add(CityMeshes.Cone(0.7f, 1.8f, 4, 1f), new Vector3(0f, 20.5f, 0f));
        metal.Build("Obelisk", root, brass);

        GameObject gem = new GameObject("FloatingCrystal");
        gem.transform.SetParent(root, false);
        gem.transform.position = new Vector3(0f, 25f, 0f);
        gem.AddComponent<Bobbing>().amplitude = 0.7f;

        GameObject spin = new GameObject("Spin");
        spin.transform.SetParent(gem.transform, false);
        spin.AddComponent<SlowSpin>().degreesPerSecond = 25f;
        spin.AddComponent<MeshFilter>().sharedMesh = CityMeshes.Diamond(1f, 1.7f);
        spin.AddComponent<MeshRenderer>().sharedMaterial = crystal;

        AddHalo(gem.transform, Vector3.zero, new Color(0.45f, 0.95f, 1f, 0.5f), 11f);
        AddLight(gem.transform, Vector3.zero, new Color(0.5f, 0.95f, 1f), 40f, 48f);
    }

    // La torre oriental tiene una entrada reconocible y un remate abierto desde el que
    // tiene sentido contemplar Aurea. La subida se representa con el panorama ilustrado.
    void BuildTowerLookout()
    {
        const float x = 47f, z = 14f;

        MeshBatch step = new MeshBatch();
        step.AddBox(new Vector3(36.9f, 0.08f, z), new Vector3(3.5f, 0.16f, 6f), Tile(1f, 1f));
        step.Build("LookoutEntranceStep", root, marble);

        MeshBatch door = new MeshBatch();
        door.AddBox(new Vector3(38.78f, 3.2f, z), new Vector3(0.3f, 6.4f, 4.6f), Tile(1f, 1f));
        door.Build("LookoutDoorGlow", root, crystal, false);

        MeshBatch frame = new MeshBatch();
        frame.AddBox(new Vector3(38.55f, 3.5f, z - 2.6f), new Vector3(0.5f, 7f, 0.6f), Tile(1f, 1f));
        frame.AddBox(new Vector3(38.55f, 3.5f, z + 2.6f), new Vector3(0.5f, 7f, 0.6f), Tile(1f, 1f));
        frame.AddBox(new Vector3(38.55f, 7f, z), new Vector3(0.5f, 0.6f, 5.8f), Tile(1f, 1f));
        frame.AddBox(new Vector3(37.7f, 0.22f, z), new Vector3(2.6f, 0.3f, 6.8f), Tile(1f, 1f));
        frame.Build("LookoutEntranceBrass", root, brass);

        MeshBatch canopy = new MeshBatch();
        canopy.AddBox(new Vector3(37.4f, 7.7f, z), new Vector3(3.6f, 0.35f, 7.2f), Tile(2f, 2f));
        canopy.Build("LookoutEntranceCanopy", root, dome);

        // El piso superior de esta torre no tiene aguja: rematarlo con baranda refuerza
        // la lectura del mirador incluso cuando se observa desde la plaza.
        MeshBatch parapet = new MeshBatch();
        parapet.AddBox(new Vector3(x - 4.1f, 42.9f, z), new Vector3(0.45f, 1.4f, 4.9f), Tile(1f, 1f));
        parapet.AddBox(new Vector3(x + 4.1f, 42.9f, z), new Vector3(0.45f, 1.4f, 4.9f), Tile(1f, 1f));
        parapet.AddBox(new Vector3(x, 42.9f, z - 2.2f), new Vector3(8.6f, 1.4f, 0.45f), Tile(1f, 1f));
        parapet.AddBox(new Vector3(x, 42.9f, z + 2.2f), new Vector3(8.6f, 1.4f, 0.45f), Tile(1f, 1f));
        parapet.Build("LookoutTowerParapet", root, brass);

        AddMarketSign("LookoutSign", CityTextures.LookoutSign(), new Vector3(38.1f, 9.8f, z), 0.95f);
        AddHalo(root, new Vector3(37.8f, 4.7f, z), new Color(0.45f, 0.9f, 1f, 0.48f), 7f);
        AddLight(root, new Vector3(37.4f, 4.5f, z), new Color(0.55f, 0.9f, 1f), 18f, 20f);
    }

    // Dos espejos de agua que conducen la vista hacia el gran salon.
    void BuildPools()
    {
        MeshBatch rims = new MeshBatch();
        MeshBatch surfaces = new MeshBatch();

        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 center = new Vector3(side * 13f, 0f, 22f);
            rims.AddBox(center + Vector3.up * 0.3f, new Vector3(10f, 0.6f, 26f), Tile(1f, 1f));
            surfaces.AddBox(center + Vector3.up * 0.62f, new Vector3(8.4f, 0.06f, 24.4f), Tile(2f, 2f));
            Solid(center + Vector3.up * 0.5f, new Vector3(10f, 1f, 26f));
        }

        rims.Build("PoolRims", root, marble);
        surfaces.Build("PoolWater", root, water, false);
    }

    // --- Gran salon -------------------------------------------------------------------------------

    void BuildHall()
    {
        MeshBatch stone = new MeshBatch();
        MeshBatch metal = new MeshBatch();

        // Terrazas escalonadas.
        stone.AddBox(new Vector3(0f, 0.75f, 66f), new Vector3(80f, 1.5f, 60f), Tile(1f, 1f));
        stone.AddBox(new Vector3(0f, 2.25f, 69f), new Vector3(72f, 1.5f, 54f), Tile(1f, 1f));
        stone.AddBox(new Vector3(0f, 3.75f, 72f), new Vector3(64f, 1.5f, 48f), Tile(1f, 1f));
        Solid(new Vector3(0f, 2.25f, 66f), new Vector3(80f, 4.5f, 60f));

        // Gran escalinata central.
        for (int i = 0; i < 9; i++)
        {
            float top = 0.5f * (i + 1);
            stone.AddBox(new Vector3(0f, top * 0.5f, 35f + 1.6f * i + 0.8f), new Vector3(18f, top, 1.6f), Tile(1f, 1f));
        }

        // Cuerpo, con la puerta iluminada.
        stone.AddBox(new Vector3(0f, 17.5f, 82f), new Vector3(40f, 26f, 28f), Tile(1f, 1f));

        // Columnata frontal.
        for (int i = 0; i < 12; i++)
        {
            float x = -18.7f + i * 3.4f;
            stone.Add(CityMeshes.Cylinder(1.2f, 24f, 14, 1f, 1f), new Vector3(x, 4.5f, 62f));
            stone.AddBox(new Vector3(x, 4.7f, 62f), new Vector3(3f, 0.4f, 3f), Tile(1f, 1f));
            stone.AddBox(new Vector3(x, 28.7f, 62f), new Vector3(3f, 0.6f, 3f), Tile(1f, 1f));
        }

        stone.AddBox(new Vector3(0f, 30.3f, 64f), new Vector3(46f, 3.2f, 7f), Tile(1f, 1f));
        stone.AddBox(new Vector3(0f, 32.4f, 63.5f), new Vector3(40f, 1.4f, 5f), Tile(1f, 1f));
        stone.AddBox(new Vector3(0f, 33.8f, 63.5f), new Vector3(30f, 1.4f, 5f), Tile(1f, 1f));
        stone.AddBox(new Vector3(0f, 35.2f, 63.5f), new Vector3(20f, 1.4f, 5f), Tile(1f, 1f));
        stone.AddBox(new Vector3(0f, 36.6f, 63.5f), new Vector3(10f, 1.4f, 5f), Tile(1f, 1f));
        Solid(new Vector3(0f, 17.5f, 82f), new Vector3(40f, 26f, 28f));

        // Tambor y cupula de cobre con costillas doradas.
        stone.Add(CityMeshes.Cylinder(17.6f, 4f, 40, 1f, 1f), new Vector3(0f, 30.5f, 82f));
        stone.Build("HallStone", root, marble);

        MeshBatch domeBatch = new MeshBatch();
        domeBatch.Add(CityMeshes.Dome(17f, 16, 40, 2f), new Vector3(0f, 34.5f, 82f));
        domeBatch.Build("HallDome", root, dome);

        BuildDomeRibs(metal, new Vector3(0f, 34.5f, 82f), 17f);

        // Linterna y aguja de la cupula.
        MeshBatch lantern = new MeshBatch();
        lantern.Add(CityMeshes.Cylinder(3f, 5f, 16, 1f, 1f), new Vector3(0f, 51.3f, 82f));
        lantern.Build("HallLantern", root, marble);
        metal.Add(CityMeshes.Cone(1.6f, 11f, 6, 1f), new Vector3(0f, 56.3f, 82f));

        // Torres gemelas.
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 27f;
            MeshBatch tower = new MeshBatch();
            tower.AddBox(new Vector3(x, 4.5f + 21f, 88f), new Vector3(8f, 42f, 8f), Tile(1f, 1f));
            tower.AddBox(new Vector3(x, 4.5f + 42.6f, 88f), new Vector3(9.4f, 1.2f, 9.4f), Tile(1f, 1f));
            tower.Build("HallTower", root, marble);
            Solid(new Vector3(x, 25.5f, 88f), new Vector3(8f, 42f, 8f));

            metal.Add(CityMeshes.Cone(3.2f, 13f, 4, 1f), new Vector3(x, 4.5f + 43.2f, 88f));

            AddHalo(root, new Vector3(x, 4.5f + 40f, 88f - 4.3f), new Color(1f, 0.8f, 0.4f, 0.5f), 7f);
            AddLight(root, new Vector3(x, 4.5f + 38f, 82f), new Color(1f, 0.78f, 0.4f), 45f, 40f);
        }

        // Puerta resplandeciente.
        MeshBatch door = new MeshBatch();
        door.AddBox(new Vector3(0f, 10.5f, 67.85f), new Vector3(6.5f, 12f, 0.3f), Tile(1f, 1f));
        door.Build("HallDoor", root, amber, false);
        AddHalo(root, new Vector3(0f, 10.5f, 66.5f), new Color(1f, 0.75f, 0.35f, 0.55f), 22f);
        AddLight(root, new Vector3(0f, 9f, 58f), new Color(1f, 0.78f, 0.42f), 90f, 55f);

        // Esfera armilar: tres aros de laton girando sobre la cupula, con un nucleo luminoso.
        GameObject armillary = new GameObject("Armillary");
        armillary.transform.SetParent(root, false);
        armillary.transform.position = new Vector3(0f, 84f, 82f);
        armillary.AddComponent<SlowSpin>().degreesPerSecond = 5f;

        MeshBatch rings = new MeshBatch();
        AddRing(rings, Vector3.up, 12f, 0.5f, 56);
        AddRing(rings, new Vector3(1f, 0f, 0f), 12f, 0.5f, 56);
        AddRing(rings, Vector3.Normalize(new Vector3(0.7f, 0f, 0.7f)), 12f, 0.5f, 56);
        AddRing(rings, Vector3.Normalize(new Vector3(0.7f, 0.0f, -0.7f)), 9f, 0.4f, 44);
        GameObject ringObject = rings.Build("Rings", armillary.transform, brass, false);
        ringObject.transform.localPosition = Vector3.zero;

        AddHalo(armillary.transform, Vector3.zero, new Color(1f, 0.85f, 0.5f, 0.7f), 18f);
        AddLight(armillary.transform, Vector3.zero, new Color(1f, 0.85f, 0.55f), 70f, 70f);

        metal.Build("HallMetal", root, brass);
    }

    // Costillas meridianas de la cupula: cadenas de cajas orientadas sobre el arco.
    void BuildDomeRibs(MeshBatch metal, Vector3 center, float radius)
    {
        const int ribs = 12;
        const int steps = 9;

        for (int k = 0; k < ribs; k++)
        {
            float theta = k / (float)ribs * Mathf.PI * 2f;

            for (int j = 0; j < steps; j++)
            {
                float p0 = j / (float)steps * Mathf.PI * 0.5f;
                float p1 = (j + 1) / (float)steps * Mathf.PI * 0.5f;
                Vector3 a = DomePoint(radius + 0.25f, p0, theta);
                Vector3 b = DomePoint(radius + 0.25f, p1, theta);

                Vector3 dir = b - a;
                Vector3 mid = (a + b) * 0.5f;
                metal.AddBox(center + mid, new Vector3(0.55f, 0.55f, dir.magnitude * 1.06f), Tile(1f, 1f),
                    Quaternion.LookRotation(dir.normalized, mid.normalized));
            }
        }
    }

    static Vector3 DomePoint(float radius, float phi, float theta)
    {
        return new Vector3(Mathf.Cos(phi) * Mathf.Cos(theta), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Sin(theta)) * radius;
    }

    // Aro formado por segmentos rectos: se orienta con la normal del plano del aro.
    void AddRing(MeshBatch batch, Vector3 normal, float radius, float thickness, int segments)
    {
        Vector3 u = Vector3.Cross(normal, Vector3.up);
        if (u.sqrMagnitude < 0.01f) u = Vector3.Cross(normal, Vector3.right);
        u.Normalize();
        Vector3 v = Vector3.Cross(normal, u);

        for (int i = 0; i < segments; i++)
        {
            float a0 = i / (float)segments * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)segments * Mathf.PI * 2f;
            Vector3 p0 = (u * Mathf.Cos(a0) + v * Mathf.Sin(a0)) * radius;
            Vector3 p1 = (u * Mathf.Cos(a1) + v * Mathf.Sin(a1)) * radius;

            Vector3 dir = p1 - p0;
            batch.AddBox((p0 + p1) * 0.5f, new Vector3(thickness, thickness, dir.magnitude * 1.08f), Tile(1f, 1f),
                Quaternion.LookRotation(dir.normalized, normal));
        }
    }

    // --- Torres, avenida y comercios ---------------------------------------------------------------

    void BuildTowerRows()
    {
        MeshBatch body = new MeshBatch();
        MeshBatch caps = new MeshBatch();
        MeshBatch trim = new MeshBatch();

        float[] heights = { 30f, 42f, 36f, 54f, 30f, 48f, 36f, 42f, 54f, 30f };
        int n = 0;

        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 5; i++)
            {
                float z = -28f + i * 14f;
                float height = heights[n++ % heights.Length];

                // En el lado este, en z = -14, esta el taller.
                if (side == 1 && i == 1) continue;

                AddTower(body, caps, trim, side * 47f, z, 16f, 12f, height, i % 2 == 0);
            }
        }

        body.Build("PlazaTowers", root, facade);
        caps.Build("PlazaCaps", root, roof);
        trim.Build("PlazaTrim", root, brass);
    }

    void BuildAvenueBuildings()
    {
        MeshBatch body = new MeshBatch();
        MeshBatch caps = new MeshBatch();
        MeshBatch trim = new MeshBatch();

        float[] heights = { 18f, 24f, 30f, 24f, 18f, 30f };
        int n = 0;

        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 4; i++)
            {
                float z = -92f + i * 14f;
                AddTower(body, caps, trim, side * 18f, z, 12f, 12f, heights[n++ % heights.Length], false);
            }
        }

        body.Build("AvenueBuildings", root, facade);
        caps.Build("AvenueCaps", root, roof);
        trim.Build("AvenueTrim", root, brass);
    }

    // Puesto abierto del gremio, junto a la entrada sur de la plaza. La mesa queda
    // visible desde la avenida y el centro permanece libre para hablar con la cartografa.
    void BuildCartographersGuild()
    {
        const float x = -25f, z = -23f;

        MeshBatch stone = new MeshBatch();
        stone.AddBox(new Vector3(x, 0.025f, z), new Vector3(17f, 0.05f, 13f), Tile(1f, 1f));
        stone.AddBox(new Vector3(-32.5f, 3.85f, z), new Vector3(0.8f, 7.7f, 12f), Tile(1f, 1f));
        stone.AddBox(new Vector3(-25.5f, 3.85f, z - 5.8f), new Vector3(13f, 7.7f, 0.8f), Tile(1f, 1f));
        stone.AddBox(new Vector3(-25.5f, 3.85f, z + 5.8f), new Vector3(13f, 7.7f, 0.8f), Tile(1f, 1f));
        stone.Build("CartographersGuildStone", root, marble);
        Solid(new Vector3(-32.5f, 3.85f, z), new Vector3(0.8f, 7.7f, 12f));
        Solid(new Vector3(-25.5f, 3.85f, z - 5.8f), new Vector3(13f, 7.7f, 0.8f));
        Solid(new Vector3(-25.5f, 3.85f, z + 5.8f), new Vector3(13f, 7.7f, 0.8f));

        MeshBatch canopy = new MeshBatch();
        canopy.AddBox(new Vector3(x, 8.1f, z), new Vector3(18f, 0.8f, 14f), Tile(2f, 2f));
        canopy.AddBox(new Vector3(x, 8.8f, z), new Vector3(15f, 0.6f, 11f), Tile(2f, 2f));
        canopy.Build("GuildTurquoiseCanopy", root, dome);
        Solid(new Vector3(x, 8.1f, z), new Vector3(18f, 0.8f, 14f));

        MeshBatch trim = new MeshBatch();
        trim.AddBox(new Vector3(-15.9f, 7.7f, z), new Vector3(0.5f, 0.4f, 14.4f), Tile(1f, 1f));
        trim.AddBox(new Vector3(x, 7.7f, z - 7.1f), new Vector3(18.4f, 0.4f, 0.5f), Tile(1f, 1f));
        trim.AddBox(new Vector3(x, 7.7f, z + 7.1f), new Vector3(18.4f, 0.4f, 0.5f), Tile(1f, 1f));
        trim.AddBox(new Vector3(-19.5f, 2.4f, z - 3.9f), new Vector3(3.8f, 0.25f, 3.2f), Tile(1f, 1f));
        trim.AddBox(new Vector3(-19.5f, 2.4f, z + 3.9f), new Vector3(3.8f, 0.25f, 3.2f), Tile(1f, 1f));
        trim.Build("GuildBrassTrim", root, brass);

        MeshBatch desks = new MeshBatch();
        desks.AddBox(new Vector3(-19.5f, 1.2f, z - 3.9f), new Vector3(3.4f, 2.4f, 2.8f), Tile(1f, 1f));
        desks.AddBox(new Vector3(-19.5f, 1.2f, z + 3.9f), new Vector3(3.4f, 2.4f, 2.8f), Tile(1f, 1f));
        desks.AddBox(new Vector3(-31.9f, 4.2f, z), new Vector3(0.35f, 5f, 7.6f), Tile(1f, 1f));
        desks.Build("GuildMapDesks", root, pavingDark);
        Solid(new Vector3(-19.5f, 1.2f, z - 3.9f), new Vector3(3.4f, 2.4f, 2.8f));
        Solid(new Vector3(-19.5f, 1.2f, z + 3.9f), new Vector3(3.4f, 2.4f, 2.8f));

        MeshBatch mapLines = new MeshBatch();
        for (int i = 0; i < 5; i++)
        {
            mapLines.AddBox(new Vector3(-31.68f, 2.6f + i * 0.8f, z), new Vector3(0.06f, 0.055f, 6.7f), Tile(1f, 1f));
            mapLines.AddBox(new Vector3(-31.68f, 4.2f, z - 2.7f + i * 1.35f), new Vector3(0.06f, 3.7f, 0.055f), Tile(1f, 1f));
        }
        mapLines.Build("GuildChartGrid", root, brass, false);

        MeshBatch chartPins = new MeshBatch();
        chartPins.AddBox(new Vector3(-31.6f, 4.9f, z - 1.8f), new Vector3(0.18f, 0.3f, 0.3f), Tile(1f, 1f));
        chartPins.AddBox(new Vector3(-31.6f, 3.1f, z + 1.2f), new Vector3(0.18f, 0.3f, 0.3f), Tile(1f, 1f));
        chartPins.Build("GuildChartPins", root, crystal, false);

        MeshBatch scrolls = new MeshBatch();
        for (int i = 0; i < 3; i++)
            scrolls.Add(CityMeshes.Cylinder(0.34f, 1.9f, 8, 1f, 1f),
                new Vector3(-20.4f + i * 0.8f, 2.9f, z - 4.8f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
        scrolls.Build("GuildRolledMaps", root, marble);

        AddMarketSign("GuildAtlasSign", CityTextures.AtlasSign(), new Vector3(-16.4f, 5.2f, z), 1f);
        AddHalo(root, new Vector3(-16.8f, 5.2f, z), new Color(0.4f, 0.9f, 1f, 0.45f), 6.5f);
        AddLight(root, new Vector3(-17.8f, 5f, z), new Color(0.45f, 0.9f, 1f), 15f, 18f);
        AddMerchant("IriaCartografa", new Vector3(-18.1f, 0.05f, z), true);
    }

    void BuildWorkshop()
    {
        Vector3 center = new Vector3(47f, 6f, -14f);

        MeshBatch body = new MeshBatch();
        body.AddBox(center, new Vector3(16f, 12f, 12f), Tile(4f, TowerTile));
        body.Build("Workshop", root, facadeWarm);
        Solid(center, new Vector3(16f, 12f, 12f));

        MeshBatch caps = new MeshBatch();
        caps.AddBox(new Vector3(47f, 12.25f, -14f), new Vector3(16.6f, 0.5f, 12.6f), Tile(2f, 2f));
        caps.Build("WorkshopRoof", root, roof);

        MeshBatch doors = new MeshBatch();
        doors.AddBox(new Vector3(38.85f, 3f, -14f), new Vector3(0.3f, 6f, 4.4f), Tile(1f, 1f));
        doors.Build("WorkshopDoor", root, amber, false);

        MeshBatch awning = new MeshBatch();
        awning.AddBox(new Vector3(38f, 6.6f, -14f), new Vector3(2.4f, 0.3f, 8f), Tile(2f, 6f), Quaternion.Euler(0f, 0f, -14f));
        awning.Build("WorkshopAwning", root, banner);

        MeshBatch chimney = new MeshBatch();
        chimney.Add(CityMeshes.Cylinder(0.9f, 9f, 10, 1f, 1f), new Vector3(51f, 12.5f, -17f));
        chimney.Build("WorkshopChimney", root, pavingDark);

        GameObject gear = new GameObject("WorkshopGear");
        gear.transform.SetParent(root, false);
        gear.transform.position = new Vector3(38.75f, 15f, -14f);
        gear.transform.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
        gear.transform.localScale = Vector3.one * 1.3f;
        SpriteRenderer sr = gear.AddComponent<SpriteRenderer>();
        sr.sprite = CityTextures.Gear();
        gear.AddComponent<WorkshopGearSpin>();

        AddHalo(root, new Vector3(51f, 21.8f, -17f), new Color(1f, 0.5f, 0.2f, 0.6f), 6f);
        AddLight(root, new Vector3(51f, 22f, -17f), new Color(1f, 0.55f, 0.25f), 25f, 24f);
        AddLight(root, new Vector3(37.5f, 3.5f, -14f), new Color(1f, 0.72f, 0.4f), 22f, 16f);

        MeshBatch display = new MeshBatch();
        display.AddBox(new Vector3(37.2f, 1.3f, -18.4f), new Vector3(2.8f, 2.6f, 2.2f), Tile(1f, 1f));
        display.AddBox(new Vector3(37.2f, 1.3f, -9.6f), new Vector3(2.8f, 2.6f, 2.2f), Tile(1f, 1f));
        display.Build("WorkshopDisplayStands", root, pavingDark);
        Solid(new Vector3(37.2f, 1.3f, -18.4f), new Vector3(2.8f, 2.6f, 2.2f));
        Solid(new Vector3(37.2f, 1.3f, -9.6f), new Vector3(2.8f, 2.6f, 2.2f));

        MeshBatch wares = new MeshBatch();
        wares.AddBox(new Vector3(37.2f, 2.8f, -18.4f), new Vector3(2.2f, 0.25f, 1.5f), Tile(1f, 1f));
        wares.AddBox(new Vector3(37.2f, 2.8f, -9.6f), new Vector3(2.2f, 0.25f, 1.5f), Tile(1f, 1f));
        wares.AddBox(new Vector3(36.9f, 3.25f, -18.4f), new Vector3(1.4f, 0.65f, 0.5f), Tile(1f, 1f));
        wares.AddBox(new Vector3(37.1f, 3.2f, -9.6f), new Vector3(0.8f, 0.7f, 1.2f), Tile(1f, 1f));
        wares.Build("WorkshopToolsForDisplay", root, brass);

        MeshBatch framing = new MeshBatch();
        framing.AddBox(new Vector3(38.55f, 3.2f, -17f), new Vector3(0.45f, 6.4f, 0.55f), Tile(1f, 1f));
        framing.AddBox(new Vector3(38.55f, 3.2f, -11f), new Vector3(0.45f, 6.4f, 0.55f), Tile(1f, 1f));
        framing.AddBox(new Vector3(38.55f, 6.35f, -14f), new Vector3(0.45f, 0.45f, 6.5f), Tile(1f, 1f));
        framing.Build("WorkshopEntranceFrame", root, brass);

        AddMarketSign("WorkshopToolSign", CityTextures.ToolSign(), new Vector3(38.25f, 9.2f, -14f), 0.9f);
        AddMerchant("BrunoHerrero", new Vector3(36.2f, 0f, -14f), false);
    }

    void AddMarketSign(string name, Sprite sprite, Vector3 position, float size)
    {
        GameObject sign = new GameObject(name);
        sign.transform.SetParent(root, false);
        sign.transform.position = position;
        sign.transform.localScale = Vector3.one * size;
        SpriteRenderer sr = sign.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sign.AddComponent<Billboard>();
    }

    void AddMerchant(string name, Vector3 position, bool cartographer)
    {
        GameObject npc = new GameObject(name);
        npc.transform.SetParent(root, false);
        npc.transform.position = position;

        SpriteRenderer sr = npc.AddComponent<SpriteRenderer>();
        sr.sprite = CityTextures.Merchant(cartographer, false);
        sr.sortingOrder = 2;
        npc.AddComponent<Billboard>();

        CityMerchantIdle idle = npc.AddComponent<CityMerchantIdle>();
        idle.rendererToAnimate = sr;
        idle.openEyes = sr.sprite;
        idle.closedEyes = CityTextures.Merchant(cartographer, true);
        idle.phase = cartographer ? 0f : 1.8f;

        GameObject presence = new GameObject(name + "Collider");
        presence.transform.SetParent(colliders, false);
        presence.transform.position = new Vector3(position.x, 0f, position.z);
        CapsuleCollider npcCollider = presence.AddComponent<CapsuleCollider>();
        npcCollider.center = new Vector3(0f, 0.75f, 0f);
        npcCollider.height = 1.5f;
        npcCollider.radius = 0.35f;

        GameObject shadow = new GameObject("Shadow");
        shadow.transform.SetParent(root, false);
        shadow.transform.position = new Vector3(position.x, Mathf.Max(0.07f, position.y + 0.02f), position.z);
        shadow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        shadow.transform.localScale = new Vector3(2.2f, 1.3f, 1f);
        SpriteRenderer shade = shadow.AddComponent<SpriteRenderer>();
        shade.sprite = PixelSprites.BlobShadow();
        shade.color = new Color(0.06f, 0.04f, 0.1f, 0.55f);
        shade.sortingOrder = -2;
    }

    // --- Farolas y estandartes --------------------------------------------------------------------

    void BuildLamps()
    {
        for (int z = -90; z <= -40; z += 10)
        {
            lampPositions.Add(new Vector3(-8f, 0f, z));
            lampPositions.Add(new Vector3(8f, 0f, z));
        }

        for (int z = -30; z <= 30; z += 15)
        {
            lampPositions.Add(new Vector3(-33f, 0f, z));
            lampPositions.Add(new Vector3(33f, 0f, z));
        }

        lampPositions.Add(new Vector3(-10.5f, 0f, 33.5f));
        lampPositions.Add(new Vector3(10.5f, 0f, 33.5f));

        MeshBatch posts = new MeshBatch();
        MeshBatch lanterns = new MeshBatch();

        foreach (Vector3 p in lampPositions)
        {
            posts.Add(CityMeshes.Cylinder(0.16f, 5.2f, 8, 1f, 1f), p);
            posts.Add(CityMeshes.Cylinder(0.32f, 0.5f, 8, 1f, 1f), p);
            posts.Add(CityMeshes.Cone(0.55f, 0.7f, 4, 1f), p + Vector3.up * 6.2f);
            lanterns.AddBox(p + Vector3.up * 5.65f, new Vector3(0.7f, 0.95f, 0.7f), Tile(1f, 1f));

            AddHalo(root, p + Vector3.up * 5.65f, new Color(1f, 0.75f, 0.4f, 0.45f), 4.5f);
            AddLight(root, p + Vector3.up * 5.4f, new Color(1f, 0.76f, 0.42f), 7f, 17f);
        }

        posts.Build("LampPosts", root, brass);
        lanterns.Build("LampLanterns", root, amber, false);
    }

    void BuildBanners()
    {
        MeshBatch poles = new MeshBatch();
        MeshBatch cloth = new MeshBatch();

        float[] zs = { -88f, -76f, -64f, -52f, -42f };

        foreach (float z in zs)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float poleX = side * 10.8f;
                poles.Add(CityMeshes.Cylinder(0.14f, 11f, 8, 1f, 1f), new Vector3(poleX, 0f, z));
                poles.AddBox(new Vector3(poleX - side * 0.55f, 10.6f, z), new Vector3(1.1f, 0.14f, 0.14f), Tile(1f, 1f));
                cloth.AddBox(new Vector3(poleX - side * 1.15f, 7.6f, z), new Vector3(0.1f, 6f, 2f), Tile(2f, 6f));
            }
        }

        poles.Build("BannerPoles", root, brass);
        cloth.Build("Banners", root, banner);
    }

    // --- Boca de la cueva -------------------------------------------------------------------------

    void BuildGate()
    {
        MeshBatch rock = new MeshBatch();
        Vector2 tile = Tile(4f, 3.5f);

        rock.AddBox(new Vector3(-33f, 17f, -113f), new Vector3(54f, 34f, 24f), tile);
        rock.AddBox(new Vector3(33f, 17f, -113f), new Vector3(54f, 34f, 24f), tile);
        rock.AddBox(new Vector3(0f, 23f, -113f), new Vector3(12f, 22f, 24f), tile);
        Solid(new Vector3(-33f, 17f, -113f), new Vector3(54f, 34f, 24f));
        Solid(new Vector3(33f, 17f, -113f), new Vector3(54f, 34f, 24f));
        // El dintel central tambien debe entrar en la prueba de colision de la camara.
        // Se prolonga hacia delante para cubrir el marco visible en z = -100.6.
        Solid(new Vector3(0f, 23f, -112f), new Vector3(17f, 22f, 26f));

        // Riscos que rompen la silueta.
        for (int i = 0; i < 18; i++)
        {
            float x = (float)(rng.NextDouble() * 120.0 - 60.0);
            float w = 6f + (float)rng.NextDouble() * 9f;
            float h = 6f + (float)rng.NextDouble() * 14f;
            float d = 8f + (float)rng.NextDouble() * 8f;
            float yaw = (float)rng.NextDouble() * 60f - 30f;
            rock.AddBox(new Vector3(x, 33f + h * 0.4f, -113f + (float)(rng.NextDouble() * 10.0 - 5.0)), new Vector3(w, h, d), tile,
                Quaternion.Euler(0f, yaw, 0f));
        }

        rock.Build("CaveCliff", root, cliff);

        MeshBatch darkness = new MeshBatch();
        darkness.AddBox(new Vector3(0f, 6f, -120f), new Vector3(12.4f, 12f, 0.5f), Tile(1f, 1f));
        darkness.Build("CaveInterior", root, voidMat, false);
        Solid(new Vector3(0f, 6f, -120f), new Vector3(12.4f, 12f, 0.6f));

        // Tope invisible poco despues del marco: Tika no llega al fondo del tunel (alli la camara no tiene sitio).
        Solid(new Vector3(0f, 3f, -104f), new Vector3(13f, 6f, 0.6f));
        colliders.GetChild(colliders.childCount - 1).gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

        // Marco monumental de marmol.
        MeshBatch frame = new MeshBatch();
        for (int side = -1; side <= 1; side += 2)
        {
            frame.Add(CityMeshes.Cylinder(0.95f, 13f, 14, 1f, 1f), new Vector3(side * 6.9f, 0f, -100.6f));
            frame.AddBox(new Vector3(side * 6.9f, 0.3f, -100.6f), new Vector3(2.4f, 0.6f, 2.4f), Tile(1f, 1f));
        }
        frame.AddBox(new Vector3(0f, 14f, -100.6f), new Vector3(17f, 2f, 2.6f), Tile(1f, 1f));
        frame.AddBox(new Vector3(0f, 16f, -100.6f), new Vector3(12f, 2f, 2.2f), Tile(1f, 1f));
        frame.Build("CaveFrame", root, marble);

        MeshBatch keystone = new MeshBatch();
        keystone.AddBox(new Vector3(0f, 14.4f, -100.3f), new Vector3(2.6f, 3f, 2.8f), Tile(1f, 1f));
        keystone.AddBox(new Vector3(0f, 18.6f, -100.4f), new Vector3(7.5f, 1.2f, 0.4f), Tile(1f, 1f));
        keystone.Build("CaveKeystone", root, brass);

        CaveProps.BuildTorch(root, new Vector3(-10f, 0f, -98.5f), 3.5f);
        CaveProps.BuildTorch(root, new Vector3(10f, 0f, -98.5f), 3.5f);
        AddLight(root, new Vector3(0f, 4f, -108f), new Color(1f, 0.6f, 0.3f), 25f, 22f);
    }

    // --- Horizonte --------------------------------------------------------------------------------

    void BuildSkyline()
    {
        MeshBatch body = new MeshBatch();
        MeshBatch caps = new MeshBatch();
        MeshBatch trim = new MeshBatch();

        for (int i = 0; i < 40; i++)
        {
            float angle = i / 40f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.05f;
            float radius = 175f + (float)rng.NextDouble() * 70f;
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;

            // Un hueco al sur, junto a la boca de la cueva.
            if (z < -90f && Mathf.Abs(x) < 90f) continue;

            float width = 16f + Mathf.Floor((float)rng.NextDouble() * 3f) * 4f;
            float height = 48f + Mathf.Floor((float)rng.NextDouble() * 9f) * 6f;
            AddFarTower(body, caps, trim, x, z, width, width, height);
        }

        body.Build("SkylineTowers", root, facade);
        caps.Build("SkylineCaps", root, roof);
        trim.Build("SkylineTrim", root, brass);
    }

    // Torres lejanas sin colisiones: se ven a traves de la bruma.
    void AddFarTower(MeshBatch body, MeshBatch caps, MeshBatch trim, float x, float z, float w, float d, float height)
    {
        float y = 0f;
        float cw = w;
        float cd = d;
        float step = 18f;

        while (y < height - 0.1f && cw >= 8f)
        {
            float h = Mathf.Min(step, height - y);
            body.AddBox(new Vector3(x, y + h * 0.5f, z), new Vector3(cw, h, cd), Tile(4f, TowerTile));
            caps.AddBox(new Vector3(x, y + h + 0.25f, z), new Vector3(cw + 0.4f, 0.5f, cd + 0.4f), Tile(2f, 2f));
            trim.AddBox(new Vector3(x, y + h - 0.15f, z), new Vector3(cw + 0.7f, 0.3f, cd + 0.7f), Tile(1f, 1f));
            y += h;
            cw -= 4f;
            cd -= 4f;
        }
    }

    // --- Luces y halos ----------------------------------------------------------------------------

    static void AddHalo(Transform parent, Vector3 position, Color color, float scale)
    {
        GameObject go = new GameObject("Halo");
        go.transform.SetParent(parent, false);
        go.transform.position = parent == null ? position : parent.TransformPoint(position);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelSprites.Glow();
        sr.color = color;
        sr.sortingOrder = -1;
        go.transform.localScale = Vector3.one * scale;
        go.AddComponent<Billboard>();
    }

    static Light AddLight(Transform parent, Vector3 position, Color color, float intensity, float range)
    {
        GameObject go = new GameObject("Light");
        go.transform.SetParent(parent, false);
        go.transform.position = parent.TransformPoint(position);

        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        return light;
    }

    // --- Limites invisibles -----------------------------------------------------------------------

    // Muros sin malla que mantienen a Tika dentro de la ciudad.
    void BuildBounds()
    {
        Solid(new Vector3(-64f, 15f, -14f), new Vector3(2f, 30f, 240f));
        Solid(new Vector3(64f, 15f, -14f), new Vector3(2f, 30f, 240f));
        Solid(new Vector3(0f, 15f, 101f), new Vector3(130f, 30f, 2f));
        Solid(new Vector3(0f, 15f, -128f), new Vector3(130f, 30f, 2f));
    }

    // --- Puntos de interes y jugador --------------------------------------------------------------

    void BuildPoints()
    {
        new CityPoint("TORRE MIRADOR", "SUBE A LA TORRE ORIENTAL PARA CONTEMPLAR ÁUREA Y LAS TIERRAS MÁS ALLÁ.",
            new Vector3(36.5f, 0f, 14f), 5f, CityPoint.Action.Vista) { labelHeight = 12f };

        new CityPoint("GREMIO DE CARTÓGRAFOS", "IRIA RECIBIRÁ AQUÍ LOS MAPAS DE TUS EXPEDICIONES.\nPRÓXIMAMENTE.",
            new Vector3(-15f, 0f, -23f), 7f, CityPoint.Action.Sell) { labelHeight = 10f };

        new CityPoint("TALLER DE HERRAMIENTAS", "BRUNO PREPARARÁ AQUÍ EQUIPO PARA LA CUEVA.\nPRÓXIMAMENTE.",
            new Vector3(35.5f, 0f, -14f), 9f, CityPoint.Action.Shop) { labelHeight = 11f };

        new CityPoint("BOCA DE LA CUEVA", "EL CAMINO HACIA LAS PROFUNDIDADES.",
            new Vector3(0f, 0f, -96f), 9f, CityPoint.Action.Expedition) { labelHeight = 20f };
    }

    void PreparePlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("Aurea: no se encontro al jugador (instancia del prefab Player en la escena City).");
            return;
        }

        CharacterController controller = player.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        player.transform.SetPositionAndRotation(PlayerStart, Quaternion.LookRotation(Vector3.forward));
        if (controller != null) controller.enabled = true;

        // En la superficie no se lanzan rocas ni los pasos alertan a nadie.
        PlayerThrow thrower = player.GetComponent<PlayerThrow>();
        if (thrower != null) thrower.enabled = false;
        NoiseVisuals.showFootsteps = false;

        cityMovement = player.GetComponent<PlayerMovement>();
        if (cityMovement != null)
        {
            originalMoveSpeed = cityMovement.speed;
            cityMovement.speed = cityMoveSpeed;
        }

        // Los sprites no reciben luces de URP: se tiñen con el crepusculo para no verse recortados.
        foreach (SpriteRenderer sr in player.GetComponentsInChildren<SpriteRenderer>())
        {
            sr.color = new Color(0.88f, 0.9f, 1f, sr.color.a);
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}

// El engranaje del taller gira despacio: el sprite mira al oeste y rota sobre su propio eje.
public class WorkshopGearSpin : MonoBehaviour
{
    void Update()
    {
        transform.Rotate(0f, 0f, 14f * Time.deltaTime, Space.Self);
    }
}

// Respiracion y parpadeo discretos para los dos comerciantes de Aurea.
public class CityMerchantIdle : MonoBehaviour
{
    public SpriteRenderer rendererToAnimate;
    public Sprite openEyes;
    public Sprite closedEyes;
    public float phase;

    Vector3 basePosition;

    void Start() { basePosition = transform.localPosition; }

    void Update()
    {
        transform.localPosition = basePosition + Vector3.up * (0.06f * Mathf.Sin(Time.time * 2.3f + phase));
        float blink = Mathf.Repeat(Time.time + phase, 3.7f);
        if (rendererToAnimate != null) rendererToAnimate.sprite = blink < 0.13f ? closedEyes : openEyes;
    }
}
