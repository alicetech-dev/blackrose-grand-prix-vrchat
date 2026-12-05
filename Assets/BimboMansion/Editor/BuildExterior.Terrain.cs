// Etapa 2 — Terreno real (Unity Terrain) que reemplaza las cajas Track_Ground_*.
// La pista manda: el terreno queda 8 cm bajo cualquier superficie de la pista (calzada, faldones, coronamientos),
// se perfora donde la pista o el riachuelo bajan del nivel del suelo (trinchera, lecho) y donde hay mar.
// Lejos de la pista suben colinas, y al norte / a los lados, montañas que cierran el horizonte.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class BuildExterior
{
    const float GroundY = 0.05f;
    static readonly Vector3 TerrOrigin = new Vector3(-330f, -2f, -62f);
    static readonly Vector3 TerrSize = new Vector3(560f, 122f, 424f);
    const int HRes = 1025;

    // mar: oeste de x=-80 la costa está en z=-58; al este, en z=-14
    public static bool IsSea(float x, float z) { return x < -80f ? z < -58f : z < -14f; }
    static float CoastDist(float x, float z)
    {
        // distancia aproximada a la línea de costa (positiva tierra adentro)
        float dS = x < -80f ? z + 58f : z + 14f;
        float dW = (z < -14f && z > -58f && x < -80f) ? -80f - x : 1e4f; // acantilado oeste (marina)
        return Mathf.Min(dS, dW);
    }

    static void BuildTerrain(GameObject root, System.Text.StringBuilder log)
    {
        int R = HRes; float cx = TerrSize.x / (R - 1), cz = TerrSize.z / (R - 1);
        var top = new float[R, R];     // [z, x] altura de la pista u objeto plano (NaN = libre)
        var low = new bool[R, R];      // superficie por debajo del suelo (trinchera, lecho)
        for (int j = 0; j < R; j++) for (int i = 0; i < R; i++) top[j, i] = float.NaN;

        // 1) rasterizar caras hacia arriba de la pista y la costa (puente, riachuelo)
        var track = GameObject.Find("Track_BimboGrandPrix_v2");
        int tris = 0;
        foreach (var mf in track.GetComponentsInChildren<MeshFilter>(false))
        {
            string n = mf.gameObject.name;
            bool sec = n.StartsWith("Sec_");   // cintas de la pista: calzada, pianos, faldones y muros (verticales)
            bool coastBox = n.StartsWith("Riachuelo_") || n.StartsWith("Puente_") || n.StartsWith("Acantilado_");
            if (!sec && !coastBox) continue;
            var rend = mf.GetComponent<Renderer>();
            if (mf.sharedMesh == null || rend == null || !rend.enabled) continue;
            var m = mf.sharedMesh; var v = m.vertices; var t = m.triangles; var M = mf.transform.localToWorldMatrix;
            var w = new Vector3[v.Length]; for (int q = 0; q < v.Length; q++) w[q] = M.MultiplyPoint3x4(v[q]);
            for (int q = 0; q < t.Length; q += 3)
            {
                Vector3 a = w[t[q]], b = w[t[q + 1]], c = w[t[q + 2]];
                var nn = Vector3.Cross(b - a, c - a);
                float ny = nn.sqrMagnitude < 1e-8f ? 0f : nn.normalized.y;
                if ((sec ? Mathf.Abs(ny) : ny) < 0.45f) continue;   // paredes verticales y caras de abajo no cuentan
                RasterTri(a, b, c, top, low, cx, cz); tris++;
            }
        }
        // 2) zonas planas reservadas: Lot de la casa, boxes, rectángulo del paddock
        var flatRects = new List<Rect> {
            Rect.MinMaxRect(-55f, -14f, 55f, 51.6f), Rect.MinMaxRect(-30f, 51.5f, 30f, 62f),   // Lot + Lot_N
            Rect.MinMaxRect(-108f, -28f, -94f, 42f),                                              // edificio de boxes (futuro)
        };
        var lotRects = new[] { flatRects[0], flatRects[1] };

        // 3) distancia (m) a lo plano (pista + reservas): chamfer de dos pasadas
        var dist = new float[R, R];
        for (int j = 0; j < R; j++)
            for (int i = 0; i < R; i++)
            {
                float x = TerrOrigin.x + i * cx, z = TerrOrigin.z + j * cz;
                bool flat = !float.IsNaN(top[j, i]);
                foreach (var r in flatRects) if (r.Contains(new Vector2(x, z))) flat = true;
                dist[j, i] = flat ? 0f : 1e6f;
            }
        Chamfer(dist, R, cx, cz);

        // 4) alturas
        var h = new float[R, R];
        float hmin = float.MaxValue, hmax = float.MinValue;
        for (int j = 0; j < R; j++)
            for (int i = 0; i < R; i++)
            {
                float x = TerrOrigin.x + i * cx, z = TerrOrigin.z + j * cz;
                float y;
                if (!float.IsNaN(top[j, i])) y = top[j, i] - 0.08f;           // bajo la pista
                else
                {
                    float d = dist[j, i];
                    float coast = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6f, 55f, CoastDist(x, z)));
                    float near = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3f, 45f, d));
                    float rolling = Fbm(x * 0.012f, z * 0.012f, 4) * (5f + 9f * Mathf.InverseLerp(20f, 120f, d));
                    float mount = 60f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(150f, 350f, z))
                                + 42f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-215f, -325f, x))
                                + 38f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(135f, 228f, x));
                    // deformación del dominio: rompe las franjas paralelas del Perlin
                    float wx = x + 60f * (Fbm(x * 0.004f + 5f, z * 0.004f + 9f, 2) - 0.5f);
                    float wz = z + 60f * (Fbm(x * 0.004f + 41f, z * 0.004f + 3f, 2) - 0.5f);
                    float shape = Fbm(wx * 0.007f + 31f, wz * 0.007f + 17f, 5);
                    float ridge = 1f - Mathf.Abs(shape * 2f - 1f);
                    float massif = Mathf.Lerp(shape, ridge, 0.35f);
                    y = GroundY - 0.03f + (rolling + mount * (0.35f + 0.9f * massif)) * near * coast;
                }
                h[j, i] = y; hmin = Mathf.Min(hmin, y); hmax = Mathf.Max(hmax, y);
            }

        // 5) agujeros: mar, trinchera/lecho, Lot (la casa tiene su propio suelo)
        var solid = new bool[R - 1, R - 1];
        int holes = 0;
        for (int j = 0; j < R - 1; j++)
            for (int i = 0; i < R - 1; i++)
            {
                float x = TerrOrigin.x + (i + 0.5f) * cx, z = TerrOrigin.z + (j + 0.5f) * cz;
                int lows = (low[j, i] ? 1 : 0) + (low[j, i + 1] ? 1 : 0) + (low[j + 1, i] ? 1 : 0) + (low[j + 1, i + 1] ? 1 : 0);
                bool hole = IsSea(x, z) || lows >= 3;
                foreach (var r in lotRects) if (r.Contains(new Vector2(x, z))) hole = true;
                solid[j, i] = !hole; if (hole) holes++;
            }

        // 6) TerrainData
        string dataPath = OutDir + "/Terrain_Costa.asset";
        var td = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);
        if (td == null) { td = new TerrainData(); AssetDatabase.CreateAsset(td, dataPath); }
        td.heightmapResolution = R;
        td.size = TerrSize;
        var hn = new float[R, R];
        for (int j = 0; j < R; j++) for (int i = 0; i < R; i++) hn[j, i] = Mathf.Clamp01((h[j, i] - TerrOrigin.y) / TerrSize.y);
        td.SetHeights(0, 0, hn);
        td.SetHoles(0, 0, solid);
        td.terrainLayers = MakeLayers();
        td.alphamapResolution = 512;
        PaintSplat(td, dist);
        EditorUtility.SetDirty(td);

        var go = Terrain.CreateTerrainGameObject(td);
        go.name = "Terreno_Costa";
        go.transform.SetParent(root.transform);
        go.transform.position = TerrOrigin;
        var terr = go.GetComponent<Terrain>();
        terr.materialTemplate = Theme2049.Terrain();   // 2049: cuadrícula neón (antes pasto); el shader no usa splatmaps
        terr.heightmapPixelError = 4f;
        terr.basemapDistance = 220f;
        terr.drawInstanced = false;   // NeonGrid necesita las normales por vértice
        terr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        GameObjectUtility.SetStaticEditorFlags(go, (StaticEditorFlags)~0 & ~StaticEditorFlags.BatchingStatic);

        // 7) las cajas viejas de suelo se desactivan
        int off = 0;
        foreach (Transform c in track.transform) if (c.name.StartsWith("Track_Ground")) { c.gameObject.SetActive(false); off++; }

        log.Append($"terreno {R}² ({tris} tri de pista), alturas {hmin:0.0}..{hmax:0.0} m, {holes} celdas perforadas, {off} cajas de suelo desactivadas · ");
    }

    static void RasterTri(Vector3 a, Vector3 b, Vector3 c, float[,] top, bool[,] low, float cx, float cz)
    {
        int R = top.GetLength(0);
        float x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
        float z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), z1 = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
        int i0 = Mathf.Max(0, Mathf.CeilToInt((x0 - TerrOrigin.x) / cx)), i1 = Mathf.Min(R - 1, Mathf.FloorToInt((x1 - TerrOrigin.x) / cx));
        int j0 = Mathf.Max(0, Mathf.CeilToInt((z0 - TerrOrigin.z) / cz)), j1 = Mathf.Min(R - 1, Mathf.FloorToInt((z1 - TerrOrigin.z) / cz));
        float den = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
        if (Mathf.Abs(den) < 1e-9f) return;
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                float px = TerrOrigin.x + i * cx, pz = TerrOrigin.z + j * cz;
                float l1 = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (pz - c.z)) / den;
                float l2 = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (pz - c.z)) / den;
                float l3 = 1 - l1 - l2;
                if (l1 < -1e-4f || l2 < -1e-4f || l3 < -1e-4f) continue;
                float y = l1 * a.y + l2 * b.y + l3 * c.y;
                // la superficie más baja gana: el terreno nunca debe asomar por encima de ninguna cara
                top[j, i] = float.IsNaN(top[j, i]) ? y : Mathf.Min(top[j, i], y);
                if (y < GroundY - 0.15f) low[j, i] = true;
            }
    }

    static void Chamfer(float[,] d, int R, float cx, float cz)
    {
        float dg = Mathf.Sqrt(cx * cx + cz * cz);
        for (int j = 0; j < R; j++)
            for (int i = 0; i < R; i++)
            {
                float v = d[j, i];
                if (i > 0) v = Mathf.Min(v, d[j, i - 1] + cx);
                if (j > 0) v = Mathf.Min(v, d[j - 1, i] + cz);
                if (i > 0 && j > 0) v = Mathf.Min(v, d[j - 1, i - 1] + dg);
                if (i < R - 1 && j > 0) v = Mathf.Min(v, d[j - 1, i + 1] + dg);
                d[j, i] = v;
            }
        for (int j = R - 1; j >= 0; j--)
            for (int i = R - 1; i >= 0; i--)
            {
                float v = d[j, i];
                if (i < R - 1) v = Mathf.Min(v, d[j, i + 1] + cx);
                if (j < R - 1) v = Mathf.Min(v, d[j + 1, i] + cz);
                if (i < R - 1 && j < R - 1) v = Mathf.Min(v, d[j + 1, i + 1] + dg);
                if (i > 0 && j < R - 1) v = Mathf.Min(v, d[j + 1, i - 1] + dg);
                d[j, i] = v;
            }
    }

    static float Fbm(float x, float z, int oct)
    {
        float s = 0, a = 0.5f, f = 1, norm = 0;
        for (int o = 0; o < oct; o++) { s += a * Mathf.PerlinNoise(x * f + 11.3f * o, z * f + 7.7f * o); norm += a; a *= 0.5f; f *= 2.03f; }
        return s / norm;
    }

    // ---- capas de textura ----
    static TerrainLayer[] MakeLayers()
    {
        const string T = "Assets/BimboMansion/Textures/Terrain/";
        var defs = new[] { ("acg_grass001", 4f, 0.08f), ("acg_grass004", 9f, 0.08f), ("aerial_rocks_02", 16f, 0.1f), ("coast_sand_rocks_02", 9f, 0.1f) };
        var layers = new TerrainLayer[defs.Length];
        for (int k = 0; k < defs.Length; k++)
        {
            var (id, tile, sm) = defs[k];
            string nrm = T + id + "_normal.png";
            var ni = (TextureImporter)AssetImporter.GetAtPath(nrm);
            if (ni != null && ni.textureType != TextureImporterType.NormalMap) { ni.textureType = TextureImporterType.NormalMap; ni.SaveAndReimport(); }
            string p = OutDir + "/TL_" + id + ".terrainlayer";
            var L = AssetDatabase.LoadAssetAtPath<TerrainLayer>(p);
            if (L == null) { L = new TerrainLayer(); AssetDatabase.CreateAsset(L, p); }
            L.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(T + id + "_albedo.jpg");
            L.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(nrm);
            L.normalScale = 1f;
            L.tileSize = new Vector2(tile, tile);
            L.smoothness = sm; L.metallic = 0;
            L.diffuseRemapMin = Vector4.zero;
            L.diffuseRemapMax = Vector4.one;
            EditorUtility.SetDirty(L);
            layers[k] = L;
        }
        return layers;
    }

    static void PaintSplat(TerrainData td, float[,] dist)
    {
        int A = td.alphamapResolution, L = td.terrainLayers.Length;
        var map = new float[A, A, L];
        for (int j = 0; j < A; j++)
            for (int i = 0; i < A; i++)
            {
                float u = i / (float)(A - 1), v = j / (float)(A - 1);
                float x = TerrOrigin.x + u * TerrSize.x, z = TerrOrigin.z + v * TerrSize.z;
                float steep = td.GetSteepness(u, v);
                float hgt = td.GetInterpolatedHeight(u, v) + TerrOrigin.y;
                float n = Fbm(x * 0.05f, z * 0.05f, 3);
                float rock = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(30f, 44f, steep + (n - 0.5f) * 10f));
                float sand = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14f, 4f, CoastDist(x, z) + (n - 0.5f) * 8f)) * (1 - rock);
                float grassRock = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 0.7f, n + hgt * 0.006f)) * (1 - rock - sand);
                float grass = Mathf.Max(0, 1 - rock - sand - grassRock);
                map[j, i, 0] = grass; map[j, i, 1] = grassRock; map[j, i, 2] = rock; map[j, i, 3] = sand;
            }
        td.SetAlphamaps(0, 0, map);
    }
}
