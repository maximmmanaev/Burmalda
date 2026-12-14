using NUnit.Framework;

namespace Burmalda.DebugVisuals.Tests
{
    public class DebugPanelLayoutTests
    {
        [TestCase(320)]
        [TestCase(360)]
        [TestCase(390)]
        [TestCase(430)]
        [TestCase(844)]
        public void TopButtonsHaveSeparateHitAreas(int width)
        {
            var hudWidth = DebugPanelLayout.HudWidth(width);
            var restartWidth = DebugPanelLayout.RestartWidth(width);
            var hudLeft = (width - hudWidth) / 2f;
            var hudRight = hudLeft + hudWidth;
            var restartLeft = width - DebugPanelLayout.Margin - restartWidth;
            Assert.That(hudLeft, Is.GreaterThan(DebugPanelLayout.Margin + DebugPanelLayout.CamButtonSize));
            Assert.That(restartLeft, Is.GreaterThan(hudRight));
            Assert.That(restartWidth, Is.GreaterThanOrEqualTo(44f));
            Assert.That(hudWidth, Is.GreaterThanOrEqualTo(44f));
        }

        [Test]
        public void WideScreenKeepsFullSizeButtons()
        {
            Assert.AreEqual(DebugPanelLayout.HudButtonWidth, DebugPanelLayout.HudWidth(844));
            Assert.AreEqual(DebugPanelLayout.RestartButtonWidth, DebugPanelLayout.RestartWidth(844));
        }
    }
}
