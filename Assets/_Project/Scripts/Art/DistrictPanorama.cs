using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 조형물 12개 중 한 자리는 코스 고유 기념물에 배정한다. 비행선 경로는 항상 경계 밖에 둔다.
    internal sealed class DistrictPanorama : System.IDisposable
    {
        private readonly Mesh city, basin, landmark, courier;
        private readonly DistrictSea sea;
        private readonly ScenicWorks works;
        private readonly CourseTheme theme;
        private readonly MeshFilter front;
        private CourseProfile profile;
        private Mesh signature, parade;
        private readonly MeshFilter floatModel;
        internal Mesh Parade => parade;
        private LandmarkMotion floatMotion;
        private ParadeBerth airspace;
        internal Vector3 ClearSight(Vector3 p) => works.ClearSight(airspace.ClearSight(p));
        private LandmarkMotion motion;
        private readonly bool liquid;
        private readonly Transform[] blocks = new Transform[4], clouds = new Transform[2],
            monuments = new Transform[3], airships = new Transform[3];
        private readonly Vector3[] lanes = new Vector3[3];

        internal DistrictPanorama(Transform root, CourseTheme theme, System.Func<Transform, Mesh, Transform> part)
        {
            this.theme = theme;
            city = PanoramaModels.City(theme);
            basin = PanoramaModels.Basin(theme);
            landmark = PanoramaModels.Monument(theme);
            courier = PanoramaModels.Courier();
            void Add(Transform[] group, Mesh mesh)
            {
                for (int i = 0; i < group.Length; ++i) group[i] = part(root, mesh);
            }
            Add(blocks, city);
            Add(clouds, basin);
            Add(monuments, landmark);
            front = monuments[1].GetComponent<MeshFilter>();
            front.name = "CourseLandmark";
            Add(airships, courier);
            floatModel = airships[1].GetComponent<MeshFilter>();
            floatModel.name = "SkyParade";
            liquid = theme == CourseTheme.Bubble || theme == CourseTheme.Scrap;
            sea = DistrictSea.Create(root, theme, part);
            works = new ScenicWorks(root, theme, part);
            Quality(VisualBudget.Economy);
            VisualBudget.Changed += Quality;
        }

        private void Quality(bool economy)
        {
            sea?.Quality(economy);
            works.Quality(economy);
            if (blocks[3]) blocks[3].gameObject.SetActive(!economy);
            foreach (var cloud in clouds)
                if (cloud) cloud.gameObject.SetActive(!economy || sea == null);
            for (int i = 0; i < airships.Length; ++i)
                if (airships[i]) airships[i].gameObject.SetActive(!economy || i == 1);
        }

        internal LandmarkBerth Arrange(Vector3 min, Vector3 max, Vector3 start, CourseProfile style)
        {
            if (!signature || profile != style)
            {
                profile = style;
                motion = new LandmarkMotion();
                var replacement = LandmarkMesh.Create(theme, profile, motion);
                motion.Bind(replacement);
                front.sharedMesh = replacement;
                if (signature) Object.Destroy(signature);
                signature = replacement;

                floatMotion = new LandmarkMotion();
                var next = SkyParade.Model(theme, profile, floatMotion);
                floatMotion.Bind(next, true);
                floatModel.sharedMesh = next;
                if (parade) Object.Destroy(parade);
                parade = next;
            }
            var berth = new LandmarkBerth(theme, style, min, max, start, signature.bounds);
            airspace = new ParadeBerth(min, max, start, berth.Left, parade.bounds, theme, profile);
            sea?.Arrange(min, max);
            works.Arrange(min, max, start, style, berth);
            var center = (min + max) * .5f;
            var size = max - min;
            for (int i = 0; i < 4; ++i)
            {
                int s = i % 2 == 0 ? 1 : -1;
                bool end = i >= 2;
                // 주행 높이에서 결승 아치 너머로 하늘이 보이게 시가지의 지붕선을 내린다.
                float distance = 82 + i * 5;
                var p = end ? new Vector3(center.x, 0, center.z + s * (size.z * .5f + distance))
                    : new Vector3(center.x + s * (size.x * .5f + distance), 0, center.z);
                p.y = min.y + size.y * ((i * 3 % 4) * .25f) - (end ? 19 : 15);
                if (theme == CourseTheme.Bubble) p.y -= 5;
                // 상승 코스에서 옆 건물이 위층을 향한 시야를 채우지 않도록 도시는 아래쪽에 모은다.
                else if (style == CourseProfile.Ascent) p.y -= size.y * .24f;
                else if (end) p.y -= 4;
                blocks[i].localPosition = p;
                blocks[i].localRotation = Quaternion.Euler(0, end ? s == 1 ? 180 : 0 : -90 * s, 0);
                blocks[i].localScale = new Vector3(((end ? size.x : size.z) + 154) / 180, .82f + .18f * i + size.y / 175, 1);
            }
            for (int i = 0; i < 2; i++)
            {
                float half = (size.z + 90) * .25f;
                clouds[i].localPosition = new Vector3(center.x, min.y - 32 - (liquid ? 0 : i * 7), center.z + (i == 0 ? -half : half));
                clouds[i].localRotation = Quaternion.Euler(0, i * 180, 0);
                clouds[i].localScale = new Vector3((size.x + 108) / 120, 1, half / 36);
            }
            for (int i = 0; i < 3; i++)
            {
                // 기존 상징물은 반대편과 결승 너머에 남긴다.
                if (i == 1)
                {
                    monuments[i].SetLocalPositionAndRotation(berth.Position, berth.Rotation);
                    monuments[i].localScale = Vector3.one * berth.Scale;
                }
                else
                {
                    var p = i == 2 ? new Vector3(berth.Left ? max.x + 16 : min.x - 16, max.y + 5, max.z + 56) :
                        berth.Left ? new Vector3(max.x + 39, center.y + 4, Mathf.Lerp(min.z, max.z, .53f)) :
                        new Vector3(min.x - 41, center.y + 4, Mathf.Lerp(min.z, max.z, .33f));
                    monuments[i].localPosition = ClearSight(p);
                    monuments[i].localRotation = Quaternion.Euler(0, i == 2 ? 193 : berth.Left ? -64 : 116, 0);
                    monuments[i].localScale = Vector3.one * (i == 0 ? 1.08f : 1.24f);
                }
                // 좌우 큰 건물보다 안쪽의 비행로를 쓴다. 맵 폭을 넘지 않는 중심 궤도와 분리한다.
                if (i != 1)
                    lanes[i] = i == 0 ? new Vector3(min.x - 25, min.y + 20, center.z) :
                        new Vector3(center.x, max.y + 20, min.z - 30);
                // 비행선은 복어와 겹치지 않게 상공 뒤편을 지난다. 정면의 퍼레이드 궤도는 유지한다.
                if (i == 0 && theme == CourseTheme.Bubble) lanes[i] += new Vector3(-8, 6, 7);
                airships[i].localScale = Vector3.one * (i == 1 ? airspace.Scale : 1.1f + i * .32f);
            }
            return berth;
        }

        internal void Tick(float time, in LandmarkSignal signal)
        {
            motion?.Pose(signal, VisualBudget.Economy);
            floatMotion?.Pose(signal, VisualBudget.Economy);
            airspace.Present(airships[1], signal);
            works.Tick(signal);
            if (VisualBudget.Economy) return;
            if (signal.Networked) time = signal.Seconds;
            for (int i = 0; i < airships.Length; i += 2)
            {
                float phase = time * .082f + i * 2.3f;
                float turn = Mathf.Cos(phase), along = Mathf.Sin(phase);
                float x = turn * 3, z = along * 33, h = 1.65f * Mathf.Sin(phase * 3);
                airships[i].localPosition = lanes[i] + (i == 2 ? new Vector3(z, h, -x) : new Vector3(x, h, z));
                float yaw = Mathf.Atan2(-3 * along, 33 * turn) * Mathf.Rad2Deg;
                airships[i].localRotation = Quaternion.Euler(-h, yaw + (i == 2 ? 90 : 0), along * 7);
            }
        }

        public void Dispose()
        {
            VisualBudget.Changed -= Quality;
            sea?.Dispose();
            works.Dispose();
            Object.Destroy(city);
            Object.Destroy(basin);
            Object.Destroy(landmark);
            Object.Destroy(signature);
            Object.Destroy(parade);
            Object.Destroy(courier);
        }
    }
}
