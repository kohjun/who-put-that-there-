using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 공방과 기념물 사이의 중경을 채운다. 주행판·기계 이동 범위·상층 경로에서
    // 카메라 한 대 길이만큼 더 비우며, 사용자가 빈 자리에 길을 내면 건물을 숨긴다.
    internal sealed class LaunchPavilion : System.IDisposable
    {
        private readonly CourseTheme theme;
        private readonly Transform parent;
        private readonly System.Func<Transform, Mesh, Transform> part;
        private Transform site;
        private Mesh mesh;
        private LandmarkMotion rig;
        private CourseProfile style;
        private bool clear;
        internal const float Radius = 3.8f;

        internal LaunchPavilion(CourseTheme theme, Transform parent, System.Func<Transform, Mesh, Transform> part)
        {
            this.theme = theme;
            this.parent = parent;
            this.part = part;
        }

        // 출발 쪽에서 본 좌우 여백을 기준으로 잡은 외곽 위치. 코스명과 목록 순서는 쓰지 않는다.
        private (int x, int z, float scale) Site(CourseProfile profile) => (theme, profile) switch
        {
            (CourseTheme.Candy, CourseProfile.Sprint) => (43, 45, 1.85f),
            (CourseTheme.Candy, _) => (54, 58, 2.28f),
            (CourseTheme.Clockwork, CourseProfile.Ascent) => (-21, 17, 1f),
            (CourseTheme.Clockwork, CourseProfile.Transit) => (-38, 39, 1.63f),
            (CourseTheme.Clockwork, _) => (-43, 45, 1.87f),
            (CourseTheme.Bubble, _) => (28, 26, 1.24f),
            (CourseTheme.Midnight, CourseProfile.Transit) => (35, 35, 1.5f),
            (CourseTheme.Midnight, _) => (-38, 39, 1.66f),
            (CourseTheme.Express, CourseProfile.Transit) => (-43, 45, 1.87f),
            (CourseTheme.Express, _) => (-31, 30, 1.34f),
            (CourseTheme.Scrap, CourseProfile.Descent) => (21, 17, 1f),
            (CourseTheme.Scrap, _) => (-22, 18, 1f),
            _ => (-17, 16, .78f)
        };

        internal void Arrange(CourseLayout layout, CourseProfile profile)
        {
            var (x, z, scale) = Site(profile);
            float floor = 0;
            clear = layout == null && theme == CourseTheme.Sky;
            if (layout != null)
            {
                float gap = Radius * scale + 5;
                foreach (var tile in layout.Tiles)
                {
                    if (tile.Kind == TileKind.Start)
                    {
                        clear = tile.X == 0 && tile.Z == -8 && tile.Rotation == 0;
                        floor = tile.Height;
                    }
                    if (Mathf.Abs(tile.X - x) < tile.Width * .5f + gap &&
                        Mathf.Abs(tile.Z - z) < tile.Depth * .5f + gap)
                    {
                        clear = false;
                        break;
                    }
                }
            }
            if (!clear) return;
            if (!mesh || style != profile)
            {
                var shape = new ToyMould();
                rig = new LandmarkMotion();
                PavilionModel.Make(shape, rig, theme, profile);
                var next = shape.Finish("LaunchPavilion");
                rig.Bind(next);
                if (!site) site = part(parent, next);
                else site.GetComponent<MeshFilter>().sharedMesh = next;
                if (mesh) Object.Destroy(mesh);
                mesh = next;
                style = profile;
            }
            // 바닥과 동일 높이에 둔 하부 난간이 다음 착지선으로 읽히지 않게 한 층 낮춘다.
            var look = new Vector3(-x, 0, (theme == CourseTheme.Sky ? -5 : -13) - z);
            site.SetLocalPositionAndRotation(new Vector3(x, floor + scale, z), Quaternion.LookRotation(look));
            site.localScale = Vector3.one * scale;
        }

        internal void Tick(in LandmarkSignal signal)
        {
            if (!site) return;
            bool show = clear && !VisualBudget.Economy;
            if (site.gameObject.activeSelf != show) site.gameObject.SetActive(show);
            if (show) rig.Pose(signal, false);
        }

        public void Dispose()
        {
            if (mesh) Object.Destroy(mesh);
        }
    }
}
