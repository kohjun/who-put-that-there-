using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 출발선과 두 번째 갈림길에서 보는 대형 건물이다. 공방이나 기념물 자리를
    // 덮어쓰지 않고, 실제 지형과의 이격이 깨지면 외벽과 회전부를 함께 숨긴다.
    internal sealed class FestivalHall : System.IDisposable
    {
        internal const float Radius = 12.5f;
        internal const float Clearance = 6f;
        private readonly CourseTheme theme;
        private readonly Transform parent;
        private readonly System.Func<Transform, Mesh, Transform> part;
        private CourseProfile style;
        private Mesh shell, detail;
        private Transform hall, feature;
        private HallModel.Joint joint;
        private bool clear;

        internal FestivalHall(CourseTheme theme, Transform parent, System.Func<Transform, Mesh, Transform> part)
        {
            this.theme = theme;
            this.parent = parent;
            this.part = part;
        }

        // 갤러리 아래까지 길이 드나드는 코스는 옆자리, 높이가 바뀌는 코스는
        // 시작 층에서 보이는 뒤쪽 여백을 사용한다. y는 시작점으로부터의 높이다.
        private (int x, int y, int z, float scale) Plot(CourseProfile profile) => (theme, profile) switch
        {
            (CourseTheme.Candy, CourseProfile.Sprint) => (48, 2, 127, 1.53f),
            (CourseTheme.Candy, _) => (60, 8, 140, 1.94f),
            (CourseTheme.Clockwork, CourseProfile.Ascent) => (34, 13, 88, 1.47f),
            (CourseTheme.Clockwork, CourseProfile.Transit) => (65, 3, 153, 2f),
            (CourseTheme.Clockwork, _) => (-31, 5, 67, 1.33f),
            (CourseTheme.Bubble, _) => (-38, 4, 108, 1.67f),
            (CourseTheme.Midnight, CourseProfile.Transit) => (63, 4, 149, 1.98f),
            (CourseTheme.Midnight, _) => (-36, 4, 91, 1.49f),
            (CourseTheme.Express, CourseProfile.Transit) => (24, 8, 136, 1.66f),
            (CourseTheme.Express, _) => (-47, 4, 178, 1.66f),
            (CourseTheme.Scrap, CourseProfile.Descent) => (-49, -7, 61, 1.43f),
            (CourseTheme.Scrap, _) => (-46, -3, 123, 1.88f),
            _ => (46, 6, 89, 1.66f)
        };

        internal void Arrange(CourseLayout layout, CourseProfile profile)
        {
            var (x, y, z, scale) = Plot(profile);
            clear = layout == null && theme == CourseTheme.Sky;
            float startY = 0;
            if (layout != null)
            {
                float gap = Radius * scale + Clearance;
                foreach (var tile in layout.Tiles)
                {
                    if (tile.Kind == TileKind.Start)
                    {
                        clear = tile.X == 0 && tile.Z == -8 && tile.Rotation == 0;
                        startY = tile.Height;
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
            if (!shell || profile != style)
            {
                var facade = new ToyMould();
                var machine = new ToyMould();
                joint = HallModel.Make(theme, profile, facade, machine);
                style = profile;
                Replace(ref shell, ref hall, facade.Finish("FestivalHall"), parent);
                Replace(ref detail, ref feature, machine.Finish("HallDrive"), hall);
            }
            var front = new Vector3(-x, 0, -z - (theme == CourseTheme.Sky ? 5 : 13));
            hall.SetLocalPositionAndRotation(new Vector3(x, y + startY, z),
                Quaternion.LookRotation(front) * Quaternion.Euler(0, x > 0 ? 14 : -14, 0));
            hall.localScale = Vector3.one * scale;
        }

        private void Replace(ref Mesh mesh, ref Transform node, Mesh next, Transform root)
        {
            if (!node) node = part(root, next);
            else node.GetComponent<MeshFilter>().sharedMesh = next;
            if (mesh) Object.Destroy(mesh);
            mesh = next;
        }

        internal void Tick(in LandmarkSignal signal)
        {
            if (!hall) return;
            bool visible = clear && !VisualBudget.Economy;
            if (hall.gameObject.activeSelf != visible) hall.gameObject.SetActive(visible);
            if (visible) joint.Present(feature, signal);
        }

        public void Dispose()
        {
            if (shell) Object.Destroy(shell);
            if (detail) Object.Destroy(detail);
        }
    }
}
