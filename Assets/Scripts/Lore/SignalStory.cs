using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// La historia, en imagenes y con muy poco texto: la llegada de la Senal en Blanco (al empezar) y un fragmento de la
// senal al superar cada profundidad. Pausa el juego; [ENTER] avanza y [ESC] salta.
public class SignalStory : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    const int W = 160;
    const int H = 90;

    struct Page
    {
        public int art;
        public string text;

        public Page(int art, string text)
        {
            this.art = art;
            this.text = text;
        }
    }

    static readonly Page[] Intro =
    {
        new Page(0, "UN ROBOT TOPÓGRAFO, ABANDONADO ENTRE LA CHATARRA. NADIE VOLVIÓ POR TIKA."),
        new Page(1, "HASTA QUE SUS RECEPTORES CAPTARON UNA SEÑAL EN BLANCO DESDE EL SECTOR NULO."),
        new Page(2, "UN ESPACIO SIN REGISTRAR ES UNA ANOMALÍA INACEPTABLE.")
    };

    static readonly string[] Fragments =
    {
        "«...REGISTRO INCOMPLETO...»\nLAS PAREDES NO SE MUEVEN SOLAS.",
        "«...MOTOR GEOLÓGICO... CICLO SIN FIN...»\nALGO ANTIGUO LAS ESTÁ REARMANDO.",
        "«...CARTÓGRAFO... COMPLÉTAME...»\nLA SEÑAL TE ESTABA ESPERANDO."
    };

    Page[] pages;
    int index;
    float shownAt;
    float previousTimeScale;
    Action onClose;
    RawImage picture;
    TextMeshProUGUI caption;
    TextMeshProUGUI header;
    CanvasGroup group;
    bool closed;

    public static void ShowIntro(Action onClose)
    {
        Show(Intro, "", onClose);
    }

    public static void ShowFragment(int level, Action onClose)
    {
        int i = Mathf.Clamp(level, 1, Fragments.Length) - 1;
        Show(new[] { new Page(3 + i, Fragments[i]) }, "FRAGMENTO DE LA SEÑAL " + (i + 1) + "/" + Fragments.Length, onClose);
    }

    static void Show(Page[] pages, string title, Action onClose)
    {
        if (IsOpen) return;

        GameObject go = new GameObject("Signal Story", typeof(Canvas), typeof(CanvasScaler));
        SignalStory story = go.AddComponent<SignalStory>();
        story.pages = pages;
        story.onClose = onClose;
        story.Build(go, title);
    }

    void Build(GameObject go, string title)
    {
        IsOpen = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        group = go.AddComponent<CanvasGroup>();

        RectTransform root = (RectTransform)go.transform;
        Image veil = UiKit.NewImage("Veil", root, UiArt.Solid(), new Color(0.015f, 0.012f, 0.03f, 1f));
        UiKit.Stretch(veil.rectTransform);

        picture = new GameObject("Picture", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        picture.transform.SetParent(root, false);
        picture.raycastTarget = false;
        Center(picture.rectTransform, 0f, 90f, 1280f, 720f);

        header = UiKit.NewText("Header", root, title, 30f, CavePalette.Torch);
        Center(header.rectTransform, 0f, 490f, 1500f, 44f);

        caption = UiKit.NewText("Caption", root, "", 30f, Color.white);
        caption.textWrappingMode = TextWrappingModes.Normal;
        Center(caption.rectTransform, 0f, -370f, 1500f, 120f);

        TextMeshProUGUI hint = UiKit.NewText("Hint", root, "[ENTER]  SEGUIR        [ESC]  SALTAR", 20f, new Color(0.62f, 0.6f, 0.76f));
        Center(hint.rectTransform, 0f, -480f, 1000f, 30f);

        Open(0);
    }

    static void Center(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(x, y);
        r.sizeDelta = new Vector2(w, h);
    }

    void Open(int page)
    {
        index = page;
        shownAt = Time.unscaledTime;
        group.alpha = 1f;

        if (picture.texture != null) Destroy(picture.texture);
        picture.texture = Art(pages[page].art);
        caption.text = pages[page].text;
    }

    void Update()
    {
        if (closed) return;

        float t = Time.unscaledTime - shownAt;
        float fade = Mathf.Clamp01(t / 0.7f);
        picture.color = new Color(fade, fade, fade, 1f);

        // El texto se escribe letra a letra.
        caption.maxVisibleCharacters = Mathf.FloorToInt(Mathf.Max(0f, t - 0.3f) * 45f);

        Keyboard k = Keyboard.current;
        if (k == null || t < 0.4f) return;

        if (k.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
        else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
        {
            if (caption.maxVisibleCharacters < caption.text.Length) shownAt = Time.unscaledTime - 20f;
            else if (index + 1 < pages.Length) Open(index + 1);
            else Close();
        }
    }

    void Close()
    {
        closed = true;
        IsOpen = false;
        Time.timeScale = previousTimeScale;
        Destroy(gameObject);
        onClose?.Invoke();
    }

    void OnDestroy()
    {
        if (picture != null && picture.texture != null) Destroy(picture.texture);
        if (!closed && IsOpen)
        {
            IsOpen = false;
            Time.timeScale = 1f;
        }
    }

    // --- Ilustraciones (160 x 90) ------------------------------------------------------------------

    static Color Hex(string h) { return CavePalette.Hex(h); }

    static void Disc(PixelCanvas c, int cx, int cy, int r, Color color)
    {
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
                if (x * x + y * y <= r * r) c.Set(cx + x, cy + y, color);
    }

    static void Arc(PixelCanvas c, int cx, int cy, int r, Color color, bool upperOnly)
    {
        int count = r * 8;
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.PI * 2f / count;
            if (upperOnly && Mathf.Sin(a) < 0.15f) continue;
            c.Set(cx + Mathf.RoundToInt(Mathf.Cos(a) * r), cy + Mathf.RoundToInt(Mathf.Sin(a) * r), color);
        }
    }

    // Tika en pequeno: orugas, cuerpo cuadrado, antena y un ojo.
    static void Robot(PixelCanvas c, int x, int y, Color eye)
    {
        c.FillRect(x - 9, y, 19, 5, Hex("1d1a2e"));
        for (int i = -7; i <= 7; i += 4) c.FillRect(x + i, y + 1, 2, 2, Hex("4a4866"));
        c.FillRect(x - 7, y + 5, 15, 12, Hex("8a6a2a"));
        c.FillRect(x - 6, y + 6, 13, 10, Hex("b98a3a"));
        c.FillRect(x - 4, y + 9, 9, 5, Hex("1d1a2e"));
        c.FillRect(x - 1, y + 10, 3, 3, eye);
        c.FillRect(x + 4, y + 17, 1, 5, Hex("8a86a8"));
        c.FillRect(x + 3, y + 22, 3, 2, eye);
    }

    static void Stars(PixelCanvas c, int minY, int seed)
    {
        for (int i = 0; i < 70; i++)
        {
            int x = Mathf.FloorToInt(PixelTextures.Hash(i, seed, 3) * W);
            int y = minY + Mathf.FloorToInt(PixelTextures.Hash(i, seed, 5) * (H - minY));
            c.Set(x, y, PixelTextures.Hash(i, seed, 7) > 0.8f ? Color.white : Hex("6a6890"));
        }
    }

    static void Heap(PixelCanvas c, int cx, int baseY, int half, int height, Color color, int seed)
    {
        for (int x = -half; x <= half; x++)
        {
            int h = Mathf.RoundToInt(height * (1f - Mathf.Abs(x) / (float)half) + PixelTextures.Hash(x, seed, 11) * 4f);
            c.FillRect(cx + x, baseY, 1, Mathf.Max(0, h), color);
        }
    }

    static Texture2D Art(int which)
    {
        PixelCanvas c = new PixelCanvas(W, H, false, Hex("0b0916"));

        if (which == 0)
        {
            Stars(c, 40, 1);
            c.FillRect(0, 0, W, 22, Hex("241d30"));
            Heap(c, 30, 20, 34, 30, Hex("2c2438"), 2);
            Heap(c, 130, 20, 40, 38, Hex("2c2438"), 3);
            Heap(c, 100, 20, 22, 16, Hex("3a2f40"), 4);
            // Chatarra clavada en los montones.
            for (int i = 0; i < 34; i++)
            {
                int x = Mathf.FloorToInt(PixelTextures.Hash(i, 17, 1) * W);
                int y = 21 + Mathf.FloorToInt(PixelTextures.Hash(i, 17, 2) * 14f);
                bool flat = PixelTextures.Hash(i, 17, 3) > 0.5f;
                c.FillRect(x, y, flat ? 7 : 2, flat ? 2 : 6, i % 3 == 0 ? Hex("6a4a3a") : Hex("4a4866"));
                if (i % 5 == 0) Arc(c, x, y + 3, 3, Hex("6a5a4a"), false);
            }

            Robot(c, 70, 20, Hex("4a2a2a"));
            for (int i = 0; i < 40; i++)
                c.FillRect(Mathf.FloorToInt(PixelTextures.Hash(i, 9, 1) * W), Mathf.FloorToInt(PixelTextures.Hash(i, 9, 2) * 18f), 2, 1, Hex("4a3d52"));
        }
        else if (which == 1)
        {
            Stars(c, 55, 5);
            // El precipicio y, en lo hondo, la senal.
            c.FillRect(0, 0, 52, 34, Hex("241d30"));
            c.FillRect(108, 0, 52, 34, Hex("241d30"));
            for (int i = 0; i < 17; i++)
            {
                c.FillRect(52, i * 2, 12 - i / 2 - 2, 2, Hex("1a1526"));
                c.FillRect(108 - (12 - i / 2 - 2), i * 2, 12 - i / 2 - 2, 2, Hex("1a1526"));
            }

            Disc(c, 80, 4, 5, Color.white);
            for (int r = 12; r <= 66; r += 11) Arc(c, 80, 4, r, Color.Lerp(Color.white, Hex("0b0916"), r / 80f), true);
            Robot(c, 30, 34, Hex("19d4e6"));
        }
        else if (which == 2)
        {
            // Un mapa a medio dibujar con un hueco en blanco.
            c.FillRect(30, 10, 100, 72, Hex("8a6a2a"));
            c.FillRect(33, 13, 94, 66, Hex("d9c28f"));
            for (int x = 33; x < 127; x += 8) c.FillRect(x, 13, 1, 66, Hex("c3ab78"));
            for (int y = 13; y < 79; y += 8) c.FillRect(33, y, 94, 1, Hex("c3ab78"));

            Color ink = Hex("5a3a22");
            c.FillRect(38, 20, 30, 12, ink);
            c.FillRect(46, 32, 10, 24, ink);
            c.FillRect(50, 52, 34, 10, ink);
            c.FillRect(96, 22, 22, 18, ink);
            c.FillRect(104, 40, 8, 26, ink);

            Disc(c, 82, 40, 12, Color.white);
            Arc(c, 82, 40, 14, Hex("19d4e6"), false);
            Robot(c, 146, 10, Hex("19d4e6"));
        }
        else
        {
            // Fragmento: la forma de onda de la senal, cada vez mas clara.
            int clarity = which - 2;
            for (int x = 0; x < W; x++)
            {
                float envelope = Mathf.Exp(-Mathf.Pow((x - W / 2f) / (18f + clarity * 12f), 2f));
                float noise = (PixelTextures.Hash(x, which, 13) - 0.5f) * (24f - clarity * 6f);
                int amplitude = Mathf.RoundToInt(Mathf.Sin(x * 0.55f) * envelope * (10f + clarity * 7f) + noise * 0.35f);
                int y = 45 + Mathf.Min(0, amplitude);
                c.FillRect(x, y, 1, Mathf.Abs(amplitude) + 1, Color.Lerp(Hex("2a86a0"), Color.white, envelope));
            }

            // Un ojo que se abre al fondo en el ultimo fragmento.
            if (clarity >= 3)
            {
                Arc(c, 80, 45, 38, Hex("d9534f"), false);
                Arc(c, 80, 45, 41, Hex("6b1419"), false);
            }

            for (int i = 0; i < clarity; i++) c.FillRect(72 + i * 7, 8, 4, 4, Color.white);
        }

        return c.ToTexture(TextureWrapMode.Clamp);
    }
}
