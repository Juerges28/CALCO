using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    // La escena conserva su fondo, logo y botones. Este componente coloca las
    // decoraciones en el mismo Canvas al iniciar el menu.
    const int FireflyCount = 20;

    sealed class Firefly
    {
        public RectTransform rect;
        public Image glow;
        public Image core;
        public Vector2 origin;
        public Vector2 drift;
        public float phase;
        public float speed;
    }

    RectTransform fireflyLayer;
    RectTransform logo;
    Vector2 logoPosition;
    Firefly[] fireflies;
    Sprite fireflySprite;
    RectTransform controlsWindow;
    RectTransform controlsPanel;
    CanvasGroup controlsGroup;
    float controlsOpacity;
    float controlsTarget;
    Button playButton;
    Button quitButton;
    Button controlsButton;
    Button creditsButton;
    CreditsPanel credits;
    Button closeButton;

    void Start()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        RectTransform root = canvas.transform as RectTransform;
        if (root == null) return;

        RectTransform background = root.Find("Image") as RectTransform;
        if (background != null)
        {
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = Vector2.zero;
            background.offsetMax = Vector2.zero;
            background.localScale = Vector3.one;
        }

        CreateFireflies(root);
        CreateControlsButton(root);
        CreateControlsWindow(root);
        CreateCreditsButton(root);

        logo = root.Find("Logo_Titulo") as RectTransform;
        if (logo != null) logoPosition = logo.anchoredPosition;
    }

    void Update()
    {
        float time = Time.unscaledTime;

        if (logo != null)
            logo.anchoredPosition = logoPosition + Vector2.up * (3f * Mathf.Sin(time * 0.75f));

        if (controlsWindow != null && controlsWindow.gameObject.activeSelf)
        {
            if (controlsTarget > 0f && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseControls();

            controlsOpacity = Mathf.MoveTowards(controlsOpacity, controlsTarget, Time.unscaledDeltaTime * 5f);
            controlsGroup.alpha = controlsOpacity;
            controlsPanel.localScale = Vector3.one * Mathf.Lerp(0.95f, 1f, controlsOpacity);
            if (controlsTarget == 0f && controlsOpacity <= 0f)
            {
                controlsWindow.gameObject.SetActive(false);
                SetMenuButtonsInteractable(true);
                if (EventSystem.current != null && controlsButton != null)
                    EventSystem.current.SetSelectedGameObject(controlsButton.gameObject);
            }
        }

        if (fireflies == null || fireflyLayer == null) return;

        Rect bounds = fireflyLayer.rect;
        for (int i = 0; i < fireflies.Length; i++)
        {
            Firefly fly = fireflies[i];
            float motion = time * fly.speed + fly.phase;
            fly.rect.anchoredPosition = new Vector2(
                (fly.origin.x - 0.5f) * bounds.width + Mathf.Sin(motion) * fly.drift.x,
                (fly.origin.y - 0.5f) * bounds.height + Mathf.Sin(motion * 0.73f + fly.phase) * fly.drift.y);

            float pulse = 0.5f + 0.5f * Mathf.Sin(time * (1.2f + fly.speed) + fly.phase * 2f);
            Color halo = CavePalette.Torch;
            halo.a = Mathf.Lerp(0.12f, 0.36f, pulse);
            fly.glow.color = halo;

            Color center = CavePalette.TorchHot;
            center.a = Mathf.Lerp(0.45f, 0.95f, pulse);
            fly.core.color = center;
        }
    }

    void OnDestroy()
    {
        if (fireflySprite == null) return;
        Texture2D texture = fireflySprite.texture;
        Destroy(fireflySprite);
        Destroy(texture);
    }

    void CreateFireflies(RectTransform canvas)
    {
        fireflyLayer = UiKit.NewRect("Luciérnagas", canvas);
        UiKit.Stretch(fireflyLayer);
        fireflyLayer.SetSiblingIndex(1); // Sobre el fondo, debajo del menu.

        fireflySprite = MakeFireflySprite();
        fireflies = new Firefly[FireflyCount];
        System.Random random = new System.Random(48271);

        for (int i = 0; i < fireflies.Length; i++)
        {
            RectTransform particle = UiKit.NewRect("Luciérnaga " + (i + 1), fireflyLayer);
            particle.anchorMin = particle.anchorMax = new Vector2(0.5f, 0.5f);
            particle.pivot = new Vector2(0.5f, 0.5f);
            particle.sizeDelta = Vector2.zero;

            Image glow = UiKit.NewImage("Halo", particle, fireflySprite, CavePalette.Torch);
            UiKit.Place((RectTransform)glow.transform, new Vector2(0.5f, 0.5f), Vector2.zero,
                Vector2.one * (i % 5 == 0 ? 39f : 30f));

            Image core = UiKit.NewImage("Centro", particle, UiArt.Solid(), CavePalette.TorchHot);
            UiKit.Place((RectTransform)core.transform, new Vector2(0.5f, 0.5f), Vector2.zero,
                Vector2.one * (i % 4 == 0 ? 4f : 3f));

            fireflies[i] = new Firefly
            {
                rect = particle,
                glow = glow,
                core = core,
                origin = new Vector2(Mathf.Lerp(0.10f, 0.67f, (float)random.NextDouble()),
                    Mathf.Lerp(0.20f, 0.82f, (float)random.NextDouble())),
                drift = new Vector2(Mathf.Lerp(8f, 35f, (float)random.NextDouble()),
                    Mathf.Lerp(7f, 27f, (float)random.NextDouble())),
                phase = (float)random.NextDouble() * Mathf.PI * 2f,
                speed = Mathf.Lerp(0.35f, 0.85f, (float)random.NextDouble())
            };
        }
    }

    static Sprite MakeFireflySprite()
    {
        const int size = 9;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Menu firefly pixels";
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int ring = Mathf.Max(Mathf.Abs(x - 4), Mathf.Abs(y - 4));
                float alpha = ring == 0 ? 0.85f : ring == 1 ? 0.42f : ring == 2 ? 0.18f : ring == 3 ? 0.07f : 0f;
                texture.SetPixel(x, y, new Color(1f, 0.67f, 0.25f, alpha));
            }
        }

        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    void CreateControlsButton(RectTransform canvas)
    {
        RectTransform play = canvas.Find("Btn_Jugar") as RectTransform;
        RectTransform quit = null;
        for (int i = 0; i < canvas.childCount; i++)
        {
            RectTransform child = canvas.GetChild(i) as RectTransform;
            if (child != null && child.name.Trim() == "Btn_Salir") quit = child;
        }

        if (play != null) play.anchoredPosition = new Vector2(play.anchoredPosition.x, -20f);
        if (quit != null) quit.anchoredPosition = new Vector2(quit.anchoredPosition.x, -350f);
        playButton = play != null ? play.GetComponent<Button>() : null;
        quitButton = quit != null ? quit.GetComponent<Button>() : null;

        float x = play != null ? play.anchoredPosition.x : 330f;
        Button button = UiKit.NewButton("Btn_Controles", canvas, new Vector2(560f, 100f), out Image background);
        controlsButton = button;
        UiKit.Place((RectTransform)button.transform, new Vector2(0.5f, 0.5f),
            new Vector2(x, -130f), new Vector2(560f, 100f));
        button.navigation = new Navigation { mode = Navigation.Mode.Automatic };

        if (play != null)
        {
            Image playImage = play.GetComponent<Image>();
            if (playImage != null)
            {
                background.sprite = playImage.sprite;
                background.type = playImage.type;
                background.color = playImage.color;
            }
            if (playButton != null)
            {
                button.transition = playButton.transition;
                button.colors = playButton.colors;
            }
        }

        TextMeshProUGUI label = UiKit.NewText("Texto", button.transform, "CONTROLES", 64f,
            Color.white, TextAlignmentOptions.Center);
        UiKit.Stretch((RectTransform)label.transform);
        button.onClick.AddListener(OpenControls);
    }

    void CreateCreditsButton(RectTransform canvas)
    {
        float x = playButton != null ? ((RectTransform)playButton.transform).anchoredPosition.x : 330f;
        Button button = UiKit.NewButton("Btn_Creditos", canvas, new Vector2(560f, 100f), out Image background);
        creditsButton = button;
        UiKit.Place((RectTransform)button.transform, new Vector2(0.5f, 0.5f), new Vector2(x, -240f), new Vector2(560f, 100f));
        button.navigation = new Navigation { mode = Navigation.Mode.Automatic };

        if (playButton != null)
        {
            Image playImage = playButton.GetComponent<Image>();
            if (playImage != null)
            {
                background.sprite = playImage.sprite;
                background.type = playImage.type;
                background.color = playImage.color;
            }
            button.transition = playButton.transition;
            button.colors = playButton.colors;
        }

        TextMeshProUGUI label = UiKit.NewText("Texto", button.transform, "CRÉDITOS", 64f, Color.white, TextAlignmentOptions.Center);
        UiKit.Stretch((RectTransform)label.transform);

        credits = CreditsPanel.Build(canvas, () =>
        {
            SetMenuButtonsInteractable(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(creditsButton.gameObject);
        });
        button.onClick.AddListener(() =>
        {
            PlayClickSound();
            SetMenuButtonsInteractable(false);
            credits.Open();
        });

        // Los creditos se crean despues: la ventana de controles debe quedar por encima del boton.
        if (controlsWindow != null) controlsWindow.SetAsLastSibling();
    }

    void CreateControlsWindow(RectTransform canvas)
    {
        controlsWindow = UiKit.NewRect("Ventana de controles", canvas);
        UiKit.Stretch(controlsWindow);
        controlsWindow.SetAsLastSibling();
        controlsGroup = controlsWindow.gameObject.AddComponent<CanvasGroup>();
        controlsGroup.alpha = 0f;

        Image veil = UiKit.NewImage("Fondo oscuro", controlsWindow, UiArt.Solid(),
            new Color(0.04f, 0.035f, 0.06f, 0.88f));
        UiKit.Stretch((RectTransform)veil.transform);
        veil.raycastTarget = true;
        Button backdrop = veil.gameObject.AddComponent<Button>();
        backdrop.targetGraphic = veil;
        backdrop.transition = Selectable.Transition.None;
        backdrop.onClick.AddListener(CloseControls);

        controlsPanel = UiKit.NewRect("Cartel de controles", controlsWindow);
        UiKit.Place(controlsPanel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1110f, 740f));

        Image frame = UiKit.NewImage("Marco de madera", controlsPanel, UiArt.Frame(),
            Color.white, Image.Type.Sliced);
        UiKit.Stretch((RectTransform)frame.transform);
        frame.raycastTarget = true; // El clic dentro del cartel no cierra la ventana.

        Image stone = UiKit.NewImage("Panel de piedra", controlsPanel, UiArt.Panel(),
            Color.white, Image.Type.Sliced);
        UiKit.Stretch((RectTransform)stone.transform, 28f);

        TextMeshProUGUI title = UiKit.NewText("Titulo", controlsPanel, "CONTROLES", 43f,
            CavePalette.TorchHot, TextAlignmentOptions.TopLeft);
        UiKit.Place((RectTransform)title.transform, Vector2.up,
            new Vector2(69f, -43f), new Vector2(780f, 58f));

        TextMeshProUGUI subtitle = UiKit.NewText("Subtitulo", controlsPanel,
            "[ESC] PAUSA EL JUEGO", 18f, CavePalette.Parchment,
            TextAlignmentOptions.TopLeft);
        UiKit.Place((RectTransform)subtitle.transform, Vector2.up,
            new Vector2(72f, -107f), new Vector2(850f, 30f));

        Image divider = UiKit.NewImage("Separador", controlsPanel, UiArt.Solid(), CavePalette.Brass);
        UiKit.Place((RectTransform)divider.transform, Vector2.up,
            new Vector2(68f, -150f), new Vector2(972f, 3f));

        Button close = UiKit.NewButton("Cerrar", controlsPanel, new Vector2(58f, 58f), out Image closeImage);
        closeButton = close;
        UiKit.Place((RectTransform)close.transform, Vector2.up,
            new Vector2(975f, -47f), new Vector2(58f, 58f));
        closeImage.color = CavePalette.EarthLight;
        TextMeshProUGUI closeLabel = UiKit.NewText("X", close.transform, "X", 32f,
            CavePalette.TorchHot, TextAlignmentOptions.Center);
        UiKit.Stretch((RectTransform)closeLabel.transform);
        close.onClick.AddListener(CloseControls);

        GuideUi.Controls(controlsPanel, 20f);
        GuideUi.HowTo(controlsPanel, -255f);

        controlsWindow.gameObject.SetActive(false);
    }

    public void OpenControls()
    {
        if (controlsWindow == null || controlsWindow.gameObject.activeSelf) return;
        PlayClickSound();
        controlsOpacity = 0f;
        controlsTarget = 1f;
        controlsGroup.alpha = 0f;
        SetMenuButtonsInteractable(false);
        controlsWindow.gameObject.SetActive(true);
        if (EventSystem.current != null && closeButton != null)
            EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
    }

    public void CloseControls()
    {
        if (controlsWindow == null || !controlsWindow.gameObject.activeSelf || controlsTarget == 0f) return;
        PlayClickSound();
        controlsTarget = 0f;
    }

    void SetMenuButtonsInteractable(bool value)
    {
        if (playButton != null) playButton.interactable = value;
        if (quitButton != null) quitButton.interactable = value;
        if (controlsButton != null) controlsButton.interactable = value;
        if (creditsButton != null) creditsButton.interactable = value;
    }

    public void StartGame()
    {
        if (ChoicePanel.IsOpen) return;
        PlayClickSound();

        bool progress = GameState.Expeditions > 0 || GameState.Money > 0 || GameState.LevelUnlocked > 1 || GameState.PendingMaps > 0;
        if (progress) AskContinue();
        else EnterGame();
    }

    // Con una partida guardada se elige entre seguirla o empezar de cero (con confirmacion).
    void AskContinue()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

        List<ChoiceEntry> entries = new List<ChoiceEntry>
        {
            new ChoiceEntry { icon = "lantern", title = "CONTINUAR", gain = "NIVEL " + GameState.LevelUnlocked, footer = GameState.Money + " PINES" },
            new ChoiceEntry { icon = "skull", title = "PARTIDA NUEVA", cost = "BORRA LA ACTUAL" }
        };

        ChoicePanel.Show("TU PARTIDA", "", Color.white, entries, chosen =>
        {
            if (chosen == 0) EnterGame();
            else if (chosen == 1) ConfirmReset();
        }, true);
    }

    void ConfirmReset()
    {
        List<ChoiceEntry> entries = new List<ChoiceEntry>
        {
            new ChoiceEntry { icon = "lantern", title = "NO, VOLVER" },
            new ChoiceEntry { icon = "skull", title = "SÍ, BORRAR", cost = "SE PIERDE TODO" }
        };

        ChoicePanel.Show("¿BORRAR LA PARTIDA?", "", Color.white, entries, chosen =>
        {
            if (chosen != 1) return;

            GameState.ResetAll();
            EnterGame();
        }, true);
    }

    void EnterGame()
    {
        // El juego empieza en la ciudad; desde ahi se baja a la cueva. Sin ciudad en el build, directo a la expedicion.
        if (Application.CanStreamedLevelBeLoaded(CityBootstrap.SceneName)) SceneManager.LoadScene(CityBootstrap.SceneName);
        else SceneManager.LoadScene(1);
    }

    public void QuitGame()
    {
        PlayClickSound();
        Debug.Log("Saliendo del juego...");
        Application.Quit();
    }
    
    public void PlayClickSound()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClickSound();
        }
    }
}
