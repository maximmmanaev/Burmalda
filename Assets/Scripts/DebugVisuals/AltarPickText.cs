using Burmalda.Core;
using Burmalda.Artifacts;
using UnityEngine;

namespace Burmalda.DebugVisuals
{
    /// <summary>Подписи и цвета экрана выбора Реликвии (PRD v10 §13.2): минимум текста, редкость — рамкой.</summary>
    public static class AltarPickText
    {
        public static readonly Color RareColor = new Color(0.30f, 0.55f, 0.95f);
        public static readonly Color EpicColor = new Color(0.65f, 0.35f, 0.90f);
        public static readonly Color LegendaryColor = new Color(0.98f, 0.80f, 0.25f);

        public static Color RarityColor(RelicRarity rarity) => rarity switch
        {
            RelicRarity.Rare => RareColor,
            RelicRarity.Epic => EpicColor,
            _ => LegendaryColor,
        };

        /// <summary>Пиктограмма типа (временная, буква в круге до финального арта): А — Амулет, Т — Талисман, Р — Руна.</summary>
        public static string KindGlyph(ArtifactCategory category) => category switch
        {
            ArtifactCategory.Amulet => GameText.Choose("A", "А"),
            ArtifactCategory.Talisman => GameText.Choose("T", "Т"),
            _ => GameText.Choose("R", "Р"),
        };

        public static string KindName(ArtifactCategory category) => category switch
        {
            ArtifactCategory.Amulet => GameText.Choose("Amulet", "Амулет"),
            ArtifactCategory.Talisman => GameText.Choose("Talisman", "Талисман"),
            _ => GameText.Choose("Rune", "Руна"),
        };

        public static string Title(int optionCount) => optionCount >= 3 ? GameText.Choose("Choose one of three", "Выбери одну из трёх") : GameText.Choose("Choose one of two", "Выбери одну из двух");

        public static string ReplaceTitle(ArtifactCategory category) => (GameText.English ? $"Slots full. Replace which {KindName(category)}?" : $"Слоты заполнены — что заменить? ({KindName(category)})");

        public static string VaultMarker(int pendingExtraOptions) => pendingExtraOptions > 0 ? (GameText.English ? $"Cache: +{pendingExtraOptions} altar option" : $"Тайник: +{pendingExtraOptions} вариант на Алтаре") : "";
    }
}
