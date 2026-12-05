// BIMBOLAND 2049 — MAGLEV AÉREO (pedido 2026-11-17): medio de transporte que recorre todo el mapa sobre viaducto.
// Lazo cerrado: CONCIERTO (mar) → BOXES → RUEDA → AVENIDA (va por encima de la Av. Principal, donde irá la ampliación del
// circuito) → MANSIÓN·PLAYA → CONCIERTO. Rieles abiertos al centro: desde los vagones de piso de vidrio se ve abajo.
// La altura del viaducto se calcula sola: despeje sobre terreno y objetos, pendiente máx. 9 %, andenes planos.
// Menú: Bimbo Mansion > Rebuild Maglev. Idempotente: regenera Maglev_v1. Métricas en el log.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static class BuildMaglev
{
    const string MatDir = "Assets/BimboMansion/Materials/Maglev";
    const string MeshDir = "Assets/BimboMansion/Meshes/Maglev";
    const float Grade = 0.09f, Clear = 12f, SeaClear = 9f, RailGap = 1.7f, RideH = 0.6f, PlatformHalfLen = 34f;

    // puntos de control (x, z) del lazo; nombre = estación
    static readonly (float x, float z, string st)[] Ctrl =
    {
        (15, -168, null), (-40, -172, "CONCIERTO"), (-95, -163, null), (-128, -118, null), (-141, -62, null),
        (-142, -8, "BOXES"), (-147, 42, null), (-172, 88, null), (-203, 122, "RUEDA"), (-226, 168, null), (-221, 232, null),
        (-196, 270, null), (-150, 280, null), (-90, 280, null), (-20, 280, "AVENIDA"), (50, 280, null), (118, 280, null),
        (172, 268, null), (214, 226, null), (238, 160, null), (236, 88, null), (210, 24, null), (163, -22, "MANSIÓN · PLAYA"),
        (118, -62, null), (70, -128, null),
    };
    static readonly string[] Excluir = { "Exterior_v2", "Balloons_v1", "Sky_Drones_v1", "SkyBattle_v1", "Meteor_v1", "Orbital_v1", "Concierto_v1",
        "NeonTrees_v1", "PostFX_2049", "Lighting_2049", "Maglev_v1", "DayNight_v1", "Cinematic_v1", "TempCamera", "Main Camera", "PixelArt_v1", "Concierto_Portales_v1" };

    [MenuItem("Bimbo Mansion/Rebuild Maglev")]
    public static void Menu() { Debug.Log(Build()); }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
    static Material M(string name, string hex, float metal, float smooth, Color? emit = null)
    {
        var m = BuildExterior.LoadOrCreate(MatDir + "/" + name + ".mat", "Standard");
        m.color = Hex(hex); m.SetFloat("_Metallic", metal); m.SetFloat("_Glossiness", smooth);
        if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
        m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
    }
    static Material Glass()
    {
        var m = BuildExterior.LoadOrCreate(MatDir + "/Vidrio.mat", "Standard");
        m.SetFloat("_Mode", 3); m.SetOverrideTag("RenderType", "Transparent"); m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0); m.DisableKeyword("_ALPHATEST_ON"); m.DisableKeyword("_ALPHABLEND_ON");
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); m.renderQueue = 3000; m.color = new Color(0.55f, 0.75f, 1f, 0.12f); m.SetFloat("_Metallic", 0.2f); m.SetFloat("_Glossiness", 0.97f);
        EditorUtility.SetDirty(m); return m;
    }
    static Material mBody, mDark, mChrome, mPink, mCyan, mGlass, mSeat, mRoofGrid, mPillar, mPlatform;

    static GameObject Box(Transform p, string n, Vector3 lp, Vector3 s, Material m, bool col = false, Vector3? eul = null)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localScale = s;
        if (eul.HasValue) g.transform.localEulerAngles = eul.Value;
        if (!col) Object.DestroyImmediate(g.GetComponent<Collider>());
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }
    static TextMeshPro Text(Transform p, string n, Vector3 lp, Quaternion rot, string text, float size, Vector2 box, Color c)
    {
        var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localRotation = rot;
        var t = g.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = c; t.enableWordWrapping = false; t.rectTransform.sizeDelta = box;
        var fm = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Theme2049/TMP_Cartel_Neon.mat"); if (fm != null) t.fontSharedMaterial = fm;
        return t;
    }

    // ---------------------------------------------------------------- mallas combinadas
    class Batch
    {
        readonly Dictionary<Material, List<CombineInstance>> parts = new Dictionary<Material, List<CombineInstance>>();
        static Mesh cube;
        public void Add(Material m, Vector3 pos, Quaternion rot, Vector3 size)
        {
            if (cube == null) cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (!parts.TryGetValue(m, out var l)) { l = new List<CombineInstance>(); parts[m] = l; }
            l.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(pos, rot, size) });
        }
        public int Emit(Transform parent, string name)
        {
            int k = 0, v = 0;
            foreach (var kv in parts)
                for (int s = 0; s < kv.Value.Count; s += 2000)
                {
                    var slice = kv.Value.GetRange(s, Mathf.Min(2000, kv.Value.Count - s));
                    var mesh = new Mesh { name = name + "_" + k, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.CombineMeshes(slice.ToArray(), true, true); mesh.RecalculateBounds();
                    string mp = MeshDir + "/" + name + "_" + k + ".asset"; AssetDatabase.DeleteAsset(mp); AssetDatabase.CreateAsset(mesh, mp);
                    var go = new GameObject(name + "_" + k); go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = kv.Key; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic); v += mesh.vertexCount; k++;
                }
            return v;
        }
    }

    // ---------------------------------------------------------------- trazado
    static Vector3 CR(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {   // Catmull-Rom centrípeta
        float a = 0.5f;
        float t0 = 0, t1 = t0 + Mathf.Pow((p1 - p0).magnitude, a), t2 = t1 + Mathf.Pow((p2 - p1).magnitude, a), t3 = t2 + Mathf.Pow((p3 - p2).magnitude, a);
        float u = Mathf.Lerp(t1, t2, t);
        Vector3 A1 = (t1 - u) / (t1 - t0) * p0 + (u - t0) / (t1 - t0) * p1, A2 = (t2 - u) / (t2 - t1) * p1 + (u - t1) / (t2 - t1) * p2, A3 = (t3 - u) / (t3 - t2) * p2 + (u - t2) / (t3 - t2) * p3;
        Vector3 B1 = (t2 - u) / (t2 - t0) * A1 + (u - t0) / (t2 - t0) * A2, B2 = (t3 - u) / (t3 - t1) * A2 + (u - t1) / (t3 - t1) * A3;
        return (t2 - u) / (t2 - t1) * B1 + (u - t1) / (t2 - t1) * B2;
    }

    static float GroundAt(Vector3 p)
    {
        if (Physics.Raycast(new Vector3(p.x, 900, p.z), Vector3.down, out var h, 1800f, ~0, QueryTriggerInteraction.Ignore)) return Mathf.Max(h.point.y, BuildExterior.SeaTop);
        return BuildExterior.SeaTop;
    }

    public static string Build()
    {
        BuildExterior.EnsureDir(MatDir); BuildExterior.EnsureDir(MeshDir);
        foreach (var n in new[] { "BMMaglev", "BMSeat", "BMTeleport" }) BuildFacades.EnsureProgram(n);
        var old = GameObject.Find("Maglev_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Maglev_v1"); var R = root.transform;
        var log = new System.Text.StringBuilder("[Maglev] ");
        mBody = M("Carroceria_Perla", "#F3E4F0", 0.35f, 0.92f); mDark = M("Oscuro", "#0B0814", 0.4f, 0.7f); mChrome = M("Cromo", "#D6D6E6", 1f, 0.9f);
        mPink = M("Neon_Rosa", "#000000", 0, 0.5f, new Color(3.2f, 0.4f, 1.9f)); mCyan = M("Neon_Cian", "#000000", 0, 0.5f, new Color(0.3f, 2.4f, 3.2f));
        mGlass = Glass(); mSeat = M("Asiento_Latex", "#14101C", 0.1f, 0.95f); mPillar = M("Pilar", "#E9DDEA", 0.2f, 0.8f); mPlatform = M("Anden", "#141020", 0.3f, 0.8f);
        mRoofGrid = Theme2049.GridAt(MatDir + "/Techo_Malla.mat", "#04030A", 0.95f, "#3FF3FF", "#FF2EA6", 1.2f, 4f, 0.05f, 0.9f, 1f, 1f);

        // ---- 1) curva cerrada → un punto por metro
        int nc = Ctrl.Length; var dense = new List<Vector3>();
        for (int i = 0; i < nc; i++)
        {
            Vector3 P(int k) { var c = Ctrl[(k % nc + nc) % nc]; return new Vector3(c.x, 0, c.z); }
            for (int j = 0; j < 60; j++) dense.Add(CR(P(i - 1), P(i), P(i + 1), P(i + 2), j / 60f));
        }
        var pts = new List<Vector3> { dense[0] }; float acc = 0;
        for (int i = 1; i <= dense.Count; i++)
        {
            Vector3 a = dense[i - 1], b = dense[i % dense.Count]; float d = (b - a).magnitude;
            while (acc + d >= 1f) { float t = (1f - acc) / d; a = Vector3.Lerp(a, b, t); d = (b - a).magnitude; acc = 0; pts.Add(a); }
            acc += d;
        }
        int N = pts.Count;
        // estaciones: metro más cercano a cada punto de control con nombre
        var stS = new List<float>(); var stNames = new List<string>();
        foreach (var c in Ctrl.Where(c => c.st != null))
        {
            int best = 0; float bd = 1e9f; var cp = new Vector3(c.x, 0, c.z);
            for (int i = 0; i < N; i++) { float d = (pts[i] - cp).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            stS.Add(best); stNames.Add(c.st);
        }

        // ---- 2) despeje: terreno + objetos (bounds de renderers activos, sin cielo/mar/árboles)
        Physics.SyncTransforms();
        var obs = new List<Bounds>();
        foreach (var r in Object.FindObjectsOfType<Renderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue;
            var top = r.transform; while (top.parent != null) top = top.parent;
            if (Excluir.Contains(top.name)) continue;
            var b = r.bounds; if (b.size.x > 150f || b.size.z > 150f || b.min.y > 140f) continue;
            obs.Add(b);
        }
        var clear = new float[N]; var why = new string[N];
        for (int i = 0; i < N; i++)
        {
            float g = GroundAt(pts[i]); bool sea = g <= BuildExterior.SeaTop + 0.01f;
            clear[i] = g + (sea ? SeaClear + 7.9f : Clear);
            foreach (var b in obs)
            {
                if (pts[i].x < b.min.x - 6f || pts[i].x > b.max.x + 6f || pts[i].z < b.min.z - 6f || pts[i].z > b.max.z + 6f) continue;
                if (b.max.y + 5f > clear[i]) { clear[i] = b.max.y + 5f; why[i] = "obj"; }
            }
        }
        // ---- 3) perfil: andenes planos, pendiente máx., suavizado
        var h = (float[])clear.Clone();
        void Limit() { for (int pass = 0; pass < 3; pass++) { for (int i = 1; i < N * 2; i++) { int a = i % N, b = (i - 1) % N; h[a] = Mathf.Max(h[a], h[b] - Grade); } for (int i = N * 2; i > 0; i--) { int a = i % N, b = (i + 1) % N; h[a] = Mathf.Max(h[a], h[b] - Grade); } } }
        void Flat() { foreach (var s in stS) { float mx = 0; for (int k = -(int)PlatformHalfLen - 6; k <= PlatformHalfLen + 6; k++) mx = Mathf.Max(mx, h[((int)s + k + N) % N]); for (int k = -(int)PlatformHalfLen - 6; k <= PlatformHalfLen + 6; k++) h[((int)s + k + N) % N] = mx; } }
        Limit(); Flat(); Limit();
        for (int it = 0; it < 3; it++)
        {
            var sm = new float[N]; const int W = 18;
            for (int i = 0; i < N; i++) { float s = 0; for (int k = -W; k <= W; k++) s += h[(i + k + N) % N]; sm[i] = s / (2 * W + 1); }
            for (int i = 0; i < N; i++) h[i] = Mathf.Max(sm[i], clear[i]);
            Flat(); Limit();
        }
        for (int i = 0; i < N; i++) pts[i] = new Vector3(pts[i].x, h[i], pts[i].z);
        float maxG = 0, minR = 1e9f; int nObj = 0;
        for (int i = 0; i < N; i++)
        {
            maxG = Mathf.Max(maxG, Mathf.Abs(h[(i + 1) % N] - h[i]));
            Vector3 a = pts[(i - 8 + N) % N], b = pts[i], c = pts[(i + 8) % N]; a.y = b.y = c.y = 0;
            float ang = Vector3.Angle(b - a, c - b) * Mathf.Deg2Rad; if (ang > 1e-4f) minR = Mathf.Min(minR, 8f / ang);
            if (why[i] == "obj") nObj++;
        }
        log.Append($"lazo {N} m · pendiente máx {maxG * 100:0.0}% · radio mín {minR:0} m · {nObj} m elevados por objetos · altura {h.Min():0}–{h.Max():0} m · ");

        // ---- 4) viaducto: dos rieles abiertos + durmientes + pilares (pórticos sobre la avenida, sin pisar la pista)
        var track = new List<Vector3>();
        var cl = "Assets/BimboMansion/Track/centerline.txt";
        if (File.Exists(cl)) foreach (var line in File.ReadAllLines(cl)) { var p = line.Split(' '); if (p.Length >= 3 && float.TryParse(p[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x) && float.TryParse(p[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var z)) track.Add(new Vector3(x, 0, z)); }
        bool OnTrack(Vector3 p) { foreach (var t in track) if ((new Vector2(t.x - p.x, t.z - p.z)).sqrMagnitude < 11f * 11f) return true; return false; }
        Vector3 Tan(int i) { var d = pts[(i + 2) % N] - pts[(i - 2 + N) % N]; return d.normalized; }
        var via = new GameObject("Viaducto").transform; via.SetParent(R, false);
        var bt = new Batch(); int nPil = 0, nPort = 0;
        for (int i = 0; i < N; i += 2)
        {
            Vector3 p = pts[i], f = Tan(i), side = Vector3.Cross(Vector3.up, new Vector3(f.x, 0, f.z).normalized); var rot = Quaternion.LookRotation(f, Vector3.up);
            foreach (int s in new[] { -1, 1 })
            {
                bt.Add(mPillar, p + side * s * RailGap + Vector3.down * 0.45f, rot, new Vector3(0.7f, 0.9f, 2.05f));
                bt.Add(s < 0 ? mPink : mCyan, p + side * s * (RailGap + 0.37f) + Vector3.down * 0.25f, rot, new Vector3(0.05f, 0.12f, 2.05f));
            }
            if (i % 6 == 0) bt.Add(mDark, p + Vector3.down * 0.95f, rot, new Vector3(RailGap * 2 + 0.8f, 0.3f, 0.6f));
        }
        for (int i = 0; i < N; i += 30)
        {
            bool nearSt = stS.Any(s => Mathf.Abs(Mathf.DeltaAngle(0, 0) + ((i - s + N) % N > N / 2 ? (i - s + N) % N - N : (i - s + N) % N)) < PlatformHalfLen + 4);
            int k = i; bool ok = false;
            foreach (int off in new[] { 0, 5, -5, 10, -10, 14, -14 }) { k = (i + off + N) % N; if (!OnTrack(pts[k])) { ok = true; break; } }
            if (!ok) continue;
            Vector3 p = pts[k]; Vector3 f = Tan(k);
            if (BuildCiudad.InCorridor(p, 2f) && Mathf.Abs(f.x) > 0.9f)
            {   // pórtico: un pilar en cada vereda y viga transversal (la calzada queda libre para la ampliación)
                foreach (int s in new[] { -1, 1 })
                {
                    var b = new Vector3(p.x, BuildCiudad.AvY, BuildCiudad.AvZ + s * (BuildCiudad.RoadHalf + 2.5f));
                    float hh = p.y - 1.1f - b.y; bt.Add(mPillar, b + Vector3.up * hh / 2, Quaternion.identity, new Vector3(1.4f, hh, 1.4f));
                    bt.Add(mPink, b + Vector3.up * hh / 2 + Vector3.right * 0.71f, Quaternion.identity, new Vector3(0.06f, hh, 0.3f));
                }
                bt.Add(mPillar, new Vector3(p.x, p.y - 1.5f, BuildCiudad.AvZ), Quaternion.identity, new Vector3(1.2f, 0.9f, (BuildCiudad.RoadHalf + 2.5f) * 2 + 1.4f));
                nPort++; continue;
            }
            float g = GroundAt(p); float top = p.y - 1.1f; if (top - g < 1f) continue;
            var rot = Quaternion.LookRotation(new Vector3(f.x, 0, f.z), Vector3.up);
            bt.Add(mPillar, new Vector3(p.x, (top + g) / 2 - 0.5f, p.z), rot, new Vector3(1.8f, top - g + 1f, 2.6f));
            bt.Add(mDark, new Vector3(p.x, top - 0.3f, p.z), rot, new Vector3(RailGap * 2 + 1.4f, 0.6f, 2.6f));
            bt.Add(mCyan, new Vector3(p.x, (top + g) / 2, p.z) + rot * new Vector3(0.91f, 0, 0), rot, new Vector3(0.05f, top - g, 0.25f));
            nPil++; _ = nearSt;
        }
        int vv = bt.Emit(via, "Viaducto");
        log.Append($"viaducto {vv / 1000}k vért, {nPil} pilares, {nPort} pórticos sobre la avenida · ");

        // ---- 5) estaciones (andén a ambos lados, techo de arcos, cartel, tablero, ascensor-teletransporte)
        var boards = new List<TextMeshPro>();
        var groundTargets = new List<Transform>();
        for (int si = 0; si < stS.Count; si++)
        {
            int s = (int)stS[si]; Vector3 p = pts[s], f = Tan(s); f.y = 0; f.Normalize();
            var st = new GameObject("Estacion_" + si + "_" + stNames[si]).transform; st.SetParent(R, false); st.SetPositionAndRotation(p, Quaternion.LookRotation(f, Vector3.up));
            float floorY = RideH + 0.05f;   // altura del piso de los vagones sobre el riel
            foreach (int sd in new[] { -1, 1 })
            {
                Box(st, "Anden", new Vector3(sd * 4.6f, floorY - 0.25f, 0), new Vector3(4.2f, 0.5f, PlatformHalfLen * 2), mPlatform, true);
                Box(st, "Anden_Borde", new Vector3(sd * 2.55f, floorY + 0.01f, 0), new Vector3(0.12f, 0.02f, PlatformHalfLen * 2), sd < 0 ? mPink : mCyan);
                var rail = Box(st, "Baranda", new Vector3(sd * 6.7f, floorY + 0.55f, 0), new Vector3(0.1f, 1.1f, PlatformHalfLen * 2), mGlass, true);
                Box(st, "Baranda_Led", new Vector3(sd * 6.7f, floorY + 1.12f, 0), new Vector3(0.12f, 0.06f, PlatformHalfLen * 2), mPink);
                _ = rail;
            }
            for (int a = -5; a <= 5; a++)
            {
                float z = a * 6.4f;
                for (int q = 0; q <= 8; q++)
                {
                    float ang = Mathf.PI * q / 8f; var pos = new Vector3(-Mathf.Cos(ang) * 6.8f, floorY + Mathf.Sin(ang) * 5.2f, z);
                    var seg = Box(st, "Arco", pos, new Vector3(0.22f, 0.22f, 0.22f), q % 2 == 0 ? mPink : mChrome);
                    seg.transform.localScale = new Vector3(0.25f, 2.7f, 0.25f); seg.transform.localRotation = Quaternion.Euler(0, 0, -ang * Mathf.Rad2Deg);
                }
            }
            Box(st, "Techo", new Vector3(0, floorY + 5.25f, 0), new Vector3(10f, 0.08f, PlatformHalfLen * 2), mRoofGrid);
            foreach (int e in new[] { -1, 1 })   // cartel de dos caras en cada punta del andén
                Text(st, "Nombre", new Vector3(0, floorY + 6.6f, e * (PlatformHalfLen + 0.1f)), Quaternion.Euler(0, e > 0 ? 180 : 0, 0), "<color=#3FE8FF>MAGLEV</color> · <color=#FF3FB0>" + stNames[si] + "</color>", 26, new Vector2(16, 2), Color.white);
            foreach (int sd in new[] { -1, 1 })
            {
                var t = Text(st, "Tablero", new Vector3(sd * 6.55f, floorY + 2.4f, 4f), Quaternion.Euler(0, sd < 0 ? -90 : 90, 0), "MAGLEV", 3.2f, new Vector2(3.6f, 1.4f), new Color(0.8f, 0.95f, 1f));
                Box(st, "Tablero_Fondo", new Vector3(sd * 6.62f, floorY + 2.4f, 4f), new Vector3(0.05f, 1.6f, 3.9f), mDark);
                if (sd > 0) boards.Add(t); else boards.Add(t);
            }
            // ascensor (teletransporte): abajo ↔ andén
            Vector3 lat = Vector3.Cross(Vector3.up, f);
            Vector3 gp = p + lat * 9f; gp.y = GroundAt(gp) + 0.05f;
            if (stNames[si] == "AVENIDA") gp = new Vector3(p.x + 6f, BuildCiudad.AvY + 0.3f, BuildCiudad.AvZ - BuildCiudad.RoadHalf - 3f);
            if (stNames[si] == "CONCIERTO") gp = BuildConcierto.Center + new Vector3(7f, 0.1f, 84f);   // al lado (no encima) del punto de llegada de los portales
            var down = new GameObject("TP_Abajo_" + si).transform; down.SetParent(R, false); down.position = gp; down.rotation = Quaternion.LookRotation(-lat);
            var up = new GameObject("TP_Anden_" + si).transform; up.SetParent(st, false); up.localPosition = new Vector3(4.6f, floorY + 0.05f, -8f); up.localRotation = Quaternion.Euler(0, -90, 0);
            Panel(st, "Panel_Bajar", st.TransformPoint(new Vector3(6.6f, floorY + 1.5f, -12f)), Quaternion.LookRotation(st.right), "BAJAR A TIERRA", down, mCyan);
            var kiosk = new GameObject("Ascensor_" + stNames[si]).transform; kiosk.SetParent(R, false); kiosk.position = gp; kiosk.rotation = Quaternion.LookRotation(-lat);
            Box(kiosk, "Columna", new Vector3(0, 1.6f, 0.6f), new Vector3(1.4f, 3.2f, 0.4f), mDark, true);
            Box(kiosk, "Columna_Led", new Vector3(0, 3.25f, 0.4f), new Vector3(1.4f, 0.08f, 0.05f), mPink);
            Text(kiosk, "Rotulo", new Vector3(0, 3.6f, 0.35f), Quaternion.identity, "<color=#3FE8FF>MAGLEV</color> · " + stNames[si], 4f, new Vector2(4, 0.6f), Color.white);
            Panel(kiosk, "Panel_Subir", kiosk.TransformPoint(new Vector3(0, 1.5f, 0.38f)), kiosk.rotation, "SUBIR AL MAGLEV", up, mPink);
            groundTargets.Add(down);
        }
        log.Append($"{stS.Count} estaciones: {string.Join(", ", stNames.Select((n, i) => n + " " + pts[(int)stS[i]].y.ToString("0") + "m"))} · ");

        // ---- 6) tren: 3 vagones de piso de vidrio, asientos VRCStation
        var cars = new List<Transform>();
        for (int c = 0; c < 3; c++) cars.Add(BuildCar(R, c, c == 0, c == 2));
        var hum = cars[1].gameObject.AddComponent<AudioSource>(); hum.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BimboMansion/Audio/Ambience/elevator_loop.wav");
        hum.loop = true; hum.playOnAwake = true; hum.spatialBlend = 1f; hum.dopplerLevel = 1f; hum.rolloffMode = AudioRolloffMode.Linear; hum.minDistance = 6f; hum.maxDistance = 140f; hum.volume = 0.4f;
        cars[1].gameObject.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();

        // ---- 7) horario
        float vmax = 20f, accl = 1.1f, dwell = 20f; var arrive = new List<float>(); var travel = new List<float>(); float tAcc = 0;
        for (int i = 0; i < stS.Count; i++)
        {
            float D = stS[(i + 1) % stS.Count] - stS[i]; if (D <= 0) D += N;
            float ta = vmax / accl, T = D < vmax * ta ? 2f * Mathf.Sqrt(D / accl) : D / vmax + ta;
            arrive.Add(tAcc); travel.Add(T); tAcc += dwell + T;
        }
        var ctl = UdonSharpUndo.AddComponent<BMMaglev>(root);
        ctl.pts = pts.ToArray(); ctl.stS = stS.ToArray(); ctl.arrive = arrive.ToArray(); ctl.travel = travel.ToArray(); ctl.stNames = stNames.ToArray();
        ctl.period = tAcc; ctl.dwell = dwell; ctl.vmax = vmax; ctl.acc = accl; ctl.cars = cars.ToArray(); ctl.carSpacing = 17.5f; ctl.rideHeight = RideH;
        ctl.boards = boards.Where((b, i) => i % 2 == 1).ToArray(); ctl.hum = hum;
        UdonSharpEditorUtility.CopyProxyToUdon(ctl);
        // tren estacionado en la primera estación (para el editor)
        for (int c = 0; c < 3; c++) { int s = ((int)stS[0] + 17 - c * 17 + N) % N; var f = pts[(s + 4) % N] - pts[(s - 4 + N) % N]; cars[c].SetPositionAndRotation(pts[s] + Vector3.up * RideH, Quaternion.LookRotation(f.normalized)); }
        log.Append($"vuelta completa {tAcc / 60f:0.0} min ({string.Join(" · ", travel.Select(t => t.ToString("0") + "s"))}) · ");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        return log.ToString();
    }

    static void Panel(Transform parent, string nm, Vector3 pos, Quaternion rot, string label, Transform target, Material frame)
    {
        var p = new GameObject(nm); p.transform.SetParent(parent, true); p.transform.SetPositionAndRotation(pos, rot);
        Box(p.transform, "Marco", Vector3.zero, new Vector3(1.1f, 0.62f, 0.04f), frame);
        Box(p.transform, "Pantalla", new Vector3(0, 0, -0.012f), new Vector3(1.04f, 0.56f, 0.03f), mDark);
        Text(p.transform, "Texto", new Vector3(0, 0, -0.03f), Quaternion.identity, "<color=#FF4FB8>MAGLEV</color>\n" + label, 1.6f, new Vector2(1f, 0.5f), new Color(0.25f, 0.95f, 1f));
        var bc = p.AddComponent<BoxCollider>(); bc.size = new Vector3(1.1f, 0.62f, 0.1f);
        var tp = UdonSharpUndo.AddComponent<BMTeleport>(p); tp.target = target; tp.InteractionText = label; UdonSharpEditorUtility.CopyProxyToUdon(tp);
    }

    // vagón de 16 m: origen = centro a la altura del piso; +z = hacia adelante
    static Transform BuildCar(Transform parent, int idx, bool front, bool back)
    {
        var c = new GameObject("Vagon_" + idx).transform; c.SetParent(parent, false);
        const float L = 16f, W = 3.3f, H = 2.9f;
        Box(c, "Piso_Vidrio", new Vector3(0, 0, 0), new Vector3(W - 0.3f, 0.06f, L - 0.4f), mGlass);
        foreach (int s in new[] { -1, 1 })
        {
            Box(c, "Faldon", new Vector3(s * W / 2, -0.15f, 0), new Vector3(0.18f, 0.9f, L), mBody);
            Box(c, "Banda_Neon", new Vector3(s * (W / 2 + 0.1f), 0.32f, 0), new Vector3(0.04f, 0.1f, L), mCyan);
            Box(c, "Ventanal", new Vector3(s * W / 2, 0.3f + (H - 0.3f) / 2, 0), new Vector3(0.05f, H - 0.3f, L), mGlass);
            Box(c, "Larguero_Piso", new Vector3(s * (W / 2 - 0.15f), -0.05f, 0), new Vector3(0.3f, 0.12f, L), mChrome);
            Box(c, "Larguero_Techo", new Vector3(s * W / 2, H, 0), new Vector3(0.2f, 0.2f, L), mBody);
            Box(c, "Techo_Neon", new Vector3(s * (W / 2 + 0.11f), H - 0.05f, 0), new Vector3(0.04f, 0.08f, L), mPink);
            for (float z = -L / 2; z <= L / 2 + 0.01f; z += 2f) Box(c, "Montante", new Vector3(s * W / 2, H / 2, z), new Vector3(0.12f, H, 0.12f), mChrome);
            for (float z = -L / 2 + 0.5f; z < L / 2; z += 3f) Box(c, "Patin", new Vector3(s * RailGap, -0.45f, z + 1f), new Vector3(0.9f, 0.3f, 1.8f), mDark);
        }
        Box(c, "Techo_Vidrio", new Vector3(0, H + 0.05f, 0), new Vector3(W, 0.05f, L), mRoofGrid);
        foreach (int e in new[] { -1, 1 })
        {
            bool nose = (e > 0 && front) || (e < 0 && back);
            if (nose)
            {
                var n = GameObject.CreatePrimitive(PrimitiveType.Sphere); n.name = "Nariz"; Object.DestroyImmediate(n.GetComponent<Collider>()); n.transform.SetParent(c, false);
                n.transform.localPosition = new Vector3(0, H * 0.42f, e * L / 2); n.transform.localScale = new Vector3(W, H + 0.4f, 7f); n.GetComponent<Renderer>().sharedMaterial = mBody;
                var wsh = GameObject.CreatePrimitive(PrimitiveType.Sphere); wsh.name = "Parabrisas"; Object.DestroyImmediate(wsh.GetComponent<Collider>()); wsh.transform.SetParent(c, false);
                wsh.transform.localPosition = new Vector3(0, H * 0.62f, e * (L / 2 + 0.9f)); wsh.transform.localScale = new Vector3(W * 0.82f, H * 0.6f, 4.6f); wsh.GetComponent<Renderer>().sharedMaterial = mDark;
                Box(c, "Faro", new Vector3(0, 0.45f, e * (L / 2 + 3.3f)), new Vector3(1.8f, 0.12f, 0.1f), e > 0 ? mCyan : mPink);
            }
            else Box(c, "Fuelle", new Vector3(0, H / 2, e * (L / 2 + 0.6f)), new Vector3(W - 0.4f, H - 0.2f, 1.2f), mDark);
        }
        // asientos: 3 filas × 2 a cada lado, mirando hacia adelante (por los costados se ve el piso de vidrio al medio)
        int ns = 0;
        for (int row = 0; row < 3; row++)
            foreach (int s in new[] { -1, 1 })
            {
                float z = -4.5f + row * 4.5f, x = s * 1.05f;
                var seat = new GameObject("Asiento_" + ns); seat.transform.SetParent(c, false); seat.transform.localPosition = new Vector3(x, 0.05f, z);
                Box(seat.transform, "Cojin", new Vector3(0, 0.42f, 0), new Vector3(0.62f, 0.14f, 0.6f), mSeat);
                Box(seat.transform, "Respaldo", new Vector3(0, 0.85f, -0.3f), new Vector3(0.62f, 0.8f, 0.12f), mSeat);
                Box(seat.transform, "Ribete", new Vector3(0, 1.26f, -0.3f), new Vector3(0.64f, 0.05f, 0.14f), mPink);
                Box(seat.transform, "Pata", new Vector3(0, 0.18f, 0), new Vector3(0.1f, 0.36f, 0.1f), mChrome);
                var bc = seat.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.6f, -0.05f); bc.size = new Vector3(0.65f, 1.0f, 0.7f); bc.isTrigger = true;
                var anchor = new GameObject("Entrada"); anchor.transform.SetParent(seat.transform, false); anchor.transform.localPosition = new Vector3(0, 0.45f, 0.05f);
                var vs = seat.AddComponent<VRC.SDK3.Components.VRCStation>(); vs.stationEnterPlayerLocation = anchor.transform; vs.stationExitPlayerLocation = anchor.transform;
                vs.PlayerMobility = VRC.SDKBase.VRCStation.Mobility.Immobilize; vs.seated = true; vs.disableStationExit = false; vs.canUseStationFromStation = true;
                var bs = UdonSharpUndo.AddComponent<BMSeat>(seat); bs.InteractionText = "Viajar en el maglev"; UdonSharpEditorUtility.CopyProxyToUdon(bs);
                ns++;
            }
        return c;
    }
}
