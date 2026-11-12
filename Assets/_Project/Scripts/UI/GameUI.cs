using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Builds the whole game interface at runtime from a <see cref="UITheme"/>:
    /// contextual prompt, inscription card, discovery journal, notifications and controls hint.
    /// Drop one GameUI in any scene of any region to get the same interface.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        public UITheme theme;
        public bool showControlsHint = true;

        void Awake()
        {
            UIFactory.Theme = theme;
            var canvasGo = new GameObject("GameUI_Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.layer = 5;
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var rt = (RectTransform)canvasGo.transform;

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }
            gameObject.AddComponent<UIAudio>();
            gameObject.AddComponent<InteractionPromptView>().Build(rt);
            if (showControlsHint) gameObject.AddComponent<ControlsHintView>().Build(rt);
            gameObject.AddComponent<ToastView>().Build(rt);
            gameObject.AddComponent<JournalView>().Build(rt);
            gameObject.AddComponent<InscriptionView>().Build(rt);
        }
    }
}
