// Painted sky: gradient, sun (or moon), drifting puffy clouds and, underground, glowing specks.
Shader "BunnyDash/Sky"
{
    Properties
    {
        _Top ("Zenith", Color) = (0.3, 0.6, 0.95, 1)
        _Horizon ("Horizon", Color) = (0.8, 0.93, 1, 1)
        _SunColor ("Sun", Color) = (1, 0.95, 0.8, 1)
        _SunDir ("Sun direction", Vector) = (0.3, 0.4, 0.8, 0)
        _Clouds ("Cloud cover", Range(0, 1)) = 0.5
        _Stars ("Stars", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _Top, _Horizon, _SunColor;
            float4 _SunDir;
            float _Clouds, _Stars;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.dir = positionOS.xyz;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0, a = 0.5;
                for (int k = 0; k < 4; k++) { v += a * Noise(p); p *= 2.1; a *= 0.5; }
                return v;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                half3 col = lerp(_Horizon.rgb, _Top.rgb, pow(up, 0.55));

                float s = saturate(dot(d, normalize(_SunDir.xyz)));
                col += _SunColor.rgb * (pow(s, 900.0) * 1.4 + pow(s, 24.0) * 0.22);

                if (d.y > 0.0)
                {
                    float2 uv = d.xz / (d.y + 0.22) * 1.6 + float2(_Time.y * 0.008, 0);
                    float c = smoothstep(1.0 - _Clouds * 0.55, 1.08 - _Clouds * 0.4, Fbm(uv));
                    c *= smoothstep(0.02, 0.2, d.y);
                    col = lerp(col, lerp(_Horizon.rgb, 1.0, 0.75), c * 0.9);

                    float2 grid = d.xz / (d.y + 0.4) * 60.0, cell = floor(grid);
                    float round = smoothstep(0.34, 0.1, length(frac(grid) - 0.5));
                    float star = round * step(0.98, Hash(cell)) * (0.7 + 0.5 * sin(_Time.y * 2.0 + Hash(cell + 7.0) * 6.28));
                    col += star * _Stars * smoothstep(0.03, 0.25, d.y);
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
