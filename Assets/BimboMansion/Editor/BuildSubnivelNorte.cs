// Subnivel norte para la pista v2: amplía el subnivel 7 m al norte (z 55 -> 62), vidrios del túnel,
// pasarela con bancas, ventanal de la pieza hacker y muro anular con ventanal en Operaciones.
// Menú: Bimbo Mansion > Rebuild Subnivel Norte. Idempotente: fija valores absolutos en los objetos
// existentes y regenera solo el grupo "07_Subnivel/Norte_v2". No borra nada original (lo desactiva).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class BuildSubnivelNorte
{
    const string MatDir = "Assets/BimboMansion/Materials";
    const string MeshDir = "Assets/BimboMansion/Architecture/Meshes_Norte";
    const string GroupName = "Norte_v2";

    // geometría decidida (ver HANDOFF_OPUS.md, ACTUALIZACIÓN 2026-11-09)
    public const float FloorTop = -4.1f;     // cara superior de SubFloor
    public const float CeilBottom = -0.45f;  // cara inferior de SubCeiling
    public const float NorthZ = 62f;
    public const float GlassInZ = 52.7f;     // vidrio pasarela | pista
    public const float GlassOutZ = 60.8f;    // vidrio pista | exterior
    public const float LotEdgeS = 51.55f;    // el Lot termina antes de la trinchera de las rampas
    public const float LotEdgeN = 61.95f;

    [MenuItem("Bimbo Mansion/Rebuild Subnivel Norte")]
    public static void Menu() { Debug.Log(Build()); }

    static Transform Find(Transform root, string path)
    {
        var t = root.Find(path);
        if (t == null) throw new System.Exception("No encuentro " + root.name + "/" + path);
        return t;
    }

    static void Place(Transform t, Vector3 pos, Vector3 scale)
    {
        Undo.RecordObject(t, "Subnivel Norte"); t.position = pos; t.localScale = scale;
    }

    public static string Build()
    {
        var gb = GameObject.Find("BimboMansion_Graybox");
        if (gb == null) return "ERROR: no está BimboMansion_Graybox";
        var sub = Find(gb.transform, "07_Subnivel");
        var log = new System.Text.StringBuilder();

        Material L(string n) { var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + n + ".mat"); if (m == null) throw new System.Exception("falta material " + n); return m; }
        var mGlass = L("GB_Glass"); var mFloor = L("GB_Floor"); var mPink = L("GB_Pink"); var mBlack = L("GB_Blackrose");
        var mCyan = L("GB_Cyan"); var mWall = L("GB_Wall"); var mDark = L("GB_Dark");

        // ---- 1. ampliar el cascarón del subnivel ----
        float zS = 28f, zLen = NorthZ - zS, zMid = (zS + NorthZ) * 0.5f;
        Place(Find(sub, "SubFloor"), new Vector3(0, -4.2f, zMid), new Vector3(60, 0.2f, zLen));
        Place(Find(sub, "SubCeiling"), new Vector3(0, -0.3f, zMid), new Vector3(60, 0.3f, zLen));
        Place(Find(sub, "SubN"), new Vector3(0, -2.4f, NorthZ), new Vector3(60, 3.6f, 0.18f));
        // muros laterales: se cortan en el vidrio interior (portal de la pista entre z 52,7 y 60,8)
        float wLen = GlassInZ - zS;
        Place(Find(sub, "SubW"), new Vector3(-30, -2.4f, zS + wLen * 0.5f), new Vector3(0.18f, 3.6f, wLen));
        Place(Find(sub, "SubE"), new Vector3(30, -2.4f, zS + wLen * 0.5f), new Vector3(0.18f, 3.6f, wLen));
        log.AppendLine("Subnivel ampliado a z 28..62; SubW/SubE cortados en z=52,7 (portales).");

        // ---- 2. Lot: recortarlo antes de la trinchera ----
        var lot = Find(gb.transform, "01_TerrainSea/Lot");
        float lotS = -14f;
        Place(lot, new Vector3(0, -0.05f, (lotS + LotEdgeS) * 0.5f), new Vector3(110, 0.2f, LotEdgeS - lotS));
        var lotMat = lot.GetComponent<Renderer>().sharedMaterial;
        log.AppendLine("Lot recortado a z -14..51,55.");

        // ---- 3. pieza hacker: pared norte -> ventanal; monitores a la pared sur ----
        var hk = Find(sub, "HackerRoom");
        var hkN = Find(hk, "N");
        var hr = hkN.GetComponent<Renderer>(); Undo.RecordObject(hr, "Subnivel Norte"); hr.sharedMaterial = mGlass;
        int moved = 0;
        foreach (Transform c in hk)
            if (c.name.StartsWith("Mon_"))
            {
                Undo.RecordObject(c, "Subnivel Norte");
                c.position = new Vector3(c.position.x, c.position.y, 32.5f); moved++;
            }
        log.AppendLine("Pieza hacker: pared N ahora vidrio; " + moved + " monitores movidos a la pared S (z=32,5).");

        // ---- 4. operaciones: cilindro macizo -> muro anular con puerta (este) y ventanal (norte) ----
        var ops = Find(sub, "OpsRoom");
        var ring = ops.Find("RingWall");   // el cilindro macizo original (ya borrado con permiso de la usuaria)
        if (ring != null) { Undo.RecordObject(ring.gameObject, "Subnivel Norte"); ring.gameObject.SetActive(false); }
        var oldRing = ops.Find("RingWall_v2"); if (oldRing != null) Undo.DestroyObjectImmediate(oldRing.gameObject);

        // ---- 5. grupo nuevo ----
        var oldG = sub.Find(GroupName); if (oldG != null) Undo.DestroyObjectImmediate(oldG.gameObject);
        if (AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.DeleteAsset(MeshDir);
        if (!AssetDatabase.IsValidFolder("Assets/BimboMansion/Architecture")) AssetDatabase.CreateFolder("Assets/BimboMansion", "Architecture");
        AssetDatabase.CreateFolder("Assets/BimboMansion/Architecture", "Meshes_Norte");

        BuildRing(ops, new Vector3(-16, 0, 42), 7.25f, mWall, mGlass);
        log.AppendLine("Operaciones: RingWall desactivado (no borrado) -> RingWall_v2 con puerta al este y ventanal norte (x -21..-11).");

        var g = new GameObject(GroupName); Undo.RegisterCreatedObjectUndo(g, "Subnivel Norte");
        g.transform.SetParent(sub, false);
        float h = CeilBottom - FloorTop;
        Box("Glass_Pasarela", g, new Vector3(0, FloorTop + h * 0.5f, GlassInZ), new Vector3(60, h, 0.05f), mGlass, true);
        Box("Glass_Exterior", g, new Vector3(0, FloorTop + h * 0.5f, GlassOutZ), new Vector3(60, h, 0.05f), mGlass, true);
        Box("SubW_N", g, new Vector3(-30, -2.4f, (GlassOutZ + NorthZ) * 0.5f), new Vector3(0.18f, 3.6f, NorthZ - GlassOutZ), mWall, true);
        Box("SubE_N", g, new Vector3(30, -2.4f, (GlassOutZ + NorthZ) * 0.5f), new Vector3(0.18f, 3.6f, NorthZ - GlassOutZ), mWall, true);
        // portales neón en x = ±30 (marco, sin vidrio que corte el paso)
        foreach (float px in new[] { -30f, 30f })
        {
            string sfx = px < 0 ? "W" : "E";
            Box("Portal_" + sfx + "_PostS", g, new Vector3(px, FloorTop + h * 0.5f, GlassInZ), new Vector3(0.35f, h, 0.35f), mPink, true);
            Box("Portal_" + sfx + "_PostN", g, new Vector3(px, FloorTop + h * 0.5f, GlassOutZ), new Vector3(0.35f, h, 0.35f), mPink, true);
            Box("Portal_" + sfx + "_Top", g, new Vector3(px, CeilBottom - 0.15f, (GlassInZ + GlassOutZ) * 0.5f), new Vector3(0.35f, 0.3f, GlassOutZ - GlassInZ), mPink, false);
        }
        // pasarela
        Box("Pasarela_Floor", g, new Vector3(0, FloorTop + 0.02f, 51f), new Vector3(60, 0.04f, 3f), mFloor, false);
        Box("Pasarela_LED", g, new Vector3(0, CeilBottom - 0.03f, 52.4f), new Vector3(60, 0.04f, 0.12f), mCyan, false);
        Box("Track_LED_S", g, new Vector3(0, FloorTop + 0.05f, GlassInZ + 0.1f), new Vector3(60, 0.06f, 0.08f), mPink, false);
        Box("Track_LED_N", g, new Vector3(0, FloorTop + 0.05f, GlassOutZ - 0.1f), new Vector3(60, 0.06f, 0.08f), mPink, false);
        // ---- túnel: luces y reverberación ----
        var neonW = NeonMaterial("Neon_TunelBlanco", new Color(1f, 0.92f, 0.96f), 2.2f);
        var neonP = NeonMaterial("Neon_TunelRosa", new Color(1f, 0.31f, 0.72f), 3f);
        var tunnel = new GameObject("Tunel"); tunnel.transform.SetParent(g.transform, false);
        int bars = 0;
        for (float lx = -27.5f; lx <= 27.6f; lx += 5f, bars++)   // barras transversales en el techo, alternando blanco/rosa
            Box("LuzTecho_" + bars, tunnel, new Vector3(lx, CeilBottom - 0.04f, (GlassInZ + GlassOutZ) * 0.5f),
                new Vector3(0.3f, 0.06f, GlassOutZ - GlassInZ - 0.4f), bars % 3 == 1 ? neonP : neonW, false);
        Box("LuzZocalo_S", tunnel, new Vector3(0, FloorTop + 0.35f, GlassInZ + 0.06f), new Vector3(60, 0.05f, 0.05f), neonP, false);
        Box("LuzZocalo_N", tunnel, new Vector3(0, FloorTop + 0.35f, GlassOutZ - 0.06f), new Vector3(60, 0.05f, 0.05f), neonP, false);
        int nl = 0;
        for (float lx = -24f; lx <= 24.1f; lx += 12f, nl++)
        {
            var lg = new GameObject("Luz_" + nl); lg.transform.SetParent(tunnel.transform, false);
            lg.transform.position = new Vector3(lx, CeilBottom - 0.6f, (GlassInZ + GlassOutZ) * 0.5f);
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 10f; l.intensity = 1.4f;
            l.color = new Color(1f, 0.85f, 0.93f); l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Mixed;   // al hornear (hito de luz) pasa a Baked
        }
        // reverberación: el sonido de los motores (y las voces) retumba dentro del túnel
        int rz = 0;
        foreach (float rx in new[] { -20f, 0f, 20f })
        {
            var r = new GameObject("Reverb_" + rz++); r.transform.SetParent(tunnel.transform, false);
            r.transform.position = new Vector3(rx, -2.3f, (GlassInZ + GlassOutZ) * 0.5f);
            var az = r.AddComponent<AudioReverbZone>(); az.reverbPreset = AudioReverbPreset.StoneCorridor;
            az.minDistance = 8f; az.maxDistance = 13f;
        }
        log.AppendLine("Túnel: " + bars + " barras de luz en el techo, zócalos rosa, " + nl + " luces puntuales y 3 zonas de reverberación (StoneCorridor).");

        int benches = 0;
        for (float bx = -26f; bx <= 26.01f; bx += 4.5f)
        {
            if (Mathf.Abs(bx) < 3.5f) continue; // deja libre la llegada del pasillo cian
            var b = new GameObject("Banca_" + benches); b.transform.SetParent(g.transform, false);
            Box("Seat", b, new Vector3(bx, FloorTop + 0.45f, 51.7f), new Vector3(2.4f, 0.12f, 0.55f), mBlack, true);
            Box("Base", b, new Vector3(bx, FloorTop + 0.2f, 51.7f), new Vector3(2.2f, 0.4f, 0.45f), mDark, true);
            Box("Back", b, new Vector3(bx, FloorTop + 0.8f, 51.42f), new Vector3(2.4f, 0.6f, 0.1f), mBlack, true);
            benches++;
        }
        log.AppendLine("Pasarela z 49,5..52,5 con " + benches + " bancas mirando a la pista; vidrios en z=52,7 y z=60,8.");

        // losa exterior sobre la ampliación (entre las dos trincheras)
        Box("Lot_N", g, new Vector3(0, -0.05f, (LotEdgeS + LotEdgeN) * 0.5f), new Vector3(60, 0.2f, LotEdgeN - LotEdgeS), lotMat, true);

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gb.scene);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    static Material NeonMaterial(string name, Color c, float intensity)
    {
        string p = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, p); }
        m.color = c; m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * intensity);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Box(string name, GameObject parent, Vector3 pos, Vector3 scale, Material m, bool collider)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube); c.name = name;
        c.transform.SetParent(parent.transform, false); c.transform.position = pos; c.transform.localScale = scale;
        c.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(c.GetComponent<Collider>());
        return c;
    }

    // muro anular delgado (doble cara). θ = 0 apunta a +z (norte), 90° a +x (este).
    static void BuildRing(Transform parent, Vector3 c, float r, Material wall, Material glass)
    {
        const int Seg = 96;
        float y0 = FloorTop, y1 = CeilBottom, sill = FloorTop + 0.8f, head = CeilBottom - 0.55f;
        float winHalf = Mathf.Asin(5f / r) * Mathf.Rad2Deg;      // ventanal x -21..-11
        float doorHalf = (0.9f / r) * Mathf.Rad2Deg;             // puerta de 1,8 m al este
        var wv = new List<Vector3>(); var wt = new List<int>();
        var gv = new List<Vector3>(); var gt = new List<int>();
        void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, float ya, float yb)
        {
            // vértices separados por cara para que las normales no se anulen
            for (int side = 0; side < 2; side++)
            {
                int i = v.Count;
                v.Add(new Vector3(a.x, ya, a.z)); v.Add(new Vector3(b.x, ya, b.z)); v.Add(new Vector3(a.x, yb, a.z)); v.Add(new Vector3(b.x, yb, b.z));
                if (side == 0) t.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
                else t.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2 });
            }
        }
        for (int k = 0; k < Seg; k++)
        {
            float a0 = 360f * k / Seg, a1 = 360f * (k + 1) / Seg, am = (a0 + a1) * 0.5f;
            float d = Mathf.DeltaAngle(am, 0f), dd = Mathf.DeltaAngle(am, 90f);
            Vector3 p0 = c + new Vector3(Mathf.Sin(a0 * Mathf.Deg2Rad), 0, Mathf.Cos(a0 * Mathf.Deg2Rad)) * r;
            Vector3 p1 = c + new Vector3(Mathf.Sin(a1 * Mathf.Deg2Rad), 0, Mathf.Cos(a1 * Mathf.Deg2Rad)) * r;
            if (Mathf.Abs(dd) < doorHalf) { Quad(wv, wt, p0, p1, FloorTop + 2.1f, y1); continue; }   // dintel de la puerta
            if (Mathf.Abs(d) < winHalf)
            {
                Quad(wv, wt, p0, p1, y0, sill); Quad(gv, gt, p0, p1, sill, head); Quad(wv, wt, p0, p1, head, y1);
            }
            else Quad(wv, wt, p0, p1, y0, y1);
        }
        var go = new GameObject("RingWall_v2"); Undo.RegisterCreatedObjectUndo(go, "Subnivel Norte");
        go.transform.SetParent(parent, false);
        MeshObj(go, "OpsRing_Wall", wv, wt, wall);
        var gg = new GameObject("RingWall_v2_Glass"); gg.transform.SetParent(go.transform, false);
        MeshObj(gg, "OpsRing_Glass", gv, gt, glass);
    }

    static void MeshObj(GameObject go, string name, List<Vector3> v, List<int> t, Material m)
    {
        var mesh = new Mesh { name = name };
        mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, MeshDir + "/" + name + ".asset");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
    }
}
