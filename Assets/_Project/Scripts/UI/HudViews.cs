using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>Contextual prompt ("[E] Examiner ...") floating near the focused interactable.</summary>
    public class InteractionPromptView : MonoBehaviour
    {
        RectTransform _canvas, _root;
        CanvasGroup _group;
        Text _label;
        Interactable _focus;

        public void Build(RectTransform canvas)
        {
            _canvas = canvas;
            _root = UIFactory.Place(UIFactory.Rect("InteractionPrompt", canvas), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(330, 62));
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0; _group.blocksRaycasts = false;
            var bg = UIFactory.Image(_root, "Bg", UIFactory.Theme != null ? UIFactory.Theme.parchmentSmall : null, new Color(1, 1, 1, 0.95f));
            UIFactory.Stretch(bg.rectTransform);
            var badge = UIFactory.Image(_root, "Key", UIFactory.Theme != null ? UIFactory.Theme.keyBadge : null, UIFactory.Theme != null && UIFactory.Theme.keyBadge != null ? Color.white : UIFactory.Accent);
            UIFactory.Place(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14, 0), new Vector2(42, 42));
            var key = UIFactory.Label(badge.rectTransform, "E", "E", 26, new Color(0.98f, 0.93f, 0.82f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Stretch(key.rectTransform);
            _label = UIFactory.Label(_root, "Label", "", 27, UIFactory.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UIFactory.Stretch(_label.rectTransform); _label.rectTransform.offsetMin = new Vector2(68, 0); _label.rectTransform.offsetMax = new Vector2(-16, 0);
            PlayerInteractor.FocusChanged += OnFocus;
        }

        void OnDestroy() => PlayerInteractor.FocusChanged -= OnFocus;
        void OnFocus(Interactable i) => _focus = i;

        void LateUpdate()
        {
            bool show = _focus != null && !GameState.GameplayLocked;
            var cam = Camera.main;
            if (show && cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(_focus.PromptPosition);
                if (sp.z < 0.1f) show = false;
                else
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, sp, null, out var local);
                    Vector2 half = _canvas.rect.size * 0.5f;
                    local.x = Mathf.Clamp(local.x, -half.x + 200, half.x - 200);
                    local.y = Mathf.Clamp(local.y, -half.y + 90, half.y - 160);
                    _root.anchoredPosition = Vector2.Lerp(_root.anchoredPosition, local, _group.alpha < 0.05f ? 1f : 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                    string text = _focus.PromptText;
                    if (_label.text != text)
                    {
                        _label.text = text;
                        _root.sizeDelta = new Vector2(Mathf.Clamp(_label.preferredWidth + 92, 200, 560), 62);
                    }
                }
            }
            _group.alpha = Mathf.MoveTowards(_group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime / 0.18f);
        }
    }

    /// <summary>Small notification card (top-right), queued while a full-screen view is open.</summary>
    public class ToastView : MonoBehaviour
    {
        CanvasGroup _group; Text _title, _text;
        readonly Queue<(string, string)> _queue = new();
        bool _showing;

        public void Build(RectTransform canvas)
        {
            var root = UIFactory.Place(UIFactory.Rect("Toast", canvas), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48, -44), new Vector2(560, 120));
            _group = root.gameObject.AddComponent<CanvasGroup>(); _group.alpha = 0; _group.blocksRaycasts = false;
            var bg = UIFactory.Image(root, "Bg", UIFactory.Theme != null ? UIFactory.Theme.parchmentSmall : null, Color.white);
            UIFactory.Stretch(bg.rectTransform);
            var star = UIFactory.Image(root, "Star", UIFactory.Theme != null ? UIFactory.Theme.star : null, UIFactory.Gold);
            UIFactory.Place(star.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(54, 54));
            _title = UIFactory.Label(root, "Title", "", 21, UIFactory.Accent, TextAnchor.LowerLeft, false, FontStyle.Bold);
            UIFactory.Place(_title.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0f), new Vector2(96, 4), new Vector2(440, 34));
            _text = UIFactory.Label(root, "Text", "", 27, UIFactory.Ink, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Place(_text.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 1f), new Vector2(96, 4), new Vector2(440, 50));
            DiscoveryJournal.Discovered += d => Enqueue("NOUVELLE DÉCOUVERTE  ·  [J] CARNET", d.title);
        }

        public void Enqueue(string title, string text) => _queue.Enqueue((title, text));

        void Update()
        {
            if (_showing || _queue.Count == 0 || GameState.GameplayLocked) return;
            var (t, x) = _queue.Dequeue();
            StartCoroutine(ShowRoutine(t, x));
        }

        IEnumerator ShowRoutine(string title, string text)
        {
            _showing = true; _title.text = title; _text.text = text;
            for (float a = 0; a < 1; a += Time.unscaledDeltaTime / 0.35f) { _group.alpha = a; yield return null; }
            _group.alpha = 1;
            // stay 4.5 s of visible time; hidden while a full-screen view (journal, card) is open
            for (float shown = 0; shown < 4.5f; )
            {
                bool hidden = GameState.GameplayLocked;
                _group.alpha = Mathf.MoveTowards(_group.alpha, hidden ? 0f : 1f, Time.unscaledDeltaTime / 0.2f);
                if (!hidden) shown += Time.unscaledDeltaTime;
                yield return null;
            }
            for (float a = 1; a > 0; a -= Time.unscaledDeltaTime / 0.6f) { _group.alpha = a; yield return null; }
            _group.alpha = 0; _showing = false;
        }
    }

    /// <summary>Controls reminder shown at the start, fading away once the player has moved.</summary>
    public class ControlsHintView : MonoBehaviour
    {
        CanvasGroup _group; float _t; bool _moved;

        public void Build(RectTransform canvas)
        {
            var root = UIFactory.Place(UIFactory.Rect("ControlsHint", canvas), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(1320, 58));
            _group = root.gameObject.AddComponent<CanvasGroup>(); _group.alpha = 0; _group.blocksRaycasts = false;
            var bg = UIFactory.Image(root, "Bg", null, new Color(0.08f, 0.05f, 0.03f, 0.45f));
            UIFactory.Stretch(bg.rectTransform);
            var l = UIFactory.Label(root, "Text", "<b>ZQSD / WASD</b>  se déplacer     ·     <b>Maj</b>  presser le pas     ·     <b>E</b>  interagir     ·     <b>H</b>  indice     ·     <b>J</b>  carnet de voyage", 25, new Color(0.97f, 0.92f, 0.82f), TextAnchor.MiddleCenter);
            UIFactory.Stretch(l.rectTransform);
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            var input = InputReader.Instance;
            if (input != null && input.Move.sqrMagnitude > 0.1f && _t > 2f) _moved = true;
            float target = _t < 1.2f ? 0f : (_moved && _t > 9f) || _t > 25f ? 0f : 1f;
            _group.alpha = Mathf.MoveTowards(_group.alpha, target, Time.unscaledDeltaTime / 0.8f);
            if (_t > 30f && _group.alpha <= 0f) enabled = false;
        }
    }
}
