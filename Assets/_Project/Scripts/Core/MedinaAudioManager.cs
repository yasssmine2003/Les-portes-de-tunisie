using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>
    /// Musique de la médina de Tunis.
    /// La musique (malouf : oud, qanun, ney, rebab, tar et bendir légers) est un clip à fournir (Medina_Malouf_Background) :
    /// elle démarre une seule fois à l'entrée dans la scène, monte en fondu et tourne en boucle sans couture
    /// (fondu enchaîné programmé sur l'horloge audio, utile si le fichier ne boucle pas parfaitement).
    /// Rien d'autre ne la touche : portes, défis, personnages et carnet ne la relancent jamais.
    /// Pas d'ambiances de fond : la médina ne garde que les sons des défis et des découvertes.
    /// Fondu de sortie : dès que le SceneLoader commence un voyage (le voile tombe), la musique descend ; si le voyage échoue, elle remonte.
    /// Volume : réglage « musique » du joueur (le volume général passe par AudioListener.volume) × réglage de l'inspecteur.
    /// </summary>
    [DisallowMultipleComponent]
    public class MedinaAudioManager : MonoBehaviour
    {
        [Header("Musique (malouf)")]
        [Tooltip("Medina_Malouf_Background : à déposer dans Assets/_Project/Art/Audio/Medina/Musique, ou à glisser ici directement.")]
        public AudioClip music;
        [Range(0f, 1f)] public float musicVolume = 0.42f;
        [Tooltip("Fondu enchaîné entre la fin du morceau et sa reprise (secondes). 0 = boucle simple, si le fichier boucle déjà sans couture.")]
        [Range(0f, 8f)] public float loopCrossfade = 3f;
        [Tooltip("Silence avant la première note, le temps que le voile du voyage se lève.")]
        [Range(0f, 5f)] public float musicDelay = 0.6f;

        [Header("Fondus")]
        [Range(0.1f, 10f)] public float fadeInDuration = 4f;
        [Tooltip("Aligné sur le voile du SceneLoader (0,8 s).")]
        [Range(0.1f, 5f)] public float fadeOutDuration = 0.8f;

        readonly AudioSource[] _music = new AudioSource[2];
        readonly double[] _startDsp = new double[2];
        readonly bool[] _rampIn = new bool[2];
        int _current;
        double _nextStartDsp;
        bool _crossfadeLoop, _musicStarted, _leaving;
        float _fade, _sinceStart;

        void Awake()
        {
            for (int i = 0; i < 2; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false; s.loop = false; s.volume = 0f;
                s.spatialBlend = 0f; s.priority = 0; s.dopplerLevel = 0f;
                s.bypassReverbZones = true;
                _music[i] = s;
            }
        }

        void Start()
        {
            if (music == null)
                Debug.LogWarning("[MedinaAudio] Aucune musique assignée : déposer Medina_Malouf_Background dans Assets/_Project/Art/Audio/Medina/Musique puis relancer l'installation (ou l'assigner dans l'inspecteur).", this);
            Apply();
        }

        void StartMusic()
        {
            _musicStarted = true;
            if (music == null) return;
            double now = AudioSettings.dspTime + 0.1;
            // le fondu enchaîné demande un morceau assez long : sinon, boucle simple
            _crossfadeLoop = loopCrossfade > 0.05f && music.length > loopCrossfade * 2f + 2f;
            var s = _music[0];
            s.clip = music;
            s.loop = !_crossfadeLoop;
            s.PlayScheduled(now);
            _startDsp[0] = now; _rampIn[0] = false; _current = 0;
            _nextStartDsp = now + music.length - loopCrossfade;
            if (_crossfadeLoop) _music[1].clip = music;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _sinceStart += dt;
            if (!_musicStarted && _sinceStart >= musicDelay) StartMusic();

            // voyage : le voile tombe → fondu de sortie ; voyage annulé → on remonte
            if (!_leaving && SceneLoader.Loading) _leaving = true;
            else if (_leaving && !SceneLoader.Loading) _leaving = false;

            _fade = _leaving
                ? Mathf.MoveTowards(_fade, 0f, dt / fadeOutDuration)
                : Mathf.MoveTowards(_fade, 1f, dt / fadeInDuration);

            if (_crossfadeLoop) ScheduleNextLoop();
            Apply();
        }

        /// <summary>Programme la reprise du morceau une seconde à l'avance, sur la source qui ne joue pas.</summary>
        void ScheduleNextLoop()
        {
            if (AudioSettings.dspTime < _nextStartDsp - 1.0) return;
            int next = 1 - _current;
            _music[next].PlayScheduled(_nextStartDsp);
            _startDsp[next] = _nextStartDsp; _rampIn[next] = true;
            _current = next;
            _nextStartDsp += music.length - loopCrossfade;
        }

        void Apply()
        {
            var st = SaveSystem.Data != null ? SaveSystem.Data.settings : null;
            float userMusic = st != null ? st.musicVolume : 0.8f;
            float fade = Smooth(_fade);

            if (music != null)
            {
                double now = AudioSettings.dspTime;
                for (int i = 0; i < 2; i++)
                {
                    var s = _music[i];
                    if (s.clip == null) continue;
                    float env = 1f;
                    if (_crossfadeLoop)
                    {
                        float t = (float)(now - _startDsp[i]);
                        if (t < 0f || t > music.length) env = 0f;
                        else
                        {
                            if (_rampIn[i]) env *= Mathf.Clamp01(t / loopCrossfade);
                            env *= Mathf.Clamp01((music.length - t) / loopCrossfade);
                            env = Mathf.Sqrt(env); // fondu à puissance constante : pas de creux au milieu
                        }
                    }
                    s.volume = env * musicVolume * userMusic * fade;
                }
            }
        }

        static float Smooth(float x) => x * x * (3f - 2f * x);
    }
}
