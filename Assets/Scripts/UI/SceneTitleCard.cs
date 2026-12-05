using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Titulo de escena al entrar a una cueva (igual que el de Aurea en la ciudad): la pantalla sale de negro, aparecen
// el nombre, una linea dorada y el subtitulo, y las barras de cine se retiran. No bloquea el juego.
public class SceneTitleCard : MonoBehaviour
{
    // Cuentan las expediciones de esta sesion; sale en el subtitulo.
    static int expeditions;

    static readonly string[] CaveNames =
    {
        "PROFUNDIDADES",
        "LA GARGANTA DEL ECO",
        "EL LABERINTO OLVIDADO",
        "LAS GALERÍAS SIN LUZ",
        "EL CORAZÓN DE PIEDRA",
        "LA SIMA SILENCIOSA"
    };

    public string title = "PROFUNDIDADES";
    public string subtitle = "";
    public Color accent = new Color(1f, 0.71f, 0.33f);

    public float blackFade = 1.2f;
    public float titleDelay = 0.8f;
    public float titleFadeIn = 1.0f;
    public float hold = 2.6f;
    public float titleFadeOut = 1.2f;
    public float barHeight = 150f;

    CanvasGroup titleGroup;
    RectTransform barTop;
    RectTransform barBottom;
    Image blackOverlay;
    GameObject canvasObject;
    float startTime;
    float barsOutStart;
    float totalDuration;

    // Crea el titulo de una cueva con un nombre al azar y el numero de expedicion.
    public static void ShowCave(Transform parent)
    {
        int expedition = GameState.StartExpedition();

        GameObject go = new GameObject("Cave Title Card");
        go.transform.SetParent(parent, false);

        SceneTitleCard card = go.AddComponent<SceneTitleCard>();
        BiomeDef biome = RunState.CurrentBiome;
        LevelDef level = Levels.Current;
        card.title = level.name;
        card.accent = biome.accent;
        card.subtitle = "PROFUNDIDAD " + level.number + "  -  EXPEDICIÓN " + expedition + "  -  " + biome.tagline;
        if (RunState.Contract != null) card.subtitle += "\nCONTRATO: " + RunState.Contract.name;
    }

    void Start()
    {
        startTime = Time.unscaledTime;
        barsOutStart = titleDelay + titleFadeIn + hold * 0.6f;
        totalDuration = titleDelay + titleFadeIn + hold + titleFadeOut;
        Build();
    }

    void Build()
    {
        canvasObject = new GameObject("Title Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = (RectTransform)canvasObject.transform;

        // Titulo.
        RectTransform holder = UiKit.NewRect("Title", root);
        holder.anchorMin = new Vector2(0.5f, 0.5f);
        holder.anchorMax = new Vector2(0.5f, 0.5f);
        holder.pivot = new Vector2(0.5f, 0.5f);
        holder.anchoredPosition = new Vector2(0f, 120f);
        holder.sizeDelta = new Vector2(1600f, 300f);
        titleGroup = holder.gameObject.AddComponent<CanvasGroup>();
        titleGroup.alpha = 0f;

        // El nombre se reduce solo si es largo, para no salirse de la pantalla.
        TextMeshProUGUI name = UiKit.NewText("Name", holder, title, 130f, accent);
        name.enableAutoSizing = true;
        name.fontSizeMax = 130f;
        name.fontSizeMin = 48f;
        UiKit.Place(name.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1600f, 190f));
        name.rectTransform.pivot = new Vector2(0.5f, 1f);

        Image line = UiKit.NewImage("Line", holder, UiArt.Solid(), new Color(accent.r, accent.g, accent.b, 0.8f));
        UiKit.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(760f, 3f));
        line.rectTransform.pivot = new Vector2(0.5f, 1f);

        TextMeshProUGUI sub = UiKit.NewText("Subtitle", holder, subtitle, 30f, new Color(0.9f, 0.88f, 1f));
        sub.enableAutoSizing = true;
        sub.fontSizeMax = 30f;
        sub.fontSizeMin = 16f;
        UiKit.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -218f), new Vector2(1600f, 44f));
        sub.rectTransform.pivot = new Vector2(0.5f, 1f);

        // Barras de cine y fundido desde negro.
        barTop = NewBar(root, "BarTop", true);
        barBottom = NewBar(root, "BarBottom", false);

        blackOverlay = UiKit.NewImage("Black", root, UiArt.Solid(), Color.black);
        UiKit.Stretch(blackOverlay.rectTransform);
    }

    RectTransform NewBar(RectTransform root, string name, bool top)
    {
        Image bar = UiKit.NewImage(name, root, UiArt.Solid(), Color.black);
        RectTransform rect = bar.rectTransform;
        float y = top ? 1f : 0f;
        rect.anchorMin = new Vector2(0f, y);
        rect.anchorMax = new Vector2(1f, y);
        rect.pivot = new Vector2(0.5f, y);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, barHeight);
        return rect;
    }

    void Update()
    {
        // Si la partida se congela (resultados o fallo), el titulo se retira.
        if (Time.timeScale == 0f)
        {
            Destroy(gameObject);
            return;
        }

        float t = Time.unscaledTime - startTime;

        blackOverlay.color = new Color(0f, 0f, 0f, Mathf.Clamp01(1f - t / blackFade));

        float fadeIn = Mathf.Clamp01((t - titleDelay) / titleFadeIn);
        float fadeOut = Mathf.Clamp01((t - (titleDelay + titleFadeIn + hold)) / titleFadeOut);
        titleGroup.alpha = fadeIn * (1f - fadeOut);

        // El titulo sube un poco mientras esta en pantalla.
        ((RectTransform)titleGroup.transform).anchoredPosition = new Vector2(0f, 120f + Mathf.Clamp01(t / totalDuration) * 30f);

        float bars = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - barsOutStart) / 1.4f));
        barTop.sizeDelta = new Vector2(0f, barHeight * bars);
        barBottom.sizeDelta = new Vector2(0f, barHeight * bars);

        if (t >= totalDuration + 0.2f) Destroy(gameObject);
    }
}
