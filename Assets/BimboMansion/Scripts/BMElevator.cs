using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using TMPro;

// BIMBOLAND 2049 - ascensor orbital: la capsula sale disparada por el tubo hasta la estacion. Sincronizado por hora del
// servidor (solo viaja la hora de salida y el sentido). Las pasajeras van sentadas en las 12 butacas.
// Sensacion de velocidad de escape: turbina que sube de tono, estelas, vibracion y tablero hasta 40.000 km/h (ficcion).
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class BMElevator : UdonSharpBehaviour
{
    public Transform cabin;
    public float yBottom;
    public float yTop;
    public float travelSec = 11f;
    public TextMeshPro label;
    public AudioSource hum;
    public AudioSource fx;
    public AudioClip launchClip;
    public AudioClip arriveClip;
    public ParticleSystem streaks;
    [UdonSynced] public int startMs;
    [UdonSynced] public bool up;
    float lastK = 2f;
    int seenStart;
    float baseX;
    float baseZ;

    void Start()
    {
        baseX = cabin.position.x;
        baseZ = cabin.position.z;
        seenStart = startMs;
    }

    // paneles al alcance de cada butaca (BMElevatorPanel): muestran el mismo tablero en corto
    public TextMeshPro[] seatLabels;

    public override void Interact() { Launch(); }

    public void Launch()
    {
        if (Progress() < 1f) return;
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        up = !up;
        startMs = Networking.GetServerTimeInMilliseconds();
        if (startMs == 0) startMs = 1;
        RequestSerialization();
    }

    float Progress()
    {
        if (startMs == 0) return 1f;
        return Mathf.Clamp01((Networking.GetServerTimeInMilliseconds() - startMs) / 1000f / travelSec);
    }

    void Update()
    {
        float k = Progress();
        if (startMs != seenStart)
        {
            seenStart = startMs;
            if (k < 0.3f && fx != null && launchClip != null) fx.PlayOneShot(launchClip, 1f);
        }
        if (k >= 1f && lastK >= 1f) return;
        // arranque brutal y frenada suave al llegar
        float e = k < 0.5f ? 4f * k * k * k : 1f - (1f - k) * (1f - k) * (1f - k) * 4f;
        float v = Mathf.Clamp01(k < 0.5f ? k * k * 4f * 1.0f : (1f - k) * (1f - k) * 4f);
        float y = up ? Mathf.Lerp(yBottom, yTop, e) : Mathf.Lerp(yTop, yBottom, e);
        if (startMs == 0) y = yBottom;
        float t = Time.time;
        cabin.position = new Vector3(baseX + Mathf.Sin(t * 41f) * 0.025f * v, y, baseZ + Mathf.Cos(t * 37f) * 0.025f * v);
        if (hum != null)
        {
            hum.volume = k < 1f ? 0.25f + 0.75f * v : 0f;
            hum.pitch = 0.45f + 2.4f * v;
        }
        if (streaks != null)
        {
            var em = streaks.emission;
            em.rateOverTime = k < 1f ? v * 260f : 0f;
            streaks.transform.localRotation = Quaternion.Euler(up ? 90f : -90f, 0f, 0f);
        }
        if (k >= 1f && lastK < 1f && fx != null && arriveClip != null) fx.PlayOneShot(arriveClip, 0.8f);
        lastK = k;
        string big, small;
        if (k < 1f)
        {
            float frac = (y - yBottom) / Mathf.Max(yTop - yBottom, 1f);
            string km = Mathf.RoundToInt(frac * 400f).ToString() + " km";
            string kmh = (Mathf.RoundToInt(v * 403f) * 100).ToString() + " km/h";
            big = "<color=#FFD040>" + km + "   " + kmh + "</color>\n<size=70%><color=#FF5F5F>VELOCIDAD DE ESCAPE</color></size>";
            small = "<color=#FFD040>" + km + "</color>\n<size=60%><color=#3FF3FF>" + kmh + "</color></size>";
        }
        else
        {
            string dir = up ? "BAJAR" : "SUBIR";
            big = "<color=#FF4FB8>ASCENSOR ORBITAL</color>\n<size=70%><color=#3FF3FF>toca el panel de tu butaca para " + dir + "</color></size>";
            small = "<color=#FF4FB8>" + (up ? "▼ " : "▲ ") + dir + "</color>\n<size=55%><color=#3FF3FF>" + (up ? "a la mansión" : "a la estación") + "</color></size>";
        }
        if (label != null) label.text = big;
        if (seatLabels == null) return;
        for (int i = 0; i < seatLabels.Length; i++) if (seatLabels[i] != null) seatLabels[i].text = small;
    }
}
