using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Base de toutes les mécaniques de défi. La station (ChallengeStation) gère l'artisan, la caméra et les dialogues ;
    /// le runner ne s'occupe que du jeu lui-même : étapes, erreurs, indices et réussite.
    /// Commun à tous les défis : [H] indice (le chat), Échap pour quitter sans pénalité, indice proposé
    /// automatiquement après plusieurs erreurs, petit bandeau avec le titre et le temps.
    /// </summary>
    public abstract class ChallengeRunner : MonoBehaviour
    {
        public ChallengeData data;
        [Tooltip("Plan rapproché pendant le défi.")]
        public CinemachineCamera closeUp;
        [Tooltip("Points vers lesquels le chat se dirige pour montrer un indice (enfants nommés).")]
        public Transform hintTargets;
        [Tooltip("Où jaillissent les étincelles dorées à la réussite.")]
        public Transform burstPoint;
        [Header("Voix des indices (par défaut : le chat de la médina)")]
        [Tooltip("Nom affiché avec le texte des indices (vide = narration).")]
        public string hintSpeaker = "";
        [TextArea(1, 3)] public string helpOfferLine = "Le chat de la médina vous observe en clignant des yeux. Il a peut-être une idée… [H]";
        [TextArea(1, 2)] public string noMoreHintLine = "Le chat bâille. Il n'a rien de plus à vous montrer ici.";
        public string hudHintOffer = "Le chat a une idée   ·   appuyez sur [H]";

        public bool IsRunning { get; private set; }
        /// <summary>true : le joueur se déplace librement pendant le défi (poursuite du messager) ; la station rend la main.</summary>
        public virtual bool PlayerMovesDuringChallenge => false;
        public int Stage { get; private set; }
        int _stageHintLevel, _hintStageSeen = -1;
        /// <summary>Étape dont on donne les indices (par défaut l'étape en cours). Un défi peut la calculer d'après son état.</summary>
        protected virtual int HintStage => Stage;

        /// <summary>Les indices repartent du niveau 1 quand l'étape dont on parle change (ex. on défait un anneau juste).</summary>
        int SyncHintStage()
        {
            int stage = HintStage;
            if (stage != _hintStageSeen) { if (_hintStageSeen >= 0) _stageHintLevel = 0; _hintStageSeen = stage; }
            return stage;
        }
        Action<bool> _onEnd;
        protected ChallengeHud Hud;

        /// <summary>Appelé par la station : démarre la mécanique. <paramref name="onEnd"/> reçoit true en cas de réussite.</summary>
        public void Run(Action<bool> onEnd)
        {
            _onEnd = onEnd;
            IsRunning = true; Stage = 0; _stageHintLevel = 0; _hintStageSeen = -1;
            if (GameUI.CanvasRoot != null) Hud = ChallengeHud.Build(GameUI.CanvasRoot, data, hudHintOffer);
            OnBegin();
        }

        protected abstract void OnBegin();
        /// <summary>Nettoyage (interface, objets temporaires). Appelé en fin de défi, réussi ou non.</summary>
        protected abstract void OnEnd();
        /// <summary>Réaction visuelle à un indice (ex. faire briller un élément au niveau 3).</summary>
        protected virtual void OnHint(int level, ChallengeHint hint) { }

        protected void NextStage() { Stage++; _stageHintLevel = 0; if (Hud != null) Hud.SetHintOffer(false); }

        /// <summary>Erreur (jamais punitive). Après plusieurs erreurs, le chat propose son aide.</summary>
        protected void ReportFailure()
        {
            UIAudio.Play(UIAudio.Cue.SoftError);
            SyncHintStage();
            var cm = ChallengeManager.Instance;
            if (cm != null && cm.Fail() && _stageHintLevel < 3)
            {
                if (Hud != null) Hud.SetHintOffer(true);
                if (HintGuideCat.Instance != null) HintGuideCat.Instance.Meow();
                if (DialogueView.Instance != null) DialogueView.Instance.Say("", helpOfferLine, 4f);
            }
        }

        /// <summary>Donne l'indice suivant de l'étape en cours (1 oriente, 2 montre, 3 donne la solution).</summary>
        public void RequestHint()
        {
            if (!IsRunning || data == null) return;
            int stage = SyncHintStage();
            int level = Mathf.Min(3, _stageHintLevel + 1);
            var hint = data.Hint(stage, level);
            if (hint == null) { if (DialogueView.Instance != null) DialogueView.Instance.Say(hintSpeaker, noMoreHintLine, 3f); return; }
            _stageHintLevel = level;
            if (ChallengeManager.Instance != null) ChallengeManager.Instance.UseHint(level);
            if (Hud != null) { Hud.SetHintOffer(false); Hud.SetHintLevel(level); }
            var target = !string.IsNullOrEmpty(hint.target) && hintTargets != null ? hintTargets.Find(hint.target) : null;
            if (HintGuideCat.Instance != null) HintGuideCat.Instance.ShowHint(target);
            if (DialogueView.Instance != null) DialogueView.Instance.Say(hintSpeaker, hint.text, 7f);
            OnHint(level, hint);
        }

        protected void Succeed()
        {
            if (!IsRunning) return;
            RewardFX.BurstPosition = burstPoint != null ? burstPoint.position : transform.position + Vector3.up;
            Finish(true);
        }

        public void Abort() { if (IsRunning) Finish(false); }

        void Finish(bool success)
        {
            IsRunning = false;
            OnEnd();
            if (Hud != null) { Destroy(Hud.gameObject); Hud = null; }
            if (HintGuideCat.Instance != null) HintGuideCat.Instance.ReturnToPlayer();
            var cb = _onEnd; _onEnd = null;
            cb?.Invoke(success);
        }

        protected virtual void Update()
        {
            if (!IsRunning) return;
            var input = InputReader.Instance;
            if (input == null) return;
            if (DialogueView.Instance != null && DialogueView.Instance.IsOpen) return;
            if (input.HintPressed) RequestHint();
            else if (input.CancelPressed) Abort();
            if (Hud != null && ChallengeManager.Instance != null && data.showTimer) Hud.SetTime(ChallengeManager.Instance.Elapsed);
        }
    }

    /// <summary>Bandeau discret en haut de l'écran pendant un défi : titre, temps, rappel des touches.</summary>
    public class ChallengeHud : MonoBehaviour
    {
        Text _time, _keys;
        CanvasGroup _offer;
        float _pulse;

        public static ChallengeHud Build(RectTransform canvas, ChallengeData data, string offerText = null)
        {
            var root = UIFactory.Place(UIFactory.Rect("ChallengeHud", canvas), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(980, 96));
            var hud = root.gameObject.AddComponent<ChallengeHud>();
            var bg = UIFactory.Image(root, "Bg", UIFactory.Theme != null ? UIFactory.Theme.parchmentSmall : null, new Color(1, 1, 1, 0.95f));
            UIFactory.Stretch(bg.rectTransform);
            var title = UIFactory.Label(root, "Title", data != null ? data.titleFr : "", 30, UIFactory.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -12), new Vector2(640, 40));
            var place = UIFactory.Label(root, "Place", data != null ? data.location.ToUpperInvariant() : "", 18, UIFactory.Accent, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UIFactory.Place(place.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -52), new Vector2(640, 26));
            hud._time = UIFactory.Label(root, "Time", data != null && !data.showTimer ? "" : "0:00", 30, UIFactory.InkSoft, TextAnchor.MiddleRight, false, FontStyle.Bold);
            UIFactory.Place(hud._time.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-44, -12), new Vector2(200, 40));
            hud._keys = UIFactory.Label(root, "Keys", "[H] Indice   ·   [Échap] Quitter", 18, UIFactory.InkSoft, TextAnchor.MiddleRight, false, FontStyle.Bold);
            UIFactory.Place(hud._keys.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-44, -52), new Vector2(420, 26));

            var offer = UIFactory.Place(UIFactory.Rect("HintOffer", root), new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(560, 44));
            hud._offer = offer.gameObject.AddComponent<CanvasGroup>(); hud._offer.alpha = 0;
            var obg = UIFactory.Image(offer, "Bg", null, new Color(0.45f, 0.16f, 0.08f, 0.9f));
            UIFactory.Stretch(obg.rectTransform);
            var ol = UIFactory.Label(offer, "Text", string.IsNullOrEmpty(offerText) ? "Le chat a une idée   ·   appuyez sur [H]" : offerText, 22, new Color(1f, 0.93f, 0.8f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UIFactory.Stretch(ol.rectTransform);
            return hud;
        }

        public void SetTime(float s) => _time.text = $"{Mathf.FloorToInt(s / 60f)}:{Mathf.FloorToInt(s % 60f):00}";
        public void SetHintOffer(bool on) { _pulse = on ? 1f : 0f; if (!on) _offer.alpha = 0; }
        public void SetHintLevel(int level) => _keys.text = level >= 3 ? "Solution montrée   ·   [Échap] Quitter" : $"[H] Indice {level + 1}/3   ·   [Échap] Quitter";

        void Update()
        {
            if (_pulse > 0) _offer.alpha = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f);
        }
    }
}
