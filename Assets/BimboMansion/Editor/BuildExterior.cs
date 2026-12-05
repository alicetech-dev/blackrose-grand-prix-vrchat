// Etapa 2 — Exterior: cielo de atardecer, sol, niebla y mar con olas.
// Menú: Bimbo Mansion > Rebuild Exterior. Idempotente: regenera solo "Exterior_v2" y Assets/BimboMansion/Exterior.
// Lo reemplazado (Ocean graybox, Mar_Oeste/Sur, Floor de la escena de ejemplo) se DESACTIVA, no se borra.
// Correr DESPUÉS de "Rebuild Track v2" (ese script vuelve a crear Mar_Oeste/Mar_Sur).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class BuildExterior
{
    public const string RootName = "Exterior_v2";
    public const string OutDir = "Assets/BimboMansion/Exterior";
    const string SkyTex = "Assets/BimboMansion/Textures/Sky/belfast_sunset_puresky_4k.exr";
    const string OceanNormal = "Assets/BimboMansion/Textures/Water/ocean_normal.png";
    const string WaterNoise = "Assets/BimboMansion/Textures/Water/water_noise.png";
    public const float SeaTop = -7.9f;

    // Rotación del skybox y dirección del sol (ver SunYawDeg: se midió renderizando el cielo).
    public static float SkyRotation = 0f;      // grados que se pasan a _Rotation del Skybox/Cubemap
    public static float SunYawDeg = 55f;       // rumbo del sol medido con SkyRotation = 0 (0 = +Z, 90 = +X)
    const float TargetSunYaw = 215f;           // sol sobre el mar, hacia el SO (mar al sur, recta al oeste)
    const float SunElevation = 11f;            // en el HDRI está a 2°: subimos la luz para que la pista se lea

    [MenuItem("Bimbo Mansion/Rebuild Exterior")]
    public static void Menu() { Debug.Log(Build()); }

    public static string Build()
    {
        var log = new System.Text.StringBuilder();
        EnsureDir(OutDir);
        var old = GameObject.Find(RootName);
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject(RootName);

        BuildSky(log);
        BuildOcean(root, log);
        HideReplaced(log);
        BuildExtras(root, log);   // terreno, vegetación, cascada... (otros archivos parciales)

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(root.scene);
        AssetDatabase.SaveAssets();
        return "[Exterior] " + log;
    }

    static partial void BuildExtrasImpl(GameObject root, System.Text.StringBuilder log);
    static void BuildExtras(GameObject root, System.Text.StringBuilder log) { BuildExtrasImpl(root, log); }

    // ---------------- cielo, sol, niebla ----------------
    static void BuildSky(System.Text.StringBuilder log)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(SkyTex);
        if (imp.textureShape != TextureImporterShape.TextureCube)
        {
            imp.textureShape = TextureImporterShape.TextureCube;
            imp.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            imp.maxTextureSize = 4096;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }
        var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(SkyTex);
        var mat = LoadOrCreate(OutDir + "/Sky_BelfastSunset.mat", "Skybox/Cubemap");
        mat.SetTexture("_Tex", cube);
        mat.SetFloat("_Exposure", 0.3f);   // 2049: crepúsculo más oscuro para que mande el neón (con ACES del post)   // sin tonemapping: más alto quema el horizonte
        mat.SetColor("_Tint", new Color(0.56f, 0.5f, 0.52f)); // 0.5 = neutro; un toque rosado
        float rot = Mathf.Repeat(TargetSunYaw - SunYawDeg, 360f);
        SkyRotation = rot;
        mat.SetFloat("_Rotation", Mathf.Repeat(-rot, 360f)); // _Rotation gira el cielo en sentido horario visto desde arriba
        RenderSettings.skybox = Theme2049.Sky(TargetSunYaw, 7f);   // 2049: noche synthwave (el HDRI de atardecer queda para el panel de cielo del refugio)
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1.0f;
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 1f;

        // niebla de horizonte, lila cálido
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.10f, 0.04f, 0.16f);
        RenderSettings.fogStartDistance = 140f;
        RenderSettings.fogEndDistance = 1100f;

        // sol
        var sunGo = GameObject.Find("Directional Light");
        var sun = sunGo != null ? sunGo.GetComponent<Light>() : null;
        if (sun != null)
        {
            Vector3 toSun = Quaternion.Euler(-SunElevation, TargetSunYaw, 0) * Vector3.forward;
            sunGo.transform.rotation = Quaternion.LookRotation(-toSun);
            sun.color = new Color(0.55f, 0.45f, 1f);   // luz de luna violeta
            sun.intensity = 0.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            RenderSettings.sun = sun;
        }
        DynamicGI.UpdateEnvironment();
        log.Append($"cielo rot {rot:0}°, sol rumbo {TargetSunYaw}° elev {SunElevation}° · ");
    }

    // ---------------- mar ----------------
    static void BuildOcean(GameObject root, System.Text.StringBuilder log)
    {
        var nimp = (TextureImporter)AssetImporter.GetAtPath(OceanNormal);
        if (nimp != null && nimp.textureType != TextureImporterType.NormalMap)
        {
            nimp.textureType = TextureImporterType.NormalMap; nimp.wrapMode = TextureWrapMode.Repeat; nimp.SaveAndReimport();
        }
        var mat = LoadOrCreate(OutDir + "/Ocean.mat", "BimboMansion/Ocean");
        mat.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(OceanNormal));
        mat.SetFloat("_NormalScale", 0.3f); mat.SetFloat("_Tiling1", 45f); mat.SetFloat("_Tiling2", 13f);
        mat.SetFloat("_SunStrength", 2.5f); mat.SetFloat("_ReflStrength", 0.8f); mat.SetFloat("_Gloss", 1500f);

        // malla de 3 km con vértices más densos cerca de la costa (espaciado cuadrático)
        const int N = 300; const float R = 1500f;
        Vector3 center = new Vector3(-70f, SeaTop, -60f);
        var v = new Vector3[(N + 1) * (N + 1)];
        for (int j = 0; j <= N; j++)
            for (int i = 0; i <= N; i++)
            {
                float tx = i / (float)N * 2 - 1, tz = j / (float)N * 2 - 1;
                v[j * (N + 1) + i] = new Vector3(R * tx * Mathf.Abs(tx), 0, R * tz * Mathf.Abs(tz));
            }
        var tri = new int[N * N * 6]; int k = 0;
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                int a = j * (N + 1) + i, b = a + 1, c = a + N + 1, d = c + 1;
                tri[k++] = a; tri[k++] = c; tri[k++] = b; tri[k++] = b; tri[k++] = c; tri[k++] = d;
            }
        var mesh = new Mesh { name = "Ocean_v2", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.vertices = v; mesh.triangles = tri;
        var nrm = new Vector3[v.Length]; for (int q = 0; q < nrm.Length; q++) nrm[q] = Vector3.up; mesh.normals = nrm;
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(2 * R, 4, 2 * R));
        mesh = SaveMesh(mesh, OutDir + "/Ocean_v2.asset");

        var go = new GameObject("Ocean_v2");
        go.transform.SetParent(root.transform);
        go.transform.position = center;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        log.Append($"mar {v.Length} vértices · ");
    }

    static void HideReplaced(System.Text.StringBuilder log)
    {
        var names = new[] { "BimboMansion_Graybox/01_TerrainSea/Ocean", "Track_BimboGrandPrix_v2/Costa/Mar_Oeste", "Track_BimboGrandPrix_v2/Costa/Mar_Sur" };
        int n = 0;
        foreach (var p in names) { var g = GameObject.Find(p); if (g != null) { g.SetActive(false); n++; } }
        foreach (var r in Object.FindObjectsOfType<GameObject>())
            if (r.transform.parent == null && r.name == "Floor") { r.SetActive(false); n++; }
        // carteles del graybox (TextMesh de una sola cara, se leían en espejo desde atrás): se ocultan
        int labels = 0;
        foreach (var tm in Object.FindObjectsOfType<TextMesh>())
            if (tm.gameObject.name.StartsWith("Label_")) { tm.gameObject.SetActive(false); labels++; }
        log.Append($"{n} objetos graybox y {labels} carteles desactivados · ");
    }

    // ---------------- utilidades ----------------
    public static void EnsureDir(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureDir(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    public static Material LoadOrCreate(string path, string shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find(shader);
        if (sh == null) throw new System.Exception("Falta el shader " + shader);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        else if (m.shader != sh) m.shader = sh;
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Mesh SaveMesh(Mesh mesh, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); return existing; }
        AssetDatabase.CreateAsset(mesh, path); return mesh;
    }
}
