Shader "WhoPutThatThere/DistrictSea"
{
    Properties
    {
        _Field ("Flow field", 2D) = "gray" {}
        _Key ("Sun direction", Vector) = (0.48,0.8,-0.36,0)
        _Deep ("Depth", Color) = (0.08,0.4,0.8,1)
        _Crest ("Crest", Color) = (0.2,0.9,0.9,1)
        _Bank ("Highlight", Color) = (0.8,1,1,1)
        _Style ("Cloud, water, lava", Float) = 0
        _Economy ("Economy", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+30" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "DistrictCurrent"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Crest, _Bank, _Key, _Field_ST;
                float _Style, _Economy;
            CBUFFER_END
            TEXTURE2D(_Field);
            SAMPLER(sampler_Field);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(positionOS);
                float t = _Time.y;
                if (_Economy < .5)
                {
                    float wave = sin(dot(world.xz, float2(.09, .14)) + t * .57) +
                        .63 * sin(dot(world.xz, float2(-.17, .05)) + t * .84);
                    world.y += wave * (_Style < .5 ? .93 : .28);
                }
                o.world = world;
                o.positionCS = TransformWorldToHClip(world);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float2 p = input.world.xz / (_Style < .5 ? 124 : (_Style < 1.5 ? 87 : 106));
                float2 drift = float2(.0061, -.0047) * t;
                // 주기로 저장한 높이장의 수직 기울기를 따라 흐르는 좌표. 저사양은 한 번만 읽는다.
                half4 swell = SAMPLE_TEXTURE2D(_Field, sampler_Field, p + drift);
                half4 ripple = swell;
                UNITY_BRANCH if (_Economy < .5)
                {
                    float2 curl = float2(.5 - swell.g, swell.r - .5);
                    ripple = SAMPLE_TEXTURE2D(_Field, sampler_Field, float2(p.y, -p.x) * 1.39 - drift * 1.27 + .057 * curl);
                }
                half density = .56h * swell.b + .44h * ripple.b;
                half3 color;

                UNITY_BRANCH if (_Style < .5)
                {
                    // 아래 구름층의 그림자와 은색 가장자리. 눈부신 흰 바닥은 피한다.
                    half billow = smoothstep(.25h, .6h, density);
                    half light = smoothstep(.48h, .74h, density + .09h * (swell.g - swell.r));
                    color = lerp(lerp(_Deep.rgb, _Crest.rgb, billow), _Bank.rgb, .86h * light);
                }
                else if (_Style < 1.5)
                {
                    half2 slope = (swell.rg - .5h) * .31h + (ripple.gr - .5h) * .18h;
                    half3 normal = normalize(half3(slope.x, 1, slope.y));
                    float3 eye = normalize(GetCameraPositionWS() - input.world);
                    float3 ray = reflect(-eye, normal);
                    // 법선에 비친 하늘색과 같은 방향의 광원. 반사 전용 카메라와 화면 복사는 쓰지 않는다.
                    half grazing = 1 - saturate(dot(eye, normal));
                    // 하늘의 살구빛 반사와 잔물결의 대비를 분리해 먼 바다는 한 층으로 읽히게 한다.
                    half fresnel = grazing * grazing;
                    half3 sky = lerp(_Bank.rgb, _Deep.rgb, smoothstep(.045h, .62h, ray.y));
                    // 모래톱의 넓은 색 띠는 수면의 단파와 반대로 천천히 움직인다.
                    // 위에서 보면 수심이, 수평선 쪽에서는 하늘 반사가 주로 보인다.
                    half shoal = density;
                    UNITY_BRANCH if (_Economy < .5)
                    {
                        half4 shelf = SAMPLE_TEXTURE2D(_Field, sampler_Field, p * .21 - drift * .17);
                        shoal = .72h * shelf.b + .28h * density;
                    }
                    half shallows = smoothstep(.35h, .63h, shoal);
                    half3 water = lerp(_Deep.rgb, _Crest.rgb, .10h + .78h * shallows);
                    water *= .94h + .10h * smoothstep(.32h, .66h, density);
                    color = lerp(water, sky, .045h + .91h * fresnel);
                    half foamCut = .018h + .096h * smoothstep(.48h, .68h, swell.b);
                    half aa = clamp(fwidth(ripple.a), .008h, .054h);
                    half foam = 1 - smoothstep(foamCut - aa, foamCut + aa, ripple.a);
                    color = lerp(color, _Bank.rgb, (.04h + .17h * smoothstep(.4h, .75h, density)) * foam * (1 - fresnel));
                    half glint = saturate(dot(ray, _Key.xyz));
                    half crest = smoothstep(.62h, .70h, density + slope.y * .25h);
                    half sparkle = smoothstep(.975h, .997h, glint);
                    color = lerp(color, _Bank.rgb, saturate(.21h * crest * shallows + .67h * sparkle));
                }
                else
                {
                    half seam = ripple.a - (.17h * density + .033h * (swell.g - .5h));
                    half aa = clamp(fwidth(seam), .009h, .052h);
                    half crust = smoothstep(-aa, .18h + aa, seam);
                    half heat = 1 - smoothstep(-.045h - aa, .044h + aa, seam);
                    half3 rock = lerp(_Deep.rgb * .58h, _Deep.rgb, smoothstep(.25h, .64h, swell.b));
                    half3 magma = lerp(_Crest.rgb, _Bank.rgb, heat * (.49h + .49h * density));
                    // 강철 제철소를 내려다볼 때 저 멀리 있는 틈의 명암을 낮춰 착지면을 분리한다.
                    float3 delta = input.world - GetCameraPositionWS();
                    half haze = smoothstep(900., 16900., dot(delta, delta));
                    color = lerp(lerp(magma, rock, crust), _Crest.rgb, .44h + haze * .32h);
                }
                return half4(MixFog(saturate(color), input.fog), 1);
            }
            ENDHLSL
        }
    }
}
