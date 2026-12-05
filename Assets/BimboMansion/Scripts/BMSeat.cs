// BIMBOLAND 2049 — asiento genérico: tocar = sentarse en el VRCStation del mismo objeto.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMSeat : UdonSharpBehaviour
{
    public override void Interact() { Networking.LocalPlayer.UseAttachedStation(); }
}
