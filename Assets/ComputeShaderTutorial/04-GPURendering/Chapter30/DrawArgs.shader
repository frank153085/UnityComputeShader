Shader "ComputeShaderTutorial/DrawArgs"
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            StructuredBuffer<float4> _Petals;
            // 前三个顶点构成外侧三角形，后三个补齐内侧。
            static const float2 Corners[6] = {
                float2(1, 0), float2(0, 1), float2(0, -1),
                float2(-1, 0), float2(0, -1), float2(0, 1)
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 color : TEXCOORD0;
            };

            Varyings Vert(uint vertex : SV_VertexID, uint instance : SV_InstanceID)
            {
                float4 petal = _Petals[instance];
                float2 axis = float2(cos(petal.z), sin(petal.z));
                float2 side = float2(-axis.y, axis.x);
                float2 corner = Corners[vertex];
                float width = min(0.185, 0.047 + petal.w * 0.033);
                float2 pos = petal.xy + axis * corner.x * 0.246 + side * corner.y * width;

                float3 tint = lerp(float3(0.01, 0.16, 0.62), float3(0.06, 0.93, 0.78), petal.w / 7.0);
                if (petal.w == 0 || petal.w == 4) tint = float3(1.0, 0.45, 0.09);
                Varyings o;
                o.positionCS = TransformWorldToHClip(float3(pos, 0));
                o.color = tint * (vertex < 3 ? 1.0 : 0.52) + saturate(corner.x) * 0.28;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.color, 1);
            }
            ENDHLSL
        }
    }
}
