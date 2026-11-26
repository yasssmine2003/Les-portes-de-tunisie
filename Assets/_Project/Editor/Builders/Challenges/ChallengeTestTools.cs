using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Outils de la Phase 1 : test automatisé des défis, effacement de la sauvegarde, et une chaîne complète
    /// « reconstruire puis tout tester » lançable en ligne de commande (rapports dans Temp/, puis fermeture d'Unity) :
    /// Unity.exe -projectPath … -executeMethod PortesDeTunisie.EditorTools.ChallengeTestTools.RunAllFromCommandLine
    /// Tous les tests jouent sur une sauvegarde vierge en mémoire : la partie du joueur n'est jamais touchée.
    /// </summary>
    [InitializeOnLoad]
    public static class ChallengeTestTools
    {
        const string QueueKey = "PDT.AutoQueue";
        static string ReportPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "AutoRun.txt"));

        static ChallengeTestTools()
        {
            EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Next; };
            // reprise après rechargement du domaine (sortie du mode Play)
            if (!string.IsNullOrEmpty(SessionState.GetString(QueueKey, "")) && !EditorApplication.isPlayingOrWillChangePlaymode)
                EditorApplication.delayCall += Next;
        }

        /// <summary>Prépare une partie de test : sauvegarde vierge en mémoire, rien n'est écrit sur disque.</summary>
        public static void UseEphemeralSave()
        {
            SessionState.SetBool(SaveSystem.EphemeralFlag, true);
            SessionState.SetBool(PortesDeTunisie.DevTools.TestFocusGuard.Flag, true); // le test tourne même sans le focus
        }

        [MenuItem("Tools/Portes de Tunisie/Test Challenges (Phase 1)", priority = 25)]
        public static void StartChallengePlaytest()
        {
            if (EditorSceneManager.GetActiveScene().path != MedinaStreetBuilder.ScenePath)
                EditorSceneManager.OpenScene(MedinaStreetBuilder.ScenePath);
            UseEphemeralSave();
            SessionState.SetBool(PortesDeTunisie.DevTools.ChallengePlaytestDriver.Flag, true);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Tools/Portes de Tunisie/Test Maps (Phase 2)", priority = 26)]
        public static void StartMapPlaytest()
        {
            if (EditorSceneManager.GetActiveScene().path != MedinaStreetBuilder.ScenePath)
                EditorSceneManager.OpenScene(MedinaStreetBuilder.ScenePath);
            UseEphemeralSave();
            SessionState.SetBool(PortesDeTunisie.DevTools.MapPlaytestDriver.Flag, true);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Tools/Portes de Tunisie/Test du voyage Médina → Sidi Bou Saïd", priority = 27)]
        public static void StartJourneyPlaytest()
        {
            if (EditorSceneManager.GetActiveScene().path != MedinaStreetBuilder.ScenePath)
                EditorSceneManager.OpenScene(MedinaStreetBuilder.ScenePath);
            UseEphemeralSave();
            SessionState.SetBool(PortesDeTunisie.DevTools.JourneyPlaytestDriver.Flag, true);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Tools/Portes de Tunisie/Effacer la sauvegarde", priority = 40)]
        public static void DeleteSave()
        {
            if (!EditorUtility.DisplayDialog("Effacer la sauvegarde", $"Supprimer la progression ?\n{SaveSystem.FilePath}", "Effacer", "Annuler")) return;
            SaveSystem.DeleteSave();
            Debug.Log("[Save] Sauvegarde effacée.");
        }

        [MenuItem("Tools/Portes de Tunisie/Ouvrir le dossier de sauvegarde", priority = 41)]
        public static void RevealSave() => EditorUtility.RevealInFinder(Application.persistentDataPath);

        // ---------------------------------------------------------------- chaîne automatique
        /// <summary>Reconstruit la médina, joue le test des défis puis les tests existants (non-régression), et quitte.</summary>
        public static void RunAllFromCommandLine()
        {
            File.WriteAllText(ReportPath, $"AutoRun started {System.DateTime.Now}\n");
            SessionState.SetString(QueueKey, "build;challenges;maps;playtest;hall;routes;quit");
            Next();
        }

        /// <summary>Même chaîne sans reconstruction (scène déjà à jour).</summary>
        public static void RunTestsFromCommandLine()
        {
            File.WriteAllText(ReportPath, $"AutoRun (tests only) started {System.DateTime.Now}\n");
            SessionState.SetString(QueueKey, "challenges;maps;playtest;hall;routes;quit");
            Next();
        }

        static void Next()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) { EditorApplication.delayCall += Next; return; }
            string q = SessionState.GetString(QueueKey, "");
            if (string.IsNullOrEmpty(q)) return;
            int i = q.IndexOf(';');
            string step = i < 0 ? q : q.Substring(0, i);
            SessionState.SetString(QueueKey, i < 0 ? "" : q.Substring(i + 1));
            File.AppendAllText(ReportPath, $"{System.DateTime.Now:HH:mm:ss}  {step}\n");
            try
            {
                switch (step)
                {
                    case "build": MedinaStreetBuilder.Build(false); EditorApplication.delayCall += Next; break;
                    case "challenges": StartChallengePlaytest(); break;
                    case "maps": StartMapPlaytest(); break;
                    case "playtest": UseEphemeralSave(); MedinaReviewTools.StartPlaytest(); break;
                    case "hall": UseEphemeralSave(); MedinaReviewTools.StartZitounaHallTest(); break;
                    case "routes": UseEphemeralSave(); MedinaReviewTools.StartAccessibilityTest(); break;
                    case "quit": File.AppendAllText(ReportPath, "done\n"); EditorApplication.Exit(0); break;
                    default: EditorApplication.delayCall += Next; break;
                }
            }
            catch (System.Exception e)
            {
                File.AppendAllText(ReportPath, $"FAILED {step}: {e}\n");
                EditorApplication.delayCall += Next;
            }
        }
    }
}
