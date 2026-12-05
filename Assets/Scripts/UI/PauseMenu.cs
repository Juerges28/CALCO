using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu de pausa (Esc) en la cueva y en la ciudad: continuar, controles, volumen, pantalla completa,
// volver a Aurea, menu principal y salir. Se crea solo en esas escenas.
public class PauseMenu : MonoBehaviour
{
    static bool open;
    static int closedFrame = -1;

    // Tambien es true en el fotograma en que se cierra: la tecla que la cerro no debe activar otra cosa.
    public static bool IsOpen { get { return open || closedFrame == Time.frameCount; } }

    class Entry
    {
        public Button button;
        public Image background;
        public TextMeshProUGUI label;
        public System.Func<string> text;
        public System.Action<int> run;   // 0 = elegir, -1 / +1 = flechas laterales
        public bool confirm;
    }

    readonly List<Entry> entries = new List<Entry>();
    GameObject canvasObject;
    GameObject controlsPanel;
    UIManager ui;
    PlayerMovement cityMovement;
    bool movementWasEnabled;
    bool blockedBefore = true;
    bool inCave;
    int selected;
    int confirming = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        open = false;
        bool cave = Object.FindFirstObjectByType<WorldRenderer>() != null;
        if (!cave && scene.name != CityBootstrap.SceneName) return;

        new GameObject("PauseMenu").AddComponent<PauseMenu>().inCave = cave;
    }

    void OnDestroy()
    {
        if (!open) return;
        open = false;
        Time.timeScale = 1f;
    }

    // Con otra ventana abierta, Esc es de esa ventana.
    bool Blocked()
    {
        if (ui == null && inCave) ui = FindFirstObjectByType<UIManager>();

        return SignalStory.IsOpen || ChoicePanel.IsOpen || ShopPanel.IsOpen || CityHud.VistaOpen || ExtractionPrompt.IsOpen
            || (inCave && ui != null && (ui.IsMapOpen || !ui.enabled))
            || Time.timeScale == 0f;
    }

    void LateUpdate()
    {
        if (!open) blockedBefore = Blocked();
    }

    void Update()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return;

        if (!open)
        {
            if (k.escapeKey.wasPressedThisFrame && !blockedBefore && !Blocked() && Time.timeSinceLevelLoad > 0.5f) Open();
            return;
        }

        if (k.escapeKey.wasPressedThisFrame)
        {
            if (controlsPanel.activeSelf) controlsPanel.SetActive(false);
            else Close();
            return;
        }

        if (controlsPanel.activeSelf)
        {
            if (k.enterKey.wasPressedThisFrame) controlsPanel.SetActive(false);
            return;
        }

        if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) Select(selected - 1);
        if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) Select(selected + 1);
        if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Run(selected, -1);
        if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Run(selected, 1);
        if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) Run(selected, 0);
    }

    void Open()
    {
        if (canvasObject == null) Build();

        open = true;
        confirming = -1;
        Time.timeScale = 0f;
        canvasObject.SetActive(true);
        controlsPanel.SetActive(false);

        if (inCave && ui != null)
        {
            ui.SetGameplayInput(false);
        }
        else
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            cityMovement = player != null ? player.GetComponent<PlayerMovement>() : null;
            movementWasEnabled = cityMovement != null && cityMovement.enabled;
            if (cityMovement != null) cityMovement.enabled = false;
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        Select(0);
    }

    void Close()
    {
        open = false;
        closedFrame = Time.frameCount;
        blockedBefore = true;
        Time.timeScale = 1f;
        canvasObject.SetActive(false);

        if (inCave && ui != null) ui.SetGameplayInput(true);
        else if (cityMovement != null) cityMovement.enabled = movementWasEnabled;
    }

    void Select(int index)
    {
        int next = (index + entries.Count) % entries.Count;
        if (next != selected) confirming = -1;
        selected = next;
        Refresh();
    }

    void Run(int index, int direction)
    {
        Entry entry = entries[index];

        // Abandonar la expedicion pide una segunda pulsacion.
        if (entry.confirm && direction == 0 && confirming != index)
        {
            confirming = index;
            Refresh();
            return;
        }

        if (entry.confirm && direction != 0) return;

        entry.run(direction);
        if (open) Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < entries.Count; i++)
        {
            bool on = i == selected;
            entries[i].background.color = on ? new Color(1f, 0.85f, 0.45f) : Color.white;
            entries[i].label.text = confirming == i ? "¿SEGURO? PIERDES ESTE MAPA" : entries[i].text();
        }
    }

    // --- Construccion -----------------------------------------------------------------------------

    static string Bar(float value)
    {
        return "<  " + Mathf.RoundToInt(value * 100f) + "%  >";
    }

    static float Step(float value, int direction)
    {
        // Con Enter o clic sube un paso y, desde el maximo, vuelve a cero.
        if (direction == 0) return value > 0.99f ? 0f : value + 0.2f;
        return value + 0.2f * direction;
    }

    void Add(RectTransform parent, System.Func<string> text, System.Action<int> run, bool confirm = false)
    {
        int index = entries.Count;
        Button button = UiKit.NewButton("Entry" + index, parent, new Vector2(620f, 62f), out Image background);

        RectTransform rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);

        TextMeshProUGUI label = UiKit.NewText("Text", button.transform, "", 24f, Color.white);
        UiKit.Stretch(label.rectTransform, 8f);

        button.onClick.AddListener(() => { selected = index; Run(index, 0); });
        button.gameObject.AddComponent<CardHover>().onEnter = () => Select(index);

        entries.Add(new Entry { button = button, background = background, label = label, text = text, run = run, confirm = confirm });
    }

    void Build()
    {
        canvasObject = new GameObject("Pause Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 70;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (EventSystem.current == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
        }

        RectTransform root = (RectTransform)canvasObject.transform;
        Image veil = UiKit.NewImage("Veil", root, UiArt.Solid(), new Color(0.02f, 0.015f, 0.05f, 0.92f));
        UiKit.Stretch(veil.rectTransform);
        veil.raycastTarget = true;

        TextMeshProUGUI title = UiKit.NewText("Title", root, "PAUSA", 64f, CavePalette.Torch);
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        title.rectTransform.anchoredPosition = new Vector2(0f, 440f);
        title.rectTransform.sizeDelta = new Vector2(900f, 90f);

        GuideUi.HowTo(root, 340f);

        Add(root, () => "CONTINUAR", d => { if (d == 0) Close(); });
        Add(root, () => "CONTROLES", d => { if (d == 0) controlsPanel.SetActive(true); });
        Add(root, () => "MÚSICA   " + Bar(GameSettings.Music), d => GameSettings.Music = Step(GameSettings.Music, d));
        Add(root, () => "EFECTOS   " + Bar(GameSettings.Effects), d =>
        {
            GameSettings.Effects = Step(GameSettings.Effects, d);
            Sfx.Play(Sfx.Pickup);
        });
        Add(root, () => "PANTALLA COMPLETA:  " + (Screen.fullScreen ? "SÍ" : "NO"), d => Screen.fullScreen = !Screen.fullScreen);

        if (inCave) Add(root, () => "VOLVER AL CAMPAMENTO", d => Leave(CityBootstrap.SceneName), true);
        Add(root, () => "MENÚ PRINCIPAL", d => Leave("MainMenu"), inCave);
        Add(root, () => "SALIR DEL JUEGO", d => { if (d == 0) Application.Quit(); }, inCave);

        for (int i = 0; i < entries.Count; i++)
        {
            ((RectTransform)entries[i].button.transform).anchoredPosition = new Vector2(0f, 220f - i * 72f);
            ((RectTransform)entries[i].button.transform).sizeDelta = new Vector2(620f, 62f);
        }

        // Ventana de controles encima de la pausa.
        Image panel = UiKit.NewImage("Controls", root, UiArt.Solid(), new Color(0.03f, 0.025f, 0.07f, 0.99f));
        UiKit.Stretch(panel.rectTransform);
        panel.raycastTarget = true;
        controlsPanel = panel.gameObject;
        GuideUi.Controls(panel.transform, 40f);
        GuideUi.HowTo(panel.transform, -280f);

        Button back = UiKit.NewButton("Back", panel.transform, new Vector2(320f, 66f), out _);
        RectTransform backRect = (RectTransform)back.transform;
        backRect.anchorMin = backRect.anchorMax = backRect.pivot = new Vector2(0.5f, 0.5f);
        backRect.anchoredPosition = new Vector2(0f, -420f);
        TextMeshProUGUI backLabel = UiKit.NewText("Text", back.transform, "VOLVER  [ESC]", 22f, Color.white);
        UiKit.Stretch(backLabel.rectTransform, 6f);
        back.onClick.AddListener(() => controlsPanel.SetActive(false));

        controlsPanel.SetActive(false);
    }

    void Leave(string scene)
    {
        open = false;
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene);
        else SceneManager.LoadScene(0);
    }
}
