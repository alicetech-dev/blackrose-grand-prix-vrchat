// BIMBOLAND 2049 — CIUDAD v2 (pedido 2026-11-17): abrir espacio entre los edificios para la ampliación del circuito a la zona
// urbana y pulir las torres. Avenida Principal RECTA (z = 280, x −190..150) sobre la franja casi plana de las colinas del norte:
// ahí va la recta del salto con hidrógeno (futuro) y, encima, el viaducto del maglev. La colina del este (x > 155, 70 m) queda
// para el túnel que entra por debajo de los edificios. La zona de la rueda (oeste) queda libre para la vuelta.
// Menú: Bimbo Mansion > Rebuild Ciudad v2. Idempotente: regenera City_v2; DESACTIVA City_v1/Edificios (no borra; la rueda sigue).
// Respaldo del terreno antes de aplanar: Assets/BimboMansion/Exterior/backup_terreno/*.asset (se hace una sola vez).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;

public static class BuildCiudad
{
    const string MatDir = "Assets/BimboMansion/Materials/Ciudad";
    // ---- geometría de la avenida (mundo)
    public const float AvZ = 280f, AvX0 = -190f, AvX1 = 150f, AvY = 45f, RoadHalf = 11f, WalkHalf = 17f, Front = 21f;
    public static bool InCorridor(Vector3 p, float margin = 0f) =>
        p.x > AvX0 - 12f - margin && p.x < AvX1 + 8f + margin && Mathf.Abs(p.z - AvZ) < Front + margin;
    // zona libre de la vuelta junto a la rueda (oeste) y bajada hacia la pista
    public static bool InLoopZone(Vector3 p) => (new Vector2(p.x + 228f, p.z - 205f)).magnitude < 62f;

    [MenuItem("Bimbo Mansion/Rebuild Ciudad v2")]
    public static void Menu() { Debug.Log(Build()); }

    static Material Glow(string name, Color e)
    {
        var m = BuildExterior.LoadOrCreate(MatDir + "/" + name + ".mat", "Standard");
        m.color = Color.black; m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", e); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.enableInstancing = true;
        EditorUtility.SetDirty(m); return m;
    }
    static Material Solid(string name, string hex, float metal, float smooth)
    {
        var m = BuildExterior.LoadOrCreate(MatDir + "/" + name + ".mat", "Standard");
        ColorUtility.TryParseHtmlString(hex, out var c); m.color = c; m.SetFloat("_Metallic", metal); m.SetFloat("_Glossiness", smooth); m.enableInstancing = true;
        EditorUtility.SetDirty(m); return m;
    }
    static GameObject Box(Transform p, string n, Vector3 lp, Vector3 s, Material m, bool col = false)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localScale = s;
        if (!col) Object.DestroyImmediate(g.GetComponent<Collider>());
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        return g;
    }

    // ------------------------------------------------------------------ terreno: aplanar la avenida (con respaldo)
    static string Flatten()
    {
        var t = Terrain.activeTerrains;
        foreach (var ter in t)
        {
            if (!ter.name.StartsWith("Terreno")) continue;
            var td = ter.terrainData; string path = AssetDatabase.GetAssetPath(td);
            string bdir = "Assets/BimboMansion/Exterior/backup_terreno"; BuildExterior.EnsureDir(bdir);
            string bp = bdir + "/" + System.IO.Path.GetFileNameWithoutExtension(path) + "_antes_ciudad_v2.asset";
            if (!string.IsNullOrEmpty(path) && AssetDatabase.LoadAssetAtPath<TerrainData>(bp) == null) AssetDatabase.CopyAsset(path, bp);
            int res = td.heightmapResolution; var h = td.GetHeights(0, 0, res, res);
            Vector3 o = ter.transform.position, sz = td.size; int n = 0;
            float target = (AvY - o.y) / sz.y;
            for (int j = 0; j < res; j++)
                for (int i = 0; i < res; i++)
                {
                    float x = o.x + i / (float)(res - 1) * sz.x, z = o.z + j / (float)(res - 1) * sz.z;
                    // distancia al rectángulo de la avenida (núcleo plano + borde suave de 16 m)
                    float dx = Mathf.Max(AvX0 - 14f - x, 0, x - (AvX1 + 6f)), dz = Mathf.Max(Mathf.Abs(z - AvZ) - (Front + 6f), 0);
                    float d = Mathf.Sqrt(dx * dx + dz * dz); if (d > 16f) continue;
                    float w = 1f - Mathf.SmoothStep(0, 1, d / 16f);
                    h[j, i] = Mathf.Lerp(h[j, i], target, w); n++;
                }
            td.SetHeights(0, 0, h); ter.Flush();
            return $"terreno aplanado ({n} celdas, respaldo {bp}) · ";
        }
        return "SIN TERRENO · ";
    }

    // ------------------------------------------------------------------ torre pulida
    class Kit { public Material[] hulls, grids, edges, caps; public Material win, store, signBack, chrome, dome; public TMP_FontAsset font; public Material fontMat; public Material[] tv; }
    static int towers, signs;
    static void Tower(Transform parent, Kit k, Vector3 basePos, Vector3 face, float w, float d, float ht, System.Random rnd, string word, bool screen)
    {
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        var g = new GameObject("Torre_" + towers); g.transform.SetParent(parent, false); g.transform.position = basePos;
        g.transform.rotation = Quaternion.LookRotation(new Vector3(face.x, 0, face.z).normalized, Vector3.up);   // +z local = fachada principal
        var T = g.transform; int style = rnd.Next(4);
        var hull = k.hulls[rnd.Next(k.hulls.Length)]; var grid = k.grids[rnd.Next(k.grids.Length)]; var edge = k.edges[rnd.Next(k.edges.Length)]; var cap = k.caps[rnd.Next(k.caps.Length)];
        // podio con locales
        float pod = 9f;
        Box(T, "Podio", new Vector3(0, pod / 2 - 2f, 0), new Vector3(w + 4f, pod + 4f, d + 4f), hull, true);
        Box(T, "Vitrinas", new Vector3(0, 2.2f, (d + 4f) / 2 + 0.05f), new Vector3(w + 3f, 3.2f, 0.1f), k.store);
        Box(T, "Marquesina", new Vector3(0, 4.3f, (d + 4f) / 2 + 1.2f), new Vector3(w + 3.5f, 0.35f, 2.4f), hull);
        Box(T, "Marquesina_Neon", new Vector3(0, 4.1f, (d + 4f) / 2 + 2.4f), new Vector3(w + 3.5f, 0.18f, 0.12f), edge);
        // cuerpos escalonados
        int tiers = style == 0 ? 1 : (style == 3 ? 3 : 2); float y = pod, tw = w, td = d, remaining = ht - pod;
        for (int t = 0; t < tiers; t++)
        {
            float th = t == tiers - 1 ? remaining : remaining * R(0.45f, 0.6f); remaining -= th;
            Box(T, "Cuerpo_" + t, new Vector3(0, y + th / 2, 0), new Vector3(tw, th, td), grid);
            foreach (var (sx, sz) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) })   // aristas neón
                Box(T, "Arista_" + t, new Vector3(sx * tw / 2, y + th / 2, sz * td / 2), new Vector3(0.45f, th, 0.45f), edge);
            Box(T, "Cornisa_" + t, new Vector3(0, y + th, 0), new Vector3(tw + 0.6f, 0.5f, td + 0.6f), t == tiers - 1 ? cap : edge);
            y += th; tw *= R(0.68f, 0.82f); td *= R(0.68f, 0.82f);
        }
        // remate
        if (style == 1) { var dm = GameObject.CreatePrimitive(PrimitiveType.Sphere); dm.name = "Domo"; Object.DestroyImmediate(dm.GetComponent<Collider>()); dm.transform.SetParent(T, false); dm.transform.localPosition = new Vector3(0, y, 0); dm.transform.localScale = new Vector3(tw * 1.1f, tw * 0.8f, tw * 1.1f); dm.GetComponent<Renderer>().sharedMaterial = k.dome; }
        else if (style == 2) { Box(T, "Aguja", new Vector3(0, y + ht * 0.12f, 0), new Vector3(0.9f, ht * 0.24f, 0.9f), cap); Box(T, "Aguja_Luz", new Vector3(0, y + ht * 0.245f, 0), new Vector3(1.6f, 1.6f, 1.6f), k.edges[0]); }
        else { Box(T, "Corona", new Vector3(0, y + 1.5f, 0), new Vector3(tw * 0.9f, 3f, td * 0.9f), cap); Box(T, "Helipuerto", new Vector3(0, y + 3.1f, 0), new Vector3(tw * 0.6f, 0.2f, tw * 0.6f), k.chrome); }
        // pantalla LED hacia la avenida
        if (screen && ht > 40f)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "Pantalla"; Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(T, false); float sw = Mathf.Min(w * 0.8f, 22f), sh = sw * 0.56f;
            q.transform.localPosition = new Vector3(0, pod + 6f + sh / 2, d / 2 + 0.25f); q.transform.localRotation = Quaternion.Euler(0, 180, 0); q.transform.localScale = new Vector3(sw, sh, 1);
            q.GetComponent<Renderer>().sharedMaterial = k.tv[rnd.Next(k.tv.Length)];
        }
        // cartel vertical tipo Tokio
        if (!string.IsNullOrEmpty(word))
        {
            float sh = Mathf.Min((ht - pod) * 0.6f, word.Length * 5.5f), sw = sh / word.Length * 1.15f;
            var s = new GameObject("Cartel"); s.transform.SetParent(T, false); s.transform.localPosition = new Vector3(w / 2 + sw * 0.5f + 0.4f, pod + 4f + sh / 2, d / 2 - sw * 0.5f);
            Box(s.transform, "Fondo", Vector3.zero, new Vector3(sw, sh, sw * 0.4f), k.signBack);
            Box(s.transform, "Marco_I", new Vector3(0, 0, sw * 0.21f), new Vector3(sw + 0.3f, sh + 0.3f, 0.12f), edge);
            var tg = new GameObject("Texto"); tg.transform.SetParent(s.transform, false); tg.transform.localPosition = new Vector3(0, 0, sw * 0.23f); tg.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var t = tg.AddComponent<TextMeshPro>(); t.text = string.Join("\n", word.Replace(" ", "·").ToCharArray()); if (k.fontMat != null) t.fontSharedMaterial = k.fontMat;
            t.color = signs % 2 == 0 ? new Color(1f, 0.3f, 0.75f) : new Color(0.3f, 0.95f, 1f); t.fontStyle = FontStyles.Bold; t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true; t.fontSizeMin = 8f; t.fontSizeMax = 900f; t.lineSpacing = -22f; t.rectTransform.sizeDelta = new Vector2(sw * 0.9f, sh * 0.96f);
            t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            signs++;
        }
        towers++;
    }

    static float Ground(float x, float z)
    {
        if (Physics.Raycast(new Vector3(x, 800, z), Vector3.down, out var h, 1600f, ~0, QueryTriggerInteraction.Ignore) && h.collider.name.StartsWith("Terreno")) return h.point.y;
        return float.NaN;
    }

    public static string Build()
    {
        BuildExterior.EnsureDir(MatDir);
        var log = new System.Text.StringBuilder("[Ciudad v2] ");
        var oldE = GameObject.Find("City_v1/Edificios"); if (oldE != null && oldE.activeSelf) { oldE.SetActive(false); log.Append("City_v1/Edificios DESACTIVADO · "); }
        var old = GameObject.Find("City_v2"); if (old != null) Object.DestroyImmediate(old);
        log.Append(Flatten());
        Physics.SyncTransforms();
        var root = new GameObject("City_v2"); var R = root.transform;

        var k = new Kit
        {
            hulls = new[] { Solid("Torre_Casco_A", "#0C0A14", 0.3f, 0.7f), Solid("Torre_Casco_B", "#120A1C", 0.3f, 0.7f) },
            grids = new[] {
                Theme2049.GridAt(MatDir + "/Fachada_Ventanas_Oro.mat", "#06040C", 0.85f, "#FFC44D", "#FF2EA6", 3f, 0f, 0.05f, 0.75f, 1f, 0f, 3.6f),
                Theme2049.GridAt(MatDir + "/Fachada_Ventanas_Cian.mat", "#05060E", 0.85f, "#3FE8FF", "#B44BFF", 2.5f, 0f, 0.05f, 0.7f, 1f, 0f, 3.4f),
                Theme2049.GridAt(MatDir + "/Fachada_Ventanas_Rosa.mat", "#08040C", 0.85f, "#FF5FC8", "#3FE8FF", 3.2f, 0f, 0.045f, 0.7f, 1f, 0f, 3.8f) },
            edges = new[] { Glow("Arista_Oro", new Color(3f, 2.2f, 0.4f)), Glow("Arista_Cian", new Color(0.3f, 2.4f, 3.2f)), Glow("Arista_Rosa", new Color(3.2f, 0.35f, 1.8f)) },
            caps = new[] { Glow("Corona_Rosa", new Color(3.4f, 0.4f, 2.0f)), Glow("Corona_Violeta", new Color(1.6f, 0.5f, 3.4f)) },
            store = Glow("Vitrina", new Color(0.9f, 0.25f, 1.3f)), signBack = Solid("Cartel_Fondo", "#05020A", 0.2f, 0.6f), chrome = Solid("Cromo", "#CFCFE0", 1f, 0.9f),
            dome = Theme2049.GridAt(MatDir + "/Domo_Malla.mat", "#04030A", 0.9f, "#3FF3FF", "#FF2EA6", 2f, 4f, 0.05f, 0.9f, 1f, 1f),
            fontMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Theme2049/TMP_Cartel_Neon.mat"),
        };
        var tvs = new List<Material>();
        foreach (var (mode, seed) in new[] { (0, 1), (3, 2), (4, 3), (0, 4), (3, 5) })
        {
            var m = BuildExterior.LoadOrCreate(MatDir + "/Pantalla_m" + mode + "_s" + seed + ".mat", "BimboMansion/TVScreen");
            m.SetFloat("_Mode", mode); m.SetFloat("_Seed", seed * 1.37f); m.SetFloat("_Aspect", 1.78f); m.SetFloat("_Bright", 2f); EditorUtility.SetDirty(m); tvs.Add(m);
        }
        k.tv = tvs.ToArray();
        string[] words = { "RAMEN", "SUSHI", "TOKYO 2049", "KARAOKE", "NEON BAR", "BLACKROSE", "PACHINKO", "MOTHER AI", "SAKE", "DUMPLINGS", "CYBER CAFE", "NOODLES 24H", "CAPSULE HOTEL", "ARCADE", "BIMBO TV", "MAGLEV" };
        var rnd = new System.Random(20491117); towers = 0; signs = 0;
        float Rn(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        // -------- AVENIDA PRINCIPAL: calzada + veredas + carriles neón (aquí irá la ampliación de la pista)
        var av = new GameObject("Avenida_Principal").transform; av.SetParent(R, false);
        float L = AvX1 - AvX0, cx = (AvX0 + AvX1) / 2;
        var asphalt = Theme2049.GridAt(MatDir + "/Avenida_Asfalto.mat", "#08060F", 0.8f, "#3A2A88", "#FF2EA6", 6f, 4f, 0.02f, 0.45f, 0.4f, 0f);
        var walk = Theme2049.GridAt(MatDir + "/Vereda.mat", "#0C0816", 0.7f, "#3FE8FF", "#3FE8FF", 1.5f, 0f, 0.03f, 0.35f, 0.4f, 0f);
        Box(av, "Calzada", new Vector3(cx, AvY - 0.2f, AvZ), new Vector3(L + 16f, 0.5f, RoadHalf * 2), asphalt, true);
        foreach (int s in new[] { -1, 1 })
        {
            Box(av, "Vereda", new Vector3(cx, AvY, AvZ + s * (RoadHalf + 3f)), new Vector3(L + 16f, 0.5f, 6f), walk, true);
            Box(av, "Cordon_Neon", new Vector3(cx, AvY + 0.27f, AvZ + s * RoadHalf), new Vector3(L + 16f, 0.08f, 0.25f), k.edges[2]);
            Box(av, "Linea_Borde", new Vector3(cx, AvY + 0.06f, AvZ + s * (RoadHalf - 0.8f)), new Vector3(L + 16f, 0.02f, 0.3f), k.edges[2]);
        }
        for (float x = AvX0; x < AvX1; x += 12f) Box(av, "Linea_Central", new Vector3(x + 3f, AvY + 0.06f, AvZ), new Vector3(6f, 0.02f, 0.3f), k.edges[1]);
        // faroles de vereda
        for (float x = AvX0 + 6f; x < AvX1; x += 24f)
            foreach (int s in new[] { -1, 1 })
            {
                var f = new GameObject("Farol").transform; f.SetParent(av, false); f.position = new Vector3(x, AvY, AvZ + s * (RoadHalf + 1.2f));
                Box(f, "Poste", new Vector3(0, 4f, 0), new Vector3(0.25f, 8f, 0.25f), k.chrome);
                Box(f, "Brazo", new Vector3(0, 8f, -s * 1.4f), new Vector3(0.2f, 0.2f, 2.8f), k.chrome);
                Box(f, "Luz", new Vector3(0, 7.85f, -s * 2.6f), new Vector3(0.6f, 0.15f, 1.2f), k.edges[(int)(x / 24f + 10) % 3]);
            }
        Text3D(av, "Cartel_Avenida", new Vector3(AvX0 + 2f, AvY + 9f, AvZ), Quaternion.LookRotation(Vector3.left), "<color=#FF3FB0>AV.</color> BLACKROSE <color=#3FE8FF>2049</color>", 4f, k.fontMat);

        // -------- torres que flanquean la avenida (fachada hacia la calle) — dos filas a cada lado
        int idx = 0;
        foreach (int side in new[] { 1, -1 })
            for (int row = 0; row < 2; row++)
            {
                float x = AvX0 + Rn(0, 6f);
                while (x < AvX1 - 6f)
                {
                    float w = Rn(16f, 30f), d = Rn(16f, 26f), ht = Rn(48f, 110f) + (rnd.NextDouble() < 0.15 ? 60f : 0f);
                    if (row == 1) ht += 25f;
                    float z = AvZ + side * (Front + 2f + d / 2 + row * 36f + (row == 1 ? Rn(0, 6f) : 0));
                    Vector3 c = new Vector3(x + w / 2, 0, z);
                    float gy = Ground(c.x, c.z);
                    if (!float.IsNaN(gy) && !InLoopZone(c))
                    {
                        gy = row == 0 ? AvY : gy;
                        bool scr = row == 0 && rnd.NextDouble() < 0.45;
                        string word = rnd.NextDouble() < 0.4 ? words[idx % words.Length] : null;
                        Tower(R, k, new Vector3(c.x, gy - 2f, c.z), new Vector3(0, 0, -side), w, d, ht, rnd, word, scr); idx++;
                    }
                    x += w + Rn(5f, 11f);
                }
            }
        // -------- barrio interior (entre la pista y la avenida, "el otro lado"): torres medianas dispersas
        for (int i = 0; i < 26; i++)
        {
            float ang = Mathf.Lerp(40f, 140f, i / 25f) + Rn(-2f, 2f); float rad = Rn(175f, 222f);
            var c = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * rad, 0, 20f + Mathf.Sin(ang * Mathf.Deg2Rad) * rad);
            if (InCorridor(c, 10f) || InLoopZone(c)) continue;
            float gy = Ground(c.x, c.z); if (float.IsNaN(gy) || gy < 4f) continue;   // no sobre la pista ni la llanura
            Vector3 face = new Vector3(0, 0, 20f) - c;
            Tower(R, k, new Vector3(c.x, gy - 2f, c.z), face, Rn(14f, 24f), Rn(14f, 22f), Rn(32f, 70f), rnd, rnd.NextDouble() < 0.3 ? words[(idx++) % words.Length] : null, rnd.NextDouble() < 0.3);
        }
        log.Append($"{towers} torres nuevas ({signs} carteles) · avenida {L:0} m a y={AvY} · ");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        return log.ToString();
    }

    static void Text3D(Transform p, string n, Vector3 pos, Quaternion rot, string text, float size, Material fm)
    {
        var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.SetPositionAndRotation(pos, rot);
        var t = g.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = size * 10f; t.alignment = TextAlignmentOptions.Center; t.enableWordWrapping = false; t.rectTransform.sizeDelta = new Vector2(40, 6);
        if (fm != null) t.fontSharedMaterial = fm; t.fontStyle = FontStyles.Bold | FontStyles.Italic;
    }
}
