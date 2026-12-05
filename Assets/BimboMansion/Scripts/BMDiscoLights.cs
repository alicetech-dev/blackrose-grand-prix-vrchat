// BIMBOLAND 2049 — platos LED de fiesta (pedido 2026-11-09: "luces plato redondo LED con proyección de luz triangular de
// colores que cambien de patrón según la música (al azar), no tan frenético: cada ciertos minutos cambia el color estático
// pero lo hace con un efecto").
// Sin red: todas las clientas calculan lo mismo con la hora del servidor (ciclo = hora / periodo; paleta y patrón por hash).
// Efecto de cambio: barrido luz por luz con un destello blanco que se funde al color nuevo; después queda fijo.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMDiscoLights : UdonSharpBehaviour
{
    public Material[] beams;      // haz (BimboMansion/LightBeam, _Color)
    public Material[] pools;      // charco en el piso (BimboMansion/LightBeam, _Color)
    public Material[] lenses;     // lente del plato (Standard, _EmissionColor)
    public float period = 180f;   // segundos con un mismo color
    public float sweep = 5f;      // duración del barrido
    public float flash = 0.8f;    // destello blanco por luz

    Color[] palette = new Color[] {
        new Color(1f, 0.18f, 0.65f), new Color(0.25f, 0.95f, 1f), new Color(0.6f, 0.3f, 1f), new Color(1f, 0.8f, 0.25f),
        new Color(1f, 0.1f, 0.3f),  new Color(0.3f, 1f, 0.55f),  new Color(1f, 0.45f, 0.85f), new Color(0.2f, 0.4f, 1f),
    };
    int lastCycle = -1; bool settled;
    Color[] from, to;

    void Start()
    {
        int n = beams.Length; from = new Color[n]; to = new Color[n];
        int c = Cycle(); Pick(c, to); for (int i = 0; i < n; i++) { from[i] = to[i]; Apply(i, to[i]); }
        lastCycle = c; settled = true;
    }

    float Now() { return (Networking.GetServerTimeInMilliseconds() & 0x7FFFFFFF) / 1000f; }
    int Cycle() { return Mathf.FloorToInt(Now() / period); }
    int Hash(int x) { x = ((x >> 16) ^ x) * 0x45d9f3b; x = ((x >> 16) ^ x) * 0x45d9f3b; x = (x >> 16) ^ x; return x & 0x7FFFFFFF; }

    void Pick(int cycle, Color[] dst)
    {
        int n = dst.Length; int h = Hash(cycle * 31 + 7);
        int pat = h % 3; int a = (h / 3) % palette.Length; int b = (a + 1 + (h / 29) % (palette.Length - 1)) % palette.Length;
        for (int i = 0; i < n; i++)
        {
            if (pat == 0) dst[i] = palette[a];                                     // todo de un color
            else if (pat == 1) dst[i] = (i % 2 == 0) ? palette[a] : palette[b];    // dos colores alternados
            else dst[i] = palette[(a + i) % palette.Length];                       // arcoíris repartido
        }
    }

    void Apply(int i, Color c)
    {
        if (beams[i] != null) beams[i].SetColor("_Color", c);
        if (pools[i] != null) pools[i].SetColor("_Color", c);
        if (lenses[i] != null) lenses[i].SetColor("_EmissionColor", c * 3f);
    }

    void Update()
    {
        int c = Cycle();
        if (c != lastCycle)
        {
            for (int i = 0; i < to.Length; i++) from[i] = to[i];
            Pick(c, to); lastCycle = c; settled = false;
        }
        if (settled) return;
        float t = Now() - c * period;
        int n = beams.Length; bool done = true;
        for (int i = 0; i < n; i++)
        {
            float start = sweep * i / Mathf.Max(1, n);
            float k = (t - start) / flash;
            Color col;
            if (k < 1f) done = false;
            if (k < 0f) col = from[i];
            else if (k < 0.25f) col = Color.Lerp(from[i], Color.white, k * 4f);           // sube al blanco
            else if (k < 1f) col = Color.Lerp(Color.white, to[i], (k - 0.25f) / 0.75f);  // y se funde al color nuevo
            else col = to[i];
            Apply(i, col);
        }
        if (done) settled = true;
    }
}
