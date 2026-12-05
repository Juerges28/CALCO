using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Interfaz de la ciudad: barras de cine y titulo de Aurea durante la apertura, nombres flotando sobre los puntos
// de interes, un cuadro al acercarse a cada uno, el mirador y el descenso a la cueva.
public class CityHud : MonoBehaviour
{
    public static bool VistaOpen { get; private set; }
    public string expeditionScene = "SampleScene";

    RectTransform root;
    RectTransform barTop;
    RectTransform barBottom;
    CanvasGroup titleGroup;
    TextMeshProUGUI hint;
    Image fadeOverlay;
    TextMeshProUGUI moneyText;
    CanvasGroup moneyGroup;
    TextMeshProUGUI toast;
    ShopPanel shop;
    float toastUntil;
    float displayedMoney = -1f;

    static readonly Key[] DigitKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };

    GameObject prompt;
    TextMeshProUGUI promptTitle;
    TextMeshProUGUI promptBody;
    TextMeshProUGUI promptKey;
    GameObject vistaPanel;
    CanvasGroup vistaGroup;
    PlayerMovement movementWhileVista;
    bool movementWasEnabled;

    readonly List<TextMeshProUGUI> plates = new List<TextMeshProUGUI>();

    Transform player;
    float startTime;
    bool leaving;
    float leaveTime;

    void Start()
    {
        VistaOpen = false;
        RunState.Clear();
        // En la superficie no hay mochila de expedicion ni corrupcion.
        Backpack.Reset();
        Corruption.Reset(0f);
        startTime = Time.time;
        Time.timeScale = 1f;
        BuildCanvas();

        // La primera vez, la llegada de la Senal en Blanco.
        if (!GameState.IntroSeen) SignalStory.ShowIntro(GameState.MarkIntroSeen);
    }

    void OnDestroy()
    {
        if (movementWhileVista != null && movementWasEnabled) movementWhileVista.enabled = true;
        VistaOpen = false;
    }

    void BuildCanvas()
    {
        GameObject go = new GameObject("City Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        root = (RectTransform)go.transform;

        // Nombres sobre los puntos de interes.
        foreach (CityPoint point in CityPoint.All)
        {
            TextMeshProUGUI plate = UiKit.NewText("Plate", root, point.title, 24f, CavePalette.Torch);
            plate.rectTransform.sizeDelta = new Vector2(620f, 36f);
            plates.Add(plate);
        }

        BuildBars();
        BuildTitle();
        BuildPrompt();

        hint = UiKit.NewText("Hint", root, "[WASD] MOVER    [Q/E] GIRAR CÁMARA    [RUEDA] ZOOM    AL NORTE: EL SECTOR NULO    [F2] ABRIR NIVELES (DEMO)", 18f, new Color(0.85f, 0.82f, 0.95f, 0f));
        UiKit.Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -32f), new Vector2(1300f, 30f));
        hint.alignment = TextAlignmentOptions.Left;

        BuildMoney();

        fadeOverlay = UiKit.NewImage("Fade", root, UiArt.Solid(), Color.black);
        UiKit.Stretch(fadeOverlay.rectTransform);

        BuildVista();

        shop = ShopPanel.Create(root);
        shop.onToast = ShowToast;
    }

    // Dinero del jugador (arriba a la derecha) y aviso breve de ventas y compras (abajo al centro).
    void BuildMoney()
    {
        Image panel = UiKit.NewImage("MoneyPanel", root, UiArt.Panel(), Color.white, Image.Type.Sliced);
        UiKit.Place(panel.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -28f), new Vector2(400f, 70f));
        moneyGroup = panel.gameObject.AddComponent<CanvasGroup>();
        moneyGroup.alpha = 0f;

        moneyText = UiKit.NewText("Money", panel.transform, "", 30f, CavePalette.Torch);
        UiKit.Stretch(moneyText.rectTransform, 8f);

        toast = UiKit.NewText("Toast", root, "", 40f, CavePalette.TorchHot);
        UiKit.Place(toast.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 310f), new Vector2(1400f, 60f));
        toast.rectTransform.pivot = new Vector2(0.5f, 0f);
        toast.alpha = 0f;
    }

    void ShowToast(string text)
    {
        toast.text = text;
        toastUntil = Time.time + 2.6f;
    }

    void UpdateMoney()
    {
        float target = GameState.Money;
        if (displayedMoney < 0f) displayedMoney = target;
        displayedMoney = Mathf.MoveTowards(displayedMoney, target, Mathf.Max(2f, Mathf.Abs(target - displayedMoney) * 3f) * Time.deltaTime);
        moneyText.text = "PINES  " + Mathf.RoundToInt(displayedMoney);

        moneyGroup.alpha = Mathf.Clamp01((CityCamera.IntroProgress - 0.6f) / 0.4f);

        float remaining = toastUntil - Time.time;
        toast.alpha = Mathf.Clamp01(remaining / 0.6f);
    }

    void BuildBars()
    {
        Image top = UiKit.NewImage("BarTop", root, UiArt.Solid(), Color.black);
        barTop = top.rectTransform;
        barTop.anchorMin = new Vector2(0f, 1f);
        barTop.anchorMax = new Vector2(1f, 1f);
        barTop.pivot = new Vector2(0.5f, 1f);
        barTop.anchoredPosition = Vector2.zero;
        barTop.sizeDelta = new Vector2(0f, 150f);

        Image bottom = UiKit.NewImage("BarBottom", root, UiArt.Solid(), Color.black);
        barBottom = bottom.rectTransform;
        barBottom.anchorMin = new Vector2(0f, 0f);
        barBottom.anchorMax = new Vector2(1f, 0f);
        barBottom.pivot = new Vector2(0.5f, 0f);
        barBottom.anchoredPosition = Vector2.zero;
        barBottom.sizeDelta = new Vector2(0f, 150f);
    }

    void BuildTitle()
    {
        RectTransform holder = UiKit.NewRect("Title", root);
        holder.anchorMin = new Vector2(0.5f, 0.5f);
        holder.anchorMax = new Vector2(0.5f, 0.5f);
        holder.pivot = new Vector2(0.5f, 0.5f);
        holder.anchoredPosition = new Vector2(0f, 250f);
        holder.sizeDelta = new Vector2(1400f, 300f);
        titleGroup = holder.gameObject.AddComponent<CanvasGroup>();
        titleGroup.alpha = 0f;

        TextMeshProUGUI title = UiKit.NewText("Name", holder, "SECTOR NULO", 130f, CavePalette.Torch);
        UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(1400f, 190f));
        title.rectTransform.pivot = new Vector2(0.5f, 1f);

        Image line = UiKit.NewImage("Line", holder, UiArt.Solid(), new Color(0.95f, 0.8f, 0.45f, 0.8f));
        UiKit.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(760f, 3f));
        line.rectTransform.pivot = new Vector2(0.5f, 1f);

        TextMeshProUGUI subtitle = UiKit.NewText("Subtitle", holder, "EL CAMPAMENTO DEL BORDE", 32f, new Color(0.9f, 0.88f, 1f));
        UiKit.Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -218f), new Vector2(1400f, 44f));
        subtitle.rectTransform.pivot = new Vector2(0.5f, 1f);
    }

    void BuildPrompt()
    {
        Image panel = UiKit.NewImage("Prompt", root, UiArt.Panel(), Color.white, Image.Type.Sliced);
        UiKit.Place(panel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(1000f, 232f));
        prompt = panel.gameObject;

        promptTitle = UiKit.NewText("Title", panel.transform, "", 34f, CavePalette.Torch);
        UiKit.Place(promptTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(940f, 46f));
        promptTitle.rectTransform.pivot = new Vector2(0.5f, 1f);

        promptBody = UiKit.NewText("Body", panel.transform, "", 20f, Color.white);
        promptBody.textWrappingMode = TextWrappingModes.Normal;
        UiKit.Place(promptBody.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(920f, 96f));
        promptBody.rectTransform.pivot = new Vector2(0.5f, 1f);

        promptKey = UiKit.NewText("Key", panel.transform, "", 22f, Color.white);
        UiKit.Place(promptKey.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(940f, 32f));
        promptKey.rectTransform.pivot = new Vector2(0.5f, 0f);

        prompt.SetActive(false);
    }

    void BuildVista()
    {
        Image backdrop = UiKit.NewImage("AureaVista", root, UiArt.Solid(), new Color(0.025f, 0.025f, 0.07f));
        UiKit.Stretch(backdrop.rectTransform);
        vistaPanel = backdrop.gameObject;
        vistaGroup = vistaPanel.AddComponent<CanvasGroup>();
        vistaGroup.alpha = 0f;
        vistaGroup.blocksRaycasts = false;

        RectTransform imageArea = UiKit.NewRect("PanoramaArea", vistaPanel.transform);
        imageArea.anchorMin = new Vector2(0.04f, 0.12f);
        imageArea.anchorMax = new Vector2(0.96f, 0.88f);
        imageArea.offsetMin = imageArea.offsetMax = Vector2.zero;

        RawImage panorama = new GameObject("Panorama", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        panorama.transform.SetParent(imageArea, false);
        Texture2D art = Resources.Load<Texture2D>("City/AureaVista");
        panorama.texture = art;
        panorama.raycastTarget = false;
        RectTransform artRect = panorama.rectTransform;
        artRect.anchorMin = artRect.anchorMax = new Vector2(0.5f, 0.5f);
        artRect.anchoredPosition = Vector2.zero;
        AspectRatioFitter fit = panorama.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = art != null ? art.width / (float)art.height : 16f / 9f;

        Image frame = UiKit.NewImage("PanoramaFrame", artRect, UiArt.Frame(), Color.white, Image.Type.Sliced);
        frame.fillCenter = false;
        UiKit.Stretch(frame.rectTransform, -12f);

        TextMeshProUGUI title = UiKit.NewText("VistaTitle", vistaPanel.transform, "DESDE LA TORRE · ÁUREA Y LAS TIERRAS EXTERIORES", 32f, CavePalette.Torch);
        UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -23f), new Vector2(1600f, 52f));
        title.rectTransform.pivot = new Vector2(0.5f, 1f);

        TextMeshProUGUI close = UiKit.NewText("VistaClose", vistaPanel.transform, "[ENTER / ESC] BAJAR DE LA TORRE", 22f,
            new Color(0.9f, 0.88f, 0.98f));
        UiKit.Place(close.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 25f), new Vector2(1000f, 40f));
        close.rectTransform.pivot = new Vector2(0.5f, 0f);

        vistaPanel.SetActive(false);
    }

    void OpenVista()
    {
        VistaOpen = true;
        vistaPanel.SetActive(true);
        vistaGroup.alpha = 0f;
        movementWhileVista = player != null ? player.GetComponent<PlayerMovement>() : null;
        movementWasEnabled = movementWhileVista != null && movementWhileVista.enabled;
        if (movementWhileVista != null) movementWhileVista.enabled = false;
    }

    void CloseVista()
    {
        VistaOpen = false;
        if (movementWhileVista != null && movementWasEnabled) movementWhileVista.enabled = true;
        movementWhileVista = null;
    }

    void UpdateVista()
    {
        if (VistaOpen)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                                     keyboard.numpadEnterKey.wasPressedThisFrame)) CloseVista();
        }

        if (!vistaPanel.activeSelf) return;
        vistaGroup.alpha = Mathf.MoveTowards(vistaGroup.alpha, VistaOpen ? 1f : 0f, Time.unscaledDeltaTime * 2.4f);
        if (!VistaOpen && vistaGroup.alpha <= 0f) vistaPanel.SetActive(false);
    }

    CityPoint Nearest(out float distance)
    {
        CityPoint best = null;
        distance = float.MaxValue;
        if (player == null) return null;

        foreach (CityPoint p in CityPoint.All)
        {
            Vector3 offset = p.position - player.position;
            offset.y = 0f;
            float d = offset.magnitude;

            if (d < p.radius && d < distance)
            {
                best = p;
                distance = d;
            }
        }

        return best;
    }

    void Update()
    {
        // Con el menu de pausa abierto, las teclas son suyas.
        if (root == null || PauseMenu.IsOpen || SignalStory.IsOpen) return;

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found != null) player = found.transform;
        }

        float t = Time.time - startTime;

        UpdateOverlay(t);

        // Modo demostracion: abrir todos los niveles para poder mostrarlos.
        if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
        {
            GameState.UnlockAllLevels();
            ShowToast("MODO DEMOSTRACIÓN: LOS 3 NIVELES ESTÁN ABIERTOS");
        }

        UpdateMoney();
        UpdateTitle(t);
        UpdatePlates();
        bool wasViewing = VistaOpen;
        UpdateVista();
        if (wasViewing || VistaOpen)
        {
            if (prompt.activeSelf) prompt.SetActive(false);
            return;
        }
        if (ShopPanel.IsOpen || ChoicePanel.IsOpen)
        {
            if (prompt.activeSelf) prompt.SetActive(false);
            return;
        }
        UpdatePrompt();
    }

    void UpdateOverlay(float t)
    {
        // Barras de cine: salen mientras la camara baja hacia el jugador.
        float bar = 150f * (1f - CityCamera.IntroProgress);
        barTop.sizeDelta = new Vector2(0f, bar);
        barBottom.sizeDelta = new Vector2(0f, bar);

        float alpha = leaving ? Mathf.Clamp01((Time.time - leaveTime) / 0.7f) : Mathf.Clamp01(1f - t / 1.4f);
        fadeOverlay.color = new Color(0f, 0f, 0f, alpha);

        Color h = hint.color;
        h.a = Mathf.Clamp01((CityCamera.IntroProgress - 0.6f) / 0.4f) * 0.85f;
        hint.color = h;

        if (leaving && Time.time - leaveTime >= 0.8f)
        {
            leaving = false;
            if (Application.CanStreamedLevelBeLoaded(expeditionScene)) SceneManager.LoadScene(expeditionScene);
            else SceneManager.LoadScene(1);
        }
    }

    // Titulo: aparece, se sostiene y se desvanece mientras la camara aun muestra el gran salon.
    void UpdateTitle(float t)
    {
        float fadeIn = Mathf.Clamp01((t - 1.0f) / 1.0f);
        float fadeOut = Mathf.Clamp01((t - 4.4f) / 1.2f);
        titleGroup.alpha = fadeIn * (1f - fadeOut);

        float drift = Mathf.Lerp(0f, 30f, Mathf.Clamp01(t / 6f));
        ((RectTransform)titleGroup.transform).anchoredPosition = new Vector2(0f, 250f + drift);
    }

    void UpdatePlates()
    {
        Camera cam = Camera.main;
        bool visible = cam != null && player != null && !CityCamera.IntroHolding && !leaving && !VistaOpen && !ShopPanel.IsOpen;

        for (int i = 0; i < plates.Count; i++)
        {
            TextMeshProUGUI plate = plates[i];
            if (!visible)
            {
                plate.alpha = 0f;
                continue;
            }

            CityPoint point = CityPoint.All[i];
            Vector3 world = point.position + Vector3.up * point.labelHeight;
            Vector3 screen = cam.WorldToScreenPoint(world);

            Vector3 flat = point.position - player.position;
            flat.y = 0f;
            float fade = Mathf.Clamp01((70f - flat.magnitude) / 25f);

            if (screen.z <= 0f || fade <= 0f)
            {
                plate.alpha = 0f;
                continue;
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local);
            plate.rectTransform.anchoredPosition = local;
            plate.alpha = fade * 0.9f;
        }
    }

    void UpdatePrompt()
    {
        float distance;
        CityPoint near = leaving || CityCamera.IntroHolding ? null : Nearest(out distance);

        if (near == null)
        {
            if (prompt.activeSelf) prompt.SetActive(false);
            return;
        }

        prompt.SetActive(true);
        promptTitle.text = near.title;
        promptBody.text = near.description;

        if (near.action == CityPoint.Action.Vista)
        {
            promptKey.text = "[ENTER]  SUBIR AL MIRADOR";
            promptKey.color = CavePalette.Torch;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                OpenVista();
        }
        else if (near.action == CityPoint.Action.Expedition)
        {
            if (GameState.PendingMaps > 0)
                promptBody.text = near.description + "\nLLEVAS " + GameState.PendingMaps + " CARTUCHO(S) SIN VENDER: SI TIKA CAE, LOS PIERDE.";

            promptKey.text = "[ENTER]  BAJAR";
            promptKey.color = Color.Lerp(CavePalette.Torch, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 4f));

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                OpenLevels();
        }
        else if (near.action == CityPoint.Action.Sell)
        {
            PromptSell(near);
        }
        else if (near.action == CityPoint.Action.Shop)
        {
            PromptShop();
        }
        else if (near.action == CityPoint.Action.Smuggle)
        {
            promptKey.text = "[ENTER]  VER LA MERCANCÍA";
            promptKey.color = new Color(0.82f, 0.6f, 1f);

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                Smuggler.Open(ShowToast);
        }
        else
        {
            promptKey.text = "— PRÓXIMAMENTE —";
            promptKey.color = new Color(0.62f, 0.6f, 0.76f);
        }
    }

    // Los tres niveles: los bloqueados dicen que falta para abrirlos.
    void OpenLevels()
    {
        List<ChoiceEntry> entries = new List<ChoiceEntry>();
        string[] icons = { "lantern", "crystal", "skull" };

        foreach (LevelDef level in Levels.All)
        {
            bool open = level.number <= GameState.LevelUnlocked;
            bool done = GameState.LevelPassed(level.number);

            // Fichas: pago, precision que hay que alcanzar y puntos de referencia exigidos.
            List<ChoiceEffect> effects = new List<ChoiceEffect>
            {
                new ChoiceEffect(1, "coin", "×" + level.payoutMultiplier.ToString("0.0")),
                new ChoiceEffect(0, "star", Mathf.RoundToInt(level.requiredScore) + " %")
            };
            if (level.requiredLandmarks > 0) effects.Add(new ChoiceEffect(0, "landmark", "×" + level.requiredLandmarks));

            entries.Add(new ChoiceEntry
            {
                icon = icons[level.number - 1],
                title = "NIVEL " + level.number,
                description = level.name,
                effects = effects,
                footer = !open ? "BLOQUEADO" : done ? "SUPERADO" : "DISPONIBLE"
            });
        }

        ChoicePanel.Show("PROFUNDIDADES", "", new Color(0.7f, 0.68f, 0.85f), entries, chosen =>
        {
            if (chosen < 0) return;

            if (chosen + 1 > GameState.LevelUnlocked)
            {
                ShowToast("NIVEL BLOQUEADO: SUPERA ANTES EL NIVEL " + chosen);
                return;
            }

            GameState.SelectLevel(chosen + 1);
            OpenContracts();
        }, true);
    }

    // Antes de bajar: 3 contratos al azar (mas riesgo, mas paga) o la expedicion estandar.
    void OpenContracts()
    {
        List<ContractDef> pool = new List<ContractDef>(RunCatalog.Contracts);
        List<ContractDef> offered = new List<ContractDef>();
        for (int i = 0; i < 3 && pool.Count > 0; i++)
        {
            int index = Random.Range(0, pool.Count);
            offered.Add(pool[index]);
            pool.RemoveAt(index);
        }

        List<ChoiceEntry> entries = new List<ChoiceEntry>();
        foreach (ContractDef c in offered)
            entries.Add(new ChoiceEntry { icon = c.icon, title = c.name, effects = ChoiceEffect.Parse(c.chips) });

        entries.Add(new ChoiceEntry { icon = "coin", title = "NORMAL", effects = ChoiceEffect.Parse("=coin:×1.0") });

        int pending = GameState.PendingMaps;
        // Solo se avisa cuando hay algo que perder.
        string subtitle = pending > 0 ? "SI CAES PIERDES " + pending + (pending == 1 ? " CARTUCHO" : " CARTUCHOS") + " (" + GameState.PendingPayout + " PINES)" : "";

        ChoicePanel.Show("CONTRATOS", subtitle,
            pending > 0 ? new Color(1f, 0.55f, 0.5f) : new Color(0.7f, 0.68f, 0.85f), entries, chosen =>
            {
                if (chosen < 0) return;

                RunState.Begin(chosen < offered.Count ? offered[chosen] : null);
                RunState.LoadProvisions();
                leaving = true;
                leaveTime = Time.time;
            }, true);
    }

    // Gremio: vende los mapas que se entregaron en la salida de la cueva.
    void PromptSell(CityPoint point)
    {
        int maps = GameState.PendingMaps;
        int payout = GameState.PendingPayout;

        if (maps <= 0)
        {
            promptBody.text = "NADIE PAGA POR LO QUE YA SABE.\nBAJA, DIBUJA Y VUELVE CON UN CARTUCHO.";
            promptKey.text = "— SIN CARTUCHOS —";
            promptKey.color = new Color(0.62f, 0.6f, 0.76f);
            return;
        }

        promptBody.text = maps + (maps == 1 ? " CARTUCHO" : " CARTUCHOS") + " Y SU BOTÍN.   AL MEJOR POSTOR: " + payout + " PINES.";
        promptKey.text = "[ENTER]  VENDER";
        promptKey.color = Color.Lerp(CavePalette.Torch, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 4f));

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
        {
            int earned = GameState.SellPending();
            ShowToast(earned > 0 ? "+" + earned + " PINES" : "NADIE QUISO ESOS CARTUCHOS");
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClickSound();
        }
    }

    // Taller: abre la tienda de Bruno.
    void PromptShop()
    {
        promptBody.text = "CHATARRA CONVERTIDA EN PIEZAS PARA TIKA.\nTIENES " + GameState.Money + " PINES.";
        promptKey.text = "[ENTER]  ENTRAR AL TALLER";
        promptKey.color = Color.Lerp(CavePalette.Torch, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 4f));

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            shop.Open();
    }
}
