using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>Contract for anything the player can interact with (doors, inscriptions, objects...).</summary>
    public interface IInteractable
    {
        string PromptText { get; }
        Vector3 PromptPosition { get; }
        bool CanInteract(PlayerInteractor interactor);
        void Interact(PlayerInteractor interactor);
    }

    /// <summary>
    /// Base component for interactive objects. Registers itself so the PlayerInteractor can find it
    /// without physics queries. Derive from it and implement <see cref="Interact"/>.
    /// </summary>
    public abstract class Interactable : MonoBehaviour, IInteractable
    {
        static readonly List<Interactable> _all = new();
        public static IReadOnlyList<Interactable> All => _all;

        [Tooltip("Verb shown in the prompt, e.g. Examiner, Lire, Observer.")]
        public string promptText = "Examiner";
        [Tooltip("Where the prompt appears (defaults to this transform).")]
        public Transform promptAnchor;
        [Tooltip("Point the player must be close to (defaults to this transform).")]
        public Transform interactionPoint;
        [Tooltip("Maximum horizontal distance from the interaction point.")]
        public float range = 2.2f;
        [Tooltip("The player must roughly face the object (degrees).")]
        public float maxFacingAngle = 80f;

        public virtual string PromptText => promptText;
        public Vector3 PromptPosition => (promptAnchor != null ? promptAnchor : transform).position;
        public Vector3 InteractionPosition => (interactionPoint != null ? interactionPoint : transform).position;

        protected virtual void OnEnable() => _all.Add(this);
        protected virtual void OnDisable() => _all.Remove(this);

        public virtual bool CanInteract(PlayerInteractor interactor) => isActiveAndEnabled;
        public abstract void Interact(PlayerInteractor interactor);

        protected virtual void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.9f, 0.7f, 0.2f, 0.8f);
            var p = InteractionPosition;
            for (int i = 0; i < 32; i++)
            {
                float a0 = i / 32f * Mathf.PI * 2, a1 = (i + 1) / 32f * Mathf.PI * 2;
                Gizmos.DrawLine(p + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * range, p + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * range);
            }
            Gizmos.DrawLine(p, PromptPosition);
        }
    }
}
