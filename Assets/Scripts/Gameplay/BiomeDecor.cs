using System.Collections.Generic;
using UnityEngine;

// Decorado luminoso del bioma (cristales, hongos, grietas de brasa) repartido por el suelo de la cueva.
// Da identidad a cada expedicion y sirve de referencia visual al recorrer la oscuridad.
public static class BiomeDecor
{
    static readonly List<GameObject> props = new List<GameObject>();
    static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

    static Material Emissive(Color color)
    {
        if (materials.TryGetValue(color, out Material cached) && cached != null) return cached;

        Material m = CaveVisuals.Create("Decor " + ColorUtility.ToHtmlStringRGB(color), Texture2D.whiteTexture, color * 0.3f);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * 2.8f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        materials[color] = m;
        return m;
    }

    public static void Spawn(BiomeDef biome)
    {
        foreach (GameObject old in props)
        {
            if (old != null) Object.Destroy(old);
        }
        props.Clear();

        if (biome == null || Pathfinder.Instance == null || WorldGenerator.Instance == null) return;

        WorldGenerator world = WorldGenerator.Instance;
        Vector3 entrance = world.CoordToWorld(world.entrancePoint, 0f);
        int lights = 0;

        for (int i = 0; i < biome.decorCount; i++)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                Vector2Int cell = new Vector2Int(Random.Range(1, world.width - 1), Random.Range(1, world.height - 1));
                if (!Pathfinder.Instance.IsWalkable(cell)) continue;

                Vector3 position = world.CoordToWorld(cell, 0f) + new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f));
                if (Vector3.Distance(position, entrance) < 7f) continue;

                // Pocas luces reales (cuestan); el resto brilla por emision y halo.
                bool withLight = lights < 10 && Random.value < 0.35f;
                if (withLight) lights++;

                props.Add(Build(biome, position, withLight));
                break;
            }
        }
    }

    static GameObject Build(BiomeDef biome, Vector3 position, bool withLight)
    {
        GameObject prop = new GameObject("Decor " + biome.decor);
        prop.transform.position = position;

        Color color = biome.decorColor;
        float haloHeight = 0.5f;

        switch (biome.decor)
        {
            case "mushroom":
                BuildMushroom(prop.transform, color);
                haloHeight = 0.45f;
                break;
            case "ember":
                BuildEmber(prop.transform, color);
                haloHeight = 0.1f;
                break;
            default:
                BuildCrystals(prop.transform, color);
                haloHeight = 0.7f;
                break;
        }

        GameObject halo = new GameObject("Halo");
        halo.transform.SetParent(prop.transform, false);
        halo.transform.localPosition = Vector3.up * haloHeight;
        halo.transform.localScale = Vector3.one * Random.Range(2.2f, 3.4f);
        SpriteRenderer sr = halo.AddComponent<SpriteRenderer>();
        sr.sprite = PixelSprites.Glow();
        sr.color = new Color(color.r, color.g, color.b, 0.2f);
        halo.AddComponent<Billboard>();

        if (withLight)
        {
            GameObject lightObject = new GameObject("Light");
            lightObject.transform.SetParent(prop.transform, false);
            lightObject.transform.localPosition = Vector3.up * 0.8f;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = 2.5f;
            light.range = 5f;
            light.shadows = LightShadows.None;
        }

        return prop;
    }

    // Racimo de 2 o 3 cristales de distinto tamano.
    static void BuildCrystals(Transform parent, Color color)
    {
        int n = Random.Range(2, 4);

        for (int i = 0; i < n; i++)
        {
            GameObject crystal = new GameObject("Crystal");
            crystal.transform.SetParent(parent, false);
            crystal.transform.localPosition = new Vector3(Random.Range(-0.3f, 0.3f), 0.45f, Random.Range(-0.3f, 0.3f));
            crystal.transform.localRotation = Quaternion.Euler(Random.Range(-14f, 14f), Random.Range(0f, 360f), Random.Range(-14f, 14f));
            crystal.transform.localScale = Vector3.one * Random.Range(0.6f, 1.2f);
            crystal.AddComponent<MeshFilter>().sharedMesh = CityMeshes.Diamond(0.22f, 0.55f);
            crystal.AddComponent<MeshRenderer>().sharedMaterial = Emissive(color);
        }
    }

    // Seta con tallo y sombrero que se mece.
    static void BuildMushroom(Transform parent, Color color)
    {
        float scale = Random.Range(0.7f, 1.3f);

        GameObject stem = new GameObject("Stem");
        stem.transform.SetParent(parent, false);
        stem.transform.localScale = Vector3.one * scale;
        stem.AddComponent<MeshFilter>().sharedMesh = CityMeshes.Cylinder(0.07f, 0.4f, 8, 1f, 1f);
        stem.AddComponent<MeshRenderer>().sharedMaterial = Emissive(Color.Lerp(color, Color.white, 0.5f));

        GameObject cap = new GameObject("Cap");
        cap.transform.SetParent(parent, false);
        cap.transform.localPosition = Vector3.up * 0.38f * scale;
        cap.transform.localScale = new Vector3(scale, scale * 0.8f, scale);
        cap.AddComponent<MeshFilter>().sharedMesh = CityMeshes.Dome(0.28f, 5, 10, 1f);
        cap.AddComponent<MeshRenderer>().sharedMaterial = Emissive(color);
    }

    // Grieta de brasa a ras de suelo: un destello plano que late.
    static void BuildEmber(Transform parent, Color color)
    {
        GameObject glow = new GameObject("Vent");
        glow.transform.SetParent(parent, false);
        glow.transform.localPosition = Vector3.up * 0.04f;
        glow.transform.localRotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
        glow.transform.localScale = new Vector3(Random.Range(0.8f, 1.4f), Random.Range(0.4f, 0.7f), 1f);

        SpriteRenderer sr = glow.AddComponent<SpriteRenderer>();
        sr.sprite = PixelSprites.Glow();
        sr.color = new Color(color.r, color.g, color.b, 0.9f);
        glow.AddComponent<Bobbing>().amplitude = 0f;
    }
}
