Shader "ComputeShaderTutorial/OcclusionCull"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../DepthCommon.hlsl"

            StructuredBuffer<float4> _Objects;
            StructuredBuffer<uint> _Visible;
            int _IsWall;
            static const float2 Corners[6] = {
                float2(0, 0), float2(1, 0), float2(0, 1),
                float2(0, 1), float2(1, 0), float2(1, 1)
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 grid : TEXCOORD1;
                float depth : TEXCOORD2;
            };

            Varyings Vert(uint vertex : SV_VertexID, uint instance : SV_InstanceID)
            {
                Varyings o;
                o.uv = Corners[vertex];
                if (_IsWall != 0)
                {
                    int4 r = WallRect((int)instance);
                    o.grid = lerp(float2(r.xy), float2(r.zw), o.uv);
                    o.depth = WallDistance((int)instance);
                }
                else
                {
                    float4 item = _Objects[_Visible[instance]];
                    o.grid = item.xy + o.uv * item.z;
                    o.depth = item.w;
                }
                // 整个圆片都在同一平面。片元着色器中的高光不改变实际深度。
                float3 world = float3((o.grid - 8) * 0.59, o.depth * 6);
                o.positionCS = TransformWorldToHClip(world);
                return o;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                if (_IsWall != 0)
                {
                    float2 d = abs(frac(input.grid + 0.5) - 0.5);
                    float grid = 1 - smoothstep(0.004, 0.022, min(d.x, d.y));
                    float2 edge = min(input.uv, 1 - input.uv) / max(fwidth(input.uv), 0.0001);
                    float rim = 1 - smoothstep(1.5, 2.7, min(edge.x, edge.y));
                    float3 tint = input.depth < 0.4 ? float3(0.02, 0.72, 0.61) :
                                  input.depth < 0.7 ? float3(0.085, 0.31, 0.88) : float3(0.36, 0.14, 0.81);
                    return float4(tint * (0.16 + 0.2 * input.uv.y + grid * 0.18 + rim * 0.64), 1);
                }

                float2 q = (input.uv * 2 - 1) / 0.86;
                float r2 = dot(q, q);
                clip(1 - r2);
                float3 normal = float3(q, sqrt(saturate(1 - r2)));
                float light = saturate(dot(normal, normalize(float3(-0.45, 0.65, 0.82))));
                float3 color = lerp(float3(1.0, 0.73, 0.13), float3(1.0, 0.10, 0.19), input.depth);
                float shine = pow(saturate(dot(normal, normalize(float3(-0.3, 0.42, 1.0)))), 32);
                return float4(color * (0.28 + light * 0.85) + 0.55 * shine, 1);
            }
            ENDHLSL
        }
    }
}
