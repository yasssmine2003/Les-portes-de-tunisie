using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Personnage joué (temporaire) : un jeune voyageur. Chemise de coton blanc aux manches retroussées, gilet court
    /// (sedria) indigo à galons dorés, ceinture tissée, sarouel couleur sable serré au mollet, balgha jaunes,
    /// petite chéchia rouge, besace de cuir, la vieille carte roulée et la clé ancienne (le fil rouge du voyage).
    /// Même structure de pivots que le Bey (Body, Robe, Head, bras, pieds) : même animation procédurale, même contrôleur.
    /// Le Bey (PlayerCharacterBuilder) n'est pas modifié : il devient un personnage non joueur.
    /// </summary>
    public static class TravellerCharacterBuilder
    {
        static Material M(string n) => MedinaMaterials.Get(n);

        static void CreateMaterials()
        {
            MedinaMaterials.Opaque("M_Trav_Shirt", "T_Grain", MedinaMaterials.Hex("#f1ede3"), 0.1f, 0, 3f, 0.35f);
            MedinaMaterials.Opaque("M_Trav_Vest", "T_Grain", MedinaMaterials.Hex("#2e3f63"), 0.18f, 0, 3f, 0.4f);
            MedinaMaterials.Opaque("M_Trav_Sarouel", "T_Grain", MedinaMaterials.Hex("#cdb78f"), 0.12f, 0, 3f, 0.45f);
            MedinaMaterials.Opaque("M_Trav_Skin", "T_Grain", MedinaMaterials.Hex("#b5825f"), 0.34f, 0, 6f, 0.15f);
            MedinaMaterials.Opaque("M_Trav_Hair", "T_Grain", MedinaMaterials.Hex("#1f1611"), 0.25f, 0, 8f, 0.5f);
            // matériaux partagés avec le Bey (créés par son builder s'ils n'existent pas encore)
            MedinaMaterials.Opaque("M_Char_Trim", "T_Hammered", MedinaMaterials.Hex("#b88a3c"), 0.5f, 0.45f, 4f, 0.2f);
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
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/P_Player_Voyageur.prefab") ?? PrefabFactory.Get("Characters", "P_Player_Voyageur", Build);

        /// <summary>Reconstruction volontaire (écrase le préfab).</summary>
        public static GameObject Rebuild() => PrefabFactory.Get("Characters", "P_Player_Voyageur", Build);

        static GameObject Build()
        {
            CreateMaterials();
            var root = new GameObject("P_Player_Voyageur");
            var cc = root.AddComponent<CharacterController>();
            cc.radius = 0.28f; cc.height = 1.74f; cc.center = new Vector3(0, 0.88f, 0); cc.stepOffset = 0.32f; cc.slopeLimit = 50f; cc.skinWidth = 0.03f;
            var motor = root.AddComponent<PlayerMotor>();
            root.AddComponent<PlayerInteractor>();
            var anim = root.AddComponent<PlayerProceduralAnimator>();
            anim.motor = motor; anim.armSwing = 32f;
            var camTarget = new GameObject("CameraTarget").transform; camTarget.SetParent(root.transform, false); camTarget.localPosition = new Vector3(0, 1.28f, 0);

            var visual = Child("Visual", root.transform, Vector3.zero);
            var body = Child("Body", visual, Vector3.zero);
            var cyl = MedinaKit.CylinderMesh; var sph = MedinaKit.SphereMesh;

            // ---- sarouel (fixe, sous la tunique) : ample aux hanches, resserré au mollet
            var trousers = new MeshBuilder(1);
            foreach (var sx in new[] { -1f, 1f })
                trousers.AddMesh(0, MedinaMeshes.Lathe("trav_leg", new[] { new Vector2(0.06f, 0.1f), new Vector2(0.068f, 0.2f), new Vector2(0.105f, 0.42f), new Vector2(0.12f, 0.62f), new Vector2(0.12f, 0.86f) }, 16, false, false),
                    Matrix4x4.Translate(new Vector3(sx * 0.085f, 0, 0)));
            trousers.AddMesh(0, MedinaMeshes.Lathe("trav_hips", new[] { new Vector2(0.2f, 0.7f), new Vector2(0.215f, 0.86f), new Vector2(0.2f, 0.98f) }, 24, false, false), Matrix4x4.identity);
            ClearStatic(trousers.ToObject("Sarouel", body, "trav_trousers", new[] { M("M_Trav_Sarouel") }));

            // ---- tunique + gilet, sur le pivot « Robe » (balancement léger)
            var robe = Child("Robe", body, new Vector3(0, 1.42f, 0));
            var rb = new MeshBuilder(5); // chemise, gilet, galon, ceinture, besace
            rb.AddMesh(0, MedinaMeshes.Lathe("trav_shirt", new[]
            {
                new Vector2(0.215f, 0.74f), new Vector2(0.205f, 0.9f), new Vector2(0.19f, 1.12f), new Vector2(0.2f, 1.3f),
                new Vector2(0.17f, 1.4f), new Vector2(0.1f, 1.47f), new Vector2(0.07f, 1.5f)
            }, 26, true, false), Matrix4x4.Translate(new Vector3(0, -1.42f, 0)));
            rb.AddMesh(1, MedinaMeshes.Lathe("trav_vest", new[]
            {
                new Vector2(0.205f, 0.98f), new Vector2(0.2f, 1.14f), new Vector2(0.211f, 1.3f), new Vector2(0.182f, 1.4f), new Vector2(0.12f, 1.45f)
            }, 26, false, false), Matrix4x4.TRS(new Vector3(0, -1.42f, 0), Quaternion.identity, new Vector3(1.03f, 1f, 1.03f)));
            // ouverture du gilet : la chemise apparaît devant, bordée d'un galon doré
            rb.BevelBox(0, new Vector3(0, -0.16f, 0.2f), new Vector3(0.09f, 0.4f, 0.02f), 0.006f, Quaternion.Euler(-4, 0, 0));
            foreach (var sx in new[] { -1f, 1f })
                rb.BevelBox(2, new Vector3(sx * 0.05f, -0.16f, 0.212f), new Vector3(0.012f, 0.42f, 0.01f), 0.003f, Quaternion.Euler(-4, 0, sx * 4));
            rb.AddMesh(2, MedinaMeshes.Torus("char_hem", 1f, 0.05f, 40, 6), Matrix4x4.TRS(new Vector3(0, -1.42f + 0.985f, 0), Quaternion.Euler(90, 0, 0), new Vector3(0.212f, 0.212f, 0.12f)));
            // ceinture tissée et son nœud
            rb.AddMesh(3, MedinaMeshes.Lathe("trav_sash", new[] { new Vector2(0.212f, 0), new Vector2(0.218f, 0.045f), new Vector2(0.212f, 0.09f) }, 26, false, false), Matrix4x4.Translate(new Vector3(0, -0.5f, 0)));
            rb.BevelBox(3, new Vector3(0.13f, -0.47f, 0.165f), new Vector3(0.07f, 0.08f, 0.045f), 0.012f, Quaternion.Euler(0, 35, 10));
            rb.BevelBox(3, new Vector3(0.145f, -0.58f, 0.17f), new Vector3(0.045f, 0.16f, 0.014f), 0.004f, Quaternion.Euler(0, 35, 6));
            // besace sur la hanche gauche, bandoulière en travers du torse
            rb.BevelBox(4, new Vector3(-0.245f, -0.58f, 0.02f), new Vector3(0.075f, 0.2f, 0.23f), 0.02f, Quaternion.Euler(0, 0, 4));
            rb.BevelBox(4, new Vector3(-0.287f, -0.52f, 0.02f), new Vector3(0.012f, 0.1f, 0.22f), 0.004f, Quaternion.Euler(0, 0, 4));
            var strap = new[] { new Vector3(0.13f, -0.02f, 0.17f), new Vector3(-0.06f, -0.24f, 0.222f), new Vector3(-0.21f, -0.48f, 0.15f) };
            for (int i = 0; i < 2; i++)
                rb.BevelBox(4, (strap[i] + strap[i + 1]) / 2f, new Vector3(0.035f, (strap[i + 1] - strap[i]).magnitude + 0.02f, 0.008f), 0.003f, Quaternion.FromToRotation(Vector3.up, (strap[i] - strap[i + 1]).normalized));
            ClearStatic(rb.ToObject("RobeMesh", robe, "trav_robe", new[] { M("M_Trav_Shirt"), M("M_Trav_Vest"), M("M_Char_Trim"), M("M_Kilim_Red"), M("M_Leather") }));

            // ---- la carte roulée glissée dans la besace et la clé ancienne à la ceinture
            var props = new MeshBuilder(2);
            props.AddMesh(0, cyl, Matrix4x4.TRS(new Vector3(-0.25f, 0.98f, 0.06f), Quaternion.Euler(18, 0, 8), new Vector3(0.042f, 0.12f, 0.042f)));
            props.AddMesh(1, MedinaMeshes.Torus("char_keyring", 1f, 0.16f, 16, 6), Matrix4x4.TRS(new Vector3(0.17f, 0.88f, 0.15f), Quaternion.Euler(0, -40, 0), Vector3.one * 0.022f));
            props.AddMesh(1, cyl, Matrix4x4.TRS(new Vector3(0.17f, 0.81f, 0.15f), Quaternion.identity, new Vector3(0.01f, 0.05f, 0.01f)));
            props.BevelBox(1, new Vector3(0.155f, 0.77f, 0.15f), new Vector3(0.025f, 0.018f, 0.006f), 0.002f, Quaternion.Euler(0, -40, 0));
            ClearStatic(props.ToObject("MapAndKey", body, "trav_props", new[] { M("M_Char_Parchment"), M("M_Brass_Aged") }));

            // ---- bras : manches retroussées, avant-bras nus
            Transform Arm(string n, float side)
            {
                var pivot = Child(n, body, new Vector3(side * 0.205f, 1.38f, 0));
                pivot.localRotation = Quaternion.Euler(0, 0, side * 6f);
                var ab = new MeshBuilder(2);
                ab.AddMesh(0, MedinaMeshes.Lathe("trav_sleeve", new[] { new Vector2(0.058f, -0.3f), new Vector2(0.066f, -0.27f), new Vector2(0.064f, -0.12f), new Vector2(0.07f, 0f) }, 16, false, false), Matrix4x4.identity);
                ab.AddMesh(1, MedinaMeshes.Lathe("trav_forearm", new[] { new Vector2(0.036f, -0.5f), new Vector2(0.042f, -0.4f), new Vector2(0.048f, -0.3f) }, 12, false, false), Matrix4x4.identity);
                ab.AddMesh(1, sph, Matrix4x4.TRS(new Vector3(0, -0.54f, 0.01f), Quaternion.identity, new Vector3(0.07f, 0.09f, 0.055f)));
                ClearStatic(ab.ToObject("ArmMesh", pivot, "trav_arm", new[] { M("M_Trav_Shirt"), M("M_Trav_Skin") }));
                return pivot;
            }
            var armL = Arm("ArmLeft", -1f); var armR = Arm("ArmRight", 1f);

            // ---- tête : visage jeune, cheveux courts, petite chéchia portée en arrière
            var head = Child("Head", body, new Vector3(0, 1.52f, 0));
            var hb = new MeshBuilder(5); // peau, cheveux, feutre rouge, feutre noir, yeux
            hb.AddMesh(0, cyl, Matrix4x4.TRS(new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.09f, 0.04f, 0.09f)));
            hb.AddMesh(0, sph, Matrix4x4.TRS(new Vector3(0, 0.13f, 0.005f), Quaternion.identity, new Vector3(0.18f, 0.225f, 0.195f)));
            hb.AddMesh(0, sph, Matrix4x4.TRS(new Vector3(0, 0.118f, 0.095f), Quaternion.Euler(-10, 0, 0), new Vector3(0.03f, 0.052f, 0.035f)));   // nez
            hb.AddMesh(0, sph, Matrix4x4.TRS(new Vector3(0, 0.05f, 0.07f), Quaternion.identity, new Vector3(0.1f, 0.06f, 0.07f)));               // menton
            hb.AddMesh(1, sph, Matrix4x4.TRS(new Vector3(0, 0.17f, -0.012f), Quaternion.identity, new Vector3(0.188f, 0.17f, 0.2f)));           // cheveux
            foreach (var sx in new[] { -1f, 1f })
            {
                hb.AddMesh(4, sph, Matrix4x4.TRS(new Vector3(sx * 0.034f, 0.15f, 0.089f), Quaternion.identity, Vector3.one * 0.017f));
                hb.BevelBox(1, new Vector3(sx * 0.036f, 0.172f, 0.09f), new Vector3(0.036f, 0.007f, 0.01f), 0.002f, Quaternion.Euler(0, 0, -sx * 6));
            }
            var chechia = MedinaMeshes.Lathe("lathe_chechia", new[] { new Vector2(0.098f, 0), new Vector2(0.097f, 0.01f), new Vector2(0.092f, 0.1f), new Vector2(0.088f, 0.115f), new Vector2(0.075f, 0.12f), new Vector2(0, 0.121f) }, 28, false, false);
            hb.AddMesh(2, chechia, Matrix4x4.TRS(new Vector3(0, 0.205f, -0.02f), Quaternion.Euler(-12, 0, 0), new Vector3(0.98f, 0.82f, 1.02f)));
            hb.AddMesh(3, cyl, Matrix4x4.TRS(new Vector3(0, 0.27f, -0.1f), Quaternion.Euler(-34, 0, 0), new Vector3(0.02f, 0.05f, 0.02f)));
            ClearStatic(hb.ToObject("HeadMesh", head, "trav_head", new[] { M("M_Trav_Skin"), M("M_Trav_Hair"), M("M_Felt_Red"), M("M_Felt_Black"), M("M_Char_Eye") }));

            // ---- balgha
            Transform Foot(string n, float side)
            {
                var f = Child(n, body, new Vector3(side * 0.085f, 0f, 0.03f));
                var fb = new MeshBuilder(2);
                fb.BevelBox(0, new Vector3(0, 0.033f, 0.02f), new Vector3(0.085f, 0.066f, 0.25f), 0.024f, Quaternion.identity);
                fb.BevelBox(0, new Vector3(0, 0.028f, 0.145f), new Vector3(0.058f, 0.048f, 0.06f), 0.02f, Quaternion.Euler(-12, 0, 0));
                fb.AddMesh(1, cyl, Matrix4x4.TRS(new Vector3(0, 0.09f, -0.01f), Quaternion.identity, new Vector3(0.07f, 0.03f, 0.07f)));    // cheville
                ClearStatic(fb.ToObject("FootMesh", f, "trav_foot", new[] { M("M_Char_Balgha"), M("M_Trav_Skin") }));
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
