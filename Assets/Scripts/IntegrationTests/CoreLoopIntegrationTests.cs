using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using Burmalda.Altar;
using Burmalda.Artifacts;
using Burmalda.Bootstrap;
using Burmalda.Camp;
using Burmalda.Core;
using Burmalda.Currencies;
using Burmalda.Decay;
using Burmalda.Movement;
using Burmalda.Sanctuary;
using Burmalda.RunLifecycle;
using Burmalda.Generation;
using Burmalda.Platform;
using Burmalda.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace Burmalda.IntegrationTests
{
    /// <summary>
    /// E2e-интеграция core loop (PRD раздел 4, issue #29): "Проверить полную
    /// связку систем: тоннель → ловушки → множитель → Алтарь/Ритуал → Зал
    /// Реликвии → возврат/кэш-аут → Лагерь." "Зал Реликвии" — устаревший
    /// v4/v5-термин; с v6 эта стадия core loop — встреча с Боссом (см.
    /// docs/wiki/roadmap.md, «продолжение» о замене Зала Реликвии Боссом),
    /// проверяется здесь как Святилище (<c>Sanctuary.SanctuaryRunSystem</c>).
    ///
    /// <b>Переработан задачей "композиционный корень RunBootstrap"</b>: до неё
    /// этот тест вручную конструировал каждую систему в порядке, скопированном
    /// из реальных Controller'ов (<c>CurrencyController.RebuildRunSystems</c>
    /// и т.д.) — и БЫЛ фактическим эталоном этого порядка (задача сама так
    /// его называет), но не проверял, что реальная игра вообще способна
    /// собрать эти системы через MonoBehaviour-компоненты — только то, что
    /// сами системы совместимы друг с другом. Теперь тест собирает GameObject
    /// ровно так, как это происходит в реальной сцене (<c>GridTraceInputController</c>
    /// + уже размещённые там <c>TrailDecayController</c>/<c>RunController</c>
    /// + <see cref="RunBootstrap"/>, который донабирает
    /// Currency/Altar/Sanctuary/Camp/Lever), и дальше взаимодействует ТОЛЬКО через
    /// публичный API реальных Controller'ов — если сборка когда-нибудь
    /// сломается (неверный порядок AddComponent, отсутствующая зависимость),
    /// этот тест упадёт первым, а не только на реальном устройстве.
    ///
    /// Приватные <c>Awake</c>/<c>Update</c> вызываются рефлексией — вне Play
    /// Mode Unity не вызывает их сама даже после <c>AddComponent</c> (тот же
    /// принцип, что в <c>Movement.Tests.GridTraceInputControllerTapTests</c>/
    /// <c>Bootstrap.Tests.RunBootstrapTests</c>).
    ///
    /// Числа (требуемая энергия Босса, стоимость апгрейда Тотема) — НЕ
    /// реальные балансные константы (`Sanctuary.Sanctuary.DefaultCollapseRowsPerSecond`
    /// и т.п., черновые/предмет Спринта 10) — тест проверяет ПРОВОДКУ систем
    /// друг к другу, а не баланс, поэтому использует заведомо большой запас
    /// Маны вместо точного попадания в порог.
    ///
    /// <b>Переработан задачей по экономике "Мана как доход забега, Монеты
    /// только в Лагере" (PRD v9)</b>: в забеге больше нет отдельного
    /// накопителя Монет (обычные плиты тоже начисляют Ману через
    /// <see cref="TrailManaIncomeSystem"/>) и нет постоянного кошелька
    /// Кристаллов — точные числа Маны ПОСЛЕ обхода ловушки намеренно
    /// не проверяются равенством (зависят от множителя на каждом шаге,
    /// который сам по себе не предмет этого теста, к тому же теперь
    /// инкапсулирован внутри CurrencyController — не читается напрямую) —
    /// только тем, что они выросли.
    /// </summary>
    public class CoreLoopIntegrationTests
    {
        private const int Width = 5;

        private GameObject _inputObject;
        private GameObject _bootstrapObject;
        private GridTraceInputController _input;
        private RunBootstrap _bootstrap;

        [TearDown]
        public void TearDown()
        {
            if (_bootstrapObject != null) Object.DestroyImmediate(_bootstrapObject);
            if (_inputObject != null) Object.DestroyImmediate(_inputObject);
            Burmalda.Core.RunEffects.Current = Burmalda.Core.RunEffects.Neutral; // Алтарь подставляет эффекты билда — не оставляем их другим тестам
        }

        /// <summary>
        /// Собирает ровно ту топологию, что в реальной сцене: GridTraceInputController
        /// + TrailDecayController/RunController (уже размещены на сцене — см.
        /// doc-комментарий RunBootstrap) на одном GameObject, RunBootstrap —
        /// на отдельном (как самобутстрап в реальной игре), донабирающий
        /// Currency/Altar/Sanctuary/Camp/Lever на GameObject GridTraceInputController.
        /// </summary>
        private void SetUp()
        {
            _inputObject = new GameObject("CoreLoop_Input");
            _input = _inputObject.AddComponent<GridTraceInputController>();
            InvokePrivate(_input, "Awake");

            var decay = _inputObject.AddComponent<TrailDecayController>();
            InvokePrivate(decay, "Awake");
            InvokePrivate(decay, "Update");

            var runController = _inputObject.AddComponent<RunController>();
            // issue #225: без этого переопределения бросок d20 при попытке
            // шагнуть на смертельную ловушку ниже (LethalTrapType.ArrowWave,
            // issue #258 — не Lava, та с этой задачи физически проходима) идёт
            // на процесс-wide UnityEngine.Random.Range — исход (Fortune/
            // Knockback/Death) зависит от того, сколько раз этот RNG успели
            // вызвать ДРУГИЕ тесты, отработавшие раньше в том же прогоне
            // (порядок NUnit не гарантирован). Knockback телепортирует трейл
            // на "последний пройденный Алтарь" (Алтарей ещё не было — откат
            // на СТАРТ, RunState.ResolveHazard), что и давало наблюдаемый
            // флаки-фейл: CurrentPosition оказывалась (0,2) вместо keySource.
            // Фиксируем исход на Fortune (ничего не меняется, ровно то, что
            // тест и так предполагал) — тот же приём внедрённого источника
            // случайности, что уже применяется для TunnelObstacleGenerator/
            // AltarTriggerSystem, не блиндовый глобальный сид (см. issue).
            runController.RollDieOverride = () => 6; // 6+6 — «на месте»
            InvokePrivate(runController, "Awake");
            InvokePrivate(runController, "Update");

            _bootstrapObject = new GameObject("CoreLoop_Bootstrap");
            _bootstrap = _bootstrapObject.AddComponent<RunBootstrap>();
            InvokePrivate(_bootstrap, "Awake");

            // Как и в реальной игре: RunBootstrap.Update() добавляет
            // контроллеры через AddComponent, что вне Play Mode не вызывает
            // их Awake() само по себе — вызываем вручную (см. doc-комментарий
            // класса), затем ещё раз Update() бутстрапа, чтобы лоадаут
            // (EnsureLoadoutReady) увидел уже готовую Altar.Collection.
            InvokePrivate(_bootstrap, "Update");
            InvokePrivate(_bootstrap.Segments, "Awake");
            InvokePrivate(_bootstrap.Currency, "Awake");
            InvokePrivate(_bootstrap.Altar, "Awake");
            InvokePrivate(_bootstrap.Sanctuary, "Awake");
            InvokePrivate(_bootstrap.Camp, "Awake");
            InvokePrivate(_bootstrap.Lever, "Awake");
            InvokePrivate(_bootstrap, "Update");

            // Материализуем run-системы каждого контроллера — в реальной
            // игре это происходит на первом кадре после RunStarted, здесь
            // вызываем Update() каждого явно, в том же порядке зависимостей.
            InvokePrivate(_bootstrap.Currency, "Update");
            InvokePrivate(_bootstrap.Altar, "Update");
            InvokePrivate(_bootstrap.Sanctuary, "Update");
            InvokePrivate(_bootstrap.Camp, "Update");
        }

        [Test]
        public void FullCoreLoop_TunnelTrapsMultiplierAltarSanctuaryEvacuationCamp_AllSystemsIntegrate()
        {
            SetUp();
            // --- Разметка плит: источник Маны, ловушка, Алтарь, Босс ---
            var manaSource = new GridCoordinate(1, 2);
            var vault = new GridCoordinate(2, 2);
            // issue #258: статичная Лава физически проходима теперь (шаг не
            // отклоняется) — для сценария "ловушка блокирует прямой путь,
            // трейл должен её обойти" нужен один из четырёх рантайм-типов,
            // которые по-прежнему остаются жёсткой стеной; ArrowWave — тот
            // же представитель, что уже используется в GridTraceTrailTests.
            var trap = new GridCoordinate(3, 2); // ловушка на прямом пути — трейл должен её обойти
            var safeDetour = new GridCoordinate(3, 1);
            var altar = new GridCoordinate(4, 2);
            var sanctuaryEntry = new GridCoordinate(5, 2);
            var veinInSanctuary = new GridCoordinate(6, 2);
            var sarcophagusTile = new GridCoordinate(7, 2);
            _input.Grid.GetOrCreateTile(manaSource).MarkManaSource();
            _input.Grid.GetOrCreateTile(vault).MarkGateVault();
            _input.Grid.GetOrCreateTile(trap).TransitionToLethalTrap(LethalTrapType.ArrowWave);
            _input.Grid.GetOrCreateTile(altar).MarkAltar();
            _input.Grid.GetOrCreateTile(sanctuaryEntry).MarkSanctuaryEntry();
            _input.Grid.GetOrCreateTile(veinInSanctuary).MarkSanctuaryTile(SanctuaryTileKind.Vein);
            _input.Grid.GetOrCreateTile(sarcophagusTile).MarkSarcophagus();

            var altarReached = false;
            _bootstrap.Altar.AltarReached += _ => altarReached = true;

            var trail = _input.Trail;

            // === Тоннель → Ловушки (PRD 4.1/4.2) ===
            // Собираем валюты по пути к ловушке — сама trap=(3,2) на 3 ряда
            // впереди старта (0,2), не соседняя ему напрямую (IsAdjacentTo —
            // 8-направлено, максимум 1 клетка); шаг на неё нужно пробовать
            // с соседней клетки (тайник=(2,2)), иначе TryAdvanceTo даже
            // не доходит до проверки LethalTrap.
            Assert.IsTrue(trail.TryAdvanceTo(manaSource));
            Assert.IsTrue(trail.TryAdvanceTo(vault));

            // Прямой путь на ловушку — ход НЕ засчитывается, событие поднимается, но не убивает тест.
            LethalTrapType? triggeredTrap = null;
            trail.LethalTrapTriggered += (coord, type) => triggeredTrap = type;
            var steppedOnTrap = trail.TryAdvanceTo(trap);
            Assert.IsFalse(steppedOnTrap, "Шаг на смертельную ловушку не должен засчитываться.");
            Assert.AreEqual(LethalTrapType.ArrowWave, triggeredTrap);
            Assert.AreEqual(vault, trail.CurrentPosition, "Позиция не должна была измениться после отказа шагнуть на ловушку.");
            _inputObject.GetComponent<RunController>().RunState.RollFate(); // Бросок Судьбы 6+6 — продолжаем с той же плиты

            // Обходим ловушку по диагонали.
            Assert.IsTrue(trail.TryAdvanceTo(safeDetour));

            // === Множитель (PRD 4.3) ===
            // v9: обычные плиты тоже дают Ману (TrailManaIncomeSystem внутри
            // CurrencyController) — точное число и сам множитель теперь
            // инкапсулированы внутри CurrencyController, не читаются
            // напрямую (не предмет этого теста).
            var runMana = _bootstrap.Currency.RunManaCrystals;
            Assert.Greater(runMana.Total, 0, "Мана должна была накопиться — и с обычных плит, и с плитки-источника.");

            // === Алтарь (PRD v10 §13) ===
            Assert.IsTrue(trail.TryAdvanceTo(altar));
            Assert.IsTrue(altarReached, "Достижение Алтаря должно было поднять AltarReached — без каких-либо валют на руках.");

            // Тайник за Воротами подобран по пути (плита vault) — на этом Алтаре выбор 1 из 3, не 1 из 2 (PRD v10 §10, §13.2).
            var session = _bootstrap.Altar.ActiveSession;
            Assert.IsNotNull(session, "Алтарь должен был открыть выбор Реликвии.");
            Assert.AreEqual(3, session.Options.Count, "Тайник даёт третий вариант.");
            Assert.AreEqual(0, _bootstrap.Altar.PendingVaultOptions, "Бонус тайника потрачен на этом Алтаре.");
            Assert.IsTrue(session.Pick(session.Options[0].Id));
            Assert.AreEqual(1, _bootstrap.Altar.Build.Items.Count, "Взята ровно одна Реликвия.");
            Assert.IsNull(_bootstrap.Altar.ActiveSession);

            // === Святилище (PRD v10 §14): вход, Жила, выход к Алтарю в конце ===
            var manaBeforeSanctuary = runMana.Total;
            Assert.IsTrue(trail.TryAdvanceTo(sanctuaryEntry));
            Assert.IsNotNull(_bootstrap.Sanctuary.ActiveSanctuary, "Вход на плиту Святилища должен был запустить Святилище.");
            Assert.IsTrue(trail.TryAdvanceTo(veinInSanctuary));
            var exitRow = _bootstrap.Sanctuary.ActiveSanctuary.ExitRow;
            var exitAltar = new GridCoordinate(exitRow, 2);
            _input.Grid.GetOrCreateTile(exitAltar).MarkAltar();
            Assert.IsTrue(trail.TryAdvanceTo(sarcophagusTile));
            Assert.AreEqual(1, _bootstrap.Camp.Carried.Count, "Взятый Саркофаг должен стать несомым (PRD v10 §15.1).");
            for (var row = sarcophagusTile.Row + 1; row <= exitRow; row++) Assert.IsTrue(trail.TryAdvanceTo(new GridCoordinate(row, 2)));
            Assert.Greater(runMana.Total, manaBeforeSanctuary, "На выходе Мана Святилища должна была зачислиться.");
            Assert.AreEqual(1, _bootstrap.DepthTier.CurrentTier, "Прохождение Святилища должно продвинуть Ярус Глубины забега — тот самый, что читает RunBootstrap.");
            Assert.AreEqual(1, _bootstrap.Sanctuary.DepthRecord.BestTier, "Постоянный рекорд глубины должен обновиться вслед за Ярусом.");

            // === Эвакуация (PRD v10 §15.2): мгновенно, с Алтаря в конце Святилища ===
            var evacuation = _bootstrap.Camp.Evacuation;
            ReturnConversionResult? returnResult = null;
            evacuation.Returned += r => returnResult = r;
            Assert.IsTrue(evacuation.Evacuate());
            Assert.AreEqual(0, _bootstrap.Camp.Carried.Count, "Эвакуация уносит Саркофаги из забега…");
            Assert.AreEqual(1, _bootstrap.Camp.Camp.UnopenedSarcophagi.Count, "…в Лагерь, где они ждут открытия (§22.3).");

            Assert.IsNotNull(returnResult, "Эвакуация с Алтаря должна была сконвертировать Ману в Монеты.");
            Assert.AreEqual(returnResult.Value.TotalCoins, _bootstrap.Currency.Coins.Balance);
            Assert.Greater(_bootstrap.Currency.Coins.Balance, 0, "Конвертация Маны должна была дать хотя бы 1 Монету при таких запасах.");

            // Прокачка Идола/Тотема в Лагере — отдельные тесты (спринт v10-5).
        }

        [Test]
        public void CoreLoop_AltarIsPlainTile_StepIsCountedAndAltarReachedRaised()
        {
            SetUp();
            var altar = new GridCoordinate(1, 2);
            _input.Grid.GetOrCreateTile(altar).MarkAltar();

            var reached = false;
            _bootstrap.Altar.AltarReached += _ => reached = true;

            var advanced = _input.Trail.TryAdvanceTo(altar);

            Assert.IsTrue(advanced, "Плита-Алтарь сама по себе не препятствие — ход должен засчитаться.");
            Assert.IsTrue(reached);
        }

        [Test]
        public void SdkInitialization_DoesNotSignalReadyBeforeProgressIsLoaded()
        {
            var platformObject = new GameObject("PlatformReadinessIntegration");
            try
            {
                var host = platformObject.AddComponent<PlatformHost>();
                InvokePrivate(host, "Awake");
                var recording = new RecordingPlatform();
                typeof(PlatformHost).GetProperty("Services").GetSetMethod(true).Invoke(null, new object[] { recording });

                InvokePrivate(host, "OnInitialized");

                CollectionAssert.IsEmpty(recording.Calls);
            }
            finally { Object.DestroyImmediate(platformObject); }
        }

        [Test]
        public void LoadingAndPlatformPause_BlockRestartUntilBothAreReleased()
        {
            SetUp();
            var originalGrid = _input.Grid;
            var originalScale = Time.timeScale;
            try
            {
                GameplayGate.SetLoading(true);
                GameplayGate.SetPlatformPaused(true);
                var startTile = _input.Grid.GetOrCreateTile(_input.Trail.CurrentPosition);
                startTile.MarkAltar();
                Assert.IsFalse(_bootstrap.Camp.Evacuation.CanEvacuate);
                Assert.IsFalse(_bootstrap.Camp.Evacuation.Evacuate());
                _input.Restart();
                Assert.AreSame(originalGrid, _input.Grid);
                Assert.AreEqual(0f, Time.timeScale);
                GameplayGate.SetLoading(false);
                Assert.IsTrue(GameplayGate.IsBlocked);
                Assert.AreEqual(0f, Time.timeScale);
                _input.Restart();
                Assert.AreSame(originalGrid, _input.Grid);
                GameplayGate.SetPlatformPaused(false);
                _input.Restart();
                Assert.AreNotSame(originalGrid, _input.Grid);
                Assert.AreEqual(originalScale, Time.timeScale);
            }
            finally
            {
                GameplayGate.SetLoading(false);
                GameplayGate.SetPlatformPaused(false);
                Time.timeScale = originalScale;
            }
        }

        [Test]
        public void Evacuation_StopsPlatformGameplay()
        {
            SetUp();
            var platformObject = new GameObject("PlatformIntegration");
            var loadedProperty = typeof(SaveController).GetProperty("IsInitialized");
            var previousLoaded = SaveController.IsInitialized;
            try
            {
                var host = platformObject.AddComponent<PlatformHost>();
                InvokePrivate(host, "Awake");
                var recording = new RecordingPlatform();
                typeof(PlatformHost).GetProperty("Services").GetSetMethod(true).Invoke(null, new object[] { recording });
                typeof(PlatformHost).GetField("_marks", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(host, new GameplayMarks(recording));
                loadedProperty.GetSetMethod(true).Invoke(null, new object[] { false });
                InvokePrivate(host, "Update");
                CollectionAssert.IsEmpty(recording.Calls);
                var pause = typeof(PlatformHost).GetField("_pause", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(host);
                InvokePrivate(pause, "OnPaused");
                loadedProperty.GetSetMethod(true).Invoke(null, new object[] { true });
                InvokePrivate(host, "Update");
                CollectionAssert.IsEmpty(recording.Calls);
                InvokePrivate(pause, "OnResumed");
                InvokePrivate(host, "Update");
                InvokePrivate(host, "Update");
                var altar = new GridCoordinate(1, 2);
                _input.Grid.GetOrCreateTile(altar).MarkAltar();
                Assert.IsTrue(_input.Trail.TryAdvanceTo(altar));

                Assert.IsTrue(_bootstrap.Camp.Evacuation.Evacuate());

                CollectionAssert.AreEqual(new[] { "ready", "start", "stop" }, recording.Calls);

                InvokePrivate(_bootstrap.Currency, "OnEnable");
                InvokePrivate(_bootstrap.Altar, "OnEnable");
                InvokePrivate(_bootstrap.Camp, "OnEnable");
                try
                {
                    _input.Restart();
                    InvokePrivate(host, "Update");
                    _input.Grid.GetOrCreateTile(altar).MarkAltar();
                    Assert.IsTrue(_input.Trail.TryAdvanceTo(altar));
                    Assert.IsTrue(_bootstrap.Camp.Evacuation.Evacuate());
                    CollectionAssert.AreEqual(new[] { "ready", "start", "stop", "start", "stop" }, recording.Calls);
                }
                finally
                {
                    InvokePrivate(_bootstrap.Camp, "OnDisable");
                    InvokePrivate(_bootstrap.Altar, "OnDisable");
                    InvokePrivate(_bootstrap.Currency, "OnDisable");
                }
            }
            finally
            {
                loadedProperty.GetSetMethod(true).Invoke(null, new object[] { previousLoaded });
                Object.DestroyImmediate(platformObject);
            }
        }

        private sealed class RecordingPlatform : IPlatformServices
        {
            public readonly List<string> Calls = new List<string>();
            public bool IsInitialized => true;
            public string Language => null;
            public event System.Action Initialized { add { } remove { } }
            public event System.Action Paused { add { } remove { } }
            public event System.Action Resumed { add { } remove { } }
            public void Initialize() { }
            public void SignalReady() => Calls.Add("ready");
            public void GameplayStart() => Calls.Add("start");
            public void GameplayStop() => Calls.Add("stop");
        }

        [Test]
        public void GeneratedTwoYarus_CollectAndEvacuateBothSarcophagi()
        {
            SetUp();
            using var provider = InstallSeededGenerator();
            provider.EnsureCoveredThrough(300);

            var entries = _input.Grid.MaterializedTiles.Where(t => t.IsSanctuaryEntry)
                .Select(t => t.Coordinate.Row).Distinct().OrderBy(r => r).Take(2).ToArray();
            Assert.AreEqual(2, entries.Length);
            Assert.AreEqual(1, provider.CurrentYarus);
            Assert.AreEqual(0, _bootstrap.DepthTier.CurrentTier);
            Assert.AreEqual(1, _inputObject.GetComponents<SanctuaryController>().Length);
            Assert.AreEqual(1, _inputObject.GetComponents<SegmentGenerationController>().Length);
            Assert.AreEqual(1, _inputObject.GetComponents<RunController>().Length);
            Assert.AreEqual(1, _inputObject.GetComponents<TrailDecayController>().Length);
            Assert.AreEqual(1, _inputObject.GetComponents<CurrencyController>().Length);
            Assert.AreEqual(1, _inputObject.GetComponents<AltarController>().Length);
            Assert.AreEqual(1, _inputObject.GetComponents<CampController>().Length);
            Assert.AreEqual(1, _inputObject.GetComponents<TrapSystemsController>().Length);

            var picks = 0;
            _bootstrap.Altar.PickCompleted += _ => picks++;
            var sarcophagi = 0;
            _bootstrap.Sanctuary.SarcophagusTaken += () => sarcophagi++;
            var systemField = typeof(SanctuaryController).GetField("_system", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(systemField);
            var sanctuarySystem = (SanctuaryRunSystem)systemField.GetValue(_bootstrap.Sanctuary);
            var exits = 0;
            var completed = 0;
            var manaChanges = new List<int>();
            _bootstrap.Currency.RunManaCrystals.Changed += value => manaChanges.Add(value);
            sanctuarySystem.Exited += _ => exits++;
            Burmalda.Sanctuary.Sanctuary previous = null;

            foreach (var entry in entries)
            {
                var altarRow = Enumerable.Range(_input.Trail.CurrentPosition.Row + 1, entry - _input.Trail.CurrentPosition.Row - 1)
                    .First(row => provider.TryGetAltarSpot(row, out var yarus, out var ordinal) && yarus == completed + 1 && ordinal == 1);
                WalkTo(new GridCoordinate(altarRow, 2));
                WalkTo(new GridCoordinate(entry, 2));
                Assert.AreEqual(completed + 1, provider.CurrentYarus);
                var sanctuary = _bootstrap.Sanctuary.ActiveSanctuary;
                Assert.IsNotNull(sanctuary);
                Assert.IsTrue(sanctuary.IsActive);
                Assert.AreEqual(entry, sanctuary.EntryRow);
                Assert.AreNotSame(previous, sanctuary);
                var tiles = _input.Grid.MaterializedTiles.Where(t => t.Coordinate.Row > entry && t.Coordinate.Row < sanctuary.ExitRow).ToArray();
                var sarcophagus = tiles.Single(t => t.HasSarcophagus).Coordinate;
                var rift = tiles.Single(t => t.SanctuaryTile == SanctuaryTileKind.Rift).Coordinate;
                WalkTo(sarcophagus);
                Assert.AreEqual(exits + 1, sarcophagi);
                Assert.AreEqual(GodTable.ForYarus(completed + 1).God, _bootstrap.Camp.Carried.Items[completed].God);
                WalkTo(rift);
                var incomeBeforeRift = sanctuary.AccumulatedIncome;
                for (var frame = 0; frame < 60; frame++) sanctuarySystem.Tick(1f / 60f);
                Assert.Greater(sanctuary.AccumulatedIncome, incomeBeforeRift);
                sanctuarySystem.Tick(1.1f / Burmalda.Sanctuary.Sanctuary.DefaultCollapseRowsPerSecond);
                Assert.AreEqual(LethalTrapType.Lava, _input.Grid.GetOrCreateTile(new GridCoordinate(entry + 1, 0)).LethalTrap);
                var income = sanctuary.AccumulatedIncome;
                var beforeExit = _bootstrap.Currency.RunManaCrystals.Total;
                WalkTo(new GridCoordinate(sanctuary.ExitRow, 2));
                Assert.IsTrue(sanctuary.HasExited);
                Assert.GreaterOrEqual(_bootstrap.Currency.RunManaCrystals.Total - beforeExit, income);
                Assert.AreEqual(income, manaChanges[manaChanges.Count - 1] - manaChanges[manaChanges.Count - 2]);
                Assert.AreEqual(++completed, exits);
                Assert.AreEqual(completed, _bootstrap.DepthTier.CurrentTier);
                previous = sanctuary;
            }

            Assert.GreaterOrEqual(picks, 2);
            Assert.AreEqual(2, _bootstrap.Camp.Carried.Count);
            var mana = _bootstrap.Currency.RunManaCrystals.Total;
            var coins = _bootstrap.Currency.Coins.Balance;
            ReturnConversionResult? result = null;
            _bootstrap.Camp.Evacuation.Returned += value => result = value;
            Assert.IsTrue(_bootstrap.Camp.Evacuation.Evacuate());
            Assert.IsFalse(_bootstrap.Camp.Evacuation.Evacuate());
            Assert.AreEqual(mana, result.Value.Mana);
            Assert.AreEqual(ManaConversion.CoinsFor(mana, EvacuationSystem.ManaToCoinsRate), result.Value.TotalCoins);
            Assert.AreEqual(coins + result.Value.TotalCoins, _bootstrap.Currency.Coins.Balance);
            Assert.AreEqual(0, _bootstrap.Currency.RunManaCrystals.Total);
            Assert.AreEqual(2, _bootstrap.Camp.Camp.UnopenedSarcophagi.Count);
            // §22.3: random rarities may reverse the order in which the sarcophagi were collected.
            var queue = _bootstrap.Camp.Camp.UnopenedSarcophagi;
            CollectionAssert.AreEquivalent(new[] { GodTable.ForYarus(1).God, GodTable.ForYarus(2).God },
                queue.Select(s => s.God));
            CollectionAssert.AreEqual(queue.OrderBy(s => s.Rarity).ThenBy(s => s.Rank), queue);
            Assert.AreEqual(2, _bootstrap.Sanctuary.DepthRecord.BestTier);
            Assert.IsFalse(_input.IsAlive);

            var oldGrid = _input.Grid;
            var oldCollapsed = oldGrid.GetOrCreateTile(new GridCoordinate(entries[0] + 1, 0));
            Assert.AreEqual(LethalTrapType.Lava, oldCollapsed.LethalTrap);
            var oldSanctuary = _bootstrap.Sanctuary.ActiveSanctuary;
            var camp = _bootstrap.Camp.Camp;
            var finalCoins = _bootstrap.Currency.Coins.Balance;
            var controllers = new MonoBehaviour[] { _inputObject.GetComponent<TrailDecayController>(),
                _inputObject.GetComponent<RunController>(), _bootstrap.Segments, _bootstrap.Currency,
                _bootstrap.Altar, _bootstrap.Sanctuary, _bootstrap.Camp };
            foreach (var controller in controllers) InvokePrivate(controller, "OnEnable");
            try
            {
                _input.Restart();
                InvokePrivate(_bootstrap.Camp, "Update");
                Assert.AreNotSame(oldGrid, _input.Grid);
                Assert.IsFalse(_input.Grid.IsRowClaimed(entries[1]));
                var newTile = _input.Grid.GetOrCreateTile(oldCollapsed.Coordinate);
                Assert.AreNotSame(oldCollapsed, newTile);
                Assert.IsNull(newTile.LethalTrap);
                Assert.IsFalse(newTile.HasRuntimeRoleChanges);
                Assert.IsNull(_bootstrap.Sanctuary.ActiveSanctuary);
                Assert.IsTrue(oldSanctuary.HasExited);
                Assert.AreEqual(0, _bootstrap.DepthTier.CurrentTier);
                Assert.AreEqual(2, _bootstrap.Sanctuary.DepthRecord.BestTier);
                Assert.AreEqual(0, _bootstrap.Currency.RunManaCrystals.Total);
                Assert.AreEqual(0, _bootstrap.Camp.Carried.Count);
                Assert.AreSame(camp, _bootstrap.Camp.Camp);
                Assert.AreEqual(2, camp.UnopenedSarcophagi.Count);
                Assert.AreEqual(finalCoins, _bootstrap.Currency.Coins.Balance);
                Assert.IsTrue(_input.IsAlive);
            }
            finally
            {
                foreach (var controller in controllers) InvokePrivate(controller, "OnDisable");
            }
        }

        [Test]
        public void SanctuaryCollapse_OffersFateAndDeathLosesCarriedRewards()
        {
            SetUp();
            using var provider = InstallSeededGenerator();
            provider.EnsureCoveredThrough(150);
            var entry = _input.Grid.MaterializedTiles.Where(t => t.IsSanctuaryEntry).Min(t => t.Coordinate.Row);
            WalkTo(new GridCoordinate(entry, 2));
            var sanctuary = _bootstrap.Sanctuary.ActiveSanctuary;
            var sarcophagus = _input.Grid.MaterializedTiles.Single(t => t.HasSarcophagus &&
                t.Coordinate.Row > entry && t.Coordinate.Row < sanctuary.ExitRow).Coordinate;
            WalkTo(sarcophagus);
            Assert.AreEqual(1, _bootstrap.Camp.Carried.Count);
            Assert.Greater(_bootstrap.Currency.RunManaCrystals.Total, 0);
            var run = _inputObject.GetComponent<RunController>().RunState;
            var offered = 0;
            run.FateRollOffered += _ => offered++;
            var system = (SanctuaryRunSystem)typeof(SanctuaryController).GetField("_system", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_bootstrap.Sanctuary);

            system.Tick((sarcophagus.Row - entry + 1f) /
                (Burmalda.Sanctuary.Sanctuary.DefaultCollapseRowsPerSecond * Burmalda.Sanctuary.Sanctuary.SarcophagusCollapseMultiplier));

            Assert.AreEqual(1, offered);
            Assert.IsTrue(run.IsAwaitingFate);
            run.DeclineFate();
            Assert.IsFalse(run.IsAlive);
            Assert.IsFalse(_input.IsAlive);
            Assert.AreEqual(0, _bootstrap.Currency.RunManaCrystals.Total);
            Assert.AreEqual(0, _bootstrap.Camp.Carried.Count);
            Assert.AreEqual(0, _bootstrap.Camp.Camp.UnopenedSarcophagi.Count);
        }

        [Test]
        public void RestartInsideSanctuary_DiscardsRunStateAndKeepsCamp()
        {
            SetUp();
            using var provider = InstallSeededGenerator();
            provider.EnsureCoveredThrough(150);
            var entry = _input.Grid.MaterializedTiles.Where(t => t.IsSanctuaryEntry).Min(t => t.Coordinate.Row);
            WalkTo(new GridCoordinate(entry, 2));
            var oldGrid = _input.Grid;
            var oldSanctuary = _bootstrap.Sanctuary.ActiveSanctuary;
            var camp = _bootstrap.Camp.Camp;
            var controllers = new MonoBehaviour[] { _inputObject.GetComponent<TrailDecayController>(),
                _inputObject.GetComponent<RunController>(), _bootstrap.Segments, _bootstrap.Currency,
                _bootstrap.Altar, _bootstrap.Sanctuary, _bootstrap.Camp };
            foreach (var controller in controllers) InvokePrivate(controller, "OnEnable");
            try
            {
                _input.Restart();
                InvokePrivate(_bootstrap.Camp, "Update");
                Assert.AreNotSame(oldGrid, _input.Grid);
                Assert.IsTrue(oldSanctuary.IsActive);
                Assert.IsNull(_bootstrap.Sanctuary.ActiveSanctuary);
                Assert.IsFalse(_input.Grid.IsRowClaimed(entry));
                Assert.AreSame(camp, _bootstrap.Camp.Camp);
                Assert.AreEqual(0, _bootstrap.Currency.RunManaCrystals.Total);
                Assert.AreEqual(0, _bootstrap.Camp.Carried.Count);
                Assert.IsTrue(_input.IsAlive);
            }
            finally
            {
                foreach (var controller in controllers) InvokePrivate(controller, "OnDisable");
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void GeneratedRows_AgreeAcrossLegacyInitializationOrders(bool legacyFirst)
        {
            SetUp();
            using var obstacles = new TunnelObstacleGenerator(_input.Grid, () => 0f);
            using var earlyReveal = legacyFirst ? new TunnelGridReveal(_input.Grid, _input.Trail) : null;
            using var provider = InstallSeededGenerator();
            using var lateReveal = legacyFirst ? null : new TunnelGridReveal(_input.Grid, _input.Trail);
            provider.EnsureCoveredThrough(30);

            var referenceGrid = new TunnelGrid(Width);
            var referenceTrail = new GridTraceTrail(referenceGrid, new GridCoordinate(0, 2));
            var selector = new SegmentSelector(SegmentTemplateCatalog.All, new RunSeed(42));
            using var reference = new SegmentRowProvider(referenceGrid, referenceTrail, selector, _ => 1,
                YarusProgression.TunnelRows(1), YarusProgression.TunnelRows);
            reference.EnsureCoveredThrough(30);
            for (var row = 1; row <= 30; row++)
            for (var column = 0; column < Width; column++)
            {
                var coordinate = new GridCoordinate(row, column);
                var expected = referenceGrid.GetOrCreateTile(coordinate);
                var actual = _input.Grid.GetOrCreateTile(coordinate);
                Assert.IsTrue(_input.Grid.IsRowClaimed(row));
                Assert.AreEqual(expected.IsBlocked, actual.IsBlocked, $"{coordinate}");
                Assert.AreEqual(expected.LethalTrap, actual.LethalTrap, $"{coordinate}");
                Assert.AreEqual(expected.IsTrapTrigger, actual.IsTrapTrigger, $"{coordinate}");
                Assert.AreEqual(expected.IsManaSource, actual.IsManaSource, $"{coordinate}");
                Assert.AreEqual(expected.IsAltar, actual.IsAltar, $"{coordinate}");
                var roles = new[] { actual.IsBlocked, actual.LethalTrap.HasValue, actual.IsTrapTrigger,
                    actual.IsManaSource, actual.IsGateVault, actual.IsAltar, actual.IsSanctuaryEntry,
                    actual.IsLever, actual.IsGated };
                Assert.LessOrEqual(roles.Count(active => active), 1, $"Conflicting roles at {coordinate}.");
            }
        }

        private SegmentRowProvider InstallSeededGenerator()
        {
            var field = typeof(SegmentGenerationController).GetField("_provider", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field);
            Assert.IsNull(field.GetValue(_bootstrap.Segments));
            var selector = new SegmentSelector(SegmentTemplateCatalog.All, new RunSeed(42));
            var provider = new SegmentRowProvider(_input.Grid, _input.Trail, selector, _ => 1,
                YarusProgression.TunnelRows(1), YarusProgression.TunnelRows);
            field.SetValue(_bootstrap.Segments, provider);
            typeof(SegmentGenerationController).GetProperty("RunSeedValue").GetSetMethod(true)
                .Invoke(_bootstrap.Segments, new object[] { 42 });
            return provider;
        }

        private void WalkTo(GridCoordinate destination)
        {
            var start = _input.Trail.CurrentPosition;
            var queue = new Queue<GridCoordinate>();
            var previous = new Dictionary<GridCoordinate, GridCoordinate>();
            queue.Enqueue(start);
            previous[start] = start;
            while (queue.Count > 0 && !previous.ContainsKey(destination))
            {
                var current = queue.Dequeue();
                foreach (var next in _input.Grid.GetNeighbors(current))
                {
                    if (next.Row > destination.Row || previous.ContainsKey(next) || !_input.Grid.TryGetTile(next, out var tile)) continue;
                    if (tile.IsBlocked || tile.IsDestroyed || tile.LethalTrap.HasValue || (tile.IsGated && !tile.IsLeverGateOpen)) continue;
                    previous[next] = current;
                    queue.Enqueue(next);
                }
            }
            Assert.IsTrue(previous.ContainsKey(destination), $"No safe route from {start} to {destination}.");
            var path = new Stack<GridCoordinate>();
            for (var cursor = destination; !cursor.Equals(start); cursor = previous[cursor]) path.Push(cursor);
            while (path.Count > 0)
            {
                var next = path.Pop();
                Assert.IsTrue(_input.Trail.TryAdvanceTo(next), $"Failed to move to {next}.");
                var session = _bootstrap.Altar.ActiveSession;
                if (session == null) continue;
                Assert.IsTrue(session.Pick(session.Options[0].Id));
                if (session.State == AltarPickState.ChoosingReplacement)
                    Assert.IsTrue(session.Replace(session.ReplaceCandidates[0].Id));
            }
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{methodName} не найден рефлексией — сигнатура/имя изменились?");
            method.Invoke(target, args);
        }
    }
}
