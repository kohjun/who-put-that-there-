Shader "WhoPutThatThere/FactorySky"
{
    Properties { _SunDirection ("Sun direction", Vector) = (0.4, 0.75, -0.52, 0) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _SunDirection;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 ray : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.ray = positionOS;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.ray);
                half3 sky = lerp(half3(.99,.925,.815), half3(.54,.842,.993), smoothstep(-.07,.245,d.y));
                sky = lerp(sky, half3(.235,.47,.88), smoothstep(.14,.98,d.y));
                sky = lerp(sky, half3(.39,.73,.946), 1 - smoothstep(-.53,.0,d.y));

                // 낮은 운해의 두 층. 방향만 사용해 카메라 회전 시 이음매가 생기지 않는다.
                float band = d.y + .033*sin(d.z*11 + d.x*5) + .018*sin(d.x*24 - d.z*22);
                sky = lerp(sky, half3(.91,.987,1), .55*(1-smoothstep(-.156,-.149,band))*smoothstep(-.33,-.16,d.y));
                float s = saturate(dot(d, _SunDirection.xyz));
                sky = lerp(sky, half3(1,.91,.64), .65*smoothstep(.86,1.,s));
                sky = lerp(sky, half3(1,.99,.90), smoothstep(.9977,.998,s));
                #ifndef UNITY_COLORSPACE_GAMMA
                    sky = SRGBToLinear(sky);
                #endif
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
