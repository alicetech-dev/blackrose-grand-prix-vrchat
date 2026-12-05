// BIMBOLAND 2049 — vestido neón base de toda la casa. Menú: Bimbo Mansion > Rebuild Neon Dress (2049). Idempotente: regenera "Neon_v1".
//  1) Pisos al aire libre (sin techo arriba) -> M_SynthGrid (cuadrícula synthwave); los cubiertos siguen en mármol negro.
//  2) Zócalo de neón magenta y cornisa cian en cada cara interior de las paredes M_PearlWall (como en las salas de DJ de referencia).
//  3) Una luz de ambiente por sala (índigo arriba, cian en el subnivel). Mixed: se hornean con el bake.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    [MenuItem("Bimbo Mansion/Rebuild Neon Dress (2049)")]
    public static void MenuNeon() { Debug.Log(BuildNeon()); }

    static bool Covered(Vector3 p, float max = 12f) => Physics.Raycast(p + Vector3.up * 0.3f, Vector3.up, max);

    public static string BuildNeon()
    {
        Physics.SyncTransforms();
        var log = new System.Text.StringBuilder("[Neon] ");
        var floorMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_MarbleFloor.mat");
        var synth = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_SynthGrid.mat");
        var wallMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_PearlWall.mat");
        var pink = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Neon_Pink.mat");
        var cyan = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Neon_Cyan.mat");

        // 1) exterior synthwave
        int ext = 0, inn = 0;
        foreach (var r in Object.FindObjectsOfType<MeshRenderer>())
        {
            var sm = r.sharedMaterials; bool ch = false;
            for (int k = 0; k < sm.Length; k++)
            {
                if (sm[k] != floorMat && sm[k] != synth) continue;
                var b = r.bounds; var top = new Vector3(b.center.x, b.max.y, b.center.z);
                bool outside = !Covered(top);
                var want = outside ? synth : floorMat;
                if (sm[k] != want) { sm[k] = want; ch = true; }
                if (outside) ext++; else inn++;
            }
            if (ch) r.sharedMaterials = sm;
        }
        log.Append($"pisos: {ext} al aire libre en synthwave, {inn} cubiertos en mármol negro · ");

        var old = GameObject.Find("Neon_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Neon_v1");

        // 2) zócalos y cornisas
        var P = new Parts(); var C = new Parts(); int strips = 0;
        foreach (var r in Object.FindObjectsOfType<MeshRenderer>())
        {
            if (r.sharedMaterial != wallMat || r.transform.IsChildOf(root.transform)) continue;
            var b = r.bounds; if (b.size.y < 2f) continue;
            int ax = b.size.x < b.size.z ? 0 : 2; float thin = b.size[ax], len = b.size[2 - ax];
            if (thin > 0.6f || len < 0.8f) continue;
            var along = ax == 0 ? Vector3.forward : Vector3.right;
            foreach (int s in new[] { 1, -1 })
            {
                var nrm = (ax == 0 ? Vector3.right : Vector3.forward) * s;
                var face = b.center + nrm * (thin / 2);
                var seen = new List<float>();
                for (float h = b.min.y + 1.2f; h < b.max.y; h += 3.0f)
                {
                    var probe = new Vector3(face.x, h, face.z) + nrm * 0.3f;
                    if (!Physics.Raycast(probe, Vector3.down, out var hf, 1.6f)) continue;
                    float fy = hf.point.y; if (fy < b.min.y - 0.3f || seen.Exists(v => Mathf.Abs(v - fy) < 0.5f)) continue;
                    seen.Add(fy);
                    var c0 = new Vector3(face.x, fy + 0.06f, face.z) + nrm * 0.012f;
                    Box(P.neon, c0, along, Vector3.up, nrm, new Vector3(len / 2 - 0.05f, 0.018f, 0.012f)); strips++;
                    if (Physics.Raycast(new Vector3(face.x, fy + 1.5f, face.z) + nrm * 0.3f, Vector3.up, out var hc, 5f) && hc.point.y <= b.max.y + 0.4f)
                    {
                        var c1 = new Vector3(face.x, hc.point.y - 0.05f, face.z) + nrm * 0.012f;
                        Box(C.neon, c1, along, Vector3.up, nrm, new Vector3(len / 2 - 0.05f, 0.012f, 0.012f)); strips++;
                    }
                }
            }
        }
        foreach (var (name, parts, mat) in new[] { ("Zocalos_Magenta", P, pink), ("Cornisas_Cian", C, cyan) })
        {
            var go = new GameObject(name); go.transform.SetParent(root.transform);
            Emit(go, name, parts, null, null, null, mat);
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>()) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        log.Append($"{strips} tiras de neón en zócalos y cornisas · ");

        // 3) luz de ambiente por sala
        int nl = 0; var probes = GameObject.Find("Interior_Probes");
        var lroot = new GameObject("Luces_Ambiente"); lroot.transform.SetParent(root.transform);
        if (probes != null)
            foreach (Transform t in probes.transform)
            {
                var rp = t.GetComponent<ReflectionProbe>(); if (rp == null) continue;
                bool sub = t.position.y < -1.5f;
                var go = new GameObject("L_" + t.name.Substring(3)); go.transform.SetParent(lroot.transform);
                go.transform.position = t.position + rp.center + Vector3.up * (rp.size.y * 0.3f);
                var l = go.AddComponent<Light>(); l.type = LightType.Point; l.lightmapBakeType = LightmapBakeType.Mixed;
                l.color = sub ? new Color(0.18f, 0.66f, 1f) : new Color(0.36f, 0.28f, 1f);
                l.intensity = 3.2f; l.range = Mathf.Max(rp.size.x, rp.size.z) * 1.0f; l.shadows = LightShadows.None;
                nl++;
            }
        log.Append($"{nl} luces de ambiente (índigo arriba, cian en el subnivel) · ");

        var scene = root.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }
}
