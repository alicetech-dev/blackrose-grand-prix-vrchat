// BIMBOLAND 2049 — botella del podio: agarrala y apretá Usar rápido; cuanto más rápido, más chorro, hasta que se vacía.
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
public class BMBottle : UdonSharpBehaviour
{
    public ParticleSystem spray;
    public Transform liquid;             // se achica a medida que se vacía
    float amount = 1f, pressure;

    public override void OnPickupUseDown() { SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(Pump)); }
    public void Pump() { if (amount > 0f) pressure = Mathf.Min(1.4f, pressure + 0.3f); }
    public void _Refill() { amount = 1f; pressure = 0f; }

    void Update()
    {
        if (pressure <= 0f && !spray.isEmitting) return;
        float dt = Time.deltaTime;
        pressure = Mathf.Max(0f, pressure - dt * 0.9f);
        if (amount <= 0f) pressure = 0f;
        amount = Mathf.Max(0f, amount - pressure * dt * 0.09f);
        var em = spray.emission; em.rateOverTime = pressure * 140f;
        if (pressure > 0.02f && !spray.isEmitting) spray.Play(); else if (pressure <= 0.02f && spray.isEmitting) spray.Stop();
        if (liquid != null) liquid.localScale = new Vector3(1f, Mathf.Max(0.02f, amount), 1f);
    }
}
