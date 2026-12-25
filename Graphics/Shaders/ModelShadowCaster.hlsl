#ifndef HEARTWOOD_MODEL_SHADOW_CASTER
#define HEARTWOOD_MODEL_SHADOW_CASTER

// A model's shadow pass. Include after the shader's own UnityPerMaterial, which the SRP batcher wants to be the same
// in every pass, and give the pass:
//   Tags { "LightMode" = "ShadowCaster" }  ColorMask 0  Cull Front
//   #pragma vertex ShadowVertex   #pragma fragment ShadowFragment
// The far side casts, so that the near one's facets can't shadow themselves.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

float3 _LightDirection;

float4 ShadowVertex(float4 position : POSITION, float3 normal : NORMAL) : SV_POSITION
{
    float3 world = TransformObjectToWorld(position.xyz);
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(world, TransformObjectToWorldNormal(normal), _LightDirection)));
}

float4 ShadowFragment() : SV_Target { return 0; }

#endif
