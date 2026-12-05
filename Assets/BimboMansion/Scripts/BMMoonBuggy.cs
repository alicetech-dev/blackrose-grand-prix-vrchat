// BIMBOLAND 2049 — buggy lunar: da vueltas a la luna con gravedad baja hacia el centro (el mundo gira alrededor),
// salta en las rampas y dispara. 3 impactos = explota: la piloto vuelve a la base y el buggy a su box.
// La dueña (quien maneja) simula; el resto ve la posición sincronizada. Al bajarse se vuelve a la base (la luna no se pisa).
// Controles: gatillo der./W acelera, gatillo izq./S frena-reversa, stick/A-D dobla, grip der./clic/F dispara,
// mantener saltar = bajarse.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
public class BMMoonBuggy : UdonSharpBehaviour
{
    public BMMoonTrack track;
    public int index;
    public VRCStation station;
    public Transform muzzle;
    public Transform[] wheels;
    public TextMeshPro hud;
    public AudioSource engine;
    public ParticleSystem dust;

    public float testThr;            // solo pruebas en el editor: acelerador fijo + registro de trayectoria
    [UdonSynced] public Vector3 sPos;
    [UdonSynced] public Quaternion sRot = Quaternion.identity;
    [UdonSynced] public bool occupied;
    [UdonSynced] public float sSpeed;

    const float Gravity = 4f, GripGravity = 10f, Accel = 9f, Brake = 14f, MaxSpeed = 26f, MaxReverse = 7f, TurnRate = 95f;

    VRCPlayerApi local;
    bool driving, vr, grounded;
    Vector3 parkPos, fwd; Quaternion parkRot;
    float speed, vr_, rad, gPrev, moveH, moveV, fireCd, jumpDownAt = -1f, airT, lapStart, bestLap, lastTheta, rGripPrev, hitFlash;
    int hp = 3, laps;
    float raceStart, raceTotal;           // carrera de RaceLaps vueltas desde la primera pasada por la largada
    const int RaceLaps = 3;
    bool useHeld;

    void Start()
    {
        local = Networking.LocalPlayer;
        parkPos = transform.position; parkRot = transform.rotation;
        sPos = parkPos; sRot = parkRot;
        if (hud != null) hud.text = "";
    }

    public override void Interact()
    {
        if (occupied || local == null) return;
        local.UseAttachedStation();
    }

    public override void OnStationEntered(VRCPlayerApi p)
    {
        if (!p.isLocal) return;
        Networking.SetOwner(p, gameObject);
        driving = true; occupied = true; vr = p.IsUserInVR();
        hp = 3; laps = 0; raceTotal = 0f; speed = 0f; vr_ = 0f; airT = 0f; fireCd = 0.5f;
        Vector3 c = track.center.position; Vector3 up = (transform.position - c).normalized;
        rad = (transform.position - c).magnitude; gPrev = track.Ground(up); grounded = true;
        fwd = transform.forward; lastTheta = track.Theta(up); lapStart = Time.time;
        RequestSerialization();
    }

    public override void OnStationExited(VRCPlayerApi p)
    {
        if (!p.isLocal) return;
        driving = false; occupied = false; moveH = 0f; moveV = 0f; speed = 0f; sSpeed = 0f;
        if (hud != null) hud.text = "";
        SendCustomEventDelayedSeconds(nameof(_Park), 1.5f);
    }

    public void _Park()
    {
        if (!Networking.IsOwner(gameObject) || occupied) return;
        transform.SetPositionAndRotation(parkPos, parkRot); sPos = parkPos; sRot = parkRot; sSpeed = 0f;
        RequestSerialization();
    }

    public override void InputMoveHorizontal(float value, UdonInputEventArgs args) { moveH = value; }
    public override void InputMoveVertical(float value, UdonInputEventArgs args) { moveV = value; }
    public override void InputUse(bool value, UdonInputEventArgs args) { useHeld = value; }
    public override void InputJump(bool value, UdonInputEventArgs args)
    {
        if (!driving) return;
        jumpDownAt = value ? Time.time : -1f;
    }

    // ---------------------------------------------------------------- red
    public void NetFire()
    {
        if (track == null) return;
        Transform m = muzzle != null ? muzzle : transform;
        track.Fire(index, m.position, transform.forward);
    }
    public void NetHit() { if (track != null) track.Boom(transform.position + transform.up * 0.8f, false); }
    public void NetBoom() { if (track != null) track.Boom(transform.position + transform.up * 0.8f, true); }

    // ---------------------------------------------------------------- bucle
    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (driving) { Drive(dt); }
        else if (!Networking.IsOwner(gameObject))
        {
            float k = 1f - Mathf.Exp(-12f * dt);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, sPos, k), Quaternion.Slerp(transform.rotation, sRot, k));
        }
        // ruedas y motor (todas lo ven)
        if (wheels != null)
        {
            float spin = sSpeed * dt / 0.45f * Mathf.Rad2Deg;
            for (int i = 0; i < wheels.Length; i++) if (wheels[i] != null) wheels[i].Rotate(spin, 0f, 0f, Space.Self);
        }
        if (engine != null) { float a = Mathf.Abs(sSpeed) / MaxSpeed; engine.volume = occupied ? 0.15f + 0.5f * a : 0f; engine.pitch = 0.7f + 1.1f * a; }
        if (dust != null) { var em = dust.emission; em.rateOverTime = occupied && grounded ? Mathf.Abs(sSpeed) * 2.5f : 0f; }
    }

    void Drive(float dt)
    {
        // --- entrada
        float thr = vr ? Input.GetAxisRaw("Oculus_CrossPlatform_SecondaryIndexTrigger") : 0f;
        float brk = vr ? Input.GetAxisRaw("Oculus_CrossPlatform_PrimaryIndexTrigger") : 0f;
        if (moveV > 0.1f) thr = Mathf.Max(thr, moveV);
        if (moveV < -0.1f) brk = Mathf.Max(brk, -moveV);
        if (Input.GetKey(KeyCode.UpArrow)) thr = 1f;
        if (Input.GetKey(KeyCode.DownArrow)) brk = 1f;
        if (testThr > 0f) thr = testThr;
        float st = moveH;
        if (testThr > 0f)
        {   // piloto de prueba: sigue la pista y se centra
            Vector3 upT = (transform.position - track.center.position).normalized;
            float thT = track.Theta(upT); float uT = track.U(thT, track.Lateral(upT));
            Vector3 want = track.TrackTan(thT + 0.05f) - Vector3.Cross(upT, track.TrackTan(thT)).normalized * uT * 0.04f;
            st = Mathf.Clamp(Vector3.SignedAngle(fwd, want, upT) / 25f, -1f, 1f);
        }
        if (Input.GetKey(KeyCode.LeftArrow)) st = -1f;
        if (Input.GetKey(KeyCode.RightArrow)) st = 1f;
        float rg = vr ? Input.GetAxisRaw("Oculus_CrossPlatform_SecondaryHandTrigger") : 0f;
        bool fire = (vr ? rg > 0.6f : useHeld) || Input.GetKey(KeyCode.F);
        rGripPrev = rg;
        if (jumpDownAt > 0f && Time.time - jumpDownAt > 1.0f) { jumpDownAt = -1f; station.ExitStation(local); return; }

        fireCd -= dt;
        if (fire && fireCd <= 0f) { fireCd = 0.28f; SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(NetFire)); }

        // --- física sobre la esfera
        Vector3 c = track.center.position;
        Vector3 up = (transform.position - c).normalized;
        fwd = (fwd - up * Vector3.Dot(fwd, up)).normalized;
        float grip = grounded ? 1f : 0.25f;
        float turn = st * TurnRate * dt * Mathf.Clamp01(Mathf.Abs(speed) / 5f) * Mathf.Sign(speed == 0f ? 1f : speed) * grip;
        fwd = Quaternion.AngleAxis(turn, up) * fwd;
        if (grounded)
        {
            if (thr > 0.05f) speed += thr * Accel * dt;
            if (brk > 0.05f) speed -= brk * (speed > 0.5f ? Brake : Accel * 0.6f) * dt;
            speed -= speed * 0.22f * dt;
        }
        speed = Mathf.Clamp(speed, -MaxReverse, MaxSpeed);

        float ang = speed * dt / Mathf.Max(rad, 1f) * Mathf.Rad2Deg;
        Vector3 ax = Vector3.Cross(up, fwd).normalized;
        Vector3 nd = Quaternion.AngleAxis(ang, ax) * up;
        fwd = Quaternion.FromToRotation(up, nd) * fwd;

        // muros invisibles a los costados de la pista
        float th0 = track.Theta(nd), lat = track.Lateral(nd);
        float u = track.U(th0, lat), lim = track.halfWidth - 1.2f;
        if (Mathf.Abs(u) > lim)
        {
            float sgn = Mathf.Sign(u); float k = track.YcD(th0) / track.R;
            nd = track.DirTY(th0, track.Yc(th0) + sgn * lim * Mathf.Sqrt(1f + k * k));
            Vector3 wallN = Vector3.Cross(nd, track.TrackTan(th0)).normalized * sgn;   // hacia afuera de la pista
            float into = Vector3.Dot(fwd, wallN);
            if (into > 0f) { fwd = (fwd - wallN * into * 1.5f).normalized; speed *= 0.93f; Haptic(0.05f, 0.3f); }
        }

        // gravedad baja radial + suelo
        float g1 = track.Ground(nd);
        float rise = (g1 - gPrev) / dt; gPrev = g1;
        vr_ -= (grounded ? GripGravity : Gravity) * dt;     // con ruedas en el piso la suspensión agarra; en el aire, gravedad lunar
        float rn = rad + vr_ * dt;
        bool was = grounded;
        if (rn <= g1)
        {
            rn = g1; if (vr_ < rise) vr_ = Mathf.Min(rise, 11f);
            grounded = true;
            if (!was && airT > 0.6f) { Haptic(0.15f, 0.6f); }
            airT = 0f;
        }
        else { grounded = false; airT += dt; }
        rad = rn;
        Vector3 pos = c + nd * rad;

        // orientación: normal del suelo (pendiente por diferencias) en tierra; en el aire se mantiene
        Vector3 right = Vector3.Cross(nd, fwd).normalized;
        Vector3 n = nd;
        if (grounded)
        {
            float e = 1.2f / track.R;
            float hf = track.Ground((nd + fwd * e).normalized), hb = track.Ground((nd - fwd * e).normalized);
            float hr = track.Ground((nd + right * e).normalized), hl = track.Ground((nd - right * e).normalized);
            n = (nd - fwd * ((hf - hb) / 2.4f) - right * ((hr - hl) / 2.4f)).normalized;
        }
        Quaternion target = Quaternion.LookRotation((fwd - n * Vector3.Dot(fwd, n)).normalized, n);
        Quaternion rot = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-(grounded ? 14f : 3f) * dt));
        transform.SetPositionAndRotation(pos, rot);
        sPos = pos; sRot = rot; sSpeed = speed;

        if (testThr > 0f && Time.frameCount % 15 == 0) Debug.Log("[BMMoonBuggy] th=" + track.Theta(nd).ToString("0.000") + " lat=" + track.Lateral(nd).ToString("0.0") + " v=" + speed.ToString("0.0") + " alt=" + (rad - g1).ToString("0.00") + " vr=" + vr_.ToString("0.0") + " air=" + (!grounded));
        // --- vueltas (sentido +θ)
        float th = track.Theta(nd);
        if (lastTheta < 0f && th >= 0f && th < 1f)
        {
            float lt = Time.time - lapStart;
            if (laps > 0 && (bestLap <= 0f || lt < bestLap)) bestLap = lt;
            laps++; lapStart = Time.time;
            if (laps == 1) raceStart = Time.time;
            if (laps == RaceLaps + 1 && raceTotal <= 0f) { raceTotal = Time.time - raceStart; Haptic(0.6f, 1f); }
            if (laps > 1) Haptic(0.2f, 0.4f);
        }
        lastTheta = th;

        // --- impactos
        hitFlash -= dt;
        if (track.HitTest(pos + n * 0.8f, index, 2.4f))
        {
            hp--; hitFlash = 0.4f; Haptic(0.3f, 1f);
            if (hp <= 0)
            {
                SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(NetBoom));
                station.ExitStation(local);              // la salida de la butaca es la base lunar
                return;
            }
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(NetHit));
        }

        if (hud != null && Time.frameCount % 4 == 0)
        {
            string hearts = ""; for (int i = 0; i < 3; i++) hearts += i < hp ? "<color=#FF4FB8>♥</color>" : "<color=#40304A>♥</color>";
            float lt = laps > 0 ? Time.time - lapStart : 0f;
            hud.text = (hitFlash > 0f ? "<color=#FF3030>¡IMPACTO!</color>\n" : "") +
                "<color=#3FF3FF>" + Mathf.RoundToInt(Mathf.Abs(speed) * 3.6f) + " km/h</color>  " + hearts +
                "\n<size=70%><color=#FFD040>" + (raceTotal > 0f ? "¡LLEGASTE! " + Clock(raceTotal) + " · VUELTA " + laps : "VUELTA " + Mathf.Clamp(laps, 1, RaceLaps) + "/" + RaceLaps + "  " + Clock(lt)) + (bestLap > 0f ? "  · mejor " + Clock(bestLap) : "") + "</color></size>";
        }
    }

    string Clock(float t)
    {
        int m = Mathf.FloorToInt(t / 60f); float s = t - m * 60f;
        return m + ":" + (s < 10f ? "0" : "") + s.ToString("0.0");
    }

    void Haptic(float dur, float amp)
    {
        if (!vr || local == null) return;
        local.PlayHapticEventInHand(VRC_Pickup.PickupHand.Left, dur, amp, 90f);
        local.PlayHapticEventInHand(VRC_Pickup.PickupHand.Right, dur, amp, 90f);
    }
}
