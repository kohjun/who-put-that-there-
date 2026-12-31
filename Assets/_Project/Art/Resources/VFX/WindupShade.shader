Shader "WhoPutThatThere/WindupShade"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "WindupShade"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex ContactVertex
            #pragma fragment ContactFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct ShadeVertex
            {
                float3 positionOS : POSITION;
                half4 shade : COLOR;
                half3 a : TEXCOORD0;
                half3 b : TEXCOORD1;
            };

            struct ShadeVaryings
            {
                float4 positionCS : SV_POSITION;
                half4 shade : COLOR;
                half3 a : TEXCOORD0;
                half3 b : TEXCOORD1;
            };

            ShadeVaryings ContactVertex(ShadeVertex v)
            {
                ShadeVaryings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.shade = v.shade;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    o.shade.rgb = SRGBToLinear(v.shade.rgb);
                #endif
                o.a = v.a;
                o.b = v.b;
                return o;
            }

            half Boot(half3 localFoot)
            {
                half falloff = saturate(1.0h - dot(localFoot.xy, localFoot.xy));
                return falloff * falloff * localFoot.z;
            }

            half4 ContactFragment(ShadeVaryings i) : SV_Target
            {
                // 두 발이 겹칠 때에는 더 가까운 한쪽만 적용한다. 경계에서 바닥 그림자로 연결된다.
                half contact = max(Boot(i.a), Boot(i.b));
                half weight = max(i.a.z,i.b.z);
                half baseAlpha = i.shade.a * (1.0h - .29h * weight);
                half darken = .61h * contact * saturate(i.shade.a * 6.0h);
                return half4(i.shade.rgb, lerp(baseAlpha, 1.0h, darken));
            }
            ENDHLSL
        }
    }
}
