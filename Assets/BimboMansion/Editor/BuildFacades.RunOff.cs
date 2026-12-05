// Zonas de escape — arena + pared de neumáticos (pedido 2026-11-11: "barreras de neumático y arena en las salidas de los pianitos
// para que los autos no vuelen lejos del circuito"). Menú: Bimbo Mansion > Rebuild Run-Offs. Idempotente: regenera "RunOff_v1".
//  · En el lado EXTERIOR de cada curva (y 20 m antes / 10 m después, que es donde el auto se abre), pegado al borde del asfalto:
//      - banquina de arena de 6 m a nivel de la calzada (collider "RunOff_Sand": agarre bajo y mucho freno, ver BMCar)
//      - si la pista va elevada (terraplén), la banquina lleva su propio talud hasta el suelo
//      - pared de neumáticos de 1 m (2 por pila), con colliders por tramos; cada 2.ª pila lleva un neumático neón rosa/cian
//  · Se saltea: túnel / trinchera / vado, la calle de boxes y sus empalmes (14 m), y donde ya hay otra cosa (tribunas, árboles...).
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    [MenuItem("Bimbo Mansion/Rebuild Run-Offs (neumáticos + arena)")]
    public static void MenuRunOff() { Debug.Log(BuildRunOff()); }

    const float RoEdge = 1.2f, RoSand = 6f, RoGround = 0.05f;
    static readonly Vector2[] RoPit = { new Vector2(-108f, -43.5f), new Vector2(-104.5f, -39f), new Vector2(-101.8f, -32f), new Vector2(-101f, -24f),
                                        new Vector2(-101f, 38f), new Vector2(-99.5f, 44f), new Vector2(-95f, 48.2f), new Vector2(-90f, 49.6f) };

    static bool RoNearPit(Vector3 w, float r)
    {
        var q = new Vector2(w.x, w.z);
        for (int k = 0; k < RoPit.Length - 1; k++)
        {
            var a = RoPit[k]; var ab = RoPit[k + 1] - a;
            float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
            if ((q - (a + ab * t)).magnitude < r) return true;
        }
        return false;
    }

    static void RoCap(MB mb, Vector3 c, float r, int sides, float rot)
    {
        for (int s = 0; s < sides; s++)
        {
            float a0 = rot + s * Mathf.PI * 2 / sides, a1 = rot + (s + 1) * Mathf.PI * 2 / sides;
            int i = mb.Add(c, Vector3.up, Vector2.zero), j = mb.Add(c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * r, Vector3.up, Vector2.right),
                k = mb.Add(c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * r, Vector3.up, Vector2.up);
            mb.Tri(i, j, k, Vector3.up);
        }
    }

    // un neumático: prisma de 6 lados (bajo poly: Quest) + tapa opcional
    static void RoTire(MB mb, Vector3 b, float h, float r, bool cap)
    {
        FlatPrism(mb, b, b + Vector3.up * h, r, r, 6);
        if (cap) RoCap(mb, b + Vector3.up * h, r, 6, 0f);
    }

    public static string BuildRunOff()
    {
        Physics.SyncTransforms();
        var P = new List<Vector3>(); var T = new List<Vector3>(); var W = new List<float>(); var Sf = new List<char>();
        foreach (var ln in System.IO.File.ReadAllLines(BuildTrack.CenterlinePath))
        {
            var f = ln.Split(' '); if (f.Length < 7) continue;
            float F(int i) => float.Parse(f[i], CultureInfo.InvariantCulture);
            P.Add(new Vector3(F(0), F(1), F(2))); T.Add(new Vector3(F(3), 0, F(4)).normalized); W.Add(F(5)); Sf.Add(f[6][0]);
        }
        int N = P.Count;
        var old = GameObject.Find("RunOff_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("RunOff_v1");
        Physics.SyncTransforms();

        // lado exterior de cada curva (el auto se abre hacia afuera): giro a la derecha -> exterior = izquierda (-1)
        var side = new int[N]; var mark = new int[N];
        for (int i = 0; i < N; i++)
        {
            float tn = Vector3.SignedAngle(T[(i - 8 + N) % N], T[(i + 8) % N], Vector3.up);
            if (Mathf.Abs(tn) > 6f) side[i] = tn > 0f ? -1 : 1;
        }
        for (int i = 0; i < N; i++)
            if (side[i] != 0) for (int j = -20; j <= 10; j++) { int k = (i + j + N) % N; if (mark[k] == 0) mark[k] = side[i]; }

        Vector3 Out(int i, int sd) { return Vector3.Cross(Vector3.up, T[i]).normalized * sd; }   // hacia afuera de la pista en ese lado
        var ok = new bool[N]; int blocked = 0, nearPit = 0;
        for (int i = 0; i < N; i++)
        {
            if (mark[i] == 0 || Sf[i] != 'A') continue;
            var rt = Out(i, mark[i]);
            float e0 = W[i] * 0.5f + RoEdge;
            var mid = P[i] + rt * (e0 + (RoSand + 1.6f) * 0.5f);
            if (RoNearPit(mid, 14f) || RoNearPit(P[i], 14f)) { nearPit++; continue; }
            bool hit = false;
            foreach (var c in Physics.OverlapBox(mid + Vector3.up * 1.05f, new Vector3((RoSand + 1.6f) * 0.5f, 1f, 0.8f), Quaternion.LookRotation(T[i], Vector3.up), ~0, QueryTriggerInteraction.Ignore))
            {
                string n = c.name;
                if (n.StartsWith("Sec_") || n.StartsWith("Track_") || n.StartsWith("Water") || n == "PoleCol" || n.StartsWith("Terrain") || n.StartsWith("RunOff_")) continue;
                hit = true; break;
            }
            if (hit) { blocked++; continue; }
            ok[i] = true;
        }

        var sandMat = BuildExterior.LoadOrCreate("Assets/BimboMansion/Materials/Theme2049/RunOff_Sand.mat", "Standard");
        sandMat.color = new Color(0.74f, 0.62f, 0.42f); sandMat.SetFloat("_Glossiness", 0.05f); sandMat.SetFloat("_Metallic", 0f); EditorUtility.SetDirty(sandMat);
        var tireMat = BuildExterior.LoadOrCreate("Assets/BimboMansion/Materials/Theme2049/RunOff_Tire.mat", "Standard");
        tireMat.color = new Color(0.045f, 0.045f, 0.055f); tireMat.SetFloat("_Glossiness", 0.22f); tireMat.SetFloat("_Metallic", 0f); EditorUtility.SetDirty(tireMat);
        var tirePink = NeonMat("RunOff_Tire_Pink", new Color(1f, 0.18f, 0.65f), 1.6f);
        var tireCyan = NeonMat("RunOff_Tire_Cyan", new Color(0.25f, 0.95f, 1f), 1.6f);
        var pmPath = MeshDir + "/PM_TireWall.physicMaterial";
        var pm = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(pmPath);
        if (pm == null) { pm = new PhysicMaterial("PM_TireWall") { dynamicFriction = 0.5f, staticFriction = 0.5f, bounciness = 0.05f, bounceCombine = PhysicMaterialCombine.Minimum }; AssetDatabase.CreateAsset(pm, pmPath); }

        var mSand = new MB(); var mTire = new MB(); var mPinkT = new MB(); var mCyanT = new MB();
        var cols = new GameObject("Colliders"); cols.transform.SetParent(root.transform);
        int start = 0; for (int i = 0; i < N; i++) if (!ok[i]) { start = i; break; }
        int tramos = 0, stacks = 0, meters = 0, boxes = 0, sIdx = 0;
        int ii = 0;
        while (ii < N)
        {
            int i0 = (start + ii) % N;
            if (!ok[i0]) { ii++; continue; }
            int sd = mark[i0]; var run = new List<int>();
            while (ii < N && ok[(start + ii) % N] && mark[(start + ii) % N] == sd) { run.Add((start + ii) % N); ii++; }
            if (run.Count < 6) continue;
            tramos++; meters += run.Count;

            // arena (y talud si la pista va elevada)
            var a = new List<int>(); var b = new List<int>(); var c = new List<int>();
            foreach (int i in run)
            {
                var rt = Out(i, sd); float e0 = W[i] * 0.5f + RoEdge, e1 = e0 + RoSand; float y = P[i].y - 0.02f;
                float spread = Mathf.Clamp(1.5f * (y - RoGround), 0f, 12f);
                a.Add(mSand.Add(P[i] + rt * e0 + Vector3.up * (y - P[i].y), Vector3.up, new Vector2(i * 0.25f, 0f)));
                b.Add(mSand.Add(P[i] + rt * e1 + Vector3.up * (y - P[i].y), Vector3.up, new Vector2(i * 0.25f, RoSand * 0.25f)));
                c.Add(mSand.Add(new Vector3(P[i].x, RoGround - 0.02f, P[i].z) + rt * (e1 + spread), (rt + Vector3.up * 0.7f).normalized, new Vector2(i * 0.25f, 0f)));
            }
            for (int k = 0; k < run.Count - 1; k++)
            {
                mSand.Tri(a[k], b[k], a[k + 1], Vector3.up); mSand.Tri(a[k + 1], b[k], b[k + 1], Vector3.up);
                if (P[run[k]].y - RoGround > 0.5f)
                {
                    var rt = Out(run[k], sd) + Vector3.up * 0.7f;
                    mSand.Tri(b[k], c[k], b[k + 1], rt); mSand.Tri(b[k + 1], c[k], c[k + 1], rt);
                }
            }

            // pared de neumáticos al borde exterior de la arena: pilas de 2 (1,0 m) cada ~1,3 m medidos sobre el borde exterior
            Vector3 OutP(int i) { return P[i] + Out(i, sd) * (W[i] * 0.5f + RoEdge + RoSand + 0.6f) + Vector3.up * (-0.02f); }
            float acc = 99f; Vector3 prevQ = OutP(run[0]);
            for (int k = 0; k < run.Count; k++)
            {
                var q = OutP(run[k]); acc += (q - prevQ).magnitude; prevQ = q;
                if (acc < 1.3f) continue;
                acc = 0f;
                RoTire(mTire, q, 0.5f, 0.6f, false);
                var top = (sIdx % 4 == 0) ? mPinkT : (sIdx % 4 == 2) ? mCyanT : mTire;
                RoTire(top, q + Vector3.up * 0.5f, 0.5f, 0.6f, true);
                sIdx++; stacks++;
            }
            // colliders: una caja por ~10 m
            for (int k0 = 0; k0 < run.Count - 1; k0 += 10)
            {
                int k1 = Mathf.Min(k0 + 10, run.Count - 1);
                Vector3 pa = OutP(run[k0]), pb = OutP(run[k1]);
                var dir = pb - pa; dir.y = 0f;
                if (dir.magnitude < 0.5f) continue;
                var g = new GameObject("RunOff_TireCol_" + boxes++); g.transform.SetParent(cols.transform);
                g.transform.position = (pa + pb) * 0.5f + Vector3.up * 0.55f;
                g.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                var bc = g.AddComponent<BoxCollider>(); bc.size = new Vector3(1.25f, 1.1f, dir.magnitude + 1.4f); bc.sharedMaterial = pm;
                g.isStatic = true;
            }
        }

        var sand = EmitOne(root.transform, "RunOff_Sand", mSand, sandMat);
        if (sand != null)
        {
            sand.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
            sand.AddComponent<MeshCollider>().sharedMesh = sand.GetComponent<MeshFilter>().sharedMesh;
        }
        EmitOne(root.transform, "RunOff_Tires", mTire, tireMat);
        EmitOne(root.transform, "RunOff_Tires_Pink", mPinkT, tirePink);
        EmitOne(root.transform, "RunOff_Tires_Cyan", mCyanT, tireCyan);

        var scene = root.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"[RunOff] {tramos} tramos · {meters} m de arena + neumáticos · {stacks} pilas · {boxes} colliders · saltadas {nearPit} muestras por la calle de boxes y {blocked} porque ya había algo";
    }
}
