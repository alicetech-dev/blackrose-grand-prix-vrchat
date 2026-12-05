// BIMBOLAND 2049 — materiales de tema compartidos por los builders (terreno, acantilados, pista, cielo).
// Pedido de la usuaria (2026-11-09): nada de pasto verde; mundo VR/Tron con cuadrícula neón, pista nocturna estilo F-Zero
// con LED en los bordes. Referencia de clima: etapas arcade con cuadrícula en el cielo y formas flotantes (no copiar ningún juego).
using UnityEditor;
using UnityEngine;

public static class Theme2049
{
    const string Dir = "Assets/BimboMansion/Materials/Theme2049";

    public static Material Grid(string name, string baseHex, float gloss, string gridHex, string majorHex, float cell, float major,
                                float line, float inten, float wall, float ceil, float cellY = -1)
    { BuildExterior.EnsureDir(Dir); return GridAt(Dir + "/" + name + ".mat", baseHex, gloss, gridHex, majorHex, cell, major, line, inten, wall, ceil, cellY); }

    public static Material GridAt(string path, string baseHex, float gloss, string gridHex, string majorHex, float cell, float major,
                                float line, float inten, float wall, float ceil, float cellY = -1)
    {
        var g = BuildExterior.LoadOrCreate(path, "BimboMansion/NeonGrid");
        ColorUtility.TryParseHtmlString(baseHex, out var bc); ColorUtility.TryParseHtmlString(gridHex, out var gc); ColorUtility.TryParseHtmlString(majorHex, out var mc);
        g.SetColor("_Color", bc); g.SetFloat("_Glossiness", gloss); g.SetFloat("_Metallic", 0.1f);
        g.SetColor("_GridColor", gc); g.SetColor("_MajorColor", mc);
        g.SetFloat("_Cell", cell); g.SetFloat("_CellY", cellY > 0 ? cellY : cell); g.SetFloat("_Major", major);
        g.SetFloat("_Line", line); g.SetFloat("_Intensity", inten); g.SetFloat("_WallFactor", wall); g.SetFloat("_CeilFactor", ceil);
        g.SetColor("_VeinColor", new Color(0, 0, 0, 0));
        g.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        return g;
    }

    // terreno y montañas: celdas de 4 m, líneas mayores cada 16 m; en las laderas la cuadrícula sigue la pendiente (look vóxel/Tron)
    // 2026-11-09: cuadrícula mucho más tenue y grande (pedido: "está todo demasiado cuadriculado"; la pista tiene que leerse sola)
    public static Material Terrain() => Grid("M_TerrainGrid", "#05030A", 0.6f, "#4A2A99", "#B0287A", 12f, 4f, 0.05f, 0.28f, 0.6f, 0f);
    public static Material Cliff() => Grid("M_CliffGrid", "#0C0718", 0.55f, "#3A6BFF", "#B44BFF", 2f, 0f, 0.035f, 0.55f, 1f, 0f, 1.2f);
    public static Material Garden() => Grid("M_GardenGrid", "#06040C", 0.8f, "#FF2EA6", "#3FF3FF", 2f, 4f, 0.03f, 0.9f, 0.6f, 0f);

    // pista F-Zero: asfalto negro brillante con cuadrícula cian tenue; pianos LED; muros = barrera de energía translúcida
    public static void Track(string matDir)
    {
        var asph = AssetDatabase.LoadAssetAtPath<Material>(matDir + "/Track_Asphalt.mat");
        if (asph != null)
        {   // 2026-11-09 (pedido: "la grid en el circuito me hace perderme"): asfalto NEGRO real, sin cuadrícula; brillo de pista mojada
            asph.shader = Shader.Find("Standard");
            const string tx = "Assets/BimboMansion/Textures/Track/asphalt_track_";
            asph.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(tx + "albedo.jpg");
            asph.color = new Color(0.9f, 0.9f, 0.95f);   // la textura ya es muy oscura: no multiplicar más
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(tx + "normal.png");
            if (nrm != null) { asph.SetTexture("_BumpMap", nrm); asph.SetFloat("_BumpScale", 0.6f); asph.EnableKeyword("_NORMALMAP"); }
            var ao = AssetDatabase.LoadAssetAtPath<Texture2D>(tx + "ao.jpg");
            if (ao != null) asph.SetTexture("_OcclusionMap", ao);
            asph.SetFloat("_Metallic", 0f); asph.SetFloat("_Glossiness", 0.55f);
            asph.DisableKeyword("_EMISSION"); asph.SetColor("_EmissionColor", Color.black);
            asph.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
        var curb = AssetDatabase.LoadAssetAtPath<Material>(matDir + "/Track_Curb.mat");
        if (curb != null)
        {
            curb.shader = Shader.Find("Standard");
            var stripes = curb.mainTexture;
            curb.color = new Color(0.08f, 0.02f, 0.06f); curb.SetFloat("_Glossiness", 0.9f);
            curb.EnableKeyword("_EMISSION");
            if (stripes != null) curb.SetTexture("_EmissionMap", stripes);
            curb.SetColor("_EmissionColor", new Color(1f, 0.18f, 0.65f) * 2.0f);
            curb.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        var bar = BuildExterior.LoadOrCreate(matDir + "/Track_Barrier.mat", "Standard");
        bar.color = new Color(0.25f, 0.95f, 1f, 0.22f);
        bar.SetFloat("_Mode", 3); bar.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        bar.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); bar.SetInt("_ZWrite", 0);
        bar.EnableKeyword("_ALPHAPREMULTIPLY_ON"); bar.EnableKeyword("_EMISSION");
        bar.SetColor("_EmissionColor", new Color(0.25f, 0.95f, 1f) * 0.9f); bar.SetFloat("_Glossiness", 0.95f);
        bar.renderQueue = 3000;
        GridAt(matDir + "/Track_Skirt.mat", "#07040E", 0.5f, "#7A3CFF", "#7A3CFF", 2f, 0f, 0.03f, 0.4f, 0.6f, 0f);
        AssetDatabase.SaveAssets();
    }

    // cielo nocturno synthwave; el sol queda sobre el mar al SO (rumbo `sunYaw`, elevación `sunElev`)
    public static Material Sky(float sunYaw, float sunElev)
    {
        BuildExterior.EnsureDir(Dir);
        var m = BuildExterior.LoadOrCreate(Dir + "/Sky_Synth2049.mat", "BimboMansion/SynthSky");
        Vector3 toSun = Quaternion.Euler(-sunElev, sunYaw, 0) * Vector3.forward;
        m.SetVector("_SunDir", toSun);
        return m;
    }
}
