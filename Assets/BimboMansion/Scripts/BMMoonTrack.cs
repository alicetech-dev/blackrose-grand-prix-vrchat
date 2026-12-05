// BIMBOLAND 2049 — pista lunar: una vuelta entera a la luna sobre suelo irregular. Gravedad radial (hacia el centro de la
// luna), sin colisiones: la altura del suelo es una función (Ground) que el builder usa igual para hacer la malla.
// Maneja además los disparos de todos los buggies (viajan pegados a la curva de la luna) y las explosiones.
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMMoonTrack : UdonSharpBehaviour
{
    public Transform center;
    public float R = 110f;
    public Vector3 e1;               // dirección de la largada (θ = 0)
    public Vector3 e2;               // sentido de marcha en la largada
    public Vector3 axis;             // normal del plano de la pista (lateral +)
    public float halfWidth = 11f;
    public Transform respawn;        // base lunar

    public Transform[] shots;
    public ParticleSystem boom;
    public AudioSource boomAudio;
    public AudioClip boomClip;
    public AudioClip shotClip;
    public AudioClip hitClip;

    Vector3[] sDir;
    Vector3[] sAx;
    float[] sLife;
    int[] sOwner;
    int nextShot;
    const float ShotSpeed = 80f;

    void Start()
    {
        int n = shots.Length;
        sDir = new Vector3[n]; sAx = new Vector3[n]; sLife = new float[n]; sOwner = new int[n];
        for (int i = 0; i < n; i++) { shots[i].gameObject.SetActive(false); sOwner[i] = -1; }
    }

    // ---------------------------------------------------------------- suelo (idéntico en BuildOrbital.MoonGround)
    public float Theta(Vector3 dir) { return Mathf.Atan2(Vector3.Dot(dir, e2), Vector3.Dot(dir, e1)); }
    public float Lateral(Vector3 dir) { return Mathf.Asin(Mathf.Clamp(Vector3.Dot(dir, axis), -1f, 1f)) * R; }

    public float Ground(Vector3 dir)
    {
        float th = Theta(dir), y = Lateral(dir);
        return GroundTY(th, y);
    }

    // la pista serpentea: el eje de la pista se corre de costado Yc(θ) metros (3 grandes eses + curvas chicas)
    public float Yc(float th) { return 50f * Mathf.Sin(3f * th) + 5f * Mathf.Sin(8f * th); }
    public float YcD(float th) { return 150f * Mathf.Cos(3f * th) + 40f * Mathf.Cos(8f * th); }
    // distancia (aprox. perpendicular) al eje de la pista; + hacia 'axis'
    public float U(float th, float y) { float k = YcD(th) / R; return (y - Yc(th)) / Mathf.Sqrt(1f + k * k); }
    public Vector3 DirTY(float th, float y)
    {
        float a = y / R;
        return ((e1 * Mathf.Cos(th) + e2 * Mathf.Sin(th)) * Mathf.Cos(a) + axis * Mathf.Sin(a)).normalized;
    }
    // dirección de marcha de la pista en θ
    public Vector3 TrackTan(float th)
    {
        float e = 0.004f;
        return (DirTY(th + e, Yc(th + e)) - DirTY(th - e, Yc(th - e))).normalized;
    }

    public float GroundTY(float th, float y)
    {
        float h = R + 0.9f
            + 0.8f * Mathf.Sin(6f * th) * Mathf.Cos(y / 9f + 0.4f)
            + 0.35f * Mathf.Sin(15f * th + 1.7f)
            + 0.15f * Mathf.Sin(26f * th + y / 4.3f);
        h += Ramp(th, y, 1.047f) + Ramp(th, y, 3.1416f) + Ramp(th, y, -1.047f);
        float au = Mathf.Abs(U(th, y));
        if (au > halfWidth) h -= (au - halfWidth) * 0.35f;          // fuera de la pista el suelo cae hacia la luna
        return h;
    }

    float Ramp(float th, float y, float c)
    {   // rampa de salto: sube suave 14 m y corta de golpe (labio perpendicular a la pista)
        float d = th - c; if (d > Mathf.PI) d -= 2f * Mathf.PI; if (d < -Mathf.PI) d += 2f * Mathf.PI;
        float k = YcD(c) / R; float n = Mathf.Sqrt(1f + k * k);
        float s = (d * R + (y - Yc(c)) * k) / n;                // metros a lo largo de la pista respecto del labio
        if (s > 0f || s < -14f) return 0f;
        float u = (s + 14f) / 14f; return 2.0f * u * u;
    }

    // ---------------------------------------------------------------- disparos
    public void Fire(int owner, Vector3 pos, Vector3 fwd)
    {
        if (shots == null || shots.Length == 0 || sDir == null) return;
        int i = nextShot; nextShot = (nextShot + 1) % shots.Length;
        Vector3 dir = (pos - center.position).normalized;
        Vector3 f = (fwd - dir * Vector3.Dot(fwd, dir)).normalized;
        sDir[i] = dir; sAx[i] = Vector3.Cross(dir, f).normalized; sLife[i] = 1.8f; sOwner[i] = owner;
        var t = shots[i]; t.gameObject.SetActive(false);
        t.position = pos; t.gameObject.SetActive(true);
        if (boomAudio != null && shotClip != null) { boomAudio.transform.position = pos; boomAudio.PlayOneShot(shotClip, 0.5f); }
    }

    // devuelve true (y apaga el disparo) si algún disparo ajeno pasa a menos de 'r' de p
    public bool HitTest(Vector3 p, int self, float r)
    {
        if (sDir == null) return false;
        for (int i = 0; i < shots.Length; i++)
        {
            if (sLife[i] <= 0f || sOwner[i] == self) continue;
            if ((shots[i].position - p).sqrMagnitude < r * r) { sLife[i] = 0f; shots[i].gameObject.SetActive(false); return true; }
        }
        return false;
    }

    public void Boom(Vector3 p, bool big)
    {
        if (boom != null) { boom.transform.position = p; boom.Emit(big ? 90 : 18); }
        if (boomAudio != null) { boomAudio.transform.position = p; boomAudio.PlayOneShot(big ? boomClip : hitClip, big ? 1f : 0.7f); }
    }

    void Update()
    {
        if (sDir == null) return;
        float dt = Time.deltaTime; Vector3 c = center.position;
        for (int i = 0; i < shots.Length; i++)
        {
            if (sLife[i] <= 0f) continue;
            sLife[i] -= dt;
            if (sLife[i] <= 0f) { shots[i].gameObject.SetActive(false); continue; }
            float ang = ShotSpeed * dt / (R + 1.5f) * Mathf.Rad2Deg;
            Vector3 d = Quaternion.AngleAxis(ang, sAx[i]) * sDir[i]; sDir[i] = d;
            Vector3 tan = Vector3.Cross(sAx[i], d);
            shots[i].SetPositionAndRotation(c + d * (Ground(d) + 1.0f), Quaternion.LookRotation(tan, d));
        }
    }
}
