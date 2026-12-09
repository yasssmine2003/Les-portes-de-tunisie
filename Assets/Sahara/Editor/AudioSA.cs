using System.IO;
using UnityEditor;
using UnityEngine;
using PortesDeTunisie.EditorTools;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Sons d'ambiance du désert, synthétisés (aucun fichier externe) :
    ///  - SA_Vent : souffle grave et large, rafales lentes et irrégulières (boucle de 64 s, raccord en fondu) ;
    ///  - SA_SableGlisse : sifflement fin du sable qui court sur la crête, très bas, qui monte avec les rafales.
    /// Pas de musique.
    /// </summary>
    public static class AudioSA
    {
        public const string Dossier = "Assets/Sahara/Audio";
        const int Freq = 22050;
        public static AudioClip Charger(string nom) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Dossier}/{nom}.wav");

        public static void ToutGenerer()
        {
            float dur = 64f;
            int n = (int)(dur * Freq);
            var r = new System.Random(220);
            var rafales = new float[n];
            // enveloppe des rafales : bruit lent + quelques bouffées plus fortes
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Freq;
                float lent = Mathf.PerlinNoise(t / 9f, 0.3f), vite = Mathf.PerlinNoise(t / 2.2f, 4.1f);
                rafales[i] = Mathf.Clamp01(0.25f + 0.75f * Mathf.Pow(lent, 1.6f) * 1.6f + 0.18f * (vite - 0.5f));
            }

            // vent : bruit brun filtré, bande qui monte avec la rafale (le souffle devient plus aigu quand il forcit)
            var vent = new float[n];
            float b = 0, lp1 = 0, lp2 = 0, hp = 0, prec = 0;
            for (int i = 0; i < n; i++)
            {
                float w = (float)(r.NextDouble() * 2 - 1);
                b = 0.985f * b + 0.06f * w;
                float g = rafales[i];
                float coupe = Mathf.Lerp(0.02f, 0.09f, g);
                lp1 += coupe * (b - lp1); lp2 += coupe * (lp1 - lp2);
                hp = 0.995f * (hp + lp2 - prec); prec = lp2;
                vent[i] = hp * Mathf.Lerp(0.35f, 1f, g);
            }
            Ecrire("SA_Vent", Boucle(vent, Freq * 3));

            // sable qui glisse : bruit blanc passe-haut, modulé par la rafale au carré (n'apparaît que quand ça souffle)
            var sable = new float[n];
            float h1 = 0, p1 = 0, l1 = 0;
            for (int i = 0; i < n; i++)
            {
                float w = (float)(r.NextDouble() * 2 - 1);
                h1 = 0.7f * (h1 + w - p1); p1 = w;
                l1 += 0.55f * (h1 - l1);
                float g = Mathf.Clamp01((rafales[i] - 0.45f) * 2f);
                float grain = 0.6f + 0.4f * Mathf.PerlinNoise(i / (Freq * 0.09f), 2.7f);
                sable[i] = l1 * g * g * grain;
            }
            Ecrire("SA_SableGlisse", Boucle(sable, Freq * 3));
            AssetDatabase.Refresh();
        }

        /// <summary>Boucle sans clic : la fin est fondue dans le début.</summary>
        static float[] Boucle(float[] s, int fondu)
        {
            var o = new float[s.Length - fondu];
            for (int i = 0; i < o.Length; i++) o[i] = s[i];
            for (int i = 0; i < fondu; i++)
            {
                float f = i / (float)fondu;
                o[i] = s[i] * f + s[o.Length + i] * (1 - f);
            }
            return o;
        }

        static void Ecrire(string nom, float[] s)
        {
            MedinaAssetUtil.EnsureFolder(Dossier);
            float max = 1e-5f; foreach (var v in s) max = Mathf.Max(max, Mathf.Abs(v));
            string chemin = Path.GetFullPath($"{Dossier}/{nom}.wav");
            using (var fs = new FileStream(chemin, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int octets = s.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + octets); w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(Freq); w.Write(Freq * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(octets);
                foreach (var v in s) w.Write((short)Mathf.Clamp(v / max * 0.85f * 32767f, -32767f, 32767f));
            }
        }
    }
}
