using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Final del juego: se muestra al cumplir la meta del ultimo nivel.
public class VictoryScreen : MonoBehaviour
{
    Action onClose;
    CanvasGroup group;
    float openedAt;
    bool closed;

    public static void Show(float score, int landmarks, Action onClose)
    {
        GameObject go = new GameObject("Victory Canvas", typeof(Canvas), typeof(CanvasScaler));
        VictoryScreen screen = go.AddComponent<VictoryScreen>();
        screen.onClose = onClose;
        screen.Build(go, score, landmarks);
        Sfx.Play(Sfx.Victory);
    }

    void Build(GameObject go, float score, int landmarks)
    {
        openedAt = Time.unscaledTime;

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        group = go.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        RectTransform root = (RectTransform)go.transform;
        Image veil = UiKit.NewImage("Veil", root, UiArt.Solid(), new Color(0.02f, 0.015f, 0.05f, 1f));
        UiKit.Stretch(veil.rectTransform);

        Label(root, "EL MAPA ESTÁ COMPLETO", 82f, CavePalette.Torch, 300f, 1700f, 120f);
        Label(root, "LA SEÑAL VENÍA DEL MOTOR GEOLÓGICO. TIKA ENCONTRÓ LO QUE QUEDA DE SU DIOS.", 30f, new Color(0.9f, 0.88f, 1f), 200f, 1500f, 44f);

        Image line = UiKit.NewImage("Line", root, UiArt.Solid(), CavePalette.Torch);
        At(line.rectTransform, 150f, 760f, 3f);

        Label(root, "ÚLTIMO MAPA: " + score.ToString("F1") + " % DE PRECISIÓN  ·  " + landmarks + " PUNTOS DE REFERENCIA", 28f, Color.white, 80f, 1600f, 40f);
        Label(root, "EXPEDICIONES: " + GameState.Expeditions + "     MEJOR PRECISIÓN: " + GameState.BestScore + " %     PINES: " + GameState.Money, 24f,
            new Color(0.75f, 0.72f, 0.9f), 20f, 1600f, 36f);

        float y = -80f;
        foreach (LevelDef level in Levels.All)
        {
            Label(root, "NIVEL " + level.number + " · " + level.name, 26f, CavePalette.TorchHot, y, 1500f, 36f);
            Label(root, level.techniques, 18f, new Color(0.8f, 0.78f, 0.95f), y - 32f, 1700f, 28f);
            y -= 90f;
        }

        Label(root, "[ENTER]  VOLVER AL CAMPAMENTO", 26f, Color.white, -420f, 1200f, 36f);
    }

    static void At(RectTransform r, float y, float w, float h)
    {
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(0f, y);
        r.sizeDelta = new Vector2(w, h);
    }

    void Label(Transform parent, string text, float size, Color color, float y, float w, float h)
    {
        TextMeshProUGUI t = UiKit.NewText("Text", parent, text, size, color);
        At(t.rectTransform, y, w, h);
    }

    void Update()
    {
        if (closed) return;

        float t = Time.unscaledTime - openedAt;
        group.alpha = Mathf.Clamp01(t / 0.8f);

        Keyboard k = Keyboard.current;
        if (t < 1.2f || k == null) return;

        if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
        {
            closed = true;
            Destroy(gameObject);
            if (onClose != null) onClose();
        }
    }
}
