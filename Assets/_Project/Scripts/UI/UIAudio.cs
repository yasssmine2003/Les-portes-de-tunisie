using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Interface sounds synthesised at startup (no audio assets needed yet): a soft bell-like chime for
    /// discoveries, a paper rustle for the journal, and (Phase 1) the challenge cues: success phrase,
    /// star pop, metallic stud tick, soft wooden "not quite" knock and a whoosh for flying rewards.
    /// Every clip is a public field: a recorded clip assigned in the inspector replaces the synthesised one.
    /// The SFX volume comes from the save settings.
    /// </summary>
    public class UIAudio : MonoBehaviour
    {
        public enum Cue { Discover, PageOpen, PageClose, Select, Success, Star, Tick, SoftError, Whoosh, Pour }
        static UIAudio _instance;

        public AudioClip discover, page, select;
        [Header("Défis (Phase 1)")]
        public AudioClip success, star, tick, softError, whoosh, pour;
        [Range(0, 1)] public float volume = 0.55f;
        AudioSource _source;

        void Awake()
        {
            _instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false; _source.spatialBlend = 0f;
            if (discover == null) discover = Chime("UI_Discover", new[] { 659.25f, 987.77f, 1661.2f, 2489f }, 2.4f);
            if (page == null) page = Rustle(0.32f, 11);
            if (select == null) select = Rustle(0.08f, 23);
            if (success == null) success = Arpeggio();
            if (star == null) star = Chime("UI_Star", new[] { 1318.5f, 1975.5f, 3322f, 4980f }, 1.1f);
            if (tick == null) tick = Chime("UI_Tick", new[] { 2637f, 3951f, 5274f, 7040f }, 0.35f);
            if (softError == null) softError = Knock();
            if (whoosh == null) whoosh = Rustle(0.55f, 37, "UI_Whoosh");
            if (pour == null) pour = Rustle(0.9f, 51, "UI_Pour");
        }

        void OnDestroy() { if (_instance == this) _instance = null; }

        public static void Play(Cue cue, float pitch = 1f)
        {
            if (_instance == null || _instance._source == null) return;
            var i = _instance;
            var clip = cue switch
            {
                Cue.Discover => i.discover, Cue.Select => i.select, Cue.Success => i.success, Cue.Star => i.star,
                Cue.Tick => i.tick, Cue.SoftError => i.softError, Cue.Whoosh => i.whoosh, Cue.Pour => i.pour, _ => i.page
            };
            float v = cue switch { Cue.Select => 0.35f, Cue.PageClose => 0.6f, Cue.Tick => 0.45f, Cue.Whoosh => 0.5f, Cue.SoftError => 0.8f, _ => 1f };
            var settings = SaveSystem.Data.settings;
            float master = settings != null ? settings.sfxVolume : 1f; // le volume général passe par AudioListener.volume
            if (clip == null) return;
            i._source.pitch = pitch;
            i._source.PlayOneShot(clip, i.volume * v * master);
        }

        // ---------------------------------------------------------------- synthèse
        /// <summary>Small bronze bell: inharmonic partials, gentle attack, exponential decays.</summary>
        static AudioClip Chime(string name, float[] f, float len)
        {
            const int rate = 44100; int n = (int)(rate * len);
            var data = new float[n];
            float[] a = { 0.5f, 0.32f, 0.14f, 0.06f }; float[] d = { 1.6f, 2.2f, 3.4f, 5f };
            float k0 = 2.4f / len; // shorter clips decay faster
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate, s = 0;
                for (int k = 0; k < f.Length; k++) s += a[k] * Mathf.Sin(2 * Mathf.PI * f[k] * t + k) * Mathf.Exp(-d[k] * k0 * t);
                data[i] = s * Mathf.Clamp01(t / 0.006f) * 0.6f;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Success phrase: four bell notes rising on a pentatonic-like scale (D, F#, A, D').</summary>
        static AudioClip Arpeggio()
        {
            const int rate = 44100; float len = 2.6f; int n = (int)(rate * len);
            var data = new float[n];
            float[] notes = { 587.3f, 740f, 880f, 1174.7f };
            for (int j = 0; j < notes.Length; j++)
            {
                int start = (int)(rate * j * 0.14f);
                for (int i = start; i < n; i++)
                {
                    float t = (i - start) / (float)rate;
                    float s = 0.5f * Mathf.Sin(2 * Mathf.PI * notes[j] * t) * Mathf.Exp(-1.8f * t)
                            + 0.2f * Mathf.Sin(2 * Mathf.PI * notes[j] * 2.76f * t) * Mathf.Exp(-4f * t)
                            + 0.08f * Mathf.Sin(2 * Mathf.PI * notes[j] * 5.4f * t) * Mathf.Exp(-7f * t);
                    data[i] += s * Mathf.Clamp01(t / 0.005f) * 0.42f;
                }
            }
            var clip = AudioClip.Create("UI_Success", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Soft wooden knock (never harsh): low damped tone with a short noise transient.</summary>
        static AudioClip Knock()
        {
            const int rate = 44100; float len = 0.45f; int n = (int)(rate * len);
            var data = new float[n]; var rng = new System.Random(7);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float body = Mathf.Sin(2 * Mathf.PI * 165f * t) * Mathf.Exp(-14f * t) + 0.5f * Mathf.Sin(2 * Mathf.PI * 247f * t) * Mathf.Exp(-20f * t);
                float click = ((float)rng.NextDouble() * 2 - 1) * Mathf.Exp(-120f * t) * 0.3f;
                data[i] = (body + click) * 0.55f;
            }
            var clip = AudioClip.Create("UI_SoftError", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Rustle(float len, int seed, string name = "UI_Page")
        {
            const int rate = 44100; int n = (int)(rate * len);
            var data = new float[n]; var rng = new System.Random(seed);
            float lp = 0, prev = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float noise = (float)rng.NextDouble() * 2 - 1;
                lp += (noise - lp) * 0.35f;              // soften
                float hp = lp - prev; prev = lp;          // remove rumble
                float env = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.6f)) * (0.6f + 0.4f * Mathf.PerlinNoise(t * 30f, seed));
                data[i] = hp * env * 0.9f;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
