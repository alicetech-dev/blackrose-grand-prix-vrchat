// BIMBOLAND 2049 — puerta corrediza de vidrio: se abre sola cuando la jugadora local se acerca (local, sin red).
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMDoor : UdonSharpBehaviour
{
    public Transform leafA, leafB;
    public float slide = 1f, reach = 3.2f;
    Vector3 a0, b0; float open; VRCPlayerApi local;

    void Start() { a0 = leafA.localPosition; b0 = leafB.localPosition; local = Networking.LocalPlayer; }

    void Update()
    {
        if (local == null) return;
        float target = (local.GetPosition() - transform.position).sqrMagnitude < reach * reach ? 1f : 0f;
        if (open == target) return;
        open = Mathf.MoveTowards(open, target, Time.deltaTime * 2.2f);
        float k = open * open * (3f - 2f * open) * slide;
        leafA.localPosition = a0 + Vector3.left * k;
        leafB.localPosition = b0 + Vector3.right * k;
    }
}
