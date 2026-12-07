using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Temporary protagonist inspired by an 18th-century Tunisian notable: ivory wool jebba with embroidered
    /// trims, woven sash, red chechia with black tassel, yellow leather balgha slippers, leather satchel,
    /// rolled map and an old brass key. Built from simple parts with separate pivots (body, robe, head,
    /// arms, feet) for procedural animation until a rigged model replaces it.
    /// </summary>
    public static class PlayerCharacterBuilder
    {
        static Material M(string n) => MedinaMaterials.Get(n);

        static void CreateMaterials()
        {
            MedinaMaterials.Opaque("M_Char_Jebba", "T_Grain", MedinaMaterials.Hex("#ece2cb"), 0.12f, 0, 3f, 0.4f);
            MedinaMaterials.Opaque("M_Char_Trim", "T_Hammered", MedinaMaterials.Hex("#b88a3c"), 0.5f, 0.45f, 4f, 0.2f);
            MedinaMaterials.Opaque("M_Char_Shirt", "T_Grain", MedinaMaterials.Hex("#f3efe6"), 0.1f, 0, 3f, 0.3f);
            MedinaMaterials.Opaque("M_Char_Skin", "T_Grain", MedinaMaterials.Hex("#a7765a"), 0.32f, 0, 6f, 0.15f);
            MedinaMaterials.Opaque("M_Char_Beard", "T_Grain", MedinaMaterials.Hex("#2b1e17"), 0.2f, 0, 8f, 0.5f);
            MedinaMaterials.Opaque("M_Char_Balgha", "T_Grain", MedinaMaterials.Hex("#c99a3a"), 0.35f, 0, 4f, 0.4f);
            MedinaMaterials.Opaque("M_Char_Parchment", "T_Grain", MedinaMaterials.Hex("#d9c59b"), 0.15f, 0, 4f, 0.3f);
            MedinaMaterials.Opaque("M_Char_Eye", null, MedinaMaterials.Hex("#1a120e"), 0.7f, 0f);
        }

        /// <summary>
        /// Le préfab existant est TOUJOURS réutilisé : il porte le travail fait à la main ou par d'autres outils (modèle réaliste,
        /// animations, réglages du contrôleur). PrefabFactory.Get le reconstruisait à chaque session de l'éditeur et l'écrasait.
        /// Pour le régénérer volontairement : <see cref="Rebuild"/>.
        /// </summary>
        public static GameObject Prefab() =>
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/P_Player_Bey.prefab") ?? PrefabFactory.Get("Characters", "P_Player_Bey", Build);

        /// <summary>Reconstruction volontaire (écrase le préfab).</summary>
        public static GameObject Rebuild() => PrefabFactory.Get("Characters", "P_Player_Bey", Build);

        static GameObject Build()
        {
            CreateMaterials();
            var root = new GameObject("P_Player_Bey");
            var cc = root.AddComponent<CharacterController>();
            cc.radius = 0.28f; cc.height = 1.76f; cc.center = new Vector3(0, 0.89f, 0); cc.stepOffset = 0.32f; cc.slopeLimit = 50f; cc.skinWidth = 0.03f;
            var motor = root.AddComponent<PlayerMotor>();
            root.AddComponent<PlayerInteractor>();
            var anim = root.AddComponent<PlayerProceduralAnimator>();
            anim.motor = motor;
            var camTarget = new GameObject("CameraTarget").transform; camTarget.SetParent(root.transform, false); camTarget.localPosition = new Vector3(0, 1.3f, 0);

            var visual = Child("Visual", root.transform, Vector3.zero);
            var body = Child("Body", visual, Vector3.zero);
            var cyl = MedinaKit.CylinderMesh; var sph = MedinaKit.SphereMesh;

            // ---- robe (jebba) pivots under the shoulders so the hem sways
            var robe = Child("Robe", body, new Vector3(0, 1.45f, 0));
            var rb = new MeshBuilder(4); // jebba, trim, sash, satchel leather
            var jebba = MedinaMeshes.Lathe("char_jebba", new[]
            {
                new Vector2(0.275f, 0.07f), new Vector2(0.285f, 0.15f), new Vector2(0.26f, 0.5f), new Vector2(0.232f, 0.88f),
                new Vector2(0.205f, 1.15f), new Vector2(0.21f, 1.31f), new Vector2(0.175f, 1.42f), new Vector2(0.105f, 1.5f), new Vector2(0.072f, 1.53f)
            }, 28, true, false);
            rb.AddMesh(0, jebba, Matrix4x4.Translate(new Vector3(0, -1.45f, 0)));
            rb.AddMesh(1, MedinaMeshes.Torus("char_hem", 1f, 0.05f, 40, 6), Matrix4x4.TRS(new Vector3(0, -1.45f + 0.11f, 0), Quaternion.Euler(90, 0, 0), new Vector3(0.282f, 0.282f, 0.282f)));
            rb.AddMesh(1, MedinaMeshes.Torus("char_hem", 1f, 0.05f, 40, 6), Matrix4x4.TRS(new Vector3(0, -1.45f + 0.2f, 0), Quaternion.Euler(90, 0, 0), new Vector3(0.276f, 0.276f, 0.15f)));
            rb.AddMesh(1, MedinaMeshes.Torus("char_hem", 1f, 0.05f, 40, 6), Matrix4x4.TRS(new Vector3(0, 0.06f, 0), Quaternion.Euler(90, 0, 0), new Vector3(0.1f, 0.1f, 0.1f)));
            // embroidered front opening
            rb.BevelBox(1, new Vector3(0, -0.2f, 0.205f), new Vector3(0.045f, 0.42f, 0.012f), 0.004f, Quaternion.Euler(-5, 0, 0));
            for (int i = 0; i < 5; i++)
                rb.AddMesh(1, sph, Matrix4x4.TRS(new Vector3(0, -0.04f - i * 0.075f, 0.214f), Quaternion.identity, Vector3.one * 0.018f));
            // woven sash (hzam) with its knot
            rb.AddMesh(2, MedinaMeshes.Lathe("char_sash", new[] { new Vector2(0.226f, 0), new Vector2(0.232f, 0.05f), new Vector2(0.226f, 0.1f) }, 28, false, false), Matrix4x4.Translate(new Vector3(0, -0.51f, 0)));
            rb.BevelBox(2, new Vector3(0.14f, -0.48f, 0.17f), new Vector3(0.08f, 0.09f, 0.05f), 0.015f, Quaternion.Euler(0, 35, 10));
            rb.BevelBox(2, new Vector3(0.155f, -0.6f, 0.175f), new Vector3(0.05f, 0.18f, 0.015f), 0.005f, Quaternion.Euler(0, 35, 6));
            // leather satchel on the left hip, strap across the chest
            rb.BevelBox(3, new Vector3(-0.255f, -0.55f, 0.02f), new Vector3(0.075f, 0.19f, 0.22f), 0.02f, Quaternion.Euler(0, 0, 4));
            rb.BevelBox(3, new Vector3(-0.297f, -0.5f, 0.02f), new Vector3(0.012f, 0.1f, 0.21f), 0.004f, Quaternion.Euler(0, 0, 4));
            var strap = new[] { new Vector3(0.13f, -0.02f, 0.165f), new Vector3(-0.06f, -0.22f, 0.215f), new Vector3(-0.22f, -0.45f, 0.15f) };
            for (int i = 0; i < 2; i++)
                rb.BevelBox(3, (strap[i] + strap[i + 1]) / 2f, new Vector3(0.035f, (strap[i + 1] - strap[i]).magnitude + 0.02f, 0.008f), 0.003f, Quaternion.FromToRotation(Vector3.up, (strap[i] - strap[i + 1]).normalized));
            var robeMesh = rb.ToObject("RobeMesh", robe, "char_robe", new[] { M("M_Char_Jebba"), M("M_Char_Trim"), M("M_Kilim_Red"), M("M_Leather") });
            ClearStatic(robeMesh);

            // ---- props tucked in the sash: the old map and the ancient key
            var props = new MeshBuilder(2);
            props.AddMesh(0, cyl, Matrix4x4.TRS(new Vector3(0.2f, 0.97f, 0.12f), Quaternion.Euler(0, 0, 62), new Vector3(0.045f, 0.13f, 0.045f)));
            props.AddMesh(1, MedinaMeshes.Torus("char_keyring", 1f, 0.16f, 16, 6), Matrix4x4.TRS(new Vector3(-0.17f, 0.9f, 0.16f), Quaternion.Euler(0, 40, 0), Vector3.one * 0.022f));
            props.AddMesh(1, cyl, Matrix4x4.TRS(new Vector3(-0.17f, 0.83f, 0.16f), Quaternion.identity, new Vector3(0.01f, 0.05f, 0.01f)));
            props.BevelBox(1, new Vector3(-0.155f, 0.79f, 0.16f), new Vector3(0.025f, 0.018f, 0.006f), 0.002f, Quaternion.Euler(0, 40, 0));
            ClearStatic(props.ToObject("MapAndKey", body, "char_props", new[] { M("M_Char_Parchment"), M("M_Brass_Aged") }));

            // ---- arms (shirt sleeves under the sleeveless jebba)
            Transform Arm(string n, float side)
            {
                var pivot = Child(n, body, new Vector3(side * 0.215f, 1.4f, 0));
                pivot.localRotation = Quaternion.Euler(0, 0, side * 7f);
                var ab = new MeshBuilder(3);
                ab.AddMesh(0, MedinaMeshes.Lathe("char_sleeve", new[] { new Vector2(0.052f, -0.5f), new Vector2(0.06f, -0.48f), new Vector2(0.066f, -0.25f), new Vector2(0.072f, 0f) }, 16, false, false), Matrix4x4.identity);
                ab.AddMesh(1, MedinaMeshes.Torus("char_hem", 1f, 0.05f, 40, 6), Matrix4x4.TRS(new Vector3(0, -0.06f, 0), Quaternion.Euler(90, 0, 0), Vector3.one * 0.075f));
                ab.AddMesh(2, sph, Matrix4x4.TRS(new Vector3(0, -0.55f, 0.01f), Quaternion.identity, new Vector3(0.075f, 0.095f, 0.06f)));
                ClearStatic(ab.ToObject("ArmMesh", pivot, "char_arm", new[] { M("M_Char_Shirt"), M("M_Char_Trim"), M("M_Char_Skin") }));
                return pivot;
            }
            var armL = Arm("ArmLeft", -1f); var armR = Arm("ArmRight", 1f);

            // ---- head: face, beard, chechia
            var head = Child("Head", body, new Vector3(0, 1.55f, 0));
            var hb = new MeshBuilder(5); // skin, beard, felt red, felt black, eyes
            hb.AddMesh(0, cyl, Matrix4x4.TRS(new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.1f, 0.04f, 0.1f)));
            hb.AddMesh(0, sph, Matrix4x4.TRS(new Vector3(0, 0.13f, 0.005f), Quaternion.identity, new Vector3(0.19f, 0.235f, 0.205f)));
            hb.AddMesh(0, sph, Matrix4x4.TRS(new Vector3(0, 0.125f, 0.1f), Quaternion.Euler(-10, 0, 0), new Vector3(0.035f, 0.06f, 0.04f)));   // nose
            hb.AddMesh(1, sph, Matrix4x4.TRS(new Vector3(0, 0.055f, 0.045f), Quaternion.identity, new Vector3(0.175f, 0.13f, 0.14f)));         // beard
            hb.AddMesh(1, sph, Matrix4x4.TRS(new Vector3(0, 0.095f, 0.088f), Quaternion.identity, new Vector3(0.09f, 0.025f, 0.035f)));      // moustache
            foreach (var sx in new[] { -1f, 1f })
            {
                hb.AddMesh(4, sph, Matrix4x4.TRS(new Vector3(sx * 0.035f, 0.155f, 0.093f), Quaternion.identity, Vector3.one * 0.018f));
                hb.BevelBox(1, new Vector3(sx * 0.037f, 0.178f, 0.094f), new Vector3(0.04f, 0.009f, 0.01f), 0.002f, Quaternion.Euler(0, 0, -sx * 8));
            }
            var chechia = MedinaMeshes.Lathe("lathe_chechia", new[] { new Vector2(0.098f, 0), new Vector2(0.097f, 0.01f), new Vector2(0.092f, 0.1f), new Vector2(0.088f, 0.115f), new Vector2(0.075f, 0.12f), new Vector2(0, 0.121f) }, 28, false, false);
            hb.AddMesh(2, chechia, Matrix4x4.TRS(new Vector3(0, 0.19f, -0.008f), Quaternion.Euler(-6, 0, 0), new Vector3(1.06f, 1.0f, 1.12f)));
            hb.AddMesh(3, cyl, Matrix4x4.TRS(new Vector3(0, 0.27f, -0.09f), Quaternion.Euler(-30, 0, 0), new Vector3(0.022f, 0.06f, 0.022f)));  // silk tassel
            hb.AddMesh(3, sph, Matrix4x4.TRS(new Vector3(0, 0.313f, -0.008f), Quaternion.identity, new Vector3(0.025f, 0.012f, 0.025f)));
            ClearStatic(hb.ToObject("HeadMesh", head, "char_head", new[] { M("M_Char_Skin"), M("M_Char_Beard"), M("M_Felt_Red"), M("M_Felt_Black"), M("M_Char_Eye") }));

            // ---- balgha slippers
            Transform Foot(string n, float side)
            {
                var f = Child(n, body, new Vector3(side * 0.09f, 0f, 0.03f));
                var fb = new MeshBuilder(1);
                fb.BevelBox(0, new Vector3(0, 0.035f, 0.02f), new Vector3(0.09f, 0.07f, 0.26f), 0.025f, Quaternion.identity);
                fb.BevelBox(0, new Vector3(0, 0.03f, 0.15f), new Vector3(0.06f, 0.05f, 0.06f), 0.02f, Quaternion.Euler(-12, 0, 0));
                ClearStatic(fb.ToObject("FootMesh", f, "char_foot", new[] { M("M_Char_Balgha") }));
                return f;
            }
            var footL = Foot("FootLeft", -1f); var footR = Foot("FootRight", 1f);

            anim.body = body; anim.robe = robe; anim.head = head; anim.armLeft = armL; anim.armRight = armR; anim.footLeft = footL; anim.footRight = footR;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return root;
        }

        static Transform Child(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = pos; return t;
        }

        static void ClearStatic(GameObject go) => UnityEditor.GameObjectUtility.SetStaticEditorFlags(go, (UnityEditor.StaticEditorFlags)0);
    }
}
