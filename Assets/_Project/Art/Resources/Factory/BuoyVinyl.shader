Shader "WhoPutThatThere/BuoyVinyl"
{
    Properties
    {
        [MainColor] _BaseColor ("Dye", Color) = (1,1,1,1)
        [MainTexture] _BaseMap ("Print", 2D) = "white" {}
        _Smoothness ("Polish", Range(0,1)) = 0.36
        _BumpMap ("Relief", 2D) = "bump" {}
        _BumpScale ("Depth", Float) = 0.23
        _MetallicGlossMap ("Finish", 2D) = "white" {}
        _OcclusionMap ("Cavity", 2D) = "white" {}
        _OcclusionStrength ("Contact", Range(0,1)) = 0.82
        [HDR] _EmissionColor ("Edge light", Color) = (0,0,0,0)
        [HideInInspector] _Metallic ("Metal", Range(0,1)) = 0
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "BuoyVinyl"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VinylVertex
            #pragma fragment VinylFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            // 절약 모드에서는 상판의 인쇄만 읽고 요철과 광택 지도를 건너뛴다.
            #pragma multi_compile_local _ _NORMALMAP
            #pragma multi_compile_local_fragment _ _METALLICSPECGLOSSMAP
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "FactoryLight.hlsl"
            #include "HallLighting.hlsl"

            #if defined(_METALLICSPECGLOSSMAP)
                TEXTURE3D(_WpttCanopy);
                SAMPLER(sampler_WpttCanopy);
                float4x4 _WpttCanopyFromWorld;
                float _WpttCanopyStrength;
            #endif

            struct VinylInput
            {
                float3 positionOS : POSITION;
                half3 normalOS : NORMAL;
                half4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VinylVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 tangent : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half fog : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            VinylVaryings VinylVertex(VinylInput v)
            {
                VinylVaryings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                o.tangent = half4(TransformObjectToWorldDir(v.tangentOS.xyz, false), v.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 VinylFragment(VinylVaryings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = SafeNormalize(i.normal);
                // 128² 원판의 한 픽셀이 화면보다 훨씬 작아질 때만 날카로운 요철과 잉크를 덜어낸다.
                // 근경의 착지선과 단색 안내물에는 이 처리를 적용하지 않는다.
                #if defined(_NORMALMAP) || defined(_METALLICSPECGLOSSMAP)
                    float2 footprint = fwidth(i.uv) * 128.0;
                    half reliefWeight = 1.0h - .85h * smoothstep(1.5, 7.0, max(footprint.x, footprint.y));
                #endif
                #if defined(_NORMALMAP)
                    half3 relief = SampleNormal(i.uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale * reliefWeight);
                    half3 t = SafeNormalize(i.tangent.xyz - dot(n, i.tangent.xyz) * n);
                    n = SafeNormalize(n * relief.z + t * relief.x + cross(n, t) * i.tangent.w * relief.y);
                #endif
                half gloss = _Smoothness;
                half contact = 1.0h;
                half inlay = 0.0h;
                #if defined(_METALLICSPECGLOSSMAP)
                    half4 finish = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, i.uv);
                    gloss *= finish.a;
                    contact = lerp(1.0h, finish.g, .56h * _OcclusionStrength * reliefWeight);
                    inlay = finish.b * reliefWeight;
                #endif
                half3 dye = _BaseColor.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                Light sun = FactorySun(i.world);
                half light;
                half3 shade = FactoryTone(n, sun, light);
                half up = saturate(n.y);
                // 압인된 볼록부는 안료 위에 밝은 잉크가 얇게 남아 진한 바탕에서도 읽힌다.
                half3 paint = lerp(dye, half3(.98h,.99h,1.0h), .024h * inlay);
                #if defined(_METALLICSPECGLOSSMAP)
                    // 직사광과 간접광을 분리한다. 위층이 하늘을 가려도 도로의 경고선은 남긴다.
                    UNITY_BRANCH if (_WpttCanopyStrength > 0)
                    {
                        float3 cell = mul(_WpttCanopyFromWorld, float4(i.world,1)).xyz;
                        half blocked = SAMPLE_TEXTURE3D_LOD(_WpttCanopy, sampler_WpttCanopy, cell, 0).r;
                        half occlusion = blocked * (.38h + .62h * up) * (1.0h - .52h * light);
                        shade *= 1.0h - occlusion * half3(.31h,.26h,.13h);
                        gloss *= 1.0h - .46h * occlusion;
                    }
                #endif
                half3 body = paint * shade * contact + _EmissionColor.rgb * .65h;
                half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                half3 reflection = reflect(-view, n);
                half edge = (1.0h - up * up) * saturate(.5h + n.y);
                half softbox = 1.0h - smoothstep(.04h, .36h, abs(reflection.y - .53h));
                half glint = pow(saturate(dot(reflection, sun.direction)), 12.0h + 60.0h * gloss);
                // 시계탑과 고철 공장의 합금 몰딩은 같은 햇빛에도 더 좁고 선명하게 반사한다.
                half alloy = saturate(_Metallic - .04h);
                half film = edge * (.16h * softbox + (.32h + alloy) * glint * light);
                // 조명창이 수평면에도 비치게 한다. 경사 모서리와 달리 시선이 스칠수록 넓게 보인다.
                // 절약 모드와 단색 진행 표지에는 이 반사를 더하지 않는다.
                #if defined(_METALLICSPECGLOSSMAP)
                    half grazing = 1.0h - saturate(dot(n, view));
                    half panel = 1.0h - smoothstep(.02h, .48h, abs(reflection.y - .52h));
                    half window = panel * (.72h + .28h * reflection.x);
                    half sheen = (.19h * window + .16h * grazing * grazing + .22h * glint) * gloss;
                    film += up * up * contact * (.26h + .74h * light) * sheen;
                #endif
                half3 color = lerp(body, half3(.94h,.99h,1.0h), saturate(film));
                color = HallBounce(i.world, n, reflection, gloss, color);
                return half4(MixFog(color, i.fog), 1.0h);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
