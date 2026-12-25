using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Heartwood.Rendering.Tests
{
    public class ModelShaderTests : DrawingTests
    {
        private static readonly Vector3 FromTheRight = new Vector3(1f, 0f, -1f).normalized;
        private static readonly float Slanted = Mathf.Sqrt(0.5f);

        [Test]
        public void WithoutMapsTheVertexNormalIsUsedAsItIs()
        {
            var camera = Lit(FromTheRight, Color.white, Color.black);
            Same(Grey(Slanted), Draw(camera));

            // Even with no tangents.
            var filter = Square.GetComponent<MeshFilter>();
            var bare = Made(Object.Instantiate(filter.sharedMesh));
            bare.tangents = null;
            filter.sharedMesh = bare;
            Same(Grey(Slanted), Draw(camera));
        }

        [Test]
        public void TheBaseMapTintsTheColor()
        {
            Material.SetTexture("_BaseMap", Map(new Color(1f, 0f, 1f)));
            Material.SetColor("_Color", new Color(1f, 1f, 0f));
            Same(Color.red, Draw(Lit(Vector3.back, Color.white, Color.black)));
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void TheNormalMapTurnsTheSurface(float height)
        {
            // Mirrored upside down, the picture's up is the world's down.
            Material.SetTexture("_NormalMap", Map(new Color(0.5f, 0.5f + 0.5f * Slanted, 1f)));
            Square.transform.localScale = new Vector3(1f, height, 1f);
            var towards = new Vector3(0f, height, -1f).normalized;
            Same(Color.white, Draw(Lit(towards, Color.white, Color.black)));
            Same(Color.black, Draw(Lit(new Vector3(0f, -height, -1f).normalized, Color.white, Color.black)));
        }

        [Test]
        public void OcclusionDarkensOnlyTheAmbientLight()
        {
            Material.SetTexture("_OcclusionMap", Map(Color.black));
            Same(Color.black, Draw(Lit(Vector3.back, Color.black, Color.white)));
            Same(Color.white, Draw(Lit(Vector3.back, Color.white, Color.white)));
        }

        [Test]
        public void ItCastsAndReceivesShadowsInTheScenesLight()
        {
            var sun = Made(new GameObject("Sun")).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Hard;
            sun.color = Color.white;
            sun.transform.forward = Vector3.forward;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            var camera = Camera();
            camera.gameObject.AddComponent<CameraLighting>().SceneLight = true;
            camera.GetUniversalAdditionalCameraData().renderShadows = true;
            var lit = Draw(camera);
            Assert.Greater(lit.r, 0.5f);

            var blocker = Made(GameObject.CreatePrimitive(PrimitiveType.Cube));
            blocker.layer = Layer;
            blocker.transform.position = Far + Vector3.back * 3f; // behind the camera
            blocker.transform.localScale = new Vector3(2f, 2f, 0.5f);
            blocker.GetComponent<Renderer>().sharedMaterial = Material;
            Assert.Less(Draw(camera).r, 0.05f);

            // A camera with a light of its own has no shadows.
            Same(Color.white, Draw(Lit(Vector3.back, Color.white, Color.black)));
        }

        private Camera Lit(Vector3 towards, Color light, Color ambient)
        {
            var camera = Camera();
            var lighting = camera.gameObject.AddComponent<CameraLighting>();
            lighting.LightDirection = towards;
            lighting.LightColor = light;
            lighting.Ambient = ambient;
            return camera;
        }

        private static Color Grey(float value) => new(value, value, value, 1f);

        private Texture2D Map(Color color)
        {
            var map = Made(new Texture2D(16, 16, TextureFormat.RGBA32, false, true));
            var pixels = new Color[256];
            System.Array.Fill(pixels, new Color(color.r, color.g, color.b, 1f));
            map.SetPixels(pixels);
            map.Apply();
            return map;
        }
    }
}
