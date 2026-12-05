using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Graybox según ~/MansionBimbo/BRIEF_ARQUITECTURA.md (fuente de verdad del layout).
/// Menú: Bimbo Mansion / Build Graybox
/// Batch: -executeMethod BimboMansionGraybox.Build
/// </summary>
public static class BimboMansionGraybox
{
    const string ScenePath = "Assets/BimboMansion/Scenes/BimboMansion.unity";
    const string RootName = "BimboMansion_Graybox";

    // Escala real (brief)
    const float DoorH = 2.1f;
    const float Ceiling = 3.0f;
    const float DoubleH = 6.0f;
    const float Floor1 = 3.2f;      // losa 1º
    const float RoofY = 6.8f;       // azotea
    const float SubY = -4.2f;       // piso subnivel
    const float SubH = 3.6f;

    // Mar / acantilado al sur (−Z)
    const float CliffZ = -14f;
    const float SeaZ0 = -40f;

    static Material _wall, _glass, _floor, _pink, _barbie, _lavender, _cyan, _dark, _water, _chrome, _blackrose;

    [MenuItem("Bimbo Mansion/Build Graybox")]
    public static void Build()
    {
        EnsureScene();
        ClearPrevious();
        CreateMaterials();

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Blackrose graybox");

        BuildTerrainAndSea(root.transform);
        BuildBarbiePool(root.transform);
        BuildTowersAndShell(root.transform);
        BuildExteriorSocial(root.transform);
        BuildGroundFloor(root.transform);
        BuildFirstFloor(root.transform);
        BuildSublevel(root.transform);
        BuildDomeMother(root.transform);
        BuildTrackGraybox(root.transform);
        RelocateSpawn();

        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("[BimboMansion] Graybox Blackrose OK (BRIEF_ARQUITECTURA.md).");
#if UNITY_EDITOR
        if (Application.isBatchMode)
            EditorApplication.Exit(0);
#endif
    }

    [MenuItem("Bimbo Mansion/Clear Graybox")]
    public static void ClearMenu()
    {
        EnsureScene();
        ClearPrevious();
        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
    }

    // ------------------------------------------------------------------ setup

    static void EnsureScene()
    {
        if (SceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    static void ClearPrevious()
    {
        var old = GameObject.Find(RootName);
        if (old) Object.DestroyImmediate(old);
    }

    static void CreateMaterials()
    {
        _wall = Mat("GB_Wall", Hex(0xFFE6F2), 0.55f);
        _glass = Mat("GB_Glass", new Color(0.7f, 0.9f, 1f, 0.28f), 0.05f, true);
        _floor = Mat("GB_Floor", Hex(0xFFF5FA), 0.2f);
        _pink = Mat("GB_Pink", Hex(0xFF4FB8), 0.35f);
        _barbie = Mat("GB_Barbie", Hex(0xE0218A), 0.35f);
        _lavender = Mat("GB_Lavender", Hex(0xC9A7FF), 0.4f);
        _cyan = Mat("GB_Cyan", Hex(0x3FF3FF), 0.3f);
        _dark = Mat("GB_Dark", Hex(0x1A0A14), 0.45f);
        _water = Mat("GB_Water", new Color(0.2f, 0.75f, 0.95f, 0.65f), 0.05f, true);
        _chrome = Mat("GB_Chrome", Hex(0xD8D8E8), 0.95f);
        _blackrose = Mat("GB_Blackrose", Hex(0x7A1033), 0.25f);
    }

    static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }

    static Material Mat(string name, Color c, float smooth, bool transparent = false)
    {
        var path = $"Assets/BimboMansion/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard")) { name = name };
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = c;
        m.SetFloat("_Glossiness", smooth);
        if (transparent)
        {
            m.SetFloat("_Mode", 3);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Transform G(Transform p, string n)
    {
        var go = new GameObject(n);
        go.transform.SetParent(p, false);
        return go.transform;
    }

    static GameObject Box(Transform p, string n, Vector3 c, Vector3 s, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = n; go.transform.SetParent(p, false);
        go.transform.position = c; go.transform.localScale = s;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static GameObject Cyl(Transform p, string n, Vector3 c, Vector3 s, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = n; go.transform.SetParent(p, false);
        go.transform.position = c; go.transform.localScale = s;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static GameObject Slab(Transform p, string n, float x0, float x1, float z0, float z1, float y, Material m, float thick = 0.1f)
    {
        return Box(p, n, new Vector3((x0 + x1) * 0.5f, y, (z0 + z1) * 0.5f),
            new Vector3(x1 - x0, thick, z1 - z0), m);
    }

    static void Label(Transform p, string text, Vector3 pos, float charSize = 0.07f)
    {
        var go = new GameObject("Label_" + text);
        go.transform.SetParent(p, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        var tm = go.AddComponent<TextMesh>();
        tm.text = text; tm.fontSize = 42; tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.color = Hex(0xE0218A);
    }

    static void WallX(Transform p, string n, float z, float x0, float x1, float y0, float h, Material m, params float[] gaps)
    {
        foreach (var s in Subtract(x0, x1, gaps))
        {
            float len = s.y - s.x; if (len < 0.05f) continue;
            Box(p, n, new Vector3((s.x + s.y) * 0.5f, y0 + h * 0.5f, z), new Vector3(len, h, 0.18f), m);
        }
        for (int i = 0; i + 1 < gaps.Length; i += 2)
        {
            float a = gaps[i], b = gaps[i + 1], lintel = Mathf.Max(0.2f, h - DoorH);
            Box(p, n + "_lintel", new Vector3((a + b) * 0.5f, y0 + DoorH + lintel * 0.5f, z),
                new Vector3(b - a, lintel, 0.18f), m);
        }
    }

    static void WallZ(Transform p, string n, float x, float z0, float z1, float y0, float h, Material m, params float[] gaps)
    {
        foreach (var s in Subtract(z0, z1, gaps))
        {
            float len = s.y - s.x; if (len < 0.05f) continue;
            Box(p, n, new Vector3(x, y0 + h * 0.5f, (s.x + s.y) * 0.5f), new Vector3(0.18f, h, len), m);
        }
        for (int i = 0; i + 1 < gaps.Length; i += 2)
        {
            float a = gaps[i], b = gaps[i + 1], lintel = Mathf.Max(0.2f, h - DoorH);
            Box(p, n + "_lintel", new Vector3(x, y0 + DoorH + lintel * 0.5f, (a + b) * 0.5f),
                new Vector3(0.18f, lintel, b - a), m);
        }
    }

    static List<Vector2> Subtract(float a, float b, float[] gaps)
    {
        var spans = new List<Vector2> { new Vector2(a, b) };
        if (gaps == null || gaps.Length < 2) return spans;
        for (int i = 0; i + 1 < gaps.Length; i += 2)
        {
            float g0 = Mathf.Min(gaps[i], gaps[i + 1]), g1 = Mathf.Max(gaps[i], gaps[i + 1]);
            var next = new List<Vector2>();
            foreach (var s in spans)
            {
                if (g1 <= s.x || g0 >= s.y) { next.Add(s); continue; }
                if (g0 > s.x) next.Add(new Vector2(s.x, g0));
                if (g1 < s.y) next.Add(new Vector2(g1, s.y));
            }
            spans = next;
        }
        return spans;
    }

    // ------------------------------------------------------------------ 1 terreno + mar

    static void BuildTerrainAndSea(Transform root)
    {
        var t = G(root, "01_TerrainSea");
        // Plataforma de la propiedad
        Slab(t, "Lot", -55f, 55f, CliffZ, 55f, -0.05f, _floor, 0.2f);
        // Acantilado
        Box(t, "CliffFace", new Vector3(0f, -6f, CliffZ - 0.5f), new Vector3(120f, 12f, 1.2f), _dark);
        // Mar (plano lejano)
        Slab(t, "Ocean", -80f, 80f, SeaZ0, CliffZ - 1f, -8f, _water, 0.3f);
        // Playa abajo
        Slab(t, "Beach", -40f, 40f, CliffZ - 12f, CliffZ - 1f, -7.5f, Mat("GB_Sand", Hex(0xF2D6A8), 0.7f), 0.4f);
        Label(t, "MAR / ACANTILADO", new Vector3(0f, 2f, CliffZ - 6f));
    }

    // ------------------------------------------------------------------ 2 piscina Barbie + canal

    static void BuildBarbiePool(Transform root)
    {
        var t = G(root, "02_BarbiePool");
        // Cabeza (~14×9 m): óvalo aproximado con cilindro aplastado + "cara"
        // Centro de la cabeza
        float hx = 0f, hz = 10f;
        var head = Cyl(t, "PoolHead", new Vector3(hx, -0.55f, hz), new Vector3(14f, 0.55f, 9f), _dark);
        var water = Cyl(t, "PoolWater", new Vector3(hx, -0.08f, hz), new Vector3(13.4f, 0.08f, 8.5f), _water);
        // Flequillo / corona (bloque frontal norte)
        Box(t, "PoolBang", new Vector3(0f, -0.4f, hz + 3.2f), new Vector3(8f, 0.7f, 2.2f), _dark);
        Cyl(t, "PoolBangWater", new Vector3(0f, -0.08f, hz + 3.2f), new Vector3(7.4f, 0.08f, 1.8f), _water);

        // Cola de caballo → canal hacia el acantilado (sur)
        // Arranca en la nuca (sur de la cabeza) y se alarga hasta el borde infinito
        float canalX = 3.5f; // offset lateral tipo cola
        Slab(t, "PonytailCanal_basin", canalX - 1.6f, canalX + 1.6f, CliffZ + 0.5f, hz - 3.5f, -0.7f, _dark, 1.0f);
        Slab(t, "PonytailCanal_water", canalX - 1.3f, canalX + 1.3f, CliffZ + 0.8f, hz - 3.8f, -0.1f, _water, 0.12f);
        // Borde infinito sobre el mar
        Box(t, "InfinityEdge", new Vector3(canalX, -0.25f, CliffZ + 0.2f), new Vector3(3.4f, 0.15f, 1.2f), _cyan);
        Box(t, "InfinitySpill", new Vector3(canalX, -2f, CliffZ - 1.5f), new Vector3(2.4f, 3.5f, 0.3f), _water);

        // Borde mármol
        Cyl(t, "PoolRim", new Vector3(hx, 0.02f, hz), new Vector3(14.6f, 0.05f, 9.5f), _floor);

        // Luces subacuáticas placeholder
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f;
            Cyl(t, $"PoolLight_{i}", new Vector3(Mathf.Cos(a) * 5f, -0.5f, hz + Mathf.Sin(a) * 3.2f),
                new Vector3(0.3f, 0.1f, 0.3f), i % 2 == 0 ? _pink : _cyan);
        }

        Label(t, "PISCINA BARBIE + COLA → INFINITO", new Vector3(0f, 1.8f, hz));
    }

    // ------------------------------------------------------------------ 3 torres en U + cascarón

    static void BuildTowersAndShell(Transform root)
    {
        var t = G(root, "03_TowersShell");

        // Torres circulares rodeando la piscina en U (abierta al mar/sur)
        //   NW -------- N -------- NE
        //   |                      |
        //   SW                    SE
        BuildTower(t, "Tower_SW", new Vector3(-20f, 0f, 2f), _lavender, "SUITE LAVANDA");
        BuildTower(t, "Tower_SE", new Vector3(20f, 0f, 2f), _cyan, "SUITE CIAN");
        BuildTower(t, "Tower_NW", new Vector3(-22f, 0f, 26f), _pink, "SUITE ROSA");
        BuildTower(t, "Tower_NE", new Vector3(22f, 0f, 26f), _blackrose, "SUITE BLACKROSE");

        // Cuerpo norte rectangular (hall / salón / cocina) — doble altura en el centro
        Slab(t, "MainFloor", -28f, 28f, 28f, 48f, 0.05f, _floor);
        // Fachada sur del cuerpo (hacia piscina): cristal piso a techo con entrada
        WallX(t, "MainSouthGlass", 28f, -28f, 28f, 0f, DoubleH, _glass, -2f, 2f);
        Box(t, "EntryNeon", new Vector3(0f, DoubleH - 0.15f, 28f), new Vector3(5f, 0.2f, 0.2f), _pink);
        WallX(t, "MainNorth", 48f, -28f, 28f, 0f, Floor1 + Ceiling, _wall);
        WallZ(t, "MainWest", -28f, 28f, 48f, 0f, Floor1 + Ceiling, _wall, 36f, 38f);
        WallZ(t, "MainEast", 28f, 28f, 48f, 0f, Floor1 + Ceiling, _wall, 36f, 38f);

        // Techo / losa 1º (hueco atrio central x -6..6, z 30..40)
        Slab(t, "Slab_W", -28f, -6f, 28f, 48f, Floor1, _floor);
        Slab(t, "Slab_E", 6f, 28f, 28f, 48f, Floor1, _floor);
        Slab(t, "Slab_N", -6f, 6f, 40f, 48f, Floor1, _floor);
        // Techo superior sobre 1º
        Slab(t, "RoofSlab", -28f, 28f, 28f, 48f, RoofY, _floor, 0.25f);

        // Escalera flotante (atrio)
        var stairs = G(t, "FloatingStairs");
        for (int i = 0; i < 16; i++)
        {
            float z = 38f + i * 0.35f;
            float y = (i + 1) * Floor1 / 16f;
            Box(stairs, $"Step_{i}", new Vector3(4.5f, y, z), new Vector3(2.4f, 0.08f, 0.32f),
                i % 4 == 3 ? _chrome : _wall);
        }

        // Pasarelas a torres
        Slab(t, "Bridge_SW", -20f, -12f, 6f, 10f, 0.05f, _floor);
        Slab(t, "Bridge_SE", 12f, 20f, 6f, 10f, 0.05f, _floor);
        Slab(t, "Bridge_NW", -22f, -14f, 24f, 30f, 0.05f, _floor);
        Slab(t, "Bridge_NE", 14f, 22f, 24f, 30f, 0.05f, _floor);

        Label(t, "HALL DOBLE ALTURA", new Vector3(0f, 3f, 36f));
    }

    static void BuildTower(Transform p, string name, Vector3 basePos, Material accent, string label)
    {
        var t = G(p, name);
        float r = 5.5f;
        // PB
        Cyl(t, "Drum0", basePos + new Vector3(0f, Ceiling * 0.5f, 0f), new Vector3(r * 2f, Ceiling * 0.5f, r * 2f), _wall);
        // Anillo de cristal
        Cyl(t, "Glass0", basePos + new Vector3(0f, Ceiling * 0.5f, 0f), new Vector3(r * 2.05f, Ceiling * 0.45f, r * 2.05f), _glass);
        // 1º
        Cyl(t, "Drum1", basePos + new Vector3(0f, Floor1 + Ceiling * 0.5f, 0f), new Vector3(r * 2f, Ceiling * 0.5f, r * 2f), _wall);
        Cyl(t, "Glass1", basePos + new Vector3(0f, Floor1 + Ceiling * 0.5f, 0f), new Vector3(r * 2.05f, Ceiling * 0.45f, r * 2.05f), _glass);
        // Corona / acento
        Cyl(t, "Crown", basePos + new Vector3(0f, Floor1 + Ceiling + 0.15f, 0f), new Vector3(r * 2.1f, 0.15f, r * 2.1f), accent);
        // Piso interior
        Cyl(t, "Floor0", basePos + new Vector3(0f, 0.05f, 0f), new Vector3(r * 1.9f, 0.05f, r * 1.9f), _floor);
        Cyl(t, "Floor1", basePos + new Vector3(0f, Floor1 + 0.05f, 0f), new Vector3(r * 1.9f, 0.05f, r * 1.9f), _floor);
        Label(t, label, basePos + new Vector3(0f, 1.6f, 0f), 0.05f);
    }

    // ------------------------------------------------------------------ 4 exterior social

    static void BuildExteriorSocial(Transform root)
    {
        var t = G(root, "04_ExteriorSocial");
        // Terraza alrededor de la piscina
        Slab(t, "TerraceDeck", -16f, 16f, 2f, 18f, 0.02f, _floor, 0.06f);
        // Jacuzzi redondo
        Cyl(t, "Jacuzzi", new Vector3(-10f, 0.25f, 18f), new Vector3(4f, 0.25f, 4f), _wall);
        Cyl(t, "JacuzziWater", new Vector3(-10f, 0.45f, 18f), new Vector3(3.4f, 0.08f, 3.4f), _water);
        Label(t, "JACUZZI", new Vector3(-10f, 1.5f, 18f), 0.05f);
        // Barra exterior
        Box(t, "OutdoorBar", new Vector3(10f, 0.55f, 17f), new Vector3(5f, 1.1f, 0.8f), _barbie);
        Label(t, "BAR TERRAZA", new Vector3(10f, 1.8f, 17f), 0.05f);
        // Zona fiesta / DJ
        Slab(t, "DanceFloor", -6f, 6f, 19f, 24f, 0.03f, _pink, 0.06f);
        Box(t, "DJBooth", new Vector3(0f, 0.5f, 23.5f), new Vector3(2.5f, 1f, 1.2f), _dark);
        Label(t, "ZONA FIESTA", new Vector3(0f, 1.5f, 21f), 0.05f);
        // Tumbonas
        for (int i = 0; i < 6; i++)
            Box(t, $"Lounger_{i}", new Vector3(-12f + i * 4.5f, 0.2f, 4f), new Vector3(0.8f, 0.25f, 2f), _pink);
        // Jardín rosas negras / rosadas
        for (int i = 0; i < 10; i++)
        {
            float x = -30f + i * 6.5f;
            Cyl(t, $"Rose_{i}", new Vector3(x, 0.6f, 50f), new Vector3(0.4f, 0.6f, 0.4f), i % 3 == 0 ? _blackrose : _pink);
        }
        Label(t, "JARDIN ROSAS NEGRAS", new Vector3(0f, 1.5f, 50f), 0.05f);
        // Garaje / paddock (oeste, hacia circuito)
        Slab(t, "Paddock", -55f, -32f, 20f, 40f, 0.02f, _dark, 0.08f);
        Box(t, "Garage", new Vector3(-48f, 2f, 35f), new Vector3(12f, 4f, 10f), _wall);
        Label(t, "GARAJE / PADDOCK", new Vector3(-48f, 4.5f, 35f), 0.06f);
    }

    // ------------------------------------------------------------------ 5 planta baja

    static void BuildGroundFloor(Transform root)
    {
        var t = G(root, "05_PlantaBaja");

        // Rosa negra monumental (firma Blackrose) en el hall
        var rose = G(t, "BlackRoseMonument");
        Cyl(rose, "Stem", new Vector3(0f, 1.5f, 34f), new Vector3(0.25f, 1.5f, 0.25f), _dark);
        Cyl(rose, "Bloom", new Vector3(0f, 3.4f, 34f), new Vector3(2.2f, 0.8f, 2.2f), _blackrose);
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * 360f;
            var petal = Box(rose, $"Petal_{i}", new Vector3(0f, 3.4f, 34f), new Vector3(1.4f, 0.08f, 0.7f), _blackrose);
            petal.transform.rotation = Quaternion.Euler(15f, a, 25f);
        }
        Label(t, "ROSA NEGRA BLACKROSE", new Vector3(0f, 5f, 34f), 0.05f);

        // Planta abierta: salón (oeste) + comedor (centro-norte) + cocina (este)
        WallZ(t, "Part_salon", -10f, 28f, 42f, 0f, Ceiling, _wall, 32f, 34f); // semiabierto
        Label(t, "SALON + VIDEOWALL", new Vector3(-18f, 2f, 36f));
        Box(t, "Videowall", new Vector3(-26.5f, 1.8f, 38f), new Vector3(0.12f, 3.2f, 8f), _dark);
        Label(t, "VIDEOWALL", new Vector3(-25f, 3.6f, 38f), 0.05f);

        Label(t, "COMEDOR", new Vector3(0f, 2f, 44f));
        Box(t, "DiningTable", new Vector3(0f, 0.4f, 44f), new Vector3(4f, 0.8f, 1.6f), _chrome);

        Label(t, "COCINA / ISLA ROSA", new Vector3(16f, 2f, 36f));
        Box(t, "KitchenIsland", new Vector3(16f, 0.5f, 36f), new Vector3(4.5f, 1f, 1.4f), _barbie);
        Box(t, "KitchenBar", new Vector3(22f, 0.55f, 42f), new Vector3(0.8f, 1.1f, 5f), _pink);

        // Home cinema (ala este anexa)
        var cine = G(t, "HomeCinema");
        Slab(cine, "Floor", 28f, 44f, 30f, 46f, 0.05f, _dark);
        WallX(cine, "S", 30f, 28f, 44f, 0f, Ceiling, _dark, 34f, 36f);
        WallX(cine, "N", 46f, 28f, 44f, 0f, Ceiling, _dark);
        WallZ(cine, "W", 28f, 30f, 46f, 0f, Ceiling, _dark, 36f, 38f);
        WallZ(cine, "E", 44f, 30f, 46f, 0f, Ceiling, _dark);
        Box(cine, "Screen", new Vector3(43.5f, 2.1f, 38f), new Vector3(0.12f, 3.8f, 6.5f), _dark);
        Label(cine, "HOME CINEMA · SIN SENAL", new Vector3(36f, 3.5f, 38f), 0.055f);
        Box(cine, "Sofa1", new Vector3(34f, 0.4f, 38f), new Vector3(1.4f, 0.8f, 4f), _pink);
        Box(cine, "Sofa2", new Vector3(31f, 0.4f, 38f), new Vector3(1.4f, 0.8f, 4f), _lavender);

        // Sala de juegos (ala oeste)
        var games = G(t, "GameRoom");
        Slab(games, "Floor", -44f, -28f, 30f, 46f, 0.05f, _floor);
        WallX(games, "S", 30f, -44f, -28f, 0f, Ceiling, _wall, -36f, -34f);
        WallX(games, "N", 46f, -44f, -28f, 0f, Ceiling, _wall);
        WallZ(games, "W", -44f, 30f, 46f, 0f, Ceiling, _wall);
        WallZ(games, "E", -28f, 30f, 46f, 0f, Ceiling, _wall, 36f, 38f);
        Label(games, "SALA DE JUEGOS", new Vector3(-36f, 2.2f, 38f));
        Box(games, "PoolTable", new Vector3(-40f, 0.45f, 34f), new Vector3(2.4f, 0.9f, 1.3f), _cyan);
        Box(games, "AirHockey", new Vector3(-40f, 0.45f, 40f), new Vector3(2.2f, 0.9f, 1.2f), _pink);
        Box(games, "PingPong", new Vector3(-33f, 0.4f, 34f), new Vector3(2.7f, 0.8f, 1.5f), _wall);
        Box(games, "Darts", new Vector3(-29f, 1.5f, 43f), new Vector3(0.1f, 1f, 1f), _dark);
        Box(games, "Arcade", new Vector3(-33f, 0.9f, 43f), new Vector3(0.8f, 1.8f, 0.8f), _dark);
        Box(games, "BoardGames", new Vector3(-36f, 0.35f, 42f), new Vector3(1.2f, 0.7f, 1.2f), _lavender);

        // Gimnasio (norte-oeste)
        var gym = G(t, "Gym");
        Slab(gym, "Floor", -28f, -8f, 48f, 60f, 0.05f, _floor);
        WallX(gym, "S", 48f, -28f, -8f, 0f, Ceiling, _wall, -20f, -18f);
        WallX(gym, "N", 60f, -28f, -8f, 0f, Ceiling, _glass);
        WallZ(gym, "W", -28f, 48f, 60f, 0f, Ceiling, _wall);
        WallZ(gym, "E", -8f, 48f, 60f, 0f, Ceiling, _wall);
        Label(gym, "GIMNASIO", new Vector3(-18f, 2f, 54f));
        Box(gym, "Treadmill1", new Vector3(-24f, 0.4f, 56f), new Vector3(0.8f, 0.8f, 2f), _dark);
        Box(gym, "Treadmill2", new Vector3(-22f, 0.4f, 56f), new Vector3(0.8f, 0.8f, 2f), _dark);
        Box(gym, "Weights", new Vector3(-14f, 0.3f, 52f), new Vector3(3f, 0.6f, 1.5f), _chrome);
        Slab(gym, "Yoga", -16f, -10f, 56f, 59f, 0.04f, _lavender, 0.05f);

        // Spa (norte-este)
        var spa = G(t, "Spa");
        Slab(spa, "Floor", 8f, 28f, 48f, 60f, 0.05f, _floor);
        WallX(spa, "S", 48f, 8f, 28f, 0f, Ceiling, _wall, 16f, 18f);
        WallX(spa, "N", 60f, 8f, 28f, 0f, Ceiling, _glass);
        WallZ(spa, "W", 8f, 48f, 60f, 0f, Ceiling, _wall);
        WallZ(spa, "E", 28f, 48f, 60f, 0f, Ceiling, _wall);
        Label(spa, "SPA / BELLEZA", new Vector3(18f, 2f, 54f));
        Box(spa, "Vanity1", new Vector3(12f, 0.5f, 58f), new Vector3(1.8f, 1f, 0.6f), _pink);
        Box(spa, "Vanity2", new Vector3(18f, 0.5f, 58f), new Vector3(1.8f, 1f, 0.6f), _pink);
        Cyl(spa, "SpaTub", new Vector3(24f, 0.3f, 54f), new Vector3(2.8f, 0.3f, 2.8f), _cyan);

        // Ascensor discreto al subnivel (hall)
        var elev = Cyl(t, "Elevator_Sub", new Vector3(-4f, 1.5f, 46f), new Vector3(2.4f, 1.5f, 2.4f), _glass);
        Label(t, "ASCENSOR → SUBNIVEL", new Vector3(-4f, 3.5f, 46f), 0.045f);
    }

    // ------------------------------------------------------------------ 6 primer piso

    static void BuildFirstFloor(Transform root)
    {
        var t = G(root, "06_PrimerPiso");
        // Suite principal (centro norte, ventanal al mar vía atrio/oeste)
        WallX(t, "SuiteS", 40f, -6f, 10f, Floor1, Ceiling, _wall, 0f, 2f);
        WallZ(t, "SuiteW", -6f, 40f, 48f, Floor1, Ceiling, _glass);
        WallZ(t, "SuiteE", 10f, 40f, 48f, Floor1, Ceiling, _wall);
        Label(t, "SUITE PRINCIPAL", new Vector3(2f, Floor1 + 1.8f, 44f));
        // Cama central
        Box(t, "MasterBed", new Vector3(2f, Floor1 + 0.4f, 44f), new Vector3(3.2f, 0.6f, 2.4f), _barbie);
        Box(t, "SofaLounge", new Vector3(-2f, Floor1 + 0.35f, 42f), new Vector3(2.5f, 0.7f, 1.2f), _lavender);

        // Vestidor boutique circular
        var closet = G(t, "VestidorCircular");
        Cyl(closet, "Drum", new Vector3(16f, Floor1 + Ceiling * 0.5f, 44f), new Vector3(7f, Ceiling * 0.5f, 7f), _wall);
        Cyl(closet, "Floor", new Vector3(16f, Floor1 + 0.05f, 44f), new Vector3(6.5f, 0.05f, 6.5f), _floor);
        Cyl(closet, "Mirror", new Vector3(16f, Floor1 + 1.5f, 44f), new Vector3(1.2f, 1.5f, 1.2f), _chrome);
        for (int i = 0; i < 12; i++)
        {
            float a = i / 12f * Mathf.PI * 2f;
            Box(closet, $"Rack_{i}",
                new Vector3(16f + Mathf.Cos(a) * 2.8f, Floor1 + 1.2f, 44f + Mathf.Sin(a) * 2.8f),
                new Vector3(0.15f, 2f, 0.8f), _pink);
        }
        Label(closet, "VESTIDOR BOUTIQUE", new Vector3(16f, Floor1 + 2.8f, 44f), 0.05f);

        // Mirador sobre la piscina (voladizo sur del 1º)
        Slab(t, "Mirador", -8f, 8f, 24f, 28f, Floor1, _glass, 0.12f);
        Label(t, "MIRADOR / LOUNGE", new Vector3(0f, Floor1 + 1.5f, 26f), 0.05f);

        // Escalera a azotea
        for (int i = 0; i < 10; i++)
        {
            Box(t, $"RoofStair_{i}", new Vector3(-8f, Floor1 + (i + 1) * (RoofY - Floor1) / 10f, 46f + i * 0.15f),
                new Vector3(1.8f, 0.08f, 0.35f), _chrome);
        }
    }

    // ------------------------------------------------------------------ 7 subnivel cyberpunk

    static void BuildSublevel(Transform root)
    {
        var t = G(root, "07_Subnivel");
        // Suelo general
        Slab(t, "SubFloor", -30f, 30f, 28f, 55f, SubY, _dark, 0.2f);
        // Muros perímetro
        WallX(t, "SubS", 28f, -30f, 30f, SubY, SubH, _dark, -5f, -3f);
        WallX(t, "SubN", 55f, -30f, 30f, SubY, SubH, _dark);
        WallZ(t, "SubW", -30f, 28f, 55f, SubY, SubH, _dark);
        WallZ(t, "SubE", 30f, 28f, 55f, SubY, SubH, _dark);
        // Techo = losa PB
        Slab(t, "SubCeiling", -30f, 30f, 28f, 55f, -0.3f, _dark, 0.3f);

        // Pozo del ascensor
        Cyl(t, "ElevShaft", new Vector3(-4f, SubY + SubH * 0.5f, 46f), new Vector3(2.6f, SubH * 0.5f, 2.6f), _cyan);

        // Pasillo LED
        Slab(t, "Corridor", -2f, 2f, 30f, 52f, SubY + 0.02f, _cyan, 0.05f);
        Label(t, "PASILLO NEON INSTITUTE", new Vector3(0f, SubY + 2f, 40f), 0.05f);

        // --- Sala de Operaciones (circular)
        var ops = G(t, "OpsRoom");
        Cyl(ops, "Floor", new Vector3(-16f, SubY + 0.05f, 42f), new Vector3(14f, 0.05f, 14f), _dark);
        Cyl(ops, "RingWall", new Vector3(-16f, SubY + SubH * 0.5f, 42f), new Vector3(14.5f, SubH * 0.48f, 14.5f), _dark);
        // Mesa holográfica
        Cyl(ops, "HoloTable", new Vector3(-16f, SubY + 0.55f, 42f), new Vector3(5f, 0.5f, 5f), _chrome);
        Cyl(ops, "HoloMap", new Vector3(-16f, SubY + 1.3f, 42f), new Vector3(4.2f, 0.15f, 4.2f), _cyan);
        Label(ops, "MAPA BIMBOLAND (placeholder)", new Vector3(-16f, SubY + 2.2f, 42f), 0.045f);
        // Asientos comandante
        for (int i = 0; i < 5; i++)
        {
            float a = -60f + i * 30f;
            float rad = a * Mathf.Deg2Rad;
            Box(ops, $"Seat_{i}",
                new Vector3(-16f + Mathf.Cos(rad) * 4.5f, SubY + 0.45f, 42f + Mathf.Sin(rad) * 4.5f),
                new Vector3(0.7f, 0.9f, 0.7f), _pink);
        }
        // Muro pantallas
        for (int i = 0; i < 6; i++)
            Box(ops, $"OpsScreen_{i}", new Vector3(-22f + i * 0.05f, SubY + 1.8f, 47.5f - i * 0.2f),
                new Vector3(1.4f, 1.0f, 0.08f), _cyan);
        Label(ops, "SALA DE OPERACIONES", new Vector3(-16f, SubY + 3.2f, 42f), 0.05f);

        // --- Pieza hacker
        var hack = G(t, "HackerRoom");
        Slab(hack, "Floor", 6f, 26f, 32f, 48f, SubY + 0.05f, _dark);
        WallZ(hack, "W", 6f, 32f, 48f, SubY, SubH, _dark, 38f, 40f);
        WallZ(hack, "E", 26f, 32f, 48f, SubY, SubH, _dark);
        WallX(hack, "S", 32f, 6f, 26f, SubY, SubH, _dark);
        WallX(hack, "N", 48f, 6f, 26f, SubY, SubH, _dark);
        for (int r = 0; r < 3; r++)
        for (int c = 0; c < 5; c++)
            Box(hack, $"Mon_{r}_{c}", new Vector3(10f + c * 2.5f, SubY + 1.1f + r * 0.85f, 47.5f),
                new Vector3(2.2f, 0.7f, 0.08f), _cyan);
        Box(hack, "ServerRack", new Vector3(24f, SubY + 1.2f, 36f), new Vector3(0.8f, 2.4f, 1.2f), _pink);
        Box(hack, "CurvedDesk", new Vector3(16f, SubY + 0.4f, 42f), new Vector3(5f, 0.8f, 1.4f), _wall);
        // Ventana falsa ciudad nocturna
        Box(hack, "FakeCityWindow", new Vector3(25.8f, SubY + 1.8f, 40f), new Vector3(0.08f, 2.4f, 5f), _barbie);
        Label(hack, "PIEZA HACKER / PANEL", new Vector3(16f, SubY + 3f, 40f), 0.05f);

        // --- Gooncave (anillo de pantallas, SFW placeholders)
        var goon = G(t, "Gooncave");
        Cyl(goon, "Floor", new Vector3(0f, SubY + 0.05f, 34f), new Vector3(16f, 0.05f, 16f), _dark);
        Cyl(goon, "Ring", new Vector3(0f, SubY + SubH * 0.5f, 34f), new Vector3(16.5f, SubH * 0.48f, 16.5f), _blackrose);
        // Anillo de pantallas
        for (int i = 0; i < 16; i++)
        {
            float a = i / 16f * Mathf.PI * 2f;
            var scr = Box(goon, $"RingScreen_{i}",
                new Vector3(Mathf.Cos(a) * 7.2f, SubY + 1.6f, 34f + Mathf.Sin(a) * 7.2f),
                new Vector3(2.2f, 1.6f, 0.08f), _dark);
            scr.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
        }
        // Placeholders mantras / espirales (cubos emisivos)
        for (int i = 0; i < 4; i++)
        {
            float a = i / 4f * Mathf.PI * 2f + 0.4f;
            Cyl(goon, $"SpiralPh_{i}",
                new Vector3(Mathf.Cos(a) * 3f, SubY + 1.2f, 34f + Mathf.Sin(a) * 3f),
                new Vector3(1.2f, 1.2f, 1.2f), i % 2 == 0 ? _pink : _lavender);
        }
        Box(goon, "SofaRing", new Vector3(0f, SubY + 0.35f, 34f), new Vector3(4f, 0.7f, 4f), _pink);
        Label(goon, "GOONCAVE · PANTALLAS LOCALES", new Vector3(0f, SubY + 3.2f, 34f), 0.05f);
        Label(goon, "(SFW placeholders · mantras / espirales)", new Vector3(0f, SubY + 2.6f, 34f), 0.04f);
    }

    // ------------------------------------------------------------------ 8 domo Mother Bimbo

    static void BuildDomeMother(Transform root)
    {
        var t = G(root, "08_DomeMother");
        // Plataforma azotea central
        Cyl(t, "RoofPad", new Vector3(0f, RoofY + 0.05f, 38f), new Vector3(18f, 0.08f, 18f), _floor);
        // Domo geodésico aproximado (esfera aplastada de cristal)
        var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dome.name = "GlassDome";
        dome.transform.SetParent(t, false);
        dome.transform.position = new Vector3(0f, RoofY + 4f, 38f);
        dome.transform.localScale = new Vector3(12f, 7f, 12f);
        dome.GetComponent<MeshRenderer>().sharedMaterial = _glass;

        // Cerebro digital (esfera + anillos)
        var brain = G(t, "MotherBrain");
        Cyl(brain, "Core", new Vector3(0f, RoofY + 3.5f, 38f), new Vector3(2.4f, 1.2f, 2.4f), _pink);
        var coreSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        coreSphere.name = "NeuralSphere";
        coreSphere.transform.SetParent(brain, false);
        coreSphere.transform.position = new Vector3(0f, RoofY + 3.8f, 38f);
        coreSphere.transform.localScale = Vector3.one * 2.2f;
        coreSphere.GetComponent<MeshRenderer>().sharedMaterial = _cyan;

        // Anillos orbitales
        for (int i = 0; i < 3; i++)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = $"Orbit_{i}";
            ring.transform.SetParent(brain, false);
            ring.transform.position = new Vector3(0f, RoofY + 3.8f, 38f);
            ring.transform.localScale = new Vector3(3.5f + i * 0.8f, 0.03f, 3.5f + i * 0.8f);
            ring.transform.rotation = Quaternion.Euler(20f + i * 35f, i * 40f, 10f);
            ring.GetComponent<MeshRenderer>().sharedMaterial = i % 2 == 0 ? _lavender : _pink;
        }

        Label(t, "DOMO · MOTHER BIMBO", new Vector3(0f, RoofY + 8f, 38f), 0.07f);
        Label(t, "cerebro digital /live/madre", new Vector3(0f, RoofY + 7.2f, 38f), 0.045f);

        // Helipuerto / observación
        Cyl(t, "Helipad", new Vector3(18f, RoofY + 0.08f, 38f), new Vector3(10f, 0.06f, 10f), _dark);
        Box(t, "Heli_H", new Vector3(18f, RoofY + 0.12f, 38f), new Vector3(3.2f, 0.05f, 0.5f), _pink);
        Box(t, "Heli_H2", new Vector3(18f, RoofY + 0.12f, 38f), new Vector3(0.5f, 0.05f, 3.2f), _pink);
        Label(t, "HELIPUERTO / VISTA 360", new Vector3(18f, RoofY + 1.5f, 38f), 0.05f);

        // Asientos alrededor del cerebro
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2f;
            Box(t, $"ConnectSeat_{i}",
                new Vector3(Mathf.Cos(a) * 5f, RoofY + 0.35f, 38f + Mathf.Sin(a) * 5f),
                new Vector3(0.8f, 0.5f, 0.8f), _lavender);
        }
    }

    // ------------------------------------------------------------------ 9 circuito graybox

    static void BuildTrackGraybox(Transform root)
    {
        // A un costado (oeste), bordeando el acantilado. Spline real = hito 3.
        var t = G(root, "09_TrackGraybox");
        // Recta paddock → acantilado
        Slab(t, "Straight1", -90f, -55f, 22f, 30f, 0.02f, _dark, 0.08f);
        // Curva aproximada hacia el mar (tramos)
        Slab(t, "Bend1", -100f, -85f, 0f, 22f, 0.02f, _dark, 0.08f);
        Slab(t, "CliffRun", -110f, -70f, CliffZ + 2f, 2f, 0.02f, _dark, 0.08f);
        Slab(t, "Return", -70f, -55f, CliffZ + 2f, 20f, 0.02f, _dark, 0.08f);
        // Meta frente al paddock
        Box(t, "StartFinish", new Vector3(-55f, 1.5f, 26f), new Vector3(0.3f, 3f, 6f), _cyan);
        Label(t, "CIRCUITO (graybox) · hito 3 = spline", new Vector3(-80f, 3f, 15f), 0.06f);
        Label(t, "SALIDA / META", new Vector3(-55f, 3.5f, 26f), 0.05f);
    }

    // ------------------------------------------------------------------ spawn

    static void RelocateSpawn()
    {
        var spawn = GameObject.Find("Spawn") ?? new GameObject("Spawn");
        spawn.transform.position = new Vector3(0f, 0.15f, 29f); // entrada hall
        spawn.transform.rotation = Quaternion.identity;

        var vrcWorld = GameObject.Find("VRCWorld");
        if (vrcWorld == null) return;
        foreach (var c in vrcWorld.GetComponents<Component>())
        {
            if (c == null) continue;
            var so = new SerializedObject(c);
            var spawns = so.FindProperty("spawns");
            if (spawns != null && spawns.isArray)
            {
                spawns.arraySize = 1;
                spawns.GetArrayElementAtIndex(0).objectReferenceValue = spawn.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
