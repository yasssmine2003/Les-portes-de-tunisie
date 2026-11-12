using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Content of one discovery (inscription, object, architectural detail).
    /// Data-driven so writers can add discoveries without touching code.
    /// Fiction and documented history are kept in separate fields and labelled in the UI.
    /// </summary>
    [CreateAssetMenu(menuName = "Portes de Tunisie/Discovery", fileName = "DISC_New")]
    public class DiscoveryData : ScriptableObject
    {
        [Tooltip("Unique, stable identifier (used by the journal and future save system).")]
        public string id = "medina.new";
        public string title = "Nouvelle découverte";
        [Tooltip("Shown above the title, e.g. Inscription, Architecture, Objet.")]
        public string category = "Inscription";
        public string region = "Médina de Tunis";

        [Header("The discovered text")]
        [TextArea(2, 6)] public string inscription;
        [Tooltip("Mark fictional texts written for the game (they are labelled as such on screen).")]
        public bool inscriptionIsFictional = true;

        [Header("Story (fiction)")]
        [TextArea(2, 8)] public string narrative;

        [Header("Documented history")]
        [TextArea(2, 8)] public string historicalNote;
    }
}
