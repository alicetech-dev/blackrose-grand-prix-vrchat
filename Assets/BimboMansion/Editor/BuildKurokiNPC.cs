// BIMBOLAND 2049 — Kuroki (YaokisubDesign, licencia VN3 v1.1+: subida a plataformas online y uso público en VRChat permitidos)
// como baterista NPC del escenario flotante. Versión LatexCorset (la de los streams), convertida desde
// ~/Kuroki_VRM/Kuroki_LatexCorset.vrm con ~/MansionBimbo/tools/vrm_a_fbx.py (texturas ≤1024).
// OJO: el mundo es PRIVADO (2026-11-17). Si algún día se hace público, cambiar este atuendo.
// Rig humanoide desde el mapa de huesos VRM; pose sentada fija (piernas + IK de dos huesos a la caja y al ride).
// La animación con el MIDI (hitTime/hitNote de BMConcert) viene en la etapa siguiente.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UdonSharpEditor;
using UnityEngine;
using TMPro;

public static class BuildKurokiNPC
{
    const string Dir = "Assets/BimboMansion/NPC/Kuroki";
    const string Fbx = Dir + "/Kuroki_LatexCorset_NPC.fbx";
    const string MatDir = Dir + "/Materials";

    [MenuItem("Bimbo Mansion/Setup Kuroki (rig humanoide)")]
    public static void MenuSetup() { Debug.Log(Setup()); }

    // ------------------------------------------------------------------ rig humanoide desde el mapa VRM
    public static string Setup()
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        if (imp == null) return "FALTA " + Fbx;
        if (imp.animationType == ModelImporterAnimationType.Human)
        {
            var av = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
            if (av != null && av.isValid && av.isHuman) return "rig humanoide OK";
        }
        imp.globalScale = 1f; imp.importBlendShapes = true; imp.importAnimation = false; imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        imp.animationType = ModelImporterAnimationType.Generic; imp.SaveAndReimport();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        var skel = new List<SkeletonBone>();
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
            skel.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale });
        var names = new HashSet<string>(skel.Select(s => s.name));
        var human = new List<HumanBone>(); var miss = new List<string>();
        foreach (var line in File.ReadAllLines(Dir + "/humanoid_map.txt"))
        {
            var p = line.Split('\t'); if (p.Length < 2) continue;
            string key = char.ToUpper(p[0][0]) + p[0].Substring(1);
            if (!Enum.TryParse<HumanBodyBones>(key, out var hb)) { miss.Add(p[0]); continue; }
            if (!names.Contains(p[1])) { miss.Add(p[1]); continue; }
            var b = new HumanBone { humanName = HumanTrait.BoneName[(int)hb], boneName = p[1] }; b.limit.useDefaultValues = true; human.Add(b);
        }
        var hd = imp.humanDescription; hd.human = human.ToArray(); hd.skeleton = skel.ToArray();
        hd.upperArmTwist = 0.5f; hd.lowerArmTwist = 0.5f; hd.upperLegTwist = 0.5f; hd.lowerLegTwist = 0.5f; hd.armStretch = 0.05f; hd.legStretch = 0.05f; hd.feetSpacing = 0; hd.hasTranslationDoF = false;
        imp.humanDescription = hd; imp.animationType = ModelImporterAnimationType.Human; imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.SaveAndReimport();
        var avatar = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
        return $"rig: {human.Count} huesos humanoides (faltan: {string.Join(",", miss)}) · avatar válido={avatar != null && avatar.isValid} humano={avatar != null && avatar.isHuman}";
    }

    // ------------------------------------------------------------------ materiales toon
    static Material Toon(string name, string tex, Color col, float cutoff, float emit = 0.35f, float spec = 0f, string rim = "#FF4DCC")
    {
        BuildExterior.EnsureDir(MatDir);
        var m = BuildExterior.LoadOrCreate(MatDir + "/" + name + ".mat", "BimboMansion/ToonNPC");
        m.mainTexture = string.IsNullOrEmpty(tex) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/Textures/" + tex);
        ColorUtility.TryParseHtmlString(rim, out var rc);
        m.color = col; m.SetFloat("_Cutoff", cutoff); m.SetFloat("_Emit", emit); m.SetFloat("_Spec", spec); m.SetFloat("_Gloss", 90f); m.SetColor("_RimColor", rc);
        EditorUtility.SetDirty(m); return m;
    }
    // material del FBX (nombre de Blender, con sufijos .001…) → material toon, por familia
    static Material ForName(string n)
    {
        Color C(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        if (n.StartsWith("Latex Base")) return Toon("K_Latex", null, C("#0B0A10"), 0, 0.08f, 1.2f);
        if (n.StartsWith("Metal")) return Toon("K_Metal", null, C("#C9C9D6"), 0, 0.25f, 1.5f, "#9FF3FF");
        if (n.StartsWith("Latex clothing")) return Toon("K_Latex_Tela", "Latex_clothing_Metallic.png", C("#2A2630"), 0, 0.08f, 1.1f);
        if (n.StartsWith("Boots.Alpha")) return Toon("K_Botas_Alfa", "Boots_BaseColor.png", Color.white, 0.5f, 0.15f, 0.8f);
        if (n.StartsWith("Boots")) return Toon("K_Botas", "Boots_BaseColor.png", Color.white, 0, 0.15f, 0.8f);
        if (n.StartsWith("Crystal")) return Toon("K_Cristal", null, C("#FF7AD9"), 0, 0.9f, 1.5f);
        if (n.StartsWith("FACE eye lens")) return Toon("K_Lente", "FACE_basecolor.png", Color.white, 0.5f);
        if (n.StartsWith("FACE_expression")) return Toon("K_Expresion", "face_expression.png", Color.white, 0.5f);
        if (n.StartsWith("FACE")) return Toon("K_Cara", "FACE_basecolor.png", Color.white, 0);
        if (n.StartsWith("KurokiHair_Trans")) return Toon("K_Pelo_Trans", "Kuro_Hair_Back_BaseColor.png", Color.white, 0.45f, 0.25f, 0.4f);
        if (n.StartsWith("KurokiHair")) return Toon("K_Pelo", "Kuro_Hair_Back_BaseColor.png", Color.white, 0.4f, 0.25f, 0.4f);
        if (n.StartsWith("K_Ear_Tail")) return Toon("K_Orejas_Cola", "K_Ear_Tail_Base_color.png", Color.white, 0.3f);
        if (n.StartsWith("Kuroki_Body")) return Toon("K_Cuerpo", "Kuroki_Body.png", Color.white, 0, 0.35f, 0.15f);
        return null;
    }

    // ------------------------------------------------------------------ IK de dos huesos (el mismo que usará Udon)
    public static void TwoBone(Transform a, Transform b, Transform c, Vector3 target, Vector3 pole)
    {
        float l1 = Vector3.Distance(a.position, b.position), l2 = Vector3.Distance(b.position, c.position);
        Vector3 at = target - a.position; float d = Mathf.Clamp(at.magnitude, Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-3f);
        Vector3 dir = at.normalized;
        float x = (l1 * l1 - l2 * l2 + d * d) / (2 * d), h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
        Vector3 pdir = Vector3.ProjectOnPlane(pole - a.position, dir).normalized;
        Vector3 elbow = a.position + dir * x + pdir * h;
        a.rotation = Quaternion.FromToRotation(b.position - a.position, elbow - a.position) * a.rotation;
        b.rotation = Quaternion.FromToRotation(c.position - b.position, (a.position + dir * d) - b.position) * b.rotation;
    }

    // ------------------------------------------------------------------ colocar en la batería
    public static string Place(Transform kit)
    {
        string s = Setup();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab); go.name = "Kuroki_Baterista";
        go.transform.SetParent(kit.parent, false);
        int nm = 0;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var arr = r.sharedMaterials;
            for (int i = 0; i < arr.Length; i++) { var m = arr[i] != null ? ForName(arr[i].name) : null; if (m != null) { arr[i] = m; nm++; } }
            r.sharedMaterials = arr; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (r is SkinnedMeshRenderer sk) { sk.updateWhenOffscreen = false; sk.quality = SkinQuality.Bone2; }
        }
        var an = go.GetComponent<Animator>();
        if (an == null || !an.isHuman) return s + " · SIN AVATAR HUMANOIDE";
        Transform B(HumanBodyBones hb) => an.GetBoneTransform(hb);

        // 1) que mire al público (+z del kit)
        Vector3 right = (B(HumanBodyBones.RightUpperLeg).position - B(HumanBodyBones.LeftUpperLeg).position).normalized;
        Vector3 fwd = Vector3.Cross(right, Vector3.up).normalized;
        go.transform.rotation = Quaternion.FromToRotation(fwd, kit.forward) * go.transform.rotation;
        right = kit.right;

        // 2) piernas sentadas: muslo 88° adelante, rodilla 82° abajo
        foreach (var side in new[] { (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg), (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg) })
        {
            var th = B(side.Item1); var sh = B(side.Item2);
            th.rotation = Quaternion.AngleAxis(-88f, right) * th.rotation;
            sh.rotation = Quaternion.AngleAxis(82f, right) * sh.rotation;
        }
        // 3) butaca a la altura de la pierna (pie apoyado) y caderas sobre el asiento
        float shin = Vector3.Distance(B(HumanBodyBones.RightLowerLeg).position, B(HumanBodyBones.RightFoot).position) + 0.08f;
        var seat = kit.Find("Butaca_Asiento"); var stem = kit.Find("Butaca_Pie");
        float ks = kit.lossyScale.y;   // la batería puede estar escalada: la butaca va en metros reales
        if (seat != null) seat.localPosition = new Vector3(0, shin / ks, 0);
        if (stem != null) { stem.localPosition = new Vector3(0, shin * 0.5f / ks, 0); stem.localScale = new Vector3(0.05f, shin * 0.5f / ks, 0.05f); }
        Vector3 hipTarget = kit.position + Vector3.up * (shin + 0.1f) - kit.forward * 0.02f;
        go.transform.position += hipTarget - B(HumanBodyBones.Hips).position;
        // 4) torso un poco adelante
        var spine = B(HumanBodyBones.Spine); spine.rotation = Quaternion.AngleAxis(9f, right) * spine.rotation;
        // 5) brazos: izquierda a la caja, derecha al tom 2 (el ride queda fuera de su alcance en reposo) (la mano queda donde se agarra la baqueta)
        Vector3 Grip(string tgt, float back)
        {
            var t = kit.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "Objetivo_" + tgt);
            Vector3 p = t != null ? t.position : kit.position + kit.forward * 0.4f + Vector3.up * 0.7f;
            return p + Vector3.up * 0.1f - kit.forward * back;
        }
        Vector3 gl = Grip("Caja", 0.17f), gr = Grip("Tom_2", 0.17f);
        Vector3 sideOut(int s) => right * s;
        TwoBone(B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.LeftLowerArm), B(HumanBodyBones.LeftHand), gl,
            B(HumanBodyBones.LeftUpperArm).position + sideOut(-1) * 0.25f - Vector3.up * 0.6f - kit.forward * 0.2f);
        TwoBone(B(HumanBodyBones.RightUpperArm), B(HumanBodyBones.RightLowerArm), B(HumanBodyBones.RightHand), gr,
            B(HumanBodyBones.RightUpperArm).position + sideOut(1) * 0.25f - Vector3.up * 0.6f - kit.forward * 0.2f);
        // 6) baquetas en las manos, apuntando al punto de golpe
        foreach (var n in new[] { "Baqueta_I", "Baqueta_D" }) { var old = kit.Find(n); if (old != null) old.gameObject.SetActive(false); }
        var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Concierto/Madera_Baqueta.mat");
        foreach (var (hand, tgt, nmS) in new[] { (B(HumanBodyBones.LeftHand), "Caja", "Baqueta_Kuroki_I"), (B(HumanBodyBones.RightHand), "Tom_2", "Baqueta_Kuroki_D") })
        {
            var t = kit.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "Objetivo_" + tgt);
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); c.name = nmS; UnityEngine.Object.DestroyImmediate(c.GetComponent<Collider>());
            Vector3 grip = hand.position + (hand.position - B(HumanBodyBones.Hips).position).normalized * 0.0f;
            Vector3 dirS = ((t != null ? t.position : grip + kit.forward) - grip).normalized;
            c.transform.SetParent(hand, true); c.transform.position = grip + dirS * 0.17f; c.transform.rotation = Quaternion.FromToRotation(Vector3.up, dirS);
            c.transform.localScale = Vector3.one; var ls = c.transform.lossyScale; c.transform.localScale = new Vector3(0.016f / ls.x * c.transform.localScale.x, 0.21f / ls.y, 0.016f / ls.z * c.transform.localScale.z);
            c.GetComponent<Renderer>().sharedMaterial = wood;
        }
        an.enabled = false;   // pose fija por ahora (la animación por MIDI la maneja Udon en la etapa siguiente)
        // crédito (VN3: no obligatorio, pero preferido)
        var cr = new GameObject("Credito_Kuroki"); cr.transform.SetParent(kit.parent, false);
        cr.transform.position = kit.position + kit.forward * 2.9f + kit.right * 3.2f + Vector3.down * 0.55f; cr.transform.rotation = Quaternion.LookRotation(-kit.forward);
        var tm = cr.AddComponent<TextMeshPro>(); tm.text = "<color=#FF3FB0>DRUMS · KUROKI</color>\n<size=60%>3D model © @YaokisubDesign</size>"; tm.fontSize = 2.2f; tm.alignment = TextAlignmentOptions.Center; tm.rectTransform.sizeDelta = new Vector2(3, 0.8f); tm.color = new Color(0.7f, 0.95f, 1f);
        return s + $" · Kuroki sentada ({nm} materiales, butaca {shin:0.00} m)";
    }

    // ------------------------------------------------------------------ conectar BMDrummer (después de crear BMConcert)
    public static string Wire(Transform kit, BMConcert cc)
    {
        var go = GameObject.Find("Kuroki_Baterista"); if (go == null) return "sin Kuroki";
        var an = go.GetComponent<Animator>(); if (an == null || !an.isHuman) return "sin humanoide";
        BuildFacades.EnsureProgram("BMDrummer");
        var d = UdonSharpUndo.AddComponent<BMDrummer>(go);
        Transform B(HumanBodyBones hb) => an.GetBoneTransform(hb);
        d.concert = cc; d.kit = kit;
        string[] names = { "Caja", "Tom_1", "Tom_2", "Tom_Piso", "HiHat", "Crash", "Ride", "China", "Bombo" };
        d.pieces = names.Select(n => kit.GetComponentsInChildren<Transform>(true).First(x => x.name == "Objetivo_" + n)).ToArray();
        d.upL = B(HumanBodyBones.LeftUpperArm); d.loL = B(HumanBodyBones.LeftLowerArm); d.haL = B(HumanBodyBones.LeftHand);
        d.upR = B(HumanBodyBones.RightUpperArm); d.loR = B(HumanBodyBones.RightLowerArm); d.haR = B(HumanBodyBones.RightHand);
        d.spine = B(HumanBodyBones.Spine); d.head = B(HumanBodyBones.Head); d.thighR = B(HumanBodyBones.RightUpperLeg); d.shinR = B(HumanBodyBones.RightLowerLeg);
        EditorUtility.SetDirty(d);
        return "BMDrummer conectado";
    }
}
