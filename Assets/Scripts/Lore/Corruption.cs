using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// La energia antigua que se mete en el sistema de Tika. Sube con la profundidad, con cada pulso del Motor y con los
// productos de contrabando. A mas corrupcion, mas fallos en pantalla; desde 70 hace mas ruido al andar; al llegar
// a 100 el sistema se apaga un instante (pierde vida) y se reinicia en 60.
public static class Corruption
{
    public static float Value { get; private set; }

    public static float NoiseFactor { get { return Value >= 70f ? 1.35f : 1f; } }

    public static void Reset(float start)
    {
        Value = Mathf.Clamp(start, 0f, 90f);
    }

    public static void Add(float amount)
    {
        Value = Mathf.Clamp(Value + amount, 0f, 100f);
    }
}

public class CorruptionFx : MonoBehaviour
{
    const float Overload = 60f;

    static readonly Color Violet = new Color(0.72f, 0.36f, 1f);

    GameObject row;
    Image fill;
    RectTransform glitchRoot;
    readonly List<Image> bars = new List<Image>();
    float nextGlitch;
    float glitchUntil;

    void Start()
    {
        BuildBar();
        BuildOverlay();
        nextGlitch = Time.time + 3f;
    }

    void BuildBar()
    {
        if (Minimap.Instance == null) return;

        RectTransform hud = (RectTransform)Minimap.Instance.transform.parent;

        Image back = UiKit.NewImage("CorruptionRow", hud, UiArt.Panel(), new Color(1f, 1f, 1f, 0.92f), Image.Type.Sliced);
        UiKit.Place(back.rectTransform, Vector2.zero, new Vector2(40f, 368f), new Vector2(350f, 52f));
        row = back.gameObject;

        Image icon = UiKit.NewImage("Icon", back.transform, ItemIcons.Get("corrupt"), Color.white);
        icon.preserveAspect = true;
        UiKit.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(36f, 36f));

        Image track = UiKit.NewImage("Track", back.transform, UiArt.Solid(), CavePalette.Ink);
        UiKit.Place(track.rectTransform, new Vector2(0f, 0.5f), new Vector2(70f, 0f), new Vector2(262f, 14f));
        track.rectTransform.pivot = new Vector2(0f, 0.5f);

        fill = UiKit.NewImage("Fill", track.transform, UiArt.Solid(), Violet);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        UiKit.Stretch(fill.rectTransform, 2f);

        row.SetActive(false);
    }

    void BuildOverlay()
    {
        GameObject go = new GameObject("Glitch Canvas", typeof(Canvas));
        go.transform.SetParent(transform, false);

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 15;
        glitchRoot = (RectTransform)go.transform;

        for (int i = 0; i < 14; i++)
        {
            Image bar = UiKit.NewImage("Bar" + i, glitchRoot, UiArt.Solid(), Color.clear);
            bar.raycastTarget = false;
            bar.enabled = false;
            bars.Add(bar);
        }
    }

    void Update()
    {
        if (Time.timeScale == 0f)
        {
            HideGlitch();
            return;
        }

        Corruption.Add(Levels.Current.corruptionRate * Time.deltaTime);
        float value = Corruption.Value;

        if (value >= 100f)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            PlayerHealth health = player != null ? player.GetComponent<PlayerHealth>() : null;
            if (health != null) health.TakeDamage(1, "La corrupción apagó a TIKA");
            Corruption.Add(Overload - 100f);
            CaveCamera.Shake(1f);
            Glitch(1f);
            glitchUntil = Time.time + 0.6f;
            ToolsHud.Toast("SOBRECARGA DE CORRUPCIÓN");
        }

        if (row != null)
        {
            row.SetActive(value >= 1f);
            fill.fillAmount = value / 100f;
            fill.color = value >= 70f ? Color.Lerp(Violet, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 9f)) : Violet;
        }

        if (Time.time >= glitchUntil) HideGlitch();

        // Fallos visuales: raros al principio, constantes cerca del limite.
        if (value >= 35f && Time.time >= nextGlitch)
        {
            float level = Mathf.InverseLerp(35f, 100f, value);
            nextGlitch = Time.time + Mathf.Lerp(8f, 1.5f, level) * Random.Range(0.7f, 1.3f);
            glitchUntil = Time.time + 0.08f + level * 0.1f;
            Glitch(level);
        }
    }

    void Glitch(float level)
    {
        Rect area = glitchRoot.rect;
        int count = Mathf.Min(bars.Count, 2 + Mathf.RoundToInt(level * 7f));

        for (int i = 0; i < bars.Count; i++)
        {
            bars[i].enabled = i < count;
            if (i >= count) continue;

            RectTransform r = bars[i].rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(Random.Range(0.1f, 0.7f) * area.width, Random.Range(2f, 3f + 9f * level));
            r.anchoredPosition = new Vector2(Random.Range(-0.3f, 0.3f) * area.width, Random.Range(-0.5f, 0.5f) * area.height);

            Color c = i % 3 == 0 ? new Color(0.3f, 1f, 0.95f) : i % 3 == 1 ? Violet : new Color(1f, 0.25f, 0.5f);
            c.a = Random.Range(0.1f, 0.26f);
            bars[i].color = c;
        }
    }

    void HideGlitch()
    {
        foreach (Image bar in bars) bar.enabled = false;
    }
}
