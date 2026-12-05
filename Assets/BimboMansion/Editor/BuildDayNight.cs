// BIMBOLAND 2049 — cartel de la entrada "BLACKROSE MANSION CIRCUIT" + selector de cielo (noche / atardecer / día).
// Idempotente: regenera las raíces EntranceSign_v1 y DayNight_v1. Pedido 2026-11-10.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static class BuildDayNight
{
    const string MatDir = "Assets/BimboMansion/Materials/Theme2049";

    [MenuItem("Bimbo Mansion/Rebuild Entrance Sign + Day-Night")]
    public static void Menu() { Debug.Log(Build()); }

    static Material LoadMat(string p) { return AssetDatabase.LoadAssetAtPath<Material>(p); }

    static GameObject Cube(Transform parent, string name, Vector3 lp, Vector3 size, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = lp; g.transform.localScale = size;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    static Material GlowFont()
    {
        string p = MatDir + "/TMP_Cartel_Neon.mat";
        var m = LoadMat(p);
        if (m == null) { m = new Material(TMP_Settings.defaultFontAsset.material); AssetDatabase.CreateAsset(m, p); }
        m.SetColor(ShaderUtilities.ID_FaceColor, new Color(2.0f, 2.0f, 2.0f, 1f));   // HDR: el color del texto brilla con el bloom
        m.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
        EditorUtility.SetDirty(m); return m;
    }

    static Material Sky(string name, Material src, System.Action<Material> set)
    {
        string p = MatDir + "/" + name + ".mat";
        var m = LoadMat(p);
        if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, p); }
        m.CopyPropertiesFromMaterial(src); set(m); EditorUtility.SetDirty(m); return m;
    }

    public static string Build()
    {
        var log = new System.Text.StringBuilder("[DayNight] ");
        BuildFacades.EnsureProgram("BMDayNight");
        foreach (var n in new[] { "EntranceSign_v1", "DayNight_v1" }) { var o = GameObject.Find(n); if (o != null) Object.DestroyImmediate(o); }
        var dark = LoadMat("Assets/BimboMansion/Materials/GB_Dark.mat");
        var pink = LoadMat("Assets/BimboMansion/Materials/Neon_TunelRosa.mat");
        var font = GlowFont();

        // ---------------- cartel sobre la entrada (fachada sur, z ≈ 27,9, mira a −Z) ----------------
        var sign = new GameObject("EntranceSign_v1");
        float roofY = 7.0f;
        if (Physics.Raycast(new Vector3(0f, 30f, 27.4f), Vector3.down, out var rh, 40f, ~0, QueryTriggerInteraction.Ignore)) roofY = rh.point.y;
        float w = 15.5f, h = 1.5f;
        sign.transform.position = new Vector3(0f, roofY + 0.25f + h * 0.5f, 27.3f);
        sign.transform.rotation = Quaternion.identity;     // TMP se lee mirando hacia +Z: desde el sur, bien
        Cube(sign.transform, "Placa", new Vector3(0, 0, 0.08f), new Vector3(w, h, 0.08f), dark);
        Cube(sign.transform, "Neon_Sup", new Vector3(0, h * 0.5f + 0.03f, 0.06f), new Vector3(w + 0.1f, 0.05f, 0.05f), pink);
        Cube(sign.transform, "Neon_Inf", new Vector3(0, -h * 0.5f - 0.03f, 0.06f), new Vector3(w + 0.1f, 0.05f, 0.05f), pink);
        Cube(sign.transform, "Pie_Izq", new Vector3(-w * 0.35f, -h * 0.5f - 0.14f, 0.08f), new Vector3(0.08f, 0.25f, 0.08f), dark);
        Cube(sign.transform, "Pie_Der", new Vector3(w * 0.35f, -h * 0.5f - 0.14f, 0.08f), new Vector3(0.08f, 0.25f, 0.08f), dark);
        var tg = new GameObject("Texto"); tg.transform.SetParent(sign.transform, false); tg.transform.localPosition = new Vector3(0, 0, -0.01f);
        var t = tg.AddComponent<TextMeshPro>();
        t.text = "<color=#FF3FB0>BLACKROSE</color> <color=#FFFFFF>MANSION</color> <color=#3FE8FF>CIRCUIT</color>";
        t.fontSharedMaterial = font; t.fontStyle = FontStyles.Bold | FontStyles.Italic; t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = false; t.enableAutoSizing = true; t.fontSizeMin = 1f; t.fontSizeMax = 40f; t.characterSpacing = 6f;
        t.rectTransform.sizeDelta = new Vector2(w - 0.6f, h - 0.3f);
        t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        log.Append($"cartel en {sign.transform.position.ToString("F1")} (techo y={roofY:F1}) · ");

        // ---------------- cielos ----------------
        var night = LoadMat(MatDir + "/Sky_Synth2049.mat");
        var sunset = Sky("Sky_Synth2049_Atardecer", night, m =>
        {
            m.SetColor("_Horizon", new Color(1.6f, 0.5f, 0.35f)); m.SetColor("_Mid", new Color(0.55f, 0.12f, 0.45f));
            m.SetColor("_Top", new Color(0.08f, 0.03f, 0.2f)); m.SetColor("_Below", new Color(0.08f, 0.02f, 0.1f));
            m.SetFloat("_SunSize", 0.2f); m.SetColor("_GridColor", new Color(0.12f, 0.3f, 0.7f)); m.SetFloat("_StarDensity", 0.9988f);
        });
        Vector3 daySun = new Vector3(-0.4f, 0.7f, -0.55f).normalized;
        var day = Sky("Sky_Synth2049_Dia", night, m =>
        {
            m.SetColor("_Horizon", new Color(1.0f, 0.72f, 0.9f)); m.SetColor("_Mid", new Color(0.45f, 0.6f, 1.0f));
            m.SetColor("_Top", new Color(0.12f, 0.3f, 0.85f)); m.SetColor("_Below", new Color(0.3f, 0.2f, 0.4f));
            m.SetVector("_SunDir", daySun); m.SetFloat("_SunSize", 0.07f);
            m.SetColor("_SunTop", new Color(3f, 2.8f, 2.2f)); m.SetColor("_SunBottom", new Color(3f, 2.2f, 2.4f));
            m.SetColor("_GridColor", new Color(0.6f, 0.35f, 0.8f)); m.SetFloat("_StarDensity", 0.9999f);
        });
        Vector4 sd4 = night.GetVector("_SunDir"); Vector3 setSun = new Vector3(sd4.x, 0.3f, sd4.z).normalized;

        // ---------------- sol (tiempo real, apagado de noche) ----------------
        var root = new GameObject("DayNight_v1");
        var sunGo = new GameObject("Sol"); sunGo.transform.SetParent(root.transform, false);
        var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.lightmapBakeType = LightmapBakeType.Realtime;
        sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.7f; sun.renderMode = LightRenderMode.ForcePixel; sun.enabled = false;
        sun.cullingMask = ~((1 << 5));
        Light moon = null;
        foreach (var l in Object.FindObjectsOfType<Light>()) if (l.type == LightType.Directional && l != sun) moon = l;

        // ---------------- paneles con botón ----------------
        var labels = new List<TextMeshPro>(); var buttons = new List<BMDayNight>();
        // candidatos: (posición en el piso, giro Y). El primero libre de cada grupo se usa.
        var groups = new[]
        {
            new[] { new Vector4(2.4f, 0, 32.5f, 180f), new Vector4(-2.4f, 0, 32.5f, 180f), new Vector4(3.5f, 0, 31f, 180f), new Vector4(-3.5f, 0, 31f, 180f) },   // adentro, frente al spawn
            new[] { new Vector4(3.3f, 0, 25.6f, 0f), new Vector4(-3.3f, 0, 25.6f, 0f), new Vector4(6f, 0, 24.5f, 0f), new Vector4(-6f, 0, 24.5f, 0f) },             // afuera, al lado de la entrada
        };
        int gi = 0;
        foreach (var grp in groups)
        {
            gi++;
            foreach (var c in grp)
            {
                if (!Physics.Raycast(new Vector3(c.x, 2.2f, c.z), Vector3.down, out var gh, 6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (gh.point.y > 1.2f) continue;                                             // hay algo ahí
                Vector3 basePos = gh.point;
                if (Physics.CheckBox(basePos + Vector3.up * 1.0f, new Vector3(0.4f, 0.75f, 0.3f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                var p = new GameObject("Panel_Cielo_" + gi); p.transform.SetParent(root.transform, false);
                p.transform.position = basePos; p.transform.rotation = Quaternion.Euler(0, c.w, 0);
                Cube(p.transform, "Poste", new Vector3(0, 0.5f, 0.03f), new Vector3(0.07f, 1.0f, 0.07f), dark);
                Cube(p.transform, "Base", new Vector3(0, 0.02f, 0.03f), new Vector3(0.4f, 0.04f, 0.3f), dark);
                var b = new GameObject("Boton_Cielo"); b.transform.SetParent(p.transform, false); b.transform.localPosition = new Vector3(0, 1.22f, 0);
                Cube(b.transform, "Placa", new Vector3(0, 0, 0.02f), new Vector3(0.62f, 0.4f, 0.04f), dark);
                Cube(b.transform, "Aro", new Vector3(0, 0, 0.028f), new Vector3(0.66f, 0.44f, 0.03f), pink);
                var bc = b.AddComponent<BoxCollider>(); bc.size = new Vector3(0.66f, 0.44f, 0.1f); bc.center = new Vector3(0, 0, 0.02f);
                var lg = new GameObject("Texto"); lg.transform.SetParent(b.transform, false); lg.transform.localPosition = new Vector3(0, 0, -0.005f);
                var lt = lg.AddComponent<TextMeshPro>(); lt.fontSize = 0.75f; lt.alignment = TextAlignmentOptions.Center; lt.color = Color.white;
                lt.rectTransform.sizeDelta = new Vector2(0.58f, 0.36f); lt.enableWordWrapping = false;
                lt.text = "<color=#FF4FB8>MOTHER AI · CIELO</color>\n<size=140%>NOCHE</size>\n<size=70%><color=#3FF3FF>tocá para cambiar</color></size>";
                lt.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                labels.Add(lt);
                var ub = UdonSharpUndo.AddComponent<BMDayNight>(b); buttons.Add(ub);
                ((VRC.Udon.UdonBehaviour)UdonSharpEditorUtility.GetBackingUdonBehaviour(ub)).interactText = "Cambiar cielo";
                log.Append($"panel {gi} en {basePos.ToString("F1")} · ");
                break;
            }
        }
        if (buttons.Count == 0) { log.Append("SIN LUGAR PARA PANELES"); return log.ToString(); }
        var master = buttons[0];
        master.skies = new[] { night, sunset, day };
        master.names = new[] { "NOCHE", "ATARDECER", "DÍA" };
        master.fogColors = new[] { RenderSettings.fogColor, new Color(0.45f, 0.16f, 0.35f), new Color(0.55f, 0.5f, 0.75f) };
        master.sunColors = new[] { Color.black, new Color(1f, 0.5f, 0.55f), new Color(1f, 0.94f, 0.88f) };
        master.sunIntensity = new[] { 0f, 0.8f, 1.05f };
        master.sunEuler = new[] { Vector3.zero, Quaternion.LookRotation(-setSun).eulerAngles, Quaternion.LookRotation(-daySun).eulerAngles };
        master.sun = sun; master.moon = moon; master.labels = labels.ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(master);
        for (int i = 1; i < buttons.Count; i++) { buttons[i].master = master; UdonSharpEditorUtility.CopyProxyToUdon(buttons[i]); }
        log.Append($"3 cielos · luna={(moon != null ? moon.name : "-")}");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        return log.ToString();
    }
}
