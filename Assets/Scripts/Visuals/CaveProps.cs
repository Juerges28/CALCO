using UnityEngine;

// Modelos procedurales en pixel art: roca arrojadiza, camara de entrada con antorchas y baliza de extraccion.
public static class CaveProps
{
    static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    static SpriteRenderer SpriteObject(string name, Transform parent, Sprite sprite, Color color, Vector3 localPosition, float scale)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        return sr;
    }

    static Light LightObject(string name, Transform parent, Vector3 localPosition, Color color, float intensity, float range)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;

        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        return light;
    }

    public static void DressRock(GameObject rock)
    {
        // El prefab sigue siendo una esfera fisica; lo que se ve es una bobina de tungsteno.
        MeshRenderer renderer = rock.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.enabled = false;
        rock.transform.localScale = Vector3.one * 0.7f;

        GameObject art = new GameObject("Coil");
        art.transform.SetParent(rock.transform, false);
        Sprite sprite = ItemIcons.Get("rock");
        art.transform.localScale = Vector3.one * (0.95f / sprite.bounds.size.x / 0.7f);

        SpriteRenderer sr = art.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 8;
        FogOfWar.Raise(sr);
        art.AddComponent<Billboard>();
        AddTrail(rock);
    }

    static Material trailMaterial;

    static void AddTrail(GameObject rock)
    {
        if (trailMaterial == null) trailMaterial = new Material(Shader.Find("Sprites/Default"));

        TrailRenderer trail = rock.AddComponent<TrailRenderer>();
        trail.sharedMaterial = trailMaterial;
        trail.time = 0.4f;
        trail.minVertexDistance = 0.1f;
        trail.alignment = LineAlignment.View;
        trail.startWidth = 0.3f;
        trail.endWidth = 0f;
        trail.startColor = new Color(1f, 0.9f, 0.6f, 0.85f);
        trail.endColor = new Color(1f, 0.9f, 0.6f, 0f);
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Camara de entrada: el prefab Spawn trae tres cubos como paredes y nada mas.
    public static void DecorateSpawn(Transform spawn, float wallHeight, float visualHeight)
    {
        foreach (Transform child in spawn)
        {
            if (child.name == "Wall") DressWall(child, visualHeight);
        }

        BuildEntranceFloor(spawn);
        BuildTorches(spawn, wallHeight);
        BuildDaylight(spawn);

        ExtractionZone zone = spawn.GetComponentInChildren<ExtractionZone>();
        if (zone != null) BuildExtractionBeacon(zone.transform);
    }

    static void DressWall(Transform wall, float wallHeight)
    {
        MeshFilter filter = wall.GetComponent<MeshFilter>();
        MeshRenderer renderer = wall.GetComponent<MeshRenderer>();
        if (filter == null || renderer == null) return;

        Vector3 scale = wall.localScale;
        scale.y = wallHeight;
        wall.localScale = scale;

        Vector3 position = wall.localPosition;
        position.y = wallHeight * 0.5f;
        wall.localPosition = position;

        // Caja unitaria con UV calculadas para el tamano final, porque el Transform la estira.
        Vector2 tile = new Vector2(2f, wallHeight);
        filter.sharedMesh = ProceduralMeshes.Box(Vector3.one, tile, wall.lossyScale);
        renderer.sharedMaterial = CaveVisuals.Wall;
    }

    static void BuildEntranceFloor(Transform spawn)
    {
        Vector3 size = new Vector3(20f, 0.1f, 10f);
        GameObject floor = MeshObject("EntranceFloor", spawn, ProceduralMeshes.Box(size, new Vector2(2f, 2f)),
            CaveVisuals.FloorWorld, new Vector3(0f, -0.05f, -5f));

        BoxCollider col = floor.AddComponent<BoxCollider>();
        col.size = size;
    }

    static void BuildTorches(Transform spawn, float wallHeight)
    {
        Vector3[] spots =
        {
            new Vector3(-8.5f, 0f, -2.5f), new Vector3(8.5f, 0f, -2.5f),
            new Vector3(-8.5f, 0f, -7.5f), new Vector3(8.5f, 0f, -7.5f),
            new Vector3(-4f, 0f, -8.6f), new Vector3(4f, 0f, -8.6f)
        };

        for (int i = 0; i < spots.Length; i++)
        {
            BuildTorch(spawn, spots[i], wallHeight);
        }
    }

    public static void BuildTorch(Transform parent, Vector3 localPosition, float wallHeight)
    {
        GameObject torch = new GameObject("Torch");
        torch.transform.SetParent(parent, false);
        torch.transform.localPosition = localPosition;

        float postHeight = Mathf.Min(1.7f, wallHeight - 1.2f);
        MeshObject("Post", torch.transform, ProceduralMeshes.Box(new Vector3(0.25f, postHeight, 0.25f), new Vector2(0.5f, 0.5f)),
            CaveVisuals.Wood, new Vector3(0f, postHeight * 0.5f, 0f));

        Sprite[] frames = PixelSprites.Flame();
        float top = postHeight + 0.05f;

        SpriteRenderer halo = SpriteObject("Halo", torch.transform, PixelSprites.Glow(), new Color(1f, 0.6f, 0.25f, 0.35f),
            new Vector3(0f, top + 0.35f, 0f), 3.2f);
        halo.gameObject.AddComponent<Billboard>();
        halo.sortingOrder = -1;

        SpriteRenderer flame = SpriteObject("Flame", torch.transform, frames[0], Color.white, new Vector3(0f, top, 0f), 1.3f);
        flame.gameObject.AddComponent<Billboard>();

        Light light = LightObject("Light", torch.transform, new Vector3(0f, top + 0.6f, 0f), CavePalette.Torch, 3f, 8f);

        TorchFlicker flicker = torch.AddComponent<TorchFlicker>();
        flicker.torchLight = light;
        flicker.flame = flame;
        flicker.halo = halo;
        flicker.frames = frames;
        flicker.baseIntensity = light.intensity;
    }

    // Luz fria desde arriba: la camara de entrada esta al aire libre, es lo unico que no es cueva.
    static void BuildDaylight(Transform spawn)
    {
        GameObject go = new GameObject("Daylight");
        go.transform.SetParent(spawn, false);
        go.transform.localPosition = new Vector3(0f, 14f, -5f);
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        Light light = go.AddComponent<Light>();
        light.type = LightType.Spot;
        light.color = CavePalette.Daylight;
        light.intensity = 6f;
        light.range = 26f;
        light.spotAngle = 80f;
        light.innerSpotAngle = 40f;
        light.shadows = LightShadows.None;
    }

    // Circulo ritual con dos pilares: marca donde se entrega el mapa.
    public static void BuildExtractionBeacon(Transform zone)
    {
        GameObject root = new GameObject("Beacon");
        root.transform.SetParent(zone, false);

        GameObject spinner = new GameObject("RuneSpinner");
        spinner.transform.SetParent(root.transform, false);
        spinner.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        spinner.AddComponent<RuneSpin>();

        SpriteRenderer rune = SpriteObject("Rune", spinner.transform, PixelSprites.Rune(), new Color(0.62f, 0.83f, 1f, 0.9f), Vector3.zero, 1f);
        rune.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        SpriteRenderer ground = SpriteObject("GroundGlow", root.transform, PixelSprites.Glow(), new Color(0.62f, 0.83f, 1f, 0.4f),
            new Vector3(0f, 0.03f, 0f), 6f);
        ground.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        Light light = LightObject("Light", root.transform, new Vector3(0f, 1.6f, 0f), CavePalette.Daylight, 4f, 9f);

        PulseGlow pulse = root.AddComponent<PulseGlow>();
        pulse.pulseLight = light;
        pulse.glow = ground;
        pulse.baseIntensity = light.intensity;
        pulse.baseAlpha = 0.4f;

        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 pillarPosition = new Vector3(side * 2.6f, 1.1f, 0f);
            MeshObject("Pillar", root.transform, ProceduralMeshes.Box(new Vector3(0.6f, 2.2f, 0.6f), new Vector2(2f, 3.5f)),
                CaveVisuals.Wall, pillarPosition);

            SpriteRenderer crystal = SpriteObject("Crystal", root.transform, PixelSprites.Glow(), new Color(0.62f, 0.83f, 1f, 0.9f),
                pillarPosition + Vector3.up * 1.4f, 0.9f);
            crystal.gameObject.AddComponent<Billboard>();
        }
    }
}
