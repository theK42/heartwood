using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Heartwood.Rendering
{
    // How shaders that use ModelFeatures.hlsl light whatever this camera draws: by the scene, or by a light of the
    // camera's own (for UI). A camera without one of these uses the scene's light, except those of View.SetModel,
    // which are given one with a light of its own.
    [RequireComponent(typeof(Camera))]
    public class CameraLighting : MonoBehaviour
    {
        public bool SceneLight;
        public Vector3 LightDirection = new(-0.4f, 0.6f, -0.7f); // towards the light, world space
        public Color LightColor = DefaultLight;
        public Color Ambient = DefaultAmbient;

        // For a lens blur: z > 0.5 has models write depth to alpha, as raw * x - y.
        [NonSerialized] public Vector4 LensDepth;

        // As MODEL_UI_LIGHT and MODEL_UI_AMBIENT in ModelFeatures.hlsl.
        private static readonly Color DefaultLight = new Color(0.75f, 0.75f, 0.75f).gamma;
        private static readonly Color DefaultAmbient = new Color(0.25f, 0.25f, 0.25f).gamma;

        private static Pass _pass;

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Hook()
        {
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            RenderPipelineManager.beginCameraRendering += Enqueue;
            Heartwood.UI.View.ModelCameraCreated -= LightModelCamera;
            Heartwood.UI.View.ModelCameraCreated += LightModelCamera;
        }

        private static void LightModelCamera(Camera camera) => camera.gameObject.AddComponent<CameraLighting>();

        // For every camera, or one without settings would keep those of whichever was drawn before it.
        private static void Enqueue(ScriptableRenderContext context, Camera camera)
        {
            // Not GetUniversalAdditionalCameraData, which would add one to the Editor's own cameras.
            var renderer = camera.TryGetComponent(out UniversalAdditionalCameraData data)
                ? data.scriptableRenderer
                : UniversalRenderPipeline.asset != null ? UniversalRenderPipeline.asset.scriptableRenderer : null;
            renderer?.EnqueuePass(_pass ??= new Pass());
        }

        // A pass, not Shader.SetGlobal calls, so that the values stay in order with each camera's draws.
        private class Pass : ScriptableRenderPass
        {
            private static readonly int SceneLightId = Shader.PropertyToID("_ModelSceneLight");
            private static readonly int FogId = Shader.PropertyToID("_ModelSceneFog");
            private static readonly int DirectionId = Shader.PropertyToID("_ModelUiLightDir");
            private static readonly int ColorId = Shader.PropertyToID("_ModelUiLightColor");
            private static readonly int AmbientId = Shader.PropertyToID("_ModelUiAmbient");
            private static readonly int LensDepthId = Shader.PropertyToID("_ModelLensDepth");

            private class Data
            {
                public float SceneLight, Fog;
                public Vector4 Direction, Color, Ambient, LensDepth;
            }

            public Pass() => renderPassEvent = RenderPassEvent.BeforeRendering;

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                using var builder = renderGraph.AddUnsafePass<Data>("Camera lighting", out var data);
                var camera = frameData.Get<UniversalCameraData>().camera;
                if (camera.TryGetComponent(out CameraLighting lighting) && lighting.isActiveAndEnabled)
                {
                    data.SceneLight = lighting.SceneLight ? 1f : 0f;
                    data.Direction = lighting.LightDirection.normalized;
                    data.Color = lighting.LightColor.linear;
                    data.Ambient = lighting.Ambient.linear;
                    data.Ambient.w = 1f;
                    data.LensDepth = lighting.LensDepth;
                }
                else
                {
                    data.SceneLight = 1f;
                    data.Direction = data.Color = data.Ambient = data.LensDepth = Vector4.zero;
                }

                data.Fog = RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear ? 1f : 0f;
                builder.AllowGlobalStateModification(true);
                builder.AllowPassCulling(false);
                builder.SetRenderFunc(static (Data d, UnsafeGraphContext context) =>
                {
                    context.cmd.SetGlobalFloat(SceneLightId, d.SceneLight);
                    context.cmd.SetGlobalFloat(FogId, d.Fog);
                    context.cmd.SetGlobalVector(DirectionId, d.Direction);
                    context.cmd.SetGlobalVector(ColorId, d.Color);
                    context.cmd.SetGlobalVector(AmbientId, d.Ambient);
                    context.cmd.SetGlobalVector(LensDepthId, d.LensDepth);
                });
            }
        }
    }
}
