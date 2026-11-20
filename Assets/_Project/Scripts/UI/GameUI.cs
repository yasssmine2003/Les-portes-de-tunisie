using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PortesDeTunisie
{
    /// <summary>
    /// Builds the whole game interface at runtime from a <see cref="UITheme"/>:
    /// contextual prompt, inscription card, travel journal, notifications and controls hint, plus (Phase 1)
    /// dialogue / subtitles, the « Mémoire de la Médina » gauge and the reward effects.
    /// Drop one GameUI in any scene of any region to get the same interface.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        /// <summary>Racine du canvas : les écrans de défis y construisent leur interface.</summary>
        public static RectTransform CanvasRoot { get; private set; }

        public UITheme theme;
        [Tooltip("Phase 2 : lieux, cartes et pictogrammes (carte des Portes, plan du lieu).")]
        public MapConfig maps;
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
            CanvasRoot = rt;

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }
            gameObject.AddComponent<UIAudio>();
            gameObject.AddComponent<MemoryGaugeView>().Build(rt);
            gameObject.AddComponent<InteractionPromptView>().Build(rt);
            if (showControlsHint) gameObject.AddComponent<ControlsHintView>().Build(rt);
            gameObject.AddComponent<DialogueView>().Build(rt);
            gameObject.AddComponent<ToastView>().Build(rt);
            gameObject.AddComponent<JournalView>().Build(rt);
            gameObject.AddComponent<InscriptionView>().Build(rt);
            // Phase 2 : plan du lieu (médaillon + vue agrandie), carte des Portes, menu
            var mini = gameObject.AddComponent<MinimapView>(); mini.config = maps; mini.Build(rt);
            var world = gameObject.AddComponent<WorldMapView>(); world.config = maps; world.Build(rt);
            gameObject.AddComponent<PauseMenu>().Build(rt);
            gameObject.AddComponent<RewardFX>().Build(rt);
        }
    }
}
