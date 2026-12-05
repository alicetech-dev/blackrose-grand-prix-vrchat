using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Capturas del graybox Blackrose. Menú: Bimbo Mansion / Capture Graybox Views
/// Batch (requiere GPU): -executeMethod BimboMansionCapture.CaptureAll
/// </summary>
public static class BimboMansionCapture
{
    static readonly string OutDir = "MansionBimbo_local/capturas";

    [MenuItem("Bimbo Mansion/Capture Graybox Views")]
    public static void CaptureAll()
    {
        Directory.CreateDirectory(OutDir);

        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != BimboMansionBootstrap.ScenePath)
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(BimboMansionBootstrap.ScenePath);

        var shots = new (string name, Vector3 pos, Vector3 look)[]
        {
            ("01_fachada_mar_piscina", new Vector3(0f, 6f, -8f), new Vector3(0f, 1f, 12f)),
            ("02_piscina_barbie_cola", new Vector3(12f, 8f, 0f), new Vector3(2f, 0f, 8f)),
            ("03_torres_U", new Vector3(0f, 18f, -5f), new Vector3(0f, 2f, 25f)),
            ("04_hall_rosa_negra", new Vector3(0f, 2.5f, 30f), new Vector3(0f, 3f, 36f)),
            ("05_salon_videowall", new Vector3(-18f, 2f, 32f), new Vector3(-26f, 2f, 38f)),
            ("06_home_cinema", new Vector3(32f, 2f, 38f), new Vector3(43f, 2f, 38f)),
            ("07_sala_juegos", new Vector3(-36f, 2.5f, 32f), new Vector3(-36f, 1.5f, 40f)),
            ("08_suite_vestidor", new Vector3(2f, 5f, 42f), new Vector3(16f, 5f, 44f)),
            ("09_ops_holomapa", new Vector3(-16f, -2f, 36f), new Vector3(-16f, -2.5f, 42f)),
            ("10_hacker", new Vector3(16f, -2f, 36f), new Vector3(16f, -2f, 46f)),
            ("11_gooncave", new Vector3(0f, -1.5f, 28f), new Vector3(0f, -2f, 34f)),
            ("12_domo_mother", new Vector3(8f, 12f, 30f), new Vector3(0f, 10f, 38f)),
            ("13_circuito_acantilado", new Vector3(-60f, 8f, 10f), new Vector3(-90f, 1f, 5f)),
            ("14_aerea_blackrose", new Vector3(50f, 45f, -25f), new Vector3(0f, 2f, 30f)),
        };

        var camGo = new GameObject("_CaptureCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 600f;

        const int w = 1920, h = 1080;
        var rt = new RenderTexture(w, h, 24);
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);

        foreach (var s in shots)
        {
            cam.transform.position = s.pos;
            cam.transform.LookAt(s.look);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, s.name + ".png"), tex.EncodeToPNG());
            Debug.Log($"[BimboMansion] Captura: {s.name}");
        }

        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(camGo);
        Debug.Log($"[BimboMansion] {shots.Length} capturas → {OutDir}");
#if UNITY_EDITOR
        if (Application.isBatchMode)
            EditorApplication.Exit(0);
#endif
    }
}
