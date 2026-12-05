using UnityEngine;

// Materiales de la cueva generados por codigo. Se clonan del material Lit que ya usa el mundo
// (asi el shader entra en el build) y solo cambian sus texturas.
public static class CaveVisuals
{
    static Material template;
    static Material wall;
    static Material roof;
    static Material floorPlane;
    static Material floorWorld;
    static Material rock;
    static Material wood;
    static BiomeDef biome;

    // Cambia el bioma: las texturas de roca, techo y suelo se regeneran recoloreadas la proxima vez que se pidan.
    public static void SetBiome(BiomeDef next)
    {
        if (next == biome) return;

        biome = next;
        wall = null;
        roof = null;
        floorPlane = null;
        floorWorld = null;
    }

    // Mapa de gradiente: la luminosidad de cada pixel decide su color entre oscuro, medio y claro del bioma.
    // Se mezcla con el original para conservar musgo, guijarros y grietas.
    static Texture2D Grade(Texture2D source, Color dark, Color mid, Color light, float amount)
    {
        Color32[] pixels = source.GetPixels32();
        float min = 1f, max = 0f;

        foreach (Color32 p in pixels)
        {
            if (p.a == 0) continue;
            float l = (p.r * 0.3f + p.g * 0.59f + p.b * 0.11f) / 255f;
            if (l < min) min = l;
            if (l > max) max = l;
        }

        float range = Mathf.Max(0.001f, max - min);

        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 p = pixels[i];
            if (p.a == 0) continue;

            float l = (p.r * 0.3f + p.g * 0.59f + p.b * 0.11f) / 255f;
            float t = Mathf.Clamp01((l - min) / range);
            Color mapped = t < 0.5f ? Color.Lerp(dark, mid, t * 2f) : Color.Lerp(mid, light, (t - 0.5f) * 2f);
            Color blended = Color.Lerp((Color)p, mapped, amount);
            blended.a = 1f;
            pixels[i] = blended;
        }

        Texture2D result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        result.filterMode = source.filterMode;
        result.wrapMode = source.wrapMode;
        result.SetPixels32(pixels);
        result.Apply(false, false);
        Object.Destroy(source);
        return result;
    }

    static Texture2D RockTexture()
    {
        Texture2D t = PixelTextures.RockWall();
        return biome != null && biome.recolor ? Grade(t, biome.rockDark, biome.rockMid, biome.rockLight, 0.82f) : t;
    }

    static Texture2D FloorTexture()
    {
        Texture2D t = PixelTextures.Floor();
        return biome != null && biome.recolor ? Grade(t, biome.floorDark, biome.floorMid, biome.floorLight, 0.82f) : t;
    }

    static Texture2D RoofTexture()
    {
        Texture2D t = PixelTextures.Roof();
        return biome != null && biome.recolor ? Grade(t, biome.rockDark * 0.7f, biome.rockDark, biome.rockMid * 0.8f, 0.9f) : t;
    }

    public static void Init(Renderer source)
    {
        if (template != null) return;
        if (source != null && source.sharedMaterial != null) template = source.sharedMaterial;
    }

    public static Material Create(string name, Texture2D texture, Color tint)
    {
        Material m;

        if (template != null)
        {
            m = new Material(template);
        }
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            m = new Material(shader);
        }

        m.name = name;
        SetTexture(m, texture);

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", 0f);
        if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 0f);

        m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");

        return m;
    }

    static void SetTexture(Material m, Texture2D texture)
    {
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texture);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", texture);
    }

    static void SetTiling(Material m, Vector2 scale)
    {
        if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", scale);
        if (m.HasProperty("_MainTex")) m.SetTextureScale("_MainTex", scale);
    }

    public static Material Wall
    {
        get
        {
            if (wall == null) wall = Create("Cave Wall", RockTexture(), Color.white);
            return wall;
        }
    }

    // El techo casi no recibe luz de la linterna: se ve por una emision tenue para que la masa de roca
    // se lea contra el fondo negro sin delatar la cueva que aun no se ha recorrido.
    public static Material Roof
    {
        get
        {
            if (roof == null)
            {
                Texture2D tex = RoofTexture();
                roof = Create("Cave Roof", tex, new Color(0.8f, 0.8f, 0.9f));

                if (roof.HasProperty("_EmissionColor"))
                {
                    roof.EnableKeyword("_EMISSION");
                    roof.SetColor("_EmissionColor", new Color(3f, 2.8f, 4f));
                    if (roof.HasProperty("_EmissionMap")) roof.SetTexture("_EmissionMap", tex);
                    roof.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
            }

            return roof;
        }
    }

    // Suelo del mapa: el plano de Unity mide 10x10 y se escala a (ancho, alto), asi que el tiling va en baldosas de 2 m.
    public static Material FloorPlane(int width, int height)
    {
        if (floorPlane == null) floorPlane = Create("Cave Floor", FloorTexture(), Color.white);
        SetTiling(floorPlane, new Vector2(width / 2f, height / 2f));
        return floorPlane;
    }

    // Suelo con UV ya en metros (cajas procedurales).
    public static Material FloorWorld
    {
        get
        {
            if (floorWorld == null) floorWorld = Create("Cave Floor World", FloorTexture(), Color.white);
            return floorWorld;
        }
    }

    public static Material Rock
    {
        get
        {
            if (rock == null) rock = Create("Throwable Rock", PixelTextures.RockProp(), Color.white);
            return rock;
        }
    }

    public static Material Wood
    {
        get
        {
            if (wood == null) wood = Create("Torch Wood", PixelTextures.Wood(), Color.white);
            return wood;
        }
    }
}
