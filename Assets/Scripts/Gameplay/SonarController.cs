using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Sonar de Tika (tecla F): un pulso que devuelve ECOS del suelo cercano (el contorno casi entero, con huecos, y
// unos puntos del interior) como puntos azules sobre el mapa. Hay que unirlos y rellenar a mano. Cada pulso gasta una CARGA (no basta esperar el enfriamiento): las cargas se recuperan
// explorando celdas nuevas, asi el sonar guia la exploracion en vez de sustituirla. Ademas hace ruido y sube la alerta.
public class SonarController : MonoBehaviour
{
    public static SonarController Instance { get; private set; }

    [Header("Pulso")]
    public float pulseSpeed = 16f;
    public float noiseLoudness = 6f;
    public float noiseRadius = 12f;

    // Radio y espera dependen de la mejora "Sonar".
    public float Radius { get { return Mathf.Max(3f, Upgrades.SonarRadius + RunState.SonarRadiusAdd); } }
    public float Cooldown { get { return Mathf.Max(1.5f, Upgrades.SonarCooldown * RunState.SonarCooldownFactor); } }

    public int MaxCharges { get { return Mathf.Max(1, Upgrades.SonarCharges + RunState.SonarChargesAdd); } }
    public int Charges { get; private set; }

    // Avance (0..1) hacia la proxima carga recuperada por explorar.
    public float ExploreProgress01 { get { return Charges >= MaxCharges ? 1f : Mathf.Clamp01(exploredNew / (float)Upgrades.SonarExploreCellsPerCharge); } }

    // 0 = recien usado, 1 = listo.
    public float Ready01 { get { return Mathf.Clamp01(1f - (readyAt - Time.time) / Cooldown); } }
    public bool IsReady { get { return Time.time >= readyAt && Charges > 0; } }
    public bool CoolingDown { get { return Time.time < readyAt; } }

    float readyAt;
    bool pulsing;
    float pulseStart;
    Vector2Int originCell;
    Transform player;
    readonly HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
    int exploredNew;
    int pulsesUsed;
    float nextVisitCheck;

    void Awake()
    {
        Instance = this;
        Charges = MaxCharges;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found != null) player = found.transform;
        }

        if (pulsing) UpdatePulse();
        TrackExploration();

        if (player == null || UIManager.uiOpen || PlayerMap.Instance == null) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.fKey.wasPressedThisFrame)
        {
            if (Charges <= 0) ToolsHud.Toast("SONAR SIN CARGA - EXPLORA ZONAS NUEVAS PARA RECARGARLO");
            else if (!InsideCave()) ToolsHud.Toast("ENTRA EN LA CUEVA PARA USAR EL SONAR");
            else if (IsReady) Fire();
        }
    }

    // La camara de entrada queda fuera del mapa: alli un pulso no revelaria nada.
    bool InsideCave()
    {
        WorldGenerator world = WorldGenerator.Instance;
        if (world == null) return false;

        Vector2Int cell = world.WorldToCoord(player.position);
        return cell.x >= 0 && cell.x < world.width && cell.y >= 0 && cell.y < world.height;
    }

    // Pisar celdas que nunca habias pisado recarga el sonar. Esperar quieto no sirve de nada.
    void TrackExploration()
    {
        if (player == null || Time.time < nextVisitCheck || WorldGenerator.Instance == null) return;
        nextVisitCheck = Time.time + 0.15f;

        Vector2Int cell = WorldGenerator.Instance.WorldToCoord(player.position);
        if (cell.x < 0 || cell.x >= WorldGenerator.Instance.width || cell.y < 0 || cell.y >= WorldGenerator.Instance.height) return;
        if (!visited.Add(cell) || Charges >= MaxCharges) return;

        exploredNew++;
        if (exploredNew >= Upgrades.SonarExploreCellsPerCharge)
        {
            exploredNew = 0;
            Charges++;
            ToolsHud.Toast("SONAR +1 CARGA  (" + Charges + "/" + MaxCharges + ")");
        }
    }

    // Recupera una carga (premio al atrapar una luciernaga). Devuelve false si ya estaba lleno.
    public bool AddCharge()
    {
        if (Charges >= MaxCharges) return false;
        Charges++;
        return true;
    }

    void Fire()
    {
        Charges--;
        pulsesUsed++;
        readyAt = Time.time + Cooldown;
        pulsing = true;
        pulseStart = Time.time;
        originCell = WorldGenerator.Instance.WorldToCoord(player.position);

        SpawnWave(player.position, Radius);

        // El pulso se oye: los enemigos cercanos van a investigar el origen.
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        LayerMask mask = movement != null ? movement.enemyMask : (LayerMask)(~0);
        float noiseFactor = RunState.SonarNoiseFactor;
        if (noiseFactor > 0.01f) NoiseEmitter.Emit(player.position, noiseLoudness * noiseFactor, noiseRadius * noiseFactor, mask);

        // Cada pulso sube la alerta de la cueva.
        // Cada pulso suma mas que el anterior: abusar del sonar atrae a toda la cueva.
        AlertSystem.Raise(Mathf.Min(14f, 3f + 1.5f * pulsesUsed));

        if (AudioManager.Instance != null) AudioManager.Instance.PlayImpact(0.35f);
    }

    // La onda revela las celdas a medida que las alcanza.
    void UpdatePulse()
    {
        float reached = (Time.time - pulseStart) * pulseSpeed;
        PlayerMap.Instance.Scan(originCell, Mathf.Min(reached, Radius), true, pulsesUsed, Radius);
        if (FogOfWar.Instance != null) FogOfWar.Instance.Ping(originCell, Mathf.Min(reached, Radius));

        if (reached >= Radius) pulsing = false;
    }

    static void SpawnWave(Vector3 position, float radius)
    {
        GameObject go = new GameObject("SonarWave");
        go.transform.position = new Vector3(position.x, 0.08f, position.z);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelSprites.Ring();
        sr.sortingOrder = 6;
        FogOfWar.Raise(sr);

        WaveFx fx = go.AddComponent<WaveFx>();
        fx.finalScale = radius * 2f / 3.9f;
        fx.duration = 0.9f;
        fx.startAlpha = 1f;
        fx.color = new Color(0.45f, 0.9f, 1f);
    }
}
