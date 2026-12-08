using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>
    /// Sidi Bou Saïd, séquence 1 : « La lanterne inachevée » (atelier d'Am Salah le cagier). Spécification : Docs/SidiBou_Puzzle1_Atelier.md.
    /// Quatre plaques de laiton ajouré (Poisson, Cyprès, Soleil, Goutte) à monter dans les quatre fenêtres d'une lanterne posée
    /// sur un plateau tournant. Sur chaque bord vertical d'une plaque, la moitié d'une figure de clous : à chaque angle de l'armature,
    /// les deux moitiés doivent former une figure entière. Le rebord fixe de l'établi porte les quatre vents ; le Poisson doit
    /// regarder Bahri, le vent de la mer. On allume la mèche pour vérifier : la lumière projette les motifs sur les murs.
    /// Les quatre figures d'angle (Feuille, Croissant, Vague, Étoile) sont les « quatre lumières » du grand puzzle du chapitre
    /// (Bab Essahraa) : la réussite les nomme, sans en donner l'ordre (drapeau sidibou.symboles, entrée de carnet).
    /// Fenêtres : indice j dans le repère du plateau ; la fenêtre j regarde le vent (j + rotation) mod 4 (0 Bahri, 1 Chergui,
    /// 2 Guebli, 3 Gharbi, dans le sens horaire vu de dessus). Vu de l'extérieur, le bord gauche de la plaque de la fenêtre j
    /// touche le bord droit de celle de la fenêtre j+1.
    /// Clavier : [Q][D] / [←][→] tourner le plateau, [Z][S] / [↑][↓] choisir, [E] prendre / poser / allumer, [H] indice, [Échap] quitter.
    /// Souris : clic sur une plaque, une fenêtre, la note ou la mèche.
    /// </summary>
    public class LanternChallenge : ChallengeRunner
    {
        public enum Figure { Vague, Etoile, Croissant, Feuille } // valeurs sérialisées inchangées (ex-Losange = Étoile, ex-Arc = Croissant)

        [Serializable]
        public class Plate
        {
            public string name;
            public Transform t;
            public Figure left, right;
            public Transform rackSlot;
            [Tooltip("Motif projeté (vu depuis la mèche).")]
            public Texture2D cookie;
        }

        [Header("Lanterne")]
        public List<Plate> plates = new();
        public Transform turntable;
        [Tooltip("Pose d'une plaque dans chaque fenêtre (enfants du plateau, -Z vers l'extérieur).")]
        public Transform[] windows = new Transform[4];
        [Tooltip("Projecteurs à motif (un par fenêtre, enfants du plateau).")]
        public Light[] projectors = new Light[4];
        [Tooltip("Éclats aux angles (angle j : entre la fenêtre j et la fenêtre j+1).")]
        public Light[] cornerSparks = new Light[4];
        public Transform note, wick, selector;
        public GameObject flame;
        public Light flameLight;
        [Tooltip("Lumière de l'atelier, baissée pendant l'allumage.")]
        public Light roomLight;
        [Tooltip("Repères fixes des vents sur le rebord (pour les indices).")]
        public Transform[] windMarks = new Transform[4];
        public OiseauEnCage bird;
        public ChallengeStation station;

        [Header("Sons")]
        public AudioSource source;
        public AudioClip clipPick, clipSlide, clipRotate, clipMatch, clipFlame, clipFail, clipSuccess;

        [Header("Récompense")]
        public KeyItemData reward;
        public DiscoveryData lanternDiscovery;
        public string objectiveFlag = "sidibou.objectif.clous";
        [Tooltip("Les quatre symboles sont connus (grand puzzle des quatre lumières).")]
        public string symbolsFlag = "sidibou.symboles";
        [Tooltip("Entrée de carnet « Les quatre lumières » : les symboles, sans leur ordre.")]
        public DiscoveryData symbolsDiscovery;
        [Tooltip("Caméra rapprochée des angles, le temps de nommer les quatre lumières.")]
        public Unity.Cinemachine.CinemachineCamera symbolsCam;

        [Header("Textes")]
        public string hostName = "Am Salah";
        [TextArea(2, 4)] public string noteText = "« Que le poisson regarde toujours la mer, et le guetteur ne se perdra jamais. »";
        [TextArea(1, 3)] public string lineCorners = "La lumière se casse aux angles… Les plaques ne se répondent pas.";
        [TextArea(1, 3)] public string lineOrientation = "Elle est belle… mais elle regarde la terre. Relis la note de mon père.";
        [TextArea(1, 3)] public string lineSuccess = "Yaatik saha ! Regarde-la… Mon père aurait pleuré.";
        [TextArea(1, 3)] public string lineSymbols = "Regarde les angles, là où les plaques se touchent : une vague, une étoile, un croissant, une feuille.";

        public static readonly string[] WindFr = { "Bahri", "Chergui", "Guebli", "Gharbi" };
        public static readonly string[] WindMeaning = { "le vent qui vient de la mer", "le vent du levant", "le vent du sud, celui du désert", "le vent du couchant" };
        public static readonly string[] FigureFr = { "Vague", "Étoile", "Croissant", "Feuille" };
        /// <summary>Plaque attendue face à chaque vent (0 Poisson, 1 Cyprès, 2 Soleil, 3 Goutte).</summary>
        public static readonly int[] Solution = { 0, 1, 2, 3 };
        const int Fish = 0;
        public const int CurNote = 10, CurFront = 11, CurWick = 12, CurRack = 13;

        // ---------------------------------------------------------------- état (lisible par les tests)
        readonly int[] _inWindow = { -1, -1, -1, -1 };
        int _held = -1, _rot, _cursor;
        float _yaw, _inputBlock;
        bool _busy, _lit;
        readonly List<int> _entries = new();
        readonly List<Light> _glows = new();
        float _roomBase = -1f;
        Text _caption, _controls;
        RectTransform _panel;

        public static string LastOutcome { get; private set; }
        /// <summary>Les quatre angles ont été nommés et éclairés à la réussite (tests).</summary>
        public static bool SymbolsShown { get; private set; }
        /// <summary>Nombre d'angles déjà présentés au gros plan pendant la révélation, et la figure du dernier (tests).</summary>
        public static int CornersRevealed { get; private set; }
        public static Figure CornerShown { get; private set; }
        public int Held => _held;
        public int Rotation => ((_rot % 4) + 4) % 4;
        public bool Busy => _busy;
        public bool Lit => _lit;
        public int PlateInWindow(int j) => _inWindow[j];
        public int WindowOfWind(int k) => (((k - _rot) % 4) + 4) % 4;
        public int WindOfWindow(int j) => (j + Rotation) % 4;
        public int PlateFacingWind(int k) => _inWindow[WindowOfWind(k)];
        public int Placed { get { int n = 0; foreach (var p in _inWindow) if (p >= 0) n++; return n; } }
        public bool CornerOk(int j)
        {
            int a = _inWindow[j], b = _inWindow[(j + 1) % 4];
            return a >= 0 && b >= 0 && plates[a].left == plates[b].right;
        }
        public int CornersOk { get { int n = 0; for (int j = 0; j < 4; j++) if (CornerOk(j)) n++; return n; } }
        public bool RingOk => CornersOk == 4;
        public bool Solved => RingOk && PlateFacingWind(0) == Fish;
        public string CursorLabel => _entries.Count > 0 ? Describe(_entries[Mathf.Clamp(_cursor, 0, _entries.Count - 1)]) : "";
        public int CursorEntry => _entries.Count > 0 ? _entries[Mathf.Clamp(_cursor, 0, _entries.Count - 1)] : -1;
        /// <summary>Où se trouve une plaque : -1 râtelier, -2 en main, sinon la fenêtre.</summary>
        public int WhereIs(int plate)
        {
            if (_held == plate) return -2;
            for (int j = 0; j < 4; j++) if (_inWindow[j] == plate) return j;
            return -1;
        }

        protected override int HintStage => RingOk ? 1 : 0;

        // ---------------------------------------------------------------- cycle de vie
        void Start()
        {
            if (roomLight != null) _roomBase = roomLight.intensity;
            SetLights(0f);
            if (flame) flame.SetActive(false);
            if (selector) selector.gameObject.SetActive(false);
            var cm = ChallengeManager.Instance;
            if (cm != null && data != null && cm.State(data) == ChallengeState.Completed)
            {
                ApplySolved(true);
                // sauvegardes d'avant les « quatre lumières » : le défi est réussi mais les symboles n'étaient pas encore notés
                if (GrantSymbols()) SaveSystem.Save();
            }
        }

        /// <summary>État final : plaques montées, mèche allumée doucement (la lanterne finie reste sur l'établi).</summary>
        public void ApplySolved(bool lit)
        {
            if (_held >= 0) { ToRack(_held); _held = -1; }
            _rot = 0; _yaw = 0; if (turntable) turntable.localRotation = Quaternion.identity;
            for (int j = 0; j < 4; j++) _inWindow[j] = -1;
            for (int k = 0; k < 4; k++)
            {
                int p = Solution[k];
                _inWindow[k] = p;
                var t = plates[p].t; t.SetParent(windows[k], false); t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity;
            }
            if (lit)
            {
                if (flame) flame.SetActive(true);
                if (flameLight) flameLight.enabled = true;
                AssignCookies();
                SetLights(0.45f);
                _lit = true;
            }
        }

        protected override void OnBegin()
        {
            LastOutcome = null;
            _inputBlock = 0.35f;
            if (_held >= 0) { ToRack(_held); _held = -1; }
            BuildUi();
            RebuildEntries(); _cursor = 0;
            if (selector) selector.gameObject.SetActive(true);
            RefreshUi();
        }

        protected override void OnEnd()
        {
            if (_held >= 0) { ToRack(_held); _held = -1; Play(clipPick, 0.7f); }
            if (selector) selector.gameObject.SetActive(false);
            ClearGlows();
            if (_panel != null) { Destroy(_panel.gameObject); _panel = null; }
            if (roomLight != null && _roomBase >= 0 && LastOutcome != "reussite") roomLight.intensity = _roomBase;
            if (!(ChallengeManager.Instance != null && data != null && ChallengeManager.Instance.State(data) == ChallengeState.Completed) && LastOutcome != "reussite")
            {
                SetLights(0f); if (flame) flame.SetActive(false); _lit = false;
            }
        }

        // ---------------------------------------------------------------- entrées
        protected override void Update()
        {
            base.Update();
            AnimateTurntable();
            AnimateSelector();
            if (!IsRunning || _busy) return;
            if (_inputBlock > 0) { _inputBlock -= Time.deltaTime; return; }
            var input = InputReader.Instance;
            if (input == null) return;
            if (DialogueView.Instance != null && DialogueView.Instance.IsOpen) return;

            var mv = input.Move;
            // une action par appui ; touche maintenue : répétition après 0,45 s (temps de jeu, robuste aux images lentes)
            int nx = Mathf.Abs(mv.x) > 0.6f && Mathf.Abs(mv.x) >= Mathf.Abs(mv.y) ? (mv.x > 0 ? 1 : -1) : 0;
            int ny = nx == 0 && Mathf.Abs(mv.y) > 0.6f ? (mv.y > 0 ? -1 : 1) : 0;
            int nav = nx != 0 ? nx * 10 : ny;
            if (nav != _navHeld) { _navHeld = nav; _nextNav = Time.time + 0.45f; if (nx != 0) Turn(nx); else if (ny != 0) MoveCursor(ny); }
            else if (nav != 0 && Time.time > _nextNav) { _nextNav = Time.time + (nx != 0 ? 0.4f : 0.22f); if (nx != 0) Turn(nx); else MoveCursor(ny); }
            if (input.InteractPressed) Activate();
            else if (input.ClickPressed) Click(input.PointerPosition);
        }
        float _nextNav; int _navHeld;

        void LateUpdate()
        {
            float k = 1f - Mathf.Exp(-12f * Time.deltaTime);
            for (int i = 0; i < plates.Count; i++)
            {
                var t = plates[i].t; if (t == null) continue;
                if (i == _held)
                {
                    var cam = Camera.main; if (cam == null) continue;
                    var ct = cam.transform;
                    Vector3 pos = ct.position + ct.forward * 0.5f + ct.right * 0.2f - ct.up * 0.05f;
                    var rot = Quaternion.LookRotation(ct.forward, ct.up) * Quaternion.Euler(0, -12f, 0);
                    t.SetPositionAndRotation(Vector3.Lerp(t.position, pos, k), Quaternion.Slerp(t.rotation, rot, k));
                }
                else
                {
                    t.localPosition = Vector3.Lerp(t.localPosition, Vector3.zero, k);
                    t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.identity, k);
                }
            }
        }

        /// <summary>Quart de tour du plateau. dir = +1 : la face de devant part vers la droite (touche D).</summary>
        public void Turn(int dir)
        {
            _rot -= dir;
            Play(clipRotate, 0.55f, UnityEngine.Random.Range(0.95f, 1.08f));
            RebuildEntries(); RefreshUi();
        }

        void AnimateTurntable()
        {
            if (turntable == null || _spinning) return;
            float target = _rot * 90f;
            _yaw = Mathf.MoveTowards(_yaw, target, 260f * Time.deltaTime);
            _yaw = Mathf.Lerp(_yaw, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
            turntable.localRotation = Quaternion.Euler(0, _yaw, 0);
        }
        bool _spinning;

        public void MoveCursor(int d)
        {
            if (_entries.Count == 0) return;
            _cursor = (_cursor + d + _entries.Count) % _entries.Count;
            UIAudio.Play(UIAudio.Cue.Select);
            RefreshUi();
        }

        /// <summary>[E] : poser la plaque tenue dans la fenêtre de face, sinon agir sur l'élément choisi.</summary>
        public void Activate()
        {
            if (_busy) return;
            int e = CursorEntry;
            if (_held >= 0)
            {
                // en main : [E] pose dans la fenêtre de face (choix par défaut), repose au râtelier, ou échange avec une autre plaque
                if (e == CurRack) { ToRack(_held); _held = -1; Play(clipPick, 0.6f, 0.9f); RebuildEntries(); _cursor = 0; RefreshUi(); }
                else if (e >= 0 && e < 4) Take(e);
                else if (e == CurNote) ReadNote();
                else PlaceInWindow(WindowOfWind(0));
                return;
            }
            if (e < 0) return;
            if (e < 4) Take(e);
            else if (e == CurFront) TakeBack(WindowOfWind(0));
            else if (e == CurNote) ReadNote();
            else if (e == CurWick) StartCoroutine(LightUp());
        }

        void Click(Vector2 screen)
        {
            var cam = Camera.main; if (cam == null) return;
            var ray = cam.ScreenPointToRay(screen);
            float best = 0.075f; int hit = -100;
            void Try(Vector3 p, int id, float tol = 1f)
            {
                float d = Vector3.Cross(ray.direction, p - ray.origin).magnitude / tol;
                if (d < best) { best = d; hit = id; }
            }
            for (int i = 0; i < plates.Count; i++) if (WhereIs(i) == -1) Try(plates[i].t.position, i);
            for (int j = 0; j < 4; j++)
                if (Vector3.Dot(-windows[j].forward, ray.direction) < -0.15f) Try(windows[j].position, 20 + j);
            if (note) Try(note.position, CurNote);
            if (wick && Placed == 4) Try(wick.position + Vector3.up * 0.04f, CurWick, 1.4f);
            if (hit == -100) return;
            if (hit < 4) { if (_held >= 0) ToRack(_held); _held = -1; Take(hit); }
            else if (hit >= 20) { int j = hit - 20; if (_held >= 0) PlaceInWindow(j); else TakeBack(j); }
            else if (hit == CurNote) ReadNote();
            else if (hit == CurWick && _held < 0) StartCoroutine(LightUp());
        }

        // ---------------------------------------------------------------- actions
        public void Take(int plate)
        {
            if (_busy || plate < 0 || plate >= plates.Count || WhereIs(plate) != -1) return;
            if (_held >= 0) ToRack(_held);
            _held = plate;
            plates[plate].t.SetParent(null, true);
            Play(clipPick, 0.8f, UnityEngine.Random.Range(0.95f, 1.1f));
            RebuildEntries(); _cursor = 0; RefreshUi();
        }

        public void PlaceInWindow(int j)
        {
            if (_busy || _held < 0) return;
            int prev = _inWindow[j];
            _inWindow[j] = _held;
            plates[_held].t.SetParent(windows[j], true);
            _held = -1;
            if (prev >= 0) { _held = prev; plates[prev].t.SetParent(null, true); } // échange : l'ancienne plaque revient en main
            Play(clipSlide, 0.8f, UnityEngine.Random.Range(0.95f, 1.05f));
            RebuildEntries();
            if (Placed == 4 && _held < 0) _cursor = Mathf.Max(0, _entries.IndexOf(CurWick)); else _cursor = 0;
            RefreshUi();
        }

        public void TakeBack(int j)
        {
            if (_busy || _inWindow[j] < 0) return;
            if (_held >= 0) ToRack(_held);
            _held = _inWindow[j]; _inWindow[j] = -1;
            plates[_held].t.SetParent(null, true);
            Play(clipPick, 0.7f);
            RebuildEntries(); _cursor = 0; RefreshUi();
        }

        void ToRack(int plate)
        {
            for (int j = 0; j < 4; j++) if (_inWindow[j] == plate) _inWindow[j] = -1;
            plates[plate].t.SetParent(plates[plate].rackSlot, true);
        }

        public void ReadNote()
        {
            if (DialogueView.Instance != null) DialogueView.Instance.Say("La note du père d'Am Salah", noteText, 6f);
            LastNoteRead = Time.time;
        }
        public float LastNoteRead { get; private set; } = -1f;

        // ---------------------------------------------------------------- allumage
        IEnumerator LightUp()
        {
            if (Placed < 4 || _held >= 0) yield break;
            _busy = true;
            ClearGlows();
            if (selector) selector.gameObject.SetActive(false);
            RefreshUi();
            bool ring = RingOk, solved = Solved;
            int corners = CornersOk;

            Play(clipMatch, 0.9f);
            yield return Wait(0.45f);
            if (flame) { flame.SetActive(true); flame.transform.localScale = Vector3.one * 0.2f; }
            if (flameLight) flameLight.enabled = true;
            Play(clipFlame, 0.7f);
            AssignCookies();
            for (float t = 0; t < 1f; t += Time.deltaTime)
            {
                float a = Mathf.SmoothStep(0, 1, t);
                if (flame) flame.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, a);
                if (roomLight != null && _roomBase >= 0) roomLight.intensity = Mathf.Lerp(_roomBase, _roomBase * 0.3f, a);
                SetLights(a, ring ? -1 : 0);
                yield return null;
            }
            _lit = true;

            if (!ring)
            {
                // la lumière fuit en éclats aux angles faux ; les figures entières, elles, restent nettes
                LastOutcome = "angles";
                for (float t = 0; t < 2.4f; t += Time.deltaTime)
                {
                    for (int j = 0; j < 4; j++)
                        if (cornerSparks[j]) { cornerSparks[j].enabled = !CornerOk(j); cornerSparks[j].intensity = Mathf.PerlinNoise(t * 9f, j) * 2.2f; }
                    float f = 0.55f + 0.45f * Mathf.PerlinNoise(t * 6f, 7f);
                    SetLights(f, 0);
                    yield return null;
                }
                Say(lineCorners);
                yield return Extinguish(true);
                yield return Wait(2.6f);
                ReportFailure();
            }
            else if (!solved)
            {
                LastOutcome = "orientation";
                yield return Wait(2.6f);
                Say(lineOrientation);
                yield return Wait(2.4f);
                yield return Extinguish(false);
                yield return Wait(0.6f);
                ReportFailure();
            }
            else
            {
                LastOutcome = "reussite";
                if (Hud != null) Hud.SetHintOffer(false);
                Play(clipSuccess, 0.8f);
                if (bird != null) bird.Chanter();
                // le plateau fait lentement un tour complet : les motifs glissent sur les murs chaulés
                _spinning = true;
                for (float t = 0; t < 5f; t += Time.deltaTime)
                {
                    float a = Mathf.SmoothStep(0, 1, t / 5f);
                    if (turntable) turntable.localRotation = Quaternion.Euler(0, _rot * 90f + 360f * a, 0);
                    if (bird != null && t > 2.5f && t - Time.deltaTime <= 2.5f) bird.Chanter();
                    yield return null;
                }
                _spinning = false; _yaw = _rot * 90f;
                Say(lineSuccess);
                yield return Wait(2.4f);
                // les quatre lumières : gros plan, le plateau présente chaque angle à son tour, dans l'ordre où Am Salah les nomme
                // (vague, étoile, croissant, feuille : l'ordre du tour, pas celui de la solution)
                if (symbolsCam != null && CameraDirector.Instance != null) CameraDirector.Instance.PushOverride(symbolsCam);
                Say(lineSymbols);
                int j0 = 0; for (int j = 0; j < 4; j++) if (plates[_inWindow[j]].left == Figure.Vague) j0 = j;
                _spinning = true;
                float yaw0 = turntable ? turntable.localEulerAngles.y : 0f;
                for (int i = 0; i < 4; i++)
                {
                    int j = (j0 + i) % 4;
                    float target = CornerFacingYaw(j);
                    float from = yaw0, to = from + Mathf.DeltaAngle(from, target);
                    for (float t = 0; t < 0.7f && turntable; t += Time.deltaTime) { turntable.localRotation = Quaternion.Euler(0, Mathf.LerpAngle(from, to, Mathf.SmoothStep(0, 1, t / 0.7f)), 0); yield return null; }
                    if (turntable) turntable.localRotation = Quaternion.Euler(0, to, 0);
                    yaw0 = to;
                    // pas d'éclat à l'angle (il brûlait l'image) : la flamme seule, à travers les trous du laiton, dessine la figure
                    CornersRevealed = i + 1; CornerShown = plates[_inWindow[j]].left;
                    Play(clipPick, 0.45f, 1.15f + 0.08f * i);
                    yield return Wait(1.3f);
                }
                // retour du plateau à sa position (le poisson face à Bahri)
                float back = _rot * 90f, fromB = yaw0, toB = fromB + Mathf.DeltaAngle(fromB, back);
                for (float t = 0; t < 0.8f && turntable; t += Time.deltaTime) { turntable.localRotation = Quaternion.Euler(0, Mathf.LerpAngle(fromB, toB, Mathf.SmoothStep(0, 1, t / 0.8f)), 0); yield return null; }
                if (turntable) turntable.localRotation = Quaternion.Euler(0, back, 0);
                _spinning = false; _yaw = back;
                if (symbolsCam != null && CameraDirector.Instance != null) CameraDirector.Instance.PopOverride(symbolsCam);
                SymbolsShown = true;
                GrantRewards();
                yield return Wait(1.2f);
                _busy = false;
                Succeed();
                if (roomLight != null && _roomBase >= 0) StartCoroutine(RoomBack());
                yield break;
            }
            _busy = false;
            if (selector) selector.gameObject.SetActive(IsRunning);
            RebuildEntries(); RefreshUi();
        }

        IEnumerator Extinguish(bool sputter)
        {
            if (sputter) Play(clipFail, 0.8f);
            for (float t = 0; t < 0.8f; t += Time.deltaTime)
            {
                float a = 1f - t / 0.8f;
                SetLights(sputter ? a * (0.5f + 0.5f * Mathf.PerlinNoise(t * 20f, 3f)) : a, sputter ? 0 : -1);
                if (flame) flame.transform.localScale = Vector3.one * Mathf.Max(0.05f, a);
                if (roomLight != null && _roomBase >= 0) roomLight.intensity = Mathf.Lerp(_roomBase, _roomBase * 0.3f, a);
                yield return null;
            }
            SetLights(0f);
            foreach (var s in cornerSparks) if (s) s.enabled = false;
            if (flame) flame.SetActive(false);
            if (flameLight) flameLight.enabled = false;
            _lit = false;
        }

        IEnumerator RoomBack()
        {
            float from = roomLight.intensity;
            for (float t = 0; t < 2f; t += Time.deltaTime) { roomLight.intensity = Mathf.Lerp(from, _roomBase, t / 2f); yield return null; }
            roomLight.intensity = _roomBase;
            for (float t = 0; t < 1.5f; t += Time.deltaTime) { SetLights(Mathf.Lerp(1f, 0.45f, t / 1.5f)); yield return null; }
        }

        void GrantRewards()
        {
            if (reward != null) SaveSystem.AddItem(reward.id);
            if (lanternDiscovery != null)
            {
                if (DiscoveryJournal.Instance != null) DiscoveryJournal.Instance.Add(lanternDiscovery);
                else SaveSystem.AddUnique(SaveSystem.Data.discoveries, lanternDiscovery.id);
            }
            if (!string.IsNullOrEmpty(objectiveFlag)) SaveSystem.AddUnique(SaveSystem.Data.flags, objectiveFlag);
            GrantSymbols();
            SaveSystem.Save();
        }

        /// <summary>Note les quatre symboles (drapeau + carnet), sans doublon. Vrai si quelque chose a changé.</summary>
        bool GrantSymbols()
        {
            bool changed = false;
            if (!string.IsNullOrEmpty(symbolsFlag))
            {
                if (ChallengeManager.Instance != null && !SaveSystem.HasFlag(symbolsFlag)) { ChallengeManager.Instance.SetFlag(symbolsFlag); changed = true; }
                else changed |= SaveSystem.AddUnique(SaveSystem.Data.flags, symbolsFlag);
            }
            if (symbolsDiscovery != null && !SaveSystem.Data.discoveries.Contains(symbolsDiscovery.id))
            {
                if (DiscoveryJournal.Instance != null) DiscoveryJournal.Instance.Add(symbolsDiscovery);
                else SaveSystem.AddUnique(SaveSystem.Data.discoveries, symbolsDiscovery.id);
                changed = true;
            }
            return changed;
        }

        /// <summary>Lacet du plateau qui tourne l'angle j (entre les fenêtres j et j+1) vers la caméra des angles.</summary>
        float CornerFacingYaw(int j)
        {
            if (turntable == null || symbolsCam == null) return _rot * 90f;
            var parent = turntable.parent;
            Vector3 a = parent.InverseTransformPoint(windows[j].position) - parent.InverseTransformPoint(turntable.position);
            Vector3 b = parent.InverseTransformPoint(windows[(j + 1) % 4].position) - parent.InverseTransformPoint(turntable.position);
            // directions dans le repère du plateau à son lacet actuel -> repère « plateau au lacet zéro »
            var cur = turntable.localRotation;
            Vector3 dl = Quaternion.Inverse(cur) * (a + b); dl.y = 0f;
            Vector3 dc = parent.InverseTransformPoint(symbolsCam.transform.position) - parent.InverseTransformPoint(turntable.position); dc.y = 0f;
            return Vector3.SignedAngle(dl, dc, Vector3.up);
        }

        void AssignCookies()
        {
            for (int j = 0; j < 4; j++)
                if (projectors[j] != null) projectors[j].cookie = _inWindow[j] >= 0 ? plates[_inWindow[j]].cookie : null;
        }

        /// <summary>Intensité relative des projecteurs (0 = éteints). flicker ≥ 0 : légère instabilité.</summary>
        void SetLights(float a, int flicker = -1)
        {
            for (int j = 0; j < 4; j++)
            {
                var l = projectors[j]; if (l == null) continue;
                if (!_baseIntensity.TryGetValue(l, out float b)) _baseIntensity[l] = b = l.intensity;
                l.enabled = a > 0.001f;
                l.intensity = b * a;
            }
            if (flameLight)
            {
                if (!_baseIntensity.TryGetValue(flameLight, out float fb)) _baseIntensity[flameLight] = fb = flameLight.intensity;
                flameLight.intensity = fb * Mathf.Max(a, flameLight.enabled ? 0.3f : 0f);
            }
            if (a <= 0.001f) foreach (var s in cornerSparks) if (s) s.enabled = false;
        }
        readonly Dictionary<Light, float> _baseIntensity = new();

        // ---------------------------------------------------------------- indices (voix d'Am Salah)
        protected override void OnHint(int level, ChallengeHint hint)
        {
            ClearGlows();
            if (level < 2) return;
            if (HintStage == 0)
            {
                if (level == 2)
                {
                    // la Vague du bord gauche du Poisson, puis la demi-Vague du bord droit du Cyprès
                    Glow(EdgePoint(Fish, true), new Color(1f, 0.8f, 0.45f));
                    StartCoroutine(Later(1.2f, () => Glow(EdgePoint(1, false), new Color(1f, 0.8f, 0.45f))));
                }
                else
                {
                    // une plaque mal placée et sa bonne fenêtre (dans la position actuelle du plateau)
                    for (int k = 0; k < 4; k++)
                    {
                        int want = Solution[k], j = WindowOfWind(k);
                        if (_inWindow[j] == want) continue;
                        Glow(plates[want].t.position, new Color(1f, 0.85f, 0.5f));
                        Glow(windows[j].position - windows[j].forward * 0.03f, new Color(0.6f, 0.9f, 1f));
                        break;
                    }
                }
            }
            else
            {
                if (level == 2)
                {
                    if (note) Glow(note.position, new Color(1f, 0.85f, 0.5f));
                    if (windMarks[0]) Glow(windMarks[0].position, new Color(0.6f, 0.9f, 1f));
                }
                else
                {
                    if (windMarks[0]) Glow(windMarks[0].position + Vector3.up * 0.12f, new Color(0.6f, 0.9f, 1f));
                    Glow(plates[Fish].t.position, new Color(1f, 0.8f, 0.4f));
                }
            }
        }

        Vector3 EdgePoint(int plate, bool left)
        {
            var t = plates[plate].t;
            return t.TransformPoint(new Vector3(left ? -0.068f : 0.068f, -0.045f, -0.02f));
        }

        void Glow(Vector3 at, Color c)
        {
            var go = new GameObject("~IndiceLueur");
            go.transform.position = at;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = 0.22f; l.color = c; l.intensity = 0f; l.shadows = LightShadows.None;
            _glows.Add(l);
            StartCoroutine(Pulse(l));
        }

        IEnumerator Pulse(Light l)
        {
            for (float t = 0; t < 7f && l != null; t += Time.deltaTime)
            {
                l.intensity = (0.6f + 0.4f * Mathf.Sin(t * 5f)) * 2.5f * Mathf.Clamp01(t * 3f) * Mathf.Clamp01((7f - t) * 2f);
                yield return null;
            }
            if (l != null) { _glows.Remove(l); Destroy(l.gameObject); }
        }

        void ClearGlows()
        {
            foreach (var g in _glows) if (g != null) Destroy(g.gameObject);
            _glows.Clear();
        }

        // ---------------------------------------------------------------- choix au clavier
        void RebuildEntries()
        {
            _entries.Clear();
            if (_held >= 0) { _entries.Add(CurFront); _entries.Add(CurRack); }
            if (_held < 0 && Placed == 4) _entries.Add(CurWick);
            for (int i = 0; i < plates.Count; i++) if (WhereIs(i) == -1) _entries.Add(i);
            if (_held < 0 && _inWindow[WindowOfWind(0)] >= 0) _entries.Add(CurFront);
            if (note) _entries.Add(CurNote);
            _cursor = Mathf.Clamp(_cursor, 0, Mathf.Max(0, _entries.Count - 1));
        }

        string Describe(int e)
        {
            if (e < 4) return $"Plaque du {plates[e].name}";
            if (e == CurFront && _held >= 0)
            {
                int occ = _inWindow[WindowOfWind(0)];
                return occ >= 0 ? $"Poser dans la fenêtre de face (Bahri), à la place du {plates[occ].name}" : "Poser dans la fenêtre de face (Bahri)";
            }
            if (e == CurFront) return $"Fenêtre de face (Bahri) : plaque du {plates[_inWindow[WindowOfWind(0)]].name}, la retirer";
            if (e == CurRack) return "Reposer la plaque sur le râtelier";
            if (e < 4 && _held >= 0) return $"Échanger avec la plaque du {plates[e].name}";
            if (e == CurNote) return "La note épinglée du père d'Am Salah";
            if (e == CurWick) return "La mèche : allumer la lanterne";
            return "";
        }

        Vector3 EntryPosition(int e)
        {
            if (e < 4) return plates[e].t.position + Vector3.up * 0.17f;
            if (e == CurFront) return windows[WindowOfWind(0)].position + Vector3.up * 0.17f;
            if (e == CurRack && _held >= 0) return plates[_held].rackSlot.position + Vector3.up * 0.17f;
            if (e == CurNote && note) return note.position + Vector3.up * 0.09f;
            if (e == CurWick && wick) return wick.position + Vector3.up * 0.3f;
            return transform.position;
        }

        void AnimateSelector()
        {
            if (selector == null || !selector.gameObject.activeSelf) return;
            int e = CursorEntry;
            if (e < 0 || _busy) { selector.gameObject.SetActive(false); return; }
            var p = EntryPosition(e) + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.008f;
            selector.position = Vector3.Lerp(selector.position, p, 1f - Mathf.Exp(-14f * Time.deltaTime));
            selector.Rotate(0, 90f * Time.deltaTime, 0, Space.World);
        }

        // ---------------------------------------------------------------- bandeau du bas
        void BuildUi()
        {
            if (_panel != null || GameUI.CanvasRoot == null) return;
            _panel = UIFactory.Place(UIFactory.Rect("LanterneBandeau", GameUI.CanvasRoot), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(1180, 104));
            var bg = UIFactory.Image(_panel, "Bg", null, new Color(0.08f, 0.05f, 0.03f, 0.72f));
            UIFactory.Stretch(bg.rectTransform);
            _caption = UIFactory.Label(_panel, "Choix", "", 24, new Color(1f, 0.93f, 0.78f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(_caption.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(1140, 34));
            _controls = UIFactory.Label(_panel, "Touches", "", 18, new Color(0.95f, 0.86f, 0.68f), TextAnchor.MiddleCenter, false);
            UIFactory.Place(_controls.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(1140, 56));
            _controls.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        void RefreshUi()
        {
            if (_caption == null) return;
            if (_busy) { _caption.text = "La mèche s'allume…"; _controls.text = ""; return; }
            if (_held >= 0)
            {
                var p = plates[_held];
                _caption.text = $"En main : plaque du {p.name} (bords : demi-{FigureFr[(int)p.left]} à gauche, demi-{FigureFr[(int)p.right]} à droite)  ·  {CursorLabel}";
                _controls.text = $"[Z][S] choisir  ·  [E] valider  ·  clic sur une fenêtre : y poser  ·  [Q][D] tourner le plateau  ·  [H] indice  ·  [Échap] quitter\n" + WindLine();
            }
            else
            {
                _caption.text = CursorLabel;
                string act = CursorEntry == CurWick ? "[E] allumer la mèche" : CursorEntry == CurNote ? "[E] lire" : CursorEntry == CurFront ? "[E] retirer" : "[E] prendre";
                _controls.text = $"[Z][S] choisir  ·  {act}  ·  [Q][D] tourner le plateau  ·  clic : prendre, poser, retirer  ·  [H] indice  ·  [Échap] quitter\n" + WindLine();
            }
        }

        string WindLine() =>
            $"Gravé sur le rebord, face à toi : {WindFr[0]}, {WindMeaning[0]}  ·  à gauche : {WindFr[1]}, {WindMeaning[1]}";

        // ---------------------------------------------------------------- utilitaires
        void Say(string line) { if (DialogueView.Instance != null) DialogueView.Instance.Say(hostName, line, 4.5f); LastLine = line; }
        public static string LastLine { get; private set; }

        void Play(AudioClip c, float v, float pitch = 1f)
        {
            if (c == null || source == null) return;
            float sfx = SaveSystem.Data.settings != null ? SaveSystem.Data.settings.sfxVolume : 1f;
            source.pitch = pitch; source.PlayOneShot(c, v * sfx);
        }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
        static IEnumerator Later(float s, Action a) { yield return Wait(s); a(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { LastOutcome = null; LastLine = null; SymbolsShown = false; CornersRevealed = 0; }
    }
}
