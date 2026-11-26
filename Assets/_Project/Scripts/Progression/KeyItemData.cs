using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Objet précieux de la progression (ex. la clé de Sidi Bou Saïd) : un vrai objet 3D (prefab), une illustration pour le carnet,
    /// ses textes. Possédé = son id est dans SaveSystem.Data.items ; on le garde d'un chapitre à l'autre.
    /// Les assets vivent dans Resources/Items pour que le carnet les trouve dans toutes les scènes.
    /// </summary>
    [CreateAssetMenu(menuName = "Portes de Tunisie/Objet précieux", fileName = "ITEM_New")]
    public class KeyItemData : ScriptableObject
    {
        public string id = "item.new";
        public string nameFr = "Nouvel objet";
        public string nameAr = "";
        public string category = "Objet précieux";
        [TextArea(2, 6)] public string description;
        [Tooltip("Note historique (ce qui est documenté, ce qui est reconstitution).")]
        [TextArea(2, 8)] public string historyNote;
        [Tooltip("Message affiché à l'obtention.")]
        public string obtainedMessage = "Vous avez obtenu un objet !";
        public Sprite illustration;
        [Tooltip("Modèle 3D (pivot au collet, tige vers +X).")]
        public GameObject prefab;

        public bool Owned => SaveSystem.HasItem(id);

        static List<KeyItemData> _all;
        /// <summary>Tous les objets du jeu (Resources/Items).</summary>
        public static IReadOnlyList<KeyItemData> All => _all ??= Resources.LoadAll<KeyItemData>("Items").OrderBy(i => i.name).ToList();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _all = null;
    }
}
