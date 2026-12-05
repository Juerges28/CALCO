using System.Collections.Generic;
using UnityEngine;

// Bobinas de tungsteno tiradas por la cueva: caminar sobre ellas las suma a la mochila (si hay sitio).
public class RockPickup : MonoBehaviour
{
    public int amount = 2;

    static readonly List<GameObject> piles = new List<GameObject>();

    // Reparte `count` montones en celdas transitables, separados entre si y lejos de la entrada.
    public static void SpawnPiles(int count)
    {
        foreach (GameObject old in piles)
        {
            if (old != null) Destroy(old);
        }
        piles.Clear();

        if (Pathfinder.Instance == null || WorldGenerator.Instance == null) return;

        WorldGenerator world = WorldGenerator.Instance;
        List<Vector3> placed = new List<Vector3>();
        Vector3 entrance = world.CoordToWorld(world.entrancePoint, 0f);

        for (int i = 0; i < count; i++)
        {
            for (int attempt = 0; attempt < 120; attempt++)
            {
                Vector2Int cell = new Vector2Int(Random.Range(1, world.width - 1), Random.Range(1, world.height - 1));
                if (!Pathfinder.Instance.IsWalkable(cell)) continue;

                Vector3 position = world.CoordToWorld(cell, 0f);
                if (Vector3.Distance(position, entrance) < 12f) continue;
                if (TooClose(position, placed, 7f)) continue;

                placed.Add(position);
                piles.Add(Build(position));
                break;
            }
        }
    }

    static bool TooClose(Vector3 candidate, List<Vector3> others, float minDistance)
    {
        foreach (Vector3 other in others)
        {
            if (Vector3.Distance(candidate, other) < minDistance) return true;
        }

        return false;
    }

    static GameObject Build(Vector3 position)
    {
        GameObject pile = new GameObject("RockPile");
        pile.transform.position = position;

        SphereCollider trigger = pile.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.3f;
        pile.AddComponent<RockPickup>();

        // Bobinas tiradas en el suelo.
        Sprite sprite = ItemIcons.Get("rock");
        Vector3[] offsets = { new Vector3(-0.35f, 0.3f, 0f), new Vector3(0.35f, 0.28f, 0.15f), new Vector3(0f, 0.55f, -0.1f) };
        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject coil = new GameObject("Coil");
            coil.transform.SetParent(pile.transform, false);
            coil.transform.localPosition = offsets[i];
            coil.transform.localScale = Vector3.one * (0.7f / sprite.bounds.size.x);

            SpriteRenderer art = coil.AddComponent<SpriteRenderer>();
            art.sprite = sprite;
            art.sortingOrder = 2;
            coil.AddComponent<Billboard>();
        }

        // Brillo tenue para que se distinga en la oscuridad.
        GameObject halo = new GameObject("Halo");
        halo.transform.SetParent(pile.transform, false);
        halo.transform.localPosition = Vector3.up * 0.4f;
        halo.transform.localScale = Vector3.one * 2.6f;
        SpriteRenderer sr = halo.AddComponent<SpriteRenderer>();
        sr.sprite = PixelSprites.Glow();
        sr.color = new Color(1f, 0.8f, 0.45f, 0.22f);
        halo.AddComponent<Billboard>();

        return pile;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (RockInventory.Count >= RockInventory.MaxCarried) return;

        RockInventory.Add(amount + RunState.PickupBonus);
        NoiseVisuals.Puff(transform.position + Vector3.up * 0.3f);
        Sfx.Play(Sfx.Pickup, 0.7f);

        Destroy(gameObject);
    }
}
