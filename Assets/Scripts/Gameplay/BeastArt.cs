using System.Collections.Generic;
using UnityEngine;

public enum BeastType
{
    Crawler,
    Stalker,
    Brute
}

// Arte de las bestias de la cueva, dibujado por codigo en pixel art (16 px por metro). Cada bestia tiene 4 vistas
// (frente, perfil derecho, espalda, perfil izquierdo) y 2 posturas (reposo y paso) para animar el caminar.
public static class BeastArt
{
    public class Set
    {
        public Sprite[] idle;
        public Sprite[] step;
    }

    enum View
    {
        Front,
        Side,
        Back
    }

    static readonly Dictionary<string, Set> cache = new Dictionary<string, Set>();
    static BiomeDef currentBiome;

    static Color Hex(string h) { return CavePalette.Hex(h); }

    public static Set Get(BeastType type)
    {
        return Get(type, Biomes.Default);
    }

    // Cada bioma viste a las bestias a su manera (color de cuerpo y adornos propios: cristales, hongos, brasas, ambar).
    public static Set Get(BeastType type, BiomeDef biome)
    {
        if (biome == null) biome = Biomes.Default;
        string key = type + "/" + biome.id;
        if (cache.TryGetValue(key, out Set cached) && cached != null && cached.idle != null && cached.idle[0] != null) return cached;

        currentBiome = biome;

        Set set = new Set { idle = new Sprite[4], step = new Sprite[4] };

        for (int frame = 0; frame < 2; frame++)
        {
            Sprite[] target = frame == 0 ? set.idle : set.step;

            PixelCanvas front = Draw(type, View.Front, frame);
            PixelCanvas side = Draw(type, View.Side, frame);
            PixelCanvas back = Draw(type, View.Back, frame);

            target[0] = ToSprite(front);
            target[1] = ToSprite(side);
            target[2] = ToSprite(back);
            target[3] = ToSprite(Mirror(side));
        }

        cache[key] = set;
        return set;
    }

    // --- Dibujo ----------------------------------------------------------------------------------

    // Lapiz con paleta de tres tonos: la luz viene de arriba a la izquierda.
    class Pen
    {
        public PixelCanvas canvas;
        public Color baseColor, shade, light;
        public int seed;

        public Pen(int w, int h, Color baseColor, Color shade, Color light, int seed)
        {
            canvas = new PixelCanvas(w, h, false, Color.clear);
            this.baseColor = baseColor;
            this.shade = shade;
            this.light = light;
            this.seed = seed;
        }

        Color Tone(float s, int x, int y, Color? overrideBase = null)
        {
            Color b = overrideBase ?? baseColor;
            Color c = s > 0.35f ? Color.Lerp(b, light, 0.8f) : s < -0.3f ? Color.Lerp(b, shade, 0.85f) : b;
            float n = PixelTextures.Hash(x, y, seed);
            if (n < 0.08f) c = Color.Lerp(c, shade, 0.4f);
            else if (n > 0.94f) c = Color.Lerp(c, light, 0.4f);
            return c;
        }

        public void Disc(float cx, float cy, float rx, float ry, Color? tone = null)
        {
            for (int y = Mathf.FloorToInt(cy - ry); y <= Mathf.CeilToInt(cy + ry); y++)
            {
                for (int x = Mathf.FloorToInt(cx - rx); x <= Mathf.CeilToInt(cx + rx); x++)
                {
                    float nx = (x + 0.5f - cx) / rx;
                    float ny = (y + 0.5f - cy) / ry;
                    if (nx * nx + ny * ny > 1f) continue;

                    canvas.Set(x, y, Tone(-nx * 0.35f + ny * 0.65f, x, y, tone));
                }
            }
        }

        public void Box(int x0, int y0, int x1, int y1, Color? tone = null)
        {
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float s = y == y1 ? 0.6f : (x == x0 ? 0.4f : (y == y0 || x == x1 ? -0.5f : 0f));
                    canvas.Set(x, y, Tone(s, x, y, tone));
                }
            }
        }

        public void Limb(float x0, float y0, float x1, float y1, float radius, Color? tone = null)
        {
            int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2f) + 1;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Disc(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), radius, radius, tone);
            }
        }

        // Ojo brillante: un punto de 2x2 con un tenue halo.
        public void Eye(int x, int y, Color color)
        {
            Color halo = Color.Lerp(color, Color.black, 0.55f);
            canvas.Set(x - 1, y, halo);
            canvas.Set(x + 2, y, halo);
            canvas.Set(x, y + 1, halo);
            canvas.Set(x + 1, y + 1, halo);
            canvas.Set(x, y - 1, halo);
            canvas.Set(x + 1, y - 1, halo);
            canvas.FillRect(x, y, 2, 1, color);
            canvas.Set(x, y, Color.Lerp(color, Color.white, 0.7f));
        }

        public void Line(int x0, int y0, int x1, int y1, Color color)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0f : i / (float)steps;
                canvas.Set(Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), color);
            }
        }
    }

    static PixelCanvas Draw(BeastType type, View view, int frame)
    {
        PixelCanvas raw;
        switch (type)
        {
            case BeastType.Stalker: raw = DrawStalker(view, frame); break;
            case BeastType.Brute: raw = DrawBrute(view, frame); break;
            default: raw = DrawCrawler(view, frame); break;
        }

        return Outline(Adapt(raw, type, currentBiome), InkFor(type));
    }

    // --- Adaptacion al bioma ---------------------------------------------------------------------

    const int TopMargin = 7;

    // Gradiente del cuerpo (oscuro, medio, claro) y color de los adornos de cada bioma. Mas claros que la roca del
    // bioma a proposito: la bestia tiene que despegarse del fondo, no camuflarse con el.
    static void BiomePalette(BiomeDef biome, out Color dark, out Color mid, out Color light, out Color accent)
    {
        switch (biome.id)
        {
            case "amber":
                dark = Hex("4a2a08"); mid = Hex("c47a1c"); light = Hex("ffd870"); accent = Hex("ffb030"); break;
            case "crystal":
                dark = Hex("123a52"); mid = Hex("4fb0d0"); light = Hex("e0f8ff"); accent = Hex("8fe8ff"); break;
            case "ash":
                dark = Hex("2a1612"); mid = Hex("8a4a38"); light = Hex("e8a080"); accent = Hex("ff7a2a"); break;
            case "fungal":
                dark = Hex("1c3a2e"); mid = Hex("3fa07a"); light = Hex("c4f8cc"); accent = Hex("ff6ad0"); break;
            default:
                dark = Hex("2a1a4a"); mid = Hex("7a56c8"); light = Hex("dcc4ff"); accent = Hex("b890ff"); break;
        }
    }

    static Color MapGradient(float t, Color dark, Color mid, Color light)
    {
        t = Mathf.Clamp01(t);
        return t < 0.5f ? Color.Lerp(dark, mid, t * 2f) : Color.Lerp(mid, light, (t - 0.5f) * 2f);
    }

    static PixelCanvas Adapt(PixelCanvas raw, BeastType type, BiomeDef biome)
    {
        if (biome == null) biome = Biomes.Default;

        BiomePalette(biome, out Color dark, out Color mid, out Color light, out Color accent);
        float strength = type == BeastType.Crawler ? 0.75f : type == BeastType.Stalker ? 0.5f : 0.6f;
        int seed = 91 + (int)type * 17;

        // Mismo lienzo con margen arriba para los adornos del lomo (los pies no se mueven).
        PixelCanvas result = new PixelCanvas(raw.width, raw.height + TopMargin, false, Color.clear);

        for (int y = 0; y < raw.height; y++)
        {
            for (int x = 0; x < raw.width; x++)
            {
                Color c = raw.Get(x, y);
                if (c.a < 0.5f) continue;

                // Ojos, brasas y grietas (muy brillantes) conservan su color.
                if (Mathf.Max(c.r, Mathf.Max(c.g, c.b)) < 0.93f)
                {
                    float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                    float t = Mathf.InverseLerp(0.08f, 0.62f, lum);
                    c = Color.Lerp(c, MapGradient(t, dark, mid, light), strength);
                }

                result.Set(x, y, c);
            }
        }

        // Adornos sobre el borde superior de la silueta.
        int lastDecor = -99;
        for (int x = 0; x < raw.width; x++)
        {
            int top = -1;
            for (int y = result.height - 1; y >= 0; y--)
            {
                if (result.Get(x, y).a >= 0.5f) { top = y; break; }
            }

            if (top < 0 || x - lastDecor < 3) continue;

            float roll = PixelTextures.Hash(x, top, seed);
            if (roll > 0.3f) continue;

            lastDecor = x;
            int h = 2 + (int)(PixelTextures.Hash(x, top, seed + 5) * 3.99f);

            switch (biome.id)
            {
                case "fungal":
                    // Sombrerito de hongo sobre un tallo fino, con motas claras.
                    for (int i = 1; i <= 2; i++) result.Set(x, top + i, Color.Lerp(light, mid, 0.4f));
                    for (int dx = -1; dx <= 2; dx++) result.Set(x + dx, top + 3, accent);
                    for (int dx = 0; dx <= 1; dx++) result.Set(x + dx, top + 4, Color.Lerp(accent, Color.white, 0.25f));
                    result.Set(x, top + 3, Color.Lerp(accent, Color.white, 0.6f));
                    break;

                case "ash":
                    // Cuernos de roca quemada con la punta al rojo.
                    for (int i = 1; i <= h; i++) result.Set(x, top + i, i == h ? accent : Color.Lerp(dark, mid, 0.5f));
                    break;

                case "amber":
                    // Cristales gruesos de ambar, de dos pixeles de ancho.
                    for (int i = 1; i <= h; i++)
                    {
                        Color body = i == h ? light : Color.Lerp(accent, mid, 0.3f);
                        result.Set(x, top + i, body);
                        if (i < h) result.Set(x + 1, top + i, Color.Lerp(body, dark, 0.35f));
                    }
                    break;

                default:
                    // Amatista y cuarzo: esquirlas finas y brillantes.
                    int tall = biome.id == "crystal" ? h + 1 : h;
                    for (int i = 1; i <= tall; i++) result.Set(x, top + i, i == tall ? Color.Lerp(accent, Color.white, 0.7f) : accent);
                    if (tall > 2) result.Set(x + 1, top + tall - 2, Color.Lerp(accent, dark, 0.3f));
                    break;
            }
        }

        // Brasas incrustadas en las bestias de ceniza y vetas de ambar en las de las minas.
        if (biome.id == "ash" || biome.id == "amber")
        {
            Color vein = biome.id == "ash" ? Hex("ff7a2a") : Hex("ffcc55");
            for (int y = 1; y < raw.height - 1; y++)
            {
                for (int x = 1; x < raw.width - 1; x++)
                {
                    if (result.Get(x, y).a < 0.5f) continue;
                    if (PixelTextures.Hash(x, y, seed + 31) > 0.965f)
                    {
                        result.Set(x, y, vein);
                        if (PixelTextures.Hash(x, y, seed + 32) > 0.5f) result.Set(x + 1, y, Color.Lerp(vein, dark, 0.45f));
                    }
                }
            }
        }

        return result;
    }

    // Contorno de cada bestia: casi negro pero teñido de su color, para que no sea un recorte negro sobre la cueva.
    static Color InkFor(BeastType type)
    {
        switch (type)
        {
            case BeastType.Stalker: return Hex("231a33");
            case BeastType.Brute: return Hex("2b1a12");
            default: return Hex("0f2616");
        }
    }

    // Contorno oscuro de 1 px alrededor de todo el sprite (el lienzo crece 1 px por lado).
    static PixelCanvas Outline(PixelCanvas src, Color ink)
    {
        // Los pixeles transparentes llevan el color del contorno (alfa 0): ningun filtrado puede dejar un halo negro.
        Color bleed = new Color(ink.r, ink.g, ink.b, 0f);
        PixelCanvas result = new PixelCanvas(src.width + 2, src.height + 2, false, bleed);

        for (int y = 0; y < src.height; y++)
        {
            for (int x = 0; x < src.width; x++)
            {
                if (src.Get(x, y).a < 0.5f) continue;

                result.Set(x + 1, y + 1, src.Get(x, y));
            }
        }

        // El contorno se calcula sobre una copia de la silueta: si se leyera del mismo lienzo donde se escribe, cada
        // pixel de tinta contaria como vecino opaco del siguiente y la tinta inundaria todo el rectangulo (fondo negro).
        bool[] solid = new bool[result.width * result.height];
        for (int i = 0; i < solid.Length; i++) solid[i] = result.pixels[i].a >= 128;

        for (int y = 0; y < result.height; y++)
        {
            for (int x = 0; x < result.width; x++)
            {
                if (solid[y * result.width + x]) continue;

                bool next = (x > 0 && solid[y * result.width + x - 1]) || (x < result.width - 1 && solid[y * result.width + x + 1])
                         || (y > 0 && solid[(y - 1) * result.width + x]) || (y < result.height - 1 && solid[(y + 1) * result.width + x]);
                if (next) result.Set(x, y, ink);
            }
        }

        return result;
    }

    static PixelCanvas Mirror(PixelCanvas src)
    {
        PixelCanvas result = new PixelCanvas(src.width, src.height, false, src.Get(0, 0));

        for (int y = 0; y < src.height; y++)
        {
            for (int x = 0; x < src.width; x++)
            {
                result.Set(src.width - 1 - x, y, src.Get(x, y));
            }
        }

        return result;
    }

    static Sprite ToSprite(PixelCanvas canvas)
    {
        Texture2D tex = canvas.ToTexture(TextureWrapMode.Clamp);
        return Sprite.Create(tex, new Rect(0, 0, canvas.width, canvas.height), new Vector2(0.5f, 0.5f), PixelTextures.PixelsPerUnit);
    }

    // --- Reptador: bajo, ancho y verde, con espinas en el lomo y ojos amarillos --------------------

    static PixelCanvas DrawCrawler(View view, int f)
    {
        Color eye = Hex("fff06a");
        Color belly = Hex("c9c27a");
        Pen p = new Pen(34, 22, Hex("3f6b4a"), Hex("27452f"), Hex("6aa36f"), 11);

        // Posicion de las patas: en el paso, las pares avanzan y se levantan, las impares retroceden.
        float[] legX = { 10f, 14f, 20f, 24f };

        if (view == View.Side)
        {
            p.Disc(3f, 9f, 2.2f, 1.6f);
            p.Disc(6f, 9.5f, 3f, 2.4f);
            p.Disc(16f, 10f, 10f, 5.2f);
            p.Disc(16f, 7f, 8f, 2f, belly);
            p.Disc(27f, 11f, 5f, 4.2f);
            p.Disc(31f, 10f, 3f, 2.4f);
            p.Line(29, 9, 33, 9, Hex("1a1a14"));

            for (int i = 0; i < 5; i++)
            {
                int x = 8 + i * 3;
                p.canvas.Set(x, 15, p.light);
                p.canvas.Set(x, 16, p.light);
            }

            for (int i = 0; i < 4; i++)
            {
                float shift = f == 1 ? (i % 2 == 0 ? 2.5f : -1.5f) : 0f;
                float lift = f == 1 && i % 2 == 0 ? 1.5f : 0f;
                p.Limb(legX[i], 6f, legX[i] + shift, 1f + lift, 1.1f, p.shade);
            }

            p.Eye(28, 12, eye);
        }
        else
        {
            bool front = view == View.Front;
            p.Disc(17f, 11f, 9f, 6f);

            if (front)
            {
                p.Disc(17f, 9f, 6f, 5f);
                p.Disc(17f, 7f, 4f, 1.6f, belly);
                p.Line(14, 6, 20, 6, Hex("1a1a14"));
                p.Eye(13, 11, eye);
                p.Eye(19, 11, eye);
            }
            else
            {
                p.Disc(17f, 6f, 3f, 3f);
            }

            for (int i = 0; i < 4; i++)
            {
                int x = 11 + i * 4;
                p.canvas.Set(x, 17, p.light);
                p.canvas.Set(x, 18, p.light);
            }

            // Patas laterales: se abren al paso.
            float spread = f == 1 ? 1.5f : 0f;
            p.Limb(8f, 7f, 4f - spread, 1f, 1.2f, p.shade);
            p.Limb(26f, 7f, 30f + spread, 1f, 1.2f, p.shade);
            p.Limb(11f, 5f, 9f + spread * 0.5f, 1f + (f == 1 ? 1f : 0f), 1.1f, p.shade);
            p.Limb(23f, 5f, 25f - spread * 0.5f, 1f + (f == 1 ? 1f : 0f), 1.1f, p.shade);
        }

        return p.canvas;
    }

    // --- Acechador: alto y palido, brazos largos y ojos rojos -----------------------------------

    static PixelCanvas DrawStalker(View view, int f)
    {
        Color eye = Hex("ff4040");
        Pen p = new Pen(22, 40, Hex("8a94a8"), Hex("5a6478"), Hex("c4cddc"), 23);

        float swing = f == 1 ? 1.5f : 0f;

        if (view == View.Side)
        {
            // Piernas en tijera.
            p.Limb(10f, 18f, 8f - swing, 2f, 1.4f, p.shade);
            p.Limb(10f, 18f, 13f + swing, 2f, 1.4f, p.baseColor);
            p.Disc(8f - swing, 1.5f, 2f, 1f, p.shade);
            p.Disc(13f + swing, 1.5f, 2f, 1f);

            // Torso encorvado y hombros altos.
            p.Disc(10f, 25f, 4.3f, 8f);
            p.Disc(9f, 31f, 4f, 3f);

            // Brazo largo que balancea hacia delante.
            p.Limb(10f, 30f, 14f + swing, 14f, 1.1f, p.shade);
            p.Disc(15f + swing, 13f, 1.6f, 2f, p.light);

            p.Disc(14f, 35f, 4f, 4.2f);
            p.Disc(17f, 34f, 2f, 1.5f);
            p.Eye(16, 36, eye);
        }
        else
        {
            bool front = view == View.Front;

            p.Limb(8f, 18f, 7f - swing * 0.5f, 2f, 1.5f, p.shade);
            p.Limb(14f, 18f, 15f + swing * 0.5f, 2f, 1.5f);
            p.Box(5 - Mathf.RoundToInt(swing * 0.5f), 0, 9 - Mathf.RoundToInt(swing * 0.5f), 2, p.shade);
            p.Box(13 + Mathf.RoundToInt(swing * 0.5f), 0, 17 + Mathf.RoundToInt(swing * 0.5f), 2);

            p.Disc(11f, 26f, 5f, 8f);
            p.Disc(11f, 31f, 6.5f, 3f);

            // Brazos larguisimos con garras.
            p.Limb(5f, 31f, 3f - swing, 13f, 1.1f, p.shade);
            p.Limb(17f, 31f, 19f + swing, 13f, 1.1f);
            p.Disc(2.5f - swing, 11.5f, 1.4f, 2.4f, p.light);
            p.Disc(19.5f + swing, 11.5f, 1.4f, 2.4f, p.light);

            p.Disc(11f, 35.5f, 4.2f, 4.2f);

            if (front)
            {
                p.Eye(8, 36, eye);
                p.Eye(13, 36, eye);
                p.Line(9, 33, 13, 33, Hex("2a1a24"));
                for (int y = 20; y <= 28; y += 3) p.Line(9, y, 13, y, p.shade);
            }
            else
            {
                for (int y = 20; y <= 32; y += 3) p.canvas.Set(11, y, p.light);
            }
        }

        return p.canvas;
    }

    // --- Bruto: golem de roca con grietas de brasa --------------------------------------------

    static PixelCanvas DrawBrute(View view, int f)
    {
        Color glow = Hex("ff9a30");
        Color moss = Hex("4f7a45");
        Pen p = new Pen(42, 38, Hex("6b5a4a"), Hex("43372c"), Hex("9a8672"), 37);

        int stepA = f == 1 ? 1 : 0;

        if (view == View.Side)
        {
            // Piernas gruesas en tijera.
            p.Box(14 - stepA * 2, 0, 21 - stepA * 2, 12, p.shade);
            p.Box(20 + stepA * 2, 0, 27 + stepA * 2, 12);

            p.Disc(20f, 21f, 10f, 10f);
            p.Box(12, 14, 28, 28);
            p.Disc(14f, 31f, 6f, 3f, moss);

            // Brazo cercano.
            p.Box(17 + stepA, 6, 24 + stepA, 27);
            p.Disc(21f + stepA, 5f, 4.5f, 4.5f, p.light);

            // Cabeza hundida entre los hombros, mirando a la derecha.
            p.Box(22, 28, 31, 36);
            p.Eye(28, 32, glow);
            p.Line(23, 29, 30, 29, Hex("1a120a"));

            p.Line(15, 20, 19, 26, glow);
            p.Line(19, 26, 17, 28, glow);
        }
        else
        {
            bool front = view == View.Front;

            p.Box(10, 0, 18, 12 - stepA, p.shade);
            p.Box(23, 0, 31, 12 + stepA - 1);

            p.Disc(20f, 21f, 13f, 10f);
            p.Box(8, 12, 33, 28);

            p.Disc(7f, 28f, 5.5f, 5f);
            p.Disc(34f, 28f, 5.5f, 5f);
            p.Disc(7f, 32f, 3.5f, 1.6f, moss);
            p.Disc(34f, 32f, 3.5f, 1.6f, moss);

            // Brazos y punos enormes.
            p.Box(1, 8 + stepA, 7, 27);
            p.Box(34, 8 - stepA + 1, 40, 27);
            p.Disc(4f, 6f + stepA, 4.4f, 4.4f, p.light);
            p.Disc(37f, 6f - stepA + 1f, 4.4f, 4.4f, p.light);

            p.Box(15, 28, 26, 36);

            if (front)
            {
                p.Eye(17, 32, glow);
                p.Eye(23, 32, glow);
                p.Line(17, 29, 24, 29, Hex("1a120a"));
                p.Line(14, 18, 17, 24, glow);
                p.Line(17, 24, 15, 27, glow);
                p.Line(26, 16, 24, 22, glow);
            }
            else
            {
                p.Line(16, 14, 20, 24, glow);
                p.Line(20, 24, 18, 27, glow);
                p.Line(26, 16, 24, 22, glow);
                p.Disc(20f, 33f, 3f, 1.5f, moss);
            }
        }

        return p.canvas;
    }
}
