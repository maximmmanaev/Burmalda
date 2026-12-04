using System;
using System.Collections.Generic;

namespace Burmalda.Core
{
    /// <summary>
    /// Плита сетки тоннеля (PRD 4.1). Хранит координату и состояние распада
    /// (PRD 4.1/16) — само тиканье распада и его тайминг реализует
    /// Burmalda.Decay.TrailDecaySystem, Tile только хранит и применяет результат.
    /// Также хранит статичное препятствие (PRD 4.2, issue #9 — заблокированная
    /// плита, яма/лава) — постоянное, не тикает и не связано с распадом, и
    /// связку триггер→плита-взрыва динамической мгновенной ловушки (PRD 4.2,
    /// issue #10) — в отличие от статичных ловушек, опасность плиты
    /// появляется не сразу, а по факту прохода трейла через её триггер, и
    /// такую же связку для подвижной ловушки с таймингом (PRD v5 4.2, issue
    /// #45) — здесь опасность ещё и временная, включается/выключается по
    /// реальному времени, а не постоянна с момента активации.
    /// Также хранит признак плиты-источника Кристаллов Маны и тайника за Воротами (PRD
    /// раздел 5, issue #12) — постоянное состояние, аналогично препятствиям.
    /// Остальной тип плиты (артефакт) добавится сюда же по мере Traps.
    /// </summary>
    public sealed class Tile
    {
        public Tile(GridCoordinate coordinate)
        {
            Coordinate = coordinate;
        }

        public GridCoordinate Coordinate { get; }

        /// <summary>
        /// Задача «двойные флаги на плитах» (плейтест владельца: сигнатура
        /// опасности отрисовывается вместо стены, рычаг/Алтарь иногда
        /// непроходимы, сигнатура вместо источника Маны) — подтверждено
        /// логами/тестом: <c>Generation.SegmentRowProvider</c> и
        /// <c>Core.TunnelObstacleGenerator</c> оба писали в одну и ту же
        /// плиту (см. <c>Generation.Tests.SegmentGenerationCoexistenceTests.
        /// RevealedBeforeClaimed_ObstacleGeneratorWins_TemplateTileTypeSilentlyLost</c>,
        /// заведённый ещё в задаче «партии 1 и 2 + правила отбора» как
        /// диагностика без фикса). Разграничение по рядам (см.
        /// <c>Bootstrap.RunBootstrap</c>) закрывает ПРИЧИНУ — этот метод
        /// закрывает СЛЕДСТВИЕ на случай, если причина всё же случится
        /// снова (регрессия, новый генератор, ручной тест): плита не может
        /// одновременно нести две из перечисленных ниже ролей. Повторная
        /// пометка ТОЙ ЖЕ роли (что и раньше) остаётся тихим не-op —
        /// конфликт только между РАЗНЫМИ ролями.
        ///
        /// <b>Разделение фаз (владелец, 2026-09-01 — предыдущая формулировка
        /// без разделения фаз была дефектом постановки, не шаблонов
        /// контента):</b> этот страж — ТОЛЬКО про ГЕНЕРАЦИЮ ("плита получает
        /// ровно одну роль при постройке тоннеля, вторая попытка — ошибка
        /// авторинга/гонки генераторов"). Он НЕ применяется к рантайм-
        /// переходам состояния по ходу забега (взрыв делает плиту смертельной,
        /// будущие Лава-волна/Падающий камень, ворота открываются, плита
        /// разрушается распадом, docs/wiki/traps.md) — те идут через
        /// отдельный явный API (см. <see cref="TransitionToLethalTrap"/>,
        /// <see cref="TransitionToBlocked"/>, <see cref="OpenLeverGate"/>,
        /// <see cref="AdvanceDecay"/>), который сознательно не вызывает этот
        /// метод. Список рантайм-переходов растёт вместе с игрой — не
        /// перечислением исключений здесь, а новым явным методом на каждый
        /// случай, как уже сделано для этих пяти.
        ///
        /// <b>Хотфикс «страж роняет забег вместо диагностики» (владелец,
        /// 2026-09-16):</b> раньше страж бросал <see cref="InvalidOperationException"/>
        /// БЕЗУСЛОВНО, в любой сборке. После расширения на пять триггеров
        /// ловушек (задача «награда никогда не лежит на ловушке») известная,
        /// задокументированная как переходное состояние гонка
        /// <c>Movement.TunnelObstacleController</c> vs
        /// <c>Generation.SegmentRowProvider</c> (см. <c>Generation.Tests.
        /// SegmentGenerationCoexistenceTests</c>) перестала быть тихой
        /// порчей одной плиты и стала падением забега прямо на
        /// development-сборке владельца. Поведение теперь разведено по
        /// <see cref="ThrowOnRoleConflict"/>: строго (бросает) — только в
        /// Editor Play mode и в EditMode-тестах, где эта гонка сигнализирует
        /// об ошибке генерации, ради чего страж и заводился. В собранной
        /// игре (включая development-сборку) — не бросает: разрешает
        /// конфликт (см. следующий абзац), логирует через
        /// <see cref="RoleConflictRejected"/> (Core не ссылается на
        /// UnityEngine, <c>noEngineReferences</c> в Burmalda.Core.asmdef —
        /// Debug.LogWarning отсюда недоступен, тот же приём, что уже
        /// <see cref="TunnelGrid.TileMaterialized"/>). Сама гонка
        /// генераторов этим не чинится — трекается отдельным issue.
        ///
        /// <b>Доработка «разрешение конфликта выбрано неверно» (владелец,
        /// 2026-09-16):</b> первая версия хотфикса разрешала конфликт
        /// правилом "первая запись побеждает" — но
        /// <c>Core.TunnelObstacleGenerator</c> подписан на
        /// <see cref="TunnelGrid.TileMaterialized"/> и роллит в момент
        /// ПЕРВОЙ материализации плиты, а <c>Generation.SegmentRowProvider.
        /// ApplyTemplate</c> вызывает <see cref="TunnelGrid.GetOrCreateTile"/>
        /// сам — легаси-ролл систематически происходит ПЕРВЫМ, авторская
        /// запись шаблона — ВТОРОЙ. "Первая побеждает" систематически
        /// отклоняла именно авторский контент, который случайный обстакл
        /// затирал молча. Разрешение теперь — явный источник записи
        /// (<see cref="RoleWriteSource"/>/<see cref="CurrentWriteSource"/>),
        /// не эвристика по порядку вызова: <see cref="RoleWriteSource.Authored"/>
        /// побеждает <see cref="RoleWriteSource.Generated"/> НЕЗАВИСИМО от
        /// того, кто писал первым — если авторская запись приходит ВТОРОЙ
        /// (обычный случай), она замещает уже стоящую генерируемую роль
        /// (см. <see cref="ClearActiveExclusiveRole"/>), а не отклоняется.
        /// Конфликт между двумя авторскими или двумя генерируемыми записями
        /// (оба редки/не должны происходить по конструкции — не пойман
        /// приоритетом источника, так как источники СОВПАДАЮТ) по-прежнему
        /// разрешается в пользу первой — для одинаковых источников порядок
        /// снова единственный доступный критерий.
        ///
        /// <b>Доработка PR #290, п.1 (владелец, 2026-09-16):</b> Authored-vs-
        /// Generated — теперь ШТАТНЫЙ, ожидаемый на каждом сегменте случай
        /// (легаси роллит первым, шаблон пишет следом), а не признак
        /// поломки генерации — разрешается молча и ОДИНАКОВО во всех
        /// режимах, включая строгий: <see cref="ThrowOnRoleConflict"/>
        /// бросает ТОЛЬКО когда источник конфликта совпадает (Generated-vs-
        /// Generated или Authored-vs-Authored) — там приоритет источника не
        /// различает победителя, и конфликт снова означает ошибку генерации
        /// (регрессия, новый генератор, ручной тест), ради которой страж и
        /// заводился. Иначе в Editor Play mode падало бы исключение на
        /// первом же сегменте — режим стал бы непригоден для проверки.
        /// </summary>
        /// <returns>
        /// true — можно записывать роль (конфликта нет, это повтор той же
        /// роли, или авторская запись только что вытеснила генерируемую);
        /// false — конфликт отклонён В ПОЛЬЗУ УЖЕ СТОЯЩЕЙ роли (только
        /// когда конфликт не бросил — см. doc-комментарий выше) — вызывающий
        /// Mark*-метод обязан НЕ писать поле в этом случае.
        /// </returns>
        private bool GuardAgainstConflictingRole(bool alreadyThisRole, string incomingRole)
        {
            if (alreadyThisRole)
            {
                if (CurrentWriteSource == RoleWriteSource.Authored ||
                    (_activeRoleSource == RoleWriteSource.LegacyGenerated && CurrentWriteSource == RoleWriteSource.Generated))
                    _activeRoleSource = CurrentWriteSource;
                return true;
            }

            var existing = ActiveExclusiveRoleName();
            if (existing == null)
            {
                _activeRoleSource = CurrentWriteSource;
                return true;
            }

            var incomingSource = CurrentWriteSource;
            var existingSource = _activeRoleSource;
            // Разные источники — приоритет разрешает конфликт однозначно,
            // независимо от порядка. Одинаковые источники — приоритет
            // ничего не различает, порядок остаётся единственным критерием
            // (и единственный случай, где строгий режим ещё бросает).
            var resolvedByPriority = (incomingSource == RoleWriteSource.Authored) != (existingSource == RoleWriteSource.Authored);
            var incomingWins = resolvedByPriority && incomingSource == RoleWriteSource.Authored;
            var winnerRole = incomingWins ? incomingRole : existing;
            var loserRole = incomingWins ? existing : incomingRole;

            var message =
                $"Tile {Coordinate}: конфликт ролей — попытка пометить '{incomingRole}' ({incomingSource}), но плита уже несёт взаимоисключающую роль '{existing}' ({existingSource}). Победила '{winnerRole}', отклонена '{loserRole}' (два генератора записали в одну плиту, см. docs/wiki/changelog.md, задача «двойные флаги на плитах»).";

            if (ThrowOnRoleConflict && !resolvedByPriority)
                throw new InvalidOperationException(message);

            RoleConflictRejectedCount++;
            LastRoleConflictRejectedRole = loserRole;
            LastRoleConflictKeptRole = winnerRole;
            RoleConflictRejected?.Invoke(message);

            if (!incomingWins) return false;

            ClearActiveExclusiveRole();
            _activeRoleSource = incomingSource;
            return true;
        }

        /// <summary>
        /// Обнуляет поле(я) РОВНО той роли, что сейчас возвращает
        /// <see cref="ActiveExclusiveRoleName"/> — зеркало её же переключателя.
        /// Вызывается только из <see cref="GuardAgainstConflictingRole"/> в
        /// момент, когда авторская запись вытесняет генерируемую (см. её
        /// doc-комментарий, доработка «разрешение конфликта выбрано
        /// неверно») — без этого поле проигравшей роли осталось бы
        /// установленным рядом с полем победившей, тот самый "двойной
        /// флаг", который весь этот страж должен предотвращать.
        /// </summary>
        private void ClearActiveExclusiveRole()
        {
            if (IsBlocked) { IsBlocked = false; return; }
            if (LethalTrap.HasValue) { LethalTrap = null; return; }
            if (IsManaSource) { IsManaSource = false; return; }
            if (IsGateVault) { IsGateVault = false; return; }
            if (IsAltar) { IsAltar = false; return; }
            if (IsSanctuaryEntry) { IsSanctuaryEntry = false; return; }
            if (IsLever) { IsLever = false; LeverGateTargets = null; return; }
            if (IsGated) { IsGated = false; LeverCoordinate = null; return; }
            if (ArrowWaveTargetRow.HasValue) { ArrowWaveTargetRow = null; ArrowWaveDirection = null; return; }
            if (IsBombTrigger) { IsBombTrigger = false; return; }
            if (BladeTactTargetRow.HasValue) { BladeTactTargetRow = null; return; }
            if (IsFallingRockTrigger) { IsFallingRockTrigger = false; FallingRockTargetCoordinate = null; return; }
            if (MovingWallTargetRow.HasValue) { MovingWallTargetRow = null; MovingWallTriggerMode = null; }
        }

        /// <summary>Источник, записавший текущую активную эксклюзивную роль этой плиты — см. doc-комментарий <see cref="GuardAgainstConflictingRole"/> (доработка «разрешение конфликта выбрано неверно»). Бессмысленно, пока роль не установлена.</summary>
        private RoleWriteSource _activeRoleSource;

        /// <summary>Runtime changes take precedence over late generation.</summary>
        public bool HasRuntimeRoleChanges { get; private set; }

        internal void RemoveUnclaimedLegacyRole()
        {
            if (!HasRuntimeRoleChanges && _activeRoleSource == RoleWriteSource.LegacyGenerated)
                ClearActiveExclusiveRole();
        }

        /// <summary>
        /// Строгий режим стража ролей — см. doc-комментарий
        /// <see cref="GuardAgainstConflictingRole"/>. По умолчанию false.
        /// Даже когда true, бросает НЕ на любом конфликте — только когда
        /// источники совпадают (см. п.1 доработки PR #290 там же);
        /// Authored-vs-Generated разрешается молча приоритетом источника в
        /// любом режиме. Включается явно двумя местами:
        /// <c>Bootstrap.RunBootstrap.Awake</c> — по <c>Application.isEditor</c>
        /// (НЕ <c>Debug.isDebugBuild</c> — тот был бы true и на
        /// development-сборке, где страж обязан не падать), и
        /// <c>[SetUpFixture]</c> тестовых сборок (Core.Tests/Generation.Tests) —
        /// EditMode-раннер не входит в Play mode, и
        /// <c>RuntimeInitializeOnLoadMethod</c> там не срабатывает.
        /// </summary>
        public static bool ThrowOnRoleConflict;

        /// <summary>
        /// Источник записи роли — см. doc-комментарий
        /// <see cref="GuardAgainstConflictingRole"/> (доработка «разрешение
        /// конфликта выбрано неверно», владелец, 2026-09-16).
        /// </summary>
        public enum RoleWriteSource
        {
            /// <summary>Procedural generation, the default source.</summary>
            Generated,

            /// <summary>Authored segment content.</summary>
            Authored,

            /// <summary>Legacy generator role, replaceable when its row is claimed.</summary>
            LegacyGenerated,
        }

        /// <summary>
        /// Текущий источник записи роли — см. <see cref="RoleWriteSource"/>.
        /// Static, не per-instance: вся генерация тоннеля однопоточная и
        /// синхронная, скоуп виден всем <see cref="Tile"/> одновременно, тот
        /// же приём, что уже <see cref="ThrowOnRoleConflict"/>.
        /// </summary>
        public static RoleWriteSource CurrentWriteSource { get; private set; } = RoleWriteSource.Generated;

        /// <summary>
        /// IDisposable-скоуп, переключающий <see cref="CurrentWriteSource"/>
        /// на время авторской записи — оборачивает ровно тот код, что
        /// реально пишет авторский контент
        /// (<c>Generation.SegmentRowProvider.ApplyTemplate</c>/
        /// <c>ApplyExtraTrapDensity</c>), восстанавливает прежнее значение
        /// на Dispose даже при исключении внутри (стандартный C# using).
        /// </summary>
        public readonly struct RoleWriteScope : IDisposable
        {
            private readonly RoleWriteSource _previous;

            public RoleWriteScope(RoleWriteSource source)
            {
                _previous = CurrentWriteSource;
                CurrentWriteSource = source;
            }

            public void Dispose() => CurrentWriteSource = _previous;
        }

        /// <summary>
        /// Число разрешённых конфликтов роли (растёт при каждом конфликте,
        /// когда <see cref="ThrowOnRoleConflict"/> == false — независимо от
        /// того, чья роль победила) — накопительное за жизнь процесса, не
        /// сбрасывается между забегами: дебаг-панель
        /// (<c>DebugVisuals.TrapDensityDebugPanel</c>) показывает его как
        /// диагностику "гонка теоретически возможна → сколько раз реально
        /// произошла", не как счётчик текущего забега.
        /// </summary>
        public static int RoleConflictRejectedCount { get; private set; }

        /// <summary>
        /// Имя роли, отклонённой в САМОМ ПОСЛЕДНЕМ конфликте — см.
        /// <see cref="RoleConflictRejectedCount"/>. Вместе с
        /// <see cref="LastRoleConflictKeptRole"/> отвечает на вопрос
        /// "теряется ли авторский контент": если здесь систематически
        /// оказываются роли <c>Generation.SegmentRowProvider</c>
        /// (ManaSource/GateVault/Altar/Boss/триггеры шаблонов) — авторский
        /// контент теряется, разрешение конфликта сломано. Null, пока
        /// конфликтов не было.
        /// </summary>
        public static string LastRoleConflictRejectedRole { get; private set; }

        /// <summary>Имя роли, оставшейся победителем в САМОМ ПОСЛЕДНЕМ конфликте — см. <see cref="LastRoleConflictRejectedRole"/>.</summary>
        public static string LastRoleConflictKeptRole { get; private set; }

        /// <summary>
        /// Сообщение о разрешённом конфликте роли, когда
        /// <see cref="ThrowOnRoleConflict"/> == false — координата плиты,
        /// обе роли, оба источника, кто победил (доработка «разрешение
        /// конфликта выбрано неверно», п. 3). См. doc-комментарий
        /// <see cref="GuardAgainstConflictingRole"/> про то, почему Core не
        /// логирует это напрямую.
        /// </summary>
        public static event Action<string> RoleConflictRejected;

        private string ActiveExclusiveRoleName()
        {
            if (IsBlocked) return nameof(IsBlocked);
            if (LethalTrap.HasValue) return $"{nameof(LethalTrap)}={LethalTrap.Value}";
            if (IsManaSource) return nameof(IsManaSource);
            if (IsGateVault) return nameof(IsGateVault);
            if (IsAltar) return nameof(IsAltar);
            if (IsSanctuaryEntry) return nameof(IsSanctuaryEntry);
            if (IsLever) return nameof(IsLever);
            if (IsGated) return nameof(IsGated);
            // Задача «награда никогда не лежит на ловушке» (владелец): пять
            // триггеров ловушек Спринта 13a раньше НЕ входили в этот список —
            // их Mark*-методы не вызывали GuardAgainstConflictingRole вовсе
            // (см. их doc-комментарии до этой задачи). Ни один существующий
            // генератор фактически не мог создать такой конфликт (переключатель
            // SegmentRowProvider.ApplyTileType/ExtraTrapDensity ставит ровно
            // одну роль на плиту за проход), поэтому страж здесь раньше не
            // требовался технически — но был дырой на случай будущего
            // изменения генератора, симметричной уже закрытой (LethalTrap
            // выше). Добавлено тем же порядком, что и остальные роли.
            if (ArrowWaveTargetRow.HasValue) return nameof(ArrowWaveTargetRow);
            if (IsBombTrigger) return nameof(IsBombTrigger);
            if (BladeTactTargetRow.HasValue) return nameof(BladeTactTargetRow);
            if (IsFallingRockTrigger) return nameof(IsFallingRockTrigger);
            if (MovingWallTargetRow.HasValue) return nameof(MovingWallTargetRow);
            return null;
        }

        /// <summary>Плита разрушена распадом — по ней больше нельзя пройти.</summary>
        public bool IsDestroyed { get; private set; }

        /// <summary>
        /// Плита — статичное препятствие (PRD 4.2: заблокированная плита,
        /// видна заранее, обходится). Постоянное состояние, не связано с
        /// распадом — заблокированная плита никогда не была пройдена, значит
        /// и не может начать распадаться.
        /// </summary>
        public bool IsBlocked { get; private set; }

        /// <summary>Плита — триггер любой ловушки (Камень, Давилка/Стены, Стрелы, Лезвия, Бомба): шаг на неё обрывает серию чистого прохода (PRD v10 §12.2).</summary>
        public bool IsTrapTrigger =>
            ArrowWaveTargetRow.HasValue || BladeTactTargetRow.HasValue || MovingWallTargetRow.HasValue || IsBombTrigger || IsFallingRockTrigger;

        /// <summary>Обезвреживает триггер ловушки на плите (Идол «Пробой», ур. 2). False, если триггера не было.</summary>
        public bool DefuseTrapTrigger()
        {
            if (!IsTrapTrigger) return false;
            HasRuntimeRoleChanges = true;
            ArrowWaveTargetRow = null;
            ArrowWaveDirection = null;
            IsBombTrigger = false;
            BladeTactTargetRow = null;
            IsFallingRockTrigger = false;
            FallingRockTargetCoordinate = null;
            MovingWallTargetRow = null;
            MovingWallTriggerMode = null;
            return true;
        }

        /// <summary>Разбивает стену: плита становится проходимой (Руна «Удар Перуна»). False, если плита не стена.</summary>
        public bool BreakWall()
        {
            if (!IsBlocked) return false;
            HasRuntimeRoleChanges = true;
            IsBlocked = false;
            return true;
        }

        /// <summary>Помечает плиту как непроходимое статичное препятствие. Повторные вызовы — не-op.</summary>
        public void MarkBlocked()
        {
            if (!GuardAgainstConflictingRole(IsBlocked, nameof(IsBlocked))) return;
            IsBlocked = true;
        }

        /// <summary>
        /// РАНТАЙМ-переход, симметричный <see cref="TransitionToLethalTrap"/>:
        /// плита становится непроходимой ПРЯМО СЕЙЧАС, по ходу забега —
        /// сознательно БЕЗ <see cref="GuardAgainstConflictingRole"/> (см. её
        /// doc-комментарий). Введён для ловушки «Падающий камень»
        /// (docs/wiki/traps.md, issue #217, <c>Movement.FallingRockTrapSystem</c>):
        /// единственная ловушка, необратимо меняющая геометрию маршрута —
        /// камень падает на плиту-триггер и остаётся там навсегда, как
        /// стена (<see cref="IsBlocked"/>), но появляется ВО ВРЕМЯ забега, а
        /// не на этапе генерации, как <see cref="MarkBlocked"/>.
        /// </summary>
        public void TransitionToBlocked()
        {
            HasRuntimeRoleChanges = true;
            IsBlocked = true;
        }

        /// <summary>
        /// Плита — смертельная статичная ловушка (яма/лава, PRD 4.2). Null —
        /// плита не является такой ловушкой.
        /// </summary>
        public LethalTrapType? LethalTrap { get; private set; }

        /// <summary>
        /// ГЕНЕРАЦИЯ: помечает плиту как статичную смертельную ловушку
        /// (яма/лава) заданного типа. Повторные вызовы сохраняют первый тип.
        /// Строгий страж — см. <see cref="GuardAgainstConflictingRole"/>. Для
        /// рантайм-перехода (плита становится смертельной ПО ХОДУ ЗАБЕГА,
        /// напр. сработавший взрыв) — см. <see cref="TransitionToLethalTrap"/>,
        /// не этот метод.
        /// </summary>
        public void MarkLethalTrap(LethalTrapType trapType)
        {
            if (LethalTrap.HasValue) { GuardAgainstConflictingRole(true, nameof(LethalTrap)); return; }
            if (!GuardAgainstConflictingRole(false, nameof(LethalTrap))) return;
            LethalTrap = trapType;
        }

        /// <summary>
        /// РАНТАЙМ-переход (владелец, задача «две задачи — спецификация
        /// ловушек и разрушение плиты», продолжение 2026-09-01): плита
        /// становится смертельной ловушкой заданного типа ПРЯМО СЕЙЧАС, по
        /// ходу забега — поверх ЛЮБОЙ прежней роли, сознательно БЕЗ
        /// <see cref="GuardAgainstConflictingRole"/>. В отличие от
        /// <see cref="MarkLethalTrap"/> (генерация, строгий страж "два
        /// генератора не пишут в одну плиту при постройке тоннеля") — это
        /// реальный игровой момент, вызванный действием игрока/ходом
        /// времени, не авторская ошибка. Явный пример из задачи: шаблоны
        /// «выкуп»/«последний-рывок» (<c>Generation.SegmentTemplateCatalog</c>)
        /// намеренно ставят взрывной триггер над <see cref="IsManaSource"/>/
        /// <see cref="IsGateVault"/> — "триггер уничтожает собственную
        /// награду" — срабатывание обязано превратить плиту в смертельную,
        /// не бросить исключение.
        ///
        /// Используется остальными ловушками Спринта 13a (docs/wiki/traps.md,
        /// <c>Movement.ArrowWaveTrapSystem</c>/<c>BombTrapSystem</c>/
        /// <c>BladeTactTrapSystem</c>) — список рантайм-переходов растёт
        /// РАЗДЕЛЕНИЕМ ФАЗ (генерация/рантайм), а не перечислением исключений
        /// в страже, см. его doc-комментарий.
        /// </summary>
        public void TransitionToLethalTrap(LethalTrapType trapType)
        {
            HasRuntimeRoleChanges = true;
            LethalTrap = trapType;
        }

        /// <summary>
        /// РАНТАЙМ-переход, симметричный <see cref="TransitionToLethalTrap"/>:
        /// снимает опасность, поставленную им же — плита возвращается к
        /// обычному полу. Введён для ловушки «Стрела» (docs/wiki/traps.md,
        /// issue #213, <c>Movement.ArrowWaveTrapSystem</c>): «каждая плита
        /// опасна короткий момент, пока волна проходит, затем снова
        /// безопасна» — в отличие от <see cref="LethalTrapType.Lava"/>
        /// (постоянна, ставится только на генерации), опасность волны
        /// Стрелы временная НА КАЖДОЙ отдельной плите ряда.
        ///
        /// Вызывать ТОЛЬКО на плите, которую сама вызывающая система же и
        /// сделала смертельной через <see cref="TransitionToLethalTrap"/> в
        /// рамках этой же волны — метод не проверяет источник и снимет
        /// ЛЮБОЙ <see cref="LethalTrap"/>, включая статичный
        /// <see cref="MarkLethalTrap"/> с генерации, если вызвать не на той
        /// плите (дисциплина вызывающей стороны, не защита этим методом).
        /// </summary>
        public void ClearLethalTrap()
        {
            HasRuntimeRoleChanges = true;
            LethalTrap = null;
        }

        /// <summary>
        /// Плита — триггер ловушки «Стрела» (docs/wiki/traps.md, issue #213):
        /// номер ряда, который через 1 ход начнёт становиться опасным
        /// столбец за столбцом (см. <see cref="ArrowWaveDirection"/>,
        /// <c>Movement.ArrowWaveTrapSystem</c>). Null — плита не триггер.
        /// Открытый вопрос владельца («в ряду триггера или в следующем?») не
        /// решён — этот класс хранит ЯВНО заданный ряд, а не вычисляет его
        /// из <see cref="Coordinate"/> самого триггера, поэтому не зависит
        /// от того, как вопрос решится: вызывающая сторона (генерация)
        /// передаёт номер ряда сама, по умолчанию — ряд самого триггера
        /// (docs/wiki/traps.md). Сама плита-триггер всегда безопасна для
        /// прохода — опасна плиты заявленного ряда, не она сама.
        /// </summary>
        public int? ArrowWaveTargetRow { get; private set; }

        /// <summary>Направление волны — актуально только вместе с <see cref="ArrowWaveTargetRow"/>. Задаётся на генерации, не выбирается заново при активации (см. <see cref="RowWaveDirection"/>).</summary>
        public RowWaveDirection? ArrowWaveDirection { get; private set; }

        /// <summary>
        /// Помечает плиту как триггер волны Стрелы по заданному ряду и
        /// направлению. Повторные вызовы сохраняют первые значения. Строгий
        /// страж — см. <see cref="GuardAgainstConflictingRole"/> (задача
        /// «награда никогда не лежит на ловушке»): плита-источник Маны/
        /// Тайника не может одновременно стать триггером.
        /// </summary>
        public void MarkArrowWaveTrigger(int targetRow, RowWaveDirection direction)
        {
            if (ArrowWaveTargetRow.HasValue) { GuardAgainstConflictingRole(true, nameof(ArrowWaveTargetRow)); return; }
            if (!GuardAgainstConflictingRole(false, nameof(ArrowWaveTargetRow))) return;
            ArrowWaveTargetRow = targetRow;
            ArrowWaveDirection = direction;
        }

        /// <summary>
        /// Issue #260 («Бомба взрывается мгновенно и показывает текстуру
        /// Стрелы»): плита входит в площадь 3×3 Бомбы, которая уже
        /// отсчитывает время до взрыва (<c>Movement.BombTrapSystem</c>) —
        /// визуальный сигнал "мигай, предупреждай" для рендер-слоя
        /// (<see cref="DebugVisuals.TileArtKindResolver"/>), сама по себе НЕ
        /// влияет на проходимость — плита физически безопасна, пока не
        /// взорвалась. Снимается через <see cref="EndBombWarning"/> в момент
        /// взрыва.
        /// </summary>
        public bool IsBombWarningActive { get; private set; }

        /// <summary>Начинает фазу мигания-предупреждения — см. <see cref="IsBombWarningActive"/>. Повторные вызовы — не-op.</summary>
        public void BeginBombWarning() { HasRuntimeRoleChanges = true; IsBombWarningActive = true; }

        /// <summary>Завершает фазу мигания-предупреждения (взрыв наступил) — см. <see cref="IsBombWarningActive"/>. Повторные вызовы — не-op.</summary>
        public void EndBombWarning() { HasRuntimeRoleChanges = true; IsBombWarningActive = false; }

        /// <summary>
        /// Issue #260: плита — часть площади взрыва Бомбы, которая ПРЯМО
        /// СЕЙЧАС схлопнулась в дыру. Чисто визуальный флаг (текстура дыры +
        /// анимация проваливания, см. <see cref="DebugVisuals.TileArtKindResolver"/>/
        /// <see cref="DebugVisuals.TunnelDebugVisual"/>) — НЕ отвечает за
        /// проходимость сам по себе (это <see cref="IsBlocked"/>/
        /// <see cref="LethalTrap"/>, см. doc-комментарий <c>Movement.BombTrapSystem</c>
        /// про то, какая из двух ролей ставится на какую плиту площади).
        /// Односторонний, как <see cref="IsBlocked"/> — снимать некому и незачем,
        /// дыра постоянна.
        /// </summary>
        public bool IsBombCollapsed { get; private set; }

        /// <summary>Помечает плиту как схлопнувшуюся в дыру от взрыва Бомбы — см. <see cref="IsBombCollapsed"/>. Повторные вызовы — не-op.</summary>
        public void MarkBombCollapsed() { HasRuntimeRoleChanges = true; IsBombCollapsed = true; }

        /// <summary>
        /// Плита — триггер ловушки «Бомба» (docs/wiki/traps.md, issue #214):
        /// в отличие от <see cref="ArrowWaveTargetRow"/> не хранит отдельную
        /// координату цели — площадь взрыва (радиус <c>Movement.BombTrapSystem.RadiusTiles</c>)
        /// вычисляется вокруг координаты САМОЙ этой плиты (владелец: «восемь
        /// соседей плюс сама плита-триггер», взрыв центрирован на триггере,
        /// не смещён на отдельную цель). Сама плита-триггер входит в площадь
        /// взрыва — в отличие от прочих триггеров она НЕ остаётся безопасной.
        /// </summary>
        public bool IsBombTrigger { get; private set; }

        /// <summary>
        /// Помечает плиту как триггер Бомбы. Повторные вызовы — не-op.
        /// Строгий страж — см. <see cref="GuardAgainstConflictingRole"/>
        /// (задача «награда никогда не лежит на ловушке»).
        /// </summary>
        public void MarkBombTrigger()
        {
            if (IsBombTrigger) { GuardAgainstConflictingRole(true, nameof(IsBombTrigger)); return; }
            if (!GuardAgainstConflictingRole(false, nameof(IsBombTrigger))) return;
            IsBombTrigger = true;
        }

        /// <summary>
        /// Плита — триггер ловушки «Лезвия» (docs/wiki/traps.md, issue
        /// #215): номер ряда, который через несколько ходов начнёт
        /// становиться опасным по пятитактовому паттерну (см.
        /// <c>Movement.BladeTactTrapSystem</c>). Null — плита не триггер.
        /// Тот же приём, что у <see cref="ArrowWaveTargetRow"/> — открытый
        /// вопрос владельца («ряд триггера или следующий?») не решён, класс
        /// хранит явно заданный ряд, не вычисляет его из <see cref="Coordinate"/>
        /// самого триггера.
        /// </summary>
        public int? BladeTactTargetRow { get; private set; }

        /// <summary>
        /// Помечает плиту как триггер такта Лезвий по заданному ряду.
        /// Повторные вызовы сохраняют первое значение. Строгий страж — см.
        /// <see cref="GuardAgainstConflictingRole"/> (задача «награда
        /// никогда не лежит на ловушке»).
        /// </summary>
        public void MarkBladeTactTrigger(int targetRow)
        {
            if (BladeTactTargetRow.HasValue) { GuardAgainstConflictingRole(true, nameof(BladeTactTargetRow)); return; }
            if (!GuardAgainstConflictingRole(false, nameof(BladeTactTargetRow))) return;
            BladeTactTargetRow = targetRow;
        }

        /// <summary>
        /// Плита — триггер ловушки «Падающий камень» (docs/wiki/traps.md,
        /// issue #217).
        ///
        /// <b>Задача «падающий камень: новая спецификация» (владелец,
        /// Спринт «Стены вместо ловушек»): раньше камень падал на САМУ эту
        /// плиту («на плиту-триггер падает камень») — отменено.</b> Две
        /// подтверждённые причины: (1) <c>Movement.FallingRockTrapSystem.
        /// PlayerCrushed</c> не имел ни одного подписчика — событие никогда
        /// никого не убивало; (2) камень падал на плиту, которую игрок уже
        /// покинул (шаг ~0.3с, задержка ~1с) — плита позади и так распадается,
        /// ловушка дублировала распад, не создавала риска. Теперь плита-
        /// триггер безопасна сама по себе — цель падения камня хранит
        /// <see cref="FallingRockTargetCoordinate"/>.
        /// </summary>
        public bool IsFallingRockTrigger { get; private set; }

        /// <summary>
        /// Задача «падающий камень: новая спецификация»: плита ВПЕРЕДИ
        /// триггера, на которую упадёт камень — не сама плита-триггер (см.
        /// doc-комментарий <see cref="IsFallingRockTrigger"/>). Тот же
        /// приём, что <see cref="ArrowWaveTargetRow"/>/<see cref="BladeTactTargetRow"/>:
        /// конкретное смещение решает вызывающая сторона на генерации
        /// (<c>Generation.SegmentRowProvider</c>/<c>Core.TunnelObstacleGenerator</c>),
        /// этот класс только хранит явно переданную координату. Null, пока
        /// плита не помечена триггером.
        /// </summary>
        public GridCoordinate? FallingRockTargetCoordinate { get; private set; }

        /// <summary>
        /// Помечает плиту как триггер Падающего камня с целью падения камня
        /// <paramref name="targetCoordinate"/>. Повторные вызовы сохраняют
        /// первую цель. Строгий страж — см. <see cref="GuardAgainstConflictingRole"/>
        /// (задача «награда никогда не лежит на ловушке»).
        /// </summary>
        public void MarkFallingRockTrigger(GridCoordinate targetCoordinate)
        {
            if (IsFallingRockTrigger) { GuardAgainstConflictingRole(true, nameof(IsFallingRockTrigger)); return; }
            if (!GuardAgainstConflictingRole(false, nameof(IsFallingRockTrigger))) return;
            IsFallingRockTrigger = true;
            FallingRockTargetCoordinate = targetCoordinate;
        }

        /// <summary>
        /// Задача «падающий камень: новая спецификация» (владелец): плита,
        /// на которую упадёт камень (<see cref="FallingRockTargetCoordinate"/>
        /// того или иного триггера), подсвечивается заранее — «однозначно
        /// видно, куда упадёт», в отличие от старого дизайна, где опасной
        /// внезапно становилась плита под ногами. Тот же приём, что уже
        /// применяет Бомба (см. <see cref="IsBombWarningActive"/>) — чисто
        /// визуальный флаг, не влияет на проходимость сам по себе. Снимается
        /// через <see cref="EndFallingRockWarning"/> в момент падения камня.
        /// </summary>
        public bool IsFallingRockWarningActive { get; private set; }

        /// <summary>Начинает фазу предупреждения о падении камня — см. <see cref="IsFallingRockWarningActive"/>. Повторные вызовы — не-op.</summary>
        public void BeginFallingRockWarning() { HasRuntimeRoleChanges = true; IsFallingRockWarningActive = true; }

        /// <summary>Завершает фазу предупреждения (камень упал) — см. <see cref="IsFallingRockWarningActive"/>. Повторные вызовы — не-op.</summary>
        public void EndFallingRockWarning() { HasRuntimeRoleChanges = true; IsFallingRockWarningActive = false; }

        /// <summary>
        /// Плита — триггер «Давилки»/«Стены слева»/«Стены справа» (BURMALDA
        /// Trap System Spec v0.1, TR-05/06/07, <c>Movement.MovingWallTrap</c>):
        /// плита ВПЕРЕДИ триггера, чей ряд начинает закрываться — не сама
        /// плита-триггер, тот же приём, что <see cref="FallingRockTargetCoordinate"/>.
        /// Null, пока плита не помечена триггером.
        /// </summary>
        public int? MovingWallTargetRow { get; private set; }

        /// <summary>Режим закрытия — актуален только вместе с <see cref="MovingWallTargetRow"/>. Задаётся на генерации, не выбирается заново при активации (см. <see cref="Core.MovingWallMode"/>). Названо не так, как сам enum-тип (<c>MovingWallTriggerMode</c>, не <c>MovingWallMode</c>) — иначе имя свойства заслонило бы имя типа в пределах этого же класса/namespace.</summary>
        public MovingWallMode? MovingWallTriggerMode { get; private set; }

        /// <summary>
        /// Помечает плиту как триггер закрывающейся стены с целевым рядом
        /// <paramref name="targetRow"/> и режимом <paramref name="mode"/>.
        /// Повторные вызовы сохраняют первые значения. Строгий страж — см.
        /// <see cref="GuardAgainstConflictingRole"/> (задача «награда
        /// никогда не лежит на ловушке»).
        /// </summary>
        public void MarkMovingWallTrigger(int targetRow, MovingWallMode mode)
        {
            if (MovingWallTargetRow.HasValue) return;
            if (!GuardAgainstConflictingRole(false, nameof(MovingWallTargetRow))) return;
            MovingWallTargetRow = targetRow;
            MovingWallTriggerMode = mode;
        }

        /// <summary>
        /// Задача «раскрытие опасности при примеривании» (PRD v9 §4.2
        /// заменяется — сигнатура опасности видна не всегда, а только после
        /// примеривания): истинно, если игрок хотя бы раз навёл на эту
        /// плиту (<c>Movement.TrapRevealSystem</c>) и её скрытая опасность
        /// (триггер одной из пяти ловушек — Стрела/Бомба/Лезвия/Падающий
        /// камень/Лава, см. <c>Movement.TrapRevealSystem.HasHiddenDanger</c>)
        /// была раскрыта. НЕ про точный тип — это по-прежнему
        /// <c>Movement.TrapInsight.HasTrapTypeInsight</c> (Идол Чутья), а про
        /// сам факт "здесь что-то не так". Раз раскрыто — навсегда до конца
        /// забега (нет метода, который бы это снимал) — разведка не должна
        /// превращаться в проверку памяти. Статичная Лава/уже активная
        /// (сработавшая) ловушка сюда не относятся — они видимы всегда, вне
        /// зависимости от этого флага.
        /// </summary>
        public bool IsDangerSignatureRevealed { get; private set; }

        /// <summary>Тип триггера раскрыт Руной «Распутье» (PRD v10 §20.2) — на этой плите, раз и навсегда до конца забега.</summary>
        public bool IsTrapTypeRevealed { get; private set; }

        /// <summary>Раскрывает тип триггера этой плиты (вместе с сигнатурой опасности).</summary>
        public void RevealTrapType()
        {
            HasRuntimeRoleChanges = true;
            IsTrapTypeRevealed = true;
            IsDangerSignatureRevealed = true;
        }

        /// <summary>Раскрывает сигнатуру опасности этой плиты — см. <see cref="IsDangerSignatureRevealed"/>. Повторные вызовы — не-op.</summary>
        public void RevealDangerSignature()
        {
            HasRuntimeRoleChanges = true;
            IsDangerSignatureRevealed = true;
        }

        /// <summary>
        /// Плита — рычаг (PRD 4.2, раздел 21, issue #51): не ловушка, не
        /// наносит вреда. Активация (проход трейла через эту плиту) должна
        /// открыть все плиты <see cref="LeverGateTargets"/> — см.
        /// <c>Burmalda.Generation.LeverActivationSystem</c>.
        /// </summary>
        public bool IsLever { get; private set; }

        /// <summary>Координаты плит короткого бокового прохода, которые открывает этот рычаг. Null, пока не помечена рычагом.</summary>
        public IReadOnlyList<GridCoordinate> LeverGateTargets { get; private set; }

        /// <summary>Помечает плиту как рычаг с заданным набором целей-ворот. Повторные вызовы сохраняют первый набор.</summary>
        public void MarkLever(IReadOnlyList<GridCoordinate> gateTargets)
        {
            if (IsLever) return;
            if (!GuardAgainstConflictingRole(false, nameof(IsLever))) return;
            IsLever = true;
            LeverGateTargets = gateTargets;
        }

        /// <summary>
        /// Плита — часть бокового прохода, закрытого до активации связанного
        /// рычага (issue #51). В отличие от <see cref="IsBlocked"/>
        /// (постоянно непроходима), становится проходимой после
        /// <see cref="OpenLeverGate"/>.
        /// </summary>
        public bool IsGated { get; private set; }

        /// <summary>Плита-ворота открыта — рычаг уже активирован.</summary>
        public bool IsLeverGateOpen { get; private set; }

        /// <summary>
        /// Координата рычага, который открывает ЭТИ ворота (issue #193):
        /// "подсветка Ворот указывает направление на открывашку" — рычаг
        /// теперь скрыт (та же сигнатура опасности, что и ловушки, см.
        /// <see cref="IsDangerSignatureRevealed"/>/<see cref="TrapInsight"/>
        /// в вызывающем коде), без подсказки его искали бы наугад, а
        /// каждое примеривание стоит игроку распада — подсказка делает
        /// поиск ограниченным. Null, пока плита не помечена воротами.
        /// </summary>
        public GridCoordinate? LeverCoordinate { get; private set; }

        /// <summary>
        /// Помечает плиту как закрытые ворота бокового прохода (закрыта по
        /// умолчанию). <paramref name="leverCoordinate"/> — опционально
        /// (default null, обратная совместимость с существующими вызовами/
        /// тестами, которым координата рычага не нужна) — задаёт
        /// <see cref="LeverCoordinate"/> для подсказки направления.
        /// </summary>
        public void MarkGated(GridCoordinate? leverCoordinate = null)
        {
            if (!GuardAgainstConflictingRole(IsGated, nameof(IsGated))) return;
            IsGated = true;
            LeverCoordinate = leverCoordinate;
        }

        /// <summary>Открывает ворота бокового прохода — вызывается системой активации рычага.</summary>
        public void OpenLeverGate()
        {
            HasRuntimeRoleChanges = true;
            IsLeverGateOpen = true;
        }

        /// <summary>
        /// Плита — источник Кристаллов Маны (PRD раздел 5, issue #12):
        /// "плитки-источники маны на пути". Сбор — см.
        /// <c>Burmalda.Currencies.TrailTileCurrencySystem</c>.
        /// </summary>
        public bool IsManaSource { get; private set; }

        /// <summary>Помечает плиту как источник Кристаллов Маны. Повторные вызовы — не-op.</summary>
        public void MarkManaSource()
        {
            if (!GuardAgainstConflictingRole(IsManaSource, nameof(IsManaSource))) return;
            IsManaSource = true;
        }

        /// <summary>
        /// Плита — тайник за Воротами (PRD v10 §10): подбор даёт один дополнительный вариант на следующем
        /// Алтаре (выбор 1 из 3). Раньше эта роль была источником Ключей (Ключи удалены, v10-3).
        /// </summary>
        public bool IsGateVault { get; private set; }

        /// <summary>Помечает плиту как тайник за Воротами. Повторные вызовы — не-op.</summary>
        public void MarkGateVault()
        {
            if (IsGateVault) return;
            if (!GuardAgainstConflictingRole(false, nameof(IsGateVault))) return;
            IsGateVault = true;
        }

        /// <summary>
        /// Плита — клетка-Алтарь (PRD раздел 7, issue #19): достижение
        /// запускает Ритуал. Не ловушка, всегда проходима.
        /// </summary>
        public bool IsAltar { get; private set; }

        /// <summary>Помечает плиту как Алтарь. Повторные вызовы — не-op.</summary>
        public void MarkAltar()
        {
            if (!GuardAgainstConflictingRole(IsAltar, nameof(IsAltar))) return;
            IsAltar = true;
        }

        /// <summary>
        /// Плита — вход в Святилище бога (PRD v10 §14): весь первый ряд
        /// Святилища, поэтому обойти его нельзя. Не ловушка, всегда проходима —
        /// вход фиксируется автоматически при достижении.
        /// </summary>
        public bool IsSanctuaryEntry { get; private set; }

        /// <summary>Помечает плиту как вход в Святилище. Повторные вызовы — не-op.</summary>
        public void MarkSanctuaryEntry()
        {
            if (!GuardAgainstConflictingRole(IsSanctuaryEntry, nameof(IsSanctuaryEntry))) return;
            IsSanctuaryEntry = true;
        }

        /// <summary>
        /// Плита существует только внутри Комнаты Босса (PRD v8 §8.2) — null
        /// вне Комнаты. Аналогично <see cref="LethalTrap"/>: постоянное
        /// состояние плиты, не связано с распадом.
        /// </summary>
        public SanctuaryTileKind? SanctuaryTile { get; private set; }

        /// <summary>
        /// Осмысленно только когда <see cref="SanctuaryTile"/> ==
        /// <see cref="SanctuaryTileKind.Rift"/> — какое тиканье даёт эта
        /// плита-Разлом, пока на ней стоишь (PRD v8 §8.2).
        /// </summary>
        public SanctuaryRiftSubtype? RiftSubtype { get; private set; }

        /// <summary>Помечает плиту как Жилу/Резонанс Комнаты. Повторные вызовы — не-op.</summary>
        public void MarkSanctuaryTile(SanctuaryTileKind kind)
        {
            if (SanctuaryTile.HasValue) return;
            SanctuaryTile = kind;
        }

        /// <summary>Помечает плиту как Разлом Комнаты нужного подтипа. Повторные вызовы — не-op.</summary>
        public void MarkSanctuaryRift(SanctuaryRiftSubtype subtype)
        {
            if (SanctuaryTile.HasValue) return;
            SanctuaryTile = SanctuaryTileKind.Rift;
            RiftSubtype = subtype;
        }

        /// <summary>
        /// На плите лежит Саркофаг Святилища (PRD v10 §14.2, §15.1). Не входит в
        /// эксклюзивные роли: Саркофаг ставится авторской раскладкой только на
        /// пустую плиту. Взятие (<see cref="TakeSarcophagus"/>) убирает его.
        /// </summary>
        public bool HasSarcophagus { get; private set; }

        /// <summary>Кладёт Саркофаг на плиту (авторская раскладка Святилища).</summary>
        public void MarkSarcophagus() => HasSarcophagus = true;

        /// <summary>Игрок подобрал Саркофаг: true, если он тут лежал.</summary>
        public bool TakeSarcophagus()
        {
            if (!HasSarcophagus) return false;
            HasRuntimeRoleChanges = true;
            HasSarcophagus = false;
            return true;
        }

        /// <summary>Накопленное время распада плиты в секундах.</summary>
        public float DecayElapsedSeconds { get; private set; }

        /// <summary>
        /// Порог распада в секундах для этой плиты. Задаётся один раз, когда
        /// плита начинает распадаться (см. <see cref="BeginDecay"/>); null —
        /// плита распаду не подвержена (например, стартовая плита трейла).
        /// </summary>
        public float? DecayThresholdSeconds { get; private set; }

        /// <summary>
        /// Доля пройденного времени распада, 0..1 (для визуальной обратной
        /// связи — напр. цвет плиты, как в legacy/burmolda_demo.html, draw()).
        /// 0, пока распад не начат.
        /// </summary>
        public float DecayProgress01
        {
            get
            {
                if (!DecayThresholdSeconds.HasValue || DecayThresholdSeconds.Value <= 0f) return 0f;
                var ratio = DecayElapsedSeconds / DecayThresholdSeconds.Value;
                if (ratio < 0f) return 0f;
                return ratio > 1f ? 1f : ratio;
            }
        }

        /// <summary>Запускает распад плиты с заданным порогом. Повторные вызовы игнорируются.</summary>
        public void BeginDecay(float thresholdSeconds)
        {
            if (DecayThresholdSeconds.HasValue) return;
            HasRuntimeRoleChanges = true;
            DecayThresholdSeconds = thresholdSeconds;
        }

        /// <summary>
        /// Продвигает накопленное время распада на <paramref name="deltaSeconds"/>;
        /// разрушает плиту при достижении порога. Не действует, пока распад не
        /// начат (<see cref="BeginDecay"/>) и после того, как плита уже разрушена.
        /// </summary>
        public void AdvanceDecay(float deltaSeconds)
        {
            if (IsDestroyed || !DecayThresholdSeconds.HasValue || deltaSeconds <= 0f) return;

            DecayElapsedSeconds += deltaSeconds;
            if (DecayElapsedSeconds >= DecayThresholdSeconds.Value)
            {
                IsDestroyed = true;
                // PRD v10 §7.5: распавшаяся плита не дыра, а Лава — проходима, шаг = смерть.
                LethalTrap = LethalTrapType.Lava;
            }
        }
    }
}
