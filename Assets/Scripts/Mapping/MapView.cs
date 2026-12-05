using UnityEngine;
using UnityEngine.UI;

// Dibuja el mapa como una sola textura (un texel por celda) en vez de una Image por celda:
// cambiar una celda ya no obliga a reconstruir el Canvas entero.
public class MapView
{
    readonly Texture2D texture;
    readonly Color32[] buffer;
    readonly int width;
    readonly int height;
    bool dirty;

    public readonly RawImage image;

    public MapView(RectTransform host, int width, int height, string name)
    {
        this.width = width;
        this.height = height;

        buffer = new Color32[width * height];
        texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        GameObject go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(host, false);
        Stretch(rect);
        rect.SetAsFirstSibling();

        image = go.GetComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
    }

    public void Set(int x, int y, Color color)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return;

        buffer[y * width + x] = color;
        dirty = true;
    }

    public void Flush()
    {
        if (!dirty) return;

        texture.SetPixels32(buffer);
        texture.Apply(false);
        dirty = false;
    }

    public void Destroy()
    {
        if (image != null) Object.Destroy(image.gameObject);
        if (texture != null) Object.Destroy(texture);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // Cuadricula fina sobre el mapa. texelsPerCell ~ pixeles de pantalla por celda para que la linea mida 1 px.
    public static RawImage CreateGrid(RectTransform host, int cellsX, int cellsY, int texelsPerCell, int majorEvery)
    {
        int w = cellsX * texelsPerCell;
        int h = cellsY * texelsPerCell;

        Color32[] pixels = new Color32[w * h];
        Color32 minor = new Color(0f, 0f, 0f, 0.14f);
        Color32 major = new Color(0f, 0f, 0f, 0.32f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool lineX = x % texelsPerCell == 0;
                bool lineY = y % texelsPerCell == 0;
                if (!lineX && !lineY) continue;

                bool isMajor = (lineX && (x / texelsPerCell) % majorEvery == 0) || (lineY && (y / texelsPerCell) % majorEvery == 0);
                pixels[y * w + x] = isMajor ? major : minor;
            }
        }

        Texture2D texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false);

        GameObject go = new GameObject("MapGrid", typeof(RectTransform), typeof(RawImage));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(host, false);
        Stretch(rect);

        RawImage image = go.GetComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }
}
