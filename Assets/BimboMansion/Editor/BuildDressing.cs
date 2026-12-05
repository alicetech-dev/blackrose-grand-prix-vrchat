// BIMBOLAND 2049 — vestido rápido (pedido 2026-11-10): puertas corredizas en todos los vanos, luciérnagas de neón,
// y boxes con vida: equipo de mecánicas, pilas de neumáticos y banderas de auspiciantes. Raíz: Dressing_v1 (idempotente).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static class BuildDressing
{
    const string MatDir = "Assets/BimboMansion/Materials/Theme2049";

    [MenuItem("Bimbo Mansion/Rebuild Dressing (puertas, luciérnagas, boxes)")]
    public static void Menu() { Debug.Log(Build()); }

    static Material M(string name, Color c, float metal, float smooth, Color? emit = null)
    {
        string p = MatDir + "/Dress_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, p); }
        m.color = c; m.SetFloat("_Metallic", metal); m.SetFloat("_Glossiness", smooth);
        if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
        EditorUtility.SetDirty(m); return m;
    }

    static GameObject Prim(PrimitiveType t, Transform parent, string name, Vector3 lp, Vector3 scale, Material m, Vector3? euler = null)
    {
        var g = GameObject.CreatePrimitive(t); g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = lp; g.transform.localScale = scale; if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    public static string Build()
    {
        var log = new System.Text.StringBuilder("[Dressing] ");
        BuildFacades.EnsureProgram("BMDoor");
        var old = GameObject.Find("Dressing_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Dressing_v1");
        var latex = M("Latex", new Color(0.02f, 0.02f, 0.03f), 0.1f, 0.92f);
        var rubber = M("Goma", new Color(0.03f, 0.03f, 0.035f), 0f, 0.35f);
        var chrome = M("Cromo", new Color(0.85f, 0.85f, 0.9f), 1f, 0.9f);
        var skin = M("Piel", new Color(0.95f, 0.72f, 0.62f), 0f, 0.6f);
        var nPink = M("NeonRosa", Color.black, 0f, 0.5f, new Color(3.2f, 0.35f, 1.7f));
        var nCyan = M("NeonCian", Color.black, 0f, 0.5f, new Color(0.3f, 2.4f, 3.2f));
        var nViolet = M("NeonVioleta", Color.black, 0f, 0.5f, new Color(1.6f, 0.5f, 3.2f));
        var nGold = M("NeonOro", Color.black, 0f, 0.5f, new Color(3.0f, 1.9f, 0.3f));
        var banner = M("Banner", new Color(0.03f, 0.02f, 0.05f), 0.2f, 0.7f);
        var glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/GB_Glass.mat");
        var neons = new[] { nPink, nCyan, nViolet, nGold };

        // ------------------------------------------------ puertas: una corrediza de vidrio en cada dintel
        var doors = new GameObject("Puertas"); doors.transform.SetParent(root.transform, false);
        int nd = 0;
        foreach (var mr in Object.FindObjectsOfType<MeshRenderer>())
        {
            string n = mr.name.ToLower();
            if (!(n.EndsWith("_lintel") || n.EndsWith("_dintel")) || n.StartsWith("frente")) continue;
            var b = mr.bounds; bool alongX = b.size.x >= b.size.z;
            float w = alongX ? b.size.x : b.size.z; if (w < 1.2f || w > 7f) continue;
            Vector3 c = b.center;
            if (!Physics.Raycast(new Vector3(c.x, b.min.y - 0.05f, c.z), Vector3.down, out var fh, 8f, ~0, QueryTriggerInteraction.Ignore)) continue;
            float h = b.min.y - fh.point.y; if (h < 1.8f || h > 4.5f) continue;
            var d = new GameObject("Puerta_" + mr.name); d.transform.SetParent(doors.transform, false);
            d.transform.position = new Vector3(c.x, fh.point.y, c.z); d.transform.rotation = alongX ? Quaternion.identity : Quaternion.Euler(0, 90, 0);
            Transform Leaf(string nm, float sx)
            {
                var l = new GameObject(nm); l.transform.SetParent(d.transform, false); l.transform.localPosition = new Vector3(sx * w * 0.25f, h * 0.5f, 0.07f * sx);
                Prim(PrimitiveType.Cube, l.transform, "Vidrio", Vector3.zero, new Vector3(w * 0.5f, h, 0.03f), glass);
                Prim(PrimitiveType.Cube, l.transform, "Marco", new Vector3(-sx * (w * 0.25f - 0.03f), 0, 0), new Vector3(0.05f, h, 0.05f), chrome);
                Prim(PrimitiveType.Cube, l.transform, "Neon", new Vector3(-sx * (w * 0.25f - 0.09f), 0, 0), new Vector3(0.02f, h * 0.5f, 0.055f), nPink);
                var bc = l.AddComponent<BoxCollider>(); bc.size = new Vector3(w * 0.5f, h, 0.06f);
                return l.transform;
            }
            var a = Leaf("Hoja_Izq", -1f); var bb = Leaf("Hoja_Der", 1f);
            var door = UdonSharpUndo.AddComponent<BMDoor>(d);
            door.leafA = a; door.leafB = bb; door.slide = w * 0.5f - 0.08f; door.reach = Mathf.Max(3.2f, w * 0.5f + 2.2f);
            UdonSharpEditorUtility.CopyProxyToUdon(door);
            nd++; log.Append($"{mr.name}({w:F1}x{h:F1}) ");
        }
        log.Append($"· {nd} puertas · ");

        // ------------------------------------------------ luciérnagas de neón
        var flyMatP = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Dress_Luciernaga.mat");
        if (flyMatP == null) { flyMatP = new Material(Shader.Find("Legacy Shaders/Particles/Additive")); AssetDatabase.CreateAsset(flyMatP, MatDir + "/Dress_Luciernaga.mat"); }
        flyMatP.mainTexture = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
        flyMatP.SetColor("_TintColor", new Color(1f, 1f, 1f, 0.5f)); EditorUtility.SetDirty(flyMatP);
        var flies = new GameObject("Luciernagas"); flies.transform.SetParent(root.transform, false);
        void Swarm(string name, Vector3 center, Vector3 size, int count)
        {
            var g = new GameObject(name); g.transform.SetParent(flies.transform, false); g.transform.position = center;
            var ps = g.AddComponent<ParticleSystem>();
            var main = ps.main; main.loop = true; main.prewarm = true; main.maxParticles = count; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 10f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(2.6f, 0.35f, 1.5f, 1f), new Color(0.3f, 2.0f, 2.6f, 1f));
            var em = ps.emission; em.rateOverTime = count / 7.5f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = size;
            var no = ps.noise; no.enabled = true; no.strength = 0.5f; no.frequency = 0.25f; no.scrollSpeed = 0.2f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.25f, 0.5f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var pr = g.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = flyMatP; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
        }
        Swarm("Entrada", new Vector3(0f, 2.2f, 12f), new Vector3(60f, 3.5f, 28f), 260);
        foreach (var rn in new[] { "NeonTrees_v1", "PoolBeach_v1" })
        {
            var g = GameObject.Find(rn); if (g == null) continue;
            var rs = g.GetComponentsInChildren<MeshRenderer>(); if (rs.Length == 0) continue;
            var bd = rs[0].bounds; foreach (var r in rs) bd.Encapsulate(r.bounds);
            Vector3 sz = new Vector3(Mathf.Min(bd.size.x, 90f), 4f, Mathf.Min(bd.size.z, 90f));
            Swarm(rn.Replace("_v1", ""), new Vector3(bd.center.x, Mathf.Max(bd.min.y, 0f) + 2.5f, bd.center.z), sz, 300);
        }
        log.Append("luciérnagas x3 · ");

        // ------------------------------------------------ boxes: equipo, neumáticos y banderas de auspiciantes
        var pit = new GameObject("Boxes"); pit.transform.SetParent(root.transform, false);
        var cars = GameObject.Find("Cars_v1");
        string[] sponsors = { "BLACKROSE", "MOTHER AI", "MOTHER", "GLOSS FUEL", "CHROME CLUB", "NEON INSTITUTE", "VINYL TYRES", "KANDI ENERGY" };
        var font = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/TMP_Cartel_Neon.mat");
        int crew = 0, tyres = 0, flags = 0;
        bool Free(Vector3 p, Vector3 half) { return !Physics.CheckBox(p + Vector3.up * (half.y + 0.25f), half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore); }
        bool Ground(ref Vector3 p) { if (!Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore)) return false; p = h.point; return true; }
        if (cars != null)
        {
            int k = 0;
            foreach (Transform car in cars.transform)
            {
                Vector3 o = car.position; Vector3 rt = car.right, fw = car.forward; var neon = neons[k % neons.Length];
                // del lado del garaje: probar izquierda y, si no hay lugar, derecha
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 baseP = o + rt * side * 2.5f; Vector3 chk = baseP;
                    if (!Ground(ref chk) || !Free(chk, new Vector3(0.4f, 0.8f, 0.4f))) continue;
                    // mecánica 1 y 2
                    for (int c = 0; c < 2; c++)
                    {
                        Vector3 p = o + rt * side * (2.4f + 0.35f * c) + fw * (c == 0 ? 1.1f : -1.3f);
                        if (!Ground(ref p) || !Free(p, new Vector3(0.3f, 0.8f, 0.3f))) continue;
                        var g = new GameObject("Mecanica_" + k + "_" + c); g.transform.SetParent(pit.transform, false); g.transform.position = p;
                        g.transform.rotation = Quaternion.LookRotation(-rt * side + fw * (c == 0 ? -0.3f : 0.4f), Vector3.up);
                        Prim(PrimitiveType.Cylinder, g.transform, "Pierna_I", new Vector3(-0.1f, 0.44f, 0), new Vector3(0.14f, 0.44f, 0.14f), latex);
                        Prim(PrimitiveType.Cylinder, g.transform, "Pierna_D", new Vector3(0.1f, 0.44f, 0), new Vector3(0.14f, 0.44f, 0.14f), latex);
                        Prim(PrimitiveType.Capsule, g.transform, "Torso", new Vector3(0, 1.18f, 0), new Vector3(0.36f, 0.34f, 0.24f), latex);
                        Prim(PrimitiveType.Cube, g.transform, "Ribete", new Vector3(0, 1.02f, 0), new Vector3(0.37f, 0.03f, 0.25f), neon);
                        Prim(PrimitiveType.Cylinder, g.transform, "Brazo_I", new Vector3(-0.24f, 1.2f, 0.06f), new Vector3(0.09f, 0.28f, 0.09f), latex, new Vector3(25f, 0, 12f));
                        Prim(PrimitiveType.Cylinder, g.transform, "Brazo_D", new Vector3(0.24f, 1.2f, 0.06f), new Vector3(0.09f, 0.28f, 0.09f), latex, new Vector3(c == 0 ? 25f : 150f, 0, -12f));
                        Prim(PrimitiveType.Sphere, g.transform, "Cabeza", new Vector3(0, 1.66f, 0), new Vector3(0.24f, 0.26f, 0.24f), skin);
                        Prim(PrimitiveType.Sphere, g.transform, "Casco", new Vector3(0, 1.7f, -0.02f), new Vector3(0.29f, 0.27f, 0.29f), chrome);
                        Prim(PrimitiveType.Cube, g.transform, "Visor", new Vector3(0, 1.69f, 0.115f), new Vector3(0.2f, 0.07f, 0.06f), neon);
                        crew++;
                    }
                    // pilas de neumáticos
                    foreach (float fz in new[] { 3.1f, -3.3f })
                    {
                        Vector3 p = o + rt * side * 2.7f + fw * fz;
                        if (!Ground(ref p) || !Free(p, new Vector3(0.36f, 0.4f, 0.36f))) continue;
                        var g = new GameObject("Neumaticos_" + k); g.transform.SetParent(pit.transform, false); g.transform.position = p;
                        for (int t = 0; t < 3; t++) Prim(PrimitiveType.Cylinder, g.transform, "Goma_" + t, new Vector3(0, 0.15f + 0.3f * t, 0), new Vector3(0.7f, 0.145f, 0.7f), rubber);
                        Prim(PrimitiveType.Cylinder, g.transform, "Llanta", new Vector3(0, 0.905f, 0), new Vector3(0.4f, 0.006f, 0.4f), neon);
                        tyres++;
                    }
                    // bandera de auspiciante (pluma) en la esquina delantera del box
                    {
                        Vector3 p = o + rt * side * 3.3f + fw * 3.9f;
                        if (Ground(ref p))
                        {
                            var g = new GameObject("Bandera_" + k); g.transform.SetParent(pit.transform, false); g.transform.position = p;
                            g.transform.rotation = Quaternion.LookRotation(-rt * side, Vector3.up);
                            Prim(PrimitiveType.Cylinder, g.transform, "Mastil", new Vector3(-0.33f, 1.75f, 0), new Vector3(0.04f, 1.75f, 0.04f), chrome);
                            Prim(PrimitiveType.Cube, g.transform, "Tela", new Vector3(0, 2.15f, 0), new Vector3(0.6f, 2.6f, 0.02f), banner);
                            Prim(PrimitiveType.Cube, g.transform, "Borde", new Vector3(0.31f, 2.15f, 0), new Vector3(0.025f, 2.6f, 0.03f), neon);
                            foreach (float fs in new[] { 1f, -1f })
                            {
                                var tg = new GameObject("Texto"); tg.transform.SetParent(g.transform, false);
                                tg.transform.localPosition = new Vector3(0, 2.15f, -0.014f * fs); tg.transform.localRotation = Quaternion.Euler(0, fs > 0 ? 0 : 180, 90);
                                var t = tg.AddComponent<TextMeshPro>(); t.text = sponsors[k % sponsors.Length]; if (font != null) t.fontSharedMaterial = font;
                                t.color = k % 2 == 0 ? new Color(1f, 0.25f, 0.7f) : new Color(0.25f, 0.9f, 1f);
                                t.fontStyle = FontStyles.Bold; t.alignment = TextAlignmentOptions.Center; t.enableWordWrapping = false; t.enableAutoSizing = true; t.fontSizeMin = 0.5f; t.fontSizeMax = 6f;
                                t.rectTransform.sizeDelta = new Vector2(2.4f, 0.46f); t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                            }
                            flags++;
                        }
                    }
                    break;
                }
                k++;
            }
        }
        foreach (var mr in pit.GetComponentsInChildren<MeshRenderer>())
            if (mr.GetComponent<TextMeshPro>() == null) GameObjectUtility.SetStaticEditorFlags(mr.gameObject, StaticEditorFlags.BatchingStatic);
        log.Append($"boxes: {crew} mecánicas, {tyres} pilas de neumáticos, {flags} banderas");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        return log.ToString();
    }
}
