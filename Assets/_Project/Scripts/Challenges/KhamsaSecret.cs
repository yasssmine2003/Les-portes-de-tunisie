using System.Collections;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Une des cinq khamsas cachées de la médina (secret d'exploration). Un petit reflet doré attire l'œil de loin en loin ;
    /// [E] pour l'observer : elle rejoint la collection (sauvegardée), la jauge Mémoire progresse,
    /// et la cinquième débloque le succès « La main de la médina ».
    /// </summary>
    public class KhamsaSecret : Interactable
    {
        public string id = "medina.khamsa.1";
        [TextArea(1, 3)] public string flavour = "Une petite main de laiton, polie par les doigts des passants.";
        public Transform glint;

        bool _taken;

        void Start()
        {
            _taken = SaveSystem.Data.secrets.Contains(id);
            if (glint != null) glint.gameObject.SetActive(!_taken);
        }

        public override string PromptText => "Observer";
        public override bool CanInteract(PlayerInteractor interactor) => base.CanInteract(interactor) && !_taken;

        public override void Interact(PlayerInteractor interactor)
        {
            if (_taken) return;
            _taken = true;
            if (interactor != null && interactor.Motor != null) interactor.Motor.FaceTowards(transform.position);
            var cm = ChallengeManager.Instance;
            if (cm != null) cm.FoundSecret(id); else SaveSystem.AddUnique(SaveSystem.Data.secrets, id);
            int count = SaveSystem.Data.secrets.Count, total = cm != null ? cm.secretsTotal : 5;
            UIAudio.Play(UIAudio.Cue.Star, 1.2f);
            RewardFX.WorldBurst(transform.position);
            var toast = FindAnyObjectByType<ToastView>();
            if (toast != null)
            {
                toast.Enqueue($"KHAMSA CACHÉE  ·  {count} / {total}", flavour);
                if (count >= total) toast.Enqueue("SUCCÈS DÉBLOQUÉ", "La main de la médina : les cinq khamsas sont retrouvées");
            }
            if (glint != null) glint.gameObject.SetActive(false);
        }

        void Update()
        {
            if (_taken || glint == null) return;
            // un reflet bref toutes les quelques secondes
            float t = Mathf.Repeat(Time.time + id.GetHashCode() % 7, 4.5f);
            float s = t < 0.35f ? Mathf.Sin(t / 0.35f * Mathf.PI) : 0f;
            glint.localScale = Vector3.one * (0.02f + 0.11f * s);
        }
    }
}
