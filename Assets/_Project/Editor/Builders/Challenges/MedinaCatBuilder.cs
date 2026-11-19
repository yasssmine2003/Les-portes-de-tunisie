using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Qattous, le chat de la médina (guide des indices) : un chat roux tigré, fin et un peu efflanqué comme les chats
    /// des souks. Pièces séparées (corps, tête, queue, quatre pattes) pour l'animation procédurale de HintGuideCat.
    /// Pas de collider : il ne gêne jamais le joueur.
    /// </summary>
    public static class MedinaCatBuilder
    {
        static Material M(string n) => MedinaMaterials.Get(n);

        public static GameObject Prefab() => PrefabFactory.Get("Characters", "P_Cat_Qattous", Build);

        static GameObject Build()
        {
            MedinaMaterials.Opaque("M_Cat_Fur", "T_Grain", MedinaMaterials.Hex("#b9773e"), 0.18f, 0, 9f, 0.6f);
            MedinaMaterials.Opaque("M_Cat_Stripe", "T_Grain", MedinaMaterials.Hex("#7d4720"), 0.18f, 0, 9f, 0.6f);
            MedinaMaterials.Opaque("M_Cat_Cream", "T_Grain", MedinaMaterials.Hex("#e9d3b0"), 0.18f, 0, 9f, 0.5f);
            MedinaMaterials.Opaque("M_Cat_Nose", null, MedinaMaterials.Hex("#b46a62"), 0.4f, 0f);
            var eye = MedinaMaterials.Emissive("M_Cat_Eye", MedinaMaterials.Hex("#9aa63a"), MedinaMaterials.Hex("#6b7a1c"), 0.35f);

            var root = new GameObject("P_Cat_Qattous");
            var cat = root.AddComponent<HintGuideCat>();
            var sph = MedinaKit.SphereMesh; var cyl = MedinaKit.CylinderMesh;

            var body = Child("Body", root.transform, new Vector3(0, 0.2f, 0));
            var bb = new MeshBuilder(3);
            bb.AddMesh(0, sph, Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.15f, 0.15f, 0.36f)));                 // torse
            bb.AddMesh(0, sph, Matrix4x4.TRS(new Vector3(0, 0.01f, -0.1f), Quaternion.identity, new Vector3(0.16f, 0.16f, 0.2f)));    // hanches
            bb.AddMesh(2, sph, Matrix4x4.TRS(new Vector3(0, -0.035f, 0.06f), Quaternion.identity, new Vector3(0.11f, 0.1f, 0.22f)));  // ventre clair
            for (int i = 0; i < 4; i++)                                                                                             // rayures
                bb.AddMesh(1, MedinaMeshes.Torus("cat_stripe", 1f, 0.06f, 20, 5), Matrix4x4.TRS(new Vector3(0, 0.012f, -0.1f + i * 0.06f), Quaternion.Euler(0, 0, 0), new Vector3(0.077f, 0.077f, 0.6f)));
            ClearStatic(bb.ToObject("BodyMesh", body, "cat_body", new[] { M("M_Cat_Fur"), M("M_Cat_Stripe"), M("M_Cat_Cream") }));

            var head = Child("Head", body, new Vector3(0, 0.085f, 0.2f));
            var hb = new MeshBuilder(5);
            hb.AddMesh(0, sph, Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.115f, 0.1f, 0.105f)));
            hb.AddMesh(2, sph, Matrix4x4.TRS(new Vector3(0, -0.022f, 0.045f), Quaternion.identity, new Vector3(0.06f, 0.045f, 0.045f)));  // museau
            hb.AddMesh(3, sph, Matrix4x4.TRS(new Vector3(0, -0.005f, 0.067f), Quaternion.identity, new Vector3(0.016f, 0.011f, 0.01f)));  // truffe
            foreach (var sx in new[] { -1f, 1f })
            {
                // oreilles : petites pyramides
                hb.AddMesh(0, MedinaMeshes.Lathe("cat_ear", new[] { new Vector2(0.022f, 0), new Vector2(0.0f, 0.045f) }, 4, true, false),
                    Matrix4x4.TRS(new Vector3(sx * 0.032f, 0.038f, -0.005f), Quaternion.Euler(-8, 45, sx * -14), new Vector3(1f, 1f, 0.6f)));
                hb.AddMesh(4, sph, Matrix4x4.TRS(new Vector3(sx * 0.026f, 0.012f, 0.047f), Quaternion.identity, new Vector3(0.019f, 0.016f, 0.01f)));
                hb.AddMesh(1, MedinaMeshes.Torus("cat_stripe", 1f, 0.06f, 20, 5), Matrix4x4.TRS(new Vector3(sx * 0.018f, 0.04f, 0.03f), Quaternion.Euler(90, 0, 0), new Vector3(0.012f, 0.012f, 0.4f)));
            }
            ClearStatic(hb.ToObject("HeadMesh", head, "cat_head", new[] { M("M_Cat_Fur"), M("M_Cat_Stripe"), M("M_Cat_Cream"), M("M_Cat_Nose"), eye }));

            // queue : courbe en segments, pivot à la base
            var tail = Child("Tail", body, new Vector3(0, 0.03f, -0.17f));
            tail.localRotation = Quaternion.Euler(-35, 0, 0);
            var tb = new MeshBuilder(2);
            Vector3 p = Vector3.zero; float ang = 0;
            for (int i = 0; i < 6; i++)
            {
                Vector3 dir = Quaternion.Euler(-ang, 0, 0) * Vector3.back;
                Vector3 q = p + dir * 0.045f;
                tb.AddMesh(i % 2, cyl, Matrix4x4.TRS((p + q) / 2, Quaternion.FromToRotation(Vector3.up, dir), new Vector3(0.026f - i * 0.002f, 0.028f, 0.026f - i * 0.002f)));
                p = q; ang += 14f;
            }
            ClearStatic(tb.ToObject("TailMesh", tail, "cat_tail", new[] { M("M_Cat_Fur"), M("M_Cat_Stripe") }));

            Transform Leg(string n, float x, float z)
            {
                var pivot = Child(n, body, new Vector3(x, -0.02f, z));
                var lb = new MeshBuilder(2);
                lb.AddMesh(0, cyl, Matrix4x4.TRS(new Vector3(0, -0.085f, 0), Quaternion.identity, new Vector3(0.032f, 0.085f, 0.032f)));
                lb.AddMesh(1, sph, Matrix4x4.TRS(new Vector3(0, -0.17f, 0.008f), Quaternion.identity, new Vector3(0.036f, 0.02f, 0.045f)));
                ClearStatic(lb.ToObject("LegMesh", pivot, "cat_leg", new[] { M("M_Cat_Fur"), M("M_Cat_Cream") }));
                return pivot;
            }
            cat.legFL = Leg("LegFL", -0.042f, 0.12f); cat.legFR = Leg("LegFR", 0.042f, 0.12f);
            cat.legBL = Leg("LegBL", -0.045f, -0.12f); cat.legBR = Leg("LegBR", 0.045f, -0.12f);
            cat.body = body; cat.head = head; cat.tail = tail;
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
