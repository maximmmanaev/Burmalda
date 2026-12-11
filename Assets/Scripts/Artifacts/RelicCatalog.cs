using Burmalda.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Burmalda.Artifacts
{
    /// <summary>
    /// Каталог 30 Реликвий PRD v10 §20.2 (10 богов × Амулет, Талисман, Руна; у каждого бога одна Редкая, одна Эпическая,
    /// одна Легендарная). Названия и эффекты — черновик, утверждённый владельцем; числа эффектов — [CONFIG].
    /// Единственный каталог Амулетов/Талисманов/Рун: прежний <c>ArtifactCatalog</c> и Созвучия удалены (v10-4).
    /// </summary>
    public static class RelicCatalog
    {
        /// <summary>С самого начала открыты три Редкие (§20.1): Амулет Лешего, Талисман Мокоши, Руна Перуна.</summary>
        public static readonly IReadOnlyList<string> StarterIds = new[] { "relic-leshy-amulet", "relic-mokosh-talisman", "relic-perun-rune" };

        /// <summary>Талисман «Ключ подземных врат» — с шансом даёт третий вариант на Алтаре (§20.2).</summary>
        public const string ThirdOptionTalismanId = "relic-ereshkigal-talisman";

        private const ArtifactCategory A = ArtifactCategory.Amulet;
        private const ArtifactCategory T = ArtifactCategory.Talisman;
        private const ArtifactCategory R = ArtifactCategory.Rune;

        public static IReadOnlyList<RelicDefinition> All { get; } = new List<RelicDefinition>
        {
            new RelicDefinition("relic-leshy-amulet", GameText.Choose("Birchbark Charm", "Берестяной оберег"), God.Leshy, A, RelicRarity.Rare, GameText.Choose("Crushers and walls close more slowly", "Давилка и Стены закрываются медленнее"), ThreatType.Blunt),
            new RelicDefinition("relic-leshy-talisman", GameText.Choose("Leshy’s Trail", "Лешачья тропа"), God.Leshy, T, RelicRarity.Epic, GameText.Choose("Double the mana streak bonus", "Бонус Маны за серию ×2")),
            new RelicDefinition("relic-leshy-rune", GameText.Choose("Glamour", "Морок"), God.Leshy, R, RelicRarity.Legendary, GameText.Choose("Steps do not trigger traps for 5 seconds", "5 с шаги не активируют ловушки")),

            new RelicDefinition("relic-mokosh-amulet", GameText.Choose("Mokosh’s Shawl", "Плат Мокоши"), God.Mokosh, A, RelicRarity.Legendary, GameText.Choose("Survive any trap once per tier", "Раз за Ярус переживаешь любое попадание ловушки"),
                ThreatType.Blunt, ThreatType.Slashing, ThreatType.Explosion, ThreatType.Fire, ThreatType.Trap),
            new RelicDefinition("relic-mokosh-talisman", GameText.Choose("Spindle", "Веретено"), God.Mokosh, T, RelicRarity.Rare, GameText.Choose("Every fifth tile grants bonus mana", "Каждая 5-я плита даёт бонус Маны")),
            new RelicDefinition("relic-mokosh-rune", GameText.Choose("Crossroads", "Распутье"), God.Mokosh, R, RelicRarity.Epic, GameText.Choose("Reveal trigger types in the next five rows", "Видны типы всех триггеров в 5 рядах впереди")),

            new RelicDefinition("relic-perun-amulet", GameText.Choose("Perun’s Mark", "Перунов знак"), God.Perun, A, RelicRarity.Epic, GameText.Choose("Survive a flame jet once per tier", "Раз за Ярус переживаешь Огненную струю"), ThreatType.Fire),
            new RelicDefinition("relic-perun-talisman", GameText.Choose("Thunder Sign", "Громовой знак"), God.Perun, T, RelicRarity.Legendary, GameText.Choose("Resonance grants +0.8 instead of +0.5", "Резонанс даёт +0.8 вместо +0.5")),
            new RelicDefinition("relic-perun-rune", GameText.Choose("Perun’s Strike", "Удар Перуна"), God.Perun, R, RelicRarity.Rare, GameText.Choose("Break an adjacent wall", "Разбивает соседнюю стену")),

            new RelicDefinition("relic-humbaba-amulet", GameText.Choose("Cedar Mask", "Кедровая маска"), God.Humbaba, A, RelicRarity.Rare, GameText.Choose("Disarm a bomb or snare once per tier", "Раз за Ярус обезвреживает Бомбу или Капкан"), ThreatType.Explosion, ThreatType.Trap),
            new RelicDefinition("relic-humbaba-talisman", GameText.Choose("Cedar Resin", "Кедровая смола"), God.Humbaba, T, RelicRarity.Epic, GameText.Choose("Mana springs give double mana", "Плиты-источники дают ×2 Маны")),
            new RelicDefinition("relic-humbaba-rune", GameText.Choose("Guardian’s Roar", "Рёв стража"), God.Humbaba, R, RelicRarity.Legendary, GameText.Choose("Trigger all traps in the next three rows from a safe distance", "Все ловушки в 3 рядах впереди срабатывают разом, пока ты стоишь в стороне")),

            new RelicDefinition("relic-ereshkigal-amulet", GameText.Choose("Queen’s Veil", "Покров царицы"), God.Ereshkigal, A, RelicRarity.Legendary, GameText.Choose("Arrows and blades cannot kill you", "Стрелы и Лезвия не убивают"), ThreatType.Slashing),
            new RelicDefinition("relic-ereshkigal-talisman", GameText.Choose("Key to the Underworld", "Ключ подземных врат"), God.Ereshkigal, T, RelicRarity.Rare, GameText.Choose("Each altar has a 33% chance to offer a third choice", "Каждый Алтарь с шансом 33% предлагает третий вариант")),
            new RelicDefinition("relic-ereshkigal-rune", GameText.Choose("Seven Gates", "Семь врат"), God.Ereshkigal, R, RelicRarity.Epic, GameText.Choose("Open gates without a lever", "Открывает Ворота без рычага")),

            new RelicDefinition("relic-enlil-amulet", GameText.Choose("Wind Shield", "Ветряной щит"), God.Enlil, A, RelicRarity.Epic, GameText.Choose("Survive blades once per tier", "Раз за Ярус переживаешь Лезвия"), ThreatType.Slashing),
            new RelicDefinition("relic-enlil-talisman", GameText.Choose("Enlil’s Tablet", "Скрижаль Энлиля"), God.Enlil, T, RelicRarity.Legendary, GameText.Choose("The sanctuary multiplier starts at ×2", "Множитель Святилища стартует с ×2")),
            new RelicDefinition("relic-enlil-rune", GameText.Choose("Gust", "Порыв"), God.Enlil, R, RelicRarity.Rare, GameText.Choose("Stop one nearby active trap", "Останавливает одну активную ловушку рядом")),

            new RelicDefinition("relic-memegwesi-amulet", GameText.Choose("River Pebble", "Речной камешек"), God.Memegwesi, A, RelicRarity.Rare, GameText.Choose("Survive a rock or boulder once per tier", "Раз за Ярус переживаешь Камень или Валун"), ThreatType.Blunt),
            new RelicDefinition("relic-memegwesi-talisman", GameText.Choose("River Spirits’ Gift", "Дар речных духов"), God.Memegwesi, T, RelicRarity.Epic, GameText.Choose("Each tile grants double mana during a clean streak of ten or more", "Пока серия чистого прохода ≥ 10 плит, каждая плита даёт ×2 Маны")),
            new RelicDefinition("relic-memegwesi-rune", GameText.Choose("Song of the Little Spirits", "Песня малых духов"), God.Memegwesi, R, RelicRarity.Legendary, GameText.Choose("Fully charge the idol instantly", "Идол мгновенно полностью заряжается")),

            new RelicDefinition("relic-mishibijiu-amulet", GameText.Choose("Copper Band", "Медный обруч"), God.Mishibijiu, A, RelicRarity.Legendary, GameText.Choose("Snares and boulders do not trigger on you", "Капкан и Валун на тебе не срабатывают"), ThreatType.Trap, ThreatType.Blunt),
            new RelicDefinition("relic-mishibijiu-talisman", GameText.Choose("Copper Nugget", "Медный самородок"), God.Mishibijiu, T, RelicRarity.Rare, GameText.Choose("Veins give 50% more mana", "Жилы дают +50% Маны")),
            new RelicDefinition("relic-mishibijiu-rune", GameText.Choose("Dark Water", "Тёмная вода"), God.Mishibijiu, R, RelicRarity.Epic, GameText.Choose("Disable all triggers in the next row", "Гасит все триггеры ряда впереди")),

            new RelicDefinition("relic-animikii-amulet", GameText.Choose("Thunder Shield", "Громовой щит"), God.Animikii, A, RelicRarity.Epic, GameText.Choose("Survive an arrow once per tier", "Раз за Ярус переживаешь Стрелу"), ThreatType.Slashing),
            new RelicDefinition("relic-animikii-talisman", GameText.Choose("Eye of the Storm", "Глаз грозы"), God.Animikii, T, RelicRarity.Legendary, GameText.Choose("Echo grants ×3 instead of ×2", "Эхо даёт ×3 вместо ×2")),
            new RelicDefinition("relic-animikii-rune", GameText.Choose("Thunder Feather", "Перо грома"), God.Animikii, R, RelicRarity.Rare, GameText.Choose("Freeze all active traps for two seconds", "Все активные ловушки замирают на 2 с")),

            new RelicDefinition("relic-chernobog-amulet", GameText.Choose("Chernobog’s Shadow", "Тень Чернобога"), God.Chernobog, A, RelicRarity.Rare, GameText.Choose("Double the time to escape a snare", "На уход с Капкана вдвое больше времени"), ThreatType.Trap),
            new RelicDefinition("relic-chernobog-talisman", GameText.Choose("Black Gold", "Чёрное золото"), God.Chernobog, T, RelicRarity.Epic, GameText.Choose("Mana ×1.5, but the floor crumbles faster", "Мана ×1.5, но пол распадается быстрее")),
            new RelicDefinition("relic-chernobog-rune", GameText.Choose("Chernobog’s Night", "Ночь Чернобога"), God.Chernobog, R, RelicRarity.Legendary, GameText.Choose("Stop the sanctuary collapse for three seconds", "Обрушение Святилища останавливается на 3 с")),
        };

        private static readonly Dictionary<string, RelicDefinition> ById = All.ToDictionary(r => r.Id);

        public static bool TryGet(string id, out RelicDefinition relic) => ById.TryGetValue(id, out relic);

        public static RelicDefinition Get(string id) =>
            ById.TryGetValue(id, out var relic) ? relic : throw new ArgumentException($"Нет Реликвии с id '{id}'.", nameof(id));

        /// <summary>Мифология бога — из таблицы Ярусов (<see cref="GodTable"/>, PRD v10 §5.2).</summary>
        public static Mythology MythologyOf(God god) => GodTable.ForGod(god).Mythology;

        /// <summary>Бог Святилища Яруса — из таблицы <see cref="GodTable"/>.</summary>
        public static God GodOfYarus(int yarus) => GodTable.ForYarus(yarus).God;
    }
}
