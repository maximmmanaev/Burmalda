using Burmalda.Bootstrap;
using Burmalda.Core;
using Burmalda.Currencies;
using Burmalda.Movement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Burmalda.DebugVisuals.HudDesign
{
    /// <summary>
    /// Верхняя панель показывает Ману и текущий Ярус по краям, оставляя центр для серии.
    /// При примеривании контур отмечает опасность, пока первые шаги объясняют управление.
    /// Макет Святилища включается только через отладочную панель.
    /// </summary>
    public sealed class RunHudDesignOverlay : MonoBehaviour
    {
        private const float ReferenceWidth = 720f;
        private const float ReferenceHeight = 1600f;
        private const float BottomThumbZoneHeight = ReferenceHeight / 3f; // 533px — issue: "туда ничего не класть"
        private const float TopMargin = 96f; // ниже CAM/HUD (левый/центр) — тем не грозит пересечение с этим Canvas

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            var host = new GameObject(nameof(RunHudDesignOverlay));
            host.AddComponent<RunHudDesignOverlay>();
            DontDestroyOnLoad(host);
        }

        private GridTraceInputController _input;
        private CurrencyController _currency;

        private HudCounterAnimator _manaAnimator;
        private Text _tierText;
        private Text _firstSteps;

        private GameObject _aimHighlight;

        private GameObject _bossRoomRoot;

        private GridCoordinate? _wiredPreviewTarget;

        private void Start()
        {
            EnsureEventSystemExists();
            BuildUi();
        }

        private static void EnsureEventSystemExists()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var host = new GameObject(nameof(EventSystem));
            DontDestroyOnLoad(host);
            host.AddComponent<EventSystem>();
            host.AddComponent<InputSystemUIInputModule>();
        }

        private void Update()
        {
            // Читаем из RunBootstrap (задача "композиционный корень
            // RunBootstrap") — единственный источник живых игровых систем.
            _input = RunBootstrap.Instance?.Input;
            _currency = RunBootstrap.Instance?.Currency;

            if (_firstSteps != null && _input?.Trail != null)
            {
                int visited = _input.Trail.Path.Count;
                if (visited >= 4)
                {
                    Destroy(_firstSteps.transform.parent.gameObject);
                    _firstSteps = null;
                }
                else
                {
                    _firstSteps.text = RunHudFormatting.FirstSteps(visited, _input.PreviewTarget.HasValue, GameText.English);
                    _firstSteps.transform.parent.gameObject.SetActive(_input.IsAlive && !GameplayGate.IsBlocked && visited > 0);
                }
            }

            UpdateCurrencyCounters();
            UpdateAimState();
            UpdateBossRoomPreview();
        }

        // Задача «на игровом поле не должно быть ни одной отладочной
        // кнопки»: раньше "Preview Boss Room" висела прямо на поле, ровно
        // там, куда игрок тапает при ходе (BuildBossRoomPreviewToggle,
        // удалена). Теперь — тумблер в RunHudTogglePanel, дефолт ВЫКЛ;
        // SetActive идемпотентен, лишний вызов на кадр, где ничего не
        // изменилось, безвреден.
        private void UpdateBossRoomPreview()
        {
            if (_bossRoomRoot == null) return;
            if (_bossRoomRoot.activeSelf != RunHudToggles.ShowSanctuaryPreview)
                _bossRoomRoot.SetActive(RunHudToggles.ShowSanctuaryPreview);
        }

        private void UpdateCurrencyCounters()
        {
            if (_currency == null) return;
            if (_currency.RunManaCrystals != null) _manaAnimator.SetTarget(_currency.RunManaCrystals.Total);

            // Ярус (design-spec.md: "подключи к RunDepthTier") — читаем ЖИВОЙ
            // экземпляр через RunBootstrap (задача "композиционный корень
            // RunBootstrap"), тот же, что реально продвигается победой над
            // Боссом (BossController.DepthTier) — раньше здесь держался
            // собственный пустой RunDepthTier, никогда не продвигавшийся
            // (честно показывал 0, но не тот 0, что в игре). Нет живого
            // источника — прочерк, не ноль (см. doc-комментарий задачи).
            if (_tierText != null)
            {
                var depthTier = RunBootstrap.Instance?.DepthTier;
                _tierText.text = depthTier != null ? RunHudFormatting.TierLabel(depthTier.CurrentTier, GameText.English) : GameText.Choose("TIER —", "ЯРУС —");
            }
        }

        private void UpdateAimState()
        {
            if (_input == null) return;

            var target = _input.PreviewTarget;
            if (target.Equals(_wiredPreviewTarget)) return;
            _wiredPreviewTarget = target;

            var aiming = target.HasValue;

            // Задача «сделать тоннель играбельным», часть 4 (баг с плейтеста
            // владельца): раньше рамка+подсказка показывались на КАЖДОЙ
            // примериваемой плите (aiming == target.HasValue, без проверки
            // содержимого) — "непонятный тултип при наведении на каждую
            // плитку". Рамка осмысленна только для триггера одной из пяти
            // ловушек (тот же признак, что уже гейтит текстовую строку в
            // TilePreviewController) — активная ловушка (Tile.LethalTrap)
            // уже видна собственным цветом/текстурой на полу (владелец,
            // 2026-09-05 «оставить только пять новых ловушек»: понятие
            // "скрытая ловушка" и Core.TrapSignature удалены — ни один
            // LethalTrapType больше не бывает скрытым).
            //
            // Подсказка "С этой плитой что-то не так…" убрана владельцем
            // (2026-09-08) — рамка сама по себе достаточный сигнал, отдельный
            // текстовый тултип был избыточен.
            var showDangerSignature = aiming && IsTrapTriggerTile(target.Value);
            _aimHighlight.SetActive(showDangerSignature);

            if (showDangerSignature) PositionAimVisuals(target.Value);
        }

        // Тот же набор триггеров, что Movement.TrapRevealSystem.HasHiddenDanger.
        private bool IsTrapTriggerTile(GridCoordinate coordinate) =>
            _input.Grid != null && _input.Grid.TryGetTile(coordinate, out var tile) &&
            (tile.ArrowWaveTargetRow.HasValue || tile.IsBombTrigger || tile.BladeTactTargetRow.HasValue ||
             tile.IsFallingRockTrigger || tile.MovingWallTargetRow.HasValue);

        private void PositionAimVisuals(GridCoordinate coordinate)
        {
            // WorldGridProjection — readonly struct, никогда не null (в отличие от Grid/Trail) — сравнивать не с чем.
            var worldPosition = _input.Projection.ToWorldPosition(coordinate) + Vector3.up * 0.2f;
            _aimHighlight.transform.position = worldPosition;
        }

        // ==================== Построение UI ====================

        private void BuildUi()
        {
            var canvasHost = new GameObject(nameof(RunHudDesignOverlay) + "_Canvas");
            canvasHost.transform.SetParent(transform, worldPositionStays: false);

            var canvas = canvasHost.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasHost.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.matchWidthOrHeight = 0.5f;
            canvasHost.AddComponent<GraphicRaycaster>();

            BuildNormalHud(canvasHost.transform);
            BuildAimVisuals();
            BuildBossRoomShell(canvasHost.transform);
        }

        // Состояния 1/2 — один и тот же UI, живые значения делают разницу (см. doc-комментарий класса).
        private void BuildNormalHud(Transform parent)
        {
            // Мана — ВСЕГДА полная непрозрачность (issue: "кроме текущего числа маны и яруса").
            var manaPlate = HudUiPrimitives.EmberPanel(parent, "ManaPlate");
            var tierPlate = HudUiPrimitives.EmberPanel(parent, "TierPlate");
            manaPlate.raycastTarget = tierPlate.raycastTarget = false;
            AnchorTopLeft(manaPlate.rectTransform, new Vector2(20, -38), new Vector2(177, 64));
            AnchorTopRight(tierPlate.rectTransform, new Vector2(-20, -38), new Vector2(158, 64));
            var manaCounter = HudUiPrimitives.CreateCurrencyCounter(parent, "ManaCounter", BurmaldaHudPalette.ManaPurple, HudUiPrimitives.CurrencyIconShape.Diamond);
            AnchorTopLeft((RectTransform)manaCounter.ValueText.transform.parent, new Vector2(41, -50), new Vector2(145, 40));
            manaCounter.ValueText.resizeTextForBestFit = true;
            manaCounter.ValueText.resizeTextMaxSize = 30;
            _manaAnimator = manaCounter.ValueText.gameObject.AddComponent<HudCounterAnimator>();

            _tierText = HudUiPrimitives.CreateLabel(parent, "TierLabel", GameText.Choose("TIER 1", "ЯРУС 1"), 20, BurmaldaHudPalette.TextSecondary, bold: true, TextAnchor.MiddleRight);
            _tierText.fontSize = 28;
            _tierText.color = new Color32(255, 215, 143, 255);
            _tierText.alignment = TextAnchor.MiddleCenter;
            AnchorTopRight(_tierText.rectTransform, new Vector2(-20, -50), new Vector2(158, 40));

            var hint = HudUiPrimitives.CreateRoundedPanel(parent, "FirstSteps", new Color32(33, 20, 15, 229),
                new Color32(198, 142, 73, 220), 2, 20);
            hint.raycastTarget = false;
            var box = hint.rectTransform;
            box.anchorMin = box.anchorMax = new Vector2(.5f, .863f);
            box.sizeDelta = new Vector2(476, 62);
            _firstSteps = HudUiPrimitives.CreateLabel(box, "Instruction", "", 27, BurmaldaHudPalette.TextPrimary,
                true, TextAnchor.MiddleCenter);
            _firstSteps.resizeTextForBestFit = true;
            _firstSteps.resizeTextMaxSize = 27;
            _firstSteps.raycastTarget = false;
            _firstSteps.rectTransform.sizeDelta = box.sizeDelta;
            hint.gameObject.SetActive(false);
        }

        private void BuildAimVisuals()
        {
            _aimHighlight = new GameObject("AimHighlight");
            _aimHighlight.transform.SetParent(transform, worldPositionStays: false);
            var line = _aimHighlight.AddComponent<LineRenderer>();
            line.loop = true;
            line.useWorldSpace = false;
            line.widthMultiplier = 0.05f;
            line.positionCount = 5;
            var half = 0.45f;
            line.SetPositions(new[]
            {
                new Vector3(-half, 0f, -half), new Vector3(half, 0f, -half), new Vector3(half, 0f, half),
                new Vector3(-half, 0f, half), new Vector3(-half, 0f, -half)
            });
            var material = new Material(Shader.Find("Sprites/Default")) { color = BurmaldaHudPalette.Danger };
            line.material = material;
            line.startColor = BurmaldaHudPalette.Danger;
            line.endColor = BurmaldaHudPalette.Danger;
            _aimHighlight.AddComponent<HudWorldPulseAnimation>(); // world-space вариант — HudPulseAnimation кастует к RectTransform, здесь обычный Transform

            _aimHighlight.SetActive(false);
        }

        // issue Шаг 4: "собери UI-каркас 1:1, НЕ подключай ни к чему, не пиши логику расчёта — оставь неактивным по умолчанию".
        private void BuildBossRoomShell(Transform parent)
        {
            _bossRoomRoot = HudUiPrimitives.CreateRect(parent, "BossRoomShell").gameObject;
            var root = (RectTransform)_bossRoomRoot.transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            var background = HudUiPrimitives.CreateRoundedGradientPanel(root, "Background", BurmaldaHudPalette.BossRoomBackgroundTop, BurmaldaHudPalette.BossRoomBackgroundBottom, 0);
            var backgroundRect = (RectTransform)background.transform;
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;

            // Золотая светящаяся рамка экрана — вложенная рамка чуть меньше полного экрана.
            var frame = HudUiPrimitives.CreateRoundedPanel(root, "GoldFrame", new Color32(0, 0, 0, 0), BurmaldaHudPalette.GoldAccent, 6, 0);
            var frameRect = (RectTransform)frame.transform;
            frameRect.anchorMin = Vector2.zero;
            frameRect.anchorMax = Vector2.one;
            frameRect.offsetMin = new Vector2(8f, 8f);
            frameRect.offsetMax = new Vector2(-8f, -8f);

            // Полоса "волна приближается" — статичный плейсхолдер-заполнение 60%.
            var waveBar = HudUiPrimitives.CreateRoundedPanel(root, "WaveBar", BurmaldaHudPalette.SurfaceCard, BurmaldaHudPalette.StoneBorder, 2, 8);
            AnchorTopLeft((RectTransform)waveBar.transform, new Vector2(40f, -TopMargin), new Vector2(ReferenceWidth - 80f, 24f));
            var waveFill = HudUiPrimitives.CreateRoundedPanel(waveBar.transform, "Fill", BurmaldaHudPalette.Danger, BurmaldaHudPalette.Danger, 0, 8);
            var waveFillRect = (RectTransform)waveFill.transform;
            waveFillRect.anchorMin = Vector2.zero;
            waveFillRect.anchorMax = new Vector2(0.6f, 1f); // статично — не подключено, см. doc-комментарий
            waveFillRect.offsetMin = Vector2.zero;
            waveFillRect.offsetMax = Vector2.zero;

            // Множитель — крупнейший элемент экрана (issue: 128px).
            var multiplierText = HudUiPrimitives.CreateLabel(root, "BossMultiplier", "×3.5", 128, BurmaldaHudPalette.TextPrimary, bold: true, TextAnchor.MiddleCenter);
            var multiplierRect = (RectTransform)multiplierText.transform;
            multiplierRect.anchorMin = new Vector2(0f, 0.35f);
            multiplierRect.anchorMax = new Vector2(1f, 0.65f);
            multiplierRect.offsetMin = Vector2.zero;
            multiplierRect.offsetMax = Vector2.zero;

            // "Отклик Шахты: Эхо ×N" — розовая плашка.
            var echoPanel = HudUiPrimitives.CreateRoundedPanel(root, "EchoBadge", BurmaldaHudPalette.LegendaryPink, BurmaldaHudPalette.LegendaryPink, 0, 999);
            AnchorTopLeft((RectTransform)echoPanel.transform, new Vector2(ReferenceWidth / 2f - 140f, -(TopMargin + 60f)), new Vector2(280f, 48f));
            var echoLabel = HudUiPrimitives.CreateLabel(echoPanel.transform, "Label", GameText.Choose("MINE ECHO ×2", "ОТКЛИК ШАХТЫ: ЭХО ×2"), 16, BurmaldaHudPalette.GoldButtonText, bold: true, TextAnchor.MiddleCenter);
            var echoLabelRect = (RectTransform)echoLabel.transform;
            echoLabelRect.anchorMin = Vector2.zero;
            echoLabelRect.anchorMax = Vector2.one;
            echoLabelRect.offsetMin = Vector2.zero;
            echoLabelRect.offsetMax = Vector2.zero;

            _bossRoomRoot.SetActive(false);
        }

        private static void AnchorTopLeft(RectTransform rect, Vector2 topLeftOffset, Vector2 size)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = topLeftOffset;
            rect.sizeDelta = size;
        }

        private static void AnchorTopRight(RectTransform rect, Vector2 topRightOffset, Vector2 size)
        {
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = topRightOffset;
            rect.sizeDelta = size;
        }
    }
}
