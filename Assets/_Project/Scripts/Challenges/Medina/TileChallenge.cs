using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Défi 3, échoppe des céramiques de la Zitouna : « Le carreau manquant ».
    /// Un panneau de 4 × 4 carreaux peints : quatre rosaces, chacune formée de quatre carreaux identiques tournés d'un quart
    /// de tour. Les carreaux sont désorientés et trois manquent ; sur le plateau, trois bons carreaux et un intrus aux couleurs
    /// presque identiques. Règle de symétrie : chaque carreau tourne son cœur vers le centre de sa rosace.
    /// Calme : pas de chronomètre affiché, pas d'échec brutal ; le panneau se vérifie de lui-même quand il est juste.
    /// Clavier / manette : flèches pour se déplacer, [E] tourner un carreau, prendre / poser un carreau du plateau. Souris : clic.
    /// </summary>
    public class TileChallenge : ChallengeRunner
    {
        public Sprite tileSprite, intruderSprite;
        public string hostName = "Am Ali";
        [Tooltip("Cases vides au départ (indices 0..15, ligne par ligne depuis le haut).")]
        public int[] missing = { 1, 10, 12 };

        const int N = 4;
        const float Cell = 118f;
        // état de chaque case : -1 vide ; sinon id de carreau (0 = bon, 1 = intrus) ; rotation 0..3 (quarts de tour)
        readonly int[] _tile = new int[N * N], _rot = new int[N * N];
        readonly bool[] _fixedTile = new bool[N * N]; // carreau d'origine (ne quitte pas sa case)
        readonly List<int> _tray = new();             // contenu du plateau (ids)
        int _cursor, _held = -1;                      // curseur : 0..15 grille, 16.. plateau ; carreau tenu (index plateau)
        float _lastNav;
        bool _busy, _showErrors;

        RectTransform _root, _grid, _trayRect;
        readonly Image[] _cells = new Image[N * N], _frames = new Image[N * N];
        readonly List<(Image img, Image frame)> _traySlots = new();

        /// <summary>Rotation juste d'une case : le coin « cœur » du carreau (en bas à gauche à 0°) vise le centre de la rosace.</summary>
        static int TargetRot(int i)
        {
            int lr = (i / N) % 2, lc = (i % N) % 2;
            return lr == 0 ? (lc == 0 ? 1 : 0) : (lc == 0 ? 2 : 3);
        }

        protected override void OnBegin()
        {
            _busy = false; _held = -1; _cursor = 0; _showErrors = false;
            var rng = new System.Random();
            for (int i = 0; i < N * N; i++)
            {
                _tile[i] = 0; _fixedTile[i] = true;
                int r; do r = rng.Next(4); while (r == TargetRot(i));
                _rot[i] = r;
            }
            foreach (var m in missing) { _tile[m] = -1; _fixedTile[m] = false; }
            _tray.Clear();
            for (int k = 0; k < missing.Length; k++) _tray.Add(0);
            _tray.Insert(rng.Next(_tray.Count + 1), 1); // l'intrus, glissé au hasard
            BuildUI();
            Refresh();
        }

        protected override void OnEnd()
        {
            if (_root != null) Destroy(_root.gameObject);
            _traySlots.Clear();
            StopAllCoroutines();
        }

        // ------------------------------------------------------------------ interface
        void BuildUI()
        {
            _root = UIFactory.Place(UIFactory.Rect("TilePanel", GameUI.CanvasRoot), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 75), new Vector2(1000, 620));
            var bg = UIFactory.Image(_root, "Bg", UIFactory.Theme != null ? UIFactory.Theme.parchment : null, Color.white);
            UIFactory.Stretch(bg.rectTransform, -20);
            var title = UIFactory.Label(_root, "Title", "Rendez au panneau sa symétrie", 30, UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(1000, 40));

            // le panneau : cadre de bois, joints clairs
            _grid = UIFactory.Place(UIFactory.Rect("Grid", _root), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(90, -10), new Vector2(N * Cell + 24, N * Cell + 24));
            var frame = UIFactory.Image(_grid, "WoodFrame", null, new Color(0.36f, 0.22f, 0.12f, 0.98f));
            UIFactory.Stretch(frame.rectTransform);
            var joints = UIFactory.Image(_grid, "Joints", null, new Color(0.88f, 0.84f, 0.74f, 0.98f));
            UIFactory.Stretch(joints.rectTransform, 10);
            for (int i = 0; i < N * N; i++)
            {
                int index = i;
                var cell = UIFactory.Rect("Cell_" + i, _grid);
                cell.anchorMin = cell.anchorMax = new Vector2(0, 1); cell.pivot = new Vector2(0.5f, 0.5f);
                cell.sizeDelta = new Vector2(Cell - 4, Cell - 4);
                cell.anchoredPosition = new Vector2(12 + Cell * (i % N) + Cell / 2, -12 - Cell * (i / N) - Cell / 2);
                var fr = cell.gameObject.AddComponent<Image>(); fr.color = new Color(0, 0, 0, 0);
                var b = cell.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
                var nav = b.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; b.navigation = nav;
                b.onClick.AddListener(() => { _cursor = index; Press(); });
                var img = UIFactory.Image(cell, "Tile", tileSprite, Color.white);
                UIFactory.Stretch(img.rectTransform, 5);
                _cells[i] = img; _frames[i] = fr;
            }

            // le plateau
            var tl = UIFactory.Label(_root, "TrayTitle", "Carreaux de l'atelier", 24, UIFactory.Accent, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(tl.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-70, -96), new Vector2(300, 32));
            _trayRect = UIFactory.Place(UIFactory.Rect("Tray", _root), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-70, -45), new Vector2(280, 4 * 110));
            for (int k = 0; k < 4; k++)
            {
                int index = k;
                var slot = UIFactory.Rect("Slot_" + k, _trayRect);
                slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 1); slot.sizeDelta = new Vector2(104, 104);
                slot.anchoredPosition = new Vector2((k % 2 == 0 ? -60 : 60), -56 - (k / 2) * 118);
                var fr = slot.gameObject.AddComponent<Image>(); fr.color = new Color(0.35f, 0.22f, 0.12f, 0.3f);
                var b = slot.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
                var nav = b.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; b.navigation = nav;
                b.onClick.AddListener(() => { _cursor = N * N + index; Press(); });
                var img = UIFactory.Image(slot, "Tile", tileSprite, Color.white);
                UIFactory.Stretch(img.rectTransform, 6);
                _traySlots.Add((img, fr));
            }
            var keys = UIFactory.Label(_root, "Keys", "Flèches : se déplacer   ·   [E] tourner un carreau, prendre ou poser un carreau de l'atelier   ·   ou cliquez", 19, UIFactory.InkSoft, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(keys.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(1040, 26));
        }

        Sprite SpriteOf(int id) => id == 1 && intruderSprite != null ? intruderSprite : tileSprite;

        void Refresh()
        {
            for (int i = 0; i < N * N; i++)
            {
                var img = _cells[i];
                bool empty = _tile[i] < 0;
                img.enabled = !empty;
                if (!empty)
                {
                    img.sprite = SpriteOf(_tile[i]);
                    img.rectTransform.localRotation = Quaternion.Euler(0, 0, _rot[i] * 90f);
                }
                bool wrong = _showErrors && !Correct(i);
                _frames[i].color = i == _cursor ? new Color(0.62f, 0.2f, 0.1f, 0.85f)
                                 : wrong ? new Color(0.62f, 0.2f, 0.1f, 0.28f)
                                 : empty ? new Color(0.35f, 0.22f, 0.12f, 0.25f) : new Color(0, 0, 0, 0);
            }
            for (int k = 0; k < _traySlots.Count; k++)
            {
                bool has = k < _tray.Count && _tray[k] >= 0;
                _traySlots[k].img.enabled = has;
                if (has) _traySlots[k].img.sprite = SpriteOf(_tray[k]);
                _traySlots[k].img.rectTransform.localScale = Vector3.one * (_held == k ? 1.08f : 1f);
                _traySlots[k].frame.color = _held == k ? new Color(0.86f, 0.64f, 0.26f, 1f)
                                        : _cursor == N * N + k ? new Color(0.62f, 0.2f, 0.1f, 0.85f) : new Color(0.35f, 0.22f, 0.12f, 0.3f);
            }
        }

        bool Correct(int i) => _tile[i] == 0 && _rot[i] == TargetRot(i);

        bool Solved()
        {
            for (int i = 0; i < N * N; i++) if (!Correct(i)) return false;
            return true;
        }

        // ------------------------------------------------------------------ actions
        void Press()
        {
            if (_busy) return;
            if (_cursor >= N * N)
            {
                int k = _cursor - N * N;
                if (k >= _tray.Count || _tray[k] < 0) { if (_held >= 0) _held = -1; Refresh(); return; }
                _held = _held == k ? -1 : k;
                UIAudio.Play(UIAudio.Cue.Select);
                Refresh();
                return;
            }
            int i = _cursor;
            if (_held >= 0)
            {
                if (_fixedTile[i]) { UIAudio.Play(UIAudio.Cue.SoftError, 1.3f); return; }
                // poser (ou échanger avec le carreau déjà posé, qui retourne sur le plateau)
                int incoming = _tray[_held];
                _tray[_held] = _tile[i];   // -1 si la case était vide
                _tile[i] = incoming; _rot[i] = 0;
                _held = -1;
                UIAudio.Play(UIAudio.Cue.Tick, 0.8f);
            }
            else
            {
                if (_tile[i] < 0) { UIAudio.Play(UIAudio.Cue.Select, 0.8f); return; }
                _rot[i] = (_rot[i] + 3) % 4; // un quart de tour dans le sens des aiguilles d'une montre
                UIAudio.Play(UIAudio.Cue.Tick, 1f + (i % 4) * 0.05f);
                StartCoroutine(Spin(_cells[i].rectTransform));
            }
            _showErrors = false;
            Refresh();
            if (Solved()) StartCoroutine(Complete());
            else if (AllFilled() && !_warnedFull) { _warnedFull = true; CheckFull(); }
        }

        bool _warnedFull;
        bool AllFilled() { for (int i = 0; i < N * N; i++) if (_tile[i] < 0) return false; return true; }

        /// <summary>Panneau complet mais pas juste : on montre doucement les carreaux qui ne regardent pas leur rosace.</summary>
        void CheckFull()
        {
            _showErrors = true;
            Refresh();
            DialogueView.Instance?.Say(hostName, "Presque… Regarde les carreaux marqués : chacun doit tourner son cœur vers le centre de sa rosace.", 4.5f);
            ReportFailure();
            _warnedFull = false;
        }

        IEnumerator Spin(RectTransform r)
        {
            r.localScale = Vector3.one * 0.94f;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.15f) { r.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, t); yield return null; }
            r.localScale = Vector3.one;
        }

        IEnumerator Complete()
        {
            _busy = true;
            _cursor = -1; Refresh();
            // le vernis s'illumine, carreau après carreau, en spirale depuis le centre des rosaces
            int[] order = { 5, 6, 9, 10, 1, 2, 4, 7, 8, 11, 13, 14, 0, 3, 12, 15 };
            for (int k = 0; k < order.Length; k++)
            {
                StartCoroutine(Glint(_cells[order[k]]));
                if (k % 2 == 0) UIAudio.Play(UIAudio.Cue.Star, 0.9f + k * 0.03f);
                yield return Wait(0.07f);
            }
            DialogueView.Instance?.Say(hostName, "Yaatik saha ! On dirait qu'il n'a jamais quitté le mur.", 3.5f);
            yield return Wait(2f);
            Succeed();
        }

        IEnumerator Glint(Image img)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.5f)
            {
                float g = Mathf.Sin(t * Mathf.PI);
                img.color = Color.Lerp(Color.white, new Color(1.25f, 1.15f, 0.9f), g);
                yield return null;
            }
            img.color = Color.white;
        }

        // ------------------------------------------------------------------ indices
        protected override void OnHint(int level, ChallengeHint hint)
        {
            if (level < 2) return;
            // niveau 2 : deux rosaces se remettent en ordre ; niveau 3 : tout s'oriente et le bon carreau du plateau s'éclaire
            for (int i = 0; i < N * N; i++)
            {
                int block = (i / N) / 2 * 2 + (i % N) / 2;
                if (_tile[i] >= 0 && (level >= 3 || block == 0 || block == 3)) _rot[i] = TargetRot(i);
            }
            if (level >= 3)
            {
                for (int k = 0; k < _tray.Count; k++) if (_tray[k] == 1) _traySlots[k].img.color = new Color(1, 1, 1, 0.35f);
                for (int i = 0; i < N * N; i++) if (_tile[i] == 1) { /* l'intrus posé est repéré */ _frames[i].color = new Color(0.62f, 0.2f, 0.1f, 0.4f); }
            }
            Refresh();
            if (Solved()) StartCoroutine(Complete());
        }

        // ------------------------------------------------------------------ boucle
        protected override void Update()
        {
            base.Update();
            if (!IsRunning || _root == null || _busy) return;
            var input = InputReader.Instance;
            if (input == null) return;
            bool dialogue = DialogueView.Instance != null && DialogueView.Instance.IsOpen;
            Vector2 mv = dialogue ? Vector2.zero : input.Move;
            if (mv.sqrMagnitude < 0.04f) _lastNav = 0f;
            if (mv.sqrMagnitude > 0.25f && Time.unscaledTime - _lastNav > 0.2f)
            {
                _lastNav = Time.unscaledTime;
                MoveCursor(Mathf.Abs(mv.x) > Mathf.Abs(mv.y) ? (mv.x > 0 ? 1 : -1) : 0, Mathf.Abs(mv.y) >= Mathf.Abs(mv.x) ? (mv.y > 0 ? -1 : 1) : 0);
                UIAudio.Play(UIAudio.Cue.Select);
                Refresh();
            }
            if (!dialogue && input.InteractPressed) Press();
        }

        /// <summary>Grille 4 × 4 puis, à droite, le plateau en 2 × 2 (colonnes 4 et 5, lignes 0 et 1).</summary>
        void MoveCursor(int dx, int dy)
        {
            int col, row;
            if (_cursor < 0) _cursor = 0;
            if (_cursor < N * N) { col = _cursor % N; row = _cursor / N; }
            else { int k = _cursor - N * N; col = N + k % 2; row = k / 2; }
            col = Mathf.Clamp(col + dx, 0, N + 1);
            row = Mathf.Clamp(row + dy, 0, col >= N ? 1 : N - 1);
            _cursor = col < N ? row * N + col : N * N + row * 2 + (col - N);
        }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }

        /// <summary>Pour les tests : résout le panneau (bons carreaux posés et orientés).</summary>
        internal void TestSolve()
        {
            for (int i = 0; i < N * N; i++) { _tile[i] = 0; _rot[i] = TargetRot(i); }
            for (int k = 0; k < _tray.Count; k++) _tray[k] = _tray[k] == 1 ? 1 : -1;
            Refresh();
            StartCoroutine(Complete());
        }
        internal void TestRotate(int cell) { _cursor = cell; _held = -1; Press(); }
        internal void TestFillWithIntruder()
        {
            int k = _tray.IndexOf(1);
            foreach (var m in missing) if (_tile[m] < 0) { _held = k; _cursor = m; Press(); return; }
        }
    }
}
