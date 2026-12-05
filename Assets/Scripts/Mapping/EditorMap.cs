using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class EditorMap : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public static EditorMap Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public enum Tool
    {
        Brush,
        Eraser,
        Bucket
    }

    struct CellChange
    {
        public int x;
        public int y;
        public PlayerMap.Celdas before;
        public PlayerMap.Celdas after;
    }

    public const int MaxBrushRadius = 4;
    const int HistoryLimit = 64;

    PlayerMap.Celdas actualTool = PlayerMap.Celdas.Piso;

    public RectTransform mapImage;

    // Se conservan por compatibilidad con la escena; el mapa ahora se dibuja en una textura.
    public GameObject cellImg;
    public Transform parentGrid;

    public int brushRadius = 0;
    public bool bucketMode = false;

    public event Action ToolChanged;
    public event Action HistoryChanged;

    // El relleno se niega si la zona no esta cerrada (se escaparia por un hueco del contorno).
    public event Action FillRejected;
    public const int MaxFill = 320;

    static readonly Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    int width;
    int height;

    MapView view;
    Canvas rootCanvas;

    Vector2Int lastCell;
    bool hasLastCell;
    bool eraseStroke;

    List<CellChange> stroke;
    readonly List<List<CellChange>> undoStack = new List<List<CellChange>>();
    readonly List<List<CellChange>> redoStack = new List<List<CellChange>>();

    public bool Ready => view != null;
    public bool CanUndo => undoStack.Count > 0;
    public bool CanRedo => redoStack.Count > 0;

    public Tool CurrentTool
    {
        get
        {
            if (bucketMode) return Tool.Bucket;
            return actualTool == PlayerMap.Celdas.Pared ? Tool.Eraser : Tool.Brush;
        }
    }

    PlayerMap.Celdas PaintType => eraseStroke ? PlayerMap.Celdas.Pared : actualTool;

    void Start()
    {
        width = PlayerMap.Instance.width;
        height = PlayerMap.Instance.height;
        rootCanvas = GetComponentInParent<Canvas>().rootCanvas;

        if (parentGrid != null) parentGrid.gameObject.SetActive(false);

        view = new MapView(mapImage, width, height, "MapTexture");

        int texelsPerCell = Mathf.Clamp(Mathf.RoundToInt(mapImage.rect.width / width), 4, 24);
        MapView.CreateGrid(mapImage, width, height, texelsPerCell, 10);

        RefreshAll();
    }

    void LateUpdate()
    {
        if (view != null) view.Flush();
    }

    void OnDisable()
    {
        EndStroke();
        hasLastCell = false;
    }

    // --- Conversion pantalla <-> celda -------------------------------------------------------------

    public bool TryGetCell(Vector2 screenPosition, out Vector2Int cell)
    {
        cell = default;
        if (mapImage == null || width == 0) return false;

        Camera cam = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(mapImage, screenPosition, cam, out Vector2 local)) return false;

        Rect rect = mapImage.rect;
        float fx = (local.x - rect.xMin) / rect.width;
        float fy = (local.y - rect.yMin) / rect.height;
        if (fx < 0f || fx >= 1f || fy < 0f || fy >= 1f) return false;

        cell = new Vector2Int(Mathf.FloorToInt(fx * width), Mathf.FloorToInt(fy * height));
        return true;
    }

    public Vector2 CellCenterLocal(Vector2Int cell)
    {
        Rect rect = mapImage.rect;
        return new Vector2(rect.xMin + (cell.x + 0.5f) / width * rect.width, rect.yMin + (cell.y + 0.5f) / height * rect.height);
    }

    public Vector2 CellSizeLocal
    {
        get
        {
            Rect rect = mapImage.rect;
            return new Vector2(rect.width / Mathf.Max(1, width), rect.height / Mathf.Max(1, height));
        }
    }

    bool InBounds(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < width && cell.y >= 0 && cell.y < height;
    }

    // --- Pintura ---------------------------------------------------------------------------------

    void PaintBrush(Vector2Int center)
    {
        PlayerMap.Celdas type = PaintType;

        for (int dx = -brushRadius; dx <= brushRadius; dx++)
        {
            for (int dy = -brushRadius; dy <= brushRadius; dy++)
            {
                if (dx * dx + dy * dy > brushRadius * brushRadius) continue;

                SetCell(new Vector2Int(center.x + dx, center.y + dy), type);
            }
        }
    }

    // Une dos celdas del arrastre: un movimiento rapido del mouse salta celdas y dejaba el trazo punteado.
    void PaintLine(Vector2Int from, Vector2Int to)
    {
        int x0 = from.x;
        int y0 = from.y;
        int dx = Mathf.Abs(to.x - x0);
        int dy = -Mathf.Abs(to.y - y0);
        int sx = x0 < to.x ? 1 : -1;
        int sy = y0 < to.y ? 1 : -1;
        int err = dx + dy;

        while (true)
        {
            PaintBrush(new Vector2Int(x0, y0));
            if (x0 == to.x && y0 == to.y) break;

            int e2 = 2 * err;
            if (e2 >= dy)
            {
                err += dy;
                x0 += sx;
            }
            if (e2 <= dx)
            {
                err += dx;
                y0 += sy;
            }
        }
    }

    void FillArea(Vector2Int start)
    {
        PlayerMap map = PlayerMap.Instance;
        PlayerMap.Celdas type = PaintType;
        PlayerMap.Celdas target = map.ownMap[start.x, start.y];

        if (target == type) return;
        if (map.stained[start.x, start.y]) return;

        Queue<Vector2Int> pending = new Queue<Vector2Int>();
        List<Vector2Int> region = new List<Vector2Int>();
        bool[,] seen = new bool[width, height];
        seen[start.x, start.y] = true;
        pending.Enqueue(start);

        while (pending.Count > 0)
        {
            Vector2Int actual = pending.Dequeue();
            region.Add(actual);

            if (type == PlayerMap.Celdas.Piso && region.Count > MaxFill)
            {
                FillRejected?.Invoke();
                return;
            }

            foreach (Vector2Int dir in directions)
            {
                Vector2Int next = actual + dir;

                if (!InBounds(next) || seen[next.x, next.y]) continue;
                if (map.stained[next.x, next.y]) continue;
                if (map.ownMap[next.x, next.y] != target) continue;

                seen[next.x, next.y] = true;
                pending.Enqueue(next);
            }
        }

        foreach (Vector2Int cell in region) SetCell(cell, type);
    }

    bool SetCell(Vector2Int cell, PlayerMap.Celdas type)
    {
        if (!InBounds(cell)) return false;

        PlayerMap map = PlayerMap.Instance;
        if (map.stained[cell.x, cell.y]) return false;

        PlayerMap.Celdas before = map.ownMap[cell.x, cell.y];
        if (before == type) return false;

        map.ownMap[cell.x, cell.y] = type;

        if (stroke != null) stroke.Add(new CellChange { x = cell.x, y = cell.y, before = before, after = type });

        RefreshCell(cell);
        return true;
    }

    void RefreshCell(Vector2Int cell)
    {
        UpdateVisualCell(cell);
        if (Minimap.Instance != null) Minimap.Instance.UpdateVisualCell(cell);
    }

    public void UpdateVisualCell(Vector2Int cell)
    {
        if (view == null) return;

        view.Set(cell.x, cell.y, PlayerMap.Instance.GetCellColor(cell));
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

    // --- Historial -------------------------------------------------------------------------------

    void BeginStroke()
    {
        stroke = new List<CellChange>();
    }

    void EndStroke()
    {
        if (stroke == null) return;

        if (stroke.Count > 0)
        {
            undoStack.Add(stroke);
            if (undoStack.Count > HistoryLimit) undoStack.RemoveAt(0);
            redoStack.Clear();
            HistoryChanged?.Invoke();
        }

        stroke = null;
    }

    public void ClearHistory()
    {
        stroke = null;
        undoStack.Clear();
        redoStack.Clear();
        HistoryChanged?.Invoke();
    }

    public void Undo()
    {
        EndStroke();
        if (undoStack.Count == 0) return;

        List<CellChange> changes = undoStack[undoStack.Count - 1];
        undoStack.RemoveAt(undoStack.Count - 1);

        for (int i = changes.Count - 1; i >= 0; i--)
        {
            Apply(changes[i].x, changes[i].y, changes[i].before);
        }

        redoStack.Add(changes);
        HistoryChanged?.Invoke();
    }

    public void Redo()
    {
        EndStroke();
        if (redoStack.Count == 0) return;

        List<CellChange> changes = redoStack[redoStack.Count - 1];
        redoStack.RemoveAt(redoStack.Count - 1);

        for (int i = 0; i < changes.Count; i++)
        {
            Apply(changes[i].x, changes[i].y, changes[i].after);
        }

        undoStack.Add(changes);
        HistoryChanged?.Invoke();
    }

    // Una celda manchada ya no se puede tocar, tampoco al deshacer.
    void Apply(int x, int y, PlayerMap.Celdas type)
    {
        PlayerMap map = PlayerMap.Instance;
        if (map.stained[x, y]) return;

        map.ownMap[x, y] = type;
        RefreshCell(new Vector2Int(x, y));
    }

    // --- Entrada de puntero ----------------------------------------------------------------------

    public void OnPointerDown(PointerEventData eventData)
    {
        if (view == null) return;
        if (eventData.button != PointerEventData.InputButton.Left && eventData.button != PointerEventData.InputButton.Right) return;

        if (!TryGetCell(eventData.position, out Vector2Int cell))
        {
            hasLastCell = false;
            return;
        }

        eraseStroke = eventData.button == PointerEventData.InputButton.Right;
        BeginStroke();

        if (bucketMode) FillArea(cell);
        else PaintBrush(cell);

        lastCell = cell;
        hasLastCell = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (view == null || bucketMode) return;

        if (!TryGetCell(eventData.position, out Vector2Int cell))
        {
            hasLastCell = false;
            return;
        }

        if (stroke == null) BeginStroke();

        if (hasLastCell) PaintLine(lastCell, cell);
        else PaintBrush(cell);

        lastCell = cell;
        hasLastCell = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        EndStroke();
        hasLastCell = false;
        eraseStroke = false;
    }

    // --- Herramientas ----------------------------------------------------------------------------

    public void SetTool(Tool tool)
    {
        switch (tool)
        {
            case Tool.Brush:
                actualTool = PlayerMap.Celdas.Piso;
                bucketMode = false;
                break;
            case Tool.Eraser:
                actualTool = PlayerMap.Celdas.Pared;
                bucketMode = false;
                break;
            case Tool.Bucket:
                actualTool = PlayerMap.Celdas.Piso;
                bucketMode = true;
                break;
        }

        ToolChanged?.Invoke();
    }

    public void SelectPared()
    {
        actualTool = PlayerMap.Celdas.Pared;
        ToolChanged?.Invoke();
    }

    public void SelectPiso()
    {
        actualTool = PlayerMap.Celdas.Piso;
        ToolChanged?.Invoke();
    }

    public void SelectBorrador()
    {
        actualTool = PlayerMap.Celdas.Pared;
        ToolChanged?.Invoke();
    }

    public void SetBrushRadius(float value)
    {
        brushRadius = Mathf.Clamp(Mathf.RoundToInt(value), 0, MaxBrushRadius);
        ToolChanged?.Invoke();
    }

    public void SetBucketMode(bool value)
    {
        bucketMode = value;
        ToolChanged?.Invoke();
    }
}
