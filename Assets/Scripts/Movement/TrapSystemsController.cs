using System;
using Burmalda.Core;
using UnityEngine;

namespace Burmalda.Movement
{
    /// <summary>
    /// <b>Переработка логики ловушек (владелец):</b> волновая Лава убрана из
    /// игры целиком, добавлена MovingWallTrap (TR-05/06/07, Давилка/Стена
    /// слева/Стена справа). Весь doc-комментарий ниже — исторический
    /// (описывает момент, когда систем было пять, включая волновую Лаву);
    /// сейчас тикает пять: Стрела/Бомба/Лезвия/Падающий камень/MovingWallTrap.
    ///
    /// Тикает пять систем ловушек (issue #212, Стрела/Бомба/Лезвия/Падающий
    /// камень/Лава — issues #213–#217) на каждый забег. Баг с устройства
    /// (владелец, 2026-09-04, «новых ловушек в игре нет») — все пять были
    /// написаны и покрыты тестами, но ни разу не собирались в реальной
    /// сцене: не было ни символа шаблона (<see cref="Generation.SegmentTileType.ArrowWaveTrigger"/>
    /// и остальные четыре — отдельный фикс), ни этого Controller'а. Оба
    /// нужны вместе — символ без тикающей системы ничего не сделает, а
    /// система без символа никогда не увидит триггер.
    ///
    /// Добавляется динамически через <c>Bootstrap.RunBootstrap</c>, а не
    /// вручную в Editor — MonoBehaviour-driver, который не зависит от того,
    /// вспомнил ли кто-то добавить компонент на сцену.
    ///
    /// <b>Переименован из TurnBasedTrapSystemsController (владелец,
    /// 2026-09-14, issue #254, второй раунд): «ловушки в такт шагам это
    /// ошибка в ТЗ, никаких ловушек в такт быть не должно, только
    /// тайминги».</b> Первый раунд этой задачи (issue #254) переводил на
    /// реальное время только три волновые системы (Стрела/Лезвия/Лава),
    /// оставляя Бомбу/Падающий камень тикать на шагах игрока — рассуждение
    /// было "у них нет волны, которую нужно догонять, задержка до
    /// одномоментного события — другая сущность". Живой плейтест показал ту
    /// же проблему в другой форме: если игрок наводится на раскрытый
    /// триггер (сигнатура/вибрация срабатывают), отпускает, встаёт на плиту
    /// триггера и дальше просто СТОИТ, разглядывая — отсчёт до взрыва/камня
    /// не шёл вообще, потому что планировщик тикался только на его
    /// собственные ходы. Теперь ВСЕ ПЯТЬ систем тикаются из <see cref="Update"/>
    /// с <c>Time.deltaTime</c>, ни одна не завязана на
    /// <see cref="GridTraceTrail.PositionChanged"/> для продвижения времени
    /// (обнаружение самого триггера по-прежнему висит на нём — см.
    /// <c>OnPositionChanged</c> каждой системы, это МОМЕНТ активации, не
    /// единица времени после неё).
    ///
    /// <b>Ленивая самопроверка в <see cref="Update"/> (владелец, 2026-09-14,
    /// плейтест «ловушки вообще пропали», issue #256) — баг с устройства, не
    /// гипотеза.</b> <c>Bootstrap.RunBootstrap.EnsureControllersWired</c>
    /// добавляет этот Controller на сцену ПОЗЖЕ, чем
    /// <see cref="GridTraceInputController.Awake"/> синхронно поднимает
    /// самый первый <see cref="GridTraceInputController.RunStarted"/> — тот
    /// же класс гонки, что уже был найден и решён для лоадаута артефактов
    /// (см. <c>RunBootstrap.EnsureLoadoutReady</c>), но здесь решён не был.
    /// Без самопроверки Controller безвозвратно пропускал единственное
    /// событие, которое должно было его построить — все пять систем ловушек
    /// молча оставались null на весь забег. Подтверждено логом на реальном
    /// устройстве: конструирование систем ни разу не происходило за весь
    /// забег, хотя <see cref="Update"/> честно тикал каждый кадр. Тот же
    /// приём "ленивая инициализация", что уже у <c>Boss.BossController.Update</c>/
    /// <c>Generation.SegmentGenerationController.EnsureBuilt</c> — этот
    /// класс был единственным исключением из уже устоявшегося паттерна.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrapSystemsController : MonoBehaviour
    {
        [SerializeField] private GridTraceInputController _input;

        /// <summary>
        /// Issue #260: источник номера Яруса Глубины для
        /// <see cref="BombTrapSystem.ComputeDelaySeconds"/> — «чем дальше
        /// прошёл игрок, тем короче задержка». <c>Movement</c> не ссылается
        /// на сборку <c>Progression</c>/<c>Bootstrap</c> (см. asmdef) —
        /// композиционный корень (<c>Bootstrap.RunBootstrap.EnsureControllersWired</c>)
        /// присваивает сюда делегат к <c>RunBootstrap.DepthTier.CurrentTier</c>
        /// СНАРУЖИ, этот класс только хранит и передаёт дальше. Null (по
        /// умолчанию, до присвоения) трактуется как Ярус 0 — см.
        /// <see cref="BombTrapSystem"/>.
        /// </summary>
        public Func<int> CurrentTierProvider { get; set; }

        /// <summary>
        /// Задача «падающий камень: новая спецификация» — реле для
        /// <see cref="FallingRockTrapSystem.PlayerCrushed"/>, подключается
        /// к <c>RunLifecycle.RunState</c> СНАРУЖИ (<c>Movement</c> не
        /// ссылается на <c>RunLifecycle</c>, см. asmdef — тот же принцип,
        /// что уже у <see cref="CurrentTierProvider"/>). Стабильное событие
        /// на самом Controller'е, не на <c>_fallingRock</c> напрямую: та
        /// система пересобирается на каждый забег
        /// (<see cref="Rebuild"/>) — подписка на сырое
        /// <c>_fallingRock.PlayerCrushed</c> снаружи задачи сложила бы
        /// подписку ОДИН раз на конкретный экземпляр, который переживёт
        /// не дольше текущего забега. Это реле переживает рестарты — Bootstrap
        /// подписывается один раз при инициализации сцены.
        /// </summary>
        public event Action<GridCoordinate> FallingRockPlayerCrushed;

        /// <summary>
        /// Задача «симуляция стрелы» (владелец) — реле для
        /// <see cref="ArrowWaveTrapSystem.WaveStarted"/>, тот же приём, что
        /// <see cref="FallingRockPlayerCrushed"/> выше: стабильное событие
        /// на Controller'е, не на <c>_arrowWave</c> напрямую (та система
        /// пересобирается на каждый забег, см. <see cref="Rebuild"/>).
        /// Подписчик — <c>DebugVisuals.ArrowProjectileVisualController</c>
        /// (запускает пролёт 3D-объекта стрелы); <c>Movement</c> не
        /// ссылается на <c>DebugVisuals</c> (см. asmdef), поэтому подписка
        /// идёт СНАРУЖИ, этот класс только хранит и передаёт дальше — тот
        /// же принцип, что у <see cref="CurrentTierProvider"/>.
        /// </summary>
        public event Action<int, RowWaveDirection> ArrowWaveStarted;

        private GridTraceTrail _trail;
        private ArrowWaveTrapSystem _arrowWave;
        private BombTrapSystem _bomb;
        private BladeTactTrapSystem _bladeTact;
        public event Action RockLanded;
        private void OnRockLanded() => RockLanded?.Invoke();

        private FallingRockTrapSystem _fallingRock;
        private MovingWallTrap _movingWall;

        private void Awake()
        {
            if (_input == null) _input = GetComponent<GridTraceInputController>();
        }

        private void OnEnable()
        {
            if (_input != null) _input.RunStarted += HandleRunStarted;
        }

        private void OnDisable()
        {
            if (_input != null) _input.RunStarted -= HandleRunStarted;
            DisposeAll();
        }

        // Тикает все четыре системы реальным временем (issue #254) и заодно
        // служит ленивой самопроверкой (issue #256, см. doc-комментарий
        // класса) — дёшево не-op на кадрах, где уже построено или ещё не
        // готово. Волновая Лава (пятая система) убрана из игры целиком.
        private void Update()
        {
            if (_arrowWave == null)
            {
                if (IsReady()) Rebuild();
                return;
            }

            var deltaSeconds = Time.deltaTime * RunEffects.Current.ThreatTimeScale; // Идол «Время»: ловушки идут медленнее / стоят
            _arrowWave.Tick(deltaSeconds);
            _bomb.Tick(deltaSeconds);
            _bladeTact.Tick(deltaSeconds);
            _fallingRock.Tick(deltaSeconds);
            _movingWall.Tick(deltaSeconds);
        }

        private bool IsReady() => _input != null && _input.Grid != null && _input.Trail != null;

        private void HandleRunStarted() => Rebuild();

        private void Rebuild()
        {
            DisposeAll();
            if (_input == null || _input.Grid == null || _input.Trail == null) return;

            _trail = _input.Trail;
            var grid = _input.Grid;

            // Каждая система — свой независимый RealTimeThreatScheduler
            // (тот же принцип, что был у отдельных экземпляров старых,
            // удалённых 2026-09-05 контроллеров ловушек реального времени —
            // см. doc-комментарий RealTimeThreatScheduler). Порядок
            // подписки на PositionChanged (внутри конструктора каждой
            // системы) больше ни на что не влияет — раньше это было важно
            // для TickAllSystems, тикавшего на том же событии; теперь
            // продвижение времени полностью отвязано от PositionChanged
            // (см. Update() выше), гонки, которая была описана в старом
            // doc-комментарии этого класса, больше не существует по
            // конструкции.
            _arrowWave = new ArrowWaveTrapSystem(grid, _trail, new RealTimeThreatScheduler());
            // Задача «симуляция стрелы» — ретранслирует на стабильное
            // событие этого Controller'а, см. её doc-комментарий.
            _arrowWave.WaveStarted += OnArrowWaveStarted;
            _bomb = new BombTrapSystem(grid, _trail, new RealTimeThreatScheduler(), CurrentTierProvider);
            _bladeTact = new BladeTactTrapSystem(grid, _trail, new RealTimeThreatScheduler());
            _fallingRock = new FallingRockTrapSystem(grid, _trail, new RealTimeThreatScheduler());
            // Задача «падающий камень: новая спецификация» — ретранслирует
            // на стабильное событие этого Controller'а, см. её doc-комментарий.
            _fallingRock.Landed += OnRockLanded;
            _fallingRock.PlayerCrushed += OnFallingRockPlayerCrushed;
            _movingWall = new MovingWallTrap(grid, _trail, new RealTimeThreatScheduler());
        }

        private void OnFallingRockPlayerCrushed(GridCoordinate coordinate) => FallingRockPlayerCrushed?.Invoke(coordinate);

        private void OnArrowWaveStarted(int row, RowWaveDirection direction) => ArrowWaveStarted?.Invoke(row, direction);

        private void DisposeAll()
        {
            _trail = null;

            if (_arrowWave != null) _arrowWave.WaveStarted -= OnArrowWaveStarted;
            _arrowWave?.Dispose();
            _arrowWave = null;
            _bomb?.Dispose();
            _bomb = null;
            _bladeTact?.Dispose();
            _bladeTact = null;
            if (_fallingRock != null) _fallingRock.PlayerCrushed -= OnFallingRockPlayerCrushed;
            if (_fallingRock != null) _fallingRock.Landed -= OnRockLanded;
            _fallingRock?.Dispose();
            _fallingRock = null;
            _movingWall?.Dispose();
            _movingWall = null;
        }
    }
}
