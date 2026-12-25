// Flat areas of colour with clean edges: light, shade, a deeper shade in corners, and a highlight.
// Variant budget: 3 (unmasked, masked, and the shadow pass).
Shader "Heartwood/Toon"
{
    Properties
    {
        _Color ("Color", Color) = (0.13, 0.66, 0.66, 1)
        _ShadeColor ("Shade", Color) = (0.07, 0.36, 0.50, 1)
        _LightColor ("Highlight", Color) = (0.93, 1.0, 0.96, 1)
        // Steps show every step of a normal map as a jagged edge, so it may need 16 bits a channel.
        [NoScaleOffset] _NormalMap ("Normals", 2D) = "bump" {}
        [NoScaleOffset] _OcclusionMap ("Occlusion", 2D) = "white" {}
        _Detail ("Use the maps; 0 for only the vertices, with occlusion in green", Float) = 1
        _ShadowOffset ("Shadows: distance kept from the surface", Float) = 0.03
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
            float4 _ShadeColor;
            float4 _LightColor;
            float4 _NormalMap_TexelSize;
            float _Detail;
            float _ShadowOffset;
            MODEL_MASK_FIELDS
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend], One [_DstBlend]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ _MASKED
            #include_with_pragmas "ModelShadows.hlsl"

            TEXTURE2D(_NormalMap);    SAMPLER(sampler_NormalMap);
            TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 tangent : TEXCOORD2;
                float3 uv : TEXCOORD3; // z: how open the vertex is
            #ifdef _MASKED
                float4 screen : TEXCOORD4;
            #endif
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformObjectToHClip(input.position.xyz); // see ModelFeatures
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.tangent = ModelTangent(input.tangent);
                output.uv = float3(input.uv, input.color.g);
            #ifdef _MASKED
                output.screen = ComputeScreenPos(output.position);
            #endif
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 toLight, key, fill;
                ModelRelativeLight(toLight, key, fill);
                bool maps = _Detail > 0.5;
                float3 normal = maps && ModelHasMap(_NormalMap_TexelSize)
                    ? ModelMappedNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv.xy), input.normal, input.tangent)
                    : normalize(input.normal);
                float open = maps ? SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, input.uv.xy).r : input.uv.z;
                float3 view = GetWorldSpaceNormalizeViewDir(input.world);

                float facing = dot(normal, toLight);
                float shadow = CrispStep(0.5, ModelShadow(input.world, normal, _ShadowOffset), 0.06);
                float lit = CrispStep(0.12, facing, 0.004) * shadow;
                float3 color = lerp(_ShadeColor.rgb * fill, _Color.rgb * key, lit);
                color *= lerp(float3(0.62, 0.60, 0.72), 1, CrispStep(0.34, open, 0.01));

                // Light catching the far edge of the shaded side.
                float edge = 1 - dot(normal, view);
                color = lerp(color, _Color.rgb * key * 0.95, 0.55 * (1 - lit) * CrispStep(0.72, edge * smoothstep(-0.1, 0.5, -facing + 0.3 * normal.y), 0.01));

                float shine = dot(normal, normalize(toLight + view));
                color = lerp(color, _LightColor.rgb * key, lit * CrispStep(0.975, shine, 0.0012));

                float alpha = 1;
            #ifdef _MASKED
                alpha = ModelMask(input.screen, _MaskRect, _MaskSize);
            #endif
                color = ModelFog(color, -TransformWorldToView(input.world).z);
                return float4(color, ModelAlpha(alpha, input.position.z));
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
