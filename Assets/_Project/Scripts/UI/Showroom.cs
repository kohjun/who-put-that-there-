using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere
{
    // 별도 카메라 한 대로 대기실 세트와 시상대를 그린다. 실제 주자의 상태는 건드리지 않는다.
    internal sealed class Showroom : System.IDisposable
    {
        private readonly GameObject stage;
        private readonly RunnerVisual template;
        private readonly RunnerVisual[] cast = new RunnerVisual[RoomSession.Capacity];
        private readonly int[] paint = new int[RoomSession.Capacity];
        private readonly int[] outfits = new int[RoomSession.Capacity];
        private readonly Camera camera;
        private readonly RenderTexture image;

        internal Showroom(PlayerMotor source)
        {
            if (!source || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            template = source.GetComponentInChildren<RunnerVisual>(true);
            if (!template) return;
            image = new RenderTexture(1024, 448, 24) { name = "RobotLineup", antiAliasing = 1 };
            if (!image.Create()) return;
            stage = new GameObject("Showroom");
            stage.transform.position = Vector3.up * 3000;
            camera = stage.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 1.35f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(37, 66, 100, 255);
            camera.targetTexture = image;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 16;
        }

        internal static int StageSlot(bool podium, int col, int count)
        {
            if (count == 3 && podium && col < 2) return 1 - col;
            return col;
        }

        // 대기실은 최대 네 명씩 앞줄에 올리고 모든 참가자 정보는 옆 명단에 계속 표시한다.
        internal void Draw(RoomSession room, Rect bounds, int[] places, int first)
        {
            if (!stage || Event.current.type != EventType.Repaint) return;
            bool result = places != null;
            int count = result ? Mathf.Min(3, places.Length) : Mathf.Min(4, room.Count - first);
            if (count <= 0) return;
            int n = 0, seen = 0;
            float span = Mathf.Max(5.3f, 1.65f * count);
            camera.orthographicSize = span * .5f * bounds.height / bounds.width;
            camera.aspect = bounds.width / bounds.height;
            for (int i = 0; i < room.Players.Length; ++i)
            {
                if (n == count) break;
                int rank = StageSlot(result, n, count);
                int slot = result ? places[rank] : i;
                var player = room.Players[slot];
                if (player == null || (!result && seen++ < first)) continue;
                var bot = cast[n];
                if (!bot)
                {
                    var stand = new GameObject("Stand").transform;
                    stand.SetParent(stage.transform, false);
                    bot = cast[n] = Object.Instantiate(template, stand, false);
                    bot.gameObject.SetActive(true);
                    bot.PreparePreview();
                    paint[n] = outfits[n] = -1;
                }
                if (!bot.gameObject.activeSelf) bot.gameObject.SetActive(true);
                if (paint[n] != player.Color) bot.SetTint(RunnerColors.Get(paint[n] = player.Color));
                if (outfits[n] != player.Outfit)
                {
                    bot.SetOutfit(player.Outfit);
                    outfits[n] = player.Outfit;
                }
                float x = (n + .5f - count * .5f) * span / count;
                float height = result && rank == 0 ? .18f : 0;
                float size = result ? Mathf.Min(1.05f, camera.orthographicSize * .76f)
                    : Mathf.Min(.99f, camera.orthographicSize * .81f);
                bot.transform.parent.SetLocalPositionAndRotation(new Vector3(x, -size + height, 5),
                    Quaternion.Euler(0, 180 + x * 5, 0));
                bot.transform.parent.localScale = Vector3.one * size;
                var gesture = room.Gesture(slot, out float age);
                if (result)
                {
                    age = rank == 0 ? Time.unscaledTime
                        : Mathf.Repeat(Time.unscaledTime + rank * .23f, RoomSession.GestureDuration + .45f);
                    gesture = rank == 0 ? RobotGesture.Victory : RobotGesture.Cheer;
                }
                bot.PreviewPose(gesture, age);
                n++;
            }
            for (int i = n; i < 4; i++)
                if (cast[i] && cast[i].gameObject.activeSelf) cast[i].gameObject.SetActive(false);
            GUI.DrawTexture(bounds, image, ScaleMode.StretchToFill, false);
        }

        public void Dispose()
        {
            if (stage)
            {
                stage.SetActive(false);
                camera.targetTexture = null;
                Object.Destroy(stage);
            }
            if (!image) return;
            image.Release();
            Object.Destroy(image);
        }
    }
}
