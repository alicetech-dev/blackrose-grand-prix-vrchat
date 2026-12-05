// BIMBOLAND 2049 — post-procesado (PPv2): bloom fuerte para el neón, tonemapping ACES, viñeta violeta.
// Menú: Bimbo Mansion > Rebuild PostFX (2049). Idempotente. VRChat copia el PostProcessLayer de la ReferenceCamera
// del VRCSceneDescriptor (Main Camera). El volumen vive en la capa de usuario "PostProcessing".
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

public static class BuildPostFX
{
    const string ProfilePath = "Assets/BimboMansion/Lighting/PostFX_2049.asset";
    public const string LayerName = "PostProcessing";

    [MenuItem("Bimbo Mansion/Rebuild PostFX (2049)")]
    public static void Menu() { Debug.Log(Build()); }

    public static int EnsureLayer()
    {
        int l = LayerMask.NameToLayer(LayerName); if (l >= 0) return l;
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("layers");
        for (int i = 22; i < 32; i++)
        {
            var p = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(p.stringValue)) { p.stringValue = LayerName; tm.ApplyModifiedProperties(); return i; }
        }
        throw new System.Exception("No hay capas de usuario libres (22..31)");
    }

    public static void AttachLayer(Camera cam, int layer)
    {
        var pl = cam.GetComponent<PostProcessLayer>(); if (pl == null) pl = cam.gameObject.AddComponent<PostProcessLayer>();
        var guids = AssetDatabase.FindAssets("t:PostProcessResources");
        if (guids.Length > 0) pl.Init(AssetDatabase.LoadAssetAtPath<PostProcessResources>(AssetDatabase.GUIDToAssetPath(guids[0])));
        pl.volumeLayer = 1 << layer; pl.volumeTrigger = cam.transform;
        pl.antialiasingMode = PostProcessLayer.Antialiasing.None;   // VRChat usa MSAA
    }

    public static string Build()
    {
        int layer = EnsureLayer();
        var prof = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(ProfilePath);
        if (prof == null) { prof = ScriptableObject.CreateInstance<PostProcessProfile>(); AssetDatabase.CreateAsset(prof, ProfilePath); }
        T Get<T>() where T : PostProcessEffectSettings
        {
            var s = prof.GetSetting<T>();
            if (s == null) { s = prof.AddSettings<T>(); s.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(s, prof); }
            s.enabled.Override(true); return s;
        }
        var bloom = Get<Bloom>();
        bloom.intensity.Override(1.2f); bloom.threshold.Override(1.4f); bloom.softKnee.Override(0.5f);   // 2026-11-09: con 5 se veía "muy destellante" en pantalla
        bloom.diffusion.Override(5.5f); bloom.color.Override(new Color(1f, 0.85f, 1f)); bloom.fastMode.Override(true);
        var cg = Get<ColorGrading>();
        cg.gradingMode.Override(GradingMode.HighDefinitionRange); cg.tonemapper.Override(Tonemapper.ACES);
        cg.postExposure.Override(0.15f); cg.saturation.Override(12f); cg.contrast.Override(8f);
        cg.colorFilter.Override(new Color(1f, 0.93f, 1f));
        var vig = Get<Vignette>();
        vig.intensity.Override(0.28f); vig.smoothness.Override(0.45f); vig.color.Override(new Color(0.12f, 0.02f, 0.16f));
        EditorUtility.SetDirty(prof);

        var go = GameObject.Find("PostFX_2049") ?? new GameObject("PostFX_2049");
        go.layer = layer;
        var vol = go.GetComponent<PostProcessVolume>(); if (vol == null) vol = go.AddComponent<PostProcessVolume>();
        vol.isGlobal = true; vol.priority = 0; vol.weight = 1; vol.sharedProfile = prof;

        var desc = Object.FindObjectOfType<VRC.SDK3.Components.VRCSceneDescriptor>();
        var cam = desc != null && desc.ReferenceCamera != null ? desc.ReferenceCamera.GetComponent<Camera>() : Camera.main;
        AttachLayer(cam, layer);

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(go.scene);
        AssetDatabase.SaveAssets();
        return $"[PostFX] capa {LayerName}={layer} · bloom 1,2 / umbral 1,4 · ACES +0,15 EV · viñeta · cámara de referencia: {cam.name}";
    }
}
