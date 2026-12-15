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
        public void ExpeditionUsesLitCorridorWithoutChangingTileHitAreas()
        {
            var host = new GameObject("Corridor");
            try
            {
                var grid = new Core.TunnelGrid(5);
                var trail = new Movement.GridTraceTrail(grid, new Core.GridCoordinate(0, 2));
                using var visual = new TunnelDebugVisual(grid, trail, new Movement.WorldGridProjection(1, 5), host.transform);
                grid.GetOrCreateTile(new Core.GridCoordinate(2, 1));
                visual.Tick(0);
                Assert.IsNotNull(host.transform.Find("Stairs"));
                Assert.IsNotNull(host.transform.Find("Sconce"));
                Assert.AreEqual(2, host.GetComponentsInChildren<Collider>().Length);
            }
            finally { Object.DestroyImmediate(host); }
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
        public void DiceLandWithTheRolledFaceTowardsTheCamera()
        {
            var normals = new[] { Vector3.back, Vector3.up, Vector3.right,
                Vector3.left, Vector3.down, Vector3.forward };
            foreach (int side in new[] { -1, 1 })
            for (int face = 1; face <= 6; face++)
            {
                var final = HudDesign.EmberDie.Rotation(face, side, 1);
                Assert.Greater(Vector3.Dot(final * normals[face-1], Vector3.back), .97f);
                Assert.Greater(Quaternion.Angle(final, HudDesign.EmberDie.Rotation(face, side, .27f)), 20f);
                Assert.AreEqual(0, HudDesign.EmberDie.Lift(1f), .001f);
                Assert.Greater(HudDesign.EmberDie.Lift(.35f), 0);
            }
        }

        [Test]
        public void EachBakedFaceCarriesItsOwnPips()
        {
            var die = EmberKit.Get("Die");
            var points = die.vertices;
            var tags = die.uv;
            for (int face = 1; face <= 6; face++)
            {
                var cells = new System.Collections.Generic.HashSet<Vector2Int>();
                var rotation = HudDesign.EmberDie.Rotation(face, 1, 1f);
                var flat = Quaternion.Inverse(Quaternion.Euler(-9, 8, -7)) * rotation;
                for (int i = 0; i < points.Length; i++)
                {
                    if (tags[i].x != 7) continue;
                    var point = flat * points[i];
                    if (point.z < -.48f)
                        cells.Add(new Vector2Int(Mathf.RoundToInt(point.x * 4), Mathf.RoundToInt(point.y * 4)));
                }
                Assert.AreEqual(face, cells.Count);
            }
        }

        [Test]
        public void ScultaKitHasSolidDiceAndSeparatePedestals()
        {
            foreach (var name in new[] { "Die", "Gateway", "Idol", "Totem", "Brazier" })
            {
                var mesh = EmberKit.Get(name);
                Assert.Greater(mesh.bounds.size.z, .5f, name);
                Assert.Greater(mesh.vertexCount, 100, name);
            }
        }

        [Test]
        public void PauseAndRollRespectPlatformPauseAndRestoreSlowMotion()
        {
            float previous = Time.timeScale;
            try
            {
                Time.timeScale = .6f;
                Movement.GameplayGate.SetManualPause(true);
                Assert.AreEqual(0, Time.timeScale);
                Movement.GameplayGate.SetPlatformPaused(true);
                Movement.GameplayGate.SetManualPause(false);
                Assert.IsTrue(Movement.GameplayGate.IsBlocked);
                Movement.GameplayGate.SetFate(true);
                Movement.GameplayGate.SetPlatformPaused(false);
                Assert.AreEqual(0, Time.timeScale);
                Movement.GameplayGate.SetFate(false);
                Assert.AreEqual(.6f, Time.timeScale);
            }
            finally
            {
                Movement.GameplayGate.SetPlatformPaused(false);
                Movement.GameplayGate.SetManualPause(false);
                Movement.GameplayGate.SetFate(false);
                Time.timeScale = previous;
            }
        }

        [Test]
        public void TrailFlashOnlyRunsOnNewestTile()
        {
            Assert.AreEqual(.5f, TrailLight.ImpactProgress(0, .16f), .001f);
            Assert.AreEqual(1f, TrailLight.ImpactProgress(1, .16f));
            Assert.AreEqual(1f, TrailLight.ImpactProgress(0, .5f));
        }

        [Test]
        public void StreakPulseSettlesAndMilestonesHaveMoreImpact()
        {
            Assert.Greater(TrailLight.Pulse(5, .05f), TrailLight.Pulse(4, .05f));
            Assert.Greater(TrailLight.Pulse(4, .05f), 1f);
            Assert.AreEqual(1f, TrailLight.Pulse(5, .4f), .001f);
            Assert.AreEqual(1f, TrailLight.Pulse(0, .05f));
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
