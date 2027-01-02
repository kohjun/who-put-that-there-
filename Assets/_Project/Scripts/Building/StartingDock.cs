using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 출발대 양쪽에 붙은 기계와 선체는 하나의 메시와 배경 팔레트를 공유한다.
    // 장치를 설치하거나 편집할 때는 끄고 주행을 시작할 때 빈 공간을 다시 검사한다.
    internal sealed class StartingDock : System.IDisposable
    {
        private Transform root;
        private MeshFilter holder;
        private MeshRenderer paint;
        private Mesh model;
        private CourseTheme theme;
        private CourseProfile profile;
        private CourseLayout placed;
        private int visible, mould;
        private Vector3 position;
        private Quaternion rotation;

        internal static int Sides(CourseLayout layout, out CourseTile gate, float offset = 0)
        {
            gate = default;
            if (layout == null) return 0;
            foreach (var t in layout.Tiles)
                if (t.Kind == TileKind.Start) { gate = t; break; }
            if (gate.Kind != TileKind.Start) return 0;
            int mask = 3;
            foreach (var t in layout.Tiles)
            {
                if (t.Kind == TileKind.Start || t.Height - t.Underhang > gate.Height + 9 ||
                    t.Height + t.Rise + t.BarrierHeight < gate.Height - (t.IsProp || t.IsKinetic ? 12 : 5)) continue;
                // 기계의 이동 궤적까지 포함하는 타일 범위를 출발대 축으로 옮겨 비교한다.
                float x = t.X - gate.X, z = t.Z - gate.Z;
                bool across = (gate.Rotation & 1) != 0;
                float along = (gate.Rotation < 2 ? 1 : -1) * (across ? x : z);
                float side = (gate.Rotation < 2 ? 1 : -1) * (across ? -z : x);
                if (Mathf.Abs(along - 5.1f - offset) > 2.25f + (across ? t.Width : t.Depth) * .5f) continue;
                // 위층의 넓은 섬은 좌우 장식을 동시에 덮을 수 있다.
                float reach = 3 + (across ? t.Depth : t.Width) * .5f;
                if (Mathf.Abs(side + 10) <= reach) mask &= 2;
                if (Mathf.Abs(side - 10) <= reach) mask &= 1;
            }
            return mask;
        }

        internal void Tick(Transform world, CourseSkyline district, CourseLayout layout, bool active)
        {
            if (!active || VisualBudget.Economy || district == null || !world)
            {
                if (root && root.gameObject.activeSelf) root.gameObject.SetActive(false);
                placed = null;
                return;
            }

            CourseTheme next = layout?.Theme ?? CourseTheme.Sky;
            bool stock = next == CourseTheme.Sky;
            // 한쪽에 이미 다른 길이 있으면 뒤로 물러선다. 그래도 겹치면
            // 그쪽만 생략한다. 기존 출발대는 편집할 수 없는 고정 위치다.
            if (stock)
            {
                visible = 3;
                position = Vector3.back * 7;
                rotation = Quaternion.identity;
                placed = null;
            }
            else if (placed != layout || theme != next)
            {
                placed = layout;
                visible = Sides(layout, out var gate);
                float offset = 0;
                if (visible != 3)
                {
                    int shifted = Sides(layout, out _, -2);
                    if (shifted == 3 || visible == 0)
                    {
                        visible = shifted;
                        offset = -2;
                    }
                }
                rotation = Quaternion.Euler(0, 90 * gate.Rotation, 0);
                position = new Vector3(gate.X, gate.Height, gate.Z) + rotation * (Vector3.forward * offset);
            }
            if (visible == 0)
            {
                if (root && root.gameObject.activeSelf) root.gameObject.SetActive(false);
                return;
            }
            if (!root || !model || theme != next || profile != district.Profile || mould != visible)
            {
                if (!root)
                {
                    var node = new GameObject("StartingDock") { layer = LayerMask.NameToLayer("Ignore Raycast") };
                    root = node.transform;
                    root.SetParent(world, false);
                    holder = node.AddComponent<MeshFilter>();
                    paint = node.AddComponent<MeshRenderer>();
                    paint.shadowCastingMode = ShadowCastingMode.Off;
                    paint.lightProbeUsage = LightProbeUsage.Off;
                    paint.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
                if (model) Object.Destroy(model);
                theme = next;
                profile = district.Profile;
                mould = visible;
                holder.sharedMesh = model = DockWings.Make(theme, profile, visible);
            }
            if (paint.sharedMaterial != district.Paint) paint.sharedMaterial = district.Paint;
            if (root.localPosition != position || root.localRotation != rotation)
                root.SetLocalPositionAndRotation(position, rotation);
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
        }

        public void Dispose()
        {
            if (root)
            {
                root.gameObject.SetActive(false);
                Object.Destroy(root.gameObject);
            }
            if (model) Object.Destroy(model);
            root = null;
            model = null;
            placed = null;
            visible = 0;
        }
    }
}
