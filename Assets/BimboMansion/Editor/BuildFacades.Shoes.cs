// Etapa 3D — Zapatos de plataforma (malla PAHeelsMilltinaF de MissDD, SOLO el tacón: sin funda ni SPS).
// Menú: Bimbo Mansion > Rebuild Shoes. Idempotente: regenera "Shoes_v1" y Materials/Heels.
//  · Zapatera curva en la mitad norte del vestidor circular: 4 estantes con LED rosa, ~70 pares en 10 colores
//    (malla de 2k tris, Props/Heels_PA/PAHeels_Display_LOD2.fbx, hecha con Blender desde el original).
//  · 2 pares gigantes (malla completa, 2,3 m) en pedestales a los lados de la entrada.
// Racks graybox de la mitad norte del vestidor: DESACTIVADOS (no borrados).
// LICENCIA: es un asset de avatar de Booth/Gumroad; verificar que permita usarlo como objeto de mundo antes de subir en Public.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    const string HeelDir = "Assets/BimboMansion/Props/Heels_PA";
    const string HeelMatDir = "Assets/BimboMansion/Materials/Heels";

    [MenuItem("Bimbo Mansion/Rebuild Shoes")]
    public static void MenuShoes() { Debug.Log(BuildShoes()); }

    static List<Material> HeelMaterials()
    {
        BuildExterior.EnsureDir(HeelMatDir);
        var ni = (TextureImporter)AssetImporter.GetAtPath(HeelDir + "/HeelF_Normal_Smooth.png");
        if (ni != null && ni.textureType != TextureImporterType.NormalMap) { ni.textureType = TextureImporterType.NormalMap; ni.SaveAndReimport(); }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(HeelDir + "/HeelFMilltina_Maintex.png");
        var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(HeelDir + "/HeelF_Normal_Smooth.png");
        var list = new List<Material>();
        foreach (var (n, hex, clear) in new[] {
            ("Clear", "#F4F0FF", true), ("HotPink", "#FF2EA6", false), ("BabyPink", "#FF9AD5", false), ("White", "#F7F5FA", false),
            ("Black", "#141218", false), ("Red", "#E0102A", false), ("Lavender", "#B27CFF", false), ("Cyan", "#3FF3FF", false),
            ("Blue", "#2B4BFF", false), ("Nude", "#E8C4A8", false) })
        {
            var m = BuildExterior.LoadOrCreate(HeelMatDir + "/M_Heel_" + n + ".mat", "Standard");
            ColorUtility.TryParseHtmlString(hex, out var c);
            m.mainTexture = tex; m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 0.6f);
            m.SetFloat("_Glossiness", 0.95f); m.SetFloat("_Metallic", 0.05f); m.enableInstancing = true;
            if (clear)
            {
                c.a = 0.35f; m.SetFloat("_Mode", 3);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0); m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); m.renderQueue = 3000;
            }
            m.color = c * new Color(1.25f, 1.25f, 1.25f, 1f);   // la textura es gris medio: compensar
            list.Add(m);
        }
        return list;
    }

    static GameObject PlaceHeel(GameObject prefab, Transform parent, Vector3 floorPos, Vector3 forward, float scale, Material body, Material metal, bool isStatic)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.localScale = Vector3.one * scale;
        go.transform.rotation = Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Euler(-90, 0, 0); // el FBX trae −90° en X
        go.transform.position = floorPos;
        // apoyar la suela en el piso
        var r = go.GetComponentInChildren<MeshRenderer>();
        float dy = floorPos.y - r.bounds.min.y; go.transform.position += Vector3.up * dy;
        foreach (var mr in go.GetComponentsInChildren<MeshRenderer>())
        {
            mr.sharedMaterials = new[] { body, metal };
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveGI = ReceiveGI.LightProbes;
        }
        if (isStatic) foreach (var t in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        return go;
    }

    public static string BuildShoes()
    {
        Physics.SyncTransforms();
        var old = GameObject.Find("Shoes_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Shoes_v1");
        var mats = HeelMaterials();
        var chrome = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Chrome.mat");
        var black = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_BlackLacquer.mat");
        var pink = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Neon_Pink.mat");
        var lo = AssetDatabase.LoadAssetAtPath<GameObject>(HeelDir + "/PAHeels_Display_LOD2.fbx");
        var hi = AssetDatabase.LoadAssetAtPath<GameObject>(HeelDir + "/PAHeels_Display_Hi.fbx");

        // --- zapatera del vestidor: centro (16, 44), piso 3.30, mitad norte (0°..180°)
        var vc = new Vector3(16f, 0f, 44f); float fy = 3.30f; const float a0 = 0f, a1 = Mathf.PI;
        int rackOff = 0;
        var vest = GameObject.Find("VestidorCircular");
        if (vest != null)
            foreach (Transform t in vest.transform)
                if (t.name.StartsWith("Rack_") && t.position.z > vc.z - 0.1f && t.gameObject.activeSelf) { t.gameObject.SetActive(false); rackOff++; }
        var P = new Parts();
        Lathe(P.pearl, vc, Rect(3.38f, 3.45f, fy, fy + 2.7f), 72, null, false, a0, a1);                  // fondo laca negra
        float[] levels = { 0.12f, 0.62f, 1.12f, 1.62f, 2.12f };
        foreach (var h in levels)
        {
            Lathe(P.pearl, vc, Rect(2.98f, 3.40f, fy + h - 0.03f, fy + h), 72, null, false, a0, a1);      // estante
            Lathe(P.neon, vc, Rect(2.965f, 2.985f, fy + h - 0.025f, fy + h - 0.005f), 72, null, false, a0, a1); // LED frontal
        }
        for (int k = 0; k <= 6; k++)
        {
            float a = a0 + (a1 - a0) * k / 6f; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Box(P.chrome, vc + dir * 3.2f + Vector3.up * (fy + 1.35f), Vector3.Cross(Vector3.up, dir), Vector3.up, dir, new Vector3(0.015f, 1.35f, 0.2f));
        }
        Lathe(P.col, vc, Rect(2.98f, 3.45f, fy, fy + 2.7f), 36, null, false, a0, a1);
        var shelf = new GameObject("Zapatera"); shelf.transform.SetParent(root.transform);
        Emit(shelf, "Zapatera", P, black, null, chrome, pink);

        int pairs = 0; var pr = new GameObject("Pares"); pr.transform.SetParent(shelf.transform);
        for (int L = 0; L < 4; L++)
        {
            const float rr = 3.18f; int n = 17;
            for (int i = 0; i < n; i++)
            {
                float a = a0 + (a1 - a0) * (i + 0.5f) / n; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var fwd = Quaternion.Euler(0, 75f, 0) * -dir;        // casi de perfil: se ve plataforma y taco
                int ci = (i + L * 3) % mats.Count;                    // degradé de colores que se corre por estante
                PlaceHeel(lo, pr.transform, vc + dir * rr + Vector3.up * (fy + levels[L]), fwd, 1f, mats[ci], chrome, true);
                pairs++;
            }
        }

        // --- 2 pares gigantes a los lados de la entrada (afuera, bajo el balcón ondulado)
        var giants = new GameObject("Gigantes_Entrada"); giants.transform.SetParent(root.transform);
        var PG = new Parts();
        foreach (var (x, ci) in new[] { (-4.6f, 0), (4.6f, 1) })
        {
            var basePos = new Vector3(x, 2f, 25.6f);
            float gy = Physics.Raycast(basePos, Vector3.down, out var hit, 4f) ? hit.point.y : 0.05f;
            var c = new Vector3(x, 0, 25.6f);
            Lathe(PG.chrome, c, Slab(0f, 1.25f, gy, gy + 0.35f), 64);
            Lathe(PG.neon, c, Rect(1.26f, 1.30f, gy + 0.12f, gy + 0.2f), 64);
            Lathe(PG.col, c, Rect(0f, 1.3f, gy, gy + 0.35f), 32);
            var fwd = new Vector3(-Mathf.Sign(x), 0, -0.35f).normalized;   // de perfil, la punta hacia la puerta
            PlaceHeel(hi, giants.transform, c + Vector3.up * (gy + 0.35f), fwd, 9f, mats[ci], chrome, true);
            var sl = new GameObject("Spot_" + (x < 0 ? "W" : "E")); sl.transform.SetParent(giants.transform);
            sl.transform.position = c + Vector3.up * (gy + 0.4f) + fwd * 1.2f; sl.transform.LookAt(c + Vector3.up * (gy + 1.6f));
            var l = sl.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 70; l.range = 5; l.intensity = 4;
            l.color = x < 0 ? new Color(0.25f, 0.95f, 1f) : new Color(1f, 0.18f, 0.65f); l.lightmapBakeType = LightmapBakeType.Mixed; l.shadows = LightShadows.None;
        }
        Emit(giants, "Pedestales", PG, null, null, chrome, pink);

        var scene = root.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"[Shoes] zapatera con {pairs} pares en {mats.Count} colores ({rackOff} percheros graybox apagados) · 2 pares gigantes en la entrada";
    }
}
