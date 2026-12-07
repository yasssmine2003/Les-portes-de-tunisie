using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Animations du personnage réaliste : import des clips de capture (CMU, Humanoid, sur place), contrôleur d'animation
    /// (attente / marche / course accordées à la vitesse réelle), et installation sur le joueur (P_Player_Voyageur) :
    /// l'ancienne silhouette en primitives est remplacée par le modèle réaliste animé. Le Bey (P_Player_Bey) n'est pas touché.
    /// </summary>
    public static class CharacterAnimationSetup
    {
        const string ClipDir = "Assets/_Project/Art/Animations/CMU";
        const string ControllerPath = "Assets/_Project/Art/Animations/AC_Humain.controller";
        const string PlayerPrefab = "Assets/_Project/Prefabs/Characters/P_Player_Voyageur.prefab";
        /// <summary>Clips de locomotion retenus (voir le diagnostic : Screenshots/Deplacement/diag_animation.md).</summary>
        public static string WalkClip = "Marche_B", RunClip = "Course";

        public static string ImportClips()
        {
            var sb = new StringBuilder();
            var info = MiniJsonRead($"{ClipDir}/mocap_clips.json");
            foreach (var path in Directory.GetFiles(ClipDir, "*.fbx").Select(p => p.Replace('\\', '/')))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                bool loop = info.TryGetValue(name, out var d) && d.TryGetValue("loop", out var l) && l is bool b && b;
                var mi = (ModelImporter)AssetImporter.GetAtPath(path);
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = true;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.SaveAndReimport();   // crée l'avatar avant de régler les clips
                // pose de référence = 1re image du fichier (le T de cgspeed), pas celle mémorisée par un import précédent
                sb.Append(AvatarTPose.Enforce(path, fromFile: true));
                mi = (ModelImporter)AssetImporter.GetAtPath(path);
                bool tFrame = d != null && d.TryGetValue("tpose_frame", out var tf) && tf is bool tb && tb;
                var clips = mi.defaultClipAnimations;
                foreach (var c in clips)
                {
                    c.name = name;
                    if (tFrame) c.firstFrame += 1;   // l'image du T sert à l'avatar, pas au clip
                    c.loopTime = loop; c.loopPose = loop;
                    // sur place : le contrôleur scripté déplace le personnage, l'animation ne fait que l'animer
                    c.lockRootRotation = true; c.keepOriginalOrientation = false;
                    c.lockRootHeightY = true; c.keepOriginalPositionY = false; c.heightFromFeet = true;
                    c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = false;
                }
                mi.clipAnimations = clips;
                mi.SaveAndReimport();
                var av = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
                sb.AppendLine($"{name} : avatar {(av != null && av.isValid && av.isHuman ? "humanoïde OK" : "INVALIDE")}, clip {(clip ? $"{clip.length:0.00} s, boucle {clip.isLooping}" : "absent")}");
            }
            return sb.ToString();
        }

        static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{ClipDir}/{name}.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));

        /// <summary>Vitesse naturelle (m/s) d'un clip pour un personnage dont les hanches sont à <paramref name="hips"/> m.</summary>
        static float Native(string name, float hips)
        {
            var info = MiniJsonRead($"{ClipDir}/mocap_clips.json");
            return info.TryGetValue(name, out var d) ? System.Convert.ToSingle(d["speed_per_hip_height"]) * hips : 1f;
        }

        public static string BuildController(float hips, out float walkN, out float runN)
        {
            walkN = Native(WalkClip, hips); runN = Native(RunClip, hips);
            AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter(new AnimatorControllerParameter { name = "MotionScale", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            ac.AddParameter("Moving", AnimatorControllerParameterType.Bool);
            var layers = ac.layers; layers[0].iKPass = true; ac.layers = layers;
            var sm = ac.layers[0].stateMachine;
            // Attente et locomotion séparées : dans un même arbre, Unity synchronise leurs durées (5 s contre 1 s) et la
            // marche était jouée au ralenti pendant tout le démarrage et l'arrêt.
            var idle = sm.AddState("Attente");
            idle.motion = Clip("Attente"); idle.iKOnFeet = true; idle.writeDefaultValues = true;
            var tree = new BlendTree { name = "Locomotion", blendParameter = "Speed", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(tree, ac);
            tree.AddChild(Clip(WalkClip), walkN);
            tree.AddChild(Clip(RunClip), runN);
            var st = sm.AddState("Locomotion");
            st.motion = tree; st.speedParameter = "MotionScale"; st.speedParameterActive = true;
            st.iKOnFeet = true;   // fidélité des pieds au reciblage
            sm.defaultState = idle;
            // départ : le premier pas part tout de suite (fondu court) ; arrêt : un peu plus long, le pied finit de se poser
            var go = idle.AddTransition(st); go.hasExitTime = false; go.duration = 0.15f; go.hasFixedDuration = true;
            go.interruptionSource = TransitionInterruptionSource.Destination;
            go.AddCondition(AnimatorConditionMode.If, 0, "Moving");
            var stop = st.AddTransition(idle); stop.hasExitTime = false; stop.duration = 0.28f; stop.hasFixedDuration = true;
            stop.interruptionSource = TransitionInterruptionSource.Destination;
            stop.AddCondition(AnimatorConditionMode.IfNot, 0, "Moving");
            AssetDatabase.SaveAssets();
            return $"Contrôleur {ControllerPath} : attente / locomotion ({WalkClip}, {RunClip}), marche naturelle {walkN:0.00} m/s, course {runN:0.00} m/s (hanches {hips:0.00} m)";
        }

        /// <summary>Remplace la silhouette provisoire du voyageur par le modèle réaliste animé.</summary>
        public static string InstallOnPlayer()
        {
            var sb = new StringBuilder();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{RealisticCharacterImporter.PrefabDir}/P_Voyageur_Realiste.prefab");
            if (model == null) return "P_Voyageur_Realiste absent (lancer charimport Voyageur)";
            // hauteur des hanches du modèle (au repos)
            var probe = (GameObject)PrefabUtility.InstantiatePrefab(model);
            var pa = probe.GetComponent<Animator>();
            float hips = pa != null && pa.isHuman ? pa.GetBoneTransform(HumanBodyBones.Hips).position.y - probe.transform.position.y : 0.95f;
            float height = probe.GetComponentsInChildren<Renderer>().Select(r => r.bounds.max.y).DefaultIfEmpty(1.75f).Max();
            Object.DestroyImmediate(probe);
            sb.AppendLine(BuildController(hips, out float walkN, out float runN));

            var root = PrefabUtility.LoadPrefabContents(PlayerPrefab);
            try
            {
                var oldVisual = root.transform.Find("Visual");
                if (oldVisual) Object.DestroyImmediate(oldVisual.gameObject);
                var old = root.transform.Find("Modele");
                if (old) Object.DestroyImmediate(old.gameObject);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                inst.name = "Modele";
                inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
                var anim = inst.GetComponent<Animator>() ?? inst.AddComponent<Animator>();
                anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var loco = inst.GetComponent<HumanoidLocomotion>() ?? inst.AddComponent<HumanoidLocomotion>();
                loco.motor = root.GetComponent<PlayerMotor>();
                loco.poses = root.GetComponent<PlayerProceduralAnimator>();
                loco.walkNativeSpeed = walkN; loco.runNativeSpeed = runN;
                // marche réaliste : la vitesse de marche est celle d'un pas naturel légèrement allongé
                var motor = root.GetComponent<PlayerMotor>();
                motor.walkSpeed = 1.35f; motor.hurrySpeed = 2.9f;   // pas naturel (cadence ×1,1 du clip) ; course franche sans emballement
                var cc = root.GetComponent<CharacterController>();
                cc.height = Mathf.Clamp(height + 0.02f, 1.6f, 1.95f); cc.center = new Vector3(0, cc.height / 2f + 0.01f, 0);
                // cible de caméra à hauteur de poitrine
                var ct = root.transform.Find("CameraTarget");
                if (ct) ct.localPosition = new Vector3(0, hips + 0.38f, 0);
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefab);
                sb.AppendLine($"Joueur équipé : modèle réaliste, hauteur {height:0.00} m, capsule {cc.height:0.00} m, marche {motor.walkSpeed} m/s (cadence ×{motor.walkSpeed / walkN:0.00}), course {motor.hurrySpeed} m/s (×{motor.hurrySpeed / runN:0.00})");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            return sb.ToString();
        }

        static System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, object>> MiniJsonRead(string path)
        {
            var o = (System.Collections.Generic.Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(path));
            return o.ToDictionary(kv => kv.Key, kv => (System.Collections.Generic.Dictionary<string, object>)kv.Value);
        }
    }
}
