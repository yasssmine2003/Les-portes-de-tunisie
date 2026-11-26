using System.IO;
using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Sons des portes de voyage, synthétisés par le code (WAV 16 bits mono 44,1 kHz, graine fixe) dans Assets/_Project/Art/Audio/Portes :
    /// loquet de fer, grincement d'un lourd vantail de bois sur ses gonds, choc sourd du battant, cliquetis d'une porte close,
    /// souffle de l'air marin qui s'engouffre, tintement des clous de laiton qui « reconnaissent » leurs motifs.
    /// Ce sont des sons de synthèse (pas des enregistrements) : à remplacer par des prises réelles si on en dispose.
    /// </summary>
    public static class AudioPortes
    {
        public const string Folder = "Assets/_Project/Art/Audio/Portes";
        const int F = 44100;

        public static AudioClip Load(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/{name}.wav");

        /// <summary>Génère les sons s'ils manquent (ou tous si <paramref name="force"/>).</summary>
        public static void Ensure(bool force = false)
        {
            if (!force && Load("DOOR_Grincement") != null && Load("DOOR_Souffle") != null && Load("CLE_Serrure") != null) return;
            var rng = new System.Random(1848);
            Write("DOOR_Loquet", Latch(rng));
            Write("DOOR_Grincement", Creak(rng, 3.2f));
            Write("DOOR_Grincement_Court", Creak(rng, 1.6f));
            Write("DOOR_Choc", Thud(rng));
            Write("DOOR_Cliquetis", Rattle(rng));
            Write("DOOR_Souffle", Swell(rng, 4.5f));
            Write("DOOR_Tintement", Chime());
            Write("CLE_Apparition", KeyAppear(rng, 3.2f));
            Write("CLE_Serrure", KeyInsert(rng));
            AssetDatabase.Refresh();
        }

        // ---------------------------------------------------------------- petits filtres
        struct Res // résonateur passe-bande (biquad)
        {
            float b0, b2, a1, a2, x1, x2, y1, y2;
            public Res(float f, float q)
            {
                float w = 2 * Mathf.PI * f / F, al = Mathf.Sin(w) / (2 * q), a0 = 1 + al;
                b0 = al / a0; b2 = -al / a0; a1 = -2 * Mathf.Cos(w) / a0; a2 = (1 - al) / a0; x1 = x2 = y1 = y2 = 0;
            }
            public float Step(float x) { float y = b0 * x + b2 * x2 - a1 * y1 - a2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; return y; }
        }

        static float N(System.Random r) => (float)(r.NextDouble() * 2 - 1);

        // ---------------------------------------------------------------- les sons
        /// <summary>Loquet : la barre de fer se soulève (frottement bref) puis retombe en deux claquements métalliques.</summary>
        static float[] Latch(System.Random r)
        {
            int n = (int)(0.55f * F); var s = new float[n];
            var body = new Res(240f, 3f);
            void Click(float t0, float a)
            {
                int i0 = (int)(t0 * F);
                float[] fr = { 1730f, 2890f, 4410f, 6120f };
                for (int i = i0; i < n; i++)
                {
                    float t = (i - i0) / (float)F; float v = 0;
                    for (int k = 0; k < fr.Length; k++) v += Mathf.Sin(2 * Mathf.PI * fr[k] * t + k) * Mathf.Exp(-t * (38f + k * 14f)) / (k + 1);
                    v += N(r) * Mathf.Exp(-t * 300f) * 0.8f;
                    s[i] += v * a;
                }
            }
            for (int i = 0; i < (int)(0.12f * F); i++) { float t = i / (float)F; s[i] += body.Step(N(r)) * 1.6f * Mathf.Sin(Mathf.PI * t / 0.12f); }
            Click(0.13f, 1f); Click(0.19f, 0.55f);
            return s;
        }

        /// <summary>Grincement : frottement par à-coups (stick-slip) du pivot, dont la cadence glisse, filtré par les résonances
        /// du vantail ; dessous, le bois qui travaille (grondement filtré).</summary>
        static float[] Creak(System.Random r, float dur)
        {
            int n = (int)(dur * F); var s = new float[n];
            var r1 = new Res(620f, 9f); var r2 = new Res(1180f, 12f); var r3 = new Res(2150f, 14f); var low = new Res(110f, 2f);
            float phase = 0; int pulses = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F, u = t / dur;
                // cadence : lente au départ (à-coups), plus rapide au milieu, qui retombe à la fin
                float rate = Mathf.Lerp(28f, 95f, Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f))) * (1f + 0.12f * Mathf.Sin(t * 7.3f) + 0.08f * Mathf.Sin(t * 17.1f));
                phase += rate / F;
                float x = 0;
                if (phase >= 1f) { phase -= 1f; pulses++; x = 1f + N(r) * 0.3f; }
                float env = Mathf.SmoothStep(0, 1, u / 0.06f) * Mathf.SmoothStep(0, 1, (1 - u) / 0.18f);
                float v = r1.Step(x) * 1.0f + r2.Step(x) * 0.7f + r3.Step(x) * 0.35f;
                v += low.Step(N(r)) * 0.25f;
                s[i] = v * env * (0.75f + 0.25f * Mathf.Sin(t * 3.1f));
            }
            return s;
        }

        /// <summary>Choc sourd : le vantail arrive en butée (basse qui s'éteint vite, bruit de bois étouffé).</summary>
        static float[] Thud(System.Random r)
        {
            int n = (int)(0.9f * F); var s = new float[n];
            var wood = new Res(180f, 2.5f); var knock = new Res(420f, 4f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F;
                s[i] = Mathf.Sin(2 * Mathf.PI * (62f - 18f * t) * t) * Mathf.Exp(-t * 9f) * 0.9f
                     + wood.Step(N(r)) * Mathf.Exp(-t * 22f) * 2.2f + knock.Step(N(r)) * Mathf.Exp(-t * 40f) * 1.3f;
            }
            return s;
        }

        /// <summary>Porte close : les vantaux butent deux fois contre la barre, le fer cliquette.</summary>
        static float[] Rattle(System.Random r)
        {
            int n = (int)(0.6f * F); var s = new float[n];
            var wood = new Res(260f, 3f);
            foreach (var (t0, a) in new[] { (0.0f, 1f), (0.11f, 0.7f), (0.2f, 0.4f) })
            {
                int i0 = (int)(t0 * F);
                for (int i = i0; i < n; i++)
                {
                    float t = (i - i0) / (float)F;
                    s[i] += (wood.Step(N(r)) * Mathf.Exp(-t * 35f) * 2f + Mathf.Sin(2 * Mathf.PI * 3300f * t) * Mathf.Exp(-t * 60f) * 0.25f) * a;
                }
            }
            return s;
        }

        /// <summary>Souffle : l'air du large entre par la porte (bruit filtré qui monte), avec une nappe claire très douce.</summary>
        static float[] Swell(System.Random r, float dur)
        {
            int n = (int)(dur * F); var s = new float[n];
            var a = new Res(500f, 0.7f); var b = new Res(1400f, 1.2f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F, u = t / dur;
                float env = Mathf.SmoothStep(0, 1, u / 0.55f) * Mathf.SmoothStep(0, 1, (1 - u) / 0.35f);
                float wind = a.Step(N(r)) * 0.9f + b.Step(N(r)) * 0.35f * (0.6f + 0.4f * Mathf.Sin(t * 1.3f));
                float pad = 0;
                foreach (var f in new[] { 392f, 587.3f, 784f, 1174.7f }) pad += Mathf.Sin(2 * Mathf.PI * f * t + f) * 0.05f;
                s[i] = (wind + pad * Mathf.SmoothStep(0, 1, (u - 0.2f) / 0.5f)) * env;
            }
            return s;
        }

        /// <summary>Tintement bref et clair (cloche de laiton).</summary>
        static float[] Chime()
        {
            int n = (int)(0.9f * F); var s = new float[n];
            float[] f = { 1318.5f, 1975.5f, 2637f, 3951f }; float[] amp = { 0.5f, 0.3f, 0.16f, 0.07f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F, v = 0;
                for (int k = 0; k < f.Length; k++) v += amp[k] * Mathf.Sin(2 * Mathf.PI * f[k] * t + k) * Mathf.Exp(-t * (4f + k * 3f));
                s[i] = v * Mathf.Clamp01(t / 0.004f);
            }
            return s;
        }

        /// <summary>Apparition de la clé : un souffle qui monte, puis un arpège de cloches claires et un scintillement.</summary>
        static float[] KeyAppear(System.Random r, float dur)
        {
            int n = (int)(dur * F); var s = new float[n];
            var air = new Res(900f, 0.8f);
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F;
                float swell = Mathf.SmoothStep(0, 1, t / 1.2f) * Mathf.Exp(-Mathf.Max(0, t - 1.3f) * 2.5f);
                float v = air.Step(N(r)) * 0.5f * swell;
                for (int k = 0; k < notes.Length; k++)
                {
                    float t0 = 1.15f + k * 0.11f; if (t < t0) continue;
                    float u = t - t0;
                    v += (Mathf.Sin(2 * Mathf.PI * notes[k] * u) * 0.5f + Mathf.Sin(2 * Mathf.PI * notes[k] * 2.76f * u) * 0.15f) * Mathf.Exp(-u * 2.2f) * Mathf.Clamp01(u / 0.003f) * 0.35f;
                }
                if (t > 1.4f) v += Mathf.Sin(2 * Mathf.PI * (3200f + 600f * Mathf.Sin(t * 37f)) * t) * 0.03f * Mathf.Exp(-(t - 1.4f) * 1.6f) * (0.5f + 0.5f * Mathf.Sin(t * 53f));
                s[i] = v;
            }
            return s;
        }

        /// <summary>La clé glisse dans la serrure (frottement métallique bref) et vient en butée.</summary>
        static float[] KeyInsert(System.Random r)
        {
            int n = (int)(0.6f * F); var s = new float[n];
            var scrape = new Res(2400f, 6f); var scrape2 = new Res(4100f, 8f); var body = new Res(300f, 3f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)F;
                float env = t < 0.38f ? Mathf.Sin(Mathf.PI * t / 0.38f) : 0f;
                float x = N(r) * (0.6f + 0.4f * Mathf.Sin(t * 180f));
                float v = (scrape.Step(x) + scrape2.Step(x) * 0.6f) * env * 1.5f;
                if (t > 0.38f) { float u = t - 0.38f; v += (body.Step(N(r)) * 2f + Mathf.Sin(2 * Mathf.PI * 1900f * u) * 0.4f) * Mathf.Exp(-u * 35f); }
                s[i] = v;
            }
            return s;
        }

        static void Write(string name, float[] s)
        {
            MedinaAssetUtil.EnsureFolder(Folder);
            float max = 1e-5f; foreach (var v in s) max = Mathf.Max(max, Mathf.Abs(v));
            float g = 0.85f / max;
            string path = Path.GetFullPath($"{Folder}/{name}.wav");
            using (var fs = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int bytes = s.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes); w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(F); w.Write(F * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                foreach (var v in s) w.Write((short)Mathf.Clamp(v * g * 32767f, -32768f, 32767f));
            }
            AssetDatabase.ImportAsset($"{Folder}/{name}.wav", ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
