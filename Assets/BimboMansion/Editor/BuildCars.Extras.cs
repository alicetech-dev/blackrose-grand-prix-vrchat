// BIMBOLAND 2049 — extras de la carrera (pedido 2026-11-11):
//  · HUD con mapa del circuito flotando sobre el tablero del auto + mapa grande en los boxes, con la posición de todas las pilotas
//  · botón de rivales IA (para correr sola) en la calle de boxes
//  · señalética de la entrada a boxes (pórtico, carteles de aproximación a 150/100/50 m, textos pintados en el piso)
// Menú: Bimbo Mansion > Rebuild Race Extras. Idempotente: regenera "RaceExtras_v1". También lo llama "Rebuild Cars + Pits".
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

public static partial class BuildCars
{
    [MenuItem("Bimbo Mansion/Rebuild Race Extras (mapa + IA + señales boxes)")]
    public static void MenuExtras()
    {
        EnsureTMP(); EnsurePrograms();
        var race = Object.FindObjectOfType<BMRace>();
        if (race == null) throw new System.Exception("No hay BMRace en la escena: corré primero Rebuild Cars + Pits.");
        Debug.Log("[Extras] " + BuildExtras(race));
        var scene = race.gameObject.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    // ---- geometría 2D del mapa ----
    static void TriFront(List<int> t, List<Vector3> v, int a, int b, int c)
    {   // el frente mira hacia -Z (la piloto está del lado -Z, mirando +Z)
        float cz = (v[b].x - v[a].x) * (v[c].y - v[a].y) - (v[b].y - v[a].y) * (v[c].x - v[a].x);
        if (cz > 0f) t.AddRange(new[] { a, c, b }); else t.AddRange(new[] { a, b, c });
    }

    static Mesh RibbonXY(string name, List<Vector2> pts, float w, bool closed)
    {
        var v = new List<Vector3>(); var t = new List<int>(); var nr = new List<Vector3>(); int n = pts.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 prev = pts[closed ? (i + n - 1) % n : Mathf.Max(i - 1, 0)], next = pts[closed ? (i + 1) % n : Mathf.Min(i + 1, n - 1)];
            Vector2 d = (next - prev).normalized; Vector2 nn = new Vector2(-d.y, d.x);
            v.Add(pts[i] + nn * w * 0.5f); v.Add(pts[i] - nn * w * 0.5f); nr.Add(Vector3.back); nr.Add(Vector3.back);
        }
        int segs = closed ? n : n - 1;
        for (int i = 0; i < segs; i++)
        {
            int a = i * 2, b = ((i + 1) % n) * 2;
            TriFront(t, v, a, a + 1, b); TriFront(t, v, b, a + 1, b + 1);
        }
        var mesh = new Mesh { name = name }; mesh.SetVertices(v); mesh.SetNormals(nr); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
        BuildExterior.EnsureDir(CarDir + "/Meshes");
        string path = CarDir + "/Meshes/" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static GameObject MeshObj(string name, Transform parent, Mesh m, Material mat, Vector3 lpos, Vector3 lscale)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = lpos; g.transform.localScale = lscale;
        g.AddComponent<MeshFilter>().sharedMesh = m;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        return g;
    }

    static GameObject LCube(string name, Transform parent, Vector3 lpos, Vector3 lscale, Material mat)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = lpos; g.transform.localScale = lscale; g.GetComponent<Renderer>().sharedMaterial = mat;
        var r = g.GetComponent<Renderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static TextMeshPro LText(string name, Transform parent, Vector3 lpos, string text, float em, Color col, Vector2 box)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = lpos;
        var t = g.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = em * 10f; t.color = col; t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta = box; t.enableWordWrapping = false; t.richText = true;
        return t;
    }

    // ---- un mapa completo (HUD o grande) ----
    static BMMiniMap MakeMap(Transform parent, string name, Vector3 pos, Quaternion rot, float scale, float cx, float cz, float extX, float extZ, bool hud,
                             BMRace race, Mesh track, Mesh pit, Mesh start, Mesh ring, Material[] dotMats, Material mBack, Material mTrack, Material mPit, Material mFrame, Material mWhite)
    {
        float u = scale / 0.000985f;                       // 1 en el HUD (0.40 m de ancho); ~5,5 en el mapa grande
        float W = extX * scale + 0.04f * u, H = extZ * scale + 0.04f * u;
        var root = new GameObject(name); root.transform.SetParent(parent, false); root.transform.SetPositionAndRotation(pos, rot);
        LCube("Fondo", root.transform, new Vector3(0, 0, 0.006f * u), new Vector3(W + 0.02f * u, H + 0.02f * u, 0.006f * u), mBack);
        float ft = 0.006f * u;
        LCube("Marco_Sup", root.transform, new Vector3(0, H * 0.5f + 0.01f * u, 0.004f * u), new Vector3(W + 0.03f * u, ft, 0.008f * u), mFrame);
        LCube("Marco_Inf", root.transform, new Vector3(0, -H * 0.5f - 0.01f * u, 0.004f * u), new Vector3(W + 0.03f * u, ft, 0.008f * u), mFrame);
        LCube("Marco_Izq", root.transform, new Vector3(-W * 0.5f - 0.01f * u, 0, 0.004f * u), new Vector3(ft, H + 0.03f * u, 0.008f * u), mFrame);
        LCube("Marco_Der", root.transform, new Vector3(W * 0.5f + 0.01f * u, 0, 0.004f * u), new Vector3(ft, H + 0.03f * u, 0.008f * u), mFrame);
        var sc = new Vector3(scale, scale, 1f);
        MeshObj("Trazado", root.transform, track, mTrack, new Vector3(0, 0, -0.001f * u), sc);
        MeshObj("CalleBoxes", root.transform, pit, mPit, new Vector3(0, 0, -0.0015f * u), sc);
        MeshObj("Meta", root.transform, start, mWhite, new Vector3(0, 0, -0.002f * u), sc);
        var pins = new Transform[8]; var labels = new TextMeshPro[8];
        for (int k = 0; k < 8; k++)
        {
            var pin = new GameObject("Pin_" + k); pin.transform.SetParent(root.transform, false);
            var disk = GameObject.CreatePrimitive(PrimitiveType.Sphere); disk.name = "Disco"; disk.transform.SetParent(pin.transform, false);
            disk.transform.localScale = new Vector3(0.026f * u, 0.026f * u, 0.003f * u); disk.transform.localPosition = new Vector3(0, 0, -0.003f * u);
            disk.GetComponent<Renderer>().sharedMaterial = dotMats[k]; disk.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.DestroyImmediate(disk.GetComponent<Collider>());
            labels[k] = LText("Pos", pin.transform, new Vector3(0, 0, -0.0055f * u), "", 0.021f * u, Color.black, new Vector2(0.05f * u, 0.03f * u));
            labels[k].fontStyle = FontStyles.Bold;
            pins[k] = pin.transform; pin.SetActive(false);
        }
        var me = MeshObj("Yo", root.transform, ring, mWhite, new Vector3(0, 0, -0.002f * u), new Vector3(0.022f * u, 0.022f * u, 1f));
        me.SetActive(false);

        var ctl = new GameObject(name + "_Ctl"); ctl.transform.SetParent(parent, false);
        var map = UdonSharpUndo.AddComponent<BMMiniMap>(ctl);
        map.race = race; map.hud = hud; map.root = root.transform; map.dots = pins; map.labels = labels; map.meRing = me.transform;
        map.cx = cx; map.cz = cz; map.scale = scale;
        UdonSharpEditorUtility.CopyProxyToUdon(map);
        return map;
    }

    static GameObject RBox(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 size, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(parent, true);
        g.transform.SetPositionAndRotation(pos, rot); g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    public static string BuildExtras(BMRace race)
    {
        var log = new System.Text.StringBuilder();
        var old = GameObject.Find("RaceExtras_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("RaceExtras_v1");
        Physics.SyncTransforms();

        var pink = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Interior/Neon_Pink.mat");
        var cyan = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Interior/Neon_Cyan.mat");
        var black = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Interior/M_BlackLacquer.mat");
        var mBack = Mat("Map_Fondo", "#04050C", 0f, 0.2f, null);
        var mTrack = Mat("Map_Trazado", "#000000", 0f, 0.4f, new Color(0.25f, 0.95f, 1f) * 2.2f);
        var mPit = Mat("Map_Boxes", "#000000", 0f, 0.4f, new Color(1f, 0.31f, 0.72f) * 2.2f);
        var mWhite = Mat("Map_Blanco", "#000000", 0f, 0.4f, new Color(1f, 1f, 1f) * 3f);
        var dotMats = new Material[8];
        for (int k = 0; k < 8; k++) dotMats[k] = Mat("Neon_" + Dolls[k].name.Replace(" ", ""), "#000000", 0f, 0.5f, Hex(Dolls[k].accent) * 4f);

        // ---- eje de la pista ----
        var P = new List<Vector3>(); var T = new List<Vector3>(); var Wd = new List<float>(); var Sf = new List<char>();
        foreach (var ln in System.IO.File.ReadAllLines("Assets/BimboMansion/Track/centerline.txt"))
        {
            var f = ln.Split(' '); if (f.Length < 7) continue;
            float F(int i) => float.Parse(f[i], CultureInfo.InvariantCulture);
            P.Add(new Vector3(F(0), F(1), F(2))); T.Add(new Vector3(F(3), 0, F(4)).normalized); Wd.Add(F(5)); Sf.Add(f[6][0]);
        }
        int N = P.Count;
        float minX = 1e9f, maxX = -1e9f, minZ = 1e9f, maxZ = -1e9f;
        foreach (var p in P) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z); }
        float cx = (minX + maxX) * 0.5f, cz = (minZ + maxZ) * 0.5f, extX = maxX - minX + 24f, extZ = maxZ - minZ + 24f;

        // mallas del mapa en metros del mundo (la escala la pone cada mapa): trazado, calle de boxes y línea de meta
        var tr = new List<Vector2>(); for (int i = 0; i < N; i += 5) tr.Add(new Vector2(P[i].x - cx, P[i].z - cz));
        var meshTrack = RibbonXY("Map_Trazado", tr, 12f, true);
        var lanePts = new[] { new Vector3(-108f, 0, -43.5f), new Vector3(-104.5f, 0, -39f), new Vector3(-101.8f, 0, -32f), new Vector3(LaneX, 0, -24f),
                              new Vector3(LaneX, 0, 38f), new Vector3(-99.5f, 0, 44f), new Vector3(-95f, 0, 48.2f), new Vector3(-90f, 0, 49.6f) };
        var pl = new List<Vector2>(); foreach (var q in Smooth(lanePts, 3)) pl.Add(new Vector2(q.x - cx, q.z - cz));
        var meshPit = RibbonXY("Map_CalleBoxes", pl, 9f, false);
        var c0 = new Vector2(P[0].x - cx, P[0].z - cz); var perp = new Vector2(-T[0].z, T[0].x) * 14f;
        var meshStart = RibbonXY("Map_Meta", new List<Vector2> { c0 - perp, c0 + perp }, 5f, false);
        var rg = new List<Vector2>(); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI * 2f / 24f; rg.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.85f); }
        var meshRing = RibbonXY("Map_Anillo", rg, 0.3f, true);

        // HUD: flota sobre el tablero, solo se ve al manejar. Mapa grande: pared de los boxes
        float sHud = Mathf.Min(0.40f / extX, 0.26f / extZ);
        var hud = MakeMap(root.transform, "Mapa_HUD", new Vector3(-104f, 2f, -10f), Quaternion.identity, sHud, cx, cz, extX, extZ, true, race,
                          meshTrack, meshPit, meshStart, meshRing, dotMats, mBack, mTrack, mPit, pink, mWhite);
        float sBig = Mathf.Min(2.2f / extX, 1.4f / extZ);
        var big = MakeMap(root.transform, "Mapa_Boxes", new Vector3(-104.2f, 1.75f, 47.6f), Quaternion.Euler(0, -90, 0), sBig, cx, cz, extX, extZ, false, race,
                          meshTrack, meshPit, meshStart, meshRing, dotMats, mBack, mTrack, mPit, pink, mWhite);
        log.Append("HUD con mapa + mapa grande en boxes");

        // ---- botón de rivales IA, junto al de largada ----
        var panel = new GameObject("Panel_Rivales"); panel.transform.SetParent(root.transform);
        panel.transform.position = new Vector3(-104.2f, 1.3f, 43.7f); panel.transform.rotation = Quaternion.Euler(0, -90, 0);
        Cube("Marco", panel.transform.position + new Vector3(-0.05f, 0, 0), new Vector3(0.06f, 1.0f, 1.2f), cyan, panel.transform, false);
        Cube("Pantalla", panel.transform.position, new Vector3(0.05f, 0.92f, 1.12f), black, panel.transform, false);
        var bc = panel.AddComponent<BoxCollider>(); bc.size = new Vector3(1.2f, 1.0f, 0.2f);
        var btxt = Text3D("Texto", "RIVALES IA", panel.transform.position + new Vector3(0.05f, 0, 0), Quaternion.Euler(0, -90, 0), 0.15f, new Color(0.25f, 0.95f, 1f), panel.transform, new Vector2(1.05f, 0.8f));
        var bb = UdonSharpUndo.AddComponent<BMBotButton>(panel); bb.race = race; UdonSharpEditorUtility.CopyProxyToUdon(bb);
        race.botText = btxt; UdonSharpEditorUtility.CopyProxyToUdon(race);
        log.Append(" · botón de rivales IA");

        // ---- señalética de boxes ----
        log.Append(" · ").Append(BuildPitSigns(root.transform, P, T, Wd, Sf, lanePts, pink, cyan, black));
        return log.ToString();
    }

    static string BuildPitSigns(Transform parent, List<Vector3> P, List<Vector3> T, List<float> Wd, List<char> Sf, Vector3[] lanePts, Material pink, Material cyan, Material black)
    {
        var sg = new GameObject("Senales_Boxes"); sg.transform.SetParent(parent);
        int N = P.Count;
        // pórtico sobre el comienzo de la calle de boxes
        float gz = -31f, gx0 = -106.6f, gx1 = -97.4f, gxc = (gx0 + gx1) * 0.5f;
        RBox("Poste_L", sg.transform, new Vector3(gx0, 3.3f, gz), Quaternion.identity, new Vector3(0.35f, 6.6f, 0.35f), black);
        RBox("Poste_R", sg.transform, new Vector3(gx1, 3.3f, gz), Quaternion.identity, new Vector3(0.35f, 6.6f, 0.35f), black);
        RBox("Cartel_Fondo", sg.transform, new Vector3(gxc, 6.0f, gz), Quaternion.identity, new Vector3(10f, 1.8f, 0.2f), black);
        RBox("Cartel_NeonSup", sg.transform, new Vector3(gxc, 6.95f, gz - 0.02f), Quaternion.identity, new Vector3(10.1f, 0.09f, 0.24f), pink);
        RBox("Cartel_NeonInf", sg.transform, new Vector3(gxc, 5.05f, gz - 0.02f), Quaternion.identity, new Vector3(10.1f, 0.09f, 0.24f), cyan);
        Text3D("Cartel", "<color=#FF4FB8>BOXES</color>  <color=#3FF3FF>PIT LANE</color>\n<size=45%><color=#FFD040>ENTRADA · LÍMITE " + Mathf.RoundToInt(12f * 3.6f).ToString() + " km/h</color></size>",
               new Vector3(gxc, 6.0f, gz - 0.14f), Quaternion.identity, 0.75f, Color.white, sg.transform, new Vector2(9.6f, 1.7f));

        // textos pintados en el asfalto de la calle de boxes (se leen desde el auto)
        System.Action<string, Vector3, float, float, Color> floor = (txt, pos, yaw, em, col) =>
        {
            var t = Text3D("Piso", txt, pos, Quaternion.Euler(90f, yaw, 0f), em, col, sg.transform, new Vector2(7f, 2f));
            t.fontStyle = FontStyles.Bold;
        };
        Vector3 d0 = (lanePts[1] - lanePts[0]); float yaw0 = Mathf.Atan2(d0.x, d0.z) * Mathf.Rad2Deg;
        floor("BOXES >>", new Vector3(-104.6f, 0.3f, -38.4f), yaw0, 1.3f, new Color(1f, 0.31f, 0.72f));
        floor("LÍMITE 43 km/h", new Vector3(LaneX, 0.3f, -21f), 0f, 0.8f, new Color(1f, 0.82f, 0.25f));
        floor("SALIDA", new Vector3(-100.2f, 0.3f, 41.2f), 14f, 1.1f, new Color(0.25f, 0.95f, 1f));

        // carteles de aproximación sobre la pista, a la izquierda (el lado de los boxes), a 150 / 100 / 50 m de la entrada
        int ei = 0; float bd = 1e9f;
        for (int i = 0; i < N; i++) { float d = (new Vector2(P[i].x, P[i].z) - new Vector2(lanePts[0].x, lanePts[0].z)).sqrMagnitude; if (d < bd) { bd = d; ei = i; } }
        int placed = 0;
        foreach (int m in new[] { 150, 100, 50 })
        {
            int j = ((ei - m) % N + N) % N;                 // la muestra es 1 m (ver Track/centerline.txt)
            if (Sf[j] != 'A') continue;
            Vector3 right = new Vector3(T[j].z, 0, -T[j].x);
            Vector3 pos = P[j] - right * (Wd[j] * 0.5f + 1.2f + 3.2f);
            float gy = pos.y;
            if (Physics.Raycast(pos + Vector3.up * 30f, Vector3.down, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore)) gy = hit.point.y;
            var rot = Quaternion.LookRotation(T[j], Vector3.up);
            // si ya hay algo ahí (otro cartel, una tribuna...), saltear
            bool blocked = false;
            foreach (var c in Physics.OverlapBox(pos + Vector3.up * 2.2f, new Vector3(1.8f, 2.2f, 0.6f), rot, ~0, QueryTriggerInteraction.Ignore))
            { string n = c.name; if (!(n.StartsWith("Sec_") || n.StartsWith("Track_") || n.StartsWith("Water") || n == "PoleCol" || n.StartsWith("Terrain"))) blocked = true; }
            if (blocked) { continue; }
            RBox("Poste_" + m, sg.transform, pos + Vector3.up * ((gy - pos.y) + 1.7f) + rot * new Vector3(-1.2f, 0, 0), rot, new Vector3(0.16f, 3.4f, 0.16f), black);
            RBox("Poste_" + m, sg.transform, pos + Vector3.up * ((gy - pos.y) + 1.7f) + rot * new Vector3(1.2f, 0, 0), rot, new Vector3(0.16f, 3.4f, 0.16f), black);
            RBox("Cartel_" + m, sg.transform, pos + Vector3.up * ((gy - pos.y) + 3.2f), rot, new Vector3(3.1f, 1.3f, 0.12f), black);
            RBox("Cartel_Neon_" + m, sg.transform, pos + Vector3.up * ((gy - pos.y) + 3.88f) - rot * Vector3.forward * 0.02f, rot, new Vector3(3.15f, 0.06f, 0.15f), m == 50 ? cyan : pink);
            string txt = m == 50 ? "<color=#FF4FB8>«</color> <color=#3FF3FF>BOXES</color>\n<size=60%>50 m · ENTRADA A LA IZQUIERDA</size>"
                                 : "<color=#3FF3FF>BOXES</color>\n<size=60%><color=#FFD040>" + m.ToString() + " m</color> «</size>";
            Text3D("Texto_" + m, txt, pos + Vector3.up * ((gy - pos.y) + 3.2f) - rot * Vector3.forward * 0.09f, rot, 0.34f, Color.white, sg.transform, new Vector2(3f, 1.2f));
            placed++;
        }
        return $"pórtico + 3 textos en el piso + {placed}/3 carteles de aproximación";
    }
}
