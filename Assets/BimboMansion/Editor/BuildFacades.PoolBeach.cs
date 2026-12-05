// PISCINA CABEZA DE BARBIE + PLAYA NEÓN TROPICAL (pedido 2026-11-09 tras probar en VR):
//  "la piscina no se siente espectacular, no tiene cascada, no tiene la forma de Barbie como la referencia; el borde que da
//   al mar y una porción del fondo iban a ser de vidrio para ver la playa abajo con bimbos tomando sol. El mar llega a una
//   pared recta: tiene que ser playa con palmeras, reposeras y cabañas de vidrio con sillones del amor, coctelera, tele y
//   mesa con reposeras. Neón pero tropical. Otra variedad de árbol con otro tronco y árboles con forma de corazón de 5 m."
// Menú: Bimbo Mansion > Rebuild Pool + Beach. Idempotente: regenera "PoolBeach_v1" y Architecture/PoolBeach.
// No borra: DESACTIVA 02_BarbiePool (graybox), TerraceDeck, Lounger_*, Lot (lo reemplaza un deck con el hueco de la
// piscina), CliffFace, Beach y Track_Cliff_SE. Correr DESPUÉS de Track v2 (que vuelve a crear Track_Cliff_SE) y antes del horneado.
//  · Piscina: silueta de perfil (frente, nariz, labios, mentón, cuello) con cola de caballo hacia el mar; el extremo sur
//    vuela 4,4 m sobre el acantilado con fondo y paredes de VIDRIO; borde infinito con CASCADA a una laguna en la playa;
//    mechón de neón dentro del agua, borde de mármol negro, LED bajo el agua, agua rosa transparente (BM_PoolWater).
//  · Playa de arena rosa (malla con pendiente al mar), acantilado de roca facetada, escalera de luz desde el jardín,
//    baranda de vidrio en el borde, 3 cabañas de vidrio (sillón del amor, barra con coctelera, tele encendida, mesa y
//    reposeras), reposeras con sombrillas, muñecas tomando sol, palmeras, árboles espiral y árboles corazón.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    const string PBDir = "Assets/BimboMansion/Architecture/PoolBeach";
    const float DeckY = 0.05f, WaterY = -0.12f, PoolFloor = -1.4f, CliffZ = -14f, Spill = -16.6f;
    const float SandTop = -6.75f, SeaY = -7.9f, LagoonY = -7.45f;
    static readonly Vector2 LagoonC = new Vector2(1.5f, -20.8f); static readonly Vector2 LagoonR = new Vector2(8.5f, 4.2f);

    [MenuItem("Bimbo Mansion/Rebuild Pool + Beach")]
    public static void MenuPoolBeach() { Debug.Log(BuildPoolBeach()); }

    // perfil de Barbie mirando al oeste (u = este, v = norte; v 0 = borde del acantilado, 1 = coronilla)
    static readonly Vector2[] Silhouette = {
        new Vector2(0.00f, 1.00f), new Vector2(-0.12f, 0.985f), new Vector2(-0.21f, 0.93f), new Vector2(-0.255f, 0.85f),
        new Vector2(-0.26f, 0.79f), new Vector2(-0.24f, 0.755f), new Vector2(-0.275f, 0.70f), new Vector2(-0.315f, 0.655f),
        new Vector2(-0.27f, 0.635f), new Vector2(-0.262f, 0.615f), new Vector2(-0.285f, 0.595f), new Vector2(-0.258f, 0.575f),
        new Vector2(-0.28f, 0.555f), new Vector2(-0.245f, 0.53f), new Vector2(-0.235f, 0.505f), new Vector2(-0.25f, 0.475f),
        new Vector2(-0.20f, 0.445f), new Vector2(-0.12f, 0.42f), new Vector2(-0.10f, 0.34f), new Vector2(-0.12f, 0.24f),
        new Vector2(-0.18f, 0.14f), new Vector2(-0.20f, 0.04f), new Vector2(-0.18f, -0.06f), new Vector2(-0.10f, -0.13f),
        new Vector2(0.08f, -0.14f), new Vector2(0.22f, -0.10f), new Vector2(0.30f, 0.00f), new Vector2(0.34f, 0.12f),
        new Vector2(0.32f, 0.25f), new Vector2(0.26f, 0.36f), new Vector2(0.27f, 0.48f), new Vector2(0.33f, 0.60f),
        new Vector2(0.32f, 0.72f), new Vector2(0.27f, 0.84f), new Vector2(0.18f, 0.94f), new Vector2(0.08f, 0.99f),
    };
    const float SilScale = 31.5f;
    // mechón de neón dentro del agua (línea del pelo)
    static readonly Vector2[] Strand = { new Vector2(0.17f, 0.88f), new Vector2(0.06f, 0.74f), new Vector2(0.05f, 0.58f), new Vector2(0.12f, 0.42f), new Vector2(0.17f, 0.26f), new Vector2(0.19f, 0.10f) };

    static Vector2 SilToXZ(Vector2 uv) => new Vector2(uv.x * SilScale, CliffZ + uv.y * SilScale);

    // ---------------------------------------------------------------- utilidades geométricas
    static Vector2 CRc(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float u)
    {
        float t0 = 0, t1 = t0 + Mathf.Sqrt(Mathf.Max(1e-4f, Vector2.Distance(p0, p1))), t2 = t1 + Mathf.Sqrt(Mathf.Max(1e-4f, Vector2.Distance(p1, p2))), t3 = t2 + Mathf.Sqrt(Mathf.Max(1e-4f, Vector2.Distance(p2, p3)));
        float t = Mathf.Lerp(t1, t2, u);
        Vector2 a1 = (t1 - t) / (t1 - t0) * p0 + (t - t0) / (t1 - t0) * p1, a2 = (t2 - t) / (t2 - t1) * p1 + (t - t1) / (t2 - t1) * p2, a3 = (t3 - t) / (t3 - t2) * p2 + (t - t2) / (t3 - t2) * p3;
        Vector2 b1 = (t2 - t) / (t2 - t0) * a1 + (t - t0) / (t2 - t0) * a2, b2 = (t3 - t) / (t3 - t1) * a2 + (t - t1) / (t3 - t1) * a3;
        return (t2 - t) / (t2 - t1) * b1 + (t - t1) / (t2 - t1) * b2;
    }
    static List<Vector2> SmoothPath(Vector2[] ctrl, float step, bool closed)
    {
        var o = new List<Vector2>(); int n = ctrl.Length; int segs = closed ? n : n - 1;
        for (int k = 0; k < segs; k++)
        {
            Vector2 p0 = ctrl[closed ? (k - 1 + n) % n : Mathf.Max(0, k - 1)], p1 = ctrl[k], p2 = ctrl[(k + 1) % n], p3 = ctrl[closed ? (k + 2) % n : Mathf.Min(n - 1, k + 2)];
            int cnt = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(p1, p2) / step));
            for (int j = 0; j < cnt; j++) o.Add(CRc(p0, p1, p2, p3, j / (float)cnt));
        }
        if (!closed) o.Add(ctrl[n - 1]);
        return o;
    }
    static float Area(List<Vector2> p) { float a = 0; for (int i = 0; i < p.Count; i++) { var q = p[i]; var r = p[(i + 1) % p.Count]; a += q.x * r.y - r.x * q.y; } return a * 0.5f; }
    static bool PointInTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y), d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y), d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
        bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0; return !(neg && pos);
    }
    // ear clipping de un polígono simple (cualquier sentido); devuelve índices
    static List<int> EarClip(List<Vector2> pts)
    {
        var res = new List<int>(); var idx = new List<int>(); for (int i = 0; i < pts.Count; i++) idx.Add(i);
        bool ccw = Area(pts) > 0; int guard = 0;
        while (idx.Count > 3 && guard++ < 100000)
        {
            bool cut = false;
            for (int k = 0; k < idx.Count; k++)
            {
                int ia = idx[(k - 1 + idx.Count) % idx.Count], ib = idx[k], ic = idx[(k + 1) % idx.Count];
                Vector2 a = pts[ia], b = pts[ib], c = pts[ic];
                float cr = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                if (ccw ? cr <= 1e-7f : cr >= -1e-7f) continue;
                bool inside = false;
                foreach (int j in idx) { if (j == ia || j == ib || j == ic) continue; if (PointInTri(pts[j], a, b, c)) { inside = true; break; } }
                if (inside) continue;
                res.AddRange(new[] { ia, ib, ic }); idx.RemoveAt(k); cut = true; break;
            }
            if (!cut) break;
        }
        if (idx.Count == 3) res.AddRange(new[] { idx[0], idx[1], idx[2] });
        return res;
    }
    // recorta un polígono al semiplano z >= z0 (keepAbove) o z <= z0
    static List<Vector2> ClipZ(List<Vector2> poly, float z0, bool keepAbove)
    {
        var o = new List<Vector2>();
        for (int i = 0; i < poly.Count; i++)
        {
            Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
            bool ia = keepAbove ? a.y >= z0 : a.y <= z0, ib = keepAbove ? b.y >= z0 : b.y <= z0;
            if (ia) o.Add(a);
            if (ia != ib) { float t = (z0 - a.y) / (b.y - a.y); o.Add(new Vector2(a.x + (b.x - a.x) * t, z0)); }
        }
        return o;
    }
    // superficie horizontal de un polígono, cara hacia arriba (up) o abajo
    static void FlatPoly(MB mb, List<Vector2> poly, float y, bool up, float uvScale = 0.25f)
    {
        var tri = EarClip(poly); int b = mb.v.Count;
        foreach (var p in poly) mb.Add(new Vector3(p.x, y, p.y), up ? Vector3.up : Vector3.down, p * uvScale);
        for (int i = 0; i < tri.Count; i += 3) mb.Tri(b + tri[i], b + tri[i + 1], b + tri[i + 2], up ? Vector3.up : Vector3.down);
    }
    static void QuadF(MB mb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        var n = facing.normalized; int i0 = mb.Add(a, n, ua), i1 = mb.Add(b, n, ub), i2 = mb.Add(c, n, uc), i3 = mb.Add(d, n, ud);
        mb.Tri(i0, i1, i2, n); mb.Tri(i0, i2, i3, n);
    }

    static GameObject EmitPB(Transform parent, string name, MB mb, Material m, bool collider, bool smoothNormals = false, bool convex = false)
    {
        if (mb.v.Count == 0) return null;
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(mb.v); mesh.SetUVs(0, mb.uv); mesh.SetTriangles(mb.t, 0);
        if (smoothNormals) mesh.RecalculateNormals(); else mesh.SetNormals(mb.n);
        mesh.RecalculateBounds(); mesh.RecalculateTangents();
        string p = PBDir + "/" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(p) != null) AssetDatabase.DeleteAsset(p);
        AssetDatabase.CreateAsset(mesh, p);
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m;
        if (collider) { var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mesh; mc.convex = convex; }
        return go;
    }
    static GameObject Cube(Transform parent, string name, Vector3 pos, Vector3 size, Material m, bool collider, Quaternion? rot = null)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localRotation = rot ?? Quaternion.identity; g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = m; if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static GameObject Prim(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 size, Material m, Quaternion? rot = null)
    {
        var g = GameObject.CreatePrimitive(type); g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localRotation = rot ?? Quaternion.identity; g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = m; Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static Material PBMat(string name, string shader)
    {
        BuildExterior.EnsureDir("Assets/BimboMansion/Materials/PoolBeach");
        return BuildExterior.LoadOrCreate("Assets/BimboMansion/Materials/PoolBeach/" + name + ".mat", shader);
    }
    static Material Glossy(string name, Color c, float gloss, float metal, Color emit)
    {
        var m = PBMat(name, "Standard"); m.color = c; m.SetFloat("_Glossiness", gloss); m.SetFloat("_Metallic", metal);
        if (emit.maxColorComponent > 0.001f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }
        else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
        m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
    }
    static GameObject FindAny(string name, string parentName = null)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            if (t.name == name && t.gameObject.scene.IsValid() && (parentName == null || (t.parent != null && t.parent.name == parentName))) return t.gameObject;
        return null;
    }

    // altura de la arena: pendiente suave al mar, ondulación y la laguna de la cascada
    static float SandY(float x, float z)
    {
        float d = Mathf.Max(0f, -15.6f - z);
        float y = SandTop - d * 0.055f + 0.25f * Mathf.Sin(x * 0.11f) * Mathf.Clamp01(d / 8f) + 0.12f * Mathf.Sin(x * 0.37f + z * 0.21f);
        float lx = (x - LagoonC.x) / LagoonR.x, lz = (z - LagoonC.y) / LagoonR.y; float r = Mathf.Sqrt(lx * lx + lz * lz);
        if (r < 1.25f) y = Mathf.Lerp(-8.25f, y, Mathf.SmoothStep(0, 1, (r - 0.75f) / 0.5f));
        return y;
    }

    // ================================================================ BUILD
    public static string BuildPoolBeach()
    {
        var log = new System.Text.StringBuilder("[PoolBeach] ");
        BuildExterior.EnsureDir(PBDir);
        var old = GameObject.Find("PoolBeach_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("PoolBeach_v1");

        // ---- materiales ----
        System.Func<string, Material> I = n => AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + n + ".mat");
        var black = I("M_BlackLacquer"); var marble = I("M_MarbleFloor"); var chrome = I("M_Chrome"); var glass = I("M_Glass");
        var pink = I("Neon_Pink"); var cyan = I("Neon_Cyan");
        var tile = Glossy("Pool_Tile", new Color(1f, 0.35f, 0.72f), 0.85f, 0f, new Color(0.55f, 0.06f, 0.32f));
        var water = PBMat("Pool_Water", "BimboMansion/PoolWater");
        var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/BimboMansion/Textures/Water/ocean_normal.png"); if (nrm != null) water.SetTexture("_NormalMap", nrm);
        var fall = PBMat("Pool_Waterfall", "BimboMansion/Waterfall");
        var sand = PBMat("Sand_Rosa", "BimboMansion/TriplanarGround");
        {
            const string T = "Assets/BimboMansion/Textures/Terrain/";
            sand.SetTexture("_TopTex", AssetDatabase.LoadAssetAtPath<Texture2D>(T + "coast_sand_rocks_02_albedo.jpg"));
            sand.SetTexture("_TopNrm", AssetDatabase.LoadAssetAtPath<Texture2D>(T + "coast_sand_rocks_02_normal.png"));
            sand.SetTexture("_SideTex", AssetDatabase.LoadAssetAtPath<Texture2D>(T + "coast_sand_rocks_02_albedo.jpg"));
            sand.SetTexture("_SideNrm", AssetDatabase.LoadAssetAtPath<Texture2D>(T + "coast_sand_rocks_02_normal.png"));
            sand.SetFloat("_TopTile", 5f); sand.SetFloat("_SideTile", 5f);
            sand.SetColor("_Tint", new Color(1.0f, 0.42f, 0.78f));   // arena rosa (Barbie), nada de beige
            EditorUtility.SetDirty(sand);
        }
        var latexPink = Glossy("Latex_Rosa", new Color(1f, 0.25f, 0.65f), 0.95f, 0f, Color.black);
        var latexBlack = Glossy("Latex_Negro", new Color(0.02f, 0.02f, 0.03f), 0.95f, 0f, Color.black);
        var plastic = Glossy("Muneca_Plastico", new Color(1f, 0.72f, 0.82f), 0.75f, 0f, new Color(0.08f, 0.02f, 0.05f));
        var hair = Glossy("Muneca_Pelo", new Color(1f, 0.85f, 0.35f), 0.6f, 0f, new Color(0.12f, 0.08f, 0.02f));
        var cliff = Theme2049.Cliff(); Material deckMat = null;

        // ---- desactivar lo reemplazado ----
        int off = 0;
        var lot = FindAny("Lot", "01_TerrainSea"); if (lot != null) { deckMat = lot.GetComponent<Renderer>().sharedMaterial; if (lot.activeSelf) { lot.SetActive(false); off++; } }
        foreach (var n in new[] { "02_BarbiePool", "TerraceDeck", "CliffFace", "Beach", "Track_Cliff_SE" })
        { var g = FindAny(n); if (g != null && g.activeSelf) { g.SetActive(false); off++; } }
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            if (t.name.StartsWith("Lounger_") && t.gameObject.scene.IsValid() && t.parent != null && t.parent.name == "04_ExteriorSocial" && t.gameObject.activeSelf) { t.gameObject.SetActive(false); off++; }
        if (deckMat == null) deckMat = Theme2049.Garden();
        log.Append($"{off} objetos viejos desactivados · ");

        // ================================================= PISCINA
        var pool = new GameObject("Piscina_Barbie"); pool.transform.SetParent(root.transform);
        var ctrl = new Vector2[Silhouette.Length]; for (int i = 0; i < ctrl.Length; i++) ctrl[i] = SilToXZ(Silhouette[i]);
        var outline = SmoothPath(ctrl, 0.35f, true);
        if (Area(outline) < 0) outline.Reverse();                     // CCW (x este, z norte): el interior queda a la izquierda
        int N = outline.Count;

        // agua (polígono completo) y fondos: rosa sobre el acantilado, VIDRIO en el voladizo
        var mbW = new MB(); FlatPoly(mbW, outline, WaterY, true); EmitPB(pool.transform, "Pool_Agua", mbW, water, false);
        var inner = ClipZ(outline, CliffZ, true); var over = ClipZ(outline, CliffZ, false);
        var mbF = new MB(); FlatPoly(mbF, inner, PoolFloor, true, 0.5f); EmitPB(pool.transform, "Pool_Fondo", mbF, tile, true);
        var mbG = new MB(); FlatPoly(mbG, over, PoolFloor, true); FlatPoly(mbG, over, PoolFloor - 0.08f, false);
        EmitPB(pool.transform, "Pool_FondoVidrio", mbG, glass, true);
        // marco cromado bajo el vidrio (costillas) para que se lea el voladizo desde la playa
        var mbRib = new MB();
        for (float x = -8f; x <= 10f; x += 2.2f)
        {
            float zMin = 0; foreach (var p in over) if (Mathf.Abs(p.x - x) < 1.5f) zMin = Mathf.Min(zMin, p.y);
            if (zMin > -14.5f) continue;
            FlatPrism(mbRib, new Vector3(x, PoolFloor - 0.12f, CliffZ + 0.5f), new Vector3(x, PoolFloor - 0.12f, zMin + 0.4f), 0.07f, 0.07f, 4);
        }
        EmitPB(pool.transform, "Pool_Costillas", mbRib, chrome, false);

        // paredes: azulejo rosa sobre el acantilado; vidrio en el voladizo; el borde más al sur es el borde infinito
        var mbWall = new MB(); var mbGW = new MB(); var mbLed = new MB(); var spillPts = new List<Vector2>();
        float acc = 0;
        for (int i = 0; i < N; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % N]; Vector2 d = (b - a); float len = d.magnitude; if (len < 1e-4f) continue;
            Vector3 inw = new Vector3(-d.y, 0, d.x) / len;
            bool overhang = a.y < CliffZ - 0.05f && b.y < CliffZ - 0.05f;
            bool spill = a.y < Spill && b.y < Spill;
            float top = spill ? WaterY : (overhang ? DeckY + 0.9f : DeckY);
            Vector3 A0 = new Vector3(a.x, PoolFloor, a.y), B0 = new Vector3(b.x, PoolFloor, b.y), A1 = new Vector3(a.x, top, a.y), B1 = new Vector3(b.x, top, b.y);
            var u0 = new Vector2(acc * 0.5f, 0); var u1 = new Vector2((acc + len) * 0.5f, 0); var u2 = new Vector2((acc + len) * 0.5f, 0.7f); var u3 = new Vector2(acc * 0.5f, 0.7f);
            if (overhang) { QuadF(mbGW, A0, B0, B1, A1, inw, u0, u1, u2, u3); QuadF(mbGW, A0, B0, B1, A1, -inw, u0, u1, u2, u3); }
            else QuadF(mbWall, A0, B0, B1, A1, inw, u0, u1, u2, u3);
            if (spill) { if (spillPts.Count == 0) spillPts.Add(a); spillPts.Add(b); }
            // franja LED bajo el agua (no en el vidrio)
            if (!overhang)
            {
                Vector3 off2 = inw * 0.012f;
                QuadF(mbLed, A0 + off2 + Vector3.up * 0.95f, B0 + off2 + Vector3.up * 0.95f, B0 + off2 + Vector3.up * 1.03f, A0 + off2 + Vector3.up * 1.03f, inw, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
            acc += len;
        }
        EmitPB(pool.transform, "Pool_Paredes", mbWall, tile, true);
        EmitPB(pool.transform, "Pool_ParedesVidrio", mbGW, glass, true);
        EmitPB(pool.transform, "Pool_LED", mbLed, pink, false);

        // borde de mármol negro (0,5 m) alrededor, salvo en el borde infinito; filo neón por dentro
        var mbRim = new MB(); var mbRimN = new MB();
        for (int i = 0; i < N; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % N]; if (a.y < Spill && b.y < Spill) continue;
            Vector2 da = (outline[(i + 1) % N] - outline[(i - 1 + N) % N]).normalized, db = (outline[(i + 2) % N] - outline[i]).normalized;
            Vector2 oa = new Vector2(da.y, -da.x) * 0.5f, ob = new Vector2(db.y, -db.x) * 0.5f;   // hacia afuera
            bool overhang = a.y < CliffZ - 0.05f && b.y < CliffZ - 0.05f;
            float y = overhang ? DeckY + 0.9f : DeckY + 0.03f;
            QuadF(mbRim, new Vector3(a.x, y, a.y), new Vector3(b.x, y, b.y), new Vector3(b.x + ob.x, y, b.y + ob.y), new Vector3(a.x + oa.x, y, a.y + oa.y), Vector3.up, a * 0.5f, b * 0.5f, (b + ob) * 0.5f, (a + oa) * 0.5f);
            // canto exterior del borde
            QuadF(mbRim, new Vector3(a.x + oa.x, y, a.y + oa.y), new Vector3(b.x + ob.x, y, b.y + ob.y), new Vector3(b.x + ob.x, y - 0.12f, b.y + ob.y), new Vector3(a.x + oa.x, y - 0.12f, a.y + oa.y), new Vector3(oa.x, 0, oa.y), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            Vector3 inw = new Vector3(-(b - a).y, 0, (b - a).x).normalized;
            QuadF(mbRimN, new Vector3(a.x, y - 0.02f, a.y) + inw * 0.01f, new Vector3(b.x, y - 0.02f, b.y) + inw * 0.01f, new Vector3(b.x, y - 0.08f, b.y) + inw * 0.01f, new Vector3(a.x, y - 0.08f, a.y) + inw * 0.01f, inw, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
        }
        EmitPB(pool.transform, "Pool_Borde", mbRim, marble, true);
        EmitPB(pool.transform, "Pool_BordeNeon", mbRimN, pink, false);

        // mechón: cornisa curva que asoma 5 cm sobre el agua, filo cian
        {
            var sp = new Vector2[Strand.Length]; for (int i = 0; i < sp.Length; i++) sp[i] = SilToXZ(Strand[i]);
            var path = SmoothPath(sp, 0.3f, false); var mbS = new MB(); var mbSN = new MB();
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector2 a = path[i], b = path[i + 1], d = (b - a).normalized, r = new Vector2(d.y, -d.x);
                float wa = 0.22f * Mathf.Sin(Mathf.PI * Mathf.Clamp(i / (float)(path.Count - 1), 0.08f, 0.92f)), wb = 0.22f * Mathf.Sin(Mathf.PI * Mathf.Clamp((i + 1) / (float)(path.Count - 1), 0.08f, 0.92f));
                float yt = WaterY + 0.06f;
                Vector3 al = new Vector3(a.x - r.x * wa, yt, a.y - r.y * wa), ar = new Vector3(a.x + r.x * wa, yt, a.y + r.y * wa);
                Vector3 bl = new Vector3(b.x - r.x * wb, yt, b.y - r.y * wb), br = new Vector3(b.x + r.x * wb, yt, b.y + r.y * wb);
                QuadF(mbS, al, ar, br, bl, Vector3.up, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 pa = s < 0 ? al : ar, pb = s < 0 ? bl : br; Vector3 fn = new Vector3(r.x * s, 0, r.y * s);
                    QuadF(mbS, pa + Vector3.down * 1.5f, pb + Vector3.down * 1.5f, pb, pa, fn, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    QuadF(mbSN, pa + fn * 0.01f + Vector3.down * 0.03f, pb + fn * 0.01f + Vector3.down * 0.03f, pb + fn * 0.01f + Vector3.down * 0.09f, pa + fn * 0.01f + Vector3.down * 0.09f, fn, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
            }
            EmitPB(pool.transform, "Pool_Mechon", mbS, marble, true);
            EmitPB(pool.transform, "Pool_MechonNeon", mbSN, cyan, false);
        }

        // CASCADA: lámina desde el borde infinito hasta la laguna, con espuma y sonido
        {
            var mbC = new MB(); float L = 0; var lens = new List<float> { 0 };
            for (int i = 1; i < spillPts.Count; i++) { L += Vector2.Distance(spillPts[i], spillPts[i - 1]); lens.Add(L); }
            const int rows = 14;
            var rowsV = new List<int[]>();
            for (int i = 0; i < spillPts.Count; i++)
            {
                Vector2 d = (spillPts[Mathf.Min(i + 1, spillPts.Count - 1)] - spillPts[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 outN = new Vector3(d.y, 0, -d.x);
                var col = new int[rows + 1];
                for (int r = 0; r <= rows; r++)
                {
                    float t = r / (float)rows;
                    Vector3 p = new Vector3(spillPts[i].x, WaterY - (WaterY - LagoonY) * t, spillPts[i].y) + outN * (0.25f + 1.6f * Mathf.Sqrt(t));
                    col[r] = mbC.Add(p, outN, new Vector2(L > 0 ? lens[i] / L : 0, t));
                }
                rowsV.Add(col);
            }
            for (int i = 0; i < rowsV.Count - 1; i++)
                for (int r = 0; r < rows; r++)
                {
                    int a = rowsV[i][r], b = rowsV[i + 1][r], c = rowsV[i + 1][r + 1], dd = rowsV[i][r + 1];
                    mbC.t.AddRange(new[] { a, b, c, a, c, dd });
                }
            var cg = EmitPB(pool.transform, "Cascada", mbC, fall, false, true);
            if (cg != null) cg.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // espuma y bruma al pie
            Vector2 mid = spillPts.Count > 0 ? spillPts[spillPts.Count / 2] : new Vector2(1.5f, -18.4f);
            var fg = new GameObject("Cascada_Espuma"); fg.transform.SetParent(pool.transform); fg.transform.position = new Vector3(mid.x, LagoonY + 0.1f, mid.y - 2f);
            var ps = fg.AddComponent<ParticleSystem>(); var main = ps.main; main.startLifetime = 1.6f; main.startSpeed = 1.6f; main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startColor = new Color(1f, 0.8f, 0.95f, 0.35f); main.maxParticles = 220; main.gravityModifier = -0.05f; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 90f; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(Mathf.Max(4f, L * 0.9f), 0.2f, 1.2f);
            var col2 = ps.colorOverLifetime; col2.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(1f, 0.6f, 0.9f), 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.5f, 0.2f), new GradientAlphaKey(0, 1) }); col2.color = gr;
            var pr = fg.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BimboMansion/Audio/Ambience/cascada_loop.wav");
            if (clip != null)
            {
                var asrc = fg.AddComponent<AudioSource>(); asrc.clip = clip; asrc.loop = true; asrc.playOnAwake = true; asrc.spatialBlend = 1f;
                asrc.minDistance = 4f; asrc.maxDistance = 45f; asrc.volume = 0.55f; asrc.rolloffMode = AudioRolloffMode.Logarithmic;
            }
            log.Append($"piscina {N} puntos de contorno, cascada de {L:0.0} m de ancho · ");
        }
        // luces de la piscina (horneadas): el agua tiñe el deck de rosa
        foreach (var lp in new[] { new Vector3(-3f, 0.6f, 8f), new Vector3(4f, 0.6f, -4f), new Vector3(1f, 0.6f, -15f), new Vector3(1f, -6f, -21f) })
        {
            var lg = new GameObject("Pool_Luz"); lg.transform.SetParent(pool.transform); lg.transform.position = lp;
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 12f; l.intensity = 1.6f; l.color = new Color(1f, 0.35f, 0.75f); l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.None;
        }

        // ================================================= DECK (reemplaza al Lot con el hueco de la piscina)
        {
            float x0 = -55f, x1 = 55f, z1 = 51.55f;
            // cadena del contorno de la piscina por arriba de z = CliffZ, en sentido horario (el deck queda a la izquierda)
            var inPoly = ClipZ(outline, CliffZ, true); if (Area(inPoly) < 0) inPoly.Reverse();
            int iL = -1, iR = -1; float xL = 1e9f, xR = -1e9f;
            for (int i = 0; i < inPoly.Count; i++) if (Mathf.Abs(inPoly[i].y - CliffZ) < 1e-3f) { if (inPoly[i].x < xL) { xL = inPoly[i].x; iL = i; } if (inPoly[i].x > xR) { xR = inPoly[i].x; iR = i; } }
            var chain = new List<Vector2>(); for (int k = iR; ; k = (k + 1) % inPoly.Count) { chain.Add(inPoly[k]); if (k == iL) break; }
            chain.Reverse();   // de xL a xR por el norte
            var deck = new List<Vector2> { new Vector2(x0, CliffZ) }; deck.AddRange(chain);
            deck.Add(new Vector2(x1, CliffZ)); deck.Add(new Vector2(x1, z1)); deck.Add(new Vector2(x0, z1));
            var mbD = new MB(); FlatPoly(mbD, deck, DeckY, true, 0.5f);
            var dg = EmitPB(root.transform, "Lot_Deck", mbD, deckMat, true);
            GameObjectUtility.SetStaticEditorFlags(dg, (StaticEditorFlags)~0);
            log.Append($"deck con hueco ({deck.Count} vértices) · ");
        }

        // ================================================= ACANTILADO facetado (x -42..80) con escotadura bajo el voladizo
        {
            var mbK = new MB(); var rng = new System.Random(77);
            float xa = -42f, xb = 80f; int nx = Mathf.CeilToInt((xb - xa) / 2.2f); float[] ys = { DeckY, -1.1f, -2.4f, -3.6f, -4.7f, -5.8f, -7.0f, -9.5f };
            var grid = new Vector3[nx + 1, ys.Length];
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j < ys.Length; j++)
                {
                    float x = xa + (xb - xa) * i / nx, y = ys[j];
                    float depth = (DeckY - y) * 0.2f;                                   // talud hacia el mar
                    float jag = j == 0 ? 0 : (float)rng.NextDouble() * 0.9f;
                    float z = CliffZ - depth - jag;
                    if (x > -8f && x < 11f && y > -1.8f) z = CliffZ;                    // bajo la piscina: plano, sin meterse en el agua
                    grid[i, j] = new Vector3(x + (j == 0 || i == 0 || i == nx ? 0 : ((float)rng.NextDouble() - 0.5f) * 0.8f), y, z);
                }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ys.Length - 1; j++)
                {
                    FlatTri(mbK, grid[i, j], grid[i + 1, j], grid[i + 1, j + 1]);
                    FlatTri(mbK, grid[i, j], grid[i + 1, j + 1], grid[i, j + 1]);
                }
            // FlatTri usa el sentido de los vértices: dar vuelta si quedaron mirando al norte
            var nTest = Vector3.Cross(mbK.v[1] - mbK.v[0], mbK.v[2] - mbK.v[0]);
            if (nTest.z > 0) { for (int q = 0; q < mbK.t.Count; q += 3) { int tmp = mbK.t[q + 1]; mbK.t[q + 1] = mbK.t[q + 2]; mbK.t[q + 2] = tmp; } for (int q = 0; q < mbK.n.Count; q++) mbK.n[q] = -mbK.n[q]; }
            var kg = EmitPB(root.transform, "Acantilado_Playa", mbK, cliff, true);
            GameObjectUtility.SetStaticEditorFlags(kg, (StaticEditorFlags)~0);
        }

        // ================================================= PLAYA de arena rosa + laguna
        {
            var mbB = new MB(); float xa = -42f, xb = 80f, za = -58f, zb = -15.3f; float st = 1.25f;
            int nx = Mathf.CeilToInt((xb - xa) / st), nz = Mathf.CeilToInt((zb - za) / st);
            var idx = new int[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++)
                {
                    float x = xa + (xb - xa) * i / nx, z = za + (zb - za) * j / nz;
                    float y = SandY(x, z); if (j == nz) y = Mathf.Max(y, SandTop);
                    idx[i, j] = mbB.Add(new Vector3(x, y, z), Vector3.up, new Vector2(x, z) * 0.2f);
                }
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { mbB.Tri(idx[i, j], idx[i + 1, j], idx[i + 1, j + 1], Vector3.up); mbB.Tri(idx[i, j], idx[i + 1, j + 1], idx[i, j + 1], Vector3.up); }
            var bg = EmitPB(root.transform, "Playa_Arena", mbB, sand, true, true);
            GameObjectUtility.SetStaticEditorFlags(bg, (StaticEditorFlags)~0);
            // laguna: agua quieta (misma agua rosa de la piscina)
            var lag = new List<Vector2>(); for (int k = 0; k < 40; k++) { float a = k / 40f * Mathf.PI * 2; lag.Add(LagoonC + new Vector2(Mathf.Cos(a) * LagoonR.x * 0.95f, Mathf.Sin(a) * LagoonR.y * 0.95f)); }
            var mbL = new MB(); FlatPoly(mbL, lag, LagoonY, true); EmitPB(root.transform, "Laguna_Agua", mbL, water, false);
        }

        // ================================================= BARANDA de vidrio en el borde del jardín (deja la escalera y la piscina)
        {
            var mbV = new MB(); var mbVN = new MB();
            void Rail(float xa, float xb)
            {
                var a = new Vector3(xa, DeckY, CliffZ + 0.15f); var b = new Vector3(xb, DeckY, CliffZ + 0.15f);
                QuadF(mbV, a, b, b + Vector3.up * 1.05f, a + Vector3.up * 1.05f, Vector3.back, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                QuadF(mbV, a, b, b + Vector3.up * 1.05f, a + Vector3.up * 1.05f, Vector3.forward, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                FlatPrism(mbVN, a + Vector3.up * 1.08f, b + Vector3.up * 1.08f, 0.035f, 0.035f, 6);
            }
            float xl = 1e9f, xr = -1e9f; foreach (var p in outline) if (Mathf.Abs(p.y - CliffZ) < 0.6f) { xl = Mathf.Min(xl, p.x); xr = Mathf.Max(xr, p.x); }
            Rail(-54.5f, xl - 0.6f); Rail(xr + 0.6f, 27.8f); Rail(31.2f, 54.5f);   // hueco = pasarela de la escalera (x 27,8..31,2)
            var vg = EmitPB(root.transform, "Baranda_Vidrio", mbV, glass, true); EmitPB(root.transform, "Baranda_Neon", mbVN, pink, false);
        }

        // ================================================= ESCALERA de luz: jardín -> playa (x 30 -> 45, junto al acantilado)
        {
            var sg = new GameObject("Escalera_Playa"); sg.transform.SetParent(root.transform);
            const float zc = -17.8f, w = 2.6f, xTop = 30.5f; float yTop = DeckY, yBot = SandY(45f, zc) + 0.02f; int steps = 40;
            float run = 14.5f, rise = (yTop - yBot) / steps;
            Cube(sg.transform, "Pasarela", new Vector3(xTop - 1f, DeckY - 0.1f, (CliffZ + zc - w / 2) * 0.5f), new Vector3(3.4f, 0.2f, CliffZ - (zc - w / 2) + 0.2f), black, true);
            Cube(sg.transform, "Pasarela_Piso", new Vector3(xTop - 1f, DeckY + 0.005f, (CliffZ + zc - w / 2) * 0.5f), new Vector3(3.4f, 0.01f, CliffZ - (zc - w / 2) + 0.2f), marble, false);
            for (int s = 0; s < steps; s++)
            {
                float x = xTop + 0.7f + run * (s + 0.5f) / steps, y = yTop - rise * (s + 1);
                Cube(sg.transform, "Escalon_" + s, new Vector3(x, y + 0.02f, zc), new Vector3(run / steps + 0.02f, 0.06f, w), black, false);
                Cube(sg.transform, "Escalon_LED_" + s, new Vector3(x - run / steps * 0.45f, y + 0.055f, zc), new Vector3(0.04f, 0.012f, w - 0.1f), s % 2 == 0 ? pink : cyan, false);
            }
            // rampa invisible (VR) y barandas
            var a0 = new Vector3(xTop + 0.7f, yTop, zc); var a1 = new Vector3(xTop + 0.7f + run, yBot, zc);
            var rp = new GameObject("Rampa"); rp.transform.SetParent(sg.transform); rp.transform.SetPositionAndRotation((a0 + a1) * 0.5f, Quaternion.LookRotation(a1 - a0));
            var bc = rp.AddComponent<BoxCollider>(); bc.size = new Vector3(w, 0.05f, (a1 - a0).magnitude + 0.2f);
            foreach (float zz in new[] { zc - w / 2, zc + w / 2 })
            {
                var c0 = new Vector3(a0.x, a0.y + 0.55f, zz); var c1 = new Vector3(a1.x, a1.y + 0.55f, zz);
                var gl = Cube(sg.transform, "Baranda", (c0 + c1) * 0.5f, new Vector3(0.03f, 1.0f, (c1 - c0).magnitude), glass, true, Quaternion.LookRotation(c1 - c0));
                var hn = Cube(sg.transform, "Pasamanos", (c0 + c1) * 0.5f + Vector3.up * 0.52f, new Vector3(0.06f, 0.05f, (c1 - c0).magnitude), pink, false, Quaternion.LookRotation(c1 - c0));
            }
        }

        // ================================================= CABAÑAS DE VIDRIO
        var tvMat = PBMat("TV_BimboTV", "BimboMansion/TVScreen"); tvMat.SetFloat("_Mode", 4); tvMat.SetFloat("_Aspect", 1.7778f);
        var tvMat0 = PBMat("TV_Synthwave", "BimboMansion/TVScreen"); tvMat0.SetFloat("_Mode", 0); tvMat0.SetFloat("_Aspect", 1.7778f);
        int nc = 0;
        foreach (var cx in new[] { 20f, 34f, 52f, -24f })
        {
            float cz = -25.5f; float gy = Mathf.Max(SandY(cx - 3, cz - 2.5f), SandY(cx + 3, cz + 2.5f), SandY(cx, cz)) + 0.05f;
            Cabana(root.transform, "Cabana_" + nc, new Vector3(cx, gy, cz), nc, black, chrome, glass, pink, cyan, latexBlack, latexPink, nc % 2 == 0 ? tvMat : tvMat0, plastic, hair);
            nc++;
        }

        // ================================================= REPOSERAS, SOMBRILLAS Y MUÑECAS
        var lg2 = new GameObject("Reposeras"); lg2.transform.SetParent(root.transform);
        int nr = 0, nd = 0;
        // deck: dos filas mirando al mar, a los lados de la piscina (como la referencia)
        for (int k = 0; k < 7; k++) { Lounger(lg2.transform, new Vector3(-11f - 2.4f * k, DeckY, -11.6f), 180f, latexPink, chrome); nr++; }
        for (int k = 0; k < 6; k++) { Lounger(lg2.transform, new Vector3(13.5f + 2.4f * k, DeckY, -11.6f), 180f, latexPink, chrome); nr++; }
        Parasol(lg2.transform, new Vector3(-18.2f, DeckY, -10.4f), pink, chrome); Parasol(lg2.transform, new Vector3(18.3f, DeckY, -10.4f), cyan, chrome);
        // playa: grupos alrededor de la laguna (se ven por el fondo de vidrio) y frente a las cabañas
        var beachSpots = new[] { (-10f, -21f, 160f, true), (-7.5f, -24.5f, 170f, true), (11f, -21.5f, 200f, true), (12.5f, -25f, 190f, false),
                                 (-2f, -28f, 180f, true), (4f, -28.5f, 180f, false), (-15f, -26f, 175f, false), (27f, -30f, 180f, true), (41f, -30f, 185f, true), (-32f, -30f, 180f, false) };
        foreach (var s in beachSpots)
        {
            var p = new Vector3(s.Item1, SandY(s.Item1, s.Item2), s.Item2);
            var lgo = Lounger(lg2.transform, p, s.Item3, nr % 2 == 0 ? latexPink : latexBlack, chrome); nr++;
            if (s.Item4) { Doll(lgo.transform, nd, plastic, hair, latexBlack, latexPink); nd++; }
        }
        foreach (var pp in new[] { new Vector3(-12f, 0, -23f), new Vector3(9f, 0, -24f), new Vector3(1f, 0, -29.5f), new Vector3(34f, 0, -31.5f) })
            Parasol(lg2.transform, new Vector3(pp.x, SandY(pp.x, pp.z), pp.z), nr++ % 2 == 0 ? pink : cyan, chrome);
        log.Append($"{nc} cabañas, {nr} reposeras, {nd} muñecas al sol · ");

        // ================================================= ÁRBOLES: palmeras de playa, árbol espiral, árbol corazón
        log.Append(BeachTrees(root.transform));

        // ---- estáticos (menos partículas y TMP) ----
        foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var f = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
            string n = mr.gameObject.name;
            if (n.StartsWith("Pool_Agua") || n.StartsWith("Laguna") || n.StartsWith("Cascada") || mr.sharedMaterial == glass || n.StartsWith("TV_")) f &= ~StaticEditorFlags.ContributeGI;
            GameObjectUtility.SetStaticEditorFlags(mr.gameObject, f);
        }
        var scene = root.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    // ---------------------------------------------------------------- piezas
    static GameObject Lounger(Transform parent, Vector3 pos, float yaw, Material cushion, Material frame)
    {
        var g = new GameObject("Reposera"); g.transform.SetParent(parent); g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        // marco cromado bajo, colchón y respaldo inclinado (mirando a +z local)
        foreach (float sx in new[] { -0.33f, 0.33f }) Cube(g.transform, "Marco", new Vector3(sx, 0.22f, 0f), new Vector3(0.04f, 0.04f, 2.0f), frame, false);
        foreach (float sz in new[] { -0.85f, 0.85f }) foreach (float sx in new[] { -0.33f, 0.33f }) Cube(g.transform, "Pata", new Vector3(sx, 0.11f, sz), new Vector3(0.04f, 0.22f, 0.04f), frame, false);
        Cube(g.transform, "Colchon", new Vector3(0, 0.3f, 0.25f), new Vector3(0.72f, 0.12f, 1.4f), cushion, true);
        Cube(g.transform, "Respaldo", new Vector3(0, 0.52f, -0.72f), new Vector3(0.72f, 0.1f, 0.75f), cushion, true, Quaternion.Euler(-40f, 0, 0));
        return g;
    }

    static void Parasol(Transform parent, Vector3 pos, Material canopy, Material pole)
    {
        var g = new GameObject("Sombrilla"); g.transform.SetParent(parent); g.transform.position = pos;
        Cube(g.transform, "Palo", new Vector3(0, 1.25f, 0), new Vector3(0.06f, 2.5f, 0.06f), pole, true);
        var mb = new MB(); FlatCone(mb, new Vector3(0, 2.15f, 0), 1.6f, 0.55f, 8, 0.2f);
        EmitPB(g.transform, "Tela_" + parent.childCount, mb, canopy, false);
    }

    // muñeca tipo Barbie de plástico brillante, bikini de látex y anteojos, acostada en la reposera (local de la reposera)
    static void Doll(Transform lounger, int k, Material skin, Material hairM, Material latexA, Material latexB)
    {
        var d = new GameObject("Muneca"); d.transform.SetParent(lounger, false);
        var bik = k % 2 == 0 ? latexA : latexB;
        var tilt = Quaternion.Euler(-40f, 0, 0);
        // piernas sobre el colchón (hacia +z), cadera, torso sobre el respaldo (hacia -z, inclinado), cabeza arriba
        foreach (float sx in new[] { -0.1f, 0.1f })
        {
            Prim(d.transform, PrimitiveType.Capsule, "Muslo", new Vector3(sx, 0.45f, 0.2f), new Vector3(0.15f, 0.27f, 0.15f), skin, Quaternion.Euler(90, 0, 0));
            Prim(d.transform, PrimitiveType.Capsule, "Pierna", new Vector3(sx * 0.9f, 0.43f, 0.68f), new Vector3(0.11f, 0.26f, 0.11f), skin, Quaternion.Euler(90, 0, 0));
        }
        Prim(d.transform, PrimitiveType.Sphere, "Cadera", new Vector3(0, 0.47f, -0.08f), new Vector3(0.34f, 0.2f, 0.28f), skin);
        Prim(d.transform, PrimitiveType.Sphere, "Bikini_Abajo", new Vector3(0, 0.49f, -0.06f), new Vector3(0.3f, 0.12f, 0.22f), bik);
        Prim(d.transform, PrimitiveType.Capsule, "Torso", new Vector3(0, 0.62f, -0.42f), new Vector3(0.28f, 0.27f, 0.2f), skin, tilt);
        foreach (float sx in new[] { -0.07f, 0.07f }) Prim(d.transform, PrimitiveType.Sphere, "Bikini_Arriba", new Vector3(sx, 0.72f, -0.47f), new Vector3(0.13f, 0.12f, 0.11f), bik, tilt);
        Prim(d.transform, PrimitiveType.Sphere, "Cabeza", new Vector3(0, 0.95f, -0.8f), new Vector3(0.2f, 0.24f, 0.22f), skin, tilt);
        Prim(d.transform, PrimitiveType.Sphere, "Pelo", new Vector3(0, 0.98f, -0.86f), new Vector3(0.24f, 0.26f, 0.26f), hairM, tilt);
        Prim(d.transform, PrimitiveType.Capsule, "Colita", new Vector3(0, 0.78f, -1.02f), new Vector3(0.1f, 0.22f, 0.1f), hairM, Quaternion.Euler(-15f, 0, 0));
        Cube(d.transform, "Anteojos", new Vector3(0, 0.98f, -0.71f), new Vector3(0.19f, 0.045f, 0.03f), latexA, false, tilt);
        // brazos detrás de la cabeza
        foreach (float sx in new[] { -1f, 1f })
            Prim(d.transform, PrimitiveType.Capsule, "Brazo", new Vector3(0.17f * sx, 0.9f, -0.72f), new Vector3(0.08f, 0.2f, 0.08f), skin, Quaternion.Euler(-40f, 0, 55f * sx));
    }

    static void Cabana(Transform parent, string name, Vector3 c, int k, Material black, Material chrome, Material glass, Material pink, Material cyan,
                       Material latexBlack, Material latexPink, Material tv, Material skin, Material hairM)
    {
        var g = new GameObject(name); g.transform.SetParent(parent); g.transform.position = c;
        const float W = 6.2f, D = 5f, H = 3f;
        // plataforma, techo con neón, columnas cromadas
        Cube(g.transform, "Plataforma", new Vector3(0, 0.12f, 0), new Vector3(W + 0.6f, 0.25f, D + 0.6f), black, true);
        Cube(g.transform, "Plataforma_LED", new Vector3(0, 0.25f, -D / 2 - 0.31f), new Vector3(W + 0.6f, 0.03f, 0.03f), cyan, false);
        Cube(g.transform, "Techo", new Vector3(0, H + 0.35f, 0), new Vector3(W + 0.8f, 0.2f, D + 0.8f), black, true);
        foreach (var e in new[] { (0f, -(D + 0.8f) / 2), (0f, (D + 0.8f) / 2) }) Cube(g.transform, "Techo_Neon", new Vector3(e.Item1, H + 0.24f, e.Item2), new Vector3(W + 0.8f, 0.05f, 0.05f), pink, false);
        foreach (float ex in new[] { -(W + 0.8f) / 2, (W + 0.8f) / 2 }) Cube(g.transform, "Techo_Neon", new Vector3(ex, H + 0.24f, 0), new Vector3(0.05f, 0.05f, D + 0.8f), pink, false);
        foreach (float sx in new[] { -W / 2, W / 2 }) foreach (float sz in new[] { -D / 2, D / 2 }) Cube(g.transform, "Columna", new Vector3(sx, (H + 0.25f) / 2 + 0.12f, sz), new Vector3(0.12f, H, 0.12f), chrome, true);
        // paredes de vidrio: fondo (norte), lados; frente (sur, al mar) con puerta corrediza abierta a la derecha
        float yw = 0.25f + H / 2;
        Cube(g.transform, "Vidrio_N", new Vector3(0, yw, D / 2), new Vector3(W, H, 0.04f), glass, true);
        Cube(g.transform, "Vidrio_O", new Vector3(-W / 2, yw, 0), new Vector3(0.04f, H, D), glass, true);
        Cube(g.transform, "Vidrio_E", new Vector3(W / 2, yw, 0), new Vector3(0.04f, H, D), glass, true);
        Cube(g.transform, "Vidrio_S", new Vector3(-W / 4 - 0.4f, yw, -D / 2), new Vector3(W / 2 - 0.8f, H, 0.04f), glass, true);
        // tele en la pared del fondo (panel negro + pantalla encendida)
        Cube(g.transform, "TV_Marco", new Vector3(0, 1.85f, D / 2 - 0.1f), new Vector3(2.0f, 1.18f, 0.08f), black, false);
        var scr = GameObject.CreatePrimitive(PrimitiveType.Quad); scr.name = "TV_Pantalla"; scr.transform.SetParent(g.transform, false);
        scr.transform.localPosition = new Vector3(0, 1.85f, D / 2 - 0.15f); scr.transform.localScale = new Vector3(1.9f, 1.07f, 1);
        scr.GetComponent<Renderer>().sharedMaterial = tv; Object.DestroyImmediate(scr.GetComponent<Collider>());
        // sillón del amor: perfil en S extruido, látex negro con ribete rosa
        {
            var prof = new[] { new Vector2(0f, 0.55f), new Vector2(0.25f, 0.78f), new Vector2(0.55f, 0.66f), new Vector2(0.85f, 0.4f), new Vector2(1.15f, 0.34f), new Vector2(1.45f, 0.5f), new Vector2(1.75f, 0.8f), new Vector2(2.0f, 0.74f) };
            var curve = SmoothPath(prof, 0.08f, false);
            var poly = new List<Vector2>(curve); poly.Add(new Vector2(2.0f, 0f)); poly.Add(new Vector2(0f, 0f));
            var mb = new MB(); var mbN = new MB(); float hw = 0.42f;
            var tri = EarClip(poly);
            foreach (float sx in new[] { -hw, hw })
            {
                int b = mb.v.Count; foreach (var p in poly) mb.Add(new Vector3(sx, p.y, p.x - 1f), new Vector3(Mathf.Sign(sx), 0, 0), p);
                for (int i = 0; i < tri.Count; i += 3) mb.Tri(b + tri[i], b + tri[i + 1], b + tri[i + 2], new Vector3(Mathf.Sign(sx), 0, 0));
            }
            for (int i = 0; i < curve.Count - 1; i++)
            {
                Vector2 a = curve[i], bb = curve[i + 1]; Vector2 dd = (bb - a).normalized; Vector3 up = new Vector3(0, dd.x, -dd.y);
                QuadF(mb, new Vector3(-hw, a.y, a.x - 1f), new Vector3(hw, a.y, a.x - 1f), new Vector3(hw, bb.y, bb.x - 1f), new Vector3(-hw, bb.y, bb.x - 1f), up, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                foreach (float sx in new[] { -hw - 0.01f, hw + 0.01f })
                    QuadF(mbN, new Vector3(sx, a.y - 0.02f, a.x - 1f), new Vector3(sx, bb.y - 0.02f, bb.x - 1f), new Vector3(sx, bb.y - 0.07f, bb.x - 1f), new Vector3(sx, a.y - 0.07f, a.x - 1f), new Vector3(Mathf.Sign(sx), 0, 0), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
            var sofa = new GameObject("Sillon_Amor"); sofa.transform.SetParent(g.transform, false); sofa.transform.localPosition = new Vector3(-1.2f, 0.25f, 0.6f); sofa.transform.localRotation = Quaternion.Euler(0, 90f, 0);
            EmitPB(sofa.transform, name + "_Sillon", mb, latexBlack, true, false, true);
            EmitPB(sofa.transform, name + "_SillonRibete", mbN, pink, false);
        }
        // barra con coctelera y botellas de neón
        Cube(g.transform, "Barra", new Vector3(2.2f, 0.25f + 0.5f, 1.5f), new Vector3(1.4f, 1.0f, 0.55f), black, true);
        Cube(g.transform, "Barra_Tapa", new Vector3(2.2f, 0.25f + 1.02f, 1.5f), new Vector3(1.5f, 0.04f, 0.65f), chrome, false);
        Cube(g.transform, "Barra_Neon", new Vector3(2.2f, 0.25f + 0.85f, 1.5f - 0.29f), new Vector3(1.4f, 0.03f, 0.02f), pink, false);
        Prim(g.transform, PrimitiveType.Cylinder, "Coctelera", new Vector3(1.85f, 1.27f + 0.13f, 1.45f), new Vector3(0.09f, 0.13f, 0.09f), chrome);
        Prim(g.transform, PrimitiveType.Sphere, "Coctelera_Tapa", new Vector3(1.85f, 1.27f + 0.28f, 1.45f), new Vector3(0.07f, 0.06f, 0.07f), chrome);
        var bott = new[] { pink, cyan, pink, cyan };
        for (int b = 0; b < 4; b++) Prim(g.transform, PrimitiveType.Cylinder, "Botella", new Vector3(2.2f + b * 0.17f, 1.27f + 0.14f, 1.62f), new Vector3(0.06f, 0.14f, 0.06f), bott[b]);
        Prim(g.transform, PrimitiveType.Cylinder, "Copa", new Vector3(2.05f, 1.27f + 0.07f, 1.32f), new Vector3(0.08f, 0.07f, 0.08f), glass);
        // mesa redonda y dos reposeras afuera, frente al mar
        float my = SandY(c.x + 0.6f, c.z - D / 2 - 1.6f) - c.y;   // la mesa y las reposeras de afuera apoyan en la arena
        Prim(g.transform, PrimitiveType.Cylinder, "Mesa_Pie", new Vector3(0.6f, my + 0.36f, -D / 2 - 1.6f), new Vector3(0.12f, 0.36f, 0.12f), chrome);
        Prim(g.transform, PrimitiveType.Cylinder, "Mesa_Tapa", new Vector3(0.6f, my + 0.73f, -D / 2 - 1.6f), new Vector3(0.9f, 0.02f, 0.9f), glass);
        Cube(g.transform, "Mesa_Col", new Vector3(0.6f, my + 0.4f, -D / 2 - 1.6f), new Vector3(0.9f, 0.8f, 0.9f), black, true).GetComponent<Renderer>().enabled = false;
        foreach (float lx in new[] { -1.0f, 2.2f })
        {
            float lz = c.z - D / 2 - 2.4f;
            Lounger(g.transform, new Vector3(c.x + lx, SandY(c.x + lx, lz), lz), 180f, k % 2 == 0 ? latexPink : latexBlack, chrome);
        }
        // luz cálida rosa adentro (horneada)
        var lg = new GameObject("Luz"); lg.transform.SetParent(g.transform, false); lg.transform.localPosition = new Vector3(0, H - 0.3f, 0);
        var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 7f; l.intensity = 1.8f; l.color = new Color(1f, 0.45f, 0.8f); l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.None;
    }

    // ---------------------------------------------------------------- árboles
    static string BeachTrees(Transform root)
    {
        var tr = new GameObject("Arboles_Playa"); tr.transform.SetParent(root);
        var cols = new[] { new Color(0.25f, 0.95f, 1f), new Color(1f, 0.18f, 0.65f), new Color(0.6f, 0.3f, 1f) };
        var mCyan = NeonMat("Tree_Cyan", cols[0], 1.1f); var mPink = NeonMat("Tree_Pink", cols[1], 1.1f); var mViol = NeonMat("Tree_Violet", cols[2], 1.2f);
        var mHeart = NeonMat("Tree_Heart", new Color(1f, 0.1f, 0.45f), 1.4f); var mHeart2 = NeonMat("Tree_HeartViolet", new Color(0.85f, 0.25f, 1f), 1.3f);
        var trunkM = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_BlackLacquer.mat");
        var ringM = NeonMat("Palm_Ring", cols[1], 3f);
        var rng = new System.Random(4242); float R01() => (float)rng.NextDouble();
        var fronds = new[] { new MB(), new MB() }; var palmT = new MB(); var rings = new MB();
        var spiralT = new MB(); var spiralC = new[] { new MB(), new MB() };
        var heartT = new MB(); var heartC = new[] { new MB(), new MB() };
        var colliders = new List<(Vector3, float)>();
        Physics.SyncTransforms();

        bool Free(Vector3 p, float rad)
        {
            foreach (var c in Physics.OverlapCapsule(p + Vector3.up * 1.2f, p + Vector3.up * 5f, rad))
                if (!(c is TerrainCollider) && !c.name.StartsWith("Playa_Arena") && !c.name.StartsWith("Lot_Deck") && !c.name.StartsWith("Acantilado")) return false;
            foreach (var q in colliders) if (Vector3.Distance(new Vector3(q.Item1.x, 0, q.Item1.z), new Vector3(p.x, 0, p.z)) < q.Item2 + rad) return false;
            return true;
        }
        float Ground(float x, float z, out bool ok)
        {
            ok = Physics.Raycast(new Vector3(x, 40f, z), Vector3.down, out var h, 80f) && (h.collider.name.StartsWith("Playa_Arena") || h.collider.name.StartsWith("Lot_Deck") || h.collider is TerrainCollider);
            return ok ? h.point.y : 0;
        }

        // ---- palmeras de playa (misma técnica que las del jardín) ----
        int np = 0;
        for (int k = 0; k < 40 && np < 18; k++)
        {
            float x = -38f + R01() * 114f, z = -17.5f - R01() * 14f;
            if (Mathf.Abs(x - LagoonC.x) < 10f && z > -27f) continue;
            float y = Ground(x, z, out bool ok); if (!ok || y < SeaY + 0.4f) continue;
            var p = new Vector3(x, y, z); if (!Free(p, 1.4f)) continue;
            float H = 6.5f + R01() * 3f; var bend = new Vector3(R01() - 0.5f, 0, -0.6f - R01() * 0.5f).normalized * (0.9f + R01() * 1.2f);  // se inclinan hacia el mar
            Vector3 prev = p;
            for (int s = 1; s <= 8; s++)
            {
                float t = s / 8f; var cur = p + Vector3.up * H * t + bend * t * t;
                FlatPrism(palmT, prev, cur, Mathf.Lerp(0.26f, 0.15f, t - 0.125f), Mathf.Lerp(0.26f, 0.15f, t), 6);
                if (s % 2 == 0) FlatPrism(rings, cur - Vector3.up * 0.05f, cur + Vector3.up * 0.05f, Mathf.Lerp(0.26f, 0.15f, t) + 0.03f, Mathf.Lerp(0.26f, 0.15f, t) + 0.03f, 6);
                prev = cur;
            }
            int fc = rng.Next(2);
            for (int f = 0; f < 9; f++)
            {
                float az = f * Mathf.PI * 2 / 9 + R01() * 0.3f; var dir = new Vector3(Mathf.Cos(az), 0, Mathf.Sin(az)); var side = Vector3.Cross(Vector3.up, dir); float L = 2.8f + R01() * 0.9f;
                for (int s = 0; s < 6; s++)
                {
                    float t0 = s / 6f, t1 = (s + 1) / 6f;
                    Vector3 c0 = prev + dir * L * t0 + Vector3.up * (0.6f * t0 - 1.9f * t0 * t0), c1 = prev + dir * L * t1 + Vector3.up * (0.6f * t1 - 1.9f * t1 * t1);
                    float w0 = 0.45f * Mathf.Sin(Mathf.PI * Mathf.Max(0.12f, t0)), w1 = 0.45f * Mathf.Sin(Mathf.PI * Mathf.Min(0.95f, t1));
                    Vector3 q0 = c0 - side * w0, q1 = c0 + side * w0, q2 = c1 - side * w1, q3 = c1 + side * w1;
                    FlatTri(fronds[fc], q0, q2, q1); FlatTri(fronds[fc], q1, q2, q3); FlatTri(fronds[fc], q0, q1, q2); FlatTri(fronds[fc], q1, q3, q2);
                }
            }
            colliders.Add((p, 1.6f)); TreeCol(tr.transform, p, H, 0.25f); np++;
        }

        // ---- árbol espiral: dos troncos que se enroscan y copa de discos facetados (tipo drago neón) ----
        int ns = 0;
        var spiralSpots = new List<Vector3>();
        for (int k = 0; k < 30 && spiralSpots.Count < 8; k++) spiralSpots.Add(new Vector3(-36f + R01() * 110f, 0, -19f - R01() * 9f));
        foreach (var s0 in new[] { new Vector3(-30f, 0, -4f), new Vector3(30f, 0, -6f), new Vector3(-44f, 0, 8f), new Vector3(44f, 0, 10f) }) spiralSpots.Add(s0);
        foreach (var s0 in spiralSpots)
        {
            float y = Ground(s0.x, s0.z, out bool ok); if (!ok) continue;
            var p = new Vector3(s0.x, y, s0.z); if (!Free(p, 1.8f)) continue;
            float H = 5.5f + R01() * 1.5f, twist = 2.2f + R01() * 0.8f, ph = R01() * 6.28f;
            for (int strand = 0; strand < 2; strand++)
            {
                Vector3 prev = p; float off = strand * Mathf.PI;
                for (int s = 1; s <= 14; s++)
                {
                    float t = s / 14f; float a = ph + off + t * twist * Mathf.PI; float rr = 0.35f * (1 - t * 0.5f);
                    var cur = p + Vector3.up * H * t + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rr;
                    FlatPrism(spiralT, prev, cur, Mathf.Lerp(0.17f, 0.08f, t), Mathf.Lerp(0.17f, 0.08f, t), 5); prev = cur;
                }
            }
            int ci = rng.Next(2); var top = p + Vector3.up * H;
            for (int d = 0; d < 3; d++)
            {
                float rr = 2.6f - d * 0.7f; var b = top + Vector3.up * (d * 0.55f - 0.2f);
                FlatCone(spiralC[ci], b, rr, 0.45f, 9, d * 0.35f);   // disco facetado con la base cerrada
            }
            colliders.Add((p, 2.6f)); TreeCol(tr.transform, p, H, 0.3f); ns++;
        }

        // ---- árbol corazón (~5 m): tronco curvo y copa de corazón inflado, facetado ----
        int nh = 0;
        var heartSpots = new List<Vector3> {
            new Vector3(-27f, 0, -9f), new Vector3(27f, 0, -9f), new Vector3(-46f, 0, -6f), new Vector3(46f, 0, -4f), new Vector3(-46f, 0, 22f), new Vector3(46f, 0, 24f),
            new Vector3(-14f, 0, -20f), new Vector3(16f, 0, -19f), new Vector3(-28f, 0, -19.5f), new Vector3(62f, 0, -20f), new Vector3(70f, 0, -24f), new Vector3(-38f, 0, -22f),
            new Vector3(-8f, 0, 24f), new Vector3(8f, 0, 25f) };
        foreach (var s0 in heartSpots)
        {
            float y = Ground(s0.x, s0.z, out bool ok); if (!ok) continue;
            var p = new Vector3(s0.x, y, s0.z); if (!Free(p, 1.6f)) continue;
            float trunkH = 2.3f + R01() * 0.4f; Vector3 prev = p; var sway = new Vector3(R01() - 0.5f, 0, R01() - 0.5f).normalized * 0.35f;
            for (int s = 1; s <= 6; s++)
            {
                float t = s / 6f; var cur = p + Vector3.up * trunkH * t + sway * Mathf.Sin(t * Mathf.PI);
                FlatPrism(heartT, prev, cur, Mathf.Lerp(0.22f, 0.13f, t - 1f / 6f), Mathf.Lerp(0.22f, 0.13f, t), 6); prev = cur;
            }
            float size = 1.35f + R01() * 0.25f;                         // ~2,9 m de ancho, copa de ~2,8 m de alto
            var center = prev + Vector3.up * size * 0.95f;
            float yaw = R01() * Mathf.PI * 2; var fwd = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw)); var right = Vector3.Cross(Vector3.up, fwd);
            HeartMesh(heartC[nh % 2], center, right, Vector3.up, fwd, size);
            colliders.Add((p, 1.8f)); TreeCol(tr.transform, p, trunkH + size * 2f, 0.22f); nh++;
        }

        EmitOne(tr.transform, "Beach_Palm_Fronds_Pink", fronds[0], mPink);
        EmitOne(tr.transform, "Beach_Palm_Fronds_Cyan", fronds[1], mCyan);
        EmitOne(tr.transform, "Beach_Palm_Trunks", palmT, trunkM);
        EmitOne(tr.transform, "Beach_Palm_Rings", rings, ringM);
        EmitOne(tr.transform, "Spiral_Trunks", spiralT, trunkM);
        EmitOne(tr.transform, "Spiral_Crowns_Violet", spiralC[0], mViol);
        EmitOne(tr.transform, "Spiral_Crowns_Cyan", spiralC[1], mCyan);
        EmitOne(tr.transform, "Heart_Trunks", heartT, trunkM);
        EmitOne(tr.transform, "Heart_Crowns_Pink", heartC[0], mHeart);
        EmitOne(tr.transform, "Heart_Crowns_Violet", heartC[1], mHeart2);
        return $"{np} palmeras de playa, {ns} árboles espiral, {nh} árboles corazón · ";
    }

    static void TreeCol(Transform parent, Vector3 p, float h, float r)
    {
        var col = new GameObject("TreeCol"); col.transform.SetParent(parent); col.transform.position = p + Vector3.up * h * 0.5f;
        var cc = col.AddComponent<CapsuleCollider>(); cc.radius = r; cc.height = h; col.isStatic = true;
    }

    // corazón inflado: contorno x = 16 sin³t, y = 13 cos t − 5 cos 2t − 2 cos 3t − cos 4t, "inflado" hacia ±fwd
    static void HeartMesh(MB mb, Vector3 c, Vector3 right, Vector3 up, Vector3 fwd, float size)
    {
        const int NT = 18, NP = 7; float depth = 0.55f;
        var pts = new Vector3[NT, NP + 1];
        for (int i = 0; i < NT; i++)
        {
            float t = i / (float)NT * Mathf.PI * 2;
            float hx = 16f * Mathf.Pow(Mathf.Sin(t), 3) / 17f, hy = (13f * Mathf.Cos(t) - 5f * Mathf.Cos(2 * t) - 2f * Mathf.Cos(3 * t) - Mathf.Cos(4 * t)) / 17f;
            for (int j = 0; j <= NP; j++)
            {
                float ph = -Mathf.PI / 2 + Mathf.PI * j / NP; float k = Mathf.Cos(ph);
                pts[i, j] = c + (right * hx * k + up * (hy * k + 0.05f)) * size + fwd * Mathf.Sin(ph) * depth * size;
            }
        }
        for (int i = 0; i < NT; i++)
            for (int j = 0; j < NP; j++)
            {
                int i2 = (i + 1) % NT;
                Vector3 a = pts[i, j], b = pts[i2, j], cc = pts[i2, j + 1], d = pts[i, j + 1];
                Vector3 mid = (a + b + cc + d) * 0.25f, outw = mid - c;
                var n1 = Vector3.Cross(b - a, cc - a); if (Vector3.Dot(n1, outw) < 0) { FlatTri(mb, a, cc, b); FlatTri(mb, a, d, cc); } else { FlatTri(mb, a, b, cc); FlatTri(mb, a, cc, d); }
            }
    }
}
