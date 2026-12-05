// Etapa 3 — Azotea transitable y domo de Mother Bimbo.
// Menú: Bimbo Mansion > Rebuild Roof + Colliders. Idempotente: regenera "Roof_v1".
//  1) Arregla los colliders de cilindro del graybox: los CapsuleCollider de los cilindros eran ESFERAS invisibles
//     (p. ej. 9 m de radio sobre la azotea). Sólidos -> MeshCollider convexo con forma de cilindro.
//     Agua, anillos, luces de piscina y tambores huecos -> sin collider (las paredes con puerta van en 3D).
//  2) Escalera nueva de 21 escalones (primer piso -> azotea) con rampa invisible para VR y hueco en el techo.
//  3) Losa del techo rehecha en 3 piezas alrededor del hueco + parapeto de vidrio perimetral.
//  4) Cúpula geodésica de vidrio apoyada en la azotea, con puerta hacia la escalera (reemplaza la esfera flotante).
// No borra nada: lo viejo (RoofSlab, RoofStair_*, GlassDome) queda DESACTIVADO.
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static partial class BuildFacades
{
    static readonly Regex NoCollider = new Regex(@"(Water|^Orbit_|^PoolLight_|^Ring$|^Drum$|^ElevShaft$|^Elevator_Sub$)");

    [MenuItem("Bimbo Mansion/Rebuild Roof + Colliders")]
    public static void MenuRoof() { Debug.Log(BuildRoof()); }

    public static string BuildRoof()
    {
        var log = new System.Text.StringBuilder("[Roof] ");
        log.Append(FixCylinderColliders());

        var old = GameObject.Find("Roof_v1"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Roof_v1");
        var pearl = MatGloss();
        var glass = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Glass.mat");
        var chrome = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Chrome.mat");
        var neon = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Neon_Pink.mat");

        // --- losa del techo: x −28..28, z 28..48, y 6.675..6.925; hueco x −12.6..−8.32, z 46.1..48
        var slab = GameObject.Find(Shell + "/RoofSlab");
        var slabMat = slab.GetComponent<MeshRenderer>().sharedMaterial;
        slab.SetActive(false);
        const float y0 = 6.675f, y1 = 6.925f, hx0 = -12.6f, hx1 = -8.32f, hz0 = 46.1f;
        void Piece(string n, float xa, float xb, float za, float zb)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(root.transform);
            g.transform.position = new Vector3((xa + xb) / 2, (y0 + y1) / 2, (za + zb) / 2);
            g.transform.localScale = new Vector3(xb - xa, y1 - y0, zb - za);
            g.GetComponent<MeshRenderer>().sharedMaterial = slabMat;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        }
        Piece("RoofSlab_W", -28f, hx0, 28f, 48f);
        Piece("RoofSlab_E", hx1, 28f, 28f, 48f);
        Piece("RoofSlab_C", hx0, hx1, 28f, hz0);

        // --- escalera: de (x −14.2, y 3.25) a la azotea (y 6.925), contra la pared norte (z 46.2..47.8)
        int old0 = 0;
        foreach (var t in Object.FindObjectsOfType<Transform>(true)) if (t.name.StartsWith("RoofStair_") && t.gameObject.activeSelf) { t.gameObject.SetActive(false); old0++; }
        var P = new Parts();
        const int N = 21; const float rise = 0.175f, tread = 0.28f, xs = -14.2f, yb = 3.25f, za = 46.2f, zb = 47.8f;
        for (int i = 0; i < N; i++)
        {
            float top = yb + rise * (i + 1), x = xs + tread * i + tread / 2;
            Box(P.pearl, new Vector3(x, top - 0.04f, (za + zb) / 2), Vector3.right, Vector3.up, Vector3.forward, new Vector3(tread / 2 + 0.02f, 0.04f, (zb - za) / 2));
            Box(P.neon, new Vector3(x, top - 0.085f, (za + zb) / 2), Vector3.right, Vector3.up, Vector3.forward, new Vector3(tread / 2 - 0.03f, 0.005f, (zb - za) / 2 - 0.08f));
        }
        // zanca cromada del lado abierto y baranda de vidrio inclinada
        float xe = xs + tread * N; var a = new Vector3(xs, yb, za - 0.05f); var b = new Vector3(xe, y1, za - 0.05f);
        var along = b - a;
        Box(P.chrome, (a + b) / 2 + Vector3.down * 0.15f, along, Vector3.Cross(Vector3.forward, along), Vector3.forward, new Vector3(along.magnitude / 2, 0.12f, 0.04f));
        {
            int i0 = P.glass.v.Count; var up = Vector3.up * 1.0f; var nz = Vector3.back;
            foreach (var s in new[] { 1, -1 })
            {
                int k = P.glass.v.Count; var nn = nz * s;
                P.glass.Add(a, nn, Vector2.zero); P.glass.Add(b, nn, Vector2.right); P.glass.Add(a + up, nn, Vector2.up); P.glass.Add(b + up, nn, Vector2.one);
                P.glass.Tri(k, k + 1, k + 2, nn); P.glass.Tri(k + 2, k + 1, k + 3, nn);
                int c = P.col.v.Count;
                P.col.Add(a, nn, Vector2.zero); P.col.Add(b, nn, Vector2.zero); P.col.Add(a + up * 1.1f, nn, Vector2.zero); P.col.Add(b + up * 1.1f, nn, Vector2.zero);
                P.col.Tri(c, c + 1, c + 2, nn); P.col.Tri(c + 2, c + 1, c + 3, nn);
            }
            Sweep(P.chrome, new List<Vector3> { a + up * 1.03f, b + up * 1.03f }, new List<Vector3> { Vector3.back, Vector3.back }, new[] { Circle(Vector2.zero, 0.035f) });
        }
        // rampa invisible (los escalones no tienen collider: en VR se sube suave)
        var ramp = new GameObject("Stair_Ramp"); ramp.transform.SetParent(root.transform);
        var rc = ramp.AddComponent<BoxCollider>();
        var r0 = new Vector3(xs - 0.05f, yb, (za + zb) / 2); var r1 = new Vector3(xe, y1, (za + zb) / 2); var rd = r1 - r0;
        ramp.transform.position = (r0 + r1) / 2 + Vector3.Cross(rd, Vector3.forward).normalized * 0.05f;
        ramp.transform.rotation = Quaternion.FromToRotation(Vector3.right, rd.normalized);
        rc.size = new Vector3(rd.magnitude, 0.1f, zb - za);
        ramp.isStatic = true;

        // --- barandas de vidrio de la azotea: perímetro + alrededor del hueco
        void Rail(Vector3 p0, Vector3 p1)
        {
            var path = new List<Vector3> { p0, p1 }; var d = (p1 - p0).normalized; var o = Vector3.Cross(Vector3.up, d);
            var outs = new List<Vector3> { o, o };
            Sweep(P.glass, path, outs, new[] { new[] { new Vector2(0, y1), new Vector2(0, y1 + 1.0f) } }, true);
            Sweep(P.col, path, outs, new[] { new[] { new Vector2(0, y1), new Vector2(0, y1 + 1.1f) } }, true);
            Sweep(P.chrome, path, outs, new[] { Circle(new Vector2(0, y1 + 1.05f), 0.035f) });
            float L = (p1 - p0).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(L / 1.5f));
            for (int i = 0; i <= n; i++) Box(P.chrome, Vector3.Lerp(p0, p1, i / (float)n) + Vector3.up * (y1 + 0.52f), d, Vector3.up, o, new Vector3(0.02f, 0.52f, 0.03f));
        }
        float e = 0.12f;
        Rail(new Vector3(-28f + e, 0, 48f - e), new Vector3(28f - e, 0, 48f - e));
        Rail(new Vector3(-28f + e, 0, 28.3f), new Vector3(-28f + e, 0, 48f - e));
        Rail(new Vector3(28f - e, 0, 28.3f), new Vector3(28f - e, 0, 48f - e));
        Rail(new Vector3(-16.5f, 0, 28f + e), new Vector3(16.5f, 0, 28f + e));
        Rail(new Vector3(hx0 - e, 0, hz0 - e), new Vector3(hx0 - e, 0, 48f - e));
        Rail(new Vector3(hx0 - e, 0, hz0 - e), new Vector3(hx1, 0, hz0 - e));

        // --- cúpula geodésica de Mother Bimbo (r 6 sobre el RoofPad, y 6.93), puerta a 150°
        var oldDome = GameObject.Find("BimboMansion_Graybox/08_DomeMother/GlassDome");
        if (oldDome != null) oldDome.SetActive(false);
        var dc = new Vector3(0, 0, 38); const float R6 = 6f, yd = 6.93f, doorA = 150f, doorH = 2.6f;
        float doorHalf = Mathf.Asin(1.3f / R6) * Mathf.Rad2Deg;
        bool DoorSkip(Vector3 p) => p.y < yd + doorH && Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(p.z - dc.z, p.x - dc.x) * Mathf.Rad2Deg, doorA)) < doorHalf;
        var cap = new List<Vector2>();
        for (int i = 16; i >= 0; i--) { float t = i * Mathf.PI * 0.5f / 16; cap.Add(new Vector2(R6 * Mathf.Cos(t), yd + R6 * Mathf.Sin(t))); }
        Lathe(P.glass, dc, new[] { cap.ToArray() }, 120, DoorSkip, true);
        Lathe(P.col, dc, new[] { cap.ToArray() }, 48, DoorSkip, true);
        Lathe(P.chrome, dc, Rect(R6 - 0.1f, R6 + 0.15f, yd, yd + 0.2f), 120, DoorSkip);
        Lathe(P.neon, dc, Rect(R6 + 0.15f, R6 + 0.2f, yd, yd + 0.05f), 120, DoorSkip);
        foreach (var el in new[] { 15f, 30f, 45f, 60f, 75f })
        {
            float t = el * Mathf.Deg2Rad; var pc = new Vector2(R6 * Mathf.Cos(t) + 0.02f, yd + R6 * Mathf.Sin(t));
            Lathe(P.chrome, dc, new[] { Circle(pc, 0.035f, 6) }, 120, DoorSkip);
        }
        for (int k = 0; k < 24; k++)
        {
            float az = k * Mathf.PI * 2 / 24; var dir = new Vector3(Mathf.Cos(az), 0, Mathf.Sin(az)); var side = Vector3.Cross(Vector3.up, dir);
            for (int i = 0; i < 16; i++)
            {
                float e0 = i * Mathf.PI * 0.5f / 16, e1 = (i + 1) * Mathf.PI * 0.5f / 16;
                var p0 = dc + dir * (R6 * Mathf.Cos(e0) + 0.02f) + Vector3.up * (yd + R6 * Mathf.Sin(e0));
                var p1 = dc + dir * (R6 * Mathf.Cos(e1) + 0.02f) + Vector3.up * (yd + R6 * Mathf.Sin(e1));
                if (DoorSkip((p0 + p1) / 2)) continue;
                var al = p1 - p0;
                Box(P.chrome, (p0 + p1) / 2, side, al, Vector3.Cross(side, al), new Vector3(0.03f, al.magnitude / 2 + 0.01f, 0.035f));
            }
        }
        // marco de la puerta (arco cromado) + letrero neón
        {
            float ar = doorA * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Cos(ar), 0, Mathf.Sin(ar)); var side = Vector3.Cross(Vector3.up, dir);
            var pc = dc + dir * (R6 * Mathf.Cos(Mathf.Asin(doorH / R6)) + 0.05f);
            foreach (var s in new[] { -1f, 1f })
                Box(P.chrome, dc + dir * (Mathf.Sqrt(R6 * R6 - 1.3f * 1.3f) + 0.05f) + side * 1.3f * s + Vector3.up * (yd + doorH / 2), side, Vector3.up, dir, new Vector3(0.06f, doorH / 2, 0.08f));
            Box(P.chrome, dc + dir * (Mathf.Sqrt(R6 * R6 - 1.3f * 1.3f) + 0.05f) + Vector3.up * (yd + doorH), side, Vector3.up, dir, new Vector3(1.36f, 0.06f, 0.08f));
            Box(P.neon, dc + dir * (Mathf.Sqrt(R6 * R6 - 1.3f * 1.3f) + 0.15f) + Vector3.up * (yd + doorH + 0.02f), side, Vector3.up, dir, new Vector3(1.2f, 0.02f, 0.02f));
        }
        Lathe(P.chrome, dc + Vector3.up * (yd + R6), new[] { Circle(new Vector2(0, 0.1f), 0.3f, 12) }, 24);

        var go = new GameObject("RoofDome"); go.transform.SetParent(root.transform);
        Emit(go, "Roof", P, pearl, glass, chrome, neon);

        // anillos del cerebro: casi horizontales (estaban parados como platos); se visten en 3D
        var rots = new[] { new Vector3(10, 0, 0), new Vector3(-12, 60, 8), new Vector3(6, 120, -14) };
        for (int i = 0; i < 3; i++) { var o = GameObject.Find("BimboMansion_Graybox/08_DomeMother/MotherBrain/Orbit_" + i); if (o != null) o.transform.eulerAngles = rots[i]; }

        log.Append($"techo en 3 piezas con hueco · escalera de {N} escalones + rampa VR ({old0} escalones viejos apagados) · parapeto de vidrio · cúpula geodésica con puerta · ");
        var scene = root.scene;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    static string FixCylinderColliders()
    {
        int solid = 0, none = 0; var noneNames = new List<string>();
        foreach (var cc in Object.FindObjectsOfType<CapsuleCollider>(true))
        {
            if (!cc.enabled) continue;
            var mf = cc.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name != "Cyl72") continue;
            cc.enabled = false;
            if (NoCollider.IsMatch(cc.name)) { none++; noneNames.Add(cc.name); continue; }
            var mc = cc.GetComponent<MeshCollider>(); if (mc == null) mc = cc.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh; mc.convex = true; solid++;
        }
        // la esfera del domo viejo también era maciza
        var gd = GameObject.Find("BimboMansion_Graybox/08_DomeMother/GlassDome");
        if (gd != null) foreach (var sc in gd.GetComponents<SphereCollider>()) sc.enabled = false;
        return $"colliders de cilindro: {solid} sólidos con forma real, {none} sin collider ({string.Join(", ", noneNames)}) · ";
    }
}
