using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Hito 1: prepara la escena de mundo VRChat y la deja lista para abrir / Build.
/// Menú: Bimbo Mansion / Bootstrap Scene
/// Batch: -executeMethod BimboMansionBootstrap.Run
/// </summary>
public static class BimboMansionBootstrap
{
    public const string ScenePath = "Assets/BimboMansion/Scenes/BimboMansion.unity";

    [MenuItem("Bimbo Mansion/Bootstrap Scene")]
    public static void Run()
    {
        EnsureFolders();

        if (!File.Exists(ScenePath))
        {
            Debug.LogError($"[BimboMansion] Falta la escena: {ScenePath}");
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Asegura un suelo de referencia si la escena default no lo tiene visible
        if (GameObject.Find("Floor") == null)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(4f, 1f, 4f);
        }

        if (GameObject.Find("Spawn") == null)
        {
            var spawn = new GameObject("Spawn");
            spawn.transform.position = new Vector3(0f, 0.1f, 0f);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };
        EditorBuildSettings.scenes = scenes;

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[BimboMansion] Bootstrap OK. Escena en build settings: {ScenePath}");
#if UNITY_EDITOR
        if (Application.isBatchMode)
            EditorApplication.Exit(0);
#endif
    }

    static void EnsureFolders()
    {
        string[] dirs =
        {
            "Assets/BimboMansion/Architecture",
            "Assets/BimboMansion/Materials",
            "Assets/BimboMansion/Shaders",
            "Assets/BimboMansion/Textures",
            "Assets/BimboMansion/Props",
            "Assets/BimboMansion/Prefabs",
            "Assets/BimboMansion/Scenes",
            "Assets/BimboMansion/Scripts",
            "Assets/BimboMansion/Audio",
            "Assets/BimboMansion/NPC",
            "Assets/BimboMansion/Media",
            "Assets/BimboMansion/Editor",
            "Assets/BimboMansion/Games",
            "Assets/BimboMansion/Track",
        };
        foreach (var d in dirs)
        {
            if (!AssetDatabase.IsValidFolder(d))
            {
                var parent = Path.GetDirectoryName(d).Replace('\\', '/');
                var name = Path.GetFileName(d);
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
