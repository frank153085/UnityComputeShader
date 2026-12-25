Shader "ComputeShaderTutorial/RibbonDraw"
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

            StructuredBuffer<float4> _Vertices;
            int _Segments, _Wire;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(uint vertexID : SV_VertexID)
            {
                // 索引绘制时，vertexID 就是这一次要取的顶点下标。
                float4 data = _Vertices[vertexID];
                Varyings o;
                o.positionCS = TransformWorldToHClip(float3(data.xy, 0));
                o.uv = data.zw;
                return o;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float t = input.uv.x;
                float across = input.uv.y;
                float3 color = lerp(float3(1.0, 0.30, 0.02), float3(0.72, 0.02, 0.27), smoothstep(0, 0.36, t));
                color = lerp(color, float3(0.16, 0.075, 0.86), smoothstep(0.32, 0.66, t));
                color = lerp(color, float3(0.005, 0.95, 0.65), smoothstep(0.62, 1, t));
                color *= 0.48 + 0.52 * sin(3.14159265 * across);
                if (_Wire != 0)
                {
                    // 在每段的局部坐标中，两个三角形的公共边满足 u + v = 1。
                    float x = t * _Segments;
                    float u = frac(x);
                    float3 distanceUV = float3(min(u, 1 - u), min(across, 1 - across), abs(u + across - 1));
                    float3 pixelWidth = max(fwidth(float3(x, across, x + across)), 0.00001);
                    float3 d = distanceUV / pixelWidth;
                    float edge = 1 - smoothstep(0.55, 1.5, min(d.x, min(d.y, d.z)));
                    color = lerp(color, float3(0.86, 0.96, 1), edge);
                }
                return float4(color, 1);
            }
            ENDHLSL
        }
    }
}
