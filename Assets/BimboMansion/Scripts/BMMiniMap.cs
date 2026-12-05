// BIMBOLAND 2049 — mapa del circuito con la posición de todas las pilotas (UdonSharp).
// Dos usos con el mismo script:
//  · hud = true  : holograma flotando sobre el tablero del auto de la jugadora local (solo se ve mientras maneja).
//  · hud = false : mapa grande fijo en los boxes (lo ve cualquiera).
// El trazado (cinta) y los puntitos los arma el editor (Bimbo Mansion > Rebuild Race Extras). Norte arriba: el eje X del mapa
// es el X del mundo y el eje Y del mapa es el Z del mundo. Cada auto es un punto de su color; el de la jugadora lleva un anillo
// blanco que pulsa; durante la carrera cada punto muestra su posición (1, 2, 3...).
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMMiniMap : UdonSharpBehaviour
{
    public BMRace race;
    public bool hud = true;
    public Transform root;              // objeto visual entero (se activa/desactiva)
    public Transform[] dots;            // uno por auto (mismo orden que race.cars)
    public TextMeshPro[] labels;        // posición sobre cada punto
    public Transform meRing;            // anillo de la jugadora local
    public float cx, cz, scale;         // mundo -> mapa: local = ((x - cx) * scale, (z - cz) * scale)
    public Vector3 hudLocal = new Vector3(0f, 1.12f, 1.0f);   // dónde flota, en el espacio del auto
    public float hudTilt = -22f;        // inclinación hacia la piloto

    float timer;
    BMCar mine;

    void Start() { if (root != null) root.gameObject.SetActive(!hud); }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = hud ? 0.07f : 0.2f;
        if (race == null || race.cars == null) return;
        int n = race.cars.Length;

        mine = null;
        for (int k = 0; k < n; k++)
        {
            BMCar c = race.cars[k];
            if (c != null && c.isLocalDrive) { mine = c; break; }
        }
        if (hud && root != null)
        {
            bool show = mine != null && mine.thirdPerson;   // en primera persona el HUD va en el volante
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;
        }

        bool racing = race.state == 1;
        bool meShown = false;
        for (int k = 0; k < n && k < dots.Length; k++)
        {
            BMCar c = race.cars[k];
            bool on = c != null && c.occupied;
            if (dots[k] == null) continue;
            if (dots[k].gameObject.activeSelf != on) dots[k].gameObject.SetActive(on);
            if (!on) continue;
            Vector3 p = c.transform.position;
            dots[k].localPosition = new Vector3((p.x - cx) * scale, (p.z - cz) * scale, -0.004f);
            if (labels != null && k < labels.Length && labels[k] != null)
            {
                int r = race.rankOf != null && k < race.rankOf.Length ? race.rankOf[k] : 0;
                labels[k].text = racing && r > 0 ? r.ToString() : "";
            }
            if (c == mine && meRing != null)
            {
                meShown = true;
                meRing.localPosition = new Vector3((p.x - cx) * scale, (p.z - cz) * scale, -0.002f);
                float pulse = 1f + 0.25f * Mathf.Sin(Time.time * 6f);
                meRing.localScale = new Vector3(pulse, pulse, 1f);
            }
        }
        if (meRing != null && meRing.gameObject.activeSelf != meShown) meRing.gameObject.SetActive(meShown);
    }

    public override void PostLateUpdate()
    {
        if (!hud || root == null || mine == null) return;
        Vector3 f = mine.transform.forward; f.y = 0f;
        if (f.sqrMagnitude < 0.01f) return;
        Quaternion yaw = Quaternion.LookRotation(f.normalized, Vector3.up);
        // el holograma sigue la posición del auto pero no el cabeceo ni el rolido (igual que el cockpit)
        root.position = mine.transform.position + yaw * hudLocal;
        root.rotation = yaw * Quaternion.Euler(hudTilt, 0f, 0f);
    }
}
