using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Map2Builder
{
    const float Half = 30f;
    const float RimRadius = 22f;
    const float FloorRadius = 16f;
    const float Depth = 3.5f;
    const float BridgeHeight = 1.2f;
    const string AssetFolder = "Assets/Map2Assets";

    static Material grass, sand, wood, darkWood, stone, bush;
    static Transform root;

    [MenuItem("Tools/Hold This/Build Map 2 (Sunken Trenches)")]
    static void Build()
    {
        GameObject old = GameObject.Find("Map2_Generated");
        if (old != null) Object.DestroyImmediate(old);

        if (!AssetDatabase.IsValidFolder(AssetFolder)) AssetDatabase.CreateFolder("Assets", "Map2Assets");

        grass = MakeMaterial("Map2_Grass", new Color(0.36f, 0.72f, 0.2f));
        sand = MakeMaterial("Map2_Sand", new Color(0.85f, 0.65f, 0.42f));
        wood = MakeMaterial("Map2_Wood", new Color(0.5f, 0.31f, 0.18f));
        darkWood = MakeMaterial("Map2_DarkWood", new Color(0.36f, 0.22f, 0.13f));
        stone = MakeMaterial("Map2_Stone", new Color(0.7f, 0.72f, 0.74f));
        bush = MakeMaterial("Map2_Bush", new Color(0.28f, 0.62f, 0.22f));

        root = new GameObject("Map2_Generated").transform;

        BuildGroundAndPit();
        BuildBaseSides();
        BuildBridge(45f, 0f);
        BuildBridge(135f, 0.02f);
        BuildHills();
        BuildLogsAndStones();
        BuildFence();

        AssetDatabase.SaveAssets();
        Selection.activeTransform = root;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    static Material MakeMaterial(string name, Color color)
    {
        string path = AssetFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            m = new Material(s);
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = color;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.05f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Tri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 hint)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), hint) < 0f)
        {
            Vector3 tmp = b;
            b = c;
            c = tmp;
        }
        int i = v.Count;
        v.Add(a);
        v.Add(b);
        v.Add(c);
        t.Add(i);
        t.Add(i + 1);
        t.Add(i + 2);
    }

    static void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint)
    {
        Tri(v, t, a, b, c, hint);
        Tri(v, t, a, c, d, hint);
    }

    static GameObject MeshObject(string name, Mesh mesh, Material[] mats, Transform parent)
    {
        mesh.name = name;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        string path = AssetFolder + "/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);

        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = mats;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Quaternion rot, bool collider = true)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Transform Group(string name, Transform parent)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        return g.transform;
    }

    static Vector3 Dir(float degrees)
    {
        float r = degrees * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(r), 0f, Mathf.Sin(r));
    }

    static void BuildGroundAndPit()
    {
        Transform group = Group("Ground", root);

        Vector3[] rim = new Vector3[8];
        Vector3[] floor = new Vector3[8];
        Vector3[] edge = new Vector3[8];
        for (int k = 0; k < 8; k++)
        {
            float a = 22.5f + 45f * k;
            Vector3 d = Dir(a);
            rim[k] = d * RimRadius;
            floor[k] = d * FloorRadius + Vector3.down * Depth;
            float scale = Half / Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.z));
            edge[k] = d * scale;
        }

        List<Vector3> gv = new List<Vector3>();
        List<int> gt = new List<int>();
        for (int k = 0; k < 8; k++)
        {
            int n = (k + 1) % 8;
            bool kOnX = Mathf.Abs(edge[k].x) > Half - 0.01f && Mathf.Abs(edge[k].z) < Half - 0.01f;
            bool nOnX = Mathf.Abs(edge[n].x) > Half - 0.01f && Mathf.Abs(edge[n].z) < Half - 0.01f;
            if (kOnX != nOnX)
            {
                Vector3 corner = new Vector3(Mathf.Sign(edge[k].x + edge[n].x) * Half, 0f, Mathf.Sign(edge[k].z + edge[n].z) * Half);
                Tri(gv, gt, rim[k], edge[k], corner, Vector3.up);
                Tri(gv, gt, rim[k], corner, edge[n], Vector3.up);
                Tri(gv, gt, rim[k], edge[n], rim[n], Vector3.up);
            }
            else
            {
                Quad(gv, gt, rim[k], edge[k], edge[n], rim[n], Vector3.up);
            }
        }
        Mesh grassMesh = new Mesh();
        grassMesh.SetVertices(gv);
        grassMesh.SetTriangles(gt, 0);
        MeshObject("Map2_GrassTop", grassMesh, new[] { grass }, group);

        List<Vector3> sv = new List<Vector3>();
        List<int> st = new List<int>();
        for (int k = 0; k < 8; k++)
        {
            int n = (k + 1) % 8;
            Vector3 mid = (rim[k] + rim[n]) * 0.5f;
            Vector3 hint = -mid.normalized + Vector3.up;
            Quad(sv, st, rim[k], rim[n], floor[n], floor[k], hint);
            Tri(sv, st, new Vector3(0f, -Depth, 0f), floor[k], floor[n], Vector3.up);
        }
        Mesh pitMesh = new Mesh();
        pitMesh.SetVertices(sv);
        pitMesh.SetTriangles(st, 0);
        MeshObject("Map2_Pit", pitMesh, new[] { sand }, group);
    }

    static void BuildBaseSides()
    {
        Transform group = Group("BaseSides", root);
        float height = Depth + 1f;
        float y = -height * 0.5f;
        Quaternion id = Quaternion.identity;
        Prim(PrimitiveType.Cube, "SideN", group, new Vector3(0f, y, Half - 0.25f), new Vector3(Half * 2f, height, 0.5f), sand, id);
        Prim(PrimitiveType.Cube, "SideS", group, new Vector3(0f, y, -Half + 0.25f), new Vector3(Half * 2f, height, 0.5f), sand, id);
        Prim(PrimitiveType.Cube, "SideE", group, new Vector3(Half - 0.25f, y, 0f), new Vector3(0.5f, height, Half * 2f), sand, id);
        Prim(PrimitiveType.Cube, "SideW", group, new Vector3(-Half + 0.25f, y, 0f), new Vector3(0.5f, height, Half * 2f), sand, id);
        Prim(PrimitiveType.Cube, "Bottom", group, new Vector3(0f, -height - 0.25f, 0f), new Vector3(Half * 2f, 0.5f, Half * 2f), sand, id);
    }

    static void BuildBridge(float angle, float lift)
    {
        float apothem = RimRadius * Mathf.Cos(22.5f * Mathf.Deg2Rad);
        float half = apothem + 1f;
        float length = half * 2f;
        float width = 4.5f;
        float thickness = 0.4f;
        float top = BridgeHeight + lift;

        GameObject bridge = new GameObject("Bridge_" + angle);
        bridge.transform.SetParent(root, false);
        bridge.transform.localRotation = Quaternion.LookRotation(Dir(angle), Vector3.up);

        Transform t = bridge.transform;
        Quaternion id = Quaternion.identity;
        Prim(PrimitiveType.Cube, "Deck", t, new Vector3(0f, top - thickness * 0.5f, 0f), new Vector3(width, thickness, length), wood, id);

        foreach (float dir in new[] { -1f, 1f })
        {
            float blockHeight = top - thickness;
            if (blockHeight > 0.05f)
            {
                Prim(PrimitiveType.Cube, "EndBlock", t, new Vector3(0f, blockHeight * 0.5f, dir * (apothem + 0.5f)), new Vector3(width - 0.2f, blockHeight, 1f), darkWood, id, false);
            }
            BuildStairs(t, dir, half, top, width);
        }

        float start = 3f;
        float railLength = half - start;
        float railMid = start + railLength * 0.5f;
        foreach (float side in new[] { -1f, 1f })
        {
            foreach (float dir in new[] { -1f, 1f })
            {
                float x = side * (width * 0.5f - 0.15f);
                Prim(PrimitiveType.Cube, "RailTop", t, new Vector3(x, top + 1.1f, dir * railMid), new Vector3(0.12f, 0.14f, railLength), darkWood, id);
                Prim(PrimitiveType.Cube, "RailMid", t, new Vector3(x, top + 0.55f, dir * railMid), new Vector3(0.1f, 0.12f, railLength), darkWood, id);
                for (float z = start; z <= half - 0.1f; z += 2.5f)
                {
                    Prim(PrimitiveType.Cube, "Post", t, new Vector3(x, top + 0.6f, dir * z), new Vector3(0.2f, 1.2f, 0.2f), darkWood, id);
                }
            }
        }
    }

    static void BuildStairs(Transform bridge, float dir, float half, float top, float width)
    {
        float stepHeight = 0.2f;
        float stepDepth = 0.7f;
        int count = Mathf.RoundToInt(top / stepHeight) - 1;
        Quaternion id = Quaternion.identity;

        for (int i = 1; i <= count; i++)
        {
            float stepTop = top - i * stepHeight;
            float z = dir * (half + (i - 0.5f) * stepDepth);
            Prim(PrimitiveType.Cube, "Step", bridge, new Vector3(0f, stepTop * 0.5f, z), new Vector3(width, stepTop, stepDepth), wood, id, false);
        }

        float rampStartY = top - 0.1f;
        float rampRun = (count + 0.5f) * stepDepth;
        float angle = Mathf.Atan2(rampStartY, rampRun) * Mathf.Rad2Deg;
        float rampLength = Mathf.Sqrt(rampStartY * rampStartY + rampRun * rampRun);
        Quaternion rot = Quaternion.Euler(dir * angle, 0f, 0f);
        Vector3 mid = new Vector3(0f, rampStartY * 0.5f, dir * (half + rampRun * 0.5f));
        mid -= rot * Vector3.up * 0.1f;

        GameObject ramp = new GameObject("StairRamp");
        ramp.transform.SetParent(bridge, false);
        ramp.transform.localPosition = mid;
        ramp.transform.localRotation = rot;
        ramp.AddComponent<BoxCollider>().size = new Vector3(width, 0.2f, rampLength);
    }

    static void BuildHills()
    {
        Transform group = Group("Hills", root);
        float[] signs = { -1f, 1f };
        foreach (float sx in signs)
        {
            foreach (float sz in signs)
            {
                Vector3 center = new Vector3(sx * 24f, 0f, sz * 24f);
                float bottom = 5f;
                float topHalf = 3.2f;
                float height = 2.2f;

                Vector3[] b = new Vector3[4];
                Vector3[] u = new Vector3[4];
                float[] cx = { -1f, 1f, 1f, -1f };
                float[] cz = { -1f, -1f, 1f, 1f };
                for (int i = 0; i < 4; i++)
                {
                    b[i] = center + new Vector3(cx[i] * bottom, 0f, cz[i] * bottom);
                    u[i] = center + new Vector3(cx[i] * topHalf, height, cz[i] * topHalf);
                }

                List<Vector3> v = new List<Vector3>();
                List<int> sandTris = new List<int>();
                List<int> grassTris = new List<int>();
                for (int i = 0; i < 4; i++)
                {
                    int n = (i + 1) % 4;
                    Vector3 faceMid = (b[i] + b[n]) * 0.5f - center;
                    Quad(v, sandTris, b[i], b[n], u[n], u[i], faceMid.normalized + Vector3.up * 0.3f);
                }
                Quad(v, grassTris, u[0], u[1], u[2], u[3], Vector3.up);

                Mesh m = new Mesh();
                m.SetVertices(v);
                m.subMeshCount = 2;
                m.SetTriangles(sandTris, 0);
                m.SetTriangles(grassTris, 1);
                string name = "Map2_Hill_" + (sx > 0 ? "E" : "W") + (sz > 0 ? "N" : "S");
                MeshObject(name, m, new[] { sand, grass }, group);

                Transform bushes = Group("Bushes_" + name, group);
                Quaternion id = Quaternion.identity;
                Vector3 baseTop = center + Vector3.up * height;
                Prim(PrimitiveType.Sphere, "Bush", bushes, baseTop + new Vector3(sx * 0.6f, 0.9f, sz * 0.4f), Vector3.one * 2.4f, bush, id, false);
                Prim(PrimitiveType.Sphere, "Bush", bushes, baseTop + new Vector3(-sx * 0.8f, 0.7f, sz * 0.9f), Vector3.one * 1.8f, bush, id, false);
                Prim(PrimitiveType.Sphere, "Bush", bushes, baseTop + new Vector3(sx * 1.2f, 0.6f, -sz * 0.9f), Vector3.one * 1.6f, bush, id, false);
                Prim(PrimitiveType.Sphere, "Bush", bushes, baseTop + new Vector3(-sx * 0.2f, 0.5f, -sz * 1.2f), Vector3.one * 1.3f, bush, id, false);
            }
        }
    }

    static void BuildLogsAndStones()
    {
        Transform group = Group("Props", root);
        float y = -Depth + 0.75f;
        Vector3 logScale = new Vector3(1.5f, 4.5f, 1.5f);
        Quaternion alongX = Quaternion.Euler(0f, 0f, 90f);
        Quaternion alongZ = Quaternion.Euler(90f, 0f, 0f);
        Prim(PrimitiveType.Cylinder, "Log_N", group, new Vector3(0f, y, 11f), logScale, darkWood, alongX);
        Prim(PrimitiveType.Cylinder, "Log_S", group, new Vector3(0f, y, -11f), logScale, darkWood, alongX);
        Prim(PrimitiveType.Cylinder, "Log_E", group, new Vector3(11f, y, 0f), logScale, darkWood, alongZ);
        Prim(PrimitiveType.Cylinder, "Log_W", group, new Vector3(-11f, y, 0f), logScale, darkWood, alongZ);

        Vector3[] floorStones =
        {
            new Vector3(3f, -Depth + 0.06f, 8f), new Vector3(-6f, -Depth + 0.06f, 13f),
            new Vector3(-3f, -Depth + 0.06f, -8f), new Vector3(6f, -Depth + 0.06f, -13f),
            new Vector3(8f, -Depth + 0.06f, -3f), new Vector3(13f, -Depth + 0.06f, 6f),
            new Vector3(-8f, -Depth + 0.06f, 3f), new Vector3(-13f, -Depth + 0.06f, -6f)
        };
        foreach (Vector3 p in floorStones)
        {
            Prim(PrimitiveType.Cylinder, "Stone", group, p, new Vector3(1.4f, 0.06f, 1.1f), stone, Quaternion.identity, false);
        }

        Vector3[] edgeCenters =
        {
            new Vector3(0f, 0f, 27.5f), new Vector3(0f, 0f, -27.5f),
            new Vector3(27.5f, 0f, 0f), new Vector3(-27.5f, 0f, 0f)
        };
        foreach (Vector3 c in edgeCenters)
        {
            Prim(PrimitiveType.Cylinder, "Stone", group, c + new Vector3(-1.4f, 0.06f, 0f), new Vector3(1.6f, 0.06f, 1.3f), stone, Quaternion.identity, false);
            Prim(PrimitiveType.Cylinder, "Stone", group, c + new Vector3(0.4f, 0.06f, 1.1f), new Vector3(1.3f, 0.06f, 1.1f), stone, Quaternion.identity, false);
            Prim(PrimitiveType.Cylinder, "Stone", group, c + new Vector3(1.6f, 0.06f, -0.7f), new Vector3(1.1f, 0.06f, 0.9f), stone, Quaternion.identity, false);
        }
    }

    static void BuildFence()
    {
        Transform group = Group("Fence", root);
        float edge = Half - 0.7f;
        Quaternion id = Quaternion.identity;

        for (float p = -Half + 1.5f; p <= Half - 1.4f; p += 3f)
        {
            Prim(PrimitiveType.Cube, "Post", group, new Vector3(p, 0.7f, edge), new Vector3(0.25f, 1.4f, 0.25f), darkWood, id, false);
            Prim(PrimitiveType.Cube, "Post", group, new Vector3(p, 0.7f, -edge), new Vector3(0.25f, 1.4f, 0.25f), darkWood, id, false);
            Prim(PrimitiveType.Cube, "Post", group, new Vector3(edge, 0.7f, p), new Vector3(0.25f, 1.4f, 0.25f), darkWood, id, false);
            Prim(PrimitiveType.Cube, "Post", group, new Vector3(-edge, 0.7f, p), new Vector3(0.25f, 1.4f, 0.25f), darkWood, id, false);
        }

        float len = edge * 2f;
        foreach (float y in new[] { 0.55f, 1.1f })
        {
            Prim(PrimitiveType.Cube, "Rail", group, new Vector3(0f, y, edge), new Vector3(len, 0.12f, 0.1f), wood, id, false);
            Prim(PrimitiveType.Cube, "Rail", group, new Vector3(0f, y, -edge), new Vector3(len, 0.12f, 0.1f), wood, id, false);
            Prim(PrimitiveType.Cube, "Rail", group, new Vector3(edge, y, 0f), new Vector3(0.1f, 0.12f, len), wood, id, false);
            Prim(PrimitiveType.Cube, "Rail", group, new Vector3(-edge, y, 0f), new Vector3(0.1f, 0.12f, len), wood, id, false);
        }

        Transform walls = Group("InvisibleWalls", group);
        AddWall(walls, new Vector3(0f, 3f, Half - 0.3f), new Vector3(Half * 2f, 6f, 0.6f));
        AddWall(walls, new Vector3(0f, 3f, -Half + 0.3f), new Vector3(Half * 2f, 6f, 0.6f));
        AddWall(walls, new Vector3(Half - 0.3f, 3f, 0f), new Vector3(0.6f, 6f, Half * 2f));
        AddWall(walls, new Vector3(-Half + 0.3f, 3f, 0f), new Vector3(0.6f, 6f, Half * 2f));
    }

    static void AddWall(Transform parent, Vector3 pos, Vector3 size)
    {
        GameObject go = new GameObject("Wall");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.AddComponent<BoxCollider>().size = size;
    }
}
