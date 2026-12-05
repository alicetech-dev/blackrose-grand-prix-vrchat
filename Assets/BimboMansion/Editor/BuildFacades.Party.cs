// PANTALLAS ENCENDIDAS + PLATOS LED DE FIESTA (pedido 2026-11-09 tras probar en VR).
// Menú: Bimbo Mansion > Rebuild Screens + Party Lights. Idempotente: regenera "Party_v1" y Materials/Party.
//  · Pantallas: cada pantalla del graybox (cine, gooncave, hacker, operaciones) recibe un quad en ambas caras con el
//    shader BimboMansion/TVScreen (cine = viaje synthwave, gooncave = espiral, hacker/operaciones = HUD). No se tocan
//    las pantallas originales (quedan como marco).
//  · Platos LED: carcasa negra redonda, lente de color, haz cónico aditivo (la "proyección triangular") y charco de luz
//    en el piso. Colores sincronizados por hora de servidor con BMDiscoLights (cambio cada 3 min con barrido y destello).
using System.Collections.Generic;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    const string PartyMat = "Assets/BimboMansion/Materials/Party";

    // programa UdonSharp (.asset) para un script de Scripts/, si falta
    public static void EnsureProgram(string n)
    {
        string ap = "Assets/BimboMansion/Scripts/" + n + ".asset";
        if (AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(ap) != null) return;
        var pa = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
        pa.sourceCsScript = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/BimboMansion/Scripts/" + n + ".cs");
        AssetDatabase.CreateAsset(pa, ap); AssetDatabase.SaveAssets();
        UdonSharpProgramAsset.CompileAllCsPrograms(true);
    }

    [MenuItem("Bimbo Mansion/Rebuild Screens + Party Lights")]
    public static void MenuParty() { Debug.Log(BuildParty()); }

    public static string BuildParty()
    {
        BuildExterior.EnsureDir(PartyMat); BuildExterior.EnsureDir(PBDir);
        var old = GameObject.Find("Party_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Party_v1");
        var log = new System.Text.StringBuilder("[Party] ");

        // ================= pantallas
        var scr = new GameObject("Pantallas"); scr.transform.SetParent(root.transform);
        var tvM = new Dictionary<string, Material>();
        Material TV(int mode, int seed, float aspect)
        {
            string k = mode + "_" + seed + "_" + aspect.ToString("0.00");
            if (tvM.TryGetValue(k, out var m)) return m;
            m = BuildExterior.LoadOrCreate(PartyMat + "/TV_m" + mode + "_s" + seed + "_a" + Mathf.RoundToInt(aspect * 100) + ".mat", "BimboMansion/TVScreen");
            m.SetFloat("_Mode", mode); m.SetFloat("_Seed", seed * 1.37f); m.SetFloat("_Aspect", aspect); m.enableInstancing = true;
            EditorUtility.SetDirty(m); tvM[k] = m; return m;
        }
        int ns = 0;
        foreach (var r in Object.FindObjectsOfType<MeshRenderer>())
        {
            string n = r.gameObject.name, par = r.transform.parent != null ? r.transform.parent.name : "";
            int mode = -1;
            if (n == "Screen" && par == "HomeCinema") mode = 0;
            else if (n.StartsWith("RingScreen_")) mode = 2;
            else if (n.StartsWith("Mon_") && par == "HackerRoom") mode = 1;
            else if (n.StartsWith("OpsScreen_")) mode = 1;
            if (mode < 0) continue;
            // eje delgado del panel (en mundo) y las otras dos medidas
            var t = r.transform; Vector3 s = t.lossyScale;
            Vector3[] ax = { t.right, t.up, t.forward }; float[] sz = { Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z) };
            int thin = 0; for (int i = 1; i < 3; i++) if (sz[i] < sz[thin]) thin = i;
            int a1 = (thin + 1) % 3, a2 = (thin + 2) % 3;
            // ancho = el eje más horizontal; alto = el otro
            int wA = Mathf.Abs(ax[a1].y) < Mathf.Abs(ax[a2].y) ? a1 : a2, hA = wA == a1 ? a2 : a1;
            float w = sz[wA] * 0.94f, h = sz[hA] * 0.92f; float aspect = w / Mathf.Max(0.01f, h);
            var mat = TV(mode, ns % 4, Mathf.Round(aspect * 4f) / 4f);
            foreach (int side in new[] { -1, 1 })
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "TV_" + n + (side < 0 ? "_A" : "_B");
                Object.DestroyImmediate(q.GetComponent<Collider>()); q.transform.SetParent(scr.transform);
                Vector3 nrm = ax[thin] * side;
                q.transform.position = r.bounds.center + nrm * (sz[thin] * 0.5f + 0.006f);
                Vector3 upv = ax[hA].y < 0 ? -ax[hA] : ax[hA];
                q.transform.rotation = Quaternion.LookRotation(-nrm, upv);   // la cara del quad mira hacia -forward: hacia afuera
                q.transform.localScale = new Vector3(w, h, 1);
                var qr = q.GetComponent<MeshRenderer>(); qr.sharedMaterial = mat; qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                qr.receiveShadows = false; qr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            }
            ns++;
        }
        log.Append($"{ns} pantallas encendidas · ");

        // ================= platos LED
        var lights = new GameObject("Platos_LED"); lights.transform.SetParent(root.transform);
        var black = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_BlackLacquer.mat"); var chrome = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Chrome.mat");
        var beams = new List<Material>(); var pools = new List<Material>(); var lenses = new List<Material>();
        Physics.SyncTransforms();
        int nl = 0;
        void Plate(Vector3 pos, Vector3 aim, string zone)
        {
            aim.Normalize();
            var g = new GameObject("Plato_" + nl + "_" + zone); g.transform.SetParent(lights.transform);
            g.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(aim, Mathf.Abs(aim.y) > 0.95f ? Vector3.forward : Vector3.up));
            var mBeam = BuildExterior.LoadOrCreate(PartyMat + "/Beam_" + nl + ".mat", "BimboMansion/LightBeam"); mBeam.SetFloat("_Kind", 0); mBeam.SetFloat("_Intensity", zone == "Baile" ? 0.45f : 0.7f);
            var mPool = BuildExterior.LoadOrCreate(PartyMat + "/Pool_" + nl + ".mat", "BimboMansion/LightBeam"); mPool.SetFloat("_Kind", 1); mPool.SetFloat("_Intensity", zone == "Baile" ? 0.18f : 0.4f);   // en la pista de baile se superponen 6 charcos sobre un piso claro: con bloom quemaba a blanco
            var mLens = BuildExterior.LoadOrCreate(PartyMat + "/Lens_" + nl + ".mat", "Standard"); mLens.color = Color.black; mLens.EnableKeyword("_EMISSION");
            mLens.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            var c0 = Color.HSVToRGB((nl * 0.17f) % 1f, 0.8f, 1f); mBeam.SetColor("_Color", c0); mPool.SetColor("_Color", c0); mLens.SetColor("_EmissionColor", c0 * 3f);
            foreach (var m in new[] { mBeam, mPool, mLens }) EditorUtility.SetDirty(m);
            beams.Add(mBeam); pools.Add(mPool); lenses.Add(mLens);
            // carcasa (plato) y lente; el eje local +z apunta hacia donde ilumina
            var body = Prim(g.transform, PrimitiveType.Cylinder, "Carcasa", new Vector3(0, 0, -0.06f), new Vector3(0.55f, 0.07f, 0.55f), black, Quaternion.Euler(90, 0, 0));
            Prim(g.transform, PrimitiveType.Cylinder, "Aro", new Vector3(0, 0, -0.1f), new Vector3(0.6f, 0.02f, 0.6f), chrome, Quaternion.Euler(90, 0, 0));
            Prim(g.transform, PrimitiveType.Cylinder, "Lente", new Vector3(0, 0, 0.012f), new Vector3(0.44f, 0.01f, 0.44f), mLens, Quaternion.Euler(90, 0, 0));
            // largo del haz hasta lo que tenga adelante
            float len = 9f; Vector3 hitP = pos + aim * len; Vector3 hitN = Vector3.up;
            if (Physics.Raycast(pos + aim * 0.15f, aim, out var hit, 30f, ~0, QueryTriggerInteraction.Ignore)) { len = hit.distance + 0.15f; hitP = hit.point; hitN = hit.normal; }
            const float half = 13f; float r0 = 0.2f, r1 = r0 + Mathf.Tan(half * Mathf.Deg2Rad) * len;
            var mb = new MB(); const int segs = 20;
            for (int i = 0; i <= segs; i++)
            {
                float a = i / (float)segs * Mathf.PI * 2; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                mb.Add(d * r0 + Vector3.forward * 0.02f, d, new Vector2(i / (float)segs, 0)); mb.Add(d * r1 + Vector3.forward * len, d, new Vector2(i / (float)segs, 1));
            }
            for (int i = 0; i < segs; i++) { int b = i * 2; mb.t.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 }); }
            var bg = EmitPB(g.transform, "Haz_" + nl, mb, mBeam, false);
            var br = bg.GetComponent<MeshRenderer>(); br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; br.receiveShadows = false; br.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            // charco: elipse sobre lo que toca el haz
            var pq = GameObject.CreatePrimitive(PrimitiveType.Quad); pq.name = "Charco"; Object.DestroyImmediate(pq.GetComponent<Collider>());
            pq.transform.SetParent(g.transform); pq.transform.position = hitP + hitN * 0.02f;
            pq.transform.rotation = Quaternion.LookRotation(-hitN, Vector3.Cross(hitN, aim).sqrMagnitude > 1e-4f ? Vector3.ProjectOnPlane(aim, hitN).normalized : Vector3.forward);
            float stretch = 1f / Mathf.Max(0.35f, Mathf.Abs(Vector3.Dot(aim, hitN)));
            pq.transform.localScale = new Vector3(r1 * 2.2f, r1 * 2.2f * stretch, 1);
            var pr = pq.GetComponent<MeshRenderer>(); pr.sharedMaterial = mPool; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false; pr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            nl++;
        }
        // hall de doble altura: cuatro platos en el cielorraso cruzando los haces sobre la rosa
        foreach (var p in new[] { new Vector3(-4.5f, 6.45f, 31.5f), new Vector3(4.5f, 6.45f, 31.5f), new Vector3(-4.5f, 6.45f, 38.5f), new Vector3(4.5f, 6.45f, 38.5f) })
            Plate(p, new Vector3(-p.x * 0.35f, -1f, (35f - p.z) * 0.35f), "Hall");
        // pista de baile del jardín: truss con seis platos
        {
            var tg = new GameObject("Truss_Baile"); tg.transform.SetParent(lights.transform);
            float zc = 21.5f, H = 5.2f;
            foreach (float px in new[] { -7f, 7f }) Cube(tg.transform, "Poste", new Vector3(px, H / 2, zc), new Vector3(0.25f, H, 0.25f), chrome, true);
            Cube(tg.transform, "Viga", new Vector3(0, H, zc), new Vector3(14.3f, 0.3f, 0.3f), black, false);
            Cube(tg.transform, "Viga_Neon", new Vector3(0, H - 0.17f, zc - 0.16f), new Vector3(14.3f, 0.04f, 0.03f), AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Neon_Pink.mat"), false);
            float[] xs = { -5.5f, -3.3f, -1.1f, 1.1f, 3.3f, 5.5f };
            for (int i = 0; i < xs.Length; i++) Plate(new Vector3(xs[i], H - 0.35f, zc), new Vector3(-xs[i] * 0.25f + (i % 2 == 0 ? 0.6f : -0.6f), -1f, i % 2 == 0 ? 0.35f : -0.35f), "Baile");
        }
        // sala de juegos
        Plate(new Vector3(-42f, 2.85f, 32f), new Vector3(0.3f, -1f, 0.4f), "Juegos"); Plate(new Vector3(-37f, 2.85f, 36f), new Vector3(-0.3f, -1f, -0.3f), "Juegos");
        // playa: postes junto a las cabañas, apuntando a la arena frente al mar
        foreach (var bx in new[] { 27f, 43f, 13f, -17f })
        {
            var bp = new Vector3(bx, -7f, -21.5f);
            if (Physics.Raycast(new Vector3(bx, 5f, -21.5f), Vector3.down, out var gh, 30f)) bp.y = gh.point.y;
            var pg = new GameObject("Poste_Playa"); pg.transform.SetParent(lights.transform);
            Cube(pg.transform, "Poste", bp + Vector3.up * 2.4f, new Vector3(0.18f, 4.8f, 0.18f), chrome, true);
            Plate(bp + new Vector3(0, 4.7f, -0.3f), new Vector3(0.25f, -0.8f, -1f), "Playa");
        }

        EnsureProgram("BMDiscoLights");
        var disco = UdonSharpUndo.AddComponent<BMDiscoLights>(lights);
        disco.beams = beams.ToArray(); disco.pools = pools.ToArray(); disco.lenses = lenses.ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(disco);
        log.Append($"{nl} platos LED (cambio de color cada {disco.period:0} s con barrido) · ");

        foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            bool fx = mr.sharedMaterial != null && (mr.sharedMaterial.shader.name.Contains("LightBeam") || mr.sharedMaterial.shader.name.Contains("TVScreen") || mr.sharedMaterial.name.StartsWith("Lens_"));
            GameObjectUtility.SetStaticEditorFlags(mr.gameObject, fx ? 0 : (StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic));
        }
        var scene = root.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }
}
