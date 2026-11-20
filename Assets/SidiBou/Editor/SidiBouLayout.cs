using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Plan du niveau 2 : Sidi Bou Saïd. Toutes les cotes sont en mètres.
    /// Repère : X = est (vers la falaise et le golfe), Z = nord (vers le phare), Y = altitude relative.
    /// L'origine Y = 0 est le seuil de la porte bleue d'arrivée (zone A). La mer est à Y = -80 :
    /// le haut du village (café, Y ≈ 14) se trouve donc à environ 95 m au-dessus de la mer,
    /// dans la fourchette donnée par les sources (98 à 130 m selon le point de référence).
    ///
    /// Le tracé suit l'enchaînement réel, compressé d'environ 1:2 pour tenir dans ~150 × 150 m :
    /// rue principale pavée qui monte (souk) → place avec les marches du café et le minaret de la zaouïa
    /// → ruelle et escalier vers les terrasses en cascade du café panoramique, sur la falaise à l'est.
    /// La maison à cour (zone E) s'ouvre sur une ruelle à l'ouest de la place.
    /// </summary>
    public static class SidiBouLayout
    {
        public const float NiveauMer = -80f;
        /// <summary>Bord de la falaise : au-delà, le terrain plonge vers la mer.</summary>
        public const float BordFalaiseX = 67f;
        /// <summary>Emprise du village dense (tout ce qui n'est pas une rue y est bâti).</summary>
        public static readonly Rect EmpriseVillage = Rect.MinMaxRect(-74f, -72f, 66f, 62f);

        public enum Type { Rampe, Marches }

        /// <summary>Un tronçon de rue droit, de a vers b, en rampe pavée ou en marches.</summary>
        public class Troncon
        {
            public string nom, zone;
            public Vector3 a, b;
            public float largeur;
            public Type type;
            public bool batiG = true, batiD = true; // façades de part et d'autre
        }

        /// <summary>Une aire plane rectangulaire (place, terrasse, cour). Le dessus est à centre.y.</summary>
        public class Aire
        {
            public string nom, zone;
            public Vector3 centre;
            public Vector2 taille; // x, z
            // bords ouverts (pas de façade) : 0 = sud (-Z), 1 = est (+X), 2 = nord (+Z), 3 = ouest (-X)
            public bool[] ouvert = new bool[4];
            public float hauteurBatiFixe = 0f; // > 0 : hauteur imposée des façades (ex. la maison à cour)
            public Rect Rect => new Rect(centre.x - taille.x / 2, centre.z - taille.y / 2, taille.x, taille.y);
        }

        /// <summary>Muret (parapet) : limite naturelle du niveau, là où la vue doit rester libre.</summary>
        public struct Muret { public Vector3 a, b; public float hauteur; }

        /// <summary>Emprise réservée à un monument construit à part (minaret, coupole...) : rien d'autre n'y est bâti.</summary>
        public struct Reserve { public string nom; public Rect rect; }

        public static readonly List<Troncon> Troncons = new();
        public static readonly List<Aire> Aires = new();
        public static readonly List<Muret> Murets = new();
        public static readonly List<Reserve> Reserves = new();

        static SidiBouLayout() => Definir();

        static void Chaine(string nom, string zone, float largeur, Type[] types, params Vector3[] noeuds)
        {
            for (int i = 0; i < noeuds.Length - 1; i++)
                Troncons.Add(new Troncon { nom = $"{nom}_{i + 1:00}", zone = zone, a = noeuds[i], b = noeuds[i + 1], largeur = largeur, type = types[Mathf.Min(i, types.Length - 1)] });
        }

        static Aire AireXZ(string nom, string zone, float xMin, float xMax, float zMin, float zMax, float y)
        {
            var a = new Aire { nom = nom, zone = zone, centre = new Vector3((xMin + xMax) / 2, y, (zMin + zMax) / 2), taille = new Vector2(xMax - xMin, zMax - zMin) };
            Aires.Add(a);
            return a;
        }

        static readonly Type R = Type.Rampe, M = Type.Marches;

        static void Definir()
        {
            // ---------------------------------------------------------------- zone A : l'arrivée
            // Petite placette au pied de la rue ; le joueur sort de la porte bleue percée dans le mur sud.
            AireXZ("A_Arrivee", "A", -53.5f, -46.5f, -64f, -58f, 0f);

            // ---------------------------------------------------------------- zone B : la rue principale du souk
            // ~82 m de long pour 8 m de dénivelé (pente 8 à 11 %), avec une volée de longues marches basses
            // (« pas d'âne ») au milieu, comme dans les rues en pente du village.
            Chaine("B_RueDuSouk", "B", 4.2f, new[] { R, R, M, R, R },
                new Vector3(-50f, 0f, -58f), new Vector3(-48f, 0.8f, -48f), new Vector3(-41f, 2.6f, -30f),
                new Vector3(-31f, 4.6f, -13f), new Vector3(-21f, 6.6f, 1f), new Vector3(-12f, 8f, 13f));
            // ruelles secondaires et culs-de-sac (exploration)
            Chaine("B_RuelleOuest", "B", 2.8f, new[] { R, R },
                new Vector3(-46.5f, 1.4f, -42f), new Vector3(-60f, 2.0f, -38f), new Vector3(-64f, 2.0f, -30f));
            Chaine("B_ImpasseEst", "B", 2.6f, new[] { R, R },
                new Vector3(-36f, 3.6f, -21.5f), new Vector3(-24f, 4.2f, -26f), new Vector3(-20f, 4.6f, -18f));

            // ---------------------------------------------------------------- zone C : la place et ses marches
            var place = AireXZ("C_Place", "C", -14f, 4f, 13f, 27f, 8f);
            // les marches de pierre qui montent de la place au café installé dans l'ancienne entrée de la mosquée
            Troncons.Add(new Troncon { nom = "C_MarchesDuCafe", zone = "C", a = new Vector3(-6f, 8f, 27f), b = new Vector3(-6f, 11.2f, 34f), largeur = 4f, type = M });
            AireXZ("C_PalierDuCafe", "C", -10f, -2f, 34f, 38f, 11.2f);
            Chaine("C_Impasse", "C", 2.6f, new[] { R, R }, new Vector3(2f, 8f, 13f), new Vector3(9f, 7.6f, 5f), new Vector3(13f, 7.4f, 2f));
            Reserves.Add(new Reserve { nom = "Mosquee_Zaouia", rect = Rect.MinMaxRect(-17f, 28f, -10.5f, 38f) });
            Reserves.Add(new Reserve { nom = "Coupole_Place", rect = Rect.MinMaxRect(4.2f, 24.5f, 9.2f, 29.5f) });

            // ---------------------------------------------------------------- vers la zone D : ruelle et escalier
            Chaine("D_MonteeAuCafe", "D", 3.2f, new[] { R, M, R },
                new Vector3(4f, 8f, 20f), new Vector3(13f, 9f, 22f), new Vector3(21f, 12.4f, 24f), new Vector3(35f, 14f, 24f));

            // ---------------------------------------------------------------- zone D : les terrasses en cascade
            // Quatre gradins qui descendent vers la falaise (1,4 m chacun), reliés par de petits escaliers au sud.
            float[] xs = { 35f, 45f, 53f, 60f, BordFalaiseX };
            float[] ys = { 14f, 12.6f, 11.2f, 9.8f };
            for (int i = 0; i < 4; i++)
            {
                var t = AireXZ($"D_Terrasse{i}", "D", xs[i], xs[i + 1], 17f, 31f, ys[i]);
                t.ouvert[1] = true;               // bord est : la vue, protégée par un muret
                t.hauteurBatiFixe = 3.2f;         // salles basses autour des gradins : la vue au sud-est reste dégagée
                if (i > 0) t.ouvert[3] = true;    // bord ouest : le mur de soutènement du gradin supérieur
                // muret sur le bord est, interrompu par l'escalier qui descend au gradin suivant
                float x = xs[i + 1];
                if (i < 3)
                {
                    Murets.Add(new Muret { a = new Vector3(x, ys[i], 17f), b = new Vector3(x, ys[i], 18.2f), hauteur = 1f });
                    Murets.Add(new Muret { a = new Vector3(x, ys[i], 20.4f), b = new Vector3(x, ys[i], 31f), hauteur = 1f });
                    Troncons.Add(new Troncon { nom = $"D_Escalier{i}", zone = "D", a = new Vector3(x, ys[i], 19.3f), b = new Vector3(x + 2.5f, ys[i + 1], 19.3f), largeur = 2.2f, type = M, batiG = false, batiD = false });
                }
                else Murets.Add(new Muret { a = new Vector3(x, ys[i], 17f), b = new Vector3(x, ys[i], 31f), hauteur = 1f });
            }
            // ruelle au nord des terrasses : un cul-de-sac qui monte vers le phare, où viendra la porte du niveau suivant
            Chaine("D_RuelleDuPhare", "D", 3f, new[] { R, R }, new Vector3(40f, 14f, 31f), new Vector3(40f, 15f, 42f), new Vector3(31f, 15.6f, 50f));
            AireXZ("D_ImpasseDuPhare", "D", 27f, 33f, 49f, 54f, 15.6f);

            // ---------------------------------------------------------------- zone E : la maison traditionnelle
            Chaine("E_RuelleDeLaMaison", "E", 3f, new[] { R, R, R },
                new Vector3(-14f, 8f, 24f), new Vector3(-24f, 8.8f, 28f), new Vector3(-31f, 9.4f, 40f), new Vector3(-34f, 9.4f, 40f));
            var sqifa = AireXZ("E_Sqifa", "E", -37f, -34f, 38.8f, 41.2f, 9.4f); // vestibule coudé d'entrée (sqifa)
            sqifa.hauteurBatiFixe = 6.8f;
            var cour = AireXZ("E_Cour", "E", -46f, -37f, 35.5f, 44.5f, 9.4f);
            cour.hauteurBatiFixe = 6.8f;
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

        public static bool Reserve_(Vector2 p)
        {
            foreach (var r in Reserves) if (r.rect.Contains(p)) return true;
            return false;
        }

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
