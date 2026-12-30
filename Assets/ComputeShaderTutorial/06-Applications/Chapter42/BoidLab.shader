Shader "ComputeShaderTutorial/BoidLab"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            StructuredBuffer<float4> _Birds;
            StructuredBuffer<int> _Labels;
            float _Radius, _Personal, _TimeStep;

            // 局部 x 沿飞行方向。前三角为左半身，后三角镜像。
            static const float2 Wing[9] = {
                float2(1,0), float2(0,0.26), float2(-0.95,0),
                float2(0.45,0.10), float2(-0.76,1.12), float2(-0.35,0.12),
                float2(-0.38,0), float2(-1.16,0.34), float2(-0.92,0)
            };
            static const float2 Corner[6] = {
                float2(-1,-1), float2(1,-1), float2(1,1),
                float2(-1,-1), float2(1,1), float2(-1,1)
            };

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 offset : TEXCOORD0;
                float3 color : TEXCOORD1;
                nointerpolation uint layer : TEXCOORD2;
            };

            Varyings Vert(uint vertex : SV_VertexID, uint instance : SV_InstanceID)
            {
                Varyings o;
                o.layer = instance;
                if (instance == 0)
                {
                    float2 xy = Corner[min(vertex, 5u)] * 5;
                    o.clip = TransformWorldToHClip(float3(xy, 0.6));
                    o.color = lerp(float3(0.004,0.013,0.045), float3(0.025,0.12,0.20), xy.y * 0.1 + 0.5);
                    o.offset = xy - _Birds[0].xy;
                    return o;
                }

                uint i = instance - 1;
                float4 bird = _Birds[i];
                int kind = _Labels[i];
                float2 local = Wing[vertex % 9];
                float spread = 0.90 + 0.16 * sin(_TimeStep * 9 + 2.4 * i);
                if (local.y > 0.5) local.y *= spread;
                if (vertex >= 9) local.y *= -1;
                float2 forward = bird.zw, side = float2(-forward.y, forward.x);
                float2 pos = bird.xy + (forward * local.x + side * local.y) * (i == 0 ? 0.225 : 0.167);
                o.clip = TransformWorldToHClip(float3(pos, i == 0 ? -0.3 : 0));
                float3 color = lerp(float3(0.11,0.40,1.0), float3(0.07,0.98,0.76), 0.5 + 0.5 * forward.x);
                if (kind == 1) color = float3(1,0.73,0.11);
                if (kind == 2) color = float3(1,0.21,0.03);
                if (kind == 3) color = 1;
                o.color = color * (vertex < 9 ? 1.0 : 0.68) * (1.0 - abs(local.y) * 0.27);
                o.offset = 0;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 color = input.color;
                if (input.layer == 0)
                {
                    float d = length(input.offset);
                    float w = max(fwidth(d), 0.001);
                    color += float3(0.05,0.04,0.004) * (1 - smoothstep(_Radius-w, _Radius+w, d));
                    float rim = min(abs(d - _Radius), abs(d - _Personal));
                    color = lerp(color, d > 1 ? float3(0.95,0.67,0.16) : float3(1,0.22,0.04),
                                 1 - smoothstep(0.25 * w, 1.4 * w, rim));
                }
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
