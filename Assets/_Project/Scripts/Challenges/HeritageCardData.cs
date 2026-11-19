using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Carte Patrimoine à collectionner : une illustration, un titre et 3 à 4 lignes d'histoire vérifiable.
    /// Les sources sont gardées dans l'asset (non affichées en jeu) pour la relecture.
    /// </summary>
    [CreateAssetMenu(menuName = "Portes de Tunisie/Carte Patrimoine", fileName = "HC_New")]
    public class HeritageCardData : ScriptableObject
    {
        public string id = "medina.card.new";
        public string titleFr = "Nouvelle carte";
        public string titleAr = "";
        public string region = "Médina de Tunis";
        public Sprite illustration;
        [Tooltip("3 à 4 lignes d'histoire vraie, vérifiable.")]
        [TextArea(3, 8)] public string history;
        [Tooltip("Indice glissé pour l'énigme de la porte (Phase 3), affiché en italique. Facultatif.")]
        [TextArea(1, 3)] public string secret;
        [Tooltip("Sources consultées (non affichées en jeu).")]
        [TextArea(1, 4)] public string sources;
    }
}
