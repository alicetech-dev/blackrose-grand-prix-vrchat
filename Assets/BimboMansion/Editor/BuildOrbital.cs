// BIMBOLAND 2049 — (pedido 2026-11-12) ascensor orbital v2 sobre Orbital_v1 (lo crea BuildFinale):
//  · cápsula rediseñada: butacas de látex negro con ribete rosa mirando afuera + consola al alcance (BMElevatorPanel),
//    así se sube/baja sin levantarse; marco negro, aros de neón por segmentos (sin discos que tapen la vista).
//  · estación: piso de mármol con hueco justo para la cápsula (sin rendija para caerse), sala con muebles de Caparea,
//    dos muelles con cartel en vivo y lanzaderas en bucle (BMShuttle) hacia la base lunar y hacia la nave Caparea.
//  · nave Caparea (akimin, licencia: mundo Public OK, no redistribuir assets) reconstruida desde caparea_layout.json
//    (extraído de su SpaceShip.unity), con colisiones de su malla; panel para volver a la estación.
// Idempotente: borra y rehace solo lo suyo. Menú propio o se llama al final de BuildFinale.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static partial class BuildOrbital
{
    const string MatDir = "Assets/BimboMansion/Materials/Theme2049/";
    const string Cap = "Assets/BimboMansion/Imported/SpaceArena/SpaceShip_Caparea/";
    const string Furn = "Assets/BimboMansion/Imported/SpaceArena/Furnitures/";
    const string Layout = "Assets/BimboMansion/Imported/SpaceArena/caparea_layout.json";

    static Material dark, pink, cyan, gold, warm, white, latex, chrome, floorM, panelLight, glass, add, screen;

    [MenuItem("Bimbo Mansion/Rebuild Ascensor Orbital v2 (cápsula, andén, lanzaderas, nave)")]
    public static void Menu()
    {
        var orb = GameObject.Find("Orbital_v1");
        if (orb == null) { Debug.LogError("[Orbital] falta Orbital_v1: corré antes 'Rebuild Finale'"); return; }
        Debug.Log(Upgrade(orb));
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(orb.scene);
    }

    // ------------------------------------------------------------------ helpers
    static Material M(string n) { var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + n + ".mat"); if (m == null) Debug.LogWarning("[Orbital] falta material " + n); return m; }

    static GameObject P(PrimitiveType t, Transform parent, string name, Vector3 lp, Vector3 scale, Material m, Vector3? euler = null, bool collider = false)
    {
        var g = GameObject.CreatePrimitive(t); g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = lp; g.transform.localScale = scale; if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        var c = g.GetComponent<Collider>(); if (!collider) Object.DestroyImmediate(c); else if (!(c is BoxCollider)) { Object.DestroyImmediate(c); g.AddComponent<BoxCollider>(); }
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g;
    }
    static TextMeshPro Txt(Transform parent, string text, Vector3 lp, Vector2 box, float size, Vector3? euler = null)
    {
        var g = new GameObject("Texto"); g.transform.SetParent(parent, false); g.transform.localPosition = lp; if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        var t = g.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = Color.white; t.enableWordWrapping = false;
        t.rectTransform.sizeDelta = box; t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return t;
    }
    static void Kill(Transform parent, System.Func<Transform, bool> pred)
    {
        var del = new List<GameObject>(); foreach (Transform c in parent) if (pred(c)) del.Add(c.gameObject);
        foreach (var g in del) Object.DestroyImmediate(g);
    }
    // Instancia un FBX de Caparea centrado en XZ y apoyado en y=0 dentro de un contenedor (yaw/escala aparte).
    static GameObject Model(string rel, Transform parent, string name, Vector3 lp, float yaw, float scale)
    {
        var holder = new GameObject(name); holder.transform.SetParent(parent, false);
        var a = AssetDatabase.LoadAssetAtPath<GameObject>(rel.StartsWith("Assets/") ? rel : Cap + "Models/" + rel);
        if (a == null) { Debug.LogWarning("[Orbital] falta modelo " + rel); holder.transform.localPosition = lp; return holder; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(a); g.transform.SetParent(holder.transform, false); g.transform.localScale = g.transform.localScale * scale;
        var b = Bounds(g); var ht = holder.transform;      // bounds en mundo -> espacio del contenedor
        Vector3 lc = ht.InverseTransformPoint(b.center); float ly = ht.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z)).y;
        g.transform.localPosition -= new Vector3(lc.x, ly, lc.z);
        holder.transform.localPosition = lp; holder.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        return holder;
    }
    static Bounds Bounds(GameObject g)
    {
        var b = new Bounds(); bool f = false;
        foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (r is ParticleSystemRenderer) continue; if (!f) { b = r.bounds; f = true; } else b.Encapsulate(r.bounds); }
        return b;
    }
    static void Static(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic); }

    static T Udon<T>(GameObject g, string interact = null) where T : UdonSharpBehaviour
    {
        var c = UdonSharpUndo.AddComponent<T>(g);
        if (interact != null) ((VRC.Udon.UdonBehaviour)UdonSharpEditorUtility.GetBackingUdonBehaviour(c)).interactText = interact;
        return c;
    }
    static void Sync(UdonSharpBehaviour c) { UdonSharpEditorUtility.CopyProxyToUdon(c); EditorUtility.SetDirty(c); }

    // Butaca de látex negro con ribete rosa; forward = hacia donde mira la pasajera. Devuelve la VRCStation.
    static VRC.SDK3.Components.VRCStation Seat(Transform parent, string name, Vector3 lp, Quaternion rot, Transform exit, float s = 1f)
    {
        var sg = new GameObject(name); sg.transform.SetParent(parent, false); sg.transform.localPosition = lp; sg.transform.localRotation = rot; sg.transform.localScale = Vector3.one * s;
        P(PrimitiveType.Cylinder, sg.transform, "Pie", new Vector3(0, 0.18f, 0), new Vector3(0.26f, 0.18f, 0.26f), chrome);
        P(PrimitiveType.Cube, sg.transform, "Asiento", new Vector3(0, 0.42f, 0.02f), new Vector3(0.6f, 0.13f, 0.56f), latex);
        P(PrimitiveType.Cube, sg.transform, "Respaldo", new Vector3(0, 0.93f, -0.28f), new Vector3(0.6f, 0.86f, 0.12f), latex, new Vector3(-9f, 0, 0));
        P(PrimitiveType.Cube, sg.transform, "Cabecera", new Vector3(0, 1.47f, -0.37f), new Vector3(0.4f, 0.2f, 0.12f), latex, new Vector3(-9f, 0, 0));
        foreach (float x in new[] { -0.32f, 0.32f })
        {
            P(PrimitiveType.Cube, sg.transform, "Apoyabrazo", new Vector3(x, 0.64f, 0f), new Vector3(0.07f, 0.06f, 0.46f), latex);
            P(PrimitiveType.Cube, sg.transform, "Ribete", new Vector3(x * 0.98f, 0.93f, -0.27f), new Vector3(0.022f, 0.86f, 0.13f), pink, new Vector3(-9f, 0, 0));
        }
        P(PrimitiveType.Cube, sg.transform, "Ribete_Asiento", new Vector3(0, 0.49f, 0.3f), new Vector3(0.6f, 0.02f, 0.02f), pink);
        P(PrimitiveType.Cube, sg.transform, "Ribete_Cabecera", new Vector3(0, 1.575f, -0.385f), new Vector3(0.4f, 0.02f, 0.12f), pink, new Vector3(-9f, 0, 0));
        var st = new GameObject("Station"); st.transform.SetParent(sg.transform, false); st.transform.localPosition = new Vector3(0, 0.46f, 0.02f);
        var bc = st.AddComponent<BoxCollider>(); bc.size = new Vector3(0.6f, 0.5f, 0.6f); bc.center = new Vector3(0, 0.1f, 0); bc.isTrigger = true;
        if (exit == null) { var ex = new GameObject("Salida"); ex.transform.SetParent(sg.transform, false); ex.transform.localPosition = new Vector3(0, 0.1f, -1.1f); exit = ex.transform; }
        var vs = st.AddComponent<VRC.SDK3.Components.VRCStation>(); vs.stationEnterPlayerLocation = st.transform; vs.stationExitPlayerLocation = exit; vs.seated = true; vs.PlayerMobility = VRC.SDKBase.VRCStation.Mobility.Immobilize; vs.disableStationExit = false;
        Sync(Udon<BMSeat>(st, "Sentarse"));
        return vs;
    }

    // Anillo de neón hecho con segmentos (un disco entero tapaba la vista desde la butaca)
    static void Ring(Transform parent, string name, float r, float y, float thick, Material m, int n = 24)
    {
        float seg = 2f * r * Mathf.Sin(Mathf.PI / n) + 0.01f;
        for (int i = 0; i < n; i++)
        {
            float a = (i + 0.5f) / n * Mathf.PI * 2f;
            P(PrimitiveType.Cube, parent, name, new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), new Vector3(seg, thick, thick), m, new Vector3(0, -a * Mathf.Rad2Deg + 90f, 0));
        }
    }

    // ------------------------------------------------------------------ build
    public static string Upgrade(GameObject orb)
    {
        var log = new System.Text.StringBuilder("[Orbital v2] ");
        foreach (var n in new[] { "BMElevator", "BMElevatorPanel", "BMSeat", "BMShuttle", "BMTeleport" }) BuildFacades.EnsureProgram(n);
        dark = M("Fin_Dark"); pink = M("Fin_Pink"); cyan = M("Fin_Cyan"); gold = M("Fin_Gold"); warm = M("Fin_Warm"); white = M("Fin_White");
        latex = M("Suite_Negro"); chrome = M("Hack_Cromo"); floorM = M("Suite_Piso"); panelLight = M("Suite_Panel_Luz"); screen = M("Hack_Negro");
        glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/GB_Glass.mat"); add = M("Sky_Add");
        if (latex == null) latex = dark; if (chrome == null) chrome = white; if (floorM == null) floorM = dark; if (panelLight == null) panelLight = warm; if (screen == null) screen = dark;

        var cap = orb.transform.Find("Capsula"); var stn = orb.transform.Find("Estacion");
        var el = cap != null ? cap.GetComponentInChildren<BMElevator>() : null;
        if (cap == null || stn == null || el == null) return "Orbital_v1 incompleto (falta Capsula/Estacion/BMElevator)";
        UdonSharpEditorUtility.CopyUdonToProxy(el);
        float H = el.yTop - orb.transform.position.y;
        Kill(orb.transform, c => c.name == "Pista_Lunar" || c.name.StartsWith("Lanzadera_") || c.name == "Base_Lunar" || c.name == "Nave_Caparea" || c.name.StartsWith("Salida_Lanzadera"));

        // ============================== tubo: los "anillos" eran discos macizos que atravesaban la cápsula -> toros
        var torus = Torus(5.55f, 0.11f);
        var oldRings = new List<Transform>(); foreach (Transform c in orb.transform) if (c.name.StartsWith("Anillo_")) oldRings.Add(c);
        int ri = 0;
        foreach (var c in oldRings)
        {
            var m = c.GetComponent<Renderer>().sharedMaterial; float y = c.localPosition.y; Object.DestroyImmediate(c.gameObject);
            var g = new GameObject("Anillo_" + ri++); g.transform.SetParent(orb.transform, false); g.transform.localPosition = new Vector3(0, y, 0);
            g.AddComponent<MeshFilter>().sharedMesh = torus; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
        }

        // ============================== cápsula
        Kill(cap, c => c.name == "Piso" || c.name == "Techo" || c.name.StartsWith("Aro_") || c.name.StartsWith("Butaca_") || c.name == "Deco_Capsula");
        var deco = new GameObject("Deco_Capsula").transform; deco.SetParent(cap, false);
        P(PrimitiveType.Cylinder, cap, "Piso", Vector3.zero, new Vector3(9f, 0.08f, 9f), floorM, null, true);
        P(PrimitiveType.Cylinder, deco, "Piso_Centro", new Vector3(0, 0.081f, 0), new Vector3(2.6f, 0.002f, 2.6f), cyan);
        P(PrimitiveType.Cylinder, deco, "Piso_Centro_Tapa", new Vector3(0, 0.083f, 0), new Vector3(2.45f, 0.002f, 2.45f), latex);
        P(PrimitiveType.Cylinder, cap, "Techo", new Vector3(0, 3.1f, 0), new Vector3(9f, 0.08f, 9f), latex);
        P(PrimitiveType.Cylinder, deco, "Techo_Luz", new Vector3(0, 3.055f, 0), new Vector3(6.4f, 0.004f, 6.4f), panelLight);
        P(PrimitiveType.Cylinder, deco, "Techo_Luz_Centro", new Vector3(0, 3.05f, 0), new Vector3(4.6f, 0.004f, 4.6f), latex);
        Ring(deco, "Aro_Neon_Piso", 4.42f, 0.07f, 0.035f, pink);
        Ring(deco, "Aro_Neon_Techo", 4.42f, 3.02f, 0.035f, cyan);
        for (int i = 0; i < 12; i++)
        {   // marco: parantes negros con filo rosa entre butaca y butaca
            float a = (i + 0.5f) / 12f * Mathf.PI * 2f; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
            P(PrimitiveType.Cube, deco, "Parante", dir * 4.45f + Vector3.up * 1.55f, new Vector3(0.1f, 3.0f, 0.16f), latex, new Vector3(0, yaw, 0));
            P(PrimitiveType.Cube, deco, "Parante_Filo", dir * 4.36f + Vector3.up * 1.55f, new Vector3(0.025f, 2.9f, 0.02f), pink, new Vector3(0, yaw, 0));
        }
        var labels = new List<TextMeshPro>();
        for (int s = 0; s < 12; s++)
        {
            float a = s / 12f * Mathf.PI * 2f; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Seat(cap, "Butaca_" + s, dir * 3.2f + Vector3.up * 0.04f, Quaternion.LookRotation(dir), null);
            var sg = cap.Find("Butaca_" + s);
            // consola al alcance: la pasajera sentada la tiene adelante, debajo de la línea de vista
            var con = new GameObject("Consola"); con.transform.SetParent(sg, false); con.transform.localPosition = new Vector3(0, 0, 0.66f);
            P(PrimitiveType.Cube, con.transform, "Pie", new Vector3(0, 0.36f, 0.04f), new Vector3(0.06f, 0.72f, 0.06f), chrome);
            var pan = P(PrimitiveType.Cube, con.transform, "Panel", new Vector3(0, 0.78f, 0), new Vector3(0.44f, 0.03f, 0.3f), screen, new Vector3(-35f, 0, 0), true);
            pan.GetComponent<BoxCollider>().size = new Vector3(1.1f, 6f, 1.2f);
            P(PrimitiveType.Cube, con.transform, "Panel_Filo", new Vector3(0, 0.78f, 0), new Vector3(0.46f, 0.02f, 0.32f), pink, new Vector3(-35f, 0, 0));
            var lab = Txt(con.transform, "▲ SUBIR", new Vector3(0, 0.78f, 0) + Quaternion.Euler(-35f, 0, 0) * Vector3.up * 0.02f, new Vector2(0.42f, 0.26f), 0.9f, new Vector3(55f, 0, 0));
            labels.Add(lab);
            var bp = Udon<BMElevatorPanel>(pan, "Subir / bajar"); bp.elevator = el; Sync(bp);
        }
        // pedestal central (para quien va parada): látex + tapa dorada
        var btn = el.transform;
        var ped = btn.Find("Pedestal"); if (ped != null) ped.GetComponent<Renderer>().sharedMaterial = latex;
        el.seatLabels = labels.ToArray(); Sync(el);
        log.Append("cápsula con 12 butacas + consola · ");

        // ============================== estación
        float R = 24f, hole = 4.62f;
        Kill(stn, c => c.name.StartsWith("Piso_") || c.name.StartsWith("Rincon_") || c.name.StartsWith("Muelle_") || c.name == "Deco_Estacion"
                       || ((c.name == "Vidrio" || c.name == "Baranda_Neon") && Mathf.Abs(c.localPosition.x) > R - 1f));
        var ds = new GameObject("Deco_Estacion").transform; ds.SetParent(stn, false);
        // piso de mármol negro con hueco justo para la cápsula (antes quedaba una rendija de 0,7 m)
        P(PrimitiveType.Cube, stn, "Piso_N", new Vector3(0, 0, (R + hole) * 0.5f), new Vector3(R * 2, 0.4f, R - hole), floorM, null, true);
        P(PrimitiveType.Cube, stn, "Piso_S", new Vector3(0, 0, -(R + hole) * 0.5f), new Vector3(R * 2, 0.4f, R - hole), floorM, null, true);
        P(PrimitiveType.Cube, stn, "Piso_E", new Vector3((R + hole) * 0.5f, 0, 0), new Vector3(R - hole, 0.4f, hole * 2), floorM, null, true);
        P(PrimitiveType.Cube, stn, "Piso_O", new Vector3(-(R + hole) * 0.5f, 0, 0), new Vector3(R - hole, 0.4f, hole * 2), floorM, null, true);
        for (int i = 0; i < 4; i++) P(PrimitiveType.Cube, ds, "Esquina_Hueco", Quaternion.Euler(0, 45 + 90 * i, 0) * new Vector3(0, 0.2f, hole * 1.2f), new Vector3(hole * 0.9f, 0.4f, hole * 0.5f), floorM, new Vector3(0, 45 + 90 * i, 0), true);
        Ring(ds, "Aro_Hueco", hole + 0.12f, 0.205f, 0.05f, cyan, 32);
        Ring(ds, "Aro_Sala", 11f, 0.205f, 0.05f, pink, 48);
        // paredes de vidrio Este/Oeste con portón para los muelles
        foreach (int side in new[] { 1, -1 })
            foreach (int zs in new[] { 1, -1 })
            {
                float len = R - 3.5f, zc = zs * (3.5f + len * 0.5f);
                P(PrimitiveType.Cube, stn, "Vidrio", new Vector3(side * R, 2.2f, zc), new Vector3(0.4f, 4f, len), glass, null, true);
                P(PrimitiveType.Cube, stn, "Baranda_Neon", new Vector3(side * R, 0.25f, zc), new Vector3(0.45f, 0.06f, len), pink);
            }
        // sala: muebles de Caparea mirando al espacio
        string sofa = "Props/Sofa.fbx", curve = "CentralRoom/CurveChair.fbx";
        for (int i = 0; i < 4; i++)
        {
            float a = (45f + 90f * i) * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var nook = new GameObject("Rincon_" + i); nook.transform.SetParent(stn, false); nook.transform.localPosition = dir * 16f + Vector3.up * 0.2f; nook.transform.localRotation = Quaternion.LookRotation(dir);
            Model(sofa, nook.transform, "Sofa", new Vector3(0, 0, -0.6f), 180f, 1.15f);
            Model(curve, nook.transform, "Sillon", new Vector3(2.6f, 0, 1.6f), 0f, 1.1f);
            P(PrimitiveType.Cylinder, nook.transform, "Alfombra", new Vector3(0, 0.005f, 0.8f), new Vector3(5.2f, 0.005f, 3.6f), latex);
            P(PrimitiveType.Cylinder, nook.transform, "Alfombra_Filo", new Vector3(0, 0.003f, 0.8f), new Vector3(5.35f, 0.004f, 3.75f), pink);
            P(PrimitiveType.Sphere, nook.transform, "Lampara", new Vector3(-2.4f, 1.7f, -0.8f), Vector3.one * 0.32f, warm); P(PrimitiveType.Cylinder, nook.transform, "Lampara_Pie", new Vector3(-2.4f, 0.8f, -0.8f), new Vector3(0.04f, 0.8f, 0.04f), chrome);
            Model("CentralRoom/Table_V2.fbx", nook.transform, "Mesa", new Vector3(0, 0, 1.2f), 90f, 1f);
            Model(Furn + "Prefabs/CushionSeat_Big_" + (i % 3) + ".prefab", nook.transform, "Almohadon", new Vector3(-1.6f, 0, 2.6f), 30f, 1f);
            Model(Furn + "Prefabs/Pillow_Middle_" + (i % 2) + ".prefab", nook.transform, "Almohada", new Vector3(1.2f, 0, 2.8f), -15f, 1f);
        }
        for (int i = -3; i <= 3; i++)
        {   // grilla de neón en el mármol (cortada por el hueco central)
            if (i == 0) continue;
            P(PrimitiveType.Cube, ds, "Grilla", new Vector3(i * 6.5f, 0.203f, 0), new Vector3(0.05f, 0.01f, R * 2f - 1f), i % 2 == 0 ? cyan : pink);
            P(PrimitiveType.Cube, ds, "Grilla", new Vector3(0, 0.203f, i * 6.5f), new Vector3(R * 2f - 1f, 0.01f, 0.05f), i % 2 == 0 ? cyan : pink);
        }
        var arrive = new GameObject("Llegada_Estacion").transform; arrive.SetParent(stn, false); arrive.localPosition = new Vector3(0, 0.4f, -8f);

        // ============================== destinos
        Vector3 S = orb.transform.position + Vector3.up * (H - 0.3f);                      // centro de la estación (mundo)
        var moon = orb.transform.Find("Luna"); float MR = 110f;
        Vector3 moonC = moon != null ? moon.position : orb.transform.position + new Vector3(250f, H + 70f, 190f);
        var lunar = BuildMoonBase(orb.transform, moonC + Vector3.up * (MR + 3f), S, arrive, out var dockMoon, out var exitMoon, out var boardMoon);
        log.Append("base lunar · ");
        if (moon != null) log.Append(BuildMoonTrack(orb.transform, moon, lunar.transform));
        var ship = BuildShip(orb.transform, orb.transform.position + new Vector3(-190f, H + 18f, 120f), S, arrive, log, out var dockShip, out var exitShip, out var boardShip);

        // ============================== muelles + lanzaderas
        Muelle(stn, ds, 1, "BASE LUNAR SELENE", out var dockA1, out var exitA1, out var boardA1);
        Muelle(stn, ds, -1, "NAVE CAPAREA", out var dockA2, out var exitA2, out var boardA2);
        Shuttle(orb.transform, "Lanzadera_Luna", dockA1, dockMoon, exitA1, exitMoon, boardA1, boardMoon, "BASE LUNAR", "ESTACIÓN", 0f);
        Shuttle(orb.transform, "Lanzadera_Nave", dockA2, dockShip, exitA2, exitShip, boardA2, boardShip, "NAVE CAPAREA", "ESTACIÓN", 57f);
        log.Append("2 muelles + 2 lanzaderas");
        Static(stn.gameObject); Static(lunar); if (ship != null) Static(ship);
        foreach (Transform t in cap.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        return log.ToString();
    }

    // Muelle que sale por el portón Este (side=1) u Oeste (-1). Dock = donde atraca la lanzadera, mirando hacia afuera.
    static void Muelle(Transform stn, Transform ds, int side, string dest, out Transform dock, out Transform exit, out TextMeshPro board)
    {
        float R = 24f, L = 13f;
        var m = new GameObject("Muelle_" + (side > 0 ? "Este" : "Oeste")).transform; m.SetParent(stn, false);
        m.localPosition = new Vector3(side * R, 0, 0); m.localRotation = Quaternion.LookRotation(new Vector3(side, 0, 0));   // forward = hacia afuera
        P(PrimitiveType.Cube, m, "Piso", new Vector3(0, 0, L * 0.5f), new Vector3(7f, 0.4f, L), floorM, null, true);
        for (int i = 0; i < 5; i++) P(PrimitiveType.Cube, m, "Flecha", new Vector3(0, 0.205f, 2.5f + i * 2.1f), new Vector3(2.2f, 0.01f, 0.18f), i % 2 == 0 ? pink : cyan);
        foreach (float x in new[] { -3.5f, 3.5f })
        {
            P(PrimitiveType.Cube, m, "Baranda", new Vector3(x, 0.75f, L * 0.5f), new Vector3(0.1f, 1.1f, L), glass, null, true);
            P(PrimitiveType.Cube, m, "Baranda_Neon", new Vector3(x, 1.32f, L * 0.5f), new Vector3(0.12f, 0.04f, L), pink);
            P(PrimitiveType.Cube, m, "Arco_Pilar", new Vector3(x, 2.4f, 0.4f), new Vector3(0.35f, 4.4f, 0.35f), latex, null, true);
            P(PrimitiveType.Cube, m, "Arco_Filo", new Vector3(x * 0.95f, 2.4f, 0.4f), new Vector3(0.05f, 4.3f, 0.37f), cyan);
        }
        P(PrimitiveType.Cube, m, "Baranda_Fin", new Vector3(0, 0.6f, L - 0.05f), new Vector3(7f, 0.8f, 0.1f), glass, null, true);
        P(PrimitiveType.Cube, m, "Baranda_Fin_Neon", new Vector3(0, 1.02f, L - 0.05f), new Vector3(7.02f, 0.04f, 0.12f), pink);
        P(PrimitiveType.Cube, m, "Arco_Viga", new Vector3(0, 4.55f, 0.4f), new Vector3(7.4f, 0.5f, 0.4f), latex);
        P(PrimitiveType.Cube, m, "Arco_Viga_Filo", new Vector3(0, 4.3f, 0.4f), new Vector3(7.4f, 0.04f, 0.42f), pink);
        Txt(m, "<color=#FF4FB8>MUELLE " + (side > 0 ? "1" : "2") + "</color> · <color=#3FF3FF>" + dest + "</color>", new Vector3(0, 4.55f, 0.18f), new Vector2(7f, 0.5f), 3f);
        board = Txt(m, "", new Vector3(0, 3.5f, 0.18f), new Vector2(7f, 1.2f), 3.2f);
        dock = new GameObject("Atraque").transform; dock.SetParent(m, false); dock.localPosition = new Vector3(0, 0.2f, L + 3.4f);
        exit = new GameObject("Salida").transform; exit.SetParent(m, false); exit.localPosition = new Vector3(0, 0.3f, L - 2.5f); exit.localRotation = Quaternion.Euler(0, 180, 0);
    }

    static void Shuttle(Transform orb, string name, Transform dockA, Transform dockB, Transform exitA, Transform exitB, TextMeshPro boardA, TextMeshPro boardB, string nameB, string nameA, float offset)
    {
        var root = new GameObject(name).transform; root.SetParent(orb, false);
        var body = new GameObject("Cuerpo").transform; body.SetParent(root, false); body.SetPositionAndRotation(dockA.position, Quaternion.identity);   // se arma derecho y al final se orienta
        // casco: el Lifeboat de Caparea a escala lanzadera, con largo sobre Z
        var hull = Model("Props/Lifeboat.fbx", body, "Casco", Vector3.zero, 0f, 3.4f);
        var hb = Bounds(hull);
        if (hb.size.x > hb.size.z) { hull.transform.localRotation = Quaternion.Euler(0, 90, 0); hb = Bounds(hull); }
        float top = hb.max.y - body.position.y, len = Mathf.Max(hb.size.x, hb.size.z), wid = Mathf.Min(hb.size.x, hb.size.z);
        var exitShared = new GameObject("Salida_" + name).transform; exitShared.SetParent(orb, false); exitShared.SetPositionAndRotation(exitA.position, exitA.rotation);
        int k = 0;
        foreach (float z in new[] { 0.75f, -0.85f })
            foreach (float x in new[] { -0.55f, 0.55f })
                Seat(body, "Butaca_" + (k++), new Vector3(x * wid / 2.7f, top, z), Quaternion.identity, exitShared, 0.92f);
        P(PrimitiveType.Sphere, body, "Cupula", new Vector3(0, top + 0.25f, -0.05f), new Vector3(wid * 0.95f, 2.1f, len * 0.72f), glass);
        foreach (float x in new[] { -1f, 1f }) P(PrimitiveType.Cube, body, "Neon_Bajo", new Vector3(x * wid * 0.47f, 0.08f, 0), new Vector3(0.05f, 0.05f, len * 0.85f), pink);
        P(PrimitiveType.Cube, body, "Faro", new Vector3(0, top * 0.6f, len * 0.5f), new Vector3(wid * 0.5f, 0.06f, 0.05f), cyan);
        var plate = Txt(body, "<color=#FF4FB8>DOLL DYNAMICS</color> · " + nameB, new Vector3(wid * 0.5f + 0.02f, top * 0.55f, 0), new Vector2(len * 0.8f, 0.4f), 1.6f, new Vector3(0, -90, 0));
        // estela de propulsión (espacio mundo, sigue la curva)
        var tg = new GameObject("Propulsion"); tg.transform.SetParent(body, false); tg.transform.localPosition = new Vector3(0, top * 0.5f, -len * 0.5f); tg.transform.localRotation = Quaternion.Euler(0, 180, 0);
        var ps = tg.AddComponent<ParticleSystem>(); var pr = tg.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = add; pr.renderMode = ParticleSystemRenderMode.Stretch; pr.lengthScale = 3f; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var mm = ps.main; mm.loop = true; mm.simulationSpace = ParticleSystemSimulationSpace.World; mm.startSpeed = new ParticleSystem.MinMaxCurve(6f, 12f); mm.startLifetime = 0.7f; mm.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.4f); mm.maxParticles = 160;
        mm.startColor = new ParticleSystem.MinMaxGradient(new Color(3f, 0.5f, 1.8f), new Color(0.5f, 2.2f, 3f));
        var em = ps.emission; em.rateOverTime = 0f; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = wid * 0.2f;
        var ag = new GameObject("Motor"); ag.transform.SetParent(body, false); var au = ag.AddComponent<AudioSource>(); au.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BimboMansion/Audio/Ambience/elevator_loop.wav"); au.loop = true; au.playOnAwake = true; au.volume = 0.15f; au.spatialBlend = 1f; au.minDistance = 4f; au.maxDistance = 60f; au.dopplerLevel = 0f; ag.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();

        body.rotation = dockA.rotation;
        var sc = Udon<BMShuttle>(root.gameObject);
        sc.body = body; sc.dockA = dockA; sc.dockB = dockB; sc.exitPoint = exitShared; sc.exitA = exitA; sc.exitB = exitB;
        sc.dockSec = 25f; sc.travelSec = 32f; sc.offsetSec = offset; sc.nameA = nameA; sc.nameB = nameB; sc.boardA = boardA; sc.boardB = boardB; sc.thrust = ps; sc.engine = au;
        Sync(sc);
    }

    static GameObject BuildMoonBase(Transform orb, Vector3 pad, Vector3 station, Transform arrive, out Transform dock, out Transform exit, out TextMeshPro board)
    {
        var b = new GameObject("Base_Lunar").transform; b.SetParent(orb, false); b.position = pad;
        Vector3 toS = station - pad; toS.y = 0; toS.Normalize();
        b.rotation = Quaternion.LookRotation(toS);                                            // forward = hacia la estación
        float D = 34f, h = D * 0.5f;
        var torus = Torus(5.55f, 0.11f); System.Func<Vector3, float, Vector3, Material, GameObject> Toro = (lp, rad, eul, m) =>
        {   // aro de neón de radio 'rad' (toro unitario escalado)
            var g = new GameObject("Aro"); g.transform.SetParent(b, false); g.transform.localPosition = lp; g.transform.localEulerAngles = eul; g.transform.localScale = new Vector3(rad / 5.55f, rad / 5.55f, rad / 5.55f);
            g.AddComponent<MeshFilter>().sharedMesh = torus; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
        };
        // plataforma de mármol negro con grilla de neón y patas al suelo lunar
        P(PrimitiveType.Cube, b, "Plataforma", new Vector3(0, -0.25f, 0), new Vector3(D, 0.5f, D), floorM, null, true);
        P(PrimitiveType.Cube, b, "Plataforma_Canto", new Vector3(0, -0.45f, 0), new Vector3(D + 0.3f, 0.12f, D + 0.3f), pink);
        for (int i = -2; i <= 2; i++)
        {
            P(PrimitiveType.Cube, b, "Grilla", new Vector3(i * 6.5f, 0.004f, 0), new Vector3(0.05f, 0.01f, D), cyan);
            P(PrimitiveType.Cube, b, "Grilla", new Vector3(0, 0.004f, i * 6.5f), new Vector3(D, 0.01f, 0.05f), cyan);
        }
        foreach (var c in new[] { new Vector3(1, 0, 1), new Vector3(-1, 0, 1), new Vector3(1, 0, -1), new Vector3(-1, 0, -1) })
        {
            P(PrimitiveType.Cylinder, b, "Pata", c * (D * 0.4f) + Vector3.down * 4f, new Vector3(1.3f, 3.8f, 1.3f), latex);
            P(PrimitiveType.Cylinder, b, "Pata_Luz", c * (D * 0.4f) + Vector3.down * 4f, new Vector3(1.36f, 0.08f, 1.36f), cyan);
        }
        // barandas de vidrio (con hueco hacia el muelle)
        foreach (int sx in new[] { -1, 1 })
        {
            P(PrimitiveType.Cube, b, "Baranda", new Vector3(sx * h, 0.55f, 0), new Vector3(0.1f, 1.1f, D), glass, null, true);
            P(PrimitiveType.Cube, b, "Baranda_Neon", new Vector3(sx * h, 1.12f, 0), new Vector3(0.12f, 0.04f, D), pink);
        }
        P(PrimitiveType.Cube, b, "Baranda", new Vector3(0, 0.55f, -h), new Vector3(D, 1.1f, 0.1f), glass, null, true);
        P(PrimitiveType.Cube, b, "Baranda_Neon", new Vector3(0, 1.12f, -h), new Vector3(D, 0.04f, 0.12f), pink);
        foreach (int sx in new[] { -1, 1 })
        {
            float len = h - 3.5f;
            P(PrimitiveType.Cube, b, "Baranda", new Vector3(sx * (3.5f + len * 0.5f), 0.55f, h), new Vector3(len, 1.1f, 0.1f), glass, null, true);
            P(PrimitiveType.Cube, b, "Baranda_Neon", new Vector3(sx * (3.5f + len * 0.5f), 1.12f, h), new Vector3(len, 0.04f, 0.12f), pink);
        }

        // cúpula principal (sala) + dos cúpulas menores, con armazón de aros de neón
        var domes = new[] { new Vector4(0f, 0, -6f, 9f), new Vector4(-11f, 0, 5f, 4.5f), new Vector4(11f, 0, 5f, 4.5f) };
        for (int i = 0; i < domes.Length; i++)
        {
            var d = domes[i]; var c = new Vector3(d.x, 0, d.z); float rr = d.w; Material rim = i == 0 ? pink : cyan;
            P(PrimitiveType.Sphere, b, "Cupula_" + i, c, new Vector3(rr * 2, rr * 1.5f, rr * 2), glass);
            Toro(c + Vector3.up * 0.06f, rr, Vector3.zero, rim);
            Toro(c + Vector3.up * rr * 0.42f, rr * 0.81f, Vector3.zero, rim == pink ? cyan : pink);
            for (int k = 0; k < 3; k++)
            {   // meridianos: aro vertical aplastado igual que la cúpula (la mitad de abajo queda bajo el piso)
                var mer = Toro(c, rr, new Vector3(90f, k * 60f, 0), rim); var ls = mer.transform.localScale; mer.transform.localScale = new Vector3(ls.x, ls.y, ls.z * 0.75f);
                mer.transform.localRotation = Quaternion.Euler(0, k * 60f, 0) * Quaternion.Euler(90f, 0, 0);
            }
            P(PrimitiveType.Sphere, b, "Cupula_Faro_" + i, c + Vector3.up * rr * 0.75f, Vector3.one * 0.35f, warm);
        }
        // sala de la cúpula principal: sofás de Caparea y almohadones mirando a la estación
        Model("Props/Sofa.fbx", b, "Sofa_L", new Vector3(-3.6f, 0, -7.5f), 0f, 1.15f);
        Model("Props/Sofa.fbx", b, "Sofa_R", new Vector3(3.6f, 0, -7.5f), 0f, 1.15f);
        Model("CentralRoom/CurveChair.fbx", b, "Sillon", new Vector3(0, 0, -11f), 0f, 1.2f);
        Model("CentralRoom/Table_V2.fbx", b, "Mesa", new Vector3(0, 0, -4.5f), 90f, 1.1f);
        Model(Furn + "Prefabs/CushionSeat_Big_0.prefab", b, "Almohadon_0", new Vector3(-2.2f, 0, -2f), 20f, 1f);
        Model(Furn + "Prefabs/CushionSeat_Big_1.prefab", b, "Almohadon_1", new Vector3(2.2f, 0, -2f), -20f, 1f);
        Model(Furn + "Prefabs/Carpet_Square.prefab", b, "Alfombra", new Vector3(0, 0.01f, -5.5f), 0f, 1.3f);
        foreach (float x in new[] { -6.5f, 6.5f }) { P(PrimitiveType.Sphere, b, "Lampara", new Vector3(x, 1.8f, -8f), Vector3.one * 0.4f, warm); P(PrimitiveType.Cylinder, b, "Lampara_Pie", new Vector3(x, 0.85f, -8f), new Vector3(0.05f, 0.85f, 0.05f), chrome); }
        // cúpulas menores: depósito con contenedores de Caparea y observatorio
        for (int i = 0; i < 6; i++) Model("Props/container_big.fbx", b, "Contenedor_" + i, new Vector3(-12.5f + (i % 3) * 1.4f, (i / 3) * 3.0f, 4f + (i % 2) * 1.2f), 90f, 3f);
        Model("Cockpit/CockpitSeat.fbx", b, "Telescopio_Silla", new Vector3(11f, 0, 5f), 0f, 1f);
        // antena con baliza y plato
        P(PrimitiveType.Cylinder, b, "Antena", new Vector3(13.5f, 6f, -13.5f), new Vector3(0.25f, 6f, 0.25f), chrome);
        P(PrimitiveType.Sphere, b, "Antena_Baliza", new Vector3(13.5f, 12.2f, -13.5f), Vector3.one * 0.6f, pink);
        P(PrimitiveType.Sphere, b, "Plato", new Vector3(13.5f, 8f, -13.5f), new Vector3(3.2f, 0.5f, 3.2f), white, new Vector3(35f, -45f, 0));
        // cartel grande mirando a quien llega en la lanzadera
        Txt(b, "<color=#FF4FB8>BASE LUNAR SELENE</color>\n<size=55%><color=#3FF3FF>DOLL DYNAMICS · colonia 2049</color></size>", new Vector3(0, 10.5f, -6f), new Vector2(18f, 3f), 9f, new Vector3(0, 180, 0));
        // muelle hacia la estación
        P(PrimitiveType.Cube, b, "Muelle", new Vector3(0, -0.25f, h + 3f), new Vector3(7f, 0.5f, 6f), floorM, null, true);
        for (int i = 0; i < 3; i++) P(PrimitiveType.Cube, b, "Flecha", new Vector3(0, 0.005f, h + 1f + i * 1.8f), new Vector3(2.2f, 0.01f, 0.18f), i % 2 == 0 ? pink : cyan);
        foreach (float x in new[] { -3.5f, 3.5f }) { P(PrimitiveType.Cube, b, "Muelle_Baranda", new Vector3(x, 0.55f, h + 3f), new Vector3(0.1f, 1.1f, 6f), glass, null, true); P(PrimitiveType.Cube, b, "Muelle_Neon", new Vector3(x, 1.12f, h + 3f), new Vector3(0.12f, 0.04f, 6f), pink); }
        P(PrimitiveType.Cube, b, "Muelle_Fin", new Vector3(0, 0.45f, h + 5.95f), new Vector3(7f, 0.9f, 0.1f), glass, null, true);
        foreach (float x in new[] { -3.5f, 3.5f }) { P(PrimitiveType.Cube, b, "Arco_Pilar", new Vector3(x, 2.2f, h - 0.4f), new Vector3(0.35f, 4.4f, 0.35f), latex, null, true); P(PrimitiveType.Cube, b, "Arco_Filo", new Vector3(x * 0.95f, 2.2f, h - 0.4f), new Vector3(0.05f, 4.3f, 0.37f), cyan); }
        P(PrimitiveType.Cube, b, "Arco_Viga", new Vector3(0, 4.35f, h - 0.4f), new Vector3(7.4f, 0.5f, 0.4f), latex);
        dock = new GameObject("Atraque").transform; dock.SetParent(b, false); dock.localPosition = new Vector3(0, 0f, h + 9.4f);
        exit = new GameObject("Salida").transform; exit.SetParent(b, false); exit.localPosition = new Vector3(0, 0.1f, h - 2f); exit.localRotation = Quaternion.Euler(0, 180, 0);
        board = Txt(b, "", new Vector3(0, 3.3f, h - 0.62f), new Vector2(7f, 1.2f), 3.2f);
        Volver(b, new Vector3(5.5f, 0, h - 1.4f), 0f, arrive);
        return b.gameObject;
    }

    static void Volver(Transform parent, Vector3 lp, float yaw, Transform target)
    {
        var v = new GameObject("Panel_Volver").transform; v.SetParent(parent, false); v.localPosition = lp; v.localRotation = Quaternion.Euler(0, yaw, 0);
        P(PrimitiveType.Cube, v, "Pie", new Vector3(0, 0.55f, 0), new Vector3(0.5f, 1.1f, 0.3f), latex);
        var pan = P(PrimitiveType.Cube, v, "Panel", new Vector3(0, 1.3f, -0.05f), new Vector3(0.9f, 0.55f, 0.06f), screen, null, true);
        P(PrimitiveType.Cube, v, "Filo", new Vector3(0, 1.3f, -0.03f), new Vector3(0.94f, 0.59f, 0.04f), cyan);
        Txt(v, "<color=#3FF3FF>VOLVER A LA</color>\n<color=#FF4FB8>ESTACIÓN ORBITAL</color>", new Vector3(0, 1.3f, -0.09f), new Vector2(0.85f, 0.5f), 1.1f);
        var tp = Udon<BMTeleport>(pan.gameObject, "Volver a la estación"); tp.target = target; Sync(tp);
    }

    // ---------------- nave Caparea desde el layout extraído de su escena
    [System.Serializable] class LParent { public string name; public float[] p, r, s; public string father; public bool active = true; }
    [System.Serializable] class LItem { public string model, parent; }

    static GameObject BuildShip(Transform orb, Vector3 pos, Vector3 station, Transform arrive, System.Text.StringBuilder log, out Transform dock, out Transform exit, out TextMeshPro board)
    {
        dock = exit = null; board = null;
        var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(Layout);
        var root = new GameObject("Nave_Caparea").transform; root.SetParent(orb, false); root.position = pos;
        Vector3 toS = station - pos; toS.y = 0; toS.Normalize();
        root.rotation = Quaternion.FromToRotation(Vector3.left, toS);                     // la popa (esclusa, -X) mira a la estación
        if (ta == null) { log.Append("SIN LAYOUT DE NAVE · "); return root.gameObject; }
        var json = MiniJSON(ta.text);
        var parents = (Dictionary<string, object>)json["parents"]; var items = (List<object>)json["items"];
        var made = new Dictionary<string, Transform>();
        System.Func<string, Transform> getP = null;
        getP = fid =>
        {
            if (fid == null || fid == "0" || !parents.ContainsKey(fid)) return root;
            if (made.TryGetValue(fid, out var t)) return t;
            var d = (Dictionary<string, object>)parents[fid];
            var g = new GameObject((string)d["name"]).transform; g.SetParent(getP((string)d["father"]), false);
            var p = F(d["p"]); var r = F(d["r"]); var s = F(d["s"]);
            g.localPosition = new Vector3(p[0], p[1], p[2]); g.localRotation = new Quaternion(r[0], r[1], r[2], r[3]); g.localScale = new Vector3(s[0], s[1], s[2]);
            if (d.ContainsKey("active") && !(bool)d["active"]) g.gameObject.SetActive(false);
            made[fid] = g; return g;
        };
        Transform door = null, central = null; int n = 0, cols = 0;
        foreach (var o in items)
        {
            var it = (Dictionary<string, object>)o; string model = (string)it["model"];
            if (model.StartsWith("LS/")) continue;                                          // efecto de salto a la luz, no va
            var a = AssetDatabase.LoadAssetAtPath<GameObject>(Cap + "Models/" + model); if (a == null) continue;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(a); g.transform.SetParent(getP((string)it["parent"]), false);
            var ov = (Dictionary<string, object>)it["ov"]; var tr = g.transform;
            Vector3 lp = tr.localPosition, ls = tr.localScale; Quaternion lr = tr.localRotation;
            foreach (var kv in ov)
            {
                if (kv.Key == "m_Name") { g.name = (string)kv.Value; continue; }
                if (kv.Key == "m_IsActive") { if (System.Convert.ToInt32(kv.Value) == 0) g.SetActive(false); continue; }
                float v = System.Convert.ToSingle(kv.Value); char c = kv.Key[kv.Key.Length - 1];
                if (kv.Key.StartsWith("m_LocalPosition")) { if (c == 'x') lp.x = v; else if (c == 'y') lp.y = v; else lp.z = v; }
                else if (kv.Key.StartsWith("m_LocalScale")) { if (c == 'x') ls.x = v; else if (c == 'y') ls.y = v; else ls.z = v; }
                else if (kv.Key.StartsWith("m_LocalRotation")) { if (c == 'x') lr.x = v; else if (c == 'y') lr.y = v; else if (c == 'z') lr.z = v; else lr.w = v; }
            }
            tr.localPosition = lp; tr.localScale = ls; tr.localRotation = lr; n++;
            if (model.StartsWith("Colliders/"))
            {
                foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; cols++; }
                foreach (var r in g.GetComponentsInChildren<Renderer>(true)) Object.DestroyImmediate(r);
            }
            if (model.EndsWith("AirLock-Door.fbx")) door = tr;
            if (model.EndsWith("CentralRoom-Base.fbx")) central = tr;
        }
        log.Append($"nave Caparea: {n} piezas, {cols} colisiones · ");
        Physics.SyncTransforms();
        // atraque junto a la esclusa (afuera, por la popa) y salida dentro de la sala central
        Vector3 back = -root.right;
        Vector3 dpos = door != null ? Bounds(door.gameObject).center : root.position + back * 16f;
        float floorY = door != null ? Bounds(door.gameObject).min.y : root.position.y;
        dock = new GameObject("Atraque").transform; dock.SetParent(root, false); dock.position = new Vector3(dpos.x, floorY, dpos.z) + back * 7f; dock.rotation = Quaternion.LookRotation(back);
        Vector3 cpos = central != null ? Bounds(central.gameObject).center : root.position;
        Vector3 ep = cpos;
        if (Physics.Raycast(cpos + Vector3.up * 0.5f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore)) ep = hit.point + Vector3.up * 0.1f;
        exit = new GameObject("Salida").transform; exit.SetParent(root, false); exit.position = ep; exit.rotation = Quaternion.LookRotation(root.right);
        // pasarela de vidrio de la esclusa al atraque + cartel
        var pas = P(PrimitiveType.Cube, root, "Pasarela", Vector3.zero, new Vector3(2.4f, 0.15f, 5.5f), floorM, null, true);
        pas.transform.position = new Vector3(dpos.x, floorY - 0.08f, dpos.z) + back * 3.2f; pas.transform.rotation = Quaternion.LookRotation(back);
        board = Txt(root, "", Vector3.zero, new Vector2(6f, 1.2f), 3f);
        board.transform.position = new Vector3(dpos.x, floorY + 3.2f, dpos.z) + back * 1.5f + root.forward * 0.01f; board.transform.rotation = Quaternion.LookRotation(back);
        var vt = new GameObject("Volver_Ancla").transform; vt.SetParent(root, false); vt.position = ep + root.right * 1.6f; vt.rotation = Quaternion.LookRotation(root.right);
        Volver(vt, Vector3.zero, 0f, arrive);
        return root.gameObject;
    }

    static Mesh Torus(float R, float r, int seg = 48, int side = 8)
    {
        string path = "Assets/BimboMansion/Imported/SpaceArena/Orbital_Toro.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool isNew = mesh == null; if (isNew) mesh = new Mesh();
        mesh.Clear(); mesh.name = "Orbital_Toro";
        var v = new List<Vector3>(); var nrm = new List<Vector3>(); var tri = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f; var c = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            for (int j = 0; j <= side; j++) { float b = j / (float)side * Mathf.PI * 2f; var n = c * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b); v.Add(c * R + n * r); nrm.Add(n); }
        }
        for (int i = 0; i < seg; i++) for (int j = 0; j < side; j++)
            {
                int a0 = i * (side + 1) + j, a1 = a0 + side + 1;
                tri.AddRange(new[] { a0, a0 + 1, a1, a1, a0 + 1, a1 + 1 });
            }
        mesh.SetVertices(v); mesh.SetNormals(nrm); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static float[] F(object o) { var l = (List<object>)o; var r = new float[l.Count]; for (int i = 0; i < l.Count; i++) r[i] = System.Convert.ToSingle(l[i]); return r; }

    // JSON mínimo (dict/list/num/str/bool/null) para no depender de paquetes
    static Dictionary<string, object> MiniJSON(string s) { int i = 0; return (Dictionary<string, object>)JVal(s, ref i); }
    static object JVal(string s, ref int i)
    {
        while (char.IsWhiteSpace(s[i])) i++;
        char c = s[i];
        if (c == '{')
        {
            var d = new Dictionary<string, object>(); i++;
            while (true) { while (char.IsWhiteSpace(s[i]) || s[i] == ',') i++; if (s[i] == '}') { i++; return d; } var k = (string)JVal(s, ref i); while (s[i] != ':') i++; i++; d[k] = JVal(s, ref i); }
        }
        if (c == '[')
        {
            var l = new List<object>(); i++;
            while (true) { while (char.IsWhiteSpace(s[i]) || s[i] == ',') i++; if (s[i] == ']') { i++; return l; } l.Add(JVal(s, ref i)); }
        }
        if (c == '"')
        {
            var sb = new System.Text.StringBuilder(); i++;
            while (s[i] != '"') { if (s[i] == '\\') { i++; char e = s[i]; if (e == 'u') { sb.Append((char)System.Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; } else sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e); } else sb.Append(s[i]); i++; }
            i++; return sb.ToString();
        }
        if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
        if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
        if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
        int st = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
        return double.Parse(s.Substring(st, i - st), System.Globalization.CultureInfo.InvariantCulture);
    }
}
