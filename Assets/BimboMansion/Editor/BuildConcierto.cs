// BIMBOLAND 2049 — ESCENARIO DE ROCK FLOTANTE (pedido 2026-11-17).
// Plataforma en el mar al sur del circuito, del porte de una cancha de fútbol: escenario techado con truss, line arrays
// izquierdo/derecho (estéreo espacial con doppler), pantallas LED, consola FOH al medio de la cancha,
// cabezales móviles, láseres, lanzallamas y fuegos artificiales, selector de canciones MIDI y batería con la butaca
// de la baterista (Kuroki: se coloca cuando se confirme la licencia; por ahora hay un marcador).
// Muelle del maglev (fase 2) con portales provisorios desde el hall y los boxes.
// Menú: Bimbo Mansion > Rebuild Concierto. Idempotente: regenera "Concierto_v1" y los portales.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static class BuildConcierto
{
    const string MatDir = "Assets/BimboMansion/Materials/Concierto";
    const string MeshDir = "Assets/BimboMansion/Meshes/Concierto";
    const string AudioDir = "Assets/BimboMansion/Audio/Concierto";
    public static readonly Vector3 Center = new Vector3(-40f, 0f, -260f);   // centro de la plataforma (mar, ~200 m de la costa)

    // --------------------------------------------------------------------------------------------- canciones
    static readonly (string file, string title)[] Songs =
    {
        ("01_blackrose_overdrive", "Blackrose Overdrive"),
        ("02_maglev_nights", "Maglev Nights"),
        ("03_chrome_heels_riot", "Chrome Heels Riot"),
        ("04_neon_tide", "Neon Tide"),
    };

    [MenuItem("Bimbo Mansion/Rebuild Concierto")]
    public static void Menu() { Debug.Log(Build()); }

    // --------------------------------------------------------------------------------------------- materiales
    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
    static Material M(string name, string hex, float metal, float smooth, Color? emit = null)
    {
        var m = BuildExterior.LoadOrCreate(MatDir + "/" + name + ".mat", "Standard");
        m.color = Hex(hex); m.SetFloat("_Metallic", metal); m.SetFloat("_Glossiness", smooth);
        if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
        else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
        m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
    }
    static Material Beam(string name, Color c, float intensity, float kind = 0)
    {
        var m = BuildExterior.LoadOrCreate(MatDir + "/" + name + ".mat", "BimboMansion/LightBeam");
        m.SetColor("_Color", c); m.SetFloat("_Intensity", intensity); m.SetFloat("_Kind", kind); EditorUtility.SetDirty(m); return m;
    }
    static Material TV(string name, int mode, float aspect, float seed)
    {
        var m = BuildExterior.LoadOrCreate(MatDir + "/" + name + ".mat", "BimboMansion/TVScreen");
        m.SetFloat("_Mode", mode); m.SetFloat("_Aspect", aspect); m.SetFloat("_Seed", seed); m.SetFloat("_Bright", 2.2f); EditorUtility.SetDirty(m); return m;
    }
    static Material Particle(string name, Color tint)
    {
        var m = BuildExterior.LoadOrCreate(MatDir + "/" + name + ".mat", "Legacy Shaders/Particles/Additive");
        var def = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
        if (def != null) m.mainTexture = def.mainTexture;
        m.SetColor("_TintColor", tint); EditorUtility.SetDirty(m); return m;
    }

    static Material mDeck, mDark, mBlack, mChrome, mTruss, mPink, mCyan, mViolet, mGold, mHead, mShell, mGrille, mStage, mWater;

    // --------------------------------------------------------------------------------------------- primitivas
    static GameObject Box(Transform p, string name, Vector3 lp, Vector3 size, Material m, bool col = false, Vector3? euler = null)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(p, false);
        g.transform.localPosition = lp; g.transform.localScale = size; if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        g.GetComponent<Renderer>().sharedMaterial = m; if (!col) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static GameObject Cyl(Transform p, string name, Vector3 lp, Vector3 size, Material m, Vector3? euler = null)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = name; g.transform.SetParent(p, false);
        g.transform.localPosition = lp; g.transform.localScale = size; if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        g.GetComponent<Renderer>().sharedMaterial = m; Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static TextMeshPro Text(Transform p, string name, Vector3 lp, Vector3 euler, string text, float size, Vector2 box, Color c)
    {
        var g = new GameObject(name); g.transform.SetParent(p, false); g.transform.localPosition = lp; g.transform.localEulerAngles = euler;
        var t = g.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = c;
        t.enableWordWrapping = false; t.rectTransform.sizeDelta = box;
        var fm = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Theme2049/TMP_Cartel_Neon.mat"); if (fm != null) t.fontSharedMaterial = fm;
        t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }

    // Mallas combinadas (una por material) para truss, público y detalles repetidos
    class Batch
    {
        public readonly Dictionary<Material, List<CombineInstance>> parts = new Dictionary<Material, List<CombineInstance>>();
        public readonly Dictionary<Material, List<Color>> colors = new Dictionary<Material, List<Color>>();
        static Mesh cube;
        public void Add(Material m, Matrix4x4 trs, Color? vc = null)
        {
            if (cube == null) cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (!parts.TryGetValue(m, out var l)) { l = new List<CombineInstance>(); parts[m] = l; colors[m] = new List<Color>(); }
            l.Add(new CombineInstance { mesh = cube, transform = trs }); colors[m].Add(vc ?? Color.white);
        }
        // barra (caja) entre dos puntos
        public void Bar(Material m, Vector3 a, Vector3 b, float t, Color? vc = null)
        {
            var d = b - a; if (d.sqrMagnitude < 1e-6f) return;
            var up = Mathf.Abs(Vector3.Dot(d.normalized, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            Add(m, Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(d, up), new Vector3(t, t, d.magnitude)), vc);
        }
        public int Emit(Transform parent, string name, bool vertexColors = false)
        {
            int verts = 0, k = 0;
            foreach (var kv in parts)
            {
                var all = kv.Value; int per = 2500;   // trozos de ≤ 60k vértices (culling por trozo)
                for (int s = 0; s < all.Count; s += per)
                {
                    var slice = all.GetRange(s, Mathf.Min(per, all.Count - s));
                    var mesh = new Mesh { name = name + "_" + k, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.CombineMeshes(slice.ToArray(), true, true);
                    if (vertexColors)
                    {
                        var vc = new Color[mesh.vertexCount]; int pv = mesh.vertexCount / slice.Count;
                        for (int i = 0; i < vc.Length; i++) vc[i] = colors[kv.Key][s + i / pv];
                        mesh.colors = vc;
                    }
                    mesh.RecalculateBounds();
                    string mp = MeshDir + "/" + name + "_" + k + ".asset"; AssetDatabase.DeleteAsset(mp); AssetDatabase.CreateAsset(mesh, mp);
                    var go = new GameObject(name + "_" + k); go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = kv.Key;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                    verts += mesh.vertexCount; k++;
                }
            }
            return verts;
        }
    }

    // truss cuadrado de lado w entre a y b (4 cordones + celosía en las 4 caras)
    static void Truss(Batch bt, Vector3 a, Vector3 b, float w = 0.6f)
    {
        var d = b - a; float L = d.magnitude; var f = d / L;
        var up = Mathf.Abs(Vector3.Dot(f, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
        var r = Vector3.Cross(up, f).normalized; var u = Vector3.Cross(f, r);
        var c = new[] { (r + u) * w * 0.5f, (r - u) * w * 0.5f, (-r - u) * w * 0.5f, (-r + u) * w * 0.5f };
        for (int i = 0; i < 4; i++) bt.Bar(mTruss, a + c[i], b + c[i], 0.07f);
        int n = Mathf.Max(1, Mathf.RoundToInt(L / w));
        for (int s = 0; s < n; s++)
        {
            Vector3 p0 = a + f * (L * s / n), p1 = a + f * (L * (s + 1) / n);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                if (s % 2 == 0) bt.Bar(mTruss, p0 + c[i], p1 + c[j], 0.035f); else bt.Bar(mTruss, p0 + c[j], p1 + c[i], 0.035f);
            }
        }
    }

    // cono de haz (malla compartida): +z = dirección, uv.y 0→1 a lo largo
    static Mesh ConeMesh(string name, float r0, float r1, float len, int segs = 16)
    {
        string mp = MeshDir + "/" + name + ".asset";
        var mesh = new Mesh { name = name };
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i <= segs; i++)
        {
            float a = i / (float)segs * Mathf.PI * 2; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
            v.Add(d * r0); n.Add(d); uv.Add(new Vector2(i / (float)segs, 0));
            v.Add(d * r1 + Vector3.forward * len); n.Add(d); uv.Add(new Vector2(i / (float)segs, 1));
        }
        for (int i = 0; i < segs; i++) { int b = i * 2; t.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 }); }
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset(mp); AssetDatabase.CreateAsset(mesh, mp); return mesh;
    }
    static GameObject MeshGO(Transform p, string name, Mesh mesh, Material m)
    {
        var g = new GameObject(name); g.transform.SetParent(p, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        return g;
    }

    // --------------------------------------------------------------------------------------------- MIDI (SMF 0/1)
    struct Note { public float t; public int ch, note, vel; }
    static List<Note> ReadMidi(byte[] d, out float length, out float bpm)
    {
        int p = 0;
        int U32() { int v = (d[p] << 24) | (d[p + 1] << 16) | (d[p + 2] << 8) | d[p + 3]; p += 4; return v; }
        int U16() { int v = (d[p] << 8) | d[p + 1]; p += 2; return v; }
        int VLQ() { int v = 0; byte b; do { b = d[p++]; v = (v << 7) | (b & 0x7F); } while ((b & 0x80) != 0); return v; }
        if (d[0] != 'M' || d[1] != 'T' || d[2] != 'h' || d[3] != 'd') throw new System.Exception("no es un SMF");
        p = 4; int hl = U32(); int fmt = U16(); int ntr = U16(); int div = U16(); p = 8 + hl;
        var tempos = new List<(long tick, int uspq)>(); var raw = new List<(long tick, int ch, int note, int vel)>(); long maxTick = 0;
        for (int tr = 0; tr < ntr; tr++)
        {
            p += 4; int len = U32(); int end = p + len; long tick = 0; int status = 0;
            while (p < end)
            {
                tick += VLQ(); int b = d[p];
                if (b >= 0x80) { status = b; p++; }
                if (status == 0xFF) { int type = d[p++]; int l = VLQ(); if (type == 0x51) tempos.Add((tick, (d[p] << 16) | (d[p + 1] << 8) | d[p + 2])); p += l; }
                else if (status == 0xF0 || status == 0xF7) { int l = VLQ(); p += l; }
                else
                {
                    int hi = status & 0xF0, ch = status & 0x0F;
                    int a1 = d[p++]; int a2 = (hi == 0xC0 || hi == 0xD0) ? 0 : d[p++];
                    if (hi == 0x90 && a2 > 0) raw.Add((tick, ch, a1, a2));
                }
                maxTick = System.Math.Max(maxTick, tick);
            }
            p = end;
        }
        _ = fmt;
        if (tempos.Count == 0 || tempos[0].tick > 0) tempos.Insert(0, (0, 500000));
        tempos.Sort((x, y) => x.tick.CompareTo(y.tick));
        float Sec(long tk)
        {
            double s = 0; for (int i = 0; i < tempos.Count; i++)
            {
                long t0 = tempos[i].tick, t1 = i + 1 < tempos.Count ? tempos[i + 1].tick : long.MaxValue;
                if (tk <= t0) break; long seg = System.Math.Min(tk, t1) - t0; s += seg * tempos[i].uspq / 1e6 / div;
            }
            return (float)s;
        }
        bpm = 60e6f / tempos[0].uspq; length = Sec(maxTick);
        var outl = new List<Note>(); foreach (var r in raw) outl.Add(new Note { t = Sec(r.tick), ch = r.ch, note = r.note, vel = r.vel });
        outl.Sort((x, y) => x.t.CompareTo(y.t)); return outl;
    }

    // --------------------------------------------------------------------------------------------- BUILD
    public static string Build()
    {
        BuildExterior.EnsureDir(MatDir); BuildExterior.EnsureDir(MeshDir);
        foreach (var n in new[] { "BMConcert", "BMConcertButton", "BMTeleport" }) BuildFacades.EnsureProgram(n);
        var old = GameObject.Find("Concierto_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Concierto_v1"); root.transform.position = Center;
        var R = root.transform; var log = new System.Text.StringBuilder("[Concierto] ");

        // materiales
        mDeck = Theme2049.GridAt(MatDir + "/Deck_Grid.mat", "#07040F", 0.75f, "#3A6BFF", "#FF2EA6", 4f, 5f, 0.03f, 0.7f, 0.5f, 0f);
        mDark = M("Pontón", "#0B0816", 0.3f, 0.55f); mBlack = M("Negro_Laca", "#050308", 0.2f, 0.92f);
        mChrome = M("Cromo", "#D8D8E8", 1f, 0.9f); mTruss = M("Truss_Aluminio", "#B9B9C9", 0.9f, 0.6f);
        mPink = M("Neon_Rosa", "#000000", 0, 0.5f, new Color(3.2f, 0.35f, 1.7f)); mCyan = M("Neon_Cian", "#000000", 0, 0.5f, new Color(0.3f, 2.4f, 3.2f));
        mViolet = M("Neon_Violeta", "#000000", 0, 0.5f, new Color(1.4f, 0.4f, 3.2f));
        mGold = M("Platillo_Oro", "#D9A441", 0.7f, 0.8f, new Color(0.55f, 0.36f, 0.08f)); mHead = M("Parche", "#EDE7F2", 0f, 0.35f);
        mShell = M("Casco_Rosa_Metal", "#FF3FA8", 0.6f, 0.9f, new Color(0.45f, 0.04f, 0.22f)); mGrille = M("Rejilla_PA", "#141018", 0.4f, 0.3f);
        mStage = Theme2049.GridAt(MatDir + "/Stage_Grid.mat", "#0A0614", 0.9f, "#FF2EA6", "#3FF3FF", 1f, 4f, 0.025f, 0.9f, 0.6f, 0f);
        mWater = M("Linea_Agua", "#000000", 0, 0.5f, new Color(0.3f, 1.6f, 3.0f));

        var trussB = new Batch();
        float sea = BuildExterior.SeaTop;

        // ================================================================ PLATAFORMA (160 × 200 m)
        // local: +z = norte (hacia la costa / muelle del maglev), −z = sur (escenario, mar abierto detrás)
        const float HX = 80f, ZS = -100f, ZN = 100f;
        var plat = new GameObject("Plataforma").transform; plat.SetParent(R, false);
        Box(plat, "Cubierta", new Vector3(0, -0.25f, (ZS + ZN) / 2), new Vector3(HX * 2, 0.5f, ZN - ZS), mDeck, true);
        Box(plat, "Ponton", new Vector3(0, (sea - 1.5f - 0.5f) / 2, (ZS + ZN) / 2), new Vector3(HX * 2 - 1f, -(sea - 1.5f) - 0.5f, ZN - ZS - 1f), mDark);
        foreach (float y in new[] { sea + 0.35f, -0.6f })
        {
            Box(plat, "Neon_Borde_S", new Vector3(0, y, ZS + 0.02f), new Vector3(HX * 2, 0.12f, 0.06f), y < -1 ? mWater : mPink);
            Box(plat, "Neon_Borde_N", new Vector3(0, y, ZN - 0.02f), new Vector3(HX * 2, 0.12f, 0.06f), y < -1 ? mWater : mPink);
            Box(plat, "Neon_Borde_O", new Vector3(-HX + 0.02f, y, 0), new Vector3(0.06f, 0.12f, ZN - ZS), y < -1 ? mWater : mPink);
            Box(plat, "Neon_Borde_E", new Vector3(HX - 0.02f, y, 0), new Vector3(0.06f, 0.12f, ZN - ZS), y < -1 ? mWater : mPink);
        }
        // baranda neón + muro invisible
        foreach (var (pos, size) in new[] { (new Vector3(0, 0, ZS), new Vector3(HX * 2, 0, 0)), (new Vector3(0, 0, ZN), new Vector3(HX * 2, 0, 0)),
                                             (new Vector3(-HX, 0, 0), new Vector3(0, 0, ZN - ZS)), (new Vector3(HX, 0, 0), new Vector3(0, 0, ZN - ZS)) })
        {
            var s = new Vector3(Mathf.Max(size.x, 0.08f), 0.06f, Mathf.Max(size.z, 0.08f));
            Box(plat, "Baranda", pos + Vector3.up * 1.1f, s, mCyan);
            var w = Box(plat, "Muro_Invisible", pos + Vector3.up * 1.5f, new Vector3(Mathf.Max(size.x, 0.3f), 3f, Mathf.Max(size.z, 0.3f)), mCyan, true);
            Object.DestroyImmediate(w.GetComponent<MeshRenderer>()); Object.DestroyImmediate(w.GetComponent<MeshFilter>());
        }
        // líneas de cancha de fútbol (105 × 68) bajo el público
        {
            float fx = 34f, fz0 = -58f, fz1 = 47f, lw = 0.15f, y = 0.012f; var lm = mCyan;
            Box(plat, "Cancha_L1", new Vector3(-fx, y, (fz0 + fz1) / 2), new Vector3(lw, 0.01f, fz1 - fz0), lm);
            Box(plat, "Cancha_L2", new Vector3(fx, y, (fz0 + fz1) / 2), new Vector3(lw, 0.01f, fz1 - fz0), lm);
            Box(plat, "Cancha_F1", new Vector3(0, y, fz0), new Vector3(fx * 2, 0.01f, lw), lm);
            Box(plat, "Cancha_F2", new Vector3(0, y, fz1), new Vector3(fx * 2, 0.01f, lw), lm);
            Box(plat, "Cancha_Medio", new Vector3(0, y, (fz0 + fz1) / 2), new Vector3(fx * 2, 0.01f, lw), lm);
            float zc = (fz0 + fz1) / 2; int seg = 48;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                var p0 = new Vector3(Mathf.Cos(a0) * 9.15f, y, zc + Mathf.Sin(a0) * 9.15f); var p1 = new Vector3(Mathf.Cos(a1) * 9.15f, y, zc + Mathf.Sin(a1) * 9.15f);
                var g = Box(plat, "Cancha_Circulo", (p0 + p1) / 2, new Vector3(lw, 0.01f, (p1 - p0).magnitude), lm); g.transform.localRotation = Quaternion.LookRotation(p1 - p0);
            }
            foreach (float zz in new[] { fz0, fz1 }) { float s = zz < zc ? 1 : -1; Box(plat, "Area", new Vector3(0, y, zz + s * 16.5f), new Vector3(40.3f, 0.01f, lw), lm); Box(plat, "Area_L", new Vector3(-20.15f, y, zz + s * 8.25f), new Vector3(lw, 0.01f, 16.5f), lm); Box(plat, "Area_R", new Vector3(20.15f, y, zz + s * 8.25f), new Vector3(lw, 0.01f, 16.5f), lm); }
        }

        // ================================================================ ESCENARIO (60 × 22 m, piso a 2,2 m)
        const float SH = 2.2f, SZ0 = -92f, SZ1 = -70f, SW = 30f;
        var stage = new GameObject("Escenario").transform; stage.SetParent(R, false);
        Box(stage, "Piso", new Vector3(0, SH / 2, (SZ0 + SZ1) / 2), new Vector3(SW * 2, SH, SZ1 - SZ0), mStage, true);
        Box(stage, "Faldon_Led", new Vector3(0, SH * 0.5f, SZ1 + 0.03f), new Vector3(SW * 2, 0.25f, 0.06f), mPink);
        Box(stage, "Borde_Led", new Vector3(0, SH + 0.02f, SZ1 - 0.08f), new Vector3(SW * 2, 0.04f, 0.12f), mCyan);
        // alas para los PA (x 30..44)
        foreach (int s in new[] { -1, 1 }) Box(stage, "Ala_" + (s < 0 ? "O" : "E"), new Vector3(s * 37f, SH / 2, -79f), new Vector3(14f, SH, 18f), mDark, true);
        // escalera lateral (oeste): 11 peldaños subiendo hacia +x... desde el piso a x = −46
        for (int i = 0; i < 11; i++) Box(stage, "Escalon_" + i, new Vector3(-53.3f + i * 0.85f, (i + 1) * SH / 11f / 2f, -75f), new Vector3(0.85f, (i + 1) * SH / 11f, 3f), mDark, true);
        // pared de fondo + pantalla central
        Box(stage, "Fondo", new Vector3(0, 11f, SZ0 - 0.6f), new Vector3(SW * 2, 22f, 0.6f), mBlack, true);
        var scr = GameObject.CreatePrimitive(PrimitiveType.Quad); scr.name = "Pantalla_Central"; Object.DestroyImmediate(scr.GetComponent<Collider>());
        scr.transform.SetParent(stage, false); scr.transform.localPosition = new Vector3(0, 11.5f, SZ0 - 0.25f); scr.transform.localRotation = Quaternion.LookRotation(Vector3.back);
        scr.transform.localScale = new Vector3(40f, 15f, 1); scr.GetComponent<MeshRenderer>().sharedMaterial = TV("Pantalla_Central", 0, 40f / 15f, 1.3f);
        // marco neón de la pantalla
        foreach (var (lp, sz) in new[] { (new Vector3(0, 19.1f, SZ0 - 0.2f), new Vector3(40.4f, 0.15f, 0.1f)), (new Vector3(0, 3.9f, SZ0 - 0.2f), new Vector3(40.4f, 0.15f, 0.1f)),
                                         (new Vector3(-20.15f, 11.5f, SZ0 - 0.2f), new Vector3(0.15f, 15.3f, 0.1f)), (new Vector3(20.15f, 11.5f, SZ0 - 0.2f), new Vector3(0.15f, 15.3f, 0.1f)) })
            Box(stage, "Marco_Pantalla", lp, sz, mPink);
        // cartel
        Text(stage, "Cartel_BlackroseLive", new Vector3(0, 26.6f, SZ1 + 0.2f), new Vector3(0, 180, 0), "<color=#FF3FB0>BLACKROSE</color> <color=#3FE8FF>LIVE</color> ♠", 40, new Vector2(60, 5), Color.white);

        // techo de truss: 4 torres + perímetro + 2 vigas intermedias, a 24 m
        const float TH = 24f;
        var towers = new[] { new Vector3(-28, 0, -71), new Vector3(28, 0, -71), new Vector3(-28, 0, -91), new Vector3(28, 0, -91) };
        foreach (var t in towers) Truss(trussB, t + Vector3.up * SH, t + Vector3.up * TH, 0.9f);
        Truss(trussB, new Vector3(-29, TH, -71), new Vector3(29, TH, -71), 0.9f);
        Truss(trussB, new Vector3(-29, TH, -91), new Vector3(29, TH, -91), 0.9f);
        Truss(trussB, new Vector3(-28, TH, -91), new Vector3(-28, TH, -71), 0.9f);
        Truss(trussB, new Vector3(28, TH, -91), new Vector3(28, TH, -71), 0.9f);
        Truss(trussB, new Vector3(-28, TH - 1.4f, -77.5f), new Vector3(28, TH - 1.4f, -77.5f), 0.6f);
        Truss(trussB, new Vector3(-28, TH - 1.4f, -84.5f), new Vector3(28, TH - 1.4f, -84.5f), 0.6f);
        Box(stage, "Techo", new Vector3(0, TH + 1.6f, -81f), new Vector3(60f, 0.4f, 22f), mBlack, false, new Vector3(-3f, 0, 0));
        Box(stage, "Techo_Neon", new Vector3(0, TH + 1.1f, -70.1f), new Vector3(60f, 0.18f, 0.12f), mPink);
        // grúas laterales (torres con las pantallas IMAG)
        foreach (int s in new[] { -1, 1 })
        {
            var b0 = new Vector3(s * 52f, 0, -78f);
            Truss(trussB, b0 + new Vector3(-6, 0, 0), b0 + new Vector3(-6, 20, 0), 0.6f); Truss(trussB, b0 + new Vector3(6, 0, 0), b0 + new Vector3(6, 20, 0), 0.6f);
            Truss(trussB, b0 + new Vector3(-6.5f, 20, 0), b0 + new Vector3(6.5f, 20, 0), 0.6f);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "Pantalla_IMAG_" + (s < 0 ? "O" : "E"); Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(stage, false); q.transform.localPosition = b0 + new Vector3(0, 13.5f, 0.4f);
            q.transform.localRotation = Quaternion.LookRotation(new Vector3(-s * 0.35f, 0, -1f));   // la cara mira a −forward: hacia el público, girada al centro
            q.transform.localScale = new Vector3(11f, 6.2f, 1); q.GetComponent<MeshRenderer>().sharedMaterial = TV("Pantalla_IMAG", 3, 11f / 6.2f, s < 0 ? 0.4f : 2.1f);
        }

        // ================================================================ PA: line arrays colgados + subs
        var pa = new GameObject("PA").transform; pa.SetParent(stage, false);
        var paAudio = new Transform[2];
        foreach (int s in new[] { -1, 1 })
        {
            var arr = new GameObject("LineArray_" + (s < 0 ? "L" : "R")).transform; arr.SetParent(pa, false); arr.localPosition = new Vector3(s * 35f, TH - 1f, -71.5f);
            Truss(trussB, arr.position - Center + new Vector3(-1.2f, 1f, 0), arr.position - Center + new Vector3(1.2f, 1f, 0), 0.4f);
            float y = 0, ang = 0;
            for (int i = 0; i < 14; i++)   // curva en J
            {
                ang += i < 6 ? 0.8f : 2.6f;
                var cab = Box(arr, "Caja_" + i, new Vector3(0, y - 0.25f, 0), new Vector3(1.6f, 0.48f, 1f), mBlack, false, new Vector3(ang, 0, 0));
                Box(cab.transform, "Rejilla", new Vector3(0, 0, 0.52f), new Vector3(0.94f, 0.8f, 0.04f), mGrille);
                Box(cab.transform, "Led", new Vector3(0, -0.42f, 0.53f), new Vector3(0.94f, 0.06f, 0.03f), s < 0 ? mPink : mCyan);
                y -= 0.49f * Mathf.Cos(ang * Mathf.Deg2Rad);
            }
            // fuente de audio en el centro acústico del arreglo
            var ag = new GameObject("PA_Audio_" + (s < 0 ? "L" : "R")); ag.transform.SetParent(arr, false); ag.transform.localPosition = new Vector3(0, y * 0.5f, 0.6f);
            paAudio[s < 0 ? 0 : 1] = ag.transform;
            // subs apilados al frente
            for (int k = 0; k < 3; k++) for (int j = 0; j < 2; j++)
                {
                    var sb = Box(pa, "Sub", new Vector3(s * (18f + j * 1.3f), 0.6f + k * 1.2f, -67.5f), new Vector3(1.25f, 1.15f, 1.6f), mBlack, k == 0);
                    Box(sb.transform, "Cono", new Vector3(0, 0, 0.51f), new Vector3(0.75f, 0.75f, 0.02f), mGrille);
                    Box(sb.transform, "Aro", new Vector3(0, 0, 0.515f), new Vector3(0.82f, 0.05f, 0.02f), s < 0 ? mPink : mCyan);
                }
        }
        // torres de delay a mitad de la cancha (decorado)
        foreach (int s in new[] { -1, 1 })
        {
            var b0 = new Vector3(s * 40f, 0, -5f);
            Truss(trussB, b0, b0 + Vector3.up * 14f, 0.7f);
            for (int i = 0; i < 6; i++) Box(pa, "Delay_" + i, b0 + new Vector3(0, 12.5f - i * 0.5f, -0.9f), new Vector3(1.2f, 0.45f, 0.8f), mBlack, false, new Vector3(i * 2.5f, 0, 0));
        }

        // ================================================================ BANDA: tarima, batería, amplis, marcadores
        var band = new GameObject("Banda").transform; band.SetParent(stage, false);
        const float RH = 1.5f;   // tarima alta: la baterista se ve desde la cancha
        var riser = Box(band, "Tarima_Bateria", new Vector3(0, SH + RH / 2, -84f), new Vector3(7f, RH, 5.5f), mBlack, true);
        for (int k = 0; k < 3; k++) Box(band, "Tarima_Led_" + k, new Vector3(0, SH + 0.25f + k * 0.5f, -81.22f), new Vector3(7f, 0.06f, 0.05f), k % 2 == 0 ? mPink : mCyan);
        var kit = BuildDrumKit(band, new Vector3(0, SH + RH, -84.4f));
        kit.localScale = Vector3.one * 0.74f;   // a la medida de Kuroki (≈1,42 m)
        foreach (int s in new[] { -1, 1 })
        {
            var amp = new GameObject(s < 0 ? "Ampli_Guitarra" : "Ampli_Bajo").transform; amp.SetParent(band, false); amp.localPosition = new Vector3(s * 10f, SH, -81f);
            for (int k = 0; k < 2; k++) { var c = Box(amp, "Caja_4x12_" + k, new Vector3(0, 0.4f + k * 0.8f, 0), new Vector3(0.78f, 0.78f, 0.36f), mBlack); Box(c.transform, "Rejilla", new Vector3(0, 0, 0.51f), new Vector3(0.9f, 0.9f, 0.02f), mGrille); }
            var head = Box(amp, "Cabezal", new Vector3(0, 1.82f, 0), new Vector3(0.78f, 0.28f, 0.3f), mBlack);
            Box(head.transform, "Panel", new Vector3(0, 0.1f, 0.52f), new Vector3(0.9f, 0.4f, 0.02f), mGold);
            Box(head.transform, "Piloto", new Vector3(0.4f, 0.1f, 0.54f), new Vector3(0.04f, 0.12f, 0.02f), s < 0 ? mPink : mCyan);
            Box(band, "Monitor_" + s, new Vector3(s * 9f, SH + 0.25f, -72.2f), new Vector3(0.8f, 0.42f, 0.5f), mBlack, false, new Vector3(-35, 0, 0));
        }
        // micrófono de la voz
        var mic = new GameObject("Pie_Microfono").transform; mic.SetParent(band, false); mic.localPosition = new Vector3(0, SH, -72.8f);
        Cyl(mic, "Base", new Vector3(0, 0.02f, 0), new Vector3(0.3f, 0.02f, 0.3f), mChrome); Cyl(mic, "Barra", new Vector3(0, 0.78f, 0), new Vector3(0.025f, 0.77f, 0.025f), mChrome);
        Cyl(mic, "Mic", new Vector3(0, 1.58f, 0.06f), new Vector3(0.05f, 0.09f, 0.05f), mBlack, new Vector3(70, 0, 0));
        Box(band, "Monitor_Voz", new Vector3(0, SH + 0.25f, -71.4f), new Vector3(0.8f, 0.42f, 0.5f), mBlack, false, new Vector3(-35, 0, 0));
        // marcadores de músicas (anillo neón + rótulo). Kuroki va en la batería cuando se confirme la licencia.
        var spots = new (string name, Vector3 lp, string label)[] {
            ("Musico_Bateria", new Vector3(0, SH + 1.5f, -84.4f), "BATERÍA · KUROKI"),
            ("Musico_Guitarra", new Vector3(-9f, SH, -76f), "GUITARRA"),
            ("Musico_Bajo", new Vector3(9f, SH, -76f), "BAJO"),
            ("Musico_Voz", new Vector3(0, SH, -73.4f), "VOZ"),
        };
        foreach (var sp in spots)
        {
            var g = new GameObject(sp.name).transform; g.SetParent(band, false); g.localPosition = sp.lp; g.localRotation = Quaternion.identity;   // +z mira al público
            if (sp.name != "Musico_Bateria") Cyl(g, "Anillo", new Vector3(0, 0.01f, 0), new Vector3(1.1f, 0.005f, 1.1f), mViolet);
            if (sp.name != "Musico_Bateria") Text(g, "Rotulo", new Vector3(0, 2.3f, 0), new Vector3(0, 180, 0), sp.label + "\n<size=60%>(próximamente)</size>", 3f, new Vector2(4, 1.2f), new Color(0.75f, 0.6f, 1f));
        }
        log.Append(BuildKurokiNPC.Place(kit) + " · ");
        // cámara en vivo de la baterista → pantallas IMAG (como en un show real)
        {
            string rtp = MatDir + "/Cam_Bateria.renderTexture";
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtp);
            if (rt == null) { rt = new RenderTexture(768, 432, 16) { name = "Cam_Bateria", antiAliasing = 2 }; AssetDatabase.CreateAsset(rt, rtp); }
            var cg = new GameObject("Camara_Bateria"); cg.transform.SetParent(band, false);
            var head = GameObject.Find("Kuroki_Baterista")?.GetComponent<Animator>()?.GetBoneTransform(HumanBodyBones.Head);
            Vector3 look = head != null ? head.position + Vector3.down * 0.25f : kit.position + Vector3.up * 0.8f;
            cg.transform.position = look + kit.forward * 2.1f + kit.right * -1.1f + Vector3.up * 0.35f; cg.transform.LookAt(look);
            var cam = cg.AddComponent<Camera>(); cam.targetTexture = rt; cam.fieldOfView = 34f; cam.nearClipPlane = 0.2f; cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = false; cam.allowMSAA = true; cam.depth = -5;
            var mCam = BuildExterior.LoadOrCreate(MatDir + "/Pantalla_CamBateria.mat", "Unlit/Texture"); mCam.mainTexture = rt; EditorUtility.SetDirty(mCam);
            foreach (var nmS in new[] { "Pantalla_IMAG_O", "Pantalla_IMAG_E" }) { var q = stage.Find(nmS); if (q != null) q.GetComponent<MeshRenderer>().sharedMaterial = mCam; }
        }

        // ================================================================ LUCES: cabezales móviles y láseres
        var lights = new GameObject("Luces").transform; lights.SetParent(R, false);
        var coneMover = ConeMesh("Haz_Movil", 0.12f, 2.8f, 70f, 14);
        var coneLaser = ConeMesh("Haz_Laser", 0.02f, 0.35f, 260f, 6);
        var mvA = Beam("Haz_Movil_A", new Color(1f, 0.15f, 0.65f), 0.32f); var mvB = Beam("Haz_Movil_B", new Color(0.2f, 0.9f, 1f), 0.32f);
        var lz = Beam("Haz_Laser", new Color(0.2f, 1f, 0.5f), 1.6f);
        var movers = new List<Transform>();
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 10; i++)
            {
                float x = -24f + i * (48f / 9f), z = row == 0 ? -71f : -77.5f, y = row == 0 ? TH - 0.8f : TH - 2.3f;
                var g = new GameObject("Movil_" + row + "_" + i).transform; g.SetParent(lights, false); g.localPosition = new Vector3(x, y, z);
                Box(g, "Yugo", new Vector3(0, 0.25f, 0), new Vector3(0.5f, 0.12f, 0.3f), mBlack);
                var head = new GameObject("Cabeza").transform; head.SetParent(g, false);
                // apunta al público: hacia +z y abajo, abierto en abanico
                head.localRotation = Quaternion.LookRotation(new Vector3(x * 0.25f, -(y - 1.5f), 45f + row * 10f));
                Box(head, "Cuerpo", new Vector3(0, 0, -0.15f), new Vector3(0.38f, 0.38f, 0.5f), mBlack);
                Cyl(head, "Lente", new Vector3(0, 0, 0.11f), new Vector3(0.26f, 0.01f, 0.26f), (i + row) % 2 == 0 ? mPink : mCyan, new Vector3(90, 0, 0));
                MeshGO(head, "Haz", coneMover, (i + row) % 2 == 0 ? mvA : mvB);
                movers.Add(head);
            }
        var lasers = new List<Transform>();
        for (int i = 0; i < 8; i++)
        {
            float x = -21f + i * 6f;
            var g = new GameObject("Laser_" + i).transform; g.SetParent(lights, false); g.localPosition = new Vector3(x, i % 2 == 0 ? SH + 0.3f : TH - 0.5f, -70.6f);
            Box(g, "Cabezal", Vector3.zero, new Vector3(0.35f, 0.2f, 0.35f), mBlack);
            var h = new GameObject("Rayo").transform; h.SetParent(g, false); h.localRotation = Quaternion.LookRotation(new Vector3(x * 0.6f, i % 2 == 0 ? 18f : 2f, 100f));
            MeshGO(h, "Haz", coneLaser, lz); lasers.Add(h);
        }

        // ================================================================ PIROTECNIA: lanzallamas + fuegos artificiales
        var pyro = new GameObject("Pirotecnia").transform; pyro.SetParent(R, false);
        var fireMat = Particle("Fuego_Aditivo", new Color(1f, 0.55f, 0.15f, 0.8f));
        var sparkMat = Particle("Chispa_Aditiva", new Color(1f, 1f, 1f, 0.9f));
        var flames = new List<ParticleSystem>();
        for (int i = 0; i < 8; i++)
        {
            float x = -26f + i * (52f / 7f);
            var b = Box(pyro, "Lanzallamas_" + i, new Vector3(x, SH + 0.2f, -70.8f), new Vector3(0.5f, 0.4f, 0.5f), mBlack);
            var g = new GameObject("Llama"); g.transform.SetParent(b.transform.parent, false); g.transform.localPosition = new Vector3(x, SH + 0.45f, -70.8f); g.transform.localEulerAngles = new Vector3(-90, 0, 0);
            var ps = g.AddComponent<ParticleSystem>(); var pr = g.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = fireMat; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mn = ps.main; mn.loop = false; mn.playOnAwake = false; mn.duration = 1.1f; mn.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.85f); mn.startSpeed = new ParticleSystem.MinMaxCurve(11f, 16f);
            mn.startSize = new ParticleSystem.MinMaxCurve(0.9f, 2.2f); mn.maxParticles = 260; mn.simulationSpace = ParticleSystemSimulationSpace.World; mn.gravityModifier = -0.3f;
            mn.startColor = new ParticleSystem.MinMaxGradient(new Color(3f, 1.4f, 0.35f), new Color(3f, 0.6f, 0.15f));
            var em = ps.emission; em.rateOverTime = 220f; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 0.15f;
            var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(1f, 0.5f, 0.1f), 0.5f), new GradientColorKey(new Color(0.4f, 0.05f, 0.02f), 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0, 1) }); col.color = gr;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(0.4f, 1.3f), new Keyframe(1, 1.6f)));
            flames.Add(ps);
        }
        var fireworks = new List<ParticleSystem>();
        Color[] fwCols = { new Color(3f, 0.4f, 1.8f), new Color(0.4f, 2.4f, 3f), new Color(2.8f, 2.2f, 0.6f), new Color(1.8f, 0.6f, 3f), new Color(3f, 3f, 3f), new Color(0.6f, 3f, 1.2f) };
        for (int i = 0; i < 9; i++)
        {
            float x = -64f + i * 16f;
            var g = new GameObject("Fuego_Artificial_" + i); g.transform.SetParent(pyro, false); g.transform.localPosition = new Vector3(x, 0.5f, -97f); g.transform.localEulerAngles = new Vector3(-90, 0, 0);
            Box(pyro, "Mortero_" + i, new Vector3(x, 0.4f, -97f), new Vector3(0.6f, 0.8f, 0.6f), mDark);
            var ps = g.AddComponent<ParticleSystem>(); var pr = g.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = sparkMat;
            var mn = ps.main; mn.loop = false; mn.playOnAwake = false; mn.duration = 0.5f; mn.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 1.9f);
            mn.startSpeed = new ParticleSystem.MinMaxCurve(48f, 58f); mn.startSize = 0.6f; mn.gravityModifier = 0.45f; mn.maxParticles = 4; mn.simulationSpace = ParticleSystemSimulationSpace.World;
            mn.startColor = new ParticleSystem.MinMaxGradient(new Color(3f, 2f, 1f));
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 0.1f;
            var tr = ps.trails; tr.enabled = true; tr.lifetime = 0.25f; tr.widthOverTrail = 0.3f; pr.trailMaterial = sparkMat;
            // estallido (sub-emisor al morir el cohete)
            var bg = new GameObject("Estallido"); bg.transform.SetParent(g.transform, false);
            var bs = bg.AddComponent<ParticleSystem>(); var br = bg.GetComponent<ParticleSystemRenderer>(); br.sharedMaterial = sparkMat;
            var bm = bs.main; bm.loop = false; bm.playOnAwake = false; bm.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f); bm.startSpeed = new ParticleSystem.MinMaxCurve(13f, 21f);
            bm.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f); bm.gravityModifier = 0.35f; bm.maxParticles = 600; bm.simulationSpace = ParticleSystemSimulationSpace.World;
            bm.startColor = new ParticleSystem.MinMaxGradient(fwCols[i % fwCols.Length], fwCols[(i + 2) % fwCols.Length]);
            var be = bs.emission; be.rateOverTime = 0; be.SetBursts(new[] { new ParticleSystem.Burst(0f, 220) });
            var bsh = bs.shape; bsh.shapeType = ParticleSystemShapeType.Sphere; bsh.radius = 0.5f;
            var bl = bs.limitVelocityOverLifetime; bl.enabled = true; bl.limit = 6f; bl.dampen = 0.08f;
            var bt2 = bs.trails; bt2.enabled = true; bt2.lifetime = 0.18f; bt2.widthOverTrail = 0.5f; br.trailMaterial = sparkMat;
            var bc = bs.colorOverLifetime; bc.enabled = true; var bgd = new Gradient(); bgd.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) }); bc.color = bgd;
            var sub = ps.subEmitters; sub.enabled = true; sub.AddSubEmitter(bs, ParticleSystemSubEmitterType.Death, ParticleSystemSubEmitterProperties.InheritNothing);
            fireworks.Add(ps);
        }

        // ================================================================ FOH: consola de sonido al medio de la cancha
        var foh = new GameObject("FOH_Consola").transform; foh.SetParent(R, false); foh.localPosition = new Vector3(0, 0, 18f);
        Box(foh, "Tarima", new Vector3(0, 0.3f, 0), new Vector3(10f, 0.6f, 7f), mBlack, true);
        Box(foh, "Tarima_Led", new Vector3(0, 0.3f, -3.52f), new Vector3(10f, 0.06f, 0.04f), mCyan);
        foreach (var c in new[] { new Vector3(-5, 0, -3.5f), new Vector3(5, 0, -3.5f), new Vector3(-5, 0, 3.5f), new Vector3(5, 0, 3.5f) }) Truss(trussB, c + Vector3.up * 0.6f, c + Vector3.up * 4.4f, 0.35f);
        Box(foh, "Techo", new Vector3(0, 4.6f, 0), new Vector3(10.6f, 0.2f, 7.6f), mBlack);
        Box(foh, "Techo_Neon", new Vector3(0, 4.45f, -3.82f), new Vector3(10.6f, 0.1f, 0.06f), mPink);
        Text(foh, "Rotulo", new Vector3(0, 5.1f, -3.85f), Vector3.zero, "<color=#3FE8FF>F.O.H.</color>", 8, new Vector2(10, 1), Color.white);
        // mesa de mezcla: inclinada hacia el operador (que mira al escenario, −z)
        var desk = new GameObject("Mesa").transform; desk.SetParent(foh, false); desk.localPosition = new Vector3(0, 1.05f, 0.4f); desk.localEulerAngles = new Vector3(-12, 0, 0);
        Box(desk, "Cuerpo", Vector3.zero, new Vector3(4.2f, 0.12f, 1.2f), mBlack);
        for (int i = 0; i < 32; i++)
        {
            float x = -1.95f + i * 0.126f;
            Box(desk, "Fader_" + i, new Vector3(x, 0.07f, 0.3f), new Vector3(0.025f, 0.01f, 0.4f), mGrille);
            Box(desk, "Perilla_" + i, new Vector3(x, 0.08f, 0.32f - (i * 7 % 10) * 0.035f), new Vector3(0.05f, 0.03f, 0.03f), i % 4 == 0 ? mPink : mChrome);
            Box(desk, "Vumetro_" + i, new Vector3(x, 0.07f, -0.35f), new Vector3(0.05f, 0.01f, 0.06f + (i * 13 % 7) * 0.035f), i % 3 == 0 ? mCyan : mViolet);
        }
        Box(desk, "Patas", new Vector3(0, -0.45f, 0), new Vector3(4f, 0.8f, 0.8f), mDark);
        for (int s = -1; s <= 1; s += 2)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "Monitor_FOH"; Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(foh, false); q.transform.localPosition = new Vector3(s * 1.4f, 1.75f, 1.0f); q.transform.localRotation = Quaternion.LookRotation(new Vector3(0, 0.2f, 1f));
            q.transform.localScale = new Vector3(1.2f, 0.7f, 1); q.GetComponent<MeshRenderer>().sharedMaterial = TV("Monitor_FOH", 1, 1.7f, s);
        }
        Box(foh, "Rack", new Vector3(3.6f, 1.3f, 1.5f), new Vector3(0.7f, 1.4f, 0.7f), mBlack);
        Box(foh, "Rack_Led", new Vector3(3.6f, 1.3f, 1.14f), new Vector3(0.5f, 1.2f, 0.02f), mCyan);

        // ================================================================ AUDIO + REPRODUCTOR
        var audioRoot = new GameObject("Audio").transform; audioRoot.SetParent(R, false);
        AudioSource PA(Transform at, string nm)
        {
            var src = at.gameObject.AddComponent<AudioSource>(); src.playOnAwake = false; src.loop = false; src.spatialBlend = 1f; src.priority = 10;
            src.dopplerLevel = 1f; src.spread = 35f; src.volume = 1f; src.rolloffMode = AudioRolloffMode.Custom; src.minDistance = 1f; src.maxDistance = 520f;
            // plano hasta ~25 m (en la cancha se oye a full), luego cae; a 200 m (la costa) todavía se oye
            src.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.05f, 1), new Keyframe(0.15f, 0.6f), new Keyframe(0.4f, 0.22f), new Keyframe(0.7f, 0.07f), new Keyframe(1, 0)));
            var sp = at.gameObject.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
            sp.EnableSpatialization = true; sp.UseAudioSourceVolumeCurve = true; sp.Near = 0f; sp.Far = 520f; sp.VolumetricRadius = 6f; sp.Gain = 6f;
            return src;
        }
        var srcL = PA(paAudio[0], "L"); var srcR = PA(paAudio[1], "R");
        AudioSource Amb(string nm, Vector3 lp, string clip, bool loop, float vol, float maxD)
        {
            var g = new GameObject(nm); g.transform.SetParent(audioRoot, false); g.transform.localPosition = lp;
            var a = g.AddComponent<AudioSource>(); a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clip); a.loop = loop; a.playOnAwake = loop; a.volume = vol;
            a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 20f; a.maxDistance = maxD; a.dopplerLevel = 0.5f;
            g.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>(); return a;
        }
        var crowdA = Amb("Publico_Ambiente", new Vector3(0, 2, -20), "Assets/BimboMansion/Audio/Ambience/crowd_loop.wav", true, 0.35f, 140f);
        var cheerA = Amb("Publico_Ovacion", new Vector3(0, 2, -30), "Assets/BimboMansion/Audio/Ambience/cheer.wav", false, 0.9f, 220f);
        var boomA = Amb("Fuegos_Estruendo", new Vector3(0, 50, -97), "Assets/BimboMansion/Audio/Cars/explosion.wav", false, 1f, 600f);

        // canciones: importar como Compressed In Memory (seek preciso) y hornear las señales desde el MIDI
        var clipsL = new List<AudioClip>(); var clipsR = new List<AudioClip>(); var titles = new List<string>(); var bpms = new List<float>(); var lens = new List<float>();
        var cueStart = new List<int>(); var cueT = new List<float>(); var cueK = new List<int>(); var hitStart = new List<int>(); var hitT = new List<float>(); var hitN = new List<int>();
        foreach (var (file, title) in Songs)
        {
            AudioClip LoadClip(string path)
            {
                var imp = AssetImporter.GetAtPath(path) as AudioImporter; if (imp == null) return null;
                var s = imp.defaultSampleSettings; s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.7f; s.preloadAudioData = true;
                imp.defaultSampleSettings = s; imp.forceToMono = true; imp.loadInBackground = false; imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            var cl = LoadClip(AudioDir + "/" + file + "_L.ogg"); var cr = LoadClip(AudioDir + "/" + file + "_R.ogg");
            string mp = AudioDir + "/" + file + ".mid.bytes";
            if (cl == null || cr == null || !File.Exists(mp)) { log.Append($"FALTA {file} · "); continue; }
            var notes = ReadMidi(File.ReadAllBytes(mp), out float len, out float bpm);
            cueStart.Add(cueT.Count); hitStart.Add(hitT.Count);
            int bigCrash = 0; float lastBig = -99f;
            foreach (var n in notes)
            {
                if (n.ch != 9) continue;
                hitT.Add(n.t); hitN.Add(n.note);
                if (n.note == 49)
                {
                    if (n.vel >= 117 && n.t - lastBig > 4f)
                    {
                        bigCrash++; lastBig = n.t;
                        cueT.Add(n.t); cueK.Add(0);                                    // lanzallamas en cada arranque de sección
                        if (bigCrash % 3 == 0 || n.vel >= 123) { cueT.Add(n.t + 0.05f); cueK.Add(1); }   // fuegos cada 3 secciones y en el golpe final
                    }
                    else { cueT.Add(n.t); cueK.Add(2); }
                }
            }
            clipsL.Add(cl); clipsR.Add(cr); titles.Add(title); bpms.Add(bpm); lens.Add(Mathf.Min(len, cl.length));
            log.Append($"«{title}» {bpm:0} bpm {len:0}s ({bigCrash} fuegos) · ");
        }
        cueStart.Add(cueT.Count); hitStart.Add(hitT.Count);

        var ctrl = new GameObject("Reproductor"); ctrl.transform.SetParent(R, false); ctrl.transform.localPosition = new Vector3(0, 1, 18);
        var cc = UdonSharpUndo.AddComponent<BMConcert>(ctrl);
        cc.srcL = srcL; cc.srcR = srcR; cc.crowd = crowdA; cc.cheer = cheerA; cc.boom = boomA;
        cc.clipsL = clipsL.ToArray(); cc.clipsR = clipsR.ToArray(); cc.titles = titles.ToArray(); cc.bpms = bpms.ToArray(); cc.lengths = lens.ToArray();
        cc.cueStart = cueStart.ToArray(); cc.cueTime = cueT.ToArray(); cc.cueKind = cueK.ToArray();
        cc.hitStart = hitStart.ToArray(); cc.hitTime = hitT.ToArray(); cc.hitNote = hitN.ToArray();
        log.Append(BuildKurokiNPC.Wire(kit, cc) + " · ");
        cc.flames = flames.ToArray(); cc.fireworks = fireworks.ToArray();
        cc.movers = movers.ToArray(); cc.moverMats = new[] { mvA, mvB }; cc.lasers = lasers.ToArray(); cc.laserMats = new[] { lz };

        // ================================================================ SELECTOR (dos kioscos: junto al FOH y en la valla del escenario)
        var displays = new List<TextMeshPro>();
        void Kiosk(string nm, Vector3 lp, float yaw)
        {
            var k = new GameObject(nm).transform; k.SetParent(R, false); k.localPosition = lp; k.localEulerAngles = new Vector3(0, yaw, 0);
            Box(k, "Pie", new Vector3(0, 0.55f, 0.1f), new Vector3(0.5f, 1.1f, 0.3f), mBlack);
            Box(k, "Marco", new Vector3(0, 1.75f, 0), new Vector3(1.7f, 1.5f, 0.06f), mPink);
            Box(k, "Fondo", new Vector3(0, 1.75f, -0.02f), new Vector3(1.62f, 1.42f, 0.04f), mBlack);
            var t = Text(k, "Lista", new Vector3(0, 2.05f, -0.05f), Vector3.zero, "", 1.6f, new Vector2(1.5f, 0.85f), new Color(0.25f, 0.95f, 1f));
            t.alignment = TextAlignmentOptions.TopLeft; displays.Add(t);
            var labels = new List<(int idx, string txt)>();
            for (int i = 0; i < titles.Count; i++) labels.Add((i, (i + 1).ToString()));
            labels.Add((-2, ">>")); labels.Add((-1, "■"));
            for (int i = 0; i < labels.Count; i++)
            {
                float x = -0.66f + i * (1.32f / (labels.Count - 1));
                var b = Box(k, "Boton_" + labels[i].txt, new Vector3(x, 1.2f, -0.06f), new Vector3(0.2f, 0.2f, 0.08f), labels[i].idx >= 0 ? mViolet : mCyan, true);
                Text(b.transform.parent, "Etiqueta_" + i, new Vector3(x, 1.2f, -0.11f), Vector3.zero, labels[i].txt, 1.4f, new Vector2(0.2f, 0.2f), Color.white);
                var cb = UdonSharpUndo.AddComponent<BMConcertButton>(b); cb.concert = cc; cb.index = labels[i].idx;
                cb.InteractionText = labels[i].idx >= 0 ? "Tocar: " + titles[labels[i].idx] : (labels[i].idx == -1 ? "Parar" : "Siguiente canción");
                UdonSharpEditorUtility.CopyProxyToUdon(cb);
            }
        }
        Kiosk("Selector_FOH", new Vector3(0, 0f, 22.4f), 180f);            // detrás de la consola, mirando al norte (por donde llega la gente)
        Kiosk("Selector_Valla", new Vector3(-14f, 0, -64.5f), 180f);          // en la valla, mirando al público
        cc.displays = displays.ToArray(); UdonSharpEditorUtility.CopyProxyToUdon(cc);
        {   // texto inicial (lo reemplaza BMConcert al correr)
            string s0 = "<color=#FF3FB0><b>BLACKROSE LIVE</b></color>\n"; for (int i = 0; i < titles.Count; i++) s0 += "<color=#B9A8FF>   " + (i + 1) + ". " + titles[i] + "</color>\n";
            foreach (var d in displays) d.text = s0;
        }
        // valla antivalancha frente al escenario
        Box(R, "Valla", new Vector3(0, 0.55f, -66f), new Vector3(52f, 1.1f, 0.15f), mChrome, true);
        Box(R, "Valla_Led", new Vector3(0, 1.12f, -66f), new Vector3(52f, 0.05f, 0.18f), mPink);

        // público: lo forman los avatares que se conecten (2026-11-17: el público vóxel no se veía bien, se quitó)

        // ================================================================ MUELLE DEL MAGLEV (fase 2) + portales provisorios
        var dock = new GameObject("Muelle_Maglev").transform; dock.SetParent(R, false); dock.localPosition = new Vector3(0, 0, 92f);
        Box(dock, "Anden", new Vector3(0, 0.6f, 0), new Vector3(40f, 1.2f, 10f), mDark, true);
        Box(dock, "Anden_Led", new Vector3(0, 1.21f, -5.02f), new Vector3(40f, 0.05f, 0.06f), mCyan);
        for (int i = 0; i < 6; i++) Box(dock, "Escalon_" + i, new Vector3(0, 0.1f + i * 0.2f, -5.4f - (5 - i) * 0.35f), new Vector3(12f, 0.2f + i * 0.4f, 0.35f), mDark, true);
        for (int i = 0; i <= 8; i++) { float a = Mathf.PI * i / 8f; Box(dock, "Arco_" + i, new Vector3(-Mathf.Cos(a) * 20f, 1.2f + Mathf.Sin(a) * 7f, 0), new Vector3(0.3f, 0.3f, 10.2f), i % 2 == 0 ? mPink : mChrome); }
        Box(dock, "Techo_Vidrio", new Vector3(0, 8.4f, 0), new Vector3(30f, 0.1f, 10.2f), AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/GB_Glass.mat") ?? mDark);
        Text(dock, "Cartel", new Vector3(0, 9.6f, -5.2f), Vector3.zero, "<color=#3FE8FF>MAGLEV</color> · ESTACIÓN <color=#FF3FB0>CONCIERTO</color>", 9, new Vector2(30, 2), Color.white);
        var arrive = new GameObject("TP_Llegada_Concierto").transform; arrive.SetParent(R, false); arrive.localPosition = new Vector3(0, 0.1f, 84f); arrive.localRotation = Quaternion.Euler(0, 180, 0);
        var home = GameObject.Find("Spawn"); var boxesT = GameObject.Find("TP_Destino_Boxes") ?? GameObject.Find("Race_v1/TP_Destino_Boxes");
        var mTxt = M("Panel_Fondo", "#06030C", 0, 0.8f);
        void Panel(Transform parent, string nm, Vector3 worldPos, float yaw, string label, Transform target, Material frame)
        {
            var p = new GameObject(nm); p.transform.SetParent(parent, true); p.transform.SetPositionAndRotation(worldPos, Quaternion.Euler(0, yaw, 0));
            Box(p.transform, "Marco", Vector3.zero, new Vector3(1.1f, 0.62f, 0.04f), frame);
            Box(p.transform, "Pantalla", new Vector3(0, 0, -0.012f), new Vector3(1.04f, 0.56f, 0.03f), mTxt);
            var t = Text(p.transform, "Texto", new Vector3(0, 0, -0.03f), Vector3.zero, "<color=#FF4FB8>MAGLEV</color>\n" + label, 1.6f, new Vector2(1f, 0.5f), new Color(0.25f, 0.95f, 1f));
            var bc = p.AddComponent<BoxCollider>(); bc.size = new Vector3(1.1f, 0.62f, 0.1f);
            var tp = UdonSharpUndo.AddComponent<BMTeleport>(p); tp.target = target; tp.InteractionText = label.Split('\n')[0]; UdonSharpEditorUtility.CopyProxyToUdon(tp);
        }
        // en el muelle: volver al hall y a los boxes
        var dw = R.TransformPoint(new Vector3(-4f, 2.6f, 92f + 4.9f));
        if (home != null) Panel(dock, "Panel_VolverACasa", R.TransformPoint(new Vector3(-1.5f, 2.6f, 96.8f)), 0f, "VOLVER A CASA", home.transform, mCyan);
        if (boxesT != null) Panel(dock, "Panel_IrABoxes", R.TransformPoint(new Vector3(1.5f, 2.6f, 96.8f)), 0f, "IR A LOS BOXES", boxesT.transform, mPink);
        _ = dw;
        // portales de ida (hasta que exista el maglev): hall y boxes, al lado de los paneles existentes
        var portals = GameObject.Find("Concierto_Portales_v1"); if (portals != null) Object.DestroyImmediate(portals);
        portals = new GameObject("Concierto_Portales_v1");
        Panel(portals.transform, "Panel_Concierto_Hall", new Vector3(2.6f, 1.3f, 32.1f), 90f, "IR AL CONCIERTO\n<size=60%>escenario flotante</size>", arrive, mPink);
        Panel(portals.transform, "Panel_Concierto_Boxes", new Vector3(-97.6f, 1.3f, -24.4f), 90f, "IR AL CONCIERTO\n<size=60%>escenario flotante</size>", arrive, mPink);

        // ================================================================ mallas combinadas del truss
        int tv = trussB.Emit(R, "Truss");
        log.Append($"truss {tv / 1000}k vért · {movers.Count} móviles · {lasers.Count} láseres · {flames.Count} lanzallamas · {fireworks.Count} morteros · ");

        // estático para batching (lo que no se mueve)
        foreach (var t in new[] { plat, stage }) foreach (var mr in t.GetComponentsInChildren<MeshRenderer>()) GameObjectUtility.SetStaticEditorFlags(mr.gameObject, StaticEditorFlags.BatchingStatic);

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    // --------------------------------------------------------------------------------------------- batería (procedural)
    // origen = butaca de la baterista; +z hacia el público. Cada pieza deja un "Objetivo_*" en el punto de golpe (para el IK).
    static Transform BuildDrumKit(Transform parent, Vector3 throne)
    {
        var kit = new GameObject("Bateria").transform; kit.SetParent(parent, false); kit.localPosition = throne;
        Cyl(kit, "Butaca_Asiento", new Vector3(0, 0.55f, 0), new Vector3(0.38f, 0.04f, 0.38f), mBlack);
        Cyl(kit, "Butaca_Pie", new Vector3(0, 0.27f, 0), new Vector3(0.05f, 0.27f, 0.05f), mChrome);
        void Target(Transform piece, string nm, Vector3 lp) { var t = new GameObject("Objetivo_" + nm).transform; t.SetParent(piece, false); t.localPosition = lp; }
        Transform Drum(string nm, Vector3 lp, float r, float depth, Vector3 euler)
        {
            var d = new GameObject(nm).transform; d.SetParent(kit, false); d.localPosition = lp; d.localEulerAngles = euler;
            Cyl(d, "Casco", Vector3.zero, new Vector3(r * 2, depth / 2, r * 2), mShell);
            Cyl(d, "Parche", new Vector3(0, depth / 2 + 0.002f, 0), new Vector3(r * 2 - 0.01f, 0.003f, r * 2 - 0.01f), mHead);
            Cyl(d, "Aro_Sup", new Vector3(0, depth / 2 - 0.01f, 0), new Vector3(r * 2 + 0.02f, 0.015f, r * 2 + 0.02f), mChrome);
            Cyl(d, "Aro_Inf", new Vector3(0, -depth / 2 + 0.01f, 0), new Vector3(r * 2 + 0.02f, 0.015f, r * 2 + 0.02f), mChrome);
            Target(d, nm, new Vector3(0, depth / 2 + 0.01f, -r * 0.25f));
            return d;
        }
        Transform Cymbal(string nm, Vector3 lp, float r, Vector3 tilt)
        {
            var c = new GameObject(nm).transform; c.SetParent(kit, false); c.localPosition = lp; c.localEulerAngles = tilt;
            Cyl(c, "Platillo", Vector3.zero, new Vector3(r * 2, 0.004f, r * 2), mGold);
            Cyl(c, "Campana", new Vector3(0, 0.012f, 0), new Vector3(r * 0.45f, 0.012f, r * 0.45f), mGold);
            Target(c, nm, new Vector3(0, 0.01f, -r * 0.7f));
            // pie
            Cyl(kit, "Pie_" + nm, new Vector3(lp.x, lp.y * 0.5f, lp.z), new Vector3(0.025f, lp.y * 0.5f, 0.025f), mChrome);
            Cyl(kit, "Tripode_" + nm, new Vector3(lp.x, 0.02f, lp.z), new Vector3(0.45f, 0.01f, 0.45f), mChrome);
            return c;
        }
        // bombo (eje z) con logo
        var kick = new GameObject("Bombo").transform; kick.SetParent(kit, false); kick.localPosition = new Vector3(0, 0.29f, 0.78f);
        Cyl(kick, "Casco", Vector3.zero, new Vector3(0.56f, 0.23f, 0.56f), mShell, new Vector3(90, 0, 0));
        Cyl(kick, "Parche_Frontal", new Vector3(0, 0, 0.232f), new Vector3(0.54f, 0.003f, 0.54f), mBlack, new Vector3(90, 0, 0));
        Cyl(kick, "Aro_Neon", new Vector3(0, 0, 0.236f), new Vector3(0.58f, 0.004f, 0.58f), mPink, new Vector3(90, 0, 0));
        Text(kick, "Logo", new Vector3(0, 0, 0.245f), new Vector3(0, 180, 0), "<color=#FF3FB0>♠</color>\n<size=50%>BLACKROSE</size>", 1.2f, new Vector2(0.5f, 0.4f), Color.white);
        var pedal = Box(kit, "Pedal_Bombo", new Vector3(0, 0.03f, 0.42f), new Vector3(0.1f, 0.03f, 0.28f), mChrome); Target(pedal.transform, "Bombo", new Vector3(0, 0.5f, 0));
        Drum("Caja", new Vector3(-0.3f, 0.64f, 0.38f), 0.18f, 0.14f, new Vector3(-6, 0, 4));
        Cyl(kit, "Pie_Caja", new Vector3(-0.3f, 0.3f, 0.38f), new Vector3(0.03f, 0.3f, 0.03f), mChrome);
        Drum("Tom_1", new Vector3(-0.2f, 0.9f, 0.68f), 0.15f, 0.2f, new Vector3(-22, 0, 8));
        Drum("Tom_2", new Vector3(0.2f, 0.9f, 0.68f), 0.165f, 0.22f, new Vector3(-22, 0, -8));
        Drum("Tom_Piso", new Vector3(0.56f, 0.42f, 0.34f), 0.21f, 0.36f, new Vector3(-3, 0, -3));
        // hi-hat: dos platillos + pedal
        var hh = Cymbal("HiHat", new Vector3(-0.62f, 0.95f, 0.42f), 0.18f, new Vector3(-4, 0, 0));
        Cyl(hh, "Platillo_Inf", new Vector3(0, -0.03f, 0), new Vector3(0.36f, 0.004f, 0.36f), mGold);
        Cymbal("Crash", new Vector3(-0.62f, 1.38f, 0.82f), 0.23f, new Vector3(-24, 0, 14));
        Cymbal("Ride", new Vector3(0.78f, 1.12f, 0.6f), 0.26f, new Vector3(-16, 0, -14));
        Cymbal("China", new Vector3(0.42f, 1.48f, 0.98f), 0.2f, new Vector3(-28, 0, -10));
        // baquetas apoyadas en la caja (para el modelo)
        Cyl(kit, "Baqueta_I", new Vector3(-0.36f, 0.73f, 0.38f), new Vector3(0.014f, 0.2f, 0.014f), M("Madera_Baqueta", "#E8C99A", 0, 0.4f), new Vector3(0, 30, 82));
        Cyl(kit, "Baqueta_D", new Vector3(-0.24f, 0.73f, 0.36f), new Vector3(0.014f, 0.2f, 0.014f), M("Madera_Baqueta", "#E8C99A", 0, 0.4f), new Vector3(0, -20, 82));
        return kit;
    }
}
