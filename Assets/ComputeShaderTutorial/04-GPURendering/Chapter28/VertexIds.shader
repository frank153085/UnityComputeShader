Shader "ComputeShaderTutorial/VertexIds"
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

            StructuredBuffer<float4> _Cells;
            int _Mode, _Corner;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 color : TEXCOORD0;
                float3 weight : TEXCOORD1;
            };

            float3 VertexColor(uint v)
            {
                if (v == 0) return float3(0.01, 0.98, 0.78);
                if (v == 1) return float3(0.16, 0.08, 1.0);
                return float3(1.0, 0.24, 0.06);
            }

            // 每个实例取得一个固定色相，三只角共用。
            float3 InstanceColor(uint i)
            {
                return 0.5 + 0.46 * cos(6.2831853 * (i / 9.0 + float3(0.45, 0.04, 0.76)));
            }

            Varyings Vert(uint v : SV_VertexID, uint i : SV_InstanceID)
            {
                float2 local = v == 0 ? float2(-0.5, -0.5) :
                               v == 1 ? float2( 0.5, -0.5) : float2(0.0, 0.5);
                float4 cell = _Cells[i];
                float2 world = cell.xy + local * cell.zw;

                Varyings o;
                o.positionCS = TransformWorldToHClip(float3(world, 0));
                o.color = _Mode == 0 ? VertexColor(v) : InstanceColor(i);
                o.weight = float3(v == 0, v == 1, v == 2);
                return o;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 color = input.color;
                if (_Corner >= 0)
                {
                    // 插值后的分量越接近 1，当前位置就越靠近选中的角。
                    float w = input.weight[_Corner];
                    color *= lerp(0.18, 1.0, smoothstep(0.35, 0.75, w));
                    color = lerp(color, 1.0, smoothstep(0.78, 0.80, w));
                }
                return float4(color, 1);
            }
            ENDHLSL
        }
    }
}
