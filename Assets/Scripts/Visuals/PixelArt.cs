using System.Collections.Generic;
using UnityEngine;

// Paleta del juego: pizarra violeta para la roca, tierra calida para el suelo,
// ambar para la luz de antorcha y azul palido para la luz exterior.
public static class CavePalette
{
    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }

    public static readonly Color Ink = Hex("0e0c14");

    public static readonly Color RockDeep = Hex("17141f");
    public static readonly Color RockDark = Hex("221e2f");
    public static readonly Color RockMid = Hex("302b45");
    public static readonly Color RockLight = Hex("443f63");
    public static readonly Color RockHigh = Hex("5e5a85");

    public static readonly Color MossDark = Hex("1f3330");
    public static readonly Color Moss = Hex("2f4f3f");

    public static readonly Color EarthDeep = Hex("1e1714");
    public static readonly Color EarthDark = Hex("2d221c");
    public static readonly Color EarthMid = Hex("43322a");
    public static readonly Color EarthLight = Hex("5e473a");

    public static readonly Color Torch = Hex("ffb454");
    public static readonly Color TorchHot = Hex("fff1a8");
    public static readonly Color Ember = Hex("e8522e");
    public static readonly Color Daylight = Hex("9fd4ff");
    public static readonly Color Brass = Hex("c9a24a");
    public static readonly Color Parchment = Hex("d9c28f");

    // Mapa dibujado a mano: tinta oscura sobre pergamino. La mancha es sangre seca para no confundirse con la pared.
    public static readonly Color MapWall = Hex("231f33");
    public static readonly Color MapFloor = Hex("d9c28f");
    public static readonly Color MapStain = Hex("6b1419");
    public static readonly Color MapPlayer = Hex("19d4e6");
    public static readonly Color MapPlayerAlt = Hex("ffffff");
    public static readonly Color MapEntrance = Hex("f2b632");
    public static readonly Color MapGhost = Hex("3f9fc4");
}

// Lienzo de pixeles en CPU. Con wrap activo las escrituras dan la vuelta (texturas que repiten sin costuras).
public class PixelCanvas
{
    public readonly int width;
    public readonly int height;
    public readonly Color32[] pixels;
    readonly bool wrap;

    public PixelCanvas(int width, int height, bool wrap, Color fill)
    {
        this.width = width;
        this.height = height;
        this.wrap = wrap;
        pixels = new Color32[width * height];

        Color32 f = fill;
        for (int i = 0; i < pixels.Length; i++) pixels[i] = f;
    }

    bool Resolve(ref int x, ref int y)
    {
        if (wrap)
        {
            x = ((x % width) + width) % width;
            y = ((y % height) + height) % height;
            return true;
        }

        return x >= 0 && x < width && y >= 0 && y < height;
    }

    public void Set(int x, int y, Color c)
    {
        if (Resolve(ref x, ref y)) pixels[y * width + x] = c;
    }

    public Color Get(int x, int y)
    {
        if (!Resolve(ref x, ref y)) return Color.clear;
        return pixels[y * width + x];
    }

    public void FillRect(int x, int y, int w, int h, Color c)
    {
        for (int dx = 0; dx < w; dx++)
        {
            for (int dy = 0; dy < h; dy++)
            {
                Set(x + dx, y + dy, c);
            }
        }
    }

    public Texture2D ToTexture(TextureWrapMode mode)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = mode;
        tex.SetPixels32(pixels);
        tex.Apply(false, false);
        return tex;
    }
}

public static class PixelTextures
{
    // 16 texels por unidad de mundo: una baldosa de 32 px mide 2 m.
    public const int PixelsPerUnit = 16;

    public static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    // Ruido por bloques que repite sin costuras en una textura de w x h.
    static float Value(int x, int y, int cell, int w, int h, int seed)
    {
        int periodX = Mathf.Max(1, w / cell);
        int periodY = Mathf.Max(1, h / cell);
        return Hash((x / cell) % periodX, (y / cell) % periodY, seed);
    }

    // Pared de la cueva: bloques de piedra irregulares, grietas y musgo abajo. Repite en horizontal;
    // en vertical cubre toda la pared (56 px = 3.5 m), asi que el borde de abajo y el de arriba ya vienen pintados.
    public const int WallWidth = 64;
    public const int WallHeight = 56;

    public static Texture2D RockWall(int seed = 11)
    {
        int W = WallWidth, H = WallHeight;
        PixelCanvas c = new PixelCanvas(W, H, true, CavePalette.RockDark);
        System.Random rng = new System.Random(seed);
        int[] rowHeights = { 13, 15, 14, 14 };

        int y0 = 0;
        for (int r = 0; r < rowHeights.Length; r++)
        {
            int h = rowHeights[r];
            int x0 = rng.Next(0, W);
            int remaining = W;

            while (remaining > 0)
            {
                int w = rng.Next(9, 18);
                if (remaining - w < 8) w = remaining;

                PaintBlock(c, x0, y0, w, h, rng, seed + r * 31);
                x0 += w;
                remaining -= w;
            }

            y0 += h;
        }

        for (int i = 0; i < 5; i++)
        {
            int cx = rng.Next(W);
            int cy = rng.Next(14, H - 4);
            int length = rng.Next(6, 13);

            for (int s = 0; s < length; s++)
            {
                c.Set(cx, cy, CavePalette.RockDeep);
                cy--;
                cx += rng.Next(-1, 2);
            }
        }

        for (int i = 0; i < 8; i++)
        {
            int mx = rng.Next(W);
            int my = rng.Next(1, 9);
            int radius = rng.Next(2, 4);

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (dx * dx + dy * dy > radius * radius) continue;
                    if (rng.NextDouble() > 0.7) continue;

                    c.Set(mx + dx, my + dy, rng.NextDouble() < 0.4 ? CavePalette.MossDark : CavePalette.Moss);
                }
            }
        }

        for (int x = 0; x < W; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                c.Set(x, y, Color.Lerp(c.Get(x, y), CavePalette.RockDeep, (5 - y) / 5f * 0.6f));
            }

            c.Set(x, H - 3, Color.Lerp(c.Get(x, H - 3), CavePalette.RockDeep, 0.15f));
            c.Set(x, H - 2, Color.Lerp(c.Get(x, H - 2), CavePalette.RockDeep, 0.45f));
            c.Set(x, H - 1, CavePalette.RockDeep);
        }

        return c.ToTexture(TextureWrapMode.Repeat);
    }

    static void PaintBlock(PixelCanvas c, int x0, int y0, int w, int h, System.Random rng, int seed)
    {
        float tone = (float)rng.NextDouble();
        Color body = Color.Lerp(CavePalette.RockMid, CavePalette.RockLight, tone * 0.8f);

        for (int dy = 0; dy < h; dy++)
        {
            for (int dx = 0; dx < w; dx++)
            {
                int x = x0 + dx;
                int y = y0 + dy;
                Color px = body;
                float n = Hash(x, y, seed);

                if (n < 0.10f) px = Color.Lerp(px, CavePalette.RockDark, 0.5f);
                else if (n > 0.93f) px = Color.Lerp(px, CavePalette.RockHigh, 0.5f);

                bool top = dy == h - 1;
                bool bottom = dy == 0;
                bool left = dx == 0;
                bool right = dx == w - 1;

                if (bottom || left) px = CavePalette.RockDeep;
                else if (top) px = Color.Lerp(px, CavePalette.RockHigh, 0.55f);
                else if (right) px = Color.Lerp(px, CavePalette.RockDark, 0.35f);

                if ((left && top) || (right && bottom)) px = CavePalette.RockDeep;

                c.Set(x, y, px);
            }
        }
    }

    // Suelo de tierra con grava y guijarros. 32 px = 2 m.
    public static Texture2D Floor(int seed = 5)
    {
        const int S = 32;
        PixelCanvas c = new PixelCanvas(S, S, true, CavePalette.EarthDark);
        System.Random rng = new System.Random(seed);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float broad = Value(x, y, 8, S, S, seed);
                float mid = Value(x, y, 3, S, S, seed + 1);
                float fine = Hash(x, y, seed + 2);
                float v = broad * 0.5f + mid * 0.35f + fine * 0.15f;

                Color px = v < 0.30f ? CavePalette.EarthDeep
                         : v < 0.55f ? CavePalette.EarthDark
                         : v < 0.78f ? CavePalette.EarthMid
                         : CavePalette.EarthLight;

                if (fine > 0.965f) px = Color.Lerp(px, CavePalette.RockHigh, 0.35f);

                c.Set(x, y, px);
            }
        }

        for (int i = 0; i < 9; i++)
        {
            int px = rng.Next(S);
            int py = rng.Next(S);
            int w = rng.Next(2, 4);

            c.FillRect(px + 1, py - 1, w, 2, CavePalette.EarthDeep);
            c.FillRect(px, py, w, 2, CavePalette.RockMid);
            c.FillRect(px, py + 1, w, 1, CavePalette.RockLight);
        }

        for (int i = 0; i < 3; i++)
        {
            int cx = rng.Next(S);
            int cy = rng.Next(S);
            int length = rng.Next(5, 10);

            for (int s = 0; s < length; s++)
            {
                c.Set(cx, cy, CavePalette.EarthDeep);
                cx += rng.Next(0, 2);
                cy += rng.Next(-1, 2);
            }
        }

        return c.ToTexture(TextureWrapMode.Repeat);
    }

    // Techo / cima de la roca: casi negro, solo se intuye la textura.
    public static Texture2D Roof(int seed = 3)
    {
        const int S = 32;
        PixelCanvas c = new PixelCanvas(S, S, true, CavePalette.RockDeep);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float v = Value(x, y, 4, S, S, seed) * 0.6f + Hash(x, y, seed + 1) * 0.4f;
                Color px = v < 0.5f ? CavePalette.RockDeep
                         : v < 0.85f ? Color.Lerp(CavePalette.RockDeep, CavePalette.RockDark, 0.7f)
                         : CavePalette.RockDark;

                c.Set(x, y, px);
            }
        }

        return c.ToTexture(TextureWrapMode.Repeat);
    }

    // Roca arrojadiza: gris claro para que se vea sobre el suelo oscuro.
    public static Texture2D RockProp(int seed = 9)
    {
        const int S = 16;
        PixelCanvas c = new PixelCanvas(S, S, true, CavePalette.RockLight);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float v = Value(x, y, 4, S, S, seed) * 0.5f + Hash(x, y, seed + 1) * 0.5f;
                Color px = v < 0.35f ? CavePalette.RockLight
                         : v < 0.7f ? Color.Lerp(CavePalette.RockLight, CavePalette.RockHigh, 0.5f)
                         : CavePalette.RockHigh;

                if (y > S - 4) px = Color.Lerp(px, Color.white, 0.12f);
                c.Set(x, y, px);
            }
        }

        return c.ToTexture(TextureWrapMode.Repeat);
    }

    // Madera de postes de antorcha.
    public static Texture2D Wood(int seed = 21)
    {
        const int S = 16;
        PixelCanvas c = new PixelCanvas(S, S, true, CavePalette.EarthMid);

        for (int x = 0; x < S; x++)
        {
            bool grain = Hash(x, 0, seed) > 0.55f;

            for (int y = 0; y < S; y++)
            {
                Color px = grain ? CavePalette.EarthDark : CavePalette.EarthMid;
                if (Hash(x, y, seed + 1) > 0.93f) px = CavePalette.EarthLight;
                c.Set(x, y, px);
            }
        }

        return c.ToTexture(TextureWrapMode.Repeat);
    }
}

public static class PixelSprites
{
    static Sprite[] flame;
    static Sprite glow;
    static Sprite rune;
    static Sprite blob;
    static Sprite ring;
    static Sprite pixel;
    static Sprite reticle;
    static Sprite question;
    static Sprite exclaim;

    static Sprite Make(PixelCanvas c, Vector2 pivot, TextureWrapMode wrap = TextureWrapMode.Clamp)
    {
        Texture2D tex = c.ToTexture(wrap);
        return Sprite.Create(tex, new Rect(0, 0, c.width, c.height), pivot, PixelTextures.PixelsPerUnit);
    }

    public static Sprite[] Flame()
    {
        if (flame != null && flame.Length > 0 && flame[0] != null) return flame;

        // Ancho (mitad) de la llama por fila, de abajo hacia arriba.
        int[] halfWidth = { 2, 3, 3, 3, 3, 2, 2, 2, 1, 1, 1, 0 };
        int[][] sway =
        {
            new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            new[] { 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 2, 2 },
            new[] { 0, 0, 0, 0, 0, 0, 0, -1, -1, -1, -2, -2 },
            new[] { 0, 0, 0, 0, 0, 0, 1, 0, 1, 0, 1, 0 }
        };

        flame = new Sprite[sway.Length];

        for (int f = 0; f < sway.Length; f++)
        {
            PixelCanvas c = new PixelCanvas(10, 12, false, Color.clear);

            for (int y = 0; y < 12; y++)
            {
                int center = 5 + sway[f][y];
                int hw = halfWidth[y];

                for (int x = center - hw; x <= center + hw; x++)
                {
                    int d = Mathf.Abs(x - center);
                    Color px = d == hw && hw > 0 ? CavePalette.Ember
                             : d == 0 && y < 8 ? CavePalette.TorchHot
                             : CavePalette.Torch;

                    c.Set(x, y, px);
                }
            }

            flame[f] = Make(c, new Vector2(0.5f, 0f));
        }

        return flame;
    }

    // Halo suave en 5 escalones, se tine desde el SpriteRenderer.
    public static Sprite Glow()
    {
        if (glow != null) return glow;

        const int S = 32;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f)) / (S / 2f);
                float a = Mathf.Clamp01(1f - d);
                a = Mathf.Floor(a * 5f) / 5f;
                c.Set(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }

        glow = Make(c, new Vector2(0.5f, 0.5f));
        return glow;
    }

    // Circulo ritual de la zona de extraccion (64 px = 4 m).
    public static Sprite Rune()
    {
        if (rune != null) return rune;

        const int S = 64;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);
        Vector2 center = new Vector2(S / 2f, S / 2f);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                float r = p.magnitude;
                float angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg + 180f;
                float a = 0f;

                if (r >= 27f && r <= 29f) a = 1f;
                else if (r >= 19f && r < 20.5f) a = 0.8f;
                else if (r >= 9f && r < 10f) a = 0.6f;
                else if (r < 2f) a = 1f;

                if (r >= 21f && r <= 26f)
                {
                    float tick = Mathf.Abs(Mathf.Repeat(angle, 30f) - 15f);
                    if (tick < 1.6f) a = 0.9f;
                }

                if (r >= 11f && r < 18f)
                {
                    float spoke = Mathf.Abs(Mathf.Repeat(angle, 90f) - 45f);
                    if (spoke < 4f / Mathf.Max(1f, r) * 10f) a = 0.55f;
                }

                if (a > 0f) c.Set(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        rune = Make(c, new Vector2(0.5f, 0.5f));
        return rune;
    }

    // Contorno de 1 texel alrededor de un glifo dibujado con caracteres: 'X' = relleno.
    public static PixelCanvas Glyph(string[] rows, Color fill)
    {
        int w = rows[0].Length;
        int h = rows.Length;
        PixelCanvas c = new PixelCanvas(w + 2, h + 2, false, Color.clear);

        for (int r = 0; r < h; r++)
        {
            for (int col = 0; col < w; col++)
            {
                if (rows[r][col] != 'X') continue;

                int x = col + 1;
                int y = h - r;
                c.Set(x - 1, y, CavePalette.Ink);
                c.Set(x + 1, y, CavePalette.Ink);
                c.Set(x, y - 1, CavePalette.Ink);
                c.Set(x, y + 1, CavePalette.Ink);
            }
        }

        for (int r = 0; r < h; r++)
        {
            for (int col = 0; col < w; col++)
            {
                if (rows[r][col] == 'X') c.Set(col + 1, h - r, fill);
            }
        }

        return c;
    }

    // Burbuja de "?" sobre un enemigo que investiga un ruido.
    public static Sprite Question()
    {
        if (question != null) return question;

        string[] core =
        {
            ".XXX.",
            "XX.XX",
            "...XX",
            "..XX.",
            ".XX..",
            ".....",
            ".XX.."
        };

        question = Make(Glyph(core, new Color(1f, 0.86f, 0.3f)), new Vector2(0.5f, 0f));
        return question;
    }

    // "!" cuando el enemigo te ha detectado a ti directamente.
    public static Sprite Exclaim()
    {
        if (exclaim != null) return exclaim;

        string[] core =
        {
            "XX",
            "XX",
            "XX",
            "XX",
            "..",
            "XX",
            "XX"
        };

        exclaim = Make(Glyph(core, new Color(1f, 0.3f, 0.25f)), new Vector2(0.5f, 0f));
        return exclaim;
    }

    // Aro discontinuo: onda de ruido (64 px = 4 m de diametro).
    public static Sprite Ring()
    {
        if (ring != null) return ring;

        const int S = 64;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);
        Vector2 center = new Vector2(S / 2f, S / 2f);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                float r = p.magnitude;
                if (r < 29.5f || r > 31.5f) continue;

                float angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg + 180f;
                if (Mathf.Repeat(angle, 12f) < 8f) c.Set(x, y, Color.white);
            }
        }

        ring = Make(c, new Vector2(0.5f, 0.5f));
        return ring;
    }

    // Un texel blanco: particulas de polvo.
    public static Sprite Pixel()
    {
        if (pixel != null) return pixel;

        PixelCanvas c = new PixelCanvas(2, 2, false, Color.white);
        pixel = Make(c, new Vector2(0.5f, 0.5f));
        return pixel;
    }

    // Marca de aterrizaje en la previsualizacion del lanzamiento.
    public static Sprite Reticle()
    {
        if (reticle != null) return reticle;

        const int S = 13;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);

        for (int i = 1; i < S - 1; i++)
        {
            c.Set(i, i, Color.white);
            c.Set(i, S - 1 - i, Color.white);
            c.Set(i + 1, i, Color.white);
            c.Set(i + 1, S - 1 - i, Color.white);
        }

        reticle = Make(c, new Vector2(0.5f, 0.5f));
        return reticle;
    }

    // Sombra falsa bajo los personajes.
    public static Sprite BlobShadow()
    {
        if (blob != null) return blob;

        PixelCanvas c = new PixelCanvas(16, 8, false, Color.clear);

        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                float dx = (x - 7.5f) / 8f;
                float dy = (y - 3.5f) / 4f;
                float d = dx * dx + dy * dy;

                if (d <= 0.5f) c.Set(x, y, new Color(0f, 0f, 0f, 0.7f));
                else if (d <= 1f) c.Set(x, y, new Color(0f, 0f, 0f, 0.45f));
            }
        }

        blob = Make(c, new Vector2(0.5f, 0.5f));
        return blob;
    }
}

public static class ProceduralMeshes
{
    static readonly Dictionary<int, Mesh> rocks = new Dictionary<int, Mesh>();

    // Caja centrada en el origen con UV en unidades de mundo: u sigue el eje horizontal de cada cara,
    // v el vertical. tile.x = metros por repeticion horizontal, tile.y = metros por repeticion vertical.
    // uvSize permite calcular las UV con otro tamano (p. ej. una caja unitaria que luego se escala con el Transform).
    public static Mesh Box(Vector3 size, Vector2 tile, Vector3? uvSize = null)
    {
        Vector3 uv = uvSize ?? size;

        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        AddFace(vertices, normals, uvs, triangles, size, Vector3.right, Vector3.forward, uv.z / tile.x, uv.y / tile.y);
        AddFace(vertices, normals, uvs, triangles, size, Vector3.left, Vector3.forward, uv.z / tile.x, uv.y / tile.y);
        AddFace(vertices, normals, uvs, triangles, size, Vector3.up, Vector3.right, uv.x / tile.x, uv.z / tile.x);
        AddFace(vertices, normals, uvs, triangles, size, Vector3.down, Vector3.right, uv.x / tile.x, uv.z / tile.x);
        AddFace(vertices, normals, uvs, triangles, size, Vector3.forward, Vector3.right, uv.x / tile.x, uv.y / tile.y);
        AddFace(vertices, normals, uvs, triangles, size, Vector3.back, Vector3.right, uv.x / tile.x, uv.y / tile.y);

        Mesh mesh = new Mesh();
        mesh.name = "Box";
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    // La cara se dibuja con las dimensiones reales de la caja; maxU/maxV son cuantas veces repite la textura.
    static void AddFace(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles,
        Vector3 size, Vector3 normal, Vector3 uAxis, float maxU, float maxV)
    {
        Vector3 vAxis = Vector3.Cross(uAxis, normal);
        Vector3 center = Vector3.Scale(normal, size) * 0.5f;
        Vector3 u = uAxis * (Mathf.Abs(Vector3.Dot(size, uAxis)) * 0.5f);
        Vector3 v = vAxis * (Mathf.Abs(Vector3.Dot(size, vAxis)) * 0.5f);

        int start = vertices.Count;

        vertices.Add(center - u - v);
        vertices.Add(center - u + v);
        vertices.Add(center + u + v);
        vertices.Add(center + u - v);

        for (int i = 0; i < 4; i++) normals.Add(normal);

        uvs.Add(new Vector2(0, 0));
        uvs.Add(new Vector2(0, maxV));
        uvs.Add(new Vector2(maxU, maxV));
        uvs.Add(new Vector2(maxU, 0));

        triangles.Add(start + 0);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
        triangles.Add(start + 0);
        triangles.Add(start + 2);
        triangles.Add(start + 3);
    }

    // Roca de pocos poligonos con sombreado plano. Cabe en una caja de 1x1x1.
    public static Mesh Rock(int seed)
    {
        if (rocks.TryGetValue(seed, out Mesh cached) && cached != null) return cached;

        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        Vector3[] basis =
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
        };

        int[] faces =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };

        System.Random rng = new System.Random(seed * 7919 + 13);
        Vector3[] shaped = new Vector3[basis.Length];

        for (int i = 0; i < basis.Length; i++)
        {
            float radius = 0.34f + (float)rng.NextDouble() * 0.14f;
            Vector3 p = basis[i].normalized * radius;
            p.y *= 0.75f;
            shaped[i] = p;
        }

        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        for (int f = 0; f < faces.Length; f += 3)
        {
            Vector3 a = shaped[faces[f]];
            Vector3 b = shaped[faces[f + 1]];
            Vector3 c = shaped[faces[f + 2]];

            Vector3 normal = Vector3.Cross(b - a, c - a);
            Vector3 centroid = (a + b + c) / 3f;
            if (Vector3.Dot(normal, centroid) < 0f)
            {
                Vector3 swap = b;
                b = c;
                c = swap;
            }

            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);

            uvs.Add(new Vector2(a.x + a.z + 0.5f, a.y + 0.5f));
            uvs.Add(new Vector2(b.x + b.z + 0.5f, b.y + 0.5f));
            uvs.Add(new Vector2(c.x + c.z + 0.5f, c.y + 0.5f));

            // Unity usa orden horario para la cara frontal.
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }

        Mesh mesh = new Mesh();
        mesh.name = "Rock " + seed;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        rocks[seed] = mesh;
        return mesh;
    }
}
