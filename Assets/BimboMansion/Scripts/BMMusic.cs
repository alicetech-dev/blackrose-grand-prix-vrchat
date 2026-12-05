// BIMBOLAND 2049 — música de pista (pedido 2026-11-12: "una música de pista, cyberpunk pero animada"). Local en cada
// clienta: suena (2D, con fundido) cuando ella maneja uno de los vehículos o está cerca de una de las zonas
// (tribuna / andén). Lista que rota sola. Para cambiar la música: reemplazar los .ogg de Audio/Music o la lista.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMMusic : UdonSharpBehaviour
{
    public AudioSource src;
    public AudioClip[] playlist;
    public Transform[] zones;
    public float zoneRadius = 45f;
    public UdonSharpBehaviour[] vehicles;    // BMCar / BMMoonBuggy: se mira 'occupied' + dueña local
    public float volume = 0.35f;
    public float fade = 1.5f;

    VRCPlayerApi local; int idx = -1; float scan; bool want;

    void Start()
    {
        local = Networking.LocalPlayer;
        if (src != null) { src.volume = 0f; src.loop = false; }
        if (playlist != null && playlist.Length > 0) idx = Random.Range(0, playlist.Length) - 1;
    }

    void Update()
    {
        if (src == null || local == null || playlist == null || playlist.Length == 0) return;
        scan -= Time.deltaTime;
        if (scan <= 0f)
        {
            scan = 0.5f; want = false;
            Vector3 p = local.GetPosition();
            if (zones != null)
                for (int i = 0; i < zones.Length && !want; i++)
                    if (zones[i] != null && (zones[i].position - p).sqrMagnitude < zoneRadius * zoneRadius) want = true;
            if (!want && vehicles != null)
                for (int i = 0; i < vehicles.Length && !want; i++)
                {
                    var v = vehicles[i]; if (v == null) continue;
                    if ((bool)v.GetProgramVariable("occupied") && Networking.IsOwner(v.gameObject)) want = true;
                }
        }
        src.volume = Mathf.MoveTowards(src.volume, want ? volume : 0f, Time.deltaTime * volume / Mathf.Max(fade, 0.01f));
        if (want && !src.isPlaying) Next();
        if (!want && src.volume <= 0.001f && src.isPlaying) src.Pause();
    }

    void Next()
    {
        if (src.clip != null && src.time > 0f && src.time < src.clip.length - 0.1f) { src.UnPause(); return; }   // seguía pausado
        idx = (idx + 1) % playlist.Length;
        src.clip = playlist[idx]; src.time = 0f; src.Play();
    }
}
