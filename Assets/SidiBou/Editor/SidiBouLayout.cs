using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Plan du niveau 2 : Sidi Bou Saïd, en six zones jouables reliées entre elles.
    /// Toutes les cotes sont en mètres. Repère : X = est (falaise et golfe), Z = nord (phare), Y = altitude relative.
    /// Y = 0 : seuil de la porte bleue d'arrivée. La mer est à Y = -80 : le haut du village (Y ≈ 14) est donc
    /// à environ 95 m au-dessus de l'eau, dans la fourchette des sources (98 à 130 m selon le point de mesure).
    ///
    /// Tracé : enchaînement réel compressé d'environ 1:2 (rue qui monte, place avec les marches du café,
    /// terrasses sur la falaise), en reconstitution du XVIIIᵉ siècle (voir la note d'époque dans le builder).
    ///   Zone 1 — Entrée : placette de la porte bleue, bas de la rue, trouée vers la mer.
    ///   Zone 2 — Ruelles : ruelle ouest et sa placette, ruelle de la maison à cour, impasses.
    ///   Zone 3 — Artisans : la rue principale commerçante et la ruelle des artisans.
    ///   Zone 4 — Place et café : la place, les marches et le café à nattes.
    ///   Zone 5 — Belvédère : la montée et les terrasses en cascade sur la falaise.
    ///   Zone 6 — Côte : l'escalier de la falaise, puis (après un court fondu) la crique des pêcheurs.
    /// </summary>
    public static class SidiBouLayout
    {
        public const float NiveauMer = -80f;
        /// <summary>Bord de la falaise au droit du village : au-delà, le terrain plonge vers la mer.</summary>
        public const float BordFalaiseX = 67f;
        /// <summary>Emprise du village dense (tout ce qui n'est pas une rue y est bâti).</summary>
        public static readonly Rect EmpriseVillage = Rect.MinMaxRect(-74f, -72f, 66f, 62f);

        public enum Type { Rampe, Marches }

        public static readonly string[] NomsZones =
        {
            "", "Zone 1 — L'entrée du village", "Zone 2 — Les ruelles", "Zone 3 — Le quartier des artisans",
            "Zone 4 — La place et le café", "Zone 5 — Le belvédère", "Zone 6 — La descente vers la crique",
        };

        /// <summary>Un tronçon de rue droit, de a vers b, en rampe pavée ou en marches.</summary>
        public class Troncon
        {
            public string nom; public int zone;
            public Vector3 a, b;
            public float largeur;
            public Type type;
            public bool batiG = true, batiD = true;   // façades de part et d'autre (G/D en regardant de a vers b)
            public bool murG, murD;                   // murets naturels (avec ouvertures automatiques)
            public bool commerce;                     // boutiques sur les façades
            public bool jetee;                        // jetée de pierre (au-dessus de l'eau)
        }

        /// <summary>Une aire plane rectangulaire (place, terrasse, cour). Le dessus est à centre.y.</summary>
        public class Aire
        {
            public string nom; public int zone;
            public Vector3 centre;
            public Vector2 taille; // x, z
            // bords : 0 = sud (-Z), 1 = est (+X), 2 = nord (+Z), 3 = ouest (-X)
            public bool[] ouvert = new bool[4];   // pas de façade sur ce bord
            public bool[] mur = new bool[4];      // muret naturel sur ce bord (ouvertures automatiques)
            public float hauteurBatiFixe = 0f;    // > 0 : hauteur imposée des façades
            public bool horsVillage;              // crique : pas de façades du tout
            public Rect Rect => new Rect(centre.x - taille.x / 2, centre.z - taille.y / 2, taille.x, taille.y);
        }

        /// <summary>Muret droit explicite (bord des terrasses du belvédère).</summary>
        public struct Muret { public Vector3 a, b; public float hauteur; }
        /// <summary>Emprise réservée : rien n'y est bâti (monument construit à part, ou vue à préserver).</summary>
        public struct Reserve { public string nom; public Rect rect; }
        /// <summary>Arc ou passage couvert (sabat) enjambant un tronçon, à la fraction t de sa longueur.</summary>
        public struct Arc { public string troncon; public float t; public float epaisseur; }
        /// <summary>Passage avec fondu entre deux points (l'escalier de la falaise est trop long pour être joué en entier).</summary>
        public struct Passage { public string nom, invite; public Vector3 depart, arrivee; public float capDepart, capArrivee; }
        /// <summary>Point de vue remarquable (futures interactions « Observer »).</summary>
        public struct PointDeVue { public string nom; public Vector3 pos; public Vector3 regard; public int zone; }

        public static readonly List<Troncon> Troncons = new();
        public static readonly List<Aire> Aires = new();
        public static readonly List<Muret> Murets = new();
        public static readonly List<Reserve> Reserves = new();
        public static readonly List<Arc> Arcs = new();
        public static readonly List<Passage> Passages = new();
        public static readonly List<PointDeVue> PointsDeVue = new();

        static SidiBouLayout() => Definir();

        static List<Troncon> Chaine(string nom, int zone, float largeur, Type[] types, params Vector3[] noeuds)
        {
            var l = new List<Troncon>();
            for (int i = 0; i < noeuds.Length - 1; i++)
            {
                var t = new Troncon { nom = $"{nom}_{i + 1:00}", zone = zone, a = noeuds[i], b = noeuds[i + 1], largeur = largeur, type = types[Mathf.Min(i, types.Length - 1)] };
                Troncons.Add(t); l.Add(t);
            }
            return l;
        }

        static Aire AireXZ(string nom, int zone, float xMin, float xMax, float zMin, float zMax, float y)
        {
            var a = new Aire { nom = nom, zone = zone, centre = new Vector3((xMin + xMax) / 2, y, (zMin + zMax) / 2), taille = new Vector2(xMax - xMin, zMax - zMin) };
            Aires.Add(a);
            return a;
        }

        static readonly Type R = Type.Rampe, M = Type.Marches;

        static void Definir()
        {
            // ================================================================ ZONE 1 : l'entrée
            // Placette de la porte bleue. Son bord est s'ouvre sur un muret : par-dessus les toits qui descendent
            // vers le sud-est, un premier aperçu de la mer (la trouée est réservée, la pente y est abaissée).
            var arrivee = AireXZ("Z1_Arrivee", 1, -53.5f, -46.5f, -64f, -58f, 0f);
            arrivee.ouvert[1] = true; arrivee.mur[1] = true;
            Reserves.Add(new Reserve { nom = "Trouee_VueSurLaMer", rect = Rect.MinMaxRect(-46.5f, -74f, -24f, -58.5f) });
            var basRue = Chaine("Z1_BasDeLaRue", 1, 4.0f, new[] { R, R }, new Vector3(-50f, 0f, -58f), new Vector3(-48f, 0.8f, -48f), new Vector3(-44.5f, 1.7f, -39f));
            foreach (var t in basRue) t.commerce = true;

            // ================================================================ ZONE 3 : le quartier des artisans
            // Environnement 1 : la rue principale commerçante, ouverte (pas un souk couvert), qui monte vers la place.
            var rue = Chaine("Z3_RuePrincipale", 3, 4.2f, new[] { R, M, R, R },
                new Vector3(-44.5f, 1.7f, -39f), new Vector3(-41f, 2.6f, -30f), new Vector3(-31f, 4.6f, -13f),
                new Vector3(-21f, 6.6f, 1f), new Vector3(-12f, 8f, 13f));
            foreach (var t in rue) t.commerce = true;
            // Environnement 2 : la ruelle des artisans, étroite et intime (potier, cages, tissage, bijoux, bois d'olivier).
            // Elle quitte la rue principale au milieu des longues marches et rejoint la place par le sud : une boucle.
            var ruelleArt = Chaine("Z3_RuelleDesArtisans", 3, 2.6f, new[] { R, R, R, M, R },
                new Vector3(-36f, 3.6f, -21.5f), new Vector3(-26f, 4.2f, -24.5f), new Vector3(-16f, 5.0f, -17f),
                new Vector3(-11f, 6.0f, -8f), new Vector3(-7f, 8f, 3f), new Vector3(-4f, 8f, 13f));
            foreach (var t in ruelleArt) t.commerce = true;
            Arcs.Add(new Arc { troncon = "Z3_RuelleDesArtisans_02", t = 0.65f, epaisseur = 2.4f });

            // ================================================================ ZONE 2 : les ruelles
            Chaine("Z2_RuelleOuest", 2, 2.8f, new[] { R, R, R },
                new Vector3(-46f, 1.5f, -41f), new Vector3(-54f, 1.8f, -37f), new Vector3(-60f, 2.0f, -38.5f), new Vector3(-65.5f, 2.0f, -31.5f));
            AireXZ("Z2_PlacetteDuPuits", 2, -70f, -62f, -31f, -24f, 2.0f);
            Arcs.Add(new Arc { troncon = "Z2_RuelleOuest_02", t = 0.5f, epaisseur = 3.2f });
            Chaine("Z2_ImpasseDeLaPlace", 2, 2.6f, new[] { R, R }, new Vector3(2f, 8f, 13f), new Vector3(9f, 7.6f, 5f), new Vector3(13f, 7.4f, 2f));
            // la ruelle de la maison à cour (inspirée des grandes demeures comme Dar El Annabi, sans la reproduire)
            Chaine("Z2_RuelleDeLaMaison", 2, 3f, new[] { R, R, R },
                new Vector3(-14f, 8f, 24f), new Vector3(-24f, 8.8f, 28f), new Vector3(-31f, 9.4f, 40f), new Vector3(-34f, 9.4f, 40f));
            Arcs.Add(new Arc { troncon = "Z2_RuelleDeLaMaison_02", t = 0.55f, epaisseur = 2.8f });
            var sqifa = AireXZ("Z2_Sqifa", 2, -37f, -34f, 38.8f, 41.2f, 9.4f); // vestibule d'entrée (sqifa)
            sqifa.hauteurBatiFixe = 6.8f;
            var cour = AireXZ("Z2_CourDeLaMaison", 2, -46f, -37f, 35.5f, 44.5f, 9.4f);
            cour.hauteurBatiFixe = 6.8f;

            // ================================================================ ZONE 4 : la place et le café
            AireXZ("Z4_Place", 4, -14f, 4f, 13f, 27f, 8f);
            // les marches de pierre qui montent au café à nattes (installé, selon la tradition, dans l'ancienne entrée de la mosquée)
            Troncons.Add(new Troncon { nom = "Z4_MarchesDuCafe", zone = 4, a = new Vector3(-6f, 8f, 27f), b = new Vector3(-6f, 11.2f, 34f), largeur = 4f, type = M });
            AireXZ("Z4_PalierDuCafe", 4, -10f, -2f, 34f, 38f, 11.2f);
            Reserves.Add(new Reserve { nom = "Mosquee_Zaouia", rect = Rect.MinMaxRect(-17f, 28f, -10.5f, 38f) });
            Reserves.Add(new Reserve { nom = "Coupole_Place", rect = Rect.MinMaxRect(4.2f, 24.5f, 9.2f, 29.5f) });

            // ================================================================ ZONE 5 : le belvédère
            Chaine("Z5_MonteeAuBelvedere", 5, 3.2f, new[] { R, M, R },
                new Vector3(4f, 8f, 20f), new Vector3(13f, 9f, 22f), new Vector3(21f, 12.4f, 24f), new Vector3(35f, 14f, 24f));
            float[] xs = { 35f, 45f, 53f, 60f, BordFalaiseX };
            float[] ys = { 14f, 12.6f, 11.2f, 9.8f };
            for (int i = 0; i < 4; i++)
            {
                var t = AireXZ($"Z5_Terrasse{i}", 5, xs[i], xs[i + 1], 17f, 31f, ys[i]);
                t.ouvert[1] = true;               // bord est : la vue, protégée par un muret
                if (i > 0) t.ouvert[3] = true;    // bord ouest : le mur de soutènement du gradin supérieur
                t.hauteurBatiFixe = 3.2f;         // salles basses autour des gradins : la vue reste dégagée
                float x = xs[i + 1];
                if (i < 3)
                {
                    Murets.Add(new Muret { a = new Vector3(x, ys[i], 17f), b = new Vector3(x, ys[i], 18.2f), hauteur = 1f });
                    Murets.Add(new Muret { a = new Vector3(x, ys[i], 20.4f), b = new Vector3(x, ys[i], 31f), hauteur = 1f });
                    Troncons.Add(new Troncon { nom = $"Z5_Escalier{i}", zone = 5, a = new Vector3(x, ys[i], 19.3f), b = new Vector3(x + 2.5f, ys[i + 1], 19.3f), largeur = 2.2f, type = M, batiG = false, batiD = false, murG = true, murD = true });
                }
                else Murets.Add(new Muret { a = new Vector3(x, ys[i], 17f), b = new Vector3(x, ys[i], 31f), hauteur = 1f });
            }
            // la ruelle du phare : un cul-de-sac au nord, où viendra la porte du niveau suivant
            Chaine("Z2_RuelleDuPhare", 2, 3f, new[] { R, R }, new Vector3(40f, 14f, 31f), new Vector3(40f, 15f, 42f), new Vector3(31f, 15.6f, 50f));
            AireXZ("Z2_ImpasseDuPhare", 2, 27f, 33f, 49f, 54f, 15.6f);

            // ================================================================ ZONE 6 : la descente vers la crique
            // L'escalier longe le haut de la falaise (muret côté vide) jusqu'à un palier en surplomb, d'où l'on voit la crique.
            var desc = Chaine("Z6_EscalierDeLaFalaise", 6, 2.4f, new[] { M, R, M, R },
                new Vector3(63.5f, 9.8f, 17f), new Vector3(62.5f, 5.0f, 4f), new Vector3(61.5f, 5.0f, 1.5f), new Vector3(60.5f, 0.2f, -11f), new Vector3(62f, 0.2f, -15.5f));
            foreach (var t in desc) { t.batiG = false; t.murG = true; } // côté est (gauche en descendant vers le sud) : le vide
            var palierHaut = AireXZ("Z6_PalierEnSurplomb", 6, 60f, 66f, -19f, -13f, 0.2f);
            palierHaut.ouvert[1] = true; palierHaut.mur[1] = true;
            Reserves.Add(new Reserve { nom = "Bord_De_Falaise_Haut", rect = Rect.MinMaxRect(63.8f, 4f, 67f, 17f) });
            Reserves.Add(new Reserve { nom = "Bord_De_Falaise_Bas", rect = Rect.MinMaxRect(62.8f, -13f, 67f, 4f) });

            // En bas (après le fondu) : la crique des pêcheurs, une plate-forme rocheuse au pied de la falaise,
            // une jetée de pierre et l'escalier taillé dans le rocher qui remonte (jusqu'au passage de retour).
            var crique = AireXZ("Z6_Crique", 6, 72f, 84f, -30f, -16f, NiveauMer + 1f);
            crique.horsVillage = true; crique.mur = new[] { true, true, true, true };
            var jetee = Chaine("Z6_JeteeDePierre", 6, 2.4f, new[] { R }, new Vector3(84f, NiveauMer + 1f, -23f), new Vector3(99f, NiveauMer + 0.9f, -23f));
            foreach (var t in jetee) { t.batiG = t.batiD = false; t.murG = t.murD = true; t.jetee = true; }
            var montee = Chaine("Z6_EscalierTailleDansLeRocher", 6, 2.2f, new[] { M }, new Vector3(76.5f, NiveauMer + 1f, -17f), new Vector3(72f, NiveauMer + 3.5f, -12f));
            foreach (var t in montee) { t.batiG = t.batiD = false; t.murG = t.murD = true; }
            var palierBas = AireXZ("Z6_PalierDuRocher", 6, 69.5f, 73.5f, -12f, -8f, NiveauMer + 3.5f);
            palierBas.horsVillage = true; palierBas.mur = new[] { true, true, true, true };

            Passages.Add(new Passage { nom = "Passage_VersLaCrique", invite = "Descendre vers la crique", depart = new Vector3(63.8f, 0.2f, -17.6f), capDepart = 160f, arrivee = new Vector3(71.6f, NiveauMer + 3.5f, -10f), capArrivee = 150f });
            Passages.Add(new Passage { nom = "Passage_VersLeVillage", invite = "Remonter au village", depart = new Vector3(70.3f, NiveauMer + 3.5f, -8.9f), capDepart = 315f, arrivee = new Vector3(62.4f, 0.2f, -16.2f), capArrivee = 300f });

            // ================================================================ points de vue
            PointsDeVue.Add(new PointDeVue { nom = "PointDeVue_1_TroueeDeLEntree", zone = 1, pos = new Vector3(-47.3f, 0f, -61f), regard = new Vector3(60f, -60f, -95f) });
            PointsDeVue.Add(new PointDeVue { nom = "PointDeVue_5_LeBelvedere", zone = 5, pos = new Vector3(66f, 9.8f, 24f), regard = new Vector3(400f, -60f, -300f) });
            PointsDeVue.Add(new PointDeVue { nom = "PointDeVue_6_LaFalaise", zone = 6, pos = new Vector3(65.5f, 0.2f, -16f), regard = new Vector3(85f, -80f, -24f) });
        }

        // ==================================================================== requêtes géométriques
        /// <summary>Le point (x, z) est-il sur une surface praticable ? hauteur = la plus haute surface qui le contient.</summary>
        public static bool Praticable(Vector2 p, float marge, out float hauteur)
        {
            hauteur = float.MinValue; bool ok = false;
            foreach (var t in Troncons)
                if (DansTroncon(t, p, marge, out float h)) { ok = true; hauteur = Mathf.Max(hauteur, h); }
            foreach (var a in Aires)
            {
                var r = a.Rect;
                if (p.x >= r.xMin - marge && p.x <= r.xMax + marge && p.y >= r.yMin - marge && p.y <= r.yMax + marge) { ok = true; hauteur = Mathf.Max(hauteur, a.centre.y); }
            }
            // les noeuds entre deux tronçons sont couverts par un disque (pas de trou dans les virages)
            foreach (var t in Troncons)
                foreach (var n in new[] { t.a, t.b })
                    if ((new Vector2(n.x, n.z) - p).sqrMagnitude <= Sq(t.largeur * 0.5f + marge)) { ok = true; hauteur = Mathf.Max(hauteur, n.y); }
            return ok;
        }

        /// <summary>Comme <see cref="Praticable"/>, mais seulement les surfaces proches de l'altitude y (évite de confondre la crique et le village au-dessus).</summary>
        public static bool PraticableVers(Vector2 p, float y, float marge, float tolerance = 0.45f)
        {
            foreach (var t in Troncons) if (DansTroncon(t, p, marge, out float h) && Mathf.Abs(h - y) < tolerance) return true;
            foreach (var a in Aires)
            {
                var r = a.Rect;
                if (Mathf.Abs(a.centre.y - y) < tolerance && p.x >= r.xMin - marge && p.x <= r.xMax + marge && p.y >= r.yMin - marge && p.y <= r.yMax + marge) return true;
            }
            foreach (var t in Troncons)
                foreach (var n in new[] { t.a, t.b })
                    if (Mathf.Abs(n.y - y) < tolerance && (new Vector2(n.x, n.z) - p).sqrMagnitude <= Sq(t.largeur * 0.5f + marge)) return true;
            return false;
        }

        public static bool Reserve_(Vector2 p)
        {
            foreach (var r in Reserves) if (r.rect.Contains(p)) return true;
            return false;
        }

        public static Troncon TronconNomme(string nom) => Troncons.Find(t => t.nom == nom);

        public static bool DansTroncon(Troncon t, Vector2 p, float marge, out float h)
        {
            Vector2 a = new(t.a.x, t.a.z), b = new(t.b.x, t.b.z);
            Vector2 d = b - a; float len = d.magnitude; d /= len;
            Vector2 v = p - a;
            float s = Vector2.Dot(v, d);
            float lat = Mathf.Abs(d.x * v.y - d.y * v.x);
            h = Mathf.Lerp(t.a.y, t.b.y, Mathf.Clamp01(s / len));
            return s >= -marge && s <= len + marge && lat <= t.largeur * 0.5f + marge;
        }

        static float Sq(float x) => x * x;
    }
}
