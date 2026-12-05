// BIMBOLAND 2049 — lanzadera en bucle entre el andén de la estación orbital (A) y un destino (B: base lunar / nave).
// Sin red: la posición sale de la hora del servidor, así todas la ven en el mismo lugar. Las pasajeras van sentadas
// (VRCStation hijas de 'body'); al levantarse aparecen en el andén del extremo hacia donde va o donde está la lanzadera.
// Ciclo: espera en A -> vuela a B -> espera en B -> vuelve a A.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMShuttle : UdonSharpBehaviour
{
    public Transform body;
    public Transform dockA;            // forward = hacia afuera del andén (por donde sale)
    public Transform dockB;
    public Transform exitPoint;        // salida compartida de las butacas (se mueve sola)
    public Transform exitA;
    public Transform exitB;
    public float dockSec = 25f;
    public float travelSec = 32f;
    public float offsetSec;
    public string nameA = "ESTACIÓN";
    public string nameB = "DESTINO";
    public TextMeshPro boardA;
    public TextMeshPro boardB;
    public ParticleSystem thrust;
    public AudioSource engine;

    int lastPhase = -1;

    void Update()
    {
        float period = dockSec * 2f + travelSec * 2f;
        int P = Mathf.Max(1000, Mathf.RoundToInt(period * 1000f));
        int ms = Networking.GetServerTimeInMilliseconds() + Mathf.RoundToInt(offsetSec * 1000f);
        float t = (((ms % P) + P) % P) / 1000f;

        int phase; float u;
        if (t < dockSec) { phase = 0; u = t / dockSec; }
        else if (t < dockSec + travelSec) { phase = 1; u = (t - dockSec) / travelSec; }
        else if (t < dockSec * 2f + travelSec) { phase = 2; u = (t - dockSec - travelSec) / dockSec; }
        else { phase = 3; u = (t - dockSec * 2f - travelSec) / travelSec; }

        Vector3 pos; Quaternion rot; float speed = 0f;
        if (phase == 0) { pos = dockA.position; rot = dockA.rotation; }
        else if (phase == 2) { pos = dockB.position; rot = dockB.rotation; }
        else
        {
            Transform from = phase == 1 ? dockA : dockB;
            Transform to = phase == 1 ? dockB : dockA;
            float e = u * u * (3f - 2f * u);
            float d = Vector3.Distance(from.position, to.position) * 0.4f;
            Vector3 p0 = from.position, p1 = from.position + from.forward * d + Vector3.up * d * 0.25f;
            Vector3 p2 = to.position + to.forward * d + Vector3.up * d * 0.25f, p3 = to.position;
            pos = Bez(p0, p1, p2, p3, e);
            Vector3 tan = Bez(p0, p1, p2, p3, Mathf.Min(e + 0.01f, 1f)) - Bez(p0, p1, p2, p3, Mathf.Max(e - 0.01f, 0f));
            Quaternion fly = tan.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(tan.normalized, Vector3.up) : from.rotation;
            // sale de nariz y al final gira para atracar de nariz hacia afuera (lista para el próximo viaje)
            if (u < 0.15f) rot = Quaternion.Slerp(from.rotation, fly, u / 0.15f);
            else if (u > 0.8f) rot = Quaternion.Slerp(fly, to.rotation, (u - 0.8f) / 0.2f);
            else rot = fly;
            speed = 4f * u * (1f - u);    // 0..1
        }
        body.SetPositionAndRotation(pos, rot);

        if (exitPoint != null)
        {
            Transform ex = (phase == 0 || phase == 3) ? exitA : exitB;
            if (ex != null) exitPoint.SetPositionAndRotation(ex.position, ex.rotation);
        }
        if (thrust != null)
        {
            var em = thrust.emission;
            em.rateOverTime = speed * 180f;
        }
        if (engine != null)
        {
            engine.volume = 0.15f + 0.6f * speed;
            engine.pitch = 0.6f + 1.2f * speed;
        }
        if (phase != lastPhase || Time.frameCount % 15 == 0)
        {
            lastPhase = phase;
            float arriveB = dockSec + travelSec;                       // instante en que atraca en B
            int departA = Mathf.CeilToInt(dockSec - t);
            int departB = Mathf.CeilToInt(dockSec * 2f + travelSec - t);
            int toA = Mathf.CeilToInt(period - t);                      // fases 1-3: falta para volver a A
            int toB = Mathf.CeilToInt(((arriveB - t) % period + period) % period);
            if (boardA != null) boardA.text = Board(phase == 0, phase == 3, phase == 0 ? departA : toA, nameB);
            if (boardB != null) boardB.text = Board(phase == 2, phase == 1, phase == 2 ? departB : toB, nameA);
        }
    }

    // here: atracada en este andén (secs = falta para salir); si no, secs = falta para que llegue acá
    string Board(bool here, bool coming, int secs, string dest)
    {
        if (here) return "<color=#3FF3FF>LANZADERA → " + dest + "</color>\n<size=70%><color=#FFD040>subí y sentate · sale en " + secs + " s</color></size>";
        if (coming) return "<color=#FF4FB8>LANZADERA EN CAMINO</color>\n<size=70%><color=#FFD040>llega en " + secs + " s</color></size>";
        return "<color=#FF4FB8>LANZADERA → " + dest + "</color>\n<size=70%><color=#8A8FB0>en viaje · vuelve en " + secs + " s</color></size>";
    }

    Vector3 Bez(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float s = 1f - t;
        return a * (s * s * s) + b * (3f * s * s * t) + c * (3f * s * t * t) + d * (t * t * t);
    }
}
