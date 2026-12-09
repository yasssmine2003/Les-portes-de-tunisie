using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PortesDeTunisie.Sahara
{
    /// <summary>
    /// La mémoire du Sahara : une collection de souvenirs propre au chapitre III (identifiants « sahara.souvenir.* »),
    /// débloqués au fil du voyage — l'erg, la maison creusée, le ksar, l'oasis, les dromadaires, la traversée des dunes,
    /// les signes, la quête — et le dernier, le drapeau, une fois la cinématique du trésor terminée.
    /// Chaque souvenir entre au carnet (sauvegardé avec les autres découvertes) ; la jauge du coin haut gauche devient
    /// « MÉMOIRE DU SAHARA ». Rien n'est débloqué pendant une scène bloquée ; un souvenir à la fois.
    /// </summary>
    public class SaharaSouvenirs : MonoBehaviour
    {
        [System.Serializable]
        public class Souvenir
        {
            public DiscoveryData data;
            [Tooltip("erg | dromadaires | tresor | ou un drapeau de sauvegarde (sahara.visite.ksar, sahara.indice.1…)")]
            public string condition;
        }

        public List<Souvenir> souvenirs = new();
        public float distanceErg = 60f, distanceDromadaire = 8f;

        PlayerMotor _joueur; Vector3 _depart; Transform[] _dromadaires = new Transform[0];
        float _t; int _affiche = -1;

        void Start()
        {
            _joueur = FindAnyObjectByType<PlayerMotor>();
            if (_joueur != null) _depart = _joueur.transform.position;
            var g = GameObject.Find("Dromadaires");
            if (g != null) _dromadaires = g.transform.Cast<Transform>().ToArray();
            Afficher();
        }

        bool Rempli(string c)
        {
            switch (c)
            {
                case "erg": return _joueur != null && Vector3.Distance(_joueur.transform.position, _depart) > distanceErg;
                case "dromadaires": return _joueur != null && _dromadaires.Any(d => d != null && Vector3.Distance(d.position, _joueur.transform.position) < distanceDromadaire);
                case "tresor": return SaveSystem.Data.flags.Contains(ChasseAuTresor.DrapeauTresor);
                default: return !string.IsNullOrEmpty(c) && SaveSystem.Data.flags.Contains(c);
            }
        }

        int Obtenus(DiscoveryJournal j) => j == null ? 0 : souvenirs.Count(s => s.data != null && j.Has(s.data));

        void Update()
        {
            if ((_t -= Time.deltaTime) > 0f) return;
            _t = 0.5f;
            var j = DiscoveryJournal.Instance;
            if (j == null) return;
            if (!GameState.GameplayLocked)
                foreach (var s in souvenirs)
                {
                    if (s.data == null || j.Has(s.data) || !Rempli(s.condition)) continue;
                    j.Add(s.data);
                    var toast = FindAnyObjectByType<ToastView>();
                    if (toast != null) toast.Enqueue("SOUVENIR DU SAHARA", s.data.title + "  ·  [J] carnet");
                    break;                                       // un souvenir à la fois
                }
            Afficher();
        }

        void Afficher()
        {
            var g = MemoryGaugeView.Instance;
            int n = Obtenus(DiscoveryJournal.Instance);
            if (g == null || n == _affiche) return;
            g.SetExternal("MÉMOIRE DU SAHARA", n, souvenirs.Count, _affiche >= 0);
            _affiche = n;
        }
    }
}
