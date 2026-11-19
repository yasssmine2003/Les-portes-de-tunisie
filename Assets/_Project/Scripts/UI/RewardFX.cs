using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Le moment de la réussite (environ 5 secondes) : éclat d'étincelles dorées dans le monde, bannière « Défi réussi »,
    /// étoiles qui apparaissent une à une, motif de clous qui se dessine clou par clou puis s'envole vers sa case
    /// de la jauge Mémoire, et une petite phrase du Bey. Piloté par GameEvents ; les défis attendent <see cref="Busy"/>.
    /// </summary>
    public class RewardFX : MonoBehaviour
    {
        public static RewardFX Instance { get; private set; }
        public bool Busy { get; private set; }
        /// <summary>Position monde de l'éclat d'étincelles (posée par le défi avant de réussir).</summary>
        public static Vector3? BurstPosition;

        RectTransform _canvas, _root, _banner;
        CanvasGroup _group;
        Text _title, _subtitle, _time;
        readonly List<Image> _stars = new();
        DoorPatternData _pendingFragment;
        HeritageCardData _pendingCard;

        public void Build(RectTransform canvas)
        {
            Instance = this;
            _canvas = canvas;
            _root = UIFactory.Stretch(UIFactory.Rect("RewardFX", canvas));
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0; _group.blocksRaycasts = false;
            var glow = UIFactory.Image(_root, "Glow", UIFactory.Theme != null ? UIFactory.Theme.vignette : null, new Color(0.05f, 0.03f, 0.01f, 0.35f));
            UIFactory.Stretch(glow.rectTransform);

            _banner = UIFactory.Place(UIFactory.Rect("Banner", _root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(900, 250));
            var bg = UIFactory.Image(_banner, "Bg", UIFactory.Theme != null ? UIFactory.Theme.parchmentSmall : null, Color.white);
            UIFactory.Stretch(bg.rectTransform);
            _title = UIFactory.Label(_banner, "Title", "DÉFI RÉUSSI", 24, UIFactory.Accent, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(_title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(800, 34));
            _subtitle = UIFactory.Label(_banner, "Name", "", 46, UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(_subtitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -64), new Vector2(860, 60));
            for (int i = 0; i < 3; i++)
            {
                var st = UIFactory.Image(_banner, "Star" + i, UIFactory.Theme != null ? UIFactory.Theme.star : null, UIFactory.Gold);
                UIFactory.Place(st.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2((i - 1) * 74, 52), new Vector2(62, 62));
                _stars.Add(st);
            }
            _time = UIFactory.Label(_banner, "Time", "", 21, UIFactory.InkSoft, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UIFactory.Place(_time.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(800, 30));
            _root.gameObject.SetActive(false);

            GameEvents.ChallengeCompleted += OnCompleted;
            GameEvents.FragmentEarned += OnFragment;
            GameEvents.HeritageCardUnlocked += OnCard;
        }

        void OnDestroy()
        {
            GameEvents.ChallengeCompleted -= OnCompleted;
            GameEvents.FragmentEarned -= OnFragment;
            GameEvents.HeritageCardUnlocked -= OnCard;
            if (Instance == this) Instance = null;
        }

        void OnFragment(DoorPatternData p) => _pendingFragment = p;
        void OnCard(HeritageCardData c) => _pendingCard = c;

        void OnCompleted(ChallengeData c, int stars, float seconds)
        {
            Busy = true;
            StartCoroutine(Sequence(c, stars, seconds));
        }

        IEnumerator Sequence(ChallengeData c, int stars, float seconds)
        {
            yield return null; // les événements fragment / carte arrivent dans la même image
            var fragment = _pendingFragment; var card = _pendingCard;
            _pendingFragment = null; _pendingCard = null;

            if (BurstPosition.HasValue) WorldBurst(BurstPosition.Value);
            BurstPosition = null;
            UIAudio.Play(UIAudio.Cue.Success);

            _subtitle.text = c.titleFr;
            int m = Mathf.FloorToInt(seconds / 60f), s = Mathf.FloorToInt(seconds % 60f);
            _time.text = $"{m}:{s:00}   ·   {(ChallengeManager.Instance != null ? ChallengeManager.Instance.Record(c).hintsUsed : 0)} indice(s)";
            foreach (var st in _stars) { st.color = new Color(0.4f, 0.3f, 0.2f, 0.25f); st.rectTransform.localScale = Vector3.one; }
            _root.gameObject.SetActive(true);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.35f)
            {
                _group.alpha = t;
                _banner.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, Ease(t));
                yield return null;
            }
            _group.alpha = 1;

            // étoiles une à une
            for (int i = 0; i < 3; i++)
            {
                yield return Wait(0.32f);
                if (i >= stars) continue;
                UIAudio.Play(UIAudio.Cue.Star, 1f + i * 0.12f);
                var st = _stars[i];
                for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.3f)
                {
                    st.color = Color.Lerp(new Color(0.4f, 0.3f, 0.2f, 0.25f), UIFactory.Gold, t);
                    st.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.45f);
                    yield return null;
                }
                st.rectTransform.localScale = Vector3.one;
            }

            if (fragment != null) yield return FragmentFlight(fragment);
            else yield return Wait(1.2f);

            if (!string.IsNullOrWhiteSpace(c.beyCongrats) && DialogueView.Instance != null)
                DialogueView.Instance.Say("Le Bey", c.beyCongrats, 4f);

            for (float t = 1; t > 0; t -= Time.unscaledDeltaTime / 0.5f) { _group.alpha = t; yield return null; }
            _group.alpha = 0;
            _root.gameObject.SetActive(false);

            var toast = FindAnyObjectByType<ToastView>();
            if (card != null && toast != null) toast.Enqueue("NOUVELLE CARTE PATRIMOINE  ·  [J] CARNET", card.titleFr);
            Busy = false;
        }

        /// <summary>Le motif apparaît clou par clou au centre, puis vole jusqu'à sa case dans la jauge.</summary>
        IEnumerator FragmentFlight(DoorPatternData p)
        {
            var holder = UIFactory.Place(UIFactory.Rect("Fragment", _root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(300, 300));
            var halo = UIFactory.Image(holder, "Halo", UIFactory.Dot, new Color(1f, 0.78f, 0.38f, 0.35f));
            UIFactory.Stretch(halo.rectTransform, -60);
            var label = UIFactory.Label(holder, "Label", $"FRAGMENT DE PORTE  ·  {p.nameFr.ToUpperInvariant()}", 22, new Color(1f, 0.93f, 0.78f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(label.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(700, 30));
            var prev = PatternPreview.Build(holder, p, 260, new Color(1f, 0.82f, 0.42f, 0f));
            prev.Root.anchoredPosition = Vector2.zero;

            // pose clou par clou, avec un tintement de plus en plus serré
            float per = Mathf.Clamp(1.4f / Mathf.Max(1, prev.Studs.Count), 0.02f, 0.08f);
            for (int i = 0; i < prev.Studs.Count; i++)
            {
                prev.Studs[i].color = new Color(1f, 0.82f, 0.42f, 0.98f);
                prev.Studs[i].rectTransform.localScale = Vector3.one * 1.6f;
                if (i % 3 == 0) UIAudio.Play(UIAudio.Cue.Tick, 0.9f + (i / (float)prev.Studs.Count) * 0.4f);
                StartCoroutine(Settle(prev.Studs[i].rectTransform));
                yield return Wait(per);
            }
            yield return Wait(0.5f);
            label.enabled = false;

            // envol vers la jauge, avec une traînée d'étincelles
            var gauge = MemoryGaugeView.Instance;
            var target = gauge != null ? gauge.SlotFor(p) : null;
            Vector2 from = holder.anchoredPosition;
            Vector2 to = from;
            if (target != null)
            {
                Vector3 world = target.TransformPoint(target.rect.center);
                to = (Vector2)_root.InverseTransformPoint(world);
            }
            UIAudio.Play(UIAudio.Cue.Whoosh);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.8f)
            {
                float e = Ease(t);
                Vector2 pos = Vector2.Lerp(from, to, e) + Vector2.up * Mathf.Sin(e * Mathf.PI) * 160f;
                holder.anchoredPosition = pos;
                holder.localScale = Vector3.one * Mathf.Lerp(1f, 0.16f, e);
                if (Random.value < 0.6f) Spark(pos);
                yield return null;
            }
            UIAudio.Play(UIAudio.Cue.Star, 1.3f);
            if (gauge != null) gauge.Land(p);
            Destroy(holder.gameObject);
            yield return Wait(0.6f);
        }

        IEnumerator Settle(RectTransform r)
        {
            for (float t = 0; t < 1 && r != null; t += Time.unscaledDeltaTime / 0.25f) { r.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, t); yield return null; }
            if (r != null) r.localScale = Vector3.one;
        }

        void Spark(Vector2 pos)
        {
            var img = UIFactory.Image(_root, "Spark", UIFactory.Dot, new Color(1f, 0.85f, 0.5f, 0.95f));
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.rectTransform.anchoredPosition = pos + Random.insideUnitCircle * 14f;
            img.rectTransform.sizeDelta = Vector2.one * Random.Range(6f, 14f);
            StartCoroutine(FadeSpark(img));
        }

        IEnumerator FadeSpark(Image img)
        {
            Vector2 v = Random.insideUnitCircle * 40f + Vector2.down * 30f;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.7f)
            {
                img.rectTransform.anchoredPosition += v * Time.unscaledDeltaTime;
                var c = img.color; c.a = 0.95f * (1 - t); img.color = c;
                yield return null;
            }
            Destroy(img.gameObject);
        }

        /// <summary>Éclat d'étincelles dorées dans le monde (système de particules créé à la volée).</summary>
        public static void WorldBurst(Vector3 position)
        {
            var go = new GameObject("FX_GoldBurst");
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1.5f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.45f), new Color(1f, 0.65f, 0.25f));
            main.gravityModifier = -0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 90), new ParticleSystem.Burst(0.25f, 40) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.25f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.1f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.4f; noise.frequency = 0.8f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (UIFactory.Theme != null && UIFactory.Theme.sparkMaterial != null) r.sharedMaterial = UIFactory.Theme.sparkMaterial;
            ps.Play();
        }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
        static float Ease(float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));
    }
}
