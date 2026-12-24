Shader "ComputeShaderTutorial/WavePreview"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            float4 _Panel;
            struct Preview { float4 position : SV_POSITION; float3 local : TEXCOORD0; };

            Preview Vert(float4 position : POSITION)
            {
                Preview result;
                float3 p = position.xyz;
                p.y *= _Panel.x;
                float2 q = float2(0.68 * p.x + 0.21 * p.z, -0.08 * p.x + 0.22 * p.z + 0.19 * p.y);
                q.y = q.y * _Panel.z + _Panel.y;
                #if UNITY_UV_STARTS_AT_TOP
                    q.y = -q.y;
                #endif
                result.position = float4(q, 0.5, 1.0);
                result.local = p;
                return result;
            }

            float4 Frag(Preview input) : SV_Target
            {
                float2 uv = input.local.xz * float2(16, 8);
                float2 d = abs(frac(uv + 0.5) - 0.5) / max(fwidth(uv), 0.0001);
                float grid = 1.0 - smoothstep(0.3, 1.15, min(d.x, d.y));
                float h = saturate(input.local.y * 0.7 + 0.5);
                float3 color = lerp(float3(0.02,0.06,0.25), float3(0.025,0.7,0.58), h);
                color = lerp(color, float3(1,0.67,0.14), smoothstep(0.65, 1.0, h));
                color = lerp(float3(0.048,0.08,0.15), color, _Panel.x);
                return float4(lerp(color, float3(0.64,0.92,1), grid * 0.7), 1);
            }
            ENDHLSL
        }
    }
}
