// BIMBOLAND 2049 — panel de teletransporte (Interact). Lo usan "IR A LOS BOXES" en el hall y "VOLVER A CASA" en los boxes.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMTeleport : UdonSharpBehaviour
{
    public Transform target;

    public override void Interact()
    {
        if (target == null) return;
        Networking.LocalPlayer.TeleportTo(target.position, target.rotation);
    }
}
