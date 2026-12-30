Shader "ComputeShaderTutorial/DistanceCull"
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

            StructuredBuffer<float4> _Gems;
            StructuredBuffer<uint> _Visible;
            int _Radius2;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 color : TEXCOORD0;
            };

            Varyings Vert(float3 pos : POSITION, float3 normalOS : NORMAL, uint instance : SV_InstanceID)
            {
                uint id = _Visible[instance];
                float4 gem = _Gems[id];
                float3 world = gem.xyz + pos * 0.44;
                float3 tint = lerp(float3(0.05, 0.94, 0.64), float3(0.02, 0.47, 0.96), gem.w / _Radius2);
                if (gem.w > _Radius2) tint = float3(0.055, 0.09, 0.16);
                if (gem.w == 0) tint = float3(1.0, 0.56, 0.055);
                float light = 0.43 + 0.57 * saturate(dot(normalOS, normalize(float3(-0.52, 0.85, -0.28))));
                Varyings o;
                o.positionCS = TransformWorldToHClip(world);
                o.color = tint * light + max(pos.y, 0) * tint * 0.24;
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
