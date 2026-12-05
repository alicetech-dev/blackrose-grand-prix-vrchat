using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.Core;
using VRC.SDK3.Editor;
using VRC.SDKBase.Editor;
using VRC.SDKBase.Editor.Api;

/// <summary>
/// Upload Private de prueba.
/// Menú: Bimbo Mansion / Upload Private Test
/// Batch: -executeMethod BimboMansionUploadPrivate.Run
/// Requiere sesión en VRChat SDK → Show Control Panel.
/// </summary>
public static class BimboMansionUploadPrivate
{
    const string ScenePath = "Assets/BimboMansion/Scenes/BimboMansion.unity";
    const string ThumbPath = "MansionBimbo_local/capturas/14_aerea_blackrose.png";
    const string FallbackThumb = "MansionBimbo_local/referencias/grok_01_aerea_piscina.jpg";
    const string LogPath = "MansionBimbo_local/upload_private_log.txt";
    const string ResultPath = "MansionBimbo_local/upload_private_result.txt";

    static int _exitCode = -1;

    [MenuItem("Bimbo Mansion/Upload Private Test")]
    public static void Run()
    {
        File.WriteAllText(LogPath, "");
        _exitCode = -1;
        EditorApplication.update += TickPump;
        _ = RunAsync();

        // En batchmode, bloquear hasta terminar (async void no espera con -quit)
        if (Application.isBatchMode)
        {
            float t0 = Time.realtimeSinceStartup;
            while (_exitCode < 0 && Time.realtimeSinceStartup - t0 < 600f)
            {
                // Unity necesita ticks; en batch el update sigue corriendo entre yields
                Thread.Sleep(50);
            }
            EditorApplication.update -= TickPump;
            EditorApplication.Exit(_exitCode < 0 ? 99 : _exitCode);
        }
    }

    static void TickPump() { /* mantiene el loop de editor vivo para continuations */ }

    static async Task RunAsync()
    {
        try
        {
            Log("=== BimboMansion Upload Private Test ===");
            Log($"Unity {Application.unityVersion} platform={Application.platform}");

            bool loaded = ApiCredentials.Load();
            Log($"ApiCredentials.Load() = {loaded}");

            float t0 = Time.realtimeSinceStartup;
            while (!APIUser.IsLoggedIn && Time.realtimeSinceStartup - t0 < 20f)
                await Task.Delay(250);

            if (!APIUser.IsLoggedIn)
            {
                const string err =
                    "ERROR EXACTO: No hay sesión VRChat SDK guardada (ApiCredentials.Load=false, APIUser.IsLoggedIn=false). " +
                    "Abrí el proyecto en Unity → VRChat SDK → Show Control Panel → iniciá sesión → Bimbo Mansion / Upload Private Test.";
                Log(err);
                File.WriteAllText(ResultPath, "FAIL\n" + err + "\n");
                Finish(2);
                return;
            }

            Log($"Logged in as: {APIUser.CurrentUser.displayName} ({APIUser.CurrentUser.id})");
            Log($"canPublishWorlds={APIUser.CurrentUser.canPublishWorlds}");
            if (!APIUser.CurrentUser.canPublishWorlds)
            {
                const string err = "ERROR EXACTO: canPublishWorlds=false en la cuenta actual.";
                Log(err);
                File.WriteAllText(ResultPath, "FAIL\n" + err + "\n");
                Finish(3);
                return;
            }

            if (EditorSceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath);

            string thumb = File.Exists(ThumbPath) ? ThumbPath : FallbackThumb;
            if (!File.Exists(thumb))
            {
                string err = $"ERROR EXACTO: falta thumbnail en {thumb}";
                Log(err);
                File.WriteAllText(ResultPath, "FAIL\n" + err + "\n");
                Finish(4);
                return;
            }
            Log($"Thumbnail: {thumb}");

            var world = new VRCWorld
            {
                Name = "Bimbo Mansion (graybox test)",
                Description = "Private pipeline test — Blackrose Dream House graybox. Not final.",
                Tags = new System.Collections.Generic.List<string> { "bimbo", "graybox", "test" },
                ReleaseStatus = "private",
                Capacity = 8,
                RecommendedCapacity = 4,
            };

            EditorApplication.ExecuteMenuItem("VRChat SDK/Show Control Panel");
            await Task.Delay(3000);

            if (!VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi>(out var builder))
            {
                const string err =
                    "ERROR EXACTO: VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi> devolvió false. " +
                    "Abrí VRChat SDK Control Panel (pestaña Builder) con la escena BimboMansion cargada.";
                Log(err);
                File.WriteAllText(ResultPath, "FAIL\n" + err + "\n");
                Finish(5);
                return;
            }

            Log("BuildAndUpload starting…");
            await builder.BuildAndUpload(world, thumbnailPath: thumb, cancellationToken: default);
            Log("SUCCESS: BuildAndUpload OK");
            Log($"World Name={world.Name} Id={world.ID} ReleaseStatus={world.ReleaseStatus}");
            File.WriteAllText(ResultPath,
                $"OK\nId={world.ID}\nName={world.Name}\nStatus={world.ReleaseStatus}\n");
            Finish(0);
        }
        catch (Exception e)
        {
            Log("EXCEPTION: " + e.GetType().FullName);
            Log(e.Message);
            Log(e.ToString());
            File.WriteAllText(ResultPath, "FAIL\n" + e.GetType().FullName + "\n" + e.Message + "\n");
            Finish(1);
        }
    }

    static void Finish(int code)
    {
        _exitCode = code;
        EditorApplication.update -= TickPump;
    }

    static void Log(string msg)
    {
        Debug.Log("[BimboUpload] " + msg);
        File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss}] {msg}\n");
    }
}
