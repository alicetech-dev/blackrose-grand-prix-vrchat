// BIMBOLAND 2049 — botón del selector de canciones del escenario (Interact). index ≥ 0 = tema, −1 = parar, −2 = siguiente.
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMConcertButton : UdonSharpBehaviour
{
    public BMConcert concert;
    public int index;

    public override void Interact()
    {
        if (concert == null) return;
        if (index == -1) concert._Stop();
        else if (index == -2) concert._Next();
        else concert._Play(index);
    }
}
