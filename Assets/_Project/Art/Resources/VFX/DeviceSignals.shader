Shader "WhoPutThatThere/DeviceSignals"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex SignalVertex
            #pragma fragment SignalFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct InputVertex
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct VertexOutput
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
            };

            VertexOutput SignalVertex(InputVertex input)
            {
                VertexOutput output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    output.color.rgb = SRGBToLinear(input.color.rgb);
                #endif
                return output;
            }

            half4 SignalFragment(VertexOutput input) : SV_Target
            {
                return input.color;
            }
            ENDHLSL
        }
    }
}
