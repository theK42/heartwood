#ifndef HEARTWOOD_MODEL_SHADOWS
#define HEARTWOOD_MODEL_SHADOWS

// The main light's shadows, for cameras lit by the scene. Include with #include_with_pragmas, in the
// passes that receive shadows only, and directly: Unity ignores the pragmas of a file inside a plain include.
// The keywords are URP's, but branched on as the shader runs: as multi_compile they would be 15 times the variants.
#pragma dynamic_branch _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#pragma dynamic_branch_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "ModelFeatures.hlsl"

// 1 is lit. offset: how far to move from the surface along its normal before looking, for models of few triangles,
// whose facets would otherwise show in their own shadow.
float ModelShadow(float3 world, float3 normal, float offset)
{
    if (!ModelSceneLit() || !MainLightShadowsAvailable()) return 1;
    float lit = SampleMainLightRealtimeShadow(TransformWorldToShadowCoord(world + normal * offset, false), false);
    return lerp(lit, 1, GetMainLightShadowFade(world)); // out at the shadow distance, not cut off there
}

#endif
