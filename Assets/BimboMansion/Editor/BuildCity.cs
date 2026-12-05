// BIMBOLAND 2049 — (pedido 2026-11-10) skyline cyberpunk estilo Tokio sobre las colinas del norte, con carteles de neón,
// y una rueda de la fortuna colosal en la esquina noroeste. Raíz idempotente: City_v1. Todo sin luces ni colliders.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static class BuildCity
{
    const string MatDir = "Assets/BimboMansion/Materials/Theme2049";

    [MenuItem("Bimbo Mansion/Rebuild City + Ferris Wheel")]
    public static void Menu() { Debug.Log(Build()); }

    static Material Mat(string name, Color col, Color emit)
    {
        string p = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("BimboMansion/SkyShip")); AssetDatabase.CreateAsset(m, p); }
        m.shader = Shader.Find("BimboMansion/SkyShip"); m.SetColor("_Color", col); m.SetColor("_Emission", emit); m.enableInstancing = true;
        EditorUtility.SetDirty(m); return m;
    }

    static GameObject Box(Transform parent, string name, Vector3 lp, Vector3 scale, Material m, Vector3? euler = null, PrimitiveType t = PrimitiveType.Cube)
    {
        var g = GameObject.CreatePrimitive(t); g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = lp; g.transform.localScale = scale; if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        return g;
    }

    public static string Build()
    {
        var log = new System.Text.StringBuilder("[City] ");
        BuildFacades.EnsureProgram("BMWheel");
        var old = GameObject.Find("City_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("City_v1");
        var hulls = new[] { Mat("City_Hull_A", new Color(0.05f, 0.04f, 0.09f), Color.black), Mat("City_Hull_B", new Color(0.08f, 0.05f, 0.12f), Color.black), Mat("City_Hull_C", new Color(0.03f, 0.05f, 0.09f), Color.black) };
        var glows = new[] { Mat("City_Glow_Pink", Color.black, new Color(3.0f, 0.35f, 1.7f)), Mat("City_Glow_Cyan", Color.black, new Color(0.3f, 2.3f, 3.0f)),
                            Mat("City_Glow_Violet", Color.black, new Color(1.5f, 0.5f, 3.0f)), Mat("City_Glow_Gold", Color.black, new Color(2.8f, 1.7f, 0.3f)), Mat("City_Glow_Red", Color.black, new Color(3.0f, 0.3f, 0.4f)) };
        var win = Mat("City_Windows", Color.black, new Color(0.9f, 0.7f, 1.3f));
        var signBack = Mat("City_SignBack", new Color(0.02f, 0.01f, 0.04f), new Color(0.05f, 0.01f, 0.08f));
        var font = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/TMP_Cartel_Neon.mat");
        string[] words = { "RAMEN", "SUSHI", "TOKYO 2049", "KARAOKE", "NEON BAR", "BLACKROSE", "PACHINKO", "MOTHER", "SAKE", "MOTHER AI", "DUMPLINGS", "CYBER CAFE", "NOODLES 24H", "CAPSULE HOTEL", "ARCADE" };
        var rnd = new System.Random(4920);
        float R(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }
        Vector3 center = new Vector3(0f, 0f, 20f);
        int nb = 0, ns = 0;
        var city = new GameObject("Edificios"); city.transform.SetParent(root.transform, false);
        for (int i = 0; i < 46; i++)
        {
            float ang = Mathf.Lerp(52f, 150f, i / 45f) + R(-1.5f, 1.5f); float rad = 255f + (i % 3) * 55f + R(-12f, 12f);
            var p = center + new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * rad, 0, Mathf.Sin(ang * Mathf.Deg2Rad) * rad);
            if (!Physics.Raycast(p + Vector3.up * 600f, Vector3.down, out var h, 900f, ~0, QueryTriggerInteraction.Ignore)) continue;
            if (!h.collider.name.StartsWith("Terreno")) continue;
            float w = R(16f, 34f), d = R(16f, 30f), ht = R(45f, 105f) + (i % 7 == 0 ? 70f : 0f);
            var b = new GameObject("Torre_" + i); b.transform.SetParent(city.transform, false);
            b.transform.position = h.point - Vector3.up * 6f;
            Vector3 toC = center - b.transform.position; toC.y = 0; b.transform.rotation = Quaternion.LookRotation(toC.normalized, Vector3.up) * Quaternion.Euler(0, R(-18f, 18f), 0);
            var hull = hulls[i % hulls.Length]; var glow = glows[rnd.Next(glows.Length)]; var glow2 = glows[rnd.Next(glows.Length)];
            Box(b.transform, "Cuerpo", new Vector3(0, ht * 0.5f, 0), new Vector3(w, ht, d), hull);
            if (i % 2 == 0) Box(b.transform, "Remate", new Vector3(0, ht + ht * 0.09f, 0), new Vector3(w * 0.55f, ht * 0.18f, d * 0.55f), hull);
            Box(b.transform, "Antena", new Vector3(w * 0.2f, ht + ht * 0.25f, 0), new Vector3(0.8f, ht * 0.3f, 0.8f), glows[4]);
            // la cara +Z mira al circuito: franjas de ventanas y neón
            int bands = 3 + rnd.Next(4);
            for (int k = 0; k < bands; k++) Box(b.transform, "Ventanas_" + k, new Vector3(R(-0.1f, 0.1f) * w, ht * (0.2f + 0.7f * k / bands), d * 0.5f + 0.15f), new Vector3(w * R(0.5f, 0.9f), R(1.2f, 2.6f), 0.3f), win);
            Box(b.transform, "Arista_I", new Vector3(-w * 0.5f, ht * 0.5f, d * 0.5f), new Vector3(0.7f, ht, 0.7f), glow);
            Box(b.transform, "Corona", new Vector3(0, ht + 0.4f, d * 0.5f), new Vector3(w, 0.8f, 0.8f), glow2);
            nb++;
            if (i % 3 != 1) continue;
            // cartel vertical tipo Tokio: letras apiladas
            string word = words[ns % words.Length]; float sh = Mathf.Min(ht * 0.62f, word.Length * 6.5f), sw = sh / word.Length * 1.15f;
            var s = new GameObject("Cartel"); s.transform.SetParent(b.transform, false); s.transform.localPosition = new Vector3(w * 0.5f - sw * 0.6f, ht * 0.56f, d * 0.5f + 1.2f);
            Box(s.transform, "Fondo", new Vector3(0, 0, 0.3f), new Vector3(sw, sh, 0.5f), signBack);
            Box(s.transform, "Marco_I", new Vector3(-sw * 0.5f, 0, 0.1f), new Vector3(0.5f, sh, 0.5f), glow); Box(s.transform, "Marco_D", new Vector3(sw * 0.5f, 0, 0.1f), new Vector3(0.5f, sh, 0.5f), glow);
            var tg = new GameObject("Texto"); tg.transform.SetParent(s.transform, false); tg.transform.localPosition = new Vector3(0, 0, 0.62f); tg.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var t = tg.AddComponent<TextMeshPro>(); t.text = string.Join("\n", word.Replace(" ", "·").ToCharArray()); if (font != null) t.fontSharedMaterial = font;
            t.color = ns % 2 == 0 ? new Color(1f, 0.3f, 0.75f) : new Color(0.3f, 0.95f, 1f); t.fontStyle = FontStyles.Bold; t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true; t.fontSizeMin = 10f; t.fontSizeMax = 900f; t.lineSpacing = -22f; t.rectTransform.sizeDelta = new Vector2(sw * 0.9f, sh * 0.96f);
            t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ns++;
        }
        log.Append($"{nb} torres, {ns} carteles · ");

        // ------------------------------------------------ rueda de la fortuna colosal (esquina noroeste)
        Vector3 wp = Vector3.zero; bool found = false;
        foreach (var cand in new[] { new Vector2(168f, 285f), new Vector2(160f, 300f), new Vector2(175f, 270f), new Vector2(150f, 300f) })
        {
            var p = center + new Vector3(Mathf.Cos(cand.x * Mathf.Deg2Rad) * cand.y, 0, Mathf.Sin(cand.x * Mathf.Deg2Rad) * cand.y);
            if (Physics.Raycast(p + Vector3.up * 600f, Vector3.down, out var h, 900f, ~0, QueryTriggerInteraction.Ignore) && h.collider.name.StartsWith("Terreno")) { wp = h.point; found = true; break; }
        }
        if (found)
        {
            float rad = 75f;
            var fw = new GameObject("Rueda_Fortuna"); fw.transform.SetParent(root.transform, false); fw.transform.position = wp + Vector3.up * (rad + 12f);
            Vector3 toC = center - fw.transform.position; toC.y = 0; fw.transform.rotation = Quaternion.LookRotation(toC.normalized, Vector3.up);
            var hull = hulls[0];
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
                Box(fw.transform, "Pata", new Vector3(sx * 24f, -(rad + 12f) * 0.5f, sz * 7f), new Vector3(4f, rad + 26f, 4f), hull, new Vector3(0, 0, sx * 16f));
            Box(fw.transform, "Eje", Vector3.zero, new Vector3(9f, 9f, 18f), hull);
            var wheel = new GameObject("Rueda"); wheel.transform.SetParent(fw.transform, false);
            int seg = 48;
            for (int k = 0; k < seg; k++)
            {
                float a = k / (float)seg * Mathf.PI * 2f; float len = 2f * Mathf.PI * rad / seg + 0.4f;
                var pos = new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad, 0);
                foreach (float z in new[] { -3.5f, 3.5f }) Box(wheel.transform, "Aro", pos + Vector3.forward * z, new Vector3(1.6f, len, 1.6f), glows[k % 2], new Vector3(0, 0, a * Mathf.Rad2Deg));
                var pin = new Vector3(Mathf.Cos(a) * rad * 0.62f, Mathf.Sin(a) * rad * 0.62f, 0);
                if (k % 4 == 0) Box(wheel.transform, "AroInt", pin, new Vector3(1f, 2f * Mathf.PI * rad * 0.62f / 12f + 0.3f, 1f), glows[2], new Vector3(0, 0, a * Mathf.Rad2Deg));
                if (k % 3 == 0) Box(wheel.transform, "Rayo", pos * 0.5f, new Vector3(0.9f, rad, 0.9f), k % 6 == 0 ? glows[0] : glows[1], new Vector3(0, 0, a * Mathf.Rad2Deg - 90f));
            }
            Box(wheel.transform, "Centro", Vector3.zero, new Vector3(16f, 16f, 2f), glows[0], new Vector3(90, 0, 0), PrimitiveType.Cylinder);
            var cabs = new List<Transform>();
            for (int k = 0; k < 16; k++)
            {
                float a = k / 16f * Mathf.PI * 2f;
                var c = new GameObject("Cabina_" + k); c.transform.SetParent(wheel.transform, false); c.transform.localPosition = new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad, 0);
                Box(c.transform, "Cuerpo", new Vector3(0, -5f, 0), new Vector3(7f, 6f, 6f), hulls[1], null, PrimitiveType.Sphere);
                Box(c.transform, "Ventana", new Vector3(0, -4.6f, 0), new Vector3(7.15f, 1.6f, 6.15f), win, null, PrimitiveType.Sphere);
                Box(c.transform, "Brazo", new Vector3(0, -1.2f, 0), new Vector3(0.5f, 2.6f, 0.5f), hull);
                Box(c.transform, "Luz", new Vector3(0, -8.2f, 0), new Vector3(3f, 0.4f, 3f), glows[k % 4]);
                cabs.Add(c.transform);
            }
            var bw = UdonSharpUndo.AddComponent<BMWheel>(fw);
            bw.wheel = wheel.transform; bw.cabins = cabs.ToArray(); UdonSharpEditorUtility.CopyProxyToUdon(bw);
            log.Append($"rueda de {rad * 2f:F0} m en {fw.transform.position.ToString("F0")}");
        }
        else log.Append("SIN LUGAR PARA LA RUEDA");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        return log.ToString();
    }
}
