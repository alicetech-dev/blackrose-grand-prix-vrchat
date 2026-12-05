// BIMBOLAND 2049 — estela de vapor para el salto automático del cohete Blackrose (BMCar.vapor). Idempotente: crea o
// rehace "Estela_Vapor" en cada auto. Menú: Bimbo Mansion > Rebuild Estela Vapor (autos). También lo llama BuildCars.
using UnityEditor;
using UnityEngine;
using UdonSharpEditor;

public static class BuildCarVapor
{
    [MenuItem("Bimbo Mansion/Rebuild Estela Vapor (autos)")]
    public static void Menu() { Debug.Log(Build()); }

    public static string Build()
    {
        var add = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Theme2049/Sky_Add.mat");
        int n = 0;
        foreach (var car in Object.FindObjectsOfType<BMCar>(true))
        {
            UdonSharpEditorUtility.CopyUdonToProxy(car);
            var old = car.transform.Find("Estela_Vapor"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var g = new GameObject("Estela_Vapor"); g.transform.SetParent(car.transform, false); g.transform.localPosition = new Vector3(0f, 0.5f, -2.3f);
            var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = add; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var m = ps.main; m.loop = true; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.4f); m.maxParticles = 500; m.gravityModifier = -0.04f;   // el vapor sube apenas
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.95f, 0.35f), new Color(0.75f, 0.95f, 1f, 0.3f));
            var em = ps.emission; em.rateOverTime = 140f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.35f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 2.6f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.7f, 0.9f), 1f) },
                                                new[] { new GradientAlphaKey(0.0f, 0f), new GradientAlphaKey(0.45f, 0.1f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            car.vapor = ps; UdonSharpEditorUtility.CopyProxyToUdon(car); EditorUtility.SetDirty(car); n++;
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return $"[EstelaVapor] {n} autos";
    }
}
