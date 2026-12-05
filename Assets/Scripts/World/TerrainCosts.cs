using UnityEngine;

// Capa de terreno sobre la rejilla de la cueva que usan el A* y los agentes:
//   - costo extra por celda (esporas: se puede pasar, pero sale caro y frena),
//   - celdas bloqueadas temporalmente (derrumbes: nadie pasa y hay que replanificar).
public static class TerrainCosts
{
    static int width;
    static int height;
    static int[] cost;
    static int[] blocked;

    // Sube cada vez que cambia algo: quien siga un camino sabe que debe revisarlo.
    public static int Version { get; private set; }

    public static void Reset(int newWidth, int newHeight)
    {
        width = newWidth;
        height = newHeight;
        cost = new int[width * height];
        blocked = new int[width * height];
        Version++;
    }

    // Cambio la forma de la cueva: quien siga un camino debe revisarlo.
    public static void Touch()
    {
        Version++;
    }

    static bool Inside(int x, int y)
    {
        return cost != null && x >= 0 && x < width && y >= 0 && y < height;
    }

    public static int Cost(int x, int y)
    {
        return Inside(x, y) ? cost[y * width + x] : 0;
    }

    public static bool IsBlocked(int x, int y)
    {
        return Inside(x, y) && blocked[y * width + x] > 0;
    }

    public static void SetCost(int x, int y, int value)
    {
        if (!Inside(x, y)) return;
        cost[y * width + x] = value;
        Version++;
    }

    public static void Block(int x, int y, int delta)
    {
        if (!Inside(x, y)) return;
        blocked[y * width + x] = Mathf.Max(0, blocked[y * width + x] + delta);
        Version++;
    }

    public static int CostAt(Vector3 position)
    {
        if (WorldGenerator.Instance == null) return 0;
        Vector2Int cell = WorldGenerator.Instance.WorldToCoord(position);
        return Cost(cell.x, cell.y);
    }

    // Velocidad relativa al pisar una posicion.
    public static float SpeedFactor(Vector3 position)
    {
        return CostAt(position) > 0 ? 0.6f : 1f;
    }
}
