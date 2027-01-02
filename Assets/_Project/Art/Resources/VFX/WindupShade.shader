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
                half4 a : TEXCOORD0;
                half4 b : TEXCOORD1;
                half4 palms : TEXCOORD2;
            };

            struct ShadeVaryings
            {
                float4 positionCS : SV_POSITION;
                half4 shade : COLOR;
                half4 a : TEXCOORD0;
                half4 b : TEXCOORD1;
                half4 palms : TEXCOORD2;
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
                    o.a = half4((v.positionOS.xz - _StandLeft.xy) * 4.2, _StandLeft.z, 0);
                    o.b = half4((v.positionOS.xz - _StandRight.xy) * 4.2, _StandRight.z, 0);
                    o.palms = 0;
                    o.shade.a *= .65h + .35h * max(o.a.z, o.b.z);
                #else
                    o.a = v.a;
                    o.b = v.b;
                    o.palms = v.palms;
                #endif
                return o;
            }

            half Boot(half4 localFoot)
            {
                // 발뒤축보다 앞볼을 조금 넓힌다. 접지 중심 바깥의 부드러운 반그림자까지 한 번에 그린다.
                half2 toe = localFoot.xy;
                toe.x *= 1.0h - .16h * clamp(toe.y, -1.0h, 1.0h);
                half d = dot(toe, toe);
                half falloff = saturate(1.0h - d);
                // 밑창 폭만큼 눌린 중심을 남기고 바깥으로 갈수록 빠르게 퍼진다.
                half halo = saturate(1.0h - d * .48h);
                return (.68h * falloff * falloff * (2.0h - falloff) + .32h * halo * halo) * localFoot.z;
            }

            half4 ContactFragment(ShadeVaryings i) : SV_Target
            {
                // 두 발이 겹칠 때에는 더 가까운 한쪽만 적용한다. 경계에서 바닥 그림자로 연결된다.
                half contact = max(Boot(i.a), Boot(i.b));
                half weight = max(i.a.z,i.b.z);
                #if !defined(_WINDUP_STAND)
                    half2 palm = saturate(1.0h - half2(dot(i.palms.xy,i.palms.xy), dot(i.palms.zw,i.palms.zw)));
                    palm *= palm * half2(i.a.w, i.b.w);
                    contact = max(contact, .87h * max(palm.x, palm.y));
                #endif
                half baseAlpha = i.shade.a * (1.0h - .29h * weight);
                half darken = .71h * contact * saturate(i.shade.a * 6.0h);
                return half4(i.shade.rgb, lerp(baseAlpha, 1.0h, darken));
            }
            ENDHLSL
        }
    }
}
