// Etapa 3, paso 1 — la casa deja de verse "poligonal y cuadrada":
//  · cilindros de 20 lados -> 72 lados (torres, piscina, domo, muebles redondos)
//  · cajas -> cajas con bordes biselados (radio según tamaño: muebles 6 cm, muros 2,5 cm)
//  · materiales reales: mármol pulido triplanar, perla, lacas rosa/negra, cromo, vidrio, neones emisivos separados
//  · reflection probes con proyección de caja por sala (los pisos de mármol reflejan la sala)
// Menú: Bimbo Mansion > Rebuild Interior (paso 1). Idempotente: solo cambia mallas y materiales de los renderers
// (no mueve, no borra objetos ni colliders) y regenera "Interior_Probes".
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static class BuildInterior
{
    const string MatDir = "Assets/BimboMansion/Materials/Interior";
    const string MeshDir = "Assets/BimboMansion/Architecture/Rounded";
    const string PH = "Assets/BimboMansion/Textures/PolyHaven/";
    const string GrayboxRoot = "BimboMansion_Graybox";

    static readonly Regex Emissive = new Regex(@"^(PoolLight|EntryNeon|Crown|InfinityEdge|OpsScreen|Mon_|Portal_|Pasarela_LED|Track_LED|Core$|NeuralSphere|Orbit_|Puente_ArcoNeon|HoloMap|DanceFloor|Heli_H|StartFinishLine|Marina_Faro)");

    [MenuItem("Bimbo Mansion/Rebuild Interior (paso 1)")]
    public static void Menu() { Debug.Log(Build()); }

    public static string Build()
    {
        BuildExterior.EnsureDir(MatDir); BuildExterior.EnsureDir(MeshDir);
        var log = new System.Text.StringBuilder("[Interior] ");
        var mats = Materials();
        int nm = 0, ne = 0;
        foreach (var r in Object.FindObjectsOfType<MeshRenderer>(true))
        {
            var sm = r.sharedMaterials; bool ch = false;
            for (int k = 0; k < sm.Length; k++)
            {
                if (sm[k] == null) continue;
                string key = sm[k].name;
                if (key == "GB_Pink" || key == "GB_Cyan" || key == "M_PinkLacquer" || key == "M_CyanSatin")
                {
                    bool pink = key.Contains("Pink");
                    bool glow = Emissive.IsMatch(r.gameObject.name);
                    key = glow ? (pink ? "Neon_Pink" : "Neon_Cyan") : (pink ? "GB_Pink" : "GB_Cyan");
                    if (glow) ne++;
                }
                if (mats.TryGetValue(key, out var m) && sm[k] != m) { sm[k] = m; ch = true; }
            }
            if (ch) { r.sharedMaterials = sm; nm++; }
        }
        log.Append($"{nm} renderers con material nuevo ({ne} neones) · ");

        var gb = GameObject.Find(GrayboxRoot);
        var cyl = SmoothCylinder();
        int nc = 0, nb = 0; var cache = new Dictionary<string, Mesh>();
        foreach (var mf in gb.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = mf.sharedMesh; if (mesh == null) continue;
            if (mesh.name == "Cylinder") { mf.sharedMesh = cyl; nc++; }
            else if (mesh.name == "Cube" || mesh.name.StartsWith("RBox_"))
            {
                Vector3 s = mf.transform.lossyScale; s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                float mn = Mathf.Min(s.x, Mathf.Min(s.y, s.z)), mx = Mathf.Max(s.x, Mathf.Max(s.y, s.z));
                float rad = Mathf.Min(mx < 6f ? 0.06f : 0.025f, 0.3f * mn);
                if (rad < 0.004f) continue;
                string key = $"RBox_{s.x:0.###}x{s.y:0.###}x{s.z:0.###}_r{rad:0.###}".Replace(',', '.');
                if (!cache.TryGetValue(key, out var rb))
                {
                    string p = MeshDir + "/" + key + ".asset";
                    rb = AssetDatabase.LoadAssetAtPath<Mesh>(p);
                    if (rb == null) { rb = RoundedBox(s, rad); rb.name = key; AssetDatabase.CreateAsset(rb, p); }
                    cache[key] = rb;
                }
                if (mf.sharedMesh != rb) { mf.sharedMesh = rb; nb++; }
            }
        }
        log.Append($"{nc} cilindros suavizados, {nb} cajas biseladas ({cache.Count} mallas) · ");

        log.Append(BuildProbes());
        var scene = gb.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    // ---------------- materiales ----------------
    static Dictionary<string, Material> Materials()
    {
        var d = new Dictionary<string, Material>();
        Material Std(string name, string hex, float smooth, float metal = 0)
        {
            var m = BuildExterior.LoadOrCreate(MatDir + "/" + name + ".mat", "Standard");
            ColorUtility.TryParseHtmlString(hex, out var c);
            m.color = c; m.SetFloat("_Glossiness", smooth); m.SetFloat("_Metallic", metal);
            return m;
        }
        Material Neon(string name, string hex, float intensity)
        {
            var m = Std(name, hex, 0.6f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", m.color * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            return m;
        }
        foreach (var id in new[] { "marble_01" })
        {
            var ni = (TextureImporter)AssetImporter.GetAtPath(PH + id + "_normal.png");
            if (ni != null && ni.textureType != TextureImporterType.NormalMap) { ni.textureType = TextureImporterType.NormalMap; ni.SaveAndReimport(); }
        }
        // BIMBOLAND 2049 (pedido 2026-11-09: "parece castillo"): nada de mármol; negro brillante con cuadrícula neón.
        // El asset sigue llamándose M_MarbleFloor para no perder las referencias de la escena.
        Material Grid(string name, string baseHex, float gloss, string gridHex, string majorHex, float cell, float major, float line, float inten, float wall, float ceil, float cellY = -1, string veinHex = null)
        {
            var g = BuildExterior.LoadOrCreate(MatDir + "/" + name + ".mat", "BimboMansion/NeonGrid");
            ColorUtility.TryParseHtmlString(baseHex, out var bc); ColorUtility.TryParseHtmlString(gridHex, out var gc0); ColorUtility.TryParseHtmlString(majorHex, out var mc0);
            g.SetColor("_Color", bc); g.SetFloat("_Glossiness", gloss); g.SetFloat("_Metallic", 0.1f);
            g.SetColor("_GridColor", gc0); g.SetColor("_MajorColor", mc0);
            g.SetFloat("_Cell", cell); g.SetFloat("_Major", major); g.SetFloat("_Line", line); g.SetFloat("_Intensity", inten);
            g.SetFloat("_WallFactor", wall); g.SetFloat("_CeilFactor", ceil);
            g.SetFloat("_CellY", cellY > 0 ? cellY : cell);
            if (veinHex != null)
            {
                ColorUtility.TryParseHtmlString(veinHex, out var vc); g.SetColor("_VeinColor", vc);
                g.SetTexture("_VeinTex", AssetDatabase.LoadAssetAtPath<Texture2D>(PH + "marble_white_albedo.jpg"));
                g.SetFloat("_VeinScale", 2.5f); g.SetFloat("_VeinSharp", 3f);
            }
            else g.SetColor("_VeinColor", new Color(0, 0, 0, 0));
            g.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            return g;
        }
        var floor = Grid("M_MarbleFloor", "#06050C", 0.95f, "#4A3BFF", "#FF2EA6", 1.2f, 0f, 0.008f, 0.12f, 0.2f, 0f, -1, "#6A64A8FF");   // mármol negro con vetas y juntas índigo
        var wall = Grid("M_PearlWall", "#22243C", 0.55f, "#2FA8FF", "#2FA8FF", 1.6f, 0f, 0.01f, 0.1f, 1f, 0f, 0.9f);   // paneles azul noche / gunmetal con juntas cian tenues
        Grid("M_SynthGrid", "#07050B", 0.9f, "#FF2EA6", "#3FF3FF", 1f, 4f, 0.025f, 1.1f, 0.15f, 0f);   // exterior synthwave (lo asigna BuildFacades.Neon)

        var glass = Std("M_Glass", "#B8B0FF", 0.97f);
        var gc = glass.color; gc.a = 0.14f; glass.color = gc;
        glass.SetFloat("_Mode", 3);
        glass.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        glass.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        glass.SetInt("_ZWrite", 0);
        glass.DisableKeyword("_ALPHATEST_ON"); glass.DisableKeyword("_ALPHABLEND_ON"); glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        glass.renderQueue = 3000;

        d["GB_Floor"] = floor; d["M_MarbleFloor"] = floor;
        d["GB_Wall"] = wall;
        d["GB_Pink"] = Std("M_PinkLacquer", "#FF4FB8", 0.82f);
        d["GB_Barbie"] = Std("M_BarbieLacquer", "#E0218A", 0.82f);
        d["GB_Dark"] = Std("M_BlackLacquer", "#0C0A0D", 0.92f);
        d["GB_Blackrose"] = Std("M_BlackroseVelvet", "#7A1033", 0.38f);
        d["GB_Chrome"] = Std("M_Chrome", "#E8E8F0", 0.95f, 1f);
        d["GB_Lavender"] = Std("M_LavenderSatin", "#A24BFF", 0.7f);
        d["GB_Cyan"] = Std("M_CyanSatin", "#34D6E0", 0.6f);
        d["GB_Glass"] = glass;
        d["Neon_Pink"] = Neon("Neon_Pink", "#FF2EA6", 4.5f);
        d["Neon_Cyan"] = Neon("Neon_Cyan", "#3FF3FF", 4.5f);
        // los M_* se mapean a sí mismos (idempotencia)
        foreach (var m in new List<Material>(d.Values)) d[m.name] = m;
        return d;
    }

    // ---------------- mallas ----------------
    static Mesh SmoothCylinder()
    {
        string p = MeshDir + "/Cyl72.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(p);
        if (m != null) return m;
        const int N = 72; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        // costado (misma medida que el primitivo de Unity: radio 0,5, alto 2)
        for (int i = 0; i <= N; i++)
        {
            float a = i * Mathf.PI * 2 / N; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            v.Add(d * 0.5f + Vector3.down); n.Add(d); uv.Add(new Vector2(i / (float)N, 0));
            v.Add(d * 0.5f + Vector3.up); n.Add(d); uv.Add(new Vector2(i / (float)N, 1));
        }
        for (int i = 0; i < N; i++) { int a = i * 2; t.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); }
        foreach (int sg in new[] { 1, -1 })
        {
            int c = v.Count; v.Add(Vector3.up * sg); n.Add(Vector3.up * sg); uv.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i <= N; i++)
            {
                float a = i * Mathf.PI * 2 / N; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(d * 0.5f + Vector3.up * sg); n.Add(Vector3.up * sg); uv.Add(new Vector2(0.5f + d.x * 0.5f, 0.5f + d.z * 0.5f));
            }
            for (int i = 0; i < N; i++)
                if (sg > 0) t.AddRange(new[] { c, c + 2 + i, c + 1 + i }); else t.AddRange(new[] { c, c + 1 + i, c + 2 + i });
        }
        m = new Mesh { name = "Cyl72" };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents();
        Unwrapping.GenerateSecondaryUVSet(m);
        AssetDatabase.CreateAsset(m, p);
        return m;
    }

    // Caja unitaria (−0,5..0,5) cuyos bordes, una vez escalada por "s", quedan redondeados con radio "r" en metros.
    static Mesh RoundedBox(Vector3 s, float r)
    {
        const int seg = 3;
        Vector3 h = s * 0.5f;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        var wp = new List<Vector3>();   // posiciones en metros, para orientar los triángulos
        float[] Coords(float half)
        {
            var c = new List<float>();
            float rr = Mathf.Min(r, half * 0.999f);
            for (int k = 0; k <= seg; k++) c.Add(-half + rr * k / seg);
            for (int k = 0; k <= seg; k++) c.Add(half - rr + rr * k / seg);
            return c.ToArray();
        }
        var axes = new[] { Coords(h.x), Coords(h.y), Coords(h.z) };
        // 6 caras: (eje normal, signo)
        for (int ax = 0; ax < 3; ax++)
            foreach (int sg in new[] { 1, -1 })
            {
                int a1 = (ax + 1) % 3, a2 = (ax + 2) % 3;
                var A = axes[a1]; var B = axes[a2]; int baseIdx = v.Count;
                var faceN = Vector3.zero; faceN[ax] = sg;
                for (int j = 0; j < B.Length; j++)
                    for (int i = 0; i < A.Length; i++)
                    {
                        var p = Vector3.zero; p[ax] = sg * h[ax]; p[a1] = A[i]; p[a2] = B[j];
                        var inner = new Vector3(Mathf.Clamp(p.x, -h.x + r, h.x - r), Mathf.Clamp(p.y, -h.y + r, h.y - r), Mathf.Clamp(p.z, -h.z + r, h.z - r));
                        var dir = p - inner; if (dir.sqrMagnitude < 1e-12f) { dir = Vector3.zero; dir[ax] = sg; }
                        dir.Normalize();
                        var q = inner + dir * r;
                        v.Add(new Vector3(q.x / s.x, q.y / s.y, q.z / s.z)); wp.Add(q);
                        n.Add(new Vector3(dir.x * s.x, dir.y * s.y, dir.z * s.z).normalized);  // normal local para escala no uniforme
                        uv.Add(new Vector2((A[i] + h[a1]) / s[a1], (B[j] + h[a2]) / s[a2]));
                    }
                int W = A.Length;
                for (int j = 0; j < B.Length - 1; j++)
                    for (int i = 0; i < W - 1; i++)
                    {
                        int a = baseIdx + j * W + i, b = a + 1, c = a + W, d = c + 1;
                        AddTri(t, wp, a, c, b, faceN); AddTri(t, wp, b, c, d, faceN);
                    }
            }
        var m = new Mesh();
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents();
        Unwrapping.GenerateSecondaryUVSet(m);
        return m;
    }

    // Unity: cara frontal si cross(v1 - v0, v2 - v0) apunta hacia afuera
    static void AddTri(List<int> t, List<Vector3> p, int a, int b, int c, Vector3 outward)
    {
        var cr = Vector3.Cross(p[b] - p[a], p[c] - p[a]);
        if (cr.sqrMagnitude < 1e-14f) return;               // triángulo degenerado (esquina colapsada)
        if (Vector3.Dot(cr, outward) >= 0) t.AddRange(new[] { a, b, c }); else t.AddRange(new[] { a, c, b });
    }

    // ---------------- reflection probes ----------------
    static string BuildProbes()
    {
        var old = GameObject.Find("Interior_Probes"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Interior_Probes");
        // salas: (nombre, centro del piso, tamaño x, alto, tamaño z)
        var rooms = new List<(string, Vector3, Vector3)>
        {
            ("Hall_Atrio", new Vector3(0, 0.05f, 38), new Vector3(12, 6.7f, 20)),
            ("Salon_W", new Vector3(-17, 0.05f, 38), new Vector3(22, 3.15f, 20)),
            ("Cocina_E", new Vector3(17, 0.05f, 38), new Vector3(22, 3.15f, 20)),
            ("Piso1_W", new Vector3(-17, 3.25f, 38), new Vector3(22, 3.5f, 20)),
            ("Piso1_E", new Vector3(17, 3.25f, 38), new Vector3(22, 3.5f, 20)),
        };
        // cada piso con nombre "Floor"/"Floor0"/"Floor1" define una sala más (cine, juegos, gym, spa, torres, subnivel)
        foreach (var mf in GameObject.Find(GrayboxRoot).GetComponentsInChildren<MeshRenderer>())
        {
            string n = mf.gameObject.name;
            if (n != "Floor" && n != "Floor0" && n != "Floor1") continue;
            var b = mf.bounds; float hgt = b.center.y < -2f ? 3.7f : 3.1f;
            rooms.Add((mf.transform.parent.name + "_" + n, new Vector3(b.center.x, b.max.y, b.center.z), new Vector3(b.size.x, hgt, b.size.z)));
        }
        int k = 0;
        foreach (var (name, c, size) in rooms)
        {
            var go = new GameObject("RP_" + name); go.transform.SetParent(root.transform);
            go.transform.position = c + Vector3.up * Mathf.Min(1.6f, size.y * 0.5f);
            var rp = go.AddComponent<ReflectionProbe>();
            rp.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked;
            rp.boxProjection = true;
            rp.size = size + new Vector3(0.4f, 0.2f, 0.4f);
            rp.center = new Vector3(0, c.y + size.y * 0.5f - go.transform.position.y, 0);
            rp.resolution = 256; rp.hdr = true; rp.importance = 2; rp.blendDistance = 0.5f;
            k++;
        }
        return $"{k} reflection probes (se hornean con la luz) · ";
    }
}
