// BIMBOLAND 2049 — ETAPA A: luz horneada. Menú: Bimbo Mansion > Bake Lighting (2049). Idempotente.
// Correr SIEMPRE AL FINAL del orden de rebuild (los builders regeneran mallas sin UV2 y sin flags de GI).
//  1) LightingSettings propio (Progressive GPU, 10 texels/m base, compresión, no direccional para ahorrar bundle).
//  2) Static flags + escala de lightmap por categoría: interior 1.0 (10 t/m), exterior/pista 0.3 (3 t/m), terreno 0.12.
//     Props chicos, zapatos, árboles, faroles, neones y vidrio -> Light Probes (los neones emiten igual: ContributeGI).
//  3) UV2 para las mallas .asset que reciben lightmap y no las tienen.
//  4) "Lighting_2049": Light Probe Group por sala (desde Interior_Probes) + a lo largo de la pista (centerline.txt) +
//     explanada; reflection probes extra en la pista y la explanada.
//  5) Luces de sala/túnel/focos -> Baked (sin costo en runtime). La luna queda Mixed (Subtractive) para sombras de avatares/autos.
//  6) Lightmapping.BakeAsync (también hornea las reflection probes). Log en ~/MansionBimbo/bake_log.txt.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BuildLighting
{
    const string SettingsPath = "Assets/BimboMansion/Lighting/BM_Lighting2049.lighting";
    const string CenterlinePath = "Assets/BimboMansion/Track/centerline.txt";
    static readonly string LogPath = System.Environment.GetEnvironmentVariable("HOME") + "/MansionBimbo/bake_log.txt";
    static System.DateTime bakeStart;

    [MenuItem("Bimbo Mansion/Bake Lighting (2049)")]
    public static void Menu() { Debug.Log(Prepare(true)); }

    [MenuItem("Bimbo Mansion/Prepare Lighting (sin hornear)")]
    public static void MenuPrepare() { Debug.Log(Prepare(false)); }

    public static string Prepare(bool bake)
    {
        var log = new System.Text.StringBuilder("[Lighting] ");
        log.Append(Settings());
        log.Append(Flags());
        log.Append(Probes());
        log.Append(Lights());
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        if (bake)
        {
            bakeStart = System.DateTime.Now;
            Lightmapping.bakeCompleted -= OnBakeDone; Lightmapping.bakeCompleted += OnBakeDone;
            bool ok = Lightmapping.BakeAsync();
            log.Append(ok ? "HORNEADO INICIADO (async)" : "ERROR: BakeAsync no arrancó");
        }
        File.WriteAllText(LogPath, System.DateTime.Now + "\n" + log + "\n");
        return log.ToString();
    }

    static void OnBakeDone()
    {
        Lightmapping.bakeCompleted -= OnBakeDone;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        long bytes = 0; int n = 0;
        var dir = Path.Combine(Path.GetDirectoryName(scene.path), scene.name);
        if (Directory.Exists(dir)) foreach (var f in Directory.GetFiles(dir)) if (!f.EndsWith(".meta")) { bytes += new FileInfo(f).Length; n++; }
        var msg = $"[Lighting] HORNEADO TERMINADO en {(System.DateTime.Now - bakeStart).TotalMinutes:0.0} min · {LightmapSettings.lightmaps.Length} lightmaps · {n} archivos, {bytes / 1048576f:0.0} MB en {dir}";
        File.AppendAllText(LogPath, System.DateTime.Now + "\n" + msg + "\n");
        Debug.Log(msg);
    }

    // ---------------- 1) LightingSettings ----------------
    static string Settings()
    {
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath);
        if (ls == null) { ls = new LightingSettings { name = "BM_Lighting2049" }; AssetDatabase.CreateAsset(ls, SettingsPath); }
        ls.bakedGI = true; ls.realtimeGI = false;
        ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        ls.mixedBakeMode = MixedLightingMode.Subtractive;
        ls.lightmapResolution = 10f; ls.lightmapPadding = 4; ls.lightmapMaxSize = 1024;   // 2048 no entra en la RTX 4050 de 6 GB (2,6 GB por atlas -> cae a CPU)
        ls.lightmapCompression = LightmapCompression.NormalQuality;
        ls.directionalityMode = LightmapsMode.NonDirectional;
        ls.ao = true; ls.aoMaxDistance = 1.2f; ls.aoExponentDirect = 0f; ls.aoExponentIndirect = 1f;
        ls.directSampleCount = 32; ls.indirectSampleCount = 256; ls.environmentSampleCount = 128; ls.maxBounces = 2;
        ls.filteringMode = LightingSettings.FilterMode.Auto;
        ls.prioritizeView = false; ls.finalGather = false;
        ls.albedoBoost = 1.2f; ls.indirectScale = 1.15f;
        EditorUtility.SetDirty(ls);
        Lightmapping.lightingSettings = ls;
        RenderSettings.defaultReflectionResolution = 128;
        return "LightingSettings GPU 10 t/m 1024 comprimido · ";
    }

    // ---------------- 2) flags + escala ----------------
    const StaticEditorFlags LM = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
    const StaticEditorFlags PR = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;

    // raíces: escala de lightmap (0 = siempre probes)
    static readonly Dictionary<string, float> RootScale = new Dictionary<string, float>
    {
        { "BimboMansion_Graybox", 1f }, { "Roof_v1", 0.6f }, { "Facades_v1", 0.6f },
        { "Track_BimboGrandPrix_v2", 0.6f }, { "Exterior_v2", 0.2f }, { "BlackRose_v1", 1f },
        { "Race_v1", 0.6f }, { "Shoes_v1", 0f }, { "NeonTrees_v1", 0f }, { "TrackLights_v1", 0f }, { "Neon_v1", 0f },
    };

    static readonly HashSet<string> OutdoorGround = new HashSet<string> { "Lot", "Lot_N", "Beach", "CliffFace", "Paddock", "TerraceDeck", "Garage", "Pasarela_Floor" };

    static string Flags()
    {
        int lm = 0, pr = 0, uv = 0, skip = 0; float area = 0;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        {
            if (!RootScale.TryGetValue(root.name, out float rs)) continue;
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) { skip++; continue; }
                var mesh = mf.sharedMesh; var b = mr.bounds;
                bool transparent = false, emissiveOnly = true;
                foreach (var m in mr.sharedMaterials)
                {
                    if (m == null) continue;
                    if (m.renderQueue >= 2500) transparent = true;
                    if (!(m.name.StartsWith("Neon") || m.name.Contains("Curb") || m.name.Contains("LED"))) emissiveOnly = false;
                }
                float maxExt = Mathf.Max(b.size.x, b.size.y, b.size.z);
                bool small = maxExt < 0.6f;
                // exterior por debajo de la casa (subnivel/túnel) sigue la escala de interior
                float scale = rs;
                if (root.name == "Track_BimboGrandPrix_v2" && (mr.name.Contains("Tunel") || mr.name.Contains("Tunnel") || b.max.y < -1f)) scale = 0.6f;
                if (mr.GetComponentInParent<Terrain>() != null) scale = 0.12f;
                // el mar (9 km², shader animado) se llevaba 36 de 42 Mtexels y el bake moría por memoria: va por probes
                if (mr.name.StartsWith("Ocean")) { GameObjectUtility.SetStaticEditorFlags(mr.gameObject, StaticEditorFlags.BatchingStatic); mr.receiveGI = ReceiveGI.LightProbes; pr++; continue; }
                // suelos exteriores grandes del graybox: escala de exterior
                if (OutdoorGround.Contains(mr.name)) scale = 0.25f;
                // presupuesto: interiores a 0.8 (8 t/m)
                if (scale == 1f) scale = 0.8f;

                if (transparent)
                {   // vidrio / barreras de energía: ni bloquean ni reciben lightmap
                    GameObjectUtility.SetStaticEditorFlags(mr.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                    mr.receiveGI = ReceiveGI.LightProbes; pr++; continue;
                }
                if (scale <= 0f || small || emissiveOnly)
                {
                    GameObjectUtility.SetStaticEditorFlags(mr.gameObject, PR);
                    mr.receiveGI = ReceiveGI.LightProbes; pr++; continue;
                }
                GameObjectUtility.SetStaticEditorFlags(mr.gameObject, LM);
                mr.receiveGI = ReceiveGI.Lightmaps;
                var so = new SerializedObject(mr);
                so.FindProperty("m_ScaleInLightmap").floatValue = scale;
                so.ApplyModifiedPropertiesWithoutUndo();
                if (mesh.uv2 == null || mesh.uv2.Length == 0)
                {
                    var p = AssetDatabase.GetAssetPath(mesh);
                    if (p.EndsWith(".asset"))
                    {
                        Unwrapping.GenerateSecondaryUVSet(mesh, new UnwrapParam { angleError = 0.08f, areaError = 0.15f, hardAngle = 70f, packMargin = 0.004f });
                        EditorUtility.SetDirty(mesh); uv++;
                    }
                    else if (string.IsNullOrEmpty(p)) { mr.receiveGI = ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(mr.gameObject, PR); pr++; continue; }
                }
                lm++; area += (b.size.x * b.size.z + b.size.y * (b.size.x + b.size.z)) * scale * scale;
            }
        }
        // terreno
        var t = Terrain.activeTerrain;
        if (t != null)
        {
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, LM);
            var so = new SerializedObject(t); var sp = so.FindProperty("m_ScaleInLightmap");
            if (sp != null) { sp.floatValue = 0.12f; so.ApplyModifiedPropertiesWithoutUndo(); }
            else
            {   // 2022: la escala del terreno vive en el GameObject (renderer interno)
                var sog = new SerializedObject(t.gameObject); sog.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        return $"{lm} con lightmap · {pr} por probes · {uv} UV2 generadas · {skip} sin malla · ~{area * 100f / 1e6f:0.0} Mtexels (bbox, cota alta) · ";
    }

    // ---------------- 4) probes ----------------
    static string Probes()
    {
        var old = GameObject.Find("Lighting_2049"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Lighting_2049");
        int nGroups = 0, nPts = 0, nRP = 0;

        // 4a) un grupo por sala, a partir de las reflection probes del interior (que ya tienen el volumen de cada sala)
        var ip = GameObject.Find("Interior_Probes");
        if (ip != null)
            foreach (Transform tr in ip.transform)
            {
                var rp = tr.GetComponent<ReflectionProbe>(); if (rp == null) continue;
                var c = tr.position + rp.center; var s = rp.size - new Vector3(1.2f, 0.4f, 1.2f);
                var pts = new List<Vector3>();
                int nx = Mathf.Max(2, Mathf.CeilToInt(s.x / 3.5f) + 1), nz = Mathf.Max(2, Mathf.CeilToInt(s.z / 3.5f) + 1);
                float[] hs = s.y > 5f ? new[] { 0.4f, 1.6f, s.y * 0.5f, s.y - 0.4f } : new[] { 0.4f, 1.6f, s.y - 0.3f };
                float y0 = c.y - rp.size.y * 0.5f;
                for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) foreach (var h in hs)
                    pts.Add(new Vector3(c.x - s.x * 0.5f + s.x * i / (nx - 1), y0 + h, c.z - s.z * 0.5f + s.z * k / (nz - 1)));
                nPts += AddGroup(root, "LP_" + tr.name.Substring(3), pts); nGroups++;
            }

        // 4b) a lo largo de la pista: cada 8 m, 3 carriles x 2 alturas (los autos se iluminan con esto)
        if (File.Exists(CenterlinePath))
        {
            var pts = new List<Vector3>(); var rps = new List<Vector3>();
            var lines = File.ReadAllLines(CenterlinePath);
            for (int i = 0; i < lines.Length; i += 8)
            {
                var f = lines[i].Split(' '); if (f.Length < 6) continue;
                float x = P(f[0]), y = P(f[1]), z = P(f[2]), tx = P(f[3]), tz = P(f[4]), w = P(f[5]);
                var c = new Vector3(x, y, z); var side = new Vector3(tz, 0, -tx);
                foreach (float o in new[] { -0.5f, 0f, 0.5f })
                {
                    var b = c + side * (w * 0.5f - 0.8f) * o * 2f;
                    pts.Add(b + Vector3.up * 0.4f); pts.Add(b + Vector3.up * 2.6f);
                }
                if (i % 64 == 0) rps.Add(c);
            }
            nPts += AddGroup(root, "LP_Pista", pts); nGroups++;
            foreach (var c in rps) { AddRP(root, "RP_Pista_" + nRP, c + Vector3.up * 1.5f, new Vector3(70, 24, 70), false, 128); nRP++; }
        }

        // 4c) explanada / entrada sur y azotea: grilla gruesa
        {
            var pts = new List<Vector3>();
            for (float x = -40; x <= 40; x += 8) for (float z = 0; z <= 30; z += 8) { pts.Add(new Vector3(x, 0.5f, z)); pts.Add(new Vector3(x, 3f, z)); }
            nPts += AddGroup(root, "LP_Explanada", pts); nGroups++;
            AddRP(root, "RP_Explanada", new Vector3(0, 1.8f, 15), new Vector3(90, 30, 40), false, 128); nRP++;
        }
        return $"{nGroups} grupos de light probes ({nPts} puntos) · {nRP} reflection probes nuevas (+21 interiores) · ";
    }

    static float P(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    static int AddGroup(GameObject root, string name, List<Vector3> world)
    {
        var go = new GameObject(name); go.transform.SetParent(root.transform);
        var g = go.AddComponent<LightProbeGroup>(); g.probePositions = world.ToArray();
        return world.Count;
    }

    static void AddRP(GameObject root, string name, Vector3 pos, Vector3 size, bool box, int res)
    {
        var go = new GameObject(name); go.transform.SetParent(root.transform); go.transform.position = pos;
        var rp = go.AddComponent<ReflectionProbe>();
        rp.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked; rp.boxProjection = box; rp.size = size;
        rp.resolution = res; rp.hdr = true; rp.importance = 1; rp.blendDistance = 4f;
    }

    // ---------------- 5) luces ----------------
    static string Lights()
    {
        int b = 0;
        foreach (var l in Object.FindObjectsOfType<Light>(true))
        {
            if (l.type == LightType.Directional) { l.lightmapBakeType = LightmapBakeType.Mixed; l.shadows = LightShadows.Soft; continue; }
            if (l.lightmapBakeType != LightmapBakeType.Baked) { l.lightmapBakeType = LightmapBakeType.Baked; b++; }
            if (l.type == LightType.Spot || l.type == LightType.Point) l.shadowRadius = Mathf.Max(l.shadowRadius, 0.15f);
        }
        return $"{b} luces pasadas a Baked (luna Mixed/Subtractive) · ";
    }
}
