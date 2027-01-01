Shader "WhoPutThatThere/HarborFoam"
{
    Properties
    {
        [HideInInspector] _Seconds ("Room time", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Pass
        {
            Name "HarborFoam"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FoamVertex
            #pragma fragment FoamFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Seconds;
            CBUFFER_END

            struct Corner
            {
                float3 origin : POSITION;
                float4 uv : TEXCOORD0;
            };
            struct Surface
            {
                float4 positionCS : SV_POSITION;
                half2 pos : TEXCOORD0;
                half2 phase : TEXCOORD1;
            };

            Surface FoamVertex(Corner v)
            {
                Surface o;
                float t = frac(_Seconds * .179 + v.uv.z);
                float phase = v.uv.z * 21.3 + t * 4.8;
                float3 center = v.origin + float3(.97 * sin(phase), 1.35 + 5.35 * t, .64 * cos(phase * 1.21));
                float3 eye = TransformWorldToView(TransformObjectToWorld(center));
                float opacity = smoothstep(0., .15, t) * (1. - smoothstep(.74, 1., t));
                opacity *= smoothstep(2., 6., -eye.z) * (1. - smoothstep(33., 64., -eye.z));
                eye.xy += v.uv.xy * v.uv.w * (.63 + .55 * t);
                o.positionCS = mul(UNITY_MATRIX_P, float4(eye, 1));
                o.pos = v.uv.xy;
                o.phase = half2(phase, opacity);
                return o;
            }

            half4 FoamFragment(Surface i) : SV_Target
            {
                half2 p = i.pos;
                half d = dot(p,p);
                half aa = clamp(fwidth(d), .012h, .34h);
                half coverage = 1 - smoothstep(1 - aa, 1, d);
                half3 n = half3(p, sqrt(saturate(1 - d)));
                // 비눗막의 두께가 얇은 부분은 뒤의 하늘이 보이고, 가장자리만 여러 색을 띤다.
                half thin = sin(7 * n.z + 3 * n.y + i.phase.x);
                half3 tint = lerp(half3(.29h,.95h,1), half3(1,.5h,.86h), .5h + .5h * thin);
                half rim = smoothstep(.54h,.97h,d);
                half gleam = smoothstep(.948h,.99h,dot(n, half3(-.45h,.56h,.696h)));
                half arc = smoothstep(.78h,.9h,d) * smoothstep(.18h,.58h, p.x - p.y);
                half3 film = lerp(tint, half3(1,1,.96h), saturate(gleam + arc + rim * .29h));
                #ifndef UNITY_COLORSPACE_GAMMA
                    film = SRGBToLinear(film);
                #endif
                return half4(film, i.phase.y * coverage * saturate(.085h + .6h * rim + gleam + .31h * arc));
            }
            ENDHLSL
        }
    }
}
