using System.Collections.Generic;
using UnityEngine;

// Iconos de las mejoras, el pin (moneda), la bobina y el botin, en pixel art. Se dibujan por codigo, igual que el resto del arte.
public static class ItemIcons
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    static Color Hex(string h) { return CavePalette.Hex(h); }

    static Color Palette(char c)
    {
        switch (c)
        {
            case '#': return CavePalette.Ink;
            case 'a': return CavePalette.Torch;
            case 'y': return CavePalette.TorchHot;
            case 'o': return CavePalette.Ember;
            case 'b': return CavePalette.Brass;
            case 'B': return Hex("8a6a2a");
            case 'g': return Hex("8a86a8");
            case 'G': return Hex("4a4866");
            case 'w': return Hex("e8dcc0");
            case 'r': return Hex("d9534f");
            case 'c': return Hex("5fd4ee");
            case 'C': return Hex("2a86a0");
            case 'n': return Hex("8a5a3a");
            case 'N': return Hex("5a3a22");
            case 'p': return Hex("d9c28f");
            case 'm': return Hex("b45cff");
            case 'M': return Hex("5a2a8a");
            case 'e': return Hex("5fe0a0");
            case 'E': return Hex("1f8a60");
            default: return Color.clear;
        }
    }

    static readonly Dictionary<string, string[]> art = new Dictionary<string, string[]>
    {
        { "noise", new[]
            {
                "................",
                "......gg....y...",
                ".....gwg.....y..",
                "....gwwg..y...y.",
                "ggggwwwg...y..y.",
                "gwwgwwwg.y..y.y.",
                "gwwgwwwg..y.y.y.",
                "gwwgwwwg..y.y.y.",
                "gwwgwwwg.y..y.y.",
                "ggggwwwg...y..y.",
                "....gwwg..y...y.",
                ".....gwg.....y..",
                "......gg....y...",
                "................",
                "................",
                "................"
            } },
        { "ink", new[]
            {
                "................",
                "......rr........",
                ".....rrrr...r...",
                "..r..rrrrr.rrr..",
                "....rrrrrrr.r...",
                "..rrrrrrrrrrr...",
                ".rrrwwrrrrrrrr..",
                ".rrwrrrrrrrrrrr.",
                "..rrrrrrrrrrrr..",
                "...rrrrrrrrrr...",
                ".r..rrrrrrr..r..",
                ".....rrr.rr.....",
                "..........r.....",
                "................",
                "................",
                "................"
            } },
        { "calendar", new[]
            {
                "................",
                "...gg......gg...",
                ".rrggrrrrrrggrr.",
                ".rrrrrrrrrrrrrr.",
                ".wwwwwwwwwwwwww.",
                ".wwGGwwGGwwGGww.",
                ".wwGGwwGGwwGGww.",
                ".wwwwwwwwwwwwww.",
                ".wwGGwwaawwGGww.",
                ".wwGGwwaawwGGww.",
                ".wwwwwwwwwwwwww.",
                ".wwwwwwwwwwwwww.",
                "................",
                "................",
                "................",
                "................"
            } },
        { "heart", new[]
            {
                "................",
                "..rrrr....rrrr..",
                ".rrwwrr..rrrrrr.",
                ".rwwrrrrrrrrrrr.",
                ".rwrrrrrrrrrrrr.",
                ".rrrrrrrrrrrrrr.",
                "..rrrrrrrrrrrr..",
                "...rrrrrrrrrr...",
                "....rrrrrrrr....",
                ".....rrrrrr.....",
                "......rrrr......",
                ".......rr.......",
                "................",
                "................",
                "................",
                "................"
            } },
        { "lantern", new[]
            {
                "......####......",
                ".....#BBBB#.....",
                "....#B#..#B#....",
                "...#bbbbbbbb#...",
                "..#bBBBBBBBBb#..",
                "..#ayyyyyyyya#..",
                "..#ayywwwwyya#..",
                "..#ayywwwwyya#..",
                "..#ayywwwwyya#..",
                "..#aayyyyyyaa#..",
                "..#oaaaaaaaao#..",
                "..#bBBBBBBBBb#..",
                "...#bbbbbbbb#...",
                "....########....",
                "................",
                "................"
            } },
        { "chassis", new[]
            {
                "..############..",
                ".#gggggggggggg#.",
                ".#gwwwwwwwwwwg#.",
                ".#gwrrwwwwrrwg#.",
                ".#gwrrrwwrrrwg#.",
                ".#gwrrrrrrrrwg#.",
                ".#gwwrrrrrrwwg#.",
                ".#gwwwrrrrwwwg#.",
                ".#gwwwwrrwwwwg#.",
                "..#gwwwwwwwwg#..",
                "..#gwwwwwwwwg#..",
                "...#gwwwwwwg#...",
                "....#gwwwwg#....",
                ".....#gggg#.....",
                "......####......",
                "................"
            } },
        { "dampers", new[]
            {
                "...##########...",
                "..#bbbbbbbbbb#..",
                "...##########...",
                ".....#gGGg#.....",
                "....#gwwwwg#....",
                "...#GGGGGGGG#...",
                "....#gwwwwg#....",
                "...#GGGGGGGG#...",
                "....#gwwwwg#....",
                "...#GGGGGGGG#...",
                "....#gwwwwg#....",
                ".....#gGGg#.....",
                "...##########...",
                "..#bbbbbbbbbb#..",
                "...##########...",
                "................"
            } },
        { "rockbag", new[]
            {
                "......#nn#......",
                ".....#nNNn#.....",
                "......#NN#......",
                ".....#rrrr#.....",
                "....#nnnnnn#....",
                "...#nnnnnnnnN#..",
                "..#nnnnnnnnnnN#.",
                "..#nnngggnnnnN#.",
                "..#nngwwgnnnnN#.",
                "..#nnnnnnnngwN#.",
                "..#nnnnnnnnnnN#.",
                "...#nnnnnnnnN#..",
                "....#NNNNNNN#...",
                ".....########...",
                "................",
                "................"
            } },
        { "cartographer", new[]
            {
                "................",
                "..############..",
                ".#pppppppppppp#.",
                ".#pNpppppppppp#.",
                ".#pppNppppprrp#.",
                ".#ppppppppprrp#.",
                ".#ppppNppppppp#.",
                ".#pppppppNpppp#.",
                ".#pNpppppppppp#.",
                ".#pppNpppppppp#.",
                ".#pppppppppppp#.",
                "..############..",
                "................",
                "................",
                "................",
                "................"
            } },
        { "skull", new[]
            {
                "....########....",
                "..##wwwwwwww##..",
                ".#wwwwwwwwwwww#.",
                ".#wwwwwwwwwwww#.",
                ".#ww###ww###ww#.",
                ".#ww###ww###ww#.",
                ".#wwwwwwwwwwww#.",
                ".#wwwww##wwwww#.",
                "..#wwwwwwwwww#..",
                "...#w#ww#ww#w#..",
                "....########....",
                "................",
                "................",
                "................",
                "................",
                "................"
            } },
        { "bolt", new[]
            {
                "......#####.....",
                ".....#yyyyy#....",
                "....#yyyyy#.....",
                "...#yyyyy#......",
                "..#yyyyyyyyy#...",
                "..#aaaaayyy#....",
                "...####ayy#.....",
                "......#ayy#.....",
                ".....#ayy#......",
                ".....#ay#.......",
                "....#ay#........",
                "....#a#.........",
                "....##..........",
                "................",
                "................",
                "................"
            } },
        { "crystal", new[]
            {
                ".......##.......",
                "......#cc#......",
                ".....#cwcc#.....",
                "....#cwccCC#....",
                "...#cwcccCCC#...",
                "..#cwccccCCCC#..",
                "..#cccccCCCCC#..",
                "..#ccccCCCCCC#..",
                "...#cccCCCCC#...",
                "....#ccCCCC#....",
                ".....#cCCC#.....",
                "......#CC#......",
                ".......##.......",
                "................",
                "................",
                "................"
            } },
        { "rock", new[]
            {
                "................",
                "................",
                ".o..............",
                ".oo.............",
                "..o##.##.##.##..",
                "..#gw#gw#gw#gw#.",
                "..#gw#gw#gw#gw#.",
                "..#gg#gg#gg#gg#.",
                "..#gg#gg#gg#gg#.",
                "..#Gg#Gg#Gg#Gg#.",
                "...##.##.##.##o.",
                "..............o.",
                "..............oo",
                "................",
                "................",
                "................"
            } },
        { "coin", new[]
            {
                "....####....",
                "..##yyaa##..",
                "..#yyaaaB#..",
                "..##aaaB##..",
                "....#aB#....",
                "....#ya#....",
                "....#aB#....",
                "....#ya#....",
                "....#aB#....",
                "....#ya#....",
                ".....##.....",
                "............"
            } },
        { "plate", new[]
            {
                "................",
                ".##############.",
                ".#CCCCCCCCCCCC#.",
                ".#CaCCccccCCaC#.",
                ".#CaCCcCCcCCaC#.",
                ".#CaaacCCcaaaC#.",
                ".#CCCCcCCcCCCC#.",
                ".#CccccccccccC#.",
                ".#CCCCcCCcCCCC#.",
                ".#CaaacCCcaaaC#.",
                ".#CaCCcCCcCCaC#.",
                ".#CaCCccccCCaC#.",
                ".#CCCCCCCCCCCC#.",
                ".##############.",
                "................",
                "................"
            } },
        { "mineral", new[]
            {
                "................",
                ".......#........",
                "......#e#.......",
                "......#eE#..#...",
                "..#...#eE#.#e#..",
                ".#e#..#eE#.#eE#.",
                ".#eE#.#eE##eE#..",
                ".#eE###eE#eE#...",
                "..#eE#eeEeeE#...",
                "...#eEeEEeE#....",
                "..#GGGGGGGGGG#..",
                ".#GGgGGGGGgGGG#.",
                "..############..",
                "................",
                "................",
                "................"
            } },
        { "corrupt", new[]
            {
                "................",
                "....mmmm........",
                "..mmMMMMmm..mm..",
                ".mMMmmmmMMm.....",
                ".mMm....mMm.....",
                "mMm..mm..mMmmm..",
                "mMm.mMMm.mMm....",
                ".mMm.mm..mMm....",
                "..mMm...mMm.....",
                "mm.mMmmmMm..mm..",
                "....mMMMm.......",
                ".....mmm..mm....",
                "................",
                "................",
                "................",
                "................"
            } }
    };

    public static Sprite Get(string id)
    {
        if (cache.TryGetValue(id, out Sprite cached) && cached != null) return cached;

        PixelCanvas canvas = id == "sonar" ? DrawSonar() : DrawArt(id);
        if (canvas == null) return UiArt.Solid();

        Texture2D tex = canvas.ToTexture(TextureWrapMode.Clamp);
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, canvas.width, canvas.height), new Vector2(0.5f, 0.5f), 100f);
        cache[id] = sprite;
        return sprite;
    }

    static PixelCanvas DrawArt(string id)
    {
        if (!art.TryGetValue(id, out string[] rows)) return null;

        int h = rows.Length;
        int w = rows[0].Length;
        PixelCanvas c = new PixelCanvas(w, h, false, Color.clear);

        for (int row = 0; row < h; row++)
        {
            for (int col = 0; col < rows[row].Length; col++)
            {
                Color px = Palette(rows[row][col]);
                if (px.a > 0f) c.Set(col, h - 1 - row, px);
            }
        }

        return c;
    }

    // Ondas de sonar: un punto y dos arcos concentricos.
    static PixelCanvas DrawSonar()
    {
        const int S = 16;
        PixelCanvas c = new PixelCanvas(S, S, false, Color.clear);
        Vector2 center = new Vector2(S / 2f, S / 2f);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                float r = p.magnitude;
                float angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;

                Color px = Color.clear;
                if (r <= 1.9f) px = CavePalette.TorchHot;
                else if (r >= 3.6f && r <= 4.9f) px = Hex("5fd4ee");
                else if (r >= 6.2f && r <= 7.6f) px = Hex("2a86a0");

                // Los arcos se abren hacia la derecha, como una onda emitida.
                if ((r > 3f) && Mathf.Abs(angle) > 62f) px = Color.clear;

                if (px.a > 0f) c.Set(x, y, px);
            }
        }

        return c;
    }
}
