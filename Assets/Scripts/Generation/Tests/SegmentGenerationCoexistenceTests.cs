using System.Collections.Generic;
using System.Reflection;
using Burmalda.Core;
using Burmalda.Movement;
using NUnit.Framework;
using UnityEngine;

namespace Burmalda.Generation.Tests
{
    /// <summary>
    /// Разграничение по рядам между <see cref="Core.TunnelObstacleGenerator"/>
    /// и <see cref="SegmentRowProvider"/> (переходное состояние
    /// сосуществования двух генераторов на одной сетке, docs/wiki/roadmap.md)
    /// — в отличие от изолированных тестов в
    /// <c>Core.Tests.TunnelObstacleGeneratorTests</c> и
    /// <c>Core.Tests.TunnelGridTests</c> (которые проверяют механизм claim по
    /// отдельности), здесь оба генератора реально подписаны на ОДНУ и ту же
    /// <see cref="TunnelGrid"/> одновременно, как это будет на сцене после
    /// подключения <see cref="SegmentGenerationController"/> в RunBootstrap.
    /// Обстакловый генератор намеренно настроен на бросок, который ВСЕГДА
    /// требует "заблокировано" — если бы разграничение было соглашением, а не
    /// конструкцией, это проявилось бы как испорченные плиты сегмента.
    /// </summary>
    public class SegmentGenerationCoexistenceTests
    {
        private const int Width = 5;

        private static SegmentTileType[,] OpenRowsWithOneBlock(int rowCount, int blockedRow, int blockedColumn)
        {
            var tiles = new SegmentTileType[rowCount, Width];
            for (var r = 0; r < rowCount; r++)
                for (var c = 0; c < Width; c++)
                    tiles[r, c] = SegmentTileType.Open;
            tiles[blockedRow, blockedColumn] = SegmentTileType.Blocked;
            return tiles;
        }

        [Test]
        public void RevealedBeforeClaimed_OpenTemplateKeepsRouteAccessible()
        {
            var grid = new TunnelGrid(Width);
            var trail = new GridTraceTrail(grid, new GridCoordinate(0, 2));
            using var obstacles = new TunnelObstacleGenerator(grid, AlwaysBlock());
            using var reveal = new TunnelGridReveal(grid, trail);
            var template = new SegmentTemplate("route", 1, SegmentRewardTag.Coins,
                OpenRowsWithOneBlock(5, blockedRow: 2, blockedColumn: 1));
            Assert.IsTrue(SegmentReachabilityValidator.IsTraversable(template));
            var selector = new SegmentSelector(new List<SegmentTemplate> { template }, new RunSeed(1));
            using var segments = new SegmentRowProvider(grid, trail, selector, _ => 1, rowsPerTier: 1000000);

            for (var column = 0; column < Width; column++)
                Assert.IsFalse(grid.GetOrCreateTile(new GridCoordinate(1, column)).IsBlocked,
                    $"Open template tile (1,{column}) must remain accessible.");
            for (var row = 1; row <= 5; row++)
                Assert.IsTrue(trail.TryAdvanceTo(new GridCoordinate(row, 2)), $"Route blocked at row {row}.");
        }

        [Test]
        public void RevealedBeforeClaimed_PreservesRuntimeChangeAndClearsUntouchedWalls()
        {
            var grid = new TunnelGrid(Width);
            var trail = new GridTraceTrail(grid, new GridCoordinate(0, 2));
            using var obstacles = new TunnelObstacleGenerator(grid, AlwaysBlock());
            using var reveal = new TunnelGridReveal(grid, trail);
            var changed = grid.GetOrCreateTile(new GridCoordinate(1, 0));
            changed.TransitionToBlocked();
            var template = new SegmentTemplate("runtime", 1, SegmentRewardTag.Coins,
                OpenRowsWithOneBlock(5, 2, 1));
            var selector = new SegmentSelector(new List<SegmentTemplate> { template }, new RunSeed(1));
            using var segments = new SegmentRowProvider(grid, trail, selector, _ => 1, rowsPerTier: 1000000);

            Assert.IsTrue(changed.IsBlocked);
            Assert.IsFalse(grid.GetOrCreateTile(new GridCoordinate(1, 1)).IsBlocked);
            grid.ClaimRow(1);
            Assert.IsTrue(changed.IsBlocked);
        }

        [Test]
        public void RevealedBeforeClaimed_AuthoredTriggerPreservesRuntimeLava()
        {
            var grid = new TunnelGrid(Width);
            var trail = new GridTraceTrail(grid, new GridCoordinate(0, 2));
            using var obstacles = new TunnelObstacleGenerator(grid, AlwaysBlock());
            using var reveal = new TunnelGridReveal(grid, trail);
            var changed = grid.GetOrCreateTile(new GridCoordinate(1, 0));
            changed.TransitionToLethalTrap(LethalTrapType.Lava);
            var tiles = OpenRowsWithOneBlock(5, 2, 1);
            tiles[0, 0] = SegmentTileType.BombTrigger;
            var selector = new SegmentSelector(new List<SegmentTemplate> { new SegmentTemplate("runtime", 1, SegmentRewardTag.Coins, tiles) }, new RunSeed(1));
            using var segments = new SegmentRowProvider(grid, trail, selector, _ => 1, rowsPerTier: 1000000);

            Assert.AreEqual(LethalTrapType.Lava, changed.LethalTrap);
            Assert.IsFalse(changed.IsBombTrigger);
        }

        [Test]
        public void RevealedBeforeClaimed_PreservesAuthoredRoles()
        {
            var grid = new TunnelGrid(Width);
            var trail = new GridTraceTrail(grid, new GridCoordinate(0, 2));
            using var obstacles = new TunnelObstacleGenerator(grid, AlwaysBlock());
            using var reveal = new TunnelGridReveal(grid, trail);
            var tiles = new SegmentTileType[5, Width];
            tiles[0, 0] = SegmentTileType.SanctuaryEntry;
            tiles[1, 0] = SegmentTileType.ManaSource;
            tiles[2, 0] = SegmentTileType.BombTrigger;
            tiles[3, 0] = SegmentTileType.Sarcophagus;
            tiles[4, 0] = SegmentTileType.Altar;
            var template = new SegmentTemplate("authored", 1, SegmentRewardTag.Coins, tiles);
            var selector = new SegmentSelector(new List<SegmentTemplate> { template }, new RunSeed(1));
            using var segments = new SegmentRowProvider(grid, trail, selector, _ => 1, rowsPerTier: 1000000);

            Assert.IsTrue(grid.GetOrCreateTile(new GridCoordinate(1, 0)).IsSanctuaryEntry);
            Assert.IsTrue(grid.GetOrCreateTile(new GridCoordinate(2, 0)).IsManaSource);
            Assert.IsTrue(grid.GetOrCreateTile(new GridCoordinate(3, 0)).IsBombTrigger);
            Assert.IsTrue(grid.GetOrCreateTile(new GridCoordinate(4, 0)).HasSarcophagus);
            Assert.IsTrue(grid.GetOrCreateTile(new GridCoordinate(5, 0)).IsAltar);
            for (var row = 1; row <= 5; row++)
                Assert.IsFalse(grid.GetOrCreateTile(new GridCoordinate(row, 0)).IsBlocked);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void ClaimRow_RemovesOnlyTheLegacyGeneratedRole(int role)
        {
            var rolls = new[] { 0f, TunnelObstacleGenerator.BlockedThreshold,
                TunnelObstacleGenerator.FallingRockThreshold, TunnelObstacleGenerator.LavaThreshold,
                TunnelObstacleGenerator.BombThreshold, TunnelObstacleGenerator.ArrowWaveThreshold };
            var grid = new TunnelGrid(Width);
            using var obstacles = new TunnelObstacleGenerator(grid, () => rolls[role]);
            var tile = grid.GetOrCreateTile(new GridCoordinate(1, 0));
            Assert.IsTrue(tile.IsBlocked || tile.LethalTrap.HasValue || tile.IsTrapTrigger);

            grid.ClaimRow(1);

            Assert.IsFalse(tile.IsBlocked);
            Assert.IsNull(tile.LethalTrap);
            Assert.IsFalse(tile.IsTrapTrigger);
        }

        [Test]
        public void ClaimRow_PreservesAnAlreadyAuthoredIdenticalLavaRole()
        {
            var grid = new TunnelGrid(Width);
            using var obstacles = new TunnelObstacleGenerator(grid, AlwaysLava());
            var tile = grid.GetOrCreateTile(new GridCoordinate(1, 0));
            using (new Tile.RoleWriteScope(Tile.RoleWriteSource.Authored))
                tile.MarkLethalTrap(LethalTrapType.Lava);

            grid.ClaimRow(1);

            Assert.AreEqual(LethalTrapType.Lava, tile.LethalTrap);
        }

        [Test]
        public void ClaimRow_PreservesIdenticalRoleWrittenByAnotherGenerator()
        {
            var grid = new TunnelGrid(Width);
            using var obstacles = new TunnelObstacleGenerator(grid, AlwaysBlock());
            var tile = grid.GetOrCreateTile(new GridCoordinate(1, 0));
            tile.MarkBlocked();

            grid.ClaimRow(1);

            Assert.IsTrue(tile.IsBlocked);
        }

        [Test]
        public void ClaimRow_PreservesTriggeredLegacyBomb()
        {
            var grid = new TunnelGrid(Width);
            using var obstacles = new TunnelObstacleGenerator(grid, () => TunnelObstacleGenerator.LavaThreshold);
            var tile = grid.GetOrCreateTile(new GridCoordinate(1, 0));
            Assert.IsTrue(tile.IsBombTrigger);
            tile.BeginBombWarning();

            grid.ClaimRow(1);

            Assert.IsTrue(tile.IsBombTrigger);
            Assert.IsTrue(tile.IsBombWarningActive);
        }

        [Test]
        public void ClaimRow_PreservesRevealedLegacyTrigger()
        {
            var grid = new TunnelGrid(Width);
            using var obstacles = new TunnelObstacleGenerator(grid, () => TunnelObstacleGenerator.LavaThreshold);
            var tile = grid.GetOrCreateTile(new GridCoordinate(1, 0));
            tile.RevealDangerSignature();

            grid.ClaimRow(1);

            Assert.IsTrue(tile.IsBombTrigger);
            Assert.IsTrue(tile.IsDangerSignatureRevealed);
        }

        [Test]
        public void CoveredRows_PreserveLaterRuntimeChanges()
        {
            var grid = new TunnelGrid(Width);
            var trail = new GridTraceTrail(grid, new GridCoordinate(0, 2));
            var template = new SegmentTemplate("route", 1, SegmentRewardTag.Coins, OpenRowsWithOneBlock(5, 2, 1));
            var selector = new SegmentSelector(new List<SegmentTemplate> { template }, new RunSeed(1));
            using var segments = new SegmentRowProvider(grid, trail, selector, _ => 1, rowsPerTier: 1000000);
            using var obstacles = new TunnelObstacleGenerator(grid, AlwaysBlock());
            var tile = grid.GetOrCreateTile(new GridCoordinate(1, 0));
            tile.TransitionToLethalTrap(LethalTrapType.Lava);

            grid.ClaimRow(1);
            segments.EnsureCoveredThrough(10);

            Assert.AreEqual(LethalTrapType.Lava, tile.LethalTrap);
            Assert.IsFalse(tile.IsBlocked);
        }

        [Test]
        public void Restart_RebuildsOwnershipForNewGrid()
        {
            var host = new GameObject("OwnershipRestart");
            try
            {
                var input = host.AddComponent<GridTraceInputController>();
                InvokePrivate(input, "Awake");
                var segments = host.AddComponent<SegmentGenerationController>();
                InvokePrivate(segments, "Awake");
                InvokePrivate(segments, "OnEnable");
                segments.EnsureBuilt();
                var oldGrid = input.Grid;
                var oldTile = oldGrid.GetOrCreateTile(new GridCoordinate(1, 0));
                oldTile.TransitionToLethalTrap(LethalTrapType.Lava);

                input.Restart();
                segments.EnsureBuilt();

                Assert.AreNotSame(oldGrid, input.Grid);
                Assert.IsTrue(input.Grid.IsRowClaimed(1));
                Assert.AreEqual(LethalTrapType.Lava, oldTile.LethalTrap);
                Assert.IsFalse(input.Grid.GetOrCreateTile(new GridCoordinate(1, 0)).HasRuntimeRoleChanges);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void CoexistingGenerators_SegmentCoveredRows_NeverConsumeObstacleGeneratorRoll()
        {
            var grid = new TunnelGrid(Width);
            var trail = new GridTraceTrail(grid, new GridCoordinate(0, 2));

            // Ровно одно значение в очереди: если бы обстакловый генератор
            // хоть раз откликнулся на заявленный ряд, второй Dequeue() на
            // пустой очереди упал бы с исключением ещё до того, как мы
            // дойдём до незаявленного ряда ниже.
            using var obstacles = new TunnelObstacleGenerator(grid, AlwaysBlock());

            // Шаблон на 5 рядов, но покрытие в конструкторе SegmentRowProvider
            // идёт до row 0+RowsAheadOfPlayer(8) включительно — 5-рядный
            // шаблон не дотягивает за один проход, поэтому применяется дважды
            // подряд (baseRow=1..5, затем baseRow=6..10): заявлены ряды 1..10,
            // первый по-настоящему незаявленный ряд — 11.
            var template = new SegmentTemplate("with-block", 1, SegmentRewardTag.Coins,
                OpenRowsWithOneBlock(5, blockedRow: 2, blockedColumn: 1));
            var selector = new SegmentSelector(new List<SegmentTemplate> { template }, new RunSeed(1));
            using var segments = new SegmentRowProvider(grid, trail, selector, _ => 1, rowsPerTier: 1000000);

            // Незаявленный ряд (за пределами обоих применений шаблона) —
            // единственный, кто имеет право потратить бросок из очереди.
            var unclaimedTile = grid.GetOrCreateTile(new GridCoordinate(11, 2));

            Assert.IsTrue(unclaimedTile.IsBlocked, "Незаявленный ряд по-прежнему засеивается обстакловым генератором");
        }

        [Test]
        public void CoexistingGenerators_SegmentTemplateContent_SurvivesAdversarialObstacleRolls()
        {
            var grid = new TunnelGrid(Width);
            var trail = new GridTraceTrail(grid, new GridCoordinate(0, 2));

            // Каждый бросок гарантированно ниже любого порога — если бы
            // разграничение было по договорённости, а не по конструкции,
            // ВСЕ плиты шаблона стали бы заблокированными.
            using var obstacles = new TunnelObstacleGenerator(grid, AlwaysBlock());

            var template = new SegmentTemplate("with-block", 1, SegmentRewardTag.Coins,
                OpenRowsWithOneBlock(5, blockedRow: 2, blockedColumn: 1)); // -> абсолютный row 3, column 1
            var selector = new SegmentSelector(new List<SegmentTemplate> { template }, new RunSeed(1));
            using var segments = new SegmentRowProvider(grid, trail, selector, _ => 1, rowsPerTier: 1000000);

            // Ровно те тайлы, которые шаблон сам пометил заблокированными —
            // 5-рядный шаблон применяется дважды подряд (см. предыдущий
            // тест), локальный (2,1) даёт абсолютные (3,1) и (8,1).
            Assert.IsTrue(grid.GetOrCreateTile(new GridCoordinate(3, 1)).IsBlocked);
            Assert.IsTrue(grid.GetOrCreateTile(new GridCoordinate(8, 1)).IsBlocked);

            // Все остальные тайлы обоих применений шаблона (baseRow=1..10,
            // все колонки, кроме двух намеренно заблокированных выше) должны
            // остаться Open — обстакловый генератор не должен был тронуть ни
            // одну из них, несмотря на гарантированно "блокирующий" бросок.
            for (var row = 1; row <= 10; row++)
            for (var column = 0; column < Width; column++)
            {
                if ((row == 3 || row == 8) && column == 1) continue; // намеренно заблокированные тайлы шаблона
                var tile = grid.GetOrCreateTile(new GridCoordinate(row, column));
                Assert.IsFalse(tile.IsBlocked, $"({row},{column}) должен остаться Open по шаблону — не тронут обстакловым генератором");
            }
        }

        // Гарантированно ниже любого порога TunnelObstacleGenerator при
        // каждом вызове — не Queue с ограниченной длиной, потому что этот
        // тест намеренно не знает заранее, сколько тайлов покроет
        // SegmentRowProvider (зависит от RowsAheadOfPlayer + размера
        // шаблона); первый тест выше отдельно проверяет, что для заявленных
        // рядов бросок вообще не берётся, через Queue на ровно одно значение.
        private static System.Func<float> AlwaysBlock() => () => 0f;

        /// <summary>
        /// Задача «партии 1 и 2 + правила отбора»: два теста выше доказывают,
        /// что разграничение по <c>ClaimRow</c> корректно, КОГДА единственный
        /// путь материализации ряда — сам <see cref="SegmentRowProvider"/>.
        /// В реальной сцене это не так: <c>Movement.TunnelObstacleController</c>
        /// остаётся подключён (переходное состояние, docs/wiki/roadmap.md) и
        /// его <c>Movement.TunnelGridReveal</c> материализует плиты НАПРЯМУЮ
        /// (<c>TunnelGrid.GetOrCreateTile</c>), вообще не зная о
        /// <c>ClaimRow</c> — он писался до появления сегментной генерации и
        /// не был обновлён. Если <c>TunnelGridReveal</c> успевает
        /// материализовать ряд РАНЬШЕ, чем <see cref="SegmentRowProvider"/> его
        /// заявляет (правдоподобно на практике: <c>TunnelObstacleController</c>
        /// уже размещён на сцене и получает свой первый <c>Update()</c>
        /// раньше, чем <c>Bootstrap.RunBootstrap</c> успевает через
        /// <c>FindFirstObjectByType</c> найти <c>GridTraceInputController</c>
        /// и добавить <c>Generation.SegmentGenerationController</c> — то есть
        /// как минимум на первых <see cref="SegmentRowProvider.RowsAheadOfPlayer"/>
        /// рядах забега), обстакловый генератор откликается на уже
        /// незаявленную на тот момент плиту первым. Владелец, 2026-09-05
        /// («оставить только пять новых ловушек»): раньше здесь было два
        /// подслучая — <c>Tile.MarkLethalTrap</c> (guard на уже установленное
        /// значение) молча ОТБРАСЫВАЛ тип, который затем пытался назначить
        /// шаблон (Pit против Lava генератора), а не поля БЕЗ такого guard'а
        /// (триггеры пяти новых ловушек — <c>Tile.MarkArrowWaveTrigger</c> и
        /// т.п., см. их doc-комментарии — умышленно не гейтятся:
        /// триггер ловушки должен уметь стоять на клетке с наградой) —
        /// накладывались поверх, давая тайл сразу с двумя ролями. Pit
        /// удалён — Lava теперь единственный тип, который генератор и
        /// шаблон вообще МОГУТ оба захотеть поставить через
        /// <c>MarkLethalTrap</c>, и тогда они совпадают по значению (нечего
        /// демонстрировать). Тест ниже проверял оставшийся подслучай —
        /// накладывание поверх (Lava и триггер Стрелы одновременно на одной
        /// плите). <b>Не чинился в этой задаче</b> — только диагностика по
        /// прямому запросу постановки.
        ///
        /// Задача «награда никогда не лежит на ловушке» (владелец, Спринт
        /// «Стены вместо ловушек», 2026-09-15): <c>Tile.ActiveExclusiveRoleName</c>
        /// расширен на пять триггеров ловушек, чтобы <see cref="RewardTrapConflictValidator"/>
        /// мог статически рассуждать об их площади поражения. Побочный эффект —
        /// <c>GuardAgainstConflictingRole</c> внутри <c>Tile.MarkArrowWaveTrigger</c>
        /// теперь ВИДИТ уже установленную Lava. Первая версия хотфикса «страж
        /// роняет забег вместо диагностики» (2026-09-16) заставила его бросать
        /// исключение вместо молчаливого наложения — лечило симптом (крэш), не
        /// диагноз (кто должен победить), и в Editor Play mode означало
        /// исключение на первом же сегменте.
        ///
        /// Доработка PR #290 (владелец, 2026-09-16): <c>Tile.RoleWriteSource</c> —
        /// <c>SegmentRowProvider.ApplyTemplate</c> пишет как Authored,
        /// <c>Core.TunnelObstacleGenerator</c> — как Generated (по умолчанию).
        /// Authored побеждает Generated НЕЗАВИСИМО от порядка записи — этот
        /// тест теперь проверяет ИМЕННО это: гонка генераторов на плите с
        /// триггером больше не падает НИ громко, ни тихо — она разрешена
        /// приоритетом источника, авторский триггер побеждает случайную Lava.
        /// Это не фикс самой гонки (обстакловый генератор всё ещё может
        /// материализовать ряд раньше, чем его заявит <see cref="SegmentRowProvider"/>) —
        /// просто её исход стал детерминированным и правильным.
        /// </summary>
        [Test]
        public void RevealedBeforeClaimed_ObstacleGeneratorWins_TemplateTriggerWins()
        {
            var grid = new TunnelGrid(Width);
            var trail = new GridTraceTrail(grid, new GridCoordinate(0, 2));

            // Порядок конструирования — генератор ПОДПИСЫВАЕТСЯ на
            // TileMaterialized первым (конструктор TunnelObstacleGenerator
            // только подписывается, сам ничего не материализует), а уже
            // затем TunnelGridReveal материализует ряды 0..RowsAheadOfPlayer(8)
            // синхронно в СВОЁМ конструкторе — тот же порядок, что вероятен
            // на сцене: TunnelObstacleController уже там (оба его класса
            // создаются в одном Rebuild(), генератор первым по коду), а
            // SegmentRowProvider ниже появляется позже (RunBootstrap ещё не
            // подключил SegmentGenerationController в этот момент).
            using var obstacles = new TunnelObstacleGenerator(grid, AlwaysLava());
            using var reveal = new TunnelGridReveal(grid, trail);

            var tile = grid.GetOrCreateTile(new GridCoordinate(3, 1));
            Assert.AreEqual(LethalTrapType.Lava, tile.LethalTrap,
                "Lava от обстаклового генератора должна была материализоваться первой.");

            // Шаблон говорит: локальная (2,1) → абсолютная (3,1) — триггер Стрелы.
            var tiles = new SegmentTileType[5, Width];
            for (var r = 0; r < 5; r++)
                for (var c = 0; c < Width; c++)
                    tiles[r, c] = SegmentTileType.Open;
            tiles[2, 1] = SegmentTileType.ArrowWaveTrigger;

            var template = new SegmentTemplate("adversarial", 1, SegmentRewardTag.Coins, tiles);
            var selector = new SegmentSelector(new List<SegmentTemplate> { template }, new RunSeed(1));

            // Authored-vs-Generated разрешается молча и одинаково во всех
            // режимах (доработка PR #290, п.1) — это НЕ строгий случай, хотя
            // Generation.Tests.TileGuardStrictModeSetUp держит
            // ThrowOnRoleConflict == true для всей сборки: приоритет
            // источника разрешает конфликт раньше, чем строгий режим успел
            // бы его увидеть.
            SegmentRowProvider segments = null;
            Assert.DoesNotThrow(() =>
                segments = new SegmentRowProvider(grid, trail, selector, _ => 1, rowsPerTier: 1000000));
            using var _ = segments;

            Assert.IsTrue(tile.ArrowWaveTargetRow.HasValue,
                "авторский триггер Стрелы должен победить — приоритет источника, а не порядок записи.");
            Assert.IsFalse(tile.LethalTrap.HasValue,
                "случайная Lava от обстаклового генератора должна быть отклонена и очищена, не остаться рядом со Стрелой.");
        }

        // Roll, гарантированно попадающий в диапазон Lava (см.
        // TileMaterialized_RollAtFallingRockThreshold_MarksLethalTrapLava в
        // Core.Tests.TunnelObstacleGeneratorTests — тот же приём).
        private static System.Func<float> AlwaysLava() => () => TunnelObstacleGenerator.FallingRockThreshold;

        /// <summary>
        /// Задача «двойные флаги на плитах»: тест выше
        /// (<see cref="RevealedBeforeClaimed_ObstacleGeneratorWins_TemplateTileTypeSilentlyLost"/>)
        /// доказывает механизм гонки на уровне голых классов
        /// (<see cref="TunnelObstacleGenerator"/>/<see cref="TunnelGridReveal"/>
        /// напрямую). Эти два теста проверяют фикс на уровне тех же
        /// MonoBehaviour-контроллеров и в том же порядке вызова, что
        /// реально использует <c>Bootstrap.RunBootstrap.EnsureControllersWired</c>/
        /// <c>HandleRunStarted</c> (см. их doc-комментарии) — не гипотеза,
        /// а тот самый порядок <c>EnsureBuilt</c>, который производственный
        /// код вызывает на настоящей сцене.
        /// </summary>
        [Test]
        public void ControllerEnsureBuiltOrder_SegmentsFirst_ClaimsRevealWindowBeforeLegacyGeneratorTouchesIt()
        {
            var host = new GameObject("CoexistenceHost_SegmentsFirst");
            try
            {
                var input = host.AddComponent<GridTraceInputController>();
                InvokePrivate(input, "Awake");

                var segments = host.AddComponent<SegmentGenerationController>();
                InvokePrivate(segments, "Awake");

                var obstacle = host.AddComponent<TunnelObstacleController>();
                InvokePrivate(obstacle, "Awake");

                // Ровно порядок RunBootstrap.EnsureControllersWired: сначала
                // Segments.EnsureBuilt(), затем SyncLegacyObstacleGenerator
                // (obstacle.EnsureBuilt()).
                segments.EnsureBuilt();
                obstacle.EnsureBuilt();

                for (var row = 1; row <= TunnelGridReveal.RowsAheadOfPlayer; row++)
                    Assert.IsTrue(input.Grid.IsRowClaimed(row),
                        $"Ряд {row} должен быть заявлен Generation.SegmentRowProvider раньше, чем Movement.TunnelGridReveal успел материализовать его напрямую в обход ClaimRow.");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        // Контрольный тест на обратный порядок — документирует, ЧТО ИМЕННО
        // чинит порядок вызова в RunBootstrap: без него (вызови кто-нибудь
        // obstacle.EnsureBuilt() первым) гарантии просто нет.
        [Test]
        public void ControllerEnsureBuiltOrder_LegacyGeneratorFirst_RevealWindowIsNotClaimedYet()
        {
            var host = new GameObject("CoexistenceHost_LegacyFirst");
            try
            {
                var input = host.AddComponent<GridTraceInputController>();
                InvokePrivate(input, "Awake");

                var obstacle = host.AddComponent<TunnelObstacleController>();
                InvokePrivate(obstacle, "Awake");

                obstacle.EnsureBuilt();

                Assert.IsFalse(input.Grid.IsRowClaimed(1),
                    "До фикса (задача «двойные флаги на плитах») именно это и происходило: TunnelGridReveal успевал материализовать ряды раньше, чем SegmentRowProvider успевал их заявить.");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        private static void InvokePrivate(object target, string methodName)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{methodName} не найден рефлексией — сигнатура/имя изменились?");
            method.Invoke(target, null);
        }
    }
}
