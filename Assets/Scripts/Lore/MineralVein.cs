using System.Collections.Generic;
using UnityEngine;

// Veta de mineral raro: no se extrae, se MARCA. Basta con acercarse a ella viendola; queda anotada en el mapa y
// sube el valor del cartucho (es justo lo que los compradores del campamento quieren saber).
public class MineralVein : MonoBehaviour
{
    const float MarkRadius = 2.8f;

    public static readonly List<MineralVein> All = new List<MineralVein>();

    public bool Marked { get; private set; }
    public Vector2Int Cell { get; private set; }

    Transform player;
    SpriteRenderer ring;
    float nextCheck;

    public static MineralVein Create(Vector3 position, Transform parent)
    {
        GameObject go = new GameObject("MineralVein");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, 0f, position.z);

        MineralVein vein = go.AddComponent<MineralVein>();
        vein.Cell = WorldGenerator.Instance.WorldToCoord(position);
        vein.Build();
        return vein;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Build()
    {
        GameObject art = new GameObject("Art");
        art.transform.SetParent(transform, false);

        Sprite sprite = ItemIcons.Get("mineral");
        float scale = 1.6f / sprite.bounds.size.y;
        art.transform.localScale = Vector3.one * scale;
        art.transform.localPosition = Vector3.up * 0.7f;

        SpriteRenderer sr = art.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 2;
        art.AddComponent<Billboard>();

        Light light = art.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(0.4f, 1f, 0.7f);
        light.range = 4f;
        light.intensity = 2f;
        light.shadows = LightShadows.None;

        GameObject mark = new GameObject("Mark");
        mark.transform.SetParent(transform, false);
        mark.transform.localPosition = Vector3.up * 0.09f;
        mark.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        mark.transform.localScale = Vector3.one * (2.2f / 3.9f);
        ring = mark.AddComponent<SpriteRenderer>();
        ring.sprite = PixelSprites.Ring();
        ring.color = new Color(0.4f, 1f, 0.7f, 0.9f);
        ring.sortingOrder = 3;
        ring.enabled = false;
    }

    void Update()
    {
        if (Marked || Time.time < nextCheck) return;
        nextCheck = Time.time + 0.2f;

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;
            player = found.transform;
        }

        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        if (flat.magnitude > MarkRadius) return;
        if (FogOfWar.Instance != null && !FogOfWar.Instance.IsVisible(transform.position)) return;

        Marked = true;
        ring.enabled = true;
        Backpack.AddMineral();
        Sfx.Play(Sfx.Pickup);
        ToolsHud.Toast("VETA MARCADA EN EL MAPA");
    }
}
