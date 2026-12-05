// BIMBOLAND 2049 — música de pista (BMMusic) para el circuito de autos y la pista lunar, sonidos nuevos del buggy y
// crédito CC-BY del público en la tribuna. Menú: Bimbo Mansion > Rebuild Música + Sonidos. Idempotente.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using UdonSharp;
using UdonSharpEditor;

public static class BuildMusica
{
    const string A = "Assets/BimboMansion/Audio/";

    [MenuItem("Bimbo Mansion/Rebuild Música + Sonidos")]
    public static void Menu() { Debug.Log(Build()); }

    static AudioClip C(string p) => AssetDatabase.LoadAssetAtPath<AudioClip>(A + p);

    static string Player(string name, AudioClip[] list, Transform[] zones, float radius, UdonSharpBehaviour[] vehicles)
    {
        var old = GameObject.Find(name); if (old != null) Object.DestroyImmediate(old);
        var g = new GameObject(name);
        var src = g.AddComponent<AudioSource>(); src.playOnAwake = false; src.loop = false; src.spatialBlend = 0f; src.volume = 0f; src.priority = 64;
        var m = UdonSharpUndo.AddComponent<BMMusic>(g);
        m.src = src; m.playlist = list; m.zones = zones; m.zoneRadius = radius; m.vehicles = vehicles; m.volume = 0.35f;
        UdonSharpEditorUtility.CopyProxyToUdon(m);
        int n = 0; foreach (var c in list) if (c != null) n++;
        return $"{name}: {n} temas, {zones.Length} zonas, {vehicles.Length} vehículos";
    }

    public static string Build()
    {
        BuildFacades.EnsureProgram("BMMusic");
        var log = new System.Text.StringBuilder("[Música] ");
        // música en streaming (no ocupa RAM entera)
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { A + "Music" }))
        {
            var imp = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            var s = imp.defaultSampleSettings; s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.6f;
            imp.defaultSampleSettings = s; imp.loadInBackground = true; imp.SaveAndReimport();
        }
        // circuito de autos: zona = tribuna(s); vehículos = autos
        var zonesCar = new List<Transform>(); foreach (var c in Object.FindObjectsOfType<BMCrowd>()) zonesCar.Add(c.transform);
        var cars = new List<UdonSharpBehaviour>(); foreach (var c in Object.FindObjectsOfType<BMCar>()) cars.Add(c);
        log.Append(Player("Musica_Pista_v1", new[] { C("Music/system_overload_154bpm.ogg"), C("Music/electric_stream_180bpm.ogg"), C("Music/jumping_cyborg_110bpm.ogg") },
            zonesCar.ToArray(), 45f, cars.ToArray()) + " · ");
        // pista lunar: zona = andén de boxes; vehículos = buggies
        var zonesMoon = new List<Transform>(); var anden = GameObject.Find("Orbital_v1/Pista_Lunar/Anden_Boxes"); if (anden != null) zonesMoon.Add(anden.transform);
        var bugs = new List<UdonSharpBehaviour>(); foreach (var b in Object.FindObjectsOfType<BMMoonBuggy>()) bugs.Add(b);
        log.Append(Player("Musica_Luna_v1", new[] { C("Music/space_city_bpm115.ogg"), C("Music/electric_stream_180bpm.ogg"), C("Music/system_overload_154bpm.ogg") },
            zonesMoon.ToArray(), 30f, bugs.ToArray()) + " · ");

        // buggy lunar: explosión y láser nuevos
        foreach (var t in Object.FindObjectsOfType<BMMoonTrack>())
        {
            UdonSharpEditorUtility.CopyUdonToProxy(t);
            t.boomClip = C("Cars/explosion.wav"); t.shotClip = C("Cars/laser.wav"); t.hitClip = C("Cars/hit.wav");
            UdonSharpEditorUtility.CopyProxyToUdon(t); EditorUtility.SetDirty(t);
        }
        // crédito CC-BY del público en la tribuna
        foreach (var c in Object.FindObjectsOfType<BMCrowd>())
        {
            var old = c.transform.Find("Credito_Sonido"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var g = new GameObject("Credito_Sonido"); g.transform.SetParent(c.transform, false); g.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            var tm = g.AddComponent<TextMeshPro>(); tm.text = "<color=#8A8FB0>sonido de público: Gregor Quendel (CC-BY 4.0)</color>"; tm.fontSize = 1.2f;
            tm.alignment = TextAlignmentOptions.Center; tm.enableWordWrapping = false; tm.rectTransform.sizeDelta = new Vector2(6f, 0.4f);
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return log.Append("buggy con explosión/láser nuevos · crédito del público en la tribuna").ToString();
    }
}
