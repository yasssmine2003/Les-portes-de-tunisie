using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Pose la musique de la médina dans la scène, sans toucher au décor : un objet « MedinaAudio » sous Gameplay/Runtime (MedinaAudioManager).
    /// Pas d'ambiances de fond : la médina ne garde que les sons des défis et des découvertes.
    /// Idempotent : relancer remplace seulement « MedinaAudio » ; le volume réglé dans l'inspecteur et une musique
    /// assignée à la main sont conservés. Appelé aussi par MedinaGameplayInstaller.
    /// </summary>
    public static class MedinaAudioInstaller
    {
        public const string MusicFolder = "Assets/_Project/Art/Audio/Medina/Musique";
        public const string MusicName = "Medina_Malouf_Background";
        const string NodeName = "MedinaAudio";

        [MenuItem("Tools/Portes de Tunisie/Médina : musique", priority = 29)]
        public static void InstallMenu() => Debug.Log(InstallInMedinaScene());

        /// <summary>Ouvre la scène de la médina si besoin, installe, enregistre.</summary>
        public static string InstallInMedinaScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "[MedinaAudio] Quitter le mode Play avant d'installer (la scène ne peut pas être enregistrée en jeu).";
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != MedinaStreetBuilder.ScenePath) scene = EditorSceneManager.OpenScene(MedinaStreetBuilder.ScenePath);
            var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "MEDINA_01_MainStreet");
            var rt = root != null ? root.transform.Find("Gameplay/Runtime") : null;
            if (rt == null) return "[MedinaAudio] Gameplay/Runtime introuvable : lancer d'abord l'installation du gameplay.";
            string report = Install(root.transform, rt);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return report;
        }

        public static string Install(Transform root, Transform runtime)
        {
            var log = new StringBuilder("[MedinaAudio]\n");
            MedinaAssetUtil.EnsureFolder(MusicFolder);

            // garder les réglages de la version précédente
            var old = runtime.Find(NodeName);
            var prev = old != null ? old.GetComponent<MedinaAudioManager>() : null;
            float? musicVol = prev ? prev.musicVolume : (float?)null;
            AudioClip prevMusic = prev ? prev.music : null;
            if (old) Object.DestroyImmediate(old.gameObject);

            var go = new GameObject(NodeName); go.transform.SetParent(runtime, false);
            var m = go.AddComponent<MedinaAudioManager>();
            if (musicVol.HasValue) m.musicVolume = musicVol.Value;

            m.music = FindMusic() ?? prevMusic;
            if (m.music != null) { ConfigureMusicImport(m.music); log.AppendLine($"  musique : {AssetDatabase.GetAssetPath(m.music)}"); }
            else log.AppendLine($"  musique : aucune pour l'instant (déposer {MusicName}.wav dans {MusicFolder} puis relancer)");

            return log.ToString();
        }

        static AudioClip FindMusic()
        {
            var guid = AssetDatabase.FindAssets($"{MusicName} t:AudioClip", new[] { MusicFolder }).FirstOrDefault();
            return guid != null ? AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)) : null;
        }

        /// <summary>Morceau long : lu en flux (pas de gros clip décompressé en mémoire), Vorbis de bonne qualité.</summary>
        static void ConfigureMusicImport(AudioClip clip)
        {
            var imp = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)) as AudioImporter;
            if (imp == null) return;
            var s = imp.defaultSampleSettings;
            if (s.loadType == AudioClipLoadType.Streaming && s.compressionFormat == AudioCompressionFormat.Vorbis) return;
            s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.7f;
            imp.defaultSampleSettings = s;
            imp.SaveAndReimport();
        }
    }
}
