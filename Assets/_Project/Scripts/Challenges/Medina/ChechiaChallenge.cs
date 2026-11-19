using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Défi 1, Souk des Chaouachine : « L'apprenti chaouachi ».
    /// Étape 1 (ordre) : remettre dans l'ordre les cinq étapes de fabrication de la chéchia, sur des cartes illustrées.
    ///   Les cartes bien placées se verrouillent en or à chaque vérification (on progresse toujours).
    /// Étape 2 (observation) : parmi cinq chéchias posées sur l'étal, retrouver celle qui a le rouge de la maison,
    ///   celui des chéchias de la vitrine. Une chéchia écartée par erreur est simplement mise de côté.
    /// Clavier / manette : [←][→] choisir, [E] prendre / poser / valider. Souris : clic.
    /// </summary>
    public class ChechiaChallenge : ChallengeRunner
    {
        [Serializable]
        public class Step
        {
            public string name;
            [Tooltip("Lieu traditionnel de l'étape.")] public string place;
            public Sprite icon;
        }

        [Header("Étape 1 : les étapes, dans le bon ordre")]
        public List<Step> steps = new();
        [Header("Étape 2 : le rouge de la maison")]
        public List<Transform> candidates = new();
        public int correctCandidate = 2;
        [Tooltip("Marqueur doré placé au-dessus de la chéchia choisie.")]
        public Transform selector;
        [TextArea(1, 3)] public string stage1Done = "Mzyan ! Tu as l'œil d'un vrai chaouachi. Maintenant, la couleur…";
        [TextArea(1, 3)] public string stage2Intro = "Regarde les chéchias de la vitrine, derrière moi. Laquelle de ces cinq a exactement notre rouge ?";
        public string hostName = "Am Hédi";

        // ---- état
        int[] _order;                 // _order[slot] = index de l'étape posée dans ce slot
        bool[] _locked;
        int _cursor, _held = -1;      // curseur 0..5 (5 = bouton Valider) ; carte prise
        readonly List<bool> _setAside = new();
        int _pick;
        float _lastNav;
        bool _busy;

        // ---- interface
        RectTransform _panel, _instruction;
        readonly List<RectTransform> _cards = new();
        readonly List<Image> _frames = new();
        Image _validate;
        Text _instructionText;
        Vector3[] _candidateRest;

        const float CardW = 250, CardH = 300, Gap = 26;

        protected override void OnBegin()
        {
            _busy = false;
            int n = steps.Count;
            _order = new int[n]; _locked = new bool[n];
            for (int i = 0; i < n; i++) _order[i] = i;
            // mélange garanti sans carte déjà à sa place
            var rng = new System.Random();
            do { for (int i = n - 1; i > 0; i--) { int j = rng.Next(i + 1); (_order[i], _order[j]) = (_order[j], _order[i]); } }
            while (AnyInPlace());
            _cursor = 0; _held = -1;
            BuildStage1();
            if (selector != null) selector.gameObject.SetActive(false);
            _candidateRest = new Vector3[candidates.Count];
            for (int i = 0; i < candidates.Count; i++) _candidateRest[i] = candidates[i].localPosition;
        }

        bool AnyInPlace() { for (int i = 0; i < _order.Length; i++) if (_order[i] == i) return true; return false; }

        protected override void OnEnd()
        {
            if (_panel != null) Destroy(_panel.gameObject);
            if (_instruction != null) Destroy(_instruction.gameObject);
            _cards.Clear(); _frames.Clear();
            if (selector != null) selector.gameObject.SetActive(false);
            if (_candidateRest != null)
                for (int i = 0; i < candidates.Count; i++) candidates[i].localPosition = _candidateRest[i];
            StopAllCoroutines();
        }

        // =============================================================== étape 1 : interface des cartes
        void BuildStage1()
        {
            var canvas = GameUI.CanvasRoot;
            _panel = UIFactory.Place(UIFactory.Rect("ChechiaSteps", canvas), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(1760, 470));
            var bg = UIFactory.Image(_panel, "Bg", UIFactory.Theme != null ? UIFactory.Theme.parchment : null, Color.white);
            UIFactory.Stretch(bg.rectTransform, -16);
            var title = UIFactory.Label(_panel, "Title", "Remettez dans l'ordre les étapes de fabrication de la chéchia", 30, UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(1600, 40));
            var keys = UIFactory.Label(_panel, "Keys", "[←] [→] Choisir   ·   [E] Prendre / échanger   ·   Clic : prendre puis cliquer la place voulue", 20, UIFactory.InkSoft, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(keys.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(1600, 28));

            int n = steps.Count;
            float total = n * CardW + (n - 1) * Gap + Gap + 200;
            float x0 = -total / 2 + CardW / 2;
            for (int slot = 0; slot < n; slot++)
            {
                var num = UIFactory.Label(_panel, "Num" + slot, (slot + 1).ToString(), 26, UIFactory.Accent, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UIFactory.Place(num.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x0 + slot * (CardW + Gap), 172), new Vector2(60, 30));
            }
            for (int i = 0; i < n; i++) _cards.Add(BuildCard(_panel, steps[i], i));
            // bouton Valider
            var v = UIFactory.Place(UIFactory.Rect("Validate", _panel), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x0 + n * (CardW + Gap) + 60, -10), new Vector2(200, 120));
            _validate = v.gameObject.AddComponent<Image>();
            _validate.color = new Color(0.5f, 0.17f, 0.1f, 0.92f);
            var vb = v.gameObject.AddComponent<Button>(); vb.transition = Selectable.Transition.None;
            var nav = vb.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; vb.navigation = nav;
            vb.onClick.AddListener(() => { _cursor = steps.Count; Validate(); });
            var vl = UIFactory.Label(v, "Label", "Vérifier\n[E]", 30, new Color(1f, 0.94f, 0.82f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Stretch(vl.rectTransform);
            LayoutCards(true);
        }

        RectTransform BuildCard(RectTransform parent, Step s, int stepIndex)
        {
            var card = UIFactory.Rect("Card_" + s.name, parent);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(CardW, CardH);
            var frame = UIFactory.Image(card, "Frame", null, new Color(0.35f, 0.22f, 0.12f, 0.55f));
            UIFactory.Stretch(frame.rectTransform, -5);
            frame.raycastTarget = true;
            _frames.Add(frame);
            var bg = UIFactory.Image(card, "Paper", UIFactory.Theme != null ? UIFactory.Theme.parchmentSmall : null, new Color(0.98f, 0.95f, 0.88f, 0.98f));
            UIFactory.Stretch(bg.rectTransform);
            var icon = UIFactory.Image(card, "Icon", s.icon, s.icon != null ? Color.white : new Color(0.4f, 0.3f, 0.2f, 0.3f));
            icon.preserveAspect = true;
            UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(190, 170));
            var name = UIFactory.Label(card, "Name", s.name, 30, UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(name.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 58), new Vector2(CardW - 16, 40));
            var place = UIFactory.Label(card, "Place", s.place, 20, UIFactory.InkSoft, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UIFactory.Place(place.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(CardW - 16, 30));
            var btn = frame.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
            var nav = btn.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; btn.navigation = nav;
            btn.onClick.AddListener(() => { if (Stage == 0) { _cursor = SlotOf(stepIndex); Press(); } });
            return card;
        }

        int SlotOf(int stepIndex) { for (int i = 0; i < _order.Length; i++) if (_order[i] == stepIndex) return i; return 0; }

        float SlotX(int slot)
        {
            int n = steps.Count;
            float total = n * CardW + (n - 1) * Gap + Gap + 200;
            return -total / 2 + CardW / 2 + slot * (CardW + Gap);
        }

        void LayoutCards(bool instant)
        {
            for (int slot = 0; slot < _order.Length; slot++)
            {
                int step = _order[slot];
                var c = _cards[step];
                bool focus = _cursor == slot, held = _held == slot;
                var target = new Vector2(SlotX(slot), -10 + (held ? 26 : focus ? 10 : 0));
                c.anchoredPosition = instant ? target : Vector2.Lerp(c.anchoredPosition, target, 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
                c.localScale = Vector3.one * (held ? 1.05f : 1f);
                _frames[step].color = _locked[slot] ? new Color(0.86f, 0.64f, 0.26f, 1f)
                                   : held ? new Color(0.62f, 0.2f, 0.1f, 1f)
                                   : focus ? new Color(0.5f, 0.32f, 0.15f, 0.9f)
                                   : new Color(0.35f, 0.22f, 0.12f, 0.45f);
            }
            if (_validate != null) _validate.color = _cursor == steps.Count ? new Color(0.66f, 0.22f, 0.12f, 1f) : new Color(0.5f, 0.17f, 0.1f, 0.85f);
        }

        void Press()
        {
            if (_busy) return;
            if (_cursor >= steps.Count) { Validate(); return; }
            if (_locked[_cursor]) { UIAudio.Play(UIAudio.Cue.SoftError, 1.3f); return; }
            if (_held < 0) { _held = _cursor; UIAudio.Play(UIAudio.Cue.Select); return; }
            if (_held != _cursor) { (_order[_held], _order[_cursor]) = (_order[_cursor], _order[_held]); UIAudio.Play(UIAudio.Cue.PageOpen); }
            _held = -1;
        }

        void Validate()
        {
            if (_busy) return;
            _held = -1;
            bool all = true; int newly = 0;
            for (int i = 0; i < _order.Length; i++)
            {
                if (_order[i] == i) { if (!_locked[i]) newly++; _locked[i] = true; }
                else all = false;
            }
            if (all) { StartCoroutine(Stage1Complete()); return; }
            if (newly > 0) UIAudio.Play(UIAudio.Cue.Tick);
            for (int i = 0; i < _order.Length; i++) if (!_locked[i]) StartCoroutine(Shake(_cards[_order[i]]));
            ReportFailure();
        }

        IEnumerator Shake(RectTransform r)
        {
            for (float t = 0; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                r.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 50f) * 4f * (1 - t / 0.4f));
                yield return null;
            }
            r.localRotation = Quaternion.identity;
        }

        IEnumerator Stage1Complete()
        {
            _busy = true;
            for (int i = 0; i < _cards.Count; i++) { UIAudio.Play(UIAudio.Cue.Star, 1f + i * 0.1f); yield return Wait(0.12f); }
            if (DialogueView.Instance != null) DialogueView.Instance.Say(hostName, stage1Done, 3.5f);
            yield return Wait(1.6f);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.4f)
            {
                _panel.anchoredPosition = new Vector2(0, Mathf.Lerp(24, -520, Mathf.SmoothStep(0, 1, t)));
                yield return null;
            }
            Destroy(_panel.gameObject); _panel = null; _cards.Clear(); _frames.Clear();
            NextStage();
            BeginStage2();
            _busy = false;
        }

        // =============================================================== étape 2 : le rouge de la maison
        void BeginStage2()
        {
            _setAside.Clear();
            for (int i = 0; i < candidates.Count; i++) _setAside.Add(false);
            _pick = 0;
            var canvas = GameUI.CanvasRoot;
            _instruction = UIFactory.Place(UIFactory.Rect("ChechiaRed", canvas), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -136), new Vector2(1100, 92));
            var bg = UIFactory.Image(_instruction, "Bg", UIFactory.Theme != null ? UIFactory.Theme.parchmentSmall : null, new Color(1, 1, 1, 0.95f));
            UIFactory.Stretch(bg.rectTransform);
            _instructionText = UIFactory.Label(_instruction, "Text", "Quelle chéchia a le rouge de la maison ?\n<size=20>[←] [→] Choisir   ·   [E] Désigner   ·   ou cliquez sur une chéchia</size>", 28, UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Stretch(_instructionText.rectTransform);
            if (selector != null) selector.gameObject.SetActive(true);
            if (DialogueView.Instance != null) DialogueView.Instance.Say(hostName, stage2Intro, 5f);
        }

        void PickCandidate(int i)
        {
            if (_busy || i < 0 || i >= candidates.Count || _setAside[i]) return;
            _pick = i;
            if (i == correctCandidate) { StartCoroutine(Stage2Complete()); return; }
            SetAside(i);
            ReportFailure();
            MoveCursor(1);
        }

        void SetAside(int i)
        {
            if (_setAside[i]) return;
            _setAside[i] = true;
            StartCoroutine(Slide(candidates[i], _candidateRest[i] + new Vector3(0, 0, 0.16f)));
        }

        IEnumerator Slide(Transform t, Vector3 to)
        {
            Vector3 from = t.localPosition;
            for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.35f) { t.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, k)); yield return null; }
            t.localPosition = to;
        }

        IEnumerator Stage2Complete()
        {
            _busy = true;
            var c = candidates[correctCandidate];
            UIAudio.Play(UIAudio.Cue.Star, 1.2f);
            // la bonne chéchia se soulève légèrement, comme présentée par l'artisan
            Vector3 from = c.localPosition;
            for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.6f)
            {
                c.localPosition = from + Vector3.up * Mathf.Sin(k * Mathf.PI * 0.5f) * 0.08f;
                c.localRotation = Quaternion.Euler(0, k * 90f, 0);
                yield return null;
            }
            yield return Wait(0.5f);
            Succeed();
        }

        void MoveCursor(int dir)
        {
            for (int k = 0; k < candidates.Count; k++)
            {
                _pick = (_pick + dir + candidates.Count) % candidates.Count;
                if (!_setAside[_pick]) return;
            }
        }

        protected override void OnHint(int level, ChallengeHint hint)
        {
            if (Stage == 0)
            {
                // niveau 2 : les deux premières étapes se placent ; niveau 3 : tout se range, il ne reste qu'à vérifier
                int upto = level >= 3 ? steps.Count : level == 2 ? 2 : 0;
                for (int s = 0; s < upto; s++)
                {
                    int slot = SlotOf(s);
                    if (slot != s) (_order[slot], _order[s]) = (_order[s], _order[slot]);
                    _locked[s] = true;
                }
                if (upto > 0) UIAudio.Play(UIAudio.Cue.Tick);
                _held = -1;
            }
            else
            {
                // niveau 2 : deux mauvaises chéchias sont écartées ; niveau 3 : il ne reste que la bonne
                int toRemove = level >= 3 ? candidates.Count : 2;
                for (int i = 0; i < candidates.Count && toRemove > 0; i++)
                    if (i != correctCandidate && !_setAside[i] && level >= 2) { SetAside(i); toRemove--; }
                if (level >= 2) { _pick = correctCandidate; if (_setAside[_pick]) MoveCursor(1); }
            }
        }

        // =============================================================== boucle
        protected override void Update()
        {
            base.Update();
            if (!IsRunning) return;
            var input = InputReader.Instance;
            if (input == null) return;
            bool dialogue = DialogueView.Instance != null && DialogueView.Instance.IsOpen;
            float x = dialogue ? 0f : input.Move.x;
            bool nav = Mathf.Abs(x) > 0.5f && Time.unscaledTime - _lastNav > 0.2f;
            if (Mathf.Abs(x) < 0.2f) _lastNav = 0f;

            if (Stage == 0 && _panel != null)
            {
                if (nav) { _lastNav = Time.unscaledTime; _cursor = Mathf.Clamp(_cursor + (x > 0 ? 1 : -1), 0, steps.Count); UIAudio.Play(UIAudio.Cue.Select); }
                if (!dialogue && input.InteractPressed) Press();
                LayoutCards(false);
            }
            else if (Stage == 1)
            {
                if (nav) { _lastNav = Time.unscaledTime; MoveCursor(x > 0 ? 1 : -1); UIAudio.Play(UIAudio.Cue.Select); }
                if (!dialogue && input.InteractPressed) PickCandidate(_pick);
                if (!dialogue && input.ClickPressed) ClickCandidate(input.PointerPosition);
                if (selector != null && _pick < candidates.Count)
                {
                    var c = candidates[_pick];
                    selector.position = Vector3.Lerp(selector.position, c.position + Vector3.up * (0.24f + Mathf.Sin(Time.unscaledTime * 3f) * 0.015f), 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                    selector.Rotate(0, 90f * Time.unscaledDeltaTime, 0, Space.World);
                }
            }
        }

        void ClickCandidate(Vector2 screen)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var ray = cam.ScreenPointToRay(screen);
            float best = 0.12f; int hit = -1;
            for (int i = 0; i < candidates.Count; i++)
            {
                // distance du rayon au centre de la chéchia : pas besoin de collider
                Vector3 p = candidates[i].position + Vector3.up * 0.06f;
                float d = Vector3.Cross(ray.direction, p - ray.origin).magnitude;
                if (d < best) { best = d; hit = i; }
            }
            if (hit >= 0) PickCandidate(hit);
        }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    }
}
