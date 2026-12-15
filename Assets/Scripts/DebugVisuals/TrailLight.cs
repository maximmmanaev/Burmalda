using Burmalda.Movement;
using UnityEngine;

namespace Burmalda.DebugVisuals
{
    // At most eight overlays, including when a very long trail is still intact.
    public sealed class TrailLight
    {
        private readonly MeshRenderer[] _edges = new MeshRenderer[8];
        private readonly MaterialPropertyBlock _properties = new();
        private readonly Material _material;
        private GridTraceTrail _trail;
        private int _length;
        private float _landed;

        public TrailLight(Transform root)
        {
            _material = new Material(Resources.Load<Shader>("Ember/Trail"));
            for (int i = 0; i < _edges.Length; ++i)
            {
                var obj = new GameObject("Trail edge");
                obj.transform.SetParent(root, false);
                obj.transform.rotation = Quaternion.Euler(90, 0, 0);
                obj.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                var edge = _edges[i] = obj.AddComponent<MeshRenderer>();
                edge.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                edge.sharedMaterial = _material;
                edge.enabled = false;
            }
        }

        public static float Pulse(int count, float elapsed)
        {
            if (count < 2) return 1f;
            float t = Mathf.Clamp01(elapsed / .3f);
            float strength = count % 5 == 0 ? .32f : .17f;
            return 1 + strength * Mathf.Sin(t * Mathf.PI * 2) * (1 - t) * (1 - t);
        }

        public static float ImpactProgress(int index, float age) =>
            index == 0 ? Mathf.Clamp01(age / .32f) : 1f;

        public void Draw(GridTraceInputController input, int count, float glow)
        {
            if (_trail != input.Trail)
            {
                _trail = input.Trail;
                _length = _trail.Path.Count;
                _landed = -1;
            }
            if (_length != _trail.Path.Count)
            {
                _length = _trail.Path.Count;
                _landed = Time.time;
            }
            float age = Time.time - _landed;
            for (int i = 0; i < _edges.Length; ++i)
            {
                var edge = _edges[i];
                float progress = ImpactProgress(i, age);
                edge.enabled = false;
                if (i >= count || i >= _length || (progress >= 1 && glow <= 0)) continue;
                var cell = _trail.Path[_length - 1 - i];
                if (!BootGait.CanPrint(input.Grid, cell) || !input.Grid.TryGetTile(cell, out var tile)
                    || tile.IsTrapTrigger || tile.IsBlocked) continue;

                edge.enabled = true;
                var tr = edge.transform;
                tr.position = input.Projection.ToWorldPosition(cell) + Vector3.up * .056f;
                tr.localScale = Vector3.one * input.Projection.TileSize * .98f;
                _properties.SetVector("_Pulse", new Vector4(progress,
                    (.36f + .54f * glow) * (1 - i * .1f), glow, 0));
                edge.SetPropertyBlock(_properties);
            }
        }

        public void Dispose() => Object.Destroy(_material);
    }
}
