// BIMBOLAND 2049 — cinemática de presentación del circuito: pantalla gigante junto a la recta de largada + botón que enciende
// una cámara de TV con 9 tomas (ver BMCinematic). Raíz idempotente: Cinematic_v1.
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static class BuildCinematic
{
    const string MatDir = "Assets/BimboMansion/Materials/Theme2049";
    const string RtPath = "Assets/BimboMansion/Media/CineRT.renderTexture";

    [MenuItem("Bimbo Mansion/Rebuild Cinematic (presentación del circuito)")]
    public static void Menu() { Debug.Log(Build()); }

    static Material Ship(string name, Color col, Color emit)
    {
        string p = MatDir + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("BimboMansion/SkyShip")); AssetDatabase.CreateAsset(m, p); }
        m.shader = Shader.Find("BimboMansion/SkyShip"); m.SetColor("_Color", col); m.SetColor("_Emission", emit); EditorUtility.SetDirty(m); return m;
    }

    static GameObject P(PrimitiveType t, Transform parent, string name, Vector3 lp, Vector3 scale, Material m, bool collider = false)
    {
        var g = GameObject.CreatePrimitive(t); g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = lp; g.transform.localScale = scale;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g;
    }

    static TextMeshPro Txt(Transform parent, string text, Vector3 lp, Vector2 box, float size)
    {
        var g = new GameObject("Texto"); g.transform.SetParent(parent, false); g.transform.localPosition = lp;
        var t = g.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = Color.white; t.enableWordWrapping = false;
        t.rectTransform.sizeDelta = box; t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return t;
    }

    public static string Build()
    {
        BuildFacades.EnsureProgram("BMCinematic");
        var old = GameObject.Find("Cinematic_v1"); if (old != null) Object.DestroyImmediate(old);
        var race = Object.FindObjectOfType<BMRace>(); var track = Object.FindObjectOfType<BMTrack>();
        if (race == null || track == null || track.pts == null || track.pts.Length == 0) return "[Cinematic] falta BMRace / BMTrack (corré Rebuild Cars + Pits)";

        var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(RtPath);
        if (rt == null) { rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { name = "CineRT" }; AssetDatabase.CreateAsset(rt, RtPath); }
        var screenMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Cine_Screen.mat");
        if (screenMat == null) { screenMat = new Material(Shader.Find("Unlit/Texture")); AssetDatabase.CreateAsset(screenMat, MatDir + "/Cine_Screen.mat"); }
        screenMat.shader = Shader.Find("Unlit/Texture"); screenMat.mainTexture = rt; EditorUtility.SetDirty(screenMat);

        var dark = Ship("Cine_Dark", new Color(0.05f, 0.045f, 0.09f), Color.black);
        var pink = Ship("Cine_Pink", Color.black, new Color(3.0f, 0.35f, 1.7f));
        var cyan = Ship("Cine_Cyan", Color.black, new Color(0.3f, 2.3f, 3.0f));
        var cover = Ship("Cine_Cover", new Color(0.04f, 0.03f, 0.08f), new Color(0.06f, 0.02f, 0.1f));

        // sitio: junto a la recta de largada, del lado derecho de la pista (a ~ 24 m del eje), mirando hacia ella
        Vector3 p0 = track.pts[0]; Vector3 d = track.dirs[0]; d.y = 0f; d.Normalize();
        Vector3 right = new Vector3(d.z, 0f, -d.x);
        Vector3 basePos = p0 + right * (track.widths[0] * 0.5f + 26f) + d * 18f;
        if (Physics.Raycast(basePos + Vector3.up * 40f, Vector3.down, out var hit, 90f, ~0, QueryTriggerInteraction.Ignore)) basePos = hit.point;
        Quaternion face = Quaternion.LookRotation(right, Vector3.up);   // +Z hacia afuera de la pista; el Quad se ve desde -Z, o sea desde la pista

        var root = new GameObject("Cinematic_v1"); root.transform.position = basePos; root.transform.rotation = face;
        const float W = 24f, H = 13.5f, Y = 11f;
        var frame = P(PrimitiveType.Cube, root.transform, "Marco", new Vector3(0, Y, 0.2f), new Vector3(W + 1.2f, H + 1.2f, 0.4f), dark);
        P(PrimitiveType.Cube, root.transform, "NeonSup", new Vector3(0, Y + H * 0.5f + 0.7f, 0.05f), new Vector3(W + 1.4f, 0.18f, 0.2f), pink);
        P(PrimitiveType.Cube, root.transform, "NeonInf", new Vector3(0, Y - H * 0.5f - 0.7f, 0.05f), new Vector3(W + 1.4f, 0.18f, 0.2f), cyan);
        P(PrimitiveType.Cube, root.transform, "PataL", new Vector3(-W * 0.35f, Y * 0.5f - 0.5f, 0.3f), new Vector3(0.8f, Y - 1f, 0.8f), dark);
        P(PrimitiveType.Cube, root.transform, "PataR", new Vector3(W * 0.35f, Y * 0.5f - 0.5f, 0.3f), new Vector3(0.8f, Y - 1f, 0.8f), dark);

        var scr = P(PrimitiveType.Quad, root.transform, "Pantalla", new Vector3(0, Y, 0f), new Vector3(W, H, 1f), screenMat);
        var cv = new GameObject("TapaGrp"); cv.transform.SetParent(root.transform, false);
        P(PrimitiveType.Quad, cv.transform, "Tapa", new Vector3(0, Y, -0.02f), new Vector3(W, H, 1f), cover);
        var tapaTxt = Txt(cv.transform, "<color=#FF4FB8>BIMBOLAND 2049</color>\n<size=60%>BLACKROSE CIRCUIT</size>\n<size=40%><color=#3FF3FF>▶ TOCÁ EL BOTÓN PARA VER LA PRESENTACIÓN</color></size>", new Vector3(0, Y, -0.06f), new Vector2(22f, 11f), 7f);
        var cap = Txt(root.transform, "", new Vector3(0, Y - H * 0.5f + 1.3f, -0.05f), new Vector2(22f, 3f), 3.2f);
        cap.alignment = TextAlignmentOptions.Bottom; cap.rectTransform.sizeDelta = new Vector2(22f, 3f);

        // botón: pedestal frente a la pantalla, del lado de la pista
        var btn = P(PrimitiveType.Cylinder, root.transform, "BotonPresentacion", new Vector3(0, 0.55f, -7f), new Vector3(1.0f, 0.55f, 1.0f), dark, true);
        P(PrimitiveType.Cylinder, btn.transform, "Tapa", new Vector3(0, 1.02f, 0), new Vector3(0.82f, 0.04f, 0.82f), pink);
        var lab = Txt(root.transform, "<color=#3FF3FF>▶ PRESENTACIÓN</color>\n<size=70%>del circuito</size>", new Vector3(0, 1.9f, -7f), new Vector2(3.6f, 1.2f), 2.2f);
        lab.rectTransform.sizeDelta = new Vector2(3.6f, 1.2f);

        // cámara (oculta bajo la raíz; el script la mueve en mundo)
        var camGo = new GameObject("CineCam"); camGo.transform.SetParent(root.transform, false);
        var cam = camGo.AddComponent<Camera>(); cam.targetTexture = rt; cam.enabled = false; cam.nearClipPlane = 0.15f; cam.farClipPlane = 900f; cam.fieldOfView = 60f;
        cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = false; cam.allowMSAA = false;
        cam.cullingMask = ~0 & ~(1 << LayerMask.NameToLayer("UI")) & ~(1 << LayerMask.NameToLayer("PlayerLocal")) & ~(1 << LayerMask.NameToLayer("MirrorReflection"));

        // foco del cierre: la mansión
        var mansion = GameObject.Find("BimboMansion_Graybox"); var mf = new GameObject("MansionFocus"); mf.transform.SetParent(root.transform, false);
        mf.transform.position = mansion != null ? mansion.transform.position + Vector3.up * 14f : new Vector3(0, 14f, 0);

        var cine = UdonSharpUndo.AddComponent<BMCinematic>(btn);
        cine.cam = cam; cine.track = track; cine.race = race; cine.caption = cap; cine.idleCover = cv; cine.mansionFocus = mf.transform; cine.podium = Object.FindObjectOfType<BMPodium>();
        UdonSharpEditorUtility.CopyProxyToUdon(cine);
        ((VRC.Udon.UdonBehaviour)UdonSharpEditorUtility.GetBackingUdonBehaviour(cine)).interactText = "Ver la presentación del circuito";

        EditorUtility.SetDirty(root);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        return "[Cinematic] pantalla en " + basePos + " (mirando hacia la pista); 9 tomas de " + cine.shotSec + " s";
    }
}
