#ifndef HEARTWOOD_MODEL_FEATURES
#define HEARTWOOD_MODEL_FEATURES

// What every shader for 3D models can do, whatever its look: be lit as its camera says (CameraLighting), be masked
// and clipped in UI (ViewportMask, CellClip), and write depth to alpha for a lens blur (CameraLighting.LensDepth).
// A game's own shader includes this and writes its own look; Model.shader is the example to start from. Shadows are in
// ModelShadows.hlsl and ModelShadowCaster.hlsl.
// What varies by scene, screen or camera is a constant here, not a keyword, so it costs no variants.
//
// Include after URP's Core.hlsl and Lighting.hlsl. To be masked, a shader needs:
//   #pragma multi_compile_local _ _MASKED   (multi_compile, not shader_feature: ViewportMask turns it on at run
//                                            time, on copies no build can see)
//   MODEL_MASK_FIELDS in its UnityPerMaterial, the _Mask... and _SrcBlend, _DstBlend properties, and
//   Blend [_SrcBlend] [_DstBlend], One [_DstBlend]
//   a screen position from ComputeScreenPos, for ModelMask
// Its clip position must come from TransformObjectToHClip, exactly as in ModelMaskedDepth.shader, or the depth test
// against that shader's depth fails.
#include "ViewportMask.hlsl"
#include "CellClip.hlsl"

#define MODEL_MASK_FIELDS float4 _MaskRect; float4 _MaskSize; float _SrcBlend; float _DstBlend;
sampler2D _MaskTex;

// Set per camera.
float _ModelSceneLight; // > 0.5: lit by the scene
float _ModelSceneFog;          // > 0.5: the scene has linear fog
float4 _ModelUiLightDir;       // xyz: towards the UI's light, world space
float4 _ModelUiLightColor;
float4 _ModelUiAmbient;        // a > 0.5: the three UI values have been set
float4 _ModelLensDepth;        // z > 0.5: write depth to alpha, as raw * x - y

// What a light of a camera's own is unless told otherwise. As in CameraLighting.
#define MODEL_UI_LIGHT 0.75
#define MODEL_UI_AMBIENT 0.25

bool ModelSceneLit() { return _ModelSceneLight > 0.5; }

// The camera's own light. With no camera setting one, a fixed one.
void ModelUiLight(out float3 direction, out float3 color, out float3 ambient)
{
    bool set = _ModelUiAmbient.a > 0.5;
    direction = set ? _ModelUiLightDir.xyz : normalize(float3(-0.4, 0.6, -0.7));
    color = set ? _ModelUiLightColor.rgb : MODEL_UI_LIGHT;
    ambient = set ? _ModelUiAmbient.rgb : MODEL_UI_AMBIENT;
}

// The light for a look with colours of its own for light and shade, tuned for a plain white light: how much stronger
// or weaker than that it is. In the scene only the main light is looked at, not the ambient.
void ModelRelativeLight(out float3 direction, out float3 key, out float3 fill)
{
    direction = _MainLightPosition.xyz;
    key = _MainLightColor.rgb;
    fill = 1;
    if (ModelSceneLit()) return;
    ModelUiLight(direction, key, fill);
    key /= MODEL_UI_LIGHT;
    fill /= MODEL_UI_AMBIENT;
}

// The vertex's tangent in world space, for ModelMappedNormal. In w, which way the bitangent goes: the other way on
// objects mirrored by a negative scale.
float4 ModelTangent(float4 tangent)
{
    return float4(TransformObjectToWorldDir(tangent.xyz), tangent.w * GetOddNegativeScale());
}

// Whether a material has a texture of its own, from its _..._TexelSize: the ones Unity puts in for none are tiny.
// Without a normal map this skips the work, and the need for tangents.
bool ModelHasMap(float4 texelSize) { return texelSize.z > 8; }

// The normal from a normal map, in world space. stored: the texture as sampled, either of the importer's normal map
// type or plain data with x and y in red and green (and 1 in alpha). normal and tangent: as interpolated, not
// normalized, which is what bakers expect.
float3 ModelMappedNormal(float4 stored, float3 normal, float4 tangent)
{
    float2 xy = float2(stored.r * stored.a, stored.g) * 2 - 1; // the importer may put x in alpha, with 1 in red
    float3 bitangent = cross(normal, tangent.xyz) * (tangent.w < 0 ? -1 : 1);
    return normalize(tangent.xyz * xy.x + bitangent * xy.y + normal * sqrt(saturate(1 - dot(xy, xy))));
}

// A step as wide as a pixel, at least.
float CrispStep(float edge, float value, float width)
{
    float w = max(fwidth(value) * 0.7, width);
    return smoothstep(edge - w, edge + w, value);
}

// depth: distance in front of the camera
float3 ModelFog(float3 color, float depth)
{
    if (ModelSceneLit() && _ModelSceneFog > 0.5)
        color = lerp(unity_FogColor.rgb, color, saturate(depth * unity_FogParams.z + unity_FogParams.w));
    return color;
}

// How much of the pixel the mask and the cell let through. Drops the pixel if that is nothing.
float ModelMask(float4 screen, float4 rect, float4 size)
{
    float2 screenUV = screen.xy / screen.w;
    float alpha = ViewportMaskAlpha(screenUV, rect, size, _MaskTex) * CellAlpha(screenUV);
    clip(alpha - 1.0 / 255);
    return alpha;
}

// The alpha to write: the mask's, or for a lens blur the depth. raw: SV_Position.z
float ModelAlpha(float masked, float raw)
{
    if (_ModelLensDepth.z < 0.5) return masked;
#if !UNITY_REVERSED_Z
    raw = 1 - raw;
#endif
    return saturate(raw * _ModelLensDepth.x - _ModelLensDepth.y);
}

#endif
