using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Le Carnet de voyage (touche J) : quatre onglets sur le même parchemin.
    /// Découvertes (inscriptions, architecture), Défis (état, étoiles, meilleur temps),
    /// Cartes Patrimoine (collection) et Fragments de porte (motifs de clous).
    /// [←][→] ou clic : changer d'onglet · [↑][↓] ou clic : parcourir · [J] / Échap : refermer.
    /// </summary>
    public class JournalView : MonoBehaviour
    {
        public bool IsOpen { get; private set; }
        public int Tab { get; private set; }
        static readonly string[] TabNames = { "Découvertes", "Défis", "Cartes Patrimoine", "Clé & fragments" };

        CanvasGroup _group;
        RectTransform _page, _list, _detail, _generic;
        DiscoveryCard _card;
        Text _empty, _count;
        readonly List<(Button button, Text label, Image bg)> _rows = new();
        readonly List<Action> _fills = new();
        readonly List<Text> _tabs = new();
        int _selected;
        float _lastNav;

        // détail générique (défis, cartes, fragments)
        Text _gCategory, _gTitle, _gTitleAr, _gBody, _gFoot;
        Image _gIllustration;
        RectTransform _gStars, _gPatternHolder;
        readonly List<Image> _gStarImages = new();

        public void Build(RectTransform canvas)
        {
            var root = UIFactory.Stretch(UIFactory.Rect("JournalView", canvas));
            _group = root.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0;
            var dim = UIFactory.Image(root, "Dim", UIFactory.Theme != null ? UIFactory.Theme.vignette : null, new Color(0.05f, 0.03f, 0.02f, 0.66f));
            UIFactory.Stretch(dim.rectTransform);

            _page = UIFactory.Place(UIFactory.Rect("Page", root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1560, 900));
            var bg = UIFactory.Image(_page, "Parchment", UIFactory.Theme != null ? UIFactory.Theme.parchment : null, Color.white);
            UIFactory.Stretch(bg.rectTransform, -40);

            var title = UIFactory.Label(_page, "Title", "Carnet de voyage", 58, UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -62), new Vector2(1000, 70));

            // onglets
            var tabs = UIFactory.Place(UIFactory.Rect("Tabs", _page), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -128), new Vector2(1200, 40));
            for (int i = 0; i < TabNames.Length; i++)
            {
                int index = i;
                var t = UIFactory.Label(tabs, "Tab_" + i, TabNames[i], 26, UIFactory.InkSoft, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UIFactory.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1.5f) * 290, 0), new Vector2(280, 40));
                t.raycastTarget = true;
                var b = t.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
                var nav = b.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; b.navigation = nav;
                b.onClick.AddListener(() => { SetTab(index); UIAudio.Play(UIAudio.Cue.Select); });
                _tabs.Add(t);
            }
            _count = UIFactory.Label(_page, "Subtitle", "", 22, UIFactory.Accent, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(_count.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -166), new Vector2(1000, 30));
            var div = UIFactory.Divider(_page, 420);
            UIFactory.Place(div.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -194), new Vector2(420, 28));

            // colonne de gauche : entrées
            _list = UIFactory.Place(UIFactory.Rect("List", _page), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120, -236), new Vector2(430, 560));
            var lv = UIFactory.VStack(_list, 0, 0, 0, 6, TextAnchor.UpperLeft);
            lv.childForceExpandWidth = true;
            var rule = UIFactory.Image(_page, "Rule", null, new Color(0.35f, 0.24f, 0.13f, 0.35f));
            UIFactory.Place(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(585, -236), new Vector2(2, 560));

            // colonne de droite : découverte sélectionnée
            _detail = UIFactory.Place(UIFactory.Rect("Detail", _page), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(625, -222), new Vector2(820, 600));
            UIFactory.VStack(_detail, 0, 0, 0, 8);
            _card = DiscoveryCard.Build(_detail, 820, 0.84f);

            BuildGenericDetail();

            _empty = UIFactory.Label(_page, "Empty", "", 30, UIFactory.InkSoft, TextAnchor.MiddleCenter, true);
            UIFactory.Place(_empty.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(1100, 300));

            var footer = UIFactory.Label(_page, "Footer", "[J] Refermer le carnet   ·   [←] [→] Onglets   ·   [↑] [↓] Parcourir", 24, UIFactory.InkSoft, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(1100, 40));
            root.gameObject.SetActive(false);
        }

        void BuildGenericDetail()
        {
            _generic = UIFactory.Place(UIFactory.Rect("GenericDetail", _page), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(625, -222), new Vector2(820, 600));
            UIFactory.VStack(_generic, 0, 0, 0, 10);
            _gCategory = UIFactory.Label(_generic, "Category", "", 21, UIFactory.Accent, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            _gTitle = UIFactory.Label(_generic, "Title", "", 46, UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            _gTitleAr = UIFactory.Label(_generic, "TitleAr", "", 34, UIFactory.InkSoft, TextAnchor.MiddleCenter);
            _gTitleAr.font = UIFactory.Arabic;
            UIFactory.Divider(_generic, 320);

            _gStars = UIFactory.Rect("Stars", _generic);
            UIFactory.Layout(_gStars, -1, 56);
            for (int i = 0; i < 3; i++)
            {
                var s = UIFactory.Image(_gStars, "Star" + i, UIFactory.Theme != null ? UIFactory.Theme.star : null, UIFactory.Gold);
                UIFactory.Place(s.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 62, 0), new Vector2(50, 50));
                _gStarImages.Add(s);
            }
            _gIllustration = UIFactory.Image(_generic, "Illustration", null, Color.white);
            _gIllustration.preserveAspect = true;
            UIFactory.Layout(_gIllustration, -1, 230);
            _gPatternHolder = UIFactory.Rect("PatternHolder", _generic);
            UIFactory.Layout(_gPatternHolder, -1, 250);
            _gBody = UIFactory.Label(_generic, "Body", "", 27, UIFactory.Ink, TextAnchor.UpperCenter, false, FontStyle.Bold);
            _gFoot = UIFactory.Label(_generic, "Foot", "", 24, UIFactory.InkSoft, TextAnchor.UpperCenter, true, FontStyle.Bold);
        }

        void Update()
        {
            var input = InputReader.Instance;
            if (input == null) return;
            bool otherScreen = (InscriptionView.Instance != null && InscriptionView.Instance.IsOpen) || (DialogueView.Instance != null && DialogueView.Instance.IsOpen);
            if (!IsOpen)
            {
                if (input.JournalPressed && !otherScreen && !GameState.GameplayLocked) Open();
                return;
            }
            if (input.JournalPressed || input.CancelPressed) { Close(); return; }
            Vector2 mv = input.Move;
            if (Time.unscaledTime - _lastNav < 0.22f) return;
            if (Mathf.Abs(mv.x) > 0.6f && Mathf.Abs(mv.x) > Mathf.Abs(mv.y))
            {
                _lastNav = Time.unscaledTime;
                int t = Tab;
                do t = (t + (mv.x > 0 ? 1 : TabNames.Length - 1)) % TabNames.Length; while (!_tabs[t].gameObject.activeSelf && t != Tab);
                SetTab(t);
                UIAudio.Play(UIAudio.Cue.Select);
            }
            else if (Mathf.Abs(mv.y) > 0.5f && _rows.Count > 0)
            {
                _lastNav = Time.unscaledTime;
                Select(Mathf.Clamp(_selected + (mv.y > 0 ? -1 : 1), 0, _rows.Count - 1));
            }
        }

        /// <summary>Onglets selon la région : la médina (quatre onglets) ou une région à souvenirs (Découvertes, Souvenirs, Objets précieux).</summary>
        void AppliquerRegion()
        {
            var reg = JournalRegion.Instance;
            int[] visibles = reg != null ? new[] { 0, 1, 3 } : new[] { 0, 1, 2, 3 };
            for (int i = 0; i < _tabs.Count; i++)
            {
                int k = System.Array.IndexOf(visibles, i);
                _tabs[i].gameObject.SetActive(k >= 0);
                _tabs[i].text = reg != null && i == 1 ? reg.memoryTabName : reg != null && i == 3 ? "Objets précieux" : TabNames[i];
                if (k >= 0) _tabs[i].rectTransform.anchoredPosition = new Vector2((k - (visibles.Length - 1) / 2f) * 290, 0);
            }
            if (!_tabs[Tab].gameObject.activeSelf) Tab = 0;
        }

        public void Open()
        {
            IsOpen = true;
            AppliquerRegion();
            GameState.Lock();
            SetTab(Tab);
            _group.gameObject.SetActive(true);
            UIAudio.Play(UIAudio.Cue.PageOpen);
            StopAllCoroutines(); StartCoroutine(Fade(1f));
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            GameState.Unlock();
            UIAudio.Play(UIAudio.Cue.PageClose);
            StopAllCoroutines(); StartCoroutine(Fade(0f));
        }

        public void SetTab(int tab)
        {
            Tab = Mathf.Clamp(tab, 0, TabNames.Length - 1);
            for (int i = 0; i < _tabs.Count; i++)
            {
                _tabs[i].color = i == Tab ? UIFactory.Accent : UIFactory.InkSoft;
                _tabs[i].fontSize = i == Tab ? 29 : 25;
            }
            Refresh();
        }

        // ---------------------------------------------------------------- contenu des onglets
        void Refresh()
        {
            foreach (var r in _rows) Destroy(r.button.gameObject);
            _rows.Clear(); _fills.Clear();
            var cm = ChallengeManager.Instance;
            switch (Tab)
            {
                case 0:
                {
                    var reg = JournalRegion.Instance;
                    var entries = DiscoveryJournal.Instance != null ? DiscoveryJournal.Instance.Entries.Where(e => reg == null || e.category != reg.memoryCategory).ToList() : new List<DiscoveryData>();
                    string titre = reg != null ? reg.regionTitle : "MÉDINA DE TUNIS";
                    _count.text = entries.Count == 0 ? titre : $"{titre}   ·   {entries.Count} découverte{(entries.Count > 1 ? "s" : "")}";
                    foreach (var e in entries) { var d = e; AddRow(d.category, d.title, () => _card.Fill(d)); }
                    _empty.text = reg != null ? reg.discoveriesEmpty : "Vos découvertes apparaîtront ici.\nApprochez-vous des portes, des inscriptions\net des objets de la médina, puis appuyez sur [E].";
                    break;
                }
                case 1 when JournalRegion.Instance != null:
                {
                    // les souvenirs de la région, dans l'ordre où ils ont été vécus ; ceux à venir ne sont pas dévoilés
                    var reg = JournalRegion.Instance;
                    var souv = DiscoveryJournal.Instance != null ? DiscoveryJournal.Instance.Entries.Where(e => e.category == reg.memoryCategory).ToList() : new List<DiscoveryData>();
                    int reste = Mathf.Max(0, reg.memoryTotal - souv.Count);
                    _count.text = $"{reg.memoryTitle}   ·   {souv.Count} / {reg.memoryTotal}" + (reste > 0 ? $"   ·   {reste} encore à vivre" : "   ·   complète");
                    for (int i = 0; i < souv.Count; i++) { var d = souv[i]; int n = i + 1; AddRow($"Souvenir {n}", d.title, () => FillMemory(d, n)); }
                    _empty.text = reg.memoriesEmpty;
                    break;
                }
                case 1:
                {
                    var list = cm != null ? cm.Ordered.ToList() : new List<ChallengeData>();
                    _count.text = cm == null ? "" : $"DÉFIS RÉUSSIS  {cm.CompletedCount} / {list.Count}   ·   ÉTOILES  {cm.TotalStars} / {list.Count * 3}";
                    foreach (var c in list)
                    {
                        var ch = c; var st = cm.State(ch);
                        string state = st switch { ChallengeState.Completed => $"Réussi  ·  {cm.Stars(ch)}/3", ChallengeState.Available => "Disponible", ChallengeState.InProgress => "En cours", _ => "Verrouillé" };
                        AddRow(state, ch.titleFr, () => FillChallenge(ch), st == ChallengeState.Locked);
                    }
                    _empty.text = "Aucun défi dans cette région pour l'instant.";
                    break;
                }
                case 2:
                {
                    var cards = cm != null ? cm.cardCatalogue.Where(c => c != null).ToList() : new List<HeritageCardData>();
                    _count.text = $"CARTES PATRIMOINE  {cards.Count(c => cm.HasCard(c))} / {cards.Count}";
                    foreach (var c in cards)
                    {
                        var hc = c; bool owned = cm.HasCard(hc);
                        AddRow(owned ? hc.region : "À découvrir", owned ? hc.titleFr : "Carte encore cachée", () => FillCard(hc, owned), !owned);
                    }
                    _empty.text = "Chaque défi réussi vous offre une carte patrimoine.";
                    break;
                }
                default:
                {
                    // les objets précieux d'abord (la clé de Sidi Bou Saïd) : ils suivent le voyageur d'un chapitre à l'autre
                    foreach (var it in KeyItemData.All.Where(i => i != null && i.Owned)) { var item = it; AddRow(item.category, item.nameFr, () => FillItem(item)); }
                    var frags = cm != null ? cm.RegionFragments.ToList() : new List<DoorPatternData>();
                    _count.text = frags.Count > 0 ? $"FRAGMENTS DE PORTE  {frags.Count(f => cm.HasFragment(f))} / {frags.Count}" : "OBJETS PRÉCIEUX";
                    foreach (var f in frags)
                    {
                        var p = f; bool owned = cm.HasFragment(p);
                        AddRow(owned ? $"{p.studs.Count} clous" : "Fragment manquant", owned ? p.nameFr : "Motif inconnu", () => FillFragment(p, owned), !owned);
                    }
                    _empty.text = JournalRegion.Instance != null ? JournalRegion.Instance.itemsEmpty : "Les fragments de porte se gagnent en réussissant les défis.";
                    break;
                }
            }
            bool any = _rows.Count > 0;
            _empty.gameObject.SetActive(!any);
            _list.gameObject.SetActive(any);
            _detail.gameObject.SetActive(any && Tab == 0);
            _generic.gameObject.SetActive(any && Tab != 0);
            if (any) Select(Tab == 0 ? _rows.Count - 1 : 0);
        }

        void AddRow(string category, string title, Action fill, bool dimmed = false)
        {
            int index = _rows.Count;
            var row = UIFactory.Rect($"Entry_{index}", _list);
            var img = row.gameObject.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0);
            var btn = row.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            var nav = btn.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; btn.navigation = nav;
            btn.onClick.AddListener(() => { Select(index); UIAudio.Play(UIAudio.Cue.Select); });
            UIFactory.Layout(img, -1, 62);
            var label = UIFactory.Label(row, "Label", "", 27, dimmed ? UIFactory.InkSoft : UIFactory.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UIFactory.Stretch(label.rectTransform); label.rectTransform.offsetMin = new Vector2(22, 0);
            label.text = $"<size=18><color=#7f2b1a>{(category ?? "").ToUpperInvariant()}</color></size>\n{title}";
            label.lineSpacing = 0.9f;
            _rows.Add((btn, label, img));
            _fills.Add(fill);
        }

        void Select(int i)
        {
            if (i < 0 || i >= _rows.Count) return;
            _selected = i;
            for (int k = 0; k < _rows.Count; k++)
                _rows[k].bg.color = k == i ? (UIFactory.Theme != null ? UIFactory.Theme.highlight : new Color(0.6f, 0.4f, 0.2f, 0.18f)) : new Color(0, 0, 0, 0);
            _fills[i]?.Invoke();
        }

        void ClearGeneric()
        {
            foreach (Transform c in _gPatternHolder) Destroy(c.gameObject);
            _gIllustration.gameObject.SetActive(false);
            _gPatternHolder.gameObject.SetActive(false);
            _gStars.gameObject.SetActive(false);
            _gTitleAr.text = ""; _gFoot.text = "";
        }

        void FillChallenge(ChallengeData c)
        {
            ClearGeneric();
            var cm = ChallengeManager.Instance; var r = cm.Record(c); var st = cm.State(c);
            _gCategory.text = c.location.ToUpperInvariant();
            _gTitle.text = c.titleFr;
            _gTitleAr.text = ArabicText.Fix(c.titleAr);
            _gStars.gameObject.SetActive(true);
            for (int i = 0; i < 3; i++) _gStarImages[i].color = i < r.stars ? UIFactory.Gold : new Color(0.4f, 0.3f, 0.2f, 0.22f);
            _gBody.text = st == ChallengeState.Locked ? "Le Bey ne vous a pas encore confié ce défi." : c.description;
            if (r.stars > 0)
            {
                int m = Mathf.FloorToInt(r.bestTime / 60f), s = Mathf.FloorToInt(r.bestTime % 60f);
                _gFoot.text = $"Meilleur temps {m}:{s:00}   ·   temps de référence {Mathf.FloorToInt(c.referenceTime / 60f)}:{Mathf.FloorToInt(c.referenceTime % 60f):00}\nRécompense : {(c.fragment != null ? "fragment « " + c.fragment.nameFr + " »" : "—")}";
            }
            else if (st == ChallengeState.Available) _gFoot.text = $"Où : {c.location}   ·   [H] le chat de la médina vous y conduit";
        }

        void FillCard(HeritageCardData c, bool owned)
        {
            ClearGeneric();
            _gCategory.text = owned ? c.region.ToUpperInvariant() : "CARTE PATRIMOINE";
            _gTitle.text = owned ? c.titleFr : "Carte encore cachée";
            _gTitleAr.text = owned ? ArabicText.Fix(c.titleAr) : "";
            if (c.illustration != null)
            {
                _gIllustration.gameObject.SetActive(true);
                _gIllustration.sprite = c.illustration;
                _gIllustration.color = owned ? Color.white : new Color(0.3f, 0.22f, 0.14f, 0.18f);
            }
            _gBody.text = owned ? c.history : "Réussissez un défi de la médina pour la découvrir.";
            _gFoot.text = owned && !string.IsNullOrWhiteSpace(c.secret) ? c.secret : "";
        }

        void FillMemory(DiscoveryData d, int n)
        {
            ClearGeneric();
            var reg = JournalRegion.Instance;
            _gCategory.text = $"{(reg != null ? reg.memoryCategory : "Souvenir").ToUpperInvariant()}   ·   {n}";
            _gTitle.text = d.title;
            _gTitleAr.text = "";
            _gBody.text = d.narrative;
            _gFoot.text = string.IsNullOrWhiteSpace(d.historicalNote) ? "" : d.historicalNote;
        }

        void FillItem(KeyItemData it)
        {
            ClearGeneric();
            _gCategory.text = (it.category ?? "OBJET PRÉCIEUX").ToUpperInvariant();
            _gTitle.text = it.nameFr;
            _gTitleAr.text = ArabicText.Fix(it.nameAr ?? "");
            if (it.illustration != null)
            {
                _gIllustration.gameObject.SetActive(true);
                _gIllustration.sprite = it.illustration;
                _gIllustration.color = Color.white;
                _gIllustration.preserveAspect = true;
            }
            _gBody.text = it.description;
            _gFoot.text = it.historyNote;
        }

        void FillFragment(DoorPatternData p, bool owned)
        {
            ClearGeneric();
            _gCategory.text = "FRAGMENT DE PORTE  ·  MSAMER";
            _gTitle.text = owned ? p.nameFr : "Motif inconnu";
            _gTitleAr.text = owned ? ArabicText.Fix(p.nameAr) : "";
            _gPatternHolder.gameObject.SetActive(true);
            var prev = PatternPreview.Build(_gPatternHolder, p, 240, owned ? new Color(0.13f, 0.08f, 0.05f, 0.97f) : new Color(0.3f, 0.22f, 0.14f, 0.16f));
            prev.Root.anchorMin = prev.Root.anchorMax = new Vector2(0.5f, 0.5f);
            prev.Root.anchoredPosition = Vector2.zero;
            _gBody.text = owned ? p.meaning : "Ce motif de clous rejoindra la porte de Sidi Bou Saïd.";
            _gFoot.text = owned ? $"{p.studs.Count} clous de fer forgé, posés un à un." : "";
        }

        IEnumerator Fade(float target)
        {
            float start = _group.alpha, t = 0;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.35f;
                _group.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0, 1, t));
                _page.localScale = Vector3.one * Mathf.Lerp(0.97f, 1f, _group.alpha);
                yield return null;
            }
            if (target <= 0f) _group.gameObject.SetActive(false);
        }
    }
}
