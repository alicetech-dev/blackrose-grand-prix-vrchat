// ESPEJOS VRCHAT POR PROXIMIDAD (pedido 2026-11-09: "muchos espejos para que siempre pueda verme desde distintos ángulos").
// Menú: Bimbo Mansion > Rebuild Mirrors. Idempotente: regenera "Mirrors_v1".
//  · Cada sala: busca con rayos una pared plana (sin puertas ni vidrio) y cuelga un espejo con marco cromado y filo de
//    neón rosa. Vestidor circular: tríptico. Pista de baile: espejo de pie frente a la pista.
//  · Dos espejos superpuestos por lugar (completo / solo avatares). BMMirrors enciende los 2 más cercanos.
//  · Botón "ESPEJO" en cada marco: COMPLETO → SOLO AVATARES → APAGADO.
using System.Collections.Generic;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    [MenuItem("Bimbo Mansion/Rebuild Mirrors")]
    public static void MenuMirrors() { Debug.Log(BuildMirrors()); }

    const string MirrorPrefab = "Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCMirror.prefab";

    class MirrorSpot { public string name; public Vector3 center, normal; public float w, h, reach; }

    // ¿pared plana y opaca en dirección dir desde o? Devuelve el punto y la normal.
    static bool FlatWall(Vector3 o, Vector3 dir, float maxD, float w, float floorY, float h, out Vector3 point, out Vector3 normal, out string why)
    {
        point = normal = Vector3.zero; why = "";
        if (!Physics.Raycast(o, dir, out var hit, maxD, ~((1 << 2) | (1 << 5) | (1 << 9) | (1 << 10) | (1 << 18)), QueryTriggerInteraction.Ignore)) { why = "sin pared"; return false; }
        var n = hit.normal; n.y = 0; if (n.sqrMagnitude < 0.5f) { why = "pared inclinada"; return false; }
        n.Normalize();
        var r = hit.collider.GetComponent<Renderer>();
        string mats = r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "";
        if (mats.Contains("Glass") || mats.Contains("Vidrio") || hit.collider.name.Contains("Glass") || hit.collider.name.Contains("Window")) { why = "vidrio (" + hit.collider.name + ")"; return false; }
        var right = Vector3.Cross(Vector3.up, n);
        var basePt = new Vector3(hit.point.x, floorY, hit.point.z);
        foreach (float u in new[] { -0.5f, 0f, 0.5f })
            foreach (float v in new[] { 0.3f, 0.5f, 0.95f })
            {
                var q = basePt + right * (u * (w + 0.3f)) + Vector3.up * (v * h + 0.15f) + n * 0.6f;
                if (!Physics.Raycast(q, -n, out var h2, 1.2f, ~((1 << 2) | (1 << 5) | (1 << 9) | (1 << 10) | (1 << 18)), QueryTriggerInteraction.Ignore)) { why = "hueco/puerta"; return false; }
                if (Mathf.Abs(h2.distance - 0.6f) > 0.08f || Vector3.Dot(h2.normal, n) < 0.95f) { why = "no plana (" + h2.collider.name + ")"; return false; }
            }
        point = basePt; normal = n; return true;
    }

    public static string BuildMirrors()
    {
        EnsureProgram("BMMirrors"); EnsureProgram("BMMirrorButton");
        var old = GameObject.Find("Mirrors_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Mirrors_v1");
        var log = new System.Text.StringBuilder("[Mirrors] ");
        Physics.SyncTransforms();
        var chrome = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Chrome.mat");
        var pink = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Neon_Pink.mat");
        var black = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_BlackLacquer.mat");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MirrorPrefab);

        // salas: (nombre, centro de la sala a la altura del piso, tamaño xz, alto)
        var rooms = new List<(string n, Vector3 c, Vector2 sz, float h)>();
        foreach (var rp in Object.FindObjectsOfType<ReflectionProbe>())
        {
            string nm = rp.gameObject.name; if (!nm.StartsWith("RP_")) continue; nm = nm.Substring(3);
            if (nm.StartsWith("Pista") || nm == "Explanada" || nm.StartsWith("HomeCinema") || nm.StartsWith("Cocina") || nm.StartsWith("VestidorCircular")) continue;
            var c = rp.transform.position; var s = rp.size;
            rooms.Add((nm.Replace("_Floor", ""), new Vector3(c.x, c.y - s.y * 0.5f + 0.1f, c.z), new Vector2(s.x, s.z), s.y - 0.2f));
        }
        var spots = new List<MirrorSpot>(); var fails = new List<string>();
        var dirs = new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
        foreach (var rm in rooms)
        {
            float w = rm.h > 5f ? 2.6f : 1.8f, h = Mathf.Min(rm.h - 0.5f, rm.h > 5f ? 3.2f : 2.25f);
            bool done = false; string why = "";
            // probar las 4 paredes; en cada una deslizar el espejo a lo largo para esquivar puertas
            foreach (var d in dirs)
            {
                if (done) break;
                var side = Vector3.Cross(Vector3.up, d);
                float half = Mathf.Abs(Vector3.Dot(side, new Vector3(rm.sz.x, 0, rm.sz.y))) * 0.5f;
                foreach (float off in new[] { 0f, 1.5f, -1.5f, 3f, -3f, 4.5f, -4.5f })
                {
                    if (Mathf.Abs(off) > half - w * 0.5f - 0.3f) continue;
                    var o = rm.c + side * off + Vector3.up * 1.3f;
                    float maxD = Mathf.Abs(Vector3.Dot(d, new Vector3(rm.sz.x, 0, rm.sz.y))) * 0.5f + 1f;
                    if (FlatWall(o, d, maxD, w, rm.c.y, h, out var pt, out var nn, out why))
                    {
                        spots.Add(new MirrorSpot { name = rm.n, center = pt + nn * 0.035f + Vector3.up * (0.25f + h * 0.5f), normal = nn, w = w, h = h, reach = Mathf.Max(rm.sz.x, rm.sz.y) * 0.75f });
                        done = true; break;
                    }
                }
            }
            if (!done)
            {
                // sin pared útil (rotondas de vidrio, hall abierto): espejo de pie en un lugar libre cerca del borde, mirando al centro
                int mask = ~((1 << 2) | (1 << 5) | (1 << 9) | (1 << 10) | (1 << 18));
                Vector3 best = Vector3.zero; float bestScore = -1;
                for (float fx = -0.4f; fx <= 0.41f; fx += 0.1f)
                    for (float fz = -0.4f; fz <= 0.41f; fz += 0.1f)
                    {
                        var p = rm.c + new Vector3(fx * rm.sz.x, 0, fz * rm.sz.y);
                        var toC = new Vector3(rm.c.x - p.x, 0, rm.c.z - p.z); if (toC.sqrMagnitude < 4f) continue;
                        var nrm = toC.normalized; var rot = Quaternion.LookRotation(-nrm);
                        // panel + 1,6 m libres adelante + piso abajo
                        if (Physics.CheckBox(p + Vector3.up * 1.5f, new Vector3(1.2f, 1.25f, 0.25f), rot, mask, QueryTriggerInteraction.Ignore)) continue;
                        if (Physics.CheckBox(p + nrm * 1.2f + Vector3.up * 1.2f, new Vector3(1.0f, 0.9f, 0.8f), rot, mask, QueryTriggerInteraction.Ignore)) continue;
                        if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var fh, 0.8f, mask, QueryTriggerInteraction.Ignore)) continue;
                        float score = toC.magnitude;
                        if (score > bestScore) { bestScore = score; best = new Vector3(p.x, fh.point.y, p.z); }
                    }
                if (bestScore > 0)
                {
                    var nrm = new Vector3(rm.c.x - best.x, 0, rm.c.z - best.z).normalized;
                    spots.Add(new MirrorSpot { name = rm.n + "_DePie", center = best + Vector3.up * 1.4f - nrm * 0.005f, normal = nrm, w = 1.6f, h = 2.3f, reach = Mathf.Max(rm.sz.x, rm.sz.y) * 0.75f });
                    var stand = new GameObject("Atril_" + rm.n); stand.transform.SetParent(root.transform);
                    stand.transform.SetPositionAndRotation(best, Quaternion.LookRotation(-nrm));
                    Cube(stand.transform, "Panel", new Vector3(0, 1.45f, 0.06f), new Vector3(1.9f, 2.75f, 0.08f), black, true);
                    Cube(stand.transform, "Pie_A", new Vector3(-0.7f, 0.04f, 0.06f), new Vector3(0.1f, 0.08f, 0.9f), chrome, false);
                    Cube(stand.transform, "Pie_B", new Vector3(0.7f, 0.04f, 0.06f), new Vector3(0.1f, 0.08f, 0.9f), chrome, false);
                }
                else fails.Add(rm.n + ": " + why + " y sin lugar libre");
            }
        }
        // vestidor circular: tríptico en el arco
        var vest = GameObject.Find("RP_VestidorCircular_Floor");
        if (vest != null)
        {
            var rp = vest.GetComponent<ReflectionProbe>(); var c = vest.transform.position; float fy = c.y - rp.size.y * 0.5f + 0.1f;
            int got = 0;
            for (int k = 0; k < 12 && got < 3; k++)
            {
                float a = (90f + (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 30f) * Mathf.Deg2Rad;   // empieza al norte y se abre
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                if (!Physics.Raycast(new Vector3(c.x, fy + 1.3f, c.z), d, out var hit, rp.size.x, ~((1 << 2) | (1 << 5) | (1 << 9) | (1 << 10) | (1 << 18)), QueryTriggerInteraction.Ignore)) continue;
                var r = hit.collider.GetComponent<Renderer>(); if (r != null && r.sharedMaterial != null && r.sharedMaterial.name.Contains("Glass")) continue;
                if (hit.distance < 1.5f) continue;
                var pt = new Vector3(hit.point.x, fy, hit.point.z) - d * 0.12f;
                spots.Add(new MirrorSpot { name = "Vestidor_" + got, center = pt + Vector3.up * (0.25f + 1.1f), normal = -d, w = 1.05f, h = 2.2f, reach = 4f });
                got++;
            }
            if (got < 3) fails.Add($"Vestidor: solo {got} de 3");
        }
        // pista de baile: espejo de pie en un costado de la pista (este u oeste), mirando hacia ella; nunca frente a la entrada
        var df = GameObject.Find("DanceFloor");
        if (df != null)
        {
            var b = df.GetComponent<Renderer>().bounds; bool placed = false;
            foreach (var (sx, dd) in new[] { (1, 0.7f), (-1, 0.7f), (1, 1.6f), (-1, 1.6f), (1, 2.6f), (-1, 2.6f) })
            {
                if (placed) break;
                var pos = new Vector3(sx > 0 ? b.max.x + dd : b.min.x - dd, b.min.y, b.center.z);
                var nrm = new Vector3(-sx, 0, 0); var rot = Quaternion.LookRotation(-nrm);
                if (Physics.CheckBox(pos + Vector3.up * 1.6f, new Vector3(2f, 1.3f, 0.3f), rot, ~((1 << 2) | (1 << 9) | (1 << 10) | (1 << 18)), QueryTriggerInteraction.Ignore)) continue;
                spots.Add(new MirrorSpot { name = "PistaDeBaile", center = pos + Vector3.up * 1.7f - nrm * 0.005f, normal = nrm, w = 3.6f, h = 2.8f, reach = 12f });
                var stand = new GameObject("Atril_Baile"); stand.transform.SetParent(root.transform); stand.transform.SetPositionAndRotation(pos, rot);
                Cube(stand.transform, "Panel", new Vector3(0, 1.7f, 0.06f), new Vector3(4f, 3.3f, 0.08f), black, true);
                Cube(stand.transform, "Pie_A", new Vector3(-1.6f, 0.05f, 0.06f), new Vector3(0.12f, 0.1f, 1f), chrome, false);
                Cube(stand.transform, "Pie_B", new Vector3(1.6f, 0.05f, 0.06f), new Vector3(0.12f, 0.1f, 1f), chrome, false);
                placed = true;
            }
            if (!placed) fails.Add("PistaDeBaile: costados ocupados");
        }

        // ---- construir ----
        var mgrGo = new GameObject("Espejos_Control"); mgrGo.transform.SetParent(root.transform);
        var hq = new List<GameObject>(); var lq = new List<GameObject>(); var labels = new List<TMPro.TextMeshPro>(); var buttons = new List<BMMirrorButton>();
        int maskHQ = ~((1 << 5) | (1 << 12) | (1 << 2));                         // todo menos UI
        int maskLQ = (1 << 9) | (1 << 10) | (1 << 18);                             // Player, PlayerLocal, MirrorReflection
        foreach (var s in spots)
        {
            var g = new GameObject("Espejo_" + s.name); g.transform.SetParent(root.transform);
            g.transform.SetPositionAndRotation(s.center, Quaternion.LookRotation(-s.normal));
            foreach (var (tag, mask) in new[] { ("Completo", maskHQ), ("SoloAvatares", maskLQ) })
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab); PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                m.name = "Mirror_" + tag; m.transform.SetParent(g.transform, false);
                m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.transform.localScale = new Vector3(s.w, s.h, 1f);
                var col = m.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col);
                var mr = m.GetComponent<VRC.SDK3.Components.VRCMirrorReflection>(); mr.m_ReflectLayers = mask;
                m.SetActive(false);
                (tag == "Completo" ? hq : lq).Add(m);
            }
            // marco cromado + filo neón (local: x ancho, y alto, +z hacia la pared)
            float fw = 0.07f, t = 0.05f;
            Cube(g.transform, "Marco_Sup", new Vector3(0, s.h * 0.5f + fw * 0.5f, 0.01f), new Vector3(s.w + fw * 2, fw, t), chrome, false);
            Cube(g.transform, "Marco_Inf", new Vector3(0, -s.h * 0.5f - fw * 0.5f, 0.01f), new Vector3(s.w + fw * 2, fw, t), chrome, false);
            Cube(g.transform, "Marco_Izq", new Vector3(-s.w * 0.5f - fw * 0.5f, 0, 0.01f), new Vector3(fw, s.h, t), chrome, false);
            Cube(g.transform, "Marco_Der", new Vector3(s.w * 0.5f + fw * 0.5f, 0, 0.01f), new Vector3(fw, s.h, t), chrome, false);
            Cube(g.transform, "Neon_Sup", new Vector3(0, s.h * 0.5f + fw + 0.012f, 0.01f), new Vector3(s.w + fw * 2, 0.022f, 0.022f), pink, false);
            Cube(g.transform, "Neon_Inf", new Vector3(0, -s.h * 0.5f - fw - 0.012f, 0.01f), new Vector3(s.w + fw * 2, 0.022f, 0.022f), pink, false);
            Cube(g.transform, "Fondo", new Vector3(0, 0, 0.03f), new Vector3(s.w, s.h, 0.01f), black, false);
            // botón al costado derecho (visto de frente), a la altura de la mano
            var bt = new GameObject("Boton_Espejo"); bt.transform.SetParent(g.transform, false);
            bt.transform.localPosition = new Vector3(s.w * 0.5f + 0.24f, -s.h * 0.5f + 1.05f, -0.01f);
            Cube(bt.transform, "Placa", Vector3.zero, new Vector3(0.3f, 0.16f, 0.03f), black, false);
            Cube(bt.transform, "Aro", new Vector3(0, 0, 0.004f), new Vector3(0.32f, 0.18f, 0.025f), pink, false);
            var bc = bt.AddComponent<BoxCollider>(); bc.size = new Vector3(0.32f, 0.18f, 0.08f);
            var tg = new GameObject("Texto"); tg.transform.SetParent(bt.transform, false); tg.transform.localPosition = new Vector3(0, 0, -0.02f);
            var tm = tg.AddComponent<TMPro.TextMeshPro>(); tm.fontSize = 0.55f; tm.alignment = TMPro.TextAlignmentOptions.Center; tm.color = Color.white;
            tm.rectTransform.sizeDelta = new Vector2(0.3f, 0.15f); tm.enableWordWrapping = false; tm.text = "<color=#FF4FB8>ESPEJO</color>\nCOMPLETO";
            labels.Add(tm);
            var btn = UdonSharpUndo.AddComponent<BMMirrorButton>(bt); buttons.Add(btn);
            foreach (var mrr in g.GetComponentsInChildren<MeshRenderer>(true)) mrr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var mgr = UdonSharpUndo.AddComponent<BMMirrors>(mgrGo);
        mgr.hq = hq.ToArray(); mgr.lq = lq.ToArray(); mgr.labels = labels.ToArray();
        mgr.spot = spots.ConvertAll(s => s.center).ToArray(); mgr.facing = spots.ConvertAll(s => s.normal).ToArray(); mgr.reach = spots.ConvertAll(s => s.reach).ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(mgr);
        foreach (var b in buttons) { b.mirrors = mgr; UdonSharpEditorUtility.CopyProxyToUdon(b); }
        // marcos estáticos para el horneado (los espejos no)
        foreach (var mrr in root.GetComponentsInChildren<MeshRenderer>(true))
            if (mrr.GetComponent<VRC.SDK3.Components.VRCMirrorReflection>() == null && mrr.GetComponent<TMPro.TextMeshPro>() == null)
                GameObjectUtility.SetStaticEditorFlags(mrr.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);

        log.Append($"{spots.Count} espejos: {string.Join(", ", spots.ConvertAll(s => s.name))}");
        if (fails.Count > 0) log.Append(" · SIN ESPEJO: " + string.Join("; ", fails));
        var scene = root.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }
}
