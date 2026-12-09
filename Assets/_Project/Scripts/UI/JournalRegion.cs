using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Présentation du carnet propre à une région sans défis de portes (le Sahara) : titre de la région, onglet des souvenirs
    /// (les fiches de la catégorie <see cref="memoryCategory"/> y sont rangées, hors des découvertes), textes des pages vides.
    /// Sans ce composant dans la scène, le carnet garde sa présentation de la médina (Découvertes, Défis, Cartes, Fragments).
    /// </summary>
    public class JournalRegion : MonoBehaviour
    {
        public static JournalRegion Instance { get; private set; }

        public string regionTitle = "LE SAHARA";
        public string memoryCategory = "Souvenir du Sahara";
        public string memoryTabName = "Souvenirs";
        public string memoryTitle = "MÉMOIRE DU SAHARA";
        public int memoryTotal = 9;
        [TextArea] public string discoveriesEmpty = "Vos découvertes apparaîtront ici.";
        [TextArea] public string memoriesEmpty = "Vos souvenirs du désert apparaîtront ici, au fil du voyage.";
        [TextArea] public string itemsEmpty = "Aucun objet précieux pour l'instant.";

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
