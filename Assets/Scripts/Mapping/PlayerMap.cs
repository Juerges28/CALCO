using UnityEngine.UI;
using UnityEngine;

public class PlayerMap : MonoBehaviour
{
    public static PlayerMap Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (useCaveTheme) ApplyTheme();

        ResetMap();
    }

    void ApplyTheme()
    {
        wallColor = CavePalette.MapWall;
        floorColor = CavePalette.MapFloor;
        stainColor = CavePalette.MapStain;
        playerColor = CavePalette.MapPlayer;
        playerBlinkColor = CavePalette.MapPlayerAlt;
        entranceColor = CavePalette.MapEntrance;
        ghostColor = CavePalette.MapGhost;
    }

    void OnEnable()
    {
        WorldRenderer.MapRendered += ResetMap;
        PlayerHealth.Damaged += StainMap;
    }

    void OnDisable()
    {
        WorldRenderer.MapRendered -= ResetMap;
        PlayerHealth.Damaged -= StainMap;
    }

    public enum Celdas
    {
        Vacio,
        Pared,
        Piso
    }

    public Celdas[,] ownMap;

    public Color wallColor = Color.blue;
    public Color floorColor = new Color(0.59f, 0.29f, 0f);
    public Color emptyColor = Color.white;
    public Color playerColor = Color.red;
    public Color playerBlinkColor = Color.white;
    public Color entranceColor = Color.yellow;
    public Color stainColor = Color.black;

    // Suelo revelado por el sonar (o por donde pisa Tika) que aun no se ha pintado: el "plano azul" que se calca.
    public Color ghostColor = new Color(0.25f, 0.62f, 0.8f);

    // Revelado pasivo al caminar. Esta apagado (0): con radio > 0 mas el boton Calcar, el mapa se completaba solo
    // caminando. Queda como parametro por si una mejora futura (odometro) lo vuelve a activar a escala pequena.
    public float passiveScanRadius = 0f;

    // Si esta activo, los colores del mapa salen de la paleta de la cueva (CavePalette) y no de los valores de la escena.
    public bool useCaveTheme = true;
    public float blinkInterval = 0.35f;

    public int stainRadius = 3;
    public float stainSpread = 6f;

    public bool[,] stained;
    public bool[,] scanned;

    // Suelo que Tika "oyo": ecos del sonar o celdas que piso. Solo esto se ve como plano azul; el resto hay que deducirlo.
    public bool[,] echo;

    public Vector2Int playerCell { get; private set; } = new Vector2Int(-1, -1);

    Transform player;
    bool blinkOn = true;
    float nextBlink;

    public int width => WorldGenerator.Instance.width;
    public int height => WorldGenerator.Instance.height;

    void Update()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;
            player = found.transform;
        }

        if (Time.unscaledTime >= nextBlink)
        {
            nextBlink = Time.unscaledTime + blinkInterval;
            blinkOn = !blinkOn;
            RefreshCell(playerCell);
        }

        Vector2Int cell = WorldGenerator.Instance.WorldToCoord(player.position);
        if (cell == playerCell) return;

        Vector2Int previous = playerCell;
        playerCell = cell;
        RefreshCell(previous);
        RefreshCell(cell);

        if (passiveScanRadius > 0.01f) Scan(cell, passiveScanRadius, false);
        RevealSteps(cell);
    }

    // Un rastro intermitente: de cada 4 celdas que pisas, solo una queda como punto azul (migas de pan sueltas, no un
    // camino). Orienta pero no dibuja por ti; el resto del suelo hay que sondearlo o deducirlo.
    public const int CrumbEvery = 4;
    int stepCount;

    void RevealSteps(Vector2Int cell)
    {
        if (echo == null) return;
        if (cell.x < 0 || cell.x >= width || cell.y < 0 || cell.y >= height) return;
        if (++stepCount % CrumbEvery != 0) return;
        if (WorldGenerator.Instance.GetMap()[cell.x, cell.y] != 0 || echo[cell.x, cell.y]) return;

        echo[cell.x, cell.y] = true;
        scanned[cell.x, cell.y] = true;
        RefreshCell(cell);
    }

    public void ResetMap()
    {
        ownMap = new Celdas[width, height];
        stained = new bool[width, height];
        scanned = new bool[width, height];
        echo = new bool[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                ownMap[x, y] = Celdas.Pared;
            }
        }

        if (Minimap.Instance != null) Minimap.Instance.RefreshAll();
        if (EditorMap.Instance != null)
        {
            EditorMap.Instance.RefreshAll();
            EditorMap.Instance.ClearHistory();
        }
    }

    // Esas celdas cambiaron de forma: lo dibujado o revelado ahi deja de valer.
    public void Forget(System.Collections.Generic.List<Vector2Int> cells)
    {
        foreach (Vector2Int cell in cells)
        {
            if (cell.x < 0 || cell.x >= width || cell.y < 0 || cell.y >= height) continue;

            ownMap[cell.x, cell.y] = Celdas.Pared;
            scanned[cell.x, cell.y] = false;
            echo[cell.x, cell.y] = false;
            stained[cell.x, cell.y] = false;
            RefreshCell(cell);
        }

        if (EditorMap.Instance != null) EditorMap.Instance.ClearHistory();
    }

    public Color GetCellColor(Vector2Int cell)
    {
        if (cell == playerCell) return blinkOn ? playerColor : playerBlinkColor;
        if (stained[cell.x, cell.y]) return stainColor;
        if (cell == WorldGenerator.Instance.entrancePoint) return entranceColor;
        if (ownMap[cell.x, cell.y] == Celdas.Pared && echo[cell.x, cell.y]) return ghostColor;

        switch (ownMap[cell.x, cell.y])
        {
            case Celdas.Pared:
                return wallColor;
            case Celdas.Piso:
                return floorColor;
            default:
                return emptyColor;
        }
    }

    public bool IsTrueFloor(int x, int y)
    {
        return WorldGenerator.Instance.GetMap()[x, y] == 0;
    }

    // El pulso devuelve ECOS, no un plano: el borde del suelo (donde rebota contra la pared) vuelve casi entero pero con
    // huecos que crecen con la distancia, y del interior solo llegan unos puntos sueltos. Cada pulso tira sus propios
    // dados (pulseId), asi que pulsar otra vez rellena huecos distintos. El jugador une los puntos y rellena.
    public const float EdgeNear = 1f;
    public const float EdgeFar = 0.5f;
    public const float InteriorDots = 0.10f;

    static float Roll(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(seed * 83492791);
            h ^= h >> 13;
            h *= 0x5bd1e995u;
            h ^= h >> 15;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    bool IsEdge(int[,] truth, int x, int y)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                int nx = x + dx;
                int ny = y + dy;
                if (nx < 0 || nx >= width || ny < 0 || ny >= height || truth[nx, ny] != 0) return true;
            }
        }
        return false;
    }

    // Revela los ecos de las celdas a menos de `radius` de `center`. Con `needsLineOfSight` solo se revelan las
    // celdas que el pulso "ve" desde el centro: una pared las tapa, como el sonar real.
    public void Scan(Vector2Int center, float radius, bool needsLineOfSight = false, int pulseId = 0, float fadeRadius = 0f)
    {
        if (scanned == null) return;

        // La camara de entrada queda fuera de la rejilla: un pulso lanzado desde alli parte de la celda del borde
        // mas cercana (sin esto, la linea de vision leia fuera del mapa).
        center = new Vector2Int(Mathf.Clamp(center.x, 0, width - 1), Mathf.Clamp(center.y, 0, height - 1));

        int r = Mathf.CeilToInt(radius);
        float r2 = radius * radius;
        float fade = Mathf.Max(1f, fadeRadius > 0f ? fadeRadius : radius);
        int[,] truth = WorldGenerator.Instance.GetMap();

        for (int dx = -r; dx <= r; dx++)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                if (dx * dx + dy * dy > r2) continue;

                int x = center.x + dx;
                int y = center.y + dy;
                if (x < 0 || x >= width || y < 0 || y >= height) continue;
                if (echo[x, y] || truth[x, y] != 0) continue;

                float distance = Mathf.Sqrt(dx * dx + dy * dy) / fade;
                float chance = IsEdge(truth, x, y) ? Mathf.Lerp(EdgeNear, EdgeFar, distance) : InteriorDots * (1f - 0.5f * distance);
                if (Roll(x, y, pulseId) > chance) continue;
                if (needsLineOfSight && !HasLineOfSight(center, new Vector2Int(x, y))) continue;

                scanned[x, y] = true;
                echo[x, y] = true;
                RefreshCell(new Vector2Int(x, y));
            }
        }
    }

    // Recorre la linea entre dos celdas (Bresenham): si alguna celda intermedia es pared, no hay vision.
    bool HasLineOfSight(Vector2Int from, Vector2Int to)
    {
        int[,] truth = WorldGenerator.Instance.GetMap();
        int x0 = from.x;
        int y0 = from.y;
        int dx = Mathf.Abs(to.x - x0);
        int dy = -Mathf.Abs(to.y - y0);
        int sx = x0 < to.x ? 1 : -1;
        int sy = y0 < to.y ? 1 : -1;
        int err = dx + dy;

        while (x0 != to.x || y0 != to.y)
        {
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

            bool isTarget = x0 == to.x && y0 == to.y;
            if (!isTarget && truth[x0, y0] != 0) return false;
        }

        return true;
    }

    // Cuantas celdas de plano azul quedan por calcar (suelo revelado y aun sin pintar).
    public int CountTraceable()
    {
        int n = 0;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (echo[x, y] && !stained[x, y] && ownMap[x, y] == Celdas.Pared) n++;
            }
        }

        return n;
    }

    void StainMap()
    {
        Vector2 offset = Random.insideUnitCircle * stainSpread;
        Vector2Int center = playerCell + new Vector2Int(Mathf.RoundToInt(offset.x), Mathf.RoundToInt(offset.y));

        Stain(center, stainRadius + RunState.StainRadiusAdd);
    }

    public void Stain(Vector2Int center, int radius)
    {
        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                if (dx * dx + dy * dy > radius * radius) continue;

                Vector2Int cell = new Vector2Int(center.x + dx, center.y + dy);
                if (cell.x < 0 || cell.x >= width || cell.y < 0 || cell.y >= height) continue;

                stained[cell.x, cell.y] = true;
                ownMap[cell.x, cell.y] = Celdas.Pared;
                RefreshCell(cell);
            }
        }
    }

    void RefreshCell(Vector2Int cell)
    {
        if (cell.x < 0 || cell.x >= width || cell.y < 0 || cell.y >= height) return;

        if (Minimap.Instance != null) Minimap.Instance.UpdateVisualCell(cell);
        if (EditorMap.Instance != null) EditorMap.Instance.UpdateVisualCell(cell);
    }

    public void DebugAllCells()
    {
        string result = "";

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                result += ownMap[x, y] + " ";
            }

            result += "\n";
        }

        Debug.Log(result);
    }
}
