Shader "WhoPutThatThere/ToySurface"
{
    Properties
    {
        [MainColor] _BaseColor ("Paint", Color) = (1,1,1,1)
        _Smoothness ("Smoothness", Range(0,1)) = 0.48
        _Metallic ("Metal", Range(0,1)) = 0
        _ClearCoatMask ("Enamel", Range(0,1)) = 0.6
        [HideInInspector] _BaseMap ("Base", 2D) = "white" {}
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
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            // 그림자와 깊이 패스에도 같은 UnityPerMaterial 배치를 사용한다.
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct ToyInput
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ToyVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 fillAndFog : TEXCOORD2;
                half occlusion : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            ToyVaryings ToyVertex(ToyInput v)
            {
                ToyVaryings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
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
                Light key = GetMainLight(shadow);
                half3 light = key.color * key.shadowAttenuation * key.distanceAttenuation;
                half3 paint = _BaseColor.rgb;
                half rough = 1.0h - _Smoothness;
                half nl = dot(n, key.direction);
                half nv = saturate(dot(n, v));
                // 완충재는 명암 경계를 넓히고, 단단한 외장은 작은 하이라이트를 남긴다.
                half wrap = .35h * rough * rough;
                half diffuse = saturate((nl + wrap) / (1.0h + wrap));
                half3 ambient = SampleSH(n) * i.occlusion;
                half3 direct = (diffuse * light + i.fillAndFog.rgb) * lerp(.56h, 1.0h, i.occlusion);
                half3 body = paint * (ambient + direct);
                half3 h = SafeNormalize(v + key.direction);
                half shine = pow(saturate(dot(n, h)), lerp(9.0h, 135.0h, _Smoothness * _Smoothness));
                half3 glint = light * shine * saturate(3.0h * nl) * (.065h + _Smoothness * .85h);

                // 금속 축에는 회전할 때 따라 움직이는 하늘과 바닥의 반사를 넣는다.
                // 별도 카메라나 환경 텍스처 없이 같은 광원과 반사 벡터에서 얻는다.
                half3 r = reflect(-v, n);
                half sky = smoothstep(-.16h, .22h, r.y);
                half strip = 1.0h - smoothstep(.03h, .13h + rough * .26h, abs(r.y - .39h));
                half3 studio = lerp(half3(.24h,.22h,.32h), half3(.73h,.88h,1.0h), sky);
                studio = (studio + strip * .54h) * (.42h + .65h * ambient);
                half3 metal = paint * (studio * i.occlusion + direct * .72h);
                half3 base = lerp(body, metal, _Metallic) + glint * lerp(1.0h, paint, _Metallic);
                // 얇은 투명 도막은 정면의 색을 유지하고 비스듬한 면에서만 반사를 늘린다.
                half edge = 1.0h - nv;
                half fresnel = .04h + .96h * edge * edge * edge * edge * edge;
                half film = _ClearCoatMask * (fresnel * .46h + strip * .12h);
                half3 color = lerp(base, studio, film);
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
