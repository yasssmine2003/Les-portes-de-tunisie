using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// The player's discovery journal (carnet de découvertes). Stores discoveries in the order
    /// they were found. Persistent: the ids are stored in the single save file (SaveSystem) and restored
    /// from <see cref="catalogue"/> (every discovery of the region, filled by the gameplay installer).
    /// </summary>
    public class DiscoveryJournal : MonoBehaviour
    {
        public static DiscoveryJournal Instance { get; private set; }
        public static event Action<DiscoveryData> Discovered;

        [Tooltip("Toutes les découvertes de la région : sert à restaurer la sauvegarde et à calculer la jauge Mémoire.")]
        public List<DiscoveryData> catalogue = new();

        readonly List<DiscoveryData> _entries = new();
        public IReadOnlyList<DiscoveryData> Entries => _entries;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            // restauration de la sauvegarde, dans l'ordre de découverte
            foreach (var id in SaveSystem.Data.discoveries)
            {
                var d = catalogue.Find(c => c != null && c.id == id);
                if (d != null && !Has(d)) _entries.Add(d);
            }
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public bool Has(DiscoveryData d) => d != null && _entries.Exists(e => e.id == d.id);

        /// <summary>Adds a discovery. Returns true when it is new.</summary>
        public bool Add(DiscoveryData d)
        {
            if (d == null || Has(d)) return false;
            _entries.Add(d);
            if (SaveSystem.AddUnique(SaveSystem.Data.discoveries, d.id)) SaveSystem.Save();
            Discovered?.Invoke(d);
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Discovered = null; Instance = null; }
    }
}
