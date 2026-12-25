using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Heartwood.Rendering.Tests
{
    public class ViewportMaskTests
    {
        [TestCase("Heartwood/Model")]
        [TestCase("Heartwood/Toon")]
        [TestCase("Heartwood/Outline Hull")]
        public void ModelsAreMaskedAfterTheCanvasInTheirOwnOrder(string shader)
        {
            var go = new GameObject("Mask", typeof(RectTransform), typeof(ViewportMask));
            var source = new Material(Shader.Find(shader));
            try
            {
                var mask = go.GetComponent<ViewportMask>();
                var copy = mask.Material(source);
                Assert.AreSame(copy, mask.Material(source));
                Assert.IsTrue(copy.IsKeywordEnabled("_MASKED"));
                Assert.IsFalse(source.IsKeywordEnabled("_MASKED"));
                Assert.IsFalse(copy.GetShaderPassEnabled("ShadowCaster"));
                Assert.IsTrue(source.GetShaderPassEnabled("ShadowCaster"));
                Assert.AreEqual((float)BlendMode.SrcAlpha, copy.GetFloat("_SrcBlend"));
                Assert.AreEqual((int)RenderQueue.Transparent + 2 + source.renderQueue - (int)RenderQueue.Geometry, copy.renderQueue);
                Object.DestroyImmediate(copy); // ViewportMask only does it in Play mode
            }
            finally
            {
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(go);
            }
        }
    }
}
