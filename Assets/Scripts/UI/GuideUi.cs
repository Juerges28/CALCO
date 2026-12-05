using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ayudas visuales compartidas por el menu y la pausa: los controles como iconos y teclas, y el ciclo del juego
// en cuatro pasos. Casi sin texto: se entienden de un vistazo.
public static class GuideUi
{
    static void Center(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(x, y);
        r.sizeDelta = new Vector2(w, h);
    }

    static Image Icon(Transform parent, Sprite sprite, float x, float y, float size, Color color)
    {
        Image image = UiKit.NewImage("Icon", parent, sprite, color);
        image.preserveAspect = true;
        image.raycastTarget = false;
        Center(image.rectTransform, x, y, size, size);
        return image;
    }

    static void Text(Transform parent, string text, float size, Color color, float x, float y, float w, float h,
        TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        TextMeshProUGUI t = UiKit.NewText("Text", parent, text, size, color, align);
        Center(t.rectTransform, x, y, w, h);
    }

    // Dos columnas de cinco controles, centradas en (0, y).
    public static void Controls(Transform parent, float y)
    {
        var rows = new (Sprite icon, string name, string key)[]
        {
            (UiArt.Icon("walk"), "MOVER", "WASD"),
            (UiArt.Icon("sneak"), "SIGILO", "SHIFT"),
            (ItemIcons.Get("rock"), "BOBINA", "CLIC DER."),
            (UiArt.Icon("turn"), "GIRAR", "Q / E"),
            (UiArt.Icon("zoom"), "ZOOM", "RUEDA"),
            (ItemIcons.Get("sonar"), "SONAR", "F"),
            (UiArt.Icon("map"), "MAPA", "M"),
            (UiArt.Icon("brush"), "DIBUJAR", "CLIC"),
            (UiArt.Icon("bucket"), "RELLENO", "3"),
            (ItemIcons.Get("crystal"), "TÉCNICAS", "F1")
        };

        for (int i = 0; i < rows.Length; i++)
        {
            float x = i < 5 ? -245f : 245f;
            float rowY = y + 148f - (i % 5) * 74f;

            Image back = UiKit.NewImage("Row", parent, UiArt.Solid(), new Color(CavePalette.Ink.r, CavePalette.Ink.g, CavePalette.Ink.b, 0.55f));
            back.raycastTarget = false;
            Center(back.rectTransform, x, rowY, 470f, 66f);

            Icon(back.transform, rows[i].icon, -195f, 0f, 48f, Color.white);
            Text(back.transform, rows[i].name, 24f, CavePalette.TorchHot, -50f, 0f, 210f, 34f, TextAlignmentOptions.Left);

            Image cap = UiKit.NewImage("Key", back.transform, UiArt.Button(), Color.white, Image.Type.Sliced);
            cap.raycastTarget = false;
            Center(cap.rectTransform, 145f, 0f, 156f, 50f);
            Text(cap.transform, rows[i].key, 20f, Color.white, 0f, 0f, 146f, 34f);
        }
    }

    // El ciclo: explorar, dibujar, entregar y vender.
    public static void HowTo(Transform parent, float y)
    {
        Sprite[] icons = { ItemIcons.Get("lantern"), UiArt.Icon("map"), UiArt.ExitArrow(), ItemIcons.Get("coin") };
        string[] words = { "EXPLORA", "DIBUJA", "ENTREGA", "VENDE" };

        for (int i = 0; i < icons.Length; i++)
        {
            float x = (i - 1.5f) * 190f;
            Icon(parent, icons[i], x, y + 16f, 58f, i == 2 ? CavePalette.Daylight : Color.white);
            Text(parent, words[i], 18f, Color.white, x, y - 30f, 170f, 26f);
            if (i < icons.Length - 1) Text(parent, ">", 30f, CavePalette.Torch, x + 95f, y + 14f, 40f, 40f);
        }
    }
}
