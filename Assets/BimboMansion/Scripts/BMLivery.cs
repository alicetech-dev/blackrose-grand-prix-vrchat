// BIMBOLAND 2049 — selector de livery y número de un auto (pedido 2026-11-10: "colores de las banderas de la diversidad
// seleccionables, colores, banderas de países, y que el auto tenga el número y el NICK grande").
// Un selector por garaje. Se sincroniza aparte del auto: tocar los botones no le quita el auto a quien lo maneja.
// Acciones de los botones: 0 = livery anterior, 1 = siguiente, 2 = próxima categoría, 3 = número −, 4 = número +.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class BMLivery : UdonSharpBehaviour
{
    public string[] names;          // nombre de cada livery (mismo orden que el atlas)
    public string[] categories;     // categoría de cada livery
    public TextMeshPro label;

    [UdonSynced] public int livery;
    [UdonSynced] public int number = 1;

    void Start() { UpdateLabel(); }

    public void _Press(int action)
    {
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        int n = names.Length;
        if (action == 0) livery = (livery - 1 + n) % n;
        else if (action == 1) livery = (livery + 1) % n;
        else if (action == 2)
        {
            string cur = categories[livery]; int i = livery;
            for (int k = 0; k < n; k++) { i = (i + 1) % n; if (categories[i] != cur) break; }
            livery = i;
        }
        else if (action == 3) number = number <= 0 ? 99 : number - 1;
        else if (action == 4) number = number >= 99 ? 0 : number + 1;
        RequestSerialization();
        UpdateLabel();
    }

    public override void OnDeserialization() { UpdateLabel(); }

    void UpdateLabel()
    {
        if (label == null || names == null || names.Length == 0) return;
        int i = Mathf.Clamp(livery, 0, names.Length - 1);
        label.text = "<size=70%><color=#3FF3FF>" + categories[i] + "</color></size>\n<color=#FF4FB8>" + names[i] + "</color>\n<size=80%>N° " + number.ToString() + "</size>";
    }
}
