using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>Full-screen parchment card revealing a discovery. Closes with E / Échap.</summary>
    public class InscriptionView : MonoBehaviour
    {
        public static InscriptionView Instance { get; private set; }
        public bool IsOpen { get; private set; }

        CanvasGroup _group;
        RectTransform _card;
        DiscoveryCard _content;
        Text _footer;
        Action _onClosed;
        float _openedAt;

        public void Build(RectTransform canvas)
        {
            Instance = this;
            var root = UIFactory.Stretch(UIFactory.Rect("InscriptionView", canvas));
            _group = root.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0; _group.blocksRaycasts = false;
            var dim = UIFactory.Image(root, "Dim", UIFactory.Theme != null ? UIFactory.Theme.vignette : null, new Color(0.05f, 0.03f, 0.02f, 0.62f));
            UIFactory.Stretch(dim.rectTransform);

            _card = UIFactory.Place(UIFactory.Rect("Card", root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1260, 760));
            var bg = UIFactory.Image(_card, "Parchment", UIFactory.Theme != null ? UIFactory.Theme.parchment : null, Color.white);
            UIFactory.Stretch(bg.rectTransform, -40);
            var body = UIFactory.Place(UIFactory.Rect("Body", _card), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1260, 600));
            UIFactory.VStack(body, 140, 96, 74, 16);
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _content = DiscoveryCard.Build(body, 920);
            _footer = UIFactory.Label(body, "Footer", "", 24, UIFactory.InkSoft, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Layout(_footer, -1, 48);
            root.gameObject.SetActive(false);
        }

        public void Show(DiscoveryData data, bool isNew, Action onClosed)
        {
            _content.Fill(data);
            _footer.text = isNew
                ? "<b>Ajouté au carnet de découvertes</b>   ·   [J] Carnet   ·   [E] Refermer"
                : "Déjà consigné dans votre carnet   ·   [E] Refermer";
            _onClosed = onClosed;
            IsOpen = true; _openedAt = Time.unscaledTime;
            _group.gameObject.SetActive(true);
            // size the parchment to its content
            var body = (RectTransform)_card.Find("Body");
            LayoutRebuilder.ForceRebuildLayoutImmediate(body);
            _card.sizeDelta = new Vector2(_card.sizeDelta.x, Mathf.Max(520, body.rect.height));
            UIAudio.Play(UIAudio.Cue.PageOpen);
            StopAllCoroutines();
            StartCoroutine(Fade(1f));
        }

        void Update()
        {
            if (!IsOpen || Time.unscaledTime - _openedAt < 0.6f) return;
            var input = InputReader.Instance;
            if (input != null && (input.InteractPressed || input.CancelPressed)) Close();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            UIAudio.Play(UIAudio.Cue.PageClose);
            StopAllCoroutines();
            StartCoroutine(Fade(0f));
            var cb = _onClosed; _onClosed = null;
            cb?.Invoke();
        }

        IEnumerator Fade(float target)
        {
            float start = _group.alpha, t = 0;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.45f;
                float e = Mathf.SmoothStep(0, 1, t);
                _group.alpha = Mathf.Lerp(start, target, e);
                _card.localScale = Vector3.one * Mathf.Lerp(0.965f, 1f, _group.alpha);
                yield return null;
            }
            _group.blocksRaycasts = target > 0.5f;
            if (target <= 0f) _group.gameObject.SetActive(false);
        }
    }
}
