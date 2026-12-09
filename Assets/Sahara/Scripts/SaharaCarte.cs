using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PortesDeTunisie.Sahara
{
    /// <summary>
    /// Se repérer dans l'erg, qui est trop vaste pour y chercher à l'aveugle.
    /// · Boussole en haut de l'écran : graduations tous les 5°, caps chiffrés, points cardinaux, bords estompés ;
    ///   juste dessous, la bande des lieux (pictogramme, nom, distance), l'objectif en rouge ; s'il est derrière,
    ///   il reste accroché au bord du côté où se tourner. Le cap de la caméra est affiché au centre.
    /// · Médaillon en bas à droite : la carte autour du voyageur, tournée dans le sens de la caméra (le haut = devant),
    ///   le nord sur l'anneau, le chemin parcouru en pointillé, les lieux hors de vue accrochés au bord.
    /// · Grande carte ([M]) : tout l'erg sur parchemin. Molette : zoom ; clic droit glissé : déplacer ; [C] : recentrer.
    ///   Clic sur un lieu : le suivre. Clic ailleurs : poser un repère. [X] : effacer le repère.
    /// </summary>
    public class SaharaCarte : MonoBehaviour
    {
        [Serializable]
        public class Lieu
        {
            public string nom;
            [TextArea] public string detail;
            public Vector3 position;
            [Tooltip("Objectif proposé au départ.")] public bool objectif;
            public float rayonArrivee = 10f;
            [Tooltip("Pictogramme d'arche (sinon un point).")] public bool arche;
            [Tooltip("Nom court affiché sur la boussole.")] public string court;
            public string Court => string.IsNullOrEmpty(court) ? nom : court;
            [Tooltip("Drapeau de progression qui révèle le lieu sur la carte et la boussole (vide : toujours visible).")]
            public string drapeau;
            public bool Visible => string.IsNullOrEmpty(drapeau) || SaveSystem.Data.flags.Contains(drapeau);
        }

        public UITheme theme;
        public MapConfig pictos;
        public Texture2D fond;
        [Header("Emprise du fond de carte (monde, carrée)")]
        public Vector2 mondeMin = new(-600f, -600f);
        public float mondeTaille = 1200f;
        public Transform joueur;
        public List<Lieu> lieux = new();
        [Tooltip("Largeur (m) de la zone montrée par le médaillon.")]
        public float fenetreMedaillon = 260f;
        [Tooltip("Le médaillon tourne avec la caméra (le haut = devant). Sinon : nord en haut.")]
        public bool medaillonTournant = true;

        public bool Ouverte { get; private set; }
        public Vector3? Repere { get; private set; }
        public Lieu Suivi { get; private set; }

        const float Medaillon = 250f, Grande = 860f, Boussole = 900f, DegresVisibles = 180f, HautBande = 46f;
        static readonly Color Encre = new(0.24f, 0.15f, 0.08f), Rouge = new(0.62f, 0.17f, 0.09f), Papier = new(0.93f, 0.87f, 0.74f);
        static readonly Color Creme = new(0.97f, 0.92f, 0.80f), Laiton = new(0.86f, 0.68f, 0.38f), RougeVif = new(0.95f, 0.38f, 0.24f);
        static readonly string[] Cardinaux = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };

        RectTransform _canvas, _medIcones, _medFleche, _medCible, _medTournant, _medNord, _grande, _carte, _carteIcones, _carteFleche, _carteRepere, _bousRail, _bousZone, _echelleBarre;
        RawImage _medFond, _carteImg;
        CanvasGroup _grandeGroupe, _banniereGroupe;
        Text _bousTexte, _bousCap, _info, _banniere, _echelleTexte, _bordGauche, _bordDroite;
        readonly List<(RectTransform rt, float cap, Graphic g, float alpha)> _graduations = new();
        readonly List<Marque> _bousLieux = new();
        Marque _bousObjectif;
        readonly List<(Lieu lieu, RectTransform med, RectTransform carte, Text nom)> _icones = new();
        readonly List<RectTransform> _pointilles = new(), _medTrace = new(), _carteTrace = new();
        readonly List<Vector3> _trace = new();
        Lieu _dernierAtteint;
        float _banniereTemps, _zoom = 1f;
        Vector2 _centreUV = new(0.5f, 0.5f);

        class Marque { public Lieu lieu; public RectTransform cran, icone, etiquette; public Image img; public Text texte; }

        // ================================================================== repère
        Vector2 UV(Vector3 p) => new((p.x - mondeMin.x) / mondeTaille, (p.z - mondeMin.y) / mondeTaille);
        Vector3 Monde(Vector2 uv) => new(mondeMin.x + uv.x * mondeTaille, 0f, mondeMin.y + uv.y * mondeTaille);
        static float Cap(Vector3 de, Vector3 vers) => Mathf.Atan2(vers.x - de.x, vers.z - de.z) * Mathf.Rad2Deg;
        static string Distance(float d) => d < 1000f ? $"{d:0} m" : $"{d / 1000f:0.0} km";
        static Vector2 Tourner(Vector2 v, float deg) { float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }

        /// <summary>Objectif courant : le repère posé, sinon le lieu suivi.</summary>
        public Vector3? Objectif => Repere ?? Suivi?.position;
        string NomObjectif => Repere.HasValue ? "Votre repère" : Suivi?.nom;
        string CourtObjectif => Repere.HasValue ? "Repère" : Suivi?.Court;

        // ================================================================== construction
        void Start()
        {
            if (UIFactory.Theme == null) UIFactory.Theme = theme;
            if (joueur == null) { var m = FindAnyObjectByType<PlayerMotor>(); if (m != null) joueur = m.transform; }
            Suivi = null;   // aucun lieu imposé : le joueur choisit sur la carte ce qu'il veut suivre
            if (joueur != null) _dernierAtteint = lieux.Find(l => Plat(joueur.position - l.position) < l.rayonArrivee);   // pas d'annonce au point de départ

            var go = new GameObject("CarteDuDesert_UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            go.layer = 5;
            var cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 20;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            _canvas = (RectTransform)go.transform;

            ConstruireBoussole();
            ConstruireMedaillon();
            ConstruireGrandeCarte();
            _banniere = UIFactory.Label(_canvas, "Arrivee", "", 40, Creme, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(_banniere.rectTransform, new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 140));
            _banniere.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            _banniereGroupe = _banniere.gameObject.AddComponent<CanvasGroup>(); _banniereGroupe.alpha = 0f;
        }

        static Text Contour(Text t, float a = 0.85f) { t.gameObject.AddComponent<Outline>().effectColor = new Color(0.08f, 0.05f, 0.03f, a); return t; }

        void ConstruireBoussole()
        {
            // bande : cuir sombre, filets de laiton en haut et en bas
            var bande = UIFactory.Place(UIFactory.Rect("Boussole", _canvas), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -18), new Vector2(Boussole, HautBande));
            var fondImg = UIFactory.Image(bande, "Fond", null, new Color(0.10f, 0.07f, 0.04f, 0.62f));
            UIFactory.Stretch(fondImg.rectTransform);
            foreach (float y in new[] { 0f, 1f })
            {
                var filet = UIFactory.Image(bande, "Filet", null, new Color(Laiton.r, Laiton.g, Laiton.b, 0.75f));
                UIFactory.Place(filet.rectTransform, new Vector2(0.5f, y), new Vector2(0.5f, y), Vector2.zero, new Vector2(Boussole, 2));
            }
            bande.gameObject.AddComponent<RectMask2D>();
            _bousRail = UIFactory.Stretch(UIFactory.Rect("Rail", bande));
            for (int c = 0; c < 360; c += 5)
            {
                if (c % 45 == 0)
                {
                    bool principal = c % 90 == 0;
                    var t = UIFactory.Label(_bousRail, "Cap_" + c, Cardinaux[c / 45], principal ? 26 : 19, c == 0 ? RougeVif : Creme, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UIFactory.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(60, 34));
                    _graduations.Add((t.rectTransform, c, t, 1f));
                    var g = UIFactory.Image(_bousRail, "Cran_" + c, null, Creme);
                    UIFactory.Place(g.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 2), new Vector2(2, 9));
                    _graduations.Add((g.rectTransform, c, g, 0.9f));
                }
                else if (c % 15 == 0)
                {
                    var g = UIFactory.Image(_bousRail, "Grad_" + c, null, Creme);
                    UIFactory.Place(g.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 2), new Vector2(2, 11));
                    _graduations.Add((g.rectTransform, c, g, 0.7f));
                    if (c % 30 == 0)
                    {
                        var n = UIFactory.Label(_bousRail, "Deg_" + c, c.ToString(), 14, Creme, TextAnchor.MiddleCenter, false, FontStyle.Normal);
                        UIFactory.Place(n.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 7), new Vector2(40, 20));
                        _graduations.Add((n.rectTransform, c, n, 0.75f));
                    }
                }
                else
                {
                    var g = UIFactory.Image(_bousRail, "Grad_" + c, null, Creme);
                    UIFactory.Place(g.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 2), new Vector2(1, 5));
                    _graduations.Add((g.rectTransform, c, g, 0.45f));
                }
            }
            // aiguille de laiton au centre, cap chiffré dessous
            var aiguille = UIFactory.Image(bande, "Aiguille", pictos != null ? pictos.arrow : null, Laiton).rectTransform;
            UIFactory.Place(aiguille, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -7), new Vector2(16, 16));
            aiguille.localEulerAngles = new Vector3(0, 0, 180f);
            var trait = UIFactory.Image(bande, "Centre", null, new Color(Laiton.r, Laiton.g, Laiton.b, 0.9f));
            UIFactory.Place(trait.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(2, HautBande - 8));

            // bande des lieux, sous la boussole (cran sur le rail, pictogramme et étiquette dessous)
            _bousZone = UIFactory.Place(UIFactory.Rect("Lieux", _canvas), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -18 - HautBande - 2), new Vector2(Boussole, 50));
            _bousZone.gameObject.AddComponent<RectMask2D>();
            foreach (var l in lieux) _bousLieux.Add(NouvelleMarque(l, false));
            _bousObjectif = NouvelleMarque(null, true);
            _bordGauche = Contour(UIFactory.Label(_bousZone, "BordGauche", "", 18, RougeVif, TextAnchor.UpperLeft, false, FontStyle.Bold));
            UIFactory.Place(_bordGauche.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(4, -2), new Vector2(300, 26));
            _bordDroite = Contour(UIFactory.Label(_bousZone, "BordDroite", "", 18, RougeVif, TextAnchor.UpperRight, false, FontStyle.Bold));
            UIFactory.Place(_bordDroite.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-4, -2), new Vector2(300, 26));

            _bousCap = Contour(UIFactory.Label(_canvas, "Cap", "", 17, Laiton, TextAnchor.MiddleCenter, false, FontStyle.Bold));
            UIFactory.Place(_bousCap.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -18 - HautBande - 58), new Vector2(300, 22));
            _bousTexte = Contour(UIFactory.Label(_canvas, "Objectif", "", 28, new Color(0.98f, 0.93f, 0.8f), TextAnchor.MiddleCenter, false, FontStyle.Bold));
            UIFactory.Place(_bousTexte.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -18 - HautBande - 86), new Vector2(1100, 36));
        }

        Marque NouvelleMarque(Lieu l, bool objectif)
        {
            var m = new Marque { lieu = l };
            var col = objectif ? RougeVif : Creme;
            m.cran = UIFactory.Image(_bousRail, "Cran_" + (l?.nom ?? "Objectif"), null, col).rectTransform;
            UIFactory.Place(m.cran, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 0), new Vector2(objectif ? 4 : 3, objectif ? 18 : 12));
            m.img = UIFactory.Image(_bousZone, "Lieu_" + (l?.nom ?? "Objectif"), Picto(objectif || (l != null && l.arche)), col);
            m.icone = m.img.rectTransform;
            UIFactory.Place(m.icone, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -2), new Vector2(objectif ? 24 : 18, objectif ? 24 : 18));
            m.texte = Contour(UIFactory.Label(_bousZone, "Nom", "", objectif ? 18 : 15, col, TextAnchor.UpperCenter, false, FontStyle.Bold));
            m.etiquette = m.texte.rectTransform;
            UIFactory.Place(m.etiquette, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(200, 22));
            return m;
        }

        void ConstruireMedaillon()
        {
            var med = UIFactory.Place(UIFactory.Rect("Medaillon", _canvas), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 56), new Vector2(Medaillon, Medaillon));
            var papier = UIFactory.Image(med, "Papier", UIFactory.Dot, new Color(0.9f, 0.84f, 0.7f, 0.97f));
            UIFactory.Stretch(papier.rectTransform);
            var masque = UIFactory.Image(med, "Masque", UIFactory.Dot, Color.white);
            UIFactory.Stretch(masque.rectTransform, 6);
            masque.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            // fond plus grand que le masque : il peut tourner sans laisser de coin vide
            _medFond = UIFactory.Rect("Fond", masque.rectTransform).gameObject.AddComponent<RawImage>();
            _medFond.texture = fond; _medFond.raycastTarget = false;
            _medTournant = _medFond.rectTransform;
            UIFactory.Place(_medTournant, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (Medaillon - 12f) * 1.42f);
            var trace = UIFactory.Stretch(UIFactory.Rect("Trace", masque.rectTransform));
            for (int k = 0; k < 90; k++)
            {
                var p = UIFactory.Image(trace, "Pas", UIFactory.Dot, new Color(Encre.r, Encre.g, Encre.b, 0.55f)).rectTransform;
                UIFactory.Place(p, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4, 4));
                _medTrace.Add(p);
            }
            _medIcones = UIFactory.Stretch(UIFactory.Rect("Icones", masque.rectTransform));
            _medFleche = UIFactory.Image(masque.rectTransform, "Voyageur", pictos != null ? pictos.arrow : null, Rouge).rectTransform;
            UIFactory.Place(_medFleche, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            var anneau = UIFactory.Image(med, "Anneau", UIFactory.Theme != null ? UIFactory.Theme.medallion : null, new Color(0.25f, 0.16f, 0.09f, 0.95f));
            UIFactory.Stretch(anneau.rectTransform, -10);
            // le nord tourne sur l'anneau
            var nord = Contour(UIFactory.Label(med, "Nord", "N", 22, RougeVif, TextAnchor.MiddleCenter, false, FontStyle.Bold), 0.9f);
            _medNord = UIFactory.Place(nord.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            var touches = UIFactory.Label(med, "Touches", "[M] Carte du désert", 21, Creme, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(touches.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(280, 24));
            touches.gameObject.AddComponent<Shadow>();
            _medCible = UIFactory.Image(med, "Objectif", Picto(true), Rouge).rectTransform;
            UIFactory.Place(_medCible, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
        }

        void ConstruireGrandeCarte()
        {
            _grande = UIFactory.Stretch(UIFactory.Rect("GrandeCarte", _canvas));
            _grandeGroupe = _grande.gameObject.AddComponent<CanvasGroup>();
            var voile = UIFactory.Image(_grande, "Voile", null, new Color(0.04f, 0.03f, 0.02f, 0.75f));
            UIFactory.Stretch(voile.rectTransform);
            var page = UIFactory.Place(UIFactory.Rect("Page", _grande), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(Grande + 520, Grande + 150));
            var parchemin = UIFactory.Image(page, "Parchemin", UIFactory.Theme != null ? UIFactory.Theme.parchment : null, UIFactory.Theme != null && UIFactory.Theme.parchment != null ? Color.white : new Color(0.93f, 0.87f, 0.74f, 0.98f));
            UIFactory.Stretch(parchemin.rectTransform);
            var titre = UIFactory.Label(page, "Titre", "Le Grand Erg Oriental — environs de Douz", 40, Encre, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(titre.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(1200, 50));

            var cadre = UIFactory.Image(page, "Cadre", null, new Color(0.3f, 0.2f, 0.1f, 0.9f));
            UIFactory.Place(cadre.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-230, -20), new Vector2(Grande + 10, Grande + 10));
            _carte = UIFactory.Place(UIFactory.Rect("Carte", page), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-230, -20), new Vector2(Grande, Grande));
            _carteImg = _carte.gameObject.AddComponent<RawImage>(); _carteImg.texture = fond; _carteImg.raycastTarget = false;
            _carte.gameObject.AddComponent<RectMask2D>();
            _carteIcones = UIFactory.Stretch(UIFactory.Rect("Icones", _carte));
            for (int k = 0; k < 300; k++)
            {
                var p = UIFactory.Image(_carteIcones, "Pas", UIFactory.Dot, new Color(Encre.r, Encre.g, Encre.b, 0.45f)).rectTransform;
                UIFactory.Place(p, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4, 4));
                _carteTrace.Add(p);
            }
            for (int k = 0; k < 80; k++)
            {
                var p = UIFactory.Image(_carteIcones, "Pointille", UIFactory.Dot, new Color(Rouge.r, Rouge.g, Rouge.b, 0.85f)).rectTransform;
                UIFactory.Place(p, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 6));
                _pointilles.Add(p);
            }
            // lieux : icône sur la carte (nom et distance) et dans le médaillon
            foreach (var l in lieux)
            {
                var ic = UIFactory.Image(_carteIcones, "Lieu_" + l.nom, Picto(l.arche), l.objectif ? Rouge : Encre).rectTransform;
                UIFactory.Place(ic, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34, 34));
                var nom = UIFactory.Label(ic, "Nom", l.nom, 21, Encre, TextAnchor.UpperCenter, false, FontStyle.Bold);
                UIFactory.Place(nom.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(320, 50));
                nom.gameObject.AddComponent<Outline>().effectColor = new Color(Papier.r, Papier.g, Papier.b, 0.7f);
                var mi = UIFactory.Image(_medIcones, "Lieu_" + l.nom, Picto(l.arche), Encre).rectTransform;
                UIFactory.Place(mi, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22, 22));
                _icones.Add((l, mi, ic, nom));
            }
            _carteRepere = UIFactory.Image(_carteIcones, "Repere", pictos != null ? pictos.pin : null, Rouge).rectTransform;
            UIFactory.Place(_carteRepere, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(34, 34));
            _carteFleche = UIFactory.Image(_carteIcones, "Voyageur", pictos != null ? pictos.arrow : null, Rouge).rectTransform;
            UIFactory.Place(_carteFleche, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34, 34));

            // rose des vents, échelle (suit le zoom)
            var rose = UIFactory.Label(_carte, "Rose", "N", 26, Encre, TextAnchor.UpperCenter, false, FontStyle.Bold);
            UIFactory.Place(rose.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -10), new Vector2(40, 70));
            var barre = UIFactory.Image(_carte, "Echelle", null, new Color(Encre.r, Encre.g, Encre.b, 0.95f));
            _echelleBarre = UIFactory.Place(barre.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 20), new Vector2(100, 5));
            _echelleTexte = UIFactory.Label(_carte, "EchelleTexte", "", 20, Encre, TextAnchor.LowerLeft, false, FontStyle.Bold);
            UIFactory.Place(_echelleTexte.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 28), new Vector2(300, 26));

            var fiche = UIFactory.Place(UIFactory.Rect("Fiche", page), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, -20), new Vector2(420, Grande));
            _info = UIFactory.Label(fiche, "Info", "", 25, Encre, TextAnchor.UpperLeft, false, FontStyle.Normal);
            UIFactory.Stretch(_info.rectTransform);
            var aide = UIFactory.Label(page, "Aide", "[Clic] lieu : le suivre / ne plus le suivre  ·  [Clic] ailleurs : repère  ·  [X] effacer le suivi  ·  Molette : zoom  ·  [Clic droit] glisser : déplacer  ·  [C] recentrer  ·  [M] / Échap : fermer", 19, new Color(0.36f, 0.27f, 0.18f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(aide.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(1360, 30));
            _grande.gameObject.SetActive(false);
        }

        Sprite Picto(bool arche) => pictos == null ? UIFactory.Dot : arche ? (pictos.arch != null ? pictos.arch : pictos.pin) : (pictos.dot != null ? pictos.dot : UIFactory.Dot);

        // ================================================================== ouverture
        public void Ouvrir()
        {
            if (Ouverte || GameState.GameplayLocked) return;
            Ouverte = true; GameState.Lock();
            _grande.gameObject.SetActive(true); _grandeGroupe.alpha = 0f;
            if (_zoom > 1.01f) Centrer(UV(joueur.position));
            UIAudio.Play(UIAudio.Cue.Tick, 0.8f);
        }

        public void Fermer()
        {
            if (!Ouverte) return;
            Ouverte = false; GameState.Unlock();
            _grande.gameObject.SetActive(false);
        }

        public void PoserRepere(Vector3 monde)
        {
            if (Physics.Raycast(new Vector3(monde.x, 600f, monde.z), Vector3.down, out var h, 1200f, ~0, QueryTriggerInteraction.Ignore)) monde.y = h.point.y;
            Repere = monde; UIAudio.Play(UIAudio.Cue.Tick, 1f);
        }

        /// <summary>[X] : efface le repère, sinon arrête de suivre le lieu.</summary>
        /// <summary>Suit un lieu par son nom (la chasse au trésor propose sa prochaine étape) ; null : plus d'objectif suivi.</summary>
        public void SuivreLieu(string nom)
        {
            Repere = null;
            Suivi = string.IsNullOrEmpty(nom) ? null : lieux.Find(x => x.nom == nom && x.Visible);
        }

        public void EffacerRepere() { if (Repere.HasValue) Repere = null; else Suivi = null; }

        /// <summary>Clic sur un lieu : le suivre ; second clic sur le même : ne plus le suivre.</summary>
        public void Suivre(Lieu l) { Suivi = Suivi == l && !Repere.HasValue ? null : l; Repere = null; UIAudio.Play(UIAudio.Cue.Tick, 1.1f); }

        void OnDestroy() { if (Ouverte) GameState.Unlock(); }

        // ================================================================== image par image
        void Update()
        {
            if (_canvas == null || joueur == null) return;
            var input = InputReader.Instance;
            if (input != null && !GameState.ChangedThisFrame)
            {
                if (Ouverte && (input.MapPressed || input.CancelPressed)) Fermer();
                else if (!Ouverte && input.MapPressed) Ouvrir();
                if (input.ClearMarkerPressed) EffacerRepere();
            }
            if (Ouverte && input != null && input.ClickPressed) Cliquer(input.PointerPosition);
            if (Ouverte) { _grandeGroupe.alpha = Mathf.MoveTowards(_grandeGroupe.alpha, 1f, Time.unscaledDeltaTime * 6f); ZoomEtDeplacement(input != null ? input.PointerPosition : Vector2.zero); }

            Tracer();
            Arrivees();
            MajBoussole();
            MajMedaillon();
            if (Ouverte) MajGrandeCarte(input != null ? input.PointerPosition : Vector2.zero);

            _banniereTemps -= Time.unscaledDeltaTime;
            _banniereGroupe.alpha = Mathf.MoveTowards(_banniereGroupe.alpha, _banniereTemps > 0 ? 1f : 0f, Time.unscaledDeltaTime * 1.5f);
        }

        void Tracer()
        {
            var p = joueur.position;
            if (_trace.Count == 0 || Plat(p - _trace[^1]) > 4f) { _trace.Add(p); if (_trace.Count > 1500) _trace.RemoveAt(0); }
        }

        void Arrivees()
        {
            var p = joueur.position;
            if (Repere.HasValue && Plat(p - Repere.Value) < 6f) { Repere = null; Annoncer("Repère atteint"); }
            foreach (var l in lieux)
            {
                if (!l.Visible) continue;
                bool dedans = Plat(p - l.position) < l.rayonArrivee;
                if (dedans && _dernierAtteint != l) { _dernierAtteint = l; Annoncer(l.nom); if (Suivi == l && !Repere.HasValue) Suivi = null; }
                else if (!dedans && _dernierAtteint == l && Plat(p - l.position) > l.rayonArrivee + 15f) _dernierAtteint = null;
            }
        }

        static float Plat(Vector3 d) => new Vector2(d.x, d.z).magnitude;

        void Annoncer(string texte) { _banniere.text = texte; _banniereTemps = 3.5f; }

        float Lacet { get { var cam = Camera.main; return cam != null ? cam.transform.eulerAngles.y : joueur.eulerAngles.y; } }

        // ------------------------------------------------------------------ boussole
        void MajBoussole()
        {
            float lacet = Lacet, k = Boussole / DegresVisibles, demi = DegresVisibles * 0.5f;
            float Fondu(float d) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(demi * 0.55f, demi, Mathf.Abs(d)));
            foreach (var (rt, cap, g, a) in _graduations)
            {
                float d = Mathf.DeltaAngle(lacet, cap);
                bool on = Mathf.Abs(d) < demi + 4f;
                rt.gameObject.SetActive(on);
                if (!on) continue;
                rt.anchoredPosition = new Vector2(d * k, rt.anchoredPosition.y);
                var c = g.color; c.a = a * Fondu(d); g.color = c;
            }
            float cap0 = Mathf.Repeat(lacet, 360f);
            _bousCap.text = $"{Cardinaux[Mathf.RoundToInt(cap0 / 45f) % 8]}  {cap0:000}°";

            // lieux : les plus proches du centre d'abord, étiquettes sans chevauchement
            var occupe = new List<(float a, float b)>();
            var obj = Objectif;
            float dObj = 0f, dist = 0f; bool objVisible = false;
            if (obj.HasValue)
            {
                dist = Plat(obj.Value - joueur.position);
                dObj = Mathf.DeltaAngle(lacet, Cap(joueur.position, obj.Value));
                objVisible = Mathf.Abs(dObj) < demi - 4f;
                bool arrive = Suivi != null && !Repere.HasValue && dist < Suivi.rayonArrivee;
                Placer(_bousObjectif, dObj, objVisible, 1f, $"{CourtObjectif} · {Distance(dist)}", k);
                if (objVisible) { float x = dObj * k, w = 18f + 9f * _bousObjectif.texte.text.Length; occupe.Add((x - w / 2, x + w / 2)); }
                _bousObjectif.icone.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(Time.unscaledTime * 5f));
                _bordGauche.text = !objVisible && dObj < 0f ? $"« {CourtObjectif} · {Distance(dist)}" : "";
                _bordDroite.text = !objVisible && dObj > 0f ? $"{CourtObjectif} · {Distance(dist)} »" : "";
                _bousTexte.text = arrive ? $"{NomObjectif} — vous y êtes" : $"{NomObjectif} — {Distance(dist)}";
            }
            else
            {
                Placer(_bousObjectif, 0f, false, 0f, "", k);
                _bordGauche.text = _bordDroite.text = ""; _bousTexte.text = "";
            }
            var ordre = new List<(Marque m, float d)>();
            foreach (var m in _bousLieux) ordre.Add((m, Mathf.DeltaAngle(lacet, Cap(joueur.position, m.lieu.position))));
            ordre.Sort((a, b) => Mathf.Abs(a.d).CompareTo(Mathf.Abs(b.d)));
            foreach (var (m, d) in ordre)
            {
                float dl = Plat(m.lieu.position - joueur.position);
                bool suivi = Suivi == m.lieu && !Repere.HasValue;
                bool on = m.lieu.Visible && !suivi && Mathf.Abs(d) < demi - 4f && dl > m.lieu.rayonArrivee;
                string texte = $"{m.lieu.Court} · {Distance(dl)}";
                float x = d * k, w = 16f + 8f * texte.Length;
                bool libre = true;
                foreach (var (a, b) in occupe) if (x + w / 2 > a && x - w / 2 < b) { libre = false; break; }
                if (on && libre) occupe.Add((x - w / 2, x + w / 2));
                Placer(m, d, on, Fondu(d), libre ? texte : "", k);
            }
        }

        void Placer(Marque m, float d, bool on, float alpha, string texte, float k)
        {
            m.cran.gameObject.SetActive(on); m.icone.gameObject.SetActive(on); m.etiquette.gameObject.SetActive(on && texte.Length > 0);
            if (!on) return;
            float x = d * k;
            m.cran.anchoredPosition = new Vector2(x, 0f);
            m.icone.anchoredPosition = new Vector2(x, m.icone.anchoredPosition.y);
            m.etiquette.anchoredPosition = new Vector2(x, m.etiquette.anchoredPosition.y);
            m.texte.text = texte;
            foreach (Graphic g in new Graphic[] { m.img, m.texte, m.cran.GetComponent<Image>() }) { var c = g.color; c.a = Mathf.Max(0.25f, alpha); g.color = c; }
        }

        // ------------------------------------------------------------------ médaillon
        void MajMedaillon()
        {
            var c = UV(joueur.position);
            float w = fenetreMedaillon / mondeTaille, S = Medaillon - 12f, rayon = S * 0.5f - 14f;
            float rot = medaillonTournant ? Lacet : 0f;
            _medFond.uvRect = new Rect(c.x - w * 0.71f, c.y - w * 0.71f, w * 1.42f, w * 1.42f);
            _medTournant.localEulerAngles = new Vector3(0, 0, rot);
            _medFleche.localEulerAngles = new Vector3(0, 0, -(joueur.eulerAngles.y - rot));
            _medNord.anchoredPosition = Tourner(new Vector2(0f, Medaillon * 0.5f + 2f), rot);
            Vector2 Ecran(Vector3 monde) => Tourner((UV(monde) - c) / w * S, rot);

            foreach (var (l, med, _, _) in _icones)
            {
                var v = Ecran(l.position);
                bool dedans = v.magnitude < rayon;
                med.gameObject.SetActive(l.Visible && !(Suivi == l && !Repere.HasValue));
                med.anchoredPosition = dedans ? v : v.normalized * rayon;
                med.localScale = Vector3.one * (dedans ? 1f : 0.72f);
            }
            // chemin parcouru
            int n = 0;
            for (int i = _trace.Count - 1; i >= 0 && n < _medTrace.Count; i--)
            {
                var v = Ecran(_trace[i]);
                if (v.magnitude > rayon + 6f) break;
                _medTrace[n].gameObject.SetActive(true); _medTrace[n].anchoredPosition = v; n++;
            }
            for (int i = n; i < _medTrace.Count; i++) _medTrace[i].gameObject.SetActive(false);

            var obj = Objectif;
            _medCible.gameObject.SetActive(obj.HasValue);
            if (obj.HasValue)
            {
                var v = Ecran(obj.Value);
                bool bord = v.magnitude > rayon;
                if (bord) v = v.normalized * (S * 0.5f + 4f);
                _medCible.anchoredPosition = v;
                _medCible.localScale = Vector3.one * (bord ? 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f) : 1f);
            }
        }

        // ------------------------------------------------------------------ grande carte
        Vector2 SurCarte(Vector3 monde) => (UV(monde) - _centreUV) * _zoom * Grande;

        void Centrer(Vector2 uv)
        {
            float demi = 0.5f / _zoom;
            _centreUV = new Vector2(Mathf.Clamp(uv.x, demi, 1f - demi), Mathf.Clamp(uv.y, demi, 1f - demi));
        }

        void ZoomEtDeplacement(Vector2 pointeur)
        {
            var souris = Mouse.current;
            bool dessus = RectTransformUtility.ScreenPointToLocalPointInRectangle(_carte, pointeur, null, out var local) && _carte.rect.Contains(local);
            if (souris != null)
            {
                float molette = souris.scroll.ReadValue().y;
                if (dessus && Mathf.Abs(molette) > 0.01f)
                {
                    var uvSous = _centreUV + local / (Grande * _zoom);
                    _zoom = Mathf.Clamp(_zoom * (molette > 0 ? 1.3f : 1f / 1.3f), 1f, 6f);
                    Centrer(uvSous - local / (Grande * _zoom));
                }
                if (souris.rightButton.isPressed)
                {
                    float echelle = _canvas.lossyScale.x > 0 ? _canvas.lossyScale.x : 1f;
                    Centrer(_centreUV - souris.delta.ReadValue() / echelle / (Grande * _zoom));
                }
            }
            if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame) Centrer(UV(joueur.position));
            Centrer(_centreUV);
            float w = 1f / _zoom;
            _carteImg.uvRect = new Rect(_centreUV.x - w * 0.5f, _centreUV.y - w * 0.5f, w, w);
            // échelle : une longueur ronde de 80 à 200 px
            float pxParM = Grande * _zoom / mondeTaille, L = 25f;
            foreach (float cand in new[] { 25f, 50f, 100f, 200f, 500f }) { L = cand; if (cand * pxParM >= 80f) break; }
            _echelleBarre.sizeDelta = new Vector2(L * pxParM, 5f);
            _echelleTexte.text = $"{L:0} m";
        }

        void MajGrandeCarte(Vector2 pointeur)
        {
            var pj = SurCarte(joueur.position);
            _carteFleche.anchoredPosition = pj;
            _carteFleche.localEulerAngles = new Vector3(0, 0, -joueur.eulerAngles.y);
            _carteFleche.SetAsLastSibling();
            _carteRepere.gameObject.SetActive(Repere.HasValue);
            if (Repere.HasValue) _carteRepere.anchoredPosition = SurCarte(Repere.Value);

            // chemin parcouru (au plus 300 points, répartis sur toute la trace)
            int pasTrace = Mathf.Max(1, Mathf.CeilToInt(_trace.Count / (float)_carteTrace.Count));
            int n = 0;
            for (int i = 0; i < _trace.Count && n < _carteTrace.Count; i += pasTrace) { _carteTrace[n].gameObject.SetActive(true); _carteTrace[n].anchoredPosition = SurCarte(_trace[i]); n++; }
            for (int i = n; i < _carteTrace.Count; i++) _carteTrace[i].gameObject.SetActive(false);

            var obj = Objectif;
            if (obj.HasValue)
            {
                var po = SurCarte(obj.Value);
                float L = Vector2.Distance(pj, po);
                int np = Mathf.Min(_pointilles.Count, Mathf.FloorToInt(L / 14f));
                float decal = Time.unscaledTime * 0.6f % 1f;
                for (int k = 0; k < _pointilles.Count; k++)
                {
                    bool on = k < np && L > 30f;
                    _pointilles[k].gameObject.SetActive(on);
                    if (on) _pointilles[k].anchoredPosition = Vector2.Lerp(pj, po, (k + decal) / Mathf.Max(np, 1));
                }
            }
            else foreach (var p in _pointilles) p.gameObject.SetActive(false);

            Lieu survol = null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_carte, pointeur, null, out var local))
                foreach (var (l, _, ic, _) in _icones) if (l.Visible && Vector2.Distance(local, ic.anchoredPosition) < 26f) survol = l;
            foreach (var (l, _, ic, nom) in _icones)
            {
                ic.gameObject.SetActive(l.Visible); nom.gameObject.SetActive(l.Visible);
                if (!l.Visible) continue;
                ic.anchoredPosition = SurCarte(l.position);
                bool suivi = Suivi == l && !Repere.HasValue;
                ic.GetComponent<Image>().color = suivi ? Rouge : Encre;
                nom.color = suivi ? Rouge : Encre;
                nom.text = $"{l.nom}\n<size=17>{Distance(Plat(l.position - joueur.position))}</size>";
                ic.localScale = Vector3.one * (l == survol ? 1.25f : suivi ? 1f + 0.1f * Mathf.Sin(Time.unscaledTime * 4f) : 1f);
            }

            var montre = survol ?? (Repere.HasValue ? null : Suivi);
            string texte;
            if (montre != null)
            {
                float d = Plat(montre.position - joueur.position);
                string etat = Suivi == montre && !Repere.HasValue ? "<color=#9E2B17>Objectif suivi</color>" : "Clic : suivre ce lieu";
                if (Suivi == montre && !Repere.HasValue) etat += " · clic : ne plus le suivre";
                texte = $"<size=32><b>{montre.nom}</b></size>\n{etat}\n\nÀ {Distance(d)}, vers le {Rose(Cap(joueur.position, montre.position))}\n\n{montre.detail}";
            }
            else if (Repere.HasValue)
            {
                float d = Plat(Repere.Value - joueur.position);
                texte = $"<size=32><b>Votre repère</b></size>\n<color=#9E2B17>Objectif suivi</color>\n\nÀ {Distance(d)}, vers le {Rose(Cap(joueur.position, Repere.Value))}\n\n[X] pour l'effacer et revenir au lieu suivi.";
            }
            else texte = "<size=32><b>Le Grand Erg</b></size>\n\nCliquez sur un lieu pour le suivre, ou n'importe où pour poser un repère.";
            // tous les lieux autour du voyageur, du plus proche au plus loin
            var tri = new List<Lieu>(lieux);
            tri.Sort((a, b) => Plat(a.position - joueur.position).CompareTo(Plat(b.position - joueur.position)));
            texte += "\n\n<b>Autour de vous</b>";
            foreach (var l in tri)
            {
                if (!l.Visible) continue;
                bool suivi = Suivi == l && !Repere.HasValue;
                string ligne = $"{l.nom} — {Distance(Plat(l.position - joueur.position))}, {Rose(Cap(joueur.position, l.position))}";
                texte += "\n" + (suivi ? $"<color=#9E2B17>» {ligne}</color>" : $"· {ligne}");
            }
            _info.text = texte;
        }

        static string Rose(float cap)
        {
            string[] noms = { "nord", "nord-est", "est", "sud-est", "sud", "sud-ouest", "ouest", "nord-ouest" };
            int i = Mathf.RoundToInt(Mathf.Repeat(cap, 360f) / 45f) % 8;
            return noms[i];
        }

        void Cliquer(Vector2 ecran)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(_carte, ecran, null)) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_carte, ecran, null, out var local);
            foreach (var (l, _, ic, _) in _icones)
                if (l.Visible && Vector2.Distance(local, ic.anchoredPosition) < 26f) { Suivre(l); return; }
            PoserRepere(Monde(_centreUV + local / (Grande * _zoom)));
        }
    }
}
