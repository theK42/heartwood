using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Heartwood.Rendering.Tests
{
    // Draws a white square facing the camera and looks at its middle.
    public abstract class DrawingTests
    {
        protected const int Layer = 31;
        private readonly List<Object> _made = new();
        private RenderTexture _target;
        protected GameObject Square { get; private set; }
        protected Material Material { get; private set; }
        private bool _async, _fog;
        private Light _sun;
        private AmbientMode _ambientMode;
        private Color _ambient;

        [SetUp]
        public void SetUp()
        {
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset) Assert.Ignore("Needs URP.");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Needs a graphics device.");
            _async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false; // or the first pictures are of cyan placeholders
            _ambientMode = RenderSettings.ambientMode;
            _ambient = RenderSettings.ambientLight;
            _fog = RenderSettings.fog;
            _sun = RenderSettings.sun;
            RenderSettings.fog = false;
            _target = Made(new RenderTexture(16, 16, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear));

            Square = Made(GameObject.CreatePrimitive(PrimitiveType.Quad));
            Square.layer = Layer;
            Square.transform.position = Far;
            Material = Made(new Material(Shader.Find("Heartwood/Model")));
            Material.SetColor("_Color", Color.white);
            Square.GetComponent<Renderer>().sharedMaterial = Material;
        }

        [TearDown]
        public void TearDown()
        {
            if (_target == null) return; // ignored
            ShaderUtil.allowAsyncCompilation = _async;
            RenderSettings.ambientMode = _ambientMode;
            RenderSettings.ambientLight = _ambient;
            RenderSettings.fog = _fog;
            RenderSettings.sun = _sun;
            for (var i = _made.Count - 1; i >= 0; i--) Object.DestroyImmediate(_made[i]);
            _made.Clear();
            _target = null;
        }

        protected static readonly Vector3 Far = new(0f, 5000f, 0f); // from anything in an open scene

        protected Camera Camera()
        {
            var camera = Made(new GameObject("Test camera")).AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.position = Far + Vector3.back;
            camera.orthographic = true;
            camera.orthographicSize = 0.25f;
            camera.cullingMask = 1 << Layer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.targetTexture = _target;
            LeanCamera.Apply(camera);
            return camera;
        }

        protected Color Draw(Camera camera)
        {
            camera.Render();
            var active = RenderTexture.active;
            RenderTexture.active = _target;
            var pixels = Made(new Texture2D(16, 16, TextureFormat.RGBA32, false, true));
            pixels.ReadPixels(new Rect(0, 0, 16, 16), 0, 0);
            RenderTexture.active = active;
            return pixels.GetPixel(8, 8);
        }

        protected static void Same(Color expected, Color actual)
        {
            for (var i = 0; i < 4; i++) Assert.AreEqual(expected[i], actual[i], 0.02f, $"{expected} and {actual}");
        }

        protected T Made<T>(T it) where T : Object
        {
            _made.Add(it);
            return it;
        }
    }
}
