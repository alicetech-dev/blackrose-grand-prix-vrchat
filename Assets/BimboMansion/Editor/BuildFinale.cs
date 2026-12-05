// BIMBOLAND 2049 — (pedido 2026-11-10) cierre de inmersión: podio con himno, confeti, botellas y ranking; show de drones
// sobre la recta; tráfico aéreo en muchos niveles; ascensor orbital + estación espacial + luna con colonia.
// Raíces idempotentes: Podium_v1, Sky_Drones_v1, Orbital_v1.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static class BuildFinale
{
    const string MatDir = "Assets/BimboMansion/Materials/Theme2049";

    [MenuItem("Bimbo Mansion/Rebuild Finale (podio, drones, ascensor orbital)")]
    public static void Menu() { Debug.Log(Build()); }

    static Material Ship(string name, Color col, Color emit)
    {
        string p = MatDir + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("BimboMansion/SkyShip")); AssetDatabase.CreateAsset(m, p); }
        m.shader = Shader.Find("BimboMansion/SkyShip"); m.SetColor("_Color", col); m.SetColor("_Emission", emit); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
    }
    static Material L(string path) { return AssetDatabase.LoadAssetAtPath<Material>(path); }

    static GameObject P(PrimitiveType t, Transform parent, string name, Vector3 lp, Vector3 scale, Material m, Vector3? euler = null, bool collider = false)
    {
        var g = GameObject.CreatePrimitive(t); g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = lp; g.transform.localScale = scale; if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        var c = g.GetComponent<Collider>(); if (!collider) Object.DestroyImmediate(c); else if (c is MeshCollider || c is SphereCollider || c is CapsuleCollider) { Object.DestroyImmediate(c); g.AddComponent<BoxCollider>(); }
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g;
    }
    static TextMeshPro Txt(Transform parent, string text, Vector3 lp, Vector2 box, float size, Vector3? euler = null)
    {
        var g = new GameObject("Texto"); g.transform.SetParent(parent, false); g.transform.localPosition = lp; if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        var t = g.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = Color.white; t.enableWordWrapping = false;
        t.rectTransform.sizeDelta = box; t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return t;
    }
    static ParticleSystem PS(Transform parent, string name, Material m)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); var ps = g.AddComponent<ParticleSystem>();
        var pr = g.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = m; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return ps;
    }
    static bool Spot(Vector3[] cands, Vector3 half, out Vector3 pos, bool strict = true)
    {
        foreach (var c in cands)
        {
            if (!Physics.Raycast(new Vector3(c.x, 40f, c.z), Vector3.down, out var h, 80f, ~0, QueryTriggerInteraction.Ignore)) continue;
            if (h.point.y > 1.6f || h.point.y < -1.5f) continue;
            string rootN = h.collider.transform.root.name; if (strict && (rootN.StartsWith("BimboMansion_Graybox") || rootN.StartsWith("Roof") || rootN.StartsWith("Stairwell") || rootN.StartsWith("PoolBeach") || rootN.StartsWith("Party"))) continue;
            if (Mathf.Abs(Vector3.Dot(h.normal, Vector3.up)) < 0.97f) continue;
            string hn = h.collider.name; if (hn.StartsWith("Sec_") || hn.StartsWith("Pit") || hn.StartsWith("Grid") || hn.StartsWith("Puente") || hn.StartsWith("Pool") || hn.Contains("Water") || hn.Contains("Agua")) continue;
            if (Physics.CheckBox(h.point + Vector3.up * (half.y + 0.4f), half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
            pos = h.point; return true;
        }
        pos = Vector3.zero; return false;
    }

    public static string Build()
    {
        var log = new System.Text.StringBuilder("[Finale] ");
        foreach (var n in new[] { "BMPodium", "BMBottle", "BMElevator", "BMSeat" }) BuildFacades.EnsureProgram(n);
        foreach (var n in new[] { "Podium_v1", "Sky_Drones_v1", "Orbital_v1" }) { var o = GameObject.Find(n); if (o != null) Object.DestroyImmediate(o); }
        var add = L(MatDir + "/Sky_Add.mat");
        var dark = Ship("Fin_Dark", new Color(0.07f, 0.06f, 0.11f), Color.black); var white = Ship("Fin_White", new Color(0.7f, 0.72f, 0.8f), new Color(0.05f, 0.05f, 0.07f));
        var pink = Ship("Fin_Pink", Color.black, new Color(3.0f, 0.35f, 1.7f)); var cyan = Ship("Fin_Cyan", Color.black, new Color(0.3f, 2.3f, 3.0f));
        var gold = Ship("Fin_Gold", new Color(0.8f, 0.6f, 0.15f), new Color(1.2f, 0.8f, 0.1f)); var warm = Ship("Fin_Warm", Color.black, new Color(2.4f, 1.5f, 0.7f));
        var cozy = Ship("Fin_Cozy", new Color(0.9f, 0.35f, 0.6f), new Color(0.12f, 0.03f, 0.07f)); var moonM = Ship("Fin_Moon", new Color(0.55f, 0.54f, 0.6f), Color.black); var crater = Ship("Fin_Crater", new Color(0.3f, 0.29f, 0.34f), Color.black);
        var glass = L("Assets/BimboMansion/Materials/GB_Glass.mat");
        var race = Object.FindObjectOfType<BMRace>(); var track = Object.FindObjectOfType<BMTrack>();

        // ------------------------------------------------ podio + ranking
        // terreno firme y libre más cercano a la entrada (ni agua, ni pista, ni techos)
        var scanP = new List<Vector3>();
        for (float x = -150f; x <= 150f; x += 5f) for (float z = -60f; z <= 110f; z += 5f) scanP.Add(new Vector3(x, 0, z));
        scanP.Sort((u, v) => (u - new Vector3(0, 0, 10)).sqrMagnitude.CompareTo((v - new Vector3(0, 0, 10)).sqrMagnitude));
        if (Spot(scanP.ToArray(), new Vector3(3.4f, 2.6f, 2.6f), out var pp))
        {
            var pod = new GameObject("Podium_v1"); pod.transform.position = pp; Vector3 look = new Vector3(0, pp.y, 20) - pp; pod.transform.rotation = Quaternion.LookRotation(-look.normalized, Vector3.up);   // mira hacia afuera de la mansión
            float[] hs = { 1.0f, 0.7f, 0.45f }; float[] xs = { 0f, -1.6f, 1.6f }; var spots = new List<Transform>(); var bottles = new List<BMBottle>();
            for (int i = 0; i < 3; i++)
            {
                P(PrimitiveType.Cube, pod.transform, "Escalon_" + (i + 1), new Vector3(xs[i], hs[i] * 0.5f, 0), new Vector3(1.6f, hs[i], 1.6f), dark, null, true);
                P(PrimitiveType.Cube, pod.transform, "Neon_" + (i + 1), new Vector3(xs[i], hs[i] + 0.01f, 0.78f), new Vector3(1.6f, 0.03f, 0.04f), i == 0 ? gold : (i == 1 ? cyan : pink));
                Txt(pod.transform, "<b>" + (i + 1) + "</b>", new Vector3(xs[i], hs[i] * 0.55f, 0.81f), new Vector2(1f, 0.6f), 5f, new Vector3(0, 180, 0));
                var sp = new GameObject("Lugar_" + (i + 1)); sp.transform.SetParent(pod.transform, false); sp.transform.localPosition = new Vector3(xs[i], hs[i] + 0.05f, -0.1f); spots.Add(sp.transform);
                // botella
                var b = new GameObject("Botella_" + (i + 1)); b.transform.SetParent(pod.transform, false); b.transform.localPosition = new Vector3(xs[i] + 0.5f, hs[i] + 0.18f, 0.5f);
                P(PrimitiveType.Cylinder, b.transform, "Vidrio", Vector3.zero, new Vector3(0.1f, 0.15f, 0.1f), dark);
                var liq = new GameObject("Nivel"); liq.transform.SetParent(b.transform, false); liq.transform.localPosition = new Vector3(0, -0.15f, 0);
                P(PrimitiveType.Cylinder, liq.transform, "Liquido", new Vector3(0, 0.15f, 0), new Vector3(0.104f, 0.15f, 0.104f), gold);
                P(PrimitiveType.Cylinder, b.transform, "Cuello", new Vector3(0, 0.21f, 0), new Vector3(0.04f, 0.06f, 0.04f), dark);
                var cc = b.AddComponent<CapsuleCollider>(); cc.radius = 0.07f; cc.height = 0.5f; cc.center = new Vector3(0, 0.05f, 0);
                var rbd = b.AddComponent<Rigidbody>(); rbd.isKinematic = true; rbd.useGravity = false;
                var pk = b.AddComponent<VRC.SDK3.Components.VRCPickup>(); pk.AutoHold = VRC.SDKBase.VRC_Pickup.AutoHoldMode.Yes; pk.UseText = "¡Agitá rápido!"; pk.InteractionText = "Botella";
                b.AddComponent<VRC.SDK3.Components.VRCObjectSync>();
                var sp2 = PS(b.transform, "Chorro", add); sp2.transform.localPosition = new Vector3(0, 0.28f, 0); sp2.transform.localEulerAngles = new Vector3(-90, 0, 0);
                var sm = sp2.main; sm.startSpeed = new ParticleSystem.MinMaxCurve(4f, 8f); sm.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.3f); sm.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f); sm.gravityModifier = 1f; sm.maxParticles = 300; sm.playOnAwake = false;
                sm.simulationSpace = ParticleSystemSimulationSpace.World; sm.startColor = new ParticleSystem.MinMaxGradient(new Color(2.2f, 1.6f, 0.5f), new Color(2f, 2f, 1.8f));
                var se = sp2.emission; se.rateOverTime = 0f; var ss = sp2.shape; ss.shapeType = ParticleSystemShapeType.Cone; ss.angle = 14f; ss.radius = 0.02f;
                var bt = UdonSharpUndo.AddComponent<BMBottle>(b); bt.spray = sp2; bt.liquid = liq.transform; UdonSharpEditorUtility.CopyProxyToUdon(bt); bottles.Add(bt);
            }
            // tablero electrónico
            P(PrimitiveType.Cube, pod.transform, "Tablero", new Vector3(0, 3.0f, -1.3f), new Vector3(5.2f, 2.9f, 0.1f), dark);
            P(PrimitiveType.Cube, pod.transform, "Tablero_Neon", new Vector3(0, 4.48f, -1.3f), new Vector3(5.3f, 0.05f, 0.14f), pink);
            foreach (float x in new[] { -2.3f, 2.3f }) P(PrimitiveType.Cube, pod.transform, "Tablero_Pata", new Vector3(x, 0.8f, -1.3f), new Vector3(0.12f, 1.6f, 0.12f), dark);
            var board = Txt(pod.transform, "", new Vector3(0, 3.0f, -1.24f), new Vector2(5f, 2.7f), 2.6f, new Vector3(0, 180, 0)); board.alignment = TextAlignmentOptions.Top;
            var conf = PS(pod.transform, "Confeti", L(MatDir + "/Dress_Luciernaga.mat") ?? add); conf.transform.localPosition = new Vector3(0, 7f, 0);
            var cm = conf.main; cm.loop = false; cm.duration = 14f; cm.playOnAwake = false; cm.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f); cm.startLifetime = 5f; cm.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f); cm.gravityModifier = 0.35f; cm.maxParticles = 900; cm.simulationSpace = ParticleSystemSimulationSpace.World;
            cm.startColor = new ParticleSystem.MinMaxGradient(new Color(2.5f, 0.4f, 1.5f), new Color(0.4f, 2.2f, 2.5f)); var ce = conf.emission; ce.rateOverTime = 150f; var cs = conf.shape; cs.shapeType = ParticleSystemShapeType.Box; cs.scale = new Vector3(7f, 0.5f, 5f);
            var cn = conf.noise; cn.enabled = true; cn.strength = 0.8f; cn.frequency = 0.5f;
            var mg = new GameObject("Himno"); mg.transform.SetParent(pod.transform, false); mg.transform.localPosition = new Vector3(0, 2f, 0);
            var mu = mg.AddComponent<AudioSource>(); mu.playOnAwake = false; mu.spatialBlend = 1f; mu.rolloffMode = AudioRolloffMode.Linear; mu.minDistance = 10f; mu.maxDistance = 120f; mu.volume = 0.8f; mg.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
            var pd = UdonSharpUndo.AddComponent<BMPodium>(pod); pd.race = race; pd.spots = spots.ToArray(); pd.board = board; pd.music = mu; pd.anthem = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BimboMansion/Audio/Cars/anthem.wav"); pd.confetti = conf; pd.bottles = bottles.ToArray();
            UdonSharpEditorUtility.CopyProxyToUdon(pd);
            log.Append($"podio en {pp.ToString("F0")} (himno={(pd.anthem != null)}) · ");
        }
        else log.Append("SIN LUGAR PARA EL PODIO · ");

        // ------------------------------------------------ show de drones + tráfico aéreo + enjambre
        var sky = new GameObject("Sky_Drones_v1");
        string tp = "Assets/BimboMansion/Textures/Pixel/DroneShow.png"; AssetDatabase.ImportAsset(tp, ImportAssetOptions.ForceUpdate);
        var ti = (TextureImporter)AssetImporter.GetAtPath(tp); ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
        var dm = L(MatDir + "/Drone_Show.mat"); if (dm == null) { dm = new Material(Shader.Find("BimboMansion/DroneShow")); AssetDatabase.CreateAsset(dm, MatDir + "/Drone_Show.mat"); }
        dm.shader = Shader.Find("BimboMansion/DroneShow"); dm.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(tp); dm.SetFloat("_Cols", 150); dm.SetFloat("_RowsY", 18); dm.SetFloat("_Msgs", 6); EditorUtility.SetDirty(dm);
        if (track != null && track.pts != null)
        {
            var grid = GameObject.Find("Grid_0"); int gi = track.Nearest(grid != null ? grid.transform.position : track.pts[0], -1); Vector3 dir = track.dirs[gi]; Vector3 side = Vector3.Cross(Vector3.up, dir);
            var q = P(PrimitiveType.Quad, sky.transform, "Show_Drones", Vector3.zero, new Vector3(210f, 25f, 1f), dm);
            q.transform.position = track.pts[gi] + dir * 30f + Vector3.up * 62f; q.transform.rotation = Quaternion.LookRotation(side, Vector3.up);
        }
        // enjambre de drones sobre el circuito
        var sw = PS(sky.transform, "Enjambre", add); sw.transform.position = new Vector3(0, 30f, 70f);
        var wm = sw.main; wm.loop = true; wm.prewarm = true; wm.maxParticles = 220; wm.startLifetime = new ParticleSystem.MinMaxCurve(10f, 18f); wm.startSpeed = new ParticleSystem.MinMaxCurve(1f, 5f); wm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f); wm.simulationSpace = ParticleSystemSimulationSpace.World;
        wm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.5f, 2.4f, 3f), new Color(3f, 0.5f, 1.8f)); var we = sw.emission; we.rateOverTime = 16f; var ws = sw.shape; ws.shapeType = ParticleSystemShapeType.Box; ws.scale = new Vector3(420f, 22f, 280f);
        var wn = sw.noise; wn.enabled = true; wn.strength = 3f; wn.frequency = 0.08f;
        // carriles de vehículos voladores: muchos niveles, direcciones cruzadas
        Color[] lc = { new Color(2.6f, 2.6f, 3f), new Color(3f, 0.5f, 1.6f), new Color(0.5f, 2.3f, 3f), new Color(3f, 1.8f, 0.4f), new Color(3f, 0.4f, 0.4f) };
        for (int i = 0; i < 16; i++)
        {
            float alt = 95f + i * 34f; float ang = i * 47f; float spd = 55f + (i % 5) * 18f; float lenL = 1700f;
            var ln = PS(sky.transform, "Carril_" + i, add); var d2 = Quaternion.Euler(0, ang, 0) * Vector3.forward; var off = Quaternion.Euler(0, ang + 90f, 0) * Vector3.forward * ((i % 4) - 1.5f) * 120f;
            ln.transform.position = new Vector3(0, alt, 20) + off - d2 * lenL * 0.5f; ln.transform.rotation = Quaternion.LookRotation(d2);
            var lm = ln.main; lm.loop = true; lm.prewarm = true; lm.startSpeed = spd; lm.startLifetime = lenL / spd; lm.startSize = 2.2f + i * 0.25f; lm.maxParticles = 90; lm.simulationSpace = ParticleSystemSimulationSpace.World; lm.startColor = lc[i % lc.Length];
            var le = ln.emission; le.rateOverTime = 2.6f; var lsh = ln.shape; lsh.shapeType = ParticleSystemShapeType.Box; lsh.scale = new Vector3(i % 2 == 0 ? 0.5f : 36f, 0.5f, 0.5f);
            var lr = ln.GetComponent<ParticleSystemRenderer>(); lr.renderMode = ParticleSystemRenderMode.Stretch; lr.lengthScale = 5f; lr.velocityScale = 0f;
        }
        log.Append("show de drones, enjambre y 16 carriles aéreos · ");

        // ------------------------------------------------ ascensor orbital + estación + luna
        // barrido de terreno libre alrededor de la mansión, del más cercano al más lejano de la entrada
        var scan = new List<Vector3>();
        for (float x = -150f; x <= 150f; x += 7f) for (float z = -60f; z <= 110f; z += 7f) scan.Add(new Vector3(x, 0, z));
        scan.Sort((u, v) => (u - new Vector3(0, 0, 10)).sqrMagnitude.CompareTo((v - new Vector3(0, 0, 10)).sqrMagnitude));
        if (Spot(scan.ToArray(), new Vector3(6f, 4f, 6f), out var ep))
        {
            var orb = new GameObject("Orbital_v1"); orb.transform.position = ep; float H = 820f;
            P(PrimitiveType.Cylinder, orb.transform, "Tubo", new Vector3(0, H * 0.5f, 0), new Vector3(10.5f, H * 0.5f, 10.5f), glass);
            for (int i = 0; i <= 54; i++) P(PrimitiveType.Cylinder, orb.transform, "Anillo_" + i, new Vector3(0, 3f + i * (H - 3f) / 54f, 0), new Vector3(11.2f, 0.25f, 11.2f), i % 2 == 0 ? pink : cyan);
            foreach (float a in new[] { 45f, 135f, 225f, 315f }) P(PrimitiveType.Cube, orb.transform, "Cable", new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 5.6f, H * 0.5f, Mathf.Sin(a * Mathf.Deg2Rad) * 5.6f), new Vector3(0.25f, H, 0.25f), dark);
            P(PrimitiveType.Cylinder, orb.transform, "Base", new Vector3(0, 0.12f, 0), new Vector3(13f, 0.12f, 13f), dark, null, true);
            Txt(orb.transform, "<color=#FF4FB8>DOLL DYNAMICS</color> · ASCENSOR ORBITAL", new Vector3(0, 4.6f, -5.6f), new Vector2(9f, 0.8f), 5f);
            // cápsula
            var cab = new GameObject("Capsula"); cab.transform.SetParent(orb.transform, false); cab.transform.localPosition = new Vector3(0, 0.3f, 0);
            P(PrimitiveType.Cylinder, cab.transform, "Piso", new Vector3(0, 0, 0), new Vector3(9f, 0.08f, 9f), dark, null, true);
            P(PrimitiveType.Cylinder, cab.transform, "Techo", new Vector3(0, 3.1f, 0), new Vector3(9f, 0.08f, 9f), dark);
            P(PrimitiveType.Cylinder, cab.transform, "Aro_Piso", new Vector3(0, 0.1f, 0), new Vector3(9.2f, 0.03f, 9.2f), pink); P(PrimitiveType.Cylinder, cab.transform, "Aro_Techo", new Vector3(0, 3f, 0), new Vector3(9.2f, 0.03f, 9.2f), cyan);
            for (int s = 0; s < 12; s++)
            {
                float a = s / 12f * Mathf.PI * 2f; var sg = new GameObject("Butaca_" + s); sg.transform.SetParent(cab.transform, false); sg.transform.localPosition = new Vector3(Mathf.Cos(a) * 3.3f, 0.1f, Mathf.Sin(a) * 3.3f);
                sg.transform.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));     // mirando hacia afuera
                P(PrimitiveType.Cube, sg.transform, "Asiento", new Vector3(0, 0.4f, 0), new Vector3(0.6f, 0.12f, 0.6f), cozy); P(PrimitiveType.Cube, sg.transform, "Respaldo", new Vector3(0, 0.85f, -0.3f), new Vector3(0.6f, 0.9f, 0.1f), cozy);
                var st = new GameObject("Station"); st.transform.SetParent(sg.transform, false); st.transform.localPosition = new Vector3(0, 0.46f, 0.02f);
                var bc = st.AddComponent<BoxCollider>(); bc.size = new Vector3(0.6f, 0.4f, 0.6f); bc.isTrigger = true;
                var ex = new GameObject("Salida"); ex.transform.SetParent(sg.transform, false); ex.transform.localPosition = new Vector3(0, 0.1f, -1.1f);
                var vs = st.AddComponent<VRC.SDK3.Components.VRCStation>(); vs.stationEnterPlayerLocation = st.transform; vs.stationExitPlayerLocation = ex.transform; vs.seated = true; vs.PlayerMobility = VRC.SDKBase.VRCStation.Mobility.Immobilize;
                var bs = UdonSharpUndo.AddComponent<BMSeat>(st); UdonSharpEditorUtility.CopyProxyToUdon(bs);
            }
            var btn = new GameObject("Boton_Ascensor"); btn.transform.SetParent(cab.transform, false); btn.transform.localPosition = new Vector3(0, 0, 0);
            P(PrimitiveType.Cylinder, btn.transform, "Pedestal", new Vector3(0, 0.55f, 0), new Vector3(0.5f, 0.55f, 0.5f), dark); P(PrimitiveType.Cylinder, btn.transform, "Tapa", new Vector3(0, 1.12f, 0), new Vector3(0.7f, 0.02f, 0.7f), gold);
            var bcc = btn.AddComponent<BoxCollider>(); bcc.center = new Vector3(0, 0.6f, 0); bcc.size = new Vector3(0.75f, 1.2f, 0.75f);
            var lbs = new List<TextMeshPro>(); TextMeshPro lab = null;
            foreach (float ry in new[] { 0f, 180f }) { var l = Txt(btn.transform, "", new Vector3(0, 1.75f, 0), new Vector2(2.4f, 0.7f), 1.6f, new Vector3(0, ry, 0)); lab = lab ?? l; lbs.Add(l); }
            var hg = new GameObject("Zumbido"); hg.transform.SetParent(cab.transform, false); var hum = hg.AddComponent<AudioSource>(); hum.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BimboMansion/Audio/Ambience/elevator_loop.wav"); hum.loop = true; hum.playOnAwake = true; hum.volume = 0f; hum.spatialBlend = 1f; hum.minDistance = 8f; hum.maxDistance = 90f; hum.dopplerLevel = 0f; hg.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
            var el = UdonSharpUndo.AddComponent<BMElevator>(btn); el.cabin = cab.transform; el.yBottom = ep.y + 0.3f; el.yTop = ep.y + H; el.label = lab; el.hum = hum;
            var fxg = new GameObject("Efectos"); fxg.transform.SetParent(cab.transform, false); var fxs = fxg.AddComponent<AudioSource>(); fxs.playOnAwake = false; fxs.spatialBlend = 1f; fxs.minDistance = 8f; fxs.maxDistance = 120f; fxs.rolloffMode = AudioRolloffMode.Linear; fxg.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
            el.fx = fxs; el.launchClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BimboMansion/Audio/Cars/rocket_ignite.wav"); el.arriveClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BimboMansion/Audio/Cars/drs.wav");
            var stk = PS(cab.transform, "Estelas", add); stk.transform.localPosition = new Vector3(0, 1.5f, 0);
            var km = stk.main; km.loop = true; km.simulationSpace = ParticleSystemSimulationSpace.Local; km.startSpeed = new ParticleSystem.MinMaxCurve(55f, 95f); km.startLifetime = 0.45f; km.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f); km.maxParticles = 220;
            km.startColor = new ParticleSystem.MinMaxGradient(new Color(0.6f, 2.4f, 3f), new Color(3f, 0.6f, 1.9f));
            var ke = stk.emission; ke.rateOverTime = 0f; var ks = stk.shape; ks.shapeType = ParticleSystemShapeType.Circle; ks.radius = 4.9f; ks.radiusThickness = 0.08f; ks.position = new Vector3(0, 0, -18f);
            var kr = stk.GetComponent<ParticleSystemRenderer>(); kr.renderMode = ParticleSystemRenderMode.Stretch; kr.lengthScale = 6f; kr.velocityScale = 0.05f;
            el.streaks = stk; el.travelSec = 11f; UdonSharpEditorUtility.CopyProxyToUdon(el);
            ((VRC.Udon.UdonBehaviour)UdonSharpEditorUtility.GetBackingUdonBehaviour(el)).interactText = "Subir / bajar";
            // estación espacial acogedora
            var stn = new GameObject("Estacion"); stn.transform.SetParent(orb.transform, false); stn.transform.localPosition = new Vector3(0, H - 0.3f, 0);
            float R = 24f, hole = 5.2f;
            P(PrimitiveType.Cube, stn.transform, "Piso_N", new Vector3(0, 0, (R + hole) * 0.5f), new Vector3(R * 2, 0.4f, R - hole), dark, null, true); P(PrimitiveType.Cube, stn.transform, "Piso_S", new Vector3(0, 0, -(R + hole) * 0.5f), new Vector3(R * 2, 0.4f, R - hole), dark, null, true);
            P(PrimitiveType.Cube, stn.transform, "Piso_E", new Vector3((R + hole) * 0.5f, 0, 0), new Vector3(R - hole, 0.4f, hole * 2), dark, null, true); P(PrimitiveType.Cube, stn.transform, "Piso_O", new Vector3(-(R + hole) * 0.5f, 0, 0), new Vector3(R - hole, 0.4f, hole * 2), dark, null, true);
            foreach (var v in new[] { new Vector4(0, R, R * 2, 0.4f), new Vector4(0, -R, R * 2, 0.4f), new Vector4(R, 0, 0.4f, R * 2), new Vector4(-R, 0, 0.4f, R * 2) })
            {   // baranda de vidrio (con collider alto para no caerse)
                var w = P(PrimitiveType.Cube, stn.transform, "Vidrio", new Vector3(v.x, 2.2f, v.y), new Vector3(v.z, 4f, v.w), glass, null, true);
                P(PrimitiveType.Cube, stn.transform, "Baranda_Neon", new Vector3(v.x, 0.25f, v.y), new Vector3(v.z + 0.05f, 0.06f, v.w + 0.05f), pink);
            }
            P(PrimitiveType.Sphere, stn.transform, "Cupula", new Vector3(0, 0, 0), new Vector3(R * 2.9f, R * 1.5f, R * 2.9f), glass);
            P(PrimitiveType.Cylinder, stn.transform, "Anillo_Ext", new Vector3(0, -0.6f, 0), new Vector3(R * 3.3f, 0.5f, R * 3.3f), white);
            P(PrimitiveType.Cylinder, stn.transform, "Anillo_Luz", new Vector3(0, -0.05f, 0), new Vector3(R * 3.32f, 0.06f, R * 3.32f), cyan);
            for (int i = 0; i < 8; i++)
            {   // rincones acogedores: sillones, mesita y lámpara cálida
                float a = (i + 0.5f) / 8f * Mathf.PI * 2f; var nook = new GameObject("Rincon_" + i); nook.transform.SetParent(stn.transform, false); nook.transform.localPosition = new Vector3(Mathf.Cos(a) * 15f, 0.2f, Mathf.Sin(a) * 15f); nook.transform.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
                P(PrimitiveType.Cube, nook.transform, "Sofa", new Vector3(0, 0.3f, 0), new Vector3(2.6f, 0.45f, 0.9f), cozy, null, true); P(PrimitiveType.Cube, nook.transform, "Sofa_Respaldo", new Vector3(0, 0.75f, -0.45f), new Vector3(2.6f, 0.7f, 0.2f), cozy);
                P(PrimitiveType.Cylinder, nook.transform, "Mesita", new Vector3(0, 0.25f, 1.3f), new Vector3(0.8f, 0.24f, 0.8f), white); P(PrimitiveType.Sphere, nook.transform, "Lampara", new Vector3(1.6f, 1.5f, -0.2f), new Vector3(0.35f, 0.35f, 0.35f), warm); P(PrimitiveType.Cylinder, nook.transform, "Lampara_Pie", new Vector3(1.6f, 0.7f, -0.2f), new Vector3(0.04f, 0.7f, 0.04f), dark);
            }
            Txt(stn.transform, "<color=#FF4FB8>ESTACIÓN ORBITAL BLACKROSE</color>\n<size=60%><color=#3FF3FF>DOLL DYNAMICS · año 2049 · bienvenida a casa</color></size>", new Vector3(0, 5.5f, hole + 0.5f), new Vector2(12f, 2f), 6f, new Vector3(0, 180, 0));
            // la luna con su colonia
            var moon = new GameObject("Luna"); moon.transform.SetParent(orb.transform, false); moon.transform.localPosition = new Vector3(250f, H + 70f, 190f); float MR = 110f;
            P(PrimitiveType.Sphere, moon.transform, "Roca", Vector3.zero, Vector3.one * MR * 2f, moonM);
            var rnd = new System.Random(249); Vector3 toSt = (new Vector3(0, H, 0) - moon.transform.localPosition).normalized;
            for (int i = 0; i < 38; i++)
            {
                var d = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f).normalized; float cr = 8f + (float)rnd.NextDouble() * 26f;
                var c = P(PrimitiveType.Sphere, moon.transform, "Crater_" + i, d * (MR - 0.6f), new Vector3(cr, cr, 2.2f), crater); c.transform.localRotation = Quaternion.LookRotation(d);
            }
            for (int i = 0; i < 14; i++)
            {   // colonia: cúpulas iluminadas del lado que mira a la estación
                var d = (toSt + new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * 0.55f).normalized; float ds = 5f + (float)rnd.NextDouble() * 9f;
                var dome = P(PrimitiveType.Sphere, moon.transform, "Colonia_" + i, d * (MR + 0.2f), Vector3.one * ds, i % 3 == 0 ? pink : (i % 3 == 1 ? cyan : warm));
                var tw = P(PrimitiveType.Cube, moon.transform, "Torre_" + i, d * (MR + ds * 0.6f), new Vector3(0.8f, 0.8f, ds * 1.4f), white); tw.transform.localRotation = Quaternion.LookRotation(d);
            }
            log.Append($"ascensor orbital en {ep.ToString("F0")}, {H:F0} m, estación y luna · ");
            log.Append(BuildOrbital.Upgrade(orb));
        }
        else log.Append("SIN LUGAR PARA EL ASCENSOR");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sky.scene);
        return log.ToString();
    }
}
