using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 주행로 양옆에서 작동하는 장난감 가게. 지형과 본체, 작동부를 나누고 좌우가 메시를 공유한다.
    internal sealed class ScenicWorks : System.IDisposable
    {
        internal enum Drive { Windmill, Dial, Shuttle, Swing, Bellows, Planet, Lift }
        private readonly Transform[] stands = new Transform[2], mobiles = new Transform[2], terraces = new Transform[2];
        private readonly CourseTheme theme;
        private readonly System.Func<Transform, Mesh, Transform> part;
        private readonly Transform root;
        private Drive drive;
        private CourseProfile profile;
        private Mesh body, detail, ground;
        private float reach, shaft;
        private Vector3 eye;

        internal ScenicWorks(Transform root, CourseTheme theme, System.Func<Transform, Mesh, Transform> part)
        {
            this.root = root;
            this.theme = theme;
            this.part = part;
        }

        private static Vector3 Envelope(Bounds bounds) => new Vector3(
            Mathf.Abs(bounds.center.x), Mathf.Abs(bounds.center.y), Mathf.Abs(bounds.center.z)) + bounds.extents;

        private void Rebuild(CourseProfile style)
        {
            var shop = new ToyMould();
            var machine = new ToyMould();
            var village = new ToyMould();
            ScenicTerraces.Make(theme, style, village);
            drive = ScenicModels.Make(theme, style, shop, machine);
            profile = style;
            // 아이스크림, 굴뚝, 발광 코일의 깊이까지 축을 내밀어 회전 부품이 파묻히지 않게 한다.
            shaft = (theme, style) switch
            {
                (CourseTheme.Candy, CourseProfile.Standard) => 5.9f,
                (CourseTheme.Sky, _) => 5.1f,
                (CourseTheme.Scrap, CourseProfile.Descent) => 5.9f,
                _ => 3.5f
            };
            if (body) Object.Destroy(body);
            if (detail) Object.Destroy(detail);
            if (ground) Object.Destroy(ground);
            ground = village.Finish("WorkshopTerrace");
            body = shop.Finish("WorkshopStand");
            detail = machine.Finish("WorkshopMobile");
            // 수직 변위를 제외하고 모든 회전과 수평 왕복까지 포함한 반경이다.
            var fixedSize = Vector3.Max(Envelope(body.bounds), Envelope(ground.bounds));
            var mobileSize = Envelope(detail.bounds);
            float travel = drive == Drive.Shuttle ? 4.4f : 0;
            reach = Mathf.Max(new Vector2(fixedSize.x, fixedSize.z).magnitude,
                mobileSize.magnitude + travel + shaft);
            for (int i = 0; i < stands.Length; ++i)
            {
                if (!stands[i])
                {
                    stands[i] = part(root, body);
                    terraces[i] = part(root, ground);
                    mobiles[i] = part(stands[i], detail);
                }
                else
                {
                    terraces[i].GetComponent<MeshFilter>().sharedMesh = ground;
                    stands[i].GetComponent<MeshFilter>().sharedMesh = body;
                    mobiles[i].GetComponent<MeshFilter>().sharedMesh = detail;
                }
            }
            Quality(VisualBudget.Economy);
        }

        internal void Quality(bool economy)
        {
            // 절약 모드는 기존 도시와 기념물을 남겨 두고 양쪽 공방과 마을만 생략한다.
            foreach (var terrace in terraces)
                if (terrace && terrace.gameObject.activeSelf == economy) terrace.gameObject.SetActive(!economy);
            foreach (var stand in stands)
                if (stand && stand.gameObject.activeSelf == economy) stand.gameObject.SetActive(!economy);
        }

        internal void Arrange(Vector3 low, Vector3 high, Vector3 start, CourseProfile style, in LandmarkBerth berth)
        {
            if (!body || style != profile) Rebuild(style);
            eye = start + new Vector3(0, 3, -5);
            for (int i = 0; i < 2; ++i)
            {
                // 기념물 쪽은 출발선에서 한 칸 더 깊이 두어 두 실루엣이 떨어져 보이게 한다.
                int side = (i == 0) == berth.Left ? -1 : 1;
                float bearing = i == 0 ? .907f : .863f;
                float slope = i == 0 ? -.123f : -.087f;
                float projected = i == 0 ? .0142f : .0184f;
                float edge = side > 0 ? high.x - eye.x : eye.x - low.x;
                float depth = Mathf.Max(i == 0 ? 73 : 45, (edge + 10) / Mathf.Max(.1f, bearing - reach * projected));
                // 지형이 아주 넓게 편집된 경우엔 결승선 바깥으로 우회한다.
                depth = Mathf.Min(depth, Mathf.Max(45, (high.z + 10 - eye.z) / Mathf.Max(.1f, 1 - reach * projected)));
                // 코스가 넓어져도 기념물 쪽의 탑과 다리는 기념물 뒤로 물린다.
                if (i == 0)
                    depth = Mathf.Max(depth, (berth.Position.z - eye.z + 10) / (1 - reach * projected));
                bool liquid = theme is CourseTheme.Bubble or CourseTheme.Scrap;
                float scale = Mathf.Min(liquid ? 1.45f : 2.4f, depth * projected);
                // 바다나 용암 아래로 교량 상판이 잠기지 않아야 한다.
                float height = Mathf.Max(slope * depth, low.y - eye.y - DistrictSea.Drop(theme) + scale * 10);
                var station = stands[i];
                station.localPosition = eye + new Vector3(bearing * side * depth, height, depth);
                station.localRotation = Quaternion.LookRotation(new Vector3(-side * bearing, 0, -1)) *
                    Quaternion.Euler(0, side * (i == 0 ? 15 : -12), 0);
                station.localScale = Vector3.one * scale;
                terraces[i].SetLocalPositionAndRotation(station.localPosition, station.localRotation);
                terraces[i].localScale = station.localScale;
            }
        }

        internal Vector3 ClearSight(Vector3 p)
        {
            float z = p.z - eye.z;
            if (z <= 0) return p;
            foreach (var station in stands)
            {
                var home = station.localPosition - eye;
                float side = Mathf.Sign(home.x);
                float offset = (p.x - eye.x) * side;
                float radius = station.localScale.x * reach;
                if (offset < 0 || z > home.z + radius + 10) continue;
                // 이미 있던 근거리 역이 작업장 정면을 덮지 않게 옆으로 옮긴다.
                float edge = (Mathf.Abs(home.x) + radius * .74f) * Mathf.Min(z / home.z, 1) + 10;
                p.x += side * Mathf.Max(0, edge - offset);
            }
            return p;
        }

        internal void Tick(in LandmarkSignal signal)
        {
            if (VisualBudget.Economy || !body) return;
            for (int i = 0; i < 2; i++)
            {
                // 주자 수나 로컬 FPS에 좌우되지 않게 이전 프레임에 더하지 않고 매번 축 위치를 복원한다.
                float t = signal.Seconds + i * 1.35f;
                float wave = Mathf.Sin(t * 1.85f);
                float kick = signal.Cheer * 21f + signal.Impact * 13f;
                float angle = 0;
                var p = Vector3.forward * shaft;
                switch (drive)
                {
                    case Drive.Windmill: angle = -t * 44 - kick; break;
                    case Drive.Dial: angle = -t * 18 - kick; break;
                    case Drive.Planet: angle = t * 29 + kick; break;
                    case Drive.Swing: angle = wave * (16 + .65f * kick); break;
                    case Drive.Shuttle: p.x = 4.4f * Mathf.Sin(t * .93f + kick * .012f); break;
                    case Drive.Lift: p.y = 1.7f * wave + signal.Cheer * 2.2f; break;
                    case Drive.Bellows:
                        p.y = .74f * wave + signal.Cheer * 1.51f;
                        angle = wave * 5 + signal.Lean * 9;
                        break;
                }
                mobiles[i].SetLocalPositionAndRotation(p, Quaternion.AngleAxis(angle, Vector3.forward));
            }
        }

        public void Dispose()
        {
            if (body) Object.Destroy(body);
            if (detail) Object.Destroy(detail);
            if (ground) Object.Destroy(ground);
        }
    }
}
