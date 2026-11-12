using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Subtle interface sounds synthesised at startup (no audio assets needed yet):
    /// a soft bell-like chime for discoveries and a paper rustle for the journal.
    /// Replace the generated clips with recorded ones when the sound design is ready.
    /// </summary>
    public class UIAudio : MonoBehaviour
    {
        public enum Cue { Discover, PageOpen, PageClose, Select }
        static UIAudio _instance;

        public AudioClip discover, page, select;
        [Range(0, 1)] public float volume = 0.55f;
        AudioSource _source;

        void Awake()
        {
            _instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false; _source.spatialBlend = 0f;
            if (discover == null) discover = Chime();
            if (page == null) page = Rustle(0.32f, 11);
            if (select == null) select = Rustle(0.08f, 23);
        }

        void OnDestroy() { if (_instance == this) _instance = null; }

        public static void Play(Cue cue)
        {
            if (_instance == null || _instance._source == null) return;
            var clip = cue switch { Cue.Discover => _instance.discover, Cue.Select => _instance.select, _ => _instance.page };
            float v = cue == Cue.Select ? 0.35f : cue == Cue.PageClose ? 0.6f : 1f;
            if (clip != null) _instance._source.PlayOneShot(clip, _instance.volume * v);
        }

        static AudioClip Chime()
        {
            const int rate = 44100; float len = 2.4f; int n = (int)(rate * len);
            var data = new float[n];
            // two inharmonic partials of a small bronze bell, gentle attack, long decay
            float[] f = { 659.25f, 987.77f, 1661.2f, 2489f }; float[] a = { 0.5f, 0.32f, 0.14f, 0.06f }; float[] d = { 1.6f, 2.2f, 3.4f, 5f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate, s = 0;
                for (int k = 0; k < f.Length; k++) s += a[k] * Mathf.Sin(2 * Mathf.PI * f[k] * t + k) * Mathf.Exp(-d[k] * t);
                float attack = Mathf.Clamp01(t / 0.012f);
                data[i] = s * attack * 0.6f;
            }
            var clip = AudioClip.Create("UI_Discover", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Rustle(float len, int seed)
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
            var clip = AudioClip.Create("UI_Page", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
