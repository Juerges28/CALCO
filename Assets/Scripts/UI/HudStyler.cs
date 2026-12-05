using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Acabado del HUD sin tocar la escena: marco para el minimapa, brujula con sprite, barra de vida y ayuda de controles.
public class HudStyler : MonoBehaviour
{
    public float hintSeconds = 12f;

    TextMeshProUGUI hint;
    float hintStart;

    void Start()
    {
        if (Minimap.Instance == null) return;

        Canvas canvas = Minimap.Instance.GetComponentInParent<Canvas>().rootCanvas;
        ConfigureScaler(canvas);

        RectTransform hud = (RectTransform)Minimap.Instance.transform.parent;
        StyleMinimap(hud);
        StyleCompass();
        BuildHealth(hud);
        BuildHint(hud);
    }

    // El Canvas estaba en "Constant Pixel Size": las posiciones del HUD estan pensadas para 1920x1080.
    void ConfigureScaler(Canvas canvas)
    {
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) return;

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    void StyleMinimap(RectTransform hud)
    {
        RectTransform map = (RectTransform)Minimap.Instance.transform;
        const float pad = 18f;

        // Fondo oscuro detras del mapa, hermano del minimapa para no depender del orden de sus hijos.
        Image back = UiKit.NewImage("MinimapBackdrop", hud, UiArt.Solid(), new Color(0.05f, 0.04f, 0.08f, 0.9f));
        RectTransform backRect = back.rectTransform;
        backRect.anchorMin = map.anchorMin;
        backRect.anchorMax = map.anchorMax;
        backRect.pivot = map.pivot;
        backRect.anchoredPosition = map.anchoredPosition;
        backRect.sizeDelta = map.sizeDelta + Vector2.one * pad * 2f;
        backRect.SetSiblingIndex(map.GetSiblingIndex());

        Image frame = UiKit.NewImage("MinimapFrame", map, UiArt.Frame(), Color.white, Image.Type.Sliced);
        frame.pixelsPerUnitMultiplier = 1.5f;
        frame.rectTransform.anchorMin = Vector2.zero;
        frame.rectTransform.anchorMax = Vector2.one;
        frame.rectTransform.offsetMin = new Vector2(-pad, -pad);
        frame.rectTransform.offsetMax = new Vector2(pad, pad);
        frame.rectTransform.SetAsLastSibling();
    }

    void StyleCompass()
    {
        Compass compass = FindFirstObjectByType<Compass>();
        if (compass == null) return;

        Image dial = compass.GetComponent<Image>();
        if (dial != null)
        {
            if (dial.sprite == null) dial.sprite = UiArt.CompassDial();
            dial.preserveAspect = true;
            dial.raycastTarget = false;
        }

        if (compass.needle != null)
        {
            Image needle = compass.needle.GetComponent<Image>();
            if (needle != null)
            {
                if (needle.sprite == null) needle.sprite = UiArt.CompassNeedle();
                needle.preserveAspect = true;
                needle.raycastTarget = false;
            }
        }
    }

    void BuildHealth(RectTransform hud)
    {
        Image image = UiKit.NewImage("Health", hud, null, Color.white);
        UiKit.Place(image.rectTransform, Vector2.zero, new Vector2(40f, 40f), new Vector2(350f, 100f));
        image.preserveAspect = true;

        Sprite[] frames = Resources.LoadAll<Sprite>("UI/TIKAhealth");
        Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));

        HudHealth health = image.gameObject.AddComponent<HudHealth>();
        health.image = image;
        health.frames = frames;
        health.Init();
    }

    void BuildHint(RectTransform hud)
    {
        hint = UiKit.NewText("ControlsHint", hud, "[Q/E] CÁMARA    [F] SONAR    [CLIC DER] BOBINA    [SHIFT] SIGILO    [M] MAPA    [ESC] PAUSA", 22f,
            new Color(0.85f, 0.82f, 0.95f, 1f));
        UiKit.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1460f, 36f));
        hintStart = Time.unscaledTime;
    }

    void Update()
    {
        if (hint == null) return;

        float t = Time.unscaledTime - hintStart;
        float alpha = t < hintSeconds - 2f ? 1f : Mathf.Clamp01((hintSeconds - t) / 2f);

        Color c = hint.color;
        c.a = alpha * 0.9f;
        hint.color = c;

        if (t >= hintSeconds)
        {
            Destroy(hint.gameObject);
            hint = null;
        }
    }
}

// Retrato con barra de vida (TIKAhealth.png: 6 cuadros, del lleno al vacio).
public class HudHealth : MonoBehaviour
{
    public Image image;
    public Sprite[] frames;

    public void Init()
    {
        if (frames == null || frames.Length == 0)
        {
            image.enabled = false;
            return;
        }

        image.sprite = frames[0];
    }

    void OnEnable()
    {
        PlayerHealth.HealthChanged += Refresh;
    }

    void OnDisable()
    {
        PlayerHealth.HealthChanged -= Refresh;
    }

    void Refresh(int health, int maxHealth)
    {
        if (frames == null || frames.Length == 0 || maxHealth <= 0) return;

        float lost = 1f - Mathf.Clamp01((float)health / maxHealth);
        int index = Mathf.Clamp(Mathf.RoundToInt(lost * (frames.Length - 1)), 0, frames.Length - 1);
        image.sprite = frames[index];
    }
}
