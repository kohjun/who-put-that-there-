using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // Sky Factory는 저장용 조각 대신 원본 프리팹이 기준이다. 새 지지면은 원본 발판이 그대로인
    // 경우에만 추가하고, 출발대와 함께 꺼져 사용자 코스 및 시험 주행에 남지 않게 한다.
    internal sealed class FactoryRibbons : System.IDisposable
    {
        private readonly Mesh[] lanes = new Mesh[2];
        private readonly GameObject group;

        internal static CourseTile Lane(int side) =>
            CourseTile.At(TileKind.Curve, side * 11, 15).Shaped(12, 16, side * 6, 3);

        internal static FactoryRibbons Attach(Transform course)
        {
            var launch = course.Find("01_Launch");
            var start = course.Find("01_Launch/LaunchPlaza");
            var sorter = course.Find("02_Sorter/SortingPlaza");
            if (!launch || !start || !sorter || launch.Find("FactoryRibbons") ||
                launch.localPosition != Vector3.zero || launch.localRotation != Quaternion.identity ||
                launch.localScale != Vector3.one || !DefaultDeck(start, 0, 20, 14) || !DefaultDeck(sorter, 30, 30, 12))
                return null;
            Material Paint(Transform root, string part)
            {
                var node = root.Find(part);
                return node && node.TryGetComponent<MeshRenderer>(out var mesh) ? mesh.sharedMaterial : null;
            }
            var orange = Paint(start, "Bumper");
            var mint = Paint(sorter, "Bumper");
            var frame = Paint(start, "Chassis");
            var white = Paint(launch, "FirstHop/Deck");
            if (!orange || !mint || !frame || !white) return null;
            return new FactoryRibbons(launch, orange, mint, frame, white);
        }

        internal static bool DefaultDeck(Transform root, float z, float w, float d)
        {
            var deck = root.Find("Deck");
            return root.localPosition == new Vector3(0, 0, z) && root.localRotation == Quaternion.identity &&
                root.localScale == Vector3.one && deck && deck.localScale == new Vector3(w, .68f, d) &&
                deck.localPosition == new Vector3(0, -.34f, 0) && deck.localRotation == Quaternion.identity &&
                deck.TryGetComponent<BoxCollider>(out var floor) && floor.enabled && !floor.isTrigger &&
                floor.size == Vector3.one && floor.center == Vector3.zero;
        }

        private FactoryRibbons(Transform launch, Material orange, Material mint, Material frame, Material white)
        {
            group = new GameObject("FactoryRibbons");
            group.transform.SetParent(launch, false);
            for (int i = 0; i < 2; i++)
            {
                var tile = Lane(i == 0 ? -1 : 1);
                var lane = new GameObject(i == 0 ? "MintChute" : "OrangeChute");
                lane.transform.SetParent(group.transform, false);
                lane.transform.localPosition = new Vector3(tile.X, tile.Height, tile.Z);
                var mesh = lanes[i] = new CourseTileMesh().Make(tile);
                lane.AddComponent<MeshFilter>().sharedMesh = mesh;
                lane.AddComponent<MeshRenderer>().sharedMaterials = new[] { i == 0 ? mint : orange, frame, frame, white };
                lane.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }

        // 전체 도로의 바운딩 박스는 본선까지 덮는다. 실제 메시와 같은 단면 사이의
        // 폭만 예약하여 출발대 옆 빈틈에 둘 수 있는 발판은 그대로 허용한다.
        internal void Register(BuildField field)
        {
            for (int i = 0; i < lanes.Length; ++i)
            {
                var tile = Lane(i == 0 ? -1 : 1);
                var lane = group.transform.GetChild(i);
                Vector3 Edge(int row, int side)
                {
                    var p = CurvedPath.Row(tile, row, side);
                    return lane.TransformPoint(p.x, p.y, p.z);
                }
                Vector3 left = Edge(0, -1), right = Edge(0, 1);
                for (int row = 1; row <= CurvedPath.Sections; ++row)
                {
                    var min = Vector3.Min(left, right);
                    var max = Vector3.Max(left, right);
                    left = Edge(row, -1);
                    right = Edge(row, 1);
                    min = Vector3.Min(min, Vector3.Min(left, right));
                    max = Vector3.Max(max, Vector3.Max(left, right));
                    field.ReserveRibbon(i, min.x, max.x, min.z, max.z);
                }
            }
        }

        internal void SetHidden(int mask)
        {
            if (!group) return;
            bool changed = false;
            for (int i = 0; i < lanes.Length; ++i)
            {
                var lane = group.transform.GetChild(i).gameObject;
                bool visible = (mask & (1 << i)) == 0;
                if (lane.activeSelf == visible) continue;
                lane.SetActive(visible);
                changed = true;
            }
            if (changed) Physics.SyncTransforms();
        }

        public void Dispose()
        {
            if (group) Object.Destroy(group);
            foreach (var mesh in lanes) Object.Destroy(mesh);
        }
    }
}
