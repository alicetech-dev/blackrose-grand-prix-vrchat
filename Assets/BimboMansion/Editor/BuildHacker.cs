// BIMBOLAND 2049 — (pedido 2026-11-10) pieza hacker privada de Blackrose (subnivel): setup de 3 computadoras, pantalla
// navegador MOTHER AI, consola (cielo / largada / espejos), tecladito musical tocable, sillón rosa y acceso solo para ella.
// Raíz idempotente: Hacker_v1. La sala base (paredes, monitores de pared, rack) la arma el graybox + BuildSubnivelNorte.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static class BuildHacker
{
    const string MatDir = "Assets/BimboMansion/Materials/Theme2049";
    public static string[] Owners = { "BarbieBlackrose" };

    [MenuItem("Bimbo Mansion/Rebuild Hacker Room (privada)")]
    public static void Menu() { Debug.Log(Build()); }

    static Material M(string name, Color c, float metal, float smooth, Color? emit = null)
    {
        string p = MatDir + "/Hack_" + name + ".mat";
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
        t.rectTransform.sizeDelta = box; t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return t;
    }

    public static string Build()
    {
        var log = new System.Text.StringBuilder("[Hacker] ");
        foreach (var n in new[] { "BMPrivate", "BMRaceButton", "BMPianoKey", "BMSeat", "BMDayNight", "BMMirrorButton" }) BuildFacades.EnsureProgram(n);
        var old = GameObject.Find("Hacker_v1"); if (old != null) Object.DestroyImmediate(old);
        var room = GameObject.Find("BimboMansion_Graybox").transform.Find("07_Subnivel/HackerRoom");
        if (room == null) return "[Hacker] no encuentro HackerRoom";
        var root = new GameObject("Hacker_v1");
        var black = M("Negro", new Color(0.02f, 0.02f, 0.03f), 0.6f, 0.85f);
        var pinkLatex = M("SillonRosa", new Color(1f, 0.25f, 0.62f), 0.1f, 0.9f);
        var chrome = M("Cromo", new Color(0.85f, 0.85f, 0.9f), 1f, 0.9f);
        var nPink = M("NeonRosa", Color.black, 0f, 0.5f, new Color(3.0f, 0.35f, 1.7f));
        var nCyan = M("NeonCian", Color.black, 0f, 0.5f, new Color(0.3f, 2.3f, 3.0f));
        var nRed = M("NeonRojo", Color.black, 0f, 0.5f, new Color(3.2f, 0.2f, 0.3f));
        var keyW = M("TeclaBlanca", new Color(0.95f, 0.95f, 1f), 0f, 0.8f, new Color(0.25f, 0.25f, 0.3f));
        var keyB = M("TeclaNegra", new Color(0.03f, 0.03f, 0.04f), 0.2f, 0.9f);
        var tvs = new List<Material>();
        foreach (var g in AssetDatabase.FindAssets("TV_ t:Material", new[] { "Assets/BimboMansion/Materials/Party" })) tvs.Add(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)));
        Material TV(int i) { return tvs.Count > 0 ? tvs[i % tvs.Count] : nCyan; }

        // medidas de la sala y obstáculos existentes
        Bounds rb = new Bounds(); bool first = true; var obstacles = new List<Bounds>(); Bounds? lintel = null;
        foreach (Transform c in room)
        {
            var r = c.GetComponent<Renderer>(); if (r == null) continue;
            if (first) { rb = r.bounds; first = false; } else rb.Encapsulate(r.bounds);
            string n = c.name;
            if (n == "W_lintel") lintel = r.bounds;
            if (n == "CurvedDesk" || n == "ServerRack" || n == "FakeCityWindow") { obstacles.Add(r.bounds); log.Append($"{n}@{r.bounds.center.ToString("F1")}s{r.bounds.size.ToString("F1")} "); }
        }
        float fy = rb.min.y + 0.05f; float cx = rb.center.x;
        // isla del setup: 6,4 m a lo largo de X; se prueba en varias Z hasta no chocar con el escritorio viejo
        float iz = rb.center.z;
        foreach (float z in new[] { rb.center.z + 1.5f, rb.center.z + 4f, rb.center.z - 1.5f, rb.center.z + 5.5f })
        {
            var test = new Bounds(new Vector3(cx, fy + 1f, z + 0.6f), new Vector3(7.2f, 2f, 3.6f)); bool hit = false;
            foreach (var o in obstacles) if (o.Intersects(test)) hit = true;
            if (!hit) { iz = z; break; }
        }
        var isl = new GameObject("Setup"); isl.transform.SetParent(root.transform, false); isl.transform.position = new Vector3(cx, fy, iz);
        // la usuaria se sienta del lado +Z mirando a −Z (hacia la pared de monitores)
        P(PrimitiveType.Cube, isl.transform, "Mesa", new Vector3(0, 0.76f, 0), new Vector3(6.4f, 0.06f, 1.1f), black, null, true);
        P(PrimitiveType.Cube, isl.transform, "Mesa_Neon", new Vector3(0, 0.72f, 0.56f), new Vector3(6.4f, 0.025f, 0.025f), nPink);
        P(PrimitiveType.Cube, isl.transform, "Mesa_Neon2", new Vector3(0, 0.72f, -0.56f), new Vector3(6.4f, 0.025f, 0.025f), nCyan);
        foreach (float x in new[] { -3.1f, 0f, 3.1f }) P(PrimitiveType.Cube, isl.transform, "Pata", new Vector3(x, 0.37f, 0), new Vector3(0.08f, 0.74f, 0.9f), black);
        string[] pcNames = { "KALI · PENTEST", "STREAM · KICK", "DEV · UNITY" };
        for (int s = 0; s < 3; s++)
        {
            var st = new GameObject("PC_" + s); st.transform.SetParent(isl.transform, false); st.transform.localPosition = new Vector3(-2.1f + 2.1f * s, 0.79f, 0);
            for (int m = 0; m < 2; m++)
            {
                var mon = new GameObject("Monitor_" + m); mon.transform.SetParent(st.transform, false);
                mon.transform.localPosition = new Vector3(-0.42f + 0.84f * m, 0.36f, -0.3f); mon.transform.localEulerAngles = new Vector3(0, m == 0 ? -14f : 14f, 0);
                P(PrimitiveType.Cube, mon.transform, "Marco", Vector3.zero, new Vector3(0.82f, 0.48f, 0.03f), black);
                P(PrimitiveType.Quad, mon.transform, "Pantalla", new Vector3(0, 0, 0.017f), new Vector3(0.78f, 0.44f, 1f), TV(s * 2 + m), new Vector3(0, 180, 0));
                P(PrimitiveType.Cube, mon.transform, "Pie", new Vector3(0, -0.3f, -0.02f), new Vector3(0.05f, 0.14f, 0.05f), chrome);
            }
            // torre con RGB, teclado y mouse
            P(PrimitiveType.Cube, st.transform, "Torre", new Vector3(0.95f, 0.24f, -0.2f), new Vector3(0.22f, 0.48f, 0.46f), black);
            P(PrimitiveType.Cube, st.transform, "Torre_RGB", new Vector3(0.95f, 0.24f, 0.035f), new Vector3(0.16f, 0.4f, 0.01f), s == 1 ? nCyan : nPink);
            P(PrimitiveType.Cube, st.transform, "Teclado", new Vector3(0, 0.012f, 0.2f), new Vector3(0.46f, 0.02f, 0.15f), black);
            P(PrimitiveType.Cube, st.transform, "Teclado_Luz", new Vector3(0, 0.024f, 0.2f), new Vector3(0.43f, 0.004f, 0.12f), s == 1 ? nPink : nCyan);
            P(PrimitiveType.Cube, st.transform, "Mouse", new Vector3(0.36f, 0.015f, 0.2f), new Vector3(0.06f, 0.03f, 0.1f), black);
            Txt(st.transform, "<color=#FF4FB8>" + pcNames[s] + "</color>", new Vector3(0, 0.68f, -0.3f), new Vector2(1.6f, 0.12f), 0.55f, new Vector3(0, 180, 0));
        }
        // pantalla grande estilo navegador, colgada frente al setup
        var nav = new GameObject("Navegador"); nav.transform.SetParent(isl.transform, false); nav.transform.localPosition = new Vector3(0, 2.25f, -0.75f);
        P(PrimitiveType.Cube, nav.transform, "Marco", Vector3.zero, new Vector3(3.3f, 1.75f, 0.04f), black);
        P(PrimitiveType.Quad, nav.transform, "Pagina", new Vector3(0, -0.11f, 0.022f), new Vector3(3.2f, 1.45f, 1f), TV(7), new Vector3(0, 180, 0));
        P(PrimitiveType.Cube, nav.transform, "Barra", new Vector3(0, 0.74f, 0.021f), new Vector3(3.2f, 0.2f, 0.005f), black);
        P(PrimitiveType.Cube, nav.transform, "Neon", new Vector3(0, -0.89f, 0), new Vector3(3.3f, 0.02f, 0.05f), nPink);
        Txt(nav.transform, "<color=#FF4FB8>MOTHER AI</color> · NAVEGADOR   <color=#3FF3FF>bimboland://blackrose</color>     <size=70%>KICK  |  VRCHAT  |  TERMINAL  |  MAPA</size>", new Vector3(0, 0.74f, 0.03f), new Vector2(3.1f, 0.18f), 0.75f, new Vector3(0, 180, 0));
        foreach (float x in new[] { -1.4f, 1.4f }) P(PrimitiveType.Cube, nav.transform, "Tensor", new Vector3(x, 1.2f, 0), new Vector3(0.02f, 0.7f, 0.02f), chrome);

        // sillón rosa con asiento
        var chair = new GameObject("Sillon_Blackrose"); chair.transform.SetParent(isl.transform, false); chair.transform.localPosition = new Vector3(0, 0, 1.15f); chair.transform.localEulerAngles = new Vector3(0, 180, 0);
        P(PrimitiveType.Cube, chair.transform, "Asiento", new Vector3(0, 0.46f, 0), new Vector3(0.56f, 0.12f, 0.56f), pinkLatex);
        P(PrimitiveType.Cube, chair.transform, "Respaldo", new Vector3(0, 0.95f, -0.27f), new Vector3(0.54f, 0.95f, 0.1f), pinkLatex, new Vector3(-8, 0, 0));
        P(PrimitiveType.Cube, chair.transform, "Brazo_I", new Vector3(-0.31f, 0.66f, 0), new Vector3(0.06f, 0.05f, 0.4f), black); P(PrimitiveType.Cube, chair.transform, "Brazo_D", new Vector3(0.31f, 0.66f, 0), new Vector3(0.06f, 0.05f, 0.4f), black);
        P(PrimitiveType.Cylinder, chair.transform, "Columna", new Vector3(0, 0.22f, 0), new Vector3(0.07f, 0.2f, 0.07f), chrome); P(PrimitiveType.Cylinder, chair.transform, "Base", new Vector3(0, 0.03f, 0), new Vector3(0.6f, 0.02f, 0.6f), chrome);
        var sg = new GameObject("Asiento_Station"); sg.transform.SetParent(chair.transform, false); sg.transform.localPosition = new Vector3(0, 0.52f, 0.02f);
        var bc = sg.AddComponent<BoxCollider>(); bc.size = new Vector3(0.5f, 0.3f, 0.5f); bc.isTrigger = true;
        var ex = new GameObject("Salida"); ex.transform.SetParent(chair.transform, false); ex.transform.localPosition = new Vector3(0.9f, 0.05f, 0);
        var vs = sg.AddComponent<VRC.SDK3.Components.VRCStation>(); vs.stationEnterPlayerLocation = sg.transform; vs.stationExitPlayerLocation = ex.transform; vs.seated = true; vs.PlayerMobility = VRC.SDKBase.VRCStation.Mobility.Immobilize;
        var seat = UdonSharpUndo.AddComponent<BMSeat>(sg); UdonSharpEditorUtility.CopyProxyToUdon(seat);

        // consola: cielo, largada, espejos
        var con = new GameObject("Consola"); con.transform.SetParent(isl.transform, false); con.transform.localPosition = new Vector3(-3.75f, 0, 0.3f); con.transform.localEulerAngles = new Vector3(0, 215, 0);
        P(PrimitiveType.Cube, con.transform, "Pie", new Vector3(0, 0.5f, 0.05f), new Vector3(0.5f, 1f, 0.12f), black);
        P(PrimitiveType.Cube, con.transform, "Tablero", new Vector3(0, 1.25f, 0.03f), new Vector3(0.78f, 0.95f, 0.05f), black);
        P(PrimitiveType.Cube, con.transform, "Aro", new Vector3(0, 1.25f, 0.045f), new Vector3(0.82f, 0.99f, 0.03f), nPink);
        Txt(con.transform, "<color=#FF4FB8>MOTHER AI</color> · CONTROL DEL MUNDO", new Vector3(0, 1.66f, -0.003f), new Vector2(0.76f, 0.08f), 0.42f);
        GameObject Btn(string name, float y, string label)
        {
            var b = new GameObject(name); b.transform.SetParent(con.transform, false); b.transform.localPosition = new Vector3(0, y, 0);
            P(PrimitiveType.Cube, b.transform, "Placa", Vector3.zero, new Vector3(0.66f, 0.22f, 0.03f), black); P(PrimitiveType.Cube, b.transform, "Borde", new Vector3(0, 0, 0.006f), new Vector3(0.69f, 0.25f, 0.025f), nCyan);
            var c2 = b.AddComponent<BoxCollider>(); c2.size = new Vector3(0.69f, 0.25f, 0.08f);
            Txt(b.transform, label, new Vector3(0, 0, -0.02f), new Vector2(0.64f, 0.2f), 0.5f); return b;
        }
        var bSky = Btn("Boton_Cielo", 1.48f, "<color=#3FF3FF>CIELO</color>\nnoche / atardecer / día");
        var bRace = Btn("Boton_Carrera", 1.2f, "<color=#FF4FB8>CARRERA</color>\nlargar / reiniciar");
        var bMir = Btn("Boton_Espejos", 0.92f, "<color=#B07CFF>ESPEJOS</color>\ncambiar modo");
        BMDayNight master = null; foreach (var d in Object.FindObjectsOfType<BMDayNight>()) if (d.master == null && d.skies != null && d.skies.Length > 0) master = d;
        var sk = UdonSharpUndo.AddComponent<BMDayNight>(bSky); sk.master = master; UdonSharpEditorUtility.CopyProxyToUdon(sk);
        var rc = UdonSharpUndo.AddComponent<BMRaceButton>(bRace); rc.race = Object.FindObjectOfType<BMRace>(); UdonSharpEditorUtility.CopyProxyToUdon(rc);
        var mb = UdonSharpUndo.AddComponent<BMMirrorButton>(bMir); mb.mirrors = Object.FindObjectOfType<BMMirrors>(); UdonSharpEditorUtility.CopyProxyToUdon(mb);

        // tecladito musical: 13 teclas tocables (Do a Do)
        var kb = new GameObject("Tecladito"); kb.transform.SetParent(isl.transform, false); kb.transform.localPosition = new Vector3(3.9f, 0, 0.35f); kb.transform.localEulerAngles = new Vector3(0, 150, 0);
        P(PrimitiveType.Cube, kb.transform, "Soporte_A", new Vector3(-0.3f, 0.42f, 0), new Vector3(0.04f, 0.9f, 0.04f), chrome, new Vector3(0, 0, 18)); P(PrimitiveType.Cube, kb.transform, "Soporte_B", new Vector3(0.3f, 0.42f, 0), new Vector3(0.04f, 0.9f, 0.04f), chrome, new Vector3(0, 0, -18));
        P(PrimitiveType.Cube, kb.transform, "Cuerpo", new Vector3(0, 0.88f, 0), new Vector3(1.05f, 0.07f, 0.34f), black);
        P(PrimitiveType.Cube, kb.transform, "Neon", new Vector3(0, 0.9f, 0.165f), new Vector3(1.05f, 0.02f, 0.012f), nPink);
        var asrcG = new GameObject("Sonido"); asrcG.transform.SetParent(kb.transform, false); asrcG.transform.localPosition = new Vector3(0, 0.95f, 0);
        var asrc = asrcG.AddComponent<AudioSource>(); asrc.playOnAwake = false; asrc.spatialBlend = 1f; asrc.minDistance = 1.5f; asrc.maxDistance = 18f; asrc.rolloffMode = AudioRolloffMode.Linear;
        asrcG.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
        int[] whites = { 0, 2, 4, 5, 7, 9, 11, 12 }; int[] blacks = { 1, 3, 6, 8, 10 }; float[] bx = { 0.5f, 1.5f, 3.5f, 4.5f, 5.5f };
        void Key(int note, Vector3 lp, Vector3 size, Material m)
        {
            var k = P(PrimitiveType.Cube, kb.transform, "Tecla_" + note, lp, size, m, null, true);
            var pk = UdonSharpUndo.AddComponent<BMPianoKey>(k); pk.src = asrc; pk.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/BimboMansion/Audio/Ambience/key_{note:00}.wav"); UdonSharpEditorUtility.CopyProxyToUdon(pk);
            ((VRC.Udon.UdonBehaviour)UdonSharpEditorUtility.GetBackingUdonBehaviour(pk)).interactText = "♪";
        }
        for (int i = 0; i < 8; i++) Key(whites[i], new Vector3(-0.42f + i * 0.12f, 0.93f, -0.03f), new Vector3(0.11f, 0.03f, 0.24f), keyW);
        for (int i = 0; i < 5; i++) Key(blacks[i], new Vector3(-0.42f + bx[i] * 0.12f, 0.955f, 0.03f), new Vector3(0.065f, 0.04f, 0.13f), keyB);

        // acceso privado en la puerta oeste
        if (lintel.HasValue)
        {
            var lb = lintel.Value; bool alongZ = lb.size.z >= lb.size.x; float w = alongZ ? lb.size.z : lb.size.x; float h = lb.min.y - (fy - 0.05f);
            var gate = new GameObject("Acceso_Privado"); gate.transform.SetParent(root.transform, false); gate.transform.position = new Vector3(lb.center.x, fy, lb.center.z); gate.transform.rotation = alongZ ? Quaternion.Euler(0, 90, 0) : Quaternion.identity;
            var bar = new GameObject("Barrera"); bar.transform.SetParent(gate.transform, false);
            var col = bar.AddComponent<BoxCollider>(); col.center = new Vector3(0, h * 0.5f, 0); col.size = new Vector3(w, h, 0.3f);
            for (int i = 0; i < 6; i++) P(PrimitiveType.Cube, bar.transform, "Laser_" + i, new Vector3(0, 0.25f + i * (h - 0.4f) / 5f, 0), new Vector3(w, 0.025f, 0.025f), nRed);
            float outSide = lb.center.x < rb.center.x ? -1f : 1f;      // afuera = lado opuesto al centro de la sala
            var sg2 = new GameObject("Cartel"); sg2.transform.SetParent(root.transform, false); sg2.transform.position = new Vector3(lb.center.x + outSide * 0.2f, lb.max.y + 0.32f, lb.center.z);
            sg2.transform.rotation = Quaternion.LookRotation(new Vector3(-outSide, 0, 0));
            P(PrimitiveType.Cube, sg2.transform, "Placa", new Vector3(0, 0, 0.03f), new Vector3(1.9f, 0.5f, 0.04f), black);
            var st2 = Txt(sg2.transform, "<color=#FF5F5F>ACCESO DENEGADO</color>\n<size=70%>zona SAFE · solo BLACKROSE</size>", new Vector3(0, 0, -0.005f), new Vector2(1.8f, 0.44f), 1.3f);
            var pv = UdonSharpUndo.AddComponent<BMPrivate>(gate); pv.allowed = Owners; pv.barriers = new[] { bar }; pv.ownerOnly = new GameObject[0]; pv.sign = st2; UdonSharpEditorUtility.CopyProxyToUdon(pv);
            log.Append($"· acceso privado en {lb.center.ToString("F1")} ({w:F1}x{h:F1}) ");
        }
        else log.Append("· SIN DINTEL OESTE: no puse la barrera ");
        log.Append($"· setup en z={iz:F1} · 3 PC, navegador, consola (cielo={(master != null)}), tecladito de 13 teclas, sillón");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        return log.ToString();
    }
}
