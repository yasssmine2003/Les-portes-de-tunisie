using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// « Enforce T-Pose » par script. Unity déduit tout le reciblage Humanoid de la pose de référence de l'avatar et la
    /// considère comme un T (bras horizontaux, coudes et genoux tendus). Un modèle MPFB est livré en A (bras à ~45° sous
    /// l'horizontale) : sans correction, toute animation est jouée avec un décalage de 45° aux épaules (bras plaqués,
    /// coudes repliés, mains derrière les hanches). On redresse la pose de référence (humanDescription.skeleton) en un vrai
    /// T, sans toucher au maillage ni au squelette exporté.
    /// </summary>
    public static class AvatarTPose
    {
        /// <param name="fromFile">Partir de la pose du fichier (sa première image) plutôt que de la pose de référence déjà
        /// enregistrée par un import précédent.</param>
        public static string Enforce(string fbxPath, bool fromFile = false)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbxPath);
            var hd = mi.humanDescription;
            if (hd.human == null || hd.human.Length == 0) return $"{fbxPath} : pas de correspondance humanoïde";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var go = Object.Instantiate(asset);
            var log = new StringBuilder();
            try
            {
                // NE PAS remettre la racine à zéro : un FBX venu de Blender porte une rotation de conversion d'axes sur sa
                // racine (-90° en X) ; l'effacer couchait toute la pose de référence (buste à l'horizontale en jeu).
                go.transform.position = Vector3.zero;
                var byName = go.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                // partir de la pose de référence déjà enregistrée (si elle existe), sinon de la pose du fichier
                if (!fromFile && hd.skeleton != null)
                    foreach (var s in hd.skeleton)
                        if (byName.TryGetValue(s.name, out var t) && t != go.transform) { t.localPosition = s.position; t.localRotation = s.rotation; }
                Transform T(string human) { var h = hd.human.FirstOrDefault(x => x.humanName == human); return h.boneName != null && byName.TryGetValue(h.boneName, out var t) ? t : null; }

                // directions prises sur le corps (axe des hanches), pas sur le monde : une capture peut regarder n'importe où
                var lul = T("LeftUpperLeg"); var rul = T("RightUpperLeg");
                if (lul == null || rul == null) return $"{fbxPath} : hanches introuvables";
                Vector3 bodyRight = rul.position - lul.position; bodyRight.y = 0f;
                if (bodyRight.sqrMagnitude < 1e-6f) return $"{fbxPath} : axe des hanches vertical, pose non corrigée";
                bodyRight.Normalize();
                // le haut du corps doit être au-dessus des hanches : sinon la pose de départ est couchée, on ne touche à rien
                var head = T("Head"); var hips = T("Hips");
                if (head && hips && Vector3.Angle(head.position - hips.position, Vector3.up) > 30f)
                    return $"{fbxPath} : pose de départ non verticale ({Vector3.Angle(head.position - hips.position, Vector3.up):0}°), pose non corrigée";
                foreach (var (side, dir) in new[] { ("Left", -bodyRight), ("Right", bodyRight) })
                {
                    Align(T(side + "UpperArm"), T(side + "LowerArm"), dir, log, side + " bras");
                    Align(T(side + "LowerArm"), T(side + "Hand"), dir, log, side + " avant-bras");
                    var hand = T(side + "Hand");
                    var mid = T(side + " Middle Proximal") ?? T(side + "MiddleProximal");
                    if (hand && mid) Align(hand, mid, dir, log, side + " main");
                    // jambes : droites, verticales
                    Align(T(side + "UpperLeg"), T(side + "LowerLeg"), Vector3.down, log, side + " cuisse", 3f);
                    Align(T(side + "LowerLeg"), T(side + "Foot"), Vector3.down, log, side + " jambe", 3f);
                }

                var root = go.transform;
                hd.skeleton = go.GetComponentsInChildren<Transform>(true).Select(t => new SkeletonBone
                {
                    name = t == root ? asset.name : t.name,
                    position = t.localPosition,
                    rotation = t.localRotation,
                    scale = t.localScale,
                }).ToArray();
                mi.humanDescription = hd;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.SaveAndReimport();
                var av = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Avatar>().FirstOrDefault();
                log.Insert(0, $"{fbxPath} : pose de référence redressée en T, avatar {(av != null && av.isValid && av.isHuman ? "valide" : "INVALIDE")}\n");
            }
            finally { Object.DestroyImmediate(go); }
            return log.ToString();
        }

        static void Align(Transform bone, Transform child, Vector3 target, StringBuilder log, string label, float tolerance = 1f)
        {
            if (bone == null || child == null) return;
            Vector3 cur = child.position - bone.position;
            if (cur.sqrMagnitude < 1e-8f) return;
            float a = Vector3.Angle(cur, target);
            if (a < tolerance) return;
            bone.rotation = Quaternion.FromToRotation(cur, target) * bone.rotation;
            log.AppendLine($"  {label} : {a:0}° corrigés");
        }
    }
}
