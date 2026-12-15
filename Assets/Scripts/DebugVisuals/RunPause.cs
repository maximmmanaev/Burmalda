using Burmalda.Core;
using Burmalda.DebugVisuals.HudDesign;
using Burmalda.Movement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Burmalda.DebugVisuals
{
    internal sealed class RunPause
    {
        private readonly RectTransform _button;
        private readonly GameObject _shade;
        private readonly Button _resume;
        private readonly GridTraceInputController _input;

        public RunPause(Transform canvas, GridTraceInputController input)
        {
            _input = input;
            var plate = HudUiPrimitives.EmberPanel(canvas, "Pause");
            _button = plate.rectTransform;
            _button.anchorMin = _button.anchorMax = _button.pivot = new Vector2(1,1);
            _button.sizeDelta = new Vector2(132,132);
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            button.onClick.AddListener(() => Toggle(true));
            foreach (int side in new[] { -1, 1 })
            {
                var bar = HudUiPrimitives.CreateRect(_button, "Bar");
                bar.anchoredPosition = new Vector2(side * 18, 0);
                bar.sizeDelta = new Vector2(15,54);
                bar.gameObject.AddComponent<Image>().color = new Color32(255,215,132,255);
            }

            var shade = HudUiPrimitives.CreateRect(canvas, "Pause shade");
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            _shade = shade.gameObject;
            _shade.AddComponent<Image>().color = new Color(.035f, .017f, .074f, .93f);
            var title = HudUiPrimitives.CreateLabel(shade, "Paused", GameText.Choose("Paused","Пауза"),
                90, new Color32(255,227,169,255), true, TextAnchor.MiddleCenter);
            title.rectTransform.sizeDelta = new Vector2(850, 150);
            title.rectTransform.anchoredPosition = new Vector2(0,200);
            _resume = Action(shade, GameText.Choose("Resume", "Продолжить"), 0, true);
            _resume.onClick.AddListener(() => Toggle(false));
#if !BURMALDA_CRAZYGAMES_BASIC
            var debug = Action(shade, "Debug HUD", -205, false);
            debug.onClick.AddListener(() => SetDebug(! _showDebug));
            SetDebug(false);
#endif
            _shade.SetActive(false);
        }

#if !BURMALDA_CRAZYGAMES_BASIC
        private bool _showDebug;
        private void SetDebug(bool active)
        {
            _showDebug = active;
            SetVisible<RunHudTogglePanel>(active);
            SetVisible<CameraAnchorDebugPanel>(active);
            SetVisible<TrapDensityDebugPanel>(active);
            SetVisible<EconomyDebugPanel>(active);
            SetVisible<RestartButton>(active);
        }

        private static void SetVisible<T>(bool active) where T : MonoBehaviour
        {
            var host = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
            if (host != null) host.gameObject.SetActive(active);
        }
#endif

        private static Button Action(Transform parent, string label, float y, bool primary)
        {
            var plate = HudUiPrimitives.EmberPanel(parent, label, primary);
            plate.rectTransform.sizeDelta = new Vector2(570,152);
            plate.rectTransform.anchoredPosition = new Vector2(0,y);
            var text = HudUiPrimitives.CreateLabel(plate.transform, "Label", label, 51,
                primary ? new Color32(59,28,21,255) : new Color32(255,220,150,255), true, TextAnchor.MiddleCenter);
            text.rectTransform.sizeDelta = plate.rectTransform.sizeDelta;
            var action = plate.gameObject.AddComponent<Button>();
            action.targetGraphic = plate;
            return action;
        }

        public bool Contains(Vector2 screen) => _button.gameObject.activeInHierarchy
            && RectTransformUtility.RectangleContainsScreenPoint(_button, screen);

        public void Update(float top)
        {
            _button.anchoredPosition = new Vector2(-24, -top-170);
            _button.gameObject.SetActive(_input.IsAlive && !GameplayGate.IsBlocked && Time.timeScale > 0);
            _resume.interactable = GameplayGate.CanEnter;
            var keys = Keyboard.current;
            if (keys != null && (keys.escapeKey.wasPressedThisFrame || keys.pKey.wasPressedThisFrame))
                Toggle(!GameplayGate.ManualPause);
        }

        private void Toggle(bool pause)
        {
            if (!GameplayGate.CanEnter || (pause && (!_input.IsAlive || GameplayGate.IsBlocked || Time.timeScale <= 0))) return;
            GameplayGate.SetManualPause(pause);
            _shade.SetActive(pause);
        }
    }
}
