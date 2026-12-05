// BIMBOLAND 2049 — botón del selector de livery (ver BMLivery).
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMLiveryButton : UdonSharpBehaviour
{
    public BMLivery selector;
    public int action;
    public override void Interact() { if (selector != null) selector._Press(action); }
}
