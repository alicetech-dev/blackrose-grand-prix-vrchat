// BIMBOLAND 2049 — botón remoto de largada (consola de la pieza hacker).
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMRaceButton : UdonSharpBehaviour
{
    public BMRace race;
    public override void Interact() { if (race != null) race._StartRace(); }
}
