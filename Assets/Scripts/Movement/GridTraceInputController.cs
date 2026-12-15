using System;
using Burmalda.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Burmalda.Movement
{
    /// <summary>Общая блокировка симуляции на время восстановления и паузы платформы.</summary>
    public static class GameplayGate
    {
        private static bool _loading;
        private static bool _platformPaused;
        private static float _previousTimeScale = 1f;
        private static bool _manual, _fate, _previousAudioPause;
        public static bool ManualPause => _manual;
        public static bool IsBlocked => _loading || _platformPaused || _camp || _manual || _fate;
        public static void SetFate(bool value) => SetBlocked(ref _fate, value);
        public static void SetManualPause(bool value) => SetPaused(ref _manual, value);
        private static bool _camp;
        public static void SetCamp(bool value) => SetBlocked(ref _camp, value);
        public static bool CanEnter => !_loading && !_platformPaused;

        public static void SetLoading(bool value) => SetBlocked(ref _loading, value);
        public static void SetPlatformPaused(bool value) => SetPaused(ref _platformPaused, value);

        private static void SetPaused(ref bool reason, bool value)
        {
            if (reason == value) return;
            if (!_manual && !_platformPaused) _previousAudioPause = AudioListener.pause;
            SetBlocked(ref reason, value);
            AudioListener.pause = _manual || _platformPaused || _previousAudioPause;
        }

        private static void SetBlocked(ref bool reason, bool value)
        {
            if (reason == value) return;
            bool wasBlocked = IsBlocked;
            reason = value;
            if (!wasBlocked && IsBlocked)
            {
                _previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            else if (wasBlocked && !IsBlocked) Time.timeScale = _previousTimeScale;
        }
    }

    /// <summary>
    /// Приём ввода (PRD 4.1, переработка §4.1 v8, issue #157 — перенос
    /// схемы A из спайка): удержание пальца на соседней ВАЛИДНОЙ плите —
    /// примеривание, трейл не двигается, только показывает
    /// <see cref="PreviewTarget"/> (подсветка/инфо — см.
    /// <c>Burmalda.DebugVisuals.TilePreviewController</c>); ведение пальцем
    /// без отрыва переносит примеривание на другую соседнюю плиту, сколько
    /// угодно раз, бесплатно; отпускание фиксирует шаг
    /// (<see cref="GridTraceTrail.TryAdvanceTo"/>) и блокирует ввод на
    /// <see cref="StepDurationSeconds"/> (0.15–0.5с, см. её doc-комментарий);
    /// отпускание вне валидной соседней плиты — отмена, шага нет, лока нет
    /// (отменять нечего анимировать). Отменяет непрерывную протяжку (PRD v5
    /// 4.1) прямым решением владельца продукта после спайка (issue #157).
    ///
    /// <b>Распад НЕ гейтится этим контроллером</b> — <c>Decay.TrailDecaySystem.Tick</c>
    /// вызывается независимо, каждый кадр, вне зависимости от того,
    /// удерживает ли игрок примеривание или ждёт лока после шага (PRD:
    /// "время не останавливается никогда", "стоимость информации — время").
    /// Раздумье прогорает под ногами буквально — как и раньше, только
    /// теперь раздумье имеет явную механическую форму (удержание).
    ///
    /// Владеет жизненным циклом забега: <see cref="Grid"/>/<see cref="Trail"/>
    /// пересоздаются в <see cref="Restart"/> (мир перегенерируется заново, по
    /// прямому запросу владельца продукта) — зависимые системы (Decay,
    /// камера, debug-визуал, Burmalda.RunLifecycle) подписываются на
    /// <see cref="RunStarted"/>, чтобы пересобрать себя под новый забег.
    ///
    /// <see cref="IsPressed"/> — публично читаемое состояние прижатия
    /// пальца, нужно <see cref="TunnelCameraController"/>: камера обновляется
    /// ТОЛЬКО между шагами (issue #157, часть механики, не оптимизация) —
    /// пока <see cref="IsPressed"/> истинно, <see cref="TunnelCameraController.Update"/>
    /// не трогает ни FOV, ни позицию/поворот вообще.
    ///
    /// <b>Самобутстрап (владелец, 2026-09-08, «на сценах не остаётся
    /// ничего, кроме камеры и света»):</b> раньше жил компонентом на
    /// GameObject "GameController" в <c>SampleScene.unity</c> — все его
    /// сериализованные поля были дефолтными/null (проверено чтением YAML
    /// сцены до правки), переносить было нечего. Теперь создаёт себя сам
    /// через <see cref="RuntimeInitializeOnLoadMethodAttribute"/>, тот же
    /// паттерн, что <see cref="Burmalda.DebugVisuals.RestartButton"/>/
    /// <see cref="Burmalda.DebugVisuals.ScenePostProcessing"/> — единственный
    /// компонент на своём собственном GameObject. Остальные три (раньше
    /// тоже сидевшие рядом на "GameController" и находившие этот класс через
    /// <c>GetComponent</c>, требующий совместного размещения — <c>Decay.TrailDecayController</c>/
    /// <c>DebugVisuals.TunnelDebugVisualController</c>/<c>RunLifecycle.RunController</c>)
    /// добавляются на ТОТ ЖЕ GameObject не отсюда, а из
    /// <c>Bootstrap.RunBootstrap.EnsureControllersWired</c> — тем же
    /// проверенным, устойчивым к порядку <c>AfterSceneLoad</c> путём, что уже
    /// добавляет туда Segments/Currency/Altar и остальных (см. её
    /// doc-комментарий); заводить для них отдельный самобутстрап означало бы
    /// гонку между независимыми <c>RuntimeInitializeOnLoadMethod</c>
    /// callback'ами разных классов — Unity не гарантирует между ними
    /// порядок.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GridTraceInputController : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            // Баг с устройства (владелец, 2026-09-08): на части ROM/сценариев
            // AfterSceneLoad-колбэк этого класса срабатывал ДВАЖДЫ за один
            // запуск (подтверждено логом на реальном устройстве, не
            // гипотеза) — второй вызов создавал ВТОРОЙ, независимый
            // GridTraceInputController со своими пустыми Grid/Trail, и
            // FindFirstObjectByType в других самобутстрапящихся классах
            // (напр. TunnelDebugVisualController) мог вернуть именно его —
            // тоннель сгенерирован для ПЕРВОГО экземпляра, а отрисован для
            // ВТОРОГО, почти пустого ("видна только стартовая плитка").
            // Этот класс — корневой якорь всей игры (все остальные системы
            // находят его через FindFirstObjectByType), поэтому именно
            // здесь защита обязательна, в отличие от декоративных
            // самобутстрапов уровня RestartButton, где дубликат был бы
            // просто лишним, а не катастрофой.
            if (FindFirstObjectByType<GridTraceInputController>() != null) return;

            var host = new GameObject(nameof(GridTraceInputController));
            host.AddComponent<GridTraceInputController>();
            DontDestroyOnLoad(host);
        }

        [SerializeField] private Camera _camera;
        [SerializeField] private float _tileSize = 1f;
        [SerializeField] private int _width = 5;

        // Issue #157 (перенос схемы A): анимация шага/блокировка ввода после
        // отпускания, секунды. Диапазон 0.15-0.5 задан задачей — тюнинг
        // владельца продукта, не переносится в отдельный дебаг-слайдер
        // (задача Part 2 его не просит, в отличие от Part 1/issue #158).
        [SerializeField] private float _stepDurationSeconds = 0.3f;

        private TunnelGrid _grid;
        private GridTraceTrail _trail;
        private WorldGridProjection _projection;

        private float _lockedUntilTime;

        /// <summary>Трейл текущего забега — для чтения смежными системами (визуал трейла, камера).</summary>
        public GridTraceTrail Trail => _trail;

        /// <summary>Сетка тоннеля текущего забега — нужна смежным системам (напр. Decay) для доступа к плитам трейла.</summary>
        public TunnelGrid Grid => _grid;

        /// <summary>Проекция координата↔мир текущего забега — нужна смежным системам (напр. камере) для перевода позиции трейла в мировые координаты.</summary>
        public WorldGridProjection Projection => _projection;

        /// <summary>
        /// Жив ли игрок в текущем забеге. Пока в проекте нет d20-испытания
        /// (Спринт 7, см. Burmalda.RunLifecycle) — false выставляется сразу
        /// при смерти (без броска) и держится, пока не вызван <see cref="Restart"/>.
        /// Ввод игнорируется, пока false (см. <see cref="Update"/>).
        /// </summary>
        public bool IsAlive { get; private set; } = true;

        /// <summary>Прижат ли сейчас палец/курсор. Обновляется каждый кадр в <see cref="Update"/> — см. doc-комментарий класса насчёт того, зачем это публично.</summary>
        public bool IsPressed { get; private set; }

        /// <summary>Последняя известная экранная позиция пальца/курсора — валидна, пока <see cref="IsPressed"/>.</summary>
        public Vector2 CurrentScreenPosition { get; private set; }

        /// <summary>
        /// Плита, которую сейчас примеривают — соседняя текущей позиции и
        /// проходимая (<see cref="GridTraceTrail.CanAdvanceTo"/>), под
        /// пальцем прямо сейчас. Null, если палец не прижат, или прижат, но
        /// не над валидной соседней плитой (в т.ч. над собственной текущей
        /// позицией — тап-кнопка, не примеривание, см. <see cref="RunConfirmed"/>).
        /// Публично — для визуала подсветки/инфо (issue #157, PRD 4.1 п.1).
        /// </summary>
        public GridCoordinate? PreviewTarget { get; private set; }

        /// <summary>
        /// Задача «раскрытие опасности при примеривании»: соседняя плита под
        /// пальцем прямо сейчас, БЕЗ проверки <see cref="GridTraceTrail.CanAdvanceTo"/>
        /// (в отличие от <see cref="PreviewTarget"/>). Нужна отдельно —
        /// смертельная ловушка (<c>Core.Tile.LethalTrap</c>) всегда даёт
        /// <c>CanAdvanceTo</c> false (шагнуть на неё нельзя, в этом и суть),
        /// значит <see cref="PreviewTarget"/> для неё никогда не
        /// установится — но игрок обязан мочь рассмотреть плиту, НЕ
        /// наступая на неё, иначе разведать скрытую опасность физически
        /// невозможно ни при каких обстоятельствах. Публично — для
        /// <c>Movement.TrapRevealSystem</c>.
        /// </summary>
        public GridCoordinate? ExamineTarget { get; private set; }

        /// <summary>Длительность анимации шага/блокировки ввода после отпускания, секунды (0.15–0.5, PRD 4.1 п.3) — публично для чтения debug-визуалом/HUD.</summary>
        public float StepDurationSeconds => _stepDurationSeconds;

        /// <summary>Истинно, пока ввод заблокирован после недавнего шага (см. <see cref="StepDurationSeconds"/>) — публично для HUD.</summary>
        public bool IsInputLocked => Time.time < _lockedUntilTime;

        /// <summary>
        /// Срабатывает сразу после того, как <see cref="Grid"/>/<see cref="Trail"/>
        /// (пере)созданы — и при первом запуске (<see cref="Awake"/>), и при
        /// каждом <see cref="Restart"/>. Зависимые контроллеры (Decay/камера/
        /// debug-визуал/RunLifecycle) должны пересобрать свои системы по
        /// этому событию, а не полагаться на разовую ленивую инициализацию.
        /// </summary>
        public event Action RunStarted;

        /// <summary>
        /// Срабатывает в момент перехода "не прижат" -> "прижат" — ровно один
        /// раз на новое нажатие, не каждый кадр, пока палец удерживается (для
        /// этого — <see cref="IsPressed"/>). Срабатывает и во время
        /// <see cref="IsInputLocked"/> (сам факт касания экрана не зависит от
        /// того, засчитает ли игра его игровым действием) — на данный момент
        /// без подписчиков в производственном коде (эдж-скролл, для которого
        /// событие заводили, убран), оставлено для истории/возможных будущих
        /// подписчиков.
        /// </summary>
        public event Action PressStarted;

        /// <summary>
        /// Срабатывает, когда палец прижат ровно над ТЕКУЩЕЙ позицией игрока
        /// (<c>Trail.CurrentPosition</c>) — на практике это в первую очередь
        /// самый первый тап по стартовой плите, ДО того, как игрок реально
        /// сдвинулся: тап-триггер камеры-интро (см. <see cref="TunnelCameraFollow.ConfirmRun"/>).
        /// Тап по своей же текущей позиции сам по себе НЕ засчитывается как
        /// примеривание/ход (<c>IsAdjacentTo</c> и так вернула бы false для
        /// координаты, равной самой себе) — просто кнопка. Может сработать
        /// повторно на каждом кадре, пока палец удерживается ровно над своей
        /// позицией — безопасно, <see cref="TunnelCameraFollow.ConfirmRun"/>
        /// идемпотентна.
        /// </summary>
        public event Action RunConfirmed;

        /// <summary>Двойной тап по плите игрока (PRD v10 §7.2 п.5) — активация Идола.</summary>
        public event Action DoubleTapOwnTile;

        /// <summary>
        /// Режим выбора цели Идола (Рывок, Пробой, Переход): следующее обычное прицеливание и отпускание не делает шаг, а
        /// выбирает цель — любую плиту, не только соседнюю. Выставляет игровая логика.
        /// </summary>
        public bool TargetingMode { get; set; }

        /// <summary>Плита, на которую сейчас целится игрок в режиме выбора цели.</summary>
        public GridCoordinate? TargetAim { get; private set; }

        /// <summary>Игрок отпустил палец на плите в режиме выбора цели.</summary>
        public event Action<GridCoordinate> TargetReleased;

        /// <summary>
        /// Нажатие в этой точке экрана принадлежит UI (иконки Рун и т.п.) — тайловый ввод его игнорирует. Выставляет
        /// слой интерфейса; по умолчанию null (UI не блокирует).
        /// </summary>
        public static Func<Vector2, bool> PointerBlocker;

        /// <summary>
        /// Необычный ход на неприцеливаемую (несоседнюю) плиту вне режима цели — ход конём Тотема «Ваабижеши». Возвращает true,
        /// если ход выполнен. По умолчанию null.
        /// </summary>
        public Func<GridCoordinate, bool> AlternativeMove { get; set; }

        private GridCoordinate? _farAim;

        private readonly DoubleTapDetector _doubleTap = new DoubleTapDetector();
        private bool _pressBlocked;

        private void Awake()
        {
            if (_camera == null) _camera = Camera.main;
            _projection = new WorldGridProjection(_tileSize, _width);

            InitializeRun();
        }

        /// <summary>
        /// Помечает игрока мёртвым — дальнейший ввод игнорируется (см.
        /// <see cref="Update"/>) до вызова <see cref="Restart"/>. Вызывается
        /// снаружи (Burmalda.RunLifecycle) — сам контроллер не решает, когда
        /// наступает смерть, только подчиняется этому состоянию.
        /// </summary>
        public void MarkDead()
        {
            IsAlive = false;
        }

        /// <summary>
        /// Возобновляет ввод после Броска Судьбы (PRD v10 §16): пока игрок решал
        /// про бросок, ввод был заблокирован через <see cref="MarkDead"/>; исход
        /// «на месте» или «к Алтарю» продолжает забег. Для окончательной смерти не
        /// вызывается.
        /// </summary>
        public void ResumeAfterFate()
        {
            IsAlive = true;
        }

        /// <summary>
        /// Начинает новый забег: пересоздаёт <see cref="Grid"/>/<see cref="Trail"/>
        /// с нуля (мир перегенерируется заново, не переиспользуется — прямой
        /// запрос владельца продукта) и поднимает <see cref="RunStarted"/>.
        /// </summary>
        public void Restart()
        {
            if (GameplayGate.IsBlocked) return;
            InitializeRun();
        }

        private void InitializeRun()
        {
            _grid = new TunnelGrid(_width);
            var start = new GridCoordinate(0, _width / 2);
            _trail = new GridTraceTrail(_grid, start);
            PreviewTarget = null;
            ExamineTarget = null;
            _lockedUntilTime = 0f;
            IsAlive = true;

            RunStarted?.Invoke();
        }

        private void Update()
        {
            var pointer = Pointer.current;

            // issue "ввод не реагирует на тап без движения": НЕЛЬЗЯ опираться
            // на голое pointer.press.isPressed, опрошенное раз за кадр —
            // если нажатие и отпускание укладываются в один кадр обработки
            // Input System (ровно то, что делает синтетический adb-тап и,
            // судя по всему, часть реальных быстрых тапов на тачскрине без
            // единого мазка пальцем), .isPressed на конец кадра остаётся
            // false ВСЮ дорогу — ни разу не был замечен true при опросе, хотя
            // событие press-then-release реально произошло. wasPressedThisFrame/
            // wasReleasedThisFrame — специально для этого: фиксируют факт
            // события В ЭТОМ кадре независимо от итогового состояния на
            // конец кадра (см. ButtonControl.wasPressedThisFrame в пакете
            // Input System). Подтверждено логированием на устройстве:
            // короткий `adb input tap`/`input swipe ... 60` не поднимал
            // pointer.press.isPressed ни разу ни на одном кадре; удержание
            // 500мс — поднимал стабильно.
            ProcessInputFrame(
                pointer != null && pointer.press.isPressed,
                pointer != null && pointer.press.wasPressedThisFrame,
                pointer != null && pointer.press.wasReleasedThisFrame,
                pointer != null ? pointer.position.ReadValue() : Vector2.zero);
        }

        /// <summary>
        /// Логика одного кадра ввода, вынесенная из <see cref="Update"/> —
        /// принимает уже прочитанные из Input System флаги, а не сам
        /// <see cref="Pointer"/>, специально чтобы регресс-тест на "тап без
        /// движения" (press и release в одном кадре) мог прогнать её
        /// напрямую, без реального Input System/Play Mode (тот же принцип,
        /// что уже применён к <see cref="HandlePointerPressed"/>/
        /// <see cref="HandlePointerReleased"/> — вызываются рефлексией в
        /// тестах).
        /// </summary>
        private void ProcessInputFrame(bool pressedNow, bool pressStartedThisFrame, bool releasedThisFrame, Vector2 screenPosition)
        {
            if (!IsAlive || GameplayGate.IsBlocked)
            {
                IsPressed = false;
                PreviewTarget = ExamineTarget = TargetAim = _farAim = null;
                _pressBlocked = true; // wait for a fresh press after closing a modal
                return;
            }

            // IsPressed/PressStarted — ДО проверки лока ниже: камера должна
            // видеть реальное состояние пальца на экране (issue #157,
            // "камера неподвижна, пока палец на экране") независимо от того,
            // засчитает ли игровая логика это касание.
            if (pressStartedThisFrame) _pressBlocked = PointerBlocker != null && PointerBlocker(screenPosition);
            if (_pressBlocked) return;
            if (pressStartedThisFrame && !IsPressed) PressStarted?.Invoke();
            IsPressed = pressedNow;
            if (pressedNow) CurrentScreenPosition = screenPosition;

            if (IsInputLocked)
            {
                // Ввод заблокирован на время анимации шага (PRD 4.1 п.3) —
                // тачи игнорируются целиком, никакого нового примеривания,
                // включая тач, целиком уложившийся в этот же кадр.
                return;
            }

            // Порядок важен и соответствует реальному ходу событий: сначала
            // нажатие (выставляет PreviewTarget на актуальную позицию),
            // потом отпускание (фиксирует то, что было выставлено только
            // что) — актуально и для растянутого на много кадров жеста, и
            // для тапа, целиком уместившегося в один кадр (pressStartedThisFrame
            // и releasedThisFrame оба true одновременно).
            if (pressStartedThisFrame || pressedNow)
            {
                _pressStartedThisFrame = pressStartedThisFrame;
                HandlePointerPressed(screenPosition);
            }

            if (releasedThisFrame)
                HandlePointerReleased();
        }

        private bool _pressStartedThisFrame;

        private void HandlePointerPressed(Vector2 screenPosition)
        {
            var pressStarted = _pressStartedThisFrame;
            if (_camera == null) return;

            var target = ResolveTappedTile(_camera, screenPosition);

            if (TargetingMode)
            {
                // Выбор цели Идола: любая видимая плита; двойной тап по своей плите отменяет режим (обрабатывает логика Идола).
                TargetAim = target;
                PreviewTarget = null;
                ExamineTarget = null;
                if (target.HasValue && target.Value == _trail.CurrentPosition && pressStarted && _doubleTap.Register(Time.unscaledTime))
                    DoubleTapOwnTile?.Invoke();
                return;
            }

            if (target.HasValue && target.Value == _trail.CurrentPosition)
            {
                if (pressStarted && _doubleTap.Register(Time.unscaledTime)) DoubleTapOwnTile?.Invoke();
                RunConfirmed?.Invoke();
                PreviewTarget = null;
                ExamineTarget = null;
                return;
            }

            _farAim = target.HasValue && !_trail.CurrentPosition.IsAdjacentTo(target.Value) ? target : (GridCoordinate?)null;
            PreviewTarget = target.HasValue && _trail.CanAdvanceTo(target.Value) ? target : (GridCoordinate?)null;
            // ExamineTarget — только соседство, без CanAdvanceTo (см. её doc-комментарий).
            ExamineTarget = target.HasValue && _trail.CurrentPosition.IsAdjacentTo(target.Value) ? target : (GridCoordinate?)null;
        }

        private void HandlePointerReleased()
        {
            if (TargetingMode)
            {
                var aim = TargetAim;
                TargetAim = null;
                PreviewTarget = null;
                ExamineTarget = null;
                if (aim.HasValue && aim.Value != _trail.CurrentPosition) TargetReleased?.Invoke(aim.Value); // вместо шага
                return;
            }

            if (!PreviewTarget.HasValue && _farAim.HasValue && AlternativeMove != null && AlternativeMove(_farAim.Value))
                _lockedUntilTime = Time.time + _stepDurationSeconds;
            _farAim = null;

            if (PreviewTarget.HasValue)
            {
                var committed = _trail.TryAdvanceTo(PreviewTarget.Value);
                if (committed) _lockedUntilTime = Time.time + _stepDurationSeconds;
            }
            // Иначе — отпускание вне валидной соседней плиты: отмена, шага
            // нет (PRD 4.1 п.4). Лок НЕ ставим — отменять нечего анимировать,
            // следующая попытка разрешена немедленно.

            PreviewTarget = null;
            ExamineTarget = null;
        }

        /// <summary>
        /// Разрешает экранную точку тапа в координату ФИЗИЧЕСКИ
        /// отрендеренной плитки — <c>Physics.Raycast</c> против реальных
        /// коллайдеров (<see cref="TileVisualMarker"/>), не абстрактная
        /// математическая плоскость пола (issue 2026-08-14: раньше луч на
        /// бесконечную <c>Plane(Vector3.up, Vector3.zero)</c> давал
        /// какую-то мировую точку для ЛЮБОГО тапа, включая пустой пол за
        /// пределами раскрытой сетки — а дальше эта точка пересчитывалась
        /// в GridCoordinate, которая могла случайно пройти
        /// <c>grid.Contains</c>/<c>IsAdjacentTo</c> в <see cref="GridTraceTrail"/>,
        /// хотя визуально тайла там нет). Координата читается ПРЯМО с
        /// компонента попавшего коллайдера, не пересчитывается обратно из
        /// точки удара — обратный пересчёт был бы той же самой ошибкой.
        /// Null, если луч не попал ни в одну плитку (мимо/пустое место/
        /// коллайдер без <see cref="TileVisualMarker"/>) — вызывающий код
        /// должен в этом случае тихо ничего не делать.
        ///
        /// Статический и публичный — тестируется напрямую, без Update()/
        /// реального Input System.
        /// </summary>
        public static GridCoordinate? ResolveTappedTile(Camera camera, Vector2 screenPosition)
        {
            if (camera == null) return null;

            var ray = camera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out var hit)) return null;

            var marker = hit.collider.GetComponent<TileVisualMarker>();
            return marker != null ? marker.Coordinate : (GridCoordinate?)null;
        }
    }
}
