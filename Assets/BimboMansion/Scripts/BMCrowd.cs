// BIMBOLAND 2049 — público de la tribuna: ovaciona cuando pasa un auto, y mientras hay autos cerca se escucha algún
// grito suelto. SIN bocinas (2026-11-12: "el sonido del público es pésimo con esas bocinas"). Local en cada clienta (sin red): cada una escucha su propia mezcla.
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMCrowd : UdonSharpBehaviour
{
    public BMRace race;
    public BMBob bob;
    public AudioSource loop, cheerSrc, shotSrc;
    public AudioClip cheer, horn, whoop;
    public float reach = 60f;
    float scan, excite, cheerAt, nextShot; bool near, wasNear;

    void Update()
    {
        float dt = Time.deltaTime;
        scan -= dt;
        if (scan <= 0f)
        {
            scan = 0.2f; near = false;
            if (race != null)
                for (int i = 0; i < race.cars.Length; i++)
                {
                    BMCar c = race.cars[i];
                    if (c != null && c.occupied && (c.transform.position - transform.position).sqrMagnitude < reach * reach) { near = true; break; }
                }
            if (near && !wasNear && Time.time > cheerAt)
            {
                cheerAt = Time.time + 4f; excite = 1f;
                if (cheerSrc != null && cheer != null) { cheerSrc.pitch = Random.Range(0.9f, 1.15f); cheerSrc.PlayOneShot(cheer, 1f); }
            }
            wasNear = near;
        }
        excite = Mathf.MoveTowards(excite, near ? 0.6f : 0f, dt * 0.25f);
        if (loop != null) loop.volume = 0.3f + 0.5f * excite;
        if (bob != null) bob.amplitude = 0.07f + 0.2f * excite;
        if (excite > 0.1f && Time.time > nextShot && shotSrc != null)
        {
            nextShot = Time.time + Random.Range(2.5f, 6f);
            if (whoop != null)
            {
                shotSrc.pitch = Random.Range(0.92f, 1.08f);
                shotSrc.PlayOneShot(whoop, Random.Range(0.2f, 0.4f));
            }
        }
    }
}
