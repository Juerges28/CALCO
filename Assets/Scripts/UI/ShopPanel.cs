using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Tienda del Taller de Bruno: una pantalla completa con una tarjeta por mejora (icono, nombre, niveles y precio),
// un panel de detalle con el efecto actual y el siguiente, y a Bruno comentando cada compra.
// Se maneja con flechas/WASD + Enter + Esc, o con el mouse.
public class ShopPanel : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    public Action<string> onToast;

    class Card
    {
        public UpgradeDef def;
        public RectTransform rect;
        public Image background;
        public Image outline;
        public Image[] pips;
        public TextMeshProUGUI cost;
        public Image coin;
    }

    static readonly Color Muted = new Color(0.62f, 0.6f, 0.76f);
    static readonly Color Gold = new Color(1f, 0.82f, 0.4f);
    static readonly Color Bad = new Color(1f, 0.45f, 0.4f);

    const int Columns = 3;

    RectTransform root;
    CanvasGroup group;
    readonly List<Card> cards = new List<Card>();
    int selected;
    float openedAt;
    float popUntil;
    int popIndex = -1;

    Image detailIcon;
    TextMeshProUGUI detailName;
    TextMeshProUGUI detailDescription;
    TextMeshProUGUI detailNow;
    TextMeshProUGUI detailNext;
    TextMeshProUGUI detailCost;
    Image detailCoin;
    Button buyButton;
    Image buyBackground;
    TextMeshProUGUI buyLabel;
    TextMeshProUGUI brunoLine;
    TextMeshProUGUI moneyLabel;

    PlayerMovement lockedMovement;
    bool movementWasEnabled;

    static readonly string[] BoughtLines =
    {
        "¡BUENA ELECCIÓN! ESO TE SACARÁ DE MÁS DE UN APURO.",
        "ESTE ES MI MEJOR TRABAJO. CUÍDALO, CHATARRITA.",
        "HECHO. TIKA RUGE COMO NUEVA.",
        "AJA, ESO SÍ ES INGENIERÍA. VUELVE VIVO."
    };

    // Crea el panel (oculto) como hijo del Canvas indicado.
    public static ShopPanel Create(RectTransform canvasRoot)
    {
        GameObject go = new GameObject("ShopPanel", typeof(RectTransform));
        go.transform.SetParent(canvasRoot, false);

        ShopPanel panel = go.AddComponent<ShopPanel>();
        panel.Build((RectTransform)go.transform);
        go.SetActive(false);
        return panel;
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
        TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        TextMeshProUGUI t = UiKit.NewText("Text", parent, text, size, color, align);
        At(t.rectTransform, x, y, w, h);
        return t;
    }

    void Build(RectTransform rootRect)
    {
        root = rootRect;
        UiKit.Stretch(root);

        group = root.gameObject.AddComponent<CanvasGroup>();

        // Velo oscuro que tambien bloquea los clics hacia el resto de la interfaz.
        Image veil = UiKit.NewImage("Veil", root, UiArt.Solid(), new Color(0.02f, 0.015f, 0.05f, 0.9f));
        UiKit.Stretch(veil.rectTransform);
        veil.raycastTarget = true;

        // Tablero: piedra con marco de madera.
        Image board = UiKit.NewImage("Board", root, UiArt.Panel(), Color.white, Image.Type.Sliced);
        At(board.rectTransform, 0f, 0f, 1600f, 920f);
        Image frame = UiKit.NewImage("Frame", board.transform, UiArt.Frame(), Color.white, Image.Type.Sliced);
        frame.fillCenter = false;
        UiKit.Stretch(frame.rectTransform, -6f);

        Transform b = board.transform;

        Label(b, "TALLER DE BRUNO", 52f, CavePalette.Torch, -560f, 395f, 800f, 70f, TextAlignmentOptions.Left);
        Label(b, "PIEZAS PARA BAJAR AL SECTOR NULO", 20f, Muted, -560f, 345f, 800f, 30f, TextAlignmentOptions.Left);

        Image coinIcon = UiKit.NewImage("Coin", b, ItemIcons.Get("coin"), Color.white);
        At(coinIcon.rectTransform, 400f, 395f, 48f, 48f);
        moneyLabel = Label(b, "0", 40f, CavePalette.TorchHot, 600f, 395f, 330f, 56f, TextAlignmentOptions.Left);

        Image line = UiKit.NewImage("Line", b, UiArt.Solid(), new Color(0.95f, 0.8f, 0.45f, 0.5f));
        At(line.rectTransform, 0f, 315f, 1480f, 3f);

        BuildCards(b);
        BuildDetail(b);

        Label(b, "[← ↑ ↓ →]  ELEGIR        [ENTER]  COMPRAR        [ESC]  SALIR", 20f, Muted, 0f, -428f, 1400f, 30f);
    }

    void BuildCards(Transform board)
    {
        const float cardW = 280f, cardH = 300f, gap = 24f;
        float gridWidth = Columns * cardW + (Columns - 1) * gap;
        float startX = -800f + 60f + gridWidth * 0.5f;

        for (int i = 0; i < Upgrades.All.Length; i++)
        {
            UpgradeDef def = Upgrades.All[i];
            int col = i % Columns;
            int row = i / Columns;
            float x = startX + (col - (Columns - 1) * 0.5f) * (cardW + gap);
            float y = 90f - row * (cardH + 30f);

            Card card = new Card { def = def };

            Button button = UiKit.NewButton("Card_" + def.id, board, new Vector2(cardW, cardH), out Image background);
            At((RectTransform)button.transform, x, y, cardW, cardH);
            card.rect = (RectTransform)button.transform;
            card.background = background;

            int index = i;
            button.onClick.AddListener(() => OnCardClicked(index));
            CardHover hover = button.gameObject.AddComponent<CardHover>();
            hover.onEnter = () => Select(index);

            Image icon = UiKit.NewImage("Icon", button.transform, ItemIcons.Get(def.icon), Color.white);
            At(icon.rectTransform, 0f, 62f, 128f, 128f);

            TextMeshProUGUI name = Label(button.transform, def.name, 22f, Color.white, 0f, -42f, cardW - 16f, 32f);
            name.enableAutoSizing = true;
            name.fontSizeMax = 22f;
            name.fontSizeMin = 14f;

            // Tres casillas de nivel.
            card.pips = new Image[def.MaxLevel];
            float pipSpan = (def.MaxLevel - 1) * 34f;
            for (int p = 0; p < def.MaxLevel; p++)
            {
                Image border = UiKit.NewImage("PipBorder", button.transform, UiArt.Solid(), CavePalette.Ink);
                At(border.rectTransform, -pipSpan * 0.5f + p * 34f, -84f, 26f, 18f);
                card.pips[p] = UiKit.NewImage("Pip", border.transform, UiArt.Solid(), CavePalette.RockDeep);
                UiKit.Stretch(card.pips[p].rectTransform, 3f);
            }

            card.coin = UiKit.NewImage("Coin", button.transform, ItemIcons.Get("coin"), Color.white);
            At(card.coin.rectTransform, -52f, -118f, 30f, 30f);
            card.cost = Label(button.transform, "", 26f, CavePalette.TorchHot, 14f, -118f, 170f, 36f, TextAlignmentOptions.Left);

            card.outline = UiKit.NewImage("Selection", button.transform, UiArt.Outline(), CavePalette.TorchHot, Image.Type.Sliced);
            UiKit.Stretch(card.outline.rectTransform, -4f);
            card.outline.pixelsPerUnitMultiplier = 0.6f;

            cards.Add(card);
        }
    }

    void BuildDetail(Transform board)
    {
        Image panel = UiKit.NewImage("Detail", board, UiArt.Panel(), new Color(0.85f, 0.85f, 0.95f), Image.Type.Sliced);
        At(panel.rectTransform, 440f, -20f, 560f, 700f);
        Transform d = panel.transform;

        detailIcon = UiKit.NewImage("Icon", d, ItemIcons.Get("lantern"), Color.white);
        At(detailIcon.rectTransform, 0f, 255f, 160f, 160f);

        detailName = Label(d, "", 38f, CavePalette.Torch, 0f, 140f, 520f, 54f);
        detailName.enableAutoSizing = true;
        detailName.fontSizeMax = 38f;
        detailName.fontSizeMin = 22f;

        detailDescription = Label(d, "", 18f, Color.white, 0f, 55f, 500f, 100f, TextAlignmentOptions.Top);
        detailDescription.textWrappingMode = TextWrappingModes.Normal;

        detailNow = Label(d, "", 20f, Muted, 0f, -25f, 520f, 30f);
        detailNow.enableAutoSizing = true;
        detailNow.fontSizeMax = 20f;
        detailNow.fontSizeMin = 13f;
        detailNext = Label(d, "", 22f, new Color(0.5f, 0.95f, 0.7f), 0f, -62f, 520f, 32f);
        detailNext.enableAutoSizing = true;
        detailNext.fontSizeMax = 22f;
        detailNext.fontSizeMin = 13f;

        detailCoin = UiKit.NewImage("Coin", d, ItemIcons.Get("coin"), Color.white);
        At(detailCoin.rectTransform, -90f, -125f, 40f, 40f);
        detailCost = Label(d, "", 34f, CavePalette.TorchHot, 30f, -125f, 240f, 48f, TextAlignmentOptions.Left);

        buyButton = UiKit.NewButton("Buy", d, new Vector2(400f, 84f), out buyBackground);
        At((RectTransform)buyButton.transform, 0f, -210f, 400f, 84f);
        buyButton.onClick.AddListener(TryBuySelected);
        buyLabel = Label(buyButton.transform, "COMPRAR", 30f, Color.white, 0f, 0f, 380f, 50f);

        Image quote = UiKit.NewImage("Quote", d, UiArt.Solid(), new Color(0f, 0f, 0f, 0.35f));
        At(quote.rectTransform, 0f, -300f, 520f, 84f);
        brunoLine = Label(quote.transform, "", 17f, new Color(0.95f, 0.9f, 0.75f), 0f, 0f, 496f, 76f);
        brunoLine.textWrappingMode = TextWrappingModes.Normal;
    }

    // --- Apertura y cierre -------------------------------------------------------------------------

    public void Open()
    {
        if (IsOpen) return;

        EnsureEventSystem();

        IsOpen = true;
        openedAt = Time.unscaledTime;
        selected = 0;
        root.gameObject.SetActive(true);
        group.alpha = 0f;
        brunoLine.text = "BRUNO:  “¿QUÉ TE FALTA PARA BAJAR, CHATARRITA?”";

        // Tika se queda quieto mientras compra.
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        lockedMovement = player != null ? player.GetComponent<PlayerMovement>() : null;
        movementWasEnabled = lockedMovement != null && lockedMovement.enabled;
        if (lockedMovement != null) lockedMovement.enabled = false;

        Refresh();
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        root.gameObject.SetActive(false);

        if (lockedMovement != null && movementWasEnabled) lockedMovement.enabled = true;
        lockedMovement = null;
    }

    void OnDestroy()
    {
        if (IsOpen)
        {
            IsOpen = false;
            if (lockedMovement != null && movementWasEnabled) lockedMovement.enabled = true;
        }
    }

    // La ciudad no tenia EventSystem: sin el, los botones no reciben el mouse.
    static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;

        GameObject es = new GameObject("EventSystem", typeof(EventSystem));
        UnityEngine.InputSystem.UI.InputSystemUIInputModule module = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        module.AssignDefaultActions();
    }

    // --- Interaccion -------------------------------------------------------------------------------

    void Update()
    {
        if (!IsOpen) return;

        group.alpha = Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.15f);

        // Se ignora la tecla con la que se abrio la tienda.
        if (Time.unscaledTime - openedAt > 0.2f) ReadKeys();

        Refresh();
    }

    void ReadKeys()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return;

        if (k.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        int count = cards.Count;
        if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Select(Mathf.Max(0, selected - 1));
        if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Select(Mathf.Min(count - 1, selected + 1));
        if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) Select(Mathf.Max(0, selected - Columns));
        if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) Select(Mathf.Min(count - 1, selected + Columns));

        if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) TryBuySelected();
    }

    void Select(int index)
    {
        selected = Mathf.Clamp(index, 0, cards.Count - 1);
    }

    // Un clic selecciona; un segundo clic sobre la tarjeta ya seleccionada compra.
    void OnCardClicked(int index)
    {
        if (selected == index) TryBuySelected();
        else Select(index);
    }

    void TryBuySelected()
    {
        UpgradeDef def = cards[selected].def;

        switch (Upgrades.TryBuy(def))
        {
            case Upgrades.BuyResult.Bought:
                brunoLine.text = "BRUNO:  “" + BoughtLines[UnityEngine.Random.Range(0, BoughtLines.Length)] + "”";
                popIndex = selected;
                popUntil = Time.unscaledTime + 0.35f;
                if (onToast != null) onToast(def.name + " NIVEL " + Upgrades.Level(def));
                if (AudioManager.Instance != null) AudioManager.Instance.PlayClickSound();
                break;
            case Upgrades.BuyResult.NotEnoughMoney:
                brunoLine.text = "BRUNO:  “SIN PINES NO HAY TRATO. VENDE MÁS CARTUCHOS Y VUELVE.”";
                break;
            default:
                brunoLine.text = "BRUNO:  “ESA YA LA TIENES AL MÁXIMO. MEJOR NO SE PUEDE.”";
                break;
        }
    }

    // --- Dibujo ------------------------------------------------------------------------------------

    void Refresh()
    {
        int money = GameState.Money;
        moneyLabel.text = money.ToString();

        for (int i = 0; i < cards.Count; i++)
        {
            Card card = cards[i];
            int level = Upgrades.Level(card.def);
            int cost = Upgrades.NextCost(card.def);
            bool isSelected = i == selected;

            for (int p = 0; p < card.pips.Length; p++)
            {
                card.pips[p].color = p < level ? CavePalette.Torch : CavePalette.RockDeep;
            }

            if (cost < 0)
            {
                card.cost.text = "MÁX";
                card.cost.color = Gold;
                card.coin.enabled = false;
            }
            else
            {
                card.cost.text = cost.ToString();
                card.cost.color = money >= cost ? CavePalette.TorchHot : Bad;
                card.coin.enabled = true;
            }

            card.outline.enabled = isSelected;
            card.background.color = isSelected ? new Color(1f, 0.9f, 0.62f) : Color.white;

            float pop = i == popIndex && Time.unscaledTime < popUntil ? 1f + 0.12f * Mathf.Sin((popUntil - Time.unscaledTime) / 0.35f * Mathf.PI) : 1f;
            card.rect.localScale = Vector3.one * (isSelected ? 1.04f * pop : pop);
        }

        RefreshDetail(cards[selected].def, money);
    }

    void RefreshDetail(UpgradeDef def, int money)
    {
        int level = Upgrades.Level(def);
        int cost = Upgrades.NextCost(def);

        detailIcon.sprite = ItemIcons.Get(def.icon);
        detailName.text = def.name + "   NIV " + level + "/" + def.MaxLevel;
        detailDescription.text = def.description;
        detailNow.text = "AHORA:  " + def.effect(level);

        if (cost < 0)
        {
            detailNext.text = "NIVEL MÁXIMO ALCANZADO";
            detailNext.color = Gold;
            detailCost.text = "";
            detailCoin.enabled = false;
            buyLabel.text = "AL MÁXIMO";
            buyButton.interactable = false;
            return;
        }

        bool affordable = money >= cost;
        detailNext.text = "SIGUIENTE:  " + def.effect(level + 1);
        detailNext.color = new Color(0.5f, 0.95f, 0.7f);
        detailCost.text = cost.ToString();
        detailCost.color = affordable ? CavePalette.TorchHot : Bad;
        detailCoin.enabled = true;
        buyLabel.text = affordable ? "COMPRAR  [ENTER]" : "FALTAN " + (cost - money);
        buyBackground.color = affordable ? Gold : Color.white;
        buyButton.interactable = true;
    }
}

// Selecciona la tarjeta al pasar el mouse por encima.
public class CardHover : MonoBehaviour, IPointerEnterHandler
{
    public Action onEnter;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (onEnter != null) onEnter();
    }
}
