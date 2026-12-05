// BIMBOLAND 2049 — (pedido 2026-11-10) tribuna con público sobre la recta principal. Raíz idempotente: Grandstand_v1.
// El público son figuras voxel combinadas en 5 mallas (una por color) que saltan desfasadas con BMBob: casi gratis.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static class BuildGrandstand
{
    const string MatDir = "Assets/BimboMansion/Materials/Theme2049";
    const string MeshDir = "Assets/BimboMansion/Meshes";

    [MenuItem("Bimbo Mansion/Rebuild Grandstand + Crowd")]
    public static void Menu() { Debug.Log(Build()); }

    static Material M(string name, Color c, Color? emit = null, float smooth = 0.4f)
    {
        string p = MatDir + "/Grada_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, p); }
        m.color = c; m.SetFloat("_Glossiness", smooth); m.SetFloat("_Metallic", 0.1f);
        if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
        EditorUtility.SetDirty(m); return m;
    }

    static GameObject Box(Transform parent, string name, Vector3 lp, Vector3 scale, Material m, bool collider = false)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = lp; g.transform.localScale = scale;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
    }

    public static string Build()
    {
        var log = new System.Text.StringBuilder("[Grandstand] ");
        BuildFacades.EnsureProgram("BMBob");
        var old = GameObject.Find("Grandstand_v1"); if (old != null) Object.DestroyImmediate(old);
        var grid = GameObject.Find("Grid_0"); var track = Object.FindObjectOfType<BMTrack>();
        if (grid == null || track == null) return "[Grandstand] falta Grid_0 o la pista";
        // recta principal: dirección y ancho en la grilla
        int gi = track.Nearest(grid.transform.position, -1); Vector3 dir = track.dirs[gi]; Vector3 side = Vector3.Cross(Vector3.up, dir); float halfW = track.widths[gi] * 0.5f;
        float len = 56f, depth = 7.5f; int rows = 6;
        // se prueba a cada lado de la recta, a varias distancias, hasta encontrar un lugar libre
        Vector3 basePos = Vector3.zero; float sgn = 0f; bool found = false;
        foreach (float s in new[] { 1f, -1f })
        {
            foreach (float off in new[] { 5f, 9f, 14f })
            {
                Vector3 c = track.pts[gi] + dir * 22f + side * s * (halfW + off + depth * 0.5f);
                if (!Physics.Raycast(c + Vector3.up * 30f, Vector3.down, out var h, 60f, ~0, QueryTriggerInteraction.Ignore)) continue;
                Vector3 p = new Vector3(c.x, h.point.y, c.z);
                var rot = Quaternion.LookRotation(-side * s, Vector3.up);
                if (Physics.CheckBox(p + Vector3.up * 3.2f, new Vector3(len * 0.5f, 2.6f, depth * 0.5f), rot, ~0, QueryTriggerInteraction.Ignore)) { log.Append($"ocupado lado {s} +{off} · "); continue; }
                basePos = p; sgn = s; found = true; break;
            }
            if (found) break;
        }
        if (!found) return log + "SIN LUGAR LIBRE";
        var root = new GameObject("Grandstand_v1"); root.transform.position = basePos; root.transform.rotation = Quaternion.LookRotation(-side * sgn, Vector3.up);   // +Z local = hacia la pista
        var concrete = M("Hormigon", new Color(0.06f, 0.05f, 0.09f)); var roofM = M("Techo", new Color(0.03f, 0.03f, 0.05f), null, 0.8f);
        var nPink = M("NeonRosa", Color.black, new Color(3.0f, 0.35f, 1.7f)); var nCyan = M("NeonCian", Color.black, new Color(0.3f, 2.3f, 3.0f));
        float stepD = depth / rows, stepH = 0.5f;
        for (int r = 0; r < rows; r++)
        {
            float z = depth * 0.5f - stepD * (r + 0.5f);
            Box(root.transform, "Grada_" + r, new Vector3(0, stepH * (r + 1) * 0.5f, z), new Vector3(len, stepH * (r + 1), stepD), concrete, true);
            Box(root.transform, "Grada_Led_" + r, new Vector3(0, stepH * (r + 1) + 0.01f, z + stepD * 0.5f - 0.03f), new Vector3(len, 0.02f, 0.04f), r % 2 == 0 ? nPink : nCyan);
        }
        float top = stepH * rows;
        Box(root.transform, "Fondo", new Vector3(0, top + 2.2f, -depth * 0.5f - 0.15f), new Vector3(len, 4.4f, 0.3f), concrete, true);
        Box(root.transform, "Techo", new Vector3(0, top + 4.5f, 0.6f), new Vector3(len + 1f, 0.2f, depth + 2.4f), roofM);
        Box(root.transform, "Techo_Neon", new Vector3(0, top + 4.38f, depth * 0.5f + 1.75f), new Vector3(len + 1f, 0.08f, 0.08f), nPink);
        for (int i = 0; i <= 4; i++) Box(root.transform, "Columna_" + i, new Vector3(-len * 0.5f + i * len / 4f, (top + 4.4f) * 0.5f, -depth * 0.5f + 0.2f), new Vector3(0.3f, top + 4.4f, 0.3f), roofM);
        Box(root.transform, "Baranda", new Vector3(0, 0.55f, depth * 0.5f + 0.1f), new Vector3(len, 1.1f, 0.08f), concrete, true);
        Box(root.transform, "Baranda_Neon", new Vector3(0, 1.12f, depth * 0.5f + 0.1f), new Vector3(len, 0.04f, 0.1f), nCyan);
        // cartel
        var sg = new GameObject("Cartel"); sg.transform.SetParent(root.transform, false); sg.transform.localPosition = new Vector3(0, top + 5.5f, depth * 0.5f + 1.7f); sg.transform.localEulerAngles = new Vector3(0, 180, 0);
        Box(sg.transform, "Placa", new Vector3(0, 0, 0.06f), new Vector3(24f, 1.6f, 0.08f), roofM);
        var tg = new GameObject("Texto"); tg.transform.SetParent(sg.transform, false); tg.transform.localPosition = new Vector3(0, 0, -0.01f);
        var t = tg.AddComponent<TextMeshPro>(); t.text = "<color=#FF3FB0>BLACKROSE</color> GRAND PRIX <color=#3FE8FF>♠</color>"; var fm = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/TMP_Cartel_Neon.mat"); if (fm != null) t.fontSharedMaterial = fm;
        t.fontStyle = FontStyles.Bold | FontStyles.Italic; t.alignment = TextAlignmentOptions.Center; t.enableWordWrapping = false; t.enableAutoSizing = true; t.fontSizeMin = 1; t.fontSizeMax = 60; t.rectTransform.sizeDelta = new Vector2(23f, 1.3f);
        t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // público voxel: 5 colores, cada uno una sola malla combinada
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/BimboMansion", "Meshes");
        Color[] cols = { new Color(1f, 0.25f, 0.65f), new Color(0.25f, 0.85f, 1f), new Color(0.6f, 0.3f, 1f), new Color(1f, 0.8f, 0.25f), new Color(0.9f, 0.9f, 1f) };
        Color[] skins = { new Color(0.95f, 0.75f, 0.62f), new Color(0.75f, 0.52f, 0.38f), new Color(0.45f, 0.3f, 0.22f) };
        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx"); var rnd = new System.Random(77);
        var groups = new List<Transform>(); int people = 0;
        var lists = new List<CombineInstance>[cols.Length]; var cl = new List<Color>[cols.Length];
        for (int g = 0; g < cols.Length; g++) { lists[g] = new List<CombineInstance>(); cl[g] = new List<Color>(); }
        for (int r = 0; r < rows; r++)
        {
            float z = depth * 0.5f - stepD * (r + 0.55f), y = stepH * (r + 1);
            for (float x = -len * 0.5f + 0.6f; x < len * 0.5f - 0.5f; x += 0.78f)
            {
                if (rnd.NextDouble() < 0.14) continue;
                int g = rnd.Next(cols.Length); float hgt = 0.85f + (float)rnd.NextDouble() * 0.25f; float jx = ((float)rnd.NextDouble() - 0.5f) * 0.2f;
                bool armsUp = rnd.NextDouble() < 0.35; Color sk = skins[rnd.Next(skins.Length)];
                void Add(Vector3 p, Vector3 s, Color c) { lists[g].Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(p, Quaternion.identity, s) }); cl[g].Add(c); }
                Add(new Vector3(x + jx, y + hgt * 0.5f, z), new Vector3(0.42f, hgt, 0.26f), cols[g]);
                Add(new Vector3(x + jx, y + hgt + 0.17f, z), new Vector3(0.3f, 0.3f, 0.3f), sk);
                if (armsUp) { Add(new Vector3(x + jx - 0.27f, y + hgt + 0.2f, z), new Vector3(0.1f, 0.6f, 0.1f), cols[g]); Add(new Vector3(x + jx + 0.27f, y + hgt + 0.2f, z), new Vector3(0.1f, 0.6f, 0.1f), cols[g]); }
                people++;
            }
        }
        var crowdMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Grada_Publico.mat");
        if (crowdMat == null) { crowdMat = new Material(Shader.Find("BimboMansion/CrowdVC") ?? Shader.Find("Standard")); AssetDatabase.CreateAsset(crowdMat, MatDir + "/Grada_Publico.mat"); }
        crowdMat.shader = Shader.Find("BimboMansion/CrowdVC") ?? Shader.Find("Standard"); EditorUtility.SetDirty(crowdMat);
        for (int g = 0; g < cols.Length; g++)
        {
            var mesh = new Mesh { name = "Publico_" + g, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.CombineMeshes(lists[g].ToArray(), true, true);
            var vc = new Color[mesh.vertexCount]; for (int i = 0; i < vc.Length; i++) vc[i] = cl[g][i / cube.vertexCount]; mesh.colors = vc; mesh.RecalculateBounds();
            string mp = MeshDir + "/Publico_" + g + ".asset"; AssetDatabase.DeleteAsset(mp); AssetDatabase.CreateAsset(mesh, mp);
            var go = new GameObject("Publico_" + g); go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = crowdMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            groups.Add(go.transform);
        }
        var bob = UdonSharpUndo.AddComponent<BMBob>(root); bob.items = groups.ToArray(); bob.amplitude = 0.13f; bob.speed = 5.5f; bob.sway = 0f; UdonSharpEditorUtility.CopyProxyToUdon(bob);
        // sonido: bucle de tribuna + ovaciones, bocinas y gritos (BMCrowd)
        var amb = GameObject.Find("Ambience_v1"); if (amb != null) Object.DestroyImmediate(amb);
        BuildFacades.EnsureProgram("BMCrowd");
        AudioSource Src(string name, bool loopIt, float vol)
        {
            var g = new GameObject(name); g.transform.SetParent(root.transform, false); g.transform.localPosition = new Vector3(0, 4f, 0);
            var a2 = g.AddComponent<AudioSource>(); a2.loop = loopIt; a2.playOnAwake = loopIt; a2.spatialBlend = 1f; a2.volume = vol; a2.dopplerLevel = 0f;
            a2.rolloffMode = AudioRolloffMode.Linear; a2.minDistance = 20f; a2.maxDistance = 190f;
            var v2 = g.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>(); v2.Gain = 0f; v2.Near = 20f; v2.Far = 190f; v2.EnableSpatialization = false; v2.UseAudioSourceVolumeCurve = true;
            return a2;
        }
        AudioClip Clip(string n) { return AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BimboMansion/Audio/Ambience/" + n + ".wav"); }
        var loopS = Src("Sonido_Bucle", true, 0.3f); loopS.clip = Clip("crowd_loop");
        var cr = UdonSharpUndo.AddComponent<BMCrowd>(new GameObject("Publico_Control")); cr.transform.SetParent(root.transform, false);
        cr.race = Object.FindObjectOfType<BMRace>(); cr.bob = bob; cr.loop = loopS; cr.cheerSrc = Src("Sonido_Ovacion", false, 1f); cr.shotSrc = Src("Sonido_Bocinas", false, 1f);
        cr.cheer = Clip("cheer"); cr.horn = null;   // sin bocinas (2026-11-12, no le gustan)
        cr.whoop = Clip("whoop"); UdonSharpEditorUtility.CopyProxyToUdon(cr);
        log.Append($"sonido: ovación={(cr.cheer != null)} bocina={(cr.horn != null)} grito={(cr.whoop != null)} · ");
        log.Append($"tribuna de {len:F0} m en {basePos.ToString("F0")} (lado {sgn}) · {people} personas en {cols.Length} mallas");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        return log.ToString();
    }
}
