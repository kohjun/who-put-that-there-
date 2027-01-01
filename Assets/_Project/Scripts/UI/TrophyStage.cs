using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 정산에 배정된 7초를 재생 위치로 쓴다. 화면을 건너뛰어도 호스트의 시계는 그대로 간다.
    internal static class AwardShow
    {
        internal const float Rise = 1.62f;
        internal static bool Plays(RoomState state, int round, int rounds, bool dismissed) =>
            !dismissed && state == RoomState.RoundResult && round == rounds && round > 0;

        internal static float Age(double remaining) =>
            Mathf.Clamp((float)(RoomSession.ResultsDuration - remaining), 0, (float)RoomSession.ResultsDuration);

        internal static float Lift(int rank, float age)
        {
            float delay = rank == 0 ? 1.02f : rank == 1 ? .55f : .1f;
            float u = Mathf.Clamp01((age - delay) / .73f);
            // 피스톤이 정지 위치를 약간 넘은 뒤 내려앉는다.
            float v = u - 1;
            return 1 + 2.24f * v * v * v + 1.24f * v * v;
        }

        // 1280×720 무대에서 1m = 100px. 명패와 받침은 같은 좌표에서 움직인다.
        internal static Vector3 Position(int rank, int count, float age)
        {
            float x = rank == 0 ? 0 : rank == 1 ? -3.43f : 3.43f;
            if (count == 2) x = rank == 0 ? 1.85f : -1.85f;
            float y = rank == 0 ? -.86f : rank == 1 ? -1.38f : -1.78f;
            return new Vector3(x, Mathf.LerpUnclamped(-6.6f, y, Lift(rank, age)), rank == 0 ? 5 : 5.72f);
        }

        internal static Rect Plate(Vector3 position, float w, float h) =>
            new Rect(w * .5f + position.x * 100 - 142, h * .5f - position.y * 100 + 20, 284, 80);
    }

    // 무대를 기준으로 승강대를 따라 올라갔다가 우승컵이 들어올 때 뒤로 물러난다.
    // 네트워크의 정산 시각만 사용해 늦게 도착해도 같은 구도로 진입한다.
    internal readonly struct AwardCamera
    {
        internal readonly Quaternion Rotation;
        internal readonly Vector3 Position;
        internal readonly float Zoom, Age;

        internal AwardCamera(float age)
        {
            Age = age;
            float lift = Mathf.SmoothStep(0, 1, age / 1.85f);
            float wide = Mathf.SmoothStep(0, 1, (age - 1.7f) / 1.02f);
            float turn = Mathf.SmoothStep(0, 1, (age - 2f) / 4.8f);
            Rotation = Quaternion.Euler(4 * (1 - lift), 8 - 13 * lift + 9 * turn, 0);
            var aim = new Vector3(.45f * (1 - lift), -1.55f * (1 - lift), 5.4f);
            Position = aim - Rotation * Vector3.forward * aim.z;
            Zoom = 1.14f - .14f * lift - .04f * wide + .018f * turn;
        }

        // 카메라의 직교 투영과 같은 좌표계로 바꿔 명패가 받침에서 벗어나지 않게 한다.
        internal Rect Plate(Vector3 point, float w, float h) =>
            AwardShow.Plate((Quaternion.Inverse(Rotation) * (point - Position)) * Zoom, w, h);
    }

    // 배경의 대형 태엽, 손잡이 달린 우승컵과 세 단의 승강대는 시상식 안에서만 존재한다.
    internal sealed class TrophyStage : System.IDisposable
    {
        private readonly Transform root, cup, clock;
        private readonly Transform[] drums = new Transform[3];
        private readonly Texture2D palette;
        private readonly Material enamel, gilt;
        private readonly Mesh[] models = new Mesh[6];
        private readonly RenderTexture screen;
        internal RenderTexture Screen => screen;
        private static readonly Vector3 Face = new Vector3(90, 0, 0);

        internal TrophyStage(Transform stage)
        {
            screen = DisplaySamples.Create(1280, 720, "TrophyTheatre");
            screen.Create();
            root = new GameObject("TrophyTheatre").transform;
            root.SetParent(stage, false);
            palette = new Texture2D(8, 1, TextureFormat.RGBA32, false)
                { name = "MedalPalette", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            palette.SetPixels32(new Color32[]
            {
                new(17, 41, 78, 255), new(255, 179, 18, 255), new(255, 228, 95, 255), new(255, 119, 54, 255),
                new(226, 250, 255, 255), new(41, 206, 187, 255), new(39, 122, 198, 255), new(255, 85, 98, 255)
            });
            palette.Apply(false, true);
            enamel = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "TrophyEnamel" };
            enamel.SetTexture("_BaseMap", palette);
            enamel.SetFloat("_Smoothness", .36f);
            gilt = new Material(enamel) { name = "TrophyGold" };
            gilt.SetFloat("_Metallic", .23f);
            gilt.SetFloat("_Smoothness", .66f);
            for (int i = 0; i < 3; i++) drums[i] = Part(i, Drum(i));
            cup = Part(3, Cup());
            clock = Part(4, Cogs());
            Part(5, Scenery());
        }

        private Transform Part(int id, Mesh mesh)
        {
            models[id] = mesh;
            var part = new GameObject(mesh.name) { layer = 2 };
            part.transform.SetParent(root, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var paint = part.AddComponent<MeshRenderer>();
            paint.sharedMaterial = id == 3 ? gilt : enamel;
            paint.shadowCastingMode = ShadowCastingMode.Off;
            paint.receiveShadows = false;
            return part.transform;
        }

        // 트로피의 앞면에는 두 개의 고리로 만든 태엽을 새긴다.
        internal static Mesh Cup()
        {
            var m = new ToyMould();
            for (int side = -1; side <= 1; side += 2)
            {
                m.Ring(1, new Vector3(side * .47f, .16f, .03f), .295f, .205f, .117f, Face, 32);
                m.Bezel(2, new Vector3(side * .47f, .16f, -.028f), .295f, .223f, .044f, -Face, 32);
            }
            m.Ring(0, Vector3.down * .56f, .398f, 0, .143f, sides: 32);
            m.Ring(1, Vector3.down * .589f, .402f, .38f, .018f, sides: 32);
            m.Bezel(2, Vector3.down * .49f, .377f, 0, .055f, sides: 32);
            m.Bezel(1, Vector3.down * .436f, .27f, 0, .066f, sides: 32);
            m.Ring(1, Vector3.down * .32f, .13f, 0, .34f);
            m.Oval(3, Vector3.down * .17f, new Vector3(.26f, .13f, .26f), 28);
            m.Oval(1, Vector3.up * .24f, new Vector3(.506f, .46f, .506f), 40, 14);
            m.Ring(1, Vector3.up * .4f, .505f, 0, .311f, sides: 40);
            m.Ring(2, Vector3.up * .557f, .558f, 0, .10f, sides: 40);
            m.Ring(1, Vector3.up * .543f, .559f, .52f, .022f, sides: 40);
            m.Bezel(2, Vector3.up * .606f, .558f, .477f, .033f, sides: 40);
            m.Ring(3, Vector3.up * .612f, .481f, 0, .02f, sides: 40);
            m.Ring(2, new Vector3(0, .2f, -.49f), .269f, 0, .065f, Face, 32);
            m.Bezel(1, new Vector3(0, .2f, -.52f), .267f, .221f, .044f, -Face, 32);
            m.Ring(0, new Vector3(0, .2f, -.53f), .231f, 0, .04f, Face, 32);
            for (int s = -1; s <= 1; s += 2)
                m.Ring(2, new Vector3(s * .081f, .23f, -.555f), .091f, .055f, .036f, Face, 16);
            m.Box(2, new Vector3(0, .142f, -.56f), new Vector3(.044f, .144f, .04f));
            return m.Finish("TwinKeyCup");
        }

        private static Mesh Drum(int rank)
        {
            var m = new ToyMould();
            int hue = rank == 0 ? 1 : rank == 1 ? 4 : 3;
            m.Ring(0, Vector3.down * 1.87f, 1.52f, 0, 3.42f, sides: 48);
            m.Ring(hue, Vector3.down * .118f, 1.58f, 0, .16f, sides: 48);
            m.Ring(4, Vector3.down * .052f, 1.53f, 0, .064f, sides: 48);
            // 명패 아래의 승강대는 피스톤과 베어링이 맞물리는 구조로 만든다.
            m.Bezel(hue, Vector3.down * 1.14f, 1.55f, 1.5f, .095f, sides: 48);
            m.Ring(hue, Vector3.down * 1.21f, 1.55f, 1.5f, .14f, sides: 48);
            for (int i = 0; i < 16; ++i)
            {
                var angle = new Vector3(0, i * 22.5f, 0);
                var at = Quaternion.Euler(angle) * new Vector3(0, -2.35f, 1.51f);
                m.Box(6, at, new Vector3(.133f, 2.15f, .077f), angle);
                m.Box(hue, at + Vector3.up * .964f, new Vector3(.184f, .155f, .121f), angle, true);
            }
            return m.Finish("Lift" + rank);
        }

        private static Mesh Cogs()
        {
            var m = new ToyMould();
            m.Ring(6, Vector3.zero, 2.9f, 0, .32f, Face, 64);
            m.Ring(4, Vector3.back * .16f, 2.89f, 2.79f, .1f, Face, 64);
            m.Bezel(5, Vector3.back * .154f, 2.69f, 2.34f, .094f, -Face, 64);
            // 넓은 숫자판의 안쪽 턱과 바깥쪽 볼트만 돌려 우승자 주변은 비워 둔다.
            m.Bezel(6, Vector3.back * .152f, 2.32f, 2.14f, .14f, -Face, 64);
            for (int i = 0; i < 24; i++)
            {
                var angles = new Vector3(0, 0, i * 15f);
                var radial = Quaternion.Euler(angles) * Vector3.up;
                m.Box(6, radial * 3, new Vector3(.45f, .4f, .3f), angles, true);
                m.Box(4, radial * 2.52f + Vector3.back * .251f, new Vector3(.067f, i % 3 == 0 ? .28f : .145f, .055f), angles);
                if (i % 3 == 0)
                    m.Bezel(4, radial * 3 + Vector3.back * .145f, .088f, 0, .045f, -Face, 12);
            }
            return m.Finish("PodiumGear");
        }

        private static Mesh Scenery()
        {
            var m = new ToyMould();
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = s * (4 + .95f * i), y = i == 1 ? -.6f : -1.1f;
                    m.Ring(6, new Vector3(x,y - 2,11), .58f, 0, 4);
                    m.Ring(4, new Vector3(x,y,11), .65f, 0, .15f);
                    m.Ring(5, new Vector3(x,y + .25f,11), .46f, 0, .52f);
                    m.Ring(4, new Vector3(x,y + .5f,11), .51f, 0, .1f);
                    m.Ring(0, new Vector3(x,y + .88f,11), .036f, 0, .84f);
                    m.Box(i == 1 ? 1 : 7, new Vector3(x + s * .22f,y + 1.13f,11), new Vector3(.46f,.28f,.062f));
                }
                for (int j = 0; j < 2; ++j)
                {
                    var p = new Vector3(s * (5.6f - 2.25f * j), 1.52f + j * 1.22f, 12);
                    m.Oval(4,p, new Vector3(1.07f,.23f,.41f), 20);
                    m.Oval(4,p + Vector3.up * .23f, new Vector3(.51f,.41f,.4f), 16);
                    m.Oval(4,p + new Vector3(-.55f,.13f,0), new Vector3(.35f,.26f,.4f), 12);
                }
            }
            return m.Finish("FloatWorks");
        }

        internal void Pose(int count, float age)
        {
            for (int i = 0; i < 3; ++i)
            {
                if (drums[i].gameObject.activeSelf != (i < count)) drums[i].gameObject.SetActive(i < count);
                drums[i].localPosition = AwardShow.Position(i, count, age);
            }
            float x = AwardShow.Position(0, count, age).x;
            clock.localPosition = new Vector3(x, .19f, 9);
            clock.localRotation = Quaternion.Euler(0,0,age * 10);
            float u = Mathf.SmoothStep(0, 1, (age - AwardShow.Rise) / 1.16f);
            cup.localPosition = new Vector3(x, Mathf.Lerp(4.62f, 2.55f, u) + .055f * Mathf.Sin(age * 4), 4.77f);
            cup.localRotation = Quaternion.Euler(11, 540 * (1-u) + 12 * Mathf.Sin(age * 3), 5 * Mathf.Sin(age * 4));
            cup.localScale = Vector3.one * (1.22f + .15f * Mathf.Sin(u * Mathf.PI));
        }

        public void Dispose()
        {
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
            foreach (var mesh in models) Object.Destroy(mesh);
            Object.Destroy(palette);
            Object.Destroy(enamel);
            Object.Destroy(gilt);
            screen.Release();
            Object.Destroy(screen);
        }
    }
}
