using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>The discovery journal (carnet de découvertes): list of entries + selected entry. Toggle with J.</summary>
    public class JournalView : MonoBehaviour
    {
        public bool IsOpen { get; private set; }

        CanvasGroup _group;
        RectTransform _page, _list, _detail;
        DiscoveryCard _card;
        Text _empty, _count;
        readonly List<(Button button, Text label, Image bg)> _rows = new();
        int _selected;
        float _lastNav;

        public void Build(RectTransform canvas)
        {
            var root = UIFactory.Stretch(UIFactory.Rect("JournalView", canvas));
            _group = root.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0;
            var dim = UIFactory.Image(root, "Dim", UIFactory.Theme != null ? UIFactory.Theme.vignette : null, new Color(0.05f, 0.03f, 0.02f, 0.66f));
            UIFactory.Stretch(dim.rectTransform);

            _page = UIFactory.Place(UIFactory.Rect("Page", root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1560, 900));
            var bg = UIFactory.Image(_page, "Parchment", UIFactory.Theme != null ? UIFactory.Theme.parchment : null, Color.white);
            UIFactory.Stretch(bg.rectTransform, -40);

            var title = UIFactory.Label(_page, "Title", "Carnet de découvertes", 58, UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(1000, 70));
            _count = UIFactory.Label(_page, "Subtitle", "", 24, UIFactory.Accent, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(_count.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -138), new Vector2(1000, 34));
            var div = UIFactory.Divider(_page, 420);
            UIFactory.Place(div.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -172), new Vector2(420, 28));

            // left column: entries
            _list = UIFactory.Place(UIFactory.Rect("List", _page), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120, -220), new Vector2(430, 560));
            var lv = UIFactory.VStack(_list, 0, 0, 0, 8, TextAnchor.UpperLeft);
            lv.childForceExpandWidth = true;
            // vertical rule between columns
            var rule = UIFactory.Image(_page, "Rule", null, new Color(0.35f, 0.24f, 0.13f, 0.35f));
            UIFactory.Place(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(585, -220), new Vector2(2, 560));

            // right column: selected entry
            _detail = UIFactory.Place(UIFactory.Rect("Detail", _page), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(625, -205), new Vector2(820, 600));
            UIFactory.VStack(_detail, 0, 0, 0, 8);
            _card = DiscoveryCard.Build(_detail, 820, 0.84f);

            _empty = UIFactory.Label(_page, "Empty", "Vos découvertes apparaîtront ici.\nApprochez-vous des portes, des inscriptions\net des objets de la médina, puis appuyez sur [E].", 30, UIFactory.InkSoft, TextAnchor.MiddleCenter, true);
            UIFactory.Place(_empty.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(1100, 300));

            var footer = UIFactory.Label(_page, "Footer", "[J] Refermer le carnet   ·   [↑] [↓] Parcourir", 24, UIFactory.InkSoft, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(1000, 40));
            root.gameObject.SetActive(false);
        }

        void Update()
        {
            var input = InputReader.Instance;
            if (input == null) return;
            bool otherScreen = InscriptionView.Instance != null && InscriptionView.Instance.IsOpen;
            if (!IsOpen)
            {
                if (input.JournalPressed && !otherScreen && !GameState.GameplayLocked) Open();
                return;
            }
            if (input.JournalPressed || input.CancelPressed) { Close(); return; }
            float y = input.Move.y;
            if (Mathf.Abs(y) > 0.5f && Time.unscaledTime - _lastNav > 0.22f && _rows.Count > 0)
            {
                _lastNav = Time.unscaledTime;
                Select(Mathf.Clamp(_selected + (y > 0 ? -1 : 1), 0, _rows.Count - 1));
            }
        }

        public void Open()
        {
            IsOpen = true;
            GameState.Lock();
            Refresh();
            _group.gameObject.SetActive(true);
            UIAudio.Play(UIAudio.Cue.PageOpen);
            StopAllCoroutines(); StartCoroutine(Fade(1f));
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            GameState.Unlock();
            UIAudio.Play(UIAudio.Cue.PageClose);
            StopAllCoroutines(); StartCoroutine(Fade(0f));
        }

        void Refresh()
        {
            foreach (var r in _rows) Destroy(r.button.gameObject);
            _rows.Clear();
            var entries = DiscoveryJournal.Instance != null ? DiscoveryJournal.Instance.Entries : new List<DiscoveryData>();
            _count.text = entries.Count == 0 ? "MÉDINA DE TUNIS" : $"MÉDINA DE TUNIS   ·   {entries.Count} découverte{(entries.Count > 1 ? "s" : "")}";
            _empty.gameObject.SetActive(entries.Count == 0);
            _detail.gameObject.SetActive(entries.Count > 0);
            _list.gameObject.SetActive(entries.Count > 0);
            for (int i = 0; i < entries.Count; i++)
            {
                int index = i;
                var row = UIFactory.Rect($"Entry_{i}", _list);
                var img = row.gameObject.AddComponent<Image>();
                img.color = new Color(0, 0, 0, 0);
                var btn = row.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { Select(index); UIAudio.Play(UIAudio.Cue.Select); });
                UIFactory.Layout(img, -1, 64);
                var label = UIFactory.Label(row, "Label", "", 28, UIFactory.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UIFactory.Stretch(label.rectTransform); label.rectTransform.offsetMin = new Vector2(22, 0);
                label.text = $"<size=19><color=#7f2b1a>{entries[i].category.ToUpperInvariant()}</color></size>\n{entries[i].title}";
                label.lineSpacing = 0.9f;
                _rows.Add((btn, label, img));
            }
            if (entries.Count > 0) Select(entries.Count - 1);
        }

        void Select(int i)
        {
            if (DiscoveryJournal.Instance == null || i < 0 || i >= _rows.Count) return;
            _selected = i;
            for (int k = 0; k < _rows.Count; k++)
                _rows[k].bg.color = k == i ? (UIFactory.Theme != null ? UIFactory.Theme.highlight : new Color(0.6f, 0.4f, 0.2f, 0.18f)) : new Color(0, 0, 0, 0);
            _card.Fill(DiscoveryJournal.Instance.Entries[i]);
        }

        IEnumerator Fade(float target)
        {
            float start = _group.alpha, t = 0;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.35f;
                _group.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0, 1, t));
                _page.localScale = Vector3.one * Mathf.Lerp(0.97f, 1f, _group.alpha);
                yield return null;
            }
            if (target <= 0f) _group.gameObject.SetActive(false);
        }
    }
}
