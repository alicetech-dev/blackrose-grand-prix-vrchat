// BIMBOLAND 2049 — vaivén suave de objetos flotantes (globos sobre el mar). Local, sin red.
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class BMBob : UdonSharpBehaviour
{
    public Transform[] items;
    public float amplitude = 1.2f, speed = 0.35f, sway = 4f;
    Vector3[] basePos; Quaternion[] baseRot;

    void Start()
    {
        int n = items.Length; basePos = new Vector3[n]; baseRot = new Quaternion[n];
        for (int i = 0; i < n; i++) { basePos[i] = items[i].position; baseRot[i] = items[i].rotation; }
    }

    void Update()
    {
        float t = Time.time * speed;
        for (int i = 0; i < items.Length; i++)
        {
            float ph = i * 1.7f;
            items[i].SetPositionAndRotation(basePos[i] + Vector3.up * Mathf.Sin(t + ph) * amplitude + Vector3.right * Mathf.Sin(t * 0.6f + ph) * amplitude * 0.5f,
                baseRot[i] * Quaternion.Euler(Mathf.Sin(t * 0.8f + ph) * sway, 0f, Mathf.Cos(t * 0.7f + ph) * sway));
        }
    }
}
