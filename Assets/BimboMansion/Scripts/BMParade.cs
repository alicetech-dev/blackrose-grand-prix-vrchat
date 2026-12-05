// BIMBOLAND 2049 — desfile de globos aerostáticos con formas (pedido 2026-11-10: corazón, as de espadas negro, pene gigante
// negro, zapato de tacón, bimbo de globo…, "como un desfile de globos aerostáticos").
// Los globos recorren en fila un circuito cerrado sobre el mar. Sin red: todas las clientas calculan la misma posición con la
// hora del servidor (se toma una vez y después se usa el reloj local, que es suave; se recalibra cada minuto).
// Siempre miran hacia la costa (norte) con un vaivén suave, para que desde la playa y la mansión se vean de frente.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMParade : UdonSharpBehaviour
{
    public Transform[] items;
    public Vector3[] path;          // circuito cerrado, una muestra cada `step` m (y = 0: la altura la da `heights`)
    public float step = 2f;
    public float speed = 2.4f;      // m/s
    public float[] offsets;         // metros de ventaja de cada globo en el circuito
    public float[] heights;         // altura de la canasta de cada globo
    public float bob = 1.2f;

    double clockBase; float recal;

    void Start() { Calibrate(); }

    void Calibrate()
    {
        clockBase = Networking.GetServerTimeInSeconds() - (double)Time.time;
        recal = 60f;
    }

    void Update()
    {
        recal -= Time.deltaTime;
        if (recal <= 0f)
        {
            double target = Networking.GetServerTimeInSeconds() - (double)Time.time;
            clockBase += (target - clockBase) * 0.5;   // sin saltos
            recal = 60f;
        }
        double t = clockBase + (double)Time.time;
        int n = path.Length; float L = n * step;
        double baseS = t * speed;
        for (int i = 0; i < items.Length; i++)
        {
            double x = baseS + offsets[i]; long laps = (long)(x / L);
            float s = (float)(x - laps * (double)L); if (s < 0f) s += L;
            float f = s / step; int a = Mathf.FloorToInt(f); float u = f - a; a = a % n; int b = (a + 1) % n;
            Vector3 p = Vector3.Lerp(path[a], path[b], u);
            float ph = i * 1.9f;
            float tt = Time.time;
            p.y = heights[i] + Mathf.Sin(tt * 0.31f + ph) * bob;
            items[i].SetPositionAndRotation(p, Quaternion.Euler(Mathf.Sin(tt * 0.23f + ph) * 2.5f, Mathf.Sin(tt * 0.11f + ph) * 12f, Mathf.Cos(tt * 0.19f + ph) * 2.5f));
        }
    }
}
