using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Cœur du système de défis d'une région : états (Verrouillé / Disponible / En cours / Réussi), chronomètre,
    /// indices, étoiles, récompenses (fragments de porte, cartes patrimoine), drapeaux narratifs, secrets,
    /// et la jauge « Mémoire de la Médina ». Tout est persistant (SaveSystem) et annoncé par GameEvents.
    /// Ne connaît aucune mécanique de défi : celles-ci passent par Begin / Fail / UseHint / Complete.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public class ChallengeManager : MonoBehaviour
    {
        public static ChallengeManager Instance { get; private set; }

        [Tooltip("Nom affiché de la région (jauge, carnet).")]
        public string regionName = "Médina";
        [Tooltip("Titre de la jauge de mémoire en haut de l'écran.")]
        public string gaugeLabel = "MÉMOIRE DE LA MÉDINA";
        public List<ChallengeData> challenges = new();
        [Tooltip("Tous les motifs et cartes existants (pour retrouver ceux de la sauvegarde par leur id).")]
        public List<DoorPatternData> fragmentCatalogue = new();
        public List<HeritageCardData> cardCatalogue = new();
        [Tooltip("Nombre de secrets d'exploration (khamsas cachées) de la région.")]
        public int secretsTotal = 5;

        [Header("Poids de la jauge Mémoire (somme = 1)")]
        [Range(0, 1)] public float weightChallenges = 0.7f;
        [Range(0, 1)] public float weightDiscoveries = 0.2f;
        [Range(0, 1)] public float weightSecrets = 0.1f;

        public ChallengeData Active { get; private set; }
        float _startTime;

        public IEnumerable<ChallengeData> Ordered => challenges.Where(c => c != null).OrderBy(c => c.order);

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            // un défi interrompu (fermeture du jeu) redevient simplement disponible
            foreach (var c in challenges)
            {
                if (c == null) continue;
                var r = SaveSystem.Challenge(c.id);
                if (r.state == ChallengeState.InProgress) r.state = r.stars > 0 ? ChallengeState.Completed : ChallengeState.Available;
            }
            RefreshAvailability(false);
            DiscoveryJournal.Discovered += OnDiscovered;
        }

        void Start() => GameEvents.RaiseMemoryChanged(Memory);

        void OnDestroy()
        {
            DiscoveryJournal.Discovered -= OnDiscovered;
            if (Instance == this) Instance = null;
        }

        void OnDiscovered(DiscoveryData d) => GameEvents.RaiseMemoryChanged(Memory);

        // ---------------------------------------------------------------- lecture
        public ChallengeRecord Record(ChallengeData c) => SaveSystem.Challenge(c.id);
        public ChallengeState State(ChallengeData c) => c == null ? ChallengeState.Locked : Record(c).state;
        public int Stars(ChallengeData c) => c == null ? 0 : Record(c).stars;
        public bool CanStart(ChallengeData c) => Active == null && (State(c) == ChallengeState.Available || State(c) == ChallengeState.Completed);
        public float Elapsed => Active != null ? Time.unscaledTime - _startTime : 0f;
        public int CompletedCount => challenges.Count(c => c != null && State(c) == ChallengeState.Completed);
        public int TotalStars => challenges.Where(c => c != null).Sum(Stars);

        public bool HasFragment(DoorPatternData p) => p != null && SaveSystem.Data.fragments.Contains(p.id);
        public bool HasCard(HeritageCardData h) => h != null && SaveSystem.Data.heritageCards.Contains(h.id);
        public IEnumerable<DoorPatternData> OwnedFragments => fragmentCatalogue.Where(HasFragment);
        public IEnumerable<HeritageCardData> OwnedCards => cardCatalogue.Where(HasCard);
        /// <summary>Fragments attendus dans la région (un par défi).</summary>
        public IEnumerable<DoorPatternData> RegionFragments => Ordered.Select(c => c.fragment).Where(f => f != null);
        public bool AllFragmentsCollected => RegionFragments.All(HasFragment);

        /// <summary>Jauge « Mémoire » de 0 à 1 : défis réussis, découvertes lues, secrets trouvés.</summary>
        public float Memory
        {
            get
            {
                int total = challenges.Count(c => c != null);
                float ch = total > 0 ? CompletedCount / (float)total : 0f;
                var journal = DiscoveryJournal.Instance;
                int dTotal = journal != null ? journal.catalogue.Count : 0;
                float di = dTotal > 0 ? Mathf.Clamp01(journal.Entries.Count / (float)dTotal) : 0f;
                float se = secretsTotal > 0 ? Mathf.Clamp01(SaveSystem.Data.secrets.Count / (float)secretsTotal) : 0f;
                return Mathf.Clamp01(ch * weightChallenges + di * weightDiscoveries + se * weightSecrets);
            }
        }

        // ---------------------------------------------------------------- déblocage
        bool Unlockable(ChallengeData c) =>
            (string.IsNullOrEmpty(c.requiredFlag) || SaveSystem.HasFlag(c.requiredFlag)) &&
            c.requiredChallenges.All(r => r == null || State(r) == ChallengeState.Completed);

        void RefreshAvailability(bool announce)
        {
            foreach (var c in challenges)
            {
                if (c == null) continue;
                var r = Record(c);
                if (r.state == ChallengeState.Locked && Unlockable(c))
                {
                    r.state = ChallengeState.Available;
                    if (announce) GameEvents.RaiseChallengeStateChanged(c, r.state);
                }
            }
        }

        public void SetFlag(string flag)
        {
            if (!SaveSystem.AddUnique(SaveSystem.Data.flags, flag)) return;
            RefreshAvailability(true);
            SaveSystem.Save();
            GameEvents.RaiseFlagSet(flag);
        }

        public void FoundSecret(string id)
        {
            if (!SaveSystem.AddUnique(SaveSystem.Data.secrets, id)) return;
            SaveSystem.Save();
            GameEvents.RaiseSecretFound(id);
            GameEvents.RaiseMemoryChanged(Memory);
        }

        // ---------------------------------------------------------------- déroulement d'un défi
        public bool Begin(ChallengeData c)
        {
            if (!CanStart(c)) return false;
            var r = Record(c);
            r.attempts++; r.hintsUsed = 0; r.failures = 0;
            r.state = ChallengeState.InProgress;
            Active = c; _startTime = Time.unscaledTime;
            GameEvents.RaiseChallengeStateChanged(c, r.state);
            return true;
        }

        /// <summary>Abandon sans pénalité : le défi redevient disponible (ou reste réussi s'il l'était).</summary>
        public void Abort()
        {
            if (Active == null) return;
            var c = Active; var r = Record(c);
            r.state = r.stars > 0 ? ChallengeState.Completed : ChallengeState.Available;
            Active = null;
            SaveSystem.Save();
            GameEvents.RaiseChallengeStateChanged(c, r.state);
        }

        /// <summary>Compte une erreur. Renvoie true quand l'indice suivant doit être proposé automatiquement.</summary>
        public bool Fail()
        {
            if (Active == null) return false;
            var r = Record(Active);
            r.failures++;
            GameEvents.RaiseChallengeFailed(Active, r.failures);
            return Active.autoHintAfterFailures > 0 && r.failures % Active.autoHintAfterFailures == 0;
        }

        public void UseHint(int level)
        {
            if (Active == null) return;
            Record(Active).hintsUsed++;
            GameEvents.RaiseHintGiven(Active, level);
        }

        public int HintsUsed => Active != null ? Record(Active).hintsUsed : 0;

        /// <summary>Réussite : étoiles, meilleur temps, récompenses (une seule fois), sauvegarde et annonces.</summary>
        public int Complete()
        {
            if (Active == null) return 0;
            var c = Active; var r = Record(c);
            float t = Elapsed;
            int stars = c.StarsFor(t, r.hintsUsed);
            r.stars = Mathf.Max(r.stars, stars);
            r.bestTime = r.bestTime <= 0 ? t : Mathf.Min(r.bestTime, t);
            r.state = ChallengeState.Completed;
            Active = null;

            bool newFragment = c.fragment != null && SaveSystem.AddUnique(SaveSystem.Data.fragments, c.fragment.id);
            bool newCard = c.heritageCard != null && SaveSystem.AddUnique(SaveSystem.Data.heritageCards, c.heritageCard.id);
            RefreshAvailability(true);
            SaveSystem.Save();

            GameEvents.RaiseChallengeStateChanged(c, r.state);
            GameEvents.RaiseChallengeCompleted(c, stars, t);
            if (newFragment) GameEvents.RaiseFragmentEarned(c.fragment);
            if (newCard) GameEvents.RaiseHeritageCardUnlocked(c.heritageCard);
            GameEvents.RaiseMemoryChanged(Memory);
            return stars;
        }

        /// <summary>Prochain défi à faire (pour le Bey et le chat).</summary>
        public ChallengeData NextAvailable => Ordered.FirstOrDefault(c => State(c) == ChallengeState.Available);
    }
}
