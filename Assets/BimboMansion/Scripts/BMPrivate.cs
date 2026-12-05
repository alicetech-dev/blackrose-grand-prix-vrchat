// BIMBOLAND 2049 — acceso privado: solo las jugadoras de la lista pasan (para las demás queda una barrera y un cartel).
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMPrivate : UdonSharpBehaviour
{
    public string[] allowed;
    public GameObject[] barriers;        // se apagan para las permitidas
    public GameObject[] ownerOnly;       // se encienden solo para las permitidas
    public TextMeshPro sign;

    void Start()
    {
        VRCPlayerApi lp = Networking.LocalPlayer; bool ok = false;
        if (lp != null) for (int i = 0; i < allowed.Length; i++) if (lp.displayName == allowed[i]) ok = true;
        for (int i = 0; i < barriers.Length; i++) if (barriers[i] != null) barriers[i].SetActive(!ok);
        for (int i = 0; i < ownerOnly.Length; i++) if (ownerOnly[i] != null) ownerOnly[i].SetActive(ok);
        if (sign != null) sign.text = ok ? "<color=#7CFF8A>ACCESO CONCEDIDO</color>\n<size=70%>bienvenida, BLACKROSE ♠</size>" : "<color=#FF5F5F>ACCESO DENEGADO</color>\n<size=70%>zona SAFE · solo BLACKROSE</size>";
    }
}
