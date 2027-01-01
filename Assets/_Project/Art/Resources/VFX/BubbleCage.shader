Shader "WhoPutThatThere/BubbleCage"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex BubbleVertex
            #pragma fragment BubbleFragment
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
            };

            Varyings BubbleVertex(float3 positionOS : POSITION)
            {
                Varyings output;
                output.world = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(positionOS);
                return output;
            }

            // 굴절용 화면 복사 없이 보는 방향, 막의 두께, 반사광으로 비눗방울을 표현한다.
            half4 BubbleFragment(Varyings input) : SV_Target
            {
                half3 n = normalize(input.normal);
                float3 eye = normalize(GetCameraPositionWS() - input.world);
                half edge = 1.h - saturate(dot(n, eye));
                // 가장자리의 얇은 막을 따라 청록, 라일락, 분홍 고리가 휘어진다.
                half film = sin(16.h * edge + n.y * 4.h + n.x * 2.h);
                half3 surface = lerp(half3(.03h, .91h, 1.h), half3(1.h, .41h, .84h),
                    smoothstep(-.28h, .61h, -n.y + .36h * film));
                half band = smoothstep(.32h, .55h, edge) * smoothstep(.34h, .98h, film);
                surface = lerp(surface, half3(1.h, .97h, .60h), band * .74h);
                half rim = smoothstep(.61h, .94h, edge);
                half3 reflected = TransformWorldToViewDir(reflect(-eye, n));
                half glint = smoothstep(.951h, .992h, dot(reflected, half3(-.58h, .80h, .15h)));
                glint += smoothstep(.984h, .999h, dot(reflected, half3(-.80h, .59h, .10h)));
                surface = lerp(surface, half3(1.h, 1.h, 1.h), saturate(rim + glint));
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    surface = SRGBToLinear(surface);
                #endif
                // 정면은 투명하게 유지해 로봇의 표정과 진행 방향을 가리지 않는다.
                return half4(surface, saturate(.09h + edge * edge * .63h + band * .16h + rim * .27h + glint * .9h));
            }
            ENDHLSL
        }
    }
}
