// BIMBOLAND 2049 — cinemática de presentación del circuito: una cámara de TV con 9 tomas (aérea, helicóptero, grúa en la recta,
// borde de pista, cámara trasera, cámara frontal baja, lateral, parrilla y cierre) que se ve en la pantalla gigante junto a la largada.
// Sigue a los autos reales cuando hay carrera; si no, a un "auto fantasma" que recorre la pista. Todo es local (no sincroniza);
// la cámara solo se enciende mientras alguien la está viendo, así no cuesta nada el resto del tiempo.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMCinematic : UdonSharpBehaviour
{
    public Camera cam;
    public BMTrack track;
    public BMRace race;
    public TextMeshPro caption;
    public GameObject idleCover;          // cartel "tocá para ver" que tapa la pantalla cuando está apagada
    public float shotSec = 6.5f;
    public float ghostSpeed = 78f;        // m/s del auto fantasma
    public Transform mansionFocus;        // hacia dónde mira la toma de cierre

    bool playing;
    float t;
    int lastShot = -1;
    Vector3 center; float radius;
    Vector3 fPos, fDir;                   // foco actual (auto real o fantasma)
    Vector3 camPos; Quaternion camRot; bool camInit;
    Vector3 anchorPos; float anchorS;
    int prevState; float endT = -1f;
    public BMPodium podium;

    string[] names = new string[] {
        "VISTA AÉREA", "HELICÓPTERO", "GRÚA · RECTA DE LARGADA", "BORDE DE PISTA", "CÁMARA TRASERA",
        "CÁMARA FRONTAL BAJA", "LATERAL", "PARRILLA", "BLACKROSE GRAND PRIX", "PODIO" };

    void Start()
    {
        if (track == null || track.pts == null || track.pts.Length == 0) return;
        Vector3 mn = track.pts[0], mx = track.pts[0];
        for (int i = 0; i < track.pts.Length; i++) { mn = Vector3.Min(mn, track.pts[i]); mx = Vector3.Max(mx, track.pts[i]); }
        center = (mn + mx) * 0.5f; radius = Mathf.Max(mx.x - mn.x, mx.z - mn.z) * 0.5f;
        if (cam != null) cam.enabled = false;
        SetCaption("");
    }

    public override void Interact() { _Toggle(); }

    public void _Toggle()
    {
        playing = !playing;
        if (cam != null) cam.enabled = playing;
        if (idleCover != null) idleCover.SetActive(!playing);
        t = 0f; lastShot = -1; camInit = false;
        if (!playing) SetCaption("");
    }

    void SetCaption(string s) { if (caption != null) caption.text = s; }

    // muestra de la pista a los s metros (con vuelta); deja el resultado en fPos / fDir
    void SampleTrack(float s)
    {
        int n = track.pts.Length; float L = track.lapLength;
        s = ((s % L) + L) % L;
        int i = Mathf.Clamp(Mathf.FloorToInt(s / L * n), 0, n - 1);
        int j = (i + 1) % n; float seg = L / n; float f = Mathf.Clamp01((s - i * seg) / seg);
        fPos = Vector3.Lerp(track.pts[i], track.pts[j], f);
        fDir = Vector3.Lerp(track.dirs[i], track.dirs[j], f).normalized;
    }

    // foco k: un auto real si hay carrera y está activo; si no, el fantasma desfasado k*45 m
    void Focus(int k)
    {
        if (race != null && race.state == 1 && race.cars != null && race.cars.Length > 0)
        {
            int kk = k; if (k == 0) { for (int q = 0; q < race.cars.Length; q++) if (race.rankOf != null && q < race.rankOf.Length && race.rankOf[q] == 1) kk = q; }
            BMCar c = race.cars[kk % race.cars.Length];
            if (c != null && c.gameObject.activeInHierarchy) { fPos = c.transform.position; fDir = c.transform.forward; return; }
        }
        SampleTrack(t * ghostSpeed + k * 45f);
    }

    void PlaceAnchor()
    {
        if (race != null && race.state == 1) { Focus(1); anchorS = track.ArcAt(fPos, track.Nearest(fPos, 0)) + 45f; }
        else anchorS = track.lapLength * (0.15f + 0.1f * Random.value);
        SampleTrack(anchorS);
        Vector3 r = new Vector3(fDir.z, 0f, -fDir.x);
        anchorPos = fPos + r * (track.widths[0] * 0.5f + 5f) + Vector3.up * 1.1f;
    }

    void Update()
    {
        if (!playing || cam == null || track == null || track.pts == null || track.pts.Length == 0) return;
        t += Time.deltaTime;
        int shot; float u; int seg;
        float shotLen = shotSec;
        int st = race != null ? race.state : 0;
        if (st == 0 && prevState == 1) endT = 0f;
        prevState = st;
        if (st == 0 && endT >= 0f) endT += Time.deltaTime;
        if (st == 1)
        {   // Gran Premio: previa -> luces -> carrera con cortes de TV
            endT = -1f;
            float e = -(race.startMs - Networking.GetServerTimeInMilliseconds()) / 1000f;   // seg desde la largada (negativo antes)
            float pre = race.introSec + 7f;
            if (e < -pre * 0.62f) { shot = 0; seg = 0; u = Mathf.Clamp01((e + pre) / (pre * 0.38f)); shotLen = pre * 0.38f; }
            else if (e < -pre * 0.30f) { shot = 2; seg = 1; u = Mathf.Clamp01((e + pre * 0.62f) / (pre * 0.32f)); shotLen = pre * 0.32f; }
            else if (e < 0f) { shot = 7; seg = 2; u = Mathf.Clamp01((e + pre * 0.30f) / (pre * 0.30f)); shotLen = pre * 0.30f; }
            else
            {
                float rs = 4.2f; int k = Mathf.FloorToInt(e / rs); u = (e - k * rs) / rs; seg = 10 + k; shotLen = rs;
                int[] seq = new int[] { 1, 4, 3, 5, 6, 4, 1, 3, 5, 6 };
                shot = seq[k % seq.Length];
            }
        }
        else if (endT >= 0f && endT < 30f && podium != null)
        {   // premiación
            if (endT < 9f) { shot = 9; seg = 100; u = endT / 9f; shotLen = 9f; }
            else if (endT < 16f) { shot = 8; seg = 101; u = (endT - 9f) / 7f; shotLen = 7f; }
            else { shot = 0; seg = 102; u = (endT - 16f) / 14f; shotLen = 14f; }
        }
        else
        {
            float total = shotSec * 9f;
            if (t >= total) t -= total;
            shot = Mathf.Min(Mathf.FloorToInt(t / shotSec), 8);
            u = (t - shot * shotSec) / shotSec; seg = shot;
        }
        if (seg != lastShot) { lastShot = seg; SetCaption("<size=70%><color=#3FF3FF>BIMBOLAND 2049</color></size>\n" + (shot < names.Length ? names[shot] : "PODIO")); camInit = false; if (shot == 3) PlaceAnchor(); }

        Vector3 pos = Vector3.zero; Vector3 look = Vector3.zero; float fov = 60f;
        Vector3 up = Vector3.up;

        if (shot == 0)
        {   // órbita alta sobre todo el circuito
            float a = (t * 0.07f) * Mathf.PI * 2f;
            pos = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * 1.6f + up * (radius * 1.1f + 40f);
            look = center; fov = 55f;
        }
        else if (shot == 1)
        {   // helicóptero: vuela sobre el eje, un poco atrás y arriba del auto, mirando adelante
            Focus(0);
            pos = fPos - fDir * 22f + up * 28f; look = fPos + fDir * 25f; fov = 62f;
        }
        else if (shot == 2)
        {   // grúa: sube desde el borde de la recta de largada y mira la parrilla
            SampleTrack(0f);
            Vector3 right = new Vector3(fDir.z, 0f, -fDir.x);
            float w = track.widths[0] * 0.5f;
            pos = fPos + right * (w + 8f) - fDir * 30f + up * Mathf.Lerp(1.5f, 20f, Mathf.SmoothStep(0f, 1f, u));
            look = fPos + fDir * Mathf.Lerp(10f, 55f, u); fov = 50f;
        }
        else if (shot == 3)
        {   // borde de pista: cámara fija baja; el auto pasa y la cámara gira siguiéndolo
            pos = anchorPos;
            if (race != null && race.state == 1) Focus(1);
            else SampleTrack(anchorS + (u - 0.5f) * 160f);
            look = fPos + up * 0.5f; fov = Mathf.Lerp(45f, 28f, u);
        }
        else if (shot == 4)
        {   // trasera: persigue al auto por detrás y arriba
            Focus(2);
            pos = fPos - fDir * 7.5f + up * 2.6f; look = fPos + fDir * 6f + up * 0.6f; fov = 70f;
        }
        else if (shot == 5)
        {   // frontal baja: delante del auto, a ras del asfalto, mirándolo
            Focus(3);
            pos = fPos + fDir * 9f + up * 0.7f; look = fPos + up * 0.5f; fov = 75f;
        }
        else if (shot == 6)
        {   // lateral: viaja a su lado, mirando el costado
            Focus(0);
            Vector3 r = new Vector3(fDir.z, 0f, -fDir.x);
            pos = fPos + r * 8f + up * 1.3f - fDir * Mathf.Lerp(-2f, 3f, u); look = fPos + up * 0.5f; fov = 40f;
        }
        else if (shot == 7)
        {   // parrilla: órbita lenta y baja alrededor del primer puesto
            Vector3 gp = (race != null && race.gridSlots != null && race.gridSlots.Length > 0) ? race.gridSlots[0].position : track.pts[0];
            float a = u * 1.6f + 0.6f;
            pos = gp + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 7f + up * Mathf.Lerp(0.9f, 2.2f, u);
            look = gp + up * 0.6f; fov = 45f;
        }
        else if (shot == 9)
        {   // podio: órbita lenta y baja que sube al final
            Vector3 pp = podium.spots[0].position;
            float a = 0.9f + u * 1.4f;
            pos = pp + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Mathf.Lerp(9f, 14f, u) + up * Mathf.Lerp(1.6f, 7f, u);
            look = pp + up * 1.6f; fov = 48f;
        }
        else
        {   // cierre: la grúa se aleja hacia atrás y arriba de la recta, terminando mirando la mansión
            SampleTrack(0f);
            float e = Mathf.SmoothStep(0f, 1f, u);
            pos = fPos - fDir * Mathf.Lerp(20f, 140f, e) + up * Mathf.Lerp(4f, 70f, e);
            Vector3 m = mansionFocus != null ? mansionFocus.position : center;
            look = Vector3.Lerp(fPos + fDir * 40f, m, e); fov = Mathf.Lerp(60f, 50f, e);
        }

        // suavizado: en cortes duros salta directo; dentro de la toma sigue con inercia
        Quaternion want = Quaternion.LookRotation((look - pos).normalized, up);
        if (!camInit) { camPos = pos; camRot = want; camInit = true; }
        else
        {
            float k = 1f - Mathf.Exp(-9f * Time.deltaTime);
            camPos = Vector3.Lerp(camPos, pos, k);
            camRot = Quaternion.Slerp(camRot, want, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }
        cam.transform.SetPositionAndRotation(camPos, camRot);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-4f * Time.deltaTime));
    }
}
