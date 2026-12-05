// BIMBOLAND 2049 — control de carrera (UdonSharp). Un solo objeto en la escena ("Race_v1").
// Estados: 0 = práctica libre (vueltas cronometradas), 1 = carrera (grilla -> 5 luces rojas -> se apagan -> ¡vamos!).
// Cada auto cuenta sus propias vueltas (su dueña) y este script arma la tabla de posiciones en cada clienta.
// El botón de largada (Interact en el panel MOTHER AI de la recta) lo puede tocar cualquiera.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class BMRace : UdonSharpBehaviour
{
    [Header("Pista (lo llena el editor)")]
    public Collider[] cps;
    public Collider[] drsOn;
    public Collider[] drsOff;
    public Collider pitLane;
    public Collider[] pitBoxes;
    public Transform[] gridSlots;
    public BMCar[] cars;

    [Header("Semáforo y pantallas")]
    public GameObject[] redLights;      // 5 pares de luces rojas (se encienden de a una)
    public GameObject greenLights;
    public TextMeshPro board;           // tabla grande sobre la recta
    public TextMeshPro panelText;       // panel MOTHER AI con el botón
    public TextMeshPro botText;         // panel de rivales IA
    public AudioSource beep;
    public AudioClip beepLow, beepGo;

    [Header("Reglas")]
    public int laps = 3;
    public float autoEndAfterLeader = 60f;
    public AudioClip fanfare;            // presentación estilo arcade antes de la cuenta regresiva
    public float introSec = 10f;
    [Header("Rivales IA (para jugar sola)")]
    public float botSkill = 0.8f;        // 0.6 = tranquilas · 0.8 = parejas · 1 = al límite

    [UdonSynced] public int state;
    [UdonSynced] public int startMs;
    [UdonSynced] public int leaderFinishMs;
    [UdonSynced] public int botCount = 3;   // rivales IA que completan la grilla (0 = apagados)

    [HideInInspector] public int[] rankOf;  // posición (1..n) de cada auto, 0 = no corre; lo usa el mapa
    int botsFor;

    int lastLit = -1; float boardTimer; int fanfareFor;

    void Start() { ShowLights(0, false); rankOf = new int[cars.Length]; }

    // botón de rivales: 0 -> 1 -> 3 -> 5 -> 7 -> 0
    public void _CycleBots()
    {
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        botCount = botCount >= 7 ? 0 : botCount <= 0 ? 1 : botCount == 1 ? 3 : botCount == 3 ? 5 : 7;
        RequestSerialization();
    }

    // la master pone/saca a los rivales IA al cambiar el estado de la carrera
    void BotsTick()
    {
        if (!Networking.IsMaster) return;
        if (state == 1 && startMs != botsFor)
        {
            botsFor = startMs;
            int need = Mathf.Clamp(botCount, 0, cars.Length - 1);
            VRCPlayerApi me = Networking.LocalPlayer;
            for (int i = cars.Length - 1; i >= 0; i--)      // los que ya eran rivales siguen (o se van si bajaron la cantidad)
            {
                BMCar c = cars[i];
                if (c == null || !c.bot) continue;
                Networking.SetOwner(me, c.gameObject);
                if (need > 0) { c._BotStart(); need--; } else c._BotRelease();
            }
            for (int i = cars.Length - 1; i >= 0 && need > 0; i--)   // el resto, de atrás para adelante: las jugadoras largan adelante
            {
                BMCar c = cars[i];
                if (c == null || c.occupied) continue;
                Networking.SetOwner(me, c.gameObject);
                c._BotStart(); need--;
            }
        }
        else if (state == 0 && botsFor != 0)
        {
            botsFor = 0;
            for (int i = 0; i < cars.Length; i++)
            {
                BMCar c = cars[i];
                if (c == null || !c.bot) continue;
                Networking.SetOwner(Networking.LocalPlayer, c.gameObject);
                c._BotRelease();
            }
        }
    }

    // botón del panel
    public override void Interact() { _StartRace(); }

    public void _StartRace()
    {
        if (state == 1 && Networking.GetServerTimeInMilliseconds() - startMs < 0) return;   // ya está en cuenta regresiva
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        state = 1; startMs = Networking.GetServerTimeInMilliseconds() + 7000 + (int)(introSec * 1000f); leaderFinishMs = 0;
        RequestSerialization();
    }

    public void _EndRace()
    {
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        state = 0; RequestSerialization();
    }

    public void _CarFinished()
    {
        // lo llama el auto local que cruzó la meta en la última vuelta; la primera fija el reloj de cierre
        if (leaderFinishMs != 0) return;
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        leaderFinishMs = Networking.GetServerTimeInMilliseconds(); RequestSerialization();
    }

    void Update()
    {
        int now = Networking.GetServerTimeInMilliseconds();
        if (state == 1)
        {
            int toGo = startMs - now;
            if (toGo > 7000 && fanfareFor != startMs)
            {
                fanfareFor = startMs;
                if (toGo > 7000 + (int)(introSec * 1000f) - 2500 && beep != null && fanfare != null) beep.PlayOneShot(fanfare);
            }
            if (toGo > 0)
            {
                int lit = Mathf.Clamp(5 - Mathf.CeilToInt((toGo - 1000) / 1000f), 0, 5);   // una luz por segundo; a los 1 s quedan las 5
                if (lit != lastLit) { lastLit = lit; ShowLights(lit, false); if (lit > 0 && beep != null && beepLow != null) beep.PlayOneShot(beepLow); }
            }
            else if (lastLit != 99)
            {
                lastLit = 99; ShowLights(0, true);
                if (beep != null && beepGo != null) beep.PlayOneShot(beepGo);
                SendCustomEventDelayedSeconds(nameof(_GreenOff), 3f);
            }
            // cierre automático: 60 s después de que llega la primera
            if (leaderFinishMs != 0 && Networking.IsOwner(gameObject))
            {
                bool all = now - leaderFinishMs > 4000;            // si ya llegaron todas las que corren, se cierra a los 4 s
                for (int i = 0; i < cars.Length && all; i++) if (cars[i] != null && cars[i].occupied && cars[i].finishMs == 0) all = false;
                if (all || now - leaderFinishMs > autoEndAfterLeader * 1000f) _EndRace();
            }
        }
        else if (lastLit != -1) { lastLit = -1; ShowLights(0, false); }

        BotsTick();
        boardTimer -= Time.deltaTime;
        if (boardTimer <= 0f) { boardTimer = 0.5f; UpdateBoard(now); }
    }

    public void _GreenOff() { if (greenLights != null) greenLights.SetActive(false); }

    void ShowLights(int lit, bool green)
    {
        for (int i = 0; i < redLights.Length; i++) if (redLights[i] != null) redLights[i].SetActive(i < lit);
        if (greenLights != null) greenLights.SetActive(green);
    }

    string Clock(float s)
    {
        if (s <= 0f) return "--:--.--";
        int m = Mathf.FloorToInt(s / 60f); float r = s - m * 60f;
        return m.ToString() + ":" + (r < 10f ? "0" : "") + r.ToString("0.00");
    }

    void UpdateBoard(int now)
    {
        int n = cars.Length;
        // orden: terminadas por tiempo de llegada, después por progreso
        int[] order = new int[n]; for (int i = 0; i < n; i++) order[i] = i;
        for (int a = 1; a < n; a++)
        {
            int key = order[a]; int b = a - 1;
            while (b >= 0 && Ahead(key, order[b])) { order[b + 1] = order[b]; b--; }
            order[b + 1] = key;
        }
        string t = state == 1 ? "<color=#FF4FB8>BLACKROSE GRAND PRIX</color>  " + laps.ToString() + " VUELTAS\n" : "<color=#3FF3FF>PRÁCTICA LIBRE</color>\n";
        if (state == 1 && startMs - now > 7000) t += "<color=#FFD040>PRESENTANDO EL CIRCUITO...</color>\n";
        else if (state == 1 && startMs - now > 0) t += "<color=#FF5F5F>LARGADA EN " + Mathf.CeilToInt((startMs - now) / 1000f).ToString() + "</color>\n";
        int shown = 0;
        if (rankOf == null || rankOf.Length != n) rankOf = new int[n];
        for (int i = 0; i < n; i++) rankOf[i] = 0;
        for (int i = 0; i < n; i++)
        {
            BMCar c = cars[order[i]];
            if (!c.occupied && c.lap == 0 && c.bestLap <= 0f) continue;
            shown++; rankOf[order[i]] = shown;
            string pos = shown.ToString() + ". ";
            string extra;
            if (state == 1)
            {
                if (c.finishMs != 0) extra = "<color=#FFD040>" + Clock((c.finishMs - startMs) / 1000f) + "</color>";
                else extra = "V" + Mathf.Max(1, c.lap).ToString() + "/" + laps.ToString();
            }
            else extra = "mejor " + Clock(c.bestLap);
            string who = c.dollName;
            if (c.occupied && !c.bot) { VRCPlayerApi o = Networking.GetOwner(c.gameObject); if (o != null) who = o.displayName; }
            else if (c.bot) who = "<color=#9A9AB0>" + c.dollName + " (IA)</color>";
            t += pos + who + "  " + extra + "\n";
        }
        if (shown == 0) t += "subite a un auto en los boxes\n";
        if (board != null) board.text = t;
        if (botText != null)
            botText.text = "<color=#FF4FB8>RIVALES IA</color>\n" + (botCount <= 0 ? "apagados" : botCount.ToString()) + "\n<size=60%>tocá para cambiar</size>";
        if (panelText != null)
            panelText.text = "<color=#FF4FB8>MOTHER AI</color> · CARRERA\n" + (state == 1 ? "en curso · tocá para reiniciar" : "tocá para LARGAR\n(" + laps.ToString() + " vueltas)");
    }

    bool Ahead(int i, int j)
    {
        BMCar a = cars[i], b = cars[j];
        if (state == 1)
        {
            if (a.finishMs != 0 && b.finishMs != 0) return a.finishMs < b.finishMs;
            if (a.finishMs != 0) return true;
            if (b.finishMs != 0) return false;
            return a.progress > b.progress;
        }
        float x = a.bestLap > 0f ? a.bestLap : 1e9f, y = b.bestLap > 0f ? b.bestLap : 1e9f;
        return x < y;
    }
}
