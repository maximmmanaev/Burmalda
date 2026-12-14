using System;
using Burmalda.Core;
using Burmalda.Movement;
using UnityEngine;

namespace Burmalda.DebugVisuals
{
    // Path counts only new cells. A step back also transfers weight.
    public sealed class BootGait : IDisposable
    {
        private readonly GridTraceTrail _trail;
        private GridCoordinate _last;
        public bool RightNext { get; private set; } = true;

        public static bool CanPrint(TunnelGrid grid, GridCoordinate coordinate) =>
            grid.TryGetTile(coordinate, out var tile) && !tile.IsDestroyed &&
            !tile.IsBombCollapsed && tile.LethalTrap != LethalTrapType.Lava;

        public BootGait(GridTraceTrail trail)
        {
            _trail = trail;
            _last = trail.CurrentPosition;
            trail.PositionChanged += Land;
        }

        private void Land(GridCoordinate next)
        {
            if (_last != next) RightNext = !_last.IsAdjacentTo(next) || !RightNext;
            _last = next;
        }

        public void Dispose() => _trail.PositionChanged -= Land;
    }

#if BURMALDA_CRAZYGAMES_BASIC
    internal sealed class BootPrints : IDisposable
    {
        private readonly BootGait _gait;
        private readonly Transform _left;
        private readonly Transform _right;
        private Camera _camera;

        public BootPrints(GridTraceInputController input, Transform parent)
        {
            _gait = new BootGait(input.Trail);
            _left = Create(parent, -1, input.Projection.TileSize);
            _right = Create(parent, 1, input.Projection.TileSize);
        }

        private static Transform Create(Transform parent, int side, float size)
        {
            var obj = new GameObject(side > 0 ? "Right print" : "Left print");
            obj.transform.SetParent(parent, false);
            obj.transform.localScale = new Vector3(.1925f, .4f, 1) * size;
            obj.transform.rotation = Quaternion.Euler(90, side * 8, 0);
            obj.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = EmberKit.Stone;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var properties = new MaterialPropertyBlock();
            properties.SetFloat("_Mode", side > 0 ? 8 : 7);
            renderer.SetPropertyBlock(properties);
            return obj.transform;
        }

        public void Place(GridTraceInputController input)
        {
            if (_camera == null) _camera = Camera.main;
            var size = input.Projection.TileSize;
            var center = input.Projection.ToWorldPosition(input.Trail.CurrentPosition) + Vector3.up * .05f;
            float lead = _gait.RightNext ? -.0275f : .0275f;
            var offset = new Vector3(.0915f, 0, lead) * size;
            _left.position = center - offset;
            _right.position = center + offset;
            var current = input.Trail.CurrentPosition;
            var preview = input.IsAlive && input.IsPressed && _camera != null ? input.PreviewTarget : null;
            var left = !_gait.RightNext && preview.HasValue ? preview.Value : current;
            var right = _gait.RightNext && preview.HasValue ? preview.Value : current;
            _left.gameObject.SetActive(input.IsAlive && BootGait.CanPrint(input.Grid, left));
            _right.gameObject.SetActive(input.IsAlive && BootGait.CanPrint(input.Grid, right));
            if (!preview.HasValue) return;
            var ray = _camera.ScreenPointToRay(input.CurrentScreenPosition);
            if (new Plane(Vector3.up, center).Raycast(ray, out var distance))
                (_gait.RightNext ? _right : _left).position = ray.GetPoint(distance);
        }

        public void Dispose()
        {
            _gait.Dispose();
            UnityEngine.Object.Destroy(_left.gameObject);
            UnityEngine.Object.Destroy(_right.gameObject);
        }
    }
#endif
}
