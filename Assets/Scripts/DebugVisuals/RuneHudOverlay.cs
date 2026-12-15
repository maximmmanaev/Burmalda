using Burmalda.Core;
using System.Collections.Generic;
using Burmalda.Altar;
using Burmalda.Artifacts;
using Burmalda.Bootstrap;
using Burmalda.Currencies;
using Burmalda.Generation;
using Burmalda.Movement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Burmalda.DebugVisuals
{
    /// <summary>
    /// HUD Реликвий в забеге (PRD v10 §20.4, §12.2): иконки Рун у правого края экрана, вне зоны плит — тап по иконке
    /// активирует Руну (разовая способность; использованная гаснет, Морок и Ночь Чернобога показывают остаток времени), и
    /// серия чистого прохода — число сверху и затухающий след на пройденных плитах.
    /// Временный UI на примитивах; ничего не трогает в .unity/.prefab.
    /// </summary>
    public sealed class RuneHudOverlay : MonoBehaviour
    {
        private const float IconSize = 120f;
        private const float EdgeMargin = 16f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            var host = new GameObject(nameof(RuneHudOverlay));
            host.AddComponent<RuneHudOverlay>();
            DontDestroyOnLoad(host);
        }

        private sealed class Slot
        {
            public RelicDefinition Relic;
            public RawImage Image;
            public Text Timer;
        }

        private AltarController _altar;
        private CurrencyController _currency;
        private GridTraceInputController _input;
        private SegmentGenerationController _segments;
        private RectTransform _runeColumn;
        private TrailLight _trailLight;
        private RunPause _pause;
        private Canvas _canvas;
        private Text _caption;
        private int _lastCount;
        private float _hit;
        private AudioSource _chime;
        private Text _streakText;
        private readonly List<Slot> _slots = new List<Slot>();
        private RunRelicBuild _shownBuild;
        private int _shownRuneCount = -1;
        private RuneActions _actions;
        private object _actionsFor;

        private void Start()
        {
            EnsureEventSystemExists();
            BuildCanvas();
            // Нажатие на иконку Руны не должно двигать игрока и не считается тапом по плитам.
            GridTraceInputController.PointerBlocker = IsOverRuneIcon;
            _trailLight = new TrailLight(transform);
            _chime = gameObject.AddComponent<AudioSource>();
        }

        private void OnDestroy()
        {
            _trailLight?.Dispose();
            if (GridTraceInputController.PointerBlocker == IsOverRuneIcon)
                GridTraceInputController.PointerBlocker = null;
            if (_pause != null) GameplayGate.SetManualPause(false);
        }

        private bool IsOverRuneIcon(Vector2 screenPosition)
        {
            if (_pause != null && _pause.Contains(screenPosition)) return true;
            foreach (var slot in _slots)
                if (slot.Image != null && RectTransformUtility.RectangleContainsScreenPoint(slot.Image.rectTransform, screenPosition, null)) return true;
            return false;
        }

        private void Update()
        {
            if (_altar == null) _altar = FindFirstObjectByType<AltarController>();
            if (_currency == null) _currency = FindFirstObjectByType<CurrencyController>();
            if (_input == null) _input = FindFirstObjectByType<GridTraceInputController>();
            if (_segments == null) _segments = FindFirstObjectByType<SegmentGenerationController>();
            if (_input == null || _input.Trail == null) return;
            _pause ??= new RunPause(_canvas.transform, _input);
            float top = (Screen.height - Screen.safeArea.yMax) / _canvas.scaleFactor;
            _pause.Update(top);
            RefreshStreak(top);
            if (_altar == null || _altar.Effects == null || _runeColumn == null) return;

            var runes = _altar.Build.OfType(ArtifactCategory.Rune);
            if (!ReferenceEquals(_shownBuild, _altar.Build) || runes.Count != _shownRuneCount) RebuildSlots(runes);
            RefreshSlots();
        }

        private void RebuildSlots(IReadOnlyList<RelicDefinition> runes)
        {
            foreach (Transform child in _runeColumn) Destroy(child.gameObject);
            _slots.Clear();
            _shownBuild = _altar.Build;
            _shownRuneCount = runes.Count;
            for (var i = 0; i < runes.Count; i++)
            {
                var relic = runes[i];
                var rect = NewRect("Rune_" + relic.Id, _runeColumn, new Vector2(IconSize, IconSize), Vector2.zero);
                rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = new Vector2(1f, 0f);
                rect.anchoredPosition = new Vector2(-EdgeMargin, 320f + i * (IconSize + 14f));
                var image = rect.gameObject.AddComponent<RawImage>();
                image.texture = RelicIconPainter.IconFor(relic);
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                var captured = relic;
                button.onClick.AddListener(() => Activate(captured));
                var timer = AddText(rect, "", 40, Vector2.zero, IconSize, IconSize, Color.white);
                _slots.Add(new Slot { Relic = relic, Image = image, Timer = timer });
            }
        }

        private void Activate(RelicDefinition relic)
        {
            if (GameplayGate.IsBlocked || _input == null || !_input.IsAlive || _input.Grid == null || _input.Trail == null) return;
            if (_actions == null || !ReferenceEquals(_actionsFor, _altar.Effects) || !ReferenceEquals(_actionsForTrail, _input.Trail))
            {
                _actions = new RuneActions(_altar.Effects, _input.Grid, _input.Trail, row => _segments?.EnsureCoveredThrough(row));
                _actionsFor = _altar.Effects;
                _actionsForTrail = _input.Trail;
            }

            _actions.Activate(relic.Id);
        }

        private object _actionsForTrail;

        private void RefreshSlots()
        {
            foreach (var slot in _slots)
            {
                var usable = _altar.Effects.CanUseRune(slot.Relic.Id);
                slot.Image.color = usable ? Color.white : new Color(1f, 1f, 1f, 0.3f);
                var remaining = slot.Relic.Id == RelicEffectState.MorokRune ? _altar.Effects.MorokRemaining
                    : slot.Relic.Id == RelicEffectState.NightRune && _altar.Effects.IsNightActive ? RelicEffectState.NightSeconds : 0f;
                slot.Timer.text = slot.Relic.Id == RelicEffectState.MorokRune && _altar.Effects.IsMorokActive ? Mathf.CeilToInt(remaining).ToString()
                    : slot.Relic.Id == RelicEffectState.NightRune && _altar.Effects.IsNightActive ? "●" : "";
            }
        }

        private void RefreshStreak(float top)
        {
            var streak = _currency != null ? _currency.Streak : null;
            var count = streak != null ? streak.Streak : 0;
            var glow = streak != null ? streak.Glow : 0f;
            _trailLight.Draw(_input, count, glow);
            if (_lastCount != count)
            {
                _lastCount = count;
                _hit = Time.time;
                _streakText.text = count.ToString();
                if (count > 0 && count % 5 == 0)
                    ExpeditionAudio.Play(ExpeditionAudio.Beat, _chime, ProceduralSfx.Beat(0), .54f);
            }

            bool show = count >= 2 && _input.IsAlive && !GameplayGate.IsBlocked;
            _streakText.gameObject.SetActive(show);
            if (!show) return;
            float age = Time.time - _hit;
            float pulse = TrailLight.Pulse(count, age);
            _streakText.rectTransform.anchoredPosition = new Vector2(0, -top - 87);
            _streakText.transform.localScale = Vector3.one * pulse;
            var gold = Color.Lerp(new Color32(255,215,128,255), new Color32(255,162,43,255), glow);
            _streakText.color = Color.Lerp(Color.white, gold, Mathf.Clamp01(age / .2f));
        }

        private void BuildCanvas()
        {
            var canvasHost = new GameObject(nameof(RuneHudOverlay) + "_Canvas");
            canvasHost.transform.SetParent(transform, worldPositionStays: false);
            var canvas = _canvas = canvasHost.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            var scaler = canvasHost.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasHost.AddComponent<GraphicRaycaster>();

            _runeColumn = NewRect("Runes", canvasHost.transform, Vector2.zero, Vector2.zero);
            _runeColumn.anchorMin = Vector2.zero;
            _runeColumn.anchorMax = Vector2.one;
            _runeColumn.offsetMin = _runeColumn.offsetMax = Vector2.zero;

            _streakText = AddText(canvasHost.transform, "", 114, Vector2.zero, 340, 148, Color.white);
            var rect = _streakText.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
            _streakText.resizeTextForBestFit = true;
            _streakText.resizeTextMaxSize = 114;
            _caption = AddText(rect, GameText.Choose("STREAK", "СЕРИЯ"), 28,
                new Vector2(0,-71), 240, 40, new Color32(255,225,164,255));
            foreach (var label in new[] { _streakText, _caption })
            {
                var outline = label.gameObject.AddComponent<Outline>();
                outline.effectDistance = label == _caption ? new Vector2(2,-2) : new Vector2(4,-4);
                outline.effectColor = new Color(.13f,.043f,.05f,.95f);
            }
            _streakText.gameObject.SetActive(false);
        }

        private static RectTransform NewRect(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, worldPositionStays: false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = pos;
            return rect;
        }

        private static Text AddText(Transform parent, string text, int size, Vector2 pos, float width, float height, Color color)
        {
            var label = NewRect("Text", parent, new Vector2(width, height), pos).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.text = text;
            label.raycastTarget = false;
            return label;
        }

        private static void EnsureEventSystemExists()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var host = new GameObject(nameof(EventSystem));
            DontDestroyOnLoad(host);
            host.AddComponent<EventSystem>();
            host.AddComponent<InputSystemUIInputModule>();
        }
    }
}
