// BIMBOLAND 2049 — rueda de la fortuna: gira por hora del servidor (igual para todas) y mantiene las cabinas derechas.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMWheel : UdonSharpBehaviour
{
    public Transform wheel;
    public Transform[] cabins;
    public float secondsPerTurn = 150f;
    Quaternion baseRot, cabRot;

    void Start() { baseRot = wheel.localRotation; cabRot = transform.rotation; }

    void Update()
    {
        double t = Networking.GetServerTimeInSeconds();
        float a = (float)((t % secondsPerTurn) / secondsPerTurn) * 360f;
        wheel.localRotation = baseRot * Quaternion.Euler(0f, 0f, a);
        for (int i = 0; i < cabins.Length; i++) cabins[i].rotation = cabRot;
    }
}
