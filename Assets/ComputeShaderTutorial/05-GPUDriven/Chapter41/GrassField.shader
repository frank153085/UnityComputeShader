Shader "ComputeShaderTutorial/GrassField"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Hills.hlsl"

            StructuredBuffer<float4> _Instances;
            int _Kind, _Debug;
            float _Wind;
            struct Output
            {
                float4 positionCS : SV_POSITION;
                float3 color : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Output Vert(float3 p : POSITION, uint id : SV_InstanceID)
            {
                Output o = (Output)0;
                if (_Kind < 0)
                {
                    // 背景四边形置于远平面。
                    o.positionCS = float4(p.xy * 2, UNITY_RAW_FAR_CLIP_VALUE, 1);
                    o.uv = p.xy + 0.5;
                    o.positionCS.y *= _ProjectionParams.x;
                    return o;
                }
                if (_Kind == 0)
                {
                    p.y = TerrainHeight(p.xz) - 0.04;
                    o.positionCS = TransformWorldToHClip(p);
                    float haze = smoothstep(1, 22, p.z);
                    o.color = lerp(float3(0.016, 0.068, 0.037), float3(0.29, 0.51, 0.27), haze);
                    return o;
                }

                float4 root = _Instances[id];
                float t = p.y;
                float a = root.w * 6.2831853 + p.z * 2.4;
                float s = frac(root.w * 9.13 + p.z * 0.43);
                float2 radial = float2(cos(a), sin(a));
                float3 world = root.xyz;
                world.xz += radial * (0.055 + t * t * 0.11);
                world.x += p.x * (0.026 + 0.014 * s) * (1 - t);
                world.y += (0.34 + s * 0.34) * t;
                float gust = sin(1.3 * root.x + root.z + _Wind * 2.5);
                world.x += 0.155 * t * t * gust;
                o.positionCS = TransformWorldToHClip(world);

                float warmth = 0.5 + 0.5 * sin(0.88 * root.x + 0.63 * root.z + 1.5 * sin(root.z * 0.7));
                float3 tip = lerp(float3(0.13, 0.57, 0.24), float3(0.95, 0.79, 0.19), warmth);
                float3 green = lerp(float3(0.009, 0.069, 0.051), tip, t * t);
                green *= (0.63 + 0.49 * s) * (0.92 + 0.15 * gust);
                o.color = lerp(green, float3(0.42, 0.64, 0.51), smoothstep(3, 19, root.z));
                if (_Debug != 0)
                    o.color = (_Kind == 1 ? float3(0.02, 0.78, 0.72) : float3(1, 0.53, 0.04)) * (0.3 + 0.7 * t);
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                if (_Kind >= 0) return half4(i.color, 1);
                float2 uv = i.uv;
                float3 sky = lerp(float3(1, 0.87, 0.56), float3(0.095, 0.47, 0.82), smoothstep(0.56, 1.06, uv.y));
                float sun = length(uv - float2(0.71, 0.81));
                sky = lerp(sky, float3(1, 0.98, 0.81), 0.4 * exp(-sun * 11) + 0.6 * (1 - smoothstep(0.052, 0.054, sun)));
                float x = uv.x;
                float ridge = 0.695 + 0.045 * sin(8*x) + 0.022 * sin(19*x) + 0.01 * sin(50*x);
                if (uv.y < ridge) sky = float3(0.27, 0.46, 0.51);
                if (uv.y < 0.633 + 0.041 * cos(7*x) + 0.01 * sin(27*x)) sky = float3(0.14, 0.32, 0.28);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
