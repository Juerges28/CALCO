using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Objetivo de la expedicion, con iconos en vez de parrafos: nivel, los tres puntos de referencia (apagado = sin
// hallar, dorado = hallado, verde = incluido en el mapa), la meta de precision y la flecha hacia la salida.
public class ObjectiveHud : MonoBehaviour
{
    RectTransform hud;

    readonly Image[] slots = new Image[3];
    readonly Image[] slotFrames = new Image[3];
    readonly Image[] checks = new Image[3];

    RectTransform marker;
    RectTransform arrow;
    Image arrowImage;
    TextMeshProUGUI markerLabel;
    CanvasGroup markerGroup;

    void Start()
    {
        if (Minimap.Instance == null) return;

        hud = (RectTransform)Minimap.Instance.transform.parent;
        BuildObjective();
        BuildMarker();
    }

    void BuildObjective()
    {
        LevelDef level = Levels.Current;

        Image panel = UiKit.NewImage("ObjectivePanel", hud, UiArt.Panel(), new Color(1f, 1f, 1f, 0.92f), Image.Type.Sliced);
        UiKit.Place(panel.rectTransform, new Vector2(0f, 1f), new Vector2(32f, -32f), new Vector2(360f, 176f));

        TextMeshProUGUI title = UiKit.NewText("Title", panel.transform, "NIVEL " + level.number, 26f, CavePalette.Torch, TextAlignmentOptions.Left);
        UiKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(22f, -14f), new Vector2(180f, 34f));

        // Meta de precision: estrella + porcentaje.
        Image star = UiKit.NewImage("Star", panel.transform, UiArt.Star(), new Color(1f, 0.8f, 0.2f));
        UiKit.Place(star.rectTransform, new Vector2(1f, 1f), new Vector2(-122f, -14f), new Vector2(34f, 34f));
        star.preserveAspect = true;

        TextMeshProUGUI goal = UiKit.NewText("Goal", panel.transform, Mathf.RoundToInt(level.requiredScore) + "%", 28f, Color.white, TextAlignmentOptions.Left);
        UiKit.Place(goal.rectTransform, new Vector2(1f, 1f), new Vector2(-22f, -14f), new Vector2(92f, 34f));
        goal.font = UiKit.NumberFont;

        // Tres monumentos. Los que el nivel exige llevan marco dorado.
        for (int i = 0; i < 3; i++)
        {
            Image frame = UiKit.NewImage("Slot" + i, panel.transform, UiArt.Solid(), CavePalette.Ink);
            UiKit.Place(frame.rectTransform, new Vector2(0f, 1f), new Vector2(22f + i * 108f, -58f), new Vector2(98f, 98f));
            slotFrames[i] = frame;

            Image inner = UiKit.NewImage("Inner", frame.transform, UiArt.Solid(), new Color(0.12f, 0.1f, 0.2f));
            UiKit.Stretch(inner.rectTransform, 4f);

            slots[i] = UiKit.NewImage("Icon", frame.transform, Landmark.Icon(i), Color.white);
            slots[i].preserveAspect = true;
            UiKit.Stretch(slots[i].rectTransform, 12f);

            checks[i] = UiKit.NewImage("Check", frame.transform, Landmark.CheckArt(), Landmark.Done);
            checks[i].preserveAspect = true;
            RectTransform c = checks[i].rectTransform;
            c.anchorMin = new Vector2(0.45f, 0f);
            c.anchorMax = new Vector2(1.08f, 0.55f);
            c.offsetMin = c.offsetMax = Vector2.zero;
        }
    }

    void UpdateSlots()
    {
        int required = Levels.Current.requiredLandmarks;
        int included = 0;
        foreach (Landmark l in Landmark.All)
        {
            if (l.Included) included++;
        }

        for (int i = 0; i < 3; i++)
        {
            Landmark landmark = null;
            foreach (Landmark l in Landmark.All)
            {
                if (l.Kind == i) { landmark = l; break; }
            }

            bool found = landmark != null && landmark.Discovered;
            bool done = landmark != null && landmark.Included;

            slots[i].color = found ? Color.white : new Color(0.28f, 0.26f, 0.4f, 0.9f);
            checks[i].enabled = done;

            // Marco: verde si esta incluido; dorado en tantas casillas como falten para cumplir la meta.
            bool needed = !done && i < 3 && PendingSlot(i) < required - included;
            slotFrames[i].color = done ? Landmark.Done : found || needed ? Landmark.Gold : CavePalette.Ink;
        }
    }

    // Posicion de la casilla i entre las que aun no estan incluidas.
    static int PendingSlot(int kind)
    {
        int position = 0;
        foreach (Landmark l in Landmark.All)
        {
            if (!l.Included && l.Kind < kind) position++;
        }

        return position;
    }

    void BuildMarker()
    {
        marker = UiKit.NewRect("ExitMarker", hud);
        marker.anchorMin = new Vector2(0.5f, 0.5f);
        marker.anchorMax = new Vector2(0.5f, 0.5f);
        marker.pivot = new Vector2(0.5f, 0.5f);
        marker.sizeDelta = new Vector2(120f, 120f);
        markerGroup = marker.gameObject.AddComponent<CanvasGroup>();
        markerGroup.blocksRaycasts = false;
        markerGroup.interactable = false;

        arrowImage = UiKit.NewImage("Arrow", marker, UiArt.ExitArrow(), Color.white);
        arrowImage.SetNativeSize();
        arrow = arrowImage.rectTransform;
        arrow.anchorMin = new Vector2(0.5f, 0.5f);
        arrow.anchorMax = new Vector2(0.5f, 0.5f);
        arrow.pivot = new Vector2(0.5f, 0.5f);
        arrow.anchoredPosition = Vector2.zero;

        markerLabel = UiKit.NewText("Label", marker, "SALIDA", 20f, Color.white);
        markerLabel.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        markerLabel.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        markerLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        markerLabel.rectTransform.sizeDelta = new Vector2(260f, 30f);
    }

    void Update()
    {
        if (hud == null || marker == null) return;

        UpdateSlots();

        ExtractionZone zone = ExtractionZone.Instance;
        Camera cam = Camera.main;

        bool visible = zone != null && cam != null && !UIManager.uiOpen && Time.timeScale > 0f;
        markerGroup.alpha = visible ? 1f : 0f;
        if (!visible) return;

        PlaceMarker(zone, cam);
    }

    float DistanceTo(ExtractionZone zone)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return 0f;

        Vector3 offset = zone.transform.position - player.transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    void PlaceMarker(ExtractionZone zone, Camera cam)
    {
        bool armed = zone.Armed;
        Color color = armed ? Color.Lerp(CavePalette.Daylight, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f))
                            : new Color(0.7f, 0.72f, 0.85f, 0.6f);

        arrowImage.color = color;
        markerLabel.color = color;
        markerLabel.text = armed ? "SALIDA  " + Mathf.RoundToInt(DistanceTo(zone)) + " M" : "SALIDA";

        Vector3 target = zone.transform.position + Vector3.up * 1.5f;
        Vector2 screen = cam.WorldToScreenPoint(target);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, screen, null, out Vector2 local);

        Vector2 half = hud.rect.size * 0.5f;
        const float margin = 90f;
        bool onScreen = Mathf.Abs(local.x) < half.x - margin && Mathf.Abs(local.y) < half.y - margin;

        if (onScreen)
        {
            // Flecha hacia abajo, justo encima de la zona.
            marker.anchoredPosition = local + new Vector2(0f, 70f);
            arrow.localRotation = Quaternion.Euler(0f, 0f, 180f);
            markerLabel.rectTransform.anchoredPosition = new Vector2(0f, 42f);
        }
        else
        {
            // Pegada al borde de la pantalla, apuntando hacia la zona.
            float kx = Mathf.Abs(local.x) > 0.01f ? (half.x - margin) / Mathf.Abs(local.x) : float.MaxValue;
            float ky = Mathf.Abs(local.y) > 0.01f ? (half.y - margin) / Mathf.Abs(local.y) : float.MaxValue;
            float k = Mathf.Min(kx, ky);

            Vector2 edge = local * k;
            if (edge.x < -half.x + 460f && edge.y < -half.y + 460f) edge.y = -half.y + 460f;
            marker.anchoredPosition = edge;
            arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg - 90f);
            markerLabel.rectTransform.anchoredPosition = new Vector2(0f, -42f);
        }
    }
}
