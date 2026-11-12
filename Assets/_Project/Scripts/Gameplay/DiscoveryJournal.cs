using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// The player's discovery journal (carnet de découvertes). Stores discoveries in the order
    /// they were found. Kept for the play session; persistence will plug into the save system later.
    /// </summary>
    public class DiscoveryJournal : MonoBehaviour
    {
        public static DiscoveryJournal Instance { get; private set; }
        public static event Action<DiscoveryData> Discovered;

        readonly List<DiscoveryData> _entries = new();
        public IReadOnlyList<DiscoveryData> Entries => _entries;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public bool Has(DiscoveryData d) => d != null && _entries.Exists(e => e.id == d.id);

        /// <summary>Adds a discovery. Returns true when it is new.</summary>
        public bool Add(DiscoveryData d)
        {
            if (d == null || Has(d)) return false;
            _entries.Add(d);
            Discovered?.Invoke(d);
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Discovered = null; Instance = null; }
    }
}
