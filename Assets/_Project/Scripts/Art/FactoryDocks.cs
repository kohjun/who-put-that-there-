using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere
{
    // 판정용 맵은 읽기만 한다. 공장 외곽과 코스 표식에는 Collider, Rigidbody, 독립 Update가 없다.
    internal sealed partial class FactoryDocks : System.IDisposable
    {
        private const int Ink = 0, Blue = 1, Mint = 2, Gold = 3, Orange = 4, Ivory = 5, Ice = 6, Aqua = 7;
        // GameObject.layer는 비트마스크가 아니라 레이어 인덱스를 받는다.
        private static readonly int SceneryLayer = LayerMask.NameToLayer("Ignore Raycast");
        private readonly Transform port, trim;
        private readonly Mesh[] hulls = new Mesh[6];
        private readonly Mesh markings, dispatch;
        private readonly Texture2D palette;
        private readonly Material enamel, atlas;
        private readonly List<(Transform node, Vector3 rest)> islands = new List<(Transform, Vector3)>();
        private readonly List<(Transform node, Quaternion rest, Vector3 axis)> rotors =
            new List<(Transform, Quaternion, Vector3)>();

        public static FactoryDocks Create(Transform launch, Transform horizon)
        {
            var deck = launch.Find("LaunchPlaza/Deck");
            if (!deck || !deck.TryGetComponent<MeshRenderer>(out var surface) || !surface.sharedMaterial)
                return null;
            var model = Resources.Load<GameObject>("Factory/basemodule_A");
            var bridge = Resources.Load<GameObject>("Factory/tunnel_straight_A");
            var cargo = Resources.Load<GameObject>("Factory/cargo_A_stacked");
            var mill = Resources.Load<GameObject>("Factory/windturbine_tall");
            var sheet = Resources.Load<Texture2D>("Factory/spacebits_texture");
            if (!sheet || !Safe(model) || !Safe(bridge) || !Safe(cargo) || !Safe(mill)) return null;
            return new FactoryDocks(launch, horizon, surface.sharedMaterial.shader, sheet, model, bridge, cargo, mill);
        }

        private static bool Safe(GameObject source) => source && !source.GetComponentInChildren<Collider>(true) &&
            !source.GetComponentInChildren<Rigidbody>(true) && source.GetComponentInChildren<MeshRenderer>(true);

        private FactoryDocks(Transform launch, Transform horizon, Shader shader, Texture2D sheet,
            GameObject model, GameObject bridge, GameObject cargo, GameObject mill)
        {
            palette = new Texture2D(8, 1, TextureFormat.RGBA32, false)
                { name = "HarbourColours", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            palette.SetPixels32(new[]
            {
                new Color32(37, 55, 92, 255), new Color32(63, 113, 188, 255), new Color32(22, 177, 166, 255),
                new Color32(255, 199, 56, 255), new Color32(255, 123, 55, 255), new Color32(255, 244, 218, 255),
                new Color32(141, 221, 255, 255), new Color32(115, 247, 222, 255)
            });
            palette.Apply(false, true);
            enamel = Paint(StageEnamel.Select(shader), palette, .43f);
            atlas = Paint(StageEnamel.Select(shader), sheet, .32f);
            port = Node(horizon, "Harbour");
            markings = MakeTrim(launch.parent);
            trim = Draw(launch, "DeckDetails", markings);
            dispatch = DispatchLine(launch.parent);
            if (dispatch) Draw(trim, "DispatchLine", dispatch);
            Dock(23, -5, 19, 32, .87f);
            Dock(-36, -4, 43, -26, 1.03f);
            Dock(34, -3, 69, 28, 1.14f);
            Dock(-29, -5, 108, -32, .95f);
            Dock(20, -4, 133, 35, 1.17f);
            Dock(-13, -4, -27, 152, 1);

            void Dock(float x, float y, float z, float yaw, float scale)
            {
                int id = islands.Count;
                hulls[id] = MakeHull(id);
                var dock = Draw(port, "AirDock", hulls[id]);
                dock.SetLocalPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0));
                dock.localScale = Vector3.one * scale;
                islands.Add((dock, dock.localPosition));
                // 작업동과 터널은 맞닿게 놓고 맞은편 끝에는 풍력기를 둔다.
                int side = id % 2 == 0 ? 1 : -1;
                Mount(dock, model, new Vector3(-4 * side, .12f, 1), 4);
                Mount(dock, bridge, new Vector3(4 * side, 0, 1), 4);
                Mount(dock, cargo, new Vector3(CargoX(id), .12f, -4.55f), 2.1f);
                Mount(dock, cargo, new Vector3(CargoX(id) + 2.4f, .12f, -4.55f), 2.1f);
                Mount(dock, mill, new Vector3(7 * side, .12f, -3), 3.5f + id % 3 * .6f);
            }
        }

        private static Material Paint(Shader shader, Texture texture, float gloss)
        {
            var paint = new Material(shader) { name = texture.name, enableInstancing = true };
            paint.SetTexture("_BaseMap", texture);
            paint.SetFloat("_Smoothness", gloss);
            return paint;
        }

        private static Transform Node(Transform parent, string name)
        {
            var node = new GameObject(name) { layer = SceneryLayer };
            node.transform.SetParent(parent, false);
            return node.transform;
        }

        private static void Finish(MeshRenderer render, Material material)
        {
            render.gameObject.layer = SceneryLayer;
            render.sharedMaterial = material;
            render.shadowCastingMode = ShadowCastingMode.Off;
            render.lightProbeUsage = LightProbeUsage.Off;
            render.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private Transform Draw(Transform parent, string name, Mesh mesh)
        {
            var node = Node(parent, name);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            Finish(node.gameObject.AddComponent<MeshRenderer>(), enamel);
            return node;
        }

        private void Mount(Transform dock, GameObject source, Vector3 center, float size)
        {
            // FBX의 단위 보정과 피벗은 루트 대신 상위 노드에서 배치해 그대로 유지한다.
            var socket = Node(dock, source.name);
            socket.localPosition = center;
            socket.localScale = Vector3.one * size;
            var model = Object.Instantiate(source, socket, false);
            foreach (var render in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                Finish(render, atlas);
                if (!render.name.Contains("_fan")) continue;
                var blade = render.transform;
                rotors.Add((blade, blade.localRotation, blade.InverseTransformDirection(socket.forward)));
            }
        }

        public void Tick(float time, bool original)
        {
            if (!port || !trim) return;
            if (port.gameObject.activeSelf != original) port.gameObject.SetActive(original);
            if (trim.gameObject.activeSelf != original) trim.gameObject.SetActive(original);
            if (!original) return;
            for (int i = 0; i < islands.Count; ++i)
            {
                var (node, rest) = islands[i];
                if (node) node.localPosition = rest + Vector3.up * (.44f * Mathf.Sin(.53f * time + i * 2));
            }
            for (int i = 0; i < rotors.Count; ++i)
            {
                var (node, rest, axis) = rotors[i];
                if (node) node.localRotation = rest * Quaternion.AngleAxis(time * (17 + i), axis);
            }
        }

        public void Dispose()
        {
            if (port) Object.Destroy(port.gameObject);
            if (trim) Object.Destroy(trim.gameObject);
            foreach (var hull in hulls) Object.Destroy(hull);
            Object.Destroy(markings);
            if (dispatch) Object.Destroy(dispatch);
            Object.Destroy(palette);
            Object.Destroy(enamel);
            Object.Destroy(atlas);
        }

        private static float CargoX(int id) => id % 2 == 0 ? -7 + id : 3 - id;

        // 정비소, 관측소, 보일러실. 선착장마다 원근과 풍력기 반대편의 지붕선을 다르게 만든다.
        private static Mesh MakeHull(int id)
        {
            var m = new ToyMould();
            int side = id % 2 == 0 ? 1 : -1;
            int kind = id % 3;
            int accent = kind == 0 ? Gold : kind == 1 ? Mint : Orange;
            m.Box(Ivory, new Vector3(0, -.52f, 0), new Vector3(22, 1.04f, 13), rounded: true);
            m.Bolster(accent, new Vector3(0, -1.38f, 0), new Vector3(21.4f, .89f, 12.6f));
            m.Bolster(Ink, new Vector3(0, -2.36f, 0), new Vector3(19, 1.18f, 11.3f));
            // FBX 하단의 짙은 받침과 터널 바닥의 빈 공간을 잇는 두 교각.
            var shop = new Vector3(-4 * side, 0, 1);
            // 높이 .12m인 두 받침의 끝을 -3.25m와 -3.31m에 둬 겹치는 윗면을 없앤다.
            m.Box(Blue, shop, new Vector3(9.5f, .24f, 8.5f));
            m.Box(Ink, new Vector3(CargoX(id) + 1.2f, 0, -4.55f), new Vector3(5, .24f, 2.48f));
            m.Bezel(Ink, new Vector3(7 * side, 0, -3), 1.98f, 0, .12f, sides: 12);
            int engines = kind == 0 ? 2 : kind == 1 ? 1 : 3;
            for (int i = 0; i < engines; ++i)
            {
                float x = (i - (engines - 1) * .5f) * (engines == 3 ? 6 : 10);
                float r = engines == 1 ? 4.3f : engines == 2 ? 2.92f : 2.28f;
                m.Lathe(new Vector3(x, -2.6f, 0), 12, (-r * 1.35f, 0, Aqua),
                    (-r * 1.23f, .58f*r, Aqua), (-r, .86f*r, Blue), (-.8f*r, .92f*r, accent),
                    (-.42f*r, .92f*r, Ink), (0, r, Blue));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(Mint, new Vector3(4*side + 2.68f*s, .46f, 1), new Vector3(1, .94f, 3.76f));
                for (int x = -2; x <= 2; ++x)
                    m.Box(Ice, new Vector3(x * 3.32f, -2.34f, s * 5.64f), new Vector3(2.6f, .48f, .14f));
            }

            float h = id < 3 ? 11.5f : 8.8f;
            if (kind == 0)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var foot = shop + new Vector3(5.25f*s, 0, 2.4f);
                    m.Cord(Blue, foot, foot + Vector3.up * h, 1.5f);
                    m.Cord(accent, foot + Vector3.up*(h-3), foot + new Vector3(-s*3, h, 0), .8f);
                }
                m.Bolster(accent, shop + new Vector3(0, h, 2.4f), new Vector3(14, 1.8f, 2));
                m.Cord(Ink, shop + new Vector3(0, h, 2.4f), shop + new Vector3(0, h-2.4f, 2.4f), .4f);
                m.Hoop(Orange, shop + new Vector3(0, h-2.9f, 2.4f), .67f, .24f, 12);
            }
            else if (kind == 1)
            {
                m.Lathe(shop, 16, (3, 3.5f, Blue), (4.6f, 3.5f, Blue), (h-2, 2.8f, Ink),
                    (h-1, 4.4f, Mint), (h+.8f, 4.4f, Ice), (h+1, 4.3f, Ivory),
                    (h+3, 3, Blue), (h+3.6f, 0, Blue));
                m.Cord(Ink, shop + Vector3.up*(h+3), shop + Vector3.up*(h+6), .4f);
                m.Oval(Gold, shop + Vector3.up*(h+6), Vector3.one*.95f);
            }
            else for (int s = -1; s <= 1; s += 2)
            {
                float top = h + 2*s;
                m.Lathe(shop + Vector3.right*(s*2.2f), 12, (3, 1.88f, Blue), (top-2, 1.28f, Mint),
                    (top-1, 1.61f, Ivory), (top, 1.7f, Orange), (top+.1f, 1, Gold), (top-2, 0, Ink));
            }
            return m.Finish("FloatingDrydock_" + id);
        }

        // 점프 구간에서는 비행 엔진의 빛, 넓은 구역에서는 대형 실린더와 버팀대를 볼 수 있다.
        // 원래 충돌 상판 안쪽에만 매달고 이웃 발판 간격은 그대로 비워 둔다.
        private static void Engine(ToyMould m, Vector3 center, Vector3 size)
        {
            float radius = Mathf.Min(size.x, size.z) * .29f;
            var point = center + Vector3.down * 1.54f;
            m.Ring(Ink, point, radius, 0, .88f, sides: 10);
            m.Ring(Orange, point + Vector3.down * .45f, radius * .94f, 0, .33f, sides: 10);
            m.Ring(Blue, point + Vector3.down * .84f, radius * .79f, 0, .56f, sides: 10);
            m.Ring(Aqua, point + Vector3.down * 1.2f, radius * .65f, radius * .48f, .25f, sides: 10);
            if (radius < 1.5f) return;
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var outer = center + new Vector3(x * size.x * .39f, -1.1f, z * size.z * .39f);
                m.Spar(Mint, outer, point + new Vector3(x * radius * .38f, -.9f, z * radius * .38f), .49f);
                m.Box(Gold, outer, new Vector3(.9f, .89f, .9f));
            }
        }

        // 상판과 점프 표시는 가리지 않고 양쪽 가장자리·하단 범퍼에만 진행 유도등을 묶어 그린다.
        private static Mesh MakeTrim(Transform course)
        {
            var m = new ToyMould();
            foreach (var box in course.GetComponentsInChildren<BoxCollider>(true))
            {
                var deck = box.transform;
                if (deck.name != "Deck" || !deck.parent.Find("Bumper") || !deck.parent.Find("Chassis") ||
                    deck.parent.rotation != course.rotation || deck.localRotation != Quaternion.identity) continue;
                var center = course.InverseTransformPoint(deck.parent.position);
                var size = deck.localScale;
                if (!Mathf.Approximately(size.y, .68f) || size.x < 2 || size.z < 3) continue;
                Engine(m, center, size);
                if (deck.parent.name == "LaunchPlaza" && size.x >= 12 && size.z >= 8)
                {
                    // 기존 출발 차선 사이에만 체커를 넣고 점프선과 화살표는 비운다.
                    for (int i = 0; i < 20; ++i)
                    for (int j = 0; j < 2; ++j)
                        m.Box((i + j) % 2 == 0 ? Ink : Ivory, center + new Vector3((i - 9.5f) * .51f,
                            .002f, 1.44f + j * .51f), new Vector3(.51f, .011f, .51f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Box(Orange, center + new Vector3(0, .002f, 1.695f + .57f * s),
                            new Vector3(10.2f, .011f, .115f));
                        for (int arm = -1; arm <= 1; arm += 2)
                            m.Box(Mint, center + new Vector3(s * 3.51f + arm * .55f, .003f, -1.5f),
                                new Vector3(1.09f, .012f, .26f), new Vector3(0, arm * 31, 0));
                    }
                }
                int count = Mathf.Clamp(Mathf.RoundToInt(size.z / 3), 2, 5);
                float step = (size.z - 1.5f) / count;
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * size.x * .5f;
                    for (int j = 0; j < count; ++j)
                    {
                        float z = (j - count * .5f + .5f) * step;
                        m.Box(Ink, center + new Vector3(x - s * .23f, .002f, z), new Vector3(.16f, .008f, step * .75f));
                        m.Box(Aqua, center + new Vector3(x - s * .23f, .007f, z), new Vector3(.098f, .006f, step * .58f));
                        m.Box(Ink, center + new Vector3(x, -.41f, z), new Vector3(.055f, .28f, step * .8f));
                        m.Box(Ice, center + new Vector3(x + s * .03f, -.41f, z), new Vector3(.035f, .13f, step * .64f));
                    }
                }
                for (int i = -1; i <= 1; ++i)
                    m.Box(Ivory, center + new Vector3(i * .49f, -.85f, -size.z * .5f + .04f),
                        new Vector3(.27f, .225f, .06f), new Vector3(0, 0, -21));
            }
            return m.Finish("EdgeLights");
        }
    }
}
