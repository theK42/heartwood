// The one shader for 3D models, in the world and in the UI. Which lighting a pixel gets is
// decided per camera (CameraLighting), so one material serves both, at the same time.
//
// Variant budget: 3 (unmasked, masked, and the shadow pass). Anything that varies by scene, screen, camera
// or material is a constant, not a keyword. Adding a keyword doubles the budget at least; don't, without
// deciding to. No additional lights or depth passes.
Shader "Heartwood/Model"
{
    Properties
    {
        [MainColor] _Color ("Color", Color) = (1, 0.6, 0.2, 1)
        [MainTexture] _BaseMap ("Base Color (its tiling is for all maps)", 2D) = "white" {}
        // The importer's normal map type, or plain data with x and y in red and green.
        [NoScaleOffset] _NormalMap ("Normals", 2D) = "bump" {}
        [NoScaleOffset] _OcclusionMap ("Occlusion (red)", 2D) = "white" {}
        _ShadowOffset ("Shadows: distance kept from the surface", Float) = 0
        [HideInInspector] _SrcBlend ("Source Blend", Float) = 1
        [HideInInspector] _DstBlend ("Destination Blend", Float) = 0
        [HideInInspector] _MaskRect ("Mask Rect", Vector) = (0, 0, 0, 0)
        [HideInInspector] _MaskSize ("Mask Size", Vector) = (0, 0, 0, 0)
        [HideInInspector] _MaskTex ("Mask Shape", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "ModelFeatures.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float4 _BaseMap_ST;
            float4 _NormalMap_TexelSize;
            float _ShadowOffset;
            MODEL_MASK_FIELDS
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend], One [_DstBlend]
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ _MASKED
            #include_with_pragmas "ModelShadows.hlsl"

            TEXTURE2D(_BaseMap);      SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap);    SAMPLER(sampler_NormalMap);
            TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 world : TEXCOORD0; // w: distance in front of the camera
                float3 normal : TEXCOORD1;
                float4 tangent : TEXCOORD2;
                float2 uv : TEXCOORD3;
            #ifdef _MASKED
                float4 screen : TEXCOORD4;
            #endif
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.world.xyz = TransformObjectToWorld(input.position.xyz);
                output.world.w = -TransformWorldToView(output.world.xyz).z;
                // Exactly as ModelMaskedDepth computes it, or the depth test against its depth fails.
                output.position = TransformObjectToHClip(input.position.xyz);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.tangent = ModelTangent(input.tangent);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            #ifdef _MASKED
                output.screen = ComputeScreenPos(output.position);
            #endif
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float alpha = 1;
            #ifdef _MASKED
                alpha = ModelMask(input.screen, _MaskRect, _MaskSize);
            #endif
                float3 color = _Color.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                float open = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, input.uv).r;
                float3 normal = normalize(input.normal);
                float4 stored = SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv);
                if (ModelHasMap(_NormalMap_TexelSize)) normal = ModelMappedNormal(stored, input.normal, input.tangent);

                float3 toLight, light, ambient;
                if (ModelSceneLit())
                {
                    toLight = _MainLightPosition.xyz;
                    light = _MainLightColor.rgb * ModelShadow(input.world.xyz, normalize(input.normal), _ShadowOffset);
                    ambient = SampleSH(normal);
                }
                else ModelUiLight(toLight, light, ambient);

                color *= ambient * open + light * saturate(dot(normal, toLight));
                return float4(ModelFog(color, input.world.w), ModelAlpha(alpha, input.position.z));
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Front
            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #include "ModelShadowCaster.hlsl"
            ENDHLSL
        }
    }
}
