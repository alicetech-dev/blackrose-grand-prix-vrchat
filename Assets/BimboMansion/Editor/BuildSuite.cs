// BIMBOLAND 2049 — (pedido 2026-11-12) SUITE PRIVADA de pruebas de avatar: habitación flotante sobre la mansión (siempre accesible,
// no depende de puertas ni de vidrios), con espejos en 3 paredes + techo, cama, pufs y tocador. Entrada por un panel en el hall
// que SOLO existe para la lista blanca (BuildHacker.Owners). Raíz idempotente: Suite_v1.
// Incluye también el menú "Aplicar arreglo de cockpit" (pantalla HUD en el volante) para los autos ya construidos en la escena.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static class BuildSuite
{
    const string MatDir = "Assets/BimboMansion/Materials/Theme2049";
    const string MirrorPrefab = "Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCMirror.prefab";
    public static readonly Vector3 RoomPos = new Vector3(300f, 150f, 300f);   // piso de la suite (centro)
    const float W = 12f, D = 9f, H = 3.6f;                                    // x, z, alto

    [MenuItem("Bimbo Mansion/Rebuild Suite Privada (espejos + cama)")]
    public static void Menu() { Debug.Log(Build()); }

    static Material M(string name, Color c, float metal, float smooth, Color? emit = null)
    {
        string p = MatDir + "/Suite_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, p); }
        m.color = c; m.SetFloat("_Metallic", metal); m.SetFloat("_Glossiness", smooth);
        if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
        EditorUtility.SetDirty(m); return m;
    }

    static GameObject P(PrimitiveType t, Transform parent, string name, Vector3 lp, Vector3 scale, Material m, Vector3? euler = null, bool collider = false)
    {
        var g = GameObject.CreatePrimitive(t); g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = lp; g.transform.localScale = scale; if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    static TextMeshPro Txt(Transform parent, string text, Vector3 lp, Vector2 box, float size, Vector3? euler = null)
    {
        var g = new GameObject("Texto"); g.transform.SetParent(parent, false); g.transform.localPosition = lp; if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        var t = g.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = Color.white; t.enableWordWrapping = false;
        t.rectTransform.sizeDelta = box; return t;
    }

    static GameObject Mirror(Transform parent, GameObject prefab, string name, Vector3 lp, Vector3 normalLocal, float w, float h, List<GameObject> outList)
    {
        var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab); PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        m.name = name; m.transform.SetParent(parent, false); m.transform.localPosition = lp;
        m.transform.localRotation = Quaternion.LookRotation(-normalLocal, Mathf.Abs(normalLocal.y) > 0.9f ? Vector3.forward : Vector3.up);            // el espejo VRChat refleja hacia su -Z
        m.transform.localScale = new Vector3(w, h, 1f);
        var col = m.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col);
        var mr = m.GetComponent<VRC.SDK3.Components.VRCMirrorReflection>(); mr.m_ReflectLayers = ~((1 << 5) | (1 << 12) | (1 << 2));
        m.SetActive(false); outList.Add(m); return m;
    }

    public static string Build()
    {
        var log = new System.Text.StringBuilder("[Suite] ");
        foreach (var n in new[] { "BMPrivate", "BMTeleport", "BMSeat", "BMZoneToggle" }) BuildFacades.EnsureProgram(n);
        var old = GameObject.Find("Suite_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Suite_v1"); root.transform.position = RoomPos;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MirrorPrefab);

        var floorM = M("Piso", new Color(0.03f, 0.02f, 0.05f), 0.7f, 0.92f);
        var wallM = M("Pared", new Color(0.09f, 0.05f, 0.17f), 0.2f, 0.6f);
        var black = M("Negro", new Color(0.02f, 0.02f, 0.03f), 0.6f, 0.85f);
        var pinkLatex = M("LatexRosa", new Color(1f, 0.25f, 0.62f), 0.1f, 0.92f);
        var sheet = M("Sabana", new Color(0.12f, 0.05f, 0.1f), 0.1f, 0.9f);
        var chrome = M("Cromo", new Color(0.85f, 0.85f, 0.9f), 1f, 0.9f);
        var nPink = M("NeonRosa", Color.black, 0f, 0.5f, new Color(3.0f, 0.35f, 1.7f));
        var nCyan = M("NeonCian", Color.black, 0f, 0.5f, new Color(0.3f, 2.3f, 3.0f));
        var warm = M("Panel_Luz", Color.black, 0f, 0.5f, new Color(2.2f, 1.9f, 2.4f));

        // ---- carcasa ----
        float t = 0.2f;
        P(PrimitiveType.Cube, root.transform, "Piso", new Vector3(0, -t / 2, 0), new Vector3(W + 2 * t, t, D + 2 * t), floorM, null, true);
        P(PrimitiveType.Cube, root.transform, "Techo", new Vector3(0, H + t / 2, 0), new Vector3(W + 2 * t, t, D + 2 * t), wallM, null, true);
        P(PrimitiveType.Cube, root.transform, "Pared_N", new Vector3(0, H / 2, D / 2 + t / 2), new Vector3(W + 2 * t, H, t), wallM, null, true);
        P(PrimitiveType.Cube, root.transform, "Pared_S", new Vector3(0, H / 2, -D / 2 - t / 2), new Vector3(W + 2 * t, H, t), wallM, null, true);
        P(PrimitiveType.Cube, root.transform, "Pared_E", new Vector3(W / 2 + t / 2, H / 2, 0), new Vector3(t, H, D), wallM, null, true);
        P(PrimitiveType.Cube, root.transform, "Pared_O", new Vector3(-W / 2 - t / 2, H / 2, 0), new Vector3(t, H, D), wallM, null, true);
        // tiras de neón en el piso y el techo (rosa / cian)
        foreach (float z in new[] { -D / 2 + 0.06f, D / 2 - 0.06f }) { P(PrimitiveType.Cube, root.transform, "Neon_Piso", new Vector3(0, 0.03f, z), new Vector3(W, 0.04f, 0.04f), nPink); P(PrimitiveType.Cube, root.transform, "Neon_Techo", new Vector3(0, H - 0.03f, z), new Vector3(W, 0.04f, 0.04f), nCyan); }
        foreach (float x in new[] { -W / 2 + 0.06f, W / 2 - 0.06f }) { P(PrimitiveType.Cube, root.transform, "Neon_Piso", new Vector3(x, 0.03f, 0), new Vector3(0.04f, 0.04f, D), nCyan); P(PrimitiveType.Cube, root.transform, "Neon_Techo", new Vector3(x, H - 0.03f, 0), new Vector3(0.04f, 0.04f, D), nPink); }
        // paneles de luz blanca en el techo (para ver bien el avatar)
        foreach (float x in new[] { -3f, 3f }) foreach (float z in new[] { -2f, 2f }) P(PrimitiveType.Cube, root.transform, "Panel_Techo", new Vector3(x, H - 0.02f, z), new Vector3(1.6f, 0.03f, 1.0f), warm);
        // luces reales (pocas): dos blancas suaves, una rosa y una cian de ambiente
        void L(Vector3 p, Color c, float inten, float range) { var g = new GameObject("Luz"); g.transform.SetParent(root.transform, false); g.transform.localPosition = p; var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.intensity = inten; l.range = range; l.shadows = LightShadows.None; }
        L(new Vector3(-3, 3.0f, 0), new Color(1f, 0.93f, 1f), 1.4f, 11f); L(new Vector3(3, 3.0f, 0), new Color(1f, 0.93f, 1f), 1.4f, 11f);
        L(new Vector3(0, 0.5f, -3.6f), new Color(1f, 0.3f, 0.7f), 1.2f, 6f); L(new Vector3(0, 0.5f, 3.6f), new Color(0.3f, 0.9f, 1f), 1.0f, 6f);

        // ---- espejos: pared norte (grande, frente a la cama), este, oeste y techo sobre la cama ----
        var mirrors = new List<GameObject>();
        float mt = 0.01f;
        Mirror(root.transform, prefab, "Espejo_N", new Vector3(0, 1.45f, D / 2 - mt), new Vector3(0, 0, -1), 9.6f, 2.8f, mirrors);
        Mirror(root.transform, prefab, "Espejo_E", new Vector3(W / 2 - mt, 1.45f, 0), new Vector3(-1, 0, 0), 6.5f, 2.8f, mirrors);
        Mirror(root.transform, prefab, "Espejo_O", new Vector3(-W / 2 + mt, 1.45f, 0), new Vector3(1, 0, 0), 6.5f, 2.8f, mirrors);
        Mirror(root.transform, prefab, "Espejo_Techo", new Vector3(0, H - mt, -2.4f), new Vector3(0, -1, 0), 3.4f, 3.4f, mirrors);
        // marcos de neón
        void Frame(Vector3 c, Vector3 size, Vector3 euler) { P(PrimitiveType.Cube, root.transform, "Marco", c, size, nPink, euler); }
        Frame(new Vector3(0, 2.88f, D / 2 - 0.03f), new Vector3(9.8f, 0.05f, 0.05f), Vector3.zero); Frame(new Vector3(0, 0.02f, D / 2 - 0.03f), new Vector3(9.8f, 0.05f, 0.05f), Vector3.zero);
        Frame(new Vector3(W / 2 - 0.03f, 2.88f, 0), new Vector3(0.05f, 0.05f, 6.7f), Vector3.zero); Frame(new Vector3(-W / 2 + 0.03f, 2.88f, 0), new Vector3(0.05f, 0.05f, 6.7f), Vector3.zero);

        // ---- cama (cabecera contra la pared sur) ----
        var bed = new GameObject("Cama"); bed.transform.SetParent(root.transform, false); bed.transform.localPosition = new Vector3(0, 0, -D / 2 + 1.5f);
        P(PrimitiveType.Cube, bed.transform, "Base", new Vector3(0, 0.22f, 0), new Vector3(2.6f, 0.44f, 2.8f), black, null, true);
        P(PrimitiveType.Cube, bed.transform, "Neon_Base", new Vector3(0, 0.06f, 0), new Vector3(2.7f, 0.04f, 2.9f), nPink);
        P(PrimitiveType.Cube, bed.transform, "Colchon", new Vector3(0, 0.55f, 0.05f), new Vector3(2.4f, 0.24f, 2.6f), pinkLatex);
        P(PrimitiveType.Cube, bed.transform, "Sabana", new Vector3(0, 0.68f, 0.45f), new Vector3(2.42f, 0.05f, 1.5f), sheet);
        P(PrimitiveType.Cube, bed.transform, "Cabecera", new Vector3(0, 1.05f, -1.45f), new Vector3(2.9f, 1.3f, 0.12f), black, null, true);
        P(PrimitiveType.Cube, bed.transform, "Cabecera_Neon", new Vector3(0, 1.05f, -1.38f), new Vector3(2.5f, 0.9f, 0.02f), nCyan);
        foreach (float x in new[] { -0.6f, 0.6f }) P(PrimitiveType.Cube, bed.transform, "Almohada", new Vector3(x, 0.77f, -1.0f), new Vector3(0.9f, 0.16f, 0.5f), pinkLatex, new Vector3(-8, 0, 0));
        // sentarse / acostarse (estación): toca la cama y el avatar queda sobre ella
        var sg = new GameObject("Cama_Station"); sg.transform.SetParent(bed.transform, false); sg.transform.localPosition = new Vector3(0, 0.75f, -0.2f);
        var bc = sg.AddComponent<BoxCollider>(); bc.size = new Vector3(2.2f, 0.3f, 1.8f); bc.isTrigger = true;
        var ex = new GameObject("Salida"); ex.transform.SetParent(bed.transform, false); ex.transform.localPosition = new Vector3(1.9f, 0.05f, 0.5f);
        var vs = sg.AddComponent<VRC.SDK3.Components.VRCStation>(); vs.stationEnterPlayerLocation = sg.transform; vs.stationExitPlayerLocation = ex.transform; vs.seated = true; vs.PlayerMobility = VRC.SDKBase.VRCStation.Mobility.Immobilize;
        var seat = UdonSharpUndo.AddComponent<BMSeat>(sg); UdonSharpEditorUtility.CopyProxyToUdon(seat);
        ((VRC.Udon.UdonBehaviour)UdonSharpEditorUtility.GetBackingUdonBehaviour(seat)).interactText = "Sentarse en la cama";
        // pufs de látex frente a los espejos y tocador
        foreach (var px in new[] { -3.2f, 3.2f }) P(PrimitiveType.Cylinder, root.transform, "Puf", new Vector3(px, 0.25f, 1.2f), new Vector3(0.9f, 0.25f, 0.9f), pinkLatex, null, true);
        var vanity = new GameObject("Tocador"); vanity.transform.SetParent(root.transform, false); vanity.transform.localPosition = new Vector3(W / 2 - 0.5f, 0, -3.2f);
        P(PrimitiveType.Cube, vanity.transform, "Mesa", new Vector3(0, 0.75f, 0), new Vector3(0.6f, 0.06f, 1.6f), black, null, true);
        foreach (float z in new[] { -0.7f, 0.7f }) P(PrimitiveType.Cube, vanity.transform, "Pata", new Vector3(0, 0.37f, z), new Vector3(0.5f, 0.74f, 0.06f), black);
        P(PrimitiveType.Cube, vanity.transform, "Neon", new Vector3(-0.3f, 0.74f, 0), new Vector3(0.02f, 0.02f, 1.6f), nCyan);
        P(PrimitiveType.Cylinder, vanity.transform, "Taburete", new Vector3(-0.8f, 0.25f, 0), new Vector3(0.45f, 0.25f, 0.45f), pinkLatex, null, true);

        // ---- espejos solo mientras estás adentro ----
        var zt = UdonSharpUndo.AddComponent<BMZoneToggle>(root); zt.targets = mirrors.ToArray(); zt.center = RoomPos + new Vector3(0, H / 2, 0); zt.halfSize = new Vector3(W / 2 + 0.5f, H / 2 + 0.5f, D / 2 + 0.5f); UdonSharpEditorUtility.CopyProxyToUdon(zt);

        // ---- punto de llegada + panel de regreso (adentro) ----
        var arrive = new GameObject("Llegada"); arrive.transform.SetParent(root.transform, false); arrive.transform.localPosition = new Vector3(0, 0.05f, 1.5f); arrive.transform.localEulerAngles = Vector3.zero;   // llega mirando al espejo grande
        var spawn = GameObject.Find("Spawn"); var home = new GameObject("TP_Destino_Casa_Suite"); home.transform.SetParent(root.transform, false);
        home.transform.position = spawn != null ? spawn.transform.position : new Vector3(0, 0.15f, 29f); home.transform.rotation = spawn != null ? spawn.transform.rotation : Quaternion.identity;
        Panel(root.transform, "Panel_Salir", RoomPos + new Vector3(W / 2 - 0.12f, 1.4f, 2.8f), Quaternion.Euler(0, -90, 0), "SALIR DE LA SUITE", home.transform, nCyan, black, false);

        // ---- panel de entrada en el hall (solo para la lista blanca) ----
        var enter = Panel(root.transform, "Panel_Suite", new Vector3(2.6f, 1.3f, 28.9f), Quaternion.Euler(0, 90, 0), "SUITE PRIVADA\n<size=60%>espejos · cama · avatar</size>", arrive.transform, nPink, black, true);
        log.Append($"suite en {RoomPos} · entrada en el hall (2.6,1.3,28.9) solo para {string.Join(", ", BuildHacker.Owners)} · 4 espejos que solo se renderizan adentro");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        return log.ToString();
    }

    static GameObject Panel(Transform root, string name, Vector3 pos, Quaternion rot, string label, Transform target, Material frame, Material bg, bool whitelist)
    {
        var p = new GameObject(name); p.transform.SetParent(root, false); p.transform.SetPositionAndRotation(pos, rot);
        P(PrimitiveType.Cube, p.transform, "Marco", Vector3.zero, new Vector3(1.1f, 0.62f, 0.04f), frame);
        P(PrimitiveType.Cube, p.transform, "Pantalla", new Vector3(0, 0, -0.012f), new Vector3(1.04f, 0.56f, 0.03f), bg);
        var tx = Txt(p.transform, "<color=#FF4FB8>MOTHER AI</color>\n" + label, new Vector3(0, 0, -0.03f), new Vector2(1f, 0.5f), 1.6f); tx.color = new Color(0.25f, 0.95f, 1f);
        var bc = p.AddComponent<BoxCollider>(); bc.size = new Vector3(1.1f, 0.62f, 0.1f);
        var tp = UdonSharpUndo.AddComponent<BMTeleport>(p); tp.target = target; UdonSharpEditorUtility.CopyProxyToUdon(tp);
        if (whitelist)
        {   // el panel solo se enciende para la lista blanca: las demás ni lo ven
            var holder = new GameObject(name + "_Acceso"); holder.transform.SetParent(root, false);
            var pv = UdonSharpUndo.AddComponent<BMPrivate>(holder); pv.allowed = BuildHacker.Owners; pv.barriers = new GameObject[0]; pv.ownerOnly = new[] { p }; UdonSharpEditorUtility.CopyProxyToUdon(pv);
        }
        return p;
    }

    // Batch: Unity -batchmode -executeMethod BuildSuite.BatchAll  (abre la escena, arma suite + arregla cockpit, guarda)
    public static void BatchPrep()
    {
        foreach (var n in new[] { "BMPrivate", "BMTeleport", "BMSeat", "BMZoneToggle" }) BuildFacades.EnsureProgram(n);
        AssetDatabase.SaveAssets(); UdonSharpProgramAsset.CompileAllCsPrograms(true, true); AssetDatabase.SaveAssets(); EditorApplication.Exit(0);
    }

    public static void BatchAll()
    {
        UdonSharpProgramAsset.CompileAllCsPrograms(true, true);
        var sc = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/BimboMansion/Scenes/BimboMansion.unity");
        Debug.Log(Build()); Debug.Log(FixCockpit());
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc); AssetDatabase.SaveAssets();
        EditorApplication.Exit(0);
    }

    // ------------------------------------------------------------ arreglo de cockpit en autos ya construidos
    [MenuItem("Bimbo Mansion/Aplicar arreglo de cockpit (HUD en el volante)")]
    public static void MenuCockpit() { Debug.Log(FixCockpit()); }

    public static string FixCockpit()
    {
        int n = 0;
        foreach (var car in Object.FindObjectsOfType<BMCar>())
        {
            if (car.dash == null) continue;
            var d = car.dash.transform; car.dashT = d;
            d.SetPositionAndRotation(car.transform.TransformPoint(BuildCars.DashLocalPos), car.transform.rotation * Quaternion.Euler(20, 0, 0));
            car.dash.fontSize = BuildCars.DashSize * 10f; car.dash.rectTransform.sizeDelta = BuildCars.DashBox; car.dash.enableWordWrapping = false;
            EditorUtility.SetDirty(car.dash); UdonSharpEditorUtility.CopyProxyToUdon(car); n++;
        }
        if (n > 0) UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        return $"[Cockpit] HUD movido al volante en {n} autos. Guardá la escena.";
    }
}
