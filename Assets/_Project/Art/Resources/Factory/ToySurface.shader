Shader "WhoPutThatThere/ToySurface"
{
    Properties
    {
        [MainColor] _BaseColor ("Paint", Color) = (1,1,1,1)
        _Smoothness ("Smoothness", Range(0,1)) = 0.48
        _Metallic ("Metal", Range(0,1)) = 0
        _ClearCoatMask ("Enamel", Range(0,1)) = 0.6
        [HideInInspector] _BaseMap ("Base", 2D) = "white" {}
        [HideInInspector] _SpecColor ("Factory pigment", Color) = (0,0,0,0)
        [HideInInspector] _MetallicGlossMap ("Finishes", 2D) = "white" {}
        [HideInInspector] _EmissionMap ("Lamp", 2D) = "white" {}
        [HideInInspector] _EmissionColor ("Lamp tint", Color) = (0,0,0,0)
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ToySurface"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ToyVertex
            #pragma fragment ToyFragment
            // 장식과 경고등은 런타임에 생성하므로 재질 키워드가 없는 빌드에서도 변형을 보존한다.
            #pragma multi_compile_local_fragment _ _METALLICSPECGLOSSMAP _EMISSION
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            // 그림자와 깊이 패스에도 같은 UnityPerMaterial 배치를 사용한다.
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "HallLighting.hlsl"

            struct ToyInput
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ToyVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 fillAndFog : TEXCOORD2;
                half occlusion : TEXCOORD3;
                float2 uv : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            ToyVaryings ToyVertex(ToyInput v)
            {
                ToyVaryings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.uv = v.uv;
                o.world = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                // 받침대와 만나는 아래쪽만 눌러 준다. 회전하는 부품의 음영도 부품을 따라간다.
                half contact = saturate(.42h - v.positionOS.y);
                o.occlusion = 1.0h - .46h * contact * contact;
                half3 fill = 0;
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    uint count = GetAdditionalLightsCount();
                    for (uint index = 0; index < count; ++index)
                    {
                        Light lamp = GetAdditionalLight(index, o.world);
                        fill += lamp.color * lamp.distanceAttenuation * saturate(dot(lamp.direction, o.normal));
                    }
                #endif
                o.fillAndFog = half4(saturate(fill), ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 ToyFragment(ToyVaryings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 n = NormalizeNormalPerPixel(i.normal);
                half3 v = GetWorldSpaceNormalizeViewDir(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadow = ComputeScreenPos(TransformWorldToHClip(i.world));
                #else
                    float4 shadow = TransformWorldToShadowCoord(i.world);
                #endif
                Light key = GetMainLight(shadow, i.world, half4(1,1,1,1));
                half3 light = min(1.25h, key.color * key.distanceAttenuation) * key.shadowAttenuation;
                half3 paint = lerp(_BaseColor.rgb, _SpecColor.rgb, _SpecColor.a);
                half gloss = _Smoothness;
                half metal = _Metallic;
                #if defined(_METALLICSPECGLOSSMAP) || defined(_EMISSION)
                    paint *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                #endif
                #if defined(_METALLICSPECGLOSSMAP)
                    half4 finish = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, i.uv);
                    gloss *= finish.a;
                    metal = finish.r;
                #endif

                // 옆면에 하늘색 반사광을 남기고 발판에 닿는 하부만 자주색으로 눌러 준다.
                half nl = dot(n, key.direction);
                half nv = saturate(dot(n, v));
                half up = n.y * .5h + .5h;
                half rough = 1.h - gloss;
                half diffuse = smoothstep(-.37h - rough * .15h, .86h, nl);
                half3 fill = lerp(half3(.37h,.27h,.58h), half3(.58h,.65h,.80h), up);
                fill += saturate(SampleSH(n)) * .15h + i.fillAndFog.rgb * .33h;
                half3 body = paint * (fill + diffuse * light * .53h) * i.occlusion;

                // 회전하는 고무와 금속에 서로 다른 폭의 반사띠를 만든다.
                half3 r = reflect(-v, n);
                half sky = smoothstep(-.24h,.19h,r.y);
                half strip = 1.h - smoothstep(.037h, .13h + rough * .23h, abs(r.y - .42h));
                half3 studio = lerp(half3(.35h,.26h,.56h), half3(.79h,.94h,1.h), sky);
                studio += strip * .49h;
                body = lerp(body, paint * (studio + light * diffuse * .42h) * i.occlusion, metal);
                half edge = 1.h - nv;
                half rim = edge * edge * (.08h + .23h * _ClearCoatMask) * up;
                half film = rim + strip * (.02h + gloss * .081h) * sky;
                half3 color = lerp(body, studio, film * i.occlusion);

                // 큰 반사 위에 작은 반짝임을 더해 충돌 면의 볼륨을 읽게 한다.
                half nh = saturate(dot(n, SafeNormalize(v + key.direction)));
                half glint = smoothstep(.943h + .034h * gloss, .996h, nh);
                half spot = pow(nh, 12.h + 55.h * gloss) * (.075h + .093h * gloss);
                color += (spot + glint * (.087h + .27h * gloss)) * light * saturate(nl * 3.h)
                    * lerp(1.h, paint, metal * .63h);
                color = HallBounce(i.world, n, r, gloss, color);
                #if defined(_EMISSION)
                    color += paint * _EmissionColor.rgb * .43h;
                #endif
                return half4(MixFog(color, i.fillAndFog.a), 1.0h);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
