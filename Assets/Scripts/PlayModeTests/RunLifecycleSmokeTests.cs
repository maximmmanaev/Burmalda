using System.Collections;
using Burmalda.Bootstrap;
using Burmalda.Movement;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Burmalda.PlayModeTests
{
    public class RunLifecycleSmokeTests
    {
        [UnityTest]
        public IEnumerator Bootstrap_StartsAndRestartsOneRun()
        {
            yield return null;
            var bootstrap = Object.FindFirstObjectByType<RunBootstrap>();
            Assert.IsNotNull(bootstrap);
            var input = bootstrap.Input;
            Assert.IsNotNull(input);
            Assert.AreEqual(1, Object.FindObjectsByType<GridTraceInputController>(FindObjectsSortMode.None).Length);
            Assert.IsNotNull(input.Grid);
            Assert.IsNotNull(input.Trail);
            Assert.IsNotNull(bootstrap.Segments);
            Assert.IsNotNull(bootstrap.Currency.RunManaCrystals);
            Assert.IsNotNull(bootstrap.Sanctuary.DepthTier);
            Assert.IsNotNull(bootstrap.Camp.Evacuation);
            for (int i = 0; i < 120 && GameObject.Find("CampPanel/Sanctuary/Enter") == null; i++)
                yield return null;
            var gate = GameObject.Find("CampPanel/Sanctuary/Enter");
            Assert.IsNotNull(gate, "Camp entrance after save restoration");
            Assert.IsTrue(GameplayGate.IsBlocked);
            var initial = input.Grid;
            input.Restart();
            Assert.AreSame(initial, input.Grid);
            gate.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            Assert.IsFalse(GameplayGate.IsBlocked);
            Assert.IsFalse(gate.activeInHierarchy);
            var oldGrid = input.Grid;
            var oldTrail = input.Trail;

            input.Restart();
            yield return null;

            Assert.AreNotSame(oldGrid, input.Grid);
            Assert.AreNotSame(oldTrail, input.Trail);
            Assert.AreEqual(1, bootstrap.Segments.CurrentYarus);
            Assert.AreEqual(0, bootstrap.Sanctuary.DepthTier.CurrentTier);
            Assert.IsNotNull(bootstrap.Camp.Evacuation);
        }
    }
}
