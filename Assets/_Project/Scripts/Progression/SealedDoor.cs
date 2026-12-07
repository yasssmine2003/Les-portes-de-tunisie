using System.Collections;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Porte scellée : un passage vers une aventure future, visible mais encore fermé. À l'interaction, les vantaux butent
    /// contre la barre, la barre cliquette, et une courte phrase dit au voyageur que ce chemin s'ouvrira plus tard.
    /// Aucune destination, aucune condition : seul un drapeau « vue » est posé (une fois) pour le carnet.
    /// Identifiant propre (doorId), distinct de toute porte de voyage.
    /// </summary>
    public class SealedDoor : Interactable
    {
        [Tooltip("Identifiant de progression de cette porte (distinct de celui de la porte de retour).")]
        public string doorId = "porte.sidibou.suivante";
        public string prompt = "Examiner la porte de la crique";
        [TextArea] public string message = "";
        [Tooltip("Entrée de carnet écrite au premier examen (facultative).")]
        public DiscoveryData discovery;
        public Transform leafLeft, leafRight;
        public AudioSource source;
        public AudioClip rattle;

        /// <summary>Dernier message affiché (tests).</summary>
        public static string LastMessage { get; private set; }
        public string SeenFlag => doorId + ".vue";

        Quaternion _restL, _restR;
        bool _busy;

        public override string PromptText => prompt;
        public override bool CanInteract(PlayerInteractor interactor) => base.CanInteract(interactor) && !_busy && !SceneLoader.Loading;

        void Awake()
        {
            if (leafLeft) _restL = leafLeft.localRotation;
            if (leafRight) _restR = leafRight.localRotation;
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            StartCoroutine(Resist(interactor));
        }

        IEnumerator Resist(PlayerInteractor interactor)
        {
            _busy = true;
            if (interactor != null && interactor.Motor != null) interactor.Motor.FaceTowards(PromptPosition);
            if (rattle != null && source != null)
            {
                float sfx = SaveSystem.Data.settings != null ? SaveSystem.Data.settings.sfxVolume : 1f;
                source.pitch = 0.8f; source.PlayOneShot(rattle, sfx);
            }
            // les vantaux bougent à peine : la barre les tient
            for (float t = 0; t < 0.5f; t += Time.deltaTime)
            {
                float a = Mathf.Sin(t * 55f) * (1f - t / 0.5f) * 0.45f;
                if (leafLeft) leafLeft.localRotation = _restL * Quaternion.Euler(0, -a, 0);
                if (leafRight) leafRight.localRotation = _restR * Quaternion.Euler(0, a, 0);
                yield return null;
            }
            if (leafLeft) leafLeft.localRotation = _restL;
            if (leafRight) leafRight.localRotation = _restR;

            LastMessage = message;
            if (DialogueView.Instance != null && !string.IsNullOrEmpty(message)) DialogueView.Instance.Say("", message, 6f);
            if (!SaveSystem.HasFlag(SeenFlag))
            {
                SaveSystem.AddUnique(SaveSystem.Data.flags, SeenFlag);
                if (discovery != null && DiscoveryJournal.Instance != null) DiscoveryJournal.Instance.Add(discovery);
                else if (discovery != null) SaveSystem.AddUnique(SaveSystem.Data.discoveries, discovery.id);
                SaveSystem.Save();
            }
            for (float t = 0; t < 0.6f; t += Time.deltaTime) yield return null;
            _busy = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { LastMessage = null; }
    }
}
