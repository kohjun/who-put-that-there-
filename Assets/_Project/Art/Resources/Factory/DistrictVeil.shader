Shader "WhoPutThatThere/DistrictVeil"
{
    Properties
    {
        [MainTexture] _BaseMap ("Paint", 2D) = "white" {}
        [HideInInspector] _BaseColor ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _EmissionColor ("Air light", Vector) = (0,0,0,0)
        _Smoothness ("Smoothness", Range(0,1)) = .32
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "DistrictVeil"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "HallLighting.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 paint : TEXCOORD1;
                half3 reflection : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(world);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);

                // 응원대와 원경이 같은 팔레트를 쓴다. 조형물은 거리에 따라 두 겹의 해무로 분리하고
                // 주행면과 착지 표식에는 원래 씬의 훨씬 약한 안개를 그대로 남긴다.
                float3 offset = GetCameraPositionWS() - world;
                float range = length(offset);
                half3 view = offset / max(.001, range);
                half mist = .32h * smoothstep(18., 84., range) + .32h * smoothstep(72., 162., range);
                half3 haze = lerp(half3(.81h,.75h,.98h), half3(1,.87h,.88h), smoothstep(-.08h,.21h,view.y));

                half3 n = TransformObjectToWorldNormal(input.normalOS);
                Light sun = GetMainLight();
                half nl = dot(n, sun.direction);
                half wrap = smoothstep(-.58h, .94h, nl);
                half3 shade = lerp(half3(.63h,.67h,.87h), half3(.98h,.96h,.95h), wrap);
                half edge = 1 - saturate(dot(n, view));
                half shine = saturate(dot(n, SafeNormalize(view + sun.direction)));
                half gloss = smoothstep(.91h,.995h,shine) * _Smoothness;
                half3 sheen = half3(1,.89h,.83h) * (.13h * edge * edge + .48h * gloss) * wrap;
                // Lit의 공통 버퍼를 유지하고, 발광을 쓰지 않는 원경에만 대기색과 농도를 지정한다.
                if (_EmissionColor.a > 0)
                {
                    mist = _EmissionColor.a * (.52h * smoothstep(18., 94., range) + .48h * smoothstep(70., 170., range));
                    haze = _EmissionColor.rgb * lerp(half3(.81h,.90h,1), half3(1,1,1), smoothstep(-.12h,.17h,view.y));
                    shade = lerp(half3(.69h,.66h,.9h), half3(1,.99h,.96h), wrap);
                    // 둥근 금형에는 넓게 번지는 하늘 반사와 작은 광원 반사를 분리한다.
                    sheen = half3(.82h,.93h,1) * edge * edge * (.055h + .09h * wrap);
                    sheen += half3(1,.96h,.88h) * gloss * (.48h + .39h * smoothstep(.974h,.998h,shine));
                }
                // 가까운 역의 처마 밑과 돌출된 기계가 같은 하늘을 반사하되,
                // 먼 풍경과 밝은 착지면의 분리는 기존 해무에 맡긴다.
                half3 bounce = saturate(SampleSH(n));
                #ifndef UNITY_COLORSPACE_GAMMA
                    bounce = LinearToSRGB(bounce);
                #endif
                half exposed = smoothstep(-.85h, .44h, n.y);
                half3 reflected = lerp(half3(.62h,.54h,.72h), half3(.83h,.85h,.89h), exposed)
                    + .27h * bounce;
                half sunPower = dot(sun.color, half3(.25h, .62h, .13h));
                half3 keyTint = clamp(sun.color / max(.01h, sunPower), .8h, 1.2h);
                shade *= lerp(reflected, lerp(1.0h, keyTint, .37h), wrap * saturate(2.0h * sunPower));
                // 지붕과 열주도 기존 지역 팔레트를 공유한다. 넓은 원경은 정점 조명만 계산한다.
                shade = HallBounce(world, n, reflect(-view, n), _Smoothness, shade);
                o.paint = shade * (1 - mist);
                o.reflection = lerp(sheen, haze, mist);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    color = LinearToSRGB(color);
                #endif
                color = saturate(color * input.paint + input.reflection);
                #ifndef UNITY_COLORSPACE_GAMMA
                    color = SRGBToLinear(color);
                #endif
                return half4(color, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
