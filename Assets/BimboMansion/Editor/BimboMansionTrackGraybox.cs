using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Graybox del circuito desde Assets/BimboMansion/Track/circuito_bimboland.json
/// Menú: Bimbo Mansion / Build Track Graybox
/// </summary>
public static class BimboMansionTrackGraybox
{
    const string ScenePath = "Assets/BimboMansion/Scenes/BimboMansion.unity";
    const string JsonPath = "Assets/BimboMansion/Track/circuito_bimboland.json";
    const string RootName = "Track_BimboGrandPrix";

    [MenuItem("Bimbo Mansion/Build Track Graybox")]
    public static void Build()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath);

        var abs = Path.GetFullPath(JsonPath);
        if (!File.Exists(abs))
        {
            Debug.LogError("[BimboTrack] No está el JSON: " + abs);
            return;
        }

        var rootTok = JObject.Parse(File.ReadAllText(abs));
        float length = rootTok.Value<float?>("length_m") ?? 0f;
        var offset = rootTok["offset_world"];
        float ox = offset?.Value<float?>("x") ?? -90f;
        float oy = offset?.Value<float?>("y") ?? 0f;
        float oz = offset?.Value<float?>("z") ?? 10f;
        var centerline = (JArray)rootTok["centerline"];
        var checkpoints = (JArray)rootTok["checkpoints"];

        var old = GameObject.Find(RootName);
        if (old) Object.DestroyImmediate(old);

        var root = new GameObject(RootName);
        var asphalt = Mat("Track_Asphalt", new Color(0.12f, 0.12f, 0.14f));
        var dirt = Mat("Track_Dirt", new Color(0.45f, 0.32f, 0.18f));
        var mud = Mat("Track_Mud", new Color(0.28f, 0.22f, 0.12f));
        var water = Mat("Track_Water", new Color(0.2f, 0.55f, 0.75f));
        var curb = Mat("Track_Curb", new Color(1f, 0.3f, 0.7f));
        var cpMat = Mat("Track_CP", new Color(0.25f, 0.95f, 1f));
        var tunnelMat = Mat("Track_Tunnel", new Color(0.15f, 0.05f, 0.12f));

        int n = centerline.Count;
        for (int i = 0; i < n; i++)
        {
            var a = centerline[i];
            var b = centerline[(i + 1) % n];
            var aw = a["world"];
            var bw = b["world"];
            var pa = new Vector3(aw.Value<float>("x"), aw.Value<float>("y"), aw.Value<float>("z"));
            var pb = new Vector3(bw.Value<float>("x"), bw.Value<float>("y"), bw.Value<float>("z"));
            var mid = (pa + pb) * 0.5f;
            var dir = pb - pa;
            float len = dir.magnitude;
            if (len < 0.05f) continue;
            dir /= len;

            float ancho = a.Value<float?>("ancho") ?? 12f;
            float banco = a.Value<float?>("banco") ?? 0f;
            string terreno = a.Value<string>("terreno") ?? "asfalto";
            bool tunel = a.Value<bool?>("tunel") ?? false;
            float nx = a.Value<float?>("nx") ?? 0f;
            float nz = a.Value<float?>("nz") ?? 0f;

            Material mat = asphalt;
            if (terreno == "tierra") mat = dirt;
            else if (terreno == "barro") mat = mud;
            else if (terreno == "agua") mat = water;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"Seg_{i}";
            go.transform.SetParent(root.transform, false);
            go.transform.position = mid + Vector3.up * 0.05f;
            go.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            go.transform.rotation = Quaternion.AngleAxis(banco * Mathf.Rad2Deg, dir) * go.transform.rotation;
            go.transform.localScale = new Vector3(ancho, 0.12f, len + 0.05f);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;

            if (i % 2 == 0)
            {
                float half = ancho * 0.5f + 0.45f;
                var nrm = new Vector3(nx, 0f, nz);
                if (nrm.sqrMagnitude < 0.01f) nrm = Vector3.Cross(Vector3.up, dir);
                nrm.Normalize();
                foreach (var side in new[] { -1f, 1f })
                {
                    var curbGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    curbGo.name = $"Curb_{i}_{side}";
                    curbGo.transform.SetParent(root.transform, false);
                    curbGo.transform.position = mid + nrm * (side * half) + Vector3.up * 0.12f;
                    curbGo.transform.rotation = go.transform.rotation;
                    curbGo.transform.localScale = new Vector3(0.35f, 0.2f, len);
                    curbGo.GetComponent<MeshRenderer>().sharedMaterial = curb;
                }
            }

            if (tunel)
            {
                var tun = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tun.name = $"Tunnel_{i}";
                tun.transform.SetParent(root.transform, false);
                tun.transform.position = mid + Vector3.up * 2.6f;
                tun.transform.rotation = go.transform.rotation;
                tun.transform.localScale = new Vector3(ancho + 1.5f, 5f, len);
                tun.GetComponent<MeshRenderer>().sharedMaterial = tunnelMat;
            }
        }

        if (checkpoints != null)
        {
            foreach (var cp in checkpoints)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = $"CP_{cp.Value<int>("id")}";
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(
                    cp.Value<float>("x") + ox,
                    cp.Value<float>("y") + oy + 1.5f,
                    cp.Value<float>("z") + oz);
                go.transform.localScale = new Vector3(0.3f, 3f, 8f);
                go.GetComponent<MeshRenderer>().sharedMaterial = cpMat;
            }
        }

        var startW = centerline[0]["world"];
        var gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gate.name = "StartFinish";
        gate.transform.SetParent(root.transform, false);
        gate.transform.position = new Vector3(startW.Value<float>("x"), startW.Value<float>("y") + 2f, startW.Value<float>("z"));
        gate.transform.localScale = new Vector3(0.4f, 4f, (centerline[0].Value<float?>("ancho") ?? 12f) + 2f);
        gate.GetComponent<MeshRenderer>().sharedMaterial = cpMat;

        var label = new GameObject("Label_CIRCUITO_BIMBO_GP");
        label.transform.SetParent(root.transform, false);
        label.transform.position = gate.transform.position + Vector3.up * 3f;
        var tm = label.AddComponent<TextMesh>();
        tm.text = $"CIRCUITO BIMBO GP · {length:0} m · {n} segs";
        tm.fontSize = 40;
        tm.characterSize = 0.08f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = new Color(1f, 0.3f, 0.75f);

        var gb = GameObject.Find("BimboMansion_Graybox");
        if (gb != null)
        {
            var stub = gb.transform.Find("09_TrackGraybox");
            if (stub != null) Object.DestroyImmediate(stub.gameObject);
        }

        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
        Debug.Log($"[BimboTrack] Graybox OK: {n} segmentos, {length:0.0} m (offset {ox},{oy},{oz})");
#if UNITY_EDITOR
        if (Application.isBatchMode) EditorApplication.Exit(0);
#endif
    }

    static Material Mat(string name, Color c)
    {
        var path = $"Assets/BimboMansion/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard")) { name = name };
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = c;
        EditorUtility.SetDirty(m);
        return m;
    }
}
