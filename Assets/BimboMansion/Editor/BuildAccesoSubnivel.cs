// BIMBOLAND 2049 — (pedido 2026-11-12: "no tienen ni escalera ni puerta de acceso los niveles hackers y gooncave")
// El subnivel (y -4,2: operaciones, gooncave, pieza hacker) no tenía cómo bajarse: el ascensor del hall era decorativo.
//  · Escalera real en el hall (x -8..-6, z 42,4..48) que baja al subnivel: corta MainFloor y SubCeiling (los desactiva y
//    los reemplaza por piezas alrededor del hueco), 20 escalones flotantes + rampa invisible para VR, barandas y carteles.
//  · Ascensor del hall funcional (paneles ▼/▲ con teletransporte).
//  · Gooncave: entrada abierta desde el pasillo (norte). La puerta hacker sigue privada (BMPrivate, solo dueñas).
// Menú: Bimbo Mansion > Rebuild Acceso Subnivel. Idempotente: raíz AccesoSubnivel_v1.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static class BuildAccesoSubnivel
{
    const float X0 = -8.0f, X1 = -6.0f, Z0 = 42.4f, Z1 = 48.0f;    // hueco
    const float TopY = 0.1f, BotY = -4.2f;
    const string MatDir = "Assets/BimboMansion/Materials/Theme2049/";

    [MenuItem("Bimbo Mansion/Rebuild Acceso Subnivel (escalera + ascensor + gooncave)")]
    public static void Menu()
    {
        Debug.Log(Build());
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static Material M(string n) => AssetDatabase.LoadAssetAtPath<Material>(MatDir + n + ".mat");

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material m, bool collider = true, Vector3? euler = null)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(parent, false);
        g.transform.position = pos; g.transform.localScale = size; if (euler.HasValue) g.transform.eulerAngles = euler.Value;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }
    static TextMeshPro Txt(Transform parent, string text, Vector3 pos, float yaw, Vector2 box, float size)
    {
        var g = new GameObject("Cartel"); g.transform.SetParent(parent, false); g.transform.position = pos; g.transform.eulerAngles = new Vector3(0, yaw, 0);
        var t = g.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.enableWordWrapping = false; t.rectTransform.sizeDelta = box;
        return t;
    }

    // Reemplaza una losa (desactivada) por piezas que rodean el hueco rectangular [hx0,hx1]x[hz0,hz1]
    static int CutSlab(Transform root, GameObject slab, float hx0, float hx1, float hz0, float hz1)
    {
        var col = slab.GetComponent<Collider>(); var ren = slab.GetComponent<Renderer>();
        if (col == null || ren == null) return 0;
        var b = col.bounds; var mat = ren.sharedMaterial; slab.SetActive(false);
        float y = b.center.y, h = b.size.y; int n = 0;
        var parts = new List<Rect>
        {
            Rect.MinMaxRect(b.min.x, b.min.z, hx0, b.max.z),               // oeste
            Rect.MinMaxRect(hx1, b.min.z, b.max.x, b.max.z),               // este
            Rect.MinMaxRect(hx0, b.min.z, hx1, hz0),                       // sur
            Rect.MinMaxRect(hx0, hz1, hx1, b.max.z),                       // norte
        };
        foreach (var r in parts)
        {
            if (r.width < 0.01f || r.height < 0.01f) continue;
            var g = Box(root, slab.name + "_Corte_" + n, new Vector3(r.center.x, y, r.center.y), new Vector3(r.width, h, r.height), mat);
            GameObjectUtility.SetStaticEditorFlags(g, GameObjectUtility.GetStaticEditorFlags(slab));
            n++;
        }
        return n;
    }

    public static string Build()
    {
        var log = new System.Text.StringBuilder("[AccesoSubnivel] ");
        BuildFacades.EnsureProgram("BMTeleport");
        var old = GameObject.Find("AccesoSubnivel_v1"); if (old != null) Object.DestroyImmediate(old);
        var gb = GameObject.Find("BimboMansion_Graybox"); if (gb == null) return "sin graybox";
        // reactivar losas originales (por si se corre de nuevo) antes de cortar
        var floor = gb.transform.Find("03_TowersShell/MainFloor"); var ceil = gb.transform.Find("07_Subnivel/SubCeiling");
        if (floor == null || ceil == null) return "faltan MainFloor/SubCeiling";
        floor.gameObject.SetActive(true); ceil.gameObject.SetActive(true);
        var root = new GameObject("AccesoSubnivel_v1").transform;

        var marble = M("Suite_Piso") ?? M("Fin_Dark"); var neonP = M("Fin_Pink"); var neonC = M("Fin_Cyan"); var latex = M("Suite_Negro") ?? M("Fin_Dark");
        var glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/GB_Glass.mat");
        var screen = M("Hack_Negro") ?? latex;

        log.Append($"MainFloor {CutSlab(root, floor.gameObject, X0, X1, Z0, Z1)} piezas, SubCeiling {CutSlab(root, ceil.gameObject, X0, X1, Z0, Z1)} piezas · ");
        // la cubierta del lote (malla de PoolBeach) también pasa por el hall: se le sacan los triángulos del hueco
        var deck = GameObject.Find("PoolBeach_v1/Lot_Deck");
        if (deck != null) log.Append($"Lot_Deck: {CutMesh(deck, X0, X1, Z0, Z1)} triángulos recortados · ");

        // ---- escalera
        int N = 20; float rise = (TopY - BotY) / N, run = (Z1 - Z0) / N, xc = (X0 + X1) * 0.5f, w = X1 - X0 - 0.3f;
        var st = new GameObject("Escalera").transform; st.SetParent(root, false);
        for (int i = 0; i < N; i++)
        {
            float top = TopY - rise * (i + 1), z = Z0 + run * (i + 0.5f);
            Box(st, "Escalon_" + i, new Vector3(xc, top - 0.06f, z), new Vector3(w, 0.12f, run + 0.02f), marble, false);
            Box(st, "Escalon_Neon_" + i, new Vector3(xc, top - 0.02f, Z0 + run * i + 0.02f), new Vector3(w, 0.03f, 0.04f), i % 2 == 0 ? neonP : neonC, false);
        }
        // larguero central negro bajo los escalones
        float len = Mathf.Sqrt((Z1 - Z0) * (Z1 - Z0) + (TopY - BotY) * (TopY - BotY)); float ang = Mathf.Atan2(TopY - BotY, Z1 - Z0) * Mathf.Rad2Deg;
        Box(st, "Larguero", new Vector3(xc, (TopY + BotY) * 0.5f - 0.25f, (Z0 + Z1) * 0.5f), new Vector3(0.4f, 0.25f, len), latex, false, new Vector3(ang, 0, 0));
        // rampa invisible (bajar suave en VR, sin trabarse en los escalones)
        var ramp = Box(st, "Rampa_Invisible", new Vector3(xc, (TopY + BotY) * 0.5f - 0.06f, (Z0 + Z1) * 0.5f), new Vector3(X1 - X0, 0.1f, len + 0.3f), marble, true, new Vector3(ang, 0, 0));
        Object.DestroyImmediate(ramp.GetComponent<MeshRenderer>());
        // descanso abajo
        Box(st, "Descanso", new Vector3(xc, BotY + 0.02f, Z1 + 1.0f), new Vector3(X1 - X0, 0.04f, 2.0f), marble, false);
        // barandas de vidrio: arriba alrededor del hueco y a los costados de la escalera
        var rail = new GameObject("Barandas").transform; rail.SetParent(root, false);
        foreach (float x in new[] { X0, X1 })
        {
            Box(rail, "Baranda_PB", new Vector3(x, TopY + 0.55f, (Z0 + Z1) * 0.5f), new Vector3(0.06f, 1.1f, Z1 - Z0), glass);
            Box(rail, "Pasamanos_PB", new Vector3(x, TopY + 1.12f, (Z0 + Z1) * 0.5f), new Vector3(0.08f, 0.05f, Z1 - Z0), neonP, false);
            Box(rail, "Baranda_Escalera", new Vector3(x, (TopY + BotY) * 0.5f + 0.5f, (Z0 + Z1) * 0.5f), new Vector3(0.05f, 1.0f, len), glass, true, new Vector3(ang, 0, 0));
            Box(rail, "Pasamanos_Escalera", new Vector3(x, (TopY + BotY) * 0.5f + 1.0f, (Z0 + Z1) * 0.5f), new Vector3(0.07f, 0.05f, len), neonC, false, new Vector3(ang, 0, 0));
        }
        // carteles
        Txt(root, "<color=#FF4FB8>▼ SUBNIVEL</color>\n<size=55%><color=#3FF3FF>OPERACIONES · SALA ESPIRAL · PIEZA HACKER</color></size>", new Vector3(xc, 2.5f, Z0 - 0.3f), 0f, new Vector2(4f, 1.2f), 3f);
        Txt(root, "<color=#FF4FB8>▲ PLANTA BAJA</color>\n<size=55%><color=#3FF3FF>hall · salón · pileta</color></size>", new Vector3(xc, BotY + 2.6f, Z1 + 2.2f), 0f, new Vector2(4f, 1.2f), 3f);
        log.Append($"escalera de {N} escalones ({ang:F0}°) · ");

        // ---- ascensor del hall funcional (teletransporte)
        var elev = new GameObject("Ascensor").transform; elev.SetParent(root, false);
        var abajo = new GameObject("Llegada_Subnivel").transform; abajo.SetParent(elev, false); abajo.position = new Vector3(-4f, BotY + 0.1f, 48.6f); abajo.eulerAngles = new Vector3(0, 180, 0);
        var arriba = new GameObject("Llegada_Hall").transform; arriba.SetParent(elev, false); arriba.position = new Vector3(-4f, TopY + 0.05f, 43.8f); arriba.eulerAngles = new Vector3(0, 180, 0);
        Panel(elev, new Vector3(-4f, TopY, 44.5f), 0f, abajo, "▼ SUBNIVEL", "ascensor", "Bajar al subnivel", latex, screen, neonC);
        Panel(elev, new Vector3(-4f, BotY, 47.7f), 180f, arriba, "▲ PLANTA BAJA", "ascensor", "Subir al hall", latex, screen, neonC);
        log.Append("ascensor con paneles ▼/▲ · ");

        // ---- Gooncave: abrir el anillo hacia el norte (pasillo)
        var goon = gb.transform.Find("07_Subnivel/Gooncave");
        int opened = 0;
        if (goon != null)
        {
            Vector3 c = new Vector3(0f, 0f, 34f);
            foreach (var t in goon.GetComponentsInChildren<Transform>(true))
            {
                if (t == goon || !(t.name.StartsWith("Ring_v2") || t.parent.name == "Ring_v2" || t.name.StartsWith("RingScreen") || t.name.StartsWith("SpiralPh"))) continue;
                if (t.name == "Ring_v2") continue;
                Vector3 d = t.position - c; d.y = 0; if (d.magnitude < 5f) continue;
                float a = Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 90f)) < 17f && t.gameObject.activeSelf) { Undo.RecordObject(t.gameObject, "Abrir gooncave"); t.gameObject.SetActive(false); opened++; }
            }
            var portal = new GameObject("Entrada_Gooncave").transform; portal.SetParent(root, false);
            foreach (float x in new[] { -1.9f, 1.9f })
            {
                Box(portal, "Pilar", new Vector3(x, BotY + 1.6f, 42.3f), new Vector3(0.3f, 3.2f, 0.3f), latex);
                Box(portal, "Pilar_Neon", new Vector3(x, BotY + 1.6f, 42.5f), new Vector3(0.06f, 3.1f, 0.04f), neonP, false);
            }
            Box(portal, "Dintel", new Vector3(0, BotY + 3.3f, 42.3f), new Vector3(4.1f, 0.3f, 0.3f), latex);
            Txt(portal, "<color=#FF4FB8>SALA ESPIRAL</color>", new Vector3(0, BotY + 3.3f, 42.5f), 180f, new Vector2(4f, 0.5f), 2.6f);
        }
        log.Append($"gooncave abierta al pasillo ({opened} segmentos) · ");

        // ---- verificación: que no quede nada sólido en el hueco y que se pueda caminar hasta la gooncave
        Physics.SyncTransforms();
        var blockers = new List<string>();
        for (float z = Z0 + 0.3f; z < Z1; z += 0.8f)
        {
            float yTop = TopY - (z - Z0) / (Z1 - Z0) * (TopY - BotY);
            foreach (var h in Physics.RaycastAll(new Vector3(xc, 3.0f, z), Vector3.down, 3.0f - yTop + 0.3f, ~0, QueryTriggerInteraction.Ignore))
                if (h.point.y > BotY + 0.2f && !h.collider.name.StartsWith("Rampa_Invisible") && !h.collider.name.StartsWith("Baranda") && !blockers.Contains(h.collider.name)) blockers.Add(h.collider.transform.parent.name + "/" + h.collider.name + "@" + h.point.y.ToString("F1"));
        }
        foreach (var h in Physics.RaycastAll(new Vector3(0f, BotY + 1.0f, 46f), Vector3.back, 8f, ~0, QueryTriggerInteraction.Ignore))
            blockers.Add("pasillo→gooncave: " + h.collider.transform.parent.name + "/" + h.collider.name + "@z" + h.point.z.ToString("F1"));
        log.Append(blockers.Count == 0 ? "paso libre" : "BLOQUEOS: " + string.Join(", ", blockers));
        return log.ToString();
    }

    // Copia la malla recortando cada triángulo contra el rectángulo del hueco (en XZ de mundo): queda exactamente el hueco.
    // El afuera del rectángulo se parte en 4 regiones convexas y cada triángulo se recorta contra cada una (Sutherland-Hodgman).
    struct V { public Vector3 p; public Vector2 uv; public Vector3 n; }
    static V Lerp(V a, V b, float t) { return new V { p = Vector3.Lerp(a.p, b.p, t), uv = Vector2.Lerp(a.uv, b.uv, t), n = Vector3.Lerp(a.n, b.n, t) }; }
    // recorta 'poly' contra el semiplano  s*(coord - k) >= 0   (axis 0 = x, 1 = z)
    static List<V> Clip(List<V> poly, int axis, float k, float sgn)
    {
        var o = new List<V>(); if (poly.Count == 0) return o;
        for (int i = 0; i < poly.Count; i++)
        {
            V a = poly[i], b = poly[(i + 1) % poly.Count];
            float da = sgn * ((axis == 0 ? a.p.x : a.p.z) - k), db = sgn * ((axis == 0 ? b.p.x : b.p.z) - k);
            if (da >= 0f) o.Add(a);
            if ((da >= 0f) != (db >= 0f)) o.Add(Lerp(a, b, da / (da - db)));
        }
        return o;
    }
    static int CutMesh(GameObject g, float hx0, float hx1, float hz0, float hz1)
    {
        var mf = g.GetComponent<MeshFilter>(); var mc = g.GetComponent<MeshCollider>();
        var src = mf != null ? mf.sharedMesh : (mc != null ? mc.sharedMesh : null); if (src == null) return 0;
        var tr = g.transform; var sv = src.vertices; var suv = src.uv; var sn = src.normals;
        bool hasUv = suv != null && suv.Length == sv.Length, hasN = sn != null && sn.Length == sv.Length;
        var ov = new List<Vector3>(); var ouv = new List<Vector2>(); var on = new List<Vector3>(); var subs = new List<List<int>>(); int changed = 0;
        for (int sm = 0; sm < src.subMeshCount; sm++)
        {
            var t = src.GetTriangles(sm); var outT = new List<int>(); subs.Add(outT);
            for (int i = 0; i < t.Length; i += 3)
            {
                var tri = new List<V>();
                for (int k = 0; k < 3; k++) { int id = t[i + k]; tri.Add(new V { p = tr.TransformPoint(sv[id]), uv = hasUv ? suv[id] : Vector2.zero, n = hasN ? sn[id] : Vector3.up }); }
                float minx = Mathf.Min(tri[0].p.x, Mathf.Min(tri[1].p.x, tri[2].p.x)), maxx = Mathf.Max(tri[0].p.x, Mathf.Max(tri[1].p.x, tri[2].p.x));
                float minz = Mathf.Min(tri[0].p.z, Mathf.Min(tri[1].p.z, tri[2].p.z)), maxz = Mathf.Max(tri[0].p.z, Mathf.Max(tri[1].p.z, tri[2].p.z));
                var pieces = new List<List<V>>();
                if (maxx <= hx0 || minx >= hx1 || maxz <= hz0 || minz >= hz1) pieces.Add(tri);
                else
                {
                    changed++;
                    pieces.Add(Clip(tri, 0, hx0, -1f));                                         // x <= hx0
                    pieces.Add(Clip(tri, 0, hx1, 1f));                                          // x >= hx1
                    pieces.Add(Clip(Clip(Clip(tri, 0, hx0, 1f), 0, hx1, -1f), 1, hz0, -1f));    // franja, z <= hz0
                    pieces.Add(Clip(Clip(Clip(tri, 0, hx0, 1f), 0, hx1, -1f), 1, hz1, 1f));     // franja, z >= hz1
                }
                foreach (var poly in pieces)
                {
                    if (poly.Count < 3) continue;
                    int b0 = ov.Count;
                    foreach (var q in poly) { ov.Add(tr.InverseTransformPoint(q.p)); ouv.Add(q.uv); on.Add(q.n.normalized); }
                    for (int k = 1; k < poly.Count - 1; k++) { outT.Add(b0); outT.Add(b0 + k); outT.Add(b0 + k + 1); }
                }
            }
        }
        var m = new Mesh(); m.name = "Lot_Deck_ConHueco"; m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(ov); if (hasUv) m.SetUVs(0, ouv); m.SetNormals(on); m.subMeshCount = subs.Count;
        for (int sm = 0; sm < subs.Count; sm++) m.SetTriangles(subs[sm], sm);
        m.RecalculateBounds();
        string path = "Assets/BimboMansion/Architecture/Lot_Deck_ConHueco.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        if (mf != null) { Undo.RecordObject(mf, "hueco"); mf.sharedMesh = m; }
        if (mc != null) { Undo.RecordObject(mc, "hueco"); mc.sharedMesh = null; mc.sharedMesh = m; }
        return changed;
    }

    static void Panel(Transform parent, Vector3 pos, float yaw, Transform target, string l1, string l2, string interact, Material body, Material screen, Material rim)
    {
        var v = new GameObject("Panel_" + l1).transform; v.SetParent(parent, false); v.position = pos; v.eulerAngles = new Vector3(0, yaw, 0);
        var pie = Box(v, "Pie", Vector3.zero, new Vector3(0.4f, 1.1f, 0.25f), body, false); pie.transform.localPosition = new Vector3(0, 0.55f, 0);
        var pan = Box(v, "Panel", Vector3.zero, new Vector3(0.8f, 0.5f, 0.06f), screen); pan.transform.localPosition = new Vector3(0, 1.3f, -0.05f);
        var f = Box(v, "Filo", Vector3.zero, new Vector3(0.84f, 0.54f, 0.04f), rim, false); f.transform.localPosition = new Vector3(0, 1.3f, -0.03f);
        var t = Txt(v, "<color=#3FF3FF>" + l1 + "</color>\n<size=60%><color=#FF4FB8>" + l2 + "</color></size>", Vector3.zero, 0f, new Vector2(0.75f, 0.45f), 1.1f);
        t.transform.localPosition = new Vector3(0, 1.3f, -0.09f); t.transform.localEulerAngles = Vector3.zero;
        var tp = UdonSharpUndo.AddComponent<BMTeleport>(pan); tp.target = target; UdonSharpEditorUtility.CopyProxyToUdon(tp);
        ((VRC.Udon.UdonBehaviour)UdonSharpEditorUtility.GetBackingUdonBehaviour(tp)).interactText = interact;
    }
}
