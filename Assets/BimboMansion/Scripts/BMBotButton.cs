// BIMBOLAND 2049 — botón que cambia la cantidad de rivales IA (0, 1, 3, 5, 7) para poder correr sola.
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMBotButton : UdonSharpBehaviour
{
    public BMRace race;
    public override void Interact() { if (race != null) race._CycleBots(); }
}
