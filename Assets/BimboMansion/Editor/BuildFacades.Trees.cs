// BIMBOLAND 2049 — vegetación neón (pedido 2026-11-09: "árboles low poly de neón"; palmeras synthwave como en la pantalla de Blackrose).
// Menú: Bimbo Mansion > Rebuild Neon Trees. Idempotente: regenera "NeonTrees_v1". Correr DESPUÉS de Rebuild Exterior (usa el terreno).
//  · Árboles de conos facetados (6 lados, sombreado plano) en cian/rosa/violeta, lejos de la pista, la casa y el mar.
//  · Palmeras alrededor del jardín: tronco oscuro con anillos LED y hojas de neón; trunks con CapsuleCollider.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    [MenuItem("Bimbo Mansion/Rebuild Neon Trees")]
    public static void MenuTrees() { Debug.Log(BuildTrees()); }

    // triángulo con normal plana (look low poly)
    static void FlatTri(MB mb, Vector3 a, Vector3 b, Vector3 c)
    {
        var n = Vector3.Cross(b - a, c - a).normalized;
        int i = mb.Add(a, n, Vector2.zero), j = mb.Add(b, n, Vector2.right), k = mb.Add(c, n, Vector2.up);
        mb.t.AddRange(new[] { i, j, k });
    }

    static void FlatCone(MB mb, Vector3 b, float r, float h, int sides, float rot)
    {
        var tip = b + Vector3.up * h;
        for (int s = 0; s < sides; s++)
        {
            float a0 = rot + s * Mathf.PI * 2 / sides, a1 = rot + (s + 1) * Mathf.PI * 2 / sides;
            var p0 = b + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * r; var p1 = b + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * r;
            FlatTri(mb, p0, tip, p1); FlatTri(mb, p1, b, p0);
        }
    }

    static void FlatPrism(MB mb, Vector3 b0, Vector3 b1, float r0, float r1, int sides)
    {
        var ax = (b1 - b0).normalized; var u = Vector3.Cross(ax, Vector3.forward); if (u.sqrMagnitude < 0.01f) u = Vector3.Cross(ax, Vector3.right); u.Normalize(); var v = Vector3.Cross(ax, u);
        for (int s = 0; s < sides; s++)
        {
            float a0 = s * Mathf.PI * 2 / sides, a1 = (s + 1) * Mathf.PI * 2 / sides;
            Vector3 d0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0), d1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);
            FlatTri(mb, b0 + d0 * r0, b1 + d0 * r1, b1 + d1 * r1); FlatTri(mb, b0 + d0 * r0, b1 + d1 * r1, b0 + d1 * r0);
        }
    }

    static Material NeonMat(string name, Color c, float glow)
    {
        var m = BuildExterior.LoadOrCreate("Assets/BimboMansion/Materials/Theme2049/" + name + ".mat", "Standard");
        m.color = c * 0.35f; m.SetFloat("_Glossiness", 0.7f); m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * glow); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        m.enableInstancing = true; return m;
    }

    static GameObject EmitOne(Transform parent, string name, MB mb, Material m)
    {
        if (mb.v.Count == 0) return null;
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(mb.v); mesh.SetNormals(mb.n); mesh.SetUVs(0, mb.uv); mesh.SetTriangles(mb.t, 0); mesh.RecalculateBounds();
        string p = MeshDir + "/" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(p) != null) AssetDatabase.DeleteAsset(p);
        AssetDatabase.CreateAsset(mesh, p);
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.receiveGI = ReceiveGI.LightProbes;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        return go;
    }

    public static string BuildTrees()
    {
        Physics.SyncTransforms();
        var old = GameObject.Find("NeonTrees_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("NeonTrees_v1");
        var terr = Terrain.activeTerrain; var td = terr.terrainData; var tp = terr.transform.position;
        var cols = new[] { new Color(0.25f, 0.95f, 1f), new Color(1f, 0.18f, 0.65f), new Color(0.6f, 0.3f, 1f) };
        var crowns = new[] { NeonMat("Tree_Cyan", cols[0], 1.1f), NeonMat("Tree_Pink", cols[1], 1.1f), NeonMat("Tree_Violet", cols[2], 1.2f) };
        var trunk = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_BlackLacquer.mat");
        var crownMB = new[] { new MB(), new MB(), new MB() }; var trunkMB = new MB();
        var rng = new System.Random(2049);
        float R01() => (float)rng.NextDouble();

        bool Blocked(Vector3 p, float rad)
        {
            foreach (var c in Physics.OverlapSphere(p + Vector3.up * 1.5f, rad)) if (!(c is TerrainCollider)) return true;
            return false;
        }
        // árboles
        int nt = 0;
        for (float x = tp.x + 6; x < tp.x + td.size.x - 6; x += 9f)
            for (float z = tp.z + 6; z < tp.z + td.size.z - 6; z += 9f)
            {
                if (R01() > 0.55f) continue;
                var p = new Vector3(x + (R01() - 0.5f) * 7, 0, z + (R01() - 0.5f) * 7);
                p.y = terr.SampleHeight(p) + tp.y;
                if (p.y < 1.0f) continue;                                              // playa / mar
                if (Mathf.Abs(p.x) < 40 && p.z > -18 && p.z < 58) continue;           // casa y jardín
                if (BuildCiudad.InCorridor(p, 4f)) continue;                          // avenida de la ciudad v2 (ampliación + maglev)
                var nrm = td.GetInterpolatedNormal((p.x - tp.x) / td.size.x, (p.z - tp.z) / td.size.z);
                if (nrm.y < 0.8f) continue;                                            // laderas empinadas
                if (Blocked(p, 7f)) continue;                                          // pista, muros, edificios
                float s = 0.8f + R01() * 0.9f, rot = R01() * 6.28f; int ci = rng.Next(3);
                FlatPrism(trunkMB, p + Vector3.down * 0.3f, p + Vector3.up * 1.4f * s, 0.2f * s, 0.14f * s, 5);
                FlatCone(crownMB[ci], p + Vector3.up * 1.1f * s, 1.7f * s, 2.4f * s, 6, rot);
                FlatCone(crownMB[ci], p + Vector3.up * 2.4f * s, 1.25f * s, 2.0f * s, 6, rot + 0.5f);
                FlatCone(crownMB[ci], p + Vector3.up * 3.5f * s, 0.8f * s, 1.6f * s, 6, rot + 1f);
                nt++;
            }
        var tr = new GameObject("Arboles"); tr.transform.SetParent(root.transform);
        for (int i = 0; i < 3; i++) EmitOne(tr.transform, "Tree_Crowns_" + i, crownMB[i], crowns[i]);
        EmitOne(tr.transform, "Tree_Trunks", trunkMB, trunk);

        // palmeras alrededor del jardín (borde del lote y costa)
        var frondMB = new[] { new MB(), new MB() }; var palmTrunk = new MB(); var ringMB = new MB();
        var pr = new GameObject("Palmeras"); pr.transform.SetParent(root.transform);
        var spots = new List<Vector3>();
        for (float z = -10f; z <= 52f; z += 6.5f) { spots.Add(new Vector3(-36f, 0, z)); spots.Add(new Vector3(36f, 0, z)); }
        for (float x = -30f; x <= 30f; x += 7.5f) spots.Add(new Vector3(x, 0, -12.5f));
        int np = 0;
        foreach (var s0 in spots)
        {
            var p = s0 + new Vector3((R01() - 0.5f) * 2f, 0, (R01() - 0.5f) * 2f);
            if (!Physics.Raycast(p + Vector3.up * 30, Vector3.down, out var hit, 60f)) continue;
            p.y = hit.point.y; if (p.y < -1f) continue;
            if (Physics.CheckCapsule(p + Vector3.up * 1.2f, p + Vector3.up * 6f, 1.2f)) continue;   // no dentro de edificios
            float H = 6f + R01() * 2.5f; var bend = new Vector3(R01() - 0.5f, 0, R01() - 0.5f).normalized * (0.6f + R01() * 0.8f);
            Vector3 prev = p;
            for (int k = 1; k <= 8; k++)
            {
                float t = k / 8f; var cur = p + Vector3.up * H * t + bend * t * t;
                FlatPrism(palmTrunk, prev, cur, Mathf.Lerp(0.26f, 0.15f, t - 0.125f), Mathf.Lerp(0.26f, 0.15f, t), 6);
                if (k % 2 == 0) FlatPrism(ringMB, cur - Vector3.up * 0.05f, cur + Vector3.up * 0.05f, Mathf.Lerp(0.26f, 0.15f, t) + 0.03f, Mathf.Lerp(0.26f, 0.15f, t) + 0.03f, 6);
                prev = cur;
            }
            int fc = rng.Next(2);
            for (int f = 0; f < 9; f++)
            {
                float az = f * Mathf.PI * 2 / 9 + R01() * 0.3f; var dir = new Vector3(Mathf.Cos(az), 0, Mathf.Sin(az)); var side = Vector3.Cross(Vector3.up, dir);
                Vector3 a = prev; float L = 2.6f + R01() * 0.8f;
                for (int k = 0; k < 6; k++)
                {
                    float t0 = k / 6f, t1 = (k + 1) / 6f;
                    Vector3 c0 = prev + dir * L * t0 + Vector3.up * (0.6f * t0 - 1.9f * t0 * t0);
                    Vector3 c1 = prev + dir * L * t1 + Vector3.up * (0.6f * t1 - 1.9f * t1 * t1);
                    float w0 = 0.45f * Mathf.Sin(Mathf.PI * Mathf.Max(0.12f, t0)), w1 = 0.45f * Mathf.Sin(Mathf.PI * Mathf.Min(0.95f, t1));
                    var q0 = c0 - side * w0; var q1 = c0 + side * w0; var q2 = c1 - side * w1; var q3 = c1 + side * w1;
                    FlatTri(frondMB[fc], q0, q2, q1); FlatTri(frondMB[fc], q1, q2, q3);   // cara de arriba
                    FlatTri(frondMB[fc], q0, q1, q2); FlatTri(frondMB[fc], q1, q3, q2);   // cara de abajo
                }
            }
            var col = new GameObject("PalmCol"); col.transform.SetParent(pr.transform); col.transform.position = p + Vector3.up * H * 0.5f;
            var cc = col.AddComponent<CapsuleCollider>(); cc.radius = 0.25f; cc.height = H; col.isStatic = true;
            np++;
        }
        EmitOne(pr.transform, "Palm_Fronds_Pink", frondMB[0], crowns[1]);
        EmitOne(pr.transform, "Palm_Fronds_Cyan", frondMB[1], crowns[0]);
        EmitOne(pr.transform, "Palm_Trunks", palmTrunk, trunk);
        EmitOne(pr.transform, "Palm_Rings", ringMB, NeonMat("Palm_Ring", cols[1], 3f));

        var scene = root.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"[Trees] {nt} árboles low poly de neón · {np} palmeras synthwave";
    }
}
