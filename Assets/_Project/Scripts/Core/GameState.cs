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

        public static void Lock() => _locks++;
        public static void Unlock() => _locks = Mathf.Max(0, _locks - 1);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _locks = 0;
    }
}
