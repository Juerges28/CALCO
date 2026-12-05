using UnityEngine;

// Cada expedicion transcurre en un bioma distinto: paleta de roca y suelo, luz ambiente, color de la linterna,
// particulas del aire y decorado luminoso propio. Ademas de variedad visual, cada uno cambia como se lee la cueva.
public class BiomeDef
{
    public string id;
    public string[] names;
    public string tagline;
    public Color accent;

    // Mapa de gradiente: la roca y el suelo se recolorean entre estos tres tonos (oscuro, medio, claro).
    public bool recolor = true;
    public Color rockDark, rockMid, rockLight;
    public Color floorDark, floorMid, floorLight;

    public Color ambient;
    public Color background;
    public Color lantern;

    public Color moteColor;
    public int moteCount = 60;

    // "crystal", "mushroom" o "ember".
    public string decor;
    public Color decorColor;
    public int decorCount = 30;
}

public static class Biomes
{
    static Color Hex(string h) { return CavePalette.Hex(h); }

    public static readonly BiomeDef[] All =
    {
        new BiomeDef
        {
            id = "amethyst", names = new[] { "GRUTA DE AMATISTA", "PROFUNDIDADES", "EL CORAZÓN DE PIEDRA" },
            tagline = "VETAS DE AMATISTA DEL SECTOR NULO", accent = new Color(1f, 0.71f, 0.33f), recolor = false,
            ambient = new Color(0.07f, 0.065f, 0.12f), background = new Color(0.015f, 0.012f, 0.025f), lantern = new Color(1f, 0.72f, 0.4f),
            moteColor = new Color(0.8f, 0.7f, 1f, 0.6f), moteCount = 50,
            decor = "crystal", decorColor = Hex("9a6cff"), decorCount = 24
        },
        new BiomeDef
        {
            id = "amber", names = new[] { "MINAS DE ÁMBAR", "LA VETA DORADA", "LAS GALERÍAS SIN LUZ" },
            tagline = "GALERÍAS ABANDONADAS DEL SECTOR NULO", accent = new Color(1f, 0.78f, 0.35f),
            rockDark = Hex("1f1308"), rockMid = Hex("5a3a16"), rockLight = Hex("b07a38"),
            floorDark = Hex("1a1208"), floorMid = Hex("3d2a14"), floorLight = Hex("6b4a24"),
            ambient = new Color(0.12f, 0.08f, 0.05f), background = new Color(0.03f, 0.02f, 0.01f), lantern = new Color(1f, 0.7f, 0.3f),
            moteColor = new Color(1f, 0.75f, 0.35f, 0.7f), moteCount = 60,
            decor = "crystal", decorColor = Hex("ffb040"), decorCount = 22
        },
        new BiomeDef
        {
            id = "crystal", names = new[] { "GRUTAS CRISTALINAS", "EL ECO DE CUARZO", "LA SIMA SILENCIOSA" },
            tagline = "CUARZO Y HIELO DEL SECTOR NULO", accent = new Color(0.55f, 0.9f, 1f),
            rockDark = Hex("0e1a22"), rockMid = Hex("1f4a5a"), rockLight = Hex("5fa6b8"),
            floorDark = Hex("0e161a"), floorMid = Hex("1e3640"), floorLight = Hex("3c6470"),
            ambient = new Color(0.04f, 0.1f, 0.14f), background = new Color(0.01f, 0.02f, 0.03f), lantern = new Color(0.85f, 0.95f, 1f),
            moteColor = new Color(0.6f, 0.95f, 1f, 0.6f), moteCount = 70,
            decor = "crystal", decorColor = Hex("5fd4ee"), decorCount = 36
        },
        new BiomeDef
        {
            id = "ash", names = new[] { "SIMA DE CENIZA", "LA FORJA APAGADA", "LAS BRASAS DORMIDAS" },
            tagline = "BRASAS Y CENIZA DEL SECTOR NULO", accent = new Color(1f, 0.5f, 0.3f),
            rockDark = Hex("140e0e"), rockMid = Hex("3a2a2a"), rockLight = Hex("7a5a52"),
            floorDark = Hex("100c0c"), floorMid = Hex("2a1c1a"), floorLight = Hex("4a3430"),
            ambient = new Color(0.12f, 0.045f, 0.04f), background = new Color(0.03f, 0.01f, 0.01f), lantern = new Color(1f, 0.6f, 0.35f),
            moteColor = new Color(1f, 0.45f, 0.2f, 0.8f), moteCount = 80,
            decor = "ember", decorColor = Hex("ff7a2a"), decorCount = 20
        },
        new BiomeDef
        {
            id = "fungal", names = new[] { "JARDÍN FÚNGICO", "LAS ESPORAS CALLADAS", "EL VERGEL DE LA SIMA" },
            tagline = "ESPORAS Y MUSGO DEL SECTOR NULO", accent = new Color(0.55f, 1f, 0.65f),
            rockDark = Hex("0c1a12"), rockMid = Hex("1f4a30"), rockLight = Hex("4a9a62"),
            floorDark = Hex("0c140c"), floorMid = Hex("22382a"), floorLight = Hex("3e6a46"),
            ambient = new Color(0.04f, 0.11f, 0.07f), background = new Color(0.01f, 0.025f, 0.015f), lantern = new Color(0.9f, 1f, 0.7f),
            moteColor = new Color(0.6f, 1f, 0.6f, 0.55f), moteCount = 70,
            decor = "mushroom", decorColor = Hex("60e0a0"), decorCount = 36
        }
    };

    public static BiomeDef Default { get { return All[0]; } }

    public static BiomeDef ById(string id)
    {
        foreach (BiomeDef biome in All)
        {
            if (biome.id == id) return biome;
        }

        return Default;
    }

    public static BiomeDef Random(System.Random seeded = null)
    {
        int index = seeded != null ? seeded.Next(All.Length) : UnityEngine.Random.Range(0, All.Length);
        return All[index];
    }
}
