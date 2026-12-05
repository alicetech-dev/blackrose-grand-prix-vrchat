// BIMBOLAND 2049 — panel de butaca del ascensor orbital: se toca sentada (sin levantarse) y lanza la cápsula.
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMElevatorPanel : UdonSharpBehaviour
{
    public BMElevator elevator;

    public override void Interact()
    {
        if (elevator != null) elevator.Launch();
    }
}
