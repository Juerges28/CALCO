using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Senala en el mapa (editor y minimapa) los puntos de referencia ya descubiertos: un marco sobre la zona que hay
// que dibujar y el icono del monumento. Dorado = falta dibujar; verde con visto bueno = incluido.
public class MapMarkers : MonoBehaviour
{
    class Marker
    {
        public GameObject root;
        public Image[] edges = new Image[4];
        public Image icon;
        public Image check;
    }

    readonly Dictionary<Landmark, Marker> editor = new Dictionary<Landmark, Marker>();
    readonly Dictionary<Landmark, Marker> mini = new Dictionary<Landmark, Marker>();
    readonly Dictionary<MineralVein, Image> editorVeins = new Dictionary<MineralVein, Image>();
    readonly Dictionary<MineralVein, Image> miniVeins = new Dictionary<MineralVein, Image>();

    void LateUpdate()
    {
        EditorMap map = EditorMap.Instance;
        if (map != null && map.Ready)
        {
            Refresh(editor, map.mapImage, 4f, 1f);
            RefreshVeins(editorVeins, map.mapImage, 26f);
        }

        if (Minimap.Instance != null && Minimap.Instance.Content != null)
        {
            Refresh(mini, Minimap.Instance.Content, 2f, 0.9f);
            RefreshVeins(miniVeins, Minimap.Instance.Content, 12f);
        }
    }

    // Rombo verde donde Tika marco una veta.
    static void RefreshVeins(Dictionary<MineralVein, Image> markers, RectTransform host, float size)
    {
        if (WorldGenerator.Instance == null) return;

        float width = WorldGenerator.Instance.width;
        float height = WorldGenerator.Instance.height;

        foreach (MineralVein vein in MineralVein.All)
        {
            if (!vein.Marked) continue;

            if (!markers.TryGetValue(vein, out Image marker) || marker == null)
            {
                marker = UiKit.NewImage("VeinMarker", host, Decoy.Diamond(), new Color(0.4f, 1f, 0.7f));
                marker.raycastTarget = false;
                RectTransform rect = marker.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2((vein.Cell.x + 0.5f) / width, (vein.Cell.y + 0.5f) / height);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = Vector2.one * size;
                markers[vein] = marker;
            }

            marker.transform.SetAsLastSibling();
        }
    }

    void Refresh(Dictionary<Landmark, Marker> markers, RectTransform host, float edge, float iconScale)
    {
        if (WorldGenerator.Instance == null) return;

        float width = WorldGenerator.Instance.width;
        float height = WorldGenerator.Instance.height;

        foreach (Landmark landmark in Landmark.All)
        {
            if (!landmark.Discovered) continue;

            if (!markers.TryGetValue(landmark, out Marker marker) || marker.root == null)
            {
                marker = Build(host, landmark, edge);
                markers[landmark] = marker;

                int r = Landmark.MapRadius;
                RectTransform rect = (RectTransform)marker.root.transform;
                rect.anchorMin = new Vector2((landmark.Cell.x - r) / width, (landmark.Cell.y - r) / height);
                rect.anchorMax = new Vector2((landmark.Cell.x + r + 1) / width, (landmark.Cell.y + r + 1) / height);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }

            marker.root.transform.SetAsLastSibling();

            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5f);
            Color color = landmark.Included ? Landmark.Done : Landmark.Gold;
            color.a = landmark.Included ? 1f : pulse;
            foreach (Image line in marker.edges) line.color = color;
            marker.check.enabled = landmark.Included;
            marker.icon.rectTransform.localScale = Vector3.one * iconScale;
        }
    }

    static Marker Build(RectTransform host, Landmark landmark, float edge)
    {
        Marker marker = new Marker();
        marker.root = new GameObject("LandmarkMarker", typeof(RectTransform));
        marker.root.transform.SetParent(host, false);

        for (int i = 0; i < 4; i++)
        {
            Image line = UiKit.NewImage("Edge" + i, marker.root.transform, UiArt.Solid(), Landmark.Gold);
            line.raycastTarget = false;
            RectTransform rect = line.rectTransform;

            // Abajo, arriba, izquierda, derecha.
            rect.anchorMin = new Vector2(i == 3 ? 1f : 0f, i == 1 ? 1f : 0f);
            rect.anchorMax = new Vector2(i == 2 ? 0f : 1f, i == 0 ? 0f : 1f);
            rect.pivot = new Vector2(i == 3 ? 1f : i == 2 ? 0f : 0.5f, i == 1 ? 1f : i == 0 ? 0f : 0.5f);
            rect.sizeDelta = i < 2 ? new Vector2(0f, edge) : new Vector2(edge, 0f);
            rect.anchoredPosition = Vector2.zero;
            marker.edges[i] = line;
        }

        marker.icon = UiKit.NewImage("Icon", marker.root.transform, Landmark.Icon(landmark.Kind), Color.white);
        marker.icon.raycastTarget = false;
        marker.icon.preserveAspect = true;
        RectTransform icon = marker.icon.rectTransform;
        icon.anchorMin = new Vector2(0.22f, 0.15f);
        icon.anchorMax = new Vector2(0.78f, 0.85f);
        icon.offsetMin = icon.offsetMax = Vector2.zero;

        marker.check = UiKit.NewImage("Check", marker.root.transform, Landmark.CheckArt(), Landmark.Done);
        marker.check.raycastTarget = false;
        marker.check.preserveAspect = true;
        RectTransform check = marker.check.rectTransform;
        check.anchorMin = new Vector2(0.5f, 0.5f);
        check.anchorMax = new Vector2(1.05f, 1.05f);
        check.offsetMin = check.offsetMax = Vector2.zero;
        marker.check.enabled = false;

        return marker;
    }
}
