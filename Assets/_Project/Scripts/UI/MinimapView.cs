using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// La mini-carte (médaillon rond, en bas à droite, nord en haut) et sa vue agrandie ([N] ou clic).
    /// Vue agrandie : tout le plan, brouillard d'exploration, repères nommés ; [E] / clic pose un marqueur
    /// (le chemin doré y mène) ou, sur un repère déjà exploré, propose le voyage rapide ; [X] efface le marqueur ;
    /// [G] affiche / masque le chemin doré.
    /// </summary>
    public class MinimapView : MonoBehaviour
    {
        public static MinimapView Instance { get; private set; }
        public bool IsOpen { get; private set; }
        public MapConfig config;
        [Tooltip("Diamètre (m) de la zone montrée par le médaillon.")]
        public float cornerWindow = 44f;

        const float CornerSize = 250f, BigSize = 820f;
        RectTransform _corner, _cornerIcons, _cornerArrow, _big, _bigMap, _bigIcons, _bigArrow, _cursor, _bigMarker, _cornerMarker;
        RawImage _cornerMap, _cornerFog, _bigMapImg, _bigFog;
        CanvasGroup _cornerGroup, _bigGroup;
        Text _info, _explored, _pathToggle;
        readonly Dictionary<MinimapIcon, (Image icon, Text label)> _cornerPool = new(), _bigPool = new();
        Vector2 _cursorUV = new(0.5f, 0.5f);
        float _lastStick;
        MinimapIcon _hover;
        Image _fade;

        MinimapSystem Map => MinimapSystem.Instance;

        public void Build(RectTransform canvas)
        {
            Instance = this;
            BuildCorner(canvas);
            BuildBig(canvas);
            _fade = UIFactory.Image(canvas, "TravelFade", UIFactory.Theme != null ? UIFactory.Theme.parchment : null, new Color(0.93f, 0.87f, 0.74f, 0f));
            UIFactory.Stretch(_fade.rectTransform, -60);
            _fade.raycastTarget = false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ================================================================== médaillon
        void BuildCorner(RectTransform canvas)
        {
            _corner = UIFactory.Place(UIFactory.Rect("Minimap", canvas), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 44), new Vector2(CornerSize, CornerSize));
            _cornerGroup = _corner.gameObject.AddComponent<CanvasGroup>();
            var back = UIFactory.Image(_corner, "Paper", UIFactory.Dot, new Color(0.9f, 0.84f, 0.7f, 0.96f));
            UIFactory.Stretch(back.rectTransform);
            var maskImg = UIFactory.Image(_corner, "Mask", UIFactory.Dot, Color.white);
            UIFactory.Stretch(maskImg.rectTransform, 6);
            var mask = maskImg.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = false;
            _cornerMap = Raw(maskImg.rectTransform, "Map");
            _cornerFog = Raw(maskImg.rectTransform, "Fog");
            _cornerIcons = UIFactory.Stretch(UIFactory.Rect("Icons", maskImg.rectTransform));
            _cornerMarker = Pin(_cornerIcons, 30);
            _cornerArrow = UIFactory.Image(maskImg.rectTransform, "Player", config != null ? config.arrow : null, new Color(0.62f, 0.17f, 0.09f, 1f)).rectTransform;
            UIFactory.Place(_cornerArrow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            var ring = UIFactory.Image(_corner, "Ring", UIFactory.Theme != null ? UIFactory.Theme.medallion : null, new Color(0.25f, 0.16f, 0.09f, 0.95f));
            UIFactory.Stretch(ring.rectTransform, -10);
            var north = UIFactory.Label(_corner, "North", "N", 24, new Color(0.25f, 0.16f, 0.09f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(north.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(40, 30));
            var keys = UIFactory.Label(_corner, "Keys", "[N] Plan   ·   [M] Carte", 17, new Color(0.97f, 0.9f, 0.74f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(keys.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(260, 24));
            // un clic sur le médaillon ouvre la vue agrandie
            back.raycastTarget = true;
            var b = back.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            var nav = b.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; b.navigation = nav;
            b.onClick.AddListener(() => { if (!GameState.GameplayLocked) Open(); });
        }

        RawImage Raw(RectTransform parent, string name)
        {
            var r = UIFactory.Rect(name, parent);
            UIFactory.Stretch(r);
            var img = r.gameObject.AddComponent<RawImage>(); img.raycastTarget = false; img.color = new Color(1, 1, 1, 0);
            return img;
        }

        RectTransform Pin(RectTransform parent, float size)
        {
            var p = UIFactory.Image(parent, "Marker", config != null ? config.pin : null, new Color(0.7f, 0.15f, 0.08f, 1f));
            p.rectTransform.anchorMin = p.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            p.rectTransform.pivot = new Vector2(0.5f, 0.1f);
            p.rectTransform.sizeDelta = new Vector2(size, size);
            p.gameObject.SetActive(false);
            return p.rectTransform;
        }

        // ================================================================== vue agrandie
        void BuildBig(RectTransform canvas)
        {
            _big = UIFactory.Stretch(UIFactory.Rect("MinimapBig", canvas));
            _bigGroup = _big.gameObject.AddComponent<CanvasGroup>(); _bigGroup.alpha = 0;
            var dim = UIFactory.Image(_big, "Dim", UIFactory.Theme != null ? UIFactory.Theme.vignette : null, new Color(0.05f, 0.03f, 0.02f, 0.7f));
            UIFactory.Stretch(dim.rectTransform);
            var page = UIFactory.Place(UIFactory.Rect("Page", _big), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600, 960));
            var bg = UIFactory.Image(page, "Parchment", UIFactory.Theme != null ? UIFactory.Theme.parchment : null, Color.white);
            UIFactory.Stretch(bg.rectTransform, -30);

            _bigMap = UIFactory.Place(UIFactory.Rect("MapArea", page), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(80, 0), new Vector2(BigSize, BigSize));
            var frame = UIFactory.Image(_bigMap, "Frame", null, new Color(0.3f, 0.2f, 0.1f, 0.9f));
            UIFactory.Stretch(frame.rectTransform, -6);
            _bigMapImg = Raw(_bigMap, "Map");
            _bigFog = Raw(_bigMap, "Fog");
            _bigMapImg.raycastTarget = true;
            var trig = _bigMapImg.gameObject.AddComponent<EventTrigger>();
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(_ => { MouseToCursor(); Activate(); });
            trig.triggers.Add(click);
            _bigIcons = UIFactory.Stretch(UIFactory.Rect("Icons", _bigMap));
            _bigMarker = Pin(_bigIcons, 42);
            _bigMarker.anchorMin = _bigMarker.anchorMax = Vector2.zero;
            _bigArrow = UIFactory.Image(_bigMap, "Player", config != null ? config.arrow : null, new Color(0.62f, 0.17f, 0.09f, 1f)).rectTransform;
            _bigArrow.anchorMin = _bigArrow.anchorMax = new Vector2(0, 0); _bigArrow.sizeDelta = new Vector2(34, 34);
            _cursor = UIFactory.Image(_bigMap, "Cursor", UIFactory.Theme != null ? UIFactory.Theme.medallion : null, new Color(0.62f, 0.17f, 0.09f, 0.85f)).rectTransform;
            _cursor.anchorMin = _cursor.anchorMax = new Vector2(0, 0); _cursor.sizeDelta = new Vector2(46, 46);

            // colonne de droite : titre, légende, aide
            var right = UIFactory.Place(UIFactory.Rect("Side", page), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-70, -70), new Vector2(560, 820));
            UIFactory.VStack(right, 0, 0, 0, 12, TextAnchor.UpperLeft);
            var title = UIFactory.Label(right, "Title", "Plan de la médina", 52, UIFactory.Ink, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Layout(title, -1, 64);
            var ar = UIFactory.Label(right, "TitleAr", ArabicText.Fix("مدينة تونس"), 34, UIFactory.InkSoft, TextAnchor.UpperLeft);
            ar.font = UIFactory.Arabic; UIFactory.Layout(ar, -1, 46);
            _explored = UIFactory.Label(right, "Explored", "", 22, UIFactory.Accent, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Layout(_explored, -1, 30);
            UIFactory.Divider(right, 300);
            var legend = UIFactory.Label(right, "Legend",
                "<b>Légende</b>\n" +
                "<color=#9e2b17>▲</color>  vous\n" +
                "<color=#c8932f>●</color>  défi disponible        <color=#4f7d4a>●</color>  défi réussi        <color=#8a8070>●</color>  défi verrouillé\n" +
                "<color=#3a2414>●</color>  lieux de la médina (voyage rapide une fois explorés)\n" +
                "<color=#9e2b17>◆</color>  votre marqueur : le chemin doré y mène", 22, UIFactory.Ink, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Layout(legend, -1, 170);
            UIFactory.Divider(right, 300);
            _info = UIFactory.Label(right, "Info", "", 26, UIFactory.Accent, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UIFactory.Layout(_info, -1, 80);
            _pathToggle = UIFactory.Label(right, "Path", "", 22, UIFactory.InkSoft, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Layout(_pathToggle, -1, 30);
            var help = UIFactory.Label(right, "Help", "Flèches / souris : viser   ·   [E] / clic : marqueur ou voyage\n[X] Effacer le marqueur   ·   [G] Chemin doré   ·   [N] / Échap : refermer", 20, UIFactory.InkSoft, TextAnchor.UpperLeft, false, FontStyle.Bold);
            UIFactory.Layout(help, -1, 70);
            _big.gameObject.SetActive(false);
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true; GameState.Lock();
            if (Map != null && Map.Player != null) _cursorUV = Map.WorldToUV(Map.Player.position);
            _big.gameObject.SetActive(true);
            UIAudio.Play(UIAudio.Cue.PageOpen);
            StopCoroutine(nameof(FadeBig)); StartCoroutine(FadeBig(1f));
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false; GameState.Unlock();
            UIAudio.Play(UIAudio.Cue.PageClose);
            StartCoroutine(FadeBig(0f));
        }

        IEnumerator FadeBig(float target)
        {
            float s = _bigGroup.alpha;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.3f) { _bigGroup.alpha = Mathf.Lerp(s, target, t); yield return null; }
            _bigGroup.alpha = target;
            if (target <= 0) _big.gameObject.SetActive(false);
        }

        // ================================================================== boucle
        void Update()
        {
            var map = Map; var input = InputReader.Instance;
            bool ready = map != null && map.Ready;
            _cornerGroup.alpha = Mathf.MoveTowards(_cornerGroup.alpha, GameState.GameplayLocked && !IsOpen ? 0.25f : (map != null ? 1f : 0f), Time.unscaledDeltaTime * 3f);
            if (map == null) return;
            SetTex(_cornerMap, ready ? map.MapTexture : null); SetTex(_cornerFog, map.FogTexture);
            SetTex(_bigMapImg, ready ? map.MapTexture : null); SetTex(_bigFog, map.FogTexture);

            if (input != null)
            {
                bool otherScreen = (DialogueView.Instance != null && DialogueView.Instance.IsOpen) || (InscriptionView.Instance != null && InscriptionView.Instance.IsOpen);
                if (!IsOpen && input.LocalMapPressed && !GameState.GameplayLocked && !otherScreen) Open();
                else if (IsOpen && (input.LocalMapPressed || (input.CancelPressed && !GameState.ChangedThisFrame))) Close();
                if (IsOpen && input.ClearMarkerPressed) map.ClearMarker();
                if (IsOpen && input.TogglePathPressed) GoldenPath.Enabled = !GoldenPath.Enabled;
            }
            UpdateCorner(map);
            if (IsOpen) UpdateBig(map, input);
        }

        static void SetTex(RawImage img, Texture t)
        {
            if (img.texture != t) img.texture = t;
            img.color = t != null ? Color.white : new Color(1, 1, 1, 0);
        }

        void UpdateCorner(MinimapSystem map)
        {
            if (map.Player == null) return;
            Vector2 c = map.WorldToUV(map.Player.position);
            float w = cornerWindow / map.worldSize;
            var rect = new Rect(c.x - w / 2, c.y - w / 2, w, w);
            _cornerMap.uvRect = rect; _cornerFog.uvRect = rect;
            _cornerArrow.localRotation = Quaternion.Euler(0, 0, -map.Player.eulerAngles.y);
            float size = CornerSize - 12;
            Vector2 Local(Vector3 world) => (map.WorldToUV(world) - c) / w * size;
            foreach (var icon in MinimapIcon.All)
            {
                var (img, _) = Get(_cornerPool, icon, _cornerIcons, 22, false);
                Vector2 p = Local(icon.transform.position);
                bool show = icon.Visible && p.magnitude < size / 2 - 8 && (icon.kind == MapIconKind.Messenger || map.IsRevealed(icon.transform.position, 0.3f));
                img.gameObject.SetActive(show);
                if (show) { img.rectTransform.anchoredPosition = p; Style(img, icon); }
            }
            _cornerMarker.gameObject.SetActive(map.Marker.HasValue && Local(map.Marker.Value).magnitude < size / 2 - 6);
            if (map.Marker.HasValue) _cornerMarker.anchoredPosition = Local(map.Marker.Value);
        }

        void UpdateBig(MinimapSystem map, InputReader input)
        {
            _explored.text = $"RUELLES EXPLORÉES : {Mathf.RoundToInt(map.ExploredRatio * 100)} %";
            _pathToggle.text = $"Chemin doré : {(GoldenPath.Enabled ? "affiché" : "masqué")}  [G]";
            Vector2 P(Vector3 world) => map.WorldToUV(world) * BigSize;
            if (map.Player != null)
            {
                _bigArrow.anchoredPosition = P(map.Player.position);
                _bigArrow.localRotation = Quaternion.Euler(0, 0, -map.Player.eulerAngles.y);
            }
            // curseur : manette / clavier, ou souris au-dessus du plan
            if (input != null)
            {
                Vector2 mv = input.Move;
                if (mv.sqrMagnitude > 0.04f) _cursorUV += mv * Time.unscaledDeltaTime * 0.35f;
                if (RectTransformUtility.RectangleContainsScreenPoint(_bigMap, input.PointerPosition, null) && (input.PointerPosition - _lastPointer).sqrMagnitude > 1f) MouseToCursor();
                _lastPointer = input.PointerPosition;
                _cursorUV = new Vector2(Mathf.Clamp01(_cursorUV.x), Mathf.Clamp01(_cursorUV.y));
                if (input.InteractPressed) Activate();
            }
            _cursor.anchoredPosition = _cursorUV * BigSize;

            _hover = null; float best = 26f;
            foreach (var icon in MinimapIcon.All)
            {
                var (img, label) = Get(_bigPool, icon, _bigIcons, 30, true);
                bool show = icon.Visible && (icon.kind == MapIconKind.Messenger || map.IsRevealed(icon.transform.position, 0.3f));
                img.gameObject.SetActive(show);
                if (!show) continue;
                Vector2 p = P(icon.transform.position);
                img.rectTransform.anchoredPosition = p; Style(img, icon);
                float d = Vector2.Distance(p, _cursorUV * BigSize);
                if (icon.CanTravel && d < best) { best = d; _hover = icon; }
            }
            _bigMarker.gameObject.SetActive(map.Marker.HasValue);
            if (map.Marker.HasValue) _bigMarker.anchoredPosition = P(map.Marker.Value);
            bool canTravel = _hover != null && ChallengeManager.Instance != null && ChallengeManager.Instance.Active == null;
            _info.text = canTravel ? $"Voyager vers : {_hover.label}  [E]" : "Poser un marqueur ici  [E]";
        }

        Vector2 _lastPointer;

        void MouseToCursor()
        {
            var input = InputReader.Instance;
            if (input == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_bigMap, input.PointerPosition, null, out var local))
                _cursorUV = new Vector2(local.x / BigSize + _bigMap.pivot.x, local.y / BigSize + _bigMap.pivot.y);
        }

        void Activate()
        {
            var map = Map; if (map == null) return;
            if (_hover != null && ChallengeManager.Instance != null && ChallengeManager.Instance.Active == null) { StartCoroutine(Travel(_hover)); return; }
            map.SetMarker(map.UVToWorld(_cursorUV));
        }

        /// <summary>Voyage rapide : fondu au parchemin, déplacement, retour à l'exploration.</summary>
        public IEnumerator Travel(MinimapIcon icon)
        {
            var map = Map; if (map == null || map.Player == null) yield break;
            Close();
            GameState.Lock();
            UIAudio.Play(UIAudio.Cue.Whoosh);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.35f) { _fade.color = new Color(0.93f, 0.87f, 0.74f, t); yield return null; }
            var cc = map.Player.GetComponent<CharacterController>();
            var motor = map.Player.GetComponent<PlayerMotor>();
            if (motor != null) motor.enabled = false;
            if (cc != null) cc.enabled = false;
            var tp = icon.travelPoint != null ? icon.travelPoint : icon.transform;
            map.Player.SetPositionAndRotation(tp.position + Vector3.up * 0.05f, tp.rotation);
            if (cc != null) cc.enabled = true;
            if (motor != null) motor.enabled = true;
            yield return null; yield return null;
            for (float t = 0; t < 0.4f; t += Time.unscaledDeltaTime) yield return null; // la caméra se pose
            for (float t = 1; t > 0; t -= Time.unscaledDeltaTime / 0.5f) { _fade.color = new Color(0.93f, 0.87f, 0.74f, t); yield return null; }
            _fade.color = new Color(0.93f, 0.87f, 0.74f, 0f);
            GameState.Unlock();
            DialogueView.Instance?.Say("", icon.label, 2.5f);
        }

        // ================================================================== pictogrammes
        (Image, Text) Get(Dictionary<MinimapIcon, (Image, Text)> pool, MinimapIcon icon, RectTransform parent, float size, bool withLabel)
        {
            if (pool.TryGetValue(icon, out var e) && e.Item1 != null) return e;
            var img = UIFactory.Image(parent, "Icon_" + icon.name, SpriteFor(icon), Color.white);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = parent == _bigIcons ? Vector2.zero : new Vector2(0.5f, 0.5f);
            img.rectTransform.sizeDelta = new Vector2(size, size);
            img.preserveAspect = true;
            Text label = null;
            if (withLabel && !string.IsNullOrEmpty(icon.label) && icon.kind != MapIconKind.Messenger)
            {
                label = UIFactory.Label(img.rectTransform, "Label", icon.label, 19, UIFactory.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UIFactory.Place(label.rectTransform, new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(260, 26));
            }
            pool[icon] = (img, label);
            return (img, label);
        }

        Sprite SpriteFor(MinimapIcon icon)
        {
            if (config == null) return UIFactory.Dot;
            return icon.kind switch
            {
                MapIconKind.Mosque => config.minaret,
                MapIconKind.QuestGiver => config.fez,
                MapIconKind.Door => config.arch,
                MapIconKind.Challenge => UIFactory.Theme != null ? UIFactory.Theme.star : config.dot,
                MapIconKind.Messenger => config.fez,
                _ => config.dot,
            };
        }

        static void Style(Image img, MinimapIcon icon)
        {
            Color c = new(0.23f, 0.14f, 0.08f, 1f);
            if (icon.kind == MapIconKind.Challenge)
                c = icon.ChallengeStateNow switch
                {
                    ChallengeState.Completed => new Color(0.31f, 0.49f, 0.29f, 1f),
                    ChallengeState.Available => Color.Lerp(new Color(0.78f, 0.58f, 0.18f, 1f), new Color(1f, 0.8f, 0.35f, 1f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f)),
                    ChallengeState.InProgress => new Color(0.62f, 0.17f, 0.09f, 1f),
                    _ => new Color(0.54f, 0.5f, 0.44f, 0.8f),
                };
            else if (icon.kind == MapIconKind.Messenger) c = new Color(0.25f, 0.35f, 0.55f, 1f);
            else if (icon.kind == MapIconKind.QuestGiver) c = new Color(0.62f, 0.17f, 0.09f, 1f);
            img.color = c;
        }

        // pour les tests
        internal int VisibleCornerIcons => _cornerPool.Values.Count(v => v.Item1 != null && v.Item1.gameObject.activeSelf);
        internal int VisibleBigIcons => _bigPool.Values.Count(v => v.Item1 != null && v.Item1.gameObject.activeSelf);
    }
}
