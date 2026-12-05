using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Rediseno del panel de dibujo de mapa, construido por codigo sobre el panel existente (UIManager.panelMap):
// marco de madera, barra de herramientas con iconos y descripcion, grosor, deshacer/rehacer, guia de uso,
// leyenda, ayuda contextual al pasar el mouse sobre un boton y un aviso para el primer trazo.
// Los controles antiguos de la escena (botones, slider, toggle) se ocultan.
public class MapEditorUI : MonoBehaviour
{
    static readonly Color Muted = new Color(0.62f, 0.6f, 0.76f);
    static readonly Color Active = new Color(1f, 0.82f, 0.4f);
    static readonly Color Idle = Color.white;

    const string DefaultHelp = "";

    // El aviso de "arrastra para dibujar" solo se muestra hasta el primer trazo de la partida.
    static bool firstStrokeDone;

    UIManager ui;
    EditorMap editor;
    CanvasGroup fade;
    bool built;
    bool wasOpen;
    float openedAt;

    Image brushButton;
    Image eraserButton;
    Image bucketButton;
    Button undoButton;
    Button redoButton;
    float helpUntil;
    TextMeshProUGUI sizeLabel;
    TextMeshProUGUI coordLabel;
    TextMeshProUGUI helpLabel;
    RectTransform cursor;
    Image cursorImage;
    GameObject firstStrokeHint;
    Image firstStrokeBackground;
    TextMeshProUGUI firstStrokeText;

    void Update()
    {
        if (ui == null) ui = FindFirstObjectByType<UIManager>();
        if (ui == null || ui.panelMap == null) return;

        GameObject panel = ui.panelMap;

        if (!built)
        {
            if (!panel.activeInHierarchy || EditorMap.Instance == null || !EditorMap.Instance.Ready) return;
            Build(panel);
        }

        if (!panel.activeInHierarchy)
        {
            wasOpen = false;
            return;
        }

        if (!wasOpen)
        {
            wasOpen = true;
            openedAt = Time.unscaledTime;
            helpLabel.text = DefaultHelp;
        }

        fade.alpha = Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.15f);

        HandleHotkeys();
        UpdateCursor();
        UpdateFirstStrokeHint();
        RefreshState();
    }

    // --- Construccion ----------------------------------------------------------------------------

    void Build(GameObject panel)
    {
        built = true;
        editor = EditorMap.Instance;
        RectTransform root = (RectTransform)panel.transform;

        foreach (Selectable legacy in root.GetComponentsInChildren<Selectable>(true))
        {
            legacy.gameObject.SetActive(false);
        }

        Image background = root.GetComponent<Image>();
        if (background != null) background.color = new Color(0.02f, 0.015f, 0.04f, 0.92f);

        fade = root.GetComponent<CanvasGroup>();
        if (fade == null) fade = root.gameObject.AddComponent<CanvasGroup>();

        BuildFrame(root);
        BuildToolbar(root);
        BuildGuide(root);
        BuildCursor();
        BuildFirstStrokeHint();

        editor.ToolChanged += RefreshState;
        editor.HistoryChanged += RefreshState;
        RefreshState();
    }

    void OnDestroy()
    {
        if (editor == null) return;

        editor.ToolChanged -= RefreshState;
        editor.HistoryChanged -= RefreshState;
    }

    void BuildFrame(RectTransform root)
    {
        RectTransform map = editor.mapImage;

        Image frame = UiKit.NewImage("MapFrame", root, UiArt.Frame(), Color.white, Image.Type.Sliced);
        RectTransform rect = frame.rectTransform;
        rect.anchorMin = map.anchorMin;
        rect.anchorMax = map.anchorMax;
        rect.pivot = map.pivot;
        rect.anchoredPosition = map.anchoredPosition;
        rect.sizeDelta = map.sizeDelta + Vector2.one * 48f;
        rect.SetSiblingIndex(0);
    }

    RectTransform BuildPanel(RectTransform root, string name, float x, Vector2 size)
    {
        Image panel = UiKit.NewImage(name, root, UiArt.Panel(), Color.white, Image.Type.Sliced);
        UiKit.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 0f), size);
        panel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        return panel.rectTransform;
    }

    // Todo se coloca desde el borde superior del panel: y = distancia hacia abajo.
    static void PlaceTop(RectTransform rect, float x, float y, float width, float height)
    {
        UiKit.Place(rect, new Vector2(0.5f, 1f), new Vector2(x, -y), new Vector2(width, height));
    }

    void Separator(RectTransform parent, float y)
    {
        Image line = UiKit.NewImage("Separator", parent, UiArt.Solid(), new Color(0f, 0f, 0f, 0.55f));
        PlaceTop(line.rectTransform, 0f, y, 360f, 3f);
    }

    void Header(RectTransform parent, string text, float y, Color color)
    {
        TextMeshProUGUI t = UiKit.NewText("Header", parent, text, 20f, color);
        PlaceTop(t.rectTransform, 0f, y, 360f, 30f);
    }

    TextMeshProUGUI Paragraph(RectTransform parent, string text, float y, float height, float size, Color color)
    {
        TextMeshProUGUI t = UiKit.NewText("Text", parent, text, size, color, TextAlignmentOptions.TopLeft);
        t.textWrappingMode = TextWrappingModes.Normal;
        PlaceTop(t.rectTransform, 0f, y, 360f, height);
        return t;
    }

    void Help(Component target, string text)
    {
    }

    public void ShowHelp(string text)
    {
        if (helpLabel != null) helpLabel.text = string.IsNullOrEmpty(text) ? DefaultHelp : text;
    }

    void BuildToolbar(RectTransform root)
    {
        RectTransform panel = BuildPanel(root, "ToolsPanel", -735f, new Vector2(400f, 1040f));

        Header(panel, "HERRAMIENTAS", 24f, CavePalette.Torch);

        brushButton = ToolButton(panel, "PINCEL", "1", "brush", 70f, EditorMap.Tool.Brush,
            "PINTA SUELO DONDE CAMINASTE",
            "PINCEL: MANTEN EL CLIC IZQUIERDO Y ARRASTRA PARA PINTAR EL SUELO POR DONDE HAYAS CAMINADO.");
        eraserButton = ToolButton(panel, "BORRADOR", "2", "eraser", 170f, EditorMap.Tool.Eraser,
            "VUELVE A PONER PARED",
            "BORRADOR: QUITA SUELO Y LO DEJA COMO PARED. ATAJO: CLIC DERECHO CON CUALQUIER HERRAMIENTA.");
        bucketButton = ToolButton(panel, "RELLENO", "3", "bucket", 270f, EditorMap.Tool.Bucket,
            "RELLENA UNA ZONA DE UN CLIC",
            "RELLENO: UN CLIC PINTA TODA LA ZONA CONECTADA DEL MISMO TIPO. ÚTIL PARA SALAS GRANDES; CUIDADO CON LOS HUECOS ABIERTOS.");

        Separator(panel, 382f);
        Header(panel, "GROSOR DEL PINCEL", 396f, Muted);

        Button minus = SmallButton(panel, "-", -90f, 434f);
        minus.onClick.AddListener(() => editor.SetBrushRadius(editor.brushRadius - 1));
        Help(minus, "MENOS GROSOR: PINTA CON MÁS PRECISIÓN (PASILLOS ESTRECHOS).");

        sizeLabel = UiKit.NewText("Size", panel, "1", 32f, Color.white);
        PlaceTop(sizeLabel.rectTransform, 0f, 440f, 80f, 44f);

        Button plus = SmallButton(panel, "+", 90f, 434f);
        plus.onClick.AddListener(() => editor.SetBrushRadius(editor.brushRadius + 1));
        Help(plus, "MÁS GROSOR: PINTA MÁS RÁPIDO (SALAS ANCHAS). SE PUEDE CAMBIAR TAMBIÉN CON LA RUEDA DEL MOUSE.");

        Separator(panel, 538f);
        Header(panel, "HISTORIAL", 552f, Muted);

        undoButton = WideButton(panel, "DESHACER", "CTRL+Z", -95f, 588f);
        undoButton.onClick.AddListener(() => editor.Undo());
        Help(undoButton, "DESHACER: ANULA EL ÚLTIMO TRAZO. PUEDES RETROCEDER VARIOS.");

        redoButton = WideButton(panel, "REHACER", "CTRL+Y", 95f, 588f);
        redoButton.onClick.AddListener(() => editor.Redo());
        Help(redoButton, "REHACER: VUELVE A APLICAR EL TRAZO QUE ACABAS DE DESHACER.");

        Separator(panel, 668f);

        // Solo avisa cuando el relleno se escapa por un hueco del contorno.
        helpLabel = Paragraph(panel, DefaultHelp, 700f, 150f, 22f, CavePalette.TorchHot);
        helpLabel.alignment = TextAlignmentOptions.Center;
        editor.FillRejected += () =>
        {
            ShowHelp("HAY UN HUECO EN EL CONTORNO");
            helpUntil = Time.unscaledTime + 3.5f;
        };

        Separator(panel, 910f);

        Button close = UiKit.NewButton("Close", panel, new Vector2(360f, 56f), out Image closeBg);
        PlaceTop((RectTransform)close.transform, 0f, 920f, 360f, 56f);
        close.onClick.AddListener(() => ui.CloseMap());
        Help(close, "CIERRA EL MAPA Y VUELVES A LA CUEVA. EL JUEGO NO SE PAUSA MIENTRAS DIBUJAS.");

        TextMeshProUGUI closeText = UiKit.NewText("Text", close.transform, "CERRAR MAPA   [M]", 20f, Color.white);
        UiKit.Stretch(closeText.rectTransform);

        coordLabel = UiKit.NewText("Coords", panel, "", 16f, Muted);
        PlaceTop(coordLabel.rectTransform, 0f, 990f, 360f, 26f);
    }

    Image ToolButton(RectTransform parent, string text, string key, string icon, float y, EditorMap.Tool tool,
        string description, string help)
    {
        Button button = UiKit.NewButton(text, parent, new Vector2(360f, 92f), out Image background);
        PlaceTop((RectTransform)button.transform, 0f, y, 360f, 92f);
        button.onClick.AddListener(() => editor.SetTool(tool));
        Help(button, help);

        Image iconImage = UiKit.NewImage("Icon", button.transform, UiArt.Icon(icon), Color.white);
        UiKit.Place(iconImage.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(48f, 48f));

        TextMeshProUGUI label = UiKit.NewText("Text", button.transform, text + "  [" + key + "]", 22f, Color.white, TextAlignmentOptions.Left);
        UiKit.Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(92f, 0f), new Vector2(256f, 32f));

        return background;
    }

    Button SmallButton(RectTransform parent, string text, float x, float y)
    {
        Button button = UiKit.NewButton("Button" + text, parent, new Vector2(56f, 56f), out Image background);
        PlaceTop((RectTransform)button.transform, x, y, 56f, 56f);

        TextMeshProUGUI label = UiKit.NewText("Text", button.transform, text, 34f, Color.white);
        UiKit.Stretch(label.rectTransform);
        return button;
    }

    Button WideButton(RectTransform parent, string text, string key, float x, float y)
    {
        Button button = UiKit.NewButton(text, parent, new Vector2(170f, 64f), out Image background);
        PlaceTop((RectTransform)button.transform, x, y, 170f, 64f);

        TextMeshProUGUI label = UiKit.NewText("Text", button.transform, text, 18f, Color.white);
        UiKit.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(166f, 26f));

        TextMeshProUGUI hint = UiKit.NewText("Key", button.transform, key, 13f, Muted);
        UiKit.Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(166f, 18f));
        return button;
    }

    void BuildGuide(RectTransform root)
    {
        RectTransform panel = BuildPanel(root, "GuidePanel", 735f, new Vector2(400f, 1040f));

        Step(panel, ItemIcons.Get("sonar"), "SONAR", "F", 40f);
        Arrow(panel, 138f);
        Step(panel, UiArt.Icon("brush"), "TRAZAR", "CLIC", 190f);
        Arrow(panel, 288f);
        Step(panel, UiArt.ExitArrow(), "ENTREGAR", "SALIDA", 340f);

        Separator(panel, 470f);

        PlayerMap map = PlayerMap.Instance;
        LegendRow(panel, "SUELO", map.floorColor, 500f);
        LegendRow(panel, "SONAR", map.ghostColor, 560f);
        LegendRow(panel, "PARED", map.wallColor, 620f);
        LegendRow(panel, "TINTA", map.stainColor, 680f);
        LegendRow(panel, "TÚ", map.playerColor, 740f);
        LegendRow(panel, "SALIDA", map.entranceColor, 800f);

        // Punto de referencia: el mismo marco dorado que se ve en la cueva y sobre el mapa.
        Separator(panel, 872f);
        LegendRow(panel, "DIBUJA AQUÍ", Landmark.Gold, 900f);
        LegendRow(panel, "LISTO", Landmark.Done, 960f);
    }

    void Step(RectTransform parent, Sprite icon, string name, string key, float y)
    {
        Image image = UiKit.NewImage("StepIcon", parent, icon, Color.white);
        image.preserveAspect = true;
        PlaceTop(image.rectTransform, -120f, y + 8f, 72f, 72f);

        TextMeshProUGUI label = UiKit.NewText("StepName", parent, name, 26f, Color.white, TextAlignmentOptions.Left);
        PlaceTop(label.rectTransform, 55f, y + 12f, 220f, 34f);

        TextMeshProUGUI hint = UiKit.NewText("StepKey", parent, "[" + key + "]", 22f, CavePalette.Torch, TextAlignmentOptions.Left);
        PlaceTop(hint.rectTransform, 55f, y + 50f, 220f, 30f);
    }

    void Arrow(RectTransform parent, float y)
    {
        Image arrow = UiKit.NewImage("StepArrow", parent, UiArt.ExitArrow(), CavePalette.Torch);
        arrow.preserveAspect = true;
        PlaceTop(arrow.rectTransform, -120f, y + 6f, 34f, 34f);
        arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
    }

    void LegendRow(RectTransform parent, string name, Color color, float y)
    {
        Image outline = UiKit.NewImage("SwatchBorder", parent, UiArt.Solid(), CavePalette.Ink);
        PlaceTop(outline.rectTransform, -120f, y, 42f, 42f);

        Image swatch = UiKit.NewImage("Swatch", parent, UiArt.Solid(), color);
        PlaceTop(swatch.rectTransform, -120f, y + 3f, 36f, 36f);

        TextMeshProUGUI label = UiKit.NewText("Name", parent, name, 21f, Color.white, TextAlignmentOptions.Left);
        PlaceTop(label.rectTransform, 55f, y + 6f, 220f, 30f);
    }

    void BuildCursor()
    {
        cursorImage = UiKit.NewImage("BrushCursor", editor.mapImage, UiArt.Outline(), Color.white, Image.Type.Sliced);
        cursor = cursorImage.rectTransform;
        cursor.anchorMin = new Vector2(0.5f, 0.5f);
        cursor.anchorMax = new Vector2(0.5f, 0.5f);
        cursor.pivot = new Vector2(0.5f, 0.5f);
        cursor.gameObject.SetActive(false);
    }

    void BuildFirstStrokeHint()
    {
        firstStrokeBackground = UiKit.NewImage("FirstStrokeHint", editor.mapImage, UiArt.Panel(), new Color(1f, 1f, 1f, 0.92f), Image.Type.Sliced);
        firstStrokeHint = firstStrokeBackground.gameObject;

        RectTransform rect = firstStrokeBackground.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(360f, 84f);

        firstStrokeText = UiKit.NewText("Text", firstStrokeHint.transform,
            "TRAZA LOS PUNTOS AZULES", 26f, Color.white);
        firstStrokeText.textWrappingMode = TextWrappingModes.Normal;
        UiKit.Stretch(firstStrokeText.rectTransform, 14f);

        firstStrokeHint.SetActive(!firstStrokeDone);
    }

    // --- Comportamiento --------------------------------------------------------------------------

    void HandleHotkeys()
    {
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.digit1Key.wasPressedThisFrame) editor.SetTool(EditorMap.Tool.Brush);
            if (k.digit2Key.wasPressedThisFrame) editor.SetTool(EditorMap.Tool.Eraser);
            if (k.digit3Key.wasPressedThisFrame) editor.SetTool(EditorMap.Tool.Bucket);

            if (k.leftBracketKey.wasPressedThisFrame || k.numpadMinusKey.wasPressedThisFrame) editor.SetBrushRadius(editor.brushRadius - 1);
            if (k.rightBracketKey.wasPressedThisFrame || k.numpadPlusKey.wasPressedThisFrame) editor.SetBrushRadius(editor.brushRadius + 1);

            bool ctrl = k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed;
            bool shift = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;

            if (ctrl && k.zKey.wasPressedThisFrame)
            {
                if (shift) editor.Redo();
                else editor.Undo();
            }

            if (ctrl && k.yKey.wasPressedThisFrame) editor.Redo();

            if (k.escapeKey.wasPressedThisFrame) ui.CloseMap();
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && editor.TryGetCell(mouse.position.ReadValue(), out _))
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll > 0.1f) editor.SetBrushRadius(editor.brushRadius + 1);
            else if (scroll < -0.1f) editor.SetBrushRadius(editor.brushRadius - 1);
        }
    }

    void UpdateCursor()
    {
        Mouse mouse = Mouse.current;
        Vector2Int hoverCell = default;
        bool hovering = mouse != null && editor.TryGetCell(mouse.position.ReadValue(), out hoverCell);

        if (!hovering)
        {
            cursor.gameObject.SetActive(false);
            coordLabel.text = "";
            return;
        }

        EditorMap.Tool tool = editor.CurrentTool;
        int cells = tool == EditorMap.Tool.Bucket ? 1 : editor.brushRadius * 2 + 1;
        Vector2 cellSize = editor.CellSizeLocal;
        Vector2 center = editor.CellCenterLocal(hoverCell);

        cursor.gameObject.SetActive(true);
        cursor.localPosition = new Vector3(center.x, center.y, 0f);
        cursor.sizeDelta = cellSize * cells;
        cursorImage.color = tool == EditorMap.Tool.Eraser ? new Color(1f, 0.55f, 0.6f)
                          : tool == EditorMap.Tool.Bucket ? new Color(0.45f, 0.9f, 1f)
                          : CavePalette.Torch;

        coordLabel.text = "CELDA  X " + hoverCell.x.ToString("00") + "  Y " + hoverCell.y.ToString("00");
    }

    // El aviso late hasta que se hace el primer trazo; despues desaparece para siempre en esta partida.
    void UpdateFirstStrokeHint()
    {
        if (firstStrokeDone) return;

        if (editor.CanUndo)
        {
            firstStrokeDone = true;
            firstStrokeHint.SetActive(false);
            return;
        }

        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 3.5f);
        firstStrokeBackground.color = new Color(1f, 1f, 1f, 0.92f * pulse);
        firstStrokeText.color = new Color(1f, 1f, 1f, pulse);
    }

    void RefreshState()
    {
        if (!built || editor == null) return;

        EditorMap.Tool tool = editor.CurrentTool;
        brushButton.color = tool == EditorMap.Tool.Brush ? Active : Idle;
        eraserButton.color = tool == EditorMap.Tool.Eraser ? Active : Idle;
        bucketButton.color = tool == EditorMap.Tool.Bucket ? Active : Idle;

        sizeLabel.text = (editor.brushRadius * 2 + 1).ToString();
        undoButton.interactable = editor.CanUndo;
        redoButton.interactable = editor.CanRedo;

        if (helpUntil > 0f && Time.unscaledTime > helpUntil)
        {
            helpUntil = 0f;
            ShowHelp(null);
        }
    }
}

// Muestra un texto de ayuda en el panel mientras el mouse esta sobre el boton.
public class HoverHelp : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public MapEditorUI owner;
    [TextArea] public string text;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (owner != null) owner.ShowHelp(text);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (owner != null) owner.ShowHelp(null);
    }
}
