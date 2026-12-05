using System;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.Core;
using VRC.SDK3.Editor;
using VRC.SDKBase.Editor;
using VRC.SDKBase.Editor.Api;

/// <summary>
/// Sube una ACTUALIZACIÓN del mundo ya existente (blueprintId de la escena) sin tocar nombre,
/// descripción, tags ni visibilidad: usa los datos remotos del mundo tal cual.
/// Menú: Bimbo Mansion / Subir actualización (mundo existente)
/// También arranca solo si aparece el archivo ~/MansionBimbo/subir_ahora (se borra al leerlo).
/// Requiere sesión iniciada en VRChat SDK → Show Control Panel.
/// </summary>
[InitializeOnLoad]
public static class BimboMansionUploadUpdate
{
    const string ScenePath = "Assets/BimboMansion/Scenes/BimboMansion.unity";
    const string TriggerPath = "MansionBimbo_local/subir_ahora";
    const string LogPath = "MansionBimbo_local/upload_update_log.txt";
    const string ResultPath = "MansionBimbo_local/upload_update_result.txt";

    static bool _running;
    static double _nextPoll;

    static BimboMansionUploadUpdate()
    {
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (_running || EditorApplication.timeSinceStartup < _nextPoll) return;
        _nextPoll = EditorApplication.timeSinceStartup + 2;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        try
        {
            if (!File.Exists(TriggerPath)) return;
            File.Delete(TriggerPath);
        }
        catch { return; }
        Run();
    }

    [MenuItem("Bimbo Mansion/Subir actualización (mundo existente)")]
    public static void Run()
    {
        if (_running) return;
        _running = true;
        File.WriteAllText(LogPath, "");
        if (File.Exists(ResultPath)) File.Delete(ResultPath);
        _ = RunAsync();
    }

    static async Task RunAsync()
    {
        try
        {
            Log("=== Subir actualización del circuito ===");
            if (!APIUser.IsLoggedIn) ApiCredentials.Load();
            float t0 = Time.realtimeSinceStartup;
            while (!APIUser.IsLoggedIn && Time.realtimeSinceStartup - t0 < 20f) await Task.Delay(250);
            if (!APIUser.IsLoggedIn)
            {
                Fail("No hay sesión de VRChat SDK. Iniciá sesión en VRChat SDK → Show Control Panel y reintentá.");
                return;
            }
            Log($"Sesión: {APIUser.CurrentUser.displayName}, canPublishWorlds={APIUser.CurrentUser.canPublishWorlds}");
            if (!APIUser.CurrentUser.canPublishWorlds) { Fail("canPublishWorlds=false"); return; }

            if (EditorSceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath);

            var pm = UnityEngine.Object.FindObjectOfType<PipelineManager>();
            if (pm == null || string.IsNullOrEmpty(pm.blueprintId)) { Fail("La escena no tiene PipelineManager con blueprintId."); return; }
            Log("blueprintId: " + pm.blueprintId);

            var world = await VRCApi.GetWorld(pm.blueprintId, true);
            Log($"Mundo remoto: '{world.Name}' estado={world.ReleaseStatus} cap={world.Capacity}");

            EditorApplication.ExecuteMenuItem("VRChat SDK/Show Control Panel");
            await Task.Delay(3000);
            if (!VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi>(out var builder))
            {
                Fail("No se pudo obtener el builder de mundos (abrí la pestaña Builder del Control Panel).");
                return;
            }

            Log("Build + Upload (PC)… esto tarda.");
            await builder.BuildAndUpload(world);
            Log("OK: actualización subida.");
            File.WriteAllText(ResultPath, $"OK\nId={world.ID}\nName={world.Name}\nStatus={world.ReleaseStatus}\n");
        }
        catch (Exception e)
        {
            Log("EXCEPCIÓN: " + e.GetType().FullName + "\n" + e);
            File.WriteAllText(ResultPath, "FAIL\n" + e.GetType().FullName + "\n" + e.Message + "\n");
        }
        finally { _running = false; }
    }

    static void Fail(string msg)
    {
        Log("ERROR: " + msg);
        File.WriteAllText(ResultPath, "FAIL\n" + msg + "\n");
        _running = false;
    }

    static void Log(string msg)
    {
        Debug.Log("[BimboUpdate] " + msg);
        File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss}] {msg}\n");
    }
}
