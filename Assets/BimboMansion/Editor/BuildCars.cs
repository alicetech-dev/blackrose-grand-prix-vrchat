// BIMBOLAND 2049 — ETAPA B: autos de fórmula, boxes, grilla, semáforo y control de carrera.
// Menú: Bimbo Mansion > Rebuild Cars + Pits. Idempotente: regenera "Cars_v1" y "Race_v1" (y BMTrack).
// Correr DESPUÉS de Track v2 (lee Track/centerline.txt y usa CP_00..11 / DRS_n_*). Después re-hornear (Bake Lighting).
//  · 8 autos (modelo propio Props/Cars/BM_Formula.fbx, hecho con Source/make_formula.py) con libreas de látex por muñeca.
//  · Calle de boxes al oeste de la recta (x ≈ −101), 8 garajes con cartel de neón y el nombre de cada muñeca,
//    muro de boxes, límite de 12 m/s, box = repara 40 %/s y carga 45 %/s (como carrera.js).
//  · Grilla de 8 detrás de la línea, semáforo de 5 luces sobre la línea y tabla de posiciones.
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;

public static partial class BuildCars
{
    const string CarDir = "Assets/BimboMansion/Props/Cars";
    const string MatDir = "Assets/BimboMansion/Props/Cars/Materials";
    const string AudioDir = "Assets/BimboMansion/Audio/Cars";
    const string ScriptDir = "Assets/BimboMansion/Scripts";
    const float LaneX = -101f, LaneW = 7f;

    // nombre, cuerpo (látex), acento (neón)
    static readonly (string name, string body, string accent)[] Dolls =
    {
        ("Vale Gloss",   "#0A0A0E", "#FF4FB8"),
        ("Kandi Pout",   "#FF2EA6", "#3FF3FF"),
        ("Roxy Vinyl",   "#B0102E", "#FF8FC0"),
        ("Gigi Diamond", "#2A0A55", "#FFD040"),
        ("Nova Plastic", "#06100E", "#40FFB0"),
        ("Cherry Lips",  "#4A0018", "#FF2F6A"),
        ("Daisy Sugar",  "#1430E0", "#FFE040"),
        ("Rosie Blackrose", "#8A00E0", "#FF4FB8"),
    };

    [MenuItem("Bimbo Mansion/Rebuild Cars + Pits")]
    public static void Menu() { Debug.Log(Build()); }

    public static string Build()
    {
        var log = new System.Text.StringBuilder("[Cars] ");
        EnsureTMP();
        EnsurePrograms();
        foreach (var n in new[] { "Cars_v1", "Race_v1" }) { var o = GameObject.Find(n); if (o != null) Object.DestroyImmediate(o); }
        var carsRoot = new GameObject("Cars_v1");
        var raceRoot = new GameObject("Race_v1");

        // ---- datos de pista ----
        var trackGo = new GameObject("Track_Data"); trackGo.transform.SetParent(raceRoot.transform);
        var track = UdonSharpUndo.AddComponent<BMTrack>(trackGo);
        var lines = System.IO.File.ReadAllLines("Assets/BimboMansion/Track/centerline.txt");
        var pts = new List<Vector3>(); var dirs = new List<Vector3>(); var wid = new List<float>();
        for (int i = 0; i < lines.Length; i += 4)
        {
            var f = lines[i].Split(' '); if (f.Length < 6) continue;
            float F(int k) => float.Parse(f[k], CultureInfo.InvariantCulture);
            pts.Add(new Vector3(F(0), F(1), F(2))); dirs.Add(new Vector3(F(3), 0, F(4)).normalized); wid.Add(F(5));
        }
        // largo de arco del eje (2D, igual que BuildTrack y BuildRacingLine) para cada muestra de 4 m
        var arcAll = new List<float>(); float accS = 0f; Vector3 prevP = Vector3.zero;
        for (int i = 0; i < lines.Length; i++)
        {
            var f = lines[i].Split(' '); if (f.Length < 6) continue;
            var q = new Vector3(float.Parse(f[0], CultureInfo.InvariantCulture), 0, float.Parse(f[2], CultureInfo.InvariantCulture));
            if (arcAll.Count > 0) accS += Vector3.Distance(q, prevP); prevP = q; arcAll.Add(accS);
        }
        var arc = new List<float>(); for (int i = 0; i < arcAll.Count; i += 4) arc.Add(arcAll[i]);
        track.pts = pts.ToArray(); track.dirs = dirs.ToArray(); track.widths = wid.ToArray();
        track.arc = arc.ToArray();
        var rl = BuildRacingLine.Build(raceRoot.transform);
        track.lapLength = rl.L;
        log.Append(rl.log).Append(" · ");
        UdonSharpEditorUtility.CopyProxyToUdon(track);
        log.Append($"pista {pts.Count} muestras · ");

        // ---- materiales ----
        BuildExterior.EnsureDir(MatDir);
        var black = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Interior/M_BlackLacquer.mat");
        var chrome = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Interior/M_Chrome.mat");
        var pink = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Interior/Neon_Pink.mat");
        var cyan = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Interior/Neon_Cyan.mat");
        var asph = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Track_Asphalt.mat");
        var carbon = Mat("Car_Carbon", "#0B0B0F", 0.35f, 0.75f, null);
        var tire = Mat("Car_Tire", "#121214", 0f, 0.25f, null);
        var red = Mat("Light_Red", "#200000", 0f, 0.5f, new Color(1f, 0.05f, 0.08f) * 6f);
        var green = Mat("Light_Green", "#002000", 0f, 0.5f, new Color(0.1f, 1f, 0.35f) * 6f);
        var off = Mat("Light_Off", "#100406", 0.2f, 0.85f, null);

        // ---- calle de boxes ----
        var pits = new GameObject("Pits"); pits.transform.SetParent(raceRoot.transform);
        var lanePts = new[] { new Vector3(-108f, 0, -43.5f), new Vector3(-104.5f, 0, -39f), new Vector3(-101.8f, 0, -32f), new Vector3(LaneX, 0, -24f),
                              new Vector3(LaneX, 0, 38f), new Vector3(-99.5f, 0, 44f), new Vector3(-95f, 0, 48.2f), new Vector3(-90f, 0, 49.6f) };
        var lane = Ribbon("Pit_Lane", Smooth(lanePts, 6), LaneW, 0.27f, asph, pits.transform);
        // borde LED de la calle de boxes (cian, como la pista)
        var laneEdge = Ribbon("Pit_LaneEdge", Smooth(lanePts, 6), LaneW + 0.3f, 0.268f, cyan, pits.transform, false);
        laneEdge.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var laneTrig = Trigger("PitLane", new Vector3(LaneX, 1.5f, 7f), new Vector3(LaneW, 3f, 62f), pits.transform);
        // muro de boxes con filo neón
        Cube("Pit_Wall", new Vector3(-96f, 0.7f, 5f), new Vector3(0.4f, 0.9f, 66f), black, pits.transform, true);
        Cube("Pit_WallNeon", new Vector3(-96f, 1.16f, 5f), new Vector3(0.42f, 0.04f, 66f), cyan, pits.transform, false);

        var boxes = new List<Collider>(); var homes = new List<(Vector3, Quaternion)>();
        for (int k = 0; k < 8; k++)
        {
            float z = -20f + 8f * k;
            var g = new GameObject("Garage_" + k + "_" + Dolls[k].name.Replace(" ", "")); g.transform.SetParent(pits.transform);
            var acc = Mat("Neon_" + Dolls[k].name.Replace(" ", ""), "#000000", 0f, 0.5f, Hex(Dolls[k].accent) * 4f);
            Cube("Pit_Garage_Floor", new Vector3(-109f, 0.17f, z), new Vector3(9f, 0.2f, 7.6f), black, g.transform, true);
            Cube("Pit_Garage_Back", new Vector3(-113.6f, 2.2f, z), new Vector3(0.3f, 4.4f, 7.6f), black, g.transform, true);
            Cube("Pit_Garage_Roof", new Vector3(-109f, 4.5f, z), new Vector3(9.4f, 0.25f, 7.9f), black, g.transform, true);
            Cube("Pit_Garage_Side", new Vector3(-109f, 2.2f, z - 3.85f), new Vector3(9f, 4.4f, 0.15f), black, g.transform, true);
            Cube("Pit_Garage_Neon", new Vector3(-104.6f, 4.3f, z), new Vector3(0.1f, 0.08f, 7.6f), acc, g.transform, false);
            Cube("Pit_Garage_NeonFloor", new Vector3(-104.7f, 0.28f, z), new Vector3(0.12f, 0.03f, 7.4f), acc, g.transform, false);
            var lg = new GameObject("Luz"); lg.transform.SetParent(g.transform); lg.transform.position = new Vector3(-108f, 4.2f, z);
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 9f; l.intensity = 2.5f; l.color = Hex(Dolls[k].accent); l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.None;
            // cartel con el nombre (mirando a la calle de boxes)
            var sign = Text3D("Cartel", Dolls[k].name.ToUpper(), new Vector3(-104.4f, 3.7f, z), Quaternion.Euler(0, -90, 0), 0.9f, Hex(Dolls[k].accent), g.transform, new Vector2(7.2f, 1f));
            // box en la calle: marca de neón + trigger
            Cube("Box_Marca", new Vector3(LaneX - 1.6f, 0.285f, z), new Vector3(3.2f, 0.01f, 5.6f), acc, g.transform, false).GetComponent<Renderer>().enabled = false;
            BoxOutline(g.transform, new Vector3(LaneX - 1.6f, 0.285f, z), 2.8f, 5.6f, acc);
            boxes.Add(Trigger("PitBox_" + k, new Vector3(LaneX - 1.6f, 1.2f, z), new Vector3(3.2f, 2.4f, 5.6f), g.transform));
            homes.Add((new Vector3(LaneX - 1.6f, 0.75f, z), Quaternion.identity));
        }
        log.Append("boxes: calle + 8 garajes · ");

        // ---- línea, grilla, semáforo ----
        var cp0 = GameObject.Find("CP_00"); var line0 = GameObject.Find("StartFinishLine");
        Vector3 linePos = cp0 != null ? cp0.transform.position : new Vector3(-88, 1.5f, 22);
        float lineZ = linePos.z;
        var grid = new GameObject("Grilla"); grid.transform.SetParent(raceRoot.transform);
        var slots = new List<Transform>();
        for (int k = 0; k < 8; k++)
        {
            var p = new Vector3(-88f + (k % 2 == 0 ? -2.6f : 2.6f), 0.25f, lineZ - 6f - 4.8f * k);
            var s = new GameObject("Grid_" + k); s.transform.SetParent(grid.transform); s.transform.position = p; s.transform.rotation = Quaternion.identity;
            slots.Add(s.transform);
            BoxOutline(grid.transform, p + new Vector3(0, 0.012f, -0.4f), 2.2f, 4.6f, k % 2 == 0 ? pink : cyan, true);
        }
        var gantry = new GameObject("Semaforo"); gantry.transform.SetParent(raceRoot.transform);
        float gz = lineZ + 0.8f;
        foreach (float x in new[] { -95.2f, -80.8f }) Cube("Poste", new Vector3(x, 3.4f, gz), new Vector3(0.45f, 6.8f, 0.45f), chrome, gantry.transform, true);
        Cube("Viga", new Vector3(-88f, 6.6f, gz), new Vector3(14.8f, 0.7f, 0.6f), black, gantry.transform, false);
        Cube("Viga_Neon", new Vector3(-88f, 6.22f, gz - 0.31f), new Vector3(14.8f, 0.05f, 0.03f), pink, gantry.transform, false);
        var reds = new List<GameObject>();
        for (int k = 0; k < 5; k++)
        {
            float x = -92f + 2f * k;
            Cube("Caja_" + k, new Vector3(x, 5.6f, gz - 0.1f), new Vector3(0.8f, 1.4f, 0.4f), black, gantry.transform, false);
            for (int j = 0; j < 2; j++) Sphere("Off", new Vector3(x, 5.95f - j * 0.6f, gz - 0.33f), 0.42f, off, gantry.transform);
            var on = new GameObject("Rojas_" + k); on.transform.SetParent(gantry.transform);
            for (int j = 0; j < 2; j++) Sphere("Roja", new Vector3(x, 5.95f - j * 0.6f, gz - 0.36f), 0.44f, red, on.transform);
            on.SetActive(false); reds.Add(on);
        }
        var greens = new GameObject("Verdes"); greens.transform.SetParent(gantry.transform);
        for (int k = 0; k < 5; k++) Sphere("Verde", new Vector3(-92f + 2f * k, 5.35f, gz - 0.36f), 0.36f, green, greens.transform);
        greens.SetActive(false);
        var board = Text3D("Tabla", "PRÁCTICA LIBRE", new Vector3(-88f, 8.8f, gz - 0.1f), Quaternion.identity, 0.7f, Color.white, gantry.transform, new Vector2(14f, 4.2f));
        board.alignment = TextAlignmentOptions.Top;
        Cube("Tabla_Fondo", new Vector3(-88f, 8.8f, gz + 0.08f), new Vector3(14.6f, 4.4f, 0.1f), black, gantry.transform, false);
        log.Append("grilla de 8 + semáforo · ");

        // ---- panel MOTHER AI con el botón de largada ----
        var panel = new GameObject("Panel_Carrera"); panel.transform.SetParent(raceRoot.transform);
        panel.transform.position = new Vector3(-104.2f, 1.3f, 41.5f); panel.transform.rotation = Quaternion.Euler(0, -90, 0);
        Cube("Marco", panel.transform.position + new Vector3(-0.05f, 0, 0), new Vector3(0.06f, 1.0f, 1.6f), pink, panel.transform, false);
        Cube("Pantalla", panel.transform.position, new Vector3(0.05f, 0.92f, 1.52f), black, panel.transform, false);
        var bc = panel.AddComponent<BoxCollider>(); bc.size = new Vector3(1.6f, 1.0f, 0.2f);
        var ptxt = Text3D("Texto", "MOTHER AI · CARRERA", panel.transform.position + new Vector3(0.05f, 0, 0), Quaternion.Euler(0, -90, 0), 0.16f, new Color(0.25f, 0.95f, 1f), panel.transform, new Vector2(1.4f, 0.8f));
        var race = UdonSharpUndo.AddComponent<BMRace>(panel);
        var beepSrc = panel.AddComponent<AudioSource>(); beepSrc.spatialBlend = 0f; beepSrc.playOnAwake = false; beepSrc.volume = 0.5f;

        // ---- paneles de teletransporte: hall <-> boxes (el spawn está en el hall, los boxes a ~100 m) ----
        var tpBoxes = new GameObject("TP_Destino_Boxes"); tpBoxes.transform.SetParent(raceRoot.transform);
        tpBoxes.transform.SetPositionAndRotation(new Vector3(-99.5f, 0.3f, -26f), Quaternion.Euler(0, 0, 0));
        var tpCasa = new GameObject("TP_Destino_Casa"); tpCasa.transform.SetParent(raceRoot.transform);
        var spawn = GameObject.Find("Spawn"); tpCasa.transform.SetPositionAndRotation(spawn != null ? spawn.transform.position : new Vector3(0, 0.15f, 29f), spawn != null ? spawn.transform.rotation : Quaternion.identity);
        TeleportPanel("Panel_IrABoxes", new Vector3(2.6f, 1.3f, 30.5f), Quaternion.Euler(0, 90, 0), "IR A LOS BOXES\n<size=60%>carrera · autos</size>", tpBoxes.transform, pink, black, raceRoot.transform);
        TeleportPanel("Panel_VolverACasa", new Vector3(-97.6f, 1.3f, -26f), Quaternion.Euler(0, 90, 0), "VOLVER A CASA", tpCasa.transform, cyan, black, raceRoot.transform);

        // ---- triggers de la pista ----
        var cps = new List<Collider>(); for (int c = 0; c < 12; c++) { var g = GameObject.Find($"CP_{c:00}"); if (g) { cps.Add(g.GetComponent<Collider>()); var sc = g.transform.localScale; if (sc.x < 24f) g.transform.localScale = new Vector3(sc.x + 14f, 6f, 1.2f); } }   // más anchos: cuentan aunque te abras en la curva
        var dOn = new List<Collider>(); var dOff = new List<Collider>();
        for (int z = 1; z <= 6; z++) { var a = GameObject.Find($"DRS_{z}_Activa"); var b = GameObject.Find($"DRS_{z}_Fin"); if (a && b) { dOn.Add(a.GetComponent<Collider>()); dOff.Add(b.GetComponent<Collider>()); } }
        // CP_00 más ancho: cubre también la calle de boxes (la vuelta cuenta igual si entrás a boxes)
        if (cp0 != null) { var t = cp0.transform; t.position = new Vector3(-94f, t.position.y, t.position.z); t.localScale = new Vector3(30f, t.localScale.y, t.localScale.z); }

        // ---- reverb del túnel (sección 'U' de la pista): el motor retumba ----
        var tun = new GameObject("Tunel_Reverb"); tun.transform.SetParent(raceRoot.transform);
        int nz = 0;
        for (int i = 0; i < lines.Length; i += 12)
        {
            var f = lines[i].Split(' '); if (f.Length < 7 || f[6] != "U") continue;
            var z = new GameObject("Reverb_" + nz++); z.transform.SetParent(tun.transform);
            z.transform.position = new Vector3(float.Parse(f[0], CultureInfo.InvariantCulture), float.Parse(f[1], CultureInfo.InvariantCulture) + 1.5f, float.Parse(f[2], CultureInfo.InvariantCulture));
            var rz = z.AddComponent<AudioReverbZone>(); rz.reverbPreset = AudioReverbPreset.StoneCorridor; rz.minDistance = 6f; rz.maxDistance = 12f;
        }
        log.Append($"{nz} zonas de reverb en el túnel · ");

        // ---- autos ----
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(CarDir + "/BM_Formula.fbx");
        var engineClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/engine_loop.wav");
        var hitClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/hit.wav");
        var drsClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/drs.wav");
        var pm = new PhysicMaterial("BM_CarBody") { dynamicFriction = 0.15f, staticFriction = 0.2f, bounciness = 0.15f, frictionCombine = PhysicMaterialCombine.Minimum, bounceCombine = PhysicMaterialCombine.Maximum };
        var pmPath = CarDir + "/BM_CarBody.physicMaterial"; if (AssetDatabase.LoadAssetAtPath<PhysicMaterial>(pmPath) == null) AssetDatabase.CreateAsset(pm, pmPath); pm = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(pmPath);
        var cars = new List<BMCar>(); var selectors = new List<BMLivery>();
        // cohete Blackrose: llama de metano (azul con núcleo rosa) + brillo del ventilador
        var flameMat = BuildExterior.LoadOrCreate(MatDir + "/Flame_Methane.mat", "Legacy Shaders/Particles/Additive");
        flameMat.mainTexture = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
        flameMat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f)); EditorUtility.SetDirty(flameMat);
        var fanMat = Mat("Fan_Glow", "#000000", 0f, 0.5f, new Color(0.25f, 0.95f, 1f) * 3f);
        var rocketClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/rocket_loop.wav");
        var igniteClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/rocket_ignite.wav");
        var pickupClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/itembox.wav");
        for (int k = 0; k < 8; k++)
        {
            var d = Dolls[k];
            var root = new GameObject("Car_" + k + "_" + d.name.Replace(" ", ""));
            root.transform.SetParent(carsRoot.transform);
            root.transform.SetPositionAndRotation(homes[k].Item1, homes[k].Item2);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx); model.name = "Model";
            model.transform.SetParent(root.transform, false); model.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var body = LiveryMat("Livery_" + d.name.Replace(" ", ""), DefaultLivery[k]);
            var acc = Mat("Neon_" + d.name.Replace(" ", ""), "#000000", 0f, 0.5f, Hex(d.accent) * 4f);
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>())
            {
                var sm = mr.sharedMaterials;
                for (int i = 0; i < sm.Length; i++)
                {
                    string n = sm[i] != null ? sm[i].name : "";
                    sm[i] = n.StartsWith("Body") ? body : n.StartsWith("Accent") ? acc : n.StartsWith("Carbon") ? carbon : n.StartsWith("Halo") || n.StartsWith("Rim") ? chrome : n.StartsWith("Tire") ? tire : sm[i];
                }
                mr.sharedMaterials = sm;
                GameObjectUtility.SetStaticEditorFlags(mr.gameObject, 0);
            }
            // física
            var rb = root.AddComponent<Rigidbody>(); rb.mass = 720f; rb.drag = 0f; rb.angularDrag = 0.4f;
            rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            AddBox(root, new Vector3(0, 0.58f, 0), new Vector3(1.5f, 0.5f, 4.3f), pm);
            AddBox(root, new Vector3(0, 0.27f, 2.3f), new Vector3(1.8f, 0.14f, 0.4f), pm);
            AddBox(root, new Vector3(0, 0.86f, -2.38f), new Vector3(1.05f, 0.36f, 0.4f), pm);
            var os = root.AddComponent<VRCObjectSync>(); os.AllowCollisionOwnershipTransfer = false;
            // asiento
            var seat = new GameObject("Seat"); seat.transform.SetParent(root.transform, false); seat.transform.localPosition = new Vector3(0, 0.30f, 0.15f);
            var exit = new GameObject("Exit"); exit.transform.SetParent(root.transform, false); exit.transform.localPosition = new Vector3(-2.2f, 0.1f, 0f);
            var st = root.AddComponent<VRC.SDK3.Components.VRCStation>();
            st.stationEnterPlayerLocation = seat.transform; st.stationExitPlayerLocation = exit.transform;
            st.PlayerMobility = VRC.SDKBase.VRCStation.Mobility.Immobilize; st.disableStationExit = true; st.seated = true; st.canUseStationFromStation = false;
            // tablero
            var dash = Text3D("Tablero", "", root.transform.TransformPoint(DashLocalPos), root.transform.rotation * Quaternion.Euler(20, 0, 0), DashSize, Color.white, root.transform, DashBox);   // pantalla del volante
            dash.alignment = TextAlignmentOptions.Center;
            // sonido
            var eng = new GameObject("Motor"); eng.transform.SetParent(root.transform, false); eng.transform.localPosition = new Vector3(0, 0.6f, -1.6f);
            var src = eng.AddComponent<AudioSource>(); src.clip = engineClip; src.loop = true; src.playOnAwake = true; src.spatialBlend = 1f;
            src.minDistance = 4f; src.maxDistance = 140f; src.rolloffMode = AudioRolloffMode.Logarithmic; src.dopplerLevel = 0.4f; src.volume = 0f;
            var fxs = root.AddComponent<AudioSource>(); fxs.playOnAwake = false; fxs.spatialBlend = 1f; fxs.minDistance = 3f; fxs.maxDistance = 60f;
            // chispas
            var sp = new GameObject("Chispas"); sp.transform.SetParent(root.transform, false);
            var ps = sp.AddComponent<ParticleSystem>(); var main = ps.main; main.startLifetime = 0.45f; main.startSpeed = 7f; main.startSize = 0.07f;
            main.startColor = new ParticleSystem.MinMaxGradient(Hex(d.accent), new Color(1f, 0.9f, 1f)); main.gravityModifier = 1.2f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 200; main.playOnAwake = false;
            var em = ps.emission; em.rateOverTime = 0f; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.1f;
            var pr = sp.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = acc;
            // toberas del cohete (2) con llama de metano
            var flames = new List<ParticleSystem>();
            foreach (float sx in new[] { -0.32f, 0.32f })
            {
                var noz = GameObject.CreatePrimitive(PrimitiveType.Cylinder); noz.name = "Tobera"; Object.DestroyImmediate(noz.GetComponent<Collider>());
                noz.transform.SetParent(root.transform, false); noz.transform.localPosition = new Vector3(sx, 0.5f, -2.42f);
                noz.transform.localRotation = Quaternion.Euler(90, 0, 0); noz.transform.localScale = new Vector3(0.16f, 0.09f, 0.16f);
                noz.GetComponent<Renderer>().sharedMaterial = chrome;
                var fl = new GameObject("Llama"); fl.transform.SetParent(root.transform, false);
                fl.transform.localPosition = new Vector3(sx, 0.5f, -2.52f); fl.transform.localRotation = Quaternion.LookRotation(Vector3.back);
                var fp = fl.AddComponent<ParticleSystem>(); fp.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var fm = fp.main; fm.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.22f); fm.startSpeed = new ParticleSystem.MinMaxCurve(9f, 14f);
                fm.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.42f); fm.simulationSpace = ParticleSystemSimulationSpace.Local; fm.maxParticles = 120; fm.playOnAwake = false;
                fm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 0.55f, 1f), new Color(1f, 0.35f, 0.8f));
                var fe = fp.emission; fe.rateOverTime = 220f;
                var fs = fp.shape; fs.shapeType = ParticleSystemShapeType.Cone; fs.angle = 6f; fs.radius = 0.05f;
                var col = fp.colorOverLifetime; col.enabled = true;
                var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 1f), 0f), new GradientColorKey(new Color(0.25f, 0.5f, 1f), 0.35f), new GradientColorKey(new Color(0.6f, 0.1f, 0.9f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var sz = fp.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.4f));
                fl.GetComponent<ParticleSystemRenderer>().sharedMaterial = flameMat;
                flames.Add(fp);
            }
            var glow = GameObject.CreatePrimitive(PrimitiveType.Quad); glow.name = "Ventilador_Brillo"; Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.transform.SetParent(root.transform, false); glow.transform.localPosition = new Vector3(0, 0.06f, -0.1f);
            glow.transform.localRotation = Quaternion.Euler(90, 0, 0); glow.transform.localScale = new Vector3(1.3f, 3.6f, 1f);
            glow.GetComponent<Renderer>().sharedMaterial = fanMat; glow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow.SetActive(false);
            var rsrc = new GameObject("Cohete_Audio"); rsrc.transform.SetParent(root.transform, false); rsrc.transform.localPosition = new Vector3(0, 0.5f, -2.5f);
            var ras = rsrc.AddComponent<AudioSource>(); ras.clip = rocketClip; ras.loop = true; ras.playOnAwake = false; ras.spatialBlend = 1f;
            ras.minDistance = 5f; ras.maxDistance = 160f; ras.rolloffMode = AudioRolloffMode.Logarithmic; ras.volume = 0f; ras.dopplerLevel = 0.4f;
            // script
            var car = UdonSharpUndo.AddComponent<BMCar>(root);
            // livery: caja local de la carrocería para proyectar la bandera; número y nick pegados a la carrocería
            var bodyMf = model.transform.Find("Body").GetComponent<MeshFilter>();
            var bb = bodyMf.sharedMesh.bounds; body.SetVector("_BoxMin", bb.min); body.SetVector("_BoxMax", bb.max); EditorUtility.SetDirty(body);
            var (nums, nicks) = CarDecals(root.transform, bodyMf, k + 1, d.name);
            var sel = LiverySelector(pits.transform, k, homes[k].Item1, pink, cyan, black);
            sel.livery = DefaultLivery[k]; sel.number = k + 1; UdonSharpEditorUtility.CopyProxyToUdon(sel);
            selectors.Add(sel);
            car.flames = flames.ToArray(); car.fanGlow = glow; car.rocketSrc = ras; car.igniteClip = igniteClip; car.pickupClip = pickupClip;
            car.dollName = d.name; car.slot = k; car.track = track; car.station = st; car.seat = seat.transform;
            car.wheels = new[] { model.transform.Find("Wheel_FL"), model.transform.Find("Wheel_FR"), model.transform.Find("Wheel_RL"), model.transform.Find("Wheel_RR") };
            car.steeringWheel = model.transform.Find("SteeringWheel"); car.rearFlap = model.transform.Find("RearFlap");
            car.engine = src; car.fx = fxs; car.hitClip = hitClip; car.drsClip = drsClip; car.sparks = ps; car.dash = dash; car.dashT = dash.transform;
            cars.Add(car);
        }
        for (int i = 0; i < cars.Count; i++)
        {
            var c = cars[i]; c.race = race; c.liveryCtl = selectors[i];
            c.liveryMat = c.transform.Find("Model/Body").GetComponent<MeshRenderer>().sharedMaterials[0];
            c.numberTexts = new List<TextMeshPro>(c.transform.Find("Calcos").Find("Numeros").GetComponentsInChildren<TextMeshPro>()).ToArray();
            c.nickTexts = new List<TextMeshPro>(c.transform.Find("Calcos").Find("Nicks").GetComponentsInChildren<TextMeshPro>()).ToArray();
            UdonSharpEditorUtility.CopyProxyToUdon(c);
        }
        log.Append($"{LiveryNames().Count} liveries (colores, diversidad, países) con selector y número en cada garaje · ");
        race.cps = cps.ToArray(); race.drsOn = dOn.ToArray(); race.drsOff = dOff.ToArray(); race.pitLane = laneTrig; race.pitBoxes = boxes.ToArray();
        race.gridSlots = slots.ToArray(); race.cars = cars.ToArray(); race.redLights = reds.ToArray(); race.greenLights = greens;
        race.board = board; race.panelText = ptxt; race.beep = beepSrc;
        race.beepLow = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/beep_low.wav"); race.beepGo = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/beep_go.wav"); race.fanfare = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/fanfare.wav");
        UdonSharpEditorUtility.CopyProxyToUdon(race);
        log.Append($"{cars.Count} autos · {cps.Count} checkpoints · {dOn.Count} zonas DRS · ");
        log.Append(BuildItemBoxes(raceRoot.transform, pts, dirs, wid, cyan, pickupClip)).Append(" · ");
        log.Append(BuildExtras(race)).Append(" · ");   // mapa/HUD, rivales IA y señales de boxes

        // estáticos para el horneado (todo menos los autos)
        foreach (var mr in raceRoot.GetComponentsInChildren<MeshRenderer>(true))
            if (mr.GetComponent<TextMeshPro>() == null && mr.GetComponentInParent<BMItemBox>() == null) GameObjectUtility.SetStaticEditorFlags(mr.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);

        var scene = carsRoot.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        log.Append(" · " + BuildCarVapor.Build());
        return log.ToString();
    }

    // ---- cajas "?" del cohete Blackrose: filas de 4 a lo ancho de la pista, en tramos rectos ----
    static string BuildItemBoxes(Transform parent, List<Vector3> pts, List<Vector3> dirs, List<float> wid, Material neon, AudioClip clip)
    {
        var root = new GameObject("CajasCohete"); root.transform.SetParent(parent);
        var holo = BuildExterior.LoadOrCreate(MatDir + "/ItemBox_Holo.mat", "Standard");
        holo.color = new Color(1f, 0.31f, 0.72f, 0.38f); holo.SetFloat("_Mode", 3); holo.SetFloat("_Metallic", 0.2f); holo.SetFloat("_Glossiness", 0.95f);
        holo.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One); holo.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); holo.SetInt("_ZWrite", 0);
        holo.DisableKeyword("_ALPHATEST_ON"); holo.DisableKeyword("_ALPHABLEND_ON"); holo.EnableKeyword("_ALPHAPREMULTIPLY_ON"); holo.renderQueue = 3000;
        holo.EnableKeyword("_EMISSION"); holo.SetColor("_EmissionColor", new Color(1f, 0.25f, 0.7f) * 0.9f); holo.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        EditorUtility.SetDirty(holo);
        int n = pts.Count; var rows = new List<int>();
        foreach (float frac in new[] { 0.17f, 0.41f, 0.63f, 0.86f })
        {
            int c = Mathf.RoundToInt(frac * n), best = c; float bk = float.MaxValue;
            for (int o = -12; o <= 12; o++)
            {   // la muestra más recta cerca (curvatura = cambio de dirección en ±12 m)
                int i = ((c + o) % n + n) % n;
                float k = Vector3.Angle(dirs[(i - 3 + n) % n], dirs[(i + 3) % n]);
                if (k < bk) { bk = k; best = i; }
            }
            rows.Add(best);
        }
        int count = 0;
        for (int r = 0; r < rows.Count; r++)
        {
            int i = rows[r]; Vector3 t = dirs[i], right = new Vector3(t.z, 0, -t.x); float w = wid[i];
            for (int b = 0; b < 4; b++)
            {
                float lat = (b - 1.5f) * Mathf.Min(2.6f, (w - 2f) / 4f);
                var box = new GameObject($"Caja_{r}_{b}"); box.transform.SetParent(root.transform);
                box.transform.SetPositionAndRotation(pts[i] + right * lat + Vector3.up * 0.95f, Quaternion.LookRotation(t));
                var trig = box.AddComponent<BoxCollider>(); trig.isTrigger = true; trig.size = new Vector3(1.7f, 1.8f, 1.7f);
                box.layer = 2;   // ignore raycast: las ruedas no la pisan
                var vis = new GameObject("Holo"); vis.transform.SetParent(box.transform, false);
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.name = "Cristal"; Object.DestroyImmediate(cube.GetComponent<Collider>());
                cube.transform.SetParent(vis.transform, false); cube.transform.localScale = Vector3.one * 0.9f; cube.GetComponent<Renderer>().sharedMaterial = holo;
                cube.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // 12 aristas de neón
                for (int e = 0; e < 12; e++)
                {
                    int ax = e / 4; float sa = (e & 1) == 0 ? -0.45f : 0.45f, sb = (e & 2) == 0 ? -0.45f : 0.45f;
                    var ed = GameObject.CreatePrimitive(PrimitiveType.Cube); ed.name = "Arista"; Object.DestroyImmediate(ed.GetComponent<Collider>());
                    ed.transform.SetParent(vis.transform, false);
                    ed.transform.localPosition = ax == 0 ? new Vector3(0, sa, sb) : ax == 1 ? new Vector3(sa, 0, sb) : new Vector3(sa, sb, 0);
                    ed.transform.localScale = ax == 0 ? new Vector3(0.94f, 0.045f, 0.045f) : ax == 1 ? new Vector3(0.045f, 0.94f, 0.045f) : new Vector3(0.045f, 0.045f, 0.94f);
                    ed.GetComponent<Renderer>().sharedMaterial = neon; ed.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                // "?" en las 4 caras
                for (int f = 0; f < 4; f++)
                {
                    var q = Quaternion.Euler(0, f * 90, 0);
                    var tx = Text3D("Signo", "?", Vector3.zero, Quaternion.identity, 0.7f, new Color(1f, 0.95f, 1f), vis.transform, new Vector2(0.9f, 0.9f));
                    tx.transform.localPosition = q * new Vector3(0, -0.02f, -0.462f); tx.transform.localRotation = q;
                    tx.fontStyle = FontStyles.Bold; tx.text = "<color=#FFF2FF>?</color>";
                }
                var src = box.AddComponent<AudioSource>(); src.clip = clip; src.playOnAwake = false; src.spatialBlend = 1f; src.minDistance = 4f; src.maxDistance = 50f; src.volume = 0.6f;
                var ib = UdonSharpUndo.AddComponent<BMItemBox>(box); ib.visual = vis.transform; ib.sfx = src; ib.phase = r * 1.3f + b * 0.6f;
                UdonSharpEditorUtility.CopyProxyToUdon(ib);
                count++;
            }
        }
        return $"{count} cajas cohete en {rows.Count} filas (muestras {string.Join(",", rows)})";
    }

    // ---------------- liveries ----------------
    const string LiveryDir = "Assets/BimboMansion/Props/Cars/Liveries";
    // livery inicial de cada muñeca (índices del atlas: 0 rosa, 1 negro, 4 violeta, 6 rojo, 8 Blackrose rayas, 9 synthwave,
    // 10 orgullo, 12 trans, 13 bisexual)
    static readonly int[] DefaultLivery = { 8, 0, 6, 4, 10, 13, 12, 9 };

    static List<(string cat, string name)> LiveryNames()
    {
        var l = new List<(string, string)>();
        foreach (var line in System.IO.File.ReadAllLines(LiveryDir + "/flags.txt")) { var f = line.Split('|'); if (f.Length == 2) l.Add((f[0], f[1])); }
        return l;
    }

    static Material LiveryMat(string name, int flag)
    {
        string tp = LiveryDir + "/flags_atlas.png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(tp);
        if (ti != null && (ti.mipmapEnabled || ti.wrapMode != TextureWrapMode.Clamp || ti.maxTextureSize != 2048))
        { ti.mipmapEnabled = false; ti.wrapMode = TextureWrapMode.Clamp; ti.filterMode = FilterMode.Bilinear; ti.maxTextureSize = 2048; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport(); }
        var m = BuildExterior.LoadOrCreate(MatDir + "/" + name + ".mat", "BimboMansion/CarLivery");
        if (m.shader.name != "BimboMansion/CarLivery") m.shader = Shader.Find("BimboMansion/CarLivery");
        m.SetTexture("_Atlas", AssetDatabase.LoadAssetAtPath<Texture2D>(tp)); m.SetFloat("_Flag", flag);
        m.SetFloat("_Glossiness", 0.93f); m.SetFloat("_Metallic", 0.2f); m.SetFloat("_Emit", 0.06f);
        EditorUtility.SetDirty(m); return m;
    }

    static Material OutlineFontMat()
    {
        string p = MatDir + "/TMP_Calco_Contorno.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(TMP_Settings.defaultFontAsset.material); AssetDatabase.CreateAsset(m, p); }
        m.EnableKeyword("OUTLINE_ON");
        m.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f); m.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.02f, 0f, 0.03f));
        m.SetFloat(ShaderUtilities.ID_FaceDilate, 0.15f);
        EditorUtility.SetDirty(m); return m;
    }

    // número y nick: se buscan los puntos de la carrocería con rayos (collider temporal) y se pegan los textos 1,5 cm afuera
    static (List<TextMeshPro>, List<TextMeshPro>) CarDecals(Transform car, MeshFilter body, int number, string doll)
    {
        var fontM = OutlineFontMat();
        var calcos = new GameObject("Calcos"); calcos.transform.SetParent(car, false);
        var numsG = new GameObject("Numeros"); numsG.transform.SetParent(calcos.transform, false);
        var nickG = new GameObject("Nicks"); nickG.transform.SetParent(calcos.transform, false);
        var rbody = car.GetComponent<Rigidbody>(); bool wasKin = rbody != null && rbody.isKinematic;
        if (rbody != null) rbody.isKinematic = true;                 // un MeshCollider cóncavo no funciona en un Rigidbody dinámico
        var mc = body.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = body.sharedMesh;
        Physics.SyncTransforms();
        var nums = new List<TextMeshPro>(); var nicks = new List<TextMeshPro>();
        TextMeshPro Decal(Transform parent, string nm, Vector3 originL, Vector3 dirL, Vector2 box, string text, float lift = 0.015f)
        {
            var o = car.TransformPoint(originL); var dir = car.TransformDirection(dirL);
            if (!mc.Raycast(new Ray(o, dir), out var hit, 5f)) return null;
            var g = new GameObject(nm); g.transform.SetParent(parent, false);
            var nL = car.InverseTransformDirection(hit.normal);
            // el texto se lee desde -Z local: su +Z apunta hacia adentro de la carrocería
            Vector3 upL = Mathf.Abs(nL.y) > 0.7f ? (originL.z >= 0 ? Vector3.back : Vector3.forward) : Vector3.up;
            g.transform.localRotation = Quaternion.LookRotation(-nL, upL);
            g.transform.localPosition = car.InverseTransformPoint(hit.point) + nL * lift;
            var t = g.AddComponent<TextMeshPro>(); t.text = text; t.fontSharedMaterial = fontM; t.color = Color.white;
            t.alignment = TextAlignmentOptions.Center; t.enableWordWrapping = false; t.enableAutoSizing = true; t.fontSizeMin = 0.5f; t.fontSizeMax = 6f;
            t.rectTransform.sizeDelta = box; t.fontStyle = FontStyles.Bold | FontStyles.Italic;
            return t;
        }
        string side = "<size=150%><b>" + number + "</b></size>  " + doll.ToUpper();
        foreach (int sx in new[] { 1, -1 })
        {
            var t = Decal(nickG.transform, sx > 0 ? "Costado_Der" : "Costado_Izq", new Vector3(sx * 2f, 0.55f, -0.5f), new Vector3(-sx, 0, 0), new Vector2(2.7f, 0.46f), side, 0.07f);
            if (t != null) nicks.Add(t);
        }
        var nose = Decal(numsG.transform, "Trompa", new Vector3(0, 2f, 1.75f), Vector3.down, new Vector2(0.5f, 0.32f), number.ToString()); if (nose != null) nums.Add(nose);
        var wing = Decal(nickG.transform, "Aleron_Atras", new Vector3(0, 0.93f, -4f), Vector3.forward, new Vector2(1.0f, 0.12f), side); if (wing != null) nicks.Add(wing);
        var top = Decal(numsG.transform, "Capo", new Vector3(0, 2f, -1.2f), Vector3.down, new Vector2(0.55f, 0.45f), number.ToString()); if (top != null) nums.Add(top);
        Object.DestroyImmediate(mc);
        if (rbody != null) rbody.isKinematic = wasKin;
        foreach (var r in calcos.GetComponentsInChildren<MeshRenderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0); }
        return (nums, nicks);
    }

    // selector en la columna del garaje, al lado del auto, mirando a la calle de boxes (alcanzable parada o desde el asiento)
    static BMLivery LiverySelector(Transform pits, int k, Vector3 carHome, Material frame, Material accent, Material bg)
    {
        var names = LiveryNames();
        var g = new GameObject("Selector_Livery_" + k); g.transform.SetParent(pits);
        g.transform.SetPositionAndRotation(new Vector3(-104.75f, 1.35f, carHome.z + 2.75f), Quaternion.Euler(0, -90, 0));
        Cube("Marco", g.transform.TransformPoint(new Vector3(0, 0, 0.03f)), new Vector3(1.25f, 0.95f, 0.04f), frame, g.transform, false).transform.rotation = g.transform.rotation;
        Cube("Fondo", g.transform.TransformPoint(new Vector3(0, 0, 0.0f)), new Vector3(1.19f, 0.89f, 0.03f), bg, g.transform, false).transform.rotation = g.transform.rotation;
        var label = Text3D("Texto", "", g.transform.TransformPoint(new Vector3(0, 0.17f, -0.03f)), g.transform.rotation, 0.09f, Color.white, g.transform, new Vector2(1.1f, 0.45f));
        var head = Text3D("Titulo", "<color=#3FF3FF>LIVERY</color>", g.transform.TransformPoint(new Vector3(0, 0.4f, -0.03f)), g.transform.rotation, 0.06f, Color.white, g.transform, new Vector2(1.1f, 0.1f));
        var pole = Cube("Pie", new Vector3(-104.75f, 0.45f, carHome.z + 2.75f), new Vector3(0.08f, 0.9f, 0.08f), frame, g.transform, false);
        var sel = UdonSharpUndo.AddComponent<BMLivery>(g);
        sel.names = names.ConvertAll(x => x.name).ToArray(); sel.categories = names.ConvertAll(x => x.cat).ToArray(); sel.label = label;
        var btns = new (string txt, int act, Vector2 pos)[] { ("«", 0, new Vector2(-0.42f, -0.17f)), ("»", 1, new Vector2(0.42f, -0.17f)), ("CATEGORÍA", 2, new Vector2(0f, -0.17f)),
                                                              ("N° -", 3, new Vector2(-0.3f, -0.36f)), ("N° +", 4, new Vector2(0.3f, -0.36f)) };
        foreach (var b in btns)
        {
            var bg2 = new GameObject("Boton_" + b.act); bg2.transform.SetParent(g.transform, false); bg2.transform.localPosition = new Vector3(b.pos.x, b.pos.y, -0.03f);
            float w = b.act == 2 ? 0.44f : 0.3f;
            var pl = GameObject.CreatePrimitive(PrimitiveType.Cube); pl.name = "Placa"; Object.DestroyImmediate(pl.GetComponent<Collider>());
            pl.transform.SetParent(bg2.transform, false); pl.transform.localScale = new Vector3(w, 0.15f, 0.025f); pl.GetComponent<Renderer>().sharedMaterial = accent;
            var tx = new GameObject("T"); tx.transform.SetParent(bg2.transform, false); tx.transform.localPosition = new Vector3(0, 0, -0.016f);
            var tm = tx.AddComponent<TextMeshPro>(); tm.text = b.txt; tm.fontSize = 0.7f; tm.color = new Color(0.03f, 0f, 0.05f); tm.alignment = TextAlignmentOptions.Center;
            tm.rectTransform.sizeDelta = new Vector2(w, 0.14f); tm.enableWordWrapping = false; tm.fontStyle = FontStyles.Bold;
            var bc = bg2.AddComponent<BoxCollider>(); bc.size = new Vector3(w, 0.15f, 0.06f);
            var lb = UdonSharpUndo.AddComponent<BMLiveryButton>(bg2); lb.selector = sel; lb.action = b.act; UdonSharpEditorUtility.CopyProxyToUdon(lb);
            var ub = bg2.GetComponent<VRC.Udon.UdonBehaviour>(); if (ub != null) ub.proximity = 4f;
        }
        return sel;
    }

    static void TeleportPanel(string name, Vector3 pos, Quaternion rot, string label, Transform target, Material frame, Material bg, Transform parent)
    {
        var p = new GameObject(name); p.transform.SetParent(parent); p.transform.SetPositionAndRotation(pos, rot);
        var f = GameObject.CreatePrimitive(PrimitiveType.Cube); f.name = "Marco"; f.transform.SetParent(p.transform, false); f.transform.localScale = new Vector3(1.1f, 0.62f, 0.04f); f.GetComponent<Renderer>().sharedMaterial = frame; Object.DestroyImmediate(f.GetComponent<Collider>());
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.name = "Pantalla"; b.transform.SetParent(p.transform, false); b.transform.localPosition = new Vector3(0, 0, -0.012f); b.transform.localScale = new Vector3(1.04f, 0.56f, 0.03f); b.GetComponent<Renderer>().sharedMaterial = bg; Object.DestroyImmediate(b.GetComponent<Collider>());
        var t = new GameObject("Texto"); t.transform.SetParent(p.transform, false); t.transform.localPosition = new Vector3(0, 0, -0.03f);
        var tm = t.AddComponent<TextMeshPro>(); tm.text = "<color=#FF4FB8>MOTHER AI</color>\n" + label; tm.fontSize = 1.6f; tm.alignment = TextAlignmentOptions.Center; tm.color = new Color(0.25f, 0.95f, 1f); tm.rectTransform.sizeDelta = new Vector2(1f, 0.5f); tm.enableWordWrapping = false;
        var bc = p.AddComponent<BoxCollider>(); bc.size = new Vector3(1.1f, 0.62f, 0.1f);
        var tp = UdonSharpUndo.AddComponent<BMTeleport>(p); tp.target = target; UdonSharpEditorUtility.CopyProxyToUdon(tp);
    }

    // ---------------- helpers ----------------
    static void EnsureTMP()
    {
        if (System.IO.File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset")) return;
        TMP_PackageResourceImporter.ImportResources(true, false, false);   // asíncrono: volver a correr el menú cuando termine
        throw new System.Exception("Importando TMP Essential Resources: volvé a correr Rebuild Cars + Pits cuando termine.");
    }

    static void EnsurePrograms()
    {
        foreach (var n in new[] { "BMTrack", "BMCar", "BMRace", "BMTeleport", "BMItemBox", "BMLivery", "BMLiveryButton", "BMMiniMap", "BMBotButton" })
        {
            string ap = ScriptDir + "/" + n + ".asset";
            if (AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(ap) != null) continue;
            var pa = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            pa.sourceCsScript = AssetDatabase.LoadAssetAtPath<MonoScript>(ScriptDir + "/" + n + ".cs");
            AssetDatabase.CreateAsset(pa, ap);
        }
        AssetDatabase.SaveAssets();
        UdonSharpProgramAsset.CompileAllCsPrograms(true);
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    static Material Mat(string name, string hex, float metal, float smooth, Color? emit)
    {
        var m = BuildExterior.LoadOrCreate(MatDir + "/" + name + ".mat", "Standard");
        m.color = Hex(hex); m.SetFloat("_Metallic", metal); m.SetFloat("_Glossiness", smooth);
        if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }
        else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m); return m;
    }

    static GameObject Cube(string name, Vector3 pos, Vector3 size, Material m, Transform parent, bool collider)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(parent, true);
        g.transform.position = pos; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static void Sphere(string name, Vector3 pos, float d, Material m, Transform parent)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = name; g.transform.SetParent(parent, true);
        g.transform.position = pos; g.transform.localScale = new Vector3(d, d, d * 0.35f); g.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(g.GetComponent<Collider>());
    }

    static Collider Trigger(string name, Vector3 pos, Vector3 size, Transform parent)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, true); g.transform.position = pos;
        var b = g.AddComponent<BoxCollider>(); b.size = size; b.isTrigger = true; return b;
    }

    static void AddBox(GameObject g, Vector3 c, Vector3 s, PhysicMaterial pm) { var b = g.AddComponent<BoxCollider>(); b.center = c; b.size = s; b.sharedMaterial = pm; }

    static void BoxOutline(Transform parent, Vector3 c, float w, float l, Material m, bool open = false)
    {
        float t = 0.08f;
        Cube("Linea", c + new Vector3(-w / 2, 0, 0), new Vector3(t, 0.012f, l), m, parent, false);
        Cube("Linea", c + new Vector3(w / 2, 0, 0), new Vector3(t, 0.012f, l), m, parent, false);
        Cube("Linea", c + new Vector3(0, 0, l / 2), new Vector3(w, 0.012f, t), m, parent, false);
        if (!open) Cube("Linea", c + new Vector3(0, 0, -l / 2), new Vector3(w, 0.012f, t), m, parent, false);
    }

    // HUD en la pantalla del volante (volante en car-local ≈ (0, 0.72, 0.66); cara hacia la piloto)
    public static readonly Vector3 DashLocalPos = new Vector3(0f, 0.73f, 0.635f);
    public const float DashSize = 0.024f; public static readonly Vector2 DashBox = new Vector2(0.36f, 0.16f);

    static TextMeshPro Text3D(string name, string text, Vector3 pos, Quaternion rot, float size, Color col, Transform parent, Vector2 box)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, true); g.transform.SetPositionAndRotation(pos, rot);
        var t = g.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = size * 10f; t.color = col; t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta = box; t.enableWordWrapping = false; t.richText = true;
        return t;
    }

    static List<Vector3> Smooth(Vector3[] p, int sub)
    {
        var o = new List<Vector3>();
        for (int i = 0; i < p.Length - 1; i++)
        {
            Vector3 p0 = p[Mathf.Max(0, i - 1)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(p.Length - 1, i + 2)];
            for (int s = 0; s < sub; s++)
            {
                float t = s / (float)sub, t2 = t * t, t3 = t2 * t;
                o.Add(0.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
            }
        }
        o.Add(p[p.Length - 1]); return o;
    }

    // cinta plana (calzada) con faldón hasta el piso, en world space
    static GameObject Ribbon(string name, List<Vector3> pts, float w, float y, Material m, Transform parent, bool collider = true)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); float acc = 0;
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 t = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]); t.y = 0; t.Normalize();
            Vector3 r = new Vector3(t.z, 0, -t.x);
            if (i > 0) acc += (pts[i] - pts[i - 1]).magnitude;
            Vector3 c = new Vector3(pts[i].x, y, pts[i].z);
            v.Add(c - r * w / 2); v.Add(c + r * w / 2); v.Add(c - r * (w / 2 + 0.8f) + Vector3.down * (y - 0.03f)); v.Add(c + r * (w / 2 + 0.8f) + Vector3.down * (y - 0.03f));
            uv.Add(new Vector2(0, acc / 4f)); uv.Add(new Vector2(w / 4f, acc / 4f)); uv.Add(new Vector2(-0.2f, acc / 4f)); uv.Add(new Vector2(w / 4f + 0.2f, acc / 4f));
            if (i == 0) continue;
            int a = (i - 1) * 4, b = i * 4;
            tri.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });             // calzada
            tri.AddRange(new[] { a + 2, b + 2, a, a, b + 2, b });             // faldón izq
            tri.AddRange(new[] { a + 1, b + 1, a + 3, a + 3, b + 1, b + 3 }); // faldón der
        }
        var mesh = new Mesh { name = name }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        BuildExterior.EnsureDir(CarDir + "/Meshes");
        AssetDatabase.CreateAsset(mesh, CarDir + "/Meshes/" + name + ".asset");
        var g = new GameObject(name); g.transform.SetParent(parent, true);
        g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = m;
        if (collider) g.AddComponent<MeshCollider>().sharedMesh = mesh;
        return g;
    }
}
