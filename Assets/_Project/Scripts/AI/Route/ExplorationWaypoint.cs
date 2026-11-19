using UnityEngine;

namespace PortesDeTunisie.AI
{
    /// <summary>
    /// One stop of the autonomous exploration. Placed in the scene (by the exploration installer or by hand):
    /// the transform is where the Bey stands, <see cref="lookAt"/> what he turns towards.
    /// </summary>
    public class ExplorationWaypoint : MonoBehaviour
    {
        public enum Kind
        {
            /// <summary>Walk through without stopping (keeps the route inside streets and doorways).</summary>
            Pass,
            /// <summary>Stop, turn towards the landmark, look for a few seconds.</summary>
            Observe,
            /// <summary>Stop in front of an interactable, face it and use the interaction system.</summary>
            Interact
        }

        [Tooltip("Name shown in the HUD and the report, e.g. \"Mosquée Zitouna\".")]
        public string displayName = "Lieu";
        [Tooltip("Area of the Medina this stop belongs to (report grouping).")]
        public string area = "Médina";
        public Kind kind = Kind.Pass;

        [Header("Looking")]
        [Tooltip("What to face when stopping (defaults to the interactable's prompt anchor).")]
        public Transform lookAt;
        [Tooltip("Seconds spent observing (Observe) or before pressing the interaction (Interact).")]
        public float observeSeconds = 3f;

        [Header("Moving")]
        [Tooltip("Horizontal distance at which the stop counts as reached.")]
        public float arrivalRadius = 0.6f;
        [Tooltip("Pace towards this stop, relative to the calm walk speed (below 1 = slows down when approaching).")]
        [Range(0.4f, 1.6f)] public float approachPace = 1f;
        [Tooltip("Distance from the stop where the approach pace starts to apply.")]
        public float slowDownDistance = 5f;

        [Header("Interaction")]
        [Tooltip("Interactable used at this stop (Interact). Found by name at runtime when the reference is lost.")]
        public Interactable interactable;
        public string interactableName;

        [Header("Report")]
        public bool screenshot = true;

        public Vector3 LookPoint
        {
            get
            {
                if (lookAt != null) return lookAt.position;
                var it = ResolveInteractable();
                if (it != null) return it.PromptPosition;
                return transform.position + transform.forward * 3f + Vector3.up * 1.5f;
            }
        }

        public Interactable ResolveInteractable()
        {
            if (interactable != null || string.IsNullOrEmpty(interactableName)) return interactable;
            foreach (var it in Interactable.All)
                if (it != null && it.name == interactableName) { interactable = it; break; }
            return interactable;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = kind == Kind.Interact ? new Color(1f, 0.55f, 0.1f) : kind == Kind.Observe ? new Color(0.2f, 0.8f, 1f) : new Color(0.6f, 0.6f, 0.6f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, arrivalRadius);
            if (kind != Kind.Pass) Gizmos.DrawLine(transform.position + Vector3.up * 1.5f, LookPoint);
        }
    }
}
