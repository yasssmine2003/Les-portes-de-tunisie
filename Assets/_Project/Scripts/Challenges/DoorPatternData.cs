using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie
{
    public enum DoorMotif { Croissant, Etoile, Poisson, Khamsa, Cypres, ArcMihrab, Frise }

    /// <summary>
    /// Motif de clous (msamer) d'une porte tunisienne : une liste de positions en mètres, centrée sur le motif.
    /// Les mêmes données servent à l'affichage (carnet, porte instanciée sur GPU) et au puzzle de la porte de
    /// Sidi Bou Saïd : gagner un fragment, c'est gagner ce motif.
    /// </summary>
    [CreateAssetMenu(menuName = "Portes de Tunisie/Motif de clous", fileName = "DP_New")]
    public class DoorPatternData : ScriptableObject
    {
        public string id = "door.pattern.new";
        public string nameFr = "Nouveau motif";
        public string nameAr = "";
        public DoorMotif motif;
        [TextArea(2, 4)] public string meaning;
        [Tooltip("Positions des clous (m), dans le plan de la porte, centrées sur le motif. L'ordre est celui de la pose.")]
        public List<Vector2> studs = new();
        [Tooltip("Diamètre de la tête des clous (m).")]
        public float studDiameter = 0.032f;
        [Tooltip("Emplacement du centre du motif sur le grand battant (m, depuis le centre bas de la porte).")]
        public Vector2 placeOnDoor;

        /// <summary>Boîte englobante des clous (pour cadrer un aperçu).</summary>
        public Rect Bounds()
        {
            if (studs.Count == 0) return new Rect(0, 0, 0, 0);
            Vector2 min = studs[0], max = studs[0];
            foreach (var p in studs) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
