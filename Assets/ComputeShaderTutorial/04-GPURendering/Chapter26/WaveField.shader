Shader "ComputeShaderTutorial/WaveField"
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

            StructuredBuffer<float4> _Positions;
            int _Side;
            struct Surface
            {
                float4 clip : SV_POSITION;
                float2 cell : TEXCOORD0;
                float height : TEXCOORD1;
            };

            Surface Vert(float3 tag : POSITION)
            {
                Surface output;
                uint index = (uint)tag.z * (uint)_Side + (uint)tag.x;
                float3 world = _Positions[index].xyz;
                output.clip = TransformWorldToHClip(world);
                output.cell = tag.xz;
                output.height = world.y;
                return output;
            }

            half4 Frag(Surface input) : SV_Target
            {
                float h = saturate(0.5 + input.height / 3.2);
                float3 color = lerp(float3(0.015, 0.035, 0.20), float3(0.015, 0.61, 0.67), h);
                color = lerp(color, float3(1.0, 0.55, 0.08), smoothstep(0.65, 0.98, h));
                // 到最近网格线的距离，按屏幕像素控制线宽。
                float2 d = abs(frac(input.cell + 0.5) - 0.5) / max(fwidth(input.cell), 0.0001);
                float grid = 1.0 - smoothstep(0.25, 1.1, min(d.x, d.y));
                color = lerp(color, float3(0.73, 0.95, 1.0), grid * 0.58);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
