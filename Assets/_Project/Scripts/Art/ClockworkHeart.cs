using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 도약탑의 세 바퀴를 읽는 기준점. 충돌체를 만들지 않고 배경과 같은 팔레트·레이어를 공유한다.
    internal sealed class ClockworkHeart : System.IDisposable
    {
        private const int Floors = 3;
        private const float Radius = 9f;
        private static readonly Vector3 Center = new Vector3(30, 0, 22);
        private static readonly Vector3 Face = Vector3.right * 90;
        private readonly Transform root;
        private readonly Transform[] driver = new Transform[Floors], follower = new Transform[Floors];
        private readonly Transform[] pistons = new Transform[2];
        private readonly Mesh frame, large, small, rod;

        internal static bool Fits(CourseLayout map)
        {
            if (!map.IsCustom || map.Theme != CourseTheme.Clockwork) return false;
            bool start = false, finish = false;
            foreach (var tile in map.Tiles)
            {
                if (tile.IsGate)
                {
                    if (tile.X != 0 || tile.Z != -8) return false;
                    if (tile.Kind == TileKind.Start) start = tile.Height == 0;
                    else finish = tile.Height == 96;
                }
                // 회전과 크기 조절을 반영한 직사각형에서 탑 축과 가장 가까운 점까지의 거리.
                float x = Mathf.Max(0, Mathf.Abs(tile.X - Center.x) - tile.Width * .5f);
                float z = Mathf.Max(0, Mathf.Abs(tile.Z - Center.z) - tile.Depth * .5f);
                if (x * x + z * z < Radius * Radius) return false;
            }
            return start && finish;
        }

        internal ClockworkHeart(Transform node, System.Func<Transform, Mesh, Transform> part)
        {
            root = node;
            root.localPosition = Center;
            root.localRotation = Quaternion.Euler(0, -135, 0);
            frame = Frame();
            large = Gear(15, 4.8f, 4);
            small = Gear(10, 3.2f, 5);
            rod = Piston();
            part(root, frame);
            for (int i = 0; i < Floors; ++i)
            {
                driver[i] = part(root, large);
                follower[i] = part(root, small);
                driver[i].localPosition = Vector3.up * (i * 32 + 11);
                follower[i].localPosition = driver[i].localPosition + Vector3.up * 8;
            }
            for (int i = 0; i < pistons.Length; i++)
                pistons[i] = part(root, rod);
        }

        // 세 구간을 민트·주황·노랑 띠와 1·2·3개 눈금으로 구분한다. 꼭대기에는 두 고리 태엽을 단다.
        private static Mesh Frame()
        {
            var body = new ToyMould();
            body.Ring(0, Vector3.up * 45, 2.55f, 0, 90, sides: 24);
            for (int tier = 0; tier < Floors; ++tier)
            {
                int paint = tier == 0 ? 5 : tier == 1 ? 7 : 4;
                var basePoint = Vector3.up * (tier * 32);
                body.Ring(0, basePoint + Vector3.up * 2.5f, 7.15f, 0, 4.65f, sides: 32);
                body.Ring(paint, basePoint + Vector3.up * 2.5f, 7.45f, 6.98f, 2.65f, sides: 32);
                for (int edge = 0; edge < 2; edge++)
                    body.Ring(3, basePoint + Vector3.up * (.65f + 3.7f * edge), 7.85f, 6.97f, .64f, sides: 32);
                for (int band = 0; band <= tier; band++)
                    body.Ring(6, basePoint + Vector3.up * (2.5f + (band - tier * .5f) * .62f),
                        7.52f, 7.2f, .21f, sides: 32);
                for (int side = -1; side <= 1; side += 2)
                {
                    var pipe = basePoint + Vector3.right * (side * 6.15f);
                    body.Ring(2, pipe + Vector3.up * 8, 1.03f, 0, 7);
                    body.Ring(4, pipe + Vector3.up * 11.4f, 1.22f, 0, .86f);
                    body.Ring(1, pipe + Vector3.up * 23, 1.18f, 0, 4);
                    body.Ring(paint, pipe + Vector3.up * 21, 1.38f, 0, 1);
                    if (tier < Floors - 1)
                        body.Ring(3, pipe + Vector3.up * 28, .71f, 0, 8);
                }
                body.Ring(1, basePoint + Vector3.up * 24, 7.38f, 0, 1.52f, sides: 32);
                body.Ring(3, basePoint + Vector3.up * 24.7f, 7.67f, 0, .54f, sides: 32);
            }
            body.Ring(4, Vector3.up * 90, 3.6f, 0, 1.3f);
            for (int side = -1; side <= 1; side += 2)
                body.Ring(4, new Vector3(2.25f * side, 93, 0), 2.92f, 1.65f, 1.44f, Face, 24);
            return body.Finish("SpringBarrel");
        }

        // 앞뒤에 같은 톱니를 두어 탑 뒤편에서 올라오는 주자에게도 작동 방향이 보인다.
        private static Mesh Gear(int teeth, float pitch, int paint)
        {
            var shape = new ToyMould();
            for (int side = -1; side <= 1; side += 2)
            {
                var center = Vector3.forward * (side * 4.1f);
                shape.Ring(2, center * .5f, pitch * .27f, 0, 4.1f, Face, 12);
                shape.Ring(paint, center, pitch - .39f, pitch * .60f, 1.08f, Face, teeth * 2);
                for (int i = 0; i < teeth; ++i)
                {
                    var angle = Vector3.forward * (360f * i / teeth);
                    shape.Box(paint, center + Quaternion.Euler(angle) * Vector3.up * pitch,
                        new Vector3(.8f, 1.06f, 1), angle);
                }
                for (int i = 0; i < 5; ++i)
                {
                    var angle = Vector3.forward * (72 * i);
                    shape.Box(paint, center + Quaternion.Euler(angle) * Vector3.up * (pitch * .42f),
                        new Vector3(.68f, pitch * .61f, .82f), angle);
                }
                shape.Ring(0, center, pitch * .32f, 0, 1.38f, Face);
                shape.Ring(7, center + Vector3.forward * (.8f * side), pitch * .24f, 0, .63f, Face);
                shape.Ring(6, center + Vector3.forward * (1.15f * side), .34f, 0, .17f, Face, 8);
            }
            return shape.Finish(teeth == 15 ? "DriveWheel" : "FollowerWheel");
        }

        private static Mesh Piston()
        {
            var shape = new ToyMould();
            for (int i = 0; i < Floors; ++i)
            {
                var center = Vector3.up * (i * 32 + 16);
                shape.Ring(6, center, .53f, 0, 15, sides: 12);
                shape.Ring(7, center, .92f, 0, 2.4f, sides: 12);
                shape.Ring(4, center, 1.04f, 0, .72f, sides: 12);
            }
            return shape.Finish("SteamPiston");
        }

        internal void Tick(float time, bool visible)
        {
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;
            for (int i = 0; i < Floors; i++)
            {
                // 15:10 톱니비. 서로 마주 보는 톱니가 동시에 겹치지 않게 반 칸 어긋난다.
                float angle = time * 26 + i * 24;
                driver[i].localRotation = Quaternion.AngleAxis(angle, Vector3.forward);
                follower[i].localRotation = Quaternion.AngleAxis(18 - 1.5f * angle, Vector3.forward);
            }
            var shift = new Vector3(6.15f, 2.2f * Mathf.Sin(time * 2.8f), 0);
            pistons[0].localPosition = shift;
            pistons[1].localPosition = -shift;
        }

        public void Dispose()
        {
            Object.Destroy(frame);
            Object.Destroy(large);
            Object.Destroy(small);
            Object.Destroy(rod);
        }
    }
}
