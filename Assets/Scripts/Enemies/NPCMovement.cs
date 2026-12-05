using System.Collections.Generic;
using UnityEngine;

// Enemigo de la cueva. Combina tres tecnicas: ruido (lo que oye), puntos de ruta (a donde va cuando nadie lo molesta)
// y pathfinding A* (como llega). Cada bestia usa un Behavior distinto sobre la misma base:
//   Wander  - patrulla puntos al azar cerca de donde nacio (comportamiento original).
//   Route   - ronda un circuito fijo de puntos de ruta: predecible, se puede aprender y colarse entre vueltas.
//   Guard   - vigila una sala amplia; es grande y SOLO usa caminos anchos, asi que los tuneles estrechos son seguros.
//   Hunter  - recorre la cueva de punta a punta y, si te detecta, te persigue apuntando a donde VAS a estar;
//             si te pierde, registra el ultimo lugar donde te vio y los puntos de ruta cercanos.
[RequireComponent(typeof(CharacterController))]
public class NPCMovement : MonoBehaviour
{
    public enum State
    {
        Rest,
        Patrol,
        Investigate,
        Chase,
        Search,
        Evade
    }

    public enum Behavior
    {
        Wander,
        Route,
        Guard,
        Hunter
    }

    public float speed = 5f;
    // Las celdas del camino estan separadas 1 m. Una tolerancia mayor recorta esquinas.
    public float arriveDistance = 0.2f;

    [Header("Animation")]
    public Animator animator;
    public string movingParameter = "Moving";

    [Header("Proximity")]
    public float proximityRadius = 1.5f;
    public float proximityLoudness = 3f;
    public float proximityCheckInterval = 0.25f;

    [Header("Patrol")]
    public float patrolRadius = 5f;
    public float patrolGrowFactor = 2f;
    public float restTimeMin = 2f;
    public float restTimeMax = 5f;

    [Header("Interest")]
    public float interestPerLoudness = 1f;
    public float interestThreshold = 1f;
    public float interestDecay = 2f;

    [Header("Comportamiento")]
    public Behavior behavior = Behavior.Wander;
    // Margen de celdas libres a cada lado que necesita para pasar: 1 = normal, 2 = solo zonas anchas.
    public int pathClearance = 1;
    public int routeStops = 4;
    public float guardRadius = 9f;
    // Distancia a la que te ve si hay linea de vision (0 = no ve, solo oye).
    public float sightRange = 0f;
    public float chaseGiveUp = 26f;
    public float chaseSpeedFactor = 1.1f;
    // Tras tanto tiempo corriendo tras ti se cansa y baja a 70 % de velocidad: siempre hay una ventana para huir.
    public float chaseStamina = 6f;
    public float repathInterval = 0.35f;
    public float leadSeconds = 1.1f;
    public float searchWait = 1.1f;
    // Un sonido que llega rodeando mas de (distancia recta x factor + 6 m) de camino se amortigua y no se oye.
    public float hearPathFactor = 2.4f;
    // Si es mayor que 0, al verte avisa a las demas rondas cercanas.
    public float packCallRadius = 0f;

    // Las agiles esquivan la roca que ven venir (calculan donde caera).
    public bool canEvade = false;
    // Las grandes pisan las esporas sin frenarse.
    public bool trample = false;

    // La alerta de la cueva acelera a todos los enemigos a la vez.
    public static float GlobalSpeedFactor = 1f;

    // Todas las bestias vivas (separacion entre ellas, murcielagos y modo demostracion).
    public static readonly List<NPCMovement> All = new List<NPCMovement>();

    // Datos para el modo demostracion.
    public List<Vector3> CurrentPath { get { return path; } }
    public int CurrentPathIndex { get { return pathIndex; } }
    public List<Vector3> RawPath { get; private set; }
    public List<Vector3> PatrolRoute { get { return route; } }
    public int Replans { get; private set; }

    Vector3 destination;
    float nextReplan;
    int terrainVersion;
    Vector3 evadeVelocity;
    float evadeUntil;
    State stateBeforeEvade;
    float evadedImpact;
    readonly List<Vector3> neighbours = new List<Vector3>();

    public State state { get; private set; }

    // Senuelo: punto de ruta temporal de prioridad alta.
    public bool Lured { get { return Time.time < lureUntil; } }
    public bool Patrolling { get { return state == State.Rest || state == State.Patrol; } }
    public int RouteVersion { get; private set; }
    [System.NonSerialized] public Color MarkColor = Color.white;

    float lureUntil;
    bool offRoute;

    // true si el enemigo te detecto a ti (pasos o cercania); false si solo oyo un ruido (una roca).
    public bool AlertedByPlayer { get; private set; }

    CharacterController characterController;
    CharacterController playerController;
    int movingHash;
    Transform player;
    List<Vector3> path;
    int pathIndex;
    Vector3 patrolCenter;
    float restTimer;
    float proximityTimer;
    float interest;
    bool hasHeardSound;
    float startingPatrolRadius;
    float stuckTime;

    // Rutas y puestos (se calculan la primera vez que se patrulla en cada mapa).
    List<Vector3> route;
    int routeIndex = -1;
    List<Vector3> guardPoints;

    // Persecucion y rastreo.
    Vector3 lastKnown;
    float lostTime;
    float repathTimer;
    List<Vector3> searchPoints;
    int searchIndex;
    float searchPause;
    float nextPackCall;
    float sightTimer;
    float chaseTime;

    void Awake()
    {
        characterController = GetComponent<CharacterController>();
        // A muchos fotogramas por segundo cada paso es diminuto: sin esto el controlador lo descartaba.
        characterController.minMoveDistance = 0f;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        movingHash = Animator.StringToHash(movingParameter);
        startingPatrolRadius = patrolRadius;

        if (GetComponent<EnemyAlertIndicator>() == null) gameObject.AddComponent<EnemyAlertIndicator>();
    }

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void Start()
    {
        ResetForNewMap();
    }

    public void ResetForNewMap()
    {
        patrolCenter = transform.position;
        patrolRadius = startingPatrolRadius;
        interest = 0f;
        hasHeardSound = false;
        proximityTimer = 0f;
        route = null;
        routeIndex = -1;
        guardPoints = null;
        searchPoints = null;
        RawPath = null;
        Replans = 0;
        terrainVersion = TerrainCosts.Version;
        lureUntil = 0f;
        offRoute = false;
        StartRest();
    }

    // El Motor reconfiguro la cueva: la ruta vieja ya no sirve y se traza otra desde donde esta.
    public void OnCaveReshaped()
    {
        patrolCenter = transform.position;
        route = null;
        routeIndex = -1;
        searchPoints = null;
        interest = 0f;
        offRoute = false;
        StartRest();
        SnapToWideArea();
    }

    // Va hacia el senuelo rompiendo su patrulla. Solo lo ignora quien ya tiene a Tika encima.
    public bool Lure(Vector3 point, float until)
    {
        if (state == State.Chase && lostTime <= 0.5f && FindPlayer() && FlatDistanceTo(player.position) < 3.5f) return false;

        List<Vector3> way = FindPathTo(point, out List<Vector3> raw);
        if (way == null) return false;

        path = way;
        RawPath = raw;
        destination = point;
        pathIndex = 0;
        lureUntil = until;
        interest = interestThreshold * 3f;
        AlertedByPlayer = false;
        offRoute = true;
        state = State.Investigate;
        return true;
    }

    // Una bestia grande solo cabe por zonas amplias: si nacio en un pasillo, se recoloca en la sala ancha mas cercana
    // (y si no hay ninguna cerca, se comporta como una normal para no quedarse atascada).
    public void SnapToWideArea()
    {
        if (pathClearance <= 1 || Pathfinder.Instance == null || WorldGenerator.Instance == null) return;

        Vector2Int cell = WorldGenerator.Instance.WorldToCoord(transform.position);
        if (Pathfinder.Instance.IsWalkable(cell, pathClearance)) return;

        if (!Pathfinder.Instance.TryGetNearestWalkable(cell, out Vector2Int wide, pathClearance))
        {
            pathClearance = 1;
            return;
        }

        Vector3 target = WorldGenerator.Instance.CoordToWorld(wide, transform.position.y);
        characterController.enabled = false;
        transform.position = target;
        characterController.enabled = true;
        patrolCenter = target;
        route = null;
        guardPoints = null;
    }

    public void Alert(Vector3 position, float loudness, bool direct = false)
    {
        float newInterest = loudness * interestPerLoudness;

        if (newInterest < interestThreshold) return;
        if (state == State.Evade && Time.time < RockThreat.ImpactTime - 0.2f) return;

        // Mientras atiende un senuelo solo lo saca de ahi tenerte pegado.
        if (Lured && (!direct || FlatDistanceTo(position) > proximityRadius)) return;
        lureUntil = 0f;

        // En plena persecucion solo se actualiza donde estas.
        if (state == State.Chase)
        {
            if (direct)
            {
                lastKnown = position;
                lostTime = 0f;
            }
            else if (lostTime > 0.5f)
            {
                // Te perdio de vista y oye un ruido: va a ver que es (el distractor tambien funciona con los cazadores).
                lastKnown = position;
                BeginSearch();
            }

            return;
        }

        // Detectar a Tika pesa mas que el ruido que se estuviera investigando.
        bool spotted = direct && (behavior == Behavior.Hunter || !AlertedByPlayer);
        if (state == State.Investigate && newInterest < interest && !spotted) return;

        List<Vector3> heard = FindPathTo(position, out List<Vector3> heardRaw);
        if (heard == null) return;

        // El sonido se amortigua por los muros: si hay que dar un gran rodeo para llegar a el, no se oye.
        // Los pasos y la cercania (direct) no se filtran: es Tika quien esta ahi.
        if (!direct)
        {
            Vector3 flat = position - transform.position;
            flat.y = 0f;
            if (Pathfinder.PathLength(heard) > flat.magnitude * hearPathFactor + 9f) return;
        }

        if (!hasHeardSound)
        {
            hasHeardSound = true;
            patrolRadius *= patrolGrowFactor;
        }

        interest = newInterest;
        offRoute = true;
        AlertedByPlayer = direct;
        lastKnown = position;
        path = heard;
        RawPath = heardRaw;
        destination = position;
        pathIndex = 0;

        if (behavior == Behavior.Hunter && direct && FlatDistanceTo(position) <= sightRange * 1.6f + 4f)
        {
            BeginChase();
        }
        else
        {
            state = State.Investigate;
        }

        if (direct && packCallRadius > 0f) CallPack(position);
    }

    void Update()
    {
        CheckProximity();
        CheckSight();
        CheckThreat();
        CheckTerrainChanges();

        switch (state)
        {
            case State.Rest:
                UpdateRest();
                break;
            case State.Patrol:
                UpdatePatrol();
                break;
            case State.Investigate:
                UpdateInvestigate();
                break;
            case State.Chase:
                UpdateChase();
                break;
            case State.Search:
                UpdateSearch();
                break;
            case State.Evade:
                UpdateEvade();
                break;
        }
    }

    // --- Esquiva (fisica predictiva) ---------------------------------------------------------------

    void CheckThreat()
    {
        if (!canEvade || state == State.Evade || !RockThreat.Threatens(transform.position)) return;
        if (Mathf.Approximately(evadedImpact, RockThreat.ImpactTime)) return;

        evadedImpact = RockThreat.ImpactTime;
        stateBeforeEvade = state;
        state = State.Evade;
        evadeVelocity = Vector3.zero;
        evadeUntil = RockThreat.ImpactTime + 0.25f;
    }

    // Flee desde el punto donde va a caer la roca, sin meterse en las paredes.
    void UpdateEvade()
    {
        float run = speed * 1.7f;
        Vector3 force = Steering.Flee(transform.position, RockThreat.Point, evadeVelocity, run)
                      + Steering.AvoidWalls(transform.position, evadeVelocity, 1.2f) * run * 1.5f;
        evadeVelocity += force * Mathf.Min(1f, 8f * Time.deltaTime);
        evadeVelocity.y = 0f;
        evadeVelocity = Vector3.ClampMagnitude(evadeVelocity, run);

        Vector3 step = evadeVelocity * Time.deltaTime;
        if (Walkable(transform.position + step * 3f)) characterController.Move(step);
        else evadeVelocity = -evadeVelocity * 0.3f;

        if (evadeVelocity.sqrMagnitude > 0.01f) TurnTowards(evadeVelocity);
        SetMoving(true);

        if (Time.time < evadeUntil) return;

        // Pasado el impacto sigue con lo que hacia (el ruido de la roca lo hara ir a investigar).
        if (stateBeforeEvade == State.Chase)
        {
            BeginChase();
        }
        else if (stateBeforeEvade == State.Investigate)
        {
            state = State.Investigate;
            SetPath(destination);
        }
        else
        {
            StartRest();
        }
    }

    bool Walkable(Vector3 position)
    {
        return Pathfinder.Instance.IsWalkable(WorldGenerator.Instance.WorldToCoord(position), 1);
    }

    // Si aparece un derrumbe sobre su ruta, recalcula en el acto.
    void CheckTerrainChanges()
    {
        if (terrainVersion == TerrainCosts.Version) return;
        terrainVersion = TerrainCosts.Version;

        if (path == null) return;

        for (int i = pathIndex; i < path.Count; i++)
        {
            Vector2Int cell = WorldGenerator.Instance.WorldToCoord(path[i]);
            if (!TerrainCosts.IsBlocked(cell.x, cell.y)) continue;

            Replans++;
            SetPath(destination);
            return;
        }
    }

    void TurnTowards(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;

        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 1f - Mathf.Exp(-12f * Time.deltaTime));
    }

    // Empuje para no amontonarse con las demas bestias.
    Vector3 SeparationStep()
    {
        neighbours.Clear();
        foreach (NPCMovement other in All)
        {
            if (other != this) neighbours.Add(other.transform.position);
        }

        return Steering.Separation(transform.position, neighbours, 2f) * speed * 0.6f * Time.deltaTime;
    }

    bool FindPlayer()
    {
        if (player != null) return true;

        GameObject found = GameObject.FindGameObjectWithTag("Player");
        if (found == null) return false;

        player = found.transform;
        playerController = found.GetComponent<CharacterController>();
        return true;
    }

    void CheckProximity()
    {
        if (!FindPlayer()) return;

        proximityTimer -= Time.deltaTime;
        if (proximityTimer > 0f) return;
        proximityTimer = proximityCheckInterval;

        Vector3 offset = player.position - transform.position;
        offset.y = 0;

        if (offset.magnitude < proximityRadius) Alert(player.position, proximityLoudness, true);
    }

    // Vista: si estas dentro de su alcance y no hay un muro entre ambos, te ve (aunque no hagas ruido).
    void CheckSight()
    {
        if (sightRange <= 0f || state == State.Chase || !FindPlayer()) return;

        // Solo el cazador te sigue con la vista; el resto va al sitio donde te vio y ya.
        if (behavior != Behavior.Hunter && state == State.Investigate) return;

        sightTimer -= Time.deltaTime;
        if (sightTimer > 0f) return;
        sightTimer = 0.3f;

        if (FlatDistanceTo(player.position) > (Lured ? sightRange * 0.5f : sightRange)) return;
        if (!HasLineOfSight(player.position)) return;

        Alert(player.position, Mathf.Max(proximityLoudness, interestThreshold / Mathf.Max(0.01f, interestPerLoudness)), true);
    }

    float FlatDistanceTo(Vector3 point)
    {
        Vector3 d = point - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    // Rayo contra los muros de la cueva a la altura del pecho.
    bool HasLineOfSight(Vector3 target)
    {
        MeshCollider walls = WorldRenderer.Instance != null ? WorldRenderer.Instance.wallsMeshCollider : null;
        if (walls == null) return true;

        Vector3 from = new Vector3(transform.position.x, 1f, transform.position.z);
        Vector3 to = new Vector3(target.x, 1f, target.z);
        Vector3 delta = to - from;
        if (delta.sqrMagnitude < 0.01f) return true;

        return !walls.Raycast(new Ray(from, delta.normalized), out _, delta.magnitude);
    }

    void CallPack(Vector3 where)
    {
        if (Time.time < nextPackCall) return;
        nextPackCall = Time.time + 6f;

        foreach (NPCMovement other in FindObjectsByType<NPCMovement>(FindObjectsSortMode.None))
        {
            if (other == this || other.behavior != Behavior.Route) continue;
            if (FlatDistanceTo(other.transform.position) > packCallRadius) continue;

            other.Alert(where, 4f, false);
        }
    }

    void StartRest()
    {
        state = State.Rest;
        AlertedByPlayer = false;
        lureUntil = 0f;
        path = null;
        // Pausa siempre igual: el ritmo de cada ronda se puede aprender.
        restTimer = (restTimeMin + restTimeMax) * 0.5f;
        stuckTime = 0f;
        SetMoving(false);
    }

    void StartPatrol()
    {
        state = State.Patrol;

        if (TryPickPatrolTarget(out Vector3 target))
        {
            SetPath(target);
        }
        else
        {
            path = null;
        }
    }

    // Todos los Guardianes siguen un circuito estricto de puntos de ruta, siempre en el mismo orden. Cambia su forma
    // segun el tipo: ronda corta, puesto de guardia o circuito largo del cazador. Sin red de puntos de ruta se cae en
    // el patrullaje al azar original.
    bool TryPickPatrolTarget(out Vector3 target)
    {
        if (WaypointNetwork.IsReady && behavior != Behavior.Wander)
        {
            if (route == null || route.Count < 2)
            {
                route = BuildStrictRoute();
                routeIndex = -1;
                offRoute = false;
                RouteVersion++;
            }

            if (route.Count >= 2)
            {
                // Tras una distraccion vuelve al punto de su ronda que tenga mas cerca.
                if (offRoute)
                {
                    routeIndex = NearestRouteIndex() - 1;
                    offRoute = false;
                }

                routeIndex = (routeIndex + 1 + route.Count) % route.Count;
                target = route[routeIndex];
                return true;
            }
        }

        return Pathfinder.Instance.TryGetRandomPoint(patrolCenter, patrolRadius, out target);
    }

    List<Vector3> BuildStrictRoute()
    {
        if (behavior != Behavior.Guard) return WaypointNetwork.BuildRoute(patrolCenter, behavior == Behavior.Hunter ? 7 : routeStops);

        guardPoints = WaypointNetwork.Around(WaypointNetwork.BestRoomNear(patrolCenter, guardRadius));
        return guardPoints;
    }

    int NearestRouteIndex()
    {
        int best = 0;
        for (int i = 1; i < route.Count; i++)
        {
            if ((route[i] - transform.position).sqrMagnitude < (route[best] - transform.position).sqrMagnitude) best = i;
        }

        return best;
    }

    void UpdateRest()
    {
        restTimer -= Time.deltaTime;
        if (restTimer <= 0f) StartPatrol();
    }

    void UpdatePatrol()
    {
        if (FollowPath()) StartRest();
    }

    void UpdateInvestigate()
    {
        if (Lured)
        {
            FollowPath();
            return;
        }

        // Se agoto el senuelo: vuelve a su ronda.
        if (lureUntil > 0f)
        {
            StartRest();
            return;
        }

        if (FollowPath())
        {
            interest -= interestDecay * Time.deltaTime;
        }

        if (interest < interestThreshold)
        {
            StartRest();
        }
    }

    // --- Persecucion y rastreo (acechador) --------------------------------------------------------

    void BeginChase()
    {
        state = State.Chase;
        offRoute = true;
        AlertedByPlayer = true;
        chaseTime = 0f;
        lostTime = 0f;
        repathTimer = 0f;
    }

    void UpdateChase()
    {
        if (!FindPlayer())
        {
            StartRest();
            return;
        }

        chaseTime += Time.deltaTime;

        float distance = FlatDistanceTo(player.position);
        bool sees = distance <= Mathf.Max(sightRange, 6f) * 1.5f && HasLineOfSight(player.position);

        if (sees)
        {
            lastKnown = player.position;
            lostTime = 0f;
        }
        else
        {
            lostTime += Time.deltaTime;
        }

        if (distance > chaseGiveUp || lostTime > 1.6f)
        {
            BeginSearch();
            return;
        }

        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;

            // Intercepta: apunta a donde estara Tika en un instante segun su velocidad, no a donde esta ahora.
            Vector3 aim = lastKnown;
            if (sees && playerController != null)
            {
                Vector3 velocity = playerController.velocity;
                velocity.y = 0f;
                float lead = Mathf.Min(leadSeconds, distance / Mathf.Max(1f, speed));
                aim += velocity * lead;
            }

            SetPath(aim);
            SkipBehindNodes();
        }

        if (FollowPath()) repathTimer = 0f;
    }

    // Tras repetir el camino, el primer nodo puede quedar a la espalda: se salta para no dar tirones.
    void SkipBehindNodes()
    {
        if (path == null) return;

        while (pathIndex < path.Count - 1)
        {
            Vector3 toNode = path[pathIndex] - transform.position;
            toNode.y = 0f;
            Vector3 toNext = path[pathIndex + 1] - transform.position;
            toNext.y = 0f;

            if (toNode.magnitude < 0.9f && toNext.magnitude < toNode.magnitude + 1.2f) pathIndex++;
            else break;
        }
    }

    void BeginSearch()
    {
        state = State.Search;
        offRoute = true;
        AlertedByPlayer = false;
        interest = 0f;

        // Primero donde te vio por ultima vez; luego los puntos de ruta que rodean ese lugar.
        searchPoints = new List<Vector3> { lastKnown };
        foreach (Vector3 point in WaypointNetwork.NearestPoints(lastKnown, 3))
        {
            if ((point - lastKnown).sqrMagnitude > 4f) searchPoints.Add(point);
        }

        searchIndex = 0;
        searchPause = 0f;
        SetPath(searchPoints[0]);
    }

    void UpdateSearch()
    {
        if (searchPause > 0f)
        {
            searchPause -= Time.deltaTime;
            SetMoving(false);
            return;
        }

        if (!FollowPath()) return;

        // Llego: mira un momento y pasa al siguiente punto.
        searchIndex++;
        searchPause = searchWait;

        if (searchIndex >= searchPoints.Count)
        {
            StartRest();
            return;
        }

        SetPath(searchPoints[searchIndex]);
    }

    void SetMoving(bool moving)
    {
        if (animator != null) animator.SetBool(movingHash, moving);
    }

    // Camino A* suavizado; `raw` queda con los nodos originales de la rejilla.
    List<Vector3> FindPathTo(Vector3 target, out List<Vector3> raw)
    {
        raw = GridPathTo(target);
        return Pathfinder.Instance.Smooth(raw, pathClearance);
    }

    List<Vector3> GridPathTo(Vector3 target)
    {
        List<Vector3> full = Pathfinder.Instance.FindPath(transform.position, target, pathClearance);
        if (full != null || pathClearance <= 1) return full;

        // Una bestia grande que no cabe hasta el sitio del ruido se acerca todo lo que puede, en vez de ignorarlo.
        List<Vector3> narrow = Pathfinder.Instance.FindPath(transform.position, target, 1);
        if (narrow == null) return null;

        List<Vector3> prefix = new List<Vector3>();
        foreach (Vector3 point in narrow)
        {
            Vector2Int cell = WorldGenerator.Instance.WorldToCoord(point);
            if (!Pathfinder.Instance.IsWalkable(cell, pathClearance)) break;
            prefix.Add(point);
        }

        return prefix.Count > 0 ? prefix : null;
    }

    void SetPath(Vector3 target)
    {
        destination = target;
        path = FindPathTo(target, out List<Vector3> raw);
        RawPath = raw;
        pathIndex = 0;
    }

    bool FollowPath()
    {
        if (path == null || pathIndex >= path.Count)
        {
            SetMoving(false);
            return true;
        }

        Vector3 direction = path[pathIndex] - transform.position;
        direction.y = 0;

        float distance = direction.magnitude;
        if (distance <= Mathf.Min(arriveDistance, 0.25f))
        {
            pathIndex++;

            if (pathIndex >= path.Count)
            {
                SetMoving(false);
                return true;
            }

            return false;
        }

        bool chasing = state == State.Chase;
        float pace = speed * GlobalSpeedFactor * (chasing ? chaseSpeedFactor * (chaseTime > chaseStamina ? 0.7f : 1f) : 1f);
        if (!trample) pace *= TerrainCosts.SpeedFactor(transform.position);
        // Arrive: frena al acercarse al ultimo punto del camino.
        if (!chasing && pathIndex == path.Count - 1) pace *= Mathf.Clamp(distance / 1.6f, 0.35f, 1f);

        Vector3 step = direction.normalized * Mathf.Min(distance, pace * Time.deltaTime);
        Vector3 pushed = step + SeparationStep();
        if (Walkable(transform.position + pushed)) step = pushed;

        if (!Walkable(transform.position + step) && (Walkable(transform.position) || Steering.IsWall(transform.position + step)))
        {
            // Algo corta el paso (un derrumbe, un empujon): se replanifica hasta el mismo destino.
            if (Time.time >= nextReplan)
            {
                nextReplan = Time.time + 0.8f;
                Replans++;
                SetPath(destination);
                if (path != null) return false;
            }

            // Persiguiendo no se rinde: recalcula el camino en el siguiente fotograma.
            if (chasing)
            {
                repathTimer = 0f;
                return false;
            }

            // Con un senuelo tampoco: vuelve a calcular en cuanto le toque.
            if (Lured) return false;

            StartRest();
            return false;
        }

        Vector3 beforeMove = transform.position;
        characterController.Move(step);
        // Atascado = avanza mucho menos de lo que pidio. Antes se comparaba con una distancia fija por fotograma y, con
        // mas de unos 120 fps, cualquier paso normal contaba como atasco y la bestia se detenia cada 0.6 s.
        float asked = step.magnitude;
        bool blocked = asked > 0.00001f && (transform.position - beforeMove).magnitude < asked * 0.3f;
        stuckTime = blocked ? stuckTime + Time.deltaTime : 0f;
        if (stuckTime > 0.6f)
        {
            if (chasing)
            {
                stuckTime = 0f;
                repathTimer = 0f;
                return false;
            }

            if (Lured)
            {
                stuckTime = 0f;
                SetPath(destination);
                return false;
            }

            StartRest();
            return false;
        }
        TurnTowards(direction);
        SetMoving(true);
        return false;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, proximityRadius);

        if (path != null)
        {
            Gizmos.color = state == State.Chase ? Color.red : Color.cyan;
            Vector3 previous = transform.position;

            for (int i = pathIndex; i < path.Count; i++)
            {
                Vector3 point = new Vector3(path[i].x, transform.position.y, path[i].z);
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
        }

        if (route != null)
        {
            Gizmos.color = Color.yellow;
            for (int i = 0; i < route.Count; i++)
            {
                Vector3 a = new Vector3(route[i].x, 0.3f, route[i].z);
                Vector3 b = route[(i + 1) % route.Count];
                Gizmos.DrawWireSphere(a, 0.35f);
                Gizmos.DrawLine(a, new Vector3(b.x, 0.3f, b.z));
            }
        }

#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 2f, behavior + " " + state + " | interes " + interest.ToString("F1"));
#endif
    }

    void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? patrolCenter : transform.position;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(center, patrolRadius);
    }
}
