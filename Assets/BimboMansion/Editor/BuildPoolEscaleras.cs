// BIMBOLAND 2049 — (pedido 2026-11-12: "agregar una escalera a la piscina, así no se puede salir") La piscina cabeza de
// Barbie tiene 1,45 m de hondo y en VRChat no se salta eso. 3 escaleras de mármol negro con filo de neón y pasamanos de
// cromo, con rampa invisible (sale caminando, también en VR). Cada una busca su pared con un rayo desde adentro del agua.
// Menú: Bimbo Mansion > Rebuild Escaleras Piscina. Idempotente: raíz Pool_Escaleras_v1. Correr después de Rebuild Pool + Beach.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class BuildPoolEscaleras
{
    const float FloorY = -1.4f, TopY = 0.05f;
    const int Steps = 5; const float Run = 0.42f, Width = 1.6f;
    const string MatDir = "Assets/BimboMansion/Materials/Theme2049/";

    [MenuItem("Bimbo Mansion/Rebuild Escaleras Piscina")]
    public static void Menu()
    {
        Debug.Log(Build());
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static GameObject Box(Transform parent, string name, Vector3 lp, Vector3 size, Material m, bool collider = false, Vector3? euler = null)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = lp; g.transform.localScale = size; if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
    }

    public static string Build()
    {
        var old = GameObject.Find("Pool_Escaleras_v1"); if (old != null) Object.DestroyImmediate(old);
        var walls = GameObject.Find("PoolBeach_v1/Piscina_Barbie/Pool_Paredes");
        if (walls == null) return "[EscalerasPiscina] falta Pool_Paredes (correr Rebuild Pool + Beach)";
        var wallCol = walls.GetComponent<Collider>();
        var root = new GameObject("Pool_Escaleras_v1").transform;
        var marble = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "Suite_Piso.mat");
        var pink = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "Fin_Pink.mat");
        var cyan = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "Fin_Cyan.mat");
        var chrome = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "Hack_Cromo.mat");
        Physics.SyncTransforms();

        // (punto dentro del agua, dirección hacia la pared)
        var cands = new[] { (new Vector3(4f, -0.7f, 8f), Vector3.right), (new Vector3(0f, -0.7f, -8f), Vector3.left), (new Vector3(4f, -0.7f, -8f), Vector3.right) };
        var log = new System.Text.StringBuilder("[EscalerasPiscina] "); int made = 0;
        foreach (var (start, dir) in cands)
        {
            if (!wallCol.Raycast(new Ray(start, dir), out var hit, 30f)) { log.Append($"sin pared desde {start} · "); continue; }
            Vector3 n = hit.normal; n.y = 0; n.Normalize();                                   // apunta hacia el agua
            if (Vector3.Dot(n, dir) > 0f) n = -n;
            var e = new GameObject("Escalera_" + made).transform; e.SetParent(root, false);
            e.position = new Vector3(hit.point.x, 0f, hit.point.z) + n * 0.02f; e.rotation = Quaternion.LookRotation(n);   // +z = hacia adentro
            float rise = (TopY - FloorY) / Steps;
            for (int i = 0; i < Steps - 1; i++)
            {
                float top = TopY - rise * (i + 1), zc = Run * (i + 0.5f);
                Box(e, "Escalon_" + i, new Vector3(0, (top + FloorY) * 0.5f, zc), new Vector3(Width, top - FloorY, Run), marble, true);
                Box(e, "Escalon_Neon_" + i, new Vector3(0, top + 0.005f, Run * (i + 1) - 0.03f), new Vector3(Width, 0.012f, 0.04f), i % 2 == 0 ? pink : cyan);
            }
            // rampa invisible del fondo al borde
            float L = Run * (Steps - 1) + 0.3f, H = TopY - FloorY; float len = Mathf.Sqrt(L * L + H * H), ang = Mathf.Atan2(H, L) * Mathf.Rad2Deg;
            var ramp = Box(e, "Rampa_Invisible", new Vector3(0, (TopY + FloorY) * 0.5f - 0.04f, L * 0.5f - 0.15f), new Vector3(Width, 0.08f, len), marble, true, new Vector3(ang, 0, 0));
            Object.DestroyImmediate(ramp.GetComponent<MeshRenderer>());
            // pasamanos de cromo a los dos lados (arco: sale del borde y baja hacia el agua)
            foreach (float x in new[] { -Width * 0.5f - 0.05f, Width * 0.5f + 0.05f })
            {
                Box(e, "Pasamanos_Poste", new Vector3(x, 0.45f, -0.25f), new Vector3(0.05f, 0.9f, 0.05f), chrome);
                Box(e, "Pasamanos", new Vector3(x, 0.92f - 0.55f, 0.55f), new Vector3(0.05f, 0.05f, 1.75f), chrome, false, new Vector3(38f, 0, 0));
                Box(e, "Pasamanos_Poste_Agua", new Vector3(x, -0.25f, 1.25f), new Vector3(0.05f, 0.7f, 0.05f), chrome);
                Box(e, "Pasamanos_Neon", new Vector3(x, 0.95f, -0.25f), new Vector3(0.08f, 0.04f, 0.08f), pink);
            }
            made++;
            log.Append($"escalera {made} en ({hit.point.x:F1}, {hit.point.z:F1}) · ");
        }
        return log.ToString();
    }
}
