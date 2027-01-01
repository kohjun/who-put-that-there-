using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 근거리 여섯 역과 원경의 깊이를 분리한다. 모든 배경 물체는 같은 재질을 쓴다.
    // 코스가 바뀔 때만 경계를 갱신한다. 편집 모드의 드래그·미리보기에는 개입하지 않는다.
    internal sealed class CourseSkyline : System.IDisposable
    {
        private const int Count = 6;
        private readonly DistrictPanorama panorama;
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
        internal Mesh Mascot => panorama.Parade;
        internal Material Paint => material;

        private static Color32 Swatch(uint rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        internal CourseSkyline(Transform world, Shader shader, CourseTheme style)
        {
            theme = style;
            Root = Node(world, style == CourseTheme.Sky ? "SkyFoundry" : "CourseSkyline");
            var colors = style switch
            {
                CourseTheme.Sky => new uint[] { 0x233251, 0x315F95, 0x48AFD8, 0x79F0DB, 0xFFCF43, 0x9DD8F6, 0xFFF9EA, 0xFC6430 },
                CourseTheme.Candy => new uint[] { 0x743E66, 0xAF4569, 0xEE8198, 0xF4D3C6, 0x82CFC0, 0xDC9F6B, 0xFFEDE3, 0xE7865A },
                CourseTheme.Clockwork => new uint[] { 0x1F2847, 0x355386, 0x99522B, 0xE49F51, 0xFFDB65, 0x5DCAC0, 0xFFF1C9, 0xEC7548 },
                CourseTheme.Bubble => new uint[] { 0x3A417B, 0x606FC9, 0x449AD1, 0x74E2D5, 0x94D5FE, 0xC598EB, 0xFFF7F1, 0xFF827D },
                CourseTheme.Midnight => new uint[] { 0x15173A, 0x2F2963, 0x445290, 0x7372DA, 0x4BDCCA, 0xB6A2EE, 0xF8E8AF, 0xEE78A7 },
                CourseTheme.Express => new uint[] { 0x213557, 0x4C7296, 0x349AE2, 0x78DEFF, 0xFFDC42, 0xBCEDFB, 0xFBFFF0, 0xEF643D },
                _ => new uint[] { 0x332F43, 0x594D57, 0x966051, 0xCE7941, 0xFFA635, 0xFFD255, 0xFFEAA0, 0xE54129 }
            };
            palette = new Texture2D(8, 1, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "DistrictPaint" };
            palette.SetPixels32(System.Array.ConvertAll(colors, Swatch));
            palette.Apply(false, true);
            // 기본 URP 재질을 사용하는 만에만 해무를 입힌다. 사용자 셰이더와 헤드리스 환경은 원본 유지.
            if (style == CourseTheme.Bubble && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
                shader.name == "Universal Render Pipeline/Lit")
            {
                var veil = Resources.Load<Shader>("Factory/DistrictVeil");
                if (veil && veil.isSupported) shader = veil;
            }
            material = new Material(shader) { name = "DistrictEnamel", enableInstancing = true };
            material.SetTexture("_BaseMap", palette);
            material.SetFloat("_Smoothness", .32f);
            if (style != CourseTheme.Sky)
            {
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
            panorama = new DistrictPanorama(Root, style, Part);
            if (style == CourseTheme.Sky)
                panorama.Arrange(new Vector3(-18, -3, -16), new Vector3(18, 8, 133),
                    Vector3.zero, CourseProfile.Standard);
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
            var start = layout.Tiles.Find(t => t.Kind == TileKind.Start);
            var berth = panorama.Arrange(new Vector3(x0, low, z0), new Vector3(x1, high, z1),
                new Vector3(start.X, start.Height, start.Z), CourseTerrain.ProfileFor(layout));
            for (int i = 0; i < Count; i++)
            {
                int side = i % 2 == 0 ? 1 : -1;
                bool end = i >= 4;
                float t = i * .23f + (side == 1 ? .08f : .13f);
                // 결승 너머의 역은 정면에서 비켜 놓고, 첫 발판 옆의 역은 원근감을 위해 뒤로 물린다.
                float x = end ? (side == 1 ? x0 - 9 : x1 + 9)
                    : side > 0 ? x1 + 29 - i : x0 - 25 - i * 2;
                float z = end ? side > 0 ? z1 + 24 : z0 - 22 : Mathf.Lerp(z0, z1, t);
                float progress = end ? side > 0 ? 1 : 0 : t;
                if (theme == CourseTheme.Scrap) progress = 1 - progress;
                float h = Mathf.Lerp(low, high, progress);
                var station = stations[i];
                station.localPosition = panorama.ClearSight(berth.ClearSight(new Vector3(x, h - 5 + i * 7 % 11, z)));
                float yaw = end ? (side == 1 ? 180 : 0) : -side * 90;
                station.localRotation = Quaternion.Euler(0, yaw + (i * 11 % 23) - 9, 0);
                float size = .72f + i * 3 % 5 * .1f;
                station.localScale = Vector3.one * (theme == CourseTheme.Bubble ? .78f * size : size);
                homes[i] = station.localPosition;
            }
            positioned = layout;
        }

        internal void Tick(CourseLayout layout, float time, bool visible, LandmarkSignal? signal = null)
        {
            if (!Root) return;
            visible &= theme == CourseTheme.Sky || layout != null && layout.Tiles.Count > 0;
            if (Root.gameObject.activeSelf != visible) Root.gameObject.SetActive(visible);
            if (!visible)
            {
                positioned = null;
                return;
            }
            // 첫 프레임부터 코스 외곽의 비행 궤도를 쓰도록 배치를 먼저 확정한다.
            if (theme != CourseTheme.Sky && positioned != layout) Arrange(layout);
            var pulse = signal ?? LandmarkSignal.Ambient(time);
            if (pulse.Networked) time = pulse.Seconds;
            panorama.Tick(time, pulse);
            if (theme == CourseTheme.Sky) return;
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
            panorama.Dispose();
            Object.Destroy(body);
            Object.Destroy(detail);
            Object.Destroy(material);
            Object.Destroy(palette);
        }
    }
}
