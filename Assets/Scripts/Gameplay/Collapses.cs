using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Derrumbes: cada cierto tiempo cae parte del techo cerca de Tika y corta el paso un rato. Son obstaculos DINAMICOS:
// las bestias que tenian esa zona en su camino recalculan el A* sobre la marcha.
// Nunca cae uno que deje parte de la cueva incomunicada.
public class Collapses : MonoBehaviour
{
    public float minInterval = 14f;
    public float maxInterval = 22f;
    public float warningTime = 2.2f;
    public float duration = 20f;

    readonly List<Vector2Int> activeCells = new List<Vector2Int>();
    Transform player;
    PlayerHealth health;
    float nextCollapse;
    bool explained;

    void Start()
    {
        nextCollapse = Time.time + 12f;
    }

    void Update()
    {
        if (Time.timeScale == 0f || Time.time < nextCollapse) return;

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;
            player = found.transform;
            health = found.GetComponent<PlayerHealth>();
        }

        nextCollapse = Time.time + Random.Range(minInterval, maxInterval);

        for (int attempt = 0; attempt < 40; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(5f, 13f);
            Vector2Int cell = WorldGenerator.Instance.WorldToCoord(player.position + new Vector3(offset.x, 0f, offset.y));

            if (!Pathfinder.Instance.IsWalkable(cell) || BeastNear(cell) || !KeepsConnected(cell)) continue;

            StartCoroutine(Fall(cell));
            return;
        }
    }

    static bool BeastNear(Vector2Int cell)
    {
        Vector3 position = WorldGenerator.Instance.CoordToWorld(cell, 1f);
        foreach (NPCMovement beast in NPCMovement.All)
        {
            if (Vector3.Distance(beast.transform.position, position) < 3.5f) return true;
        }

        return false;
    }

    static void Block(Vector2Int cell, int delta)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                TerrainCosts.Block(cell.x + dx, cell.y + dy, delta);
    }

    // Se comprueba en seco: si al bloquear se pierde mas que la propia zona, partiria la cueva.
    static bool KeepsConnected(Vector2Int cell)
    {
        int before = Reachable();
        Block(cell, 1);
        int after = Reachable();
        Block(cell, -1);

        return before > 0 && after >= before - 40;
    }

    static int Reachable()
    {
        WorldGenerator world = WorldGenerator.Instance;
        if (!Pathfinder.Instance.TryGetNearestWalkable(world.entrancePoint, out Vector2Int start)) return 0;

        bool[,] seen = new bool[world.width, world.height];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        seen[start.x, start.y] = true;
        int count = 0;

        Vector2Int[] steps = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            count++;

            foreach (Vector2Int step in steps)
            {
                Vector2Int next = cell + step;
                if (next.x < 0 || next.x >= world.width || next.y < 0 || next.y >= world.height) continue;
                if (seen[next.x, next.y] || !Pathfinder.Instance.IsWalkable(next)) continue;

                seen[next.x, next.y] = true;
                queue.Enqueue(next);
            }
        }

        return count;
    }

    IEnumerator Fall(Vector2Int cell)
    {
        Vector3 center = WorldGenerator.Instance.CoordToWorld(cell, 0f);

        if (!explained)
        {
            explained = true;
            ToolsHud.Toast("¡EL TECHO CRUJE! APÁRTATE DE LA MARCA ROJA");
        }

        // Aviso en el suelo.
        GameObject warning = new GameObject("CollapseWarning");
        warning.transform.SetParent(transform, false);
        warning.transform.position = center + Vector3.up * 0.1f;
        warning.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        SpriteRenderer sr = warning.AddComponent<SpriteRenderer>();
        sr.sprite = PixelSprites.Ring();
        sr.sortingOrder = 6;
        FogOfWar.Raise(sr);

        float start = Time.time;
        while (Time.time - start < warningTime)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin((Time.time - start) * 14f);
            sr.color = new Color(1f, 0.3f, 0.2f, 0.4f + 0.6f * pulse);
            warning.transform.localScale = Vector3.one * (3.4f / 3.9f) * (1f + 0.1f * pulse);
            yield return null;
        }

        Destroy(warning);
        NoiseVisuals.Puff(center + Vector3.up * 0.5f);
        Sfx.Play(Sfx.Rumble);

        Vector3 d = player.position - center;
        d.y = 0f;
        if (d.magnitude < 1.9f)
        {
            // Si te cae encima te hace dano, pero no te deja encerrado.
            if (health != null) health.TakeDamage(1, "Un derrumbe te sepultó");
            yield break;
        }

        Block(cell, 1);
        activeCells.Add(cell);
        GameObject rubble = BuildRubble(center);

        yield return new WaitForSeconds(duration);

        Block(cell, -1);
        activeCells.Remove(cell);
        NoiseVisuals.Puff(center + Vector3.up * 0.3f);
        Destroy(rubble);
    }

    GameObject BuildRubble(Vector3 center)
    {
        GameObject rubble = new GameObject("Rubble");
        rubble.transform.SetParent(transform, false);
        rubble.transform.position = center;

        BoxCollider box = rubble.AddComponent<BoxCollider>();
        box.center = Vector3.up;
        box.size = new Vector3(2.8f, 2f, 2.8f);

        for (int i = 0; i < 11; i++)
        {
            GameObject rock = new GameObject("Rock");
            rock.transform.SetParent(rubble.transform, false);
            rock.transform.localPosition = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.2f, 0.9f), Random.Range(-1.2f, 1.2f));
            rock.transform.localRotation = Random.rotation;
            rock.transform.localScale = Vector3.one * Random.Range(1.1f, 2f);
            rock.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.Rock(i % 3);
            rock.AddComponent<MeshRenderer>().sharedMaterial = CaveVisuals.Rock;
        }

        return rubble;
    }

    // Al cambiar de cueva no queda ninguna celda bloqueada.
    void OnDestroy()
    {
        foreach (Vector2Int cell in activeCells) Block(cell, -1);
    }
}
