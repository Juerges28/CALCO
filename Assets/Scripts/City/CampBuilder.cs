using UnityEngine;

// El campamento del borde: chatarreros, mineros corporativos y contrabandistas acampan al filo del SECTOR NULO.
// Ninguno se atreve a bajar. Al norte se abre el abismo, con la Senal en Blanco latiendo en el fondo; al sur llega
// Tika. Todo se construye por codigo, como el resto del juego.
// (CityBuilder, la antigua ciudad de Aurea, se conserva: basta cambiarlo en CityBootstrap para volver a ella.)
public class CampBuilder : MonoBehaviour
{
    public static readonly Vector3 PlayerStart = new Vector3(0f, 0f, -22f);

    const float EdgeZ = 20f;

    public float campMoveSpeed = 8f;

    Transform root;
    Transform colliders;
    readonly System.Random rng = new System.Random(77);

    Material ground, cliff, rock, wood, brass, rust, tarpRed, tarpBlue, tarpPurple, corp, dark, amber, cyan, white;
    PlayerMovement campMovement;
    float originalMoveSpeed;

    void Awake()
    {
        CityPoint.All.Clear();

        root = new GameObject("Campamento").transform;
        colliders = new GameObject("Colliders").transform;
        colliders.SetParent(root, false);

        CaveVisuals.SetBiome(Biomes.Default);
        BuildMaterials();

        BuildGround();
        BuildAbyss();
        BuildCrane();
        BuildFire(new Vector3(0f, 0f, -2f));
        BuildBuyers(new Vector3(-17f, 0f, 5f));
        BuildWorkshop(new Vector3(17f, 0f, 5f));
        BuildSmuggler(new Vector3(-16f, 0f, -15f));
        BuildCorporate(new Vector3(18f, 0f, -15f));
        BuildScrap();
        BuildDebris();
        BuildBounds();
        BuildPoints();
        PreparePlayer();
    }

    void OnDestroy()
    {
        if (campMovement != null) campMovement.speed = originalMoveSpeed;
        NoiseVisuals.showFootsteps = true;
        CityPoint.All.Clear();
    }

    // --- Utilidades ------------------------------------------------------------------------------

    static Vector2 Tile(float x, float y) { return new Vector2(x, y); }

    float Range(float min, float max) { return min + (float)rng.NextDouble() * (max - min); }

    static Material Emissive(string name, Color color, float intensity)
    {
        Material m = CaveVisuals.Create(name, Texture2D.whiteTexture, color * 0.25f);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * intensity);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        return m;
    }

    void BuildMaterials()
    {
        ground = CaveVisuals.Create("CampGround", CityTextures.Paving(7), new Color(0.46f, 0.38f, 0.4f));
        cliff = CaveVisuals.Wall;
        rock = CaveVisuals.Rock;
        wood = CaveVisuals.Wood;
        brass = CaveVisuals.Create("CampBrass", CityTextures.Brass(), Color.white);
        rust = CaveVisuals.Create("CampRust", CityTextures.Brass(7), new Color(0.72f, 0.42f, 0.3f));
        tarpRed = CaveVisuals.Create("TarpRed", CityTextures.Banner(), new Color(0.85f, 0.5f, 0.4f));
        tarpBlue = CaveVisuals.Create("TarpBlue", CityTextures.Banner(), new Color(0.4f, 0.65f, 0.9f));
        tarpPurple = CaveVisuals.Create("TarpPurple", CityTextures.Banner(), new Color(0.5f, 0.28f, 0.7f));
        corp = CaveVisuals.Create("CampCorp", CityTextures.Marble(), new Color(0.62f, 0.72f, 0.88f));
        dark = CaveVisuals.Create("CampVoid", Texture2D.whiteTexture, new Color(0.012f, 0.008f, 0.03f));
        amber = Emissive("CampAmber", new Color(1f, 0.68f, 0.3f), 3.5f);
        cyan = Emissive("CampCyan", new Color(0.35f, 0.85f, 1f), 3f);
        white = Emissive("CampSignal", new Color(0.9f, 0.95f, 1f), 5f);
    }

    void Solid(Vector3 center, Vector3 size, bool blocksCamera = true)
    {
        GameObject go = new GameObject("Collider");
        go.transform.SetParent(colliders, false);
        go.transform.position = center;
        go.AddComponent<BoxCollider>().size = size;
        if (!blocksCamera) go.layer = LayerMask.NameToLayer("Ignore Raycast");
    }

    static SpriteRenderer NewSprite(Transform parent, string name, Sprite sprite, Vector3 position, float scale, Color color, bool billboard)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        if (billboard) go.AddComponent<Billboard>();
        return sr;
    }

    void Halo(Vector3 position, Color color, float scale)
    {
        NewSprite(root, "Halo", PixelSprites.Glow(), position, scale, color, true).sortingOrder = -1;
    }

    Light AddLight(Vector3 position, Color color, float intensity, float range)
    {
        GameObject go = new GameObject("Light");
        go.transform.SetParent(root, false);
        go.transform.position = position;

        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        return light;
    }

    void Boulder(Vector3 position, float size)
    {
        GameObject go = new GameObject("Boulder");
        go.transform.SetParent(root, false);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
        go.transform.localScale = Vector3.one * size;
        go.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.Rock(rng.Next(4));
        go.AddComponent<MeshRenderer>().sharedMaterial = rock;
    }

    // --- Suelo y paredes -------------------------------------------------------------------------

    void BuildGround()
    {
        MeshBatch floor = new MeshBatch();
        floor.AddBox(new Vector3(0f, -1.5f, (EdgeZ - 50f) * 0.5f), new Vector3(80f, 3f, EdgeZ + 50f), Tile(4f, 4f));
        floor.Build("Ground", root, ground, false);

        // Paredes de roca a los lados; al sur solo escombros bajos para no tapar la camara.
        MeshBatch walls = new MeshBatch();
        for (float z = -46f; z < EdgeZ; z += 6f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float h = Range(5f, 12f);
                walls.AddBox(new Vector3(side * Range(38f, 41f), h * 0.5f - 0.5f, z + 3f), new Vector3(Range(7f, 10f), h, 7f), Tile(4f, 3.5f),
                    Quaternion.Euler(0f, Range(-12f, 12f), 0f));
                Boulder(new Vector3(side * Range(33.5f, 35.5f), 0.4f, z + Range(0f, 6f)), Range(2f, 4.5f));
            }
        }

        walls.Build("CampCliffs", root, cliff);

        for (float x = -34f; x <= 34f; x += 3.4f) Boulder(new Vector3(x + Range(-1f, 1f), 0.1f, Range(-45f, -42f)), Range(1.6f, 3.6f));
    }

    // --- El abismo -------------------------------------------------------------------------------

    void BuildAbyss()
    {
        // Labio irregular y la pared que cae.
        MeshBatch lip = new MeshBatch();
        for (float x = -40f; x < 40f; x += 4f)
        {
            float depth = Range(10f, 22f);
            lip.AddBox(new Vector3(x + 2f, -depth * 0.5f - 1f, EdgeZ - Range(0.4f, 1.6f)), new Vector3(4.4f, depth, 3f), Tile(4f, 3.5f));
            if (Mathf.Abs(x + 2f) > 6f) Boulder(new Vector3(x + Range(0f, 4f), 0.2f, EdgeZ - 0.4f), Range(1.2f, 2.4f));
        }

        lip.Build("AbyssLip", root, cliff);

        // La otra orilla, muy lejos, en escalones que se pierden en la bruma.
        MeshBatch far = new MeshBatch();
        for (int i = 0; i < 46; i++)
        {
            float x = Range(-130f, 130f);
            float z = Range(95f, 160f);
            float top = Range(-22f, 4f);
            far.AddBox(new Vector3(x, top - 40f, z), new Vector3(Range(9f, 22f), 80f, Range(8f, 18f)), Tile(4f, 3.5f),
                Quaternion.Euler(0f, Range(-25f, 25f), 0f));
        }

        for (int side = -1; side <= 1; side += 2)
        {
            for (float z = 24f; z < 100f; z += 11f)
            {
                float top = Range(-14f, 2f);
                far.AddBox(new Vector3(side * Range(46f, 62f), top - 35f, z), new Vector3(Range(14f, 24f), 70f, 12f), Tile(4f, 3.5f));
            }
        }

        far.Build("AbyssWalls", root, cliff, false);

        MeshBatch bottom = new MeshBatch();
        bottom.AddBox(new Vector3(0f, -78f, 110f), new Vector3(320f, 1f, 190f), Tile(1f, 1f));
        bottom.Build("AbyssBottom", root, dark, false);

        // Rocas que flotan: el Motor sigue moviendo piezas.
        for (int i = 0; i < 26; i++)
        {
            Vector3 p = new Vector3(Range(-34f, 34f), Range(-26f, 3f), Range(30f, 90f));
            GameObject go = new GameObject("FloatingRock");
            go.transform.SetParent(root, false);
            go.transform.position = p;

            GameObject body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            body.transform.localRotation = Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), 0f);
            body.transform.localScale = Vector3.one * Range(1.5f, 6f);
            body.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.Rock(rng.Next(4));
            body.AddComponent<MeshRenderer>().sharedMaterial = rock;
            body.AddComponent<Bobbing>().amplitude = Range(0.05f, 0.2f);

            if (i % 4 == 0) Halo(p + Vector3.down, new Color(0.55f, 0.75f, 1f, 0.35f), Range(3f, 6f));
        }

        // La Senal en Blanco.
        Vector3 signal = new Vector3(3f, -30f, 70f);
        MeshBatch core = new MeshBatch();
        core.Add(CityMeshes.Diamond(2.2f, 4.5f), signal);
        core.Build("SignalCore", root, white, false);

        Halo(signal, new Color(0.9f, 0.95f, 1f, 0.85f), 26f);
        Halo(signal, new Color(0.6f, 0.75f, 1f, 0.4f), 60f);

        SpriteRenderer beam = NewSprite(root, "SignalBeam", PixelSprites.Glow(), signal + Vector3.up * 26f, 1f, new Color(0.9f, 0.95f, 1f, 0.5f), false);
        beam.transform.localScale = new Vector3(3f, 62f, 1f);
        beam.gameObject.AddComponent<UprightBillboard>();

        AddLight(signal + Vector3.up * 8f, new Color(0.8f, 0.88f, 1f), 600f, 60f);

        for (int i = 0; i < 3; i++)
        {
            SpriteRenderer ring = NewSprite(root, "SignalRing", PixelSprites.Ring(), signal + Vector3.up * 2f, 1f, Color.white, false);
            ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            ring.gameObject.AddComponent<SignalRing>().phase = i / 3f;
        }

        // Barandas rotas en el borde (la grua deja un hueco en el centro).
        MeshBatch posts = new MeshBatch();
        for (float x = -34f; x <= 34f; x += 3f)
        {
            if (Mathf.Abs(x) < 6f) continue;
            posts.AddBox(new Vector3(x, 0.7f, EdgeZ - 2.2f), new Vector3(0.3f, 1.4f, 0.3f), Tile(1f, 1f));
            if (rng.NextDouble() < 0.75) posts.AddBox(new Vector3(x + 1.5f, 1.2f, EdgeZ - 2.2f), new Vector3(3f, 0.18f, 0.14f), Tile(1f, 1f),
                Quaternion.Euler(0f, 0f, Range(-5f, 5f)));
        }

        posts.Build("Railing", root, wood);
        Solid(new Vector3(-22f, 1.5f, EdgeZ - 2f), new Vector3(35f, 3f, 0.6f), false);
        Solid(new Vector3(22f, 1.5f, EdgeZ - 2f), new Vector3(35f, 3f, 0.6f), false);
    }

    // La grua con la que se baja: lo unico solido que asoma sobre el vacio.
    void BuildCrane()
    {
        MeshBatch planks = new MeshBatch();
        for (float z = EdgeZ - 1f; z <= EdgeZ + 7f; z += 1.1f)
            planks.AddBox(new Vector3(0f, -0.1f, z), new Vector3(Range(8.2f, 9f), 0.3f, 0.95f), Tile(2f, 2f));
        planks.Build("CranePlatform", root, wood);

        MeshBatch iron = new MeshBatch();
        for (int side = -1; side <= 1; side += 2)
        {
            iron.Add(CityMeshes.Cylinder(0.35f, 10f, 8, 1f, 1f), new Vector3(side * 5f, 0f, EdgeZ - 2f));
            iron.AddBox(new Vector3(side * 5f, 4.5f, EdgeZ + 1.5f), new Vector3(0.3f, 0.3f, 12f), Tile(1f, 1f), Quaternion.Euler(-38f, 0f, 0f));
            for (float z = EdgeZ; z <= EdgeZ + 7f; z += 2.3f)
                iron.AddBox(new Vector3(side * 4.4f, 0.7f, z), new Vector3(0.18f, 1.4f, 0.18f), Tile(1f, 1f));
            iron.AddBox(new Vector3(side * 4.4f, 1.35f, EdgeZ + 3.4f), new Vector3(0.16f, 0.16f, 7.4f), Tile(1f, 1f));
        }

        iron.AddBox(new Vector3(0f, 10f, EdgeZ - 2f), new Vector3(11f, 0.6f, 0.6f), Tile(1f, 1f));
        iron.AddBox(new Vector3(0f, 10.2f, EdgeZ + 2f), new Vector3(0.5f, 0.5f, 9f), Tile(1f, 1f));
        iron.AddBox(new Vector3(0f, 6.5f, EdgeZ + 6.3f), new Vector3(0.12f, 7.4f, 0.12f), Tile(1f, 1f));
        iron.Build("CraneFrame", root, rust);

        SpriteRenderer winch = NewSprite(root, "Winch", CityTextures.Gear(), new Vector3(0f, 10f, EdgeZ - 2.5f), 0.7f, new Color(0.85f, 0.6f, 0.45f), false);
        winch.gameObject.AddComponent<WorkshopGearSpin>();

        CaveProps.BuildTorch(root, new Vector3(-6.2f, 0f, EdgeZ - 3f), 3f);
        CaveProps.BuildTorch(root, new Vector3(6.2f, 0f, EdgeZ - 3f), 3f);
        Halo(new Vector3(0f, 2.5f, EdgeZ + 6.5f), new Color(1f, 0.75f, 0.4f, 0.4f), 5f);

        Solid(new Vector3(-4.6f, 1.5f, EdgeZ + 3f), new Vector3(0.4f, 3f, 10f), false);
        Solid(new Vector3(4.6f, 1.5f, EdgeZ + 3f), new Vector3(0.4f, 3f, 10f), false);
        Solid(new Vector3(0f, 1.5f, EdgeZ + 7f), new Vector3(10f, 3f, 0.4f), false);
    }

    // --- Campamento ------------------------------------------------------------------------------

    void BuildFire(Vector3 at)
    {
        MeshBatch logs = new MeshBatch();
        for (int i = 0; i < 4; i++)
            logs.AddBox(at + Vector3.up * (0.25f + i * 0.08f), new Vector3(2.6f, 0.34f, 0.34f), Tile(1f, 1f), Quaternion.Euler(0f, i * 45f, 0f));
        logs.Build("FireLogs", root, wood);

        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f;
            Boulder(at + new Vector3(Mathf.Cos(a), 0.1f, Mathf.Sin(a)) * 1.7f, 1f);
        }

        MeshBatch flames = new MeshBatch();
        flames.Add(CityMeshes.Diamond(0.5f, 0.9f), at + Vector3.up * 1.1f);
        flames.Add(CityMeshes.Diamond(0.3f, 0.6f), at + new Vector3(0.45f, 0.8f, 0.2f));
        flames.Add(CityMeshes.Diamond(0.25f, 0.5f), at + new Vector3(-0.4f, 0.75f, -0.15f));
        flames.Build("Flames", root, amber, false);

        Halo(at + Vector3.up * 1.2f, new Color(1f, 0.6f, 0.25f, 0.55f), 8f);
        AddLight(at + Vector3.up * 2.2f, new Color(1f, 0.62f, 0.3f), 40f, 24f).gameObject.AddComponent<CampFlicker>();
        Solid(at + Vector3.up, new Vector3(2.8f, 2f, 2.8f), false);

        // Gente alrededor de la hoguera.
        Person("Chatarrero", at + new Vector3(-3.6f, 0f, 0.6f), false, new Color(0.85f, 0.72f, 0.62f), 0.6f);
        Person("Minera", at + new Vector3(3.3f, 0f, 1.6f), true, new Color(0.62f, 0.75f, 1f), 2.1f);
        Person("Buscador", at + new Vector3(2.4f, 0f, -3f), false, new Color(0.8f, 0.65f, 0.85f), 3.4f);
    }

    void Person(string name, Vector3 position, bool second, Color tint, float phase)
    {
        SpriteRenderer sr = NewSprite(root, name, CityTextures.Merchant(second, false), position, 1f, tint, true);
        sr.sortingOrder = 2;

        CityMerchantIdle idle = sr.gameObject.AddComponent<CityMerchantIdle>();
        idle.rendererToAnimate = sr;
        idle.openEyes = sr.sprite;
        idle.closedEyes = CityTextures.Merchant(second, true);
        idle.phase = phase;

        GameObject presence = new GameObject(name + "Collider");
        presence.transform.SetParent(colliders, false);
        presence.transform.position = position;
        CapsuleCollider capsule = presence.AddComponent<CapsuleCollider>();
        capsule.center = new Vector3(0f, 0.75f, 0f);
        capsule.height = 1.5f;
        capsule.radius = 0.4f;
        presence.layer = LayerMask.NameToLayer("Ignore Raycast");

        SpriteRenderer shadow = NewSprite(root, "Shadow", PixelSprites.BlobShadow(), position + Vector3.up * 0.07f, 1f, new Color(0.04f, 0.02f, 0.08f, 0.6f), false);
        shadow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        shadow.transform.localScale = new Vector3(2.2f, 1.3f, 1f);
        shadow.sortingOrder = -2;
    }

    // Puesto abierto: mostrador, toldo inclinado sobre cuatro palos y cajas.
    void Stall(Vector3 at, Material tarp, float width)
    {
        MeshBatch poles = new MeshBatch();
        for (int sx = -1; sx <= 1; sx += 2)
        {
            poles.Add(CityMeshes.Cylinder(0.16f, 4.6f, 6, 1f, 1f), at + new Vector3(sx * width * 0.5f, 0f, -1.2f));
            poles.Add(CityMeshes.Cylinder(0.16f, 5.4f, 6, 1f, 1f), at + new Vector3(sx * width * 0.5f, 0f, 2.6f));
        }

        poles.AddBox(at + new Vector3(0f, 1.15f, 0.4f), new Vector3(width - 1f, 0.25f, 1.4f), Tile(1f, 1f));
        poles.AddBox(at + new Vector3(0f, 0.55f, 0.4f), new Vector3(width - 1.6f, 1.1f, 1.1f), Tile(1f, 1f));
        poles.Build("StallFrame", root, wood);

        MeshBatch cloth = new MeshBatch();
        cloth.AddBox(at + new Vector3(0f, 5.1f, 0.7f), new Vector3(width + 1.2f, 0.18f, 4.8f), Tile(2f, 4f), Quaternion.Euler(-11f, 0f, 0f));
        cloth.Build("StallTarp", root, tarp);

        MeshBatch crates = new MeshBatch();
        for (int i = 0; i < 4; i++)
        {
            float size = Range(0.9f, 1.5f);
            float side = i < 2 ? -1f : 1f;
            crates.AddBox(at + new Vector3(side * (width * 0.5f + Range(0.8f, 1.8f)), size * 0.5f, Range(-0.8f, 2.4f)), Vector3.one * size, Tile(1f, 1f),
                Quaternion.Euler(0f, Range(0f, 90f), 0f));
        }

        crates.Build("StallCrates", root, wood);

        Solid(at + new Vector3(0f, 1f, 0.4f), new Vector3(width - 0.6f, 2f, 1.6f), false);
    }

    void BuildBuyers(Vector3 at)
    {
        Stall(at, tarpRed, 8f);
        Person("IriaCompradora", at + new Vector3(0f, 0f, 1.9f), true, Color.white, 0f);

        // Un mapa grande colgado: aqui se compran cartuchos.
        NewSprite(root, "BuyerSign", CityTextures.AtlasSign(), at + new Vector3(0f, 7f, -0.6f), 0.95f, Color.white, true);
        Halo(at + new Vector3(0f, 7f, -0.6f), new Color(0.4f, 0.9f, 1f, 0.35f), 5.5f);
        AddLight(at + new Vector3(0f, 3.8f, -1f), new Color(0.55f, 0.9f, 1f), 14f, 13f);

        MeshBatch scrolls = new MeshBatch();
        for (int i = 0; i < 3; i++)
            scrolls.Add(CityMeshes.Cylinder(0.2f, 1.3f, 8, 1f, 1f), at + new Vector3(-1.6f + i * 0.55f, 1.45f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
        scrolls.Build("BuyerRolledMaps", root, corp);
    }

    void BuildWorkshop(Vector3 at)
    {
        Stall(at, brass, 8f);
        Person("BrunoHerrero", at + new Vector3(0f, 0f, 1.9f), false, Color.white, 1.8f);

        MeshBatch shed = new MeshBatch();
        shed.AddBox(at + new Vector3(0f, 2.6f, 4.4f), new Vector3(9f, 5.2f, 1f), Tile(2f, 2f));
        shed.AddBox(at + new Vector3(3.4f, 5.6f, 4.4f), new Vector3(1.1f, 3f, 1.1f), Tile(1f, 1f));
        shed.Build("WorkshopShed", root, rust);
        Solid(at + new Vector3(0f, 2.6f, 4.4f), new Vector3(9f, 5.2f, 1f));

        NewSprite(root, "ToolSign", CityTextures.ToolSign(), at + new Vector3(0f, 7f, -0.6f), 0.85f, Color.white, true);
        SpriteRenderer gear = NewSprite(root, "ShedGear", CityTextures.Gear(), at + new Vector3(-3f, 4f, 3.8f), 0.8f, Color.white, false);
        gear.gameObject.AddComponent<WorkshopGearSpin>();

        AddLight(at + new Vector3(0f, 3.8f, -1f), new Color(1f, 0.68f, 0.35f), 16f, 13f);
        Halo(at + new Vector3(3.4f, 7.8f, 4.4f), new Color(1f, 0.5f, 0.2f, 0.55f), 3.5f);
    }

    void BuildSmuggler(Vector3 at)
    {
        MeshBatch tent = new MeshBatch();
        tent.Add(CityMeshes.Cone(4.2f, 5.6f, 6, 2f), at + new Vector3(0f, 0f, 2.6f));
        tent.Build("SmugglerTent", root, tarpPurple);
        Solid(at + new Vector3(0f, 1.5f, 3f), new Vector3(4.4f, 3f, 3.6f), false);

        MeshBatch table = new MeshBatch();
        table.AddBox(at + new Vector3(0f, 0.55f, -0.4f), new Vector3(3f, 1.1f, 1f), Tile(1f, 1f));
        table.Build("SmugglerTable", root, wood);
        Solid(at + new Vector3(0f, 1f, -0.4f), new Vector3(3f, 2f, 1f), false);

        Person("Contrabandista", at + new Vector3(0f, 0f, 0.5f), false, new Color(0.6f, 0.42f, 0.8f), 2.6f);

        // Mercancia que brilla de forma poco sana.
        MeshBatch wares = new MeshBatch();
        wares.Add(CityMeshes.Diamond(0.22f, 0.4f), at + new Vector3(-0.9f, 1.55f, -0.4f));
        wares.Add(CityMeshes.Diamond(0.16f, 0.3f), at + new Vector3(0.2f, 1.45f, -0.5f));
        wares.Add(CityMeshes.Diamond(0.26f, 0.45f), at + new Vector3(1f, 1.6f, -0.35f));
        wares.Build("SmugglerWares", root, Emissive("CampViolet", new Color(0.72f, 0.35f, 1f), 3f), false);

        Halo(at + new Vector3(0f, 1.8f, -0.6f), new Color(0.7f, 0.35f, 1f, 0.45f), 4.5f);
        AddLight(at + new Vector3(0f, 3f, -1.4f), new Color(0.72f, 0.4f, 1f), 18f, 12f);
    }

    // Modulo prefabricado de la corporacion minera: limpio, frio y cerrado.
    void BuildCorporate(Vector3 at)
    {
        MeshBatch body = new MeshBatch();
        body.AddBox(at + new Vector3(0f, 2.2f, 0f), new Vector3(9f, 4.4f, 5.4f), Tile(4f, 4f));
        body.AddBox(at + new Vector3(0f, 4.6f, 0f), new Vector3(9.6f, 0.4f, 6f), Tile(2f, 2f));
        body.Add(CityMeshes.Cylinder(0.12f, 4f, 6, 1f, 1f), at + new Vector3(3.2f, 4.8f, 0f));
        body.Build("CorpModule", root, corp);
        Solid(at + new Vector3(0f, 2.2f, 0f), new Vector3(9f, 4.4f, 5.4f));

        MeshBatch lights = new MeshBatch();
        for (int i = 0; i < 3; i++) lights.AddBox(at + new Vector3(-2.6f + i * 2.6f, 2.8f, -2.76f), new Vector3(1.4f, 0.7f, 0.08f), Tile(1f, 1f));
        lights.AddBox(at + new Vector3(3.2f, 9f, 0f), new Vector3(0.4f, 0.4f, 0.4f), Tile(1f, 1f));
        lights.Build("CorpLights", root, cyan, false);

        AddLight(at + new Vector3(0f, 3f, -4f), new Color(0.5f, 0.8f, 1f), 12f, 12f);
        Person("Corporativo", at + new Vector3(-5.6f, 0f, -1.6f), true, new Color(0.75f, 0.88f, 1f), 1.1f);
    }

    // Chatarra suelta, tubos y faroles.
    void BuildScrap()
    {
        Vector3[] piles =
        {
            new Vector3(-29f, 0f, 14f), new Vector3(28f, 0f, 13f), new Vector3(-28f, 0f, -4f), new Vector3(30f, 0f, -3f),
            new Vector3(-27f, 0f, -30f), new Vector3(27f, 0f, -32f), new Vector3(-9f, 0f, -38f), new Vector3(12f, 0f, -39f),
            new Vector3(-10f, 0f, 12f), new Vector3(10.5f, 0f, 13f)
        };

        MeshBatch metal = new MeshBatch();
        MeshBatch pipes = new MeshBatch();

        foreach (Vector3 p in piles)
        {
            for (int i = 0; i < 7; i++)
            {
                Vector3 offset = new Vector3(Range(-2.2f, 2.2f), Range(0.1f, 0.9f), Range(-1.8f, 1.8f));
                metal.AddBox(p + offset, new Vector3(Range(0.5f, 1.8f), Range(0.25f, 1f), Range(0.4f, 1.4f)), Tile(1f, 1f),
                    Quaternion.Euler(Range(-25f, 25f), Range(0f, 180f), Range(-25f, 25f)));
            }

            pipes.Add(CityMeshes.Cylinder(Range(0.18f, 0.34f), Range(2f, 3.6f), 8, 1f, 1f), p + new Vector3(Range(-1f, 1f), 0.7f, Range(-1f, 1f)),
                Quaternion.Euler(Range(55f, 95f), Range(0f, 360f), 0f), Vector3.one);
            Solid(p + Vector3.up, new Vector3(3.6f, 2f, 3f), false);
        }

        metal.Build("ScrapPiles", root, rust);
        pipes.Build("ScrapPipes", root, brass);

        // Faroles que guian desde la llegada hasta la grua.
        MeshBatch posts = new MeshBatch();
        MeshBatch lamps = new MeshBatch();
        for (float z = -28f; z <= 12f; z += 10f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 p = new Vector3(side * 7f, 0f, z);
                posts.Add(CityMeshes.Cylinder(0.12f, 3.2f, 6, 1f, 1f), p);
                lamps.AddBox(p + Vector3.up * 3.4f, new Vector3(0.45f, 0.6f, 0.45f), Tile(1f, 1f));
                Halo(p + Vector3.up * 3.4f, new Color(1f, 0.72f, 0.38f, 0.28f), 2.2f);
                if (side < 0 || z > -10f) AddLight(p + Vector3.up * 3.2f, new Color(1f, 0.72f, 0.4f), 6f, 11f);
            }
        }

        posts.Build("CampPosts", root, wood);
        lamps.Build("CampLamps", root, amber, false);
    }

    // Grava, tuercas y tablas por el suelo: el campamento es un vertedero, no una plaza.
    void BuildDebris()
    {
        MeshBatch scraps = new MeshBatch();
        MeshBatch boards = new MeshBatch();

        for (int i = 0; i < 150; i++)
        {
            Vector3 p = new Vector3(Range(-31f, 31f), 0.04f, Range(-39f, EdgeZ - 4f));
            if (Mathf.Abs(p.x) < 3f) continue;   // el camino a la grua queda limpio

            if (i % 3 == 0)
                boards.AddBox(p, new Vector3(Range(0.8f, 2.2f), 0.07f, Range(0.18f, 0.32f)), Tile(1f, 1f), Quaternion.Euler(0f, Range(0f, 180f), 0f));
            else
                scraps.AddBox(p, new Vector3(Range(0.12f, 0.5f), Range(0.07f, 0.2f), Range(0.12f, 0.45f)), Tile(1f, 1f),
                    Quaternion.Euler(0f, Range(0f, 180f), 0f));
        }

        scraps.Build("Debris", root, rust, false);
        boards.Build("Planks", root, wood, false);

        for (int i = 0; i < 40; i++)
        {
            Vector3 p = new Vector3(Range(-30f, 30f), 0.02f, Range(-39f, EdgeZ - 4f));
            if (Mathf.Abs(p.x) >= 3f) Boulder(p, Range(0.3f, 0.8f));
        }
    }

    void BuildBounds()
    {
        Solid(new Vector3(-34f, 5f, -12f), new Vector3(1f, 10f, 70f), false);
        Solid(new Vector3(34f, 5f, -12f), new Vector3(1f, 10f, 70f), false);
        Solid(new Vector3(0f, 5f, -41f), new Vector3(70f, 10f, 1f), false);
    }

    void BuildPoints()
    {
        new CityPoint("COMPRADORES", "PAGAN POR SABER QUÉ HAY ABAJO.",
            new Vector3(-17f, 0f, 4f), 6.5f, CityPoint.Action.Sell) { labelHeight = 9.5f };

        new CityPoint("TALLER DE BRUNO", "CHATARRA CONVERTIDA EN PIEZAS PARA TIKA.",
            new Vector3(17f, 0f, 4f), 6.5f, CityPoint.Action.Shop) { labelHeight = 9.5f };

        new CityPoint("CONTRABANDISTA", "BOBINAS BARATAS... Y COSAS QUE NO CONVIENE PREGUNTAR.",
            new Vector3(-16f, 0f, -16f), 5.5f, CityPoint.Action.Smuggle) { labelHeight = 7f };

        new CityPoint("SECTOR NULO", "LA CUEVA ESTÁ VIVA. NADIE MÁS BAJA.",
            new Vector3(0f, 0f, EdgeZ + 3f), 6f, CityPoint.Action.Expedition) { labelHeight = 8f };
    }

    void PreparePlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("Campamento: no se encontro al jugador (instancia del prefab Player en la escena City).");
            return;
        }

        CharacterController controller = player.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        player.transform.SetPositionAndRotation(PlayerStart, Quaternion.LookRotation(Vector3.forward));
        if (controller != null) controller.enabled = true;

        // En la superficie no se lanzan bobinas ni los pasos alertan a nadie.
        PlayerThrow thrower = player.GetComponent<PlayerThrow>();
        if (thrower != null) thrower.enabled = false;
        NoiseVisuals.showFootsteps = false;

        campMovement = player.GetComponent<PlayerMovement>();
        if (campMovement != null)
        {
            originalMoveSpeed = campMovement.speed;
            campMovement.speed = campMoveSpeed;
        }

        foreach (SpriteRenderer sr in player.GetComponentsInChildren<SpriteRenderer>())
        {
            sr.color = new Color(0.92f, 0.88f, 0.95f, sr.color.a);
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}

// Titileo de la hoguera.
public class CampFlicker : MonoBehaviour
{
    Light flame;
    float baseIntensity;

    void Awake()
    {
        flame = GetComponent<Light>();
        baseIntensity = flame.intensity;
    }

    void Update()
    {
        flame.intensity = baseIntensity * (0.82f + 0.36f * Mathf.PerlinNoise(Time.time * 5f, 0.4f));
    }
}

// Ondas que suben desde la Senal en Blanco.
public class SignalRing : MonoBehaviour
{
    public float phase;

    SpriteRenderer sprite;

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        float t = Mathf.Repeat(Time.time * 0.22f + phase, 1f);
        transform.localScale = Vector3.one * Mathf.Lerp(2f, 14f, t);
        sprite.color = new Color(0.9f, 0.95f, 1f, 0.7f * (1f - t));
    }
}
