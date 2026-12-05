// BIMBOLAND 2049 — paseo en globo (pedido 2026-11-09: "Bambi sube al globo en la orilla y le da un paseo emocionante por
// el mar con olas, como una montaña rusa; pasa por el circuito y la mansión, vuelve y aterriza en la playa donde despegó").
// El recorrido viene precalculado del editor (una posición cada `dt` s, velocidad tipo montaña rusa: más rápido abajo).
// Sincronizado: solo se sincroniza la hora de despegue; cada clienta calcula la misma posición. Los asientos (VRCStation)
// van dentro de `ride`, así que las pasajeras viajan con el globo.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class BMBalloonRide : UdonSharpBehaviour
{
    public Transform ride;          // globo + canasta + asientos
    public Vector3[] path;          // posiciones del recorrido (la primera y la última = plataforma de la playa)
    public float dt = 0.1f;
    public float countdown = 5f;
    public TextMeshPro label;
    public AudioSource wind;        // viento: sube con la velocidad (opcional)

    [UdonSynced] public int startMs;
    float yaw, roll, pitch; Vector3 prevVel;
    bool wasRunning;

    void Start() { Park(); }

    public override void Interact()
    {
        if (Running() || Counting()) return;
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        startMs = Networking.GetServerTimeInMilliseconds() + Mathf.RoundToInt(countdown * 1000f);
        RequestSerialization();
    }

    float Duration() { return (path.Length - 1) * dt; }
    float Elapsed() { return (Networking.GetServerTimeInMilliseconds() - startMs) / 1000f; }
    bool Counting() { if (startMs == 0) return false; float e = Elapsed(); return e < 0f && e > -countdown - 1f; }
    bool Running() { if (startMs == 0) return false; float e = Elapsed(); return e >= 0f && e < Duration(); }

    Vector3 Sample(float t)
    {
        float f = Mathf.Clamp(t / dt, 0f, path.Length - 1.001f);
        int i = Mathf.FloorToInt(f); float u = f - i;
        Vector3 p0 = path[Mathf.Max(0, i - 1)], p1 = path[i], p2 = path[i + 1], p3 = path[Mathf.Min(path.Length - 1, i + 2)];
        float u2 = u * u, u3 = u2 * u;   // Catmull-Rom uniforme entre muestras
        return 0.5f * ((2f * p1) + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
    }

    void Park()
    {
        ride.position = path[0];
        yaw = ride.eulerAngles.y; roll = 0f; pitch = 0f;
    }

    void Update()
    {
        if (label != null)
        {
            if (Counting()) label.text = "<color=#FF4FB8>PASEO EN GLOBO</color>\ndespega en " + Mathf.CeilToInt(-Elapsed()).ToString();
            else if (Running()) label.text = "<color=#3FF3FF>¡AGARRATE!</color>";
            else label.text = "<color=#FF4FB8>PASEO EN GLOBO</color>\nsentate y tocá acá\npara despegar";
        }
        if (!Running())
        {
            if (wasRunning) { wasRunning = false; Park(); }
            if (wind != null) wind.volume = Mathf.MoveTowards(wind.volume, 0f, Time.deltaTime);
            return;
        }
        wasRunning = true;
        float t = Elapsed();
        Vector3 p = Sample(t), pn = Sample(t + 0.25f);
        Vector3 vel = (pn - p) / 0.25f;
        Vector3 acc = (vel - prevVel) / Mathf.Max(Time.deltaTime, 0.001f); prevVel = vel;
        Vector3 flat = new Vector3(vel.x, 0f, vel.z);
        if (flat.sqrMagnitude > 0.5f)
        {
            float targetYaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, 35f * Time.deltaTime);   // la canasta gira despacio
        }
        // inclinación: el globo se balancea con las curvas y las subidas/bajadas (como un péndulo)
        Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right, fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        float targetRoll = Mathf.Clamp(-Vector3.Dot(acc, right) * 1.2f, -14f, 14f);
        float targetPitch = Mathf.Clamp(Vector3.Dot(acc, fwd) * 1.0f - vel.y * 0.4f, -10f, 10f);
        float k = 1f - Mathf.Exp(-2.5f * Time.deltaTime);
        roll = Mathf.Lerp(roll, targetRoll, k); pitch = Mathf.Lerp(pitch, targetPitch, k);
        ride.SetPositionAndRotation(p, Quaternion.Euler(pitch, yaw, roll));
        if (wind != null) { wind.volume = Mathf.Clamp01(vel.magnitude / 25f) * 0.7f; wind.pitch = 0.8f + vel.magnitude / 40f; }
    }
}
