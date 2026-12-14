using NUnit.Framework;
using UnityEngine;

namespace Burmalda.DebugVisuals.Tests
{
    public class EmberTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void RockSignalsOneImpactEvenWhenItMisses(bool hit)
        {
            var grid = new Core.TunnelGrid(5);
            var trail = new Movement.GridTraceTrail(grid, new Core.GridCoordinate(0, 2));
            var trigger = new Core.GridCoordinate(1, 2);
            var target = new Core.GridCoordinate(2, 2);
            grid.GetOrCreateTile(trigger).MarkFallingRockTrigger(target);
            using var rock = new Movement.FallingRockTrapSystem(grid, trail, new Movement.RealTimeThreatScheduler());
            var impacts = 0;
            rock.Landed += () => impacts++;
            Assert.IsTrue(trail.TryAdvanceTo(trigger));
            Assert.IsTrue(trail.TryAdvanceTo(hit ? target : new Core.GridCoordinate(1, 1)));
            Assert.AreEqual(0, impacts);
            rock.Tick(10);
            rock.Tick(10);
            Assert.AreEqual(1, impacts);
        }

        [Test]
        public void BreachSignalsOnceWithoutRepeatingOnSubsequentFrames()
        {
            var host = new GameObject("Wall audio test");
            try
            {
                var grid = new Core.TunnelGrid(5);
                var trail = new Movement.GridTraceTrail(grid, new Core.GridCoordinate(0, 2));
                var tile = grid.GetOrCreateTile(new Core.GridCoordinate(1, 2));
                tile.MarkBlocked();
                using var visual = new TunnelDebugVisual(grid, trail, new Movement.WorldGridProjection(1, 5), host.transform);
                int hits = 0;
                visual.WallBroken += () => hits++;
                visual.Tick(0);
                Assert.AreEqual(0, hits);
                Assert.IsTrue(tile.BreakWall());
                visual.Tick(0);
                visual.Tick(0);
                Assert.AreEqual(1, hits);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase("TrapRevealScrape", 44247)]
        [TestCase("Arrow", 44123)]
        [TestCase("Rock", 3550)]
        [TestCase("Wall", 23134)]
        public void SoundHasAudiblePcm(string name, int sampleCount)
        {
            var data = Resources.Load<TextAsset>("Ember/" + name);
            Assert.IsNotNull(data);
            var bytes = data.bytes;
            Assert.AreEqual(2 * sampleCount, bytes.Length);
            int peak = 0;
            for (int i = 0; i < bytes.Length; i += 2)
                peak = Mathf.Max(peak, Mathf.Abs((int)System.BitConverter.ToInt16(bytes, i)));
            Assert.That(peak, Is.InRange(1024, 32766));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void InPlaceRevivalLeavesNoPrintsOnLava(bool collapse)
        {
            var grid = new Core.TunnelGrid(5);
            var trail = new Movement.GridTraceTrail(grid, new Core.GridCoordinate(0, 2));
            var decay = new Decay.TrailDecaySystem(grid, trail);
            using var run = new RunLifecycle.RunState(grid, trail, decay, () => 6);
            var target = new Core.GridCoordinate(1, 2);
            var tile = grid.GetOrCreateTile(target);
            if (!collapse) tile.MarkLethalTrap(Core.LethalTrapType.Lava);
            Assert.IsTrue(trail.TryAdvanceTo(target));
            if (collapse) decay.Tick(1000f);
            Assert.IsTrue(run.IsAwaitingFate);
            Assert.IsTrue(run.RollFate());
            Assert.AreEqual(target, trail.CurrentPosition);
            Assert.IsTrue(run.IsAlive);
            Assert.IsFalse(BootGait.CanPrint(grid, target));
            var safe = new Core.GridCoordinate(2, 2);
            grid.GetOrCreateTile(safe);
            Assert.IsTrue(trail.TryAdvanceTo(safe));
            Assert.IsTrue(BootGait.CanPrint(grid, trail.CurrentPosition));
        }

        [Test]
        public void PreviewAlternatesOnlyAfterMovementIncludingReturn()
        {
            var start = new Core.GridCoordinate(0, 2);
            var next = new Core.GridCoordinate(1, 2);
            var trail = new Movement.GridTraceTrail(new Core.TunnelGrid(5), start);
            using var gait = new BootGait(trail);
            Assert.IsTrue(gait.RightNext);
            Assert.IsFalse(trail.TryAdvanceTo(start));
            Assert.IsTrue(gait.RightNext);
            Assert.IsTrue(trail.TryAdvanceTo(next));
            Assert.IsFalse(gait.RightNext);
            Assert.IsTrue(trail.TryAdvanceTo(start));
            Assert.IsTrue(gait.RightNext);
            using var fresh = new BootGait(new Movement.GridTraceTrail(new Core.TunnelGrid(5), start));
            Assert.IsTrue(fresh.RightNext);
        }

        [Test]
        public void CampDoesNotReleasePlatformPause()
        {
            var scale = Time.timeScale;
            try
            {
                Movement.GameplayGate.SetCamp(true);
                Assert.IsTrue(Movement.GameplayGate.IsBlocked);
                Movement.GameplayGate.SetPlatformPaused(true);
                Movement.GameplayGate.SetCamp(false);
                Assert.AreEqual(0, Time.timeScale);
            }
            finally
            {
                Movement.GameplayGate.SetCamp(false);
                Movement.GameplayGate.SetPlatformPaused(false);
            }
            Assert.AreEqual(scale, Time.timeScale);
        }

        [TestCase(0f)]
        [TestCase(1f)]
        public void CampBeatHasSoftEdgesAndHeadroom(float strength)
        {
            var clip = ProceduralSfx.Beat(strength);
            var samples = new float[clip.samples];
            Assert.IsTrue(clip.GetData(samples, 0));
            Assert.AreEqual(0, samples[0], .0001f);
            Assert.AreEqual(0, samples[samples.Length - 1], .0001f);
            Assert.That(Mathf.Max(samples), Is.InRange(.13f, .36f));
            Assert.GreaterOrEqual(Mathf.Min(samples), -.36f);
        }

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

        [Test]
        public void RuinsStayInsideBlockedCell()
        {
            var variants = new System.Collections.Generic.HashSet<string>();
            for (int row = 0; row < 20; row++)
            for (int col = 0; col < 5; col++)
            {
                string key = EmberKit.Obstacle(row, col);
                Assert.AreEqual(key, EmberKit.Obstacle(row, col));
                var bounds = EmberKit.Get(key).bounds;
                Assert.GreaterOrEqual(bounds.min.x, -.49f);
                Assert.LessOrEqual(bounds.max.x, .49f);
                Assert.GreaterOrEqual(bounds.min.z, -.49f);
                Assert.LessOrEqual(bounds.max.z, .49f);
                Assert.Less(bounds.max.y, 1f);
                variants.Add(key);
            }
            Assert.AreEqual(3, variants.Count);
        }

        [Test]
        public void LavaFitsBelowTheCollapsingSlab()
        {
            var bounds = EmberKit.Get("Pool").bounds;
            Assert.AreEqual(1, bounds.size.x, .001f);
            Assert.AreEqual(1, bounds.size.z, .001f);
            Assert.That(bounds.max.y, Is.InRange(-.16f, -.04f));
        }

        [Test]
        public void DiceShowActualPipsAndClearForNextOffer()
        {
            var root = new GameObject("Fate");
            try
            {
                var die = new HudDesign.EmberDie(root.transform, 1);
                foreach (int value in new[] { 1, 2, 3, 4, 5, 6, 0 })
                {
                    die.Show(value);
                    int shown = 0;
                    foreach (var image in root.GetComponentsInChildren<UnityEngine.UI.Image>())
                        if (image.name == "Pip") shown++;
                    Assert.AreEqual(value, shown);
                }
            }
            finally { Object.DestroyImmediate(root); }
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
