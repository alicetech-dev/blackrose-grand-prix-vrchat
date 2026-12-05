// Etapa 3B — Rosa negra monumental del hall (firma Blackrose): 26 pétalos en espiral áurea (137,5°),
// laca negra con brillo vino y filo de neón rosa, sobre el tallo existente. Base con anillo LED y foco hacia arriba.
// Menú: Bimbo Mansion > Rebuild Black Rose. Idempotente: regenera "BlackRose_v1". Bloom y Petal_* graybox: DESACTIVADOS.
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    [MenuItem("Bimbo Mansion/Rebuild Black Rose")]
    public static void MenuRose() { Debug.Log(BuildRose()); }

    static void Petal(MB body, MB edge, Vector3 c, float theta, float wDeg, float r0, float L, float tilt, float droop)
    {
        const int NU = 10, NV = 10;
        var P = new Vector3[NU + 1, NV + 1];
        for (int i = 0; i <= NU; i++)
            for (int j = 0; j <= NV; j++)
            {
                float u = i / (float)NU, v = j / (float)NV * 2 - 1;
                float w = (0.25f + 0.75f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, 0.15f + u * 0.95f))) * wDeg * 0.5f * Mathf.Deg2Rad;
                float ang = theta + v * w;
                float R = r0 + L * u * Mathf.Sin(tilt) + 0.18f * L * u * u * Mathf.Abs(v) + droop * u * u;   // bordes que se abren
                float y = L * u * Mathf.Cos(tilt) - droop * 0.8f * u * u;
                P[i, j] = c + new Vector3(Mathf.Cos(ang) * R, y, Mathf.Sin(ang) * R);
            }
        foreach (int side in new[] { 1, -1 })
        {
            int b0 = body.v.Count;
            for (int i = 0; i <= NU; i++)
                for (int j = 0; j <= NV; j++)
                {
                    var du = P[Mathf.Min(i + 1, NU), j] - P[Mathf.Max(i - 1, 0), j];
                    var dv = P[i, Mathf.Min(j + 1, NV)] - P[i, Mathf.Max(j - 1, 0)];
                    var n = Vector3.Cross(dv, du).normalized * side;
                    body.Add(P[i, j], n, new Vector2(i / (float)NU, j / (float)NV));
                }
            for (int i = 0; i < NU; i++)
                for (int j = 0; j < NV; j++)
                {
                    int a = b0 + i * (NV + 1) + j, b = a + NV + 1, cc = a + 1, d = b + 1;
                    var o = (body.n[a] + body.n[d]).normalized; body.Tri(a, b, cc, o); body.Tri(cc, b, d, o);
                }
        }
        // filo de neón en el borde superior del pétalo
        for (int j = 0; j < NV; j++)
        {
            var p0 = P[NU, j]; var p1 = P[NU, j + 1]; var al = p1 - p0; var up = Vector3.up;
            Box(edge, (p0 + p1) * 0.5f, al, up, Vector3.Cross(al, up), new Vector3(al.magnitude * 0.5f + 0.004f, 0.012f, 0.012f));
        }
    }

    public static string BuildRose()
    {
        var mon = GameObject.Find("BlackRoseMonument");
        var old = GameObject.Find("BlackRose_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("BlackRose_v1");
        int off = 0;
        foreach (Transform t in mon.transform) if ((t.name == "Bloom" || t.name.StartsWith("Petal_")) && t.gameObject.activeSelf) { t.gameObject.SetActive(false); off++; }
        var stem = mon.transform.Find("Stem"); var sb = stem.GetComponent<Renderer>().bounds;
        var c = new Vector3(sb.center.x, sb.max.y - 0.15f, sb.center.z);

        var petal = BuildExterior.LoadOrCreate(MatDir + "/M_RosePetal.mat", "Standard");
        ColorUtility.TryParseHtmlString("#14040B", out var pc); petal.color = pc;
        petal.SetFloat("_Glossiness", 0.9f); petal.SetFloat("_Metallic", 0.25f);
        petal.EnableKeyword("_EMISSION"); petal.SetColor("_EmissionColor", new Color(0.12f, 0.0f, 0.05f));
        var chrome = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Chrome.mat");
        var pink = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Neon_Pink.mat");

        var P = new Parts();
        const int N = 26; const float S = 0.85f;
        for (int k = 0; k < N; k++)
        {
            float t = k / (float)(N - 1);
            float theta = k * 137.5f * Mathf.Deg2Rad;
            float tilt = Mathf.Lerp(6f, 78f, Mathf.Pow(t, 1.25f)) * Mathf.Deg2Rad;
            Petal(P.pearl, P.neon, c + Vector3.up * (0.35f * (1 - t) * S), theta, Mathf.Lerp(80f, 120f, t),
                  (0.04f + 0.45f * t) * S, (0.45f + 0.85f * t) * S, tilt, 0.25f * t * t * S);
        }
        // sépalos cromados bajo la flor
        for (int k = 0; k < 5; k++)
            Petal(P.chrome, P.neon, c + Vector3.down * 0.05f, k * 72f * Mathf.Deg2Rad + 0.3f, 40f, 0.1f, 0.75f * S, 100f * Mathf.Deg2Rad, 0.1f);
        // base: disco cromado con anillo LED
        var bc = new Vector3(sb.center.x, 0, sb.center.z); float fy = sb.min.y + 0.1f;
        Lathe(P.chrome, bc, Slab(0f, 1.1f, fy - 0.1f, fy + 0.12f), 64);
        Lathe(P.neon, bc, Rect(1.1f, 1.14f, fy - 0.02f, fy + 0.06f), 64);
        var go = new GameObject("Rosa"); go.transform.SetParent(root.transform);
        Emit(go, "BlackRose", P, petal, null, chrome, pink);
        foreach (var mr in go.GetComponentsInChildren<MeshRenderer>()) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;

        foreach (var (name, col, dy) in new[] { ("Foco_Rosa", new Color(1f, 0.18f, 0.65f), 0.3f), ("Foco_Cian", new Color(0.25f, 0.95f, 1f), 0.5f) })
        {
            var l = new GameObject(name).AddComponent<Light>(); l.transform.SetParent(root.transform);
            l.transform.position = bc + new Vector3(name.EndsWith("Cian") ? 1.6f : -1.6f, fy + dy, -1.2f); l.transform.LookAt(c + Vector3.up * 0.4f);
            l.type = LightType.Spot; l.spotAngle = 55; l.range = 7; l.intensity = 5; l.color = col; l.lightmapBakeType = LightmapBakeType.Mixed; l.shadows = LightShadows.None;
        }
        var scene = root.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"[Rose] rosa negra de {N} pétalos en espiral + sépalos cromados + base LED + 2 focos ({off} piezas graybox apagadas)";
    }
}
