// Capturas de la Etapa 2. Uso: ExteriorCapture.Shoot("prefijo", (nombre, pos, mira), ...)
using System.IO;
using UnityEngine;

public static class ExteriorCapture
{
    const string OutDir = "MansionBimbo_local/capturas";

    public static string Shoot(string prefix, params (string name, Vector3 pos, Vector3 look)[] shots)
    {
        Directory.CreateDirectory(OutDir);
        var go = new GameObject("_CaptureCam");
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox; cam.fieldOfView = 70f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 3000f;
        cam.allowHDR = true; cam.allowMSAA = true;
        int ppl = LayerMask.NameToLayer(BuildPostFX.LayerName); if (ppl >= 0) BuildPostFX.AttachLayer(cam, ppl);   // capturas con bloom, como en VRChat
        const int w = 1600, h = 900;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        var outs = new System.Text.StringBuilder();
        foreach (var s in shots)
        {
            go.transform.position = s.pos; go.transform.LookAt(s.look);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            var p = Path.Combine(OutDir, prefix + s.name + ".png");
            File.WriteAllBytes(p, tex.EncodeToPNG()); outs.Append(p).Append('\n');
        }
        cam.targetTexture = null; RenderTexture.active = null;
        Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go);
        return outs.ToString();
    }
}
