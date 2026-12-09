using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Jauge « Mémoire de la Médina », toujours visible mais discrète (coin haut gauche) : une fine barre dorée,
    /// le pourcentage, et une case par fragment de porte de la région (pleine quand le fragment est obtenu).
    /// Elle s'avive quelques secondes à chaque progrès, puis redevient translucide.
    /// </summary>
    public class MemoryGaugeView : MonoBehaviour
    {
        public static MemoryGaugeView Instance { get; private set; }
        const float RestAlpha = 0.62f;

        CanvasGroup _group;
        RectTransform _root, _fill, _slotsRow;
        Text _percent, _label;
        readonly List<(DoorPatternData pattern, Image ring, PatternPreview preview)> _slots = new();
        float _shown, _target, _wake;

        public void Build(RectTransform canvas)
        {
            Instance = this;
            _root = UIFactory.Place(UIFactory.Rect("MemoryGauge", canvas), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -34), new Vector2(380, 104));
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0; _group.blocksRaycasts = false;
            var shade = UIFactory.Image(_root, "Shade", UIFactory.Theme != null ? UIFactory.Theme.vignette : null, new Color(0.06f, 0.035f, 0.02f, 0.38f));
            UIFactory.Stretch(shade.rectTransform, -16);

            _label = UIFactory.Label(_root, "Label", "MÉMOIRE DE LA MÉDINA", 19, new Color(0.97f, 0.9f, 0.74f), TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Place(_label.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(300, 26));
            _percent = UIFactory.Label(_root, "Percent", "0 %", 19, UIFactory.Gold, TextAnchor.UpperRight, false, FontStyle.Bold);
            UIFactory.Place(_percent.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(80, 26));

            var track = UIFactory.Image(_root, "Track", null, new Color(0.95f, 0.88f, 0.7f, 0.25f));
            UIFactory.Place(track.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -32), new Vector2(380, 6));
            var fill = UIFactory.Image(track.rectTransform, "Fill", null, new Color(0.86f, 0.66f, 0.3f, 0.98f));
            _fill = fill.rectTransform;
            _fill.anchorMin = Vector2.zero; _fill.anchorMax = new Vector2(0, 1); _fill.pivot = new Vector2(0, 0.5f);
            _fill.offsetMin = Vector2.zero; _fill.offsetMax = Vector2.zero;

            _slotsRow = UIFactory.Place(UIFactory.Rect("Fragments", _root), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -50), new Vector2(380, 48));
            GameEvents.MemoryChanged += OnMemory;
            GameEvents.FragmentEarned += OnFragment;
        }

        void Start() => BuildSlots();

        void OnDestroy()
        {
            GameEvents.MemoryChanged -= OnMemory;
            GameEvents.FragmentEarned -= OnFragment;
            if (Instance == this) Instance = null;
        }

        void BuildSlots()
        {
            var cm = ChallengeManager.Instance;
            if (cm == null) return;
            var patterns = cm.RegionFragments.ToList();
            for (int i = 0; i < patterns.Count; i++)
            {
                var ring = UIFactory.Image(_slotsRow, "Slot_" + patterns[i].id, UIFactory.Theme != null ? UIFactory.Theme.medallion : null, new Color(0.95f, 0.88f, 0.7f, 0.5f));
                UIFactory.Place(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(i * 54, 0), new Vector2(46, 46));
                var prev = PatternPreview.Build(ring.rectTransform, patterns[i], 34, new Color(0.95f, 0.88f, 0.7f, 0.25f));
                prev.Root.anchoredPosition = Vector2.zero;
                _slots.Add((patterns[i], ring, prev));
            }
            RefreshSlots();
            _target = cm.Memory; _shown = _target;
        }

        void RefreshSlots()
        {
            var cm = ChallengeManager.Instance;
            foreach (var s in _slots)
            {
                bool owned = cm != null && cm.HasFragment(s.pattern);
                s.ring.color = owned ? new Color(0.9f, 0.7f, 0.32f, 0.98f) : new Color(0.95f, 0.88f, 0.7f, 0.45f);
                s.preview.SetColor(owned ? new Color(0.16f, 0.09f, 0.04f, 0.97f) : new Color(0.95f, 0.88f, 0.7f, 0.22f));
            }
        }

        /// <summary>Position écran (canvas) de la case d'un fragment : la destination de l'effet de récompense.</summary>
        public RectTransform SlotFor(DoorPatternData p)
        {
            foreach (var s in _slots) if (s.pattern == p) return s.ring.rectTransform;
            return _root;
        }

        void OnMemory(float v) { _target = v; _wake = 4f; }

        // ---- région sans défis de portes (le Sahara) : la jauge est alimentée de l'extérieur, une pastille par souvenir
        string _extLabel; readonly List<Image> _extSlots = new();

        /// <summary>Alimente la jauge depuis une autre mémoire que celle des défis (ex. « MÉMOIRE DU SAHARA »).</summary>
        public void SetExternal(string label, int owned, int total, bool wake)
        {
            if (ChallengeManager.Instance != null) return;
            _extLabel = label; _label.text = label;
            while (_extSlots.Count < total)
            {
                var dot = UIFactory.Image(_slotsRow, "Souvenir_" + _extSlots.Count, UIFactory.Theme != null ? UIFactory.Theme.medallion : null, Color.white);
                UIFactory.Place(dot.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(_extSlots.Count * 40, 0), new Vector2(30, 30));
                _extSlots.Add(dot);
            }
            for (int i = 0; i < _extSlots.Count; i++)
                _extSlots[i].color = i < owned ? new Color(1f, 0.62f, 0.16f, 1f) : new Color(0.32f, 0.22f, 0.12f, 0.55f);
            _target = total > 0 ? owned / (float)total : 0f;
            if (!wake) _shown = _target; else _wake = 4f;
        }
        void OnFragment(DoorPatternData p) => _wake = 4f;

        /// <summary>Appelé par l'effet de récompense quand le fragment volant atteint sa case.</summary>
        public void Land(DoorPatternData p) { RefreshSlots(); _wake = 4f; }

        void Update()
        {
            if (ChallengeManager.Instance == null && _extLabel == null)
            {   // aucune mémoire à montrer dans cette région : la jauge reste cachée (plus de « Médina » hors de la médina)
                _group.alpha = Mathf.MoveTowards(_group.alpha, 0f, Time.unscaledDeltaTime / 0.6f);
                return;
            }
            _shown = Mathf.MoveTowards(_shown, _target, Time.unscaledDeltaTime * 0.35f);
            _fill.anchorMax = new Vector2(_shown, 1);
            _percent.text = $"{Mathf.RoundToInt(_shown * 100)} %";
            var cm = ChallengeManager.Instance; // chaque région nomme sa jauge (Médina, Sidi Bou Saïd…)
            if (cm != null && !string.IsNullOrEmpty(cm.gaugeLabel) && _label.text != cm.gaugeLabel) _label.text = cm.gaugeLabel;
            _wake -= Time.unscaledDeltaTime;
            float a = _wake > 0 ? 1f : RestAlpha;
            _group.alpha = Mathf.MoveTowards(_group.alpha, a, Time.unscaledDeltaTime / 0.6f);
        }
    }
}
