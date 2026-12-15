using UnityEngine;

namespace Burmalda.DebugVisuals.HudDesign
{
    // Face normals match the pips baked by Tools/Sculta/camp.py. The simulation owns both values.
    public static class EmberDie
    {
        private static readonly Vector3[] Faces =
            { Vector3.zero, Vector3.back, Vector3.up, Vector3.right, Vector3.left, Vector3.down, Vector3.forward };

        public static Quaternion Rotation(int value, int side, float t)
        {
            var rest = Quaternion.Euler(-9, side * 8, -side * 7) * Quaternion.FromToRotation(Faces[value], Vector3.back);
            float remaining = (1 - t) * (1 - t);
            return Quaternion.Euler(720 * remaining, side * 540 * remaining, side * 360 * remaining) * rest;
        }

        public static float Lift(float t)
        {
            if (t < .62f) return .48f * Mathf.Sin(Mathf.PI * t / .62f);
            return .12f * Mathf.Abs(Mathf.Sin(Mathf.PI * (t - .62f) / .38f));
        }

        internal static void Pose(Transform die, int value, int side, float t)
        {
            die.localRotation = Rotation(value, side, t);
            die.localPosition = new Vector3(side * (.86f + Lift(t) * .28f), Lift(t) - .18f, 0);
        }
    }
}
