using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using PortesDeTunisie.EditorTools;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// Sons de Sidi Bou Saïd synthétisés par le code (WAV 16 bits mono, 44,1 kHz) dans Assets/SidiBou/Audio :
    /// trilles de canari et gazouillis de chardonneret, petits bruits métalliques de pince sur le fil,
    /// vent méditerranéen en boucle, oiseaux lointains en boucle. Graine fixe : régénération identique.
    /// </summary>
    public static class AudioSB
    {
        public const string Dossier = "Assets/SidiBou/Audio";
        const int F = 44100;

        public static AudioClip Charger(string nom) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Dossier}/{nom}.wav");

        public static void ToutGenerer()
        {
            var rng = new System.Random(77);
            for (int i = 0; i < 3; i++) Ecrire($"SB_Chant_Canari_{i}", Canari(rng, 0.9f + i * 0.35f));
            for (int i = 0; i < 2; i++) Ecrire($"SB_Chant_Chardonneret_{i}", Chardonneret(rng, 1.1f + i * 0.4f));
            for (int i = 0; i < 3; i++) Ecrire($"SB_Outil_Pince_{i}", Pince(rng, 2600f + i * 900f));
            Ecrire("SB_Ambiance_Vent", Vent(rng, 14f));
            Ecrire("SB_Ambiance_OiseauxLointains", OiseauxLointains(rng, 18f));
            AssetDatabase.Refresh();
        }

        // ------------------------------------------------------------------ synthèse
        static float[] Canari(System.Random rng, float duree)
        {
            int n = (int)(duree * F); var s = new float[n];
            double phase = 0; float t0 = 0;
            while (t0 < duree - 0.1f)
            {
                // une « phrase » : série de notes rapides identiques (trille), puis changement de motif
                float f0 = 2400f + (float)rng.NextDouble() * 2400f, df = ((float)rng.NextDouble() - 0.5f) * 1800f;
                float noteDur = 0.035f + (float)rng.NextDouble() * 0.05f, gap = 0.015f + (float)rng.NextDouble() * 0.02f;
                int notes = 4 + rng.Next(9);
                for (int k = 0; k < notes && t0 < duree - 0.05f; k++)
                {
                    int a = (int)(t0 * F), b = Mathf.Min(n, (int)((t0 + noteDur) * F));
                    for (int i = a; i < b; i++)
                    {
                        float u = (i - a) / (float)(b - a);
                        float f = f0 + df * u + Mathf.Sin(u * 40f) * 120f;
                        phase += 2 * Math.PI * f / F;
                        float env = Mathf.Sin(Mathf.PI * u); env *= env;
                        s[i] += (float)(Math.Sin(phase) * 0.8 + Math.Sin(phase * 2) * 0.15) * env * 0.5f;
                    }
                    t0 += noteDur + gap;
                }
                t0 += 0.05f + (float)rng.NextDouble() * 0.15f;
            }
            return s;
        }

        static float[] Chardonneret(System.Random rng, float duree)
        {
            int n = (int)(duree * F); var s = new float[n];
            double phase = 0; float t0 = 0.02f;
            while (t0 < duree - 0.08f)
            {
                // gazouillis : notes glissées très variées, liquides, parfois grinçantes
                float d = 0.03f + (float)rng.NextDouble() * 0.09f;
                float fa = 1800f + (float)rng.NextDouble() * 4200f, fb = 1800f + (float)rng.NextDouble() * 4200f;
                bool rauque = rng.NextDouble() < 0.25;
                int a = (int)(t0 * F), b = Mathf.Min(n, (int)((t0 + d) * F));
                for (int i = a; i < b; i++)
                {
                    float u = (i - a) / (float)(b - a);
                    float f = Mathf.Lerp(fa, fb, u * u);
                    phase += 2 * Math.PI * f / F;
                    float env = Mathf.Sin(Mathf.PI * u);
                    float v = (float)Math.Sin(phase + (rauque ? Math.Sin(phase * 0.5) * 2.5 : 0));
                    s[i] += v * env * 0.45f;
                }
                t0 += d + 0.008f + (float)rng.NextDouble() * 0.04f;
            }
            return s;
        }

        static float[] Pince(System.Random rng, float f)
        {
            int n = (int)(0.35f * F); var s = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F;
                float bruit = ((float)rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 400f);           // clic
                float tinte = Mathf.Sin(2 * Mathf.PI * f * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * f * 2.76f * t) * 0.25f; // fil qui vibre
                s[i] = (bruit * 0.7f + tinte * Mathf.Exp(-t * 18f)) * 0.6f;
            }
            return s;
        }

        static float[] Vent(System.Random rng, float duree)
        {
            int n = (int)(duree * F); var s = new float[n];
            float lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F;
                float blanc = (float)rng.NextDouble() * 2 - 1;
                // filtre passe-bas variable : le souffle monte et descend, sans sifflement
                float coupure = 0.015f + 0.02f * (0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * t / duree * 3f));
                lp += (blanc - lp) * coupure; lp2 += (lp - lp2) * coupure;
                float amp = 0.55f + 0.45f * Mathf.Sin(2 * Mathf.PI * t / duree * 2f + 1f) * Mathf.Sin(2 * Mathf.PI * t / duree * 5f);
                s[i] = lp2 * amp * 6f;
            }
            return Boucler(s, F);
        }

        static float[] OiseauxLointains(System.Random rng, float duree)
        {
            int n = (int)(duree * F); var s = new float[n];
            float t = 0.5f;
            while (t < duree - 2f)
            {
                var c = rng.NextDouble() < 0.5 ? Canari(rng, 0.4f + (float)rng.NextDouble() * 0.6f) : Chardonneret(rng, 0.3f + (float)rng.NextDouble() * 0.5f);
                int a = (int)(t * F); float g = 0.12f + (float)rng.NextDouble() * 0.12f;
                float lp = 0;
                for (int i = 0; i < c.Length && a + i < n; i++) { lp += (c[i] - lp) * 0.35f; s[a + i] += lp * g; } // adouci par la distance
                t += 0.8f + (float)rng.NextDouble() * 2.5f;
            }
            return Boucler(s, F / 2);
        }

        /// <summary>Fondu enchaîné fin → début pour une boucle sans raccord audible.</summary>
        static float[] Boucler(float[] s, int fondu)
        {
            int n = s.Length - fondu; var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = s[i];
            for (int i = 0; i < fondu; i++) { float u = i / (float)fondu; o[i] = s[i] * u + s[n + i] * (1 - u); }
            return o;
        }

        static void Ecrire(string nom, float[] s)
        {
            MedinaAssetUtil.EnsureFolder(Dossier);
            float max = 1e-5f; foreach (var v in s) max = Mathf.Max(max, Mathf.Abs(v));
            float g = 0.85f / max;
            string chemin = Path.GetFullPath($"{Dossier}/{nom}.wav");
            using (var fs = new FileStream(chemin, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int octets = s.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + octets); w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(F); w.Write(F * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(octets);
                foreach (var v in s) w.Write((short)Mathf.Clamp(v * g * 32767f, -32768f, 32767f));
            }
            AssetDatabase.ImportAsset($"{Dossier}/{nom}.wav", ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
