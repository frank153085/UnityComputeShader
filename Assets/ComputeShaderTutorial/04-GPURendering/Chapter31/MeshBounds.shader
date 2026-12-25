Shader "ComputeShaderTutorial/MeshBounds"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            StructuredBuffer<float4> _Columns;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 color : TEXCOORD0;
            };

            Varyings Vert(float3 pos : POSITION, float3 normalOS : NORMAL, uint instance : SV_InstanceID)
            {
                float4 col = _Columns[instance];
                float3 size = float3(col.w, col.z, col.w);
                float3 center = float3(col.x, col.z * 0.5, col.y);
                float3 world = pos * size + center;

                // 用柱高选颜色。轴对齐的立方体只缩放、平移，面法线方向保持不变。
                float h = saturate((col.z - 0.16) / 2.1);
                float3 low = float3(0.025, 0.09, 0.25);
                float3 mid = float3(0.02, 0.85, 0.73);
                float3 high = float3(1.0, 0.48, 0.09);
                float3 tint = lerp(low, mid, smoothstep(0.0, 0.65, h));
                tint = lerp(tint, high, smoothstep(0.68, 0.98, h));
                float light = 0.27 + 0.7 * saturate(dot(normalOS, normalize(float3(-0.4, 1, -0.6))));

                Varyings o;
                o.positionCS = TransformWorldToHClip(world);
                o.color = tint * light * (0.72 + pos.y * 0.56);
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
