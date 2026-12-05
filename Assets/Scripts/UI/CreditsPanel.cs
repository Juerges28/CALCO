using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ventana de creditos del menu principal: el equipo y los recursos de terceros (todo el audio sale de freesound.org).
// El detalle completo (versiones de licencia y enlaces) esta en CREDITOS.md, para la pagina de itch.io.
public class CreditsPanel : MonoBehaviour
{
    RectTransform window;
    RectTransform panel;
    CanvasGroup group;
    Button closeButton;
    Action onClosed;
    float opacity;
    float target;

    public bool IsOpen { get { return window != null && window.gameObject.activeSelf; } }
    public Button CloseButton { get { return closeButton; } }

    public static CreditsPanel Build(RectTransform canvas, Action onClosed)
    {
        GameObject host = new GameObject("CreditsPanel", typeof(RectTransform));
        host.transform.SetParent(canvas, false);
        CreditsPanel credits = host.AddComponent<CreditsPanel>();
        credits.onClosed = onClosed;
        credits.Create((RectTransform)host.transform);
        return credits;
    }

    void Create(RectTransform host)
    {
        window = host;
        UiKit.Stretch(window);
        window.SetAsLastSibling();
        group = window.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        Image veil = UiKit.NewImage("Fondo oscuro", window, UiArt.Solid(), new Color(0.04f, 0.035f, 0.06f, 0.88f));
        UiKit.Stretch(veil.rectTransform);
        veil.raycastTarget = true;
        Button backdrop = veil.gameObject.AddComponent<Button>();
        backdrop.targetGraphic = veil;
        backdrop.transition = Selectable.Transition.None;
        backdrop.onClick.AddListener(Close);

        panel = UiKit.NewRect("Cartel de creditos", window);
        UiKit.Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1110f, 780f));

        Image frame = UiKit.NewImage("Marco de madera", panel, UiArt.Frame(), Color.white, Image.Type.Sliced);
        UiKit.Stretch(frame.rectTransform);
        frame.raycastTarget = true;

        Image stone = UiKit.NewImage("Panel de piedra", panel, UiArt.Panel(), Color.white, Image.Type.Sliced);
        UiKit.Stretch(stone.rectTransform, 28f);

        TextMeshProUGUI title = UiKit.NewText("Titulo", panel, "CRÉDITOS", 43f, CavePalette.TorchHot, TextAlignmentOptions.TopLeft);
        UiKit.Place(title.rectTransform, Vector2.up, new Vector2(69f, -43f), new Vector2(780f, 58f));

        Image divider = UiKit.NewImage("Separador", panel, UiArt.Solid(), CavePalette.Brass);
        UiKit.Place(divider.rectTransform, Vector2.up, new Vector2(68f, -112f), new Vector2(972f, 3f));

        Button close = UiKit.NewButton("Cerrar", panel, new Vector2(58f, 58f), out Image closeImage);
        closeButton = close;
        UiKit.Place((RectTransform)close.transform, Vector2.up, new Vector2(975f, -47f), new Vector2(58f, 58f));
        closeImage.color = CavePalette.EarthLight;
        TextMeshProUGUI closeLabel = UiKit.NewText("X", close.transform, "X", 32f, CavePalette.TorchHot, TextAlignmentOptions.Center);
        UiKit.Stretch(closeLabel.rectTransform);
        close.onClick.AddListener(Close);

        string head = "#" + ColorUtility.ToHtmlStringRGB(CavePalette.Torch);
        string soft = "#" + ColorUtility.ToHtmlStringRGB(CavePalette.Parchment);

        TextMeshProUGUI team = UiKit.NewText("Equipo", panel,
            "<color=" + head + ">EQUIPO</color>\n" +
            "JOSE ALONZO GORDILLO MENDOZA\n" +
            "MAX JUNIOR SONCCO MAMANI\n" +
            "JORGE LUIS ESCOBEDO OCANA\n" +
            "<size=20><color=" + soft + ">DISEÑO, PROGRAMACIÓN, MODELOS Y ARTE HECHOS POR EL EQUIPO</color></size>",
            26f, Color.white, TextAlignmentOptions.TopLeft);
        team.textWrappingMode = TextWrappingModes.Normal;
        team.lineSpacing = 10f;
        UiKit.Place(team.rectTransform, Vector2.up, new Vector2(69f, -135f), new Vector2(972f, 215f));

        TextMeshProUGUI sound = UiKit.NewText("Sonido", panel,
            "<color=" + head + ">MÚSICA Y SONIDO · FREESOUND.ORG</color>\n" +
            "MENÚ · BUTTERFLOW MENU MUSIC THEME · NOMAGICIAN · CC BY\n" +
            "CUEVA · DARK CAVE BACKGROUND 2 · SOLARPHASING · CC BY\n" +
            "PASOS · SERGIOMORETA · CC0\n" +
            "BOTONES · GOBBE57 · CC0",
            20f, Color.white, TextAlignmentOptions.TopLeft);
        sound.textWrappingMode = TextWrappingModes.Normal;
        sound.lineSpacing = 14f;
        UiKit.Place(sound.rectTransform, Vector2.up, new Vector2(69f, -365f), new Vector2(972f, 210f));

        TextMeshProUGUI extra = UiKit.NewText("Extra", panel,
            "<color=" + head + ">TIPOGRAFÍA</color>\n" +
            "SILKSCREEN · JASON KOTTKE · SIL OPEN FONT LICENSE\n" +
            "<color=" + soft + ">HECHO CON UNITY</color>",
            20f, Color.white, TextAlignmentOptions.TopLeft);
        extra.textWrappingMode = TextWrappingModes.Normal;
        extra.lineSpacing = 14f;
        UiKit.Place(extra.rectTransform, Vector2.up, new Vector2(69f, -585f), new Vector2(972f, 130f));

        window.gameObject.SetActive(false);
    }

    public void Open()
    {
        if (window == null || window.gameObject.activeSelf) return;
        opacity = 0f;
        target = 1f;
        group.alpha = 0f;
        window.SetAsLastSibling();
        window.gameObject.SetActive(true);
        if (EventSystem.current != null && closeButton != null) EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
    }

    public void Close()
    {
        if (!IsOpen || target == 0f) return;
        target = 0f;
    }

    void Update()
    {
        if (!IsOpen) return;

        if (target > 0f && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();

        opacity = Mathf.MoveTowards(opacity, target, Time.unscaledDeltaTime * 5f);
        group.alpha = opacity;
        panel.localScale = Vector3.one * Mathf.Lerp(0.95f, 1f, opacity);

        if (target == 0f && opacity <= 0f)
        {
            window.gameObject.SetActive(false);
            if (onClosed != null) onClosed();
        }
    }
}
