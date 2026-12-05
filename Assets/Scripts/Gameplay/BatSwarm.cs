using System.Collections.Generic;
using UnityEngine;

// Bandada de murcielagos de la cueva (flocking / boids).
//
// Nadie dirige a la bandada: cada murcielago decide su movimiento SOLO con lo que tiene cerca (sus vecinos).
// Las tres reglas clasicas del flocking, calculadas por cada uno:
//   Separacion   - se aleja de los vecinos que tiene demasiado pegados (mas fuerte cuanto mas cerca).
//   Alineamiento - se orienta como el promedio de la direccion de sus vecinos.
//   Cohesion     - se acerca al centro de sus vecinos para no quedarse atras.
// A esas reglas se suman tres influencias del entorno, cada una con su peso:
//   Rumbo   - un punto del camino A* que recorre la bandada por la cueva (el "objetivo", como el jugador en el tutorial).
//   Paredes - sondas sobre la rejilla del mapa que empujan lejos de los muros (como el Raycast de la guia).
//   Miedo   - los ruidos (pasos, rocas, sonar) y la cercania de Tika dispersan a los que estan cerca;
//             el resto huye por contagio, porque el alineamiento y la cohesion los arrastran.
// El resultado de sumar todo (cada vector multiplicado por su peso) es la direccion hacia la que gira cada murcielago.
public class BatSwarm : MonoBehaviour
{
    public static BatSwarm Instance { get; private set; }

    [Header("Bandada")]
    public int count = 40;

    [Header("Vecindad (metros)")]
    // Alineamiento y cohesion miran a los vecinos dentro de este radio; la separacion usa uno menor.
    public float neighborRadius = 4f;
    public float separationRadius = 1.3f;

    [Header("Pesos de cada regla")]
    public float separationWeight = 1.6f;
    public float alignmentWeight = 1.0f;
    public float cohesionWeight = 0.8f;
    public float goalWeight = 0.5f;
    public float wallWeight = 2.5f;
    public float fearWeight = 3.0f;

    [Header("Movimiento")]
    public float cruiseSpeed = 3.2f;
    public float fleeSpeed = 5.5f;
    public float turnRate = 240f;      // grados por segundo
    public float fleeTurnRate = 420f;

    [Header("Reagrupamiento")]
    // Un murcielago que queda a mas de estos metros (por el camino, rodeando muros) del centro del grupo
    // deja de seguir a sus vecinos y vuelve al grupo: asi la bandada se recompone tras un susto o una esquina.
    public float regroupDistance = 10f;
    public float regroupPull = 2.5f;

    [Header("Entorno")]
    public float wallProbeDistance = 1.6f;
    public float roamRadius = 20f;
    public float minSpawnDistance = 14f;

    [Header("Miedo")]
    public float playerScareRadius = 3.5f;
    public float fearTime = 1.4f;

    [Header("Vuelo")]
    public float minHeight = 1.6f;
    public float maxHeight = 2.8f;
    public float batScale = 1.7f;

    [Header("Depuracion")]
    public bool drawGizmos = true;

    // Estado de cada murcielago (el plano horizontal es X,Z del mundo; la altura se maneja aparte).
    Vector2[] pos;
    Vector2[] dir;
    float[] speed;
    float[] speedFactor;
    float[] height;
    float[] phase;
    float[] fear;
    Vector2[] fearFrom;
    Vector2[] newDir;

    Transform[] batTransform;
    SpriteRenderer[] batSprite;
    Transform[] shadowTransform;

    // Camino que recorre la bandada (rumbo comun).
    List<Vector3> path;
    int pathIndex;
    float retryTimer;
    Vector2 goalPoint;
    bool hasGoal;

    Transform player;
    PlayerMovement playerMovement;
    Camera cam;
    int wallHits;
    float nextRoute;       // limita los recalculos A* cuando hay muchos ruidos seguidos (pasos)
    float nextScreech;
    int newlyScared;
    Vector2 newlyScaredSum;
    bool screechExplained;
    float countWindowEnd;   // veces que la red de seguridad tuvo que frenar a un murcielago contra un muro

    // Campo de distancias hasta el centro del grupo (en celdas, rodeando muros): -1 = inalcanzable.
    int[] gatherDistance;
    int gatherWidth;
    int gatherHeight;
    float gatherTimer;
    readonly Queue<int> gatherQueue = new Queue<int>();

    static readonly Vector2[] probeDirections = BuildProbeDirections();

    public int Count { get { return pos == null ? 0 : pos.Length; } }

    // Datos para el modo demostracion.
    public Vector3 BatPosition(int i) { return new Vector3(pos[i].x, height[i], pos[i].y); }
    public Vector3 BatHeading(int i) { return new Vector3(dir[i].x, 0f, dir[i].y); }
    public Vector3 Center { get { Vector2 c = Centroid(); return new Vector3(c.x, 0f, c.y); } }
    public List<Vector3> Route { get { return path; } }
    public int RouteIndex { get { return pathIndex; } }

    static Vector2[] BuildProbeDirections()
    {
        Vector2[] dirs = new Vector2[8];
        for (int k = 0; k < dirs.Length; k++)
        {
            float a = k * Mathf.PI / 4f;
            dirs[k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        return dirs;
    }

    // --- Ciclo de vida ----------------------------------------------------------------------------

    // Se llama cada vez que se genera una cueva nueva: borra la bandada anterior y crea otra.
    public static void Respawn()
    {
        if (Instance != null) Destroy(Instance.gameObject);

        GameObject go = new GameObject("BatSwarm");
        go.AddComponent<BatSwarm>().Build();
    }

    // Los ruidos del juego (pasos, rocas, sonar) llegan por aqui desde NoiseEmitter.
    public static void OnNoise(Vector3 position, float radius)
    {
        if (Instance != null) Instance.Scare(position, radius);
    }

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Build()
    {
        WorldGenerator generator = WorldGenerator.Instance;
        if (generator == null || generator.GetMap() == null || Pathfinder.Instance == null || WorldRenderer.Instance == null)
        {
            enabled = false;
            return;
        }

        // El tamano de la bandada depende del nivel.
        int n = Levels.Current.bats;
        if (n <= 0)
        {
            enabled = false;
            return;
        }

        Vector3 center;
        if (!TryFindSpawn(out center))
        {
            enabled = false;
            return;
        }

        pos = new Vector2[n];
        dir = new Vector2[n];
        newDir = new Vector2[n];
        speed = new float[n];
        speedFactor = new float[n];
        height = new float[n];
        phase = new float[n];
        fear = new float[n];
        fearFrom = new Vector2[n];
        batTransform = new Transform[n];
        batSprite = new SpriteRenderer[n];
        shadowTransform = new Transform[n];

        Sprite[] frames = BatArt.Frames();
        Sprite shadow = PixelSprites.BlobShadow();

        for (int i = 0; i < n; i++)
        {
            pos[i] = FindStartPosition(center);

            float angle = Random.value * Mathf.PI * 2f;
            dir[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            speedFactor[i] = Random.Range(0.95f, 1.05f);
            speed[i] = cruiseSpeed * speedFactor[i];
            height[i] = Random.Range(minHeight, maxHeight);
            phase[i] = Random.value * Mathf.PI * 2f;

            GameObject bat = new GameObject("Bat " + i);
            bat.transform.SetParent(transform, false);
            SpriteRenderer sr = bat.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            bat.transform.localScale = Vector3.one * batScale;
            LightReceiver receiver = bat.AddComponent<LightReceiver>();
            receiver.minBrightness = 0.85f;   // se ven aunque no les llegue la linterna

            GameObject blob = new GameObject("Shadow " + i);
            blob.transform.SetParent(transform, false);
            blob.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            blob.transform.localScale = Vector3.one * 0.55f;
            SpriteRenderer shadowRenderer = blob.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = shadow;
            shadowRenderer.color = new Color(1f, 1f, 1f, 0.45f);

            batTransform[i] = bat.transform;
            batSprite[i] = sr;
            shadowTransform[i] = blob.transform;
        }

        PickRoute(null);
    }

    // Busca una sala amplia, lejos del jugador, donde nace la bandada.
    bool TryFindSpawn(out Vector3 world)
    {
        WorldGenerator generator = WorldGenerator.Instance;
        Vector3 origin = WorldRenderer.Instance.PlayerSpawn != null ? WorldRenderer.Instance.PlayerSpawn.position : Vector3.zero;

        for (int pass = 0; pass < 2; pass++)
        {
            int clearance = pass == 0 ? 2 : 1;
            float minDistance = pass == 0 ? minSpawnDistance : minSpawnDistance * 0.5f;

            for (int attempt = 0; attempt < 500; attempt++)
            {
                Vector2Int cell = new Vector2Int(Random.Range(0, generator.width), Random.Range(0, generator.height));
                if (!Pathfinder.Instance.IsWalkable(cell, clearance)) continue;

                Vector3 candidate = generator.CoordToWorld(cell, 0f);
                Vector3 flat = candidate - origin;
                flat.y = 0f;
                if (flat.magnitude < minDistance) continue;

                world = candidate;
                return true;
            }
        }

        world = Vector3.zero;
        return false;
    }

    Vector2 FindStartPosition(Vector3 center)
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            Vector2 candidate = new Vector2(center.x, center.z) + Random.insideUnitCircle * 2.5f;
            if (!Blocked(candidate)) return candidate;
        }

        return new Vector2(center.x, center.z);
    }

    // --- Mapa --------------------------------------------------------------------------------------

    // Un punto esta bloqueado si cae fuera del mapa o en una celda de muro (en el mapa, 0 = suelo).
    bool Blocked(Vector2 point)
    {
        WorldGenerator generator = WorldGenerator.Instance;
        int x = Mathf.FloorToInt(point.x + generator.width / 2f);
        int y = Mathf.FloorToInt(point.y + generator.height / 2f);

        if (x < 0 || x >= generator.width || y < 0 || y >= generator.height) return true;
        return generator.GetMap()[x, y] != 0;
    }

    // --- Simulacion --------------------------------------------------------------------------------

    void Update()
    {
        if (pos == null) return;

        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;

        UpdateGoal();
        UpdateGatherField(dt);
        ScareNearPlayer();
        CheckScreech();
        Step(dt);
    }

    // --- Reagrupamiento (campo de distancias sobre la rejilla) -----------------------------------

    // Cada 0.75 s se calcula, con una busqueda en anchura sobre la rejilla, cuantas celdas hay hasta el murcielago
    // mas cercano al centro del grupo. Cualquier murcielago puede bajar por ese campo hasta el grupo sin chocar con muros.
    void UpdateGatherField(float dt)
    {
        gatherTimer -= dt;
        if (gatherTimer > 0f) return;
        gatherTimer = 0.75f;

        WorldGenerator generator = WorldGenerator.Instance;
        int[,] map = generator.GetMap();
        int w = generator.width;
        int h = generator.height;

        if (gatherDistance == null || gatherDistance.Length != w * h)
        {
            gatherDistance = new int[w * h];
            gatherWidth = w;
            gatherHeight = h;
        }

        for (int i = 0; i < gatherDistance.Length; i++) gatherDistance[i] = -1;

        Vector3 gather = NearestToCentroid();
        Vector2Int start = generator.WorldToCoord(gather);
        if (start.x < 0 || start.x >= w || start.y < 0 || start.y >= h || map[start.x, start.y] != 0) return;

        gatherQueue.Clear();
        gatherDistance[start.y * w + start.x] = 0;
        gatherQueue.Enqueue(start.y * w + start.x);

        while (gatherQueue.Count > 0)
        {
            int index = gatherQueue.Dequeue();
            int x = index % w;
            int y = index / w;
            int next = gatherDistance[index] + 1;

            TryVisit(map, x + 1, y, next);
            TryVisit(map, x - 1, y, next);
            TryVisit(map, x, y + 1, next);
            TryVisit(map, x, y - 1, next);
        }
    }

    void TryVisit(int[,] map, int x, int y, int distance)
    {
        if (x < 0 || x >= gatherWidth || y < 0 || y >= gatherHeight) return;
        if (map[x, y] != 0) return;

        int index = y * gatherWidth + x;
        if (gatherDistance[index] >= 0) return;

        gatherDistance[index] = distance;
        gatherQueue.Enqueue(index);
    }

    // Direccion para volver al grupo siguiendo el campo de distancias. Cero si ya esta cerca del grupo.
    Vector2 RegroupDirection(Vector2 point)
    {
        if (gatherDistance == null) return Vector2.zero;

        WorldGenerator generator = WorldGenerator.Instance;
        int x = Mathf.FloorToInt(point.x + gatherWidth / 2f);
        int y = Mathf.FloorToInt(point.y + gatherHeight / 2f);
        if (x < 0 || x >= gatherWidth || y < 0 || y >= gatherHeight) return Vector2.zero;

        int here = gatherDistance[y * gatherWidth + x];
        if (here < 0 || here <= regroupDistance) return Vector2.zero;

        // Baja hacia la celda vecina (de las 8) con menor distancia al grupo.
        int bestX = x;
        int bestY = y;
        int best = here;
        int[,] map = generator.GetMap();

        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;

                int nx = x + dx;
                int ny = y + dy;
                if (nx < 0 || nx >= gatherWidth || ny < 0 || ny >= gatherHeight) continue;

                // En diagonal solo se pasa si las dos celdas laterales tambien son suelo (no se recortan esquinas).
                if (dx != 0 && dy != 0 && (map[x + dx, y] != 0 || map[x, y + dy] != 0)) continue;

                int d = gatherDistance[ny * gatherWidth + nx];
                if (d >= 0 && d < best)
                {
                    best = d;
                    bestX = nx;
                    bestY = ny;
                }
            }
        }

        if (best >= here) return Vector2.zero;

        Vector2 target = new Vector2(-gatherWidth / 2f + bestX + 0.5f, -gatherHeight / 2f + bestY + 0.5f);
        return SafeNormalize(target - point);
    }

    void Step(float dt)
    {
        float sepR2 = separationRadius * separationRadius;
        float neighR2 = neighborRadius * neighborRadius;
        int n = pos.Length;
        Vector2 center = Centroid();

        // Primero se decide hacia donde gira cada uno (con las posiciones actuales) y despues se mueven todos,
        // para que el orden del bucle no favorezca a ninguno.
        for (int i = 0; i < n; i++)
        {
            Vector2 separation = Vector2.zero;
            Vector2 headingSum = Vector2.zero;
            Vector2 positionSum = Vector2.zero;
            int neighbors = 0;

            for (int j = 0; j < n; j++)
            {
                if (j == i) continue;

                Vector2 away = pos[i] - pos[j];
                float sq = away.sqrMagnitude;

                // Separacion: empuje opuesto al vecino, dividido entre la distancia (mas cerca = mas fuerte).
                if (sq < sepR2)
                {
                    float distance = Mathf.Sqrt(sq);
                    if (distance > 0.001f) separation += away / (distance * distance);
                    else separation += Random.insideUnitCircle;
                }

                // Alineamiento y cohesion usan a todos los vecinos dentro del radio de vecindad.
                if (sq < neighR2)
                {
                    headingSum += dir[j];
                    positionSum += pos[j];
                    neighbors++;
                }
            }

            separation = Vector2.ClampMagnitude(separation, 2f);
            Vector2 alignment = SafeNormalize(headingSum);
            // Cohesion: hacia el centro de sus vecinos. Si se quedo lejos del grupo (por el camino), vuelve a el
            // siguiendo el campo de distancias; y si no tiene a nadie cerca, apunta al centro de la bandada.
            // Asi no se pierde ninguno por el camino.
            Vector2 cohesion;
            float pull = 1f;
            Vector2 regroup = RegroupDirection(pos[i]);

            if (regroup != Vector2.zero)
            {
                cohesion = regroup;
                pull = regroupPull;
            }
            else if (neighbors > 0)
            {
                cohesion = SafeNormalize(positionSum / neighbors - pos[i]);
            }
            else
            {
                cohesion = SafeNormalize(center - pos[i]);
            }
            Vector2 goal = hasGoal ? SafeNormalize(goalPoint - pos[i]) : Vector2.zero;

            // Cuanto mas rapido vuela, mas lejos mira en busca de paredes.
            float look = Mathf.Max(wallProbeDistance, speed[i] * 0.45f);
            Vector2 wall = WallSteer(pos[i], dir[i], look);

            Vector2 flee = Vector2.zero;
            if (fear[i] > 0f) flee = SafeNormalize(pos[i] - fearFrom[i]) * Mathf.Clamp01(fear[i] / 0.8f);

            Vector2 desired = separation * separationWeight
                            + alignment * alignmentWeight
                            + cohesion * (cohesionWeight * pull)
                            + goal * goalWeight
                            + wall * wallWeight
                            + flee * fearWeight;

            if (desired.sqrMagnitude < 0.0001f) desired = dir[i];

            // Gira suavemente hacia la direccion deseada (un murcielago no cambia de rumbo de golpe).
            float current = Mathf.Atan2(dir[i].y, dir[i].x) * Mathf.Rad2Deg;
            float target = Mathf.Atan2(desired.y, desired.x) * Mathf.Rad2Deg;
            float rate = fear[i] > 0f ? fleeTurnRate : turnRate;
            float angle = Mathf.MoveTowardsAngle(current, target, rate * dt) * Mathf.Deg2Rad;
            newDir[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        for (int i = 0; i < n; i++)
        {
            dir[i] = newDir[i];

            float targetSpeed = (fear[i] > 0f ? fleeSpeed : cruiseSpeed) * speedFactor[i];
            speed[i] = Mathf.MoveTowards(speed[i], targetSpeed, 8f * dt);

            Vector2 next = pos[i] + dir[i] * speed[i] * dt;

            // Red de seguridad: si aun asi iba a entrar en un muro, se desliza por el eje libre o rebota.
            if (Blocked(next))
            {
                wallHits++;
                Vector2 slideX = new Vector2(next.x, pos[i].y);
                Vector2 slideY = new Vector2(pos[i].x, next.y);

                if (!Blocked(slideX)) next = slideX;
                else if (!Blocked(slideY)) next = slideY;
                else
                {
                    next = pos[i];
                    dir[i] = -dir[i];
                }
            }

            pos[i] = next;
            if (fear[i] > 0f) fear[i] -= dt;
        }
    }

    // Esquiva de paredes: ocho sondas alrededor del murcielago. Cada sonda que cae en un muro empuja en sentido
    // contrario (mas fuerte si el muro esta cerca y si esta en la direccion en la que vuela).
    Vector2 WallSteer(Vector2 point, Vector2 heading, float look)
    {
        Vector2 push = Vector2.zero;

        for (int k = 0; k < probeDirections.Length; k++)
        {
            Vector2 d = probeDirections[k];
            float forward = 0.5f + 0.5f * Mathf.Max(0f, Vector2.Dot(d, heading));

            if (Blocked(point + d * look * 0.5f)) push -= d * forward;
            else if (Blocked(point + d * look)) push -= d * (forward * 0.5f);
        }

        return Vector2.ClampMagnitude(push, 1.5f);
    }

    static Vector2 SafeNormalize(Vector2 v)
    {
        return v.sqrMagnitude > 0.0025f ? v.normalized : Vector2.zero;
    }

    // --- Rumbo comun (camino A*) ------------------------------------------------------------------

    // La bandada recorre un camino A* por la cueva; cada murcielago apunta a un punto del camino unos metros
    // por delante del centro del grupo. Es solo un rumbo suave: la forma del grupo la deciden las tres reglas.
    void UpdateGoal()
    {
        if (path == null || pathIndex >= path.Count - 1)
        {
            hasGoal = false;
            retryTimer -= Time.deltaTime;
            if (retryTimer <= 0f)
            {
                retryTimer = 1f;
                PickRoute(null);
            }

            return;
        }

        Vector2 center = Centroid();
        Vector2 node = new Vector2(path[pathIndex].x, path[pathIndex].z);
        if ((node - center).sqrMagnitude < 9f) pathIndex++;

        Vector3 ahead = path[Mathf.Min(pathIndex + 3, path.Count - 1)];
        goalPoint = new Vector2(ahead.x, ahead.z);
        hasGoal = true;
    }

    // Elige un destino lejano (y, si hubo un ruido, lejos de el) y calcula el camino.
    void PickRoute(Vector3? awayFrom)
    {
        if (Pathfinder.Instance == null || pos == null) return;

        Vector3 from = NearestToCentroid();

        for (int attempt = 0; attempt < 12; attempt++)
        {
            if (!Pathfinder.Instance.TryGetRandomPoint(from, roamRadius, out Vector3 target)) continue;
            if (awayFrom.HasValue && (target - awayFrom.Value).sqrMagnitude < 144f) continue;

            List<Vector3> found = Pathfinder.Instance.FindPath(from, target, 1);
            if (found == null || found.Count < 6) continue;

            path = found;
            pathIndex = 0;
            return;
        }

        path = null;
    }

    Vector2 Centroid()
    {
        Vector2 sum = Vector2.zero;
        for (int i = 0; i < pos.Length; i++) sum += pos[i];
        return sum / pos.Length;
    }

    // El centro del grupo puede caer dentro de un muro si la bandada se parte en una esquina: se usa el murcielago mas cercano a el.
    Vector3 NearestToCentroid()
    {
        Vector2 center = Centroid();
        int best = 0;
        float bestSq = float.MaxValue;

        for (int i = 0; i < pos.Length; i++)
        {
            float sq = (pos[i] - center).sqrMagnitude;
            if (sq < bestSq)
            {
                bestSq = sq;
                best = i;
            }
        }

        return new Vector3(pos[best].x, 0f, pos[best].y);
    }

    // --- Miedo -------------------------------------------------------------------------------------

    void Scare(Vector3 source, float radius)
    {
        if (pos == null || radius < 1.5f) return;

        Vector2 origin = new Vector2(source.x, source.z);
        float r2 = radius * radius;
        bool any = false;

        for (int i = 0; i < pos.Length; i++)
        {
            if ((pos[i] - origin).sqrMagnitude > r2) continue;

            if (fear[i] <= 0f) CountScared(i);
            fear[i] = fearTime;
            fearFrom[i] = origin;
            any = true;
        }

        // Si algun murcielago se asusto, la bandada cambia de rumbo y se aleja del ruido.
        if (any && Time.time >= nextRoute)
        {
            nextRoute = Time.time + 1.5f;
            PickRoute(source);
        }
    }

    void CountScared(int i)
    {
        newlyScared++;
        newlyScaredSum += pos[i];
    }

    // Efecto en el juego: si se asustan muchos a la vez, la bandada CHILLA y las bestias de alrededor van a mirar.
    void CheckScreech()
    {
        int needed = Mathf.Max(6, Count / 5);

        if (newlyScared >= needed && Levels.Current.batsScreech && Time.time >= nextScreech)
        {
            nextScreech = Time.time + 7f;

            Vector2 where = newlyScaredSum / newlyScared;
            Vector3 world = new Vector3(where.x, 0f, where.y);
            NoiseVisuals.Wave(world, 9f, NoiseKind.Impact);
            Sfx.Play(Sfx.Screech);

            // El chillido alerta a las bestias directamente (no vuelve a asustar a la propia bandada).
            foreach (NPCMovement beast in NPCMovement.All.ToArray())
            {
                Vector3 d = beast.transform.position - world;
                d.y = 0f;
                if (d.magnitude < 13f) beast.Alert(world, 5f, false);
            }

            if (!screechExplained)
            {
                screechExplained = true;
                ToolsHud.Toast("¡LOS MURCIÉLAGOS CHILLAN! LOS GUARDIANES CERCANOS VAN A MIRAR");
            }
        }

        // La cuenta se reinicia cada medio segundo: hace falta asustar a muchos de golpe.
        if (Time.time >= countWindowEnd)
        {
            countWindowEnd = Time.time + 0.5f;
            newlyScared = 0;
            newlyScaredSum = Vector2.zero;
        }
    }

    void ScareNearPlayer()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;
            player = found.transform;
            playerMovement = found.GetComponent<PlayerMovement>();
        }

        // En sigilo hay que acercarse mucho mas para asustarlos.
        float radius = playerMovement != null && playerMovement.isSneaking ? playerScareRadius * 0.45f : playerScareRadius;
        Vector2 origin = new Vector2(player.position.x, player.position.z);
        float r2 = radius * radius;

        for (int i = 0; i < pos.Length; i++)
        {
            if ((pos[i] - origin).sqrMagnitude > r2) continue;

            if (fear[i] <= 0f) CountScared(i);
            fear[i] = Mathf.Max(fear[i], 1.5f);
            fearFrom[i] = origin;
        }
    }

    // --- Dibujo ------------------------------------------------------------------------------------

    void LateUpdate()
    {
        if (pos == null) return;

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Quaternion facing = cam.transform.rotation;
        Vector3 camRight = cam.transform.right;
        Sprite[] frames = BatArt.Frames();

        for (int i = 0; i < pos.Length; i++)
        {
            float bob = Mathf.Sin(Time.time * 2.1f + phase[i]) * 0.15f;
            Vector3 world = new Vector3(pos[i].x, height[i] + bob, pos[i].y);

            batTransform[i].SetPositionAndRotation(world, facing);

            // El murcielago mira hacia donde vuela (de izquierda a derecha segun la camara).
            Vector3 velocity = new Vector3(dir[i].x, 0f, dir[i].y);
            batSprite[i].flipX = Vector3.Dot(velocity, camRight) < 0f;

            // Aleteo: mas rapido al huir.
            float flap = fear[i] > 0f ? 14f : 8f;
            batSprite[i].sprite = frames[Mathf.FloorToInt(Time.time * flap + phase[i] * 3f) & 1];

            shadowTransform[i].position = new Vector3(pos[i].x, 0.03f, pos[i].y);
        }
    }

    // --- Medidas (para ajustar la bandada y comprobar que es estable) ----------------------------

    public struct SwarmStats
    {
        public float minPairDistance;       // menor distancia entre dos murcielagos
        public float meanNearestNeighbor;   // espaciado tipico
        public float meanDistanceToCenter;  // que tan junta esta la bandada
        public float alignment;             // 1 = todos vuelan en la misma direccion, 0 = cada uno a lo suyo
        public int insideWalls;             // murcielagos dentro de un muro (debe ser 0)
        public int scared;                  // murcielagos asustados en este momento
        public int wallHits;                // choques evitados por la red de seguridad (acumulados)
    }

    public SwarmStats Stats()
    {
        SwarmStats s = new SwarmStats();
        int n = pos.Length;
        Vector2 center = Centroid();
        Vector2 headings = Vector2.zero;
        float minPair = float.MaxValue;
        float sumNearest = 0f;
        float sumCenter = 0f;

        for (int i = 0; i < n; i++)
        {
            float nearest = float.MaxValue;
            for (int j = 0; j < n; j++)
            {
                if (j == i) continue;
                float d = Vector2.Distance(pos[i], pos[j]);
                nearest = Mathf.Min(nearest, d);
                minPair = Mathf.Min(minPair, d);
            }

            sumNearest += nearest;
            sumCenter += Vector2.Distance(pos[i], center);
            headings += dir[i];
            if (Blocked(pos[i])) s.insideWalls++;
            if (fear[i] > 0f) s.scared++;
        }

        s.wallHits = wallHits;

        s.minPairDistance = minPair;
        s.meanNearestNeighbor = sumNearest / n;
        s.meanDistanceToCenter = sumCenter / n;
        s.alignment = (headings / n).magnitude;
        return s;
    }

    void OnDrawGizmosSelected()
    {
        if (!drawGizmos || pos == null) return;

        // Camino de la bandada.
        if (path != null)
        {
            Gizmos.color = Color.cyan;
            for (int i = Mathf.Max(0, pathIndex); i < path.Count - 1; i++)
                Gizmos.DrawLine(new Vector3(path[i].x, 0.3f, path[i].z), new Vector3(path[i + 1].x, 0.3f, path[i + 1].z));
        }

        // Radios de vecindad del primer murcielago.
        Vector3 p = new Vector3(pos[0].x, height[0], pos[0].y);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(p, neighborRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(p, separationRadius);
    }
}

// Arte de los murcielagos, dibujado por codigo (pixel art de 16 px por metro): dos posturas, alas arriba y alas abajo.
public static class BatArt
{
    const int W = 20;
    const int H = 12;

    static Sprite[] frames;

    static readonly Color Edge = new Color(0.08f, 0.06f, 0.12f, 1f);
    static readonly Color Body = new Color(0.42f, 0.34f, 0.58f, 1f);
    static readonly Color Wing = new Color(0.68f, 0.58f, 0.88f, 1f);
    static readonly Color Eye = new Color(1f, 0.85f, 0.30f, 1f);

    public static Sprite[] Frames()
    {
        if (frames != null && frames[0] != null && frames[1] != null) return frames;

        frames = new Sprite[2];
        frames[0] = Draw(true);
        frames[1] = Draw(false);
        return frames;
    }

    static Sprite Draw(bool wingsUp)
    {
        Color[] pixels = new Color[W * H];
        bool[] solid = new bool[W * H];
        Color[] baseColor = new Color[W * H];

        float cx = (W - 1) / 2f;

        // Alas: dos triangulos que salen de los hombros hasta la punta (arriba o abajo segun la postura).
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 topShoulder = new Vector2(cx + side * 1.5f, 7f);
            Vector2 lowShoulder = new Vector2(cx + side * 1.5f, 3f);
            Vector2 tip = new Vector2(cx + side * 9f, wingsUp ? 10.5f : 1f);

            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (InTriangle(new Vector2(x, y), topShoulder, lowShoulder, tip))
                    {
                        solid[y * W + x] = true;
                        baseColor[y * W + x] = Wing;
                    }
        }

        // Cuerpo (elipse) y orejas.
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float dx = (x - cx) / 2.3f;
                float dy = (y - 5f) / 3.6f;
                if (dx * dx + dy * dy <= 1f)
                {
                    solid[y * W + x] = true;
                    baseColor[y * W + x] = Body;
                }
            }
        }

        SetPixel(solid, baseColor, Mathf.RoundToInt(cx - 1.5f), 9, Body);
        SetPixel(solid, baseColor, Mathf.RoundToInt(cx + 1.5f), 9, Body);
        SetPixel(solid, baseColor, Mathf.RoundToInt(cx - 1.5f), 10, Body);
        SetPixel(solid, baseColor, Mathf.RoundToInt(cx + 1.5f), 10, Body);

        // Contorno oscuro alrededor de toda la silueta.
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (!solid[i]) { pixels[i] = Color.clear; continue; }

                bool border = x == 0 || y == 0 || x == W - 1 || y == H - 1
                              || !solid[i - 1] || !solid[i + 1] || !solid[i - W] || !solid[i + W];
                pixels[i] = border ? Edge : baseColor[i];
            }
        }

        // Ojos.
        pixels[6 * W + Mathf.RoundToInt(cx - 1f)] = Eye;
        pixels[6 * W + Mathf.RoundToInt(cx + 1f)] = Eye;

        Texture2D texture = new Texture2D(W, H, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels(pixels);
        texture.Apply();

        return Sprite.Create(texture, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 16f);
    }

    static void SetPixel(bool[] solid, Color[] baseColor, int x, int y, Color color)
    {
        if (x < 0 || x >= W || y < 0 || y >= H) return;
        solid[y * W + x] = true;
        baseColor[y * W + x] = color;
    }

    static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Sign(p, a, b);
        float d2 = Sign(p, b, c);
        float d3 = Sign(p, c, a);
        bool negative = d1 < 0f || d2 < 0f || d3 < 0f;
        bool positive = d1 > 0f || d2 > 0f || d3 > 0f;
        return !(negative && positive);
    }

    static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
    {
        return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }
}
