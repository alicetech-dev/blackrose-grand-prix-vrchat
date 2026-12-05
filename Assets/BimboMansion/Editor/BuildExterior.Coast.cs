// Etapa 2 — acantilados de caliza y jardín: material triplanar en las cajas de costa y en el Lot,
// más los tramos de acantilado que faltaban donde el terreno nuevo llega al mar.
using UnityEditor;
using UnityEngine;

public static partial class BuildExterior
{
    const string TT = "Assets/BimboMansion/Textures/Terrain/";

    static Material Triplanar(string name, string topId, float topTile, Color tint, string sideId, float sideTile)
    {
        foreach (var id in new[] { topId, sideId })
        {
            var ni = (TextureImporter)AssetImporter.GetAtPath(TT + id + "_normal.png");
            if (ni != null && ni.textureType != TextureImporterType.NormalMap) { ni.textureType = TextureImporterType.NormalMap; ni.SaveAndReimport(); }
        }
        var m = LoadOrCreate(OutDir + "/" + name + ".mat", "BimboMansion/TriplanarGround");
        m.SetTexture("_TopTex", AssetDatabase.LoadAssetAtPath<Texture2D>(TT + topId + "_albedo.jpg"));
        m.SetTexture("_TopNrm", AssetDatabase.LoadAssetAtPath<Texture2D>(TT + topId + "_normal.png"));
        m.SetTexture("_SideTex", AssetDatabase.LoadAssetAtPath<Texture2D>(TT + sideId + "_albedo.jpg"));
        m.SetTexture("_SideNrm", AssetDatabase.LoadAssetAtPath<Texture2D>(TT + sideId + "_normal.png"));
        m.SetFloat("_TopTile", topTile); m.SetFloat("_SideTile", sideTile);
        m.SetColor("_Tint", tint);
        return m;
    }

    static void BuildCoastDress(GameObject root, System.Text.StringBuilder log)
    {
        var grassTint = Color.white;
        var cliff = Theme2049.Cliff();     // 2049: roca vóxel violeta con cuadrícula (antes caliza y pasto)
        var garden = Theme2049.Garden();   // 2049: jardín con cuadrícula synthwave

        int n = 0;
        foreach (var r in Object.FindObjectsOfType<MeshRenderer>())
        {
            string nm = r.gameObject.name;
            if (nm.StartsWith("Acantilado_") || nm.StartsWith("Track_Cliff_") || nm.StartsWith("Riachuelo_Orilla")
                || nm == "Riachuelo_Naciente" || nm == "Riachuelo_Lecho") { r.sharedMaterial = cliff; n++; }
            else if (nm == "Lot" || nm == "Lot_N") { r.sharedMaterial = garden; n++; }
        }

        // tramos nuevos de acantilado (de la superficie del mar al borde del terreno)
        var coast = new GameObject("Acantilados_v2"); coast.transform.SetParent(root.transform);
        System.Action<string, float, float, float, float> Wall = (nm, x0, x1, z0, z1) =>
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = nm;
            g.transform.SetParent(coast.transform);
            g.transform.position = new Vector3((x0 + x1) / 2, (SeaTop - 2f + GroundY) / 2, (z0 + z1) / 2);
            g.transform.localScale = new Vector3(x1 - x0, GroundY - (SeaTop - 2f), z1 - z0);
            g.GetComponent<Renderer>().sharedMaterial = cliff;
            GameObjectUtility.SetStaticEditorFlags(g, (StaticEditorFlags)~0);
        };
        float xW = TerrOrigin.x, xE = TerrOrigin.x + TerrSize.x;
        Wall("Acantilado_Oeste", xW, -205f, -58.4f, -58f);
        Wall("Acantilado_Este", 80f, xE, -14.4f, -14f);
        log.Append($"{n} cajas con caliza/jardín, 2 acantilados nuevos · ");
    }
}
