Shader "WhoPutThatThere/FactorySky"
{
    Properties
    {
        _SunDirection ("Sun direction", Vector) = (0.4, 0.75, -0.52, 0)
        _Zenith ("Zenith", Vector) = (0.17, 0.39, 0.85, 1)
        _Middle ("Middle", Vector) = (0.32, 0.76, 0.996, 1)
        _Horizon ("Horizon", Vector) = (0.86, 0.95, 1, 1)
        _Depth ("Depth", Vector) = (0.19, 0.43, 0.74, 1)
        _Night ("Night", Float) = 0
        _Lagoon ("Lagoon", Float) = 0
        _Economy ("Economy", Float) = 0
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
                float4 _SunDirection, _Zenith, _Middle, _Horizon, _Depth;
                float _Night, _Economy, _Lagoon;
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

            // 구름봉 사이의 너비와 높이를 달리해 수평선에 크고 작은 틈을 남긴다.
            float Puff(float2 p, float2 center, float radius)
            {
                float2 q = p - center;
                return radius * radius - dot(q, q);
            }

            half3 CloudShelf(half3 sky, float turns, float y, float count, float height, float opacity)
            {
                float cell = turns * count;
                // 경도 ±π에서 같은 모양을 되찾도록 정수 개의 군집을 반복한다.
                float seed = sin((floor(cell) + .5) * (6.2831853 * 5 / count));
                float2 p = float2((frac(cell) - .5) * (1.21 + .119 * seed), (y - height) * (3.35 + .79 * seed));
                float crest = max(Puff(p, float2(-.28, -.005), .133), Puff(p, float2(-.11, .04), .211));
                crest = max(crest, Puff(p, float2(.105, .045 + seed * .045), .166));
                crest = max(crest, Puff(p, float2(.25, -.001), .116));
                float cover = smoothstep(-.002, .002, crest) * smoothstep(-.085, .002, p.y);
                float edge = 1 - smoothstep(.001, .007, crest);
                half3 cloud = lerp(half3(.98,.8,.92), half3(1,.979,.927), saturate(.13 + 4.2 * p.y + .38 * edge));
                return lerp(sky, cloud, opacity * cover);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.ray);
                half3 sky = lerp(_Horizon.rgb, _Middle.rgb, smoothstep(-.065,.185,d.y));
                sky = lerp(sky, _Zenith.rgb, smoothstep(.14,.98,d.y));
                // 경주 카메라가 주로 보는 수평선 위 18도에 분홍빛에서 라벤더로 이어지는 띠를 둔다.
                if (_Lagoon > .5)
                {
                    sky = lerp(_Horizon.rgb, _Middle.rgb, smoothstep(-.035,.105,d.y));
                    sky = lerp(sky, _Zenith.rgb, smoothstep(.058,.326,d.y));
                }
                // 직하방까지 색이 변하도록 하여 낙하 코스에서도 높이를 읽기 쉽게 한다.
                sky = lerp(_Depth.rgb, sky, smoothstep(-.84,.015,d.y));

                // 방향 벡터를 그대로 쓴 두 겹 운해. 광각 회전 시 경도 경계나 반복 텍스처가 없다.
                float2 a = float2(d.x * 15 + d.z * 5, d.z * 23 - d.x * 21);
                float2 billow = sin(a);
                float band = d.y + .038 * billow.x + .023 * billow.y;
                float lip = smoothstep(-.24, -.066, d.y) * (1 - smoothstep(-.085, -.078, band));
                sky = lerp(sky, _Horizon.rgb, .71 * lip);
                float lobe = d.y - .042 * billow.y + .019 * sin(2.9 * a.x + a.y);
                float bank = smoothstep(-.57,-.26,d.y) * (1 - smoothstep(-.224,-.216,lobe));
                sky = lerp(sky, lerp(_Horizon.rgb,_Middle.rgb,.33), .64 * bank);
                float edge = smoothstep(-.243,-.233,lobe) * bank;
                sky = lerp(sky, _Horizon.rgb, .76 * edge);

                UNITY_BRANCH if (_Lagoon > .5 && d.y > -.09 && d.y < .32)
                {
                    float turns = atan2(d.x, d.z) * .159154943;
                    sky = CloudShelf(sky, turns + .018 + _Time.y * .00032, d.y, 11, -.003, .86);
                    if (_Economy < .5)
                        sky = CloudShelf(sky, turns - .009 - _Time.y * .00052, d.y, 17, .044, .56);
                }
                // 멀리 보이는 높은 구름은 진행 방향 표식과 겹치지 않게 수평선 위로 흐른다.
                UNITY_BRANCH if (_Lagoon < .5 && _Economy < .5 && d.y > .04 && d.y < .73)
                {
                    float t = _Time.y * .035;
                    float2 u = float2(d.x * 6 + d.z * 4, d.z * 8 - d.x * 5);
                    float2 c = sin(u + float2(t, -t * .63));
                    float3 fringe = sin(float3(1.91 * u.x + .4 * u.y + t, 2.5 * u.y - t, 4.1 * u.x + u.y));
                    float crest = .18 + .075 * c.x + .12 * c.y + .048 * fringe.x + .025 * fringe.y + .013 * fringe.z;
                    float cover = smoothstep(.06, .19, d.y) * (1 - smoothstep(crest, crest + .009, d.y));
                    float silver = smoothstep(crest - .027, crest - .004, d.y);
                    sky = lerp(sky, _Horizon.rgb, cover * (.24 + .19 * silver) * (1 - _Night * .63));
                    float wisps = smoothstep(.38, .62, d.y + .08 * c.y + .031 * fringe.y) * (1 - smoothstep(.5,.68,d.y));
                    sky = lerp(sky, _Middle.rgb, wisps * .37);
                }
                float s = saturate(dot(d, _SunDirection.xyz));
                half3 glow = lerp(half3(1,.91,.64),half3(.52,.61,.91),_Night);
                sky = lerp(sky, glow, .55 * smoothstep(.89,1.,s));
                float sun = smoothstep(.9975,.9979,s);
                if (_Night > .5)
                {
                    float3 shadow = normalize(_SunDirection.xyz + float3(.052,.025,.012));
                    sun *= 1 - smoothstep(.9972,.9976,dot(shadow,d));
                }
                sky = lerp(sky, half3(1,.99,.90), sun);
                // 밤하늘에서는 고정한 방향 격자의 꼭짓점마다 크기가 다른 별을 찍는다.
                if (_Night > .5 && d.y > 0)
                {
                    float2 cell = d.xz * (78 / (1 + d.y));
                    float seed = frac(sin(dot(floor(cell), float2(9.881, 37.72))) * 8451.753);
                    float2 offsetUV = frac(cell) - .5;
                    float star = 1 - smoothstep(.025, .083, length(offsetUV));
                    sky += half3(.78,.82,1) * star * smoothstep(.84, .96, seed) * smoothstep(.02,.3,d.y);
                }
                sky = saturate(sky);
                #ifndef UNITY_COLORSPACE_GAMMA
                    sky = SRGBToLinear(sky);
                #endif
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
