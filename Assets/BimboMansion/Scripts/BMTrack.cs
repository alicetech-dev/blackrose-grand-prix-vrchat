// BIMBOLAND 2049 — datos de la pista para Udon (los llena el editor: Bimbo Mansion > Rebuild Cars + Pits).
// Una muestra cada 4 m de Track/centerline.txt: posición, dirección y ancho. Sirve para el respawn, saber si un auto
// está fuera de pista y (más adelante) la IA.
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMTrack : UdonSharpBehaviour
{
    public Vector3[] pts;
    public Vector3[] dirs;
    public float[] widths;
    public float[] arc;          // metros a lo largo del eje desde la muestra 0 (para la trazada ideal)
    public float lapLength;

    /// Posición a lo largo de la vuelta (m) proyectando sobre la muestra i.
    public float ArcAt(Vector3 p, int i)
    {
        if (arc == null || arc.Length != pts.Length || lapLength <= 0f) return 0f;
        float d = Mathf.Clamp(Vector3.Dot(p - pts[i], dirs[i]), -8f, 8f);
        float s = arc[i] + d;
        if (s < 0f) s += lapLength; if (s >= lapLength) s -= lapLength;
        return s;
    }

    /// Índice de la muestra más cercana. Busca primero alrededor de `hint` (barato) y si no convence, en toda la pista.
    public int Nearest(Vector3 p, int hint)
    {
        int n = pts.Length; if (n == 0) return 0;
        int best = 0; float bd = float.MaxValue;
        if (hint >= 0 && hint < n)
        {
            for (int k = -25; k <= 25; k++)
            {
                int i = (hint + k + n) % n; float d = (pts[i] - p).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            if (bd < 400f) return best;   // a menos de 20 m: listo
        }
        for (int i = 0; i < n; i++) { float d = (pts[i] - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
        return best;
    }

    /// Distancia lateral (en el plano) al eje de la pista en la muestra i.
    public float Lateral(Vector3 p, int i)
    {
        Vector3 d = p - pts[i]; Vector3 t = dirs[i];
        Vector3 right = new Vector3(t.z, 0f, -t.x);
        return Vector3.Dot(d, right);
    }
}
