using UnityEngine;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Relief du Grand Erg Oriental (région de Douz), défini comme une fonction continue de la position (en mètres) :
    /// toutes les tuiles du terrain l'échantillonnent, ce qui garantit des raccords sans couture.
    ///
    /// Morphologie visée (dunes vives de l'erg, vent dominant du nord-est) :
    ///  - cordons transverses sinueux (longueur d'onde ~310 m), au profil asymétrique : long versant au vent en pente douce,
    ///    crête vive, face d'avalanche sous le vent proche de l'angle d'éboulement du sable sec (~30-33°) ;
    ///  - hauteurs très variables (6 à 45 m) par régions, par cordon et le long de chaque crête (cols, segments en croissant) ;
    ///  - couloirs plats entre les cordons (sable tassé, reg), de largeur variable ;
    ///  - petites dunes secondaires d'une autre orientation sur les versants au vent et dans les couloirs ;
    ///  - grands bourrelets obliques (alignements de type sif) qui cassent la régularité du réseau ;
    ///  - une distorsion de domaine à deux échelles pour qu'aucune dune ne ressemble à sa voisine.
    /// </summary>
    public static class DunesSA
    {
        /// <summary>Direction vers laquelle souffle le vent dominant (du nord-est vers le sud-ouest, azimut 220°).</summary>
        public static readonly Vector2 Vent = Dir(220f);
        static readonly Vector2 Travers = new Vector2(-Vent.y, Vent.x);
        static readonly Vector2 Vent2 = Dir(245f), Travers2 = new Vector2(-Vent2.y, Vent2.x);
        static readonly Vector2 Sif = Dir(150f);
        /// <summary>Tangente de la pente moyenne d'une face d'avalanche (30°).</summary>
        const float TanRepos = 0.58f;

        static Vector2 Dir(float azimut) => new Vector2(Mathf.Sin(azimut * Mathf.Deg2Rad), Mathf.Cos(azimut * Mathf.Deg2Rad));

        public struct Echantillon
        {
            public float h;          // altitude (m)
            public float couloir;    // 1 sur le plancher entre deux cordons
            public float sousLeVent; // 1 sur une face d'avalanche
            public float crete;      // 1 sur la crête vive
            public float hauteurDune;// hauteur de la dune au-dessus du couloir (m)
        }

        /// <summary>
        /// Mathf.PerlinNoise est symétrique en miroir autour de 0 (P(-x) = P(x)) : un argument qui change de signe plie le relief
        /// le long d'une droite (toutes les crêtes s'y coudaient). Le bruit a une période de 256 : un décalage de 1024 garde
        /// les mêmes valeurs pour les arguments positifs et supprime le miroir.
        /// </summary>
        static float P(float x, float y) => Mathf.PerlinNoise(x + 1024f, y + 1024f);
        static float N(float x, float y) => P(x + 317.31f, y + 911.73f) * 2f - 1f;
        public static float Fbm(float x, float y, int octaves)
        {
            float s = 0f, a = 0.5f, f = 1f, n = 0f;
            for (int i = 0; i < octaves; i++) { s += a * N(x * f + i * 19.13f, y * f + i * 7.71f); n += a; a *= 0.5f; f *= 2.03f; }
            return s / n;
        }
        /// <summary>
        /// Fbm adouci par une moyenne binomiale (1-4-6-4-1) sur une fenêtre de largeur <paramref name="w"/> (en mailles du bruit).
        /// La courbure de Mathf.PerlinNoise saute à chaque nœud de sa grille : sur la sinuosité des cordons, qui fixe
        /// directement l'orientation des crêtes, ce saut coudait toutes les crêtes le long d'une même droite.
        /// </summary>
        static float FbmDoux(float x, float y, int octaves, float w = 0.4f)
        {
            float h = 0.5f * w;
            return (Fbm(x - 2f * h, y, octaves) + 4f * Fbm(x - h, y, octaves) + 6f * Fbm(x, y, octaves)
                  + 4f * Fbm(x + h, y, octaves) + Fbm(x + 2f * h, y, octaves)) / 16f;
        }

        static float Lisse(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        public static float Hauteur(float x, float z) => Calculer(x, z).h;

        public static Echantillon Calculer(float x, float z)
        {
            var e = new Echantillon();
            // distorsion de domaine (deux échelles)
            float du = 70f * Fbm(x / 1100f, z / 1100f, 3) + 16f * Fbm(x / 240f + 5f, z / 240f + 5f, 2);
            float dv = 90f * Fbm(x / 1300f + 11f, z / 1300f + 3f, 2);
            // au-delà du site composé (grande dune et couloir, autour de (380, 260)), le réseau se dérègle à grande échelle :
            // cordons qui bifurquent, changent d'espacement et d'orientation (l'erg vu de loin n'est pas un peigne régulier)
            float loin = Lisse(500f, 1100f, Vector2.Distance(new Vector2(x, z), new Vector2(380f, 260f)));
            du += loin * (240f * Fbm(x / 2300f + 21f, z / 2300f + 4f, 2) + 60f * Fbm(x / 700f + 8f, z / 700f + 30f, 2));
            dv += loin * 160f * Fbm(x / 1900f + 2f, z / 1900f + 15f, 2);
            float u = x * Vent.x + z * Vent.y + du, v = x * Travers.x + z * Travers.y + dv;

            // 1. cordons transverses principaux
            Cordon(u, v, x, z, 360f, 14f, 58f, 0f, out float h1, out float c1, out float l1, out float k1, out float a1);

            // 2. petites dunes secondaires (autre orientation), sur les versants au vent et dans les couloirs
            float u2 = x * Vent2.x + z * Vent2.y + 0.35f * du, v2 = x * Travers2.x + z * Travers2.y + 0.5f * dv;
            Cordon(u2, v2, x, z, 150f, 0.8f, 4.2f, 7.7f, out float h2, out float c2, out float l2, out float k2, out _);
            float masque2 = Mathf.Lerp(0.15f, 1f, c1) * (1f - l1) * (1f - 0.7f * k1) * Lisse(-0.2f, 0.3f, Fbm(x / 420f + 13f, z / 420f + 2f, 2));

            // 3. grands bourrelets obliques (sif), symétriques et doux
            float s3 = (x * Sif.x + z * Sif.y + 0.6f * dv) / 880f + 0.4f * Fbm(x / 1500f + 4f, z / 1500f + 8f, 2);
            float amp3 = 4f + 14f * Mathf.Clamp01(0.5f + 1.4f * Fbm(x / 2100f + 2f, z / 2100f + 6f, 2));
            float h3 = amp3 * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * s3), 2.4f);

            // 4. socle : très grandes ondulations et irrégularités fines (absentes des faces d'avalanche, lisses)
            float socle = 7f + 6f * Fbm(x / 3600f + 1f, z / 3600f + 2f, 2) + 0.55f * Fbm(x / 38f, z / 38f, 2) * (1f - l1) * (1f - k1);

            e.h = socle + h1 + h2 * masque2 + h3;
            e.couloir = c1 * (1f - Lisse(4f, 9f, h3 + h2 * masque2));
            e.sousLeVent = Mathf.Max(l1, l2 * masque2 * 0.6f);
            e.crete = Mathf.Max(k1, k2 * masque2 * 0.5f);
            e.hauteurDune = a1;
            return e;
        }

        /// <summary>Un réseau de cordons au profil asymétrique (au vent / crête / face d'avalanche / couloir).</summary>
        static void Cordon(float u, float v, float x, float z, float lambda, float ampMin, float ampMax, float graine,
                           out float h, out float couloir, out float sousLeVent, out float crete, out float amplitude)
        {
            // sinuosité : la crête ondule le long du cordon
            float phase = u / lambda + 0.6f * FbmDoux(v / (2.3f * lambda) + graine, graine * 0.37f + 0.5f, 2)
                                     + 0.2f * FbmDoux(v / (0.6f * lambda) + graine * 2f + 3f, 4.4f, 2);
            float idx = Mathf.Floor(phase), t = phase - idx;
            // amplitude : région, cordon, et segments le long de la crête (cols et croissants)
            float region = Mathf.Clamp01(0.5f + 1.3f * Fbm(x / 1800f + graine * 3.3f, z / 1800f + 9.1f, 2));
            float cordon = 0.55f + 0.45f * Mathf.PerlinNoise(idx * 3.17f + graine + 0.5f, 0.71f);
            float seg = Mathf.PerlinNoise(v / (0.7f * lambda) + idx * 5.3f + 0.2f, idx * 1.7f + graine + 0.3f);
            seg = 0.45f + 0.55f * Lisse(0.15f, 0.85f, seg);
            float A = Mathf.Lerp(ampMin, ampMax, region) * cordon * seg;
            amplitude = A;

            // largeur du couloir plat (part du profil sous laquelle on reste sur le plancher)
            float c = 0.06f + 0.24f * Mathf.PerlinNoise(idx * 2.3f + graine + 0.1f, v / (1.6f * lambda) + 0.4f);
            // la face d'avalanche a la longueur que demande l'angle d'éboulement
            float course = A / ((1f - c) * TanRepos);
            float s = Mathf.Clamp(1f - course / lambda, 0.6f, 0.94f);
            float prof;
            if (t < s) { float a = t / s; prof = 0.7f * a * a * (3f - 2f * a) + 0.3f * a; }
            else prof = 1f - (t - s) / (1f - s);
            float d = prof - c, k = 0.035f;
            float hp = 0.5f * (d + Mathf.Sqrt(d * d + k * k)) / (1f - c);
            h = A * hp;
            couloir = 1f - Lisse(-0.01f, 0.08f, d);
            sousLeVent = Lisse(s - 0.012f, s + 0.012f, t) * (1f - Lisse(0.985f, 1f, t)) * Lisse(0.02f, 0.12f, hp);
            float dt = (t - s) / 0.03f;
            crete = Mathf.Exp(-dt * dt) * Lisse(0.25f, 0.6f, hp);
        }
    }
}
