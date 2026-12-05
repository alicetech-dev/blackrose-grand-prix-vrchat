// Trazada ideal (pedido 2026-11-09 tras probar en VR: "una línea verde y roja que indique la trayectoria ideal y la frenada").
// Lo corre BuildCars (Rebuild Cars + Pits) después de leer Track/centerline.txt. También: menú Bimbo Mansion > Rebuild Racing Line.
//  1) Línea de mínima curvatura: desplazamiento lateral α por muestra (1 m), suavizado multiescala dentro del ancho
//     de la pista menos el medio ancho del auto.
//  2) Perfil de velocidad con la física de BMCar: agarre + carga aerodinámica (curvas), potencia/tracción/arrastre
//     (aceleración) y frenada; pasadas hacia adelante y hacia atrás sobre la vuelta cerrada.
//  3) Cinta "RacingLine" con uv0 = (ancho, s del eje) y uv1 = (vb, zona de frenada). El shader BimboMansion/RacingLine
//     la colorea en tiempo real con la velocidad del auto local (BMCar escribe _UdonBMLine).
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

public static class BuildRacingLine
{
    const string MeshPath = "Assets/BimboMansion/Track/RacingLine.asset";
    const string MatPath = "Assets/BimboMansion/Materials/RacingLine.mat";

    // física de BMCar (valores por defecto) para el perfil de velocidad
    const float Mass = 775f;          // 720 + media carga de nafta
    const float Power = 380000f, MaxTractive = 9500f, Roll = 72f, Gr = 9.81f;
    // aero de BMCar con los alerones por defecto (14° / 18°): kWing·sen(2θ) delantero + trasero + fondo plano
    static readonly float CDown = 5.5f * Mathf.Sin(28f * Mathf.Deg2Rad) + 5.5f * Mathf.Sin(36f * Mathf.Deg2Rad) + 1.8f;
    static readonly float CDrag = 0.95f + 0.12f * (5.5f * Mathf.Sin(28f * Mathf.Deg2Rad) + 5.5f * Mathf.Sin(36f * Mathf.Deg2Rad));
    const float MuLat = 1.75f;        // un poco menos que mu = 2,0: línea para pilotear, no al límite absoluto
    const float MuBrk = 1.6f;

    public class Result { public float[] S; public float L; public float[] vb; public string log; }

    [MenuItem("Bimbo Mansion/Rebuild Racing Line")]
    public static void Menu()
    {
        var race = GameObject.Find("Race_v1");
        Debug.Log(Build(race != null ? race.transform : null).log);
    }

    public static Result Build(Transform parent)
    {
        var lines = System.IO.File.ReadAllLines(BuildTrack.CenterlinePath);
        var c = new List<Vector3>(); var T = new List<Vector3>(); var w = new List<float>();
        foreach (var ln in lines)
        {
            var f = ln.Split(' '); if (f.Length < 6) continue;
            float F(int k) => float.Parse(f[k], CultureInfo.InvariantCulture);
            c.Add(new Vector3(F(0), F(1), F(2))); T.Add(new Vector3(F(3), 0, F(4)).normalized); w.Add(F(5));
        }
        int N = c.Count;
        var S = new float[N];
        for (int i = 1; i < N; i++) S[i] = S[i - 1] + Vector2.Distance(new Vector2(c[i].x, c[i].z), new Vector2(c[i - 1].x, c[i - 1].z));
        float L = S[N - 1] + Vector2.Distance(new Vector2(c[N - 1].x, c[N - 1].z), new Vector2(c[0].x, c[0].z));
        var R = new Vector3[N]; for (int i = 0; i < N; i++) R[i] = new Vector3(T[i].z, 0, -T[i].x);
        var lim = new float[N]; for (int i = 0; i < N; i++) lim[i] = Mathf.Max(0f, w[i] * 0.5f - 1.0f);

        // ---- 1) mínima curvatura (Jacobi multiescala) ----
        var a = new float[N]; var na = new float[N];
        System.Func<int, Vector3> P = i => { i = ((i % N) + N) % N; return new Vector3(c[i].x, 0, c[i].z) + R[i] * a[i]; };
        foreach (int h in new[] { 40, 24, 12, 6, 3, 1 })
            for (int it = 0; it < 220; it++)
            {
                for (int i = 0; i < N; i++)
                {
                    Vector3 target = (P(i - h) + P(i + h)) * 0.5f;
                    float d = Vector3.Dot(target - P(i), R[i]);
                    na[i] = Mathf.Clamp(a[i] + 0.6f * d, -lim[i], lim[i]);
                }
                System.Array.Copy(na, a, N);
            }
        var p = new Vector3[N]; for (int i = 0; i < N; i++) { p[i] = c[i] + R[i] * a[i]; p[i].y = c[i].y; }

        // ---- 2) perfil de velocidad ----
        var kap = new float[N];
        for (int i = 0; i < N; i++)
        {
            Vector3 A = p[(i - 4 + N) % N], B = p[i], C = p[(i + 4) % N]; A.y = B.y = C.y = 0;
            float ab = (B - A).magnitude, bc = (C - B).magnitude, ca = (A - C).magnitude;
            float area2 = Vector3.Cross(B - A, C - A).magnitude;
            kap[i] = ab * bc * ca < 1e-4f ? 0f : 2f * area2 / (ab * bc * ca);
        }
        float vTop = 0; for (float v = 10; v < 120; v += 0.1f) if (Power / v > CDrag * v * v + Roll * v) vTop = v;
        var vmax = new float[N];
        float muk = MuLat * CDown / Mass;
        for (int i = 0; i < N; i++) vmax[i] = kap[i] <= muk * 1.02f ? vTop : Mathf.Min(vTop, Mathf.Sqrt(MuLat * Gr / (kap[i] - muk)));
        System.Func<float, float> Acc = v =>
        {
            float drive = Mathf.Min(MaxTractive, Power / Mathf.Max(v, 4f));
            float gripRear = MuLat * 0.55f * (Mass * Gr + CDown * v * v);
            return (Mathf.Min(drive, gripRear) - CDrag * v * v - Roll * v) / Mass;
        };
        System.Func<float, float> Brk = v => Mathf.Min(30000f / Mass, MuBrk * 0.85f * (Gr + CDown * v * v / Mass)) + (CDrag * v * v) / Mass;
        float Ds(int i) { float d = S[(i + 1) % N] - S[i]; return d < 0 ? d + L : d; }

        // vb: envolvente de frenada (solo hacia atrás) = la velocidad más alta a la que se puede ir en cada punto
        var vb = (float[])vmax.Clone();
        for (int pass = 0; pass < 3; pass++)
            for (int k = 0; k < N; k++)
            {
                int i = (N - 1 - k), j = (i + 1) % N;
                vb[i] = Mathf.Min(vb[i], Mathf.Sqrt(vb[j] * vb[j] + 2f * Brk(vb[j]) * Ds(i)));
            }
        // perfil completo (adelante + atrás) para estimar el tiempo de vuelta
        var vv = (float[])vb.Clone();
        for (int pass = 0; pass < 3; pass++)
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                vv[j] = Mathf.Min(vb[j], Mathf.Sqrt(vv[i] * vv[i] + 2f * Mathf.Max(0.1f, Acc(vv[i])) * Ds(i)));
            }
        float lap = 0; for (int i = 0; i < N; i++) lap += Ds(i) / Mathf.Max(1f, vv[i]);
        var brakeZone = new float[N]; int nb = 0;
        for (int i = 0; i < N; i++) { if (vb[(i + 1) % N] < vb[i] - 0.02f) { brakeZone[i] = 1f; nb++; } }
        // ensanchar 3 m la marca para que la frenada empiece limpia
        var bz2 = (float[])brakeZone.Clone();
        for (int i = 0; i < N; i++) if (brakeZone[i] > 0) for (int d = -3; d <= 1; d++) bz2[(i + d + N) % N] = 1f;

        // ---- 3) cinta ----
        const float half = 0.3f;
        var verts = new List<Vector3>(); var uv0 = new List<Vector2>(); var uv1 = new List<Vector2>(); var tri = new List<int>();
        for (int k = 0; k <= N; k++)
        {
            int i = k % N; float s = k == N ? L : S[i];
            Vector3 t = (p[(i + 1) % N] - p[(i - 1 + N) % N]); t.y = 0; t.Normalize();
            Vector3 r = new Vector3(t.z, 0, -t.x);
            Vector3 q = p[i] + Vector3.up * 0.045f;
            verts.Add(q - r * half); verts.Add(q + r * half);
            uv0.Add(new Vector2(0, s)); uv0.Add(new Vector2(1, s));
            uv1.Add(new Vector2(vb[i], bz2[i])); uv1.Add(new Vector2(vb[i], bz2[i]));
            if (k > 0) { int b = verts.Count - 4; tri.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
        }
        var mesh = new Mesh { name = "RacingLine", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(verts); mesh.SetUVs(0, uv0); mesh.SetUVs(1, uv1); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        mesh = BuildExterior.SaveMesh(mesh, MeshPath);

        var mat = BuildExterior.LoadOrCreate(MatPath, "BimboMansion/RacingLine");
        mat.enableInstancing = true; EditorUtility.SetDirty(mat);

        var old = parent != null ? parent.Find("RacingLine") : null; if (old == null) { var o2 = GameObject.Find("RacingLine"); if (o2 != null) old = o2.transform; }
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject("RacingLine"); if (parent != null) go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
        mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        GameObjectUtility.SetStaticEditorFlags(go, 0);   // no entra al horneado ni al batching (el shader decide qué se ve)

        float vmin = 1e9f; foreach (var x in vv) vmin = Mathf.Min(vmin, x);
        float off = 0; foreach (var x in a) off = Mathf.Max(off, Mathf.Abs(x));
        string log = string.Format(CultureInfo.InvariantCulture,
            "[RacingLine] {0} muestras, vuelta {1:0.0} m · vel. tope {2:0} km/h, mínima {3:0} km/h · tiempo ideal {4:0.0} s · {5} m en zona de frenada · desvío lateral máx {6:0.0} m",
            N, L, vTop * 3.6f, vmin * 3.6f, lap, nb, off);
        return new Result { S = S, L = L, vb = vb, log = log };
    }
}
