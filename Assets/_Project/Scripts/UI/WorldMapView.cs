using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// « La carte des Portes » ([M], ou menu Échap) : carte ancienne de la Tunisie sur parchemin, qui se déroule à l'ouverture.
    /// Les lieux sont placés à leurs coordonnées réelles ; Tunis, Carthage et Sidi Bou Saïd, trop proches à l'échelle du pays,
    /// sont dans un encart du golfe de Tunis. Trois états : verrouillé (silhouette grise, sceau de cire), disponible
    /// (lueur pulsante), terminé (couleur, étoiles). Fiche du lieu au survol ou à la sélection ; voyage rapide.
    /// Quand tous les fragments de la médina sont réunis, une ligne d'encre se dessine de Tunis à Sidi Bou Saïd et le sceau se brise.
    /// </summary>
    public class WorldMapView : MonoBehaviour
    {
        public static WorldMapView Instance { get; private set; }
        public bool IsOpen { get; private set; }
        public bool Revealing { get; private set; }
        public MapConfig config;

        RectTransform _root, _page, _country, _inset, _card, _lineRoot;
        CanvasGroup _group;
        Image _cardIllustration, _rollTop, _rollBottom;
        Text _cardName, _cardAr, _cardState, _cardTagline, _cardList, _cardAction, _banner;
        readonly List<Marker> _markers = new();
        int _selected;
        float _lastNav;
        bool _pendingAuto;

        class Marker
        {
            public LocationData loc;
            public RectTransform root;
            public Image icon, halo, seal;
            public Text label, stars;
        }

        const float PageW = 1720, PageH = 980;

        public void Build(RectTransform canvas)
        {
            Instance = this;
            _root = UIFactory.Stretch(UIFactory.Rect("WorldMap", canvas));
            _group = _root.gameObject.AddComponent<CanvasGroup>(); _group.alpha = 0;
            var dim = UIFactory.Image(_root, "Dim", UIFactory.Theme != null ? UIFactory.Theme.vignette : null, new Color(0.04f, 0.03f, 0.02f, 0.72f));
            UIFactory.Stretch(dim.rectTransform);

            _page = UIFactory.Place(UIFactory.Rect("Page", _root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PageW, PageH));
            _page.gameObject.AddComponent<RectMask2D>();
            var content = UIFactory.Place(UIFactory.Rect("Content", _page), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PageW, PageH));
            var bg = UIFactory.Image(content, "Parchment", UIFactory.Theme != null ? UIFactory.Theme.parchment : null, Color.white);
            UIFactory.Stretch(bg.rectTransform, -24);

            var title = UIFactory.Label(content, "Title", "La carte des Portes", 56, UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(60, -40), new Vector2(900, 66));
            var ar = UIFactory.Label(content, "TitleAr", ArabicText.Fix("خريطة الأبواب"), 34, UIFactory.InkSoft, TextAnchor.MiddleCenter);
            ar.font = UIFactory.Arabic;
            UIFactory.Place(ar.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(60, -104), new Vector2(600, 44));

            // carte du pays (à gauche) et encart du golfe de Tunis (au centre)
            _country = MapImage(content, "Country", config != null ? config.countryMap : null, new Vector2(-560, -10), 900f);
            // cadre de l'encart : une image sœur placée AVANT la carte (un enfant serait dessiné par-dessus)
            var insetFrame = UIFactory.Image(content, "GulfInsetFrame", null, new Color(0.3f, 0.2f, 0.1f, 0.85f));
            _inset = MapImage(content, "GulfInset", config != null ? config.gulfMap : null, new Vector2(40, 60), 560f);
            UIFactory.Place(insetFrame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), _inset.anchoredPosition, _inset.sizeDelta + new Vector2(10, 10));
            var insetTitle = UIFactory.Label(_inset, "Cartouche", "Le golfe de Tunis", 26, UIFactory.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UIFactory.Place(insetTitle.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(400, 34));
            DrawInsetLocator(content);
            _lineRoot = UIFactory.Stretch(UIFactory.Rect("InkLine", _inset));

            // fiche du lieu (à droite)
            _card = UIFactory.Place(UIFactory.Rect("Card", content), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-70, -30), new Vector2(470, 800));
            UIFactory.VStack(_card, 10, 0, 0, 10, TextAnchor.UpperCenter);
            _cardIllustration = UIFactory.Image(_card, "Illustration", null, Color.white);
            _cardIllustration.preserveAspect = true; UIFactory.Layout(_cardIllustration, -1, 250);
            _cardName = UIFactory.Label(_card, "Name", "", 44, UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold); UIFactory.Layout(_cardName, -1, 56);
            _cardAr = UIFactory.Label(_card, "NameAr", "", 32, UIFactory.InkSoft, TextAnchor.MiddleCenter); _cardAr.font = UIFactory.Arabic; UIFactory.Layout(_cardAr, -1, 44);
            _cardState = UIFactory.Label(_card, "State", "", 22, UIFactory.Accent, TextAnchor.MiddleCenter, false, FontStyle.Bold); UIFactory.Layout(_cardState, -1, 30);
            UIFactory.Divider(_card, 280);
            _cardTagline = UIFactory.Label(_card, "Tagline", "", 26, UIFactory.Ink, TextAnchor.UpperCenter, true, FontStyle.Bold);
            _cardList = UIFactory.Label(_card, "Challenges", "", 22, UIFactory.Ink, TextAnchor.UpperLeft, false, FontStyle.Bold);
            _cardAction = UIFactory.Label(_card, "Action", "", 24, UIFactory.Accent, TextAnchor.MiddleCenter, false, FontStyle.Bold); UIFactory.Layout(_cardAction, -1, 60);

            _banner = UIFactory.Label(content, "Banner", "", 30, UIFactory.Accent, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UIFactory.Place(_banner.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(40, 120), new Vector2(760, 90));
            var help = UIFactory.Label(content, "Help", "[←] [→] Lieux   ·   [E] / clic : voyager   ·   [M] / Échap : refermer", 21, UIFactory.InkSoft, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(help.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(40, 46), new Vector2(900, 30));

            // rouleaux du parchemin (haut et bas), qui suivent l'ouverture
            _rollTop = UIFactory.Image(_root, "RollTop", null, new Color(0.42f, 0.29f, 0.16f, 1f));
            _rollBottom = UIFactory.Image(_root, "RollBottom", null, new Color(0.42f, 0.29f, 0.16f, 1f));
            foreach (var r in new[] { _rollTop, _rollBottom }) { r.rectTransform.anchorMin = r.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); r.rectTransform.sizeDelta = new Vector2(PageW + 60, 34); }

            BuildMarkers();
            _root.gameObject.SetActive(false);
            GameEvents.FragmentEarned += OnFragment;
        }

        void OnDestroy() { GameEvents.FragmentEarned -= OnFragment; if (Instance == this) Instance = null; }

        RectTransform MapImage(RectTransform parent, string name, Sprite sprite, Vector2 pos, float height)
        {
            float aspect = sprite != null ? sprite.rect.width / sprite.rect.height : 0.55f;
            var img = UIFactory.Image(parent, name, sprite, sprite != null ? Color.white : new Color(0.8f, 0.72f, 0.56f, 0.6f));
            UIFactory.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(height * aspect, height));
            if (name == "GulfInset") img.rectTransform.sizeDelta = new Vector2(height, height / aspect);
            return img.rectTransform;
        }

        /// <summary>Petit cadre sur la carte du pays montrant la zone de l'encart, relié à l'encart par un trait d'encre.</summary>
        void DrawInsetLocator(RectTransform content)
        {
            if (config == null) return;
            var cb = config.countryBounds; var gb = config.gulfBounds;
            Vector2 a = MapConfig.Project(cb, gb.y, gb.x), b = MapConfig.Project(cb, gb.y + gb.height, gb.x + gb.width);
            var box = UIFactory.Rect("InsetLocator", _country);
            box.anchorMin = a; box.anchorMax = b; box.offsetMin = new Vector2(-3, -3); box.offsetMax = new Vector2(3, 3);
            foreach (var (n, amin, amax) in new[] { ("T", new Vector2(0, 1), new Vector2(1, 1)), ("B", new Vector2(0, 0), new Vector2(1, 0)), ("L", new Vector2(0, 0), new Vector2(0, 1)), ("R", new Vector2(1, 0), new Vector2(1, 1)) })
            {
                var e = UIFactory.Image(box, n, null, new Color(0.62f, 0.17f, 0.09f, 0.9f));
                e.rectTransform.anchorMin = amin; e.rectTransform.anchorMax = amax;
                e.rectTransform.sizeDelta = new Vector2(n == "L" || n == "R" ? 2 : 0, n == "T" || n == "B" ? 2 : 0);
            }
            var tunis = UIFactory.Label(box, "Tunis", "Tunis", 20, UIFactory.Ink, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UIFactory.Place(tunis.rectTransform, new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(120, 24));
        }

        // ================================================================== repères
        void BuildMarkers()
        {
            if (config == null) return;
            for (int i = 0; i < config.locations.Count; i++)
            {
                var loc = config.locations[i];
                if (loc == null) continue;
                int index = _markers.Count;
                var parent = loc.inGulfInset ? _inset : _country;
                var bounds = loc.inGulfInset ? config.gulfBounds : config.countryBounds;
                var m = new Marker { loc = loc };
                m.root = UIFactory.Rect("Loc_" + loc.id, parent);
                m.root.anchorMin = m.root.anchorMax = MapConfig.Project(bounds, loc.latitude, loc.longitude);
                m.root.sizeDelta = new Vector2(56, 56);
                m.halo = UIFactory.Image(m.root, "Halo", UIFactory.Dot, new Color(1f, 0.8f, 0.4f, 0f));
                UIFactory.Stretch(m.halo.rectTransform, -18);
                var hit = m.root.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
                m.icon = UIFactory.Image(m.root, "Icon", config.arch, Color.white);
                UIFactory.Stretch(m.icon.rectTransform, 6); m.icon.preserveAspect = true;
                m.seal = UIFactory.Image(m.root, "Seal", config.seal, Color.white);
                UIFactory.Place(m.seal.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-6, 8), new Vector2(34, 34));
                m.label = UIFactory.Label(m.root, "Name", loc.nameFr, 21, UIFactory.Ink, TextAnchor.UpperCenter, false, FontStyle.Bold);
                UIFactory.Place(m.label.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(220, 26));
                m.stars = UIFactory.Label(m.root, "Stars", "", 18, UIFactory.Accent, TextAnchor.UpperCenter, false, FontStyle.Bold);
                UIFactory.Place(m.stars.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(160, 22));
                var b = m.root.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
                var nav = b.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; b.navigation = nav;
                b.onClick.AddListener(() => { if (_selected == index) Activate(); else Select(index); });
                var trig = m.root.gameObject.AddComponent<EventTrigger>();
                var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ => Select(index));
                trig.triggers.Add(enter);
                _markers.Add(m);
            }
        }

        void RefreshMarkers()
        {
            foreach (var m in _markers)
            {
                var st = m.loc.State;
                bool locked = st == LocationState.Locked;
                m.icon.color = locked ? new Color(0.45f, 0.42f, 0.38f, m.loc.comingLater ? 0.45f : 0.7f) : st == LocationState.Completed ? new Color(0.22f, 0.36f, 0.6f, 1f) : new Color(0.62f, 0.17f, 0.09f, 1f);
                m.seal.gameObject.SetActive(locked);
                m.label.color = locked ? new Color(0.35f, 0.3f, 0.25f, m.loc.comingLater ? 0.55f : 0.85f) : UIFactory.Ink;
                m.label.text = m.loc.comingLater ? "" : m.loc.nameFr; // portes futures : silhouette seule, le nom apparaît dans la fiche
                int max = m.loc.challengeIds.Count * 3;
                m.stars.text = st == LocationState.Completed || (st == LocationState.Available && m.loc.Stars > 0) ? $"{m.loc.Stars} / {max} étoiles" : "";
            }
        }

        // ================================================================== ouverture
        void OnFragment(DoorPatternData p)
        {
            var cm = ChallengeManager.Instance;
            if (config != null && cm != null && cm.AllFragmentsCollected && !SaveSystem.HasFlag(config.revealFlag)) _pendingAuto = true;
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true; GameState.Lock();
            _root.gameObject.SetActive(true);
            RefreshMarkers();
            _banner.text = "";
            int current = _markers.FindIndex(m => m.loc.sceneName == SceneManager.GetActiveScene().name);
            Select(current >= 0 ? current : 0);
            StopAllCoroutines();
            StartCoroutine(Unroll(true));
        }

        public void Close()
        {
            if (!IsOpen || Revealing) return;
            IsOpen = false; GameState.Unlock();
            StopAllCoroutines();
            StartCoroutine(Unroll(false));
        }

        IEnumerator Unroll(bool open)
        {
            UIAudio.Play(open ? UIAudio.Cue.PageOpen : UIAudio.Cue.PageClose, open ? 0.85f : 1f);
            float from = open ? 40f : PageH, to = open ? PageH : 40f;
            float a0 = _group.alpha, a1 = open ? 1f : 0f;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / (open ? 0.75f : 0.45f))
            {
                float e = Mathf.SmoothStep(0, 1, t);
                float h = Mathf.Lerp(from, to, e);
                _page.sizeDelta = new Vector2(PageW, h);
                _rollTop.rectTransform.anchoredPosition = new Vector2(0, h / 2 + 8);
                _rollBottom.rectTransform.anchoredPosition = new Vector2(0, -h / 2 - 8);
                _group.alpha = Mathf.Lerp(a0, a1, open ? Mathf.Clamp01(t * 3f) : e);
                yield return null;
            }
            _page.sizeDelta = new Vector2(PageW, to);
            _rollTop.rectTransform.anchoredPosition = new Vector2(0, to / 2 + 8);
            _rollBottom.rectTransform.anchoredPosition = new Vector2(0, -to / 2 - 8);
            _group.alpha = a1;
            if (!open) { _root.gameObject.SetActive(false); yield break; }
            var cm = ChallengeManager.Instance;
            if (config != null && cm != null && cm.AllFragmentsCollected && !SaveSystem.HasFlag(config.revealFlag)) yield return Reveal();
        }

        // ================================================================== révélation : Tunis → Sidi Bou Saïd
        IEnumerator Reveal()
        {
            Revealing = true; _pendingAuto = false;
            var from = _markers.FirstOrDefault(m => m.loc == config.fromLocation);
            var to = _markers.FirstOrDefault(m => m.loc == config.revealedLocation);
            if (from == null || to == null) { Revealing = false; yield break; }
            Select(_markers.IndexOf(from));
            _banner.text = "Les fragments de la médina sont réunis…";
            yield return Wait(1.0f);

            // une ligne d'encre se dessine, point après point, en arc au-dessus du golfe
            Vector2 size = _inset.rect.size;
            Vector2 p0 = from.root.anchorMin * size, p2 = to.root.anchorMin * size;
            Vector2 mid = (p0 + p2) / 2, normal = new Vector2(-(p2 - p0).y, (p2 - p0).x).normalized;
            Vector2 p1 = mid + normal * (p2 - p0).magnitude * 0.35f;
            int n = 70;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                Vector2 p = (1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * p1 + t * t * p2;
                var dot = UIFactory.Image(_lineRoot, "Ink", UIFactory.Dot, new Color(0.18f, 0.1f, 0.06f, 0.92f));
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = Vector2.zero;
                dot.rectTransform.anchoredPosition = p;
                float w = 6.5f + Mathf.Sin(t * Mathf.PI) * 3f + Random.Range(-0.8f, 0.8f);
                dot.rectTransform.sizeDelta = new Vector2(w, w);
                if (i % 6 == 0) UIAudio.Play(UIAudio.Cue.Select, 0.7f + t * 0.4f);
                yield return Wait(0.026f);
            }
            yield return Wait(0.3f);

            // le sceau tremble… puis se brise en deux
            Select(_markers.IndexOf(to));
            var seal = to.seal.rectTransform;
            Vector2 sp = seal.anchoredPosition;
            for (float t = 0; t < 0.7f; t += Time.unscaledDeltaTime) { seal.anchoredPosition = sp + Random.insideUnitCircle * 3f * (t / 0.7f); yield return null; }
            seal.anchoredPosition = sp;
            UIAudio.Play(UIAudio.Cue.SoftError, 1.4f);
            to.seal.gameObject.SetActive(false);
            var halves = new List<Image>();
            for (int k = 0; k < 2; k++)
            {
                var h = UIFactory.Image(to.root, "SealHalf", config.seal, Color.white);
                h.type = Image.Type.Filled; h.fillMethod = Image.FillMethod.Horizontal; h.fillOrigin = k; h.fillAmount = 0.5f;
                UIFactory.Place(h.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), sp, new Vector2(34, 34));
                halves.Add(h);
            }
            for (int s = 0; s < 18; s++)
            {
                var sp2 = UIFactory.Image(to.root, "Spark", UIFactory.Dot, new Color(1f, 0.82f, 0.45f, 0.95f));
                UIFactory.Place(sp2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * Random.Range(5f, 11f));
                StartCoroutine(Fly(sp2, Random.insideUnitCircle.normalized * Random.Range(40f, 90f)));
            }
            UIAudio.Play(UIAudio.Cue.Success);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.9f)
            {
                for (int k = 0; k < 2; k++)
                {
                    float dir = k == 0 ? -1 : 1;
                    halves[k].rectTransform.anchoredPosition = sp + new Vector2(dir * 26f * t, -50f * t * t);
                    halves[k].rectTransform.localRotation = Quaternion.Euler(0, 0, -dir * 40f * t);
                    halves[k].color = new Color(1, 1, 1, 1 - t);
                }
                yield return null;
            }
            foreach (var h in halves) Destroy(h.gameObject);

            var cm = ChallengeManager.Instance;
            if (cm != null) cm.SetFlag(config.revealFlag);
            else { SaveSystem.AddUnique(SaveSystem.Data.flags, config.revealFlag); SaveSystem.Save(); }
            RefreshMarkers();
            Fill(to.loc);
            _banner.text = "La Porte de la Mer vous appelle : à Bab el Bhar, le chemin s'ouvre vers Sidi Bou Saïd.";
            yield return Wait(0.6f);
            Revealing = false;
        }

        IEnumerator Fly(Image img, Vector2 v)
        {
            var r = img.rectTransform; Vector2 p0 = r.anchoredPosition;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.8f)
            {
                r.anchoredPosition = p0 + v * t + Vector2.down * 30f * t * t;
                img.color = new Color(1f, 0.82f, 0.45f, 0.95f * (1 - t));
                yield return null;
            }
            Destroy(img.gameObject);
        }

        // ================================================================== fiche et navigation
        void Select(int i)
        {
            if (i < 0 || i >= _markers.Count) return;
            if (i != _selected) UIAudio.Play(UIAudio.Cue.Select);
            _selected = i;
            Fill(_markers[i].loc);
        }

        void Fill(LocationData loc)
        {
            var st = loc.State;
            bool here = loc.sceneName == SceneManager.GetActiveScene().name;
            _cardIllustration.sprite = loc.illustration;
            _cardIllustration.color = loc.illustration == null ? new Color(0, 0, 0, 0) : st == LocationState.Locked ? new Color(0.3f, 0.25f, 0.2f, 0.35f) : Color.white;
            _cardName.text = loc.comingLater ? "Une porte encore close" : loc.nameFr;
            _cardAr.text = loc.comingLater ? "" : ArabicText.Fix(loc.nameAr);
            _cardState.text = st switch
            {
                LocationState.Completed => $"TERMINÉ   ·   {loc.Stars} / {loc.challengeIds.Count * 3} ÉTOILES",
                LocationState.Available => loc.challengeIds.Count > 0 ? $"DISPONIBLE   ·   {Mathf.RoundToInt(loc.Progress * 100)} %" : "DISPONIBLE",
                _ => loc.comingLater ? "UNE AUTRE PORTE, PLUS TARD…" : "SCELLÉ",
            };
            _cardTagline.text = loc.comingLater ? $"{loc.nameFr}. {loc.tagline}" : loc.tagline;
            var cm = ChallengeManager.Instance;
            var lines = new List<string>();
            foreach (var id in loc.challengeIds)
            {
                var data = cm != null ? cm.challenges.FirstOrDefault(c => c != null && c.id == id) : null;
                var rec = SaveSystem.Data.challenges.FirstOrDefault(c => c.id == id);
                bool done = rec != null && rec.stars > 0;
                lines.Add($"{(done ? "<color=#4f7d4a>●</color>" : "<color=#8a8070>○</color>")}  {(data != null ? data.titleFr : id)}{(done ? $"  <color=#7f2b1a>({rec.stars}/3)</color>" : "")}");
            }
            if (loc == config.revealedLocation && st != LocationState.Locked) lines.Add("<i>Ses défis vous attendent derrière la Porte de la Mer.</i>");
            _cardList.text = string.Join("\n", lines);
            _cardAction.text = st == LocationState.Locked ? "" :
                here ? "[E] Retourner à l'entrée de la médina" :
                string.IsNullOrEmpty(loc.sceneName) || !Application.CanStreamedLevelBeLoaded(loc.sceneName) || NeedsDoor(loc) ? "Le chemin passe par Bab el Bhar, la Porte de la Mer, au bout de la ruelle de l'est." :
                $"[E] Voyager vers {loc.nameFr}";
            for (int k = 0; k < _markers.Count; k++) _markers[k].root.localScale = Vector3.one * (k == _selected ? 1.18f : 1f);
        }

        /// <summary>Le lieu révélé (Sidi Bou Saïd) ne s'atteint par la carte qu'après avoir franchi Bab el Bhar une première fois.</summary>
        bool NeedsDoor(LocationData loc) => config != null && loc == config.revealedLocation && !SaveSystem.HasFlag(TravelDoor.BabElBharCrossed)
                                            && loc.sceneName != SceneManager.GetActiveScene().name;

        void Activate()
        {
            if (Revealing || _selected < 0 || _selected >= _markers.Count) return;
            var loc = _markers[_selected].loc;
            if (loc.State == LocationState.Locked) { UIAudio.Play(UIAudio.Cue.SoftError, 1.2f); return; }
            if (ChallengeManager.Instance != null && ChallengeManager.Instance.Active != null) { _banner.text = "Terminez d'abord le défi en cours."; return; }
            if (loc.sceneName == SceneManager.GetActiveScene().name)
            {
                var entrance = MinimapIcon.All.FirstOrDefault(i => i != null && i.kind == MapIconKind.QuestGiver && i.CanTravel);
                Close();
                if (entrance != null && MinimapView.Instance != null) MinimapView.Instance.StartCoroutine(MinimapView.Instance.Travel(entrance));
                return;
            }
            if (NeedsDoor(loc))
            {
                // le premier voyage se fait à pied, par la porte : la carte ne sert de raccourci qu'ensuite
                _banner.text = "La première fois, on passe par Bab el Bhar : la Porte de la Mer, au bout de la ruelle de l'est.";
                UIAudio.Play(UIAudio.Cue.SoftError, 1.1f);
                return;
            }
            if (!string.IsNullOrEmpty(loc.sceneName) && Application.CanStreamedLevelBeLoaded(loc.sceneName))
            {
                Close();
                SceneLoader.Load(loc.sceneName, "Chaque porte ouvre sur un autre temps.", "كل باب يفتح على زمن آخر");
            }
            else UIAudio.Play(UIAudio.Cue.SoftError, 1.1f);
        }

        void Update()
        {
            var input = InputReader.Instance;
            if (input == null) return;
            if (config == null && !IsOpen) return;   // scène sans carte des portes (le Sahara a sa propre carte, touche M)
            bool otherScreen = (DialogueView.Instance != null && DialogueView.Instance.IsOpen) || (InscriptionView.Instance != null && InscriptionView.Instance.IsOpen);
            if (!IsOpen)
            {
                bool rewardBusy = RewardFX.Instance != null && RewardFX.Instance.Busy;
                // la clé de Sidi Bou Saïd est présentée d'abord ; la carte révèle ensuite le chemin
                if (_pendingAuto && !GameState.GameplayLocked && !otherScreen && !rewardBusy && !KeyRewardSequence.Blocking && !GameState.ChangedThisFrame) { Open(); return; }
                if (input.MapPressed && !GameState.GameplayLocked && !otherScreen) Open();
                return;
            }
            if (Revealing) return;
            if (input.MapPressed || (input.CancelPressed && !GameState.ChangedThisFrame)) { Close(); return; }
            float x = input.Move.x;
            if (Mathf.Abs(x) < 0.2f) _lastNav = 0f;
            if (Mathf.Abs(x) > 0.5f && Time.unscaledTime - _lastNav > 0.22f)
            {
                _lastNav = Time.unscaledTime;
                Select((_selected + (x > 0 ? 1 : _markers.Count - 1)) % Mathf.Max(1, _markers.Count));
            }
            if (input.InteractPressed) Activate();
            // lueur des lieux disponibles
            foreach (var m in _markers)
            {
                bool avail = m.loc.State == LocationState.Available;
                float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
                m.halo.color = new Color(1f, 0.8f, 0.4f, avail ? 0.25f + 0.35f * p : 0f);
                m.halo.rectTransform.localScale = Vector3.one * (avail ? 1f + 0.15f * p : 1f);
            }
        }

        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }

        // pour les tests
        internal LocationState StateOf(string id) => _markers.First(m => m.loc.id == id).loc.State;
        internal void TestSelect(string id) => Select(_markers.FindIndex(m => m.loc.id == id));
        internal void TestActivate() => Activate();
        internal string BannerText => _banner != null ? _banner.text : "";
        internal string ActionText => _cardAction != null ? _cardAction.text : "";
    }
}
