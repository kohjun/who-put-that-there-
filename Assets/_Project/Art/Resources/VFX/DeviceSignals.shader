Shader "WhoPutThatThere/DeviceSignals"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SignalVertex
            #pragma fragment SignalFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct InputVertex
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                half3 stroke : TEXCOORD0;
            };

            struct VertexOutput
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                half3 stroke : TEXCOORD0;
            };

            VertexOutput SignalVertex(InputVertex input)
            {
                VertexOutput output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.stroke = input.stroke;
                output.color = input.color;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    output.color.rgb = SRGBToLinear(input.color.rgb);
                #endif
                return output;
            }

            half4 SignalFragment(VertexOutput input) : SV_Target
            {
                // 경고선은 둥근 끝과 좁은 반사를 갖고, 연결된 띠에는 끝을 만들지 않는다.
                half cap = max(input.stroke.z, 0.h);
                half2 q = abs(input.stroke.xy);
                q.y = saturate((q.y - 1.h + cap) / max(cap, .001h));
                half d = dot(q, q);
                half aa = clamp(fwidth(d), .035h, .52h);
                if (input.stroke.z == 0.h) return input.color;
                half4 ink = input.color;
                ink.a *= 1.h - smoothstep(1.h - aa, 1.h + aa, d);
                half stripe = 1.h - smoothstep(.05h, .41h, abs(input.stroke.x + .28h));
                ink.rgb = lerp(ink.rgb * (1.h - .17h * saturate(d)), 1.h, stripe * .19h);
                return ink;
            }
            ENDHLSL
        }
    }
}
