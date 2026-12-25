using NUnit.Framework;
using UnityEngine;

namespace Heartwood.Rendering.Tests
{
    public class CameraLightingTests : DrawingTests
    {
        [Test]
        public void ACameraUsesItsOwnLight()
        {
            var camera = Camera();
            var lighting = camera.gameObject.AddComponent<CameraLighting>();
            lighting.LightDirection = Vector3.back; // from the camera's side
            lighting.LightColor = Color.red;
            lighting.Ambient = Color.black;
            Same(Color.red, Draw(camera));
            lighting.LightDirection = Vector3.forward;
            Same(Color.black, Draw(camera));
        }

        [Test]
        public void ACameraWithoutSettingsDoesNotKeepThoseOfTheLastOne()
        {
            var plain = Camera();
            var before = Draw(plain);

            var red = Camera();
            var lighting = red.gameObject.AddComponent<CameraLighting>();
            lighting.LightDirection = Vector3.back;
            lighting.LightColor = Color.red;
            lighting.Ambient = Color.black;
            lighting.LensDepth = new Vector4(1f, 0f, 1f);
            Draw(red);

            Same(before, Draw(plain));
        }

        [Test]
        public void ADisabledOneCountsAsNone()
        {
            var plain = Camera();
            var before = Draw(plain);
            plain.gameObject.AddComponent<CameraLighting>().enabled = false;
            Same(before, Draw(plain));
        }
    }
}
