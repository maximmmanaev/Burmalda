using Burmalda.Core;
using System;
using Burmalda.RunModifiers;

namespace Burmalda.DebugVisuals
{
    /// <summary>
    /// Issue #110 (PRD §19, «Выбор Знамения»): «карточка с текстом цены/
    /// награды... тексты берёшь из существующего каталога, своих не
    /// пишешь». Названия и пары «усложнение ↔ награда» — дословно из PRD v7
    /// раздел 20 и doc-комментариев <see cref="OmenId"/> (закрытый список,
    /// решение product owner'а, не придумано здесь). Отдельная таблица
    /// нужна только потому, что <see cref="OmenId"/> хранит текст в
    /// XML-doc, не в читаемых во время выполнения строковых константах.
    /// </summary>
    public static class OmenCardText
    {
        public readonly struct Card
        {
            public Card(string name, string complication, string reward)
            {
                Name = name;
                Complication = complication;
                Reward = reward;
            }

            public string Name { get; }
            public string Complication { get; }
            public string Reward { get; }
        }

        public static Card Resolve(OmenId omenId) =>
            omenId switch
            {
                OmenId.FragileVault => new Card(GameText.Choose("Fragile Vault", "Хрупкий Свод"), GameText.Choose("Tiles crumble 25% sooner", "порог распада плит −25%"), GameText.Choose("Mana crystals ×1.5", "Кристаллы Маны ×1.5")),
                OmenId.HuntingPath => new Card(GameText.Choose("Trapper’s Trail", "Ловчая Тропа"), GameText.Choose("Twice as many traps", "ловушек ×2"), "—"),
                OmenId.StingyAltar => new Card(GameText.Choose("Stingy Altar", "Скупой Алтарь"), GameText.Choose("One altar before the boss instead of two", "1 Алтарь перед Боссом вместо 2"), GameText.Choose("A relic guarantees an idol", "Реликвия гарантированно даёт Идола")),
                OmenId.HungryBoss => new Card(GameText.Choose("Hungry Boss", "Голодный Босс"), GameText.Choose("Boss energy required +30%", "требуемая энергия Босса +30%"), GameText.Choose("Double coins on return to camp", "Монеты ×2 при возврате в Лагерь")),
                OmenId.BlindDescent => new Card(GameText.Choose("Blind Descent", "Слепой Спуск"), GameText.Choose("Moving traps give no advance warning", "подвижные ловушки не подсвечиваются заранее"), GameText.Choose("One free reroll at each altar", "+1 бесплатный реролл на каждом Алтаре")),
                OmenId.RichVein => new Card(GameText.Choose("Rich Vein", "Богатая Жила"), GameText.Choose("Boss energy required +50%", "требуемая энергия Босса +50%"), GameText.Choose("Twice as many mana springs", "плиты-источники Маны ×2")),
                _ => throw new ArgumentOutOfRangeException(nameof(omenId), omenId, null)
            };

        public static string BuildMessage(OmenId omenId)
        {
            var card = Resolve(omenId);
            return $"{card.Name}: {card.Complication} -> {card.Reward}";
        }
    }
}
