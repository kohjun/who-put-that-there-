using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere
{
    // 조작·충돌·네트워크 컴포넌트는 복제하지 않는다. 연습 기록과 플레이어 자세를 그대로 둔다.
    internal sealed class OutfitPreview : System.IDisposable
    {
        private static readonly System.Collections.Generic.HashSet<int> Occupied = new System.Collections.Generic.HashSet<int>();
        private int berth = -1;
        private readonly GameObject stage;
        private readonly Transform pivot;
        private readonly Camera lens;
        private readonly RunnerVisual model;
        internal RenderTexture Texture { get; private set; }

        internal OutfitPreview(PlayerMotor source, int color, byte style)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var visual = source.GetComponentInChildren<RunnerVisual>(true);
            if (!visual) return;
            Texture = new RenderTexture(480, 512, 24) { name = "OutfitPreview" };
            if (!Texture.Create())
            {
                Object.Destroy(Texture);
                Texture = null;
                return;
            }

            // 기존 카메라의 시야 밖에 전용 무대를 두고 프리뷰 렌즈의 촬영 범위를 짧게 제한한다.
            stage = new GameObject("OutfitStage");
            int slot = 0;
            while (!Occupied.Add(slot)) ++slot;
            berth = slot;
            stage.transform.position = new Vector3(16 * berth, 2000, 0);
            pivot = new GameObject("Turntable").transform;
            pivot.SetParent(stage.transform, false);
            model = Object.Instantiate(visual, pivot, false);
            model.gameObject.SetActive(true);
            model.PreparePreview();
            model.SetTint(RunnerColors.Get(color));
            Show(style);

            lens = new GameObject("OutfitCamera").AddComponent<Camera>();
            lens.transform.SetParent(stage.transform, false);
            lens.transform.localPosition = new Vector3(0, 1.34f, 4);
            lens.transform.LookAt(stage.transform.position + Vector3.up * 1.1f);
            lens.orthographic = true;
            lens.orthographicSize = 1.28f;
            lens.nearClipPlane = .1f;
            lens.farClipPlane = 8f;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = MultiplayerHud.Well;
            lens.targetTexture = Texture;
        }

        internal void Show(byte style)
        {
            if (model) model.SetOutfit(style);
        }

        internal void SetPaint(int index)
        {
            if (model) model.SetTint(RunnerColors.Get(index));
        }

        internal void Animate(RobotGesture gesture, float elapsed)
        {
            if (model) model.PreviewPose(gesture, elapsed);
        }

        internal void Front()
        {
            if (pivot) pivot.localRotation = Quaternion.identity;
        }
        internal void Turn(float degrees)
        {
            if (pivot) pivot.Rotate(Vector3.up, degrees);
        }

        public void Dispose()
        {
            if (berth >= 0)
            {
                Occupied.Remove(berth);
                berth = -1;
            }
            if (stage)
            {
                stage.SetActive(false);
                if (lens) lens.targetTexture = null;
                Object.Destroy(stage);
            }
            if (!Texture) return;
            Texture.Release();
            Object.Destroy(Texture);
            Texture = null;
        }
    }
}
