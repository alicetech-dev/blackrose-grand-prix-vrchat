// Hueco de la escalera flotante del hall (pedido 2026-11-09: "las escaleras al segundo piso no están accesibles porque el
// techo del primer piso cubre todo"). Menú: Bimbo Mansion > Rebuild Hall Stairwell. Idempotente: regenera "Stairwell_v1".
//  · Slab_N (x −6..6, z 40..48, y 3,2) queda DESACTIVADA y se reemplaza por 3 piezas que dejan libre el hueco
//    x 3,1..5,9 / z 40..43,1 sobre los escalones (Step_0..15 suben de z 38 a 43,25).
//  · Baranda de vidrio con pasamanos de neón en los dos bordes del hueco y rampa invisible para VR sobre los escalones.
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    [MenuItem("Bimbo Mansion/Rebuild Hall Stairwell")]
    public static void MenuStairwell() { Debug.Log(BuildStairwell()); }

    public static string BuildStairwell()
    {
        var old = GameObject.Find("Stairwell_v1"); if (old != null) Object.DestroyImmediate(old);
        var slab = GameObject.Find("Slab_N");
        if (slab == null)
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) if (t.name == "Slab_N" && t.gameObject.scene.IsValid()) slab = t.gameObject;
        if (slab == null) return "[Stairwell] no encontré Slab_N";
        var mat = slab.GetComponent<MeshRenderer>().sharedMaterial;
        var flags = GameObjectUtility.GetStaticEditorFlags(slab);
        slab.SetActive(false);

        var root = new GameObject("Stairwell_v1");
        const float y = 3.2f, th = 0.1f, x0 = -6f, x1 = 6f, z0 = 40f, z1 = 48f, hx0 = 3.1f, hx1 = 5.9f, hz1 = 43.1f;
        void Piece(string n, float ax, float bx, float az, float bz)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(root.transform);
            g.transform.position = new Vector3((ax + bx) * 0.5f, y, (az + bz) * 0.5f); g.transform.localScale = new Vector3(bx - ax, th, bz - az);
            g.GetComponent<MeshRenderer>().sharedMaterial = mat; GameObjectUtility.SetStaticEditorFlags(g, flags);
        }
        Piece("Slab_N_Oeste", x0, hx0, z0, z1);
        Piece("Slab_N_Este", hx1, x1, z0, z1);
        Piece("Slab_N_Norte", hx0, hx1, hz1, z1);

        var glass = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Glass.mat");
        var pink = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Neon_Pink.mat");
        void Rail(string n, Vector3 a, Vector3 b)
        {
            var c = (a + b) * 0.5f; float len = (b - a).magnitude; var rot = Quaternion.LookRotation(b - a);
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n + "_Vidrio"; g.transform.SetParent(root.transform);
            g.transform.SetPositionAndRotation(c + Vector3.up * 0.55f, rot); g.transform.localScale = new Vector3(0.03f, 1.0f, len);
            if (glass != null) g.GetComponent<MeshRenderer>().sharedMaterial = glass;
            var h = GameObject.CreatePrimitive(PrimitiveType.Cube); h.name = n + "_Pasamanos"; h.transform.SetParent(root.transform);
            h.transform.SetPositionAndRotation(c + Vector3.up * 1.07f, rot); h.transform.localScale = new Vector3(0.06f, 0.04f, len);
            h.GetComponent<MeshRenderer>().sharedMaterial = pink; Object.DestroyImmediate(h.GetComponent<Collider>());
        }
        // bordes del hueco, sobre la losa (el lado sur da al atrio de doble altura, que ya tiene su propio borde)
        Rail("Baranda_O", new Vector3(hx0, y + th * 0.5f, z0), new Vector3(hx0, y + th * 0.5f, hz1));
        Rail("Baranda_E", new Vector3(hx1, y + th * 0.5f, z0), new Vector3(hx1, y + th * 0.5f, hz1));

        // 2026-11-09 (prueba en VR: "al subir la escalera algo choca o no se mueve el avatar"): la pared sur de la suite
        // (SuiteS este, x 2..10, z 40, y 3,2..6,2) cruzaba el hueco y la cabeza chocaba a mitad de subida.
        // Se DESACTIVA y se reemplaza por dos tramos que dejan libre el paso x 3,1..5,9 con un dintel alto.
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (t.name != "SuiteS" || !t.gameObject.scene.IsValid() || t.parent == null || t.parent.name != "06_PrimerPiso") continue;
            if (Mathf.Abs(t.position.x - 6f) > 0.01f) continue;   // solo el tramo este
            var wm = t.GetComponent<MeshRenderer>().sharedMaterial; var wf = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
            t.gameObject.SetActive(false);
            void W(string n, float ax, float bx, float ay, float by)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(root.transform);
                g.transform.position = new Vector3((ax + bx) * 0.5f, (ay + by) * 0.5f, 40f); g.transform.localScale = new Vector3(bx - ax, by - ay, 0.18f);
                g.GetComponent<MeshRenderer>().sharedMaterial = wm; GameObjectUtility.SetStaticEditorFlags(g, wf);
            }
            W("SuiteS_Este_A", 2f, hx0, 3.2f, 6.2f);
            W("SuiteS_Este_B", hx1, 10f, 3.2f, 6.2f);
            W("SuiteS_Este_Dintel", hx0, hx1, 5.7f, 6.2f);
        }
        // los escalones quedan solo visuales: la rampa es la única superficie (los cantos trababan la cápsula del avatar)
        var steps = GameObject.Find("FloatingStairs");
        if (steps != null) foreach (var c in steps.GetComponentsInChildren<Collider>(true)) c.enabled = false;

        // rampa invisible sobre los escalones (subir en VR sin trabarse)
        var ramp = new GameObject("Escalera_Rampa"); ramp.transform.SetParent(root.transform);
        var a0 = new Vector3(4.5f, 0.11f, 37.5f); var a1 = new Vector3(4.5f, 3.27f, 43.12f);   // termina al ras del borde de Slab_N_Norte (z 43,1): sin labio
        ramp.transform.SetPositionAndRotation((a0 + a1) * 0.5f, Quaternion.LookRotation(a1 - a0));
        var bc = ramp.AddComponent<BoxCollider>(); bc.size = new Vector3(2.4f, 0.04f, (a1 - a0).magnitude);

        var scene = root.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        return "[Stairwell] Slab_N desactivada y reemplazada por 3 piezas con hueco · baranda de vidrio y neón · rampa VR";
    }
}
