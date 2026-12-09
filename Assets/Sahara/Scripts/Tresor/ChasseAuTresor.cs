using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PortesDeTunisie.Sahara
{
    /// <summary>
    /// La chasse au trésor du chapitre III : quatre signes gravés (maison troglodyte, ksar, oasis, sommet) puis le coffre.
    /// Tout passe par les systèmes existants :
    /// — chaque signe est un <see cref="DiscoveryInteractable"/> (gros plan, parchemin, entrée du carnet) ;
    /// — la progression se lit dans le carnet (<see cref="DiscoveryJournal"/>) et des drapeaux de sauvegarde : rien n'est remis
    ///   à zéro au rechargement, le trésor ne se prend qu'une fois ;
    /// — la carte du désert révèle chaque lieu quand le signe qui y mène a été lu (drapeau « sahara.indice.N »), et le suit.
    /// Les signes s'éveillent dans l'ordre : on ne lit le suivant qu'après le précédent.
    /// L'entrée « Chapitre III » du carnet est une copie vivante : elle récapitule les lieux visités et l'objectif du moment.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class ChasseAuTresor : MonoBehaviour
    {
        public const string DrapeauIndice = "sahara.indice.", DrapeauTresor = "sahara.tresor.trouve", DrapeauVisite = "sahara.visite.";
        public const string DrapeauHisse = "sahara.drapeau.hisse", ObjetDrapeau = "item.sahara.drapeau";
        [Tooltip("Lieu de la carte suivi une fois le drapeau recueilli (le mât du Grand Erg).")] public string lieuMat = "Sommet du Grand Erg";

        [Header("Carnet")]
        public DiscoveryData recit;
        public DiscoveryData[] indices = new DiscoveryData[4];
        public DiscoveryData final;
        [TextArea(3, 10)] public string recitIntro;

        [Header("Signes (dans l'ordre)")]
        public DiscoveryInteractable[] postes = new DiscoveryInteractable[4];

        [Header("Étapes")]
        [Tooltip("Objectif affiché à chaque étape (0 : avant le premier signe … 4 : chercher le trésor, 5 : trésor trouvé).")]
        public string[] objectifs = new string[6];
        [Tooltip("Lieu de la carte suivi après chaque signe (vide : aucun).")]
        public string[] lieuSuivant = new string[4];
        [System.Serializable] public class Lieu { public string id, nom; public Vector3 position; public float rayon = 20f; }
        public List<Lieu> lieux = new();

        [Header("Trésor")]
        public CinematiqueTresor cinematique;

        public static ChasseAuTresor Instance { get; private set; }
        DiscoveryData _recitVivant;
        float _prochainTest;

        public int Etape
        {
            get
            {
                var j = DiscoveryJournal.Instance; int n = 0;
                for (int i = 0; i < indices.Length; i++)
                {
                    bool lu = (j != null && j.Has(indices[i])) || SaveSystem.Data.flags.Contains(DrapeauIndice + (i + 1));
                    if (!lu) break; n++;
                }
                return n;
            }
        }
        public bool TresorTrouve => SaveSystem.Data.flags.Contains(DrapeauTresor);
        public bool DrapeauHisse_ => SaveSystem.Data.flags.Contains(DrapeauHisse);
        public string ObjectifActuel => objectifs[Mathf.Clamp(DrapeauHisse_ ? 6 : TresorTrouve ? 5 : Etape, 0, objectifs.Length - 1)];

        void Awake()
        {
            Instance = this;
            // l'entrée du chapitre devient une copie qu'on peut réécrire sans toucher à l'asset
            var journal = FindAnyObjectByType<DiscoveryJournal>();
            if (recit != null)
            {
                _recitVivant = Instantiate(recit); _recitVivant.name = recit.name;
                if (journal != null)
                {
                    int i = journal.catalogue.FindIndex(d => d != null && d.id == recit.id);
                    if (i >= 0) journal.catalogue[i] = _recitVivant; else journal.catalogue.Add(_recitVivant);
                }
            }
        }

        void OnEnable() => DiscoveryJournal.Discovered += SurDecouverte;
        void OnDisable() { DiscoveryJournal.Discovered -= SurDecouverte; if (Instance == this) Instance = null; }

        void Start()
        {
            // signes lus avant (sauvegarde) : les drapeaux de la carte suivent le carnet
            var j = DiscoveryJournal.Instance;
            for (int i = 0; i < indices.Length; i++)
                if (j != null && j.Has(indices[i])) SaveSystem.AddUnique(SaveSystem.Data.flags, DrapeauIndice + (i + 1));
            if (j != null && _recitVivant != null && !j.Has(_recitVivant)) j.Add(_recitVivant);
            Appliquer();
            if (TresorTrouve && cinematique != null) cinematique.EtatFinal();
        }

        void Update()
        {
            if (Time.unscaledTime < _prochainTest) return;
            _prochainTest = Time.unscaledTime + 0.5f;
            var p = Joueur(); if (p == null) return;
            foreach (var l in lieux)
            {
                var d = p.position - l.position; d.y = 0;
                if (d.magnitude < l.rayon && SaveSystem.AddUnique(SaveSystem.Data.flags, DrapeauVisite + l.id)) { SaveSystem.Save(); MettreAJourRecit(); }
            }
        }

        static Transform Joueur()
        {
            var m = FindAnyObjectByType<PlayerMotor>();
            return m != null ? m.transform : null;
        }

        /// <summary>Signes actifs dans l'ordre, récit à jour.</summary>
        void Appliquer()
        {
            int e = Etape;
            for (int i = 0; i < postes.Length; i++)
                if (postes[i] != null) postes[i].enabled = i <= e;   // déjà lus : on peut les relire
            MettreAJourRecit();
        }

        void SurDecouverte(DiscoveryData d)
        {
            int i = System.Array.FindIndex(indices, x => x != null && x.id == d.id);
            if (i < 0) return;
            SaveSystem.AddUnique(SaveSystem.Data.flags, DrapeauIndice + (i + 1));
            SaveSystem.Save();
            GameEvents.RaiseFlagSet(DrapeauIndice + (i + 1));
            Appliquer();
            // la carte révèle le lieu suivant et le suit ; un objectif s'annonce une fois le parchemin refermé
            var carte = FindAnyObjectByType<SaharaCarte>();
            if (carte != null && i < lieuSuivant.Length) carte.SuivreLieu(lieuSuivant[i]);
            StartCoroutine(AnnoncerApresLecture(i));
        }

        System.Collections.IEnumerator AnnoncerApresLecture(int i)
        {
            while (InscriptionView.Instance != null && InscriptionView.Instance.IsOpen) yield return null;
            yield return new WaitForSeconds(0.4f);
            var toast = FindAnyObjectByType<ToastView>();
            if (toast != null)
            {
                toast.Enqueue($"SIGNE {Romain(i + 1)} SUR IV  ·  CONSIGNÉ AU CARNET", indices[i].title);
                toast.Enqueue("NOUVEL OBJECTIF  ·  [J] CARNET  ·  [M] CARTE", ObjectifActuel);
            }
        }

        static string Romain(int n) => n switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", _ => n.ToString() };

        /// <summary>Le coffre ouvert : appelé par la cinématique, une seule fois.</summary>
        public void TresorDecouvert()
        {
            if (SaveSystem.AddUnique(SaveSystem.Data.flags, DrapeauTresor)) GameEvents.RaiseFlagSet(DrapeauTresor);
            if (final != null && DiscoveryJournal.Instance != null) DiscoveryJournal.Instance.Add(final);
            SaveSystem.Save();
            SaveSystem.AddItem(ObjetDrapeau);                     // le drapeau tunisien rejoint les objets précieux
            var carte = FindAnyObjectByType<SaharaCarte>(); if (carte != null) carte.SuivreLieu(lieuMat);
            MettreAJourRecit();
        }

        /// <summary>Le drapeau est hissé au sommet du Grand Erg : appelé par la cinématique, une seule fois.</summary>
        public void HisserAuSommet()
        {
            if (SaveSystem.AddUnique(SaveSystem.Data.flags, DrapeauHisse)) GameEvents.RaiseFlagSet(DrapeauHisse);
            SaveSystem.Save();
            var carte = FindAnyObjectByType<SaharaCarte>(); if (carte != null) carte.SuivreLieu(null);
            MettreAJourRecit();
        }

        public void MettreAJourRecit()
        {
            if (_recitVivant == null) return;
            var sb = new StringBuilder(recitIntro);
            sb.Append("\n\n<b>Signes retrouvés</b> : ").Append(Etape).Append(" sur ").Append(indices.Length);
            var vus = new List<string>();
            foreach (var l in lieux) if (SaveSystem.Data.flags.Contains(DrapeauVisite + l.id)) vus.Add(l.nom);
            sb.Append("\n<b>Lieux visités</b> : ").Append(vus.Count == 0 ? "aucun pour l'instant" : string.Join(", ", vus));
            sb.Append("\n<b>Objectif actuel</b> : ").Append(ObjectifActuel);
            _recitVivant.narrative = sb.ToString();
        }

        /// <summary>Le coffre peut-il s'ouvrir (le dernier signe a été lu, le trésor n'est pas encore pris) ?</summary>
        public bool CoffrePret => Etape >= indices.Length && !TresorTrouve;
    }
}
