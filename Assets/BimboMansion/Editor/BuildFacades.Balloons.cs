// GLOBOS GIGANTES SOBRE EL MAR + PASEO EN GLOBO (pedido 2026-11-09 tras probar en VR).
// Menú: Bimbo Mansion > Rebuild Balloons. Idempotente: regenera "Balloons_v1". Correr DESPUÉS de Pool + Beach (usa la arena).
//  · 10 globos de látex del tamaño de un globo aerostático (~14 m), con nudo y cuerdita colgando, a distintas alturas
//    sobre el mar, con vaivén suave (BMBob).
//  · Atracción: globo con canasta y 4 asientos en la playa (este de las cabañas). Panel MOTHER AI: "tocá para despegar".
//    Recorrido tipo montaña rusa precalculado (más rápido cuanto más bajo): rasante sobre las olas, subida, picada,
//    marina, recta de meta, el circuito, la mansión, la costanera y vuelta a aterrizar donde despegó (BMBalloonRide).
using System.Collections.Generic;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    [MenuItem("Bimbo Mansion/Rebuild Balloons")]
    public static void MenuBalloons() { Debug.Log(BuildBalloons()); }

    // perfil de globo de látex (radio, altura) desde la punta de arriba hasta el nudo; R = radio máximo
    static Mesh BalloonMesh(string name, float R)
    {
        const int rings = 22, segs = 28;
        var prof = new List<Vector2>();
        for (int i = 0; i <= rings; i++)
        {
            float t = i / (float)rings, th = t * Mathf.PI;
            float r = R * Mathf.Sin(th) * (1f - 0.32f * t * t);                 // más angosto abajo: forma de gota
            float y = R * 1.18f * Mathf.Cos(th) - (t > 0.8f ? (t - 0.8f) * R * 0.5f : 0f);
            prof.Add(new Vector2(Mathf.Max(r, t > 0.97f ? R * 0.05f : 0f), y));
        }
        prof.Add(new Vector2(R * 0.09f, prof[prof.Count - 1].y - R * 0.06f));     // nudo
        prof.Add(new Vector2(R * 0.02f, prof[prof.Count - 1].y - R * 0.08f));
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int i = 0; i < prof.Count; i++)
            for (int s = 0; s <= segs; s++)
            {
                float a = s / (float)segs * Mathf.PI * 2;
                v.Add(new Vector3(Mathf.Cos(a) * prof[i].x, prof[i].y, Mathf.Sin(a) * prof[i].x)); uv.Add(new Vector2(s / (float)segs, i / (float)prof.Count));
            }
        int W = segs + 1;
        for (int i = 0; i < prof.Count - 1; i++)
            for (int s = 0; s < segs; s++)
            {
                int a = i * W + s, b = a + 1, c = a + W, d = c + 1;
                tri.AddRange(new[] { a, b, c, b, d, c });
            }
        var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        // las normales deben mirar hacia afuera
        if (Vector3.Dot(m.normals[W * 5], v[W * 5]) < 0) { for (int q = 0; q < tri.Count; q += 3) { int tmp = tri[q + 1]; tri[q + 1] = tri[q + 2]; tri[q + 2] = tmp; } m.SetTriangles(tri, 0); m.RecalculateNormals(); }
        string p = PBDir + "/" + name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p) != null) AssetDatabase.DeleteAsset(p);
        AssetDatabase.CreateAsset(m, p); return m;
    }

    static float BalloonBottom(float R) => -(R * 1.18f + R * 0.1f + R * 0.14f);

    static GameObject Balloon(Transform parent, string name, Vector3 knotPos, float R, Material latex, Material stringM, float stringLen, Mesh mesh)
    {
        var g = new GameObject(name); g.transform.SetParent(parent); g.transform.position = knotPos;
        var b = new GameObject("Latex"); b.transform.SetParent(g.transform, false); b.transform.localPosition = new Vector3(0, -BalloonBottom(R), 0);
        b.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = b.AddComponent<MeshRenderer>(); mr.sharedMaterial = latex;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (stringLen > 0f)
        {
            // cuerdita con una curva suave (no recta): prismas finos
            var mb = new MB(); Vector3 prev = Vector3.zero;
            for (int k = 1; k <= 12; k++)
            {
                float t = k / 12f; var cur = new Vector3(Mathf.Sin(t * 5f) * 0.8f * t, -stringLen * t, Mathf.Cos(t * 3.3f) * 0.6f * t - 0.6f * t);
                FlatPrism(mb, prev, cur, 0.035f, 0.035f, 4); prev = cur;
            }
            EmitPB(g.transform, name + "_Cuerda", mb, stringM, false);
        }
        return g;
    }

    public static string BuildBalloons()
    {
        EnsureProgram("BMBalloonRide"); EnsureProgram("BMSeat"); EnsureProgram("BMParade");
        var old = GameObject.Find("Balloons_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Balloons_v1");
        var log = new System.Text.StringBuilder("[Balloons] ");
        System.Func<string, Material> I = n => AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + n + ".mat");
        var black = I("M_BlackLacquer"); var chrome = I("M_Chrome"); var pink = I("Neon_Pink"); var cyan = I("Neon_Cyan");
        var cols = new[] { ("Rosa", new Color(1f, 0.2f, 0.65f)), ("Cian", new Color(0.2f, 0.9f, 1f)), ("Violeta", new Color(0.55f, 0.2f, 1f)), ("Oro", new Color(1f, 0.78f, 0.25f)), ("Negro", new Color(0.03f, 0.02f, 0.05f)), ("Fucsia", new Color(1f, 0.05f, 0.45f)) };
        var latex = new List<Material>();
        foreach (var c in cols) latex.Add(Glossy("Globo_" + c.Item1, c.Item2, 0.96f, 0.05f, c.Item1 == "Negro" ? new Color(0.25f, 0.02f, 0.18f) : c.Item2 * 0.22f));
        var stringM = Glossy("Globo_Cuerda", new Color(1f, 0.9f, 0.95f), 0.5f, 0f, new Color(0.35f, 0.25f, 0.32f));
        const float R = 6f; var mesh = BalloonMesh("Globo_Latex", R);

        // ---------------- desfile de globos aerostáticos con formas sobre el mar (reemplaza a los globos de látex sueltos)
        log.Append(BuildParade(root.transform, stringM, black, chrome, pink, cyan)).Append(" · ");

        // ---------------- atracción: globo con canasta en la playa
        Physics.SyncTransforms();
        var launchXZ = new Vector2(68f, -27f);
        float gy = SandY(launchXZ.x, launchXZ.y);
        if (Physics.Raycast(new Vector3(launchXZ.x, 20f, launchXZ.y), Vector3.down, out var gh, 60f)) gy = gh.point.y;
        var basePos = new Vector3(launchXZ.x, gy, launchXZ.y);
        // plataforma fija de embarque
        var pad = new GameObject("Plataforma_Globo"); pad.transform.SetParent(root.transform);
        Prim(pad.transform, PrimitiveType.Cylinder, "Base", basePos + Vector3.up * 0.1f, new Vector3(5f, 0.1f, 5f), black);
        Prim(pad.transform, PrimitiveType.Cylinder, "Aro_LED", basePos + Vector3.up * 0.21f, new Vector3(5.1f, 0.01f, 5.1f), pink);
        var padCol = Cube(pad.transform, "Col", basePos + Vector3.up * 0.1f, new Vector3(4.6f, 0.2f, 4.6f), black, true); padCol.GetComponent<Renderer>().enabled = false;

        var ride = new GameObject("Globo_Paseo"); ride.transform.SetParent(root.transform); ride.transform.position = basePos + Vector3.up * 0.25f;
        var rt = ride.transform;
        // canasta (cilindro de látex negro con aro neón), piso, cuerdas al globo
        float bR = 1.45f, bH = 1.05f;
        var mbB = new MB(); const int bs = 24;
        for (int s = 0; s < bs; s++)
        {
            float a0 = s * Mathf.PI * 2 / bs, a1 = (s + 1) * Mathf.PI * 2 / bs;
            Vector3 p0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * bR, p1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * bR;
            var outn = ((p0 + p1) * 0.5f).normalized;
            QuadF(mbB, p0, p1, p1 + Vector3.up * bH, p0 + Vector3.up * bH, outn, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            QuadF(mbB, p0 * 0.96f, p1 * 0.96f, p1 * 0.96f + Vector3.up * bH, p0 * 0.96f + Vector3.up * bH, -outn, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
        }
        var cg = EmitPB(rt, "Canasta", mbB, latex[4], false); cg.transform.localPosition = Vector3.zero;
        var cc = cg.AddComponent<MeshCollider>(); cc.sharedMesh = cg.GetComponent<MeshFilter>().sharedMesh;
        Prim(rt, PrimitiveType.Cylinder, "Canasta_Piso", new Vector3(0, 0.03f, 0), new Vector3(bR * 2f, 0.03f, bR * 2f), black);
        var floorC = Cube(rt, "Canasta_PisoCol", new Vector3(0, 0.03f, 0), new Vector3(bR * 1.9f, 0.06f, bR * 1.9f), black, true); floorC.GetComponent<Renderer>().enabled = false;
        Prim(rt, PrimitiveType.Cylinder, "Canasta_Aro", new Vector3(0, bH, 0), new Vector3(bR * 2.06f, 0.03f, bR * 2.06f), pink);
        Prim(rt, PrimitiveType.Cylinder, "Canasta_Aro2", new Vector3(0, 0.25f, 0), new Vector3(bR * 2.04f, 0.02f, bR * 2.04f), cyan);
        float knotY = 9.5f;
        var gb = Balloon(rt, "Globo", rt.position + Vector3.up * knotY, R * 1.05f, latex[0], stringM, 0f, mesh);
        gb.transform.localScale = Vector3.one * 1.05f;
        var ropes = new MB();
        for (int k = 0; k < 6; k++)
        {
            float a = k * Mathf.PI / 3; var bp = new Vector3(Mathf.Cos(a) * bR, bH, Mathf.Sin(a) * bR);
            FlatPrism(ropes, bp, new Vector3(Mathf.Cos(a) * R * 0.7f, knotY + 2.2f, Mathf.Sin(a) * R * 0.7f), 0.03f, 0.03f, 4);
        }
        EmitPB(rt, "Cuerdas", ropes, stringM, false);
        // quemador con luz (efecto de globo aerostático, en rosa)
        Prim(rt, PrimitiveType.Cylinder, "Quemador", new Vector3(0, knotY - 1.2f, 0), new Vector3(0.6f, 0.25f, 0.6f), chrome);
        var flame = Prim(rt, PrimitiveType.Sphere, "Llama", new Vector3(0, knotY - 0.8f, 0), new Vector3(0.45f, 0.8f, 0.45f), pink);
        var lg = new GameObject("Luz_Globo"); lg.transform.SetParent(rt, false); lg.transform.localPosition = new Vector3(0, knotY - 0.2f, 0);
        var lt = lg.AddComponent<Light>(); lt.type = LightType.Point; lt.range = 14f; lt.intensity = 2.2f; lt.color = new Color(1f, 0.4f, 0.8f); lt.lightmapBakeType = LightmapBakeType.Realtime; lt.shadows = LightShadows.None; lt.renderMode = LightRenderMode.ForceVertex;

        // 4 asientos mirando hacia afuera
        var seatGo = new List<GameObject>();
        for (int k = 0; k < 4; k++)
        {
            float a = k * Mathf.PI / 2 + Mathf.PI / 4; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var s = new GameObject("Asiento_" + k); s.transform.SetParent(rt, false);
            s.transform.localPosition = dir * 0.75f + Vector3.up * 0.05f; s.transform.localRotation = Quaternion.LookRotation(dir);
            Cube(s.transform, "Banqueta", new Vector3(0, 0.25f, 0), new Vector3(0.5f, 0.5f, 0.5f), latex[0], false);
            var enter = new GameObject("Entrada"); enter.transform.SetParent(s.transform, false); enter.transform.localPosition = new Vector3(0, 0.05f, -0.05f);
            var exitT = new GameObject("Salida"); exitT.transform.SetParent(s.transform, false); exitT.transform.localPosition = new Vector3(0, 0.1f, -0.6f);
            var bc = s.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.5f, 0); bc.size = new Vector3(0.6f, 1f, 0.6f); bc.isTrigger = true;
            var st = s.AddComponent<VRC.SDK3.Components.VRCStation>();
            st.stationEnterPlayerLocation = enter.transform; st.stationExitPlayerLocation = exitT.transform;
            st.PlayerMobility = VRC.SDKBase.VRCStation.Mobility.Immobilize; st.seated = false; st.disableStationExit = false; st.canUseStationFromStation = true;
            var seat = UdonSharpUndo.AddComponent<BMSeat>(s); UdonSharpEditorUtility.CopyProxyToUdon(seat);
            seatGo.Add(s);
        }
        // panel MOTHER AI en el aro de la canasta (mira hacia adentro)
        var panel = new GameObject("Panel_Despegar"); panel.transform.SetParent(rt, false);
        panel.transform.localPosition = new Vector3(0, bH + 0.32f, bR - 0.15f); panel.transform.localRotation = Quaternion.Euler(-15f, 0, 0);
        Cube(panel.transform, "Marco", Vector3.zero, new Vector3(0.9f, 0.5f, 0.04f), pink, false);
        Cube(panel.transform, "Pantalla", new Vector3(0, 0, -0.012f), new Vector3(0.85f, 0.45f, 0.03f), black, false);
        var pbc = panel.AddComponent<BoxCollider>(); pbc.size = new Vector3(0.9f, 0.5f, 0.1f);
        var tg = new GameObject("Texto"); tg.transform.SetParent(panel.transform, false); tg.transform.localPosition = new Vector3(0, 0, -0.03f);   // TMP se lee desde -z: desde adentro de la canasta
        var tm = tg.AddComponent<TMPro.TextMeshPro>(); tm.fontSize = 1.2f; tm.alignment = TMPro.TextAlignmentOptions.Center; tm.color = new Color(0.25f, 0.95f, 1f);
        tm.rectTransform.sizeDelta = new Vector2(0.8f, 0.42f); tm.enableWordWrapping = false; tm.text = "<color=#FF4FB8>PASEO EN GLOBO</color>\nsentate y tocá acá\npara despegar";
        // viento
        var wclip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BimboMansion/Audio/Ambience/viento_loop.wav");
        var wind = rt.gameObject.AddComponent<AudioSource>(); wind.clip = wclip; wind.loop = true; wind.playOnAwake = true; wind.volume = 0f; wind.spatialBlend = 1f; wind.minDistance = 3f; wind.maxDistance = 30f;

        // ---------------- recorrido tipo montaña rusa
        var start = rt.position;
        var ctrl = new[] {
            start, start + new Vector3(0, 6f, -2f), new Vector3(66f, 6f, -40f),
            new Vector3(58f, -4.6f, -72f), new Vector3(70f, -5.4f, -108f),              // rasante sobre las olas
            new Vector3(45f, 26f, -150f),                                               // subida
            new Vector3(5f, -4.2f, -128f), new Vector3(-35f, -5f, -100f),               // picada y otra rasante
            new Vector3(-75f, 18f, -70f),                                               // sobre la marina
            new Vector3(-96f, 28f, -18f), new Vector3(-90f, 30f, 40f),                  // a lo largo de la recta de meta
            new Vector3(-45f, 36f, 78f),                                                // sobre el túnel y la Promenade
            new Vector3(-30f, 40f, 40f), new Vector3(-12f, 30f, 62f), new Vector3(22f, 34f, 56f),   // vuelta alrededor de la mansión
            new Vector3(34f, 42f, 22f), new Vector3(0f, 46f, 30f), new Vector3(-6f, 38f, 0f),       // sobre la cúpula y la piscina
            new Vector3(70f, 34f, 30f), new Vector3(125f, 22f, 10f),                    // hacia la costanera
            new Vector3(175f, 12f, -12f), new Vector3(150f, 2f, -48f),                  // sobre el mar del este, bajando
            new Vector3(105f, -3.5f, -55f), new Vector3(80f, 3f, -40f),                 // última rasante
            start + new Vector3(4f, 7f, -6f), start + new Vector3(0, 2.5f, 0), start };
        var dense = new List<Vector3>();
        for (int k = 0; k < ctrl.Length - 1; k++)
        {
            Vector3 p0 = ctrl[Mathf.Max(0, k - 1)], p1 = ctrl[k], p2 = ctrl[k + 1], p3 = ctrl[Mathf.Min(ctrl.Length - 1, k + 2)];
            int cnt = Mathf.Max(4, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 0.5f));
            for (int j = 0; j < cnt; j++)
            {
                float u = j / (float)cnt, u2 = u * u, u3 = u2 * u;
                dense.Add(0.5f * ((2 * p1) + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u2 + (-p0 + 3 * p1 - 3 * p2 + p3) * u3));
            }
        }
        dense.Add(start);
        // velocidad: energía (más rápido abajo), arranque y aterrizaje suaves
        float hTop = 46f; const float dt = 0.1f; var samples = new List<Vector3> { start };
        float dist = 0; var cum = new List<float> { 0 }; for (int i = 1; i < dense.Count; i++) cum.Add(cum[i - 1] + Vector3.Distance(dense[i], dense[i - 1]));
        float total = cum[cum.Count - 1]; int idx = 0; float tSec = 0;
        while (dist < total - 0.01f && tSec < 400f)
        {
            while (idx < cum.Count - 2 && cum[idx + 1] < dist) idx++;
            float u = (dist - cum[idx]) / Mathf.Max(1e-4f, cum[idx + 1] - cum[idx]);
            var p = Vector3.Lerp(dense[idx], dense[idx + 1], u);
            float v = Mathf.Clamp(0.45f * Mathf.Sqrt(2f * 9.81f * Mathf.Max(0f, hTop - p.y)) + 4f, 5f, 21f);
            v *= Mathf.Clamp01(0.15f + dist / 30f) * Mathf.Clamp01(0.12f + (total - dist) / 35f);
            v = Mathf.Max(v, 1.2f);
            dist += v * dt; tSec += dt;
            idx = Mathf.Min(idx, cum.Count - 2);
            float s2 = Mathf.Min(dist, total); int j2 = idx; while (j2 < cum.Count - 2 && cum[j2 + 1] < s2) j2++;
            float u2 = (s2 - cum[j2]) / Mathf.Max(1e-4f, cum[j2 + 1] - cum[j2]);
            samples.Add(Vector3.Lerp(dense[j2], dense[j2 + 1], u2));
        }
        samples.Add(start);
        // rasantes: la canasta nunca baja de 2,2 m sobre el mar (las olas se sienten, sin hundirse), lejos de la playa
        int nS = samples.Count;
        for (int i = 0; i < nS; i++)
        {
            float edge = Mathf.Min(i, nS - 1 - i);
            if (edge < 90) continue;
            var q = samples[i]; q.y = Mathf.Max(q.y, BuildExterior.SeaTop + 2.2f); samples[i] = q;
        }
        // control de choques: el globo (R*1,05 ≈ 6,3 m, centro 9,5+7 m sobre la canasta) y la canasta contra la escena
        float minClear = 1e9f; Vector3 worst = Vector3.zero; string worstName = "";
        int hits = 0;
        for (int i = 60; i < samples.Count - 60; i += 5)
        {
            var p = samples[i];
            foreach (var c in Physics.OverlapSphere(p + Vector3.up * 1f, 2.2f, ~0, QueryTriggerInteraction.Ignore)) { if (c.transform.IsChildOf(root.transform)) continue; hits++; worst = p; worstName = c.name; }
            foreach (var c in Physics.OverlapSphere(p + Vector3.up * (knotY + 7f), 6.8f, ~0, QueryTriggerInteraction.Ignore)) { if (c.transform.IsChildOf(root.transform)) continue; hits++; worst = p; worstName = c.name; }
            minClear = Mathf.Min(minClear, p.y - BuildExterior.SeaTop);
        }
        var rideC = UdonSharpUndo.AddComponent<BMBalloonRide>(panel);
        rideC.ride = rt; rideC.path = samples.ToArray(); rideC.dt = dt; rideC.label = tm; rideC.wind = wind;
        UdonSharpEditorUtility.CopyProxyToUdon(rideC);
        log.Append($"paseo de {total:0} m en {tSec:0} s ({samples.Count} muestras), canasta mínima {minClear:0.0} m sobre el mar, {(hits == 0 ? "sin choques" : hits + " choques (último: " + worstName + " en " + worst.ToString("F0") + ")")} · ");

        foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true)) GameObjectUtility.SetStaticEditorFlags(mr.gameObject, 0);
        foreach (var mr in pad.GetComponentsInChildren<MeshRenderer>(true)) GameObjectUtility.SetStaticEditorFlags(mr.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic);
        var scene = root.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }
}
