using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>
    /// Sidi Bou Saïd, séquence 2 : « Les marques du cloutier » (passage sous la maison du Manar).
    /// Quatre portes des passages portent une planchette cloutée : une figure (feuille, croissant, vague, étoile) et, dessous,
    /// une à quatre rosaces de gros clous (les « marques »). La page du carnet du maâlem Brahim dit : « Le premier est celui qui
    /// ne possède qu'une seule marque. Le croissant vient avant la vague. L'étoile ferme la marche. » Solution unique :
    /// feuille, croissant, vague, étoile. On l'enfonce dans la planche du cloutier : quatre cases numérotées, quatre poinçons.
    /// Le maillet vérifie : faux, les poinçons ressortent (rien n'est perdu) ; juste, ils restent et le volet s'ouvre.
    /// Clavier : [Q][D] / [←][→] choisir la case, [Z][S] / [↑][↓] changer de poinçon, [E] frapper au maillet,
    /// [H] indice, [Échap] quitter. Souris : clic sur une case (change de poinçon) ou sur le maillet.
    /// </summary>
    public class NailBoardChallenge : ChallengeRunner
    {
        /// <summary>Les quatre lumières ; l'indice est aussi la case attendue (0 = case 1).</summary>
        public enum Sym { Feuille, Croissant, Vague, Etoile }
        public static readonly string[] SymFr = { "la feuille", "le croissant", "la vague", "l'étoile" };
        static readonly string[] SymCourt = { "feuille", "croissant", "vague", "étoile" };

        [Header("Planche")]
        [Tooltip("Poinçons, indexés par symbole.")]
        public Transform[] punches = new Transform[4];
        [Tooltip("Pose d'un poinçon engagé dans chaque case (axe -Z vers le joueur).")]
        public Transform[] slots = new Transform[4];
        [Tooltip("Place de chaque poinçon sur la tablette, indexée par symbole.")]
        public Transform[] rackSpots = new Transform[4];
        public Transform shutter, mallet, selector;
        public float shutterOpenAngle = -105f;

        [Header("Sons")]
        public AudioSource source;
        public AudioClip clipPick, clipStrike, clipSpring, clipOpen, clipLatch;

        [Header("Récompense")]
        public DiscoveryData orderDiscovery;
        public string orderFlag = "sidibou.ordre";
        public string objectiveFlag = "";
        [Tooltip("Clé remise à la réussite (une seule fois) : elle ouvre la porte du désert.")]
        public KeyItemData reward;

        [Header("Textes")]
        [TextArea(1, 3)] public string lineMissing = "Il manque des poinçons : chaque case doit en recevoir un.";
        [TextArea(1, 3)] public string lineWrong = "Le maillet rebondit, les poinçons ressortent d'un coup. Ce n'est pas l'ordre du maâlem.";
        [TextArea(1, 3)] public string lineSuccess = "Les quatre poinçons s'enfoncent jusqu'à la tête. Un loquet cède : le volet de la planche s'ouvre.";

        readonly int[] _slot = { -1, -1, -1, -1 };
        readonly float[] _depth = new float[4];
        int _cursor; bool _busy; float _inputBlock; int _navHeld; float _nextNav;
        float _shutterT;
        Quaternion _malletRest; Vector3 _malletRestPos;
        Text _caption, _controls; RectTransform _panel;

        public static string LastOutcome { get; private set; }
        public int SymbolInSlot(int s) => _slot[s];
        public bool Full { get { foreach (var v in _slot) if (v < 0) return false; return true; } }
        public bool Solved { get { for (int i = 0; i < 4; i++) if (_slot[i] != i) return false; return true; } }
        public int Cursor => _cursor;
        public bool Busy => _busy;

        void Start()
        {
            if (mallet) { _malletRest = mallet.localRotation; _malletRestPos = mallet.localPosition; }
            if (selector) selector.gameObject.SetActive(false);
            var cm = ChallengeManager.Instance;
            if (cm != null && data != null && cm.State(data) == ChallengeState.Completed)
            {
                ApplySolved();
                if (reward != null && !reward.Owned) SaveSystem.AddItem(reward.id);   // défi réussi avant l'ajout de la clé
            }
        }

        /// <summary>État final : les poinçons enfoncés dans l'ordre, le volet ouvert.</summary>
        public void ApplySolved()
        {
            for (int i = 0; i < 4; i++) { _slot[i] = i; _depth[i] = 1f; }
            _shutterT = 1f;
            if (shutter) shutter.localRotation = Quaternion.Euler(0, shutterOpenAngle, 0);
            SnapPunches();
        }

        protected override void OnBegin()
        {
            LastOutcome = null;
            _inputBlock = 0.35f; _busy = false;
            for (int i = 0; i < 4; i++) _depth[i] = 0f;
            BuildUi();
            if (selector) selector.gameObject.SetActive(true);
            RefreshUi();
        }

        protected override void OnEnd()
        {
            if (selector) selector.gameObject.SetActive(false);
            if (_panel != null) { Destroy(_panel.gameObject); _panel = null; }
            if (mallet) { mallet.localRotation = _malletRest; mallet.localPosition = _malletRestPos; }
        }

        // ---------------------------------------------------------------- entrées
        protected override void Update()
        {
            base.Update();
            if (!IsRunning || _busy) return;
            if (_inputBlock > 0) { _inputBlock -= Time.deltaTime; return; }
            var input = InputReader.Instance;
            if (input == null) return;
            if (DialogueView.Instance != null && DialogueView.Instance.IsOpen) return;
            var mv = input.Move;
            int nx = Mathf.Abs(mv.x) > 0.6f && Mathf.Abs(mv.x) >= Mathf.Abs(mv.y) ? (mv.x > 0 ? 1 : -1) : 0;
            int ny = nx == 0 && Mathf.Abs(mv.y) > 0.6f ? (mv.y > 0 ? 1 : -1) : 0;
            int nav = nx != 0 ? nx * 10 : ny;
            if (nav != _navHeld) { _navHeld = nav; _nextNav = Time.time + 0.45f; Nav(nx, ny); }
            else if (nav != 0 && Time.time > _nextNav) { _nextNav = Time.time + 0.3f; Nav(nx, ny); }
            // raccourcis : [1]..[4] posent directement le poinçon dans la case choisie, [Retour] la vide, [Espace]/[Entrée] frappent
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) Place(0);
                else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) Place(1);
                else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) Place(2);
                else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) Place(3);
                else if (kb.backspaceKey.wasPressedThisFrame || kb.deleteKey.wasPressedThisFrame) { if (_slot[_cursor] >= 0) { Set(_cursor, -1); Play(clipPick, 0.4f, 0.9f); } }
                else if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) { Strike(); return; }
            }
            if (input.InteractPressed) Strike();
            else if (input.ClickPressed) Click(input.PointerPosition);
        }

        void Nav(int nx, int ny)
        {
            if (nx != 0) { _cursor = Mathf.Clamp(_cursor + nx, 0, 3); Play(clipPick, 0.25f, 1.3f); RefreshUi(); }
            else if (ny != 0) Cycle(_cursor, ny);
        }

        /// <summary>Change le poinçon de la case s (vide, puis les quatre symboles). Un poinçon déjà posé ailleurs est échangé.</summary>
        public void Cycle(int s, int dir)
        {
            if (_busy) return;
            int cur = _slot[s];
            int next = cur + dir;
            if (next > 3) next = -1; if (next < -1) next = 3;
            if (next >= 0) for (int k = 0; k < 4; k++) if (k != s && _slot[k] == next) _slot[k] = cur;
            _slot[s] = next;
            Play(clipPick, 0.6f, Random.Range(0.95f, 1.08f));
            RefreshUi();
        }

        /// <summary>Pose directe (tests et souris) : le symbole sym dans la case s.</summary>
        public void Set(int s, int sym)
        {
            if (sym >= 0) for (int k = 0; k < 4; k++) if (k != s && _slot[k] == sym) _slot[k] = _slot[s];
            _slot[s] = sym;
            RefreshUi();
        }

        /// <summary>Pose le poinçon sym dans la case choisie, puis passe à la case vide suivante.</summary>
        public void Place(int sym)
        {
            if (_busy) return;
            Set(_cursor, sym);
            Play(clipPick, 0.6f, Random.Range(0.95f, 1.08f));
            for (int k = 1; k <= 4; k++) { int s = (_cursor + k) % 4; if (_slot[s] < 0) { _cursor = s; break; } }
            RefreshUi();
        }

        void Click(Vector2 screen)
        {
            var cam = Camera.main; if (cam == null) return;
            // un poinçon resté sur la tablette : il va dans la case choisie
            float bp = 70f; int pick = -1;
            for (int sym = 0; sym < 4; sym++)
            {
                if (punches[sym] == null || System.Array.IndexOf(_slot, sym) >= 0) continue;
                var q = cam.WorldToScreenPoint(punches[sym].position);
                if (q.z <= 0) continue;
                float dq = Vector2.Distance(screen, q);
                if (dq < bp) { bp = dq; pick = sym; }
            }
            if (pick >= 0) { Place(pick); return; }
            float best = 90f; int hit = -1;
            for (int s = 0; s < 4; s++)
            {
                var p = cam.WorldToScreenPoint(slots[s].position);
                if (p.z <= 0) continue;
                float d = Vector2.Distance(screen, p);
                if (d < best) { best = d; hit = s; }
            }
            // clic sur une case : la choisir ; clic sur la case déjà choisie et garnie : rendre son poinçon à la tablette
            if (hit >= 0)
            {
                if (hit == _cursor && _slot[hit] >= 0) { Set(hit, -1); Play(clipPick, 0.4f, 0.9f); }
                else { _cursor = hit; Play(clipPick, 0.25f, 1.3f); RefreshUi(); }
                return;
            }
            if (mallet != null)
            {
                var m = cam.WorldToScreenPoint(mallet.position);
                if (m.z > 0 && Vector2.Distance(screen, m) < 110f) Strike();
            }
        }

        // ---------------------------------------------------------------- le maillet
        public void Strike()
        {
            if (_busy || !IsRunning) return;
            if (!Full) { Say(lineMissing); Play(clipSpring, 0.3f, 1.3f); return; }
            StartCoroutine(StrikeRoutine());
        }

        IEnumerator StrikeRoutine()
        {
            _busy = true;
            if (selector) selector.gameObject.SetActive(false);
            RefreshUi();
            bool ok = Solved;
            for (int s = 0; s < 4; s++)
            {
                // le maillet vient devant la case, se lève et frappe
                if (mallet)
                {
                    Vector3 from = mallet.position, to = slots[s].position - slots[s].forward * 0.22f + Vector3.up * 0.05f;
                    for (float t = 0; t < 0.25f; t += Time.deltaTime) { mallet.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t / 0.25f)); yield return null; }
                    var rest = mallet.rotation;
                    for (float t = 0; t < 0.18f; t += Time.deltaTime) { mallet.rotation = rest * Quaternion.Euler(-35f * (t / 0.18f), 0, 0); yield return null; }
                    for (float t = 0; t < 0.08f; t += Time.deltaTime) { mallet.rotation = rest * Quaternion.Euler(Mathf.Lerp(-35f, 10f, t / 0.08f), 0, 0); yield return null; }
                    mallet.rotation = rest;
                }
                Play(clipStrike, 0.85f, 0.9f + 0.05f * s);
                for (float t = 0; t < 0.12f; t += Time.deltaTime) { _depth[s] = Mathf.Lerp(0f, 1f, t / 0.12f); yield return null; }
                _depth[s] = 1f;
                yield return Wait(0.12f);
            }
            if (mallet) { mallet.localPosition = _malletRestPos; mallet.localRotation = _malletRest; }
            yield return Wait(0.5f);
            if (!ok)
            {
                LastOutcome = "faux";
                Play(clipSpring, 0.9f);
                for (float t = 0; t < 0.3f; t += Time.deltaTime) { for (int s = 0; s < 4; s++) _depth[s] = 1f - t / 0.3f; yield return null; }
                for (int s = 0; s < 4; s++) _depth[s] = 0f;
                Say(lineWrong);
                yield return Wait(1.2f);
                _busy = false;
                if (selector) selector.gameObject.SetActive(true);
                RefreshUi();
                ReportFailure();
                yield break;
            }
            LastOutcome = "reussite";
            if (Hud != null) Hud.SetHintOffer(false);
            Play(clipLatch, 0.9f);
            yield return Wait(0.35f);
            Play(clipOpen, 0.8f);
            for (float t = 0; t < 1.6f; t += Time.deltaTime)
            {
                _shutterT = Mathf.SmoothStep(0, 1, t / 1.6f);
                if (shutter) shutter.localRotation = Quaternion.Euler(0, shutterOpenAngle * _shutterT, 0);
                yield return null;
            }
            Say(lineSuccess);
            GrantRewards();
            yield return Wait(3.2f);
            _busy = false;
            Succeed();
        }

        void GrantRewards()
        {
            if (orderDiscovery != null)
            {
                if (DiscoveryJournal.Instance != null) DiscoveryJournal.Instance.Add(orderDiscovery);
                else SaveSystem.AddUnique(SaveSystem.Data.discoveries, orderDiscovery.id);
            }
            if (!string.IsNullOrEmpty(orderFlag))
            {
                if (ChallengeManager.Instance != null) ChallengeManager.Instance.SetFlag(orderFlag);
                else SaveSystem.AddUnique(SaveSystem.Data.flags, orderFlag);
            }
            if (!string.IsNullOrEmpty(objectiveFlag)) SaveSystem.AddUnique(SaveSystem.Data.flags, objectiveFlag);
            if (reward != null && SaveSystem.AddItem(reward.id))
            {
                var toast = FindAnyObjectByType<ToastView>();
                if (toast != null) toast.Enqueue("OBJET OBTENU  ·  " + reward.nameFr.ToUpperInvariant(), reward.obtainedMessage);
            }
            SaveSystem.Save();
        }

        // ---------------------------------------------------------------- poses
        void LateUpdate()
        {
            float k = 1f - Mathf.Exp(-14f * Time.deltaTime);
            for (int sym = 0; sym < 4; sym++)
            {
                var t = punches[sym]; if (t == null) continue;
                Pose(sym, out var pos, out var rot);
                t.SetPositionAndRotation(Vector3.Lerp(t.position, pos, k), Quaternion.Slerp(t.rotation, rot, k));
            }
            if (selector != null && selector.gameObject.activeSelf)
            {
                var s = slots[_cursor];
                var p = s.position - s.forward * 0.16f + Vector3.up * (0.13f + Mathf.Sin(Time.time * 3f) * 0.008f);
                selector.position = Vector3.Lerp(selector.position, p, k);
                selector.Rotate(0, 90f * Time.deltaTime, 0, Space.World);
            }
        }

        void Pose(int sym, out Vector3 pos, out Quaternion rot)
        {
            int s = System.Array.IndexOf(_slot, sym);
            if (s >= 0)
            {
                var st = slots[s];
                pos = st.position - st.forward * Mathf.Lerp(0.12f, 0.035f, _depth[s]);
                rot = st.rotation;
            }
            else { pos = rackSpots[sym].position; rot = rackSpots[sym].rotation; }
        }

        void SnapPunches()
        {
            for (int sym = 0; sym < 4; sym++)
            {
                if (punches[sym] == null) continue;
                Pose(sym, out var pos, out var rot);
                punches[sym].SetPositionAndRotation(pos, rot);
            }
        }

        // ---------------------------------------------------------------- bandeau du bas
        void BuildUi()
        {
            if (_panel != null || GameUI.CanvasRoot == null) return;
            _panel = UIFactory.Place(UIFactory.Rect("PlancheBandeau", GameUI.CanvasRoot), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 92), new Vector2(1240, 112));   // au-dessus du bandeau des touches du jeu
            var bg = UIFactory.Image(_panel, "Bg", null, new Color(0.08f, 0.05f, 0.03f, 0.72f));
            UIFactory.Stretch(bg.rectTransform);
            _caption = UIFactory.Label(_panel, "Choix", "", 28, new Color(1f, 0.93f, 0.78f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(_caption.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(1140, 34));
            _controls = UIFactory.Label(_panel, "Touches", "", 18, new Color(0.95f, 0.86f, 0.68f), TextAnchor.MiddleCenter, false);
            UIFactory.Place(_controls.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(1140, 56));
            _controls.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        void RefreshUi()
        {
            if (_caption == null) return;
            if (_busy) { _caption.text = "Le maillet frappe…"; _controls.text = ""; return; }
            // les quatre cases d'un coup d'œil, la case choisie entre crochets
            var sb = new System.Text.StringBuilder();
            for (int s = 0; s < 4; s++)
            {
                string n = _slot[s] < 0 ? "—" : SymCourt[_slot[s]];
                sb.Append(s == _cursor ? $"<color=#FFD27A>[ {s + 1} : {n} ]</color>" : $"{s + 1} : {n}");
                if (s < 3) sb.Append("     ");
            }
            if (Full) sb.Append("     ·     <color=#FFD27A>[E] frapper</color>");
            _caption.supportRichText = true;
            _caption.text = sb.ToString();
            _controls.text = "[1] feuille  [2] croissant  [3] vague  [4] étoile : poser dans la case choisie   ·   [Q][D] changer de case   ·   [Retour] vider   ·   [E] / [Espace] frapper   ·   [H] indice   ·   [Échap] quitter\nSouris : clic sur un poinçon de la tablette pour le poser, sur une case pour la choisir, sur le maillet pour frapper";
        }

        void Say(string line) { if (DialogueView.Instance != null) DialogueView.Instance.Say("", line, 4.5f); }

        void Play(AudioClip c, float v, float pitch = 1f)
        {
            if (source == null || c == null) return;
            source.pitch = pitch; source.PlayOneShot(c, v);
        }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { LastOutcome = null; }
    }
}
