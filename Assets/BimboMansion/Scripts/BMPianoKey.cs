// BIMBOLAND 2049 — tecla del tecladito de la pieza hacker: suena para todas.
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMPianoKey : UdonSharpBehaviour
{
    public AudioSource src;
    public AudioClip clip;
    public override void Interact() { SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(Play)); }
    public void Play() { if (src != null && clip != null) src.PlayOneShot(clip, 0.8f); }
}
