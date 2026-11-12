using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;

namespace PortesDeTunisie
{
    /// <summary>
    /// Cinematic discovery: the camera moves to a close-up, the text is revealed on a parchment card,
    /// the entry is written in the journal, and the player returns to exploration when closing it.
    /// Works for inscriptions, doors, objects or architectural details: only the data changes.
    /// </summary>
    public class DiscoveryInteractable : Interactable
    {
        public DiscoveryData discovery;
        [Tooltip("Optional close-up camera used while reading.")]
        public CinemachineCamera closeUpCamera;
        [Tooltip("Seconds to let the camera blend before the card appears.")]
        public float revealDelay = 1.1f;
        [Tooltip("Optional object enabled once discovered (e.g. a glow on the engraved letters).")]
        public GameObject revealOnDiscover;
        public UnityEvent onDiscovered;

        [Tooltip("Prompt once already read.")]
        public string promptTextRead = "Relire";

        bool _busy;

        public override string PromptText =>
            DiscoveryJournal.Instance != null && DiscoveryJournal.Instance.Has(discovery) ? promptTextRead : promptText;

        public override bool CanInteract(PlayerInteractor interactor) => base.CanInteract(interactor) && !_busy && discovery != null;

        public override void Interact(PlayerInteractor interactor)
        {
            if (!_busy) StartCoroutine(Sequence(interactor));
        }

        IEnumerator Sequence(PlayerInteractor interactor)
        {
            _busy = true;
            GameState.Lock();
            if (interactor != null && interactor.Motor != null) interactor.Motor.FaceTowards(PromptPosition);
            if (closeUpCamera != null && CameraDirector.Instance != null) CameraDirector.Instance.PushOverride(closeUpCamera);
            UIAudio.Play(UIAudio.Cue.Discover);
            yield return new WaitForSeconds(closeUpCamera != null ? revealDelay : 0.2f);

            bool isNew = DiscoveryJournal.Instance != null && DiscoveryJournal.Instance.Add(discovery);
            if (isNew)
            {
                if (revealOnDiscover != null) revealOnDiscover.SetActive(true);
                onDiscovered?.Invoke();
            }

            bool closed = false;
            if (InscriptionView.Instance != null) InscriptionView.Instance.Show(discovery, isNew, () => closed = true);
            else { Debug.LogWarning("[DiscoveryInteractable] No InscriptionView in the scene.", this); closed = true; }
            while (!closed) yield return null;

            if (closeUpCamera != null && CameraDirector.Instance != null) CameraDirector.Instance.PopOverride(closeUpCamera);
            GameState.Unlock();
            yield return new WaitForSeconds(0.3f); // avoid re-triggering with the same key press
            _busy = false;
        }

        protected override void OnDisable()
        {
            if (_busy) { GameState.Unlock(); _busy = false; }
            base.OnDisable();
        }
    }
}
