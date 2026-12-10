using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Menu (Échap) : reprendre, la carte des Portes, le plan du lieu, le carnet, et les options d'accessibilité
    /// (volume général, sous-titres, chemin doré), quitter. Le jeu est en pause pendant le menu.
    /// [↑][↓] choisir, [←][→] régler, [E] valider ; souris : clic.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public static PauseMenu Instance { get; private set; }
        public bool IsOpen { get; private set; }

        CanvasGroup _group;
        RectTransform _root;
        readonly List<(Text label, Func<string> text, Action activate, Action<int> adjust)> _items = new();
        int _cursor;
        bool _confirmReset;   // « Recommencer le voyage » demande une seconde validation
        float _lastNav;

        public void Build(RectTransform canvas)
        {
            Instance = this;
            _root = UIFactory.Stretch(UIFactory.Rect("PauseMenu", canvas));
            _group = _root.gameObject.AddComponent<CanvasGroup>(); _group.alpha = 0;
            var dim = UIFactory.Image(_root, "Dim", UIFactory.Theme != null ? UIFactory.Theme.vignette : null, new Color(0.04f, 0.03f, 0.02f, 0.75f));
            UIFactory.Stretch(dim.rectTransform);
            var page = UIFactory.Place(UIFactory.Rect("Page", _root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 820));
            var bg = UIFactory.Image(page, "Parchment", UIFactory.Theme != null ? UIFactory.Theme.parchment : null, Color.white);
            UIFactory.Stretch(bg.rectTransform, -24);
            var list = UIFactory.Place(UIFactory.Rect("List", page), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 740));
            UIFactory.VStack(list, 0, 30, 20, 6, TextAnchor.UpperCenter);
            var title = UIFactory.Label(list, "Title", "Les Portes de Tunisie", 50, UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Layout(title, -1, 64);
            var ar = UIFactory.Label(list, "Ar", ArabicText.Fix("أبواب تونس"), 34, UIFactory.InkSoft, TextAnchor.MiddleCenter); ar.font = UIFactory.Arabic;
            UIFactory.Layout(ar, -1, 44);
            UIFactory.Divider(list, 300);

            var s = SaveSystem.Data.settings;
            Add(list, () => "Reprendre le voyage", Close, null);
            Add(list, () => "La carte des Portes", () => { Close(); WorldMapView.Instance?.Open(); }, null);
            Add(list, () => "Plan de la médina", () => { Close(); MinimapView.Instance?.Open(); }, null);
            Add(list, () => "Carnet de voyage", () => { Close(); FindAnyObjectByType<JournalView>()?.Open(); }, null);
            Add(list, () => $"Volume général :  ◄  {Mathf.RoundToInt(s.masterVolume * 100)} %  ►", null, d => { s.masterVolume = Mathf.Clamp01(s.masterVolume + d * 0.1f); AudioListener.volume = s.masterVolume; UIAudio.Play(UIAudio.Cue.Tick); });
            Add(list, () => $"Paroles d'ambiance :  {(s.subtitles ? "affichées" : "masquées")}", () => { s.subtitles = !s.subtitles; }, d => { s.subtitles = !s.subtitles; });
            Add(list, () => $"Chemin doré :  {(s.goldenPath ? "affiché" : "masqué")}", () => { s.goldenPath = !s.goldenPath; }, d => { s.goldenPath = !s.goldenPath; });
            Add(list, () => _confirmReset ? "Tout effacer et recommencer ?  [E] confirmer" : "Recommencer le voyage", RestartJourney, null);
            Add(list, () => "Quitter le jeu", Quit, null);
            var help = UIFactory.Label(list, "Help", "[↑] [↓] Choisir   ·   [←] [→] Régler   ·   [E] Valider   ·   Échap : reprendre", 19, UIFactory.InkSoft, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Layout(help, -1, 40);
            _root.gameObject.SetActive(false);
            AudioListener.volume = s.masterVolume;
        }

        void Add(RectTransform list, Func<string> text, Action activate, Action<int> adjust)
        {
            int index = _items.Count;
            var row = UIFactory.Rect("Item_" + index, list);
            var img = row.gameObject.AddComponent<Image>(); img.color = new Color(0, 0, 0, 0);
            UIFactory.Layout(img, -1, 62);
            var b = row.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            var nav = b.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; b.navigation = nav;
            b.onClick.AddListener(() => { _cursor = index; Press(); });
            var label = UIFactory.Label(row, "Label", text(), 32, UIFactory.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Stretch(label.rectTransform);
            _items.Add((label, text, activate, adjust));
        }

        void Press()
        {
            var it = _items[_cursor];
            UIAudio.Play(UIAudio.Cue.Select);
            if (it.activate != null) it.activate();
            else it.adjust?.Invoke(1);
            SaveSystem.Save();
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < _items.Count; i++)
            {
                _items[i].label.text = _items[i].text();
                _items[i].label.color = i == _cursor ? UIFactory.Accent : UIFactory.Ink;
                _items[i].label.fontSize = i == _cursor ? 34 : 31;
            }
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true; GameState.Lock();
            Time.timeScale = 0f;
            _cursor = 0; _confirmReset = false; Refresh();
            _root.gameObject.SetActive(true); _group.alpha = 1;
            UIAudio.Play(UIAudio.Cue.PageOpen);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false; GameState.Unlock();
            Time.timeScale = 1f;
            _root.gameObject.SetActive(false);
            SaveSystem.Save();
            UIAudio.Play(UIAudio.Cue.PageClose);
        }

        /// <summary>
        /// Recommencer depuis le début : toute la progression est effacée (défis, découvertes, clés, souvenirs, chapitres),
        /// seuls les réglages (volume, sous-titres, chemin doré) sont gardés ; le voyage reprend dans la médina.
        /// </summary>
        void RestartJourney()
        {
            if (!_confirmReset) { _confirmReset = true; return; }
            _confirmReset = false;
            var reglages = SaveSystem.Data.settings;
            Close();
            SaveSystem.DeleteSave();
            SaveSystem.Data.settings = reglages;
            SaveSystem.Save();
            GameState.ResetLocks();
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(FirstScene);
        }
        public const string FirstScene = "Ouverture";   // nouvelle partie : l'ouverture, puis la médina

        void Quit()
        {
            Close();
            MinimapSystem.Instance?.SaveFog();
            SaveSystem.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }

        bool AnyOtherScreen() =>
            (DialogueView.Instance != null && DialogueView.Instance.IsOpen) || (InscriptionView.Instance != null && InscriptionView.Instance.IsOpen) ||
            (WorldMapView.Instance != null && WorldMapView.Instance.IsOpen) || (MinimapView.Instance != null && MinimapView.Instance.IsOpen) ||
            (FindAnyObjectByType<JournalView>() is { IsOpen: true }) || (ChallengeManager.Instance != null && ChallengeManager.Instance.Active != null);

        void Update()
        {
            var input = InputReader.Instance;
            if (input == null) return;
            if (!IsOpen)
            {
                if (input.CancelPressed && !GameState.GameplayLocked && !GameState.ChangedThisFrame && !AnyOtherScreen()) Open();
                return;
            }
            if (input.CancelPressed && !GameState.ChangedThisFrame) { Close(); return; }
            Vector2 mv = input.Move;
            if (mv.sqrMagnitude < 0.04f) _lastNav = 0f;
            if (mv.sqrMagnitude > 0.25f && Time.unscaledTime - _lastNav > 0.2f)
            {
                _lastNav = Time.unscaledTime;
                if (Mathf.Abs(mv.y) >= Mathf.Abs(mv.x)) { _confirmReset = false; _cursor = (_cursor + (mv.y > 0 ? _items.Count - 1 : 1)) % _items.Count; UIAudio.Play(UIAudio.Cue.Select); }
                else _items[_cursor].adjust?.Invoke(mv.x > 0 ? 1 : -1);
                Refresh();
            }
            if (input.InteractPressed) Press();
        }

        void OnDestroy() { if (IsOpen) Time.timeScale = 1f; if (Instance == this) Instance = null; }
    }
}
