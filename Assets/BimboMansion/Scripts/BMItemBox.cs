// BIMBOLAND 2049 — caja "?" holográfica en el piso de la pista (pedido 2026-11-10). Al pasar un auto por encima le da
// una carga del COHETE BLACKROSE (ver BMCar: metano + succión al piso + propulsores de giro). Diseño propio: cubo de
// cristal rosa con aristas de neón cian y un "?" en cada cara que gira y flota.
// Sin red: cada clienta ve la caja desaparecer cuando un auto (sincronizado) la atraviesa; solo la dueña del auto
// recibe la carga, así que no hay cargas duplicadas.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMItemBox : UdonSharpBehaviour
{
    public Transform visual;
    public float respawn = 5f;
    public AudioSource sfx;
    public float phase;
    float hiddenUntil = -1f; Vector3 basePos;

    void Start() { basePos = visual.localPosition; }

    void Update()
    {
        if (hiddenUntil > 0f)
        {
            if (Time.time < hiddenUntil) return;
            hiddenUntil = -1f; visual.gameObject.SetActive(true); visual.localScale = Vector3.one * 0.05f;
        }
        float t = Time.time + phase;
        visual.localPosition = basePos + Vector3.up * Mathf.Sin(t * 2.2f) * 0.12f;
        visual.localRotation = Quaternion.Euler(18f, t * 80f, 18f);
        if (visual.localScale.x < 0.999f) visual.localScale = Vector3.one * Mathf.MoveTowards(visual.localScale.x, 1f, Time.deltaTime * 2.5f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (hiddenUntil > 0f || other == null) return;
        Rigidbody body = other.attachedRigidbody; if (body == null) return;
        BMCar car = body.GetComponent<BMCar>(); if (car == null) return;
        hiddenUntil = Time.time + respawn; visual.gameObject.SetActive(false);
        if (sfx != null) sfx.Play();
        if (Networking.IsOwner(car.gameObject)) car._GiveRocket();
    }
}
