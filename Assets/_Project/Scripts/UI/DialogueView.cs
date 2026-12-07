using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Boîte de dialogue en bas de l'écran, qui sert aussi de sous-titres (le jeu n'a pas encore de voix :
    /// tout ce qui est dit est écrit). Deux usages :
    /// • <see cref="Play"/> : conversation bloquante, réplique par réplique ([E] / clic pour continuer) ;
    /// • <see cref="Say"/> : courte phrase non bloquante (le Bey qui félicite, le chat qui montre un indice).
    /// Le texte apparaît progressivement ; une pression l'affiche en entier.
    /// </summary>
    public class DialogueView : MonoBehaviour
    {
        public static DialogueView Instance { get; private set; }
        public bool IsOpen => _conversation != null;
        /// <summary>Dernière réplique courte affichée par Say (tests).</summary>
        public static string LastSaid { get; private set; }
        /// <summary>Vitesse d'apparition du texte (caractères par seconde).</summary>
        public float charsPerSecond = 52f;

        CanvasGroup _group;
        RectTransform _box;
        Text _speaker, _text, _textAr, _continue;
        List<DialogueLine> _conversation;
        Action _onDone;
        int _index;
        float _openedAt, _typed;
        bool _locked;
        readonly Queue<(string speaker, string text, float seconds)> _barks = new();
        Coroutine _barkRoutine;

        public void Build(RectTransform canvas)
        {
            Instance = this;
            _box = UIFactory.Place(UIFactory.Rect("DialogueView", canvas), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 46), new Vector2(1320, 210));
            _group = _box.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0; _group.blocksRaycasts = false;
            var bg = UIFactory.Image(_box, "Bg", UIFactory.Theme != null ? UIFactory.Theme.parchmentSmall : null, new Color(1, 1, 1, 0.97f));
            bg.type = Image.Type.Sliced;
            UIFactory.Stretch(bg.rectTransform);
            bg.raycastTarget = true; // un clic sur la boîte fait avancer le dialogue
            var btn = bg.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
            var nav = btn.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; btn.navigation = nav;
            btn.onClick.AddListener(Advance);

            _speaker = UIFactory.Label(_box, "Speaker", "", 25, UIFactory.Accent, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Place(_speaker.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -26), new Vector2(900, 34));
            _text = UIFactory.Label(_box, "Text", "", 31, UIFactory.Ink, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Place(_text.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -64), new Vector2(1190, 100));
            _textAr = UIFactory.Label(_box, "TextAr", "", 30, UIFactory.InkSoft, TextAnchor.LowerRight);
            _textAr.font = UIFactory.Arabic;
            UIFactory.Place(_textAr.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-200, 12), new Vector2(900, 44));
            _continue = UIFactory.Label(_box, "Continue", "[E]  ▸", 22, UIFactory.InkSoft, TextAnchor.LowerRight, false, FontStyle.Bold);
            UIFactory.Place(_continue.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 14), new Vector2(160, 30));
            _box.gameObject.SetActive(false);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Conversation bloquante. <paramref name="lockGameplay"/> = false quand l'appelant tient déjà le verrou.</summary>
        public void Play(IList<DialogueLine> lines, Action onDone, bool lockGameplay = true)
        {
            if (lines == null || lines.Count == 0) { onDone?.Invoke(); return; }
            if (_barkRoutine != null) { StopCoroutine(_barkRoutine); _barkRoutine = null; }
            _conversation = new List<DialogueLine>(lines);
            _onDone = onDone; _index = 0;
            _locked = lockGameplay;
            if (_locked) GameState.Lock();
            _box.gameObject.SetActive(true);
            _group.blocksRaycasts = true;
            Show(_conversation[0]);
        }

        /// <summary>Phrase non bloquante. Par défaut elle remplace la phrase en cours (la plus récente est la plus utile :
        /// un indice ne doit jamais arriver en retard) ; <paramref name="interrupt"/> = false la met en file.</summary>
        public void Say(string speaker, string text, float seconds = 4.5f, bool interrupt = true)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            LastSaid = text;
            // option « sous-titres » : masque les paroles d'ambiance des personnages ; la narration (indices) reste toujours affichée
            var settings = SaveSystem.Data.settings;
            if (settings != null && !settings.subtitles && !string.IsNullOrEmpty(speaker)) return;
            if (interrupt)
            {
                _barks.Clear();
                if (_barkRoutine != null) { StopCoroutine(_barkRoutine); _barkRoutine = null; }
            }
            _barks.Enqueue((speaker, text, seconds));
        }

        void Show(DialogueLine l)
        {
            _box.SetAsLastSibling(); // au-dessus de l'interface des défis
            _openedAt = Time.unscaledTime; _typed = 0;
            _speaker.text = string.IsNullOrEmpty(l.speaker) ? "" : l.speaker.ToUpperInvariant();
            _text.fontStyle = string.IsNullOrEmpty(l.speaker) ? FontStyle.BoldAndItalic : FontStyle.Bold; // narration en italique
            _text.text = "";
            _textAr.text = ArabicText.Fix(l.textAr ?? "");
            _continue.enabled = _conversation != null;
        }

        string Current => _conversation != null && _index < _conversation.Count ? _conversation[_index].text ?? "" : "";

        void Advance()
        {
            if (_conversation == null || Time.unscaledTime - _openedAt < 0.25f) return;
            if (_typed < Current.Length) { _typed = Current.Length; return; }
            UIAudio.Play(UIAudio.Cue.Select);
            _index++;
            if (_index < _conversation.Count) { Show(_conversation[_index]); return; }
            var done = _onDone;
            _conversation = null; _onDone = null;
            _group.blocksRaycasts = false;
            if (_locked) { GameState.Unlock(); _locked = false; }
            done?.Invoke();
        }

        void Update()
        {
            if (_conversation != null)
            {
                _group.alpha = Mathf.MoveTowards(_group.alpha, 1f, Time.unscaledDeltaTime / 0.18f);
                _typed = Mathf.Min(Current.Length, _typed + charsPerSecond * Time.unscaledDeltaTime);
                _text.text = Current.Substring(0, Mathf.FloorToInt(_typed));
                var input = InputReader.Instance;
                if (input != null && input.InteractPressed) Advance();
                return;
            }
            // les phrases d'ambiance s'effacent derrière les écrans pleins (cartes, carnet, menu)
            if (FullscreenOpen) { _group.alpha = Mathf.MoveTowards(_group.alpha, 0f, Time.unscaledDeltaTime / 0.15f); return; }
            if (_barkRoutine == null && _barks.Count > 0) _barkRoutine = StartCoroutine(Bark(_barks.Dequeue()));
            else if (_barkRoutine == null)
            {
                _group.alpha = Mathf.MoveTowards(_group.alpha, 0f, Time.unscaledDeltaTime / 0.3f);
                if (_group.alpha <= 0f && _box.gameObject.activeSelf) _box.gameObject.SetActive(false);
            }
        }

        static bool FullscreenOpen =>
            (WorldMapView.Instance != null && WorldMapView.Instance.IsOpen) || (MinimapView.Instance != null && MinimapView.Instance.IsOpen) ||
            (PauseMenu.Instance != null && PauseMenu.Instance.IsOpen) || KeyRewardSequence.Playing;

        IEnumerator Bark((string speaker, string text, float seconds) b)
        {
            _box.gameObject.SetActive(true);
            Show(new DialogueLine(b.speaker, b.text));
            _continue.enabled = false;
            for (float t = 0; t < b.seconds + b.text.Length / charsPerSecond; t += Time.unscaledDeltaTime)
            {
                if (_conversation != null) { _barkRoutine = null; yield break; }
                if (FullscreenOpen) { _barkRoutine = null; yield break; } // pas de phrase par-dessus une carte
                _group.alpha = Mathf.MoveTowards(_group.alpha, 1f, Time.unscaledDeltaTime / 0.25f);
                _typed = Mathf.Min(b.text.Length, _typed + charsPerSecond * Time.unscaledDeltaTime);
                _text.text = b.text.Substring(0, Mathf.FloorToInt(_typed));
                yield return null;
            }
            _barkRoutine = null;
        }
    }
}
