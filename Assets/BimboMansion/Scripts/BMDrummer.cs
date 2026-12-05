// BIMBOLAND 2049 — Kuroki toca sola. Lee los golpes de batería horneados del MIDI (BMConcert.hitTime/hitNote, canal 10 GM)
// y mueve brazos (IK de dos huesos, el mismo de BuildKurokiNPC.TwoBone), pie del bombo y cabeza al pulso.
// Corre en PostLateUpdate (después del Animator, que de todos modos está apagado). Cada golpe llega a 0 ms; la subida
// empieza ~450 ms antes (anticipación) para que la baqueta caiga justo en el tiempo.
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMDrummer : UdonSharpBehaviour
{
    public BMConcert concert;
    public Transform kit;
    public Transform[] pieces;                 // 0 Caja 1 Tom_1 2 Tom_2 3 Tom_Piso 4 HiHat 5 Crash 6 Ride 7 China 8 Bombo (Objetivo_*)
    public Transform upL, loL, haL, upR, loR, haR, spine, head, thighR, shinR;
    public float gripBack = 0.17f, gripUp = 0.1f;

    int[] pieceHand;                           // 0 izquierda, 1 derecha, 2 pie
    Quaternion[] rest; Transform[] bones;
    int song = -2; float lastEl;
    int[] nxt = new int[3]; int[] prv = new int[3];
    float[] bpmDummy;

    void Start()
    {
        pieceHand = new int[] { 0, 0, 1, 1, 0, 0, 1, 1, 2 };
        bones = new Transform[] { upL, loL, haL, upR, loR, haR, spine, head, thighR, shinR };
        rest = new Quaternion[bones.Length];
        for (int i = 0; i < bones.Length; i++) rest[i] = bones[i].localRotation;
    }

    // nota GM → pieza
    int PieceOf(int n)
    {
        if (n == 36 || n == 35) return 8;
        if (n == 38 || n == 37 || n == 40) return 0;
        if (n == 42 || n == 44 || n == 46) return 4;
        if (n == 49 || n == 57) return 5;
        if (n == 51 || n == 59 || n == 53 || n == 56) return 6;
        if (n == 52 || n == 55) return 7;
        if (n == 48 || n == 50) return 1;
        if (n == 45 || n == 47) return 2;
        if (n == 41 || n == 43) return 3;
        return -1;
    }

    int NextFor(int h, int from, int end)
    {
        for (int i = from; i < end; i++)
        {
            int p = PieceOf(concert.hitNote[i]);
            if (p >= 0 && pieceHand[p] == h) return i;
        }
        return -1;
    }

    void Reset(int s)
    {
        song = s;
        for (int h = 0; h < 3; h++) { prv[h] = -1; nxt[h] = s >= 0 ? NextFor(h, concert.hitStart[s], concert.hitStart[s + 1]) : -1; }
    }

    Vector3 Grip(int piece)
    {
        return pieces[piece].position + Vector3.up * gripUp - kit.forward * gripBack;
    }

    Vector3 HandPos(int h, float el)
    {
        int p = prv[h], n = nxt[h];
        Vector3 a = Grip(p >= 0 ? PieceOf(concert.hitNote[p]) : (h == 0 ? 0 : 2));
        if (n < 0)
        {
            if (p < 0) return a;
            float since = el - concert.hitTime[p];
            return a + Vector3.up * (0.08f * Mathf.Clamp01(since / 0.2f));
        }
        float tn = concert.hitTime[n];
        float tp = p >= 0 ? concert.hitTime[p] : tn - 1f;
        float t0 = Mathf.Max(tp, tn - 0.45f);
        float hover = 0.08f * Mathf.Clamp01((t0 - tp) / 0.2f);
        if (el < t0) return a + Vector3.up * (0.08f * Mathf.Clamp01((el - tp) / 0.2f));
        float u = Mathf.Clamp01((el - t0) / Mathf.Max(0.001f, tn - t0));
        float s = u * u * (3f - 2f * u);
        Vector3 b = Grip(PieceOf(concert.hitNote[n]));
        float amp = 0.04f + 0.11f * Mathf.Clamp01((tn - t0) / 0.45f);
        return Vector3.Lerp(a, b, s) + Vector3.up * (hover * (1f - u) + amp * Mathf.Sin(Mathf.PI * u));
    }

    void TwoBone(Transform a, Transform b, Transform c, Vector3 target, Vector3 pole)
    {
        float l1 = Vector3.Distance(a.position, b.position), l2 = Vector3.Distance(b.position, c.position);
        Vector3 at = target - a.position;
        float d = Mathf.Clamp(at.magnitude, Mathf.Abs(l1 - l2) + 0.001f, l1 + l2 - 0.001f);
        Vector3 dir = at.normalized;
        float x = (l1 * l1 - l2 * l2 + d * d) / (2f * d), hh = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
        Vector3 pdir = Vector3.ProjectOnPlane(pole - a.position, dir).normalized;
        Vector3 elbow = a.position + dir * x + pdir * hh;
        a.rotation = Quaternion.FromToRotation(b.position - a.position, elbow - a.position) * a.rotation;
        b.rotation = Quaternion.FromToRotation(c.position - b.position, (a.position + dir * d) - b.position) * b.rotation;
    }

    public override void PostLateUpdate()
    {
        if (concert == null || bones == null) return;
        int s = concert.curSong; float el = concert.curEl;
        if (s != song || el < lastEl - 0.05f) Reset(s);
        lastEl = el;
        for (int i = 0; i < bones.Length; i++) bones[i].localRotation = rest[i];

        float beat = 0f;
        if (s >= 0)
        {
            for (int h = 0; h < 3; h++)
            {
                int end = concert.hitStart[s + 1];
                while (nxt[h] >= 0 && concert.hitTime[nxt[h]] <= el) { prv[h] = nxt[h]; nxt[h] = NextFor(h, nxt[h] + 1, end); }
            }
            beat = el * concert.bpms[s] / 60f;
        }
        // torso y cabeza al pulso
        float ph = beat - Mathf.Floor(beat);
        float nod = s >= 0 ? (3.5f * Mathf.Pow(1f - ph, 3f) + 1.5f * Mathf.Sin(beat * 1.5708f)) : 0f;
        spine.rotation = Quaternion.AngleAxis(nod * 0.6f, kit.right) * spine.rotation;
        head.rotation = Quaternion.AngleAxis(nod * 0.8f, kit.right) * head.rotation;

        // pie del bombo: sube entre golpes, baja a 0 en el golpe
        if (s >= 0)
        {
            float dtn = nxt[2] >= 0 ? concert.hitTime[nxt[2]] - el : 9f;
            float since = prv[2] >= 0 ? el - concert.hitTime[prv[2]] : 9f;
            float r = 0.4f * Mathf.Clamp01(Mathf.Min(dtn, since) / 0.15f);
            thighR.rotation = Quaternion.AngleAxis(-10f * r, kit.right) * thighR.rotation;
        }

        // brazos
        Vector3 gl = s >= 0 ? HandPos(0, el) : Grip(0), gr = s >= 0 ? HandPos(1, el) : Grip(2);
        TwoBone(upL, loL, haL, gl, upL.position - kit.right * 0.25f - Vector3.up * 0.6f - kit.forward * 0.2f);
        TwoBone(upR, loR, haR, gr, upR.position + kit.right * 0.25f - Vector3.up * 0.6f - kit.forward * 0.2f);
    }
}
