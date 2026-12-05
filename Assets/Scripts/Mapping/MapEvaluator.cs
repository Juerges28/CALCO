using UnityEngine;

public class MapEvaluator : MonoBehaviour
{
    public static MapEvaluator Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public enum CellResult
    {
        Ignored,
        Correct,
        Tolerated,
        Wrong,
        Missed
    }

    public float falsePositivePenalty = 1f;
    public int borderTolerance = 1;
    public float toleratedPenaltyFactor = 0.5f;

    void Start()
    {

    }

    public void Evaluate()
    {
        Debug.Log(CalculateScore());
    }

    public float CalculateScore()
    {
        return ScoreOf(Compare());
    }

    public CellResult[,] Compare()
    {
        int width = WorldGenerator.Instance.width;
        int height = WorldGenerator.Instance.height;

        PlayerMap.Celdas[,] pm = PlayerMap.Instance.ownMap;
        int[,] rm = WorldGenerator.Instance.GetMap();
        CellResult[,] result = new CellResult[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                bool realFloor = rm[x, y] == 0;
                bool paintedFloor = pm[x, y] == PlayerMap.Celdas.Piso;

                if (realFloor && paintedFloor)
                    result[x, y] = CellResult.Correct;
                else if (realFloor)
                    result[x, y] = CellResult.Missed;
                else if (paintedFloor)
                    result[x, y] = NearRealFloor(rm, x, y) ? CellResult.Tolerated : CellResult.Wrong;
            }
        }

        return result;
    }

    // Conteo por tipo de celda y puntaje: lo usa el cartel de resultados.
    public struct Summary
    {
        public int correct;
        public int tolerated;
        public int wrong;
        public int missed;
        public int realFloor;
        public float score;
    }

    public Summary Summarize(CellResult[,] result)
    {
        Summary s = new Summary();

        foreach (CellResult cell in result)
        {
            switch (cell)
            {
                case CellResult.Correct: s.correct++; break;
                case CellResult.Tolerated: s.tolerated++; break;
                case CellResult.Wrong: s.wrong++; break;
                case CellResult.Missed: s.missed++; break;
            }
        }

        s.realFloor = s.correct + s.missed;
        s.score = ScoreOf(result);
        return s;
    }

    public float ScoreOf(CellResult[,] result)
    {
        float realFloorCount = 0;
        float correct = 0;
        float tolerated = 0;
        float wrong = 0;

        foreach (CellResult cell in result)
        {
            switch (cell)
            {
                case CellResult.Correct:
                    correct++;
                    realFloorCount++;
                    break;
                case CellResult.Missed:
                    realFloorCount++;
                    break;
                case CellResult.Tolerated:
                    tolerated++;
                    break;
                case CellResult.Wrong:
                    wrong++;
                    break;
            }
        }

        if (realFloorCount == 0 || correct == 0) return 0;

        // F1 = media armonica de precision (que lo pintado sea suelo) y cobertura (que el suelo este pintado).
        // Las celdas toleradas (a una celda del suelo real) cuentan como medio error.
        float precision = correct / (correct + wrong + toleratedPenaltyFactor * tolerated);
        float recall = correct / realFloorCount;
        return 2f * precision * recall / (precision + recall) * 100f;
    }

    bool NearRealFloor(int[,] map, int x, int y)
    {
        int width = map.GetLength(0);
        int height = map.GetLength(1);

        for (int dx = -borderTolerance; dx <= borderTolerance; dx++)
        {
            for (int dy = -borderTolerance; dy <= borderTolerance; dy++)
            {
                int nx = x + dx;
                int ny = y + dy;

                if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;

                if (map[nx, ny] == 0) return true;
            }
        }

        return false;
    }
}
