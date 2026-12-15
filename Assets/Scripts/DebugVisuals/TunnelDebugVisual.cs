using System;
using System.Collections.Generic;
using Burmalda.Core;
using Burmalda.Movement;
using UnityEngine;

namespace Burmalda.DebugVisuals
{
    /// <summary>
    /// Debug-визуализация плит тоннеля в рантайме (issue #58): примитивная
    /// геометрия, создаваемая кодом (без .prefab). С первой генерации арта
    /// ("Завести арт в игру") плита получает текстуру из
    /// <see cref="TileArtCatalog"/> по <see cref="TileArtKindResolver"/>,
    /// если она для её состояния есть — иначе однотонный fallback-цвет по
    /// <see cref="TileDebugColor"/> (см. <see cref="ApplyVisual"/>). Не всё
    /// ещё финальный арт (анимации/партиклы отсутствуют), только чтобы
    /// видеть механики Core/Movement/Decay глазами, а не только через Test
    /// Runner. По паттерну <c>Decay.TrailDecaySystem</c>: обычный C#-класс
    /// с логикой, тикается тонким driver'ом (<see cref="TunnelDebugVisualController"/>).
    ///
    /// <b>Найдено на реальном Android-билде (2026-08-14):</b> <c>Shader.Find</c>
    /// надёжен только в Editor — на устройстве шейдер-страппинг может урезать
    /// все три перебираемых варианта, и <c>Shader.Find</c> возвращает null для
    /// каждого. Раньше это приводило к необработанному <c>ArgumentNullException</c>
    /// в конструкторе КАЖДЫЙ кадр (см. <see cref="TunnelDebugVisualController.Update"/> —
    /// ленивая пересборка ретраится, пока <c>_visual</c> не создан) — реально
    /// вешало игру на сером экране после сплэша. Теперь при отсутствии
    /// доступного шейдера визуал безопасно САМООТКЛЮЧАЕТСЯ (одно предупреждение
    /// в лог, не создаёт геометрию) — debug-инфраструктура необязательна для
    /// игры и не должна иметь возможность её сломать.
    ///
    /// <b>Задача «разрушение плиты» (владелец, 2026-09-01):</b> раньше
    /// каждая плита получала СВОЙ экземпляр материала
    /// (<c>renderer.material = new Material(_templateMaterial)</c>) — при
    /// ~100 плитах на экране это ~100 материалов, каждый рвёт батчинг.
    /// Обязательное требование задачи — не создавать материал на плиту.
    /// Теперь все плиты делят ОДИН <see cref="_templateMaterial"/>
    /// (<c>renderer.sharedMaterial</c> + <c>enableInstancing</c>), а
    /// параметр, уникальный для конкретной плиты (текстура/цвет/сглаженность/
    /// эмиссия), передаётся через <see cref="MaterialPropertyBlock"/> —
    /// именно тот путь, который Unity предусмотрел для GPU-инстансинга
    /// (SRP Batcher продолжает работать, т.к. материал общий). Тот же
    /// принцип — для нового оверлея трещин (<see cref="_crackOverlayMaterial"/>).
    /// См. <see cref="ApplyVisual"/>/<see cref="UpdateCrackOverlay"/> и отчёт
    /// задачи — что выбрано и почему.
    /// </summary>
    public sealed class TunnelDebugVisual : IDisposable
    {
        // Небольшой зазор между плитами, как s=cellSize-2 в draw() прототипа.
        private const float TileScale = 0.92f;
        private const float TileHeight = 0.1f;

        /// <summary>
        /// Баг с устройства (владелец, 2026-09-04): вход в Комнату Босса
        /// (<see cref="DebugVisuals.TileArtKind.SanctuaryEntry"/>) переиспользует
        /// текстуру Алтаря, но не должен выглядеть КАК Алтарь (оба стоят
        /// рядом на маршруте, PRD v9 §8.1) — умножается на этот тёплый
        /// медно-оранжевый тон вместо Color.white (см. её применение в
        /// <see cref="ApplyVisual"/>), тот же приём, что раньше
        /// использовался для HiddenTrapSignatureTextureTint (см. её
        /// doc-комментарий в TileDebugColor).
        /// </summary>
        public static readonly Color BossArtTint = new Color(1f, 150f / 255f, 90f / 255f);

        /// <summary>
        /// Issue #260 («плитки квадрата 3×3 Бомбы должны мигать, пока идёт
        /// отсчёт»): пиковый цвет пульсации поверх <see cref="TileArtKind.BombWarning"/>
        /// (та же тёплая тревожная гамма, что <see cref="TileDebugColor.LavaColor"/>) —
        /// тон колеблется между <c>Color.white</c> (текстура как есть) и этим
        /// цветом по синусу от <see cref="_elapsedSeconds"/>, тот же приём
        /// пульсации по фазе, что уже применяется для оверлея трещин
        /// (см. <see cref="UpdateCrackOverlay"/>) — не отдельный новый паттерн.
        /// </summary>
        public static readonly Color BombWarningPulseTint = new Color(1f, 80f / 255f, 20f / 255f);

        /// <summary>
        /// Задача «Алтари на 1/3 и 2/3 Яруса» (правка из отчёта по Задаче
        /// 4, владелец): Бомба и Падающий камень делят одну текстуру
        /// (<see cref="TileArtKind.BombWarning"/> — новая текстура не в
        /// скоупе агента), но требуют РАЗНОЙ реакции игрока — от Бомбы надо
        /// уйти далеко (вся площадь 3×3 опасна), от камня — просто не
        /// стоять на этой конкретной плите (опасна только она). Одинаковая
        /// пульсация учила бы игрока неверной реакции. Разведены ЦВЕТОМ —
        /// это код, не арт: холодный жёлто-янтарный (в отличие от тёплого
        /// красно-оранжевого <see cref="BombWarningPulseTint"/>) — общепринятое
        /// "локальная осторожность" вместо "тревога, площадь". Различие
        /// применяется в <see cref="ApplyVisual"/> по <c>TileVisualState.
        /// IsFallingRockWarningActive</c>, не по <see cref="TileArtKind"/> —
        /// оба состояния резолвятся в один и тот же <c>TileArtKind.BombWarning</c>
        /// (см. <see cref="TileArtKindResolver.Resolve"/>), различать тинт
        /// приходится уже здесь, на уровне state, не kind.
        /// </summary>
        public static readonly Color FallingRockWarningPulseTint = new Color(1f, 210f / 255f, 40f / 255f);

        // Частота мигания — чисто анимационная "ощущалка", не баланс (в
        // отличие от BombTrapSystem.BaseDelaySeconds и т.п.) — не вынесена в
        // дебаг-панель, тот же статус, что у CollapseTiltMinDegrees и
        // подобных чисто визуальных констант этого класса. Общая для обоих
        // предупреждений — различается только пиковый цвет, не темп.
        private const float BombWarningPulseHz = 4f;

        private readonly TunnelGrid _grid;
        private readonly GridTraceTrail _trail;
        private readonly WorldGridProjection _projection;
        private readonly Transform _parent;
        public event Action WallBroken;
        private readonly Dictionary<GridCoordinate, GameObject> _tileObjects = new Dictionary<GridCoordinate, GameObject>();
        private readonly Material _templateMaterial;
        private readonly bool _useEmber;
        private readonly Dictionary<GridCoordinate, GameObject> _gems = new Dictionary<GridCoordinate, GameObject>();
        private readonly HashSet<GridCoordinate> _cleanFloors = new HashSet<GridCoordinate>();
        private static readonly int ModeId = Shader.PropertyToID("_Mode");
        private readonly TombEnvironmentCatalog _environmentCatalog;
        // Issue "Завести арт в игру": может быть null (ассет ещё не создан
        // Editor-скриптом/удалён) — в этом случае ApplyVisual падает
        // обратно на TileDebugColor для ВСЕХ плит, не только для None.
        private readonly TileArtCatalog _artCatalog;
        private bool _disposed;

        /// <summary>Ложь, если ни один шейдер не найден в этой сборке — визуал не создаёт геометрию и ничего не делает.</summary>
        public bool IsEnabled => _templateMaterial != null;

        // Задача «разрушение плиты»: MaterialPropertyBlock ОДИН, переиспользуется
        // на каждый вызов ApplyVisual/UpdateCrackOverlay (Clear() + заново
        // заполняется) — не аллоцируется на плиту и не на кадр, только сам
        // объект-контейнер создаётся один раз на всю жизнь TunnelDebugVisual.
        private readonly MaterialPropertyBlock _propertyBlock = new MaterialPropertyBlock();
        private readonly bool _supportsSmoothness;
        private readonly bool _supportsEmission;

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        // Оверлей трещин (задача «разрушение плиты», п.1: "непрерывный
        // оверлей трещин... одна общая маска на весь набор"). Null — как и
        // _templateMaterial, оборонительно: либо шейдер не найден на этой
        // сборке, либо TileArtCatalog.CrackMaskTexture ещё не подключена
        // (ArtIntegrationSetup не запускался) — в обоих случаях оверлей
        // просто не создаётся, распад по-прежнему виден (через
        // TileDebugColor.ResolveDecayGradient — тот путь не тронут).
        private readonly Material _crackOverlayMaterial;
        private readonly Dictionary<GridCoordinate, GameObject> _overlayObjects = new Dictionary<GridCoordinate, GameObject>();

        // Задача «разрушение плиты», п.2 (обвал в конце). Состояние
        // анимации хранится отдельно от Core.Tile — это чисто визуальный
        // проигрыш, Tile уже необратимо разрушена (IsDestroyed), геометрия
        // просто донашивает анимацию поверх уже случившегося факта.
        private readonly struct CollapseState
        {
            public CollapseState(Vector3 basePosition, Quaternion baseRotation, Quaternion tiltTarget)
            {
                BasePosition = basePosition;
                BaseRotation = baseRotation;
                TiltTarget = tiltTarget;
            }

            public Vector3 BasePosition { get; }
            public Quaternion BaseRotation { get; }
            public Quaternion TiltTarget { get; }
        }

        private readonly Dictionary<GridCoordinate, CollapseState> _collapseStates = new Dictionary<GridCoordinate, CollapseState>();
        private readonly Dictionary<GridCoordinate, float> _collapseElapsedSeconds = new Dictionary<GridCoordinate, float>();
        // Название не переименовано вслед за issue #260 (тот же "уже
        // провалился" трекинг теперь покрывает и IsBombCollapsed, не только
        // IsDestroyed, см. её использование в Tick()) — переименование ради
        // одной задачи расширило бы diff без функциональной пользы.
        private readonly HashSet<GridCoordinate> _previouslyDestroyed = new HashSet<GridCoordinate>();

        // Накопленное время — только для непрерывной визуальной пульсации
        // (см. UpdateCrackOverlay), синхронизировать с чем-то внешним не
        // нужно, важна только фаза синуса.
        private float _elapsedSeconds;

        // Задача «Ворота и Рычаги» (issue #193, владелец, 2026-09-01):
        // "закрытые Ворота указывают направление на свою открывашку" —
        // обязательное условие ("без него не реализовывать"), рычаг теперь
        // скрыт той же сигнатурой, что и ловушки, искать его наугад с
        // ценой в распад за каждое примеривание невозможно. Процедурная
        // геометрия (вытянутый куб-указатель, БЕЗ текстуры) — тот же
        // принцип "без арт-ассета", что партиклы PickupFeedback/осыпи
        // обвала: направление считается через Quaternion.LookRotation, не
        // требует UV/поворота текстуры, риска несовпадения "верха
        // картинки" с направлением здесь нет вовсе.
        private readonly Material _gateHintMaterial;
        private readonly Dictionary<GridCoordinate, GameObject> _gateDirectionHints = new Dictionary<GridCoordinate, GameObject>();

        // issue #191 (Спринт 12b, «Арт: палитра и визуальный язык»):
        // «простейшие стены и потолок вместо чёрной пустоты» по бокам и
        // сверху тоннеля — геометрия, не арт-контент (сам issue прямо
        // разделяет: контент не сочиняется агентом, здесь только
        // техническая интеграция). Тот же приём без текстуры/без коллайдера,
        // что подсказка направления на Ворота — переиспользует тот же
        // builtin Cube.fbx (см. GetGateHintMesh), плоский тёмный каменный
        // тон ("тёсаный камень", PRD §3) вместо арт-текстуры. Создаются один
        // раз на РЯД (не на плиту — в ряду несколько столбцов) реактивно
        // вместе с материализацией пола (см. OnTileMaterialized) — растут
        // сами вместе с TunnelGridReveal/сегментной генерацией, отдельного
        // драйвера не требуют.
        //
        // <b>Потолок НЕ реализован в этой правке — только боковые стены</b>
        // (найдено на реальном Android-билде, 2026-09-02). Камера забега
        // смотрит СВЕРХУ-ВНИЗ-ВПЕРЁД (высота 6, TunnelCameraController.
        // _heightOffset, тангаж 50°, TunnelCameraFollow.DefaultPitchDegrees) —
        // не коридорный вид "от первого лица", где потолок закрывал бы
        // только пустоту у верхнего края кадра. Горизонтальная плита-потолок
        // на любой высоте МЕЖДУ полом и камерой встаёт прямо на луч взгляда
        // камеры на пол и закрывает собой ВЕСЬ пол целиком — проверено на
        // устройстве: WallHeight=3f и WallHeight=1.1f дали БИТОВО ИДЕНТИЧНЫЙ
        // результат (сплошной градиент цвета стен на весь экран вместо
        // тоннеля), подтверждая, что дело не в высоте, а в самой идее
        // горизонтальной плиты для этого ракурса камеры. Боковые стены
        // (вертикальные, вдоль оси взгляда, не поперёк неё) этой проблеме не
        // подвержены — оставлены. Потолок убран целиком до отдельной задачи
        // с камера-осознанной геометрией (например, кольцо только у
        // горизонта/за пределами видимых рядов, а не плита прямо над каждым
        // материализованным рядом).
        private const float WallHeight = 1.1f;
        private const float WallThicknessShare = 0.15f; // доля TileSize — тонкая плита, не толстая стена

        // Баг с устройства (владелец, 2026-09-05, «расширить стены»): при
        // наведении на крайнюю плиту (столбец 0 или Width-1) ободок
        // подсветки (Movement.TilePreviewHighlighter) уходит под стену и
        // обрезается. Диагностика: внешний брусок ободка для крайней плиты
        // стоит РОВНО на границе сетки плит (±Width*0.5*TileSize — та же
        // формула, что halfWidth ниже), а стена ДО этой правки центрирована
        // на той же самой координате — их толщины (WallThicknessShare*TileSize
        // и TilePreviewHighlighter.FrameThickness) перекрываются почти
        // целиком, стена физически стоит поверх внутренней половины
        // ободка. Ширина прохода (Width=5 плит, GridTraceInputController)
        // не меняется — раздвигается только координата, на которую ставится
        // стена, сама плитка/сетка не трогается. Margin подобран так, чтобы
        // внутренняя грань стены оказалась строго за внешней гранью ободка
        // с запасом: минимум для касания — (WallThicknessShare +
        // TilePreviewHighlighter.FrameThickness/TileSize)/2 ≈ 0.105 при
        // TileSize=1 — взят с запасом до 0.15, видимый зазор ~0.045 TileSize.
        private const float WallOutwardMarginShare = 0.15f; // доля TileSize, добавляется к halfWidth только для стен
        private static readonly Color WallColor = new Color(45f / 255f, 32f / 255f, 22f / 255f);
        private readonly Material _wallMaterial;
        private readonly HashSet<int> _wallRows = new HashSet<int>();
        private readonly List<GameObject> _wallObjects = new List<GameObject>();

        // Владелец, 2026-09-05 («непроходимая плита обязана выглядеть
        // непроходимой», по итогам ручной проверки — «там где раньше была
        // скрытая стена пусть станет видимой»): раньше Tile.IsBlocked отличался
        // от обычного пола ТОЛЬКО текстурой/цветом (BlockedColor/
        // TileArtKind.Blocked) на той же плоской геометрии высотой TileHeight —
        // на бегу, с камеры сверху-вниз-вперёд, разница цвета на абсолютно
        // плоской плите не читалась как преграда, игрок упирался в
        // невидимую стену. Особенно заметно для Падающего камня (issue
        // #217, Tile.TransitionToBlocked) — единственного способа плите
        // СТАТЬ Blocked ПО ХОДУ ЗАБЕГА (раньше — только на генерации, где
        // игрок видит препятствие заранее и обходит, а не упирается).
        // Фикс — не новый арт-ассет (не в скоупе агента), а процедурная
        // геометрия по тому же принципу, что боковые стены/подсказка
        // направления на Ворота выше: переиспользует уже загруженный
        // _wallMaterial (тот же "тёсаный камень") и builtin Cube.fbx
        // (GetGateHintMesh) — булыжник поверх плиты, ощутимо приподнятый над
        // TileHeight, без коллайдера (тап должен по-прежнему попадать в
        // BoxCollider самой плиты, не в камень). Действует одинаково для
        // ЛЮБОГО источника Blocked — сгенерированной стены ('#' шаблона) и
        // рантайм-перехода (Падающий камень) — Resolve()-приоритет уже и
        // так был единым для обоих (see TileDebugColor/TileArtKindResolver),
        // это только геометрия.
        private const float BlockedObstructionHeight = 0.5f;
        private const float BlockedObstructionFootprintShare = 0.75f; // доля TileSize
        private const float BlockedObstructionRotationDegrees = 32f; // не выровнен по сетке — читается как булыжник, не как ещё одна плита
        private readonly Dictionary<GridCoordinate, GameObject> _blockedObstructions = new Dictionary<GridCoordinate, GameObject>();

        // Импортированные плиты имеют pivot на верхней поверхности (Y=0),
        // а резервный процедурный Cube — в геометрическом центре.
        private float FloorSurfaceHeight => _environmentCatalog != null ? 0f : TileHeight * 0.5f;

        public TunnelDebugVisual(TunnelGrid grid, GridTraceTrail trail, WorldGridProjection projection, Transform parent, bool useEmber = true)
        {
            _useEmber = useEmber;
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _trail = trail ?? throw new ArgumentNullException(nameof(trail));
            _projection = projection;
            _parent = parent;
            _environmentCatalog = TombEnvironmentCatalog.Load();
            _templateMaterial = CreateTemplateMaterial(_environmentCatalog?.SharedMaterial);
            _artCatalog = TileArtCatalog.Load();
            _crackOverlayMaterial = CreateCrackOverlayMaterial(_artCatalog?.CrackMaskTexture);
            _gateHintMaterial = CreateGateHintMaterial();
            _wallMaterial = CreateWallMaterial(_environmentCatalog?.SharedMaterial);

            if (_templateMaterial != null)
            {
                _templateMaterial.enableInstancing = true;
                _supportsSmoothness = _templateMaterial.HasProperty("_Smoothness");
                _supportsEmission = _templateMaterial.HasProperty("_EmissionColor");
                // Задача «разрушение плиты»: раньше EnableKeyword/DisableKeyword
                // дёргались НА ЭКЗЕМПЛЯРЕ материала конкретной плиты (у каждой
                // был свой). Материал теперь общий — переключать ключевое
                // слово поинстансно уже нельзя. Вместо этого ключевое слово
                // включено здесь ОДИН РАЗ навсегда, а "светится плита или
                // нет" решает per-instance _EmissionColor через
                // MaterialPropertyBlock (см. ApplyVisual) — чёрный цвет
                // эмиссии визуально неотличим от выключенной эмиссии.
                if (_supportsEmission) _templateMaterial.EnableKeyword("_EMISSION");
            }

            if (!IsEnabled)
            {
                Debug.LogWarning("TunnelDebugVisual: ни один шейдер не найден (Shader.Find вернул null для всех вариантов) — debug-визуализация плит отключена в этой сборке.");
                return;
            }

            _grid.TileMaterialized += OnTileMaterialized;

            // Реальный баг, подтверждён логами на устройстве (2026-08-14,
            // не гипотеза): TileMaterialized — идемпотентное событие
            // (стреляет один раз за координату навсегда, см.
            // TunnelGrid.GetOrCreateTile), а порядок Update() между
            // TunnelObstacleController (материализует TunnelGridReveal
            // рядов вперёд игрока) и TunnelDebugVisualController (создаёт
            // этот класс) Unity не гарантирует — тот же класс проблем, что
            // и с RunStarted/Awake/OnEnable (см. док-комментарии там).
            // Если reveal успевает материализовать плиты РАНЬШЕ подписки
            // выше, их события улетают в пустоту без второго шанса — эти
            // плиты остаются без GameObject НАВСЕГДА (не только до
            // следующего хода), визуально это была "одинокая плитка"
            // вместо всей раскрытой вперёд сетки. Раньше здесь бэкфиллился
            // только _trail.Path (пройденные клетки, на старте — одна
            // стартовая) — недостаточно, раскрытые-но-непосещённые плиты
            // TunnelGridReveal в него не попадают. Теперь бэкфиллим ВСЕ уже
            // материализованные на текущий момент плиты грида
            // (TunnelGrid.MaterializedTiles) — это надмножество Path,
            // накрывает и старт, и любой уже раскрытый перед игроком запас.
            // Сам race по Update()-порядку НЕ трогаем (точечный фикс
            // достаточен — см. TunnelGrid.MaterializedTiles).
            foreach (var tile in _grid.MaterializedTiles)
                OnTileMaterialized(tile);
        }

        /// <summary>
        /// Пересчитывает визуал всех созданных плит по их текущему
        /// состоянию и продвигает анимацию обрушения/пульсации.
        /// Не-op, если <see cref="IsEnabled"/> ложь.
        /// </summary>
        /// <param name="deltaSeconds">
        /// Реальное время с прошлого тика (задача «разрушение плиты») —
        /// нужно для анимации обвала (<see cref="DecayCollapseFeedback.CollapseDurationSeconds"/>)
        /// и фазы визуальной пульсации (см. <see cref="UpdateCrackOverlay"/>).
        /// </param>
        public void Tick(float deltaSeconds)
        {
            if (!IsEnabled) return;

            _elapsedSeconds += Mathf.Max(0f, deltaSeconds);

            var startCoordinate = _trail.Path[0];
            var currentCoordinate = _trail.CurrentPosition;

            foreach (var pair in _tileObjects)
            {
                var coordinate = pair.Key;
                var tileObject = pair.Value;
                var tile = _grid.GetOrCreateTile(coordinate);
                var state = new TileVisualState(
                    isStart: coordinate == startCoordinate,
                    isCurrentPosition: coordinate == currentCoordinate,
                    isDestroyed: tile.IsDestroyed,
                    isBlocked: tile.IsBlocked,
                    lethalTrap: tile.LethalTrap,
                    decayProgress01: tile.DecayProgress01,
                    // Владелец, 2026-09-05 «оставить только пять новых
                    // ловушек»: единый флаг вместо прежних раздельных
                    // isExplosiveTrapTrigger/isTimedTrapTrigger/activeTimedTrap —
                    // тот же набор триггеров, что в Movement.TrapRevealSystem.HasHiddenDanger.
                    isTrapTrigger: tile.ArrowWaveTargetRow.HasValue || tile.IsBombTrigger ||
                        tile.BladeTactTargetRow.HasValue || tile.IsFallingRockTrigger ||
                        tile.MovingWallTargetRow.HasValue,
                    isSanctuaryEntry: tile.IsSanctuaryEntry,
                    // Задача «тёплый набор плит» (владелец): «плитка с ключом
                    // и маной после сбора должна становиться обычной, ключ и
                    // кристалл маны пропадать». Tile.IsManaSource/IsGateVault
                    // сознательно НЕ сбрасываются в Core — сбор валюты
                    // (Currencies.TrailTileCurrencySystem) и партиклы
                    // (PickupFeedback) независимо читают эти флаги на том же
                    // GridTraceTrail.Advanced, порядок подписчиков не
                    // гарантирован (PickupFeedback явно избегает трогать
                    // TrailTileCurrencySystem по этой же причине, см. её
                    // doc-комментарий) — обнулять флаг оттуда было бы гонкой.
                    // Вместо этого визуальный слой сам скрывает иконку, как
                    // только плита пройдена трейлом (HasVisited) — тот же
                    // момент, что и начисление валюты, без мутации Tile.
                    isManaSource: tile.IsManaSource && !_trail.HasVisited(coordinate),
                    isGateVault: tile.IsGateVault && !_trail.HasVisited(coordinate),
                    isLever: tile.IsLever,
                    isGated: tile.IsGated,
                    isLeverGateOpen: tile.IsLeverGateOpen,
                    isAltar: tile.IsAltar,
                    isDangerSignatureRevealed: tile.IsDangerSignatureRevealed,
                    sanctuaryTile: tile.SanctuaryTile,
                    hasSarcophagus: tile.HasSarcophagus,
                    isBombWarningActive: tile.IsBombWarningActive,
                    isBombCollapsed: tile.IsBombCollapsed,
                    isFallingRockWarningActive: tile.IsFallingRockWarningActive);

                // Issue #260: дыра от Бомбы — тот же провальный пол/анимация
                // обвала, что и распад (см. doc-комментарий TileArtKind.BombHole) —
                // те же вызовы, объединённое условие, а не отдельная копия
                // веток ниже под IsBombCollapsed.
                var isDestroyedOrCollapsed = state.IsDestroyed || state.IsBombCollapsed;
                if (!_useEmber) UpdateFloorMesh(tileObject, coordinate, isDestroyedOrCollapsed);
                var kind = ApplyVisual(tileObject, coordinate, state);
                UpdateCrackOverlay(coordinate, kind, state);
                UpdateGateDirectionHint(coordinate, tileObject, tile);
                UpdateBlockedObstruction(coordinate, tileObject, state);

                if (isDestroyedOrCollapsed && !_previouslyDestroyed.Contains(coordinate))
                {
                    _previouslyDestroyed.Add(coordinate);
                    TriggerCollapse(coordinate, tileObject);
                }

                if (_collapseElapsedSeconds.ContainsKey(coordinate))
                    AdvanceCollapse(coordinate, tileObject, deltaSeconds);
            }
        }

        /// <summary>Отписывается от сетки и уничтожает всю созданную геометрию. Безопасно вызывать, даже если <see cref="IsEnabled"/> ложь.</summary>
        public void Dispose()
        {
            if (_disposed) return;

            if (IsEnabled)
            {
                _grid.TileMaterialized -= OnTileMaterialized;

                foreach (var tileObject in _tileObjects.Values)
                    DestroySafely(tileObject);
                _tileObjects.Clear();

                foreach (var overlayObject in _overlayObjects.Values)
                    DestroySafely(overlayObject);
                _overlayObjects.Clear();

                foreach (var hintObject in _gateDirectionHints.Values)
                    DestroySafely(hintObject);
                _gateDirectionHints.Clear();

                foreach (var obstructionObject in _blockedObstructions.Values)
                    DestroySafely(obstructionObject);
                _blockedObstructions.Clear();

                foreach (var wallObject in _wallObjects)
                    DestroySafely(wallObject);
                _wallObjects.Clear();
                _wallRows.Clear();

                _collapseStates.Clear();
                _collapseElapsedSeconds.Clear();
                _previouslyDestroyed.Clear();

                DestroySafely(_templateMaterial);
                if (_crackOverlayMaterial != null) DestroySafely(_crackOverlayMaterial);
                if (_gateHintMaterial != null) DestroySafely(_gateHintMaterial);
                if (_wallMaterial != null) DestroySafely(_wallMaterial);
            }

            _disposed = true;
        }

        private static void DestroySafely(UnityEngine.Object target)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEngine.Object.DestroyImmediate(target);
                return;
            }
#endif
            UnityEngine.Object.Destroy(target);
        }

        private void OnTileMaterialized(Tile tile)
        {
            if (_tileObjects.ContainsKey(tile.Coordinate)) return;

            var floorMesh = _environmentCatalog?.ResolveFloor(tile.Coordinate, tile.IsDestroyed);
            GameObject primitive;
            BoxCollider boxCollider;
            if (floorMesh != null)
            {
                primitive = new GameObject($"DebugTile {tile.Coordinate}");
                primitive.AddComponent<MeshFilter>().sharedMesh = floorMesh;
                primitive.AddComponent<MeshRenderer>();
                boxCollider = primitive.AddComponent<BoxCollider>();
                boxCollider.center = new Vector3(0f, -0.06f, 0f);
                boxCollider.size = new Vector3(1f, 0.12f, 1f);
            }
            else
            {
                primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
                primitive.name = $"DebugTile {tile.Coordinate}";
                boxCollider = primitive.GetComponent<BoxCollider>();
            }

            primitive.transform.SetParent(_parent, worldPositionStays: false);
            primitive.transform.position = _projection.ToWorldPosition(tile.Coordinate);
            primitive.transform.localScale = floorMesh != null
                ? new Vector3(_projection.TileSize, 1f, _projection.TileSize)
                : new Vector3(_projection.TileSize * TileScale, TileHeight, _projection.TileSize * TileScale);

            // Тап должен физически попадать в эту плитку (см. TileVisualMarker).
            // У FBX коллайдер добавляется явно; fallback Cube уже содержит свой.
            if (boxCollider == null) throw new InvalidOperationException("Tile BoxCollider was not created.");
            primitive.AddComponent<TileVisualMarker>().Initialize(tile.Coordinate);

            var renderer = primitive.GetComponent<Renderer>();
            // Задача «разрушение плиты»: sharedMaterial, не "new Material(...)"
            // на каждую плиту (см. doc-комментарий класса — обязательное
            // требование, ~100 плит на экране не должны рвать батчинг).
            if (renderer != null) renderer.sharedMaterial = _templateMaterial;

            _tileObjects[tile.Coordinate] = primitive;
            // Задача «тёплый набор плит»: выбор фиксируется один раз здесь,
            // не в ApplyVisual — иначе вариант/поворот "плавали" бы каждый
            // кадр, пока плита ещё Fresh (см. PickFreshVariant/ApplyVisual).
            _freshVariants[tile.Coordinate] = PickFreshVariant();

            CreateCrackOverlayObject(tile.Coordinate, primitive.transform.position);
            CreateWallSegmentsForRow(tile.Coordinate.Row);
        }

        private void UpdateFloorMesh(GameObject tileObject, GridCoordinate coordinate, bool isDestroyed)
        {
            if (_environmentCatalog == null) return;
            var meshFilter = tileObject.GetComponent<MeshFilter>();
            var expectedMesh = _environmentCatalog.ResolveFloor(coordinate, isDestroyed);
            if (meshFilter != null && expectedMesh != null && meshFilter.sharedMesh != expectedMesh)
                meshFilter.sharedMesh = expectedMesh;
        }

        // Задача «разрушение плиты»: небольшой зазор над верхней гранью
        // куба — избегает z-fighting между базовой текстурой плиты и
        // оверлеем трещин поверх неё.
        private const float CrackOverlayHeightOffset = 0.003f;

        // Задача «разрушение плиты», найдено на реальном Android-билде
        // (2026-09-01): `GameObject.CreatePrimitive(PrimitiveType.Quad)`
        // ВНУТРИ движка сам добавляет `MeshCollider` — на этой сборке класс
        // оказался вырезан стриппингом (тот же класс проблем, что уже ловили
        // на `Shader.Find` 2026-08-14, см. doc-комментарий класса), и на
        // устройстве это заваливало экран сотнями "Can't add component
        // because class 'MeshCollider' doesn't exist!" (Development Console
        // оверлей) — по одной на каждый созданный тайл. Тапу коллайдер
        // оверлея всё равно не нужен (см. TileVisualMarker на базовой
        // плите) — вместо CreatePrimitive строим GameObject вручную из
        // готового меша (тот же `Quad.fbx`, что использует сам CreatePrimitive
        // под капотом) и MeshRenderer, коллайдер вообще никогда не создаётся
        // и не уничтожается постфактум.
        private static Mesh _overlayQuadMesh;

        private static Mesh GetOverlayQuadMesh()
        {
            if (_overlayQuadMesh == null) _overlayQuadMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            return _overlayQuadMesh;
        }

        private void CreateCrackOverlayObject(GridCoordinate coordinate, Vector3 tileWorldPosition)
        {
            if (_crackOverlayMaterial == null) return;

            var overlay = new GameObject($"DebugTileCrackOverlay {coordinate}");
            overlay.AddComponent<MeshFilter>().sharedMesh = GetOverlayQuadMesh();
            overlay.AddComponent<MeshRenderer>();

            overlay.transform.SetParent(_parent, worldPositionStays: false);
            overlay.transform.position = tileWorldPosition + new Vector3(0f, FloorSurfaceHeight + CrackOverlayHeightOffset, 0f);
            // Фиксированный поворот, без учёта случайного 0/90/180/270°
            // Fresh-варианта (PickFreshVariant) — маска трещин не несёт
            // читаемого "верха" как иконки (ключ/Мана/т.п.), согласовывать
            // её поворот с полом не требуется для читаемости.
            overlay.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var overlayScale = _environmentCatalog != null ? 1f : TileScale;
            overlay.transform.localScale = new Vector3(_projection.TileSize * overlayScale, _projection.TileSize * overlayScale, 1f);

            var overlayRenderer = overlay.GetComponent<Renderer>();
            if (overlayRenderer != null) overlayRenderer.sharedMaterial = _crackOverlayMaterial;

            // Скрыт, пока UpdateCrackOverlay не найдёт прогресс распада > 0
            // (обычная нераспадающаяся плита не должна показывать трещины).
            overlay.SetActive(false);
            _overlayObjects[coordinate] = overlay;
        }

        // Задача «разрушение плиты»: обвал сдвигает плиту вниз на глубину,
        // заметно превышающую её собственную толщину (TileHeight) — должно
        // читаться как "провалилась", а не "чуть просела".
        private const float CollapseSinkDepth = 0.4f;
        private const float CollapseTiltMinDegrees = 20f;
        private const float CollapseTiltMaxDegrees = 45f;

        private void TriggerCollapse(GridCoordinate coordinate, GameObject tileObject)
        {
            var basePosition = tileObject.transform.position;
            var baseRotation = tileObject.transform.localRotation;

            // Случайная ось наклона в плоскости пола (не вокруг вертикали —
            // крен должен выглядеть как падение обломка, не как поворот на
            // месте) и случайный угол в разумных пределах.
            var tiltAxis = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f));
            if (tiltAxis.sqrMagnitude < 0.0001f) tiltAxis = Vector3.right;
            tiltAxis.Normalize();
            var tiltAngle = UnityEngine.Random.Range(CollapseTiltMinDegrees, CollapseTiltMaxDegrees);
            var tiltTarget = Quaternion.AngleAxis(tiltAngle, tiltAxis) * baseRotation;

            _collapseStates[coordinate] = new CollapseState(basePosition, baseRotation, tiltTarget);
            _collapseElapsedSeconds[coordinate] = 0f;

            if (_useEmber)
            {
                // The pool stays in the grid as the broken mesh tilts through it.
                var pool = EmberKit.Place(_parent, "Pool", basePosition);
                _propertyBlock.Clear();
                _propertyBlock.SetFloat(ModeId, 2);
                var lava = _artCatalog?.Get(TileArtKind.Lava);
                if (lava != null) _propertyBlock.SetTexture(BaseMapId, lava);
                pool.GetComponent<Renderer>().SetPropertyBlock(_propertyBlock);
                _wallObjects.Add(pool);
            }
            SpawnCollapseDebris(basePosition);
        }

        private void AdvanceCollapse(GridCoordinate coordinate, GameObject tileObject, float deltaSeconds)
        {
            var elapsed = _collapseElapsedSeconds[coordinate] + Mathf.Max(0f, deltaSeconds);
            _collapseElapsedSeconds[coordinate] = elapsed;

            var duration = Mathf.Max(0.01f, DecayCollapseFeedback.CollapseDurationSeconds);
            var t = Mathf.Clamp01(elapsed / duration);
            var eased = t * t; // ease-in — обвал ускоряется по ходу падения, не едет равномерно

            var collapse = _collapseStates[coordinate];
            tileObject.transform.position = collapse.BasePosition - Vector3.up * (CollapseSinkDepth * eased);
            tileObject.transform.localRotation = Quaternion.Slerp(collapse.BaseRotation, collapse.TiltTarget, eased);
            // t достигает 1 — анимация просто перестаёт продвигаться дальше
            // (elapsed продолжает расти, но eased уже зажат в 1), плита
            // остаётся в осевшей позе до конца забега. Из
            // _collapseElapsedSeconds координату намеренно не убираем —
            // иначе ApplyVisual на следующем Tick() отменил бы крен обратно
            // до TopFaceOrientationCorrectionDegrees (см. её ветку "else").
        }

        // Партиклы осыпи — тот же процедурный приём без арт-ассета, что
        // PickupFeedback.SpawnBurst (её doc-комментарий: "прямой запрос
        // владельца продукта... без единого арт-ассета"), тонировка — через
        // startColor.
        //
        // <b>Найдено на реальном Android-билде (2026-09-01), тот же класс
        // бага, что MeshCollider выше:</b> PickupFeedback НЕ назначает
        // материал вручную (полагается на дефолтный материал
        // ParticleSystemRenderer) — по её же комментарию это осознанный
        // выбор, "здесь его просто негде допустить" (Shader.Find). На ЭТОЙ
        // сборке дефолтный материал партикла оказался закрашен ярко-розовым
        // (классический Unity-фолбэк "шейдер не найден") — та же категория
        // риска шейдер-стриппинга, что уже ловили на "Universal Render
        // Pipeline/Lit" (2026-08-14) и на "Sprites/Default" в этой же задаче:
        // "дефолтный" не значит "всегда включённый в билд". Не трогаем
        // PickupFeedback (чужой, уже протестированный код, вне скоупа этой
        // задачи) — здесь материал назначается явно, тем же уже проверенным
        // и добавленным в Always Included Shaders "Sprites/Default"
        // (см. CreateCrackOverlayMaterial/BuildScript.FixRenderingConfiguration),
        // не третий новый шейдер, а переиспользование уже подтверждённого.
        private const float DebrisLifetimeSeconds = 0.7f;
        private static readonly Color DebrisColor = new Color(90f / 255f, 70f / 255f, 55f / 255f);
        private static Material _debrisMaterial;

        private static void SpawnCollapseDebris(Vector3 worldPosition)
        {
            var host = new GameObject("DebugTileCollapseDebris");
            host.transform.position = worldPosition;

            var particles = host.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.duration = DebrisLifetimeSeconds;
            main.loop = false;
            main.startLifetime = DebrisLifetimeSeconds;
            main.startSpeed = 1.2f;
            main.startSize = 0.12f;
            main.startColor = DebrisColor;
            main.gravityModifier = 1.5f; // осколки падают, не разлетаются в невесомости
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;

            if (_debrisMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader != null) _debrisMaterial = new Material(shader);
            }

            if (_debrisMaterial != null)
            {
                var particleRenderer = host.GetComponent<ParticleSystemRenderer>();
                if (particleRenderer != null) particleRenderer.sharedMaterial = _debrisMaterial;
            }

            UnityEngine.Object.Destroy(host, DebrisLifetimeSeconds + 0.2f);
        }

        // Задача «тёплый набор плит»: два рисунка обычной плиты — бесплатное
        // визуальное разнообразие пола, иначе однообразное повторение одной
        // картинки само становится читаемым ритмом. Поровну — третий
        // присланный вариант (tile-fresh-c) оказался дублем стадии распада
        // (не отдельным полом), удалён; веса ниже больше не нужны, но массив
        // оставлен ради единообразия с PickFreshVariant на случай, если
        // владелец пришлёт третий настоящий вариант позже.
        private static readonly int[] FreshVariantWeights = { 1, 1 };

        private readonly struct FreshTileVariant
        {
            public FreshTileVariant(int textureIndex, Quaternion rotation)
            {
                TextureIndex = textureIndex;
                Rotation = rotation;
            }

            public int TextureIndex { get; }
            public Quaternion Rotation { get; }
        }

        private readonly Dictionary<GridCoordinate, FreshTileVariant> _freshVariants = new Dictionary<GridCoordinate, FreshTileVariant>();

        private static FreshTileVariant PickFreshVariant()
        {
            var totalWeight = 0;
            foreach (var weight in FreshVariantWeights) totalWeight += weight;

            var roll = UnityEngine.Random.Range(0, totalWeight);
            var cursor = 0;
            var index = FreshVariantWeights.Length - 1;
            for (var i = 0; i < FreshVariantWeights.Length; i++)
            {
                cursor += FreshVariantWeights[i];
                if (roll < cursor) { index = i; break; }
            }

            // Случайный поворот на 0/90/180/270° (задача) — только у обычного
            // пола; у плит со смыслом (источники/сигнатуры/ворота/рычаг/
            // Алтарь/позиция игрока) ориентация постоянна, см. ApplyVisual.
            // TopFaceOrientationCorrectionDegrees складывается с этим шагом —
            // см. её doc-комментарий.
            var rotationSteps = UnityEngine.Random.Range(0, 4);
            return new FreshTileVariant(index, Quaternion.Euler(0f, TopFaceOrientationCorrectionDegrees + rotationSteps * 90f, 0f));
        }

        /// <summary>
        /// Владелец на билде «тёплый набор плит»: «почему все плитки
        /// перевёрнуты вверх ногами» — реальный баг, не показалось. Причина
        /// не в контенте, а в том, как <c>GameObject.CreatePrimitive(Cube)</c>
        /// разворачивает UV верхней грани: её V-ось (то, что художник рисует
        /// "верхом" картинки) у встроенного примитива Unity по умолчанию
        /// смотрит на -Z, а Row (глубина тоннеля, "вперёд/от камеры") — это
        /// +Z (см. <c>WorldGridProjection</c> — Row=+Z, doc-комментарий
        /// класса). При identity-повороте "верх" текстуры оказывался
        /// направлен К камере, а не ОТ неё — с прежними ненаправленными
        /// каменными текстурами этого никто не замечал, с направленными
        /// иконками (следы, ключ, кристалл) стало видно сразу. Поворот на
        /// 180° по Y выравнивает "верх" текстуры с "вперёд по тоннелю" —
        /// применяется КО ВСЕМ плитам (не только Fresh), см. места вызова.
        /// </summary>
        private const float TopFaceOrientationCorrectionDegrees = 180f;

        // 2026-08-18 ("ещё больше процедурного полиша без арта"): лёгкая
        // эмиссия поверх базового цвета — плитки заметно "светятся" под
        // Bloom (DebugVisuals.ScenePostProcessing) независимо от угла
        // падения света, не только от прямого освещения сцены. Оставлена
        // только для цветного fallback-режима (см. ApplyVisual) — поверх
        // настоящей текстуры равномерное белое свечение искажает сам арт,
        // а не подсвечивает его, как было задумано для плоского debug-цвета.
        private const float EmissionIntensity = 0.35f;

        /// <summary>
        /// Issue "Завести арт в игру": текстура из <see cref="_artCatalog"/>
        /// по <see cref="TileArtKindResolver"/>, если она есть — иначе
        /// прежний однотонный <see cref="TileDebugColor"/> (тот же
        /// оборонительный fallback, что и на отсутствующий шейдер, см.
        /// doc-комментарий класса). Ветвление "что показывать когда" не
        /// менялось — только источник (текстура вместо Color) для тех
        /// состояний, для которых в пакете есть готовый арт.
        ///
        /// <b>Задача «разрушение плиты»:</b> раньше писала прямо в
        /// <c>renderer.material</c> (свой экземпляр на каждую плиту) —
        /// теперь заполняет переиспользуемый <see cref="_propertyBlock"/> и
        /// применяет его к <c>renderer.sharedMaterial</c> (см.
        /// doc-комментарий класса). Возвращает вычисленный
        /// <see cref="TileArtKind"/> — нужен вызывающему <see cref="Tick"/>
        /// для <see cref="UpdateCrackOverlay"/>, чтобы не резолвить состояние
        /// дважды.
        /// </summary>
        private TileArtKind ApplyVisual(GameObject tileObject, GridCoordinate coordinate, TileVisualState state)
        {
            var kind = TileArtKindResolver.Resolve(state);
            if (_useEmber)
            {
                if (!state.IsDestroyed && state.LethalTrap == LethalTrapType.Lava)
                    kind = TileArtKind.Lava;
                // Fresh slabs have a fixed transform and mesh until the first damage.
                if (kind == TileArtKind.Fresh && state.DecayProgress01 <= 0f)
                {
                    if (!_cleanFloors.Add(coordinate)) return kind;
                }
                else _cleanFloors.Remove(coordinate);
            }
            var renderer = tileObject.GetComponent<Renderer>();
            if (renderer == null) return TileArtKind.None;

            Texture2D texture;
            if (kind == TileArtKind.Fresh && _artCatalog != null)
            {
                var variant = _freshVariants.TryGetValue(coordinate, out var v) ? v : new FreshTileVariant(0, Quaternion.identity);
                texture = _artCatalog.GetFreshVariant(variant.TextureIndex);
                // Во время анимации обвала (см. AdvanceCollapse) поворотом
                // владеет она — Fresh здесь означает "ещё не разрушена",
                // конфликта нет (обвал начинается только на IsDestroyed).
                tileObject.transform.localRotation = variant.Rotation;
            }
            else
            {
                // Плиты со смыслом (источники/сигнатуры/ворота/рычаг/Алтарь/
                // позиция игрока) — ориентация постоянна (задача), даже если
                // эта же плита раньше была повёрнутым Fresh-полом. НЕ
                // Quaternion.identity — см. TopFaceOrientationCorrectionDegrees.
                // Destroyed — тоже сюда, но AdvanceCollapse перезапишет
                // rotation следом в этом же Tick(), если обвал уже идёт.
                tileObject.transform.localRotation = Quaternion.Euler(0f, TopFaceOrientationCorrectionDegrees, 0f);
                texture = kind != TileArtKind.None && _artCatalog != null ? _artCatalog.Get(kind) : null;
            }

            _propertyBlock.Clear();
            if (_useEmber)
            {
                if (kind == TileArtKind.ManaSource)
                {
                    if (!_gems.ContainsKey(coordinate))
                        _gems.Add(coordinate, EmberKit.Place(tileObject.transform, "Mana", tileObject.transform.position));
                }
                else if (_gems.TryGetValue(coordinate, out var gem))
                {
                    _gems.Remove(coordinate);
                    DestroySafely(gem);
                }

                var filter = tileObject.GetComponent<MeshFilter>();
                if (EmberKit.IsStone(kind) || (kind == TileArtKind.TriggerSignature && texture != null))
                {
                    int seed = coordinate.Row * 37 + coordinate.Column * 13 + coordinate.Row * coordinate.Column;
                    var mesh = EmberKit.Floor(state.DecayProgress01, seed % 5 == 0);
                    if (filter.sharedMesh != mesh) filter.sharedMesh = mesh;
                    if (renderer.sharedMaterial != EmberKit.Stone) renderer.sharedMaterial = EmberKit.Stone;
                    if (!_collapseElapsedSeconds.ContainsKey(coordinate))
                        tileObject.transform.localRotation = kind == TileArtKind.Fresh ? Quaternion.Euler(0, (seed % 4) * 90, 0) : Quaternion.identity;
                    float mode = kind switch
                    {
                        TileArtKind.CurrentPosition => 1,
                        TileArtKind.Lava => 2,
                        TileArtKind.ManaSource => 3,
                        TileArtKind.Blocked => 4,
                        TileArtKind.TriggerSignature => 5,
                        TileArtKind.Destroyed or TileArtKind.BombHole => 6,
                        _ => 0
                    };
                    _propertyBlock.SetFloat(ModeId, mode);
                    if (texture != null && (mode == 2 || mode == 5)) _propertyBlock.SetTexture(BaseMapId, texture);
                    renderer.SetPropertyBlock(_propertyBlock);
                    return kind;
                }
                UpdateFloorMesh(tileObject, coordinate, false);
                if (renderer.sharedMaterial != _templateMaterial) renderer.sharedMaterial = _templateMaterial;
            }
            if (texture != null)
            {
                // _BaseMap/_MainTex и _BaseColor/_Color выставлены ОБА —
                // MaterialPropertyBlock молча игнорирует имя свойства,
                // которого нет в шейдере назначенного материала, это
                // безопасно и покрывает все три варианта из
                // CreateTemplateMaterial (URP/Lit, Standard, Unlit/Color)
                // одним и тем же кодом без ветвления по типу шейдера.
                // Босс переиспользует текстуру Алтаря, но не её белый тон —
                // см. doc-комментарий BossArtTint. Единственное исключение
                // из "текстура показывается как есть" в этом методе.
                // Задача 5 (правка из отчёта Задачи 4): Бомба и Падающий
                // камень делят TileArtKind.BombWarning, но не тинт — см.
                // doc-комментарий FallingRockWarningPulseTint. Приоритет
                // Бомбы, если оба состояния почему-то истинны одновременно —
                // тот же порядок, что уже действует в TileArtKindResolver.Resolve
                // (IsBombWarningActive проверяется раньше IsFallingRockWarningActive).
                var textureTint = kind == TileArtKind.SanctuaryEntry ? BossArtTint
                    : kind == TileArtKind.BombWarning && state.IsBombWarningActive ? ComputeBombWarningPulseTint()
                    : kind == TileArtKind.BombWarning && state.IsFallingRockWarningActive ? ComputeFallingRockWarningPulseTint()
                    : Color.white;
                _propertyBlock.SetTexture(BaseMapId, texture);
                _propertyBlock.SetTexture(MainTexId, texture);
                _propertyBlock.SetColor(BaseColorId, textureTint);
                _propertyBlock.SetColor(ColorId, textureTint);
                if (_supportsSmoothness) _propertyBlock.SetFloat(SmoothnessId, 0.35f);
                if (_supportsEmission) _propertyBlock.SetColor(EmissionColorId, Color.black);
            }
            else
            {
                var color = TileDebugColor.Resolve(state);
                _propertyBlock.SetColor(BaseColorId, color);
                _propertyBlock.SetColor(ColorId, color);
                if (_supportsSmoothness) _propertyBlock.SetFloat(SmoothnessId, 0.55f);
                if (_supportsEmission) _propertyBlock.SetColor(EmissionColorId, color * EmissionIntensity);
            }

            renderer.SetPropertyBlock(_propertyBlock);
            return kind;
        }

        /// <summary>Issue #260 — см. <see cref="BombWarningPulseTint"/>. Синус 0..1 по <see cref="_elapsedSeconds"/>, лерп белый→тревожный тон.</summary>
        private Color ComputeBombWarningPulseTint()
        {
            var phase01 = Mathf.Sin(_elapsedSeconds * BombWarningPulseHz * Mathf.PI * 2f) * 0.5f + 0.5f;
            return Color.Lerp(Color.white, BombWarningPulseTint, phase01);
        }

        /// <summary>Задача 5 — см. <see cref="FallingRockWarningPulseTint"/>. Та же фаза/частота, что у Бомбы, другой пиковый цвет — темп предупреждения одинаков, читаемый отличительный признак только цвет.</summary>
        private Color ComputeFallingRockWarningPulseTint()
        {
            var phase01 = Mathf.Sin(_elapsedSeconds * BombWarningPulseHz * Mathf.PI * 2f) * 0.5f + 0.5f;
            return Color.Lerp(Color.white, FallingRockWarningPulseTint, phase01);
        }

        /// <summary>
        /// Задача «разрушение плиты», п.1 и п.3: непрерывный оверлей трещин
        /// (альфа = <see cref="Tile.DecayProgress01"/>, не дискретный
        /// <see cref="TileArtKind"/>) плюс визуальная половина пульсации в
        /// последней трети распада (звук/вибро — <see cref="DecayPulseController"/>).
        /// Видим только там, куда доходит <see cref="TileArtKindResolver.ResolveDecayGradient"/>
        /// (сейчас — всегда <see cref="TileArtKind.Fresh"/>) — на структурных
        /// плитах (стена/ловушка/источник/Алтарь/...) распад не рисуется
        /// вовсе, тот же порядок приоритета, что у самого резолвера, а не
        /// отдельный параллельный список веток, который мог бы разойтись с
        /// ним со временем.
        /// </summary>
        private void UpdateCrackOverlay(GridCoordinate coordinate, TileArtKind kind, TileVisualState state)
        {
            if (!_overlayObjects.TryGetValue(coordinate, out var overlay)) return;

            var progress01 = Mathf.Clamp01(state.DecayProgress01);
            var visible = kind == TileArtKind.Fresh && progress01 > 0f;

            if (overlay.activeSelf != visible) overlay.SetActive(visible);
            if (!visible) return;

            var pulseBoost = 0f;
            if (state.IsCurrentPosition && progress01 >= DecayPulseController.LastThirdThreshold01)
            {
                var withinLastThird01 = Mathf.InverseLerp(DecayPulseController.LastThirdThreshold01, 1f, progress01);
                // Частота пульса растёт вместе с прогрессом — тот же принцип
                // учащения, что у DecayPulseController.Update() для
                // звука/вибро (оба — визуальная и звуко-вибро половины
                // ОДНОГО непрерывного сигнала, задача п.3).
                var pulseFrequencyHz = Mathf.Lerp(2f, 9f, withinLastThird01);
                pulseBoost = (Mathf.Sin(_elapsedSeconds * pulseFrequencyHz * Mathf.PI * 2f) * 0.5f + 0.5f) * 0.35f * withinLastThird01;
            }

            var alpha = Mathf.Clamp01(progress01 + pulseBoost);

            var overlayRenderer = overlay.GetComponent<Renderer>();
            if (overlayRenderer == null) return;

            _propertyBlock.Clear();
            _propertyBlock.SetColor(ColorId, new Color(1f, 1f, 1f, alpha));
            overlayRenderer.SetPropertyBlock(_propertyBlock);
        }

        // Высота над плитой (тот же принцип, что CrackOverlayHeightOffset —
        // зазор от верхней грани куба, чтобы не резать полигоны насквозь);
        // указатель ощутимо выше оверлея трещин — гейт-плита их не носит
        // одновременно (Gated не распадается, см. TileDebugColor/
        // TileArtKindResolver — LethalTrap/градиент распада проверяются
        // раньше и уже "заняты" другими типами плит), но высота на всякий
        // случай разведена.
        private const float GateHintHeightOffset = 0.06f;
        private const float GateHintLength = 0.5f; // доля от TileSize
        private const float GateHintThickness = 0.08f; // доля от TileSize

        /// <summary>
        /// Issue #193 (владелец, 2026-09-01): "закрытые Ворота указывают
        /// направление на свою открывашку" — обязательное условие задачи,
        /// без него рычаг (теперь скрытый той же сигнатурой, что и ловушки)
        /// пришлось бы искать наугад, а каждое примеривание стоит игроку
        /// распада — без подсказки поиск был бы невыгоден и игрок бы его
        /// не предпринимал. Процедурный вытянутый куб-указатель (см.
        /// doc-комментарий <see cref="_gateHintMaterial"/>) — создаётся
        /// лениво при первом Tick(), где плита оказывается Gated с известной
        /// <see cref="Tile.LeverCoordinate"/> (тот же принцип "по требованию
        /// из реального Tile.cs", что overlay трещин), дальше только
        /// включается/выключается вместе с <see cref="Tile.IsLeverGateOpen"/>
        /// — открытые Ворота уже не тайна, подсказка не нужна.
        /// </summary>
        private void UpdateGateDirectionHint(GridCoordinate coordinate, GameObject tileObject, Tile tile)
        {
            if (_gateHintMaterial == null) return;
            if (!tile.IsGated || !tile.LeverCoordinate.HasValue)
            {
                // Плита перестала бы быть Gated только при полном
                // пересборе сетки нового забега (Dispose очищает всё) — но
                // защищаемся симметрично на случай уже созданной подсказки.
                if (_gateDirectionHints.TryGetValue(coordinate, out var staleHint)) staleHint.SetActive(false);
                return;
            }

            if (!_gateDirectionHints.TryGetValue(coordinate, out var hint))
            {
                hint = CreateGateDirectionHint(coordinate, tileObject.transform.position, tile.LeverCoordinate.Value);
                _gateDirectionHints[coordinate] = hint;
            }

            if (hint == null) return;
            hint.SetActive(!tile.IsLeverGateOpen);
        }

        private GameObject CreateGateDirectionHint(GridCoordinate gateCoordinate, Vector3 gateWorldPosition, GridCoordinate leverCoordinate)
        {
            var hint = new GameObject($"DebugGateDirectionHint {gateCoordinate}");
            hint.transform.SetParent(_parent, worldPositionStays: false);

            var leverWorldPosition = _projection.ToWorldPosition(leverCoordinate);
            var direction = leverWorldPosition - gateWorldPosition;
            direction.y = 0f;
            // Рычаг и Ворота физически не могут совпасть координатой (issue
            // #193/SegmentTemplate.ValidateLeverGates), но защищаемся от
            // вырожденного вектора на случай будущих изменений генерации.
            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.forward;

            hint.transform.position = gateWorldPosition + Vector3.up * (FloorSurfaceHeight + GateHintHeightOffset);
            hint.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            hint.transform.localScale = new Vector3(
                _projection.TileSize * GateHintThickness,
                _projection.TileSize * GateHintThickness,
                _projection.TileSize * GateHintLength);

            var meshFilter = hint.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = GetGateHintMesh();
            hint.AddComponent<MeshRenderer>().sharedMaterial = _gateHintMaterial;
            // Ни один Collider не добавляется вообще (тот же приём, что
            // GetOverlayQuadMesh — прямая сборка меша в обход
            // GameObject.CreatePrimitive, где Unity сама цепляет коллайдер) —
            // тап должен попадать только в BoxCollider базовой плиты.

            return hint;
        }

        /// <summary>
        /// Владелец, 2026-09-05 («непроходимая плита обязана выглядеть
        /// непроходимой»): булыжник поверх Blocked-плиты — лениво создаётся
        /// при первом Tick(), где плита оказывается Blocked (тот же приём
        /// "по требованию из реального Tile.cs", что оверлей трещин/
        /// подсказка направления на Ворота выше), дальше только
        /// включается/выключается вместе с <see cref="TileVisualState.IsBlocked"/>
        /// — действует одинаково для стены с генерации ('#' шаблона) и для
        /// рантайм-перехода <see cref="Tile.TransitionToBlocked"/> (Падающий
        /// камень, issue #217), симметрично для обоих источников.
        /// </summary>
        private void UpdateBlockedObstruction(GridCoordinate coordinate, GameObject tileObject, TileVisualState state)
        {
            if (_wallMaterial == null) return;

            // Issue #260: дыра от Бомбы физически Blocked (непроходима), но
            // визуально это провал В полу, не обломок камня НАД полом — не
            // должна получать тот же "булыжник", что обычные стены/Падающий
            // камень (issue #217). Текстура/анимация обвала уже несут всю
            // визуальную нагрузку "здесь нельзя пройти" для этой плиты.
            if (!state.IsBlocked || state.IsBombCollapsed)
            {
                if (_blockedObstructions.TryGetValue(coordinate, out var staleObstruction) && staleObstruction.activeSelf)
                {
                    staleObstruction.SetActive(false);
                    if (!state.IsBlocked && !state.IsBombCollapsed) WallBroken?.Invoke();
                }
                return;
            }

            if (!_blockedObstructions.TryGetValue(coordinate, out var obstruction))
            {
                obstruction = CreateBlockedObstruction(coordinate, tileObject.transform.position);
                _blockedObstructions[coordinate] = obstruction;
            }

            if (obstruction != null) obstruction.SetActive(true);
        }

        private GameObject CreateBlockedObstruction(GridCoordinate coordinate, Vector3 tileWorldPosition)
        {
            if (_useEmber)
            {
                var seal = EmberKit.Place(_parent, EmberKit.Obstacle(coordinate.Row, coordinate.Column), tileWorldPosition);
                float height = .78f + .11f * ((coordinate.Row + coordinate.Column * 2) % 3);
                seal.transform.localScale = new Vector3(1, height, 1);
                return seal;
            }
            var obstruction = new GameObject($"DebugBlockedObstruction {coordinate}");
            obstruction.transform.SetParent(_parent, worldPositionStays: false);
            obstruction.transform.position = tileWorldPosition + Vector3.up * (FloorSurfaceHeight + BlockedObstructionHeight * 0.5f);
            // Не выровнен по осям сетки — читается как обломок камня, а не
            // ещё одна аккуратная плита пола (та же логика, что у соседних
            // процедурных объектов этого класса — без арт-ассета, но не
            // должен выглядеть как баг геометрии).
            obstruction.transform.rotation = Quaternion.Euler(0f, BlockedObstructionRotationDegrees, 0f);
            obstruction.transform.localScale = new Vector3(
                _projection.TileSize * BlockedObstructionFootprintShare,
                BlockedObstructionHeight,
                _projection.TileSize * BlockedObstructionFootprintShare);

            var meshFilter = obstruction.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = GetGateHintMesh();
            obstruction.AddComponent<MeshRenderer>().sharedMaterial = _wallMaterial;
            // Ни один Collider не добавляется вообще (тот же приём, что
            // подсказка направления на Ворота выше) — тап должен по-прежнему
            // попадать только в BoxCollider самой плиты, не в булыжник поверх.

            return obstruction;
        }

        // Тот же приём, что GetOverlayQuadMesh — берём готовый Cube.fbx
        // напрямую из Resources.GetBuiltinResource, минуя
        // GameObject.CreatePrimitive (сама добавляет коллайдер, см.
        // doc-комментарий класса про баг MeshCollider 2026-09-01).
        private static Mesh _gateHintMesh;

        private static Mesh GetGateHintMesh()
        {
            if (_gateHintMesh == null) _gateHintMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            return _gateHintMesh;
        }

        /// <summary>
        /// Стены слева/справа на один ряд (issue #191, часть — потолок вне
        /// скоупа этой правки, см. её doc-комментарий у <see cref="WallHeight"/>)
        /// — не-op, если материал недоступен на этой сборке (тот же
        /// оборонительный принцип, что и у остальных опциональных материалов
        /// класса) или ряд уже получил свой комплект (несколько столбцов
        /// одного ряда материализуются по отдельности, стены — общие на весь
        /// ряд).
        /// </summary>
        private void CreateWallSegmentsForRow(int row)
        {
            if (_wallMaterial == null) return;
            if (!_wallRows.Add(row)) return;

            var tileSize = _projection.TileSize;
            // Только для размещения стен — не влияет на _projection/сетку
            // плит и не меняет ширину прохода (см. doc-комментарий
            // WallOutwardMarginShare).
            var halfWidth = _projection.Width * 0.5f * tileSize + WallOutwardMarginShare * tileSize;
            var centerZ = (row + 0.5f) * tileSize;
            var thickness = WallThicknessShare * tileSize;

            if (_useEmber)
            {
                if (row == 0)
                {
                    _wallObjects.Add(EmberKit.Place(_parent, "Stairs", Vector3.zero));
                    for (int entrance = -5; entrance < 0; entrance++) CreateWallSegmentsForRow(entrance);
                }
                string module = (row + 4) % 4 == 2 ? "Sconce" : "Wall";
                foreach (int side in new[] { -1, 1 })
                {
                    var position = new Vector3(side * (halfWidth + .56f), 0, centerZ);
                    var wall = EmberKit.Place(_parent, module, position, 90 * side);
                    _wallObjects.Add(wall);
                }
                return;
            }
            if (_environmentCatalog?.WallStraight != null)
            {
                _wallObjects.Add(CreateStructureMesh(
                    $"DebugWallLeft row{row}",
                    _environmentCatalog.WallStraight,
                    new Vector3(-halfWidth, 0f, centerZ),
                    Quaternion.Euler(0f, 90f, 0f),
                    new Vector3(tileSize, 1f, tileSize)));
                _wallObjects.Add(CreateStructureMesh(
                    $"DebugWallRight row{row}",
                    _environmentCatalog.WallStraight,
                    new Vector3(halfWidth, 0f, centerZ),
                    Quaternion.Euler(0f, 90f, 0f),
                    new Vector3(tileSize, 1f, tileSize)));
                return;
            }

            _wallObjects.Add(CreateStructureCube(
                $"DebugWallLeft row{row}",
                new Vector3(-halfWidth, WallHeight * 0.5f, centerZ),
                new Vector3(thickness, WallHeight, tileSize)));
            _wallObjects.Add(CreateStructureCube(
                $"DebugWallRight row{row}",
                new Vector3(halfWidth, WallHeight * 0.5f, centerZ),
                new Vector3(thickness, WallHeight, tileSize)));
        }

        private GameObject CreateStructureMesh(string name, Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var structure = new GameObject(name);
            structure.transform.SetParent(_parent, worldPositionStays: false);
            structure.transform.position = position;
            structure.transform.rotation = rotation;
            structure.transform.localScale = scale;
            structure.AddComponent<MeshFilter>().sharedMesh = mesh;
            structure.AddComponent<MeshRenderer>().sharedMaterial = _wallMaterial;
            return structure;
        }

        // Тот же приём, что подсказка направления на Ворота — переиспользует
        // тот же builtin Cube.fbx (GetGateHintMesh), ни один Collider не
        // добавляется вовсе (стены/потолок не тап-цель).
        private GameObject CreateStructureCube(string name, Vector3 position, Vector3 scale)
        {
            var structure = new GameObject(name);
            structure.transform.SetParent(_parent, worldPositionStays: false);
            structure.transform.position = position;
            structure.transform.localScale = scale;
            structure.AddComponent<MeshFilter>().sharedMesh = GetGateHintMesh();
            structure.AddComponent<MeshRenderer>().sharedMaterial = _wallMaterial;
            return structure;
        }

        private static Material CreateWallMaterial(Material source)
        {
            var material = CreateTemplateMaterial(source);
            if (material == null) return null;

            if (source == null) material.color = WallColor;
            return material;
        }

        private static Material CreateTemplateMaterial(Material source = null)
        {
            if (source != null) return new Material(source);
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Unlit/Color");
            return shader != null ? new Material(shader) : null;
        }

        /// <summary>
        /// Задача «разрушение плиты»: <c>Sprites/Default</c> — не
        /// URP-специфичный шейдер, встроен в Unity практически всегда
        /// (даже когда URP-стриппинг на устройстве вырезает
        /// "Universal Render Pipeline/Lit", см. doc-комментарий класса про
        /// баг 2026-08-14), поддерживает альфа-блендинг "из коробки" (в
        /// отличие от непрозрачного <c>Unlit/Color</c> — последнего резерва
        /// <see cref="CreateTemplateMaterial"/>) и имеет ровно те свойства
        /// (<c>_MainTex</c>/<c>_Color</c>), которые нужны для маски трещин.
        /// Не собственный HLSL-шейдер — риск ошибки компиляции без
        /// возможности быстро итерировать в этом окружении не оправдан для
        /// декоративного оверлея. Null, если даже этот шейдер недоступен —
        /// вызывающий код просто не создаёт оверлей (см. <see cref="CreateCrackOverlayObject"/>),
        /// та же оборонительная логика, что у отсутствующего базового шейдера.
        /// </summary>
        private static Material CreateCrackOverlayMaterial(Texture2D crackMask)
        {
            if (crackMask == null) return null;

            var shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;

            var material = new Material(shader) { mainTexture = crackMask, color = Color.white };
            material.enableInstancing = true;
            return material;
        }

        // Ярко-голубой (циан) — не пересекается ни с одним уже занятым
        // цветом debug-палитры (TileDebugColor): опасность/сигнатуры —
        // сизо-фиолетовый/оливково-жёлтый/пурпур, ворота — янтарный,
        // источники — фиолетовый/медный. Циан читается как явно
        // служебная/навигационная подсказка, не игровая сущность.
        private static readonly Color GateHintColor = new Color(0.2f, 0.9f, 1f);

        /// <summary>
        /// Материал для указателя направления на рычаг (issue #193) — тот
        /// же fallback-список шейдеров, что <see cref="CreateTemplateMaterial"/>
        /// (уже подтверждён на устройстве, уже в Always Included Shaders,
        /// см. <c>BuildScript.FixRenderingConfiguration</c>) — не текстура,
        /// поэтому не нужен отдельный шейдер, как у оверлея трещин.
        /// </summary>
        private static Material CreateGateHintMaterial()
        {
            var material = CreateTemplateMaterial();
            if (material == null) return null;

            material.color = GateHintColor;
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", GateHintColor * 0.6f); // заметен даже в тени — тот же приём, что EmissionIntensity у цветного фолбэка
            }
            material.enableInstancing = true;
            return material;
        }
    }
}
