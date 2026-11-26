using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Global gameplay state shared by systems that must not know each other directly.
    /// UI screens "lock" gameplay (movement, interaction) while they are open; locks are counted
    /// so overlapping screens never unlock each other by accident.
    /// </summary>
    public static class GameState
    {
        static int _locks;
        public static bool GameplayLocked => _locks > 0;

        /// <summary>Image où le verrou a changé pour la dernière fois : une même touche (Échap) ne doit pas fermer un écran
        /// puis en ouvrir un autre dans la même image.</summary>
        public static int LastChangeFrame { get; private set; } = -1;
        public static bool ChangedThisFrame => LastChangeFrame == Time.frameCount;

        public static void Lock() { _locks++; LastChangeFrame = Time.frameCount; }
        public static void Unlock() { _locks = Mathf.Max(0, _locks - 1); LastChangeFrame = Time.frameCount; }
        /// <summary>Après un changement de scène : tous les écrans qui tenaient un verrou ont été détruits avec l'ancienne scène.</summary>
        public static void ResetLocks() { _locks = 0; LastChangeFrame = Time.frameCount; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _locks = 0; LastChangeFrame = -1; }
    }
}
