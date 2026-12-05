// BIMBOLAND 2049 — (pedido 2026-11-10) batalla espacial épica en el cielo (la armada hacker Blackrose contra la flota
// blanca de Mother), fragmentos en llamas que caen al circuito, y pixel art girly/hacker flotando por el mundo.
// Raíces idempotentes: SkyBattle_v1, Meteor_v1, PixelArt_v1.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UdonSharp;
using UdonSharpEditor;

public static class BuildSkyBattle
{
    const string MatDir = "Assets/BimboMansion/Materials/Theme2049";
    const string TexDir = "Assets/BimboMansion/Textures/Pixel";

    [MenuItem("Bimbo Mansion/Rebuild Sky Battle + Meteors + Pixel Art")]
    public static void Menu() { Debug.Log(Build()); }

    static Material Mat(string name, string shader, System.Action<Material> set)
    {
        string p = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, p); }
        m.shader = Shader.Find(shader); set(m); EditorUtility.SetDirty(m); return m;
    }

    static GameObject Box(Transform parent, string name, Vector3 lp, Vector3 scale, Material m, Vector3? euler = null, PrimitiveType t = PrimitiveType.Cube)
    {
        var g = GameObject.CreatePrimitive(t); g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = lp; g.transform.localScale = scale; if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        return g;
    }

    static ParticleSystem PS(Transform parent, string name, Material m)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false);
        var ps = g.AddComponent<ParticleSystem>();
        var pr = g.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = m; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.loop = true;
        return ps;
    }

    public static string Build()
    {
        var log = new System.Text.StringBuilder("[SkyBattle] ");
        BuildFacades.EnsureProgram("BMMeteor"); BuildFacades.EnsureProgram("BMBob");
        foreach (var n in new[] { "SkyBattle_v1", "Meteor_v1", "PixelArt_v1" }) { var o = GameObject.Find(n); if (o != null) Object.DestroyImmediate(o); }
        var dot = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
        var add = Mat("Sky_Add", "BimboMansion/SkyAdd", m => { m.mainTexture = dot; m.SetColor("_Tint", Color.white); });
        var hullDark = Mat("Ship_HullDark", "BimboMansion/SkyShip", m => { m.SetColor("_Color", new Color(0.10f, 0.07f, 0.14f)); m.SetColor("_Emission", Color.black); m.enableInstancing = true; });
        var hullWhite = Mat("Ship_HullWhite", "BimboMansion/SkyShip", m => { m.SetColor("_Color", new Color(0.62f, 0.64f, 0.72f)); m.SetColor("_Emission", Color.black); m.enableInstancing = true; });
        var glowPink = Mat("Ship_GlowPink", "BimboMansion/SkyShip", m => { m.SetColor("_Color", Color.black); m.SetColor("_Emission", new Color(3.2f, 0.4f, 1.8f)); m.enableInstancing = true; });
        var glowCyan = Mat("Ship_GlowCyan", "BimboMansion/SkyShip", m => { m.SetColor("_Color", Color.black); m.SetColor("_Emission", new Color(0.4f, 2.4f, 3.2f)); m.enableInstancing = true; });

        // ------------------------------------------------ flotas
        var root = new GameObject("SkyBattle_v1");
        Vector3 cA = new Vector3(-250f, 470f, 150f), cB = new Vector3(250f, 520f, 40f);
        var ships = new List<Transform>();
        var rnd = new System.Random(2049);
        float R(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }
        for (int f = 0; f < 2; f++)
        {
            var fleet = new GameObject(f == 0 ? "Armada_Blackrose" : "Flota_Mother"); fleet.transform.SetParent(root.transform, false);
            Vector3 c = f == 0 ? cA : cB, other = f == 0 ? cB : cA; var hull = f == 0 ? hullDark : hullWhite; var glow = f == 0 ? glowPink : glowCyan;
            for (int i = 0; i < 8; i++)
            {
                float sc = i == 0 ? 1.5f : R(0.45f, 1.05f);
                var s = new GameObject("Nave_" + i); s.transform.SetParent(fleet.transform, false);
                s.transform.position = c + (i == 0 ? Vector3.zero : new Vector3(R(-150, 150), R(-70, 70), R(-190, 190)));
                Vector3 look = (other - s.transform.position); look.y *= 0.3f;
                s.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up) * Quaternion.Euler(R(-6, 6), R(-14, 14), R(-8, 8));
                s.transform.localScale = Vector3.one * sc;
                if (f == 0)
                {   // armada hacker: cuña negra con espina y luces rosas
                    Box(s.transform, "Casco", Vector3.zero, new Vector3(34f, 9f, 150f), hull);
                    Box(s.transform, "Proa", new Vector3(0, -1f, 85f), new Vector3(20f, 6f, 50f), hull, new Vector3(0, 45, 0));
                    Box(s.transform, "Ala_I", new Vector3(-26f, -2f, -30f), new Vector3(30f, 3f, 70f), hull, new Vector3(0, -18, 8));
                    Box(s.transform, "Ala_D", new Vector3(26f, -2f, -30f), new Vector3(30f, 3f, 70f), hull, new Vector3(0, 18, -8));
                    Box(s.transform, "Puente", new Vector3(0, 10f, -40f), new Vector3(14f, 12f, 26f), hull);
                    Box(s.transform, "Espina", new Vector3(0, 4.8f, 10f), new Vector3(2.2f, 0.8f, 130f), glow);
                }
                else
                {   // flota de Mother: placas blancas, anillo y luces cian
                    Box(s.transform, "Casco", Vector3.zero, new Vector3(26f, 22f, 140f), hull);
                    Box(s.transform, "Anillo", new Vector3(0, 0, -10f), new Vector3(86f, 5f, 86f), hull, new Vector3(90, 0, 0), PrimitiveType.Cylinder);
                    Box(s.transform, "Ojo", new Vector3(0, 0, 71f), new Vector3(15f, 15f, 3f), glow, null, PrimitiveType.Sphere);
                    Box(s.transform, "Torre", new Vector3(0, 18f, -35f), new Vector3(10f, 16f, 20f), hull);
                    Box(s.transform, "Franja", new Vector3(13.2f, 0, 0), new Vector3(0.6f, 2.2f, 120f), glow);
                    Box(s.transform, "Franja2", new Vector3(-13.2f, 0, 0), new Vector3(0.6f, 2.2f, 120f), glow);
                }
                Box(s.transform, "Motor_I", new Vector3(-9f, 0, -77f), new Vector3(9f, 7f, 5f), glow);
                Box(s.transform, "Motor_D", new Vector3(9f, 0, -77f), new Vector3(9f, 7f, 5f), glow);
                ships.Add(s.transform);
            }
            // láseres de esta flota hacia la otra
            var las = PS(fleet.transform, "Laseres", add); las.transform.position = c; las.transform.rotation = Quaternion.LookRotation(other - c);
            float dist = (other - c).magnitude;
            var lm = las.main; lm.startSpeed = 300f; lm.startLifetime = dist / 300f * 1.05f; lm.startSize = new ParticleSystem.MinMaxCurve(3f, 5f); lm.maxParticles = 60; lm.prewarm = true;
            lm.startColor = f == 0 ? new Color(3.5f, 0.4f, 1.8f) : new Color(0.4f, 2.6f, 3.5f);
            var le = las.emission; le.rateOverTime = 9f;
            var lsh = las.shape; lsh.shapeType = ParticleSystemShapeType.Box; lsh.scale = new Vector3(300f, 130f, 20f);
            var lr = las.GetComponent<ParticleSystemRenderer>(); lr.renderMode = ParticleSystemRenderMode.Stretch; lr.lengthScale = 9f; lr.velocityScale = 0f;
            // explosiones sobre esta flota
            var ex = PS(fleet.transform, "Explosiones", add); ex.transform.position = c;
            var em = ex.main; em.startSpeed = 0f; em.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 1.1f); em.startSize = new ParticleSystem.MinMaxCurve(25f, 80f); em.maxParticles = 30; em.prewarm = true;
            em.startColor = new ParticleSystem.MinMaxGradient(new Color(3f, 1.6f, 0.5f), new Color(3f, 0.6f, 1.6f));
            var ee = ex.emission; ee.rateOverTime = 2.2f;
            var esh = ex.shape; esh.shapeType = ParticleSystemShapeType.Box; esh.scale = new Vector3(300f, 130f, 380f);
            var ec = ex.colorOverLifetime; ec.enabled = true; var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.2f), 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }); ec.color = gr;
            var es = ex.sizeOverLifetime; es.enabled = true; es.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.3f, 1f, 1.2f));
        }
        var bob = UdonSharpUndo.AddComponent<BMBob>(root);
        bob.items = ships.ToArray(); bob.amplitude = 7f; bob.speed = 0.07f; bob.sway = 1.6f; UdonSharpEditorUtility.CopyProxyToUdon(bob);
        log.Append($"{ships.Count} naves, láseres y explosiones · ");

        // ------------------------------------------------ fragmentos que caen al circuito
        var met = new GameObject("Meteor_v1");
        var rockM = Mat("Meteor_Roca", "BimboMansion/SkyShip", m => { m.SetColor("_Color", new Color(0.08f, 0.06f, 0.08f)); m.SetColor("_Emission", new Color(2.6f, 0.7f, 0.15f)); });
        var markM = Mat("Meteor_Mira", "BimboMansion/SkyShip", m => { m.SetColor("_Color", Color.black); m.SetColor("_Emission", new Color(3.5f, 0.25f, 0.5f)); });
        var rock = new GameObject("Fragmento"); rock.transform.SetParent(met.transform, false);
        Box(rock.transform, "Chapa_A", Vector3.zero, new Vector3(2.4f, 0.5f, 1.7f), rockM, new Vector3(20, 30, 10));
        Box(rock.transform, "Chapa_B", new Vector3(0.3f, 0.2f, 0), new Vector3(0.6f, 2.0f, 1.2f), rockM, new Vector3(-15, 10, 35));
        var trail = PS(rock.transform, "Fuego", add);
        var tm = trail.main; tm.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 3f); tm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.3f); tm.startSize = new ParticleSystem.MinMaxCurve(1.5f, 3.5f); tm.maxParticles = 160;
        tm.startColor = new ParticleSystem.MinMaxGradient(new Color(3f, 1.3f, 0.3f), new Color(3f, 0.4f, 1.2f)); tm.playOnAwake = false;
        var te = trail.emission; te.rateOverTime = 110f;
        var tsh = trail.shape; tsh.shapeType = ParticleSystemShapeType.Sphere; tsh.radius = 0.8f;
        var tsz = trail.sizeOverLifetime; tsz.enabled = true; tsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        var boom = PS(met.transform, "Explosion", add);
        var bm = boom.main; bm.startSpeed = new ParticleSystem.MinMaxCurve(4f, 22f); bm.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 1.2f); bm.startSize = new ParticleSystem.MinMaxCurve(0.8f, 3.5f); bm.maxParticles = 150; bm.loop = false; bm.playOnAwake = false; bm.gravityModifier = 0.6f;
        bm.startColor = new ParticleSystem.MinMaxGradient(new Color(3f, 1.5f, 0.3f), new Color(3f, 0.4f, 1.4f));
        var be = boom.emission; be.enabled = false;
        var bsh = boom.shape; bsh.shapeType = ParticleSystemShapeType.Hemisphere; bsh.radius = 0.6f; boom.transform.rotation = Quaternion.Euler(-90, 0, 0);
        var bsz = boom.sizeOverLifetime; bsz.enabled = true; bsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        var mark = new GameObject("Mira"); mark.transform.SetParent(met.transform, false);
        float rad = 7f;
        for (int q = 0; q < 4; q++)
        {   // corchetes de mira en las 4 esquinas + cruz
            float sx = q % 2 == 0 ? 1 : -1, sz = q < 2 ? 1 : -1;
            Box(mark.transform, "L" + q + "a", new Vector3(sx * rad, 0, sz * (rad - 1.2f)), new Vector3(0.18f, 0.05f, 2.4f), markM);
            Box(mark.transform, "L" + q + "b", new Vector3(sx * (rad - 1.2f), 0, sz * rad), new Vector3(2.4f, 0.05f, 0.18f), markM);
        }
        Box(mark.transform, "Cruz_X", Vector3.zero, new Vector3(3f, 0.05f, 0.14f), markM); Box(mark.transform, "Cruz_Z", Vector3.zero, new Vector3(0.14f, 0.05f, 3f), markM);
        var race = Object.FindObjectOfType<BMRace>(); var track = Object.FindObjectOfType<BMTrack>();
        var sfxG = new GameObject("Sonido"); sfxG.transform.SetParent(met.transform, false);
        var sfx = sfxG.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.spatialBlend = 1f; sfx.minDistance = 12f; sfx.maxDistance = 220f; sfx.rolloffMode = AudioRolloffMode.Linear; sfx.volume = 0.9f; sfx.pitch = 0.55f;
        if (race != null && race.cars != null && race.cars.Length > 0 && race.cars[0] != null) sfx.clip = race.cars[0].hitClip;
        sfxG.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
        var mt = UdonSharpUndo.AddComponent<BMMeteor>(met);
        mt.track = track; mt.race = race; mt.rock = rock.transform; mt.marker = mark.transform; mt.trail = trail; mt.boom = boom; mt.sfx = sfx; mt.radius = rad;
        UdonSharpEditorUtility.CopyProxyToUdon(mt);
        log.Append($"fragmentos cada {mt.period:F0} s (pista={(track != null)}, carrera={(race != null)}, clip={(sfx.clip != null)}) · ");

        // ------------------------------------------------ pixel art flotando
        if (!AssetDatabase.IsValidFolder("Assets/BimboMansion/Textures")) AssetDatabase.CreateFolder("Assets/BimboMansion", "Textures");
        if (!AssetDatabase.IsValidFolder(TexDir)) AssetDatabase.CreateFolder("Assets/BimboMansion/Textures", "Pixel");
        var pal = new Dictionary<char, Color> {
            {'R', new Color(1f, 0.15f, 0.45f)}, {'P', new Color(1f, 0.45f, 0.82f)}, {'C', new Color(0.3f, 0.95f, 1f)}, {'Y', new Color(1f, 0.9f, 0.3f)},
            {'G', new Color(0.3f, 1f, 0.5f)}, {'V', new Color(0.7f, 0.3f, 1f)}, {'W', Color.white}, {'K', new Color(0.3f, 0.06f, 0.42f)} };
        var sprites = new Dictionary<string, string[]> {
            {"Corazon", new[]{ ".RR...RR.", "RWRR.RRRR", "RRRRRRRRR", "RRRRRRRRR", ".RRRRRRR.", "..RRRRR..", "...RRR...", "....R...." }},
            {"Copita", new[]{ "C.....R.C", "CC...R.CC", ".CPPPPPC.", "..CPPPC..", "...CPC...", "....C....", "....C....", "....C....", "..CCCCC.." }},
            {"Flor", new[]{ "...PPP...", "..PPPPP..", "PPPYYYPPP", "PPPYYYPPP", "PPPYYYPPP", "..PPPPP..", "...PPP...", "....G....", "...GG...." }},
            {"Pica", new[]{ "....V....", "...VVV...", "..VVVVV..", ".VVVVVVV.", "VVVVVVVVV", "VVVVVVVVV", ".VV.V.VV.", "....V....", "...VVV..." }},
            {"Terminal", new[]{ "CCCCCCCCC", "C.......C", "C.G.....C", "C..G....C", "C.G..GG.C", "C.......C", "CCCCCCCCC" }},
            {"Estrella", new[]{ "...Y...", "...Y...", "..YWY..", "YYWWWYY", "..YWY..", "...Y...", "...Y..." }},
            {"Rosa", new[]{ "..KKKKK..", ".KPPKPPK.", ".KPKKKPK.", ".KPPKPPK.", "..KKKKK..", "....G....", "..G.G....", "...GG....", "....G...." }},
            {"Labios", new[]{ "..RR.RR..", ".RRRRRRR.", "RRRRRRRRR", "RWWRRRRRR", ".RRRRRRR.", "..RRRRR.." }},
        };
        var mats = new List<Material>(); var names = new List<string>(); var aspect = new List<float>();
        foreach (var kv in sprites)
        {
            int h = kv.Value.Length, w = kv.Value[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { char ch = kv.Value[h - 1 - y][x]; tex.SetPixel(x, y, pal.ContainsKey(ch) ? pal[ch] : new Color(0, 0, 0, 0)); }
            tex.Apply(); string tp = TexDir + "/Px_" + kv.Key + ".png";
            System.IO.File.WriteAllBytes(tp, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(tp, ImportAssetOptions.ForceUpdate);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tp);
            ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false; ti.alphaIsTransparency = true; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None; ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
            var t2 = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
            var m = Mat("Px_" + kv.Key, "Standard", mm =>
            {
                mm.SetFloat("_Mode", 1f); mm.EnableKeyword("_ALPHATEST_ON"); mm.renderQueue = 2450; mm.SetFloat("_Cutoff", 0.5f);
                mm.mainTexture = t2; mm.color = Color.white; mm.SetFloat("_Glossiness", 0f);
                mm.EnableKeyword("_EMISSION"); mm.SetTexture("_EmissionMap", t2); mm.SetColor("_EmissionColor", new Color(1.5f, 1.5f, 1.5f)); mm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            });
            mats.Add(m); names.Add(kv.Key); aspect.Add((float)w / h);
        }
        var px = new GameObject("PixelArt_v1"); var items = new List<Transform>();
        void Sprite(int k, Vector3 pos, float size, float yaw)
        {
            k = ((k % mats.Count) + mats.Count) % mats.Count;
            var g = new GameObject("Px_" + names[k]); g.transform.SetParent(px.transform, false); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, yaw, 0);
            Box(g.transform, "A", Vector3.zero, new Vector3(size * aspect[k], size, 1f), mats[k], null, PrimitiveType.Quad);
            Box(g.transform, "B", Vector3.zero, new Vector3(size * aspect[k], size, 1f), mats[k], new Vector3(0, 180, 0), PrimitiveType.Quad);
            items.Add(g.transform);
        }
        int sk = 0;
        for (int i = 0; i < 14; i++)
        {   // anillo sobre la plaza de entrada / piscina
            float a = i / 14f * Mathf.PI * 2f; float rr = 17f + (i % 3) * 5f;
            Sprite(sk++, new Vector3(Mathf.Cos(a) * rr * 1.5f, 4.5f + (i % 4) * 1.6f, 8f + Mathf.Sin(a) * rr * 0.8f), 1.3f + (i % 3) * 0.5f, a * Mathf.Rad2Deg + 90f);
        }
        var carsRoot = GameObject.Find("Cars_v1");
        if (carsRoot != null) foreach (Transform car in carsRoot.transform) { Sprite(sk++, car.position + car.right * 6.5f + Vector3.up * (5.5f + (sk % 2)), 1.6f, 90f); }
        if (track != null && track.pts != null)
            for (int i = 0; i < track.pts.Length; i += 23) { Vector3 side = Vector3.Cross(Vector3.up, track.dirs[i]); Sprite(sk++, track.pts[i] + side * (track.widths[i] * 0.5f + 5f) * (sk % 2 == 0 ? 1 : -1) + Vector3.up * (7f + (sk % 3)), 2.4f, Mathf.Atan2(track.dirs[i].x, track.dirs[i].z) * Mathf.Rad2Deg); }
        var pb = UdonSharpUndo.AddComponent<BMBob>(px);
        pb.items = items.ToArray(); pb.amplitude = 0.45f; pb.speed = 0.6f; pb.sway = 7f; UdonSharpEditorUtility.CopyProxyToUdon(pb);
        log.Append($"{items.Count} sprites pixel art ({mats.Count} dibujos)");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        return log.ToString();
    }
}
