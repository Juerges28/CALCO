using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Herramientas de Tika en el HUD de la cueva (abajo a la izquierda, sobre la vida): sonar con su barra de carga
// y contador de piedras.
public class ToolsHud : MonoBehaviour
{
    Image sonarFill;
    TextMeshProUGUI sonarLabel;
    readonly Image[] slots = new Image[Backpack.Slots];
    readonly Image[] plateBlocks = new Image[Backpack.Slots / Backpack.PlateSlots];
    TextMeshProUGUI goldLabel;
    TextMeshProUGUI mineralLabel;
    float rocksPulse;

    static ToolsHud instance;
    TextMeshProUGUI toastText;
    float toastUntil;

    Image alertFill;
    TextMeshProUGUI alertLabel;
    RectTransform alertRect;

    void Start()
    {
        if (Minimap.Instance == null) return;

        instance = this;

        RectTransform hud = (RectTransform)Minimap.Instance.transform.parent;
        BuildSonar(hud);
        BuildRocks(hud);
        BuildLoot(hud);
        BuildAlert(hud);
        BuildToast(hud);

        RockInventory.Changed += OnRocksChanged;
        Backpack.Changed += OnRocksChanged;
        RefreshRocks();
    }

    void OnDestroy()
    {
        RockInventory.Changed -= OnRocksChanged;
        Backpack.Changed -= OnRocksChanged;
        if (instance == this) instance = null;
    }

    // Aviso breve en el centro de la pantalla (altares, alerta de la cueva...).
    public static void Toast(string text)
    {
        if (instance == null || instance.toastText == null) return;

        instance.toastText.text = text;
        instance.toastUntil = Time.unscaledTime + 3.2f;
    }

    void BuildToast(RectTransform hud)
    {
        toastText = UiKit.NewText("Toast", hud, "", 34f, CavePalette.TorchHot);
        UiKit.Place(toastText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 262f), new Vector2(1500f, 50f));
        toastText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        toastText.alpha = 0f;
    }

    // Barra de alerta de la cueva (arriba al centro).
    void BuildAlert(RectTransform hud)
    {
        Image back = UiKit.NewImage("AlertPanel", hud, UiArt.Panel(), new Color(1f, 1f, 1f, 0.92f), Image.Type.Sliced);
        UiKit.Place(back.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(520f, 66f));
        alertRect = back.rectTransform;

        alertLabel = UiKit.NewText("Label", back.transform, "ALERTA: TRANQUILA", 20f, Color.white);
        UiKit.Place(alertLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(480f, 26f));
        alertLabel.rectTransform.pivot = new Vector2(0.5f, 1f);

        Image track = UiKit.NewImage("Track", back.transform, UiArt.Solid(), CavePalette.Ink);
        UiKit.Place(track.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(480f, 14f));
        track.rectTransform.pivot = new Vector2(0.5f, 0f);

        alertFill = UiKit.NewImage("Fill", track.transform, UiArt.Solid(), new Color(0.5f, 0.9f, 0.6f));
        alertFill.type = Image.Type.Filled;
        alertFill.fillMethod = Image.FillMethod.Horizontal;
        UiKit.Stretch(alertFill.rectTransform, 2f);
    }

    RectTransform Row(RectTransform hud, string name, float y, string icon, out Image iconImage)
    {
        Image back = UiKit.NewImage(name, hud, UiArt.Panel(), new Color(1f, 1f, 1f, 0.92f), Image.Type.Sliced);
        UiKit.Place(back.rectTransform, Vector2.zero, new Vector2(40f, y), new Vector2(350f, 64f));

        iconImage = UiKit.NewImage("Icon", back.transform, ItemIcons.Get(icon), Color.white);
        UiKit.Place(iconImage.rectTransform, new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(44f, 44f));
        return back.rectTransform;
    }

    void BuildSonar(RectTransform hud)
    {
        RectTransform row = Row(hud, "SonarRow", 152f, "sonar", out Image icon);

        sonarLabel = UiKit.NewText("Label", row, "SONAR  [F]", 19f, Color.white, TextAlignmentOptions.Left);
        UiKit.Place(sonarLabel.rectTransform, new Vector2(0f, 1f), new Vector2(70f, -8f), new Vector2(260f, 26f));

        Image track = UiKit.NewImage("Track", row, UiArt.Solid(), CavePalette.Ink);
        UiKit.Place(track.rectTransform, new Vector2(0f, 0f), new Vector2(70f, 12f), new Vector2(262f, 14f));

        sonarFill = UiKit.NewImage("Fill", track.transform, UiArt.Solid(), new Color(0.45f, 0.9f, 1f));
        sonarFill.type = Image.Type.Filled;
        sonarFill.fillMethod = Image.FillMethod.Horizontal;
        UiKit.Stretch(sonarFill.rectTransform, 2f);
    }

    // La mochila: diez casillas. Cobre = bobina, bloque azul de cuatro = placa de silicio.
    void BuildRocks(RectTransform hud)
    {
        RectTransform row = Row(hud, "RocksRow", 224f, "rockbag", out Image icon);

        for (int i = 0; i < slots.Length; i++)
        {
            Image back = UiKit.NewImage("Slot" + i, row, UiArt.Solid(), CavePalette.Ink);
            UiKit.Place(back.rectTransform, new Vector2(0f, 0.5f), new Vector2(66f + i * 27f, 0f), new Vector2(25f, 32f));
            slots[i] = UiKit.NewImage("Fill", back.transform, UiArt.Solid(), Color.clear);
            UiKit.Stretch(slots[i].rectTransform, 3f);
        }

        for (int i = 0; i < plateBlocks.Length; i++)
        {
            plateBlocks[i] = UiKit.NewImage("Plate" + i, row, UiArt.Solid(), new Color(0.18f, 0.45f, 0.62f));
            UiKit.Place(plateBlocks[i].rectTransform, new Vector2(0f, 0.5f),
                new Vector2(68f + i * Backpack.PlateSlots * 27f, 0f), new Vector2(Backpack.PlateSlots * 27f - 6f, 28f));

            Image art = UiKit.NewImage("Icon", plateBlocks[i].transform, ItemIcons.Get("plate"), Color.white);
            art.preserveAspect = true;
            UiKit.Stretch(art.rectTransform, 1f);
        }
    }

    // Lo recogido en esta bajada: pines de oro y minerales marcados.
    void BuildLoot(RectTransform hud)
    {
        RectTransform row = Row(hud, "LootRow", 296f, "coin", out Image icon);

        goldLabel = UiKit.NewText("Gold", row, "0", 28f, CavePalette.TorchHot, TextAlignmentOptions.Left);
        goldLabel.font = UiKit.NumberFont;
        UiKit.Place(goldLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(70f, 0f), new Vector2(100f, 36f));

        Image mineral = UiKit.NewImage("MineralIcon", row, ItemIcons.Get("mineral"), Color.white);
        mineral.preserveAspect = true;
        UiKit.Place(mineral.rectTransform, new Vector2(0f, 0.5f), new Vector2(180f, 0f), new Vector2(44f, 44f));

        mineralLabel = UiKit.NewText("Minerals", row, "0", 28f, new Color(0.5f, 1f, 0.75f), TextAlignmentOptions.Left);
        mineralLabel.font = UiKit.NumberFont;
        UiKit.Place(mineralLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(236f, 0f), new Vector2(100f, 36f));
    }

    void OnRocksChanged()
    {
        rocksPulse = 1f;
        RefreshRocks();
    }

    void RefreshRocks()
    {
        if (slots[0] == null) return;

        int taken = Backpack.Plates * Backpack.PlateSlots;
        for (int i = 0; i < slots.Length; i++)
        {
            bool coil = i >= taken && i < taken + RockInventory.Count;
            slots[i].color = coil ? new Color(0.9f, 0.62f, 0.38f) : new Color(1f, 1f, 1f, 0.07f);
        }

        for (int i = 0; i < plateBlocks.Length; i++) plateBlocks[i].gameObject.SetActive(i < Backpack.Plates);

        goldLabel.text = Backpack.GoldPins.ToString();
        mineralLabel.text = Backpack.Minerals + "/" + MineralVein.All.Count;
    }

    void Update()
    {
        SonarController sonar = SonarController.Instance;

        if (sonarFill != null && sonar != null)
        {
            // Con cargas la barra muestra la espera entre pulsos; sin ellas, el avance de exploracion que da la proxima.
            bool empty = sonar.Charges <= 0;
            float ready = empty ? sonar.ExploreProgress01 : sonar.Ready01;
            bool usable = sonar.IsReady;
            sonarFill.fillAmount = ready;
            sonarFill.color = usable ? new Color(0.45f, 0.9f, 1f) : empty ? new Color(1f, 0.6f, 0.3f) : new Color(0.35f, 0.5f, 0.6f);
            sonarLabel.text = empty ? "SONAR 0/" + sonar.MaxCharges + "  EXPLORA" : "SONAR " + sonar.Charges + "/" + sonar.MaxCharges + "  [F]";
            sonarLabel.color = usable ? Color.white : new Color(0.7f, 0.72f, 0.85f);
        }

        if (toastText != null)
        {
            float remaining = toastUntil - Time.unscaledTime;
            toastText.alpha = Mathf.Clamp01(remaining / 0.6f);
        }

        AlertSystem alert = AlertSystem.Instance;
        if (alert != null && alertFill != null)
        {
            alertFill.fillAmount = alert.Normalized;
            alertFill.color = Color.Lerp(new Color(0.5f, 0.9f, 0.6f), new Color(1f, 0.3f, 0.25f), alert.Normalized);
            alertLabel.text = "ALERTA: " + AlertSystem.StageNames[alert.Stage];

            // Parpadeo al subir de etapa.
            float since = Time.time - alert.StageChangedAt;
            float flash = since < 1.5f ? Mathf.Abs(Mathf.Sin(since * 8f)) : 0f;
            alertLabel.color = Color.Lerp(Color.white, new Color(1f, 0.4f, 0.35f), flash);
        }

        if (slots[0] != null)
        {
            rocksPulse = Mathf.MoveTowards(rocksPulse, 0f, Time.unscaledDeltaTime * 2f);
            slots[0].transform.parent.parent.localScale = Vector3.one * (1f + 0.05f * rocksPulse);
            mineralLabel.text = Backpack.Minerals + "/" + MineralVein.All.Count;
        }
    }
}
