// Etapa 3A — Fachadas como las referencias (rotondas de vidrio curvo, losas-balcón anulares, cúpulas, cornisas onduladas).
// Menú: Bimbo Mansion > Rebuild Facades (3A). Idempotente: regenera "Facades_v1" y las mallas de Architecture/Facades.
// NO borra nada del graybox: apaga el renderer de los tambores opacos (Drum*, Glass*, Crown) y sus CapsuleCollider
// (eran esferas macizas de 11 m que no dejaban entrar a las torres). Los pisos de las torres reciben MeshCollider.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    const string MeshDir = "Assets/BimboMansion/Architecture/Facades";
    const string MatDir = "Assets/BimboMansion/Materials/Interior";
    const string Shell = "BimboMansion_Graybox/03_TowersShell";
    const float R = 5.5f;                 // radio del vidrio de las torres
    // cuerpo central: x −28..28, z 28..48
    static bool InBody(Vector3 p, float m = 0.05f) => Mathf.Abs(p.x) < 28f - m && p.z > 28f + m && p.z < 48f - m;

    class MB
    {
        public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public List<Vector2> uv = new List<Vector2>(); public List<int> t = new List<int>();
        public void Tri(int a, int b, int c, Vector3 outward)
        {
            var cr = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (cr.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(cr, outward) >= 0) t.AddRange(new[] { a, b, c }); else t.AddRange(new[] { a, c, b });
        }
        public int Add(Vector3 p, Vector3 nn, Vector2 u) { v.Add(p); n.Add(nn); uv.Add(u); return v.Count - 1; }
    }

    // ---- primitivas ----
    // Perfil (r, y) recorrido en sentido horario (arriba de adentro hacia afuera, borde exterior hacia abajo...):
    // normal del tramo = (−dy, dr). Cada polilínea es suave por dentro; entre polilíneas, arista viva.
    static Vector2[] Normals2D(Vector2[] p)
    {
        var o = new Vector2[p.Length];
        for (int i = 0; i < p.Length; i++)
        {
            Vector2 acc = Vector2.zero;
            if (i > 0) { var d = p[i] - p[i - 1]; acc += new Vector2(-d.y, d.x).normalized; }
            if (i < p.Length - 1) { var d = p[i + 1] - p[i]; acc += new Vector2(-d.y, d.x).normalized; }
            o[i] = acc.normalized;
        }
        return o;
    }

    static void Lathe(MB mb, Vector3 c, Vector2[][] prof, int segs, Func<Vector3, bool> skip = null, bool both = false,
                      float a0 = 0, float a1 = Mathf.PI * 2)
    {
        foreach (var pl in prof)
        {
            var nn = Normals2D(pl);
            foreach (int side in both ? new[] { 1, -1 } : new[] { 1 })
            {
                int b0 = mb.v.Count;
                for (int i = 0; i <= segs; i++)
                {
                    float a = a0 + (a1 - a0) * i / segs; float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    float acc = 0;
                    for (int j = 0; j < pl.Length; j++)
                    {
                        if (j > 0) acc += (pl[j] - pl[j - 1]).magnitude;
                        var nr = nn[j] * side;
                        mb.Add(c + new Vector3(pl[j].x * ca, pl[j].y, pl[j].x * sa), new Vector3(nr.x * ca, nr.y, nr.x * sa),
                               new Vector2(a * Mathf.Max(pl[j].x, 0.5f) * 0.5f, acc * 0.5f));
                    }
                }
                int W = pl.Length;
                for (int i = 0; i < segs; i++)
                {
                    float am = a0 + (a1 - a0) * (i + 0.5f) / segs;
                    for (int j = 0; j < W - 1; j++)
                    {
                        float rm = (pl[j].x + pl[j + 1].x) * 0.5f, ym = (pl[j].y + pl[j + 1].y) * 0.5f;
                        var pm = c + new Vector3(rm * Mathf.Cos(am), ym, rm * Mathf.Sin(am));
                        if (skip != null && skip(pm)) continue;
                        int a = b0 + i * W + j, b = a + W, cc = a + 1, d = b + 1;
                        var o = (mb.n[a] + mb.n[d]).normalized;
                        mb.Tri(a, b, cc, o); mb.Tri(cc, b, d, o);
                    }
                }
            }
        }
    }

    // Barrido de un perfil (u hacia afuera, y) a lo largo de una trayectoria horizontal con su normal exterior.
    static void Sweep(MB mb, List<Vector3> path, List<Vector3> outw, Vector2[][] prof, bool both = false)
    {
        foreach (var pl in prof)
        {
            var nn = Normals2D(pl);
            foreach (int side in both ? new[] { 1, -1 } : new[] { 1 })
            {
                int b0 = mb.v.Count; float run = 0;
                for (int k = 0; k < path.Count; k++)
                {
                    if (k > 0) run += (path[k] - path[k - 1]).magnitude;
                    for (int j = 0; j < pl.Length; j++)
                    {
                        var nr = nn[j] * side;
                        mb.Add(path[k] + outw[k] * pl[j].x + Vector3.up * pl[j].y, (outw[k] * nr.x + Vector3.up * nr.y).normalized,
                               new Vector2(run * 0.5f, pl[j].y * 0.5f));
                    }
                }
                int W = pl.Length;
                for (int k = 0; k < path.Count - 1; k++)
                    for (int j = 0; j < W - 1; j++)
                    {
                        int a = b0 + k * W + j, b = a + W, c = a + 1, d = b + 1;
                        var o = (mb.n[a] + mb.n[d]).normalized; mb.Tri(a, b, c, o); mb.Tri(c, b, d, o);
                    }
            }
        }
    }

    static void Box(MB mb, Vector3 c, Vector3 right, Vector3 up, Vector3 fwd, Vector3 h)
    {
        right.Normalize(); up.Normalize(); fwd.Normalize();
        var ax = new[] { right * h.x, up * h.y, fwd * h.z };
        for (int a = 0; a < 3; a++)
            foreach (int s in new[] { 1, -1 })
            {
                var nrm = ax[a].normalized * s; var u = ax[(a + 1) % 3]; var w = ax[(a + 2) % 3]; var fc = c + ax[a] * s;
                int i0 = mb.Add(fc - u - w, nrm, new Vector2(0, 0)), i1 = mb.Add(fc + u - w, nrm, new Vector2(1, 0));
                int i2 = mb.Add(fc - u + w, nrm, new Vector2(0, 1)), i3 = mb.Add(fc + u + w, nrm, new Vector2(1, 1));
                mb.Tri(i0, i1, i2, nrm); mb.Tri(i2, i1, i3, nrm);
            }
    }

    static Vector2[] Circle(Vector2 c, float r, int n = 8)
    {
        var o = new Vector2[n + 1];
        for (int i = 0; i <= n; i++) { float a = -i * Mathf.PI * 2 / n; o[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
        return o;
    }
    static Vector2[][] Rect(float r0, float r1, float y0, float y1) => new[] {
        new[] { new Vector2(r0, y1), new Vector2(r1, y1) }, new[] { new Vector2(r1, y1), new Vector2(r1, y0) },
        new[] { new Vector2(r1, y0), new Vector2(r0, y0) }, new[] { new Vector2(r0, y0), new Vector2(r0, y1) } };
    // losa con nariz redonda: arriba plana, borde exterior semicircular, abajo plana
    static Vector2[][] Slab(float r0, float r1, float y0, float y1)
    {
        float h = (y1 - y0) * 0.5f; var nose = new List<Vector2>();
        for (int i = 0; i <= 8; i++) { float a = Mathf.PI * 0.5f - i * Mathf.PI / 8; nose.Add(new Vector2(r1 - h + Mathf.Cos(a) * h, y0 + h + Mathf.Sin(a) * h)); }
        return new[] { new[] { new Vector2(r0, y1), new Vector2(r1 - h, y1) }, nose.ToArray(),
                       new[] { new Vector2(r1 - h, y0), new Vector2(r0, y0) } };
    }

    // ---- armado ----
    class Parts { public MB pearl = new MB(), glass = new MB(), chrome = new MB(), neon = new MB(), col = new MB(); }

    [MenuItem("Bimbo Mansion/Rebuild Facades (3A)")]
    public static void Menu() { Debug.Log(Build()); }

    public static string Build()
    {
        BuildExterior.EnsureDir(MeshDir);
        var log = new System.Text.StringBuilder("[Facades] ");
        var old = GameObject.Find("Facades_v1"); if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var root = new GameObject("Facades_v1");

        var pearl = MatGloss();
        var glass = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Glass.mat");
        var chrome = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Chrome.mat");
        var neonP = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Neon_Pink.mat");
        var neonC = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Neon_Cyan.mat");

        var bridges = new List<Vector3>();
        foreach (Transform c in GameObject.Find(Shell).transform) if (c.name.StartsWith("Bridge_")) bridges.Add(c.position);

        int off = 0;
        foreach (var (tn, dome, led) in new[] { ("Tower_SW", true, neonC), ("Tower_SE", true, neonP), ("Tower_NW", false, neonP), ("Tower_NE", false, neonC) })
        {
            var tw = GameObject.Find(Shell + "/" + tn).transform;
            Vector3 c = tw.Find("Floor0").position; c.y = 0;
            // puertas: hacia cada puente cercano (planta baja)
            var doors = new List<float>();
            foreach (var b in bridges) { var d = b - c; d.y = 0; if (d.magnitude < 9f) doors.Add(Mathf.Atan2(d.z, d.x)); }
            float halfDoor = Mathf.Asin(1.3f / R);
            bool Door(Vector3 p, bool ground)
            {
                if (!ground) return false;
                float a = Mathf.Atan2(p.z - c.z, p.x - c.x);
                foreach (var d in doors) if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, d * Mathf.Rad2Deg)) < halfDoor * Mathf.Rad2Deg) return true;
                return false;
            }
            var P = new Parts();
            // niveles: (y piso, y techo)
            var lv = new[] { (0.10f, 3.05f), (3.35f, 6.25f) };
            for (int L = 0; L < 2; L++)
            {
                var (y0, y1) = lv[L]; bool g = L == 0;
                Func<Vector3, bool> skipWall = p => InBody(p) || Door(p, g);
                // vidrio de piso a techo, doble cara
                Lathe(P.glass, c, new[] { new[] { new Vector2(R, y0), new Vector2(R, y1) } }, 96, skipWall, true);
                Lathe(P.col, c, new[] { new[] { new Vector2(R, y0), new Vector2(R, y1) } }, 48, skipWall, true);
                // montantes cromados cada 10° + perfiles arriba y abajo
                for (int k = 0; k < 36; k++)
                {
                    float a = k * 10f * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var pm = c + dir * (R + 0.03f) + Vector3.up * ((y0 + y1) * 0.5f);
                    if (InBody(pm) || Door(pm, g)) continue;
                    Box(P.chrome, pm, Vector3.Cross(Vector3.up, dir), Vector3.up, dir, new Vector3(0.035f, (y1 - y0) * 0.5f, 0.05f));
                }
                foreach (var yy in new[] { y0 + 0.04f, y1 - 0.04f })
                    Lathe(P.chrome, c, Rect(R - 0.02f, R + 0.09f, yy - 0.04f, yy + 0.04f), 96, p => InBody(p) || Door(p, g && yy < 1f));
            }
            // zócalo perla
            Lathe(P.pearl, c, Rect(R - 0.1f, R + 0.45f, 0f, 0.10f), 96, p => InBody(p) || Door(p, true));
            // losa-balcón anular del primer piso (nariz redonda) + baranda de vidrio + pasamanos + LED bajo la losa
            Func<Vector3, bool> outBody = p => InBody(p, -0.3f);
            Lathe(P.pearl, c, Slab(R - 0.15f, 7.3f, 3.05f, 3.35f), 128, outBody);
            Lathe(P.col, c, Rect(R - 0.15f, 7.3f, 3.05f, 3.35f), 64, outBody);
            Lathe(P.glass, c, new[] { new[] { new Vector2(7.05f, 3.35f), new Vector2(7.05f, 4.35f) } }, 128, outBody, true);
            Lathe(P.col, c, new[] { new[] { new Vector2(7.05f, 3.35f), new Vector2(7.05f, 4.45f) } }, 64, outBody, true);
            Lathe(P.chrome, c, new[] { Circle(new Vector2(7.05f, 4.40f), 0.035f) }, 128, outBody);
            for (int k = 0; k < 48; k++)
            {
                float a = k * 7.5f * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var pm = c + dir * 7.05f + Vector3.up * 3.87f; if (outBody(pm)) continue;
                Box(P.chrome, pm, Vector3.Cross(Vector3.up, dir), Vector3.up, dir, new Vector3(0.02f, 0.52f, 0.03f));
            }
            Lathe(P.neon, c, Rect(7.0f, 7.12f, 3.0f, 3.05f), 128, outBody);
            // cornisa/techo de la torre (disco completo con nariz) + LED
            Lathe(P.pearl, c, Slab(0f, 6.7f, 6.25f, 6.55f), 128, p => InBody(p));
            Lathe(P.col, c, Rect(0f, 6.7f, 6.25f, 6.55f), 64, p => InBody(p));
            Lathe(P.neon, c, Rect(6.4f, 6.52f, 6.2f, 6.25f), 128, outBody);
            if (dome)
            {
                // cúpula de vidrio "geodésica": casquete + nervios cromados (meridianos y paralelos) + remate
                const float rd = 4.6f; float yb = 6.55f; var cap = new List<Vector2>();
                for (int i = 0; i <= 16; i++) { float a = i * Mathf.PI * 0.5f / 16; cap.Add(new Vector2(rd * Mathf.Cos(a), yb + rd * 0.8f * Mathf.Sin(a))); }
                var capArr = cap.ToArray(); Array.Reverse(capArr);
                Lathe(P.glass, c, new[] { capArr }, 96, null, true);
                Lathe(P.chrome, c, Rect(rd - 0.08f, rd + 0.12f, yb, yb + 0.18f), 96);
                foreach (var el in new[] { 22.5f, 45f, 67.5f })
                {
                    float a = el * Mathf.Deg2Rad; var pc = new Vector2(rd * Mathf.Cos(a), yb + rd * 0.8f * Mathf.Sin(a));
                    Lathe(P.chrome, c, new[] { Circle(pc, 0.03f, 6) }, 96);
                }
                for (int k = 0; k < 16; k++)
                {
                    float az = k * Mathf.PI * 2 / 16; var dir = new Vector3(Mathf.Cos(az), 0, Mathf.Sin(az));
                    for (int i = 0; i < 12; i++)
                    {
                        float e0 = i * Mathf.PI * 0.5f / 12, e1 = (i + 1) * Mathf.PI * 0.5f / 12;
                        Vector3 p0 = c + dir * (rd * Mathf.Cos(e0) + 0.01f) + Vector3.up * (yb + rd * 0.8f * Mathf.Sin(e0));
                        Vector3 p1 = c + dir * (rd * Mathf.Cos(e1) + 0.01f) + Vector3.up * (yb + rd * 0.8f * Mathf.Sin(e1));
                        var along = p1 - p0; var side = Vector3.Cross(Vector3.up, dir);
                        Box(P.chrome, (p0 + p1) * 0.5f, side, along, Vector3.Cross(side, along), new Vector3(0.025f, along.magnitude * 0.5f + 0.01f, 0.03f));
                    }
                }
                Lathe(P.chrome, c + Vector3.up * (yb + rd * 0.8f), new[] { Circle(new Vector2(0, 0.12f), 0.25f, 12) }, 24);
                Lathe(P.col, c, new[] { capArr }, 32, null, true);
            }
            else
            {
                // azotea con parapeto de vidrio
                Func<Vector3, bool> sk = p => InBody(p, -0.4f);
                Lathe(P.glass, c, new[] { new[] { new Vector2(6.4f, 6.55f), new Vector2(6.4f, 7.55f) } }, 128, sk, true);
                Lathe(P.col, c, new[] { new[] { new Vector2(6.4f, 6.55f), new Vector2(6.4f, 7.6f) } }, 64, sk, true);
                Lathe(P.chrome, c, new[] { Circle(new Vector2(6.4f, 7.6f), 0.035f) }, 128, sk);
            }
            var tgo = new GameObject(tn + "_Facade"); tgo.transform.SetParent(root.transform);
            Emit(tgo, tn, P, pearl, glass, chrome, led);
            // apagar el tambor opaco y los colliders-esfera; pisos con collider real
            foreach (Transform ch in tw)
            {
                bool shell = ch.name.StartsWith("Drum") || ch.name.StartsWith("Glass") || ch.name == "Crown";
                var r = ch.GetComponent<MeshRenderer>(); if (shell && r != null && r.enabled) { r.enabled = false; off++; }
                foreach (var cc in ch.GetComponents<CapsuleCollider>()) cc.enabled = false;
                if (ch.name.StartsWith("Floor"))
                {
                    var mc = ch.GetComponent<MeshCollider>(); if (mc == null) mc = ch.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = ch.GetComponent<MeshFilter>().sharedMesh; mc.convex = true;
                }
            }
        }
        log.Append($"4 torres con vidrio curvo, balcones y cornisas; 2 cúpulas · {off} tambores opacos apagados · ");
        log.Append(MainBody(root, pearl, glass, chrome, neonP));
        var scene = root.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    // Cuerpo central: balcón ondulado en voladizo al sur (primer piso), cornisa ondulada con LED, montantes en el vidrio.
    static string MainBody(GameObject root, Material pearl, Material glass, Material chrome, Material neon)
    {
        var P = new Parts();
        void Wave(float y0, float y1, float depth, float amp, float x0, float x1, bool rail)
        {
            var front = new List<Vector3>(); var outw = new List<Vector3>(); var back = new List<Vector3>();
            for (float x = x0; x <= x1 + 1e-3f; x += 0.25f)
            {
                float z = 28.1f - (depth + amp * Mathf.Sin(x * Mathf.PI * 2 / 16f));
                front.Add(new Vector3(x, 0, z)); back.Add(new Vector3(x, 0, 28.2f));
            }
            for (int k = 0; k < front.Count; k++)
            {
                var tg = front[Mathf.Min(k + 1, front.Count - 1)] - front[Mathf.Max(k - 1, 0)];
                outw.Add(Vector3.Cross(tg, Vector3.up).normalized * (Vector3.Cross(tg, Vector3.up).z > 0 ? -1 : 1));
            }
            float h = (y1 - y0) * 0.5f;
            // arriba y abajo
            foreach (var (yy, nn) in new[] { (y1, Vector3.up), (y0, Vector3.down) })
            {
                int b0 = P.pearl.v.Count;
                for (int k = 0; k < front.Count; k++)
                {
                    P.pearl.Add(front[k] + Vector3.up * yy - outw[k] * h, nn, new Vector2(front[k].x * 0.5f, 0));
                    P.pearl.Add(back[k] + Vector3.up * yy, nn, new Vector2(front[k].x * 0.5f, 1));
                }
                for (int k = 0; k < front.Count - 1; k++) { int a = b0 + 2 * k; P.pearl.Tri(a, a + 1, a + 2, nn); P.pearl.Tri(a + 2, a + 1, a + 3, nn); }
                int c0 = P.col.v.Count;
                for (int k = 0; k < front.Count; k++) { P.col.Add(front[k] + Vector3.up * yy, nn, Vector2.zero); P.col.Add(back[k] + Vector3.up * yy, nn, Vector2.zero); }
                for (int k = 0; k < front.Count - 1; k++) { int a = c0 + 2 * k; P.col.Tri(a, a + 1, a + 2, nn); P.col.Tri(a + 2, a + 1, a + 3, nn); }
            }
            var nose = new List<Vector2>();
            for (int i = 0; i <= 8; i++) { float a = Mathf.PI * 0.5f - i * Mathf.PI / 8; nose.Add(new Vector2(-h + Mathf.Cos(a) * h, y0 + h + Mathf.Sin(a) * h)); }
            Sweep(P.pearl, front, outw, new[] { nose.ToArray() });
            Sweep(P.col, front, outw, new[] { new[] { new Vector2(0, y1), new Vector2(0, y0) } });
            Sweep(P.neon, front, outw, Rect(-0.35f, -0.23f, y0 - 0.05f, y0));
            if (rail)
            {
                Sweep(P.glass, front, outw, new[] { new[] { new Vector2(-0.25f, y1), new Vector2(-0.25f, y1 + 1.0f) } }, true);
                Sweep(P.col, front, outw, new[] { new[] { new Vector2(-0.25f, y1), new Vector2(-0.25f, y1 + 1.1f) } }, true);
                Sweep(P.chrome, front, outw, new[] { Circle(new Vector2(-0.25f, y1 + 1.05f), 0.035f) });
                for (int k = 0; k < front.Count; k += 4)
                    Box(P.chrome, front[k] - outw[k] * 0.25f + Vector3.up * (y1 + 0.52f), Vector3.Cross(Vector3.up, outw[k]), Vector3.up, outw[k], new Vector3(0.02f, 0.52f, 0.03f));
            }
        }
        Wave(3.05f, 3.35f, 1.7f, 0.6f, -17f, 17f, true);     // balcón primer piso
        Wave(6.70f, 7.00f, 1.1f, 0.35f, -17f, 17f, false);   // cornisa / alero
        // montantes del ventanal sur (cada 2 m, marco de la puerta central x ±2)
        for (float x = -16f; x <= 16.01f; x += 2f)
            if (Mathf.Abs(x) > 0.5f)
            Box(P.chrome, new Vector3(x, 3.1f, 27.86f), Vector3.right, Vector3.up, Vector3.forward, new Vector3(0.04f, 3.05f, 0.06f));
        Box(P.chrome, new Vector3(0, 2.14f, 27.86f), Vector3.right, Vector3.up, Vector3.forward, new Vector3(2.0f, 0.04f, 0.06f));
        // franjas perla horizontales en las fachadas este/oeste/norte (a la altura de la losa)
        Box(P.pearl, new Vector3(0, 3.2f, 48.12f), Vector3.right, Vector3.up, Vector3.forward, new Vector3(28.1f, 0.16f, 0.06f));
        foreach (float sx in new[] { -1f, 1f })
            Box(P.pearl, new Vector3(sx * 28.12f, 3.2f, 38f), Vector3.right, Vector3.up, Vector3.forward, new Vector3(0.06f, 0.16f, 10.1f));
        var go = new GameObject("MainBody_Facade"); go.transform.SetParent(root.transform);
        Emit(go, "MainBody", P, pearl, glass, chrome, neon);
        return "cuerpo central: balcón y alero ondulados con LED, montantes y franjas · ";
    }

    static void Emit(GameObject parent, string key, Parts P, Material pearl, Material glass, Material chrome, Material neon)
    {
        void One(string part, MB mb, Material m, bool gi, bool render = true)
        {
            if (mb.v.Count == 0) return;
            var mesh = new Mesh { name = key + "_" + part, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(mb.v); mesh.SetNormals(mb.n); mesh.SetUVs(0, mb.uv); mesh.SetTriangles(mb.t, 0);
            mesh.RecalculateBounds(); if (render) mesh.RecalculateTangents();
            if (gi) Unwrapping.GenerateSecondaryUVSet(mesh);
            string p = MeshDir + "/" + mesh.name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(p) != null) AssetDatabase.DeleteAsset(p);
            AssetDatabase.CreateAsset(mesh, p);
            var go = new GameObject(part); go.transform.SetParent(parent.transform, false);
            if (render)
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
                if (!gi) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; }
                GameObjectUtility.SetStaticEditorFlags(go, gi
                    ? StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic
                    : StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            }
            else { go.AddComponent<MeshCollider>().sharedMesh = mesh; go.isStatic = true; }
        }
        One("Pearl", P.pearl, pearl, true);
        One("Chrome", P.chrome, chrome, true);
        One("Glass", P.glass, glass, false);
        One("LED", P.neon, neon, false);
        One("Collider", P.col, null, false, false);
        var led = parent.transform.Find("LED");
        if (led != null) GameObjectUtility.SetStaticEditorFlags(led.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic);
    }

    static Material MatGloss()
    {
        var m = BuildExterior.LoadOrCreate(MatDir + "/M_PearlGloss.mat", "Standard");
        ColorUtility.TryParseHtmlString("#0B0810", out var c); m.color = c;   // 2049: laca negra (antes perla)
        m.SetFloat("_Glossiness", 0.94f); m.SetFloat("_Metallic", 0.3f);
        return m;
    }
}
