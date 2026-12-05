using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Un efecto de una carta: icono + valor corto. Verde = ventaja, rojo = costo, gris = neutro.
public struct ChoiceEffect
{
    public string icon;
    public string text;
    public int sign;   // 1 ventaja, -1 costo, 0 neutro

    public ChoiceEffect(int sign, string icon, string text)
    {
        this.sign = sign;
        this.icon = icon;
        this.text = text;
    }

    // "+coin:×1.6;-lantern:×0.5"
    public static List<ChoiceEffect> Parse(string spec)
    {
        List<ChoiceEffect> effects = new List<ChoiceEffect>();
        if (string.IsNullOrEmpty(spec)) return effects;

        foreach (string part in spec.Split(';'))
        {
            int colon = part.IndexOf(':');
            if (colon < 2) continue;

            int sign = part[0] == '+' ? 1 : part[0] == '-' ? -1 : 0;
            effects.Add(new ChoiceEffect(sign, part.Substring(1, colon - 1), part.Substring(colon + 1)));
        }

        return effects;
    }

    public Sprite Sprite
    {
        get
        {
            switch (icon)
            {
                case "walk":
                case "map": return UiArt.Icon(icon);
                case "star": return UiArt.Star();
                case "landmark": return Landmark.Icon(0);
                default: return ItemIcons.Get(icon);
            }
        }
    }
}

public class ChoiceEntry
{
    public List<ChoiceEffect> effects;
    public string icon;
    public string title;
    public string description;
    public string gain;
    public string cost;
    public string footer;
}

// Pantalla de eleccion entre varias cartas (contratos de la ciudad, perks de los altares de la cueva).
// Pausa el juego mientras esta abierta; se maneja con flechas/A-D, 1-4, Enter y Esc, o con el mouse.
public class ChoicePanel : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    static readonly Color Muted = new Color(0.62f, 0.6f, 0.76f);
    static readonly Color Green = new Color(0.5f, 0.95f, 0.7f);
    static readonly Color Red = new Color(1f, 0.5f, 0.45f);

    class Card
    {
        public RectTransform rect;
        public Image background;
        public Image outline;
    }

    readonly List<Card> cards = new List<Card>();
    List<ChoiceEntry> entries;
    Action<int> onChosen;
    bool allowCancel;
    float previousTimeScale;
    float openedAt;
    int selected;
    CanvasGroup group;
    GameObject canvasObject;
    bool finished;

    // Abre la pantalla. onChosen recibe el indice elegido, o -1 si se cancela (solo con allowCancel).
    public static void Show(string title, string subtitle, Color subtitleColor, List<ChoiceEntry> entries,
        Action<int> onChosen, bool allowCancel)
    {
        if (IsOpen) return;

        GameObject go = new GameObject("Choice Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        ChoicePanel panel = go.AddComponent<ChoicePanel>();
        panel.canvasObject = go;
        panel.Build(go, title, subtitle, subtitleColor, entries, onChosen, allowCancel);
    }

    static void At(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(x, y);
        r.sizeDelta = new Vector2(w, h);
    }

    TextMeshProUGUI Label(Transform parent, string text, float size, Color color, float x, float y, float w, float h,
        bool wrap = false, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        TextMeshProUGUI t = UiKit.NewText("Text", parent, text, size, color, align);
        if (wrap) t.textWrappingMode = TextWrappingModes.Normal;
        At(t.rectTransform, x, y, w, h);
        return t;
    }

    void Build(GameObject go, string title, string subtitle, Color subtitleColor, List<ChoiceEntry> list,
        Action<int> chosen, bool cancel)
    {
        entries = list;
        onChosen = chosen;
        allowCancel = cancel;
        openedAt = Time.unscaledTime;

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = (RectTransform)go.transform;
        group = go.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        if (EventSystem.current == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
        }

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        IsOpen = true;

        Image veil = UiKit.NewImage("Veil", root, UiArt.Solid(), new Color(0.02f, 0.015f, 0.05f, 0.92f));
        UiKit.Stretch(veil.rectTransform);
        veil.raycastTarget = true;

        Label(root, title, 58f, CavePalette.Torch, 0f, 440f, 1600f, 80f);
        Label(root, subtitle, 22f, subtitleColor, 0f, 380f, 1500f, 36f, true);

        BuildCards(root);

        string hint = "[← →]  ELEGIR        [ENTER]  CONFIRMAR" + (allowCancel ? "        [ESC]  CANCELAR" : "");
        Label(root, hint, 20f, Muted, 0f, -470f, 1500f, 30f);

        Select(0);
    }

    void BuildCards(RectTransform root)
    {
        const float w = 380f, h = 560f, gap = 28f;
        int n = entries.Count;
        float total = n * w + (n - 1) * gap;

        for (int i = 0; i < n; i++)
        {
            ChoiceEntry e = entries[i];
            float x = -total * 0.5f + w * 0.5f + i * (w + gap);

            Button button = UiKit.NewButton("Card" + i, root, new Vector2(w, h), out Image bg);
            At((RectTransform)button.transform, x, 0f, w, h);

            int index = i;
            button.onClick.AddListener(() => OnCardClicked(index));
            button.gameObject.AddComponent<CardHover>().onEnter = () => Select(index);

            Image icon = UiKit.NewImage("Icon", button.transform, ItemIcons.Get(e.icon), Color.white);
            At(icon.rectTransform, 0f, 190f, 128f, 128f);

            TextMeshProUGUI name = Label(button.transform, e.title, 30f, Color.white, 0f, 90f, w - 30f, 44f);
            name.enableAutoSizing = true;
            name.fontSizeMax = 30f;
            name.fontSizeMin = 18f;

            if (!string.IsNullOrEmpty(e.description))
                Label(button.transform, e.description, 17f, new Color(0.92f, 0.9f, 1f), 0f, 10f, w - 50f, 100f, true, TextAlignmentOptions.Top);

            if (e.effects != null)
            {
                // Con descripcion (nombre del nivel) las fichas van un poco mas abajo.
                float top = string.IsNullOrEmpty(e.description) ? 5f : -34f;
                for (int k = 0; k < e.effects.Count; k++) BuildEffect(button.transform, e.effects[k], top - k * 68f, w - 50f);
            }

            if (!string.IsNullOrEmpty(e.gain)) Label(button.transform, e.gain, 19f, Green, 0f, -85f, w - 40f, 56f, true);
            if (!string.IsNullOrEmpty(e.cost)) Label(button.transform, e.cost, 19f, Red, 0f, -150f, w - 40f, 56f, true);
            if (!string.IsNullOrEmpty(e.footer)) Label(button.transform, e.footer, 18f, CavePalette.TorchHot, 0f, e.effects != null ? -238f : -225f, w - 40f, 30f);

            Image outline = UiKit.NewImage("Selection", button.transform, UiArt.Outline(), CavePalette.TorchHot, Image.Type.Sliced);
            UiKit.Stretch(outline.rectTransform, -4f);
            outline.pixelsPerUnitMultiplier = 0.6f;

            cards.Add(new Card { rect = (RectTransform)button.transform, background = bg, outline = outline });
        }
    }

    void BuildEffect(Transform card, ChoiceEffect effect, float y, float width)
    {
        Color back = effect.sign > 0 ? new Color(0.09f, 0.27f, 0.19f) : effect.sign < 0 ? new Color(0.33f, 0.1f, 0.12f) : new Color(0.14f, 0.13f, 0.26f);
        Color ink = effect.sign > 0 ? Green : effect.sign < 0 ? Red : Color.white;

        Image plate = UiKit.NewImage("Effect", card, UiArt.Solid(), back);
        plate.raycastTarget = false;
        At(plate.rectTransform, 0f, y, width, 60f);

        Image icon = UiKit.NewImage("EffectIcon", plate.transform, effect.Sprite, Color.white);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        At(icon.rectTransform, -width * 0.5f + 40f, 0f, 48f, 48f);

        Label(plate.transform, effect.text, 34f, ink, 30f, 0f, width - 100f, 44f).font = UiKit.NumberFont;
    }

    void Select(int index)
    {
        selected = Mathf.Clamp(index, 0, cards.Count - 1);

        for (int i = 0; i < cards.Count; i++)
        {
            bool on = i == selected;
            cards[i].outline.enabled = on;
            cards[i].background.color = on ? new Color(1f, 0.9f, 0.62f) : Color.white;
            cards[i].rect.localScale = Vector3.one * (on ? 1.03f : 1f);
        }
    }

    // Un clic selecciona; un segundo clic sobre la carta ya seleccionada la elige.
    void OnCardClicked(int index)
    {
        if (Time.unscaledTime - openedAt < 0.25f) return;

        if (selected == index) Finish(index);
        else Select(index);
    }

    void Update()
    {
        if (!IsOpen) return;

        group.alpha = Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.2f);

        // Se ignora la tecla con la que se abrio.
        if (Time.unscaledTime - openedAt < 0.25f) return;

        Keyboard k = Keyboard.current;
        if (k == null) return;

        if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Select(selected - 1);
        if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Select(selected + 1);
        if (k.digit1Key.wasPressedThisFrame && cards.Count > 0) Select(0);
        if (k.digit2Key.wasPressedThisFrame && cards.Count > 1) Select(1);
        if (k.digit3Key.wasPressedThisFrame && cards.Count > 2) Select(2);
        if (k.digit4Key.wasPressedThisFrame && cards.Count > 3) Select(3);

        if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) Finish(selected);
        else if (allowCancel && k.escapeKey.wasPressedThisFrame) Finish(-1);
    }

    void Finish(int index)
    {
        finished = true;
        IsOpen = false;
        Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;

        Action<int> callback = onChosen;
        Destroy(canvasObject);
        if (callback != null) callback(index);
    }

    void OnDestroy()
    {
        // Si la escena se descarga con la pantalla abierta, no se deja el juego pausado.
        if (!finished && IsOpen)
        {
            IsOpen = false;
            Time.timeScale = 1f;
        }
    }
}
