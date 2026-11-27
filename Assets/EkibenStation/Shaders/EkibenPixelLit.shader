Shader "Ekiben/PixelLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _OutlineColor ("Outline Color", Color) = (0.14, 0.10, 0.08, 1)
        _OutlinePixels ("Outline Pixels", Range(0, 3)) = 1.15
        _QuantizeSteps ("Palette Steps", Range(8, 64)) = 24
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "PixelForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _EmissionColor;
                half4  _OutlineColor;
                float  _OutlinePixels;
                float  _QuantizeSteps;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half3 albedo = texCol.rgb * _BaseColor.rgb;

                float3 normalWS = normalize(IN.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                float ndotl = dot(normalWS, mainLight.direction);
                float shadowMix = lerp(0.55, 1.0, mainLight.shadowAttenuation);
                float litVal = ndotl * shadowMix;

                // Cozy 3-band pixel cel shading with warm umber shadow
                half3 celTint = half3(0.62, 0.53, 0.50);
                if (litVal > 0.04) celTint = half3(0.89, 0.86, 0.82);
                if (litVal > 0.42) celTint = half3(1.08, 1.05, 0.99);

                half3 ambient = SampleSH(normalWS) * 0.24;
                float topRim = saturate(normalWS.y) * 0.06;

                half3 litColor = albedo * (celTint * mainLight.color + ambient + topRim);

                // Subtle 2x2 Bayer ordered dither palette quantization
                int2 px = int2(IN.positionCS.xy) & 1;
                float bayer = (px.x == 0) ? ((px.y == 0) ? -0.375 : 0.125) : ((px.y == 0) ? 0.375 : -0.125);
                float steps = max(8.0, _QuantizeSteps);
                litColor = floor(saturate(litColor) * steps + 0.5 + bayer) / steps;

                litColor += _EmissionColor.rgb;
                litColor = MixFog(litColor, IN.fogFactor);
                return half4(litColor, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "PixelOutline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float  fogFactor  : TEXCOORD0;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _EmissionColor;
                half4  _OutlineColor;
                float  _OutlinePixels;
                float  _QuantizeSteps;
            CBUFFER_END

            Varyings vertOutline(Attributes IN)
            {
                Varyings OUT;
                if (_OutlinePixels <= 0.001)
                {
                    OUT.positionCS = float4(0.0, 0.0, -2.0, 1.0);
                    OUT.fogFactor = 0.0;
                    return OUT;
                }

                float4 posCS = TransformObjectToHClip(IN.positionOS.xyz);
                float4 tipCS = TransformObjectToHClip(IN.positionOS.xyz + normalize(IN.normalOS) * 0.01);

                float2 ndcPos = posCS.xy / max(abs(posCS.w), 1e-5);
                float2 ndcTip = tipCS.xy / max(abs(tipCS.w), 1e-5);
                float2 screenDelta = (ndcTip - ndcPos) * _ScreenParams.xy;
                float len = length(screenDelta);
                float2 screenDir = len > 1e-5 ? (screenDelta / len) : float2(0.0, 1.0);

                posCS.xy += screenDir * (_OutlinePixels * 2.0 / _ScreenParams.xy) * posCS.w;
                OUT.positionCS = posCS;
                OUT.fogFactor = ComputeFogFactor(posCS.z);
                return OUT;
            }

            half4 fragOutline(Varyings IN) : SV_Target
            {
                half3 col = MixFog(_OutlineColor.rgb, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
