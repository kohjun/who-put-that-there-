Shader "WhoPutThatThere/StageEnamel"
{
    Properties
    {
        [MainColor] _BaseColor ("Dye", Color) = (1,1,1,1)
        [MainTexture] _BaseMap ("Palette", 2D) = "white" {}
        _Smoothness ("Polish", Range(0,1)) = 0.4
        _Metallic ("Gilt", Range(0,1)) = 0
        _EmissionMap ("Lamps", 2D) = "black" {}
        [HDR] _EmissionColor ("Lamps", Color) = (0,0,0,0)
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "StageEnamel"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex StageVertex
            #pragma fragment StageFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_local_fragment _ _EMISSION
            #pragma multi_compile_local _ _BAY_FINISH
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "FactoryLight.hlsl"
            #include "HallLighting.hlsl"

            struct InputStage
            {
                float3 local : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                #if defined(_BAY_FINISH)
                    half4 finish : COLOR;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Shell
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                #if defined(_BAY_FINISH)
                    half2 coat : TEXCOORD4;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Shell StageVertex(InputStage v)
            {
                Shell o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = TransformObjectToWorld(v.local);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.clip.z);
                #if defined(_BAY_FINISH)
                    // Blender 거칠기 0.34인 선체는 기존 광택 0.46을 유지하고,
                    // 0.23인 센서 유리는 반사 띠가 좁고 또렷해지게 한다.
                    half slope = v.finish.r * 3.2h;
                    half variance = slope * slope;
                    o.coat = half2(.08h + .92h / (1 + variance * variance), v.finish.g);
                #endif
                return o;
            }

            half4 StageFragment(Shell i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = SafeNormalize(i.normal);
                half3 v = GetWorldSpaceNormalizeViewDir(i.world);
                half3 dye = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                Light sun = FactorySun(i.world);
                half light;
                half3 tone = FactoryTone(n, sun, light);
                half polish = _Smoothness;
                half metal = _Metallic;
                half width = .22h;
                #if defined(_BAY_FINISH)
                    polish = i.coat.x;
                    metal = i.coat.y;
                    width = lerp(.36h, .06h, polish);
                #endif
                half3 r = reflect(-v,n);
                half ridge = 1 - smoothstep(.035h, width, abs(r.y - .48h));
                half edge = 1 - saturate(dot(n,v));
                half soft = saturate(dot(r, sun.direction));
                half spot = pow(soft, 9 + 60 * polish);
                half coat = ridge * (.06h + .13h * polish + .44h * metal);
                coat += (edge * edge * .09h + spot * .38h * light) * polish;
                half3 paint = lerp(dye * tone, half3(1,.97h,.9h), saturate(coat));
                paint = HallBounce(i.world, n, r, polish, paint);
                #if defined(_EMISSION)
                    half3 led = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb * _EmissionColor.rgb;
                    paint += (1 - saturate(paint)) * led;
                #endif
                return half4(MixFog(paint,i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
