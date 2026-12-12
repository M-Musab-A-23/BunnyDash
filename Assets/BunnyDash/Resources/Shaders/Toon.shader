// Bunny Dash surface shader: soft two-tone sunlight with shadows, hemisphere ambient, a rim light,
// an ink outline, a gentle "little planet" bend of the track and a dithered fade for things that
// would otherwise block the camera.
Shader "BunnyDash/Toon"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _Emission ("Emission", Color) = (0, 0, 0, 0)
        _Rim ("Rim light", Range(0, 1)) = 0.35
        _Gloss ("Gloss", Range(0, 1)) = 0
        _Outline ("Outline width", Float) = 0.022
        _Fade ("Fade near the camera", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Common.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _Emission;
            half _Rim;
            half _Gloss;
            float _Outline;
            float _Fade;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 flatWS : TEXCOORD2;      // position before the bend, for the fade
                float fog : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.flatWS = ws;
                o.positionWS = Bend(ws);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                FadeClip(i.flatWS, i.positionCS.xy, _Fade);

                half3 n = normalize(i.normalWS);
                half3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));

                // two soft tones rather than a smooth falloff
                half ndl = dot(n, sun.direction);
                half lit = smoothstep(-0.05, 0.3, ndl) * sun.shadowAttenuation;
                half3 ambient = lerp(_BunnyGround.rgb, _BunnySky.rgb, n.y * 0.5 + 0.5);
                half3 sunColor = _BunnySun.rgb * (0.82 + 0.18 * saturate(ndl));
                half3 col = _BaseColor.rgb * (ambient + sunColor * lit);

                half rim = pow(1.0 - saturate(dot(n, view)), 3.0);
                col += _BunnyRim.rgb * rim * _Rim;
                half spec = pow(saturate(dot(n, normalize(sun.direction + view))), 40.0);
                col += spec * _Gloss * lit;
                col += _Emission.rgb;

                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float3 smoothOS : TEXCOORD2;    // normals averaged per position, so hard edges do not split
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 flatWS : TEXCOORD0;
                float fog : TEXCOORD1;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(v.smoothOS);
                // keep the line readable far down the track
                float depth = -TransformWorldToView(ws).z;
                ws += n * _Outline * clamp(depth / 9.0, 0.7, 3.0);
                o.flatWS = ws;
                o.positionCS = TransformWorldToHClip(Bend(ws));
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                FadeClip(i.flatWS, i.positionCS.xy, _Fade);
                half3 col = _BaseColor.rgb * 0.12 + half3(0.012, 0.006, 0.022);
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = Bend(TransformObjectToWorld(v.positionOS.xyz));
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, n, _LightDirection));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
