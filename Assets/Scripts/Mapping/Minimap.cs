using UnityEngine;
using UnityEngine.UI;

public class Minimap : MonoBehaviour
{
    public static Minimap Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    // Se conservan por compatibilidad con la escena; el mapa ahora se dibuja en una textura.
    public RectTransform minimap;
    public GameObject cellImg;
    public Transform parentGrid;

    [Header("Vista del minimapa")]
    [Range(12, 50)] public int visibleCells = 26;

    int width;
    int height;

    MapView view;
    RectTransform viewport;
    RectTransform mapContent;
    // Contenedor del mapa del minimapa (para senalar los puntos de referencia).
    public RectTransform Content => mapContent;
    Vector2Int lastCell = new Vector2Int(-1, -1);
    Vector2 lastSize;
    float lastAngle = float.NaN;

    void Start()
    {
        width = PlayerMap.Instance.width;
        height = PlayerMap.Instance.height;

        Transform oldGrid = parentGrid != null ? parentGrid : transform.Find("Grid");
        if (oldGrid != null) oldGrid.gameObject.SetActive(false);

        // El mapa completo (M) conserva el norte arriba. Este recorte sigue la camara
        // para que avanzar hacia arriba en pantalla tambien sea avanzar arriba aqui.
        GameObject clip = new GameObject("MapViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport = (RectTransform)clip.transform;
        viewport.SetParent(transform, false);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = Vector2.zero;
        viewport.SetAsFirstSibling();
        Image backdrop = clip.GetComponent<Image>();
        backdrop.color = PlayerMap.Instance.wallColor;
        backdrop.raycastTarget = false;

        mapContent = new GameObject("RotatingMap", typeof(RectTransform)).GetComponent<RectTransform>();
        mapContent.SetParent(viewport, false);
        mapContent.anchorMin = mapContent.anchorMax = new Vector2(0.5f, 0.5f);
        mapContent.pivot = new Vector2(0.5f, 0.5f);

        view = new MapView(mapContent, width, height, "MinimapTexture");

        Image playerArrow = new GameObject("PlayerDirection", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        playerArrow.transform.SetParent(viewport, false);
        playerArrow.sprite = UiArt.ExitArrow();
        playerArrow.color = CavePalette.Torch;
        playerArrow.raycastTarget = false;
        RectTransform arrowRect = playerArrow.rectTransform;
        arrowRect.anchorMin = arrowRect.anchorMax = new Vector2(0.5f, 0.5f);
        arrowRect.sizeDelta = new Vector2(18f, 18f);
        arrowRect.anchoredPosition = Vector2.zero;

        RefreshAll();
    }

    void LateUpdate()
    {
        if (view == null) return;
        AlignWithCamera();
        view.Flush();
    }

    void AlignWithCamera()
    {
        int span = visibleCells > 0 ? visibleCells : 26;
        float pixelsPerCell = Mathf.Min(viewport.rect.width, viewport.rect.height) / span;
        Vector2 size = new Vector2(width, height) * pixelsPerCell;
        bool sizeChanged = (size - lastSize).sqrMagnitude > 0.01f;
        if (sizeChanged)
        {
            mapContent.sizeDelta = size;
            lastSize = size;
        }

        Vector3 forward = Camera.main != null ? Camera.main.transform.forward : Vector3.forward;
        forward.y = 0f;
        float angle = forward.sqrMagnitude > 0.001f ? Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg : 0f;
        bool angleChanged = float.IsNaN(lastAngle) || Mathf.Abs(Mathf.DeltaAngle(lastAngle, angle)) > 0.05f;
        if (angleChanged)
        {
            mapContent.localEulerAngles = new Vector3(0f, 0f, angle);
            lastAngle = angle;
        }

        Vector2Int cell = PlayerMap.Instance.playerCell;
        if (cell.x < 0 || cell.y < 0) return;
        if (cell == lastCell && !sizeChanged && !angleChanged) return;

        Vector2 fromCenter = new Vector2(cell.x + 0.5f - width * 0.5f, cell.y + 0.5f - height * 0.5f) * pixelsPerCell;
        mapContent.anchoredPosition = -(Vector2)(Quaternion.Euler(0f, 0f, angle) * fromCenter);
        lastCell = cell;
    }

    void OnDestroy()
    {
        if (view != null) view.Destroy();
        if (Instance == this) Instance = null;
    }

    public void RefreshAll()
    {
        if (view == null) return;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                UpdateVisualCell(new Vector2Int(x, y));
            }
        }
    }

    public void UpdateVisualCell(Vector2Int cell)
    {
        if (view == null) return;

        view.Set(cell.x, cell.y, PlayerMap.Instance.GetCellColor(cell));
    }
}
