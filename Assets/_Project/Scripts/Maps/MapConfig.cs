using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Tout ce qu'il faut pour dessiner les cartes : lieux, images de la Tunisie et de l'encart du golfe de Tunis
    /// (avec leurs emprises géographiques, les mêmes que celles utilisées pour les générer), sceaux et pictogrammes.
    /// </summary>
    [CreateAssetMenu(menuName = "Portes de Tunisie/Configuration des cartes", fileName = "MapConfig")]
    public class MapConfig : ScriptableObject
    {
        public List<LocationData> locations = new();

        [Header("Carte du pays")]
        public Sprite countryMap;
        [Tooltip("x = longitude min, y = latitude min, width / height = étendue en degrés.")]
        public Rect countryBounds = new(7.2f, 30.0f, 4.8f, 7.6f);
        [Header("Encart du golfe de Tunis")]
        public Sprite gulfMap;
        public Rect gulfBounds = new(10.05f, 36.68f, 0.42f, 0.32f);

        [Header("Pictogrammes")]
        public Sprite seal, arch, minaret, fez, pin, arrow, check, dot, sealHalf;

        [Header("Révélation")]
        public string revealFlag = "map.sidibou.revealed";
        [Tooltip("Lieu de départ et lieu révélé quand la médina est complète.")]
        public LocationData fromLocation, revealedLocation;

        /// <summary>Position normalisée (0..1) d'un point géographique dans une emprise.</summary>
        public static Vector2 Project(Rect bounds, float lat, float lon) =>
            new((lon - bounds.x) / bounds.width, (lat - bounds.y) / bounds.height);
    }
}
