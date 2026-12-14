using System.Collections.Generic;
using Burmalda.Artifacts;
using NUnit.Framework;

namespace Burmalda.DebugVisuals.Tests
{
    public class RunHudFormattingTests
    {
        [TestCase(0, false, "")]
        [TestCase(1, false, "Hold a nearby tile to preview")]
        [TestCase(1, true, "Release to step")]
        [TestCase(2, false, "Collect mana. Avoid lava.")]
        [TestCase(4, false, "")]
        public void FirstSteps_AdvanceWithVisitedTiles(int visited, bool aiming, string expected)
        {
            Assert.AreEqual(expected, RunHudFormatting.FirstSteps(visited, aiming));
        }

        [TestCase(0, "TIER 1")]
        [TestCase(1, "TIER 2")]
        [TestCase(9, "TIER 10")]
        [TestCase(10, "TIER 10")]
        public void TierLabel_ShowsCurrentExpeditionTier(int cleared, string expected)
        {
            Assert.AreEqual(expected, RunHudFormatting.TierLabel(cleared));
        }

        private static RelicDefinition Of(string id) => RelicCatalog.Get(id);

        [Test]
        public void FormatRelicNames_NoMatches_ReturnsDash()
        {
            var items = new List<RelicDefinition> { Of("relic-leshy-amulet") };

            Assert.AreEqual("—", RunHudFormatting.FormatRelicNames(items, ArtifactCategory.Talisman));
        }

        [Test]
        public void FormatRelicNames_SingleMatch_ReturnsName()
        {
            var items = new List<RelicDefinition> { Of("relic-leshy-amulet") };

            Assert.AreEqual("Берестяной оберег", RunHudFormatting.FormatRelicNames(items, ArtifactCategory.Amulet));
        }

        [Test]
        public void FormatRelicNames_MultipleMatches_InAcquisitionOrder_FiltersByCategory()
        {
            var items = new List<RelicDefinition> { Of("relic-leshy-amulet"), Of("relic-mokosh-talisman"), Of("relic-perun-amulet") };

            Assert.AreEqual("Берестяной оберег, Перунов знак", RunHudFormatting.FormatRelicNames(items, ArtifactCategory.Amulet));
        }
    }
}
