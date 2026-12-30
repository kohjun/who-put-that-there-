using System;
using UnityEditor;
using UnityEngine;

namespace WhoPutThatThere.EditorTools
{
    // 런타임 상판은 동적으로 제작된다. 빌드 시 URP Lit의 로컬 _NORMALMAP 변형도 포함되도록
    // 같은 셰이더와 키워드를 사용하는 작은 기준 재질을 Resources에 한 번만 등록한다.
    internal static class SurfaceVariants
    {
        internal static void Prepare()
        {
            const string materialPath = ProjectSetup.Root + "/Art/Resources/Factory/StampedEnamel.mat";
            const string normalPath = ProjectSetup.Root + "/Settings/EnamelRelief.asset";
            if (ProjectSetup.Existing<Material>(materialPath)) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("상판용 URP Lit 셰이더를 찾지 못했습니다.");
            var normal = ProjectSetup.Existing<Texture2D>(normalPath);
            if (!normal)
            {
                normal = new Texture2D(2, 2, TextureFormat.RGBA32, false, true) { name = "EnamelRelief" };
                var p = new Color32(128, 128, 255, 255);
                normal.SetPixels32(new[] { p, p, p, p });
                normal.Apply();
                AssetDatabase.CreateAsset(normal, normalPath);
            }
            var enamel = new Material(shader) { name = "StampedEnamel" };
            enamel.SetTexture("_BumpMap", normal);
            enamel.EnableKeyword("_NORMALMAP");
            AssetDatabase.CreateAsset(enamel, materialPath);
        }
    }
}
