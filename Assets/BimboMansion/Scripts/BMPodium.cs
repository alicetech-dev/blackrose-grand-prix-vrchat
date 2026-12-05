// BIMBOLAND 2049 — premiación: cuando termina la carrera, las 3 primeras van al podio, suena el himno, cae confeti,
// se recargan las botellas y el tablero electrónico suma los puntos del campeonato (25-18-15-12-10-8-6-4).
// Cada clienta lo calcula igual a partir de los tiempos de llegada sincronizados de los autos.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMPodium : UdonSharpBehaviour
{
    public BMRace race;
    public Transform[] spots;
    public TextMeshPro board;
    public AudioSource music;
    public AudioClip anthem;
    public ParticleSystem confetti;
    public BMBottle[] bottles;

    string[] names = new string[40]; int[] pts = new int[40]; int count;
    int prev = -1, myRank = -1; float timer; BMCar myCar;

    void Start() { Show(""); }

    void Update()
    {
        timer -= Time.deltaTime; if (timer > 0f || race == null) return; timer = 0.5f;
        int st = race.state;
        if (prev == 1 && st == 0 && race.leaderFinishMs != 0) Ceremony();
        prev = st;
    }

    void Ceremony()
    {
        int n = race.cars.Length; int[] order = new int[n]; int k = 0;
        for (int i = 0; i < n; i++) if (race.cars[i] != null && race.cars[i].finishMs != 0) order[k++] = i;
        for (int a = 1; a < k; a++) { int key = order[a]; int b = a - 1; while (b >= 0 && race.cars[order[b]].finishMs > race.cars[key].finishMs) { order[b + 1] = order[b]; b--; } order[b + 1] = key; }
        int[] table = { 25, 18, 15, 12, 10, 8, 6, 4 };
        string res = ""; myRank = -1;
        for (int r = 0; r < k; r++)
        {
            BMCar c = race.cars[order[r]]; VRCPlayerApi o = c.bot ? null : Networking.GetOwner(c.gameObject);
            string nm = o != null ? o.displayName : c.dollName;
            int idx = -1; for (int i = 0; i < count; i++) if (names[i] == nm) idx = i;
            if (idx < 0 && count < names.Length) { idx = count; names[count] = nm; pts[count] = 0; count++; }
            if (idx >= 0) pts[idx] += r < table.Length ? table[r] : 1;
            if (r < 3) res += (r + 1).ToString() + "º " + nm + "   ";
            if (o != null && o.isLocal && r < 3 && c.occupied) { myRank = r; myCar = c; }
        }
        Show(res);
        if (music != null && anthem != null) { music.Stop(); music.clip = anthem; music.Play(); }
        if (confetti != null) confetti.Play();
        if (bottles != null) for (int i = 0; i < bottles.Length; i++) if (bottles[i] != null) bottles[i]._Refill();
        if (myRank >= 0) SendCustomEventDelayedSeconds(nameof(_ToPodium), 1.5f);
    }

    public void _ToPodium()
    {
        if (myRank < 0 || myRank >= spots.Length) return;
        if (myCar != null) myCar._Eject();
        SendCustomEventDelayedSeconds(nameof(_Tp), 0.4f);
    }
    public void _Tp() { Networking.LocalPlayer.TeleportTo(spots[myRank].position, spots[myRank].rotation); myRank = -1; }

    void Show(string last)
    {
        if (board == null) return;
        // orden por puntos
        int[] o = new int[count]; for (int i = 0; i < count; i++) o[i] = i;
        for (int a = 1; a < count; a++) { int key = o[a]; int b = a - 1; while (b >= 0 && pts[o[b]] < pts[key]) { o[b + 1] = o[b]; b--; } o[b + 1] = key; }
        string t = "<color=#FF4FB8>MOTHER AI</color> · CAMPEONATO BLACKROSE\n";
        if (last != "") t += "<size=80%><color=#FFD040>" + last + "</color></size>\n";
        if (count == 0) t += "<size=80%><color=#3FF3FF>corré una carrera para sumar puntos\n25 · 18 · 15 · 12 · 10 · 8 · 6 · 4</color></size>";
        for (int i = 0; i < count && i < 8; i++) t += (i + 1).ToString() + ".  " + names[o[i]] + "   <color=#3FF3FF>" + pts[o[i]].ToString() + " pts</color>\n";
        board.text = t;
    }
}
