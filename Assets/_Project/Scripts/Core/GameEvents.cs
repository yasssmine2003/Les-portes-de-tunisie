using System;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Bus d'événements C# qui découple les systèmes : un défi réussi prévient le carnet, la jauge,
    /// la carte et (plus tard) la porte, sans qu'aucun ne connaisse les autres.
    /// Chaque événement a une méthode Raise… pour qu'on ne puisse l'invoquer que depuis ici.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Changement d'état d'un défi (Verrouillé → Disponible → En cours → Réussi).</summary>
        public static event Action<ChallengeData, ChallengeState> ChallengeStateChanged;
        /// <summary>Défi réussi : données, étoiles obtenues (1 à 3), temps en secondes.</summary>
        public static event Action<ChallengeData, int, float> ChallengeCompleted;
        /// <summary>Erreur pendant un défi (jamais punitive : sert aux indices automatiques).</summary>
        public static event Action<ChallengeData, int> ChallengeFailed;
        /// <summary>Un indice a été donné (niveau 1 à 3).</summary>
        public static event Action<ChallengeData, int> HintGiven;
        /// <summary>Un fragment de porte (motif de clous) rejoint la collection.</summary>
        public static event Action<DoorPatternData> FragmentEarned;
        /// <summary>Une carte patrimoine rejoint la collection.</summary>
        public static event Action<HeritageCardData> HeritageCardUnlocked;
        /// <summary>La jauge « Mémoire de la Médina » change (0 à 1).</summary>
        public static event Action<float> MemoryChanged;
        /// <summary>Un drapeau narratif est posé (ex. « bey.intro » quand le Bey a confié les défis).</summary>
        public static event Action<string> FlagSet;
        /// <summary>Un secret d'exploration (khamsa cachée…) est trouvé.</summary>
        public static event Action<string> SecretFound;

        public static void RaiseChallengeStateChanged(ChallengeData c, ChallengeState s) => ChallengeStateChanged?.Invoke(c, s);
        public static void RaiseChallengeCompleted(ChallengeData c, int stars, float time) => ChallengeCompleted?.Invoke(c, stars, time);
        public static void RaiseChallengeFailed(ChallengeData c, int failures) => ChallengeFailed?.Invoke(c, failures);
        public static void RaiseHintGiven(ChallengeData c, int level) => HintGiven?.Invoke(c, level);
        public static void RaiseFragmentEarned(DoorPatternData p) => FragmentEarned?.Invoke(p);
        public static void RaiseHeritageCardUnlocked(HeritageCardData c) => HeritageCardUnlocked?.Invoke(c);
        public static void RaiseMemoryChanged(float v) => MemoryChanged?.Invoke(v);
        public static void RaiseFlagSet(string f) => FlagSet?.Invoke(f);
        public static void RaiseSecretFound(string id) => SecretFound?.Invoke(id);

        // Domain reload désactivé : on vide les abonnements à chaque entrée en Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ChallengeStateChanged = null; ChallengeCompleted = null; ChallengeFailed = null; HintGiven = null;
            FragmentEarned = null; HeritageCardUnlocked = null; MemoryChanged = null; FlagSet = null; SecretFound = null;
        }
    }
}
