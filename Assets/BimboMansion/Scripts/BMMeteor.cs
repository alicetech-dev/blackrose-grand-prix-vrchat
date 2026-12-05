// BIMBOLAND 2049 — fragmentos de la batalla que caen en llamas sobre el circuito (pedido 2026-11-10).
// Determinista por hora del servidor (todas ven el mismo fragmento, sin tráfico de red). Una mira roja avisa dónde cae.
// Al impactar: el auto de la jugadora local (si está cerca) sale despedido y recibe daño; a pie, un empujón.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMMeteor : UdonSharpBehaviour
{
    public BMTrack track;
    public BMRace race;
    public Transform rock, marker;
    public ParticleSystem trail, boom;
    public AudioSource sfx;
    public float period = 24f, fall = 4f, radius = 7f;

    int lastSlot = -1; bool live; Vector3 target, start;

    void Start() { Hide(); }

    void Hide()
    {
        rock.gameObject.SetActive(false); marker.gameObject.SetActive(false);
        if (trail != null) trail.Stop();
    }

    void Update()
    {
        if (track == null || track.pts == null || track.pts.Length == 0) return;
        double now = Networking.GetServerTimeInSeconds();
        if (now < 0) now = -now;
        double slotD = System.Math.Floor(now / period);
        int slot = (int)(slotD % 100000.0);
        float t = (float)(now - slotD * period);
        if (slot != lastSlot)
        {
            lastSlot = slot;
            if (t < fall * 0.5f)
            {
                int n = track.pts.Length;
                int i = (slot * 7919 + 13) % n;
                float lat = (((slot * 31) % 11) / 10f - 0.5f) * track.widths[i] * 0.7f;
                Vector3 side = Vector3.Cross(Vector3.up, track.dirs[i]);
                target = track.pts[i] + side * lat;
                float ang = (slot % 17) * 0.37f;
                start = target + new Vector3(Mathf.Cos(ang) * 160f, 420f, Mathf.Sin(ang) * 160f);
                live = true;
                rock.position = start; rock.gameObject.SetActive(true);
                marker.position = target + Vector3.up * 0.08f; marker.gameObject.SetActive(true);
                if (trail != null) trail.Play();
            }
        }
        if (!live) return;
        if (t < fall)
        {
            float k = t / fall;
            rock.position = Vector3.Lerp(start, target, k * k);
            rock.Rotate(140f * Time.deltaTime, 90f * Time.deltaTime, 0f);
            float s = 1f + 0.15f * Mathf.Sin(Time.time * 14f);
            marker.localScale = new Vector3(s, 1f, s);
            return;
        }
        // impacto
        live = false; Hide();
        if (boom != null) { boom.transform.position = target + Vector3.up * 0.5f; boom.Emit(70); }
        if (sfx != null) { sfx.transform.position = target; sfx.Play(); }
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (lp == null) return;
        bool inCar = false;
        if (race != null)
            for (int c = 0; c < race.cars.Length; c++)
            {
                BMCar car = race.cars[c];
                if (car == null || !car.occupied || !Networking.IsOwner(car.gameObject)) continue;
                inCar = true;
                if ((car.transform.position - target).magnitude < radius) car._MeteorHit(target);
            }
        if (!inCar)
        {
            Vector3 d = lp.GetPosition() - target;
            if (d.magnitude < radius) { d.y = 0f; lp.SetVelocity(d.normalized * 6f + Vector3.up * 5f); }
        }
    }
}
