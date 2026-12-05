// BIMBOLAND 2049 — escenario de rock flotante (pedido 2026-11-17). Reproductor sincronizado para todas:
// el dueño elige tema (o pasa al siguiente cuando termina) y publica la hora de servidor de inicio; cada clienta
// reproduce su copia local y corrige la deriva. Dos fuentes 3D (PA izquierdo = canal L, PA derecho = canal R)
// → el estéreo se oye según dónde estés, con doppler de Unity si pasás rápido.
// Las señales (fuego, fuegos artificiales, flash) y los golpes de batería vienen horneados del MIDI por BuildConcierto.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class BMConcert : UdonSharpBehaviour
{
    [Header("Audio")]
    public AudioSource srcL, srcR, crowd, cheer, boom;
    public AudioClip[] clipsL, clipsR;
    public string[] titles;
    public float[] bpms, lengths;

    [Header("Señales horneadas (todas las canciones; tema i = [cueStart[i], cueStart[i+1]) )")]
    public int[] cueStart; public float[] cueTime; public int[] cueKind;   // 0 fuego, 1 fuegos artificiales, 2 flash
    public int[] hitStart; public float[] hitTime; public int[] hitNote;   // batería (para animar a la baterista)

    [Header("Show")]
    public ParticleSystem[] flames, fireworks;
    public Transform[] movers; public Material[] moverMats; public Transform[] lasers; public Material[] laserMats;
    public TextMeshPro[] displays;
    public float autoNextGap = 6f;
    [System.NonSerialized] public int curSong = -1;      // lo lee BMDrummer: tema sonando (−1 = nada)
    [System.NonSerialized] public float curEl;           // segundos desde el inicio del tema

    [UdonSynced] public int song = -1;
    [UdonSynced] public double startSec;
    [UdonSynced] public int seq;

    int localSeq = -1, cue, cueEnd, fwNext; float driftCheck, flash; bool ended;
    Quaternion[] moverRest, laserRest;
    Color[] pal;

    void Start()
    {
        pal = new Color[] { new Color(1f, 0.15f, 0.65f), new Color(0.2f, 0.9f, 1f), new Color(0.65f, 0.3f, 1f), new Color(1f, 0.75f, 0.2f), new Color(1f, 0.1f, 0.25f) };
        moverRest = new Quaternion[movers.Length]; for (int i = 0; i < movers.Length; i++) moverRest[i] = movers[i].localRotation;
        laserRest = new Quaternion[lasers.Length]; for (int i = 0; i < lasers.Length; i++) laserRest[i] = lasers[i].localRotation;
        if (Networking.IsOwner(gameObject) && song < 0) _Play(0);
        Show();
    }

    double Now() { return Networking.GetServerTimeInSeconds(); }

    // ---------- control (botones)
    public void _Play(int i)
    {
        if (i < 0 || i >= clipsL.Length) return;
        if (!Networking.IsOwner(gameObject)) Networking.SetOwner(Networking.LocalPlayer, gameObject);
        song = i; startSec = Now() + 0.6; seq++;
        RequestSerialization(); Show();
    }
    public void _Stop()
    {
        if (!Networking.IsOwner(gameObject)) Networking.SetOwner(Networking.LocalPlayer, gameObject);
        song = -1; seq++; RequestSerialization(); Show();
    }
    public void _Next() { _Play(song < 0 ? 0 : (song + 1) % clipsL.Length); }

    public override void OnDeserialization() { Show(); }

    void Show()
    {
        if (displays == null) return;
        string s = "<color=#FF3FB0><b>BLACKROSE LIVE</b></color>\n";
        for (int i = 0; i < titles.Length; i++)
            s += (i == song ? "<color=#3FE8FF>> " : "<color=#B9A8FF>   ") + (i + 1) + ". " + titles[i] + "</color>\n";
        if (song < 0) s += "<color=#888888>— en pausa —</color>";
        for (int d = 0; d < displays.Length; d++) if (displays[d] != null) displays[d].text = s;
    }

    // ---------- reproducción
    void Begin(double el)
    {
        localSeq = seq; ended = false;
        srcL.Stop(); srcR.Stop();
        if (song < 0) { Show(); return; }
        srcL.clip = clipsL[song]; srcR.clip = clipsR[song];
        float t = Mathf.Clamp((float)el, 0f, lengths[song] - 0.05f);
        srcL.time = t; srcR.time = t;
        srcL.Play(); srcR.Play();
        cue = cueStart[song]; cueEnd = cueStart[song + 1];
        while (cue < cueEnd && cueTime[cue] < el - 0.25f) cue++;   // al entrar tarde no se disparan las pasadas
        driftCheck = 1f; Show();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (seq != localSeq)
        {
            if (song < 0) { localSeq = seq; srcL.Stop(); srcR.Stop(); Show(); }
            else
            {
                double e0 = Now() - startSec;
                if (e0 >= -0.02) Begin(e0);   // espera el instante de inicio común
            }
        }
        if (song < 0 || seq != localSeq) { curSong = -1; Idle(dt); return; }

        double el = Now() - startSec;
        float len = lengths[song];
        if (el > len)
        {
            if (!ended) { ended = true; if (cheer != null) cheer.Play(); }
            if (el > len + autoNextGap && Networking.IsOwner(gameObject)) _Next();
            curSong = -1;
            Idle(dt); return;
        }

        // deriva: cada segundo, si se aleja más de 80 ms del reloj común, salta
        driftCheck -= dt;
        if (driftCheck <= 0f)
        {
            driftCheck = 1f;
            if (!srcL.isPlaying) { srcL.Play(); srcR.Play(); }
            if (Mathf.Abs(srcL.time - (float)el) > 0.08f) { srcL.time = (float)el; }
            srcR.timeSamples = srcL.timeSamples;
        }

        curSong = song; curEl = (float)el;
        // señales horneadas
        while (cue < cueEnd && cueTime[cue] <= el) { Fire(cueKind[cue]); cue++; }

        // luces al pulso
        float beat = (float)(el * bpms[song] / 60.0);
        Lights(beat, dt);
    }

    void Fire(int kind)
    {
        if (kind == 0) { for (int i = 0; i < flames.Length; i++) flames[i].Play(); flash = 1f; }
        else if (kind == 1)
        {
            for (int k = 0; k < 3 && fireworks.Length > 0; k++) { fireworks[fwNext].Play(); fwNext = (fwNext + 1) % fireworks.Length; }
            if (boom != null) boom.PlayDelayed(1.7f);
        }
        else flash = Mathf.Max(flash, 0.6f);
    }

    void Lights(float beat, float dt)
    {
        int bar = Mathf.Max(0, Mathf.FloorToInt(beat / 4f));   // el compás −1 (primeros ms) rompía el índice de la paleta
        float ph = beat - Mathf.Floor(beat);
        flash = Mathf.Max(0f, flash - dt * 2.5f);
        Color a = pal[bar % pal.Length], b = pal[(bar + 2) % pal.Length];
        float pulse = 0.55f + 0.45f * (1f - ph);   // golpe en cada negra
        if (moverMats.Length > 0) moverMats[0].SetColor("_Color", Color.Lerp(a * pulse, Color.white, flash));
        if (moverMats.Length > 1) moverMats[1].SetColor("_Color", Color.Lerp(b * pulse, Color.white, flash));
        for (int i = 0; i < movers.Length; i++)
        {
            float s = (i % 2 == 0) ? 1f : -1f;
            float yaw = Mathf.Sin(beat * 0.392699f + i * 0.7f) * 32f * s;   // un vaivén cada 16 tiempos
            float pitch = Mathf.Sin(beat * 0.785398f + i) * 14f;
            movers[i].localRotation = moverRest[i] * Quaternion.Euler(pitch, yaw, 0f);
        }
        for (int i = 0; i < lasers.Length; i++)
        {
            float yaw = Mathf.Sin(beat * 0.19635f + i * 1.3f) * 40f;
            lasers[i].localRotation = laserRest[i] * Quaternion.Euler(Mathf.Sin(beat * 0.5f + i) * 8f, yaw, 0f);
        }
        if (laserMats.Length > 0) laserMats[0].SetColor("_Color", (bar % 2 == 0 ? new Color(0.2f, 1f, 0.5f) : new Color(1f, 0.1f, 0.6f)) * (0.8f + flash));
    }

    void Idle(float dt)
    {
        float t = Time.time;
        for (int i = 0; i < movers.Length; i++) movers[i].localRotation = moverRest[i] * Quaternion.Euler(Mathf.Sin(t * 0.3f + i) * 6f, Mathf.Sin(t * 0.2f + i * 0.5f) * 15f, 0f);
        if (moverMats.Length > 0) moverMats[0].SetColor("_Color", pal[1] * 0.35f);
        if (moverMats.Length > 1) moverMats[1].SetColor("_Color", pal[2] * 0.35f);
        if (laserMats.Length > 0) laserMats[0].SetColor("_Color", Color.black);
    }
}
