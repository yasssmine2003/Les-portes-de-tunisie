using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Passage d'un lieu à l'autre : fondu vers le parchemin, une phrase en français et en arabe (pas de barre de chargement),
    /// chargement asynchrone en mode Single (l'ancienne scène, son joueur, sa caméra et ses systèmes sont déchargés : aucun doublon),
    /// puis fondu retour. Survit au changement de scène le temps du voyage.
    /// La progression vit dans SaveSystem (statique) : elle traverse le chargement sans rien faire de plus.
    /// Un point d'arrivée nommé (<see cref="PendingArrival"/>) dit à la scène suivante où poser le voyageur (voir ArrivalPoint).
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        public static bool Loading { get; private set; }
        /// <summary>Identifiant du point d'arrivée demandé par le dernier voyage (consommé par ArrivalPoint).</summary>
        public static string PendingArrival { get; private set; }
        /// <summary>Fin du fondu retour (les cinématiques d'arrivée attendent que le voile se lève).</summary>
        public static event Action Arrived;

        Image _veil; Text _fr, _ar; CanvasGroup _group;

        public static void Load(string scene, string phraseFr, string phraseAr, Color? veil = null) => Load(scene, phraseFr, phraseAr, null, veil, null);

        /// <summary>Voyage vers une scène. <paramref name="onFailed"/> est appelé si la scène est introuvable ou ne se charge pas :
        /// le voile se relève sur l'ancienne scène, qui reste jouable.</summary>
        public static void Load(string scene, string phraseFr, string phraseAr, string arrivalId, Color? veil, Action<string> onFailed)
        {
            if (Loading) return;
            var go = new GameObject("~SceneLoader");
            DontDestroyOnLoad(go);
            var l = go.AddComponent<SceneLoader>();
            l.Build(veil ?? new Color(0.95f, 0.92f, 0.85f, 1f));
            l.StartCoroutine(l.Run(scene, phraseFr, phraseAr, arrivalId, onFailed));
        }

        /// <summary>Lit et efface le point d'arrivée demandé, s'il correspond.</summary>
        public static bool ConsumeArrival(string id)
        {
            if (string.IsNullOrEmpty(id) || PendingArrival != id) return false;
            PendingArrival = null;
            return true;
        }

        void Build(Color veil)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 1000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            var rt = (RectTransform)transform;
            _group = gameObject.AddComponent<CanvasGroup>(); _group.alpha = 0;
            _veil = UIFactory.Image(rt, "Veil", null, veil);
            _veil.color = veil;
            UIFactory.Stretch(_veil.rectTransform, -10);
            _fr = UIFactory.Label(rt, "Fr", "", 44, UIFactory.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UIFactory.Place(_fr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1500, 80));
            _ar = UIFactory.Label(rt, "Ar", "", 40, UIFactory.InkSoft, TextAnchor.MiddleCenter);
            _ar.font = UIFactory.Arabic;
            UIFactory.Place(_ar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1500, 70));
        }

        IEnumerator Run(string scene, string fr, string ar, string arrivalId, Action<string> onFailed)
        {
            Loading = true;
            _fr.text = fr; _ar.text = ArabicText.Fix(ar);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.8f) { _group.alpha = t; yield return null; }
            _group.alpha = 1;
            float shown = Time.unscaledTime;

            string error = null;
            AsyncOperation op = null;
            if (string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene))
                error = $"La scène « {scene} » est absente des Build Settings.";
            else
            {
                PendingArrival = arrivalId;
                try { op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single); }
                catch (Exception e) { error = e.Message; }
                if (op == null && error == null) error = $"Le chargement de « {scene} » n'a pas pu démarrer.";
                if (op != null) op.allowSceneActivation = false;
            }

            if (error != null)
            {
                PendingArrival = null;
                Debug.LogError($"[SceneLoader] Voyage impossible : {error}");
                _fr.text = "Le chemin est barré pour l'instant…"; _ar.text = "";
                for (float t = 0; t < 1.6f; t += Time.unscaledDeltaTime) yield return null;
                for (float t = 1; t > 0; t -= Time.unscaledDeltaTime / 0.6f) { _group.alpha = t; yield return null; }
                Loading = false;
                onFailed?.Invoke(error);
                Destroy(gameObject);
                yield break;
            }

            while (op.progress < 0.9f) yield return null;
            // les écrans de l'ancienne scène (et leurs verrous) disparaissent avec elle : on remet les verrous à zéro
            // juste avant l'activation, pour que la nouvelle scène puisse poser les siens dès son Start
            GameState.ResetLocks();
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            while (Time.unscaledTime - shown < 2.5f) yield return null; // le temps de lire la phrase
            for (float t = 1; t > 0; t -= Time.unscaledDeltaTime / 1.0f) { _group.alpha = t; yield return null; }
            Loading = false;
            Arrived?.Invoke();
            Destroy(gameObject);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Loading = false; PendingArrival = null; Arrived = null; }
    }
}
