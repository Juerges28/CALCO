using System.Collections.Generic;
using UnityEngine;

// Los Guardianes siguen circuitos de puntos de ruta estrictos. Tras observar a uno un par de segundos, Tika
// "aprende" su ruta: queda dibujada en el suelo (solo en zonas que ya conoce) con el color del Guardian. Si algo lo
// saca de su ronda, la ruta se apaga. Mientras acude a un senuelo se dibuja su camino en ambar.
public class GuardianRoutes : MonoBehaviour
{
    const float StudySeconds = 1.8f;
    const float DotSpacing = 1.1f;
    const float Refresh = 0.15f;

    class Study
    {
        public float watched;
        public bool learned;
        public int version = -1;
        public int terrain = -1;
        public GameObject root;
        public readonly List<SpriteRenderer> dots = new List<SpriteRenderer>();
    }

    readonly Dictionary<NPCMovement, Study> studies = new Dictionary<NPCMovement, Study>();
    readonly List<NPCMovement> gone = new List<NPCMovement>();
    readonly List<SpriteRenderer> lureDots = new List<SpriteRenderer>();
    Transform lureRoot;
    float nextRefresh;
    bool explained;

    void Update()
    {
        if (Time.timeScale == 0f || Time.time < nextRefresh) return;
        float step = Refresh;
        nextRefresh = Time.time + step;

        FogOfWar fog = FogOfWar.Instance;
        int lureUsed = 0;

        foreach (NPCMovement beast in NPCMovement.All)
        {
            if (!studies.TryGetValue(beast, out Study study))
            {
                study = new Study();
                studies[beast] = study;
            }

            if (!study.learned)
            {
                if (fog != null && !fog.Suppressed && fog.IsVisible(beast.transform.position)) study.watched += step;
                study.learned = study.watched >= StudySeconds || RunState.RevealRoutes;

                if (study.learned && !explained && !RunState.RevealRoutes)
                {
                    explained = true;
                    ToolsHud.Toast("RUTA APRENDIDA: ESPERA TU MOMENTO");
                }
            }

            if (study.learned) Draw(beast, study, fog);

            if (beast.Lured) lureUsed = DrawLure(beast, lureUsed);
        }

        for (int i = lureUsed; i < lureDots.Count; i++) lureDots[i].enabled = false;

        gone.Clear();
        foreach (KeyValuePair<NPCMovement, Study> pair in studies)
        {
            if (pair.Key == null) gone.Add(pair.Key);
        }

        foreach (NPCMovement key in gone)
        {
            if (studies[key].root != null) Destroy(studies[key].root);
            studies.Remove(key);
        }
    }

    void Draw(NPCMovement beast, Study study, FogOfWar fog)
    {
        List<Vector3> route = beast.PatrolRoute;

        if (route == null || route.Count < 2)
        {
            // La cueva cambio: hay que olvidar la ruta vieja.
            if (study.root != null) Destroy(study.root);
            study.root = null;
            study.dots.Clear();
            study.version = -1;
            return;
        }

        if (study.version != beast.RouteVersion || study.terrain != TerrainCosts.Version) Build(beast, study, route);

        float alpha = beast.Patrolling ? 0.75f : 0.18f;
        Color color = beast.MarkColor;
        color.a = alpha;

        foreach (SpriteRenderer dot in study.dots)
        {
            dot.enabled = fog == null || fog.IsSeen(dot.transform.position);
            dot.color = color;
        }
    }

    void Build(NPCMovement beast, Study study, List<Vector3> route)
    {
        study.version = beast.RouteVersion;
        study.terrain = TerrainCosts.Version;

        if (study.root != null) Destroy(study.root);
        study.root = new GameObject("PatrolRoute");
        study.root.transform.SetParent(transform, false);
        study.dots.Clear();

        for (int i = 0; i < route.Count; i++)
        {
            Vector3 from = route[i];
            Vector3 to = route[(i + 1) % route.Count];

            // Cada punto de ruta es un rombo; entre ellos, puntos por el camino real que recorrera (A*).
            study.dots.Add(NewDot(study.root.transform, Decoy.Diamond(), from, 0.55f));

            List<Vector3> path = Pathfinder.Instance.FindPath(from, to, beast.pathClearance) ?? Pathfinder.Instance.FindPath(from, to);
            if (path == null) continue;
            path = Pathfinder.Instance.Smooth(path, 1);

            float carried = 0f;
            for (int k = 1; k < path.Count; k++)
            {
                float length = Vector3.Distance(path[k - 1], path[k]);
                while (carried + length >= DotSpacing)
                {
                    float t = (DotSpacing - carried) / length;
                    Vector3 point = Vector3.Lerp(path[k - 1], path[k], t);
                    study.dots.Add(NewDot(study.root.transform, UiArt.Solid(), point, 0.17f));
                    path[k - 1] = point;
                    length = Vector3.Distance(path[k - 1], path[k]);
                    carried = 0f;
                }

                carried += length;
            }
        }
    }

    static SpriteRenderer NewDot(Transform parent, Sprite sprite, Vector3 position, float size)
    {
        GameObject go = new GameObject("Dot");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, 0.1f, position.z);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = Vector3.one * (size / Mathf.Max(0.001f, sprite.bounds.size.x));

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 3;
        FogOfWar.Raise(sr);
        return sr;
    }

    // El camino que sigue hacia el senuelo.
    int DrawLure(NPCMovement beast, int used)
    {
        List<Vector3> path = beast.CurrentPath;
        if (path == null) return used;

        if (lureRoot == null)
        {
            lureRoot = new GameObject("LureTrail").transform;
            lureRoot.SetParent(transform, false);
        }

        Vector3 previous = beast.transform.position;
        for (int i = beast.CurrentPathIndex; i < path.Count && used < 90; i++)
        {
            float length = Vector3.Distance(previous, path[i]);
            int pieces = Mathf.Max(1, Mathf.RoundToInt(length / 0.9f));

            for (int p = 1; p <= pieces && used < 90; p++)
            {
                if (used >= lureDots.Count) lureDots.Add(NewDot(lureRoot, UiArt.Solid(), Vector3.zero, 0.16f));

                SpriteRenderer dot = lureDots[used++];
                Vector3 point = Vector3.Lerp(previous, path[i], p / (float)pieces);
                dot.transform.position = new Vector3(point.x, 0.11f, point.z);
                dot.color = new Color(1f, 0.8f, 0.3f, 0.7f);
                dot.enabled = true;
            }

            previous = path[i];
        }

        return used;
    }
}
