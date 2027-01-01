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
                #if defined(_NORMALMAP)
                    half3 relief = SampleNormal(i.uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale);
                    half3 t = SafeNormalize(i.tangent.xyz - dot(n, i.tangent.xyz) * n);
                    n = SafeNormalize(n * relief.z + t * relief.x + cross(n, t) * i.tangent.w * relief.y);
                #endif
                half gloss = _Smoothness;
                half contact = 1.0h;
                #if defined(_METALLICSPECGLOSSMAP)
                    half4 finish = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, i.uv);
                    gloss *= finish.a;
                    contact = lerp(1.0h, finish.g, .4h * _OcclusionStrength);
                #endif
                half3 dye = _BaseColor.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                // 태양이 닿지 않는 면은 남보라색 반사광을 남긴다. 착지 그림자는 인쇄 위에도 이어진다.
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half face = saturate(.22h + .88h * dot(n, sun.direction));
                half light = saturate(face * sun.shadowAttenuation * sun.distanceAttenuation * sun.color.g * 2.15h);
                half up = saturate(n.y);
                half3 fill = lerp(half3(.57h,.48h,.75h), half3(.76h,.68h,.9h), up);
                half3 shade = lerp(fill, half3(1.07h,1.04h,1.0h), light);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    shade *= shade;
                #endif
                half3 body = dye * shade * contact + _EmissionColor.rgb * .65h;
                // 평평한 길은 빛나지 않게 하고 둥글게 말린 어깨에만 길고 부드러운 반사 띠를 만든다.
                half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                half3 reflection = reflect(-view, n);
                half edge = (1.0h - up * up) * saturate(.5h + n.y);
                half softbox = 1.0h - smoothstep(.04h, .36h, abs(reflection.y - .53h));
                half glint = pow(saturate(dot(reflection, sun.direction)), 12.0h + 60.0h * gloss);
                // 시계탑과 고철 공장의 합금 몰딩은 같은 햇빛에도 더 좁고 선명하게 반사한다.
                half alloy = saturate(_Metallic - .04h);
                half film = edge * (.16h * softbox + (.32h + alloy) * glint * light);
                half3 color = lerp(body, half3(.94h,.99h,1.0h), film);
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
