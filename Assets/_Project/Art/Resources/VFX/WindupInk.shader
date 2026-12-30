Shader "WhoPutThatThere/WindupInk"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            // 외장 안쪽에 가려진 뒷면만 확장한다. 다른 주자와 지형의 깊이는 그대로 읽는다.
            Cull Front
            ZTest LEqual
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex InkVertex
            #pragma fragment InkFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct InkInput
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            float4 InkVertex(InkInput data) : SV_POSITION
            {
                float4 positionCS = TransformObjectToHClip(data.positionOS);
                float3 n = TransformWorldToViewDir(TransformObjectToWorldNormal(data.normalOS));
                // 맵에서는 원근과 거리에 맞춰 선을 가늘게 만든다. 카메라와 겹칠 때도 발산하지 않는다.
                float2 viewport = max(GetScaledScreenParams().xy, float2(1, 1));
                float pixels = lerp(1.65, 2.55, unity_OrthoParams.w) * clamp(viewport.y / 720.0, .85, 1.75);
                positionCS.xy += n.xy * (2 * pixels / viewport) * clamp(positionCS.w, 0, 8);
                return positionCS;
            }

            half4 InkFragment() : SV_Target
            {
                half3 navy = half3(.066h, .135h, .243h);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                navy = SRGBToLinear(navy);
                #endif
                return half4(navy, 1);
            }
            ENDHLSL
        }
    }
}
