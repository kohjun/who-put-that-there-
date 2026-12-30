using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 실루엣 하나와 움직이는 부품 하나만 테마별로 만들고 도로 양쪽에 반복 배치한다.
    // 코스가 바뀔 때만 경계를 갱신한다. 편집 모드의 드래그·미리보기에는 개입하지 않는다.
    internal sealed class CourseSkyline : System.IDisposable
    {
        private const int Count = 12;
        private readonly Transform[] stations = new Transform[Count];
        private readonly Transform[] movers = new Transform[Count];
        private readonly Vector3[] homes = new Vector3[Count];
        private readonly Mesh body, detail;
        private readonly Material material;
        private readonly Texture2D palette;
        private readonly CourseTheme theme;
        private CourseLayout positioned;
        private ClockworkHeart heart;
        internal Transform Root { get; }

        private static Color32 Swatch(uint rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        internal CourseSkyline(Transform world, Shader shader, CourseTheme style)
        {
            theme = style;
            Root = Node(world, "CourseSkyline");
            var colors = style switch
            {
                CourseTheme.Candy => new uint[] { 0x733658, 0xCE3964, 0xFF7793, 0xFFEDC5, 0x8FE3D6, 0xEDAF62, 0xFCFCF0, 0xFF962E },
                CourseTheme.Clockwork => new uint[] { 0x1F2847, 0x355386, 0x99522B, 0xE49F51, 0xFFDB65, 0x5DCAC0, 0xFFF1C9, 0xEC7548 },
                CourseTheme.Bubble => new uint[] { 0x223E78, 0x1D7CB4, 0x16BEB2, 0x7EF4D2, 0x91E5FF, 0xC9B4FC, 0xFFFEF3, 0xFF825E },
                CourseTheme.Midnight => new uint[] { 0x15173A, 0x2F2963, 0x445290, 0x7372DA, 0x51FFF1, 0xC2ACFF, 0xFFF5BB, 0xFF5B9C },
                CourseTheme.Express => new uint[] { 0x213557, 0x4C7296, 0x349AE2, 0x78DEFF, 0xFFDC42, 0xBCEDFB, 0xFBFFF0, 0xEF643D },
                _ => new uint[] { 0x332F43, 0x594D57, 0x966051, 0xCE7941, 0xFFA635, 0xFFD255, 0xFFEAA0, 0xE54129 }
            };
            palette = new Texture2D(8, 1, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "DistrictPaint" };
            palette.SetPixels32(System.Array.ConvertAll(colors, Swatch));
            palette.Apply(false, true);
            material = new Material(shader) { name = "DistrictEnamel", enableInstancing = true };
            material.SetTexture("_BaseMap", palette);
            material.SetFloat("_Smoothness", .32f);
            var fixedPart = new ToyMould();
            var mobilePart = new ToyMould();
            DistrictModels.Fill(style, fixedPart, mobilePart);
            body = fixedPart.Finish("District");
            detail = mobilePart.Finish("Mobile");
            for (int i = 0; i < Count; ++i)
            {
                stations[i] = Part(Root, body);
                movers[i] = Part(stations[i], detail);
            }
        }

        private static Transform Node(Transform parent, string name)
        {
            var o = new GameObject(name) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            o.transform.SetParent(parent, false);
            return o.transform;
        }

        private Transform Part(Transform parent, Mesh mesh)
        {
            var part = Node(parent, mesh.name);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var render = part.gameObject.AddComponent<MeshRenderer>();
            render.sharedMaterial = material;
            render.shadowCastingMode = ShadowCastingMode.Off;
            render.lightProbeUsage = LightProbeUsage.Off;
            render.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return part;
        }

        private void Arrange(CourseLayout layout)
        {
            // 사용자가 새 조각을 붙여도 배경은 항상 실제 맵 경계보다 바깥에 유지된다.
            float x0 = float.PositiveInfinity, z0 = x0, low = x0;
            float x1 = float.NegativeInfinity, z1 = x1, high = x1;
            foreach (var t in layout.Tiles)
            {
                x0 = Mathf.Min(x0, t.X - t.Width * .5f);
                x1 = Mathf.Max(x1, t.X + t.Width * .5f);
                z0 = Mathf.Min(z0, t.Z - t.Depth * .5f);
                z1 = Mathf.Max(z1, t.Z + t.Depth * .5f);
                low = Mathf.Min(low, t.Height);
                high = Mathf.Max(high, t.Height + t.Rise);
            }
            bool tower = theme == CourseTheme.Clockwork;
            for (int i = 0; i < Count; i++)
            {
                int side = i % 2 == 0 ? 1 : -1;
                int pair = i / 2;
                bool end = pair >= 4;
                float t = pair * .28f + (side == 1 ? .16f : .04f);
                // 종점의 두 철교는 26m에 배율까지 적용하므로 좁은 맵에서도 서로 닿지 않게 한다.
                float radius = Mathf.Max((x1 - x0 + 18) * .35f, theme == CourseTheme.Express ? 17 : 11);
                float x = end ? (x0 + x1) * .5f + (pair == 4 ? -radius : radius)
                    : side > 0 ? x1 + 18 : x0 - 18;
                float z = end ? side > 0 ? z1 + 23 : z0 - 23 : Mathf.Lerp(z0, z1, t);
                float h = theme == CourseTheme.Scrap ? Mathf.Lerp(high, low, end ? side > 0 ? 1 : 0 : t)
                    : tower ? Mathf.Lerp(low, high, (i % 3) * .5f) : low;
                var station = stations[i];
                station.localPosition = new Vector3(x, h - 4 + i % 3 * 2, z);
                float yaw = end ? (side == 1 ? 180 : 0) : -side * 90;
                station.localRotation = Quaternion.Euler(0, yaw, 0);
                station.localScale = Vector3.one * (.84f + i * 7 % 5 * .09f);
                homes[i] = station.localPosition;
            }
            positioned = layout;
        }

        internal void Tick(CourseLayout layout, float time, bool visible)
        {
            if (!Root) return;
            if (Root.gameObject.activeSelf != visible) Root.gameObject.SetActive(visible);
            if (!visible) return;
            if (positioned != layout) Arrange(layout);
            if (theme == CourseTheme.Clockwork)
            {
                // 편집한 조각이 같은 목록 안에서 바뀌어도 중심에 설치된 길은 가리지 않는다.
                bool clear = ClockworkHeart.Fits(layout);
                if (clear && heart == null) heart = new ClockworkHeart(Node(Root, "ClockworkHeart"), Part);
                heart?.Tick(time, clear);
            }
            for (int i = 0; i < Count; i++)
            {
                var hand = movers[i];
                float phase = time + i * 3.1f;
                switch (theme)
                {
                    case CourseTheme.Express:
                        // 교량 끝에서 천천히 감속한 뒤 반대쪽으로 돌아온다.
                        hand.localPosition = Vector3.right * (5.6f * Mathf.Sin(time * .65f + i));
                        break;
                    case CourseTheme.Bubble:
                        hand.localPosition = new Vector3(.8f * Mathf.Sin(phase * .57f),
                            1.9f * Mathf.Sin(phase * .8f), 0);
                        break;
                    case CourseTheme.Midnight:
                        hand.localRotation = Quaternion.Euler(0, 26 * Mathf.Sin(phase), 0);
                        break;
                    default:
                        float speed = theme == CourseTheme.Clockwork ? -6 : theme == CourseTheme.Candy ? 21 : -14;
                        hand.localRotation = Quaternion.Euler(0, 0, speed * phase);
                        break;
                }
                if (theme == CourseTheme.Bubble || theme == CourseTheme.Candy)
                    stations[i].localPosition = homes[i] + Vector3.up * (.74f * Mathf.Sin(phase * .45f));
            }
        }

        public void Dispose()
        {
            if (Root)
            {
                Root.gameObject.SetActive(false);
                Object.Destroy(Root.gameObject);
            }
            heart?.Dispose();
            Object.Destroy(body);
            Object.Destroy(detail);
            Object.Destroy(material);
            Object.Destroy(palette);
        }
    }
}
