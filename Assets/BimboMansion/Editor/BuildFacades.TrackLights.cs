// Pista nocturna — faroles LED neón estilo Gran Premio nocturno (pedido 2026-11-09: "como los de Singapur").
// Menú: Bimbo Mansion > Rebuild Track Lights. Idempotente: regenera "TrackLights_v1". Lee Track/centerline.txt (lo escribe Rebuild Track v2).
//  · Cada 24 m, alternando lados (en las rectas largas, ambos lados): poste cromado de 9 m con franja neón rosa/cian,
//    brazo de 3 m sobre la pista y barra de luz blanca fría; un Spot BAKED por poste (cero costo en tiempo real).
//  · Se saltean el túnel (U) y los lugares donde el poste choca con algo (OverlapCapsule).
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    [MenuItem("Bimbo Mansion/Rebuild Track Lights")]
    public static void MenuTrackLights() { Debug.Log(BuildTrackLights()); }

    public static string BuildTrackLights()
    {
        Physics.SyncTransforms();
        var lines = System.IO.File.ReadAllLines(BuildTrack.CenterlinePath);
        var P = new List<Vector3>(); var T = new List<Vector3>(); var W = new List<float>(); var Sf = new List<char>();
        foreach (var ln in lines)
        {
            var f = ln.Split(' '); if (f.Length < 7) continue;
            float F(int i) => float.Parse(f[i], CultureInfo.InvariantCulture);
            P.Add(new Vector3(F(0), F(1), F(2))); T.Add(new Vector3(F(3), 0, F(4)).normalized); W.Add(F(5)); Sf.Add(f[6][0]);
        }
        int N = P.Count;
        var old = GameObject.Find("TrackLights_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("TrackLights_v1");
        var chrome = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Chrome.mat");
        var black = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_BlackLacquer.mat");
        var pink = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Neon_Pink.mat");
        var cyan = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Neon_Cyan.mat");
        var white = BuildExterior.LoadOrCreate("Assets/BimboMansion/Materials/Theme2049/Neon_FloodWhite.mat", "Standard");
        white.color = Color.black; white.EnableKeyword("_EMISSION"); white.SetColor("_EmissionColor", new Color(0.85f, 0.92f, 1f) * 6f);
        white.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;

        // curvatura local para saber si es recta (en las rectas: postes en ambos lados)
        float Curv(int i) { var a = T[(i + N - 6) % N]; var b = T[(i + 6) % N]; return Vector3.Angle(a, b); }

        var mPole = new MB(); var mArm = new MB(); var mPink = new MB(); var mCyan = new MB(); var mBar = new MB();
        var lights = new GameObject("Focos"); lights.transform.SetParent(root.transform);
        int poles = 0, skipped = 0; float acc = 0; int side = 1;
        // calle de boxes (mismos puntos que BuildCars): ningún poste a menos de 7 m de ella (había uno en la salida de boxes)
        var pitLane = new[] { new Vector2(-108f, -43.5f), new Vector2(-104.5f, -39f), new Vector2(-101.8f, -32f), new Vector2(-101f, -24f),
                              new Vector2(-101f, 38f), new Vector2(-99.5f, 44f), new Vector2(-95f, 48.2f), new Vector2(-90f, 49.6f) };
        bool NearPit(Vector3 w)
        {
            var q = new Vector2(w.x, w.z);
            for (int k = 0; k < pitLane.Length - 1; k++)
            {
                var a = pitLane[k]; var ab = pitLane[k + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                if ((q - (a + ab * t)).magnitude < 7f) return true;
            }
            return false;
        }
        for (int i = 0; i < N; i++)
        {
            acc += (P[(i + 1) % N] - P[i]).magnitude;
            if (acc < 24f) continue; acc = 0;
            if (Sf[i] == 'U') continue;
            side = -side;
            var sides = Curv(i) < 6f ? new[] { 1, -1 } : new[] { side };
            foreach (int sd in sides)
            {
                var Rt = Vector3.Cross(Vector3.up, T[i]).normalized * sd;   // hacia afuera de la pista en ese lado
                float off = W[i] * 0.5f + 1.2f + 1.1f;                      // detrás del muro de energía
                var b = P[i] + Rt * off;
                float gy = b.y;
                if (Physics.Raycast(b + Vector3.up * 20f, Vector3.down, out var hit, 40f)) gy = Mathf.Max(hit.point.y, P[i].y);
                b.y = gy;
                if (NearPit(b)) { skipped++; continue; }
                if (Physics.CheckCapsule(b + Vector3.up * 1.2f, b + Vector3.up * 8.5f, 0.35f)) { skipped++; continue; }
                const float H = 9f; var top = b + Vector3.up * H;
                FlatPrism(mPole, b, top, 0.16f, 0.11f, 8);                                       // poste
                FlatPrism(mPole, b - Vector3.up * 0.05f, b + Vector3.up * 0.35f, 0.32f, 0.28f, 8); // base
                var stripe = (poles % 2 == 0) ? mPink : mCyan;
                Box(stripe, b + Vector3.up * (H * 0.5f + 0.3f) - Rt * 0.13f, T[i], Vector3.up, -Rt, new Vector3(0.03f, H * 0.42f, 0.015f)); // franja neón mirando a la pista
                // brazo inclinado sobre la pista + barra de luz
                var armEnd = top - Rt * 3.2f + Vector3.up * 0.35f;
                FlatPrism(mArm, top, armEnd, 0.09f, 0.07f, 6);
                var barC = armEnd - Rt * 0.1f + Vector3.down * 0.18f;
                Box(mArm, barC + Vector3.up * 0.06f, T[i], Vector3.up, Rt, new Vector3(1.3f, 0.06f, 0.18f));      // carcasa
                Box(mBar, barC - Vector3.up * 0.015f, T[i], Vector3.up, Rt, new Vector3(1.2f, 0.012f, 0.13f));     // LED blanco frío
                Box(stripe, barC + Vector3.up * 0.13f, T[i], Vector3.up, Rt, new Vector3(1.3f, 0.01f, 0.19f));     // filo neón arriba
                var lg = new GameObject("Foco_" + poles); lg.transform.SetParent(lights.transform);
                lg.transform.position = barC + Vector3.down * 0.1f;
                lg.transform.rotation = Quaternion.LookRotation((P[i] - Rt * 0.5f) - lg.transform.position, T[i]);
                var l = lg.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 100f; l.innerSpotAngle = 40f; l.range = 22f;
                l.intensity = 30f; l.color = new Color(0.82f, 0.9f, 1f); l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.Soft;
                // collider del poste
                var col = new GameObject("PoleCol"); col.transform.SetParent(lights.transform); col.transform.position = b + Vector3.up * H * 0.5f;
                var cc = col.AddComponent<CapsuleCollider>(); cc.radius = 0.18f; cc.height = H; col.isStatic = true;
                poles++;
            }
        }
        // tachas LED chiquitas en ambos bordes (pedido 2026-11-09: "luces led pequeñas alrededor", en vez de la barrera de energía)
        var mStudP = new MB(); var mStudC = new MB(); int studs = 0; float accS = 0;
        for (int i = 0; i < N; i++)
        {
            accS += (P[(i + 1) % N] - P[i]).magnitude;
            if (accS < 2.5f) continue; accS = 0;
            foreach (int sd in new[] { 1, -1 })
            {
                var Rt = Vector3.Cross(Vector3.up, T[i]).normalized * sd;
                var c = P[i] + Rt * (W[i] * 0.5f + 0.25f) + Vector3.up * 0.04f;
                Box(sd > 0 ? mStudC : mStudP, c, T[i], Vector3.up, Rt, new Vector3(0.22f, 0.05f, 0.1f));
                studs++;
            }
        }
        var led = new GameObject("LED_Borde"); led.transform.SetParent(root.transform);
        EmitOne(led.transform, "TL_Studs_Pink", mStudP, pink);
        EmitOne(led.transform, "TL_Studs_Cyan", mStudC, cyan);
        foreach (var r in led.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var geo = new GameObject("Postes"); geo.transform.SetParent(root.transform);
        EmitOne(geo.transform, "TL_Poles", mPole, chrome);
        EmitOne(geo.transform, "TL_Arms", mArm, black);
        EmitOne(geo.transform, "TL_Neon_Pink", mPink, pink);
        EmitOne(geo.transform, "TL_Neon_Cyan", mCyan, cyan);
        EmitOne(geo.transform, "TL_FloodBars", mBar, white);

        var scene = root.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        return $"[TrackLights] {poles} faroles LED (spots horneados) · {skipped} lugares salteados por choque · {studs} tachas LED";
    }
}
