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
            GenererCafeEtLarge();
            AssetDatabase.Refresh();
        }

        /// <summary>Sons de l'étape 3 : café (murmures, verres, oud), large (vagues, goélands), pas.</summary>
        public static void GenererCafeEtLarge()
        {
            var rng = new System.Random(91);
            Ecrire("SB_Ambiance_Cafe", Murmures(rng, 22f));
            for (int i = 0; i < 3; i++) Ecrire($"SB_Verre_{i}", Verre(rng, 3100f + i * 700f));
            Ecrire("SB_Musique_Oud", Oud(rng, 24f));
            Ecrire("SB_Ambiance_Vagues", Vagues(rng, 16f));
            for (int i = 0; i < 3; i++) Ecrire($"SB_Goeland_{i}", Goeland(rng, 0.8f + i * 0.25f));
            for (int i = 0; i < 3; i++) Ecrire($"SB_Pas_{i}", Pas(rng));
        }

        /// <summary>Sons de la lanterne du guetteur (atelier d'Am Salah) : laiton, glissement dans les rainures, allumette, flamme, grésillement.</summary>
        public static void GenererLanterne()
        {
            var rng = new System.Random(311);
            Ecrire("SB_Lanterne_Laiton", Laiton(rng));
            Ecrire("SB_Lanterne_Glisse", Glisse(rng));
            Ecrire("SB_Lanterne_Allumette", Allumette(rng));
            Ecrire("SB_Lanterne_Flamme", Flamme(rng));
            Ecrire("SB_Lanterne_Gresille", Gresille(rng));
        }

        /// <summary>Plaque de laiton qu'on décroche : partiels inharmoniques qui s'éteignent vite, petit choc au début.</summary>
        static float[] Laiton(System.Random rng)
        {
            int n = (int)(0.9f * F); var s = new float[n];
            float[] fr = { 1870f, 4930f, 7210f, 2650f }, am = { 0.5f, 0.28f, 0.14f, 0.2f }, de = { 7f, 11f, 16f, 9f };
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)F, v = 0f;
                for (int k = 0; k < fr.Length; k++) v += Mathf.Sin(2 * Mathf.PI * fr[k] * u) * am[k] * Mathf.Exp(-u * de[k]);
                s[i] = v + ((float)rng.NextDouble() * 2 - 1) * Mathf.Exp(-u * 600f) * 0.4f;
            }
            return s;
        }

        /// <summary>La plaque glisse dans les rainures : frottement métallique (bruit filtré) puis le petit choc de butée.</summary>
        static float[] Glisse(System.Random rng)
        {
            int n = (int)(0.5f * F); var s = new float[n];
            float lp = 0f, hp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)F;
                float w = (float)rng.NextDouble() * 2 - 1;
                lp += (w - lp) * 0.35f; hp = lp - prev; prev = lp;
                float env = u < 0.34f ? Mathf.Sin(Mathf.PI * u / 0.34f) * 0.5f : 0f;
                float chatter = 0.7f + 0.3f * Mathf.Sin(2 * Mathf.PI * 38f * u);
                s[i] = hp * env * chatter * 1.6f;
                if (u >= 0.34f) { float d = u - 0.34f; s[i] += (Mathf.Sin(2 * Mathf.PI * 2300f * d) * 0.45f + Mathf.Sin(2 * Mathf.PI * 5100f * d) * 0.2f) * Mathf.Exp(-d * 30f); }
            }
            return s;
        }

        /// <summary>L'allumette qu'on craque : frottement sec, éclat, puis le souffle de la flamme qui prend.</summary>
        static float[] Allumette(System.Random rng)
        {
            int n = (int)(0.9f * F); var s = new float[n];
            float lp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)F, w = (float)rng.NextDouble() * 2 - 1;
                lp += (w - lp) * 0.12f;
                float scratch = u < 0.14f ? (w - prev) * 0.9f * Mathf.Sin(Mathf.PI * u / 0.14f) : 0f; prev = w;
                float flare = u > 0.12f ? w * Mathf.Exp(-(u - 0.12f) * 18f) * 0.7f : 0f;
                float body = u > 0.15f ? lp * Mathf.Min(1f, (u - 0.15f) * 8f) * Mathf.Exp(-(u - 0.15f) * 3.5f) * 1.3f : 0f;
                float crack = rng.NextDouble() < 0.0016 && u > 0.15f ? ((float)rng.NextDouble() * 2 - 1) * 0.8f : 0f;
                s[i] = scratch + flare + body + crack;
            }
            return s;
        }

        /// <summary>La flamme monte : souffle grave qui enfle puis se calme.</summary>
        static float[] Flamme(System.Random rng)
        {
            int n = (int)(1.6f * F); var s = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)F, w = (float)rng.NextDouble() * 2 - 1;
                lp += (w - lp) * 0.05f; lp2 += (lp - lp2) * 0.2f;
                float env = Mathf.Min(1f, u * 3f) * Mathf.Exp(-u * 1.6f);
                s[i] = lp2 * env * 4f;
            }
            return s;
        }

        /// <summary>La mèche grésille et s'étouffe : petits claquements irréguliers sur un souffle qui retombe.</summary>
        static float[] Gresille(System.Random rng)
        {
            int n = (int)(1.1f * F); var s = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)F, w = (float)rng.NextDouble() * 2 - 1;
                lp += (w - lp) * 0.08f;
                s[i] += lp * Mathf.Exp(-u * 2.5f) * 1.8f;
                if (rng.NextDouble() < 0.004 * Mathf.Exp(-u * 1.5f)) for (int k = 0; k < 120 && i + k < n; k++) s[i + k] += ((float)rng.NextDouble() * 2 - 1) * Mathf.Exp(-k / 25f) * 0.7f;
            }
            return s;
        }

        /// <summary>Sons des marchands de rue : la friture des bambalouni, l'anneau qui tombe dans l'huile, le sucre, les piécettes.</summary>
        public static void GenererVendeurs()
        {
            var rng = new System.Random(123);
            Ecrire("SB_Friture", Friture(rng, 9f));
            for (int i = 0; i < 3; i++) Ecrire($"SB_Plouf_{i}", Plouf(rng));
            for (int i = 0; i < 2; i++) Ecrire($"SB_Sucre_{i}", Sucre(rng));
            for (int i = 0; i < 2; i++) Ecrire($"SB_Piecettes_{i}", Piecettes(rng));
            for (int i = 0; i < 2; i++) Ecrire($"SB_Croque_{i}", Croque(rng));
        }

        /// <summary>Une bouchée de beignet : croûte fine qui craque (bruit court et sec), puis la mie, plus sourde.</summary>
        static float[] Croque(System.Random rng)
        {
            float duree = 0.35f; int n = (int)(duree * F); var s = new float[n];
            float lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F;
                float env = Mathf.Exp(-t * 18f) * (t < 0.004f ? t / 0.004f : 1f);
                float crac = rng.NextDouble() < 0.25 * Mathf.Exp(-t * 25f) ? ((float)rng.NextDouble() * 2 - 1) : 0f;
                float b = (float)rng.NextDouble() * 2 - 1;
                lp += (b - lp) * 0.25f; lp2 += (lp - lp2) * 0.25f;
                s[i] = (crac * 0.9f + (lp - lp2) * 1.6f) * env * 0.8f;
            }
            return s;
        }

        /// <summary>Huile chaude : souffle aigu continu, semé de crépitements serrés (petites bulles qui éclatent).</summary>
        static float[] Friture(System.Random rng, float duree)
        {
            int n = (int)(duree * F); var s = new float[n];
            float hp = 0, prev = 0, lp = 0;
            for (int i = 0; i < n; i++)
            {
                float b = (float)rng.NextDouble() * 2 - 1;
                hp = 0.92f * (hp + b - prev); prev = b;                 // passe-haut : le chuintement
                lp += (hp - lp) * 0.55f;
                s[i] = lp * 0.18f;
            }
            // crépitements : clics brefs filtrés, en grappes
            for (int k = 0; k < (int)(duree * 190); k++)
            {
                int a = rng.Next(n - 400); float g = 0.15f + (float)rng.NextDouble() * 0.6f;
                int len = 40 + rng.Next(160); float f = 2500f + (float)rng.NextDouble() * 5000f;
                for (int i = 0; i < len; i++) { float t = i / (float)F; s[a + i] += Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-i / (len * 0.25f)) * g * ((float)rng.NextDouble() * 0.6f + 0.4f); }
            }
            return Boucler(s, F / 2);
        }

        /// <summary>La pâte glisse dans l'huile : une bouffée de crépitements qui enfle d'un coup puis retombe.</summary>
        static float[] Plouf(System.Random rng)
        {
            float duree = 1.4f; int n = (int)(duree * F); var s = new float[n];
            float hp = 0, prev = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F, env = Mathf.Min(1f, t * 40f) * Mathf.Exp(-t * 2.6f);
                float b = (float)rng.NextDouble() * 2 - 1; hp = 0.9f * (hp + b - prev); prev = b;
                s[i] = hp * env * 0.5f;
            }
            for (int k = 0; k < 320; k++)
            {
                float tt = (float)(rng.NextDouble() * rng.NextDouble()) * (duree - 0.05f);
                int a = (int)(tt * F), len = 30 + rng.Next(120); float f = 2000f + (float)rng.NextDouble() * 6000f, g = Mathf.Exp(-tt * 2.2f) * 0.7f;
                for (int i = 0; i < len && a + i < n; i++) s[a + i] += Mathf.Sin(2 * Mathf.PI * f * i / F) * Mathf.Exp(-i / (len * 0.25f)) * g;
            }
            return s;
        }

        /// <summary>Le beignet roulé dans le sucre : un froissement granuleux, court.</summary>
        static float[] Sucre(System.Random rng)
        {
            float duree = 0.8f; int n = (int)(duree * F); var s = new float[n];
            float bp = 0, bp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F;
                float env = Mathf.Sin(Mathf.PI * t / duree) * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 22f)));
                float grain = rng.NextDouble() < 0.08 ? ((float)rng.NextDouble() * 2 - 1) : 0f;
                bp += (grain - bp) * 0.5f; bp2 += (bp - bp2) * 0.3f;
                s[i] = (bp - bp2) * env;
            }
            return s;
        }

        /// <summary>Trois ou quatre piécettes de cuivre posées dans une paume : petits tintements sourds.</summary>
        static float[] Piecettes(System.Random rng)
        {
            float duree = 0.9f; int n = (int)(duree * F); var s = new float[n];
            int coups = 3 + rng.Next(2); float t = 0.02f;
            for (int c = 0; c < coups; c++)
            {
                float f = 2300f + (float)rng.NextDouble() * 1800f; int a = (int)(t * F);
                for (int i = 0; a + i < n; i++)
                {
                    float u = i / (float)F;
                    s[a + i] += (Mathf.Sin(2 * Mathf.PI * f * u) * 0.5f + Mathf.Sin(2 * Mathf.PI * f * 2.7f * u) * 0.25f) * Mathf.Exp(-u * 28f) * (1f - c * 0.15f)
                              + ((float)rng.NextDouble() * 2 - 1) * Mathf.Exp(-u * 900f) * 0.3f;
                }
                t += 0.07f + (float)rng.NextDouble() * 0.12f;
            }
            return s;
        }

        /// <summary>Conversations lointaines : syllabes (bruit filtré par des formants qui changent), trois voix, jamais intelligibles.</summary>
        static float[] Murmures(System.Random rng, float duree)
        {
            int n = (int)(duree * F); var s = new float[n];
            for (int voix = 0; voix < 3; voix++)
            {
                float t = (float)rng.NextDouble() * 1.5f, f0 = 105f + voix * 45f + (float)rng.NextDouble() * 20f;
                double ph = 0; float bp1 = 0, bp2 = 0, lp = 0;
                while (t < duree - 0.5f)
                {
                    int syl = 4 + rng.Next(9);
                    for (int k = 0; k < syl && t < duree - 0.3f; k++)
                    {
                        float d = 0.09f + (float)rng.NextDouble() * 0.14f;
                        float fo = 400f + (float)rng.NextDouble() * 900f;
                        int a = (int)(t * F), b = Mathf.Min(n, (int)((t + d) * F));
                        float pitch = f0 * (1f + ((float)rng.NextDouble() - 0.5f) * 0.25f);
                        for (int i = a; i < b; i++)
                        {
                            float u = (i - a) / (float)(b - a);
                            ph += 2 * Math.PI * pitch / F;
                            float source = (float)(ph % (2 * Math.PI) / Math.PI - 1.0) * 0.6f + ((float)rng.NextDouble() * 2 - 1) * 0.25f;
                            float c = 2 * Mathf.PI * fo / F;
                            bp1 += (source - bp1) * 0.12f; bp2 += (bp1 - bp2) * Mathf.Clamp01(c);
                            float env = Mathf.Sin(Mathf.PI * u);
                            lp += (bp2 * env - lp) * 0.25f;
                            s[i] += lp * (voix == 0 ? 0.5f : 0.35f);
                        }
                        t += d + 0.02f;
                    }
                    t += 0.6f + (float)rng.NextDouble() * 2.2f;
                }
            }
            for (int k = 0; k < 5; k++) { var v = Verre(rng, 2800f + (float)rng.NextDouble() * 1500f); int a = rng.Next(n - v.Length); for (int i = 0; i < v.Length; i++) s[a + i] += v[i] * 0.18f; }
            return Boucler(s, F);
        }

        static float[] Verre(System.Random rng, float f)
        {
            int n = (int)(0.6f * F); var s = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F;
                float tinte = Mathf.Sin(2 * Mathf.PI * f * t) * 0.6f + Mathf.Sin(2 * Mathf.PI * f * 2.32f * t) * 0.3f + Mathf.Sin(2 * Mathf.PI * f * 3.9f * t) * 0.12f;
                s[i] = (tinte * Mathf.Exp(-t * 9f) + ((float)rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 600f) * 0.4f) * 0.5f;
            }
            return s;
        }

        /// <summary>Oud très discret : cordes pincées (Karplus-Strong) sur le mode hijaz, avec un bendir léger.</summary>
        static float[] Oud(System.Random rng, float duree)
        {
            int n = (int)(duree * F); var s = new float[n];
            float[] hijaz = { 0, 1, 4, 5, 7, 8, 10, 12 };
            float tonique = 146.83f, t = 0.2f;
            int idx = 0;
            while (t < duree - 1f)
            {
                idx = Mathf.Clamp(idx + rng.Next(-2, 3), 0, hijaz.Length - 1);
                float f = tonique * Mathf.Pow(2f, hijaz[idx] / 12f) * (rng.NextDouble() < 0.2 ? 2f : 1f);
                int period = Mathf.Max(2, (int)(F / f)); var buf = new float[period];
                for (int i = 0; i < period; i++) buf[i] = (float)rng.NextDouble() * 2 - 1;
                int a = (int)(t * F), len = (int)(1.6f * F), p = 0;
                for (int i = 0; i < len && a + i < n; i++)
                {
                    int q = (p + 1) % period;
                    float v = 0.5f * (buf[p] + buf[q]) * 0.994f;
                    s[a + i] += buf[p] * 0.4f; buf[p] = v; p = q;
                }
                t += rng.NextDouble() < 0.3 ? 0.18f : 0.36f + (float)rng.NextDouble() * 0.36f;
            }
            for (float b = 0.2f; b < duree - 0.5f; b += 1.44f)
            {
                var frappes = new (float o, float g, bool grave)[] { (0f, 0.5f, true), (0.72f, 0.25f, false), (1.08f, 0.2f, false) };
                foreach (var fr in frappes)
                {
                    int a = (int)((b + fr.o) * F);
                    for (int i = 0; i < (int)(0.25f * F) && a + i < n; i++)
                    {
                        float tt = i / (float)F;
                        s[a + i] += (fr.grave ? Mathf.Sin(2 * Mathf.PI * 80f * tt) * Mathf.Exp(-tt * 14f) : ((float)rng.NextDouble() * 2 - 1) * Mathf.Exp(-tt * 40f) * 0.5f) * fr.g;
                    }
                }
            }
            return Boucler(s, F);
        }

        /// <summary>Ressac lointain : longues vagues (bruit filtré, enveloppe lente), entendues d'en haut.</summary>
        static float[] Vagues(System.Random rng, float duree)
        {
            int n = (int)(duree * F); var s = new float[n];
            float lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F;
                float vague = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * t / 5.3f), 3f) * 0.8f + Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * t / 8f + 2f), 4f) * 0.5f;
                float c = 0.02f + vague * 0.06f;
                lp += (((float)rng.NextDouble() * 2 - 1) - lp) * c; lp2 += (lp - lp2) * c;
                s[i] = lp2 * (0.25f + vague) * 5f;
            }
            return Boucler(s, F);
        }

        static float[] Goeland(System.Random rng, float duree)
        {
            int n = (int)(duree * F); var s = new float[n];
            double ph = 0; int cris = 2 + rng.Next(3); float t = 0;
            for (int k = 0; k < cris; k++)
            {
                float d = duree / cris * 0.8f; int a = (int)(t * F), b = Mathf.Min(n, (int)((t + d) * F));
                for (int i = a; i < b; i++)
                {
                    float u = (i - a) / (float)(b - a);
                    float f = Mathf.Lerp(1350f, 850f, u) + Mathf.Sin(u * 30f) * 60f;
                    ph += 2 * Math.PI * f / F;
                    float v = (float)(Math.Sin(ph) + 0.6 * Math.Sin(2 * ph + Math.Sin(ph * 0.5)) + 0.3 * Math.Sin(3 * ph));
                    s[i] += v * Mathf.Sin(Mathf.PI * u) * 0.35f;
                }
                t += duree / cris;
            }
            return s;
        }

        static float[] Pas(System.Random rng)
        {
            int n = (int)(0.18f * F); var s = new float[n]; float lp = 0;
            for (int i = 0; i < n; i++) { float t = i / (float)F; lp += (((float)rng.NextDouble() * 2 - 1) - lp) * 0.2f; s[i] = (lp * Mathf.Exp(-t * 35f) + Mathf.Sin(2 * Mathf.PI * 90f * t) * Mathf.Exp(-t * 50f) * 0.5f) * 0.7f; }
            return s;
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
