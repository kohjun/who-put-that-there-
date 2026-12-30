using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 같은 스킨의 마지막 서브메시를 한 번 더 그린다. 관절·LOD나 원본 재질을 복제하지 않는다.
    internal sealed class WindupInk : System.IDisposable
    {
        private static Material ink;
        private static int users;
        private readonly SkinnedMeshRenderer[] parts;
        private readonly WindupSkin skin;

        internal static WindupInk Attach(WindupRig rig)
        {
            if (!Application.isPlaying || !rig.Skin || !rig.isActiveAndEnabled ||
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            if (!ink)
            {
                var shader = Resources.Load<Shader>("VFX/WindupInk");
                if (!shader || !shader.isSupported) return null;
                ink = new Material(shader) { name = "WindupInk", hideFlags = HideFlags.HideAndDontSave };
            }
            return new WindupInk(rig);
        }

        private WindupInk(WindupRig rig)
        {
            ++users;
            skin = rig.Skin;
            // 표준 프레임·작업복의 근거리 LOD만 처리한다. 화면 대부분이 보이는 원거리 모델은 원래 비용을 유지한다.
            parts = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            VisualBudget.Changed += Quality;
            Quality(VisualBudget.Economy);
        }

        private void Quality(bool economy)
        {
            foreach (var r in parts)
            {
                if (!r || !skin) continue;
                var mats = r.sharedMaterials;
                if (mats.Length == 2 && mats[1] == ink)
                {
                    // 전시용으로 복제된 주자에는 두 번째 재질이 이미 있을 수 있다.
                    if (economy) r.sharedMaterials = new[] { mats[0] };
                    continue;
                }
                if (economy || mats.Length != 1) continue;
                var model = r.sharedMesh;
                if (!model || model.subMeshCount != 1) continue;
                if (model == skin.frame && mats[0] == skin.paint ||
                    model == skin.suit && mats[0] == skin.enamel)
                    r.sharedMaterials = new[] { mats[0], ink };
            }
        }

        public void Dispose()
        {
            VisualBudget.Changed -= Quality;
            Quality(true);
            if (--users > 0) return;
            if (ink) Object.Destroy(ink);
            ink = null;
        }
    }
}
