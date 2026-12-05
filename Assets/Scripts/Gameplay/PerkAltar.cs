using System.Collections.Generic;
using UnityEngine;

// Altar de cristal repartido por la cueva: al tocarlo se elige 1 de 3 perks de expedicion (mutaciones que duran solo
// esa partida, casi todas de doble filo). Cada altar se usa una vez.
public class PerkAltar : MonoBehaviour
{
    static readonly List<GameObject> altars = new List<GameObject>();
    static Material crystalMaterial;
    static Material usedMaterial;

    Light glow;
    SpriteRenderer halo;
    MeshRenderer crystal;
    bool used;
    bool choosing;

    // Reparte `count` altares en celdas transitables, lejos de la entrada y entre si.
    public static void SpawnAltars(int count)
    {
        foreach (GameObject old in altars)
        {
            if (old != null) Destroy(old);
        }
        altars.Clear();

        if (Pathfinder.Instance == null || WorldGenerator.Instance == null) return;

        WorldGenerator world = WorldGenerator.Instance;
        List<Vector3> placed = new List<Vector3>();
        Vector3 entrance = world.CoordToWorld(world.entrancePoint, 0f);

        for (int i = 0; i < count; i++)
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                Vector2Int cell = new Vector2Int(Random.Range(2, world.width - 2), Random.Range(2, world.height - 2));
                if (!Pathfinder.Instance.IsWalkable(cell)) continue;

                Vector3 position = world.CoordToWorld(cell, 0f);
                if (Vector3.Distance(position, entrance) < 16f) continue;

                bool tooClose = false;
                foreach (Vector3 other in placed)
                {
                    if (Vector3.Distance(position, other) < 14f) tooClose = true;
                }
                if (tooClose) continue;

                placed.Add(position);
                altars.Add(Build(position));
                break;
            }
        }
    }

    static Material Emissive(Color color, float intensity)
    {
        Material m = CaveVisuals.Create("Altar Crystal", Texture2D.whiteTexture, color * 0.3f);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * intensity);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        return m;
    }

    static GameObject Build(Vector3 position)
    {
        if (crystalMaterial == null) crystalMaterial = Emissive(new Color(0.65f, 0.55f, 1f), 3f);
        if (usedMaterial == null) usedMaterial = Emissive(new Color(0.25f, 0.24f, 0.3f), 0.2f);

        GameObject altar = new GameObject("PerkAltar");
        altar.transform.position = position;

        SphereCollider trigger = altar.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.6f;
        PerkAltar script = altar.AddComponent<PerkAltar>();

        // Peana de roca.
        GameObject pedestal = new GameObject("Pedestal");
        pedestal.transform.SetParent(altar.transform, false);
        pedestal.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        pedestal.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.Box(new Vector3(1.3f, 0.7f, 1.3f), new Vector2(4f, 3.5f));
        pedestal.AddComponent<MeshRenderer>().sharedMaterial = CaveVisuals.Wall;

        // Cristal flotante.
        GameObject gem = new GameObject("Crystal");
        gem.transform.SetParent(altar.transform, false);
        gem.transform.localPosition = new Vector3(0f, 1.7f, 0f);
        gem.AddComponent<Bobbing>().amplitude = 0.18f;
        GameObject spin = new GameObject("Spin");
        spin.transform.SetParent(gem.transform, false);
        spin.AddComponent<SlowSpin>().degreesPerSecond = 40f;
        spin.AddComponent<MeshFilter>().sharedMesh = CityMeshes.Diamond(0.38f, 0.65f);
        script.crystal = spin.AddComponent<MeshRenderer>();
        script.crystal.sharedMaterial = crystalMaterial;

        GameObject haloObject = new GameObject("Halo");
        haloObject.transform.SetParent(gem.transform, false);
        haloObject.transform.localScale = Vector3.one * 3.4f;
        script.halo = haloObject.AddComponent<SpriteRenderer>();
        script.halo.sprite = PixelSprites.Glow();
        script.halo.color = new Color(0.65f, 0.55f, 1f, 0.5f);
        haloObject.AddComponent<Billboard>();

        GameObject lightObject = new GameObject("Light");
        lightObject.transform.SetParent(gem.transform, false);
        script.glow = lightObject.AddComponent<Light>();
        script.glow.type = LightType.Point;
        script.glow.color = new Color(0.7f, 0.6f, 1f);
        script.glow.intensity = 5f;
        script.glow.range = 8f;
        script.glow.shadows = LightShadows.None;

        return altar;
    }

    void OnTriggerEnter(Collider other)
    {
        if (used || choosing || ChoicePanel.IsOpen) return;
        if (!other.CompareTag("Player")) return;

        // Perks que aun no se tienen; si ya estan todos, el altar solo cura un poco la tinta... y se apaga.
        List<PerkDef> pool = new List<PerkDef>();
        foreach (PerkDef p in RunCatalog.Perks)
        {
            if (!RunState.HasPerk(p)) pool.Add(p);
        }

        if (pool.Count == 0)
        {
            Use();
            return;
        }

        List<PerkDef> offered = new List<PerkDef>();
        for (int i = 0; i < 3 && pool.Count > 0; i++)
        {
            int index = Random.Range(0, pool.Count);
            offered.Add(pool[index]);
            pool.RemoveAt(index);
        }

        List<ChoiceEntry> entries = new List<ChoiceEntry>();
        foreach (PerkDef p in offered)
        {
            entries.Add(new ChoiceEntry { icon = p.icon, title = p.name, effects = ChoiceEffect.Parse(p.chips) });
        }

        choosing = true;
        ChoicePanel.Show("ALTAR DE CRISTAL", "SOLO ESTA EXPEDICIÓN", new Color(0.8f, 0.75f, 1f), entries, index =>
        {
            choosing = false;
            if (index < 0 || index >= offered.Count) return;

            RunState.AddPerk(offered[index]);
            ToolsHud.Toast(offered[index].name + "  ACTIVADO");
            Use();
        }, false);
    }

    // El altar queda apagado y deja de ser un trigger.
    void Use()
    {
        used = true;

        Collider trigger = GetComponent<Collider>();
        if (trigger != null) trigger.enabled = false;

        if (glow != null) glow.enabled = false;
        if (halo != null) halo.enabled = false;
        if (crystal != null) crystal.sharedMaterial = usedMaterial;
    }
}
