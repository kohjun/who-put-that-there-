Shader "WhoPutThatThere/WindupShade"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "WindupShade"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex ContactVertex
            #pragma fragment ContactFragment
            #pragma multi_compile_local _ _WINDUP_STAND
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            #if defined(_WINDUP_STAND)
                float4 _StandLeft;
                float4 _StandRight;
            #endif

            struct ShadeVertex
            {
                float3 positionOS : POSITION;
                half4 shade : COLOR;
                half3 a : TEXCOORD0;
                half3 b : TEXCOORD1;
            };

            struct ShadeVaryings
            {
                float4 positionCS : SV_POSITION;
                half4 shade : COLOR;
                half3 a : TEXCOORD0;
                half3 b : TEXCOORD1;
            };

            ShadeVaryings ContactVertex(ShadeVertex v)
            {
                ShadeVaryings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.shade = v.shade;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    o.shade.rgb = SRGBToLinear(v.shade.rgb);
                #endif
                #if defined(_WINDUP_STAND)
                    // 전시대의 받침은 평평하므로 실제 주행용 지형 클리핑 대신
                    // 각 받침의 로컬 좌표에서 양발을 같은 원판에 투영한다.
                    o.a = half3((v.positionOS.xz - _StandLeft.xy) * 4.2, _StandLeft.z);
                    o.b = half3((v.positionOS.xz - _StandRight.xy) * 4.2, _StandRight.z);
                    o.shade.a *= .65h + .35h * max(o.a.z, o.b.z);
                #else
                    o.a = v.a;
                    o.b = v.b;
                #endif
                return o;
            }

            half Boot(half3 localFoot)
            {
                half falloff = saturate(1.0h - dot(localFoot.xy, localFoot.xy));
                // 밑창 폭만큼 눌린 중심을 남기고 바깥으로 갈수록 빠르게 퍼진다.
                return falloff * falloff * (2.0h - falloff) * localFoot.z;
            }

            half4 ContactFragment(ShadeVaryings i) : SV_Target
            {
                // 두 발이 겹칠 때에는 더 가까운 한쪽만 적용한다. 경계에서 바닥 그림자로 연결된다.
                half contact = max(Boot(i.a), Boot(i.b));
                half weight = max(i.a.z,i.b.z);
                half baseAlpha = i.shade.a * (1.0h - .29h * weight);
                half darken = .71h * contact * saturate(i.shade.a * 6.0h);
                return half4(i.shade.rgb, lerp(baseAlpha, 1.0h, darken));
            }
            ENDHLSL
        }
    }
}
