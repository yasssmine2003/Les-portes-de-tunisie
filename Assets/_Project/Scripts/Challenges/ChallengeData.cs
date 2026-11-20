using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie
{
    public enum ChallengeState { Locked, Available, InProgress, Completed }

    /// <summary>Une réplique de dialogue. Le texte arabe est facultatif (affiché sous le français).</summary>
    [Serializable]
    public class DialogueLine
    {
        public string speaker;
        [TextArea(2, 5)] public string text;
        [Tooltip("Facultatif : réplique en arabe (affichée sous le français).")]
        public string textAr;
        public DialogueLine() { }
        public DialogueLine(string speaker, string text, string textAr = null) { this.speaker = speaker; this.text = text; this.textAr = textAr; }
    }

    /// <summary>
    /// Indice donné par le chat de la médina. Trois niveaux par étape : 1 oriente, 2 montre, 3 donne la solution.
    /// <see cref="stage"/> permet d'avoir des indices différents pour chaque étape d'un défi.
    /// </summary>
    [Serializable]
    public class ChallengeHint
    {
        public int stage;
        [Range(1, 3)] public int level = 1;
        [TextArea(2, 4)] public string text;
        [Tooltip("Nom du point vers lequel le chat se dirige (enfant 'HintTargets' du défi). Vide = il reste près du joueur.")]
        public string target;
    }

    /// <summary>
    /// Description d'un défi, indépendante de sa mécanique : textes, lieu, récompenses, conditions, temps de référence.
    /// Un même socle sert à tous les niveaux futurs (Sidi Bou Saïd, Carthage…) : seule la mécanique (ChallengeRunner) change.
    /// </summary>
    [CreateAssetMenu(menuName = "Portes de Tunisie/Défi", fileName = "CH_New")]
    public class ChallengeData : ScriptableObject
    {
        [Tooltip("Identifiant stable (sauvegarde). Ex. medina.chechia")]
        public string id = "medina.new";
        public string titleFr = "Nouveau défi";
        public string titleAr = "";
        [Tooltip("Lieu affiché dans le carnet. Ex. Souk des Chaouachine")]
        public string location = "Médina de Tunis";
        [Tooltip("Région / niveau (sert à la carte et à la jauge de mémoire).")]
        public string region = "medina";
        [Tooltip("Ordre d'affichage et de difficulté.")]
        public int order;
        [TextArea(2, 6)] public string description;

        [Header("Personnage")]
        public string hostName = "L'artisan";
        public List<DialogueLine> intro = new();
        public List<DialogueLine> outro = new();
        [Tooltip("Petite phrase du Bey à la réussite.")]
        [TextArea(1, 3)] public string beyCongrats;

        [Header("Récompenses")]
        public DoorPatternData fragment;
        public HeritageCardData heritageCard;

        [Header("Déblocage")]
        [Tooltip("Drapeau narratif nécessaire (ex. bey.intro : le Bey a confié les défis).")]
        public string requiredFlag = "bey.intro";
        public List<ChallengeData> requiredChallenges = new();

        [Header("Équilibre")]
        [Tooltip("Temps de référence (s) : sous ce temps et sans indice, 3 étoiles.")]
        public float referenceTime = 150f;
        [Tooltip("Afficher le chronomètre pendant le défi (désactivé pour les défis contemplatifs ; le temps compte quand même pour les étoiles).")]
        public bool showTimer = true;
        [Tooltip("Après ce nombre d'erreurs, l'indice suivant est proposé automatiquement.")]
        public int autoHintAfterFailures = 3;
        public List<ChallengeHint> hints = new();

        /// <summary>Indice d'une étape et d'un niveau (null si absent).</summary>
        public ChallengeHint Hint(int stage, int level) => hints.Find(h => h.stage == stage && h.level == level);

        /// <summary>
        /// Barème des étoiles : 3 = sous le temps de référence sans indice ; 2 = au plus un indice et moins de 2× le temps ;
        /// 1 = défi réussi. Volontairement généreux : c'est un voyage, pas un examen.
        /// </summary>
        public int StarsFor(float seconds, int hintsUsed)
        {
            if (hintsUsed == 0 && seconds <= referenceTime) return 3;
            if (hintsUsed <= 1 && seconds <= referenceTime * 2f) return 2;
            return 1;
        }
    }
}
