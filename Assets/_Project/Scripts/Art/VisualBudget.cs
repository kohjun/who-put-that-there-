using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 이 씬이 소유한 복제본에만 적용한다. 원래 프로젝트의 품질 에셋과 모니터 모드를 건드리지 않는다.
    internal sealed class VisualBudget : IDisposable
    {
        private RenderPipelineAsset original;
        private UniversalRenderPipelineAsset reduced;
        private int level;

        internal static bool Economy { get; private set; }
        internal static event Action<bool> Changed;
        internal static float Scale => GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline
            ? pipeline.renderScale : 1f;

        internal void Apply(bool economy)
        {
            if (!economy)
            {
                Dispose();
                return;
            }
            if (reduced || Economy || GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset current)
                return;
            level = QualitySettings.GetQualityLevel();
            original = QualitySettings.renderPipeline;
            reduced = Object.Instantiate(current);
            reduced.name = "WhoPutThatThereEconomy";
            reduced.hideFlags = HideFlags.HideAndDontSave;
            // UI 합성 이전에 3D 내부 해상도만 줄인다. 사용자가 직접 더 낮춰 둔 값은 올리지 않는다.
            reduced.renderScale = Mathf.Min(current.renderScale, .75f);
            reduced.msaaSampleCount = 1;
            reduced.shadowDistance = Mathf.Min(current.shadowDistance, 28f);
            reduced.shadowCascadeCount = 1;
            QualitySettings.renderPipeline = reduced;
            Economy = true;
            Changed?.Invoke(true);
        }

        public void Dispose()
        {
            if (!reduced) return;
            if (QualitySettings.GetQualityLevel() == level && QualitySettings.renderPipeline == reduced)
                QualitySettings.renderPipeline = original;
            Object.Destroy(reduced);
            reduced = null;
            original = null;
            Economy = false;
            Changed?.Invoke(false);
        }
    }
}
