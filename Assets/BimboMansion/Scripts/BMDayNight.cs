// BIMBOLAND 2049 — selector de cielo (NOCHE / ATARDECER / DÍA), sincronizado para todas (pedido 2026-11-10).
// Un objeto maestro guarda el modo; los demás botones tienen `master` y solo le avisan.
// Cambia el skybox, la niebla y el sol (luz en tiempo real, apagada de noche). Los lightmaps son nocturnos: el sol suma encima.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class BMDayNight : UdonSharpBehaviour
{
    public BMDayNight master;            // null = este es el maestro
    public Material[] skies;
    public string[] names;
    public Color[] fogColors;
    public Color[] sunColors;
    public float[] sunIntensity;         // 0 = sol apagado (noche)
    public Vector3[] sunEuler;
    public Light sun, moon;
    public TextMeshPro[] labels;

    [UdonSynced] public int mode;
    int shown = -1;

    void Start() { if (master == null) Apply(); }

    public override void Interact()
    {
        if (master != null) master._Next(); else _Next();
    }

    public void _Next()
    {
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        mode = (mode + 1) % skies.Length;
        RequestSerialization();
        Apply();
    }

    public override void OnDeserialization() { Apply(); }

    void Apply()
    {
        if (skies == null || skies.Length == 0) return;
        int m = Mathf.Clamp(mode, 0, skies.Length - 1);
        if (m == shown) return;
        shown = m;
        RenderSettings.skybox = skies[m];
        RenderSettings.fogColor = fogColors[m];
        bool day = sunIntensity[m] > 0.01f;
        if (sun != null)
        {
            sun.enabled = day;
            if (day) { sun.color = sunColors[m]; sun.intensity = sunIntensity[m]; sun.transform.rotation = Quaternion.Euler(sunEuler[m]); }
        }
        if (moon != null) moon.enabled = !day;
        if (labels != null)
            for (int i = 0; i < labels.Length; i++)
                if (labels[i] != null) labels[i].text = "<color=#FF4FB8>MOTHER AI · CIELO</color>\n<size=140%>" + names[m] + "</size>\n<size=70%><color=#3FF3FF>tocá para cambiar</color></size>";
    }
}
