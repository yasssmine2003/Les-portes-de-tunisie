using UnityEngine;

namespace PortesDeTunisie.Navigation
{
    /// <summary>
    /// A major destination of the Medina (the souk, the Great Mosque). It is complete once the Bey has physically entered
    /// its volume, or once the related discovery is already in the journal. Directional indicators pointing at it hide then.
    /// </summary>
    public class DestinationMarker : NavigationCheckpoint
    {
        [Tooltip("Name shown on the indicators, in French, e.g. \"SOUK TRADITIONNEL\".")]
        public string displayName = "DESTINATION";
        [Tooltip("Optional: the destination also counts as reached when this discovery is in the journal.")]
        public DiscoveryData discovery;
        [Tooltip("Point the indicators aim at (the middle of the entrance). Defaults to the volume centre.")]
        public Transform entrancePoint;

        public bool IsComplete => HasBeenReached || (discovery != null && DiscoveryJournal.Instance != null && DiscoveryJournal.Instance.Has(discovery));
        public Vector3 AimPoint => entrancePoint != null ? entrancePoint.position : Centre;

        protected override Color GizmoColor => new(1f, 0.75f, 0.2f, 0.9f);
    }
}
