using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Lieux de la scène (coordonnées x, z en mètres ; le relief donne la hauteur). Départ, parcours de test,
    /// affleurements et plans de caméra sont choisis sur la carte du relief (Screenshots/Sahara/Carte_Relief.png).
    /// </summary>
    public static class SaharaLieux
    {
        /// <summary>Demi-côté de la zone jouable (m) : au-delà, des limites invisibles ; le relief continue jusqu'à 3,8 km.</summary>
        public const float DemiJouable = 600f;

        static Vector2? _depart;
        public static Vector2 Depart => _depart ??= ChercherDepart();
        public static Vector3 DirectionDepart => new Vector3(DunesSA.Vent.x, 0, DunesSA.Vent.y);

        /// <summary>Un couloir plat près du centre, au pied d'un grand cordon (recherche sur le relief).</summary>
        static Vector2 ChercherDepart()
        {
            Vector2 meilleur = Vector2.zero; float score = float.MinValue;
            for (float x = -240; x <= 240; x += 8)
                for (float z = -240; z <= 240; z += 8)
                {
                    var e = DunesSA.Calculer(x, z);
                    if (e.couloir < 0.95f) continue;
                    float haut = 0;
                    for (float d = 20; d <= 220; d += 10)
                        haut = Mathf.Max(haut, DunesSA.Hauteur(x + DunesSA.Vent.x * d, z + DunesSA.Vent.y * d) - e.h);
                    float s = Mathf.Min(haut, 40f) - new Vector2(x, z).magnitude / 25f;
                    if (s > score) { score = s; meilleur = new Vector2(x, z); }
                }
            return meilleur;
        }

        /// <summary>Crête atteinte en montant le versant au vent depuis un point.</summary>
        public static Vector2 CreteEnAval(Vector2 p, float max = 260f)
        {
            Vector2 meilleur = p; float h = DunesSA.Hauteur(p.x, p.y); bool monte = false;
            for (float d = 4; d <= max; d += 2)
            {
                var q = p + DunesSA.Vent * d; float hq = DunesSA.Hauteur(q.x, q.y);
                if (hq > h) { h = hq; meilleur = q; monte = true; }
                else if (monte && hq < h - 3f) break;
            }
            return meilleur;
        }

        /// <summary>Un plan : zone (centre, taille, angle) et caméra ; cam et vise en (x, hauteur au-dessus du sol, z).</summary>
        public struct Plan
        {
            public string nom; public Vector2 zone, taille; public float angle; public int priorite;
            public Vector3 cam, vise; public float fov;
        }
        public static readonly List<Plan> Plans = new();
        public static readonly List<Plan> PlansControle = new();
        static Plan Controle(string nom, Vector2 cam, float hCam, Vector2 vise, float hVise, float fov) =>
            new Plan { nom = nom, cam = new Vector3(cam.x, hCam, cam.y), vise = new Vector3(vise.x, hVise, vise.y), fov = fov };

        public static readonly List<(string, Vector2)> Parcours = new();
        public static readonly List<Vector2> Affleurements = new();

        static Plan P(string nom, Vector2 zone, Vector2 taille, float angle, int priorite, Vector3 cam, Vector3 vise, float fov) =>
            new Plan { nom = nom, zone = zone, taille = taille, angle = angle, priorite = priorite, cam = cam, vise = vise, fov = fov };

        /// <summary>
        /// Le site : la grande dune du nord-est (crête à 52 m, de (314, 383) à (530, 174)) et le couloir à son pied
        /// (de (200, 335) à (420, 120)). Le voyageur arrive dans le couloir, le longe, gravit la face d'avalanche et suit la crête.
        /// Soleil à l'ouest (262°) : face d'avalanche (orientée sud-ouest) en pleine lumière rasante, versants au vent à contre-jour.
        /// </summary>
        public static void Preparer()
        {
            Parcours.Clear(); Affleurements.Clear(); Plans.Clear(); PlansControle.Clear();
            _depart = new Vector2(200f, 335f);

            Parcours.Add(("Couloir", new Vector2(330f, 212f)));
            Parcours.Add(("FondDuCouloir", new Vector2(418f, 126f)));
            Parcours.Add(("FaceDAvalanche", new Vector2(470f, 205f)));
            Parcours.Add(("Crete", new Vector2(503f, 235f)));
            Parcours.Add(("SommetDeLaDune", new Vector2(440f, 300f)));
            Parcours.Add(("LeLongDeLaCrete", new Vector2(394f, 385f)));

            // 1. arrivée : plan large depuis le versant au vent, au sud-ouest du couloir ; la grande dune barre l'horizon
            Plans.Add(P("1_Arrivee", new Vector2(222f, 312f), new Vector2(110f, 120f), 40f, 1,
                        new Vector3(138f, 5.5f, 238f), new Vector3(262f, 6f, 345f), 52f));
            // 2. couloir : au ras du plancher, vers le nord-ouest ; la face d'avalanche à droite, le soleil de face
            Plans.Add(P("2_Couloir", new Vector2(330f, 218f), new Vector2(70f, 170f), 130f, 1,
                        new Vector3(452f, 1.8f, 92f), new Vector3(300f, 3f, 248f), 44f));
            // 3. point haut : derrière le voyageur sur la crête, vers le sud-ouest : couloirs et cordons jusqu'à l'horizon
            Plans.Add(P("3_PointHaut", new Vector2(472f, 262f), new Vector2(80f, 120f), 40f, 2,
                        new Vector3(512f, 6f, 300f), new Vector3(330f, -6f, 90f), 56f));
            // 4. gros plan : la caméra posée sur le sable du couloir, les rides en premier plan, le voyageur qui passe
            Plans.Add(P("4_RidesDuCouloir", new Vector2(378f, 166f), new Vector2(46f, 46f), 130f, 3,
                        new Vector3(364f, 0.35f, 150f), new Vector3(392f, 0.6f, 182f), 40f));
            // 5. horizon : de loin, au vent ; le voyageur, minuscule sur la crête, se découpe sur le ciel du couchant
            Plans.Add(P("5_Horizon", new Vector2(418f, 345f), new Vector2(80f, 110f), 40f, 2,
                        new Vector3(610f, 3f, 400f), new Vector3(415f, 4f, 345f), 30f));

            PlansControle.Add(Controle("A_Couloir_VersLaGrandeDune", new Vector2(205f, 330f), 1.7f, new Vector2(430f, 330f), 22f, 55f));
            PlansControle.Add(Controle("B_Couloir_VersLeSoleil", new Vector2(205f, 330f), 1.7f, new Vector2(-90f, 290f), 10f, 55f));
            PlansControle.Add(Controle("C_Crete_VersLEst", new Vector2(440f, 300f), 1.8f, new Vector2(900f, 420f), 0f, 60f));
            PlansControle.Add(Controle("D_Avion_Oblique", new Vector2(120f, 40f), 150f, new Vector2(450f, 330f), 0f, 55f));
            PlansControle.Add(Controle("E_Sol_RidesAuVent", new Vector2(540f, 330f), 0.5f, new Vector2(520f, 300f), 2f, 50f));
            PlansControle.Add(Controle("F_Drinn_PiedDeDune", new Vector2(250f, 290f), 1.2f, new Vector2(275f, 310f), 0.2f, 50f));
        }
    }
}
