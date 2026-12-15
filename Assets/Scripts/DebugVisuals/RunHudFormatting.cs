using System.Collections.Generic;
using System.Linq;
using Burmalda.Artifacts;

namespace Burmalda.DebugVisuals
{
    /// <summary>
    /// Чистая функция форматирования состава билда для <see cref="RunHudOverlay"/>
    /// (issue "Задача 2 — отладочный HUD") — вынесена из MonoBehaviour по
    /// тому же принципу, что <see cref="TileDebugColor.Resolve"/>: логика
    /// тестируется без сцены/OnGUI.
    /// </summary>
    public static class RunHudFormatting
    {
        // CurrentTier counts cleared sanctuaries. PRD §25 starts the player on tier one.
        public static string TierLabel(int cleared, bool english = true) =>
            (english ? "TIER " : "ЯРУС ") + System.Math.Min(cleared + 1, GodTable.YarusCount);

        public static string FirstSteps(int visited, bool aiming, bool english = true)
        {
            if (!english)
            {
                if (visited == 1) return aiming ? "Отпусти, чтобы шагнуть" : "Удерживай соседнюю плиту";
                return visited == 2 || visited == 3 ? "Собирай Ману. Берегись Лавы." : string.Empty;
            }
            if (visited == 1) return aiming ? "Release to step" : "Hold a nearby tile to preview";
            return visited == 2 || visited == 3 ? "Collect mana. Avoid lava." : string.Empty;
        }

        /// <summary>Названия Реликвий заданного типа, в порядке получения, через ", ". "—", если ни одной нет.</summary>
        public static string FormatRelicNames(IReadOnlyList<RelicDefinition> items, ArtifactCategory category)
        {
            var names = items.Where(a => a.Category == category).Select(a => a.Name).ToList();
            return names.Count > 0 ? string.Join(", ", names) : "—";
        }
    }
}
