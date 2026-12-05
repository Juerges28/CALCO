using UnityEngine;

// "La cueva despierta": la alerta sube con el tiempo y con cada pulso de sonar. Al cruzar cada umbral llegan
// refuerzos y los enemigos se vuelven mas rapidos. Se puede extraer en cualquier momento, pero un mapa mas
// completo vale mas: el clasico dilema de "una sala mas".
public class AlertSystem : MonoBehaviour
{
    public static AlertSystem Instance { get; private set; }

    public static readonly string[] StageNames = { "TRANQUILA", "INQUIETA", "DESPIERTA", "FURIOSA" };

    // Umbrales (0-100) de cada etapa, refuerzos que traen y multiplicador de velocidad de los enemigos.
    static readonly float[] Thresholds = { 0f, 25f, 50f, 75f };
    static readonly int[] Reinforcements = { 0, 1, 0, 1 };
    static readonly float[] SpeedFactors = { 1f, 1.04f, 1.08f, 1.12f };

    public float perSecond = 0.35f;

    public float Value { get; private set; }
    public int Stage { get; private set; }
    public float Normalized { get { return Value / 100f; } }

    // Instante del ultimo cambio de etapa (para que el HUD parpadee).
    public float StageChangedAt { get; private set; } = -99f;

    GameManager manager;

    void Awake()
    {
        Instance = this;
        NPCMovement.GlobalSpeedFactor = 1f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        NPCMovement.GlobalSpeedFactor = 1f;
    }

    public static void Raise(float amount)
    {
        if (Instance != null) Instance.Add(amount);
    }

    void Add(float amount)
    {
        Value = Mathf.Clamp(Value + amount, 0f, 100f);
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        Add(perSecond * Time.deltaTime);

        int target = 0;
        for (int i = Thresholds.Length - 1; i >= 0; i--)
        {
            if (Value >= Thresholds[i])
            {
                target = i;
                break;
            }
        }

        while (Stage < target)
        {
            Stage++;
            OnStageReached(Stage);
        }
    }

    void OnStageReached(int stage)
    {
        StageChangedAt = Time.time;
        NPCMovement.GlobalSpeedFactor = SpeedFactors[stage];

        if (manager == null) manager = FindFirstObjectByType<GameManager>();
        if (manager != null && Reinforcements[stage] > 0) manager.SpawnReinforcements(Reinforcements[stage]);

        ToolsHud.Toast("LA CUEVA SE " + (stage == 1 ? "INQUIETA..." : stage == 2 ? "DESPIERTA..." : "ENFURECE") + "  LLEGAN REFUERZOS");
    }
}
