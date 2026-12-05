using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Controla el fin de la expedicion: al extraer muestra el cartel con la precision del mapa (ResultsPoster) y al morir
// el cartel de fallo. Congela el juego mientras tanto.
public class ResultsPanel : MonoBehaviour
{
    public static ResultsPanel Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnEnable()
    {
        PlayerHealth.Died += ShowFailure;
    }

    void OnDisable()
    {
        PlayerHealth.Died -= ShowFailure;
    }

    public GameObject panel;

    // Los objetos antiguos de la escena (puntaje, cuadricula, panel de fallo) se conservan por compatibilidad,
    // pero el cartel los reemplaza. El panel de fallo nunca estuvo asignado en la escena.
    public GameObject failurePanel;
    public TMP_Text failureText;
    public RectTransform grid;
    public GameObject cellImg;
    public TMP_Text scoreText;

    public Color correctColor = Color.green;
    public Color toleratedColor = new Color(0.6f, 0.9f, 0.6f);
    public Color wrongColor = Color.red;
    public Color missedColor = Color.yellow;
    public Color ignoredColor = new Color(0.15f, 0.15f, 0.15f);

    ResultsPoster poster;
    bool shown;
    bool victory;
    bool victoryShown;
    float finalScore;
    int finalLandmarks;
    int fragment;          // fragmento de la senal por mostrar (nivel recien superado)
    bool fragmentShown;

    ResultsPoster EnsurePoster()
    {
        if (poster == null)
        {
            poster = panel.GetComponent<ResultsPoster>();
            if (poster == null) poster = panel.AddComponent<ResultsPoster>();
            poster.Build((RectTransform)panel.transform);
        }

        return poster;
    }

    public void Show()
    {
        if (shown) return;
        shown = true;

        MapEvaluator.CellResult[,] result = MapEvaluator.Instance.Compare();
        MapEvaluator.Summary summary = MapEvaluator.Instance.Summarize(result);

        panel.SetActive(true);
        Canvas.ForceUpdateCanvases();
        // El cartucho queda pendiente de venta en el campamento. Vale por lo revelado (con precision), por los puntos
        // de referencia incluidos, por los minerales marcados y por la profundidad. El botin se suma aparte.
        int landmarks = Landmark.CountIncluded(result);
        int mapValue = Mathf.RoundToInt(Economy.Payout(summary) * (1f + Landmark.PayBonus * landmarks));
        bool readable = summary.score / 100f >= Economy.minQuality;
        int minerals = readable ? Economy.MineralBonus(Backpack.Minerals) : 0;
        int cartridge = mapValue + minerals;
        int plates = Backpack.Plates * Backpack.PlateValue;
        int gold = Backpack.GoldPins;
        int payout = cartridge + plates;

        GameState.AddPendingMap(payout, summary.score);
        if (gold > 0) GameState.AddMoney(gold);

        string detail = "CARTUCHO " + cartridge + " PINES" + (minerals > 0 ? "  (MINERALES +" + minerals + ")" : "");
        if (plates > 0 || gold > 0)
        {
            detail += "\n";
            if (plates > 0) detail += "PLACAS +" + plates + "   ";
            if (gold > 0) detail += "PINES DE ORO +" + gold;
        }

        // Meta del nivel: si se cumple se abre el siguiente (o se gana el juego).
        LevelDef level = Levels.Current;
        string note = "NIVEL " + level.number + " · REFERENCIAS " + landmarks + "/" + level.landmarks + "\n";
        if (Levels.Passed(level, summary.score, landmarks))
        {
            fragment = GameState.LevelPassed(level.number) ? 0 : level.number;
            bool unlocked = GameState.CompleteLevel(level.number);
            victory = level.number >= Levels.Count;
            finalScore = summary.score;
            finalLandmarks = landmarks;
            note += victory ? "¡ÚLTIMO NIVEL SUPERADO!"
                : unlocked ? "¡NIVEL " + (level.number + 1) + " DESBLOQUEADO!" : "META CUMPLIDA.";
        }
        else
        {
            note += "META: " + Levels.Goal(level);
        }

        EnsurePoster().ShowResults(result, summary, payout, note, detail);

        if (AudioManager.Instance != null) AudioManager.Instance.PlayOpenMapSound();

        FreezeGame();
    }

    void ShowFailure(string cause)
    {
        if (shown) return;
        shown = true;

        if (failurePanel != null) failurePanel.SetActive(false);

        panel.SetActive(true);
        Canvas.ForceUpdateCanvases();
        // Morir cuesta los mapas que se llevaban sin vender.
        GameState.LoseCargo(out int lostMaps, out int lostPayout);
        EnsurePoster().ShowFailure(cause, lostMaps, lostPayout);

        FreezeGame();
    }

    void FreezeGame()
    {
        Time.timeScale = 0f;

        UIManager uiManager = Object.FindFirstObjectByType<UIManager>();
        if (uiManager != null)
        {
            uiManager.SetGameplayInput(false);
            uiManager.enabled = false;
        }
    }

    // Tras la expedicion se vuelve a la ciudad (donde se venderan los mapas); sin ciudad en el build, al menu.
    public void Continue()
    {
        // Un nivel superado por primera vez revela un fragmento de la senal.
        if (fragment > 0)
        {
            if (!fragmentShown)
            {
                fragmentShown = true;
                panel.SetActive(false);
                SignalStory.ShowFragment(fragment, () => { fragment = 0; Continue(); });
            }

            return;
        }

        // Al ganar el ultimo nivel, antes de volver se muestra la pantalla final.
        if (victory)
        {
            if (!victoryShown)
            {
                victoryShown = true;
                panel.SetActive(false);
                VictoryScreen.Show(finalScore, finalLandmarks, () => { victory = false; Continue(); });
            }

            return;
        }

        Time.timeScale = 1f;

        if (Application.CanStreamedLevelBeLoaded(CityBootstrap.SceneName)) SceneManager.LoadScene(CityBootstrap.SceneName);
        else SceneManager.LoadScene(0);
    }

    public Color GetColor(MapEvaluator.CellResult cell)
    {
        switch (cell)
        {
            case MapEvaluator.CellResult.Correct:
                return correctColor;
            case MapEvaluator.CellResult.Tolerated:
                return toleratedColor;
            case MapEvaluator.CellResult.Wrong:
                return wrongColor;
            case MapEvaluator.CellResult.Missed:
                return missedColor;
            default:
                return ignoredColor;
        }
    }
}
