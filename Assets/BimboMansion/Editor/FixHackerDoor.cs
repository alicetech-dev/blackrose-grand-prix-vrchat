// Arreglo (2026-11-12): el "Ring" de la Gooncave es un cilindro macizo (r 8,25 en 0,34) que se traga la puerta
// oeste de la pieza hacker (x=6, z 38..40). Se desactiva y se reemplaza por un muro anular hueco con un hueco
// de ~60 grados mirando a la puerta. Las pantallas que caen en el hueco se corren fuera del paso. Idempotente.
using UnityEditor;
using UnityEngine;

public static class FixHackerDoor
{
    [MenuItem("Bimbo Mansion/Fix Hacker Door (Gooncave hueca)")]
    public static void Menu() { Debug.Log(Run()); }

    public static string Run()
    {
        var gb = GameObject.Find("BimboMansion_Graybox"); if (gb == null) return "[FixHackerDoor] sin graybox";
        var goon = gb.transform.Find("07_Subnivel/Gooncave"); if (goon == null) return "[FixHackerDoor] sin Gooncave";
        var ring = goon.Find("Ring"); Material mat = null;
        if (ring != null) { mat = ring.GetComponent<Renderer>().sharedMaterial; Undo.RecordObject(ring.gameObject, "Fix Hacker Door"); ring.gameObject.SetActive(false); }
        var old = goon.Find("Ring_v2"); if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        Vector3 c = new Vector3(0f, 0f, 34f);
        var floor = goon.Find("Floor"); float y0 = floor != null ? floor.position.y : -4.15f;
        const float R = 8.1f, H = 3.4f; int n = 36;
        float doorAng = Mathf.Atan2(39f - 34f, 6f - 0f) * Mathf.Rad2Deg;   // ~39,8 grados
        float gap = 34f;                                                   // semiapertura (grados): ~68 grados libres
        var g = new GameObject("Ring_v2"); Undo.RegisterCreatedObjectUndo(g, "Fix Hacker Door"); g.transform.SetParent(goon, false);
        int built = 0;
        for (int i = 0; i < n; i++)
        {
            float a = (i + 0.5f) / n * 360f;
            if (Mathf.Abs(Mathf.DeltaAngle(a, doorAng)) < gap) continue;
            float r = a * Mathf.Deg2Rad; float seg = 2f * Mathf.PI * R / n + 0.05f;
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.name = "Seg_" + i; b.transform.SetParent(g.transform, false);
            b.transform.position = new Vector3(c.x + Mathf.Cos(r) * R, y0 + H * 0.5f, c.z + Mathf.Sin(r) * R);
            b.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(r), 0, Mathf.Sin(r)));
            b.transform.localScale = new Vector3(seg, H, 0.2f);
            if (mat != null) b.GetComponent<Renderer>().sharedMaterial = mat;
            built++;
        }
        int hid = 0;
        for (int i = 0; i < 16; i++)
        {
            var s = goon.Find("RingScreen_" + i); if (s == null) continue;
            float a = i / 16f * 360f;
            if (Mathf.Abs(Mathf.DeltaAngle(a, doorAng)) < gap + 8f) { Undo.RecordObject(s.gameObject, "Fix Hacker Door"); s.gameObject.SetActive(false); hid++; }
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gb.scene);
        return $"[FixHackerDoor] Ring macizo desactivado; Ring_v2 con {built} segmentos, hueco hacia {doorAng:F0}° (puerta x=6,z=38..40); {hid} pantallas del hueco apagadas.";
    }
}
