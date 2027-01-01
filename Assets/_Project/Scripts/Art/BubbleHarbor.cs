using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 비눗방울 만의 출발 등부표, 구조 잠수정과 복귀로 위의 섬 공기 펌프.
    // 배치 좌표는 모두 코스 기준이다. 게임용 지형이나 저장 장치 목록에 추가하지 않는다.
    internal sealed class BubbleHarbor : System.IDisposable
    {
        private static readonly Vector3 Patrol = new(4.5f, 8.32f, 39);
        private static readonly Vector3 Beacon = new(10.8f, 7.74f, .8f);
        private static readonly Vector2Int[] Docks = { new(0, 10), new(-6, 58), new(6, 122) };
        private readonly HarborKit kit = new();
        private readonly HarborFoam foam;
        private readonly Transform[] bells = new Transform[2];
        private readonly Transform[] fans = new Transform[Docks.Length * 2];
        private readonly CourseTile[] previous = new CourseTile[CourseLayout.MaxTiles];
        private readonly Transform root, boat;
        private int count = -1;
        private bool economy;

        internal BubbleHarbor(Transform course, Shader shader)
        {
            if (!kit.Load(shader)) return;
            root = Node(course, "BubbleHarbor");
            foam = HarborFoam.Create(course, Mooring(0), Mooring(1));
            boat = Mount(root, kit.Skipper, 1.55f);
            for (int i = 0; i < bells.Length; i++) bells[i] = Mount(root, kit.Bell, 1.37f);
            for (int i = 0; i < fans.Length; i++)
            {
                var dock = Docks[i / 2];
                var pump = Mount(root, kit.Pump, .72f);
                pump.localPosition = new Vector3(dock.x + Side(i) * 3.24f, 6.76f, dock.y - 5.16f);
                fans[i] = Mount(pump, kit.Impeller, 1);
            }
        }

        private static int Side(int index) => index % 2 == 0 ? -1 : 1;
        private static Vector3 Mooring(int index) => new(Beacon.x * Side(index), Beacon.y, Beacon.z);

        private static Transform Node(Transform parent, string name)
        {
            var o = new GameObject(name) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            o.transform.SetParent(parent, false);
            return o.transform;
        }

        private Transform Mount(Transform parent, Mesh mesh, float scale)
        {
            var part = Node(parent, mesh.name);
            part.localScale = Vector3.one * scale;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = kit.Paint;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return part;
        }

        // 편집기의 회전, 크기 조절, 같은 슬롯의 교체까지 감지한다.
        private bool Changed(CourseLayout map)
        {
            if (count != map.Tiles.Count || economy != VisualBudget.Economy) return true;
            for (int i = 0; i < count; i++)
                if (!previous[i].Equals(map.Tiles[i])) return true;
            return false;
        }

        private bool Clear(Vector3 center, float radius)
        {
            for (int i = 0; i < count; i++)
            {
                var tile = previous[i];
                float x = Mathf.Max(0, Mathf.Abs(tile.X - center.x) - tile.Width * .5f);
                float z = Mathf.Max(0, Mathf.Abs(tile.Z - center.z) - tile.Depth * .5f);
                if (x * x + z * z < radius * radius) return false;
            }
            return true;
        }

        private bool Docked(Vector2Int dock)
        {
            for (int i = 0; i < count; i++)
            {
                var tile = previous[i];
                if (tile.Kind == TileKind.Plaza && tile.X == dock.x && tile.Z == dock.y &&
                    tile.Height == 8 && tile.Width == 12 && tile.Depth == 12) return true;
            }
            return false;
        }

        private void Arrange(CourseLayout map)
        {
            count = map.Tiles.Count;
            map.Tiles.CopyTo(previous);
            economy = VisualBudget.Economy;
            bool start = false;
            foreach (var tile in map.Tiles)
                if (tile.Kind == TileKind.Start && tile.X == 0 && tile.Z == -8 && tile.Height == 8 && tile.Rotation == 0)
                    start = true;
            bool bay = start && Docked(Docks[0]);
            boat.gameObject.SetActive(bay && Docked(new Vector2Int(-12, 42)) && Clear(Patrol, 5.21f));
            for (int i = 0; i < bells.Length; i++)
                bells[i].gameObject.SetActive(bay && Clear(Mooring(i), 2.48f));
            for (int i = 0; i < fans.Length; i++)
                fans[i].parent.gameObject.SetActive(start && !economy && Docked(Docks[i / 2]));
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                renderer.shadowCastingMode = economy ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }

        internal void Tick(CourseLayout map, float time, bool visible)
        {
            if (!root) return;
            visible &= map != null && map.Theme == CourseTheme.Bubble && map.Tiles.Count > 0 && map.Tiles.Count <= previous.Length;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (visible && Changed(map)) Arrange(map);
            foam?.Tick(time, visible && !economy && bells[0].gameObject.activeSelf && bells[1].gameObject.activeSelf);
            if (!visible) return;
            // 주행 중에는 방의 기준 시각만 사용한다. 관전 전환과 늦은 패킷에도 누적 회전이 없다.
            if (boat.gameObject.activeSelf)
            {
                float wave = time * 1.38f;
                boat.localPosition = Patrol + Vector3.up * (.33f * Mathf.Sin(wave));
                boat.localRotation = Quaternion.Euler(4 * Mathf.Cos(wave), 27 + 9 * Mathf.Sin(.36f * wave),
                    5 * Mathf.Sin(.72f * wave));
            }
            for (int i = 0; i < bells.Length; i++)
            {
                if (!bells[i].gameObject.activeSelf) continue;
                float wave = time * 1.77f + i * 1.9f;
                bells[i].localPosition = Mooring(i) + Vector3.up * (.16f * Mathf.Sin(wave));
                bells[i].localRotation = Quaternion.Euler(0, Side(i) * 15, 6 * Mathf.Cos(wave));
            }
            if (economy) return;
            for (int i = 0; i < fans.Length; i++)
                if (fans[i].parent.gameObject.activeSelf)
                    fans[i].localRotation = Quaternion.AngleAxis(Side(i) * (time * 122 + i * 37), Vector3.forward);
        }

        public void Dispose()
        {
            if (root)
            {
                root.gameObject.SetActive(false);
                Object.Destroy(root.gameObject);
            }
            foam?.Dispose();
            kit.Dispose();
        }
    }
}
