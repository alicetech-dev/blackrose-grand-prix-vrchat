// BIMBOLAND 2049 — MAGLEV aéreo (pedido 2026-11-17): tren en circuito cerrado sobre viaducto que recorre todo el mapa
// (Concierto → Boxes → Rueda → Avenida → Mansión → Concierto). SIN red: el horario sale de la hora del servidor, así que
// todas las clientas ven el tren en el mismo lugar. Se viaja sentada (VRCStation en los vagones, se mueven con el tren).
// Ruta y horario horneados por BuildMaglev: pts = un punto por metro (lazo cerrado), stS = metro de cada estación,
// arrive[i] = segundo del ciclo en que el tren llega a la estación i (luego espera 'dwell' y viaja con perfil trapecio).
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMMaglev : UdonSharpBehaviour
{
    public Vector3[] pts;
    public float[] stS, arrive, travel;
    public string[] stNames;
    public float period, dwell = 20f, vmax = 20f, acc = 1.1f;
    public Transform[] cars; public float carSpacing = 17.5f; public float rideHeight = 0.6f;
    public TextMeshPro[] boards;
    public AudioSource hum;
    float boardTimer;

    float Wrap(float s) { int n = pts.Length; s = s % n; if (s < 0) s += n; return s; }
    Vector3 At(float s)
    {
        s = Wrap(s); int i = (int)s; int j = (i + 1) % pts.Length;
        return Vector3.Lerp(pts[i], pts[j], s - i);
    }
    float Dist(int a, int b) { float d = stS[b] - stS[a]; if (d <= 0) d += pts.Length; return d; }

    // distancia recorrida a los tt segundos de un tramo de largo D (trapecio, o triángulo si el tramo es corto)
    float Prof(float tt, float D, float T)
    {
        float ta = vmax / acc;
        if (D < vmax * ta)
        {
            float tp = Mathf.Sqrt(D / acc);
            if (tt < tp) return 0.5f * acc * tt * tt;
            float r = Mathf.Max(0f, 2f * tp - tt); return D - 0.5f * acc * r * r;
        }
        if (tt < ta) return 0.5f * acc * tt * tt;
        if (tt < T - ta) return 0.5f * acc * ta * ta + vmax * (tt - ta);
        float q = Mathf.Max(0f, T - tt); return D - 0.5f * acc * q * q;
    }

    void Update()
    {
        if (pts == null || pts.Length < 10) return;
        double now = Networking.GetServerTimeInSeconds();
        float t = (float)(now - System.Math.Floor(now / period) * period);
        int n = stS.Length, seg = n - 1;
        for (int i = 0; i < n; i++) { float a0 = arrive[i], a1 = i + 1 < n ? arrive[i + 1] : period; if (t >= a0 && t < a1) { seg = i; break; } }
        float local = t - arrive[seg], s, speed = 0f;
        int nxt = (seg + 1) % n;
        if (local < dwell) s = stS[seg];
        else
        {
            float tt = local - dwell, D = Dist(seg, nxt);
            s = stS[seg] + Prof(tt, D, travel[seg]);
            speed = (Prof(tt + 0.1f, D, travel[seg]) - Prof(tt, D, travel[seg])) * 10f;
        }
        for (int c = 0; c < cars.Length; c++)
        {
            float sc = s + (cars.Length - 1) * 0.5f * carSpacing - c * carSpacing;   // vagón 0 = el de adelante
            Vector3 p = At(sc), f = At(sc + 4f) - At(sc - 4f);
            if (f.sqrMagnitude < 1e-6f) f = Vector3.forward;
            cars[c].SetPositionAndRotation(p + Vector3.up * rideHeight, Quaternion.LookRotation(f.normalized, Vector3.up));
        }
        if (hum != null) { hum.pitch = 0.6f + speed / vmax * 0.8f; hum.volume = 0.15f + speed / vmax * 0.6f; }

        boardTimer -= Time.deltaTime;
        if (boardTimer <= 0f && boards != null)
        {
            boardTimer = 0.5f;
            for (int k = 0; k < boards.Length && k < n; k++)
            {
                if (boards[k] == null) continue;
                string head = "<color=#FF3FB0>MAGLEV</color> · <b>" + stNames[k] + "</b>\n";
                if (seg == k && local < dwell)
                    boards[k].text = head + "<color=#3FE8FF>EN ANDÉN</color> · sale en " + Mathf.CeilToInt(dwell - local) + " s\n<size=70%>próxima: " + stNames[(k + 1) % n] + "</size>";
                else
                {
                    float wait = arrive[k] - t; if (wait < 0) wait += period;
                    boards[k].text = head + "próximo tren en <color=#3FE8FF>" + Mathf.FloorToInt(wait / 60f) + ":" + (Mathf.FloorToInt(wait) % 60).ToString("00") + "</color>\n<size=70%>sentate en un vagón para viajar</size>";
                }
            }
        }
    }
}
