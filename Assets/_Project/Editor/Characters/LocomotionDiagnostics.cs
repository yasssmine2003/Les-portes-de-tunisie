using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Diagnostic de l'animation (sans mode Jeu) : pose de référence des avatars (le « T » dont Unity déduit tout le
    /// reciblage), correspondance des os, et pour chaque clip la pose mesurée sur le squelette d'origine (capture) ET sur le
    /// voyageur : inclinaison du buste, flexion des genoux, hauteur des hanches, balancier des bras, écart des pieds.
    /// Un écart entre les deux colonnes est une faute de reciblage ; une valeur fausse des deux côtés vient de la capture.
    /// Rapport : Screenshots/Deplacement/diag_animation.md
    /// </summary>
    public static class LocomotionDiagnostics
    {
        const string ClipDir = "Assets/_Project/Art/Animations/CMU";
        const string ModelPrefab = "Assets/_Project/Prefabs/Characters/P_Voyageur_Realiste.prefab";
        public const string ReportPath = "Screenshots/Deplacement/diag_animation.md";

        public static string Run()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# Diagnostic de l'animation — {System.DateTime.Now:yyyy-MM-dd HH:mm}\n");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPrefab);
            var dst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            dst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            try
            {
                var da = dst.GetComponent<Animator>();
                sb.AppendLine("## Pose de référence des avatars (doit être un T : bras horizontaux, coudes tendus, buste droit)\n");
                sb.AppendLine("| Squelette | bras G sous l'horizontale | bras D | coude G | buste (avant +) | cou | jambes écart | hanches (m) |");
                sb.AppendLine("|---|---|---|---|---|---|---|---|");
                sb.AppendLine(RestRow("Voyageur (rendu)", da));
                // squelette tel que l'avatar le décrit (humanDescription.skeleton) : c'est LUI qui sert de T
                var dmi = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(da.avatar));
                sb.AppendLine(SkeletonRow("Voyageur (avatar)", dst, da, dmi.humanDescription));

                var clips = Directory.GetFiles(ClipDir, "*.fbx").Select(p => p.Replace('\\', '/')).ToArray();
                foreach (var path in clips)
                {
                    var src = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    var sa = src.GetComponent<Animator>() ?? src.AddComponent<Animator>();
                    sa.avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                    sb.AppendLine(RestRow(Path.GetFileNameWithoutExtension(path) + " (rendu)", sa));
                    var smi = (ModelImporter)AssetImporter.GetAtPath(path);
                    sb.AppendLine(SkeletonRow(Path.GetFileNameWithoutExtension(path) + " (avatar)", src, sa, smi.humanDescription));
                    Object.DestroyImmediate(src);
                }

                sb.AppendLine("\n## Correspondance des os (Voyageur | Marche_B)\n");
                var walkMi = (ModelImporter)AssetImporter.GetAtPath($"{ClipDir}/Marche_B.fbx");
                foreach (var h in dmi.humanDescription.human.OrderBy(h => h.humanName))
                {
                    var o = walkMi.humanDescription.human.FirstOrDefault(x => x.humanName == h.humanName);
                    sb.AppendLine($"- {h.humanName} : {h.boneName} | {(string.IsNullOrEmpty(o.boneName) ? "—" : o.boneName)}");
                }
                foreach (var o in walkMi.humanDescription.human.Where(o => dmi.humanDescription.human.All(h => h.humanName != o.humanName)))
                    sb.AppendLine($"- {o.humanName} : — | {o.boneName}");

                sb.AppendLine("\n## Pose jouée, capture d'origine → voyageur\n");
                sb.AppendLine("Buste : angle hanches→cou avec la verticale (+ = penché en avant ; marche naturelle 2 à 8°). Genou d'appui : flexion mini (5 à 20°). " +
                              "Genou en l'air : flexion maxi (55 à 70° en marche). Hanches : hauteur / hauteur debout (0,95 à 1,0 en marche). " +
                              "Bras : balancier avant/arrière du bras (amplitude, 25 à 45° en marche). Bras écart : décollement latéral moyen du bras. Pas : écart maxi des pieds / longueur de jambe.\n");
                if (!AnimationMode.InAnimationMode()) AnimationMode.StartAnimationMode();
                sb.AppendLine("| Clip | côté | buste moy | buste min/max | genou appui | genou maxi | hanches | bras ampl. | bras écart | coude moy | pas | pied le plus bas (cm) |");
                sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
                foreach (var path in clips)
                {
                    string name = Path.GetFileNameWithoutExtension(path);
                    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
                    if (clip == null) continue;
                    var src = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    var sa = src.GetComponent<Animator>() ?? src.AddComponent<Animator>();
                    sa.avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                    sb.AppendLine(Measure(name, "capture", sa, clip));
                    Object.DestroyImmediate(src);
                    sb.AppendLine(Measure(name, "voyageur", da, clip));
                    sb.AppendLine($"| | infos | {clip.length:0.00} s | vitesse clip {clip.averageSpeed.magnitude:0.00} m/s | rotation {clip.averageAngularSpeed * Mathf.Rad2Deg:0} °/s | boucle {clip.isLooping} | | | | | | |");
                }
                sb.AppendLine("\n## Clip Pivot : cap du corps dans la capture (courbes RootQ)\n");
                var pivot = AssetDatabase.LoadAllAssetsAtPath($"{ClipDir}/Pivot.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
                if (pivot != null) sb.AppendLine(RootYawTrack(pivot));
            }
            finally { if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode(); Object.DestroyImmediate(dst); }
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, sb.ToString());
            return sb.ToString();
        }

        // ------------------------------------------------------------------ mesures
        static Vector3 B(Animator a, HumanBodyBones b) { var t = a.GetBoneTransform(b); return t ? t.position : Vector3.zero; }

        /// <summary>Avant du corps déduit des hanches (indépendant de l'orientation de l'objet racine du fichier).</summary>
        static Vector3 BodyFwd(Animator a)
        {
            Vector3 r = B(a, HumanBodyBones.RightUpperLeg) - B(a, HumanBodyBones.LeftUpperLeg); r.y = 0;
            return r.sqrMagnitude < 1e-6f ? a.transform.forward : Vector3.Cross(r.normalized, Vector3.up);
        }

        static float Pitch(Vector3 v, Animator a)
        {
            // angle dans le plan sagittal entre v et la verticale, + vers l'avant
            Vector3 f = BodyFwd(a), u = Vector3.up;
            float y = Vector3.Dot(v, u), z = Vector3.Dot(v, f);
            return Mathf.Atan2(z, y) * Mathf.Rad2Deg;
        }

        static float Flex(Vector3 a, Vector3 b, Vector3 c) => 180f - Vector3.Angle(a - b, c - b);

        static string RestRow(string label, Animator a)
        {
            if (a == null || !a.isHuman) return $"| {label} | (pas humanoïde) | | | | | | |";
            return Row(label, a, a.transform);
        }

        static string Row(string label, Animator a, Transform root)
        {
            Vector3 lua = B(a, HumanBodyBones.LeftUpperArm), lla = B(a, HumanBodyBones.LeftLowerArm), lh = B(a, HumanBodyBones.LeftHand);
            Vector3 rua = B(a, HumanBodyBones.RightUpperArm), rla = B(a, HumanBodyBones.RightLowerArm);
            float armL = Mathf.Asin(Mathf.Clamp((lua.y - lla.y) / Mathf.Max(1e-4f, (lla - lua).magnitude), -1, 1)) * Mathf.Rad2Deg;
            float armR = Mathf.Asin(Mathf.Clamp((rua.y - rla.y) / Mathf.Max(1e-4f, (rla - rua).magnitude), -1, 1)) * Mathf.Rad2Deg;
            Vector3 hips = B(a, HumanBodyBones.Hips), neck = B(a, HumanBodyBones.Neck), head = B(a, HumanBodyBones.Head);
            Vector3 lk = B(a, HumanBodyBones.LeftLowerLeg), rk = B(a, HumanBodyBones.RightLowerLeg);
            Vector3 lul = B(a, HumanBodyBones.LeftUpperLeg), rul = B(a, HumanBodyBones.RightUpperLeg);
            float legSpread = Vector3.Angle(lk - lul, Vector3.down) + Vector3.Angle(rk - rul, Vector3.down);
            float footY = Mathf.Min(B(a, HumanBodyBones.LeftFoot).y, B(a, HumanBodyBones.RightFoot).y);
            return $"| {label} | {armL:0}° | {armR:0}° | {Flex(lua, lla, lh):0}° | {Pitch(neck - hips, a):0.0}° | {Pitch(head - neck, a):0.0}° | {legSpread:0}° | {hips.y - footY:0.00} (cheville) |";
        }

        /// <summary>Pose de référence que l'avatar a enregistrée (humanDescription.skeleton), appliquée à une copie.</summary>
        static string SkeletonRow(string label, GameObject go, Animator a, HumanDescription hd)
        {
            if (a == null || !a.isHuman || hd.skeleton == null || hd.skeleton.Length == 0) return $"| {label} | (pas de squelette) | | | | | | |";
            var copy = Object.Instantiate(go);
            try
            {
                var ca = copy.GetComponent<Animator>();
                ca.avatar = a.avatar; ca.Rebind();   // AVANT d'appliquer la pose : Rebind remet la pose du fichier
                var all = copy.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                foreach (var s in hd.skeleton)
                    if (all.TryGetValue(s.name, out var t)) { t.localPosition = s.position; t.localRotation = s.rotation; }
                return Row(label, ca, copy.transform);
            }
            finally { Object.DestroyImmediate(copy); }
        }

        static string Measure(string clipName, string side, Animator a, AnimationClip clip)
        {
            var root = a.transform;
            a.Rebind();
            a.applyRootMotion = false;
            // hauteur debout de référence : pose de l'avatar au repos
            float legLen = (B(a, HumanBodyBones.LeftUpperLeg) - B(a, HumanBodyBones.LeftLowerLeg)).magnitude + (B(a, HumanBodyBones.LeftLowerLeg) - B(a, HumanBodyBones.LeftFoot)).magnitude;
            float restHips = legLen;
            int n = 60;
            var trunk = new float[n]; float kneeMin = 999, kneeMax = -999, hipsSum = 0, armMin = 999, armMax = -999, armLat = 0, elbow = 0, step = 0, lowFoot = 999;
            float kneeMinL = 999, kneeMinR = 999;
            for (int i = 0; i < n; i++)
            {
                AnimationMode.BeginSampling();
                AnimationMode.SampleAnimationClip(a.gameObject, clip, clip.length * i / n);
                AnimationMode.EndSampling();
                Vector3 hips = B(a, HumanBodyBones.Hips), neck = B(a, HumanBodyBones.Neck);
                trunk[i] = Pitch(neck - hips, a);
                float kl = Flex(B(a, HumanBodyBones.LeftUpperLeg), B(a, HumanBodyBones.LeftLowerLeg), B(a, HumanBodyBones.LeftFoot));
                float kr = Flex(B(a, HumanBodyBones.RightUpperLeg), B(a, HumanBodyBones.RightLowerLeg), B(a, HumanBodyBones.RightFoot));
                kneeMinL = Mathf.Min(kneeMinL, kl); kneeMinR = Mathf.Min(kneeMinR, kr);
                kneeMax = Mathf.Max(kneeMax, Mathf.Max(kl, kr));
                hipsSum += (hips.y - root.position.y) / restHips;
                Vector3 ua = B(a, HumanBodyBones.LeftUpperArm), la = B(a, HumanBodyBones.LeftLowerArm), h = B(a, HumanBodyBones.LeftHand);
                float swing = Pitch(-(la - ua), a);     // bras pendant : 0 ; vers l'avant : +
                armMin = Mathf.Min(armMin, swing); armMax = Mathf.Max(armMax, swing);
                Vector3 d = (la - ua).normalized;
                armLat += Mathf.Asin(Mathf.Clamp(Mathf.Abs(Vector3.Dot(d, Vector3.Cross(Vector3.up, BodyFwd(a)))), 0, 1)) * Mathf.Rad2Deg;
                elbow += Flex(ua, la, h);
                Vector3 lf = B(a, HumanBodyBones.LeftFoot), rf = B(a, HumanBodyBones.RightFoot);
                step = Mathf.Max(step, Mathf.Abs(Vector3.Dot(lf - rf, BodyFwd(a))) / Mathf.Max(0.1f, legLen));
                lowFoot = Mathf.Min(lowFoot, Mathf.Min(lf.y, rf.y) - root.position.y);
                hipsSum += (hips.y - Mathf.Min(lf.y, rf.y)) / restHips - (hips.y - root.position.y) / restHips;
            }
            kneeMin = Mathf.Max(kneeMinL, kneeMinR);
            return $"| {clipName} | {side} | {trunk.Average():0.0}° | {trunk.Min():0}/{trunk.Max():0}° | G {kneeMinL:0}° D {kneeMinR:0}° | {kneeMax:0}° | {hipsSum / n:0.00} | {armMax - armMin:0}° ({armMin:0}/{armMax:0}) | {armLat / n:0}° | {elbow / n:0}° | {step:0.00} | {lowFoot * 100:0.0} |";
        }

        static string RootYawTrack(AnimationClip clip)
        {
            var bindings = AnimationUtility.GetCurveBindings(clip);
            AnimationCurve C(string prop) { var b = bindings.FirstOrDefault(x => x.propertyName == prop); return b.propertyName == null ? null : AnimationUtility.GetEditorCurve(clip, b); }
            var qx = C("RootQ.x"); var qy = C("RootQ.y"); var qz = C("RootQ.z"); var qw = C("RootQ.w");
            var tx = C("RootT.x"); var tz = C("RootT.z");
            if (qy == null) return "(pas de courbes RootQ)";
            var sb = new StringBuilder("| t (s) | cap (°) | position (x, z) |\n|---|---|---|\n");
            for (float t = 0; t <= clip.length + 1e-3f; t += 0.25f)
            {
                var q = new Quaternion(qx.Evaluate(t), qy.Evaluate(t), qz.Evaluate(t), qw.Evaluate(t));
                Vector3 f = q * Vector3.forward;
                sb.AppendLine($"| {t:0.00} | {Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg:0} | ({tx?.Evaluate(t):0.00}, {tz?.Evaluate(t):0.00}) |");
            }
            return sb.ToString();
        }
    }
}
