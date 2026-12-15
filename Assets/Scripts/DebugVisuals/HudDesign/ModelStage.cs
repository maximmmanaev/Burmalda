using UnityEngine;
using UnityEngine.UI;

namespace Burmalda.DebugVisuals.HudDesign
{
    // One transparent render target per visible panel. No scene lights, colliders or camera tags.
    internal sealed class ModelStage : MonoBehaviour
    {
        private const int Layer = 30;
        private Camera _camera;
        private Material _material;
        private RenderTexture _texture;
        private RawImage _image;
        public Transform Root { get; private set; }

        public static ModelStage Create(RectTransform view, int width, int height, float halfHeight, float pitch)
        {
            var stage = view.gameObject.AddComponent<ModelStage>();
            stage._image = view.gameObject.AddComponent<RawImage>();
            stage._image.raycastTarget = false;
            stage._material = new Material(Resources.Load<Shader>("Ember/Relief"));
            stage.Root = new GameObject("Models").transform;
            stage.Root.SetParent(view, false);
            stage.Root.position = new Vector3(0, -2000, 0);
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                return stage;
            stage._texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var camera = stage._camera = new GameObject("Detail camera").AddComponent<Camera>();
            camera.transform.SetParent(stage.Root, false);
            camera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            camera.transform.localPosition = camera.transform.localRotation * Vector3.back * 20f;
            camera.orthographic = true;
            camera.orthographicSize = halfHeight;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 40;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask = 1 << Layer;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.targetTexture = stage._texture;
            stage._image.texture = stage._texture;
            return stage;
        }

        public Transform Add(string key, Vector3 position)
        {
            var go = new GameObject(key) { layer = Layer };
            go.transform.SetParent(Root, false);
            go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = EmberKit.Get(key);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        private void LateUpdate()
        {
            // Canvas scale and position vary across screens. Keep the 3D stage in world units.
            Root.localScale = Vector3.one / transform.lossyScale.x;
            Root.position = new Vector3(0, -2000, 0);
            _material.SetFloat("_Clock", Time.unscaledTime);
        }

        private void OnDisable()
        {
            if (_texture != null) _texture.Release();
        }

        private void OnDestroy()
        {
            if (_camera != null) _camera.targetTexture = null;
            Destroy(_texture);
            Destroy(_material);
        }
    }
}
