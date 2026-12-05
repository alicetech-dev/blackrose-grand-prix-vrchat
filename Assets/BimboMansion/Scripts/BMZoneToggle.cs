// BIMBOLAND 2049 — enciende objetos solo mientras la jugadora local está dentro de una caja (espejos de la suite privada:
// cuestan mucho, así que solo se renderizan cuando estás adentro).
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMZoneToggle : UdonSharpBehaviour
{
    public GameObject[] targets;
    public Vector3 center;           // mundo
    public Vector3 halfSize = new Vector3(6f, 3f, 5f);
    float timer; bool on;

    void Start() { for (int i = 0; i < targets.Length; i++) if (targets[i] != null) targets[i].SetActive(false); }

    void Update()
    {
        timer -= Time.deltaTime; if (timer > 0f) return; timer = 0.3f;
        VRCPlayerApi lp = Networking.LocalPlayer; if (lp == null) return;
        Vector3 d = lp.GetPosition() - center;
        bool inside = Mathf.Abs(d.x) < halfSize.x && Mathf.Abs(d.y) < halfSize.y && Mathf.Abs(d.z) < halfSize.z;
        if (inside == on) return;
        on = inside;
        for (int i = 0; i < targets.Length; i++) if (targets[i] != null) targets[i].SetActive(on);
    }
}
