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
        private readonly Showroom.Plinth plinth;
        private readonly StandShadow shadow;
        private readonly Camera lens;
        private readonly RunnerVisual model;
        internal RenderTexture Texture { get; private set; }

        internal OutfitPreview(PlayerMotor source, int color, byte style, Rect frame = default, bool cover = false)
        {
            if (!source || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var visual = source.GetComponentInChildren<RunnerVisual>(true);
            if (!visual) return;
            int width = frame.width > 0 ? Mathf.RoundToInt(frame.width * 1.5f) : 480;
            int height = frame.height > 0 ? Mathf.RoundToInt(frame.height * 1.5f) : 512;
            Texture = DisplaySamples.Create(width, height, "OutfitPreview");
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
            plinth = new Showroom.Plinth(cover);
            pivot = new GameObject("Turntable").transform;
            pivot.SetParent(stage.transform, false);
            model = Object.Instantiate(visual, pivot, false);
            model.gameObject.SetActive(true);
            Showroom.PrepareRobot(model);
            shadow = plinth.Place(stage.transform, model);
            model.SetTint(RunnerColors.Get(color));
            Show(style);

            lens = new GameObject("OutfitCamera").AddComponent<Camera>();
            lens.transform.SetParent(stage.transform, false);
            // 타이틀에는 로봇 위로 공식명과 슬로건 두 줄의 공간을 비운다.
            float center = cover ? 1.20f : 1.00f;
            lens.transform.localPosition = new Vector3(0, center + .58f, 4);
            lens.transform.LookAt(stage.transform.position + Vector3.up * center);
            lens.orthographic = true;
            lens.orthographicSize = cover ? 1.54f : Mathf.Max(1.32f, .94f * height / width);
            lens.nearClipPlane = .1f;
            lens.farClipPlane = 8f;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Showroom.Sky;
            lens.targetTexture = Texture;
            Showroom.LightPortrait(stage.transform, false);
        }

        internal void Draw(Rect frame, float radius)
        {
            if (Event.current.type != EventType.Repaint || !Texture) return;
            GUI.DrawTexture(frame, Texture, ScaleMode.StretchToFill, false, 0, Color.white, 0, radius);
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
            shadow?.Follow();
        }

        internal void Front()
        {
            if (pivot) pivot.localRotation = Quaternion.identity;
            shadow?.Follow();
        }
        internal void Turn(float degrees)
        {
            if (pivot) pivot.Rotate(Vector3.up, degrees);
            shadow?.Follow();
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
            plinth?.Dispose();
            if (!Texture) return;
            Texture.Release();
            Object.Destroy(Texture);
            Texture = null;
        }
    }
}
