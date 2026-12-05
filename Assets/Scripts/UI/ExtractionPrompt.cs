using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Cuadro de confirmacion al entrar en la zona de extraccion. Antes, pisarla terminaba la partida al instante
// y sin avisar; ahora explica que va a pasar y deja seguir explorando.
public class ExtractionPrompt : MonoBehaviour
{
    public static ExtractionPrompt Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.open;

    GameObject panel;
    CanvasGroup group;
    ExtractionZone zone;
    UIManager ui;
    bool open;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        if (Minimap.Instance == null) return;

        Canvas canvas = Minimap.Instance.GetComponentInParent<Canvas>().rootCanvas;
        Build((RectTransform)canvas.transform);
    }

    void Build(RectTransform canvasRoot)
    {
        Image background = UiKit.NewImage("ExtractionPrompt", canvasRoot, UiArt.Panel(), Color.white, Image.Type.Sliced);
        background.raycastTarget = true;
        UiKit.Place(background.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(760f, 340f));
        background.rectTransform.pivot = new Vector2(0.5f, 0.5f);

        panel = background.gameObject;
        group = panel.AddComponent<CanvasGroup>();

        Transform t = panel.transform;

        TextMeshProUGUI title = UiKit.NewText("Title", t, "¿ENTREGAR EL MAPA?", 30f, CavePalette.Torch);
        Center(title.rectTransform, 125f, 700f, 44f);

        TextMeshProUGUI body = UiKit.NewText("Body", t,
            "SE COMPARARÁ TU DIBUJO CON LA CUEVA REAL Y TERMINARÁ LA EXPEDICIÓN. NO HAY VUELTA ATRÁS.",
            19f, Color.white);
        body.textWrappingMode = TextWrappingModes.Normal;
        Center(body.rectTransform, 60f, 680f, 80f);

        TextMeshProUGUI hint = UiKit.NewText("Hint", t, "¿DUDAS? ABRE EL MAPA CON [M] Y REVÍSALO ANTES.", 15f, new Color(0.62f, 0.6f, 0.76f));
        Center(hint.rectTransform, -5f, 680f, 28f);

        Button deliver = UiKit.NewButton("Deliver", t, new Vector2(320f, 70f), out Image deliverBg);
        deliverBg.color = new Color(1f, 0.82f, 0.4f);
        Place(deliver.transform, new Vector2(-180f, -95f));
        Caption(deliver.transform, "ENTREGAR", "[ENTER]");
        deliver.onClick.AddListener(Deliver);

        Button keep = UiKit.NewButton("Keep", t, new Vector2(320f, 70f), out Image keepBg);
        Place(keep.transform, new Vector2(180f, -95f));
        Caption(keep.transform, "SEGUIR EXPLORANDO", "[ESC]");
        keep.onClick.AddListener(Keep);

        panel.SetActive(false);
    }

    static void Center(RectTransform rect, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    static void Place(Transform t, Vector2 position)
    {
        RectTransform rect = (RectTransform)t;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
    }

    static void Caption(Transform button, string text, string key)
    {
        TextMeshProUGUI label = UiKit.NewText("Text", button, text, 20f, Color.white);
        Center(label.rectTransform, 10f, 300f, 30f);

        TextMeshProUGUI hint = UiKit.NewText("Key", button, key, 14f, new Color(0.9f, 0.88f, 0.8f));
        Center(hint.rectTransform, -16f, 300f, 20f);
    }

    public void Open(ExtractionZone target)
    {
        if (open) return;

        if (panel == null)
        {
            target.Confirm();
            return;
        }

        zone = target;
        open = true;
        panel.SetActive(true);

        ui = FindFirstObjectByType<UIManager>();
        if (ui != null) ui.SetGameplayInput(false);
    }

    void Close(bool restoreInput)
    {
        open = false;
        if (panel != null) panel.SetActive(false);

        if (restoreInput && ui != null && !ui.IsMapOpen) ui.SetGameplayInput(true);
    }

    void Deliver()
    {
        ExtractionZone z = zone;
        Close(false);
        if (z != null) z.Confirm();
    }

    void Keep()
    {
        if (zone != null) zone.Decline();
        Close(true);
    }

    void Update()
    {
        if (!open) return;

        // Si murio mientras decidia, el panel de fallo toma el control.
        if (Time.timeScale == 0f)
        {
            Close(false);
            return;
        }

        // Con el mapa abierto el cuadro se oculta (el mapa ocupa casi toda la pantalla) y vuelve al cerrarlo.
        bool mapOpen = ui != null && ui.IsMapOpen;
        group.alpha = mapOpen ? 0f : 1f;
        group.blocksRaycasts = !mapOpen;
        if (mapOpen) return;

        Keyboard k = Keyboard.current;
        if (k == null) return;

        if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) Deliver();
        else if (k.escapeKey.wasPressedThisFrame) Keep();
    }
}
