using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WhoPutThatThere
{
    // 전시 카메라의 별도 렌더 타깃에도 실제 기기와 현재 품질 설정이 허용하는 MSAA만 사용한다.
    internal static class DisplaySamples
    {
        internal static RenderTexture Create(int width, int height, string name, int limit = 4)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = name };
            if (!VisualBudget.Economy && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
                GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline && pipeline.msaaSampleCount > 1)
            {
                var descriptor = target.descriptor;
                descriptor.msaaSamples = Mathf.Min(limit, pipeline.msaaSampleCount);
                target.antiAliasing = Mathf.Max(1, SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
            }
            return target;
        }
    }
}
