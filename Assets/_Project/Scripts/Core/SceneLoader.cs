using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Passage d'un lieu à l'autre : fondu vers le parchemin, une phrase en français et en arabe (pas de barre de chargement),
    /// chargement asynchrone, puis fondu retour. Survit au changement de scène le temps du voyage.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        public static bool Loading { get; private set; }
        Image _veil; Text _fr, _ar; CanvasGroup _group;

        public static void Load(string scene, string phraseFr, string phraseAr, Color? veil = null)
        {
            if (Loading) return;
            var go = new GameObject("~SceneLoader");
            DontDestroyOnLoad(go);
            var l = go.AddComponent<SceneLoader>();
            l.Build(veil ?? new Color(0.95f, 0.92f, 0.85f, 1f));
            l.StartCoroutine(l.Run(scene, phraseFr, phraseAr));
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

        IEnumerator Run(string scene, string fr, string ar)
        {
            Loading = true;
            _fr.text = fr; _ar.text = ArabicText.Fix(ar);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.8f) { _group.alpha = t; yield return null; }
            _group.alpha = 1;
            float shown = Time.unscaledTime;
            var op = SceneManager.LoadSceneAsync(scene);
            while (op != null && !op.isDone) yield return null;
            while (Time.unscaledTime - shown < 2.5f) yield return null; // le temps de lire la phrase
            for (float t = 1; t > 0; t -= Time.unscaledDeltaTime / 1.0f) { _group.alpha = t; yield return null; }
            Loading = false;
            Destroy(gameObject);
        }
    }
}
