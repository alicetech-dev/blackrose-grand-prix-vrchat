// Compila el mundo en local con el SDK de VRChat (SIN subir). Menú: Bimbo Mansion / Build Local (sin subir).
// Log: ~/MansionBimbo/build_local_log.txt (incluye ruta y tamaño del bundle, o el error exacto).
using System;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Editor;
using VRC.SDKBase.Editor;

public static class BimboMansionBuildLocal
{
    const string LogPath = "MansionBimbo_local/build_local_log.txt";

    [MenuItem("Bimbo Mansion/Build Local (sin subir)")]
    public static void Run()
    {
        File.WriteAllText(LogPath, $"[{DateTime.Now:HH:mm:ss}] inicio\n");
        EditorApplication.delayCall += () => { _ = RunAsync(); };
    }

    static void Log(string s) { File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss}] {s}\n"); Debug.Log("[BuildLocal] " + s); }

    static async Task RunAsync()
    {
        try
        {
            EditorApplication.ExecuteMenuItem("VRChat SDK/Show Control Panel");
            for (int i = 0; i < 40 && !VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi>(out _); i++) await Task.Delay(250);
            if (!VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi>(out var builder))
            { Log("ERROR: no se obtuvo el builder de mundos (abrí VRChat SDK > Show Control Panel, pestaña Builder)."); return; }
            Log("Build() empezando…");
            var t0 = DateTime.Now;
            string path = await builder.Build();
            var fi = new FileInfo(path);
            Log($"OK en {(DateTime.Now - t0).TotalSeconds:0}s · bundle: {path} · {fi.Length / 1048576.0:0.0} MB");
        }
        catch (Exception e) { Log("ERROR: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
    }
}
