using UnityEngine;

// Texturas y sprites de la ciudad (Aurea), dibujados por codigo en pixel art a 16 px por metro.
public static class CityTextures
{
    static Color Hex(string h) { return CavePalette.Hex(h); }

    static float Hash(int x, int y, int seed) { return PixelTextures.Hash(x, y, seed); }

    static float Value(int x, int y, int cell, int w, int h, int seed)
    {
        int px = Mathf.Max(1, w / cell);
        int py = Mathf.Max(1, h / cell);
        return Hash((x / cell) % px, (y / cell) % py, seed);
    }

    static Sprite MakeSprite(PixelCanvas c, Vector2 pivot, float ppu)
    {
        Texture2D tex = c.ToTexture(TextureWrapMode.Clamp);
        return Sprite.Create(tex, new Rect(0, 0, c.width, c.height), pivot, ppu);
    }

    // --- Texturas que repiten ---------------------------------------------------------------------

    // Losas de pizarra azulada, 1 m cada una (32 px = 2 m).
    public static Texture2D Paving(int seed = 31)
    {
        const int S = 32;
        Color joint = Hex("151722");
        Color s0 = Hex("272a3b");
        Color s2 = Hex("3c4160");
        Color hi = Hex("4a5075");

        PixelCanvas c = new PixelCanvas(S, S, true, s0);

        for (int ty = 0; ty < 2; ty++)
        {
            for (int tx = 0; tx < 2; tx++)
            {
                Color body = Color.Lerp(s0, s2, Hash(tx, ty, seed));

                for (int dy = 0; dy < 16; dy++)
                {
                    for (int dx = 0; dx < 16; dx++)
                    {
                        int x = tx * 16 + dx;
                        int y = ty * 16 + dy;
                        Color px = body;
                        float n = Hash(x, y, seed + 3);

                        if (n < 0.12f) px = Color.Lerp(px, joint, 0.35f);
                        else if (n > 0.92f) px = Color.Lerp(px, hi, 0.4f);

                        if (dx == 0 || dy == 0) px = joint;
                        else if (dy == 15) px = Color.Lerp(px, hi, 0.35f);

                        c.Set(x, y, px);
                    }
                }
            }
        }

        return c.ToTexture(TextureWrapMode.Repeat);
    }

    // Marmol palido con vetas y acanaladuras: columnas, escalinatas y el gran salon.
    public static Texture2D Marble(int seed = 13)
    {
        const int S = 16;
        Color m0 = Hex("7d819b");
        Color m1 = Hex("9296b0");
        Color m2 = Hex("b4b8cd");
        PixelCanvas c = new PixelCanvas(S, S, true, m1);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float v = Value(x, y, 4, S, S, seed) * 0.5f + Hash(x, y, seed + 1) * 0.5f;
                Color px = v < 0.35f ? m0 : v < 0.75f ? m1 : m2;

                if (x % 8 == 0) px = Color.Lerp(px, m0, 0.6f);
                else if (x % 8 == 1) px = Color.Lerp(px, m2, 0.3f);

                c.Set(x, y, px);
            }
        }

        for (int v = 0; v < 2; v++)
        {
            int x = Mathf.FloorToInt(Hash(v, 0, seed + 5) * S);
            for (int y = 0; y < S; y++)
            {
                c.Set(x + y / 3, y, Color.Lerp(c.Get(x + y / 3, y), m0, 0.55f));
            }
        }

        return c.ToTexture(TextureWrapMode.Repeat);
    }

    // Fachada de torre: 2 x 2 ventanas en 4 x 6 m; algunas encendidas. Devuelve tambien el mapa de emision.
    public static Texture2D Facade(int seed, out Texture2D emission)
    {
        const int W = 64, H = 96;
        Color st0 = Hex("2b2f45");
        Color st1 = Hex("353a55");
        Color hi = Hex("4b5178");
        Color deep = Hex("1c1f30");
        Color glassOff = Hex("10142a");
        Color glassOffHi = Hex("1d2547");
        Color amberTop = Hex("ffe2a0");
        Color amberBottom = Hex("ff9f45");

        PixelCanvas c = new PixelCanvas(W, H, true, st0);
        PixelCanvas e = new PixelCanvas(W, H, true, Color.black);

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float v = Value(x, y, 4, W, H, seed) * 0.5f + Hash(x, y, seed + 1) * 0.5f;
                c.Set(x, y, v < 0.5f ? st0 : st1);
            }
        }

        for (int cy = 0; cy < 2; cy++)
        {
            for (int cx = 0; cx < 2; cx++)
            {
                int x0 = cx * 32;
                int y0 = cy * 48;

                // Pilastras a los lados y cornisa arriba.
                for (int y = 0; y < 48; y++)
                {
                    c.Set(x0, y0 + y, hi);
                    c.Set(x0 + 1, y0 + y, deep);
                }
                for (int x = 0; x < 32; x++)
                {
                    c.Set(x0 + x, y0 + 47, hi);
                    c.Set(x0 + x, y0 + 46, deep);
                }

                const int wx0 = 8, wx1 = 23, wy0 = 9, wy1 = 38;
                bool lit = Hash(cx, cy, seed) < 0.55f;

                // Marco y alfeizar.
                for (int x = wx0 - 2; x <= wx1 + 2; x++)
                {
                    for (int y = wy0 - 2; y <= wy1 + 2; y++)
                    {
                        bool border = x < wx0 || x > wx1 || y < wy0 || y > wy1;
                        if (border) c.Set(x0 + x, y0 + y, (x < wx0 || y > wy1) ? hi : deep);
                    }
                }
                for (int x = wx0 - 3; x <= wx1 + 3; x++) c.Set(x0 + x, y0 + wy0 - 3, hi);

                for (int x = wx0; x <= wx1; x++)
                {
                    for (int y = wy0; y <= wy1; y++)
                    {
                        // Esquinas superiores redondeadas.
                        bool corner = y >= wy1 - 1 && (x == wx0 || x == wx1);
                        if (corner) continue;

                        float t = (y - wy0) / (float)(wy1 - wy0);
                        bool mullion = x == (wx0 + wx1) / 2 || y == (wy0 + wy1) / 2;

                        Color glass;
                        Color glow = Color.black;

                        if (lit)
                        {
                            glass = Color.Lerp(amberBottom, amberTop, t);
                            glow = glass;
                            if (mullion)
                            {
                                glass = Color.Lerp(glass, deep, 0.7f);
                                glow = Color.Lerp(glow, Color.black, 0.7f);
                            }
                        }
                        else
                        {
                            glass = ((x + y) % 7 < 2) ? glassOffHi : glassOff;
                            if (mullion) glass = deep;
                        }

                        c.Set(x0 + x, y0 + y, glass);
                        e.Set(x0 + x, y0 + y, glow);
                    }
                }
            }
        }

        emission = e.ToTexture(TextureWrapMode.Repeat);
        return c.ToTexture(TextureWrapMode.Repeat);
    }

    public static Texture2D Brass(int seed = 41)
    {
        const int S = 16;
        Color b0 = Hex("8a6a2a");
        Color b1 = Hex("c9a24a");
        Color b2 = Hex("f0d37a");
        PixelCanvas c = new PixelCanvas(S, S, true, b1);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                Color px = b1;
                if (x == 3 || x == 4) px = b2;
                else if (x == 11 || x == 12) px = b0;
                if (Hash(x, y, seed) > 0.9f) px = Color.Lerp(px, b2, 0.4f);
                c.Set(x, y, px);
            }
        }

        return c.ToTexture(TextureWrapMode.Repeat);
    }

    // Tejas de cobre patinado de la cupula (32 px = 2 m).
    public static Texture2D DomeTiles(int seed = 51)
    {
        const int S = 32;
        Color t0 = Hex("1c4750");
        Color t1 = Hex("27616b");
        Color t2 = Hex("3a8089");
        Color td = Hex("10282e");
        PixelCanvas c = new PixelCanvas(S, S, true, t1);

        for (int row = 0; row < 4; row++)
        {
            int offset = (row % 2) * 4;

            for (int col = 0; col < 4; col++)
            {
                float tone = Hash(col, row, seed);
                Color body = tone < 0.33f ? t0 : tone < 0.7f ? t1 : t2;

                for (int dy = 0; dy < 8; dy++)
                {
                    for (int dx = 0; dx < 8; dx++)
                    {
                        Color px = body;
                        if (dy == 0) px = td;
                        else if (dy == 7) px = Color.Lerp(px, t2, 0.35f);
                        if (dx == 0) px = Color.Lerp(px, td, 0.5f);

                        c.Set(col * 8 + dx + offset, row * 8 + dy, px);
                    }
                }
            }
        }

        return c.ToTexture(TextureWrapMode.Repeat);
    }

    // Estandarte carmesi con borde y emblema de rosa de los vientos (2 x 6 m).
    public static Texture2D Banner()
    {
        const int W = 32, H = 96;
        Color cloth = Hex("7b1d2e");
        Color clothDark = Hex("5d1322");
        Color gold = Hex("d9b24f");
        Color goldDark = Hex("8a6a2a");
        PixelCanvas c = new PixelCanvas(W, H, false, cloth);

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                if (Hash(x, y, 61) > 0.85f) c.Set(x, y, clothDark);
            }
        }

        for (int y = 0; y < H; y++)
        {
            c.Set(0, y, goldDark);
            c.Set(1, y, gold);
            c.Set(W - 2, y, gold);
            c.Set(W - 1, y, goldDark);
        }
        for (int x = 0; x < W; x++)
        {
            for (int t = 0; t < 4; t++) c.Set(x, H - 1 - t, t == 3 ? goldDark : gold);
            c.Set(x, 2, gold);
            c.Set(x, 1, goldDark);
        }

        // Emblema: rombo con estrella de cuatro puntas.
        int cx = W / 2, cy = 52;
        for (int dy = -14; dy <= 14; dy++)
        {
            for (int dx = -14; dx <= 14; dx++)
            {
                int d = Mathf.Abs(dx) + Mathf.Abs(dy);
                if (d == 14) c.Set(cx + dx, cy + dy, gold);
                else if (d == 13) c.Set(cx + dx, cy + dy, goldDark);

                bool arm = (Mathf.Abs(dx) <= 1 && Mathf.Abs(dy) <= 10) || (Mathf.Abs(dy) <= 1 && Mathf.Abs(dx) <= 10);
                if (arm && d < 12) c.Set(cx + dx, cy + dy, gold);
            }
        }
        c.FillRect(cx - 2, cy - 2, 4, 4, Hex("fff0b0"));

        return c.ToTexture(TextureWrapMode.Clamp);
    }

    // Agua del estanque: ondas claras sobre turquesa. Tambien se usa como emision.
    public static Texture2D Water(int seed = 71)
    {
        const int S = 32;
        Color w0 = Hex("1d5f78");
        Color w1 = Hex("2a86a0");
        Color w2 = Hex("7fd6e8");
        PixelCanvas c = new PixelCanvas(S, S, true, w0);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float v = Value(x, y, 4, S, S, seed) * 0.6f + Hash(x, y, seed + 1) * 0.4f;
                c.Set(x, y, v < 0.5f ? w0 : w1);
            }
        }

        for (int i = 0; i < 6; i++)
        {
            int cx = Mathf.FloorToInt(Hash(i, 1, seed) * S);
            int cy = Mathf.FloorToInt(Hash(i, 2, seed) * S);
            int r = 3 + i % 3 * 2;

            for (int a = 0; a < 40; a++)
            {
                float ang = a / 40f * Mathf.PI * 2f;
                if (a % 5 == 0) continue;
                c.Set(cx + Mathf.RoundToInt(Mathf.Cos(ang) * r), cy + Mathf.RoundToInt(Mathf.Sin(ang) * r * 0.6f), w2);
            }
        }

        return c.ToTexture(TextureWrapMode.Repeat);
    }

    // --- Sprites ----------------------------------------------------------------------------------

    static Sprite planet;
    static Sprite moon;
    static Sprite clouds;
    static Sprite rose;
    static Sprite gear;
    static Sprite atlasSign;
    static Sprite toolSign;
    static Sprite lookoutSign;
    static readonly Sprite[,] merchants = new Sprite[2, 2];

    // Planeta anillado que domina el cielo (240 x 160).
    public static Sprite Planet()
    {
        if (planet != null) return planet;

        const int W = 240, H = 160;
        PixelCanvas c = new PixelCanvas(W, H, false, Color.clear);

        const float cx = 120f, cy = 80f, R = 54f;
        float theta = -16f * Mathf.Deg2Rad;
        float cos = Mathf.Cos(theta), sin = Mathf.Sin(theta);
        Vector3 light = new Vector3(-0.6f, 0.6f, 0.5f).normalized;

        Color cream = Hex("ecd3a8");
        Color rose = Hex("c9847c");
        Color violet = Hex("5c4a88");
        Color ringA = Hex("eadcb8");
        Color ringB = Hex("b9a2c8");

        // Pasada 1: parte trasera del anillo; pasada 2: planeta; pasada 3: parte delantera del anillo.
        for (int pass = 0; pass < 3; pass++)
        {
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;

                    float rx = dx * cos + dy * sin;
                    float ry = -dx * sin + dy * cos;
                    float e = Mathf.Sqrt((rx / 104f) * (rx / 104f) + (ry / 24f) * (ry / 24f));
                    bool ringPixel = e > 0.68f && e < 1f && !(e > 0.83f && e < 0.88f);
                    bool front = ry < 0f;

                    if (pass == 0 && ringPixel && !front)
                    {
                        c.Set(x, y, e > 0.92f ? ringB : ringA);
                    }
                    else if (pass == 1)
                    {
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d > R) continue;

                        Vector3 n = new Vector3(dx / R, dy / R, Mathf.Sqrt(Mathf.Max(0f, 1f - (d / R) * (d / R))));
                        float diff = Mathf.Clamp01(Vector3.Dot(n, light));
                        diff = Mathf.Floor(diff * 5f) / 5f;

                        float band = Mathf.Sin(dy / R * 9f + Value((int)(dx + 200f), (int)(dy + 200f), 6, 512, 512, 9) * 2f) * 0.5f + 0.5f;
                        Color basec = band < 0.4f ? Color.Lerp(violet, rose, band / 0.4f) : Color.Lerp(rose, cream, (band - 0.4f) / 0.6f);
                        Color lit = basec * (0.18f + 0.82f * diff);
                        lit.a = 1f;
                        c.Set(x, y, lit);
                    }
                    else if (pass == 2 && ringPixel && front)
                    {
                        c.Set(x, y, e > 0.92f ? ringB : ringA);
                    }
                }
            }
        }

        planet = MakeSprite(c, new Vector2(0.5f, 0.5f), 1f);
        return planet;
    }

    public static Sprite Moon()
    {
        if (moon != null) return moon;

        const int S = 48;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);
        Vector3 light = new Vector3(0.7f, 0.5f, 0.5f).normalized;

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float dx = x + 0.5f - S / 2f;
                float dy = y + 0.5f - S / 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > 20f) continue;

                Vector3 n = new Vector3(dx / 20f, dy / 20f, Mathf.Sqrt(Mathf.Max(0f, 1f - (d / 20f) * (d / 20f))));
                float diff = Mathf.Floor(Mathf.Clamp01(Vector3.Dot(n, light)) * 4f) / 4f;
                Color px = Color.Lerp(Hex("2d3350"), Hex("dfe6f5"), 0.12f + 0.88f * diff);

                for (int i = 0; i < 5; i++)
                {
                    float crx = (Hash(i, 3, 5) - 0.5f) * 24f;
                    float cry = (Hash(i, 4, 5) - 0.5f) * 24f;
                    float cr = 2f + Hash(i, 5, 5) * 3f;
                    if (Vector2.Distance(new Vector2(dx, dy), new Vector2(crx, cry)) < cr) px = Color.Lerp(px, Hex("2d3350"), 0.35f);
                }

                c.Set(x, y, px);
            }
        }

        moon = MakeSprite(c, new Vector2(0.5f, 0.5f), 1f);
        return moon;
    }

    // Nube alargada; se tine desde el SpriteRenderer.
    public static Sprite Clouds()
    {
        if (clouds != null) return clouds;

        const int W = 160, H = 28;
        PixelCanvas c = new PixelCanvas(W, H, false, Color.clear);

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float nx = x / (float)W;
                float envelope = Mathf.Sin(nx * Mathf.PI) * (1f - Mathf.Abs(y - H / 2f) / (H / 2f));
                float n = Value(x, y, 4, W, H, 17);
                float a = envelope * (0.55f + 0.9f * n);
                if (a > 0.42f) c.Set(x, y, new Color(1f, 1f, 1f, a > 0.7f ? 0.9f : 0.55f));
            }
        }

        clouds = MakeSprite(c, new Vector2(0.5f, 0.5f), 1f);
        return clouds;
    }

    // Rosa de los vientos incrustada en el suelo de la plaza (256 px = 16 m).
    public static Sprite CompassRose()
    {
        if (rose != null) return rose;

        const int S = 256;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);
        float center = S / 2f;

        Color gold = Hex("d9b24f");
        Color goldLight = Hex("f3d982");
        Color goldDark = Hex("7a5c22");

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float dx = x + 0.5f - center;
                float dy = y + 0.5f - center;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);

                Color px = Color.clear;

                // Aros.
                if (r >= 123f && r <= 127f) px = gold;
                else if (r >= 106f && r < 108f) px = goldDark;
                else if (r >= 110f && r < 112f) px = gold;

                // Marcas del aro (64 divisiones).
                if (r >= 113f && r < 121f)
                {
                    float tick = Mathf.Abs(Mathf.Repeat(ang, Mathf.PI * 2f / 64f) - Mathf.PI / 64f);
                    if (tick < 0.012f) px = gold;
                }

                // Estrella de 8 puntas: 4 largas (cardinales) y 4 cortas (diagonales); media punta clara y media oscura.
                for (int k = 0; k < 8; k++)
                {
                    float dir = k * Mathf.PI / 4f;
                    bool major = k % 2 == 0;
                    float length = major ? 104f : 70f;
                    if (r > length) continue;

                    float diff = Mathf.DeltaAngle(ang * Mathf.Rad2Deg, dir * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    float halfWidth = (1f - r / length) * (major ? 0.32f : 0.26f);
                    if (Mathf.Abs(diff) < halfWidth)
                    {
                        px = diff > 0f ? goldLight : gold;
                        if (Mathf.Abs(diff) > halfWidth - 0.025f) px = goldDark;
                    }
                }

                // Centro.
                if (r < 11f) px = r < 4f ? goldDark : goldLight;
                else if (r < 13f) px = goldDark;

                if (px.a > 0f) c.Set(x, y, px);
            }
        }

        rose = MakeSprite(c, new Vector2(0.5f, 0.5f), PixelTextures.PixelsPerUnit);
        return rose;
    }

    // Engranaje de laton para el taller (64 px = 4 m).
    public static Sprite Gear()
    {
        if (gear != null) return gear;

        const int S = 64;
        bool[,] mask = new bool[S, S];
        float center = S / 2f;

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float dx = x + 0.5f - center;
                float dy = y + 0.5f - center;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 180f;

                bool body = r < 26f && r > 9f;
                bool teeth = r >= 26f && r < 31f && Mathf.Repeat(ang, 30f) < 16f;
                bool spoke = r <= 26f && r > 8f && (Mathf.Abs(dx) < 2.5f || Mathf.Abs(dy) < 2.5f) && r < 24f;
                bool ring = r >= 17f && r < 26f;

                mask[x, y] = (ring || teeth || spoke) && r > 9f;
                if (body && !ring && !spoke) mask[x, y] = false;
            }
        }

        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);
        Color light = Hex("f3d982");
        Color dark = Hex("8a6a2a");
        Color ink = CavePalette.Ink;

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                if (!mask[x, y]) continue;

                bool edge = x == 0 || y == 0 || x == S - 1 || y == S - 1 || !mask[x - 1, y] || !mask[x + 1, y] || !mask[x, y - 1] || !mask[x, y + 1];
                float t = Mathf.Clamp01(0.5f + ((S - x) + y - S) / (float)S * 0.5f);
                c.Set(x, y, edge ? ink : Color.Lerp(dark, light, t));
            }
        }

        gear = MakeSprite(c, new Vector2(0.5f, 0.5f), PixelTextures.PixelsPerUnit);
        return gear;
    }

    // Insignias grandes de los dos comercios, legibles desde la avenida.
    public static Sprite AtlasSign()
    {
        if (atlasSign != null) return atlasSign;
        PixelCanvas c = SignDisc(Hex("143f51"));
        Color paper = Hex("f0dfb4"), shade = Hex("b4a886"), ink = Hex("224958"), gold = Hex("f2d77d");

        c.FillRect(14, 18, 36, 29, ink);
        c.FillRect(16, 20, 32, 25, paper);
        c.FillRect(30, 20, 3, 25, shade);
        c.FillRect(19, 25, 8, 2, shade);
        c.FillRect(36, 25, 8, 2, shade);
        c.FillRect(20, 37, 7, 2, shade);
        c.FillRect(36, 37, 7, 2, shade);
        // Rosa de los vientos sobre el atlas abierto.
        c.FillRect(31, 25, 2, 15, ink);
        c.FillRect(25, 31, 14, 2, ink);
        for (int i = 0; i < 5; i++)
        {
            c.Set(32 - i, 33 + i, gold);
            c.Set(32 + i, 33 + i, gold);
            c.Set(32 - i, 31 - i, gold);
            c.Set(32 + i, 31 - i, gold);
        }
        c.FillRect(30, 30, 5, 5, gold);
        atlasSign = MakeSprite(c, new Vector2(0.5f, 0.5f), PixelTextures.PixelsPerUnit);
        return atlasSign;
    }

    public static Sprite ToolSign()
    {
        if (toolSign != null) return toolSign;
        PixelCanvas c = SignDisc(Hex("643038"));
        Color gold = Hex("f2d77d"), dark = Hex("533321"), steel = Hex("b9d5db");
        // Martillo en diagonal: mango de madera y cabeza metalica.
        for (int i = 0; i < 24; i++)
            c.FillRect(19 + i, 16 + i, 4, 4, dark);
        for (int i = 0; i < 19; i++)
            c.FillRect(20 + i, 17 + i, 2, 2, gold);
        c.FillRect(33, 37, 18, 7, steel);
        c.FillRect(35, 44, 14, 2, gold);
        c.FillRect(37, 34, 5, 3, dark);
        // Dos remaches de laton.
        c.FillRect(17, 23, 3, 3, gold);
        c.FillRect(44, 23, 3, 3, gold);
        toolSign = MakeSprite(c, new Vector2(0.5f, 0.5f), PixelTextures.PixelsPerUnit);
        return toolSign;
    }

    public static Sprite LookoutSign()
    {
        if (lookoutSign != null) return lookoutSign;
        PixelCanvas c = SignDisc(Hex("17364c"));
        Color gold = Hex("f2d77d"), pale = Hex("b3e6e5"), dark = Hex("22334e");

        // Torre en primer plano, horizonte lejano y una estrella guía.
        c.FillRect(11, 27, 42, 2, gold);
        c.FillRect(15, 28, 7, 3, dark);
        c.FillRect(42, 28, 7, 5, dark);
        c.FillRect(26, 17, 12, 21, gold);
        c.FillRect(28, 19, 8, 17, dark);
        c.FillRect(25, 35, 14, 3, pale);
        c.FillRect(30, 39, 4, 7, pale);
        c.FillRect(27, 42, 10, 2, pale);
        c.FillRect(31, 46, 2, 3, pale);

        lookoutSign = MakeSprite(c, new Vector2(0.5f, 0.5f), PixelTextures.PixelsPerUnit);
        return lookoutSign;
    }

    static PixelCanvas SignDisc(Color interior)
    {
        PixelCanvas c = new PixelCanvas(64, 64, false, Color.clear);
        Color shadow = Hex("211d2c"), brassDark = Hex("87602c"), brassLight = Hex("f2d77d");
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f));
                if (d > 30f) continue;
                c.Set(x, y, d > 28f ? shadow : d > 25f ? brassDark : d > 23f ? brassLight : interior);
            }
        }
        return c;
    }

    // Dos personajes originales en el mismo lienzo de 16 px por metro que Tika.
    public static Sprite Merchant(bool cartographer, bool blink)
    {
        int role = cartographer ? 0 : 1;
        int expression = blink ? 1 : 0;
        if (merchants[role, expression] != null) return merchants[role, expression];

        PixelCanvas c = new PixelCanvas(32, 48, false, Color.clear);
        Color outline = Hex("211b2c"), skin = cartographer ? Hex("e8b897") : Hex("bc806d");
        Color skinShade = cartographer ? Hex("ac756d") : Hex("84545b");
        Color coat = cartographer ? Hex("2b6374") : Hex("904938");
        Color coatLight = cartographer ? Hex("5ba6ac") : Hex("cf7952");
        Color trim = Hex("f2d77d"), cream = Hex("eadab4");

        // Botas, tunica y silueta con sombreado lateral.
        c.FillRect(6, 1, 10, 6, outline);
        c.FillRect(18, 1, 9, 6, outline);
        c.FillRect(7, 3, 7, 3, Hex("583e45"));
        c.FillRect(19, 3, 6, 3, Hex("583e45"));
        c.FillRect(5, 6, 22, 25, outline);
        c.FillRect(7, 8, 18, 22, coat);
        c.FillRect(8, 10, 3, 18, coatLight);
        c.FillRect(12, 9, 2, 19, trim);
        c.FillRect(19, 9, 2, 19, trim);
        c.FillRect(3, 18, 5, 12, outline);
        c.FillRect(4, 19, 3, 9, coat);
        c.FillRect(25, 18, 5, 12, outline);
        c.FillRect(26, 19, 3, 9, coat);
        c.FillRect(4, 17, 4, 4, skin);
        c.FillRect(26, 17, 4, 4, skin);

        if (cartographer)
        {
            // Bolso de pergaminos y mapa enrollado.
            c.FillRect(3, 9, 8, 10, outline);
            c.FillRect(4, 10, 6, 8, Hex("9b693d"));
            c.FillRect(5, 15, 4, 1, trim);
            c.FillRect(26, 10, 5, 13, outline);
            c.FillRect(27, 11, 3, 11, cream);
            c.FillRect(27, 12, 3, 2, Hex("b98a57"));
            c.FillRect(8, 25, 17, 3, cream);
            c.FillRect(14, 15, 5, 5, Hex("b0d9d8"));
            c.FillRect(15, 17, 3, 1, Hex("295568"));
        }
        else
        {
            // Delantal, remaches y martillo de herrero.
            c.FillRect(10, 8, 14, 20, outline);
            c.FillRect(11, 10, 12, 17, Hex("7b483b"));
            c.FillRect(12, 24, 10, 2, cream);
            c.FillRect(13, 14, 2, 2, trim);
            c.FillRect(20, 14, 2, 2, trim);
            c.FillRect(27, 12, 2, 14, Hex("66442f"));
            c.FillRect(24, 24, 8, 4, Hex("b9d5db"));
            c.FillRect(25, 27, 6, 1, trim);
        }

        // Rostro separado de la ropa; el parpadeo comparte la misma silueta.
        c.FillRect(9, 29, 15, 13, outline);
        c.FillRect(10, 30, 13, 11, skin);
        c.FillRect(10, 30, 2, 9, skinShade);
        c.FillRect(13, 35, 2, blink ? 1 : 2, outline);
        c.FillRect(20, 35, 2, blink ? 1 : 2, outline);
        c.FillRect(17, 32, 2, 1, skinShade);
        if (cartographer)
        {
            c.FillRect(10, 40, 13, 3, Hex("29283f"));
            c.FillRect(7, 42, 19, 3, coat);
            c.FillRect(11, 45, 12, 2, coatLight);
            c.FillRect(11, 42, 13, 1, trim);
            c.FillRect(12, 30, 2, 3, Hex("29283f"));
            c.FillRect(20, 30, 2, 3, Hex("29283f"));
        }
        else
        {
            c.FillRect(9, 40, 16, 5, Hex("3e2b33"));
            c.FillRect(11, 38, 13, 3, Hex("51343a"));
            c.FillRect(11, 37, 13, 1, Hex("d9d1b9"));
            c.FillRect(11, 34, 1, 3, Hex("d9d1b9"));
            c.FillRect(16, 34, 2, 3, Hex("d9d1b9"));
            c.FillRect(23, 34, 1, 3, Hex("d9d1b9"));
            c.FillRect(12, 30, 10, 3, Hex("51343a"));
        }

        merchants[role, expression] = MakeSprite(c, new Vector2(0.5f, 0f), PixelTextures.PixelsPerUnit);
        return merchants[role, expression];
    }
}
