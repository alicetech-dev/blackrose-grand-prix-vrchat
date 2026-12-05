// BIMBOLAND 2049 — botón del marco de un espejo: cambia el modo de todos los espejos (local).
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMMirrorButton : UdonSharpBehaviour
{
    public BMMirrors mirrors;
    public override void Interact() { if (mirrors != null) mirrors._Cycle(); }
}
