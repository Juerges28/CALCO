using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Cartel de resultados: pergamino con marco de madera, porcentaje de precision que sube hasta su valor,
// estrellas, nota con sello, desglose de celdas, el mapa dibujado vs. la cueva real y un consejo.
// Tambien sirve como cartel de fallo cuando el jugador muere. Anima con tiempo sin escalar (el juego esta congelado).
public class ResultsPoster : MonoBehaviour
{
    static readonly Color Ink = new Color(0.16f, 0.11f, 0.1f);
    static readonly Color InkSoft = new Color(0.36f, 0.27f, 0.22f);
    static readonly Color Paper = new Color(0.86f, 0.77f, 0.57f);

    struct Tier
    {
        public string letter;
        public string title;
        public int stars;
        public Color color;
    }

    RectTransform host;
    RectTransform poster;
    CanvasGroup group;
    bool built;

    TextMeshProUGUI ribbonText;
    GameObject resultsBlock;
    GameObject failureBlock;
    TextMeshProUGUI percent;
    TextMeshProUGUI rank;
    TextMeshProUGUI tip;
    TextMeshProUGUI payoutText;
    TextMeshProUGUI levelText;
    TextMeshProUGUI sealLetter;
    Image seal;
    readonly Image[] stars = new Image[5];
    readonly TextMeshProUGUI[] statValues = new TextMeshProUGUI[4];
    TextMeshProUGUI failureTitle;
    TextMeshProUGUI failureBody;
    RectTransform mapHolder;
    MapView mapView;

    // El cartel esta diseñado a 1500 x 900 (mas la cinta que sobresale arriba). Se reduce para caber siempre en el
    // Canvas real, sea cual sea la resolucion o el modo de escala del Canvas.
    const float DesignWidth = 1520f;
    const float DesignHeight = 1010f;
    const float ScreenMargin = 0.94f;

    bool active;
    bool showingResults;
    float shownAt;
    float score;
    int[] counts = new int[4];
    Tier tier;

    public void Build(RectTransform root)
    {
        if (built) return;
        built = true;
        host = root;

        // El objeto Results de la escena viene con escala (10, 10, 10) de un diseno anterior: sin reiniciarla, todo lo
        // que cuelga de el (este cartel) se veia diez veces mas grande y solo se apreciaba el pergamino.
        host.localScale = Vector3.one;

        // Los objetos antiguos de la escena (puntaje, cuadricula, boton) quedan reemplazados por el cartel.
        foreach (Transform child in host)
        {
            child.gameObject.SetActive(false);
        }

        Image background = host.GetComponent<Image>();
        if (background != null)
        {
            background.color = new Color(0.02f, 0.015f, 0.04f, 0.9f);
            background.raycastTarget = true;
        }

        Image board = UiKit.NewImage("Poster", host, UiArt.Solid(), Paper);
        poster = board.rectTransform;
        Center(poster, 0f, 0f, 1500f, 900f);
        group = poster.gameObject.AddComponent<CanvasGroup>();

        // Pergamino: un tono mas oscuro hacia los bordes y el marco de madera encima.
        Image shade = UiKit.NewImage("PaperShade", poster, UiArt.Solid(), new Color(0.45f, 0.3f, 0.15f, 0.22f));
        UiKit.Stretch(shade.rectTransform, 0f);
        Image inner = UiKit.NewImage("PaperInner", poster, UiArt.Solid(), Paper);
        UiKit.Stretch(inner.rectTransform, 22f);

        Image frame = UiKit.NewImage("Frame", poster, UiArt.Frame(), Color.white, Image.Type.Sliced);
        UiKit.Stretch(frame.rectTransform, -4f);

        BuildRibbon();
        BuildResultsBlock();
        BuildFailureBlock();
        BuildButton();
    }

    static void Center(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(x, y);
        r.sizeDelta = new Vector2(w, h);
    }

    TextMeshProUGUI Text(Transform parent, string text, float size, Color color, float x, float y, float w, float h,
        TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        TextMeshProUGUI t = UiKit.NewText("Text", parent, text, size, color, align);
        Center(t.rectTransform, x, y, w, h);
        return t;
    }

    void BuildRibbon()
    {
        Image ribbon = UiKit.NewImage("Ribbon", poster, UiArt.Panel(), Color.white, Image.Type.Sliced);
        Center(ribbon.rectTransform, 0f, 450f, 820f, 100f);

        ribbonText = Text(ribbon.transform, "EXPEDICIÓN COMPLETADA", 38f, CavePalette.Torch, 0f, 0f, 780f, 60f);
    }

    void BuildResultsBlock()
    {
        resultsBlock = UiKit.NewRect("Results", poster).gameObject;
        RectTransform rb = (RectTransform)resultsBlock.transform;
        Center(rb, 0f, 0f, 1500f, 900f);
        Transform t = rb;

        // --- Izquierda: precision, estrellas, nota y desglose ---
        Text(t, "PRECISIÓN DEL MAPA", 28f, InkSoft, -380f, 322f, 700f, 40f);

        percent = Text(t, "0.0%", 120f, Ink, -380f, 215f, 720f, 150f);

        for (int i = 0; i < stars.Length; i++)
        {
            stars[i] = UiKit.NewImage("Star" + i, t, UiArt.Star(), Color.white);
            Center(stars[i].rectTransform, -380f + (i - 2) * 78f, 96f, 70f, 60f);
        }

        rank = Text(t, "", 36f, Ink, -380f, 30f, 720f, 50f);

        string[] labels = { "ACIERTOS", "OMITIDOS", "ERRORES", "CERCANOS" };
        string[] details =
        {
            "SUELO QUE PINTASTE BIEN",
            "SUELO REAL SIN PINTAR",
            "PINTASTE SUELO EN PARED",
            "A UNA CELDA DEL SUELO REAL"
        };

        for (int i = 0; i < 4; i++)
        {
            float y = -42f - i * 62f;

            Image border = UiKit.NewImage("SwatchBorder", t, UiArt.Solid(), Ink);
            Center(border.rectTransform, -655f, y, 40f, 40f);
            Image swatch = UiKit.NewImage("Swatch", t, UiArt.Solid(), StatColor(i));
            Center(swatch.rectTransform, -655f, y, 34f, 34f);

            Text(t, labels[i], 24f, Ink, -475f, y + 10f, 300f, 30f, TextAlignmentOptions.Left);
            Text(t, details[i], 14f, InkSoft, -460f, y - 16f, 330f, 20f, TextAlignmentOptions.Left);
            statValues[i] = Text(t, "0", 32f, Ink, -190f, y, 180f, 44f, TextAlignmentOptions.Right);
        }

        payoutText = Text(t, "", 26f, new Color(0.5f, 0.32f, 0.04f), -380f, -276f, 720f, 64f);
        payoutText.textWrappingMode = TextWrappingModes.Normal;

        tip = Text(t, "", 18f, Ink, -472f, -362f, 490f, 78f);
        tip.textWrappingMode = TextWrappingModes.Normal;

        // Sello de la nota, ladeado como estampado a mano.
        seal = UiKit.NewImage("Seal", t, UiArt.Seal(), Color.white);
        Center(seal.rectTransform, -655f, 345f, 130f, 130f);
        seal.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 12f);
        sealLetter = Text(seal.transform, "A", 66f, Ink, 0f, -2f, 130f, 100f);

        // --- Derecha: el mapa comparado ---
        Text(t, "TU MAPA VS LA CUEVA REAL", 24f, InkSoft, 400f, 322f, 640f, 36f);

        Image mapBorder = UiKit.NewImage("MapBorder", t, UiArt.Solid(), Ink);
        Center(mapBorder.rectTransform, 400f, 30f, 560f, 560f);
        mapHolder = UiKit.NewRect("MapHolder", t);
        Center(mapHolder, 400f, 30f, 540f, 540f);

        string[] legend = { "ACIERTO", "OMITIDO", "ERROR", "CERCANO" };
        for (int i = 0; i < 4; i++)
        {
            float x = 400f - 250f + i * 142f;

            Image b = UiKit.NewImage("LegendBorder", t, UiArt.Solid(), Ink);
            Center(b.rectTransform, x, -283f, 26f, 26f);
            Image s = UiKit.NewImage("LegendSwatch", t, UiArt.Solid(), StatColor(i));
            Center(s.rectTransform, x, -283f, 20f, 20f);
            Text(t, legend[i], 15f, Ink, x + 74f, -283f, 110f, 24f, TextAlignmentOptions.Left);
        }
    }

    void BuildFailureBlock()
    {
        failureBlock = UiKit.NewRect("Failure", poster).gameObject;
        RectTransform fb = (RectTransform)failureBlock.transform;
        Center(fb, 0f, 0f, 1500f, 900f);

        failureTitle = Text(fb, "TE ATRAPARON", 64f, new Color(0.6f, 0.15f, 0.12f), 0f, 130f, 1300f, 100f);
        failureTitle.textWrappingMode = TextWrappingModes.Normal;

        failureBody = Text(fb, "EL MAPA SE PERDIÓ JUNTO CON TU EXPEDICIÓN.", 28f, Ink, 0f, 10f, 1200f, 80f);
        failureBody.textWrappingMode = TextWrappingModes.Normal;

        Text(fb, "TIKA VUELVE A ENSAMBLARSE EN EL CAMPAMENTO. LA CUEVA YA ES OTRA.", 20f, InkSoft, 0f, -90f, 1200f, 40f);
    }

    void BuildButton()
    {
        Button button = UiKit.NewButton("Continue", poster, new Vector2(420f, 84f), out Image background);
        background.color = new Color(1f, 0.82f, 0.4f);
        Center((RectTransform)button.transform, 0f, -385f, 420f, 84f);
        button.onClick.AddListener(Continue);

        TextMeshProUGUI label = UiKit.NewText("Text", button.transform, "CONTINUAR", 30f, Color.white);
        Center(label.rectTransform, 0f, 8f, 400f, 40f);

        TextMeshProUGUI key = UiKit.NewText("Key", button.transform, "[ENTER]", 15f, new Color(0.95f, 0.9f, 0.8f));
        Center(key.rectTransform, 0f, -20f, 400f, 22f);
    }

    static Color StatColor(int index)
    {
        ResultsPanel p = ResultsPanel.Instance;
        switch (index)
        {
            case 0: return p.correctColor;
            case 1: return p.missedColor;
            case 2: return p.wrongColor;
            default: return p.toleratedColor;
        }
    }

    void Continue()
    {
        if (ResultsPanel.Instance != null) ResultsPanel.Instance.Continue();
    }

    // --- Mostrar ---------------------------------------------------------------------------------

    public void ShowResults(MapEvaluator.CellResult[,] result, MapEvaluator.Summary summary, int payout, string levelNote = null, string detail = null)
    {
        showingResults = true;
        score = summary.score;
        counts = new[] { summary.correct, summary.missed, summary.wrong, summary.tolerated };
        tier = TierFor(score);

        int width = result.GetLength(0);
        int height = result.GetLength(1);

        if (mapView == null) mapView = new MapView(mapHolder, width, height, "ResultMap");
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                mapView.Set(x, y, ResultsPanel.Instance.GetColor(result[x, y]));
            }
        }
        mapView.Flush();

        ribbonText.text = "EXPEDICIÓN COMPLETADA";
        resultsBlock.SetActive(true);
        failureBlock.SetActive(false);

        rank.text = tier.title;
        rank.color = tier.color;
        percent.color = tier.color;
        sealLetter.text = tier.letter;
        seal.color = tier.color;
        tip.text = TipFor(summary);
        payoutText.text = !string.IsNullOrEmpty(detail) ? detail : payout > 0 ? "CARTUCHO " + payout + " PINES" : "ESTE CARTUCHO NO TIENE VALOR";
        payoutText.enableAutoSizing = true;
        payoutText.fontSizeMax = 18f;
        payoutText.fontSizeMin = 11f;
        payoutText.rectTransform.sizeDelta = new Vector2(720f, 68f);
        payoutText.rectTransform.anchoredPosition = new Vector2(-380f, -292f);
        if (RunState.Contract != null) payoutText.text += "\nCONTRATO: " + RunState.Contract.name + "  (" + RunState.Contract.gain + ")";
        if (RunState.Perks.Count > 0) payoutText.text += (RunState.Contract != null ? "  " : "\n") + RunState.Perks.Count + " MUTACIÓN(ES) USADA(S)";
        // La meta del nivel va aparte, en la columna del mapa, bajo la leyenda.
        if (levelText == null)
        {
            levelText = Text(resultsBlock.transform, "", 19f, new Color(0.55f, 0.16f, 0.1f), 480f, -338f, 470f, 56f);
            levelText.textWrappingMode = TextWrappingModes.Normal;
        }

        levelText.text = levelNote ?? "";

        Begin();
    }

    public void ShowFailure(string cause, int lostMaps = 0, int lostPayout = 0)
    {
        showingResults = false;

        ribbonText.text = "EXPEDICIÓN FALLIDA";
        resultsBlock.SetActive(false);
        failureBlock.SetActive(true);

        failureTitle.text = string.IsNullOrEmpty(cause) ? "FALLASTE" : cause.ToUpperInvariant();
        failureBody.text = lostMaps > 0
            ? "SE PERDIERON " + lostMaps + (lostMaps == 1 ? " CARTUCHO" : " CARTUCHOS") + " SIN VENDER (" + lostPayout + " PINES) Y TODO EL BOTÍN."
            : "EL CARTUCHO Y EL BOTÍN SE QUEDARON ABAJO.";

        Begin();
    }

    float FitScale()
    {
        Rect canvas = host.rect;
        if (canvas.width <= 1f || canvas.height <= 1f) return 1f;

        return Mathf.Min(1f, canvas.width * ScreenMargin / DesignWidth, canvas.height * ScreenMargin / DesignHeight);
    }

    void Begin()
    {
        active = true;
        shownAt = Time.unscaledTime;
        group.alpha = 0f;

        percent.text = "0.0%";
        foreach (TextMeshProUGUI v in statValues) v.text = "0";

        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].color = new Color(0.4f, 0.33f, 0.27f, 0.6f);
            stars[i].rectTransform.localScale = Vector3.one;
        }

        rank.alpha = 0f;
        tip.alpha = 0f;
        payoutText.alpha = 0f;
        seal.color = new Color(tier.color.r, tier.color.g, tier.color.b, 0f);
        sealLetter.alpha = 0f;
    }

    static Tier TierFor(float score)
    {
        if (score >= 90f) return new Tier { letter = "S", title = "CARTÓGRAFO MAESTRO", stars = 5, color = new Color(0.82f, 0.55f, 0.05f) };
        if (score >= 75f) return new Tier { letter = "A", title = "EXPLORADOR EXPERTO", stars = 4, color = new Color(0.18f, 0.55f, 0.25f) };
        if (score >= 55f) return new Tier { letter = "B", title = "BUEN CARTÓGRAFO", stars = 3, color = new Color(0.12f, 0.45f, 0.58f) };
        if (score >= 30f) return new Tier { letter = "C", title = "MAPA APROXIMADO", stars = 2, color = new Color(0.8f, 0.45f, 0.12f) };
        if (score > 0f) return new Tier { letter = "D", title = "GARABATOS DE APRENDIZ", stars = 1, color = new Color(0.6f, 0.22f, 0.18f) };
        return new Tier { letter = "E", title = "MAPA EN BLANCO", stars = 0, color = new Color(0.45f, 0.4f, 0.38f) };
    }

    // El consejo sale de donde mas se perdio precision.
    static string TipFor(MapEvaluator.Summary s)
    {
        if (s.score >= 90f) return "¡IMPECABLE! TU MAPA ES CASI IDÉNTICO A LA CUEVA.";
        if (s.realFloor == 0) return "NO SE ENCONTRÓ SUELO QUE EVALUAR.";
        if (s.missed > s.wrong + s.tolerated) return "TE FALTÓ PINTAR PASILLOS QUE SÍ RECORRISTE. LO QUE NO PINTAS CUENTA COMO PARED.";
        if (s.wrong + s.tolerated > s.missed) return "PINTASTE SUELO DONDE HABÍA PARED. USA EL BORRADOR Y AJUSTA LOS BORDES.";
        return "BUEN TRABAJO. SIGUE AFINANDO LOS BORDES DE LOS PASILLOS.";
    }

    // --- Animacion -------------------------------------------------------------------------------

    static float EaseOut(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - (1f - t) * (1f - t) * (1f - t);
    }

    static float Pop(float t)
    {
        // Rebote: 0 -> 1.25 -> 1
        t = Mathf.Clamp01(t);
        return t < 0.6f ? Mathf.Lerp(0f, 1.25f, t / 0.6f) : Mathf.Lerp(1.25f, 1f, (t - 0.6f) / 0.4f);
    }

    void Update()
    {
        if (!active) return;

        float t = Time.unscaledTime - shownAt;

        // Entrada del cartel: baja y se aclara.
        float enter = EaseOut(t / 0.45f);
        group.alpha = enter;
        poster.anchoredPosition = new Vector2(0f, (1f - enter) * 90f);
        poster.localScale = Vector3.one * (Mathf.Lerp(0.9f, 1f, enter) * FitScale());

        Keyboard k = Keyboard.current;
        if (t > 0.5f && k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) Continue();

        if (!showingResults) return;

        // El porcentaje y el desglose suben juntos.
        float count = EaseOut((t - 0.5f) / 1.5f);
        percent.text = (score * count).ToString("F1") + "%";
        for (int i = 0; i < statValues.Length; i++)
        {
            statValues[i].text = Mathf.RoundToInt(counts[i] * count).ToString();
        }

        // Estrellas ganadas, una a una.
        for (int i = 0; i < tier.stars; i++)
        {
            float st = (t - (2.1f + i * 0.25f)) / 0.3f;
            if (st < 0f) continue;

            stars[i].color = new Color(1f, 0.78f, 0.15f, 1f);
            stars[i].rectTransform.localScale = Vector3.one * Pop(st);
        }

        // Nota y sello al final, con el sello cayendo como un estampado.
        float finish = t - (2.2f + tier.stars * 0.25f);
        if (finish >= 0f)
        {
            float a = Mathf.Clamp01(finish / 0.4f);
            rank.alpha = a;
            tip.alpha = a;
            payoutText.alpha = a;
            sealLetter.alpha = a;
            seal.color = new Color(tier.color.r, tier.color.g, tier.color.b, a);
            seal.rectTransform.localScale = Vector3.one * Mathf.Lerp(2f, 1f, EaseOut(finish / 0.25f));
        }
    }
}
