Shader "ComputeShaderTutorial/InstanceGrid"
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

            StructuredBuffer<float4> _Colors;
            int _Side;
            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Surface
            {
                float4 clip : SV_POSITION;
                float3 color : TEXCOORD0;
            };

            Surface Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Surface output;
                output.clip = TransformObjectToHClip(input.positionOS);

                // 从当前矩阵的平移反推格子，避免换批时从零开始取色。
                float3 center = TransformObjectToWorld(float3(0, 0, 0));
                int2 cell = (int2)round(center.xz + 0.5 * (_Side - 1));
                int index = cell.y * _Side + cell.x;
                float light = 0.36 + 0.64 * saturate(dot(input.normalOS, float3(0.48, 0.86, -0.18)));
                output.color = _Colors[index].rgb * light;
                return output;
            }

            half4 Frag(Surface input) : SV_Target
            {
                return half4(input.color, 1);
            }
            ENDHLSL
        }
    }
}
