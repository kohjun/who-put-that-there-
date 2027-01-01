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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct InputStage
            {
                float3 local : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Shell
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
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
                return o;
            }

            half4 StageFragment(Shell i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = SafeNormalize(i.normal);
                half3 v = GetWorldSpaceNormalizeViewDir(i.world);
                half3 dye = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half shade = smoothstep(-.63h, .91h, dot(sun.direction,n));
                half3 lift = SampleSH(half3(0,1,0));
                half light = saturate(shade * sun.shadowAttenuation * sun.distanceAttenuation * (sun.color.g * 1.65h));
                half3 bounce = lerp(half3(.69h,.56h,.74h),half3(.74h,.81h,.95h),saturate(.5h + n.y * .5h));
                half3 tone = lerp(bounce, half3(1.06h,1.04h,1.02h), light);
                // 16색 기계 팔레트와 8색 무대 팔레트 모두 같은 명암 폭 안에서 읽히게 한다.
                tone *= .9h + .14h * saturate(lift);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    tone *= tone;
                #endif
                half3 r = reflect(-v,n);
                half ridge = 1 - smoothstep(.035h,.22h,abs(r.y - .48h));
                half edge = 1 - saturate(dot(n,v));
                half soft = saturate(dot(r, sun.direction));
                half spot = pow(soft, 9 + 60 * _Smoothness);
                half coat = ridge * (.06h + .13h * _Smoothness + .44h * _Metallic);
                coat += (edge * edge * .09h + spot * .38h * light) * _Smoothness;
                half3 paint = lerp(dye * tone, half3(1,.97h,.9h), saturate(coat));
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
