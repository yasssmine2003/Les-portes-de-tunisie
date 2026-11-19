using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie.AI
{
    /// <summary>
    /// Small, unobtrusive indicator in the top-left corner while the autonomous exploration runs:
    /// "MODE EXPLORATION AUTOMATIQUE", the current destination and what the Bey is doing. Uses the game's UI theme.
    /// </summary>
    public class AutonomousExplorationHUD : MonoBehaviour
    {
        CanvasGroup _group;
        Text _title, _destination, _status, _keys;
        Image _dot;
        bool _visible, _hiddenForCapture;

        void Start() => Build();

        void Build()
        {
            if (_group != null) return;
            var canvasGo = new GameObject("AutoExploration_Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.layer = 5;
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 90; // below the discovery card (100)
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;

            var root = UIFactory.Place(UIFactory.Rect("AutoExploration", canvasGo.transform), new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -32), new Vector2(560, 132));
            _group = root.gameObject.AddComponent<CanvasGroup>(); _group.alpha = 0; _group.blocksRaycasts = false; _group.interactable = false;
            var bg = UIFactory.Image(root, "Bg", null, new Color(0.07f, 0.045f, 0.03f, 0.55f));
            UIFactory.Stretch(bg.rectTransform);
            var rule = UIFactory.Image(root, "Rule", null, UIFactory.Gold); rule.color = UIFactory.Gold;
            UIFactory.Place(rule.rectTransform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(3, 132));
            rule.rectTransform.anchorMax = new Vector2(0, 1); rule.rectTransform.sizeDelta = new Vector2(3, 0);

            _dot = UIFactory.Image(root, "Dot", null, new Color(0.85f, 0.32f, 0.18f)); _dot.color = new Color(0.85f, 0.32f, 0.18f);
            UIFactory.Place(_dot.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(26, -26), new Vector2(11, 11));

            var cream = new Color(0.97f, 0.92f, 0.82f);
            _title = UIFactory.Label(root, "Title", "MODE EXPLORATION AUTOMATIQUE", 21, UIFactory.Gold, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Place(_title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -12), new Vector2(500, 30));
            _destination = UIFactory.Label(root, "Destination", "", 27, cream, TextAnchor.UpperLeft);
            UIFactory.Place(_destination.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -42), new Vector2(530, 36));
            _status = UIFactory.Label(root, "Status", "", 21, new Color(0.85f, 0.78f, 0.66f), TextAnchor.UpperLeft, true);
            UIFactory.Place(_status.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -78), new Vector2(530, 28));
            _keys = UIFactory.Label(root, "Keys", "F7 pause   ·   F8 reprendre la main", 17, new Color(0.75f, 0.68f, 0.56f), TextAnchor.UpperLeft);
            UIFactory.Place(_keys.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -104), new Vector2(530, 24));
        }

        public void Show(bool on) { Build(); _visible = on; }
        public void SetHiddenForCapture(bool hidden) { _hiddenForCapture = hidden; if (_group != null && hidden) _group.alpha = 0; }

        public void Set(string destination, string status, bool paused)
        {
            Build();
            _destination.text = string.IsNullOrEmpty(destination) ? "" : $"Destination : {destination}";
            _status.text = status;
            _keys.text = paused ? "F7 reprendre   ·   F8 reprendre la main   ·   déplacement manuel possible" : "F7 pause   ·   F8 reprendre la main";
            _dot.color = paused ? new Color(0.75f, 0.68f, 0.56f) : new Color(0.85f, 0.32f, 0.18f);
        }

        void Update()
        {
            if (_group == null) return;
            if (_hiddenForCapture) { _group.alpha = 0; return; }
            // fade away while a discovery card or the journal fills the screen
            bool card = InscriptionView.Instance != null && InscriptionView.Instance.IsOpen;
            float target = _visible ? (card ? 0.35f : 1f) : 0f;
            _group.alpha = Mathf.MoveTowards(_group.alpha, target, Time.unscaledDeltaTime / 0.35f);
            if (_dot != null && _visible) { var c = _dot.color; c.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 1.6f)); _dot.color = c; }
        }
    }
}
