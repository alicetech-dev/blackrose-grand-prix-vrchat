// Etapa 2 — orden de construcción de las piezas extra del exterior.
using UnityEngine;

public static partial class BuildExterior
{
    static partial void BuildExtrasImpl(GameObject root, System.Text.StringBuilder log)
    {
        BuildTerrain(root, log);
        BuildCoastDress(root, log);
    }
}
