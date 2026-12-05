using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Sprites de interfaz en pixel art generados por codigo, y helpers para armar UI sin tocar la escena.
// Todo se dibuja a escala x3: un texel del arte ocupa 3 unidades del Canvas (1920x1080 de referencia).
public static class UiArt
{
    public const float Scale = 3f;

    static Sprite panel;
    static Sprite button;
    static Sprite frame;
    static Sprite outline;
    static Sprite solid;
    static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

    static Sprite MakeSprite(PixelCanvas canvas, Vector4 border, float ppu)
    {
        Texture2D tex = canvas.ToTexture(TextureWrapMode.Clamp);
        return Sprite.Create(tex, new Rect(0, 0, canvas.width, canvas.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
    }

    static float Ppu => 100f / Scale;

    static int EdgeDistance(int x, int y, int size)
    {
        return Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
    }

    // Panel de piedra con bisel: luz arriba-izquierda, sombra abajo-derecha.
    public static Sprite Panel()
    {
        if (panel != null) return panel;

        const int S = 16;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                int e = EdgeDistance(x, y, S);
                bool corner = (x == 0 || x == S - 1) && (y == 0 || y == S - 1);
                if (corner) continue;

                Color px;
                if (e == 0) px = CavePalette.Ink;
                else if (e == 1)
                {
                    bool lit = x == 1 || y == S - 2;
                    px = lit ? CavePalette.RockLight : CavePalette.RockDeep;
                }
                else if (e == 2) px = Color.Lerp(CavePalette.RockDark, CavePalette.Ink, 0.35f);
                else px = CavePalette.RockDark;

                c.Set(x, y, px);
            }
        }

        panel = MakeSprite(c, new Vector4(5, 5, 5, 5), Ppu);
        return panel;
    }

    // Boton: mas claro que el panel; los estados se resuelven tintando la Image.
    public static Sprite Button()
    {
        if (button != null) return button;

        const int S = 12;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                int e = EdgeDistance(x, y, S);
                bool corner = (x == 0 || x == S - 1) && (y == 0 || y == S - 1);
                if (corner) continue;

                Color px;
                if (e == 0) px = CavePalette.Ink;
                else if (e == 1)
                {
                    bool lit = x == 1 || y == S - 2;
                    px = lit ? CavePalette.RockHigh : CavePalette.RockDark;
                }
                else px = CavePalette.RockMid;

                c.Set(x, y, px);
            }
        }

        button = MakeSprite(c, new Vector4(4, 4, 4, 4), Ppu);
        return button;
    }

    // Marco de madera con remaches de laton; el centro es transparente (se usa con FillCenter desactivado).
    public static Sprite Frame()
    {
        if (frame != null) return frame;

        const int S = 24;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                int e = EdgeDistance(x, y, S);
                if (e >= 9) continue;

                Color px;
                if (e == 0 || e == 8) px = CavePalette.Ink;
                else if (e == 1) px = CavePalette.EarthLight;
                else if (e == 7) px = CavePalette.EarthDark;
                else
                {
                    bool grain = PixelTextures.Hash(x, y, 4) > 0.72f;
                    px = grain ? CavePalette.EarthDark : CavePalette.EarthMid;
                }

                c.Set(x, y, px);
            }
        }

        int[] rivet = { 3, S - 5 };
        foreach (int rx in rivet)
        {
            foreach (int ry in rivet)
            {
                c.FillRect(rx, ry, 2, 2, CavePalette.Brass);
                c.Set(rx, ry + 1, CavePalette.TorchHot);
            }
        }

        frame = MakeSprite(c, new Vector4(9, 9, 9, 9), Ppu);
        return frame;
    }

    // Contorno de 2 texels para cursores y seleccion.
    public static Sprite Outline()
    {
        if (outline != null) return outline;

        const int S = 8;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                if (EdgeDistance(x, y, S) <= 1) c.Set(x, y, Color.white);
            }
        }

        outline = MakeSprite(c, new Vector4(2, 2, 2, 2), 100f);
        return outline;
    }

    public static Sprite Solid()
    {
        if (solid != null) return solid;

        PixelCanvas c = new PixelCanvas(4, 4, false, Color.white);
        solid = MakeSprite(c, Vector4.zero, 100f);
        return solid;
    }

    static Sprite exitArrow;
    static Sprite star;
    static Sprite seal;

    // Estrella blanca con contorno oscuro; se tine desde la Image (dorada = ganada, gris = vacia).
    public static Sprite Star()
    {
        if (star != null) return star;

        string[] core =
        {
            ".....X.....",
            "....XXX....",
            "....XXX....",
            "XXXXXXXXXXX",
            ".XXXXXXXXX.",
            "..XXXXXXX..",
            "..XXXXXXX..",
            ".XXXX.XXXX.",
            ".XXX...XXX.",
            "XX.......XX"
        };

        star = MakeSprite(PixelSprites.Glyph(core, Color.white), Vector4.zero, Ppu);
        return star;
    }

    // Sello redondo para la nota del mapa: aro doble, el color lo pone la Image.
    public static Sprite Seal()
    {
        if (seal != null) return seal;

        const int S = 32;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);
        Vector2 center = new Vector2(S / 2f, S / 2f);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                if (r > 15.5f) continue;

                Color px;
                if (r > 14.2f) px = CavePalette.Ink;
                else if (r > 12.4f) px = Color.white;
                else if (r > 11.2f) px = CavePalette.Ink;
                else px = Color.white;

                c.Set(x, y, px);
            }
        }

        seal = MakeSprite(c, Vector4.zero, Ppu);
        return seal;
    }

    // Flecha del marcador de salida (apunta hacia arriba; se tine desde la Image).
    public static Sprite ExitArrow()
    {
        if (exitArrow != null) return exitArrow;

        string[] core =
        {
            ".....XX.....",
            "....XXXX....",
            "...XXXXXX...",
            "..XXXXXXXX..",
            ".XXXXXXXXXX.",
            "....XXXX....",
            "....XXXX....",
            "....XXXX...."
        };

        exitArrow = MakeSprite(PixelSprites.Glyph(core, Color.white), Vector4.zero, Ppu);
        return exitArrow;
    }

    static Sprite compassDial;
    static Sprite compassNeedle;

    // Respaldo por si la brujula de la escena no tiene sprite asignado (se veia como un cuadro blanco).
    public static Sprite CompassDial()
    {
        if (compassDial != null) return compassDial;

        const int S = 32;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);
        Vector2 center = new Vector2(S / 2f, S / 2f);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                if (r > 15.5f) continue;

                Color px;
                if (r > 14.2f) px = CavePalette.Ink;
                else if (r > 12.5f) px = CavePalette.Brass;
                else if (r > 11.5f) px = CavePalette.EarthDark;
                else px = CavePalette.RockDark;

                c.Set(x, y, px);
            }
        }

        // Marcas cardinales.
        for (int i = 0; i < 4; i++)
        {
            Vector2 dir = i == 0 ? Vector2.up : i == 1 ? Vector2.right : i == 2 ? Vector2.down : Vector2.left;
            for (int d = 9; d <= 11; d++)
            {
                Vector2 p = center + dir * d;
                c.Set(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), i == 0 ? CavePalette.Torch : CavePalette.RockHigh);
            }
        }

        compassDial = MakeSprite(c, Vector4.zero, Ppu);
        return compassDial;
    }

    public static Sprite CompassNeedle()
    {
        if (compassNeedle != null) return compassNeedle;

        const int S = 32;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);

        for (int y = 0; y < 12; y++)
        {
            int half = (11 - y) / 3;
            for (int x = 16 - half - 1; x <= 16 + half; x++)
            {
                c.Set(x, 16 + y, new Color(0.9f, 0.2f, 0.2f));
            }
        }

        for (int y = 1; y < 9; y++)
        {
            int half = y / 3;
            for (int x = 16 - half - 1; x <= 16 + half; x++)
            {
                c.Set(x, 16 - y, new Color(0.85f, 0.82f, 0.74f));
            }
        }

        c.FillRect(15, 15, 2, 2, CavePalette.Brass);

        compassNeedle = MakeSprite(c, Vector4.zero, Ppu);
        return compassNeedle;
    }

    // Iconos de 12x12: '#' tinta, 'w' blanco, 'a' ambar, 'r' rosa, 'g' gris, '.' vacio.
    static readonly Dictionary<string, string[]> iconArt = new Dictionary<string, string[]>
    {
        { "brush", new[]
            {
                ".........##.",
                "........#ww#",
                ".......#ww#.",
                "......#ww#..",
                ".....#ww#...",
                "....#gg#....",
                "...#gg#.....",
                "..#aa#......",
                ".#aaa#......",
                ".#aa#.......",
                "..##........",
                "............"
            } },
        { "eraser", new[]
            {
                "............",
                "............",
                "..########..",
                "..#rrrr#ww#.",
                "..#rrrr#ww#.",
                "..#rrrr#ww#.",
                "..#rrrr#ww#.",
                "..#rrrr#ww#.",
                "..########..",
                "............",
                "............",
                "............"
            } },
        { "bucket", new[]
            {
                "............",
                "....####....",
                "...#....#...",
                "...#....#...",
                "..########..",
                ".#aaaaaaaa#.",
                ".#aaaaaaaa#a",
                "..#aaaaaa#.a",
                "...#aaaa#..a",
                "....####....",
                "............",
                "............"
            } },
        { "walk", new[]
            {
                ".....aa.....",
                "....aaaa....",
                ".....aa.....",
                ".....aa.....",
                "..aa.aa.aa..",
                ".aaa.aa.aaa.",
                "..aa.aa.aa..",
                ".....aa.....",
                ".....aa.....",
                "....aaaa....",
                ".....aa.....",
                "............"
            } },
        { "turn", new[]
            {
                "...aaaaa....",
                "..aa...aa...",
                ".aa.....aa..",
                ".aa......aa.",
                "aa........aa",
                "aa..........",
                "aa......aaaa",
                ".aa.....aaa.",
                "..aa...aa...",
                "...aaaaa....",
                "............",
                "............"
            } },
        { "zoom", new[]
            {
                "..######....",
                ".#wwwwww#...",
                "#ww....ww#..",
                "#w......w#..",
                "#w......w#..",
                "#ww....ww#..",
                ".#wwwwww#...",
                "..######aa..",
                "........aa..",
                ".........aa.",
                "..........aa",
                "............"
            } },
        { "map", new[]
            {
                ".##########.",
                ".#ww#aa#ww#.",
                ".#ww#aa#ww#.",
                ".#ww#aa#ww#.",
                ".#ww####ww#.",
                ".#ww#aa#ww#.",
                ".#ww#aa#ww#.",
                ".#ww#aa#ww#.",
                ".##########.",
                "..##....##..",
                "............",
                "............"
            } },
        { "sneak", new[]
            {
                "....aa......",
                "...aaaa.....",
                "...aaaa.....",
                "....aa......",
                ".....aa.....",
                "......aa....",
                ".......aa...",
                ".....aaaaa..",
                "....aaaaaaa.",
                "....#######.",
                "............",
                "............"
            } }
    };

    public static Sprite Icon(string name)
    {
        if (icons.TryGetValue(name, out Sprite cached) && cached != null) return cached;
        if (!iconArt.TryGetValue(name, out string[] rows)) return Solid();

        PixelCanvas c = new PixelCanvas(12, 12, false, Color.clear);

        for (int row = 0; row < rows.Length; row++)
        {
            for (int col = 0; col < rows[row].Length; col++)
            {
                Color px;
                switch (rows[row][col])
                {
                    case '#': px = CavePalette.Ink; break;
                    case 'w': px = new Color(0.91f, 0.86f, 0.75f); break;
                    case 'a': px = CavePalette.Torch; break;
                    case 'r': px = new Color(0.91f, 0.48f, 0.54f); break;
                    case 'g': px = new Color(0.54f, 0.52f, 0.66f); break;
                    default: continue;
                }

                c.Set(col, rows.Length - 1 - row, px);
            }
        }

        Sprite sprite = MakeSprite(c, Vector4.zero, Ppu);
        icons[name] = sprite;
        return sprite;
    }
}

public static class UiKit
{
    static TMP_FontAsset font;
    static TMP_FontAsset numberFont;

    // Para cifras importantes: en Silkscreen Bold el 4 parece un 9, el % una Z y el × una I. La version Regular
    // de la misma fuente los dibuja bien.
    public static TMP_FontAsset NumberFont
    {
        get
        {
            if (numberFont != null) return numberFont;

            UnityEngine.Font source = Resources.Load<UnityEngine.Font>("Fonts/Silkscreen-Regular");
            if (source != null) numberFont = TMP_FontAsset.CreateFontAsset(source);
            return numberFont != null ? numberFont : Font;
        }
    }

    // Silkscreen (la fuente del proyecto) si algun texto de la escena ya la usa; si no, la fuente por defecto de TMP.
    public static TMP_FontAsset Font
    {
        get
        {
            if (font != null) return font;

            // Silkscreen vive en Resources para poder usarse tambien en escenas sin textos propios (la ciudad).
            font = Resources.Load<TMP_FontAsset>("Fonts/Silkscreen-Bold SDF");
            if (font != null) return font;

            TMP_Text[] texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (TMP_Text t in texts)
            {
                if (t.font != null && t.font.name.Contains("Silk"))
                {
                    font = t.font;
                    return font;
                }
            }

            font = texts.Length > 0 && texts[0].font != null ? texts[0].font : TMP_Settings.defaultFontAsset;
            return font;
        }
    }

    public static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    public static void Stretch(RectTransform rect, float padding = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
    }

    public static Image NewImage(string name, Transform parent, Sprite sprite, Color color, Image.Type type = Image.Type.Simple)
    {
        RectTransform rect = NewRect(name, parent);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.type = type;
        image.raycastTarget = false;
        return image;
    }

    public static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        RectTransform rect = NewRect(name, parent);
        TextMeshProUGUI t = rect.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = alignment;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;

        // Autoajuste: el tamano pedido es el maximo; si el texto no cabe en su caja, baja hasta ~55 % de ese tamano.
        t.enableAutoSizing = true;
        t.fontSizeMax = size;
        t.fontSizeMin = Mathf.Max(10f, size * 0.55f);
        return t;
    }

    public static Button NewButton(string name, Transform parent, Vector2 size, out Image background)
    {
        RectTransform rect = NewRect(name, parent);
        rect.sizeDelta = size;

        background = rect.gameObject.AddComponent<Image>();
        background.sprite = UiArt.Button();
        background.type = Image.Type.Sliced;
        background.color = Color.white;

        Button b = rect.gameObject.AddComponent<Button>();
        b.targetGraphic = background;
        b.navigation = new Navigation { mode = Navigation.Mode.None };

        ColorBlock colors = b.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.18f, 1.18f, 1.12f);
        colors.pressedColor = new Color(0.72f, 0.72f, 0.76f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.7f);
        colors.fadeDuration = 0.06f;
        b.colors = colors;

        return b;
    }
}
