using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 카메라나 반사 텍스처를 추가하지 않는 지평면 한 장이다. 맵 편집·충돌에는 참여하지 않는다.
    internal sealed class DistrictSea : System.IDisposable
    {
        private const int Resolution = 128;
        private readonly Material surface;
        private readonly Mesh sheet;
        private readonly Texture2D flow;
        private readonly Transform root;
        private readonly float drop;

        internal static float Drop(CourseTheme theme) => theme is CourseTheme.Bubble or CourseTheme.Scrap ? 16 : 37;

        internal static DistrictSea Create(Transform parent, CourseTheme theme, System.Func<Transform, Mesh, Transform> part)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            var shader = Resources.Load<Shader>("Factory/DistrictSea");
            return shader && shader.isSupported ? new DistrictSea(parent, theme, part, shader) : null;
        }

        private DistrictSea(Transform parent, CourseTheme theme, System.Func<Transform, Mesh, Transform> part, Shader shader)
        {
            drop = Drop(theme);
            bool liquid = theme == CourseTheme.Bubble || theme == CourseTheme.Scrap;
            sheet = Grid();
            root = part(parent, sheet);
            flow = Curl();
            surface = new Material(shader) { name = theme + "Current" };
            surface.SetTexture("_Field", flow);
            surface.SetFloat("_Style", !liquid ? 0 : theme == CourseTheme.Bubble ? 1 : 2);
            var (deep, crest, bank) = theme switch
            {
                CourseTheme.Bubble    => (0x536DD6, 0x63C2EF, 0xFFDFEE),
                CourseTheme.Scrap     => (0x542040, 0xFF551B, 0xFFDE63),
                CourseTheme.Candy     => (0xA776C9, 0xF9B4CB, 0xFFE9DC),
                CourseTheme.Clockwork => (0x644589, 0xC47290, 0xFFCD9C),
                CourseTheme.Midnight  => (0x171439, 0x443B88, 0x9269C1),
                CourseTheme.Express   => (0x346AA9, 0x8CC0F6, 0xFFF9EF),
                _                    => (0x358EC6, 0x7CCCED, 0xDAF4FF)
            };
            static Color Paint(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            surface.SetColor("_Deep", Paint(deep));
            surface.SetColor("_Crest", Paint(crest));
            surface.SetColor("_Bank", Paint(bank));
            surface.SetVector("_Key", RenderSettings.sun ? -RenderSettings.sun.transform.forward :
                new Vector3(.52f, .8f, -.3f).normalized);
            var renderer = root.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = surface;
            renderer.receiveShadows = false;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        internal void Quality(bool economy)
        {
            if (surface) surface.SetFloat("_Economy", economy ? 1 : 0);
        }

        internal void Arrange(Vector3 min, Vector3 max)
        {
            root.localPosition = new Vector3((min.x + max.x) * .5f, min.y - drop, (min.z + max.z) * .5f);
            root.localScale = new Vector3(max.x - min.x + 480, 1, max.z - min.z + 480);
        }

        // 4,225개 꼭짓점으로 주기적인 큰 물결만 변위시킨다. 미세한 파도는 픽셀 단계에서 계산한다.
        internal static Mesh Grid()
        {
            const int sides = 64, row = sides + 1;
            var points = new Vector3[row * row];
            var faces = new int[sides * sides * 6];
            int index = 0;
            for (int z = 0; z < row; ++z)
            for (int x = 0; x < row; ++x)
            {
                int p = x + z * row;
                points[p] = new Vector3(x / (float)sides - .5f, 0, z / (float)sides - .5f);
                if (x == sides || z == sides) continue;
                faces[index++] = p;
                faces[index++] = p + row;
                faces[index++] = p + 1;
                faces[index++] = p + 1;
                faces[index++] = p + row;
                faces[index++] = p + row + 1;
            }
            var mesh = new Mesh { name = "DistrictSea", vertices = points, triangles = faces };
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1, 5, 1));
            return mesh;
        }

        // 모든 옥타브를 타일 주기로 순환시킨다. 외부 난수 상태나 텍스처 임포트 설정에 의존하지 않는다.
        private static float Hash(int x, int y, int mask)
        {
            uint n = unchecked((uint)(x & mask) * 31837u + (uint)(y & mask) * 92509u + 19271u);
            n = unchecked((n ^ (n >> 10)) * 733915627u);
            return ((n ^ (n >> 11)) & 65535) / 65535f;
        }

        private static float Field(int x, int y, int cell)
        {
            int a = x / cell, b = y / cell, mask = Resolution / cell - 1;
            float u = (x % cell) / (float)cell, v = (y % cell) / (float)cell;
            u *= u * (3 - 2 * u);
            v *= v * (3 - 2 * v);
            float back = Mathf.LerpUnclamped(Hash(a, b, mask), Hash(a + 1, b, mask), u);
            float front = Mathf.LerpUnclamped(Hash(a, b + 1, mask), Hash(a + 1, b + 1, mask), u);
            return Mathf.LerpUnclamped(back, front, v);
        }

        // 가장 가까운 두 중심점의 거리 차가 작을수록 포말/용암의 경계에 가깝다.
        private static float Cells(int x, int y)
        {
            const int side = 16, mask = Resolution / side - 1;
            float near = 10, next = 10;
            int a = x / side, b = y / side;
            for (int j = b - 1; j <= b + 1; ++j)
            for (int i = a - 1; i <= a + 1; ++i)
            {
                float dx = i + .15f + .7f * Hash(i, j, mask) - x / (float)side;
                float dy = j + .15f + .7f * Hash(j + 3, i, mask) - y / (float)side;
                float d = dx * dx + dy * dy;
                if (d < near) { next = near; near = d; }
                else if (d < next) next = d;
            }
            return Mathf.Sqrt(next) - Mathf.Sqrt(near);
        }

        internal static Color32[] Samples()
        {
            const int n = Resolution;
            var pixels = new Color32[n * n];
            var heights = new float[pixels.Length];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                heights[x + y * n] = .52f * Field(x, y, 32) + .26f * Field(x, y, 16)
                    + .15f * Field(x, y, 8) + .07f * Field(x, y, 4);

            static byte Encode(float v) => (byte)(255 * Mathf.Clamp01(v) + .5f);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int i = x + y * n;
                float dx = heights[(x + 1) % n + y * n] - heights[(x + n - 1) % n + y * n];
                float dy = heights[(i + n) % pixels.Length] - heights[(i + pixels.Length - n) % pixels.Length];
                pixels[i] = new Color32(Encode(.5f + 4 * dx), Encode(.5f + 4 * dy), Encode(heights[i]), Encode(Cells(x, y)));
            }
            return pixels;
        }

        private static Texture2D Curl()
        {
            var field = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, true, true)
                { name = "DistrictFlow", anisoLevel = 0, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            field.SetPixels32(Samples());
            field.Apply(true, true);
            return field;
        }

        public void Dispose()
        {
            Object.Destroy(sheet);
            Object.Destroy(surface);
            Object.Destroy(flow);
        }
    }
}
