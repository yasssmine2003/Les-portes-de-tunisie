using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PortesDeTunisie
{
    public enum LocationState { Locked, Available, Completed }

    /// <summary>
    /// Un lieu de la carte des Portes : nom FR/AR, coordonnées géographiques réelles, accroche, illustration,
    /// scène à charger, défis qui le composent (ids de la sauvegarde) et règle de déblocage.
    /// Son état se lit dans la sauvegarde : il ne dépend pas de la scène ouverte.
    /// </summary>
    [CreateAssetMenu(menuName = "Portes de Tunisie/Lieu de la carte", fileName = "LOC_New")]
    public class LocationData : ScriptableObject
    {
        public string id = "location.new";
        public string nameFr = "Nouveau lieu";
        public string nameAr = "";
        [TextArea(1, 3)] public string tagline;
        public Sprite illustration;
        [Header("Géographie (degrés décimaux, WGS84)")]
        public float latitude, longitude;
        [Tooltip("Affiché dans l'encart du golfe de Tunis (lieux trop proches pour la carte du pays).")]
        public bool inGulfInset;
        [Header("Jeu")]
        public string sceneName;
        [Tooltip("Ids des défis du lieu (progression, étoiles).")]
        public List<string> challengeIds = new();
        [Tooltip("Toujours disponible (lieu de départ).")]
        public bool startUnlocked;
        [Tooltip("Drapeau qui rend le lieu disponible (ex. map.sidibou.revealed).")]
        public string unlockFlag;
        [Tooltip("Porte future : silhouette mystérieuse, jamais disponible dans cette version.")]
        public bool comingLater;

        public LocationState State
        {
            get
            {
                if (comingLater) return LocationState.Locked;
                bool open = startUnlocked || SaveSystem.HasFlag(unlockFlag);
                if (!open) return LocationState.Locked;
                return challengeIds.Count > 0 && Progress >= 1f ? LocationState.Completed : LocationState.Available;
            }
        }

        public float Progress => challengeIds.Count == 0 ? 0f :
            challengeIds.Count(id => SaveSystem.Data.challenges.Any(c => c.id == id && c.stars > 0)) / (float)challengeIds.Count;

        public int Stars => SaveSystem.Data.challenges.Where(c => challengeIds.Contains(c.id)).Sum(c => c.stars);
    }
}
