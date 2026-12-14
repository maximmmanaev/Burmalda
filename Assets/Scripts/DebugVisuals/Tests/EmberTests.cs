using NUnit.Framework;
using UnityEngine;

namespace Burmalda.DebugVisuals.Tests
{
    public class EmberTests
    {
        [Test]
        public void StairTopMeetsGridEvenWhenControllerIsOffset()
        {
            var host = new GameObject("Offset host");
            try
            {
                host.transform.position = new Vector3(0, 1.86f, 5.51f);
                var stairs = EmberKit.Place(host.transform, "Stairs", Vector3.zero);
                var bounds = stairs.GetComponent<Renderer>().bounds;
                Assert.AreEqual(0, bounds.max.z, .001f);
                Assert.Less(bounds.max.y, 0);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase(0f, "Intact")]
        [TestCase(.45f, "Fissure")]
        [TestCase(.85f, "Split")]
        public void FloorKeepsTopPivotAndGridStep(float progress, string expected)
        {
            var mesh = EmberKit.Floor(progress, false);
            Assert.AreEqual(expected, mesh.name);
            Assert.Less((mesh.bounds.size - new Vector3(1,.12f,1)).magnitude, .001f);
            Assert.AreEqual(0, mesh.bounds.max.y, .001f);
        }

        [Test]
        public void RevealedHazardAndWarningsKeepTheirDedicatedArtwork()
        {
            Assert.IsFalse(EmberKit.IsStone(TileArtKind.TriggerSignature));
            Assert.IsFalse(EmberKit.IsStone(TileArtKind.BombWarning));
            Assert.IsFalse(EmberKit.IsStone(TileArtKind.TimedTrapActive));
            Assert.IsTrue(EmberKit.IsStone(TileArtKind.Fresh));
        }
    }
}
