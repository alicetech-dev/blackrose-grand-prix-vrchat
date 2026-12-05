// DESFILE DE GLOBOS AEROSTÁTICOS CON FORMAS (pedido 2026-11-10: "los globos tienen que ser con formas: corazón, as de
// espadas negro, uno con forma de pene gigante negro, otro con forma de zapato de tacón, uno con forma de bimbo de globo
// y así, como un desfile de esos de globos aerostáticos").
// Lo llama BuildBalloons (Rebuild Balloons). Cada globo: envoltura de látex brillante (~20–26 m) + canasta, cuerdas y
// quemador. Van en fila por un circuito cerrado sobre el mar, por encima del paseo en globo (BMParade).
// Mallas propias, estilo escultura de globos: partes infladas (tubos y elipsoides) y superficies implícitas (corazón).
using System.Collections.Generic;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    // ---------------------------------------------------------------- mallas infladas
    static void Ellipsoid(MB mb, Vector3 c, Quaternion q, Vector3 r, int rings = 18, int segs = 28)
    {
        int b0 = mb.v.Count;
        for (int i = 0; i <= rings; i++)
        {
            float th = Mathf.PI * i / rings;
            for (int s = 0; s <= segs; s++)
            {
                float ph = Mathf.PI * 2 * s / segs;
                var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                var n = q * new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).normalized;
                mb.Add(c + q * Vector3.Scale(d, r), n, new Vector2(s / (float)segs, i / (float)rings));
            }
        }
        int W = segs + 1;
        for (int i = 0; i < rings; i++)
            for (int s = 0; s < segs; s++)
            {
                int a = b0 + i * W + s, b = a + 1, cc = a + W, d = cc + 1;
                var o = mb.n[a] + mb.n[d];
                mb.Tri(a, b, cc, o); mb.Tri(b, d, cc, o);
            }
    }

    // tubo inflado a lo largo de una polilínea (Catmull-Rom), radio por punto, puntas redondeadas
    static void Tube(MB mb, Vector3[] P, float[] R, int segs = 26, int sub = 6)
    {
        // curva densa
        var C = new List<Vector3>(); var CR = new List<float>();
        for (int k = 0; k < P.Length - 1; k++)
        {
            Vector3 p0 = P[Mathf.Max(0, k - 1)], p1 = P[k], p2 = P[k + 1], p3 = P[Mathf.Min(P.Length - 1, k + 2)];
            for (int j = 0; j < sub; j++)
            {
                float u = j / (float)sub, u2 = u * u, u3 = u2 * u;
                C.Add(0.5f * ((2 * p1) + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u2 + (-p0 + 3 * p1 - 3 * p2 + p3) * u3));
                CR.Add(Mathf.Lerp(R[k], R[k + 1], Mathf.SmoothStep(0, 1, u)));
            }
        }
        C.Add(P[P.Length - 1]); CR.Add(R[R.Length - 1]);
        int n = C.Count;
        var T = new Vector3[n];
        for (int i = 0; i < n; i++) T[i] = (C[Mathf.Min(n - 1, i + 1)] - C[Mathf.Max(0, i - 1)]).normalized;
        var N = new Vector3[n];
        N[0] = Vector3.Cross(T[0], Mathf.Abs(T[0].y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        for (int i = 1; i < n; i++) { var v = N[i - 1] - T[i] * Vector3.Dot(N[i - 1], T[i]); N[i] = v.sqrMagnitude > 1e-6f ? v.normalized : N[i - 1]; }
        // anillos: tapa inicial (media esfera), cuerpo, tapa final
        var ringC = new List<Vector3>(); var ringR = new List<float>(); var ringT = new List<int>(); var ringOff = new List<float>();
        const int cap = 7;
        for (int k = 0; k < cap; k++) { float a = Mathf.PI * 0.5f * k / cap; ringC.Add(C[0] - T[0] * CR[0] * Mathf.Cos(a)); ringR.Add(CR[0] * Mathf.Sin(a)); ringT.Add(0); ringOff.Add(-Mathf.Cos(a)); }
        for (int i = 0; i < n; i++) { ringC.Add(C[i]); ringR.Add(CR[i]); ringT.Add(i); ringOff.Add(0); }
        for (int k = cap - 1; k >= 0; k--) { float a = Mathf.PI * 0.5f * k / cap; ringC.Add(C[n - 1] + T[n - 1] * CR[n - 1] * Mathf.Cos(a)); ringR.Add(CR[n - 1] * Mathf.Sin(a)); ringT.Add(n - 1); ringOff.Add(Mathf.Cos(a)); }
        int b0 = mb.v.Count, W = segs + 1;
        for (int r = 0; r < ringC.Count; r++)
        {
            int ti = ringT[r]; var t = T[ti]; var nn = N[ti]; var bb = Vector3.Cross(t, nn);
            for (int s = 0; s <= segs; s++)
            {
                float ph = Mathf.PI * 2 * s / segs;
                var radial = nn * Mathf.Cos(ph) + bb * Mathf.Sin(ph);
                var nrm = (radial * Mathf.Sqrt(Mathf.Max(0f, 1 - ringOff[r] * ringOff[r])) + t * ringOff[r]).normalized;
                mb.Add(ringC[r] + radial * ringR[r], nrm, new Vector2(s / (float)segs, r / (float)ringC.Count));
            }
        }
        for (int r = 0; r < ringC.Count - 1; r++)
            for (int s = 0; s < segs; s++)
            {
                int a = b0 + r * W + s, b = a + 1, cc = a + W, d = cc + 1;
                var o = mb.n[a] + mb.n[d];
                mb.Tri(a, b, cc, o); mb.Tri(b, d, cc, o);
            }
    }

    // superficie implícita estrellada desde c: f(p) < 0 adentro. Rayos desde el centro + bisección; normal = gradiente.
    static void RadialImplicit(MB mb, Vector3 c, System.Func<Vector3, float> f, float maxR, float scale, int rings = 40, int segs = 56)
    {
        int b0 = mb.v.Count;
        System.Func<Vector3, Vector3> grad = p =>
        {
            const float e = 0.004f;
            return new Vector3(f(p + Vector3.right * e) - f(p - Vector3.right * e), f(p + Vector3.up * e) - f(p - Vector3.up * e), f(p + Vector3.forward * e) - f(p - Vector3.forward * e)).normalized;
        };
        for (int i = 0; i <= rings; i++)
        {
            float th = Mathf.PI * i / rings;
            for (int s = 0; s <= segs; s++)
            {
                float ph = Mathf.PI * 2 * s / segs;
                var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                float lo = 0f, hi = 0f;
                for (float tt = 0.01f; tt <= maxR; tt += 0.01f) { if (f(d * tt) >= 0f) { hi = tt; break; } lo = tt; }
                if (hi == 0f) hi = maxR;
                for (int k = 0; k < 24; k++) { float m = (lo + hi) * 0.5f; if (f(d * m) < 0f) lo = m; else hi = m; }
                var p = d * lo;
                var g = grad(p); if (g.sqrMagnitude < 0.5f || Vector3.Dot(g, d) < -0.2f) g = d;
                mb.Add(c + p * scale, g, new Vector2(s / (float)segs, i / (float)rings));
            }
        }
        int W = segs + 1;
        for (int i = 0; i < rings; i++)
            for (int s = 0; s < segs; s++)
            {
                int a = b0 + i * W + s, b = a + 1, cc = a + W, d = cc + 1;
                var o = (mb.v[a] + mb.v[d]) * 0.5f - c;
                mb.Tri(a, b, cc, o); mb.Tri(b, d, cc, o);
            }
    }

    // corazón 3D de Taubin (z arriba, y profundidad) en coordenadas de Unity (Y arriba, Z profundidad)
    static float HeartF(Vector3 p) { float x = p.x, y = p.z * 1.35f, z = p.y; float a = x * x + 2.25f * y * y + z * z - 1f; return a * a * a - x * x * z * z * z - 0.1125f * y * y * z * z * z; }

    // ---------------------------------------------------------------- envolturas (local: base y≈0, frente hacia +Z)
    class Env { public string name; public List<(MB mb, Material m)> parts = new List<(MB, Material)>(); public GameObject extra; public float height; }

    static Env EnvHeart(string name, Material latex)
    {
        var e = new Env { name = name }; var mb = new MB();
        RadialImplicit(mb, new Vector3(0, 10.5f, 0), HeartF, 1.6f, 10.2f);
        e.parts.Add((mb, latex)); return e;
    }

    static Env EnvSpade(Material latex, Material neon)
    {
        var e = new Env { name = "AsDeEspadas" }; var mb = new MB();
        RadialImplicit(mb, new Vector3(0, 12.5f, 0), p => HeartF(new Vector3(p.x, -p.y, p.z)), 1.6f, 9.6f);
        Tube(mb, new[] { new Vector3(0, 6f, 0), new Vector3(0, 0.5f, 0), new Vector3(0, -3.2f, 0) }, new[] { 1.2f, 1.5f, 3.6f });   // tallo que se abre
        e.parts.Add((mb, latex));
        // "A" de neón rosa en las dos caras
        var g = new GameObject("Letras");
        foreach (int side in new[] { 1, -1 })
        {
            var tg = new GameObject("A"); tg.transform.SetParent(g.transform, false);
            tg.transform.localPosition = new Vector3(0, 12.8f, side * 5.2f); tg.transform.localRotation = Quaternion.Euler(0, side > 0 ? 180 : 0, 0);
            var tm = tg.AddComponent<TMPro.TextMeshPro>(); tm.text = "A"; tm.fontSize = 70; tm.fontStyle = TMPro.FontStyles.Bold;
            tm.alignment = TMPro.TextAlignmentOptions.Center; tm.color = new Color(1f, 0.3f, 0.75f); tm.rectTransform.sizeDelta = new Vector2(10, 10); tm.enableWordWrapping = false;
        }
        e.extra = g; return e;
    }

    static Env EnvPhallus(Material latex)
    {
        var e = new Env { name = "PeneGigante" }; var mb = new MB();
        Ellipsoid(mb, new Vector3(-3.1f, 3.4f, 0.2f), Quaternion.Euler(0, 0, 8), new Vector3(3.5f, 3.4f, 3.3f));
        Ellipsoid(mb, new Vector3(3.1f, 3.4f, 0.2f), Quaternion.Euler(0, 0, -8), new Vector3(3.5f, 3.4f, 3.3f));
        Tube(mb, new[] { new Vector3(0, 4.5f, 1.2f), new Vector3(0, 10f, 1.0f), new Vector3(0, 15.5f, 0.6f), new Vector3(0, 18f, 0.3f) }, new[] { 3.1f, 3.0f, 2.85f, 2.75f });
        Ellipsoid(mb, new Vector3(0, 19.6f, 0.35f), Quaternion.Euler(-6, 0, 0), new Vector3(3.35f, 3.0f, 3.25f));      // glande
        Tube(mb, new[] { new Vector3(-3.0f, 18.4f, 0.3f), new Vector3(0, 18.1f, 3.1f), new Vector3(3.0f, 18.4f, 0.3f) }, new[] { 0.55f, 0.6f, 0.55f }); // reborde
        e.parts.Add((mb, latex)); return e;
    }

    static Env EnvBimbo(Material skin, Material hair, Material suit, Material lips, Material black)
    {
        var e = new Env { name = "BimboDeGlobo" }; var sk = new MB(); var hr = new MB(); var su = new MB(); var lp = new MB(); var bk = new MB();
        // piernas y tacones
        foreach (int s in new[] { -1, 1 })
        {
            Tube(sk, new[] { new Vector3(1.45f * s, 10.2f, 0), new Vector3(1.25f * s, 5.6f, 0.25f), new Vector3(1.05f * s, 1.3f, 0) }, new[] { 1.35f, 1.0f, 0.72f });
            Ellipsoid(su, new Vector3(1.05f * s, 0.75f, 0.45f), Quaternion.Euler(-12, 0, 0), new Vector3(0.75f, 0.6f, 1.25f));
            Tube(su, new[] { new Vector3(1.05f * s, 0.6f, -0.6f), new Vector3(1.05f * s, -0.4f, -0.7f) }, new[] { 0.22f, 0.15f });       // taco
            // brazos en jarra
            Tube(sk, new[] { new Vector3(2.35f * s, 17.3f, 0), new Vector3(3.5f * s, 14.6f, 0.2f), new Vector3(2.55f * s, 12.4f, 0.7f) }, new[] { 0.85f, 0.72f, 0.62f });
            Ellipsoid(sk, new Vector3(2.4f * s, 12.1f, 0.75f), Quaternion.identity, new Vector3(0.6f, 0.55f, 0.5f));
            // pecho (bikini)
            Ellipsoid(su, new Vector3(1.4f * s, 16.1f, 1.05f), Quaternion.identity, new Vector3(1.85f, 1.8f, 1.75f));
            // colitas
            Tube(hr, new[] { new Vector3(2.1f * s, 21.9f, -0.3f), new Vector3(3.6f * s, 21.2f, -0.4f), new Vector3(4.1f * s, 19.0f, -0.3f), new Vector3(3.8f * s, 17.4f, -0.2f) }, new[] { 0.95f, 0.9f, 0.75f, 0.45f });
            // ojos
            Ellipsoid(bk, new Vector3(0.62f * s, 21.0f, 1.62f), Quaternion.identity, new Vector3(0.26f, 0.36f, 0.16f), 10, 14);
        }
        Ellipsoid(su, new Vector3(0, 10.9f, 0), Quaternion.identity, new Vector3(2.95f, 2.15f, 2.2f));                         // cadera (bikini)
        Tube(sk, new[] { new Vector3(0, 11.8f, 0), new Vector3(0, 13.6f, 0.1f), new Vector3(0, 17.4f, 0) }, new[] { 1.75f, 1.4f, 1.8f }); // cintura y torso
        Tube(sk, new[] { new Vector3(0, 17.6f, 0), new Vector3(0, 19.2f, 0) }, new[] { 0.65f, 0.6f });                          // cuello
        Ellipsoid(sk, new Vector3(0, 20.7f, 0), Quaternion.identity, new Vector3(1.8f, 2.1f, 1.85f));                           // cabeza
        Ellipsoid(hr, new Vector3(0, 21.4f, -0.55f), Quaternion.identity, new Vector3(2.35f, 2.45f, 2.1f));                     // pelo
        Ellipsoid(hr, new Vector3(0, 22.3f, 0.75f), Quaternion.Euler(15, 0, 0), new Vector3(2.0f, 0.8f, 1.2f));                 // flequillo
        Ellipsoid(lp, new Vector3(0, 19.95f, 1.72f), Quaternion.identity, new Vector3(0.6f, 0.3f, 0.28f), 12, 16);              // labios
        e.parts.Add((sk, skin)); e.parts.Add((hr, hair)); e.parts.Add((su, suit)); e.parts.Add((lp, lips)); e.parts.Add((bk, black));
        return e;
    }

    static Env EnvLips(Material latex)
    {
        var e = new Env { name = "Labios" }; var mb = new MB(); const float k = 2.4f;
        var up = new[] { new Vector3(-4, 0, 0), new Vector3(-2.6f, 0.95f, 0.4f), new Vector3(-0.95f, 1.55f, 0.7f), new Vector3(0, 1.05f, 0.85f), new Vector3(0.95f, 1.55f, 0.7f), new Vector3(2.6f, 0.95f, 0.4f), new Vector3(4, 0, 0) };
        var dn = new[] { new Vector3(-4, -0.1f, 0), new Vector3(-2.4f, -1.4f, 0.6f), new Vector3(0, -2.05f, 0.95f), new Vector3(2.4f, -1.4f, 0.6f), new Vector3(4, -0.1f, 0) };
        for (int i = 0; i < up.Length; i++) up[i] = up[i] * k + new Vector3(0, 9f, 0);
        for (int i = 0; i < dn.Length; i++) dn[i] = dn[i] * k + new Vector3(0, 9f, 0);
        Tube(mb, up, new[] { 0.4f, 2.2f, 3.0f, 2.6f, 3.0f, 2.2f, 0.4f }, 28, 8);
        Tube(mb, dn, new[] { 0.4f, 3.0f, 4.0f, 3.0f, 0.4f }, 28, 8);
        e.parts.Add((mb, latex)); return e;
    }

    static Env EnvLipstick(Material caseM, Material gold, Material bullet)
    {
        var e = new Env { name = "Labial" }; var c = new MB(); var g = new MB(); var b = new MB();
        Tube(c, new[] { new Vector3(0, 0.6f, 0), new Vector3(0, 8.5f, 0) }, new[] { 2.6f, 2.6f });
        Tube(g, new[] { new Vector3(0, 8.6f, 0), new Vector3(0, 10.2f, 0) }, new[] { 2.75f, 2.75f });
        Tube(b, new[] { new Vector3(0, 10.4f, 0), new Vector3(0, 16.5f, 0) }, new[] { 2.1f, 2.1f });
        Ellipsoid(b, new Vector3(0, 17.2f, 0.4f), Quaternion.Euler(32, 0, 0), new Vector3(2.1f, 1.5f, 2.3f));
        e.parts.Add((c, caseM)); e.parts.Add((g, gold)); e.parts.Add((b, bullet)); return e;
    }

    static Env EnvRose(Material petalM, Material neon, Material chromeM)
    {
        var e = new Env { name = "RosaNegra" }; var body = new MB(); var edge = new MB(); var sep = new MB();
        const int N = 22; const float S = 8.5f; var c = new Vector3(0, 4.5f, 0);
        for (int k = 0; k < N; k++)
        {
            float t = k / (float)(N - 1);
            Petal(body, edge, c + Vector3.up * (0.35f * (1 - t) * S), k * 137.5f * Mathf.Deg2Rad, Mathf.Lerp(80f, 120f, t),
                  (0.04f + 0.45f * t) * S, (0.45f + 0.85f * t) * S, Mathf.Lerp(6f, 78f, Mathf.Pow(t, 1.25f)) * Mathf.Deg2Rad, 0.25f * t * t * S);
        }
        for (int k = 0; k < 5; k++) Petal(sep, edge, c + Vector3.down * 0.4f, k * 72f * Mathf.Deg2Rad + 0.3f, 40f, 0.8f, 0.75f * S, 100f * Mathf.Deg2Rad, 0.8f);
        Tube(body, new[] { c + Vector3.up * 0.5f, c + Vector3.down * 3.2f }, new[] { 1.5f, 0.6f });
        e.parts.Add((body, petalM)); e.parts.Add((edge, neon)); e.parts.Add((sep, chromeM)); return e;
    }

    static Env EnvClassic(Material latex)
    {
        var e = new Env { name = "GloboBimbo" }; var mb = new MB();
        RadialImplicit(mb, new Vector3(0, 11.5f, 0), p => { float r = 1f - 0.22f * Mathf.Clamp(-p.y, -1f, 1f); var q = new Vector3(p.x / r, p.y * 0.85f, p.z / r); return q.sqrMagnitude - 1f; }, 1.6f, 9.5f);
        e.parts.Add((mb, latex)); return e;
    }

    static Env EnvHeel(Material latex)
    {
        var e = new Env { name = "ZapatoTacon" };
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(HeelDir + "/PAHeels_Display_LOD2.fbx");
        if (fbx == null) return null;
        // el modelo trae el par: juntar todas las mallas en espacio mundo y quedarse con UN zapato (triángulos con x > centro)
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        var V = new List<Vector3>(); var T = new List<int>();
        foreach (var r in inst.GetComponentsInChildren<Renderer>())
        {
            Mesh src = null; Matrix4x4 m = r.transform.localToWorldMatrix;
            if (r is SkinnedMeshRenderer smr) { src = new Mesh(); smr.BakeMesh(src); m = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); }
            else { var mf = r.GetComponent<MeshFilter>(); if (mf != null) src = mf.sharedMesh; }
            if (src == null) continue;
            int b0 = V.Count; foreach (var v in src.vertices) V.Add(m.MultiplyPoint3x4(v));
            for (int sm = 0; sm < src.subMeshCount; sm++) foreach (int t in src.GetTriangles(sm)) T.Add(b0 + t);
        }
        Object.DestroyImmediate(inst);
        if (V.Count == 0) return null;
        float midX = 0f; foreach (var v in V) midX += v.x; midX /= V.Count;
        var keep = new List<int>();
        for (int i = 0; i < T.Count; i += 3) if ((V[T[i]].x + V[T[i + 1]].x + V[T[i + 2]].x) / 3f > midX) keep.AddRange(new[] { T[i], T[i + 1], T[i + 2] });
        // compactar, girar 90° (largo del zapato en X: de perfil hacia la costa) y escalar a 22 m
        var map = new Dictionary<int, int>(); var NV = new List<Vector3>(); var NT = new List<int>();
        foreach (int i in keep) { if (!map.TryGetValue(i, out int j)) { j = NV.Count; map[i] = j; NV.Add(V[i]); } NT.Add(j); }
        var bb = new Bounds(NV[0], Vector3.zero); foreach (var v in NV) bb.Encapsulate(v);
        var rot = bb.size.z > bb.size.x ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;
        for (int i = 0; i < NV.Count; i++) NV[i] = rot * (NV[i] - bb.center);
        bb = new Bounds(NV[0], Vector3.zero); foreach (var v in NV) bb.Encapsulate(v);
        float sc = 22f / Mathf.Max(bb.size.x, 0.001f);
        for (int i = 0; i < NV.Count; i++) NV[i] = new Vector3(NV[i].x * sc, (NV[i].y - bb.min.y) * sc, NV[i].z * sc);
        var mesh = new Mesh { name = "Desfile_Zapato", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(NV); mesh.SetTriangles(NT, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        string p = PBDir + "/Desfile_Zapato.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p) != null) AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(mesh, p);
        var g = new GameObject("Zapato"); g.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = latex; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        e.extra = g; return e;
    }

    static Bounds BoundsOf(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    // ---------------------------------------------------------------- desfile
    static string BuildParade(Transform root, Material stringM, Material black, Material chrome, Material pink, Material cyan)
    {
        var par = new GameObject("Desfile_Globos"); par.transform.SetParent(root);
        Color E(Color c, float k) => c * k;
        var mPink = Glossy("Desfile_Rosa", new Color(1f, 0.22f, 0.66f), 0.96f, 0.05f, E(new Color(1f, 0.22f, 0.66f), 0.42f));
        var mCyan = Glossy("Desfile_Cian", new Color(0.2f, 0.9f, 1f), 0.96f, 0.05f, E(new Color(0.2f, 0.9f, 1f), 0.42f));
        var mBlack = Glossy("Desfile_Negro", new Color(0.012f, 0.01f, 0.016f), 0.97f, 0.1f, new Color(0.035f, 0.0f, 0.025f));   // negro de verdad (solo un reflejo vino)
        var mFucsia = Glossy("Desfile_Fucsia", new Color(1f, 0.05f, 0.45f), 0.96f, 0.05f, E(new Color(1f, 0.05f, 0.45f), 0.42f));
        var mRed = Glossy("Desfile_Labios", new Color(0.95f, 0.02f, 0.25f), 0.97f, 0.05f, E(new Color(0.95f, 0.02f, 0.25f), 0.42f));
        var mSkin = Glossy("Desfile_Piel", new Color(1f, 0.7f, 0.8f), 0.94f, 0.02f, E(new Color(1f, 0.6f, 0.75f), 0.32f));
        var mGold = Glossy("Desfile_Oro", new Color(1f, 0.82f, 0.32f), 0.95f, 0.6f, E(new Color(1f, 0.75f, 0.25f), 0.42f));
        var mVio = Glossy("Desfile_Violeta", new Color(0.55f, 0.2f, 1f), 0.96f, 0.05f, E(new Color(0.55f, 0.2f, 1f), 0.42f));

        var envs = new List<Env> {
            EnvHeart("CorazonRosa", mPink), EnvSpade(mBlack, pink), EnvBimbo(mSkin, mGold, mFucsia, mRed, mBlack), EnvPhallus(mBlack),
            EnvHeel(mFucsia), EnvLips(mRed), EnvRose(mBlack, pink, chrome), EnvLipstick(mBlack, mGold, mFucsia), EnvHeart("CorazonCian", mCyan), EnvClassic(mVio) };
        envs.RemoveAll(x => x == null);

        // circuito: elipse sobre el mar, lejos de la costa (z −100 … −200)
        const float step = 2f; var dense = new List<Vector3>();
        for (int i = 0; i < 4000; i++) { float a = i / 4000f * Mathf.PI * 2; dense.Add(new Vector3(Mathf.Cos(a) * 190f, 0, -150f + Mathf.Sin(a) * 50f)); }
        var path = new List<Vector3> { dense[0] }; float acc = 0;
        for (int i = 1; i <= dense.Count; i++) { var p = dense[i % dense.Count]; acc += Vector3.Distance(p, dense[i - 1]); if (acc >= step) { path.Add(p); acc -= step; } }
        float L = path.Count * step;

        var items = new List<Transform>(); var offs = new List<float>(); var hts = new List<float>(); var names = new List<string>();
        var rnd = new System.Random(11);
        for (int k = 0; k < envs.Count; k++)
        {
            var env = envs[k];
            var g = new GameObject("Globo_" + env.name); g.transform.SetParent(par.transform);
            var envGo = new GameObject("Envoltura"); envGo.transform.SetParent(g.transform, false);
            int pi = 0; foreach (var (mb, m) in env.parts) { var pg = EmitPB(envGo.transform, "Desfile_" + env.name + "_" + pi++, mb, m, false); if (pg != null) pg.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            if (env.extra != null) env.extra.transform.SetParent(envGo.transform, false);
            if (env.name == "RosaNegra") envGo.transform.localRotation = Quaternion.Euler(58, 0, 0);   // la flor abierta mira a la costa
            var b = BoundsOf(envGo);
            const float gap = 5.5f;                                                // canasta → base de la envoltura
            envGo.transform.localPosition = new Vector3(0, gap - b.min.y, 0);
            // canasta, quemador y cuerdas
            Prim(g.transform, PrimitiveType.Cylinder, "Canasta", new Vector3(0, 0.55f, 0), new Vector3(2.4f, 0.55f, 2.4f), black);
            Prim(g.transform, PrimitiveType.Cylinder, "Canasta_Aro", new Vector3(0, 1.12f, 0), new Vector3(2.5f, 0.04f, 2.5f), pink);
            Prim(g.transform, PrimitiveType.Cylinder, "Quemador", new Vector3(0, 3.0f, 0), new Vector3(0.7f, 0.3f, 0.7f), chrome);
            Prim(g.transform, PrimitiveType.Sphere, "Llama", new Vector3(0, 3.9f, 0), new Vector3(0.6f, 1.1f, 0.6f), k % 2 == 0 ? pink : cyan);
            var ropes = new MB(); float rr = Mathf.Clamp(Mathf.Min(b.size.x, b.size.z) * 0.22f, 1.6f, 3.2f);
            for (int q = 0; q < 6; q++)
            {
                float a = q * Mathf.PI / 3; var bp = new Vector3(Mathf.Cos(a) * 1.15f, 1.1f, Mathf.Sin(a) * 1.15f);
                FlatPrism(ropes, bp, new Vector3(Mathf.Cos(a) * rr, gap + 0.6f, Mathf.Sin(a) * rr), 0.05f, 0.05f, 4);
            }
            EmitPB(g.transform, "Desfile_Cuerdas_" + env.name, ropes, stringM, false);
            float h = BuildExterior.SeaTop + 36f + (float)rnd.NextDouble() * 22f;
            items.Add(g.transform); offs.Add(k * L / envs.Count); hts.Add(h); names.Add(env.name);
            g.transform.position = path[(int)(offs[k] / step) % path.Count] + Vector3.up * h;
            foreach (var mr in g.GetComponentsInChildren<MeshRenderer>(true)) GameObjectUtility.SetStaticEditorFlags(mr.gameObject, 0);
        }
        var pa = UdonSharpUndo.AddComponent<BMParade>(par);
        pa.items = items.ToArray(); pa.path = path.ToArray(); pa.step = step; pa.offsets = offs.ToArray(); pa.heights = hts.ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(pa);

        // control: que nada del desfile toque la escena en ningún punto del circuito
        int hits = 0; string hitName = "";
        for (int i = 0; i < path.Count; i += 5)
            foreach (float h in hts)
                foreach (var col in Physics.OverlapSphere(path[i] + Vector3.up * (h + 16f), 14f, ~0, QueryTriggerInteraction.Ignore))
                { if (col.transform.IsChildOf(root)) continue; hits++; hitName = col.name; }
        return $"desfile de {items.Count} globos ({string.Join(", ", names)}) en un circuito de {L:0} m sobre el mar, vuelta de {L / pa.speed / 60f:0.0} min" +
               (hits == 0 ? ", sin choques" : $", {hits} cruces con la escena (ej. {hitName})");
    }
}
