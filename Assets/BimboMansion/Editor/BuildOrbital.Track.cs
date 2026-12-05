// BIMBOLAND 2049 — (pedido 2026-11-12) pista de buggies alrededor de la luna: suelo lunar irregular marcado con neón,
// gravedad baja radial (BMMoonBuggy), disparos y explosión que devuelve a la base. Se arma dentro de Upgrade().
// MoonGround() DEBE ser idéntica a BMMoonTrack.GroundTY (el buggy no usa colisiones, usa esa función).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static partial class BuildOrbital
{
    const float TrackHalf = 11f, TrackTilt = 30f;
    static float tR; static Vector3 tE1, tE2, tAx, tC;

    static float MoonGround(float th, float y)
    {
        float h = tR + 0.9f
            + 0.8f * Mathf.Sin(6f * th) * Mathf.Cos(y / 9f + 0.4f)
            + 0.35f * Mathf.Sin(15f * th + 1.7f)
            + 0.15f * Mathf.Sin(26f * th + y / 4.3f);
        h += MRamp(th, y, 1.047f) + MRamp(th, y, 3.1416f) + MRamp(th, y, -1.047f);
        float au = Mathf.Abs(TU(th, y));
        if (au > TrackHalf) h -= (au - TrackHalf) * 0.35f;
        return h;
    }
    static float MRamp(float th, float y, float c)
    {   // rampa de salto: sube suave 14 m y corta de golpe (labio perpendicular a la pista)
        float d = th - c; if (d > Mathf.PI) d -= 2f * Mathf.PI; if (d < -Mathf.PI) d += 2f * Mathf.PI;
        float k = YcD(c) / tR; float n = Mathf.Sqrt(1f + k * k);
        float s = (d * tR + (y - Yc(c)) * k) / n;                // metros a lo largo de la pista respecto del labio
        if (s > 0f || s < -14f) return 0f;
        float u = (s + 14f) / 14f; return 2.0f * u * u;
    }
    static Vector3 TDir(float th, float y)
    {
        float a = y / tR;
        return ((tE1 * Mathf.Cos(th) + tE2 * Mathf.Sin(th)) * Mathf.Cos(a) + tAx * Mathf.Sin(a)).normalized;
    }
    // eje serpenteante (idéntico a BMMoonTrack.Yc/YcD/U)
    static float Yc(float th) { return 50f * Mathf.Sin(3f * th) + 5f * Mathf.Sin(8f * th); }
    static float YcD(float th) { return 150f * Mathf.Cos(3f * th) + 40f * Mathf.Cos(8f * th); }
    static float TU(float th, float y) { float k = YcD(th) / tR; return (y - Yc(th)) / Mathf.Sqrt(1f + k * k); }
    static float GroundAt(Vector3 d)
    {
        float th = Mathf.Atan2(Vector3.Dot(d, tE2), Vector3.Dot(d, tE1)), y = Mathf.Asin(Mathf.Clamp(Vector3.Dot(d, tAx), -1f, 1f)) * tR;
        return MoonGround(th, y);
    }
    static Vector3 TTan(float th) { float e = 0.004f; return (TDir(th + e, Yc(th + e)) - TDir(th - e, Yc(th - e))).normalized; }
    // punto a 'v' metros del eje (perpendicular a la pista) en θ
    static Vector3 PDir(float th, float v)
    {
        Vector3 c = TDir(th, Yc(th)); Vector3 side = Vector3.Cross(c, TTan(th)).normalized;
        float a = v / tR; return (c * Mathf.Cos(a) + side * Mathf.Sin(a)).normalized;
    }
    static Vector3 TPos(float th, float v, float lift = 0f) { var d = PDir(th, v); return tC + d * (GroundAt(d) + lift); }

    static Material ShipMat(string name, Color col, Color emit)
    {
        string p = MatDir + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("BimboMansion/SkyShip")); AssetDatabase.CreateAsset(m, p); }
        m.shader = Shader.Find("BimboMansion/SkyShip"); m.SetColor("_Color", col); m.SetColor("_Emission", emit); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
    }

    // malla a partir de quads (cada quad = 4 posiciones locales); un material por malla
    static GameObject QuadMesh(Transform parent, string name, List<Vector3> q, Material m, string asset)
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(asset); bool isNew = mesh == null; if (isNew) mesh = new Mesh();
        mesh.Clear(); mesh.name = name; mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        var tri = new List<int>(); var uv = new List<Vector2>();
        for (int i = 0; i < q.Count; i += 4) { tri.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 }); uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); }
        mesh.SetVertices(q); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        if (q.Count > 0 && Vector3.Dot(mesh.normals[0], q[0]) < 0f) { for (int k = 0; k < tri.Count; k += 3) { int x = tri[k + 1]; tri[k + 1] = tri[k + 2]; tri[k + 2] = x; } mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); }
        if (isNew) AssetDatabase.CreateAsset(mesh, asset); else EditorUtility.SetDirty(mesh);
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.position = tC; g.transform.rotation = Quaternion.identity;
        g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
        return g;
    }
    // parche pegado al suelo entre (th0..th1) x (y0..y1), en espacio local de la luna (origen = centro)
    static void Patch(List<Vector3> q, float th0, float th1, float y0, float y1, float lift)
    {
        int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(th1 - th0) * tR / 1.5f));
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Lerp(th0, th1, i / (float)n), b = Mathf.Lerp(th0, th1, (i + 1) / (float)n);
            q.Add(TPos(a, y0, lift) - tC); q.Add(TPos(a, y1, lift) - tC); q.Add(TPos(b, y0, lift) - tC); q.Add(TPos(b, y1, lift) - tC);
        }
    }

    static string BuildMoonTrack(Transform orb, Transform moon, Transform lunar)
    {
        foreach (var n in new[] { "BMMoonTrack", "BMMoonBuggy", "BMTeleport" }) BuildFacades.EnsureProgram(n);
        var roca = moon.Find("Roca");
        tR = roca != null ? roca.lossyScale.x * 0.5f : 110f; tC = moon.position;
        Vector3 bf = lunar.forward; bf.y = 0; bf.Normalize();
        float t = TrackTilt * Mathf.Deg2Rad;
        tAx = (bf * Mathf.Cos(t) + Vector3.up * Mathf.Sin(t)).normalized;
        tE1 = (Vector3.up - tAx * Vector3.Dot(Vector3.up, tAx)).normalized;
        tE2 = Vector3.Cross(tAx, tE1).normalized;

        // cráteres y colonia que asomen por la pista: fuera
        int killed = 0;
        var del = new List<GameObject>();
        foreach (Transform c in moon)
        {
            if (!(c.name.StartsWith("Crater_") || c.name.StartsWith("Colonia_") || c.name.StartsWith("Torre_"))) continue;
            Vector3 d = (c.position - tC).normalized; float lat = Mathf.Asin(Mathf.Clamp(Vector3.Dot(d, tAx), -1f, 1f)) * tR;
            float th = Mathf.Atan2(Vector3.Dot(d, tE2), Vector3.Dot(d, tE1));
            if (Mathf.Abs(TU(th, lat)) < TrackHalf + 12f + c.lossyScale.x * 0.5f) del.Add(c.gameObject);
        }
        foreach (var g in del) { Object.DestroyImmediate(g); killed++; }

        var root = new GameObject("Pista_Lunar").transform; root.SetParent(orb, false); root.position = tC;
        var rock = ShipMat("Luna_Pista", new Color(0.2f, 0.19f, 0.26f), new Color(0.015f, 0.01f, 0.03f));
        var white = ShipMat("Luna_Blanco", Color.black, new Color(2.2f, 2.2f, 2.4f));
        var black = ShipMat("Luna_Negro", new Color(0.02f, 0.02f, 0.03f), Color.black);

        // ---- suelo irregular: cinta de 360° con faldones que se hunden en la luna
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/BimboMansion/Imported/SpaceArena/Pista_Lunar_Suelo.asset"); bool isNew = mesh == null; if (isNew) mesh = new Mesh();
            mesh.Clear(); mesh.name = "Pista_Lunar_Suelo"; mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            int N = 2400, M = 26; float W = TrackHalf + 4f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float th = -Mathf.PI + i / (float)N * Mathf.PI * 2f;
                for (int j = 0; j <= M; j++) { float y = -W + j / (float)M * 2f * W; v.Add(TPos(th, y) - tC); uv.Add(new Vector2(y / 6f, i * 0.3f)); }
            }
            for (int i = 0; i < N; i++) for (int j = 0; j < M; j++)
                {
                    int a = i * (M + 1) + j, b = a + M + 1;
                    tri.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                }
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            // que el lado visible sea el de afuera de la luna
            if (Vector3.Dot(mesh.normals[(N / 2) * (M + 1) + M / 2], v[(N / 2) * (M + 1) + M / 2]) < 0f) { for (int k = 0; k < tri.Count; k += 3) { int x = tri[k + 1]; tri[k + 1] = tri[k + 2]; tri[k + 2] = x; } mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); }
            if (isNew) AssetDatabase.CreateAsset(mesh, "Assets/BimboMansion/Imported/SpaceArena/Pista_Lunar_Suelo.asset"); else EditorUtility.SetDirty(mesh);
            var g = new GameObject("Suelo"); g.transform.SetParent(root, false); g.transform.position = tC;
            g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = rock; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
        }
        // ---- marcas: pianitos rosa/cian, línea central, largada a cuadros, labios de las rampas
        var qp = new List<Vector3>(); var qc = new List<Vector3>(); var qw = new List<Vector3>(); var qb = new List<Vector3>(); var qg = new List<Vector3>();
        float step = 2.2f / tR;
        for (int i = 0; i * step < Mathf.PI * 2f; i++)
        {
            float a = -Mathf.PI + i * step, b = a + step;
            var q = i % 2 == 0 ? qp : qc;
            Patch(q, a, b, TrackHalf - 1.1f, TrackHalf, 0.05f); Patch(q, a, b, -TrackHalf, -TrackHalf + 1.1f, 0.05f);
            if (i % 3 == 0) Patch(qc, a, a + step * 0.6f, -0.12f, 0.12f, 0.04f);
        }
        float cell = 1.1f; int cols = Mathf.RoundToInt(TrackHalf * 2f / cell);
        for (int row = 0; row < 2; row++)
            for (int k = 0; k < cols; k++)
            {
                float y0 = -TrackHalf + k * cell; float a = (row - 1) * cell / tR;
                Patch((k + row) % 2 == 0 ? qw : qb, a, a + cell / tR, y0, y0 + cell, 0.05f);
            }
        foreach (float c in new[] { 1.047f, 3.1416f, -1.047f })
        {
            Patch(qg, c - 0.5f / tR, c, -TrackHalf, TrackHalf, 0.05f);
            for (int k = 1; k <= 3; k++) Patch(qg, c - (14f + k * 4f) / tR, c - (14f + k * 4f - 0.5f) / tR, -TrackHalf * 0.6f, TrackHalf * 0.6f, 0.05f);
        }
        string MD = "Assets/BimboMansion/Imported/SpaceArena/";
        QuadMesh(root, "Pianito_Rosa", qp, pink, MD + "Pista_Lunar_Rosa.asset");
        QuadMesh(root, "Pianito_Cian", qc, cyan, MD + "Pista_Lunar_Cian.asset");
        QuadMesh(root, "Largada_Blanco", qw, white, MD + "Pista_Lunar_Blanco.asset");
        QuadMesh(root, "Largada_Negro", qb, black, MD + "Pista_Lunar_Negro.asset");
        QuadMesh(root, "Rampas", qg, gold, MD + "Pista_Lunar_Rampas.asset");
        // arco de largada sobre la pista
        {
            Vector3 up = PDir(0f, 0f); Vector3 p0 = TPos(0f, 0f); var arch = new GameObject("Arco_Largada").transform; arch.SetParent(root, false);
            arch.SetPositionAndRotation(p0, Quaternion.LookRotation(TTan(0f), up));
            foreach (float x in new[] { -TrackHalf - 0.6f, TrackHalf + 0.6f }) { P(PrimitiveType.Cube, arch, "Pilar", new Vector3(x, 3.2f, 0), new Vector3(0.5f, 6.4f, 0.5f), latex); P(PrimitiveType.Cube, arch, "Pilar_Filo", new Vector3(x, 3.2f, -0.27f), new Vector3(0.08f, 6.3f, 0.04f), cyan); }
            P(PrimitiveType.Cube, arch, "Viga", new Vector3(0, 6.6f, 0), new Vector3(TrackHalf * 2f + 1.7f, 0.8f, 0.5f), latex);
            P(PrimitiveType.Cube, arch, "Viga_Filo", new Vector3(0, 6.2f, -0.27f), new Vector3(TrackHalf * 2f + 1.7f, 0.05f, 0.04f), pink);
            Txt(arch, "<color=#FF4FB8>GRAN PREMIO SELENE</color> · <color=#3FF3FF>DOLL DYNAMICS</color>", new Vector3(0, 6.6f, -0.27f), new Vector2(22f, 0.8f), 5f);
        }

        // ---- gestor: disparos + explosiones
        var tr = Udon<BMMoonTrack>(root.gameObject);
        var shotsT = new List<Transform>();
        var shotM = ShipMat("Luna_Disparo", Color.black, new Color(4f, 0.6f, 2.4f));
        for (int i = 0; i < 24; i++)
        {
            var s = P(PrimitiveType.Sphere, root, "Disparo_" + i, Vector3.zero, new Vector3(0.28f, 0.28f, 1.8f), shotM);
            s.SetActive(false); shotsT.Add(s.transform);
        }
        var bg = new GameObject("Explosiones"); bg.transform.SetParent(root, false);
        var bps = bg.AddComponent<ParticleSystem>(); var bpr = bg.GetComponent<ParticleSystemRenderer>(); bpr.sharedMaterial = add; bpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var bm = bps.main; bm.loop = false; bm.playOnAwake = false; bm.simulationSpace = ParticleSystemSimulationSpace.World; bm.startSpeed = new ParticleSystem.MinMaxCurve(4f, 16f); bm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.3f);
        bm.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.6f); bm.maxParticles = 600; bm.startColor = new ParticleSystem.MinMaxGradient(new Color(3f, 1.2f, 0.3f), new Color(3f, 0.4f, 1.8f));
        var be = bps.emission; be.rateOverTime = 0f; var bsh = bps.shape; bsh.shapeType = ParticleSystemShapeType.Sphere; bsh.radius = 0.6f;
        var ag = new GameObject("Explosion_Audio"); ag.transform.SetParent(root, false); var bau = ag.AddComponent<AudioSource>(); bau.playOnAwake = false; bau.spatialBlend = 1f; bau.minDistance = 10f; bau.maxDistance = 260f; bau.dopplerLevel = 0f; ag.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
        tr.center = moon; tr.R = tR; tr.e1 = tE1; tr.e2 = tE2; tr.axis = tAx; tr.halfWidth = TrackHalf;
        tr.shots = shotsT.ToArray(); tr.boom = bps; tr.boomAudio = bau;
        tr.boomClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BimboMansion/Audio/Cars/explosion.wav");
        tr.hitClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BimboMansion/Audio/Cars/hit.wav");
        tr.shotClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BimboMansion/Audio/Cars/laser.wav");

        // ---- base: punto de reaparición y panel para ir a la pista
        var resp = lunar.Find("Salida_Pista"); if (resp != null) Object.DestroyImmediate(resp.gameObject);
        resp = new GameObject("Salida_Pista").transform; resp.SetParent(lunar, false); resp.localPosition = new Vector3(0, 0.1f, 2f); resp.localRotation = Quaternion.Euler(0, 180, 0);
        tr.respawn = resp; Sync(tr);

        // ---- andén junto a la largada (lado de la base)
        float py = TrackHalf + 3.4f;
        Vector3 pUp = PDir(0f, py); Vector3 pPos = TPos(0f, TrackHalf + 0.4f);
        var plat = new GameObject("Anden_Boxes").transform; plat.SetParent(root, false);
        plat.SetPositionAndRotation(tC + pUp * ((pPos - tC).magnitude + 0.05f), Quaternion.LookRotation(TTan(0f), pUp));
        P(PrimitiveType.Cube, plat, "Piso", new Vector3(0, -0.2f, 0), new Vector3(6f, 0.4f, 34f), floorM, null, true);
        P(PrimitiveType.Cube, plat, "Piso_Canto", new Vector3(0, -0.36f, 0), new Vector3(6.15f, 0.1f, 34.1f), pink);
        P(PrimitiveType.Cube, plat, "Baranda_Pista", new Vector3(-3f, 0.3f, 0), new Vector3(0.08f, 0.6f, 34f), glass, null, true);
        P(PrimitiveType.Cube, plat, "Baranda_Pista_Neon", new Vector3(-3f, 0.62f, 0), new Vector3(0.1f, 0.04f, 34f), cyan);
        P(PrimitiveType.Cube, plat, "Baranda_Fondo", new Vector3(3f, 0.55f, 0), new Vector3(0.1f, 1.1f, 34f), glass, null, true);
        foreach (float z in new[] { -17f, 17f }) P(PrimitiveType.Cube, plat, "Baranda_Punta", new Vector3(0, 0.55f, z), new Vector3(6f, 1.1f, 0.1f), glass, null, true);
        var spawn = new GameObject("Llegada").transform; spawn.SetParent(plat, false); spawn.localPosition = new Vector3(1f, 0.1f, 0f); spawn.localRotation = Quaternion.Euler(0, -90f, 0);
        Txt(plat, "<color=#FF4FB8>BOXES · BUGGIES LUNARES</color>\n<size=55%><color=#3FF3FF>tocá un buggy para manejar · gatillo der./W acelera · grip der./clic/F dispara\n3 impactos y explotás: volvés a la base · mantener saltar = bajarse</color></size>",
            new Vector3(2.9f, 2.2f, 0), new Vector2(14f, 2.4f), 2.2f, new Vector3(0, 90f, 0));
        Panel(plat, new Vector3(2.4f, 0, 6f), 90f, resp, "VOLVER A LA", "BASE LUNAR", "Volver a la base");
        Panel(lunar, new Vector3(-6f, 0, -15.6f), 180f, spawn, "PISTA LUNAR", "BUGGIES", "Ir a la pista lunar");

        // ---- buggies en la grilla
        int nb = 0;
        foreach (float s in new[] { -15f, -9f, -3f, 3f, 9f, 15f })
        {
            float th = s / tR, y = TrackHalf - 2.3f;
            Buggy(root, tr, nb, TPos(th, y), Quaternion.LookRotation(TTan(th), PDir(th, y)), resp, nb % 2 == 0 ? pink : cyan);
            nb++;
        }
        float L = 0f; for (int i = 0; i < 2000; i++) { float a = -Mathf.PI + i * Mathf.PI * 2f / 2000f; L += Vector3.Distance(TPos(a, 0f), TPos(a + Mathf.PI * 2f / 2000f, 0f)); }
        return $" · pista lunar ({L:F0} m, {nb} buggies, {killed} cráteres fuera)";
    }

    static void Panel(Transform parent, Vector3 lp, float yaw, Transform target, string l1, string l2, string interact)
    {
        var v = new GameObject("Panel_" + l1.Replace(" ", "_")).transform; v.SetParent(parent, false); v.localPosition = lp; v.localRotation = Quaternion.Euler(0, yaw, 0);
        P(PrimitiveType.Cube, v, "Pie", new Vector3(0, 0.55f, 0), new Vector3(0.5f, 1.1f, 0.3f), latex);
        var pan = P(PrimitiveType.Cube, v, "Panel", new Vector3(0, 1.3f, -0.05f), new Vector3(0.9f, 0.55f, 0.06f), screen, null, true);
        P(PrimitiveType.Cube, v, "Filo", new Vector3(0, 1.3f, -0.03f), new Vector3(0.94f, 0.59f, 0.04f), cyan);
        Txt(v, "<color=#3FF3FF>" + l1 + "</color>\n<color=#FF4FB8>" + l2 + "</color>", new Vector3(0, 1.3f, -0.09f), new Vector2(0.85f, 0.5f), 1.1f);
        var tp = Udon<BMTeleport>(pan.gameObject, interact); tp.target = target; Sync(tp);
    }

    static void Buggy(Transform parent, BMMoonTrack tr, int idx, Vector3 pos, Quaternion rot, Transform exit, Material trim)
    {
        var b = new GameObject("Buggy_" + idx).transform; b.SetParent(parent, false); b.SetPositionAndRotation(pos, rot);
        P(PrimitiveType.Cube, b, "Chasis", new Vector3(0, 0.62f, 0), new Vector3(1.7f, 0.3f, 2.9f), latex);
        P(PrimitiveType.Cube, b, "Trompa", new Vector3(0, 0.72f, 1.55f), new Vector3(1.5f, 0.22f, 0.6f), latex, new Vector3(18f, 0, 0));
        foreach (float x in new[] { -0.86f, 0.86f }) P(PrimitiveType.Cube, b, "Neon_Lateral", new Vector3(x, 0.55f, 0), new Vector3(0.04f, 0.06f, 2.8f), trim);
        P(PrimitiveType.Cube, b, "Faro", new Vector3(0, 0.78f, 1.83f), new Vector3(1.1f, 0.06f, 0.04f), cyan);
        P(PrimitiveType.Cube, b, "Stop", new Vector3(0, 0.72f, -1.46f), new Vector3(1.2f, 0.06f, 0.04f), pink);
        var wl = new List<Transform>();
        foreach (var w in new[] { new Vector3(-1.02f, 0.45f, 1.05f), new Vector3(1.02f, 0.45f, 1.05f), new Vector3(-1.02f, 0.45f, -1.05f), new Vector3(1.02f, 0.45f, -1.05f) })
        {
            var piv = new GameObject("Rueda").transform; piv.SetParent(b, false); piv.localPosition = w;
            P(PrimitiveType.Cylinder, piv, "Goma", Vector3.zero, new Vector3(0.9f, 0.16f, 0.9f), latex, new Vector3(0, 0, 90));
            P(PrimitiveType.Cylinder, piv, "Llanta", Vector3.zero, new Vector3(0.5f, 0.17f, 0.5f), trim, new Vector3(0, 0, 90));
            P(PrimitiveType.Cube, piv, "Rayo", Vector3.zero, new Vector3(0.36f, 0.06f, 0.6f), chrome);
            wl.Add(piv);
        }
        // jaula antivuelco con neón
        foreach (var c in new[] { new Vector3(-0.7f, 0, 0.35f), new Vector3(0.7f, 0, 0.35f), new Vector3(-0.7f, 0, -0.8f), new Vector3(0.7f, 0, -0.8f) })
            P(PrimitiveType.Cube, b, "Jaula", c + Vector3.up * 1.3f, new Vector3(0.07f, 1.05f, 0.07f), chrome);
        P(PrimitiveType.Cube, b, "Jaula_Techo", new Vector3(0, 1.84f, -0.22f), new Vector3(1.47f, 0.07f, 1.22f), trim);
        // asiento (visual) y punto de la butaca
        var seatVs = Seat(b, "Butaca", new Vector3(0, 0.38f, -0.25f), Quaternion.identity, exit, 0.92f);
        Object.DestroyImmediate(seatVs.gameObject);
        var sp = new GameObject("Punto_Butaca").transform; sp.SetParent(b, false); sp.localPosition = new Vector3(0, 0.38f + 0.46f * 0.92f, -0.23f);
        // cañón
        P(PrimitiveType.Cylinder, b, "Canon", new Vector3(0, 1.95f, 0.5f), new Vector3(0.14f, 0.55f, 0.14f), chrome, new Vector3(90, 0, 0));
        P(PrimitiveType.Cylinder, b, "Canon_Punta", new Vector3(0, 1.95f, 1.06f), new Vector3(0.18f, 0.03f, 0.18f), trim, new Vector3(90, 0, 0));
        var muz = new GameObject("Boca").transform; muz.SetParent(b, false); muz.localPosition = new Vector3(0, 1.95f, 1.4f);
        // tablero
        P(PrimitiveType.Cube, b, "Tablero", new Vector3(0, 1.0f, 0.6f), new Vector3(0.9f, 0.32f, 0.05f), screen, new Vector3(-20f, 0, 0));
        var hud = Txt(b, "", new Vector3(0, 1.0f, 0.57f), new Vector2(0.88f, 0.3f), 0.75f, new Vector3(-20f, 0, 0));
        // polvo lunar
        var dg = new GameObject("Polvo"); dg.transform.SetParent(b, false); dg.transform.localPosition = new Vector3(0, 0.2f, -1.4f);
        var dps = dg.AddComponent<ParticleSystem>(); var dpr = dg.GetComponent<ParticleSystemRenderer>(); dpr.sharedMaterial = add; dpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var dm = dps.main; dm.loop = true; dm.simulationSpace = ParticleSystemSimulationSpace.World; dm.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f); dm.startLifetime = 1.6f; dm.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.9f); dm.maxParticles = 120;
        dm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.3f, 0.45f, 0.5f), new Color(0.6f, 0.4f, 0.7f, 0.4f));
        var dem = dps.emission; dem.rateOverTime = 0f; var dsh = dps.shape; dsh.shapeType = ParticleSystemShapeType.Box; dsh.scale = new Vector3(1.8f, 0.1f, 0.2f);
        var eg = new GameObject("Motor"); eg.transform.SetParent(b, false); var au = eg.AddComponent<AudioSource>(); au.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BimboMansion/Audio/Cars/engine_loop.wav"); au.loop = true; au.playOnAwake = true; au.volume = 0f; au.spatialBlend = 1f; au.minDistance = 4f; au.maxDistance = 80f; au.dopplerLevel = 0f; eg.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();

        var col = b.gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0, 1f, 0); col.size = new Vector3(2.3f, 2f, 3.4f); col.isTrigger = true;
        var vs = b.gameObject.AddComponent<VRC.SDK3.Components.VRCStation>();
        vs.stationEnterPlayerLocation = sp; vs.stationExitPlayerLocation = exit; vs.seated = true; vs.PlayerMobility = VRC.SDKBase.VRCStation.Mobility.Immobilize; vs.disableStationExit = true;
        var bu = Udon<BMMoonBuggy>(b.gameObject, "Manejar buggy");
        ((VRC.Udon.UdonBehaviour)UdonSharpEditorUtility.GetBackingUdonBehaviour(bu)).proximity = 4f;
        bu.track = tr; bu.index = idx; bu.station = vs; bu.muzzle = muz; bu.wheels = wl.ToArray(); bu.hud = hud; bu.engine = au; bu.dust = dps;
        Sync(bu);
    }
}
