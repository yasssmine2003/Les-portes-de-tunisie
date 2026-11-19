#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortesDeTunisie.DevTools
{
    /// <summary>
    /// Éditeur uniquement, pour les tests automatisés : le jeu continue de tourner et de recevoir le clavier virtuel
    /// même quand la fenêtre d'Unity n'a pas le focus (sinon l'Input System ignore les appareils en arrière-plan).
    /// Activé par les outils de test (ChallengeTestTools.UseEphemeralSave). On modifie deux champs des réglages
    /// courants (jamais l'objet lui-même) et on remet leurs valeurs d'origine à la sortie du mode Play.
    /// </summary>
    public static class TestFocusGuard
    {
        public const string Flag = "PDT.TestFocusGuard";
        static InputSettings.BackgroundBehavior _bg;
        static InputSettings.EditorInputBehaviorInPlayMode _editor;
        static bool _active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            UnityEditor.SessionState.SetBool(Flag, false);
            Application.runInBackground = true;
            var s = InputSystem.settings;
            if (s == null) return;
            _bg = s.backgroundBehavior; _editor = s.editorInputBehaviorInPlayMode; _active = true;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            UnityEditor.EditorApplication.playModeStateChanged += Restore;
        }

        static void Restore(UnityEditor.PlayModeStateChange change)
        {
            if (change != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;
            UnityEditor.EditorApplication.playModeStateChanged -= Restore;
            var s = InputSystem.settings;
            if (_active && s != null) { s.backgroundBehavior = _bg; s.editorInputBehaviorInPlayMode = _editor; }
            _active = false;
        }
    }
}
#endif
