Shader "ComputeShaderTutorial/FullDraw"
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
                float3 tint = lerp(float3(0.035, 0.12, 0.72), float3(0.02, 0.91, 0.71), gem.w);
                tint = lerp(tint, float3(1.0, 0.53, 0.075), smoothstep(0.62, 0.98, gem.w));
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
