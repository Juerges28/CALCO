using System.Collections.Generic;
using UnityEngine;

// Constructor de mallas simples con orientacion de caras garantizada: cada triangulo se voltea si hace falta
// para que su normal apunte lejos de un punto interior del solido.
public class MeshBuilder
{
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Vector3> normals = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<Color> colors = new List<Color>();
    readonly List<int> triangles = new List<int>();

    public int Vertex(Vector3 position, Vector3 normal, Vector2 uv)
    {
        vertices.Add(position);
        normals.Add(normal);
        uvs.Add(uv);
        colors.Add(Color.white);
        return vertices.Count - 1;
    }

    public int Vertex(Vector3 position, Vector3 normal, Vector2 uv, Color color)
    {
        vertices.Add(position);
        normals.Add(normal);
        uvs.Add(uv);
        colors.Add(color);
        return vertices.Count - 1;
    }

    public void Triangle(int a, int b, int c, Vector3 inside)
    {
        Vector3 pa = vertices[a];
        Vector3 pb = vertices[b];
        Vector3 pc = vertices[c];

        Vector3 facing = Vector3.Cross(pb - pa, pc - pa);
        Vector3 outward = (pa + pb + pc) / 3f - inside;

        if (Vector3.Dot(facing, outward) >= 0f)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }
        else
        {
            triangles.Add(a);
            triangles.Add(c);
            triangles.Add(b);
        }
    }

    public Mesh ToMesh(string name, bool useColors = false)
    {
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        if (useColors) mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}

public static class CityMeshes
{
    // Cilindro con la base en y = 0. Las UV van en metros / tile (u alrededor, v hacia arriba).
    public static Mesh Cylinder(float radius, float height, int sides, float tileU, float tileV, bool cap = true)
    {
        MeshBuilder b = new MeshBuilder();
        Vector3 inside = new Vector3(0f, height * 0.5f, 0f);
        float circumference = 2f * Mathf.PI * radius;

        for (int i = 0; i < sides; i++)
        {
            float a0 = i / (float)sides * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
            Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
            Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));

            float u0 = i / (float)sides * circumference / tileU;
            float u1 = (i + 1) / (float)sides * circumference / tileU;
            float v1 = height / tileV;

            int v00 = b.Vertex(d0 * radius, d0, new Vector2(u0, 0f));
            int v01 = b.Vertex(d0 * radius + Vector3.up * height, d0, new Vector2(u0, v1));
            int v11 = b.Vertex(d1 * radius + Vector3.up * height, d1, new Vector2(u1, v1));
            int v10 = b.Vertex(d1 * radius, d1, new Vector2(u1, 0f));

            b.Triangle(v00, v01, v11, inside);
            b.Triangle(v00, v11, v10, inside);

            if (cap)
            {
                int c0 = b.Vertex(Vector3.up * height, Vector3.up, new Vector2(0.5f, 0.5f));
                int c1 = b.Vertex(d0 * radius + Vector3.up * height, Vector3.up, new Vector2(d0.x * 0.5f + 0.5f, d0.z * 0.5f + 0.5f));
                int c2 = b.Vertex(d1 * radius + Vector3.up * height, Vector3.up, new Vector2(d1.x * 0.5f + 0.5f, d1.z * 0.5f + 0.5f));
                b.Triangle(c0, c1, c2, inside);
            }
        }

        return b.ToMesh("Cylinder");
    }

    // Cono con la base en y = 0 y la punta en y = height.
    public static Mesh Cone(float radius, float height, int sides, float tile)
    {
        MeshBuilder b = new MeshBuilder();
        Vector3 inside = new Vector3(0f, height * 0.3f, 0f);
        float slope = Mathf.Atan2(radius, height);

        for (int i = 0; i < sides; i++)
        {
            float a0 = i / (float)sides * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
            Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
            Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            Vector3 n0 = (d0 * Mathf.Cos(slope) + Vector3.up * Mathf.Sin(slope)).normalized;
            Vector3 n1 = (d1 * Mathf.Cos(slope) + Vector3.up * Mathf.Sin(slope)).normalized;
            Vector3 nm = ((n0 + n1) * 0.5f).normalized;

            float u0 = i / (float)sides * 2f * Mathf.PI * radius / tile;
            float u1 = (i + 1) / (float)sides * 2f * Mathf.PI * radius / tile;

            int p0 = b.Vertex(d0 * radius, n0, new Vector2(u0, 0f));
            int p1 = b.Vertex(d1 * radius, n1, new Vector2(u1, 0f));
            int tip = b.Vertex(Vector3.up * height, nm, new Vector2((u0 + u1) * 0.5f, height / tile));
            b.Triangle(p0, p1, tip, inside);
        }

        return b.ToMesh("Cone");
    }

    // Semiesfera con la base en y = 0. Las UV siguen la longitud de arco (en metros / tile).
    public static Mesh Dome(float radius, int rings, int sides, float tile)
    {
        MeshBuilder b = new MeshBuilder();
        Vector3 inside = Vector3.zero;
        int[,] grid = new int[rings + 1, sides + 1];

        for (int r = 0; r <= rings; r++)
        {
            float phi = r / (float)rings * Mathf.PI * 0.5f;

            for (int s = 0; s <= sides; s++)
            {
                float theta = s / (float)sides * Mathf.PI * 2f;
                Vector3 n = new Vector3(Mathf.Cos(phi) * Mathf.Cos(theta), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Sin(theta));
                float u = theta * radius * Mathf.Cos(phi) / tile;
                float v = phi * radius / tile;
                grid[r, s] = b.Vertex(n * radius, n, new Vector2(u, v));
            }
        }

        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                b.Triangle(grid[r, s], grid[r + 1, s], grid[r + 1, s + 1], inside);
                b.Triangle(grid[r, s], grid[r + 1, s + 1], grid[r, s + 1], inside);
            }
        }

        return b.ToMesh("Dome");
    }

    // Tronco de piramide de cuatro lados (obelisco) con la base en y = 0.
    public static Mesh Frustum(float bottomHalf, float topHalf, float height, Vector2 tile)
    {
        MeshBuilder b = new MeshBuilder();
        Vector3 inside = new Vector3(0f, height * 0.5f, 0f);

        Vector3[] bottom =
        {
            new Vector3(-bottomHalf, 0f, -bottomHalf), new Vector3(-bottomHalf, 0f, bottomHalf),
            new Vector3(bottomHalf, 0f, bottomHalf), new Vector3(bottomHalf, 0f, -bottomHalf)
        };
        Vector3[] top =
        {
            new Vector3(-topHalf, height, -topHalf), new Vector3(-topHalf, height, topHalf),
            new Vector3(topHalf, height, topHalf), new Vector3(topHalf, height, -topHalf)
        };

        for (int i = 0; i < 4; i++)
        {
            int j = (i + 1) % 4;
            Vector3 normal = Vector3.Cross(bottom[j] - bottom[i], top[i] - bottom[i]).normalized;
            if (Vector3.Dot(normal, (bottom[i] + bottom[j]) * 0.5f) < 0f) normal = -normal;

            float width = Vector3.Distance(bottom[i], bottom[j]) / tile.x;
            float h = Mathf.Sqrt(height * height + (bottomHalf - topHalf) * (bottomHalf - topHalf)) / tile.y;

            int a = b.Vertex(bottom[i], normal, new Vector2(0f, 0f));
            int c = b.Vertex(top[i], normal, new Vector2(0f, h));
            int d = b.Vertex(top[j], normal, new Vector2(width, h));
            int e = b.Vertex(bottom[j], normal, new Vector2(width, 0f));
            b.Triangle(a, c, d, inside);
            b.Triangle(a, d, e, inside);
        }

        int t0 = b.Vertex(top[0], Vector3.up, new Vector2(0f, 0f));
        int t1 = b.Vertex(top[1], Vector3.up, new Vector2(0f, 1f));
        int t2 = b.Vertex(top[2], Vector3.up, new Vector2(1f, 1f));
        int t3 = b.Vertex(top[3], Vector3.up, new Vector2(1f, 0f));
        b.Triangle(t0, t1, t2, inside);
        b.Triangle(t0, t2, t3, inside);

        return b.ToMesh("Frustum");
    }

    // Diamante (dos piramides unidas por la base) centrado en el origen.
    public static Mesh Diamond(float radius, float halfHeight)
    {
        MeshBuilder b = new MeshBuilder();
        Vector3 inside = Vector3.zero;
        Vector3 topPoint = Vector3.up * halfHeight;
        Vector3 bottomPoint = Vector3.down * halfHeight;

        for (int i = 0; i < 4; i++)
        {
            float a0 = i * Mathf.PI * 0.5f;
            float a1 = (i + 1) * Mathf.PI * 0.5f;
            Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
            Vector3 p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;

            foreach (Vector3 apex in new[] { topPoint, bottomPoint })
            {
                Vector3 normal = Vector3.Cross(p1 - p0, apex - p0).normalized;
                Vector3 centroid = (p0 + p1 + apex) / 3f;
                if (Vector3.Dot(normal, centroid) < 0f) normal = -normal;

                int a = b.Vertex(p0, normal, new Vector2(0f, 0f));
                int c = b.Vertex(p1, normal, new Vector2(1f, 0f));
                int d = b.Vertex(apex, normal, new Vector2(0.5f, 1f));
                b.Triangle(a, c, d, inside);
            }
        }

        return b.ToMesh("Diamond");
    }
}

// Acumula piezas con el mismo material y las fusiona en una sola malla (muchos edificios, pocos draw calls).
public class MeshBatch
{
    readonly List<CombineInstance> parts = new List<CombineInstance>();
    readonly List<Mesh> temporary = new List<Mesh>();

    public int Count => parts.Count;

    public void Add(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)
    {
        CombineInstance ci = new CombineInstance();
        ci.mesh = mesh;
        ci.transform = Matrix4x4.TRS(position, rotation, scale);
        parts.Add(ci);
        temporary.Add(mesh);
    }

    public void Add(Mesh mesh, Vector3 position)
    {
        Add(mesh, position, Quaternion.identity, Vector3.one);
    }

    // Caja con UV en metros / tile (ver ProceduralMeshes.Box).
    public void AddBox(Vector3 center, Vector3 size, Vector2 tile)
    {
        Add(ProceduralMeshes.Box(size, tile), center);
    }

    public void AddBox(Vector3 center, Vector3 size, Vector2 tile, Quaternion rotation)
    {
        Add(ProceduralMeshes.Box(size, tile), center, rotation, Vector3.one);
    }

    public GameObject Build(string name, Transform parent, Material material, bool castShadows = true)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        if (parts.Count == 0) return go;

        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.CombineMeshes(parts.ToArray(), true, true);
        mesh.RecalculateBounds();

        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;

        foreach (Mesh m in temporary) Object.Destroy(m);
        temporary.Clear();
        parts.Clear();
        return go;
    }
}
