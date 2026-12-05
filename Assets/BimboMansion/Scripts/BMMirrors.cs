// BIMBOLAND 2049 — espejos por proximidad (pedido 2026-11-09: "muchos espejos para verme desde distintos ángulos").
// Cada lugar tiene dos espejos VRChat superpuestos: completo (refleja todo) y liviano (solo avatares). Este script
// enciende como mucho `maxActive` lugares, los más cercanos a la jugadora local que estén en su mismo piso y de frente.
// Botón en cada marco: COMPLETO → SOLO AVATARES → APAGADO (preferencia local, no se sincroniza).
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMMirrors : UdonSharpBehaviour
{
    public GameObject[] hq;          // espejo completo de cada lugar
    public GameObject[] lq;          // espejo solo avatares de cada lugar
    public Vector3[] spot;           // centro del espejo
    public Vector3[] facing;         // normal hacia donde mira el espejo (hacia la sala)
    public float[] reach;            // distancia a la que se enciende
    public TextMeshPro[] labels;     // textos de los botones
    public int maxActive = 2;
    public int mode;                 // 0 completo, 1 solo avatares, 2 apagado

    float timer; int[] on;

    void Start()
    {
        on = new int[hq.Length];
        for (int i = 0; i < hq.Length; i++) { hq[i].SetActive(false); lq[i].SetActive(false); on[i] = 0; }
        UpdateLabels();
    }

    public void _Cycle()
    {
        mode = (mode + 1) % 3;
        UpdateLabels();
        timer = 0f;
    }

    void UpdateLabels()
    {
        string t = mode == 0 ? "<color=#FF4FB8>ESPEJO</color>\nCOMPLETO" : mode == 1 ? "<color=#3FF3FF>ESPEJO</color>\nSOLO AVATARES" : "<color=#888888>ESPEJO</color>\nAPAGADO";
        for (int i = 0; i < labels.Length; i++) if (labels[i] != null) labels[i].text = t;
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = 0.25f;
        VRCPlayerApi lp = Networking.LocalPlayer;
        if (lp == null) return;
        Vector3 p = lp.GetPosition();
        int n = hq.Length;
        // los dos más cercanos válidos
        int b0 = -1, b1 = -1; float d0 = float.MaxValue, d1 = float.MaxValue;
        if (mode != 2)
            for (int i = 0; i < n; i++)
            {
                Vector3 d = p - spot[i];
                if (d.y < -2.6f || d.y > 1.2f) continue;                 // otro piso
                if (Vector3.Dot(d, facing[i]) < 0.15f) continue;          // detrás del espejo
                float h = new Vector2(d.x, d.z).magnitude;
                if (h > reach[i]) continue;
                if (h < d0) { d1 = d0; b1 = b0; d0 = h; b0 = i; }
                else if (h < d1) { d1 = h; b1 = i; }
            }
        if (maxActive < 2) b1 = -1;
        for (int i = 0; i < n; i++)
        {
            int want = (i == b0 || i == b1) ? (mode == 0 ? 1 : 2) : 0;
            if (want == on[i]) continue;
            on[i] = want;
            hq[i].SetActive(want == 1);
            lq[i].SetActive(want == 2);
        }
    }
}
