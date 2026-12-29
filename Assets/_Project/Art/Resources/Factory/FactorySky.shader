Shader "WhoPutThatThere/FactorySky"
{
    Properties
    {
        _SunDirection ("Sun direction", Vector) = (0.4, 0.75, -0.52, 0)
        _Zenith ("Zenith", Vector) = (0.17, 0.39, 0.85, 1)
        _Middle ("Middle", Vector) = (0.32, 0.76, 0.996, 1)
        _Horizon ("Horizon", Vector) = (0.86, 0.95, 1, 1)
        _Night ("Night", Float) = 0
    }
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
                float4 _SunDirection, _Zenith, _Middle, _Horizon;
                float _Night;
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
                half3 sky = lerp(_Horizon.rgb, _Middle.rgb, smoothstep(-.065,.185,d.y));
                sky = lerp(sky, _Zenith.rgb, smoothstep(.14,.98,d.y));
                sky = lerp(sky, _Middle.rgb * .9, 1 - smoothstep(-.53,.0,d.y));

                // 낮은 운해의 두 층. 방향만 사용해 카메라 회전 시 이음매가 생기지 않는다.
                float band = d.y + .033*sin(d.z*11 + d.x*5) + .018*sin(d.x*24 - d.z*22);
                sky = lerp(sky, _Horizon.rgb, .55*(1-smoothstep(-.156,-.149,band))*smoothstep(-.33,-.16,d.y));
                float s = saturate(dot(d, _SunDirection.xyz));
                sky = lerp(sky, half3(1,.91,.64), .65*smoothstep(.86,1.,s));
                sky = lerp(sky, half3(1,.99,.90), smoothstep(.9977,.998,s));
                // 밤하늘에서는 고정한 방향 격자의 꼭짓점마다 크기가 다른 별을 찍는다.
                if (_Night > .5 && d.y > 0)
                {
                    float2 cell = d.xz * (78 / (1 + d.y));
                    float seed = frac(sin(dot(floor(cell), float2(9.881, 37.72))) * 8451.753);
                    float2 offsetUV = frac(cell) - .5;
                    float star = 1 - smoothstep(.025, .083, length(offsetUV));
                    sky += half3(.78,.82,1) * star * smoothstep(.84, .96, seed) * smoothstep(.02,.3,d.y);
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                    sky = SRGBToLinear(sky);
                #endif
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
