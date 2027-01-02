using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 직사광이 가려져도 발이 가까워지는 지점을 읽을 수 있게 한다. 최대 16명에 동적 메시 하나를 쓴다.
    internal sealed class RunnerShade : IDisposable
    {
        private const int Segments = 16, Vertices = 1 + Segments * 3;
        // 절약 모드에는 추적 대상 한 명만 남는다. 생략된 UV의 w를 1로 읽는 장치에서도
        // 손목이 바닥에 붙어 있는 것으로 해석되지 않게 빈 데이터를 명시한다.
        private static readonly Vector4[] NoContact = new Vector4[Vertices];
        private readonly MeshRenderer display;
        private readonly Mesh mesh;
        private readonly Material paint;
        private readonly List<Vector3> points = new(RoomSession.Capacity * Vertices);
        private readonly List<Color32> colors = new(RoomSession.Capacity * Vertices);
        private readonly List<int> indices = new(RoomSession.Capacity * Segments * 15);
        private readonly Transform[] owners = new Transform[RoomSession.Capacity];
        private readonly WindupRig[] rigs = new WindupRig[RoomSession.Capacity];
        private readonly List<Vector4> leftContact = new(RoomSession.Capacity * Vertices);
        private readonly List<Vector4> rightContact = new(RoomSession.Capacity * Vertices);
        private readonly List<Vector4> palms = new(RoomSession.Capacity * Vertices);
        private readonly bool contact;
        private readonly Vector3[] circle = new Vector3[Segments];
        private Matrix4x4 local;
        private readonly Plane[] frustum = new Plane[6];

        // 회전하거나 흔들리는 카메라에서도 화면 가장자리에 그림자가 먼저 사라지지 않게 한다.
        internal static bool InView(Plane[] planes, Vector3 feet) =>
            GeometryUtility.TestPlanesAABB(planes, new Bounds(feet - Vector3.up * .72f, Vector3.one * 2.4f));

        internal RunnerShade(Transform parent)
        {
            var go = new GameObject("SoleShades");
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = "WPTT_SoleShades" };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            display = go.AddComponent<MeshRenderer>();
            display.shadowCastingMode = ShadowCastingMode.Off;
            display.receiveShadows = false;
            display.enabled = false;
            // 접지 그림자가 바닥의 경고선과 점프 예상 위치를 덮지 않게 먼저 그린다.
            var shader = Resources.Load<Shader>("VFX/WindupShade");
            contact = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && shader && shader.isSupported;
            paint = new Material(contact ? shader : Resources.Load<Shader>("VFX/DeviceSignals"))
                { name = "SoleInk", renderQueue = (int)RenderQueue.Transparent - 30 };
            display.sharedMaterial = paint;
            for (int i = 0; i < Segments; ++i) circle[i] = SignalMesh.Radial(i * (360f / Segments));
        }

        internal void Tick(PlayerMotor localPlayer, RoomSession room, LocalMultiplayer game, Vector3? replayFeet = null)
        {
            leftContact.Clear();
            rightContact.Clear();
            palms.Clear();
            points.Clear();
            colors.Clear();
            indices.Clear();
            local = display.transform.worldToLocalMatrix;
            if (room == null) Stamp(localPlayer.transform, localPlayer.GroundMask, replayFeet, 0, true);
            else if (game && game.Lens)
            {
                Vector3 eye = game.Lens.transform.position;
                GeometryUtility.CalculateFrustumPlanes(game.Lens, frustum);
                int follow = game.Spectating < 0 ? room.LocalSlot : game.Spectating;
                for (int slot = 0; slot < room.Players.Length; ++slot)
                {
                    if (room.Players[slot] == null || (VisualBudget.Economy && slot != follow)) continue;
                    var runner = game.Runner(slot);
                    if (!runner || !runner.gameObject.activeInHierarchy) continue;
                    Vector3? replay = slot == room.LocalSlot ? replayFeet : null;
                    var feet = replay ?? runner.position;
                    if ((feet - eye).sqrMagnitude >= 24 * 24 || (slot != follow && !InView(frustum, feet))) continue;
                    Stamp(runner, localPlayer.GroundMask, replay, slot, slot == follow || (feet - eye).sqrMagnitude < 12 * 12);
                }
            }
            display.enabled = points.Count > 0;
            if (!display.enabled) return;
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            if (contact && VisualBudget.Economy)
            {
                for (int channel = 0; channel < 3; channel++)
                    mesh.SetUVs(channel, NoContact, 0, points.Count);
            }
            else if (contact)
            {
                mesh.SetUVs(0, leftContact);
                mesh.SetUVs(1, rightContact);
                mesh.SetUVs(2, palms);
            }
            mesh.SetTriangles(indices, 0);
        }

        private void Stamp(Transform runner, int layers, Vector3? replay, int slot, bool nearby)
        {
            if (!Physics.Raycast((replay ?? runner.position) + Vector3.up * .28f, Vector3.down, out var hit,
                1.78f, layers, QueryTriggerInteraction.Ignore) || hit.normal.y < .6f ||
                hit.collider is not (BoxCollider or MeshCollider)) return;
            var box = hit.collider as BoxCollider;

            // 회전교·경사판의 로컬 상자 안으로 타원을 잘라 내면 절벽 너머에 떠 있는 잔상이 생기지 않는다.
            var deck = hit.collider.transform;
            var toBox = deck.worldToLocalMatrix;
            var toMesh = local * deck.localToWorldMatrix;
            var center = toBox.MultiplyPoint3x4(hit.point);
            var half = box ? box.size * .5f : Vector3.zero;
            var low = box ? box.center - half : Vector3.zero;
            var high = box ? box.center + half : Vector3.zero;
            float lift = Mathf.Clamp01((hit.distance - .28f) / 1.5f);
            float size = .76f + lift * .21f;
            float alpha = 1 - Mathf.SmoothStep(0, 1, lift);
            var forward = Vector3.ProjectOnPlane(runner.forward, hit.normal).normalized;
            var right = Vector3.Cross(hit.normal, forward);
            var x = toBox.MultiplyVector(right * size);
            var z = toBox.MultiplyVector(forward * (.87f * size));
            var bias = toBox.MultiplyVector(.018f * hit.normal);
            int first = points.Count;
            points.Add(toMesh.MultiplyPoint3x4(center + bias));
            colors.Add(new Color32(28, 25, 76, (byte)(153 * alpha)));
            for (int i = 0; i < Segments; ++i)
            {
                var radial = x * circle[i].x + z * circle[i].z;
                // 곡면에서는 같은 조각의 가까운 표면까지만 드리운다. 나선의 아래층을 잘못 칠하지 않는다.
                Vector3 extent = box ? Clip(center + radial, low, high) : Edge(hit, deck, radial, center);
                // 접촉부는 좁고 진하게, 공중으로 뜰수록 넓고 연하게 만든다.
                // 기존 테두리의 광선만 사용한다. 모서리 위에서 각 띠를 잘라낸다.
                Vector3 Band(float k) => box ? Clip(center + radial * k, low, high) : Vector3.Lerp(center, extent, k);
                points.Add(toMesh.MultiplyPoint3x4(Band(.34f) + bias));
                colors.Add(new Color32(40, 37, 96, (byte)(119 * alpha)));
                points.Add(toMesh.MultiplyPoint3x4(Band(.72f) + bias));
                colors.Add(new Color32(54, 53, 118, (byte)(38 * alpha)));
                points.Add(toMesh.MultiplyPoint3x4(extent + bias));
                colors.Add(new Color32(37, 74, 120, 0));
                int a = first + 1 + i * 3, b = first + 1 + (i + 1) % Segments * 3;
                Face(first, a, b);
                Face(a, a + 1, b);
                Face(b, a + 1, b + 1);
                Face(a + 1, a + 2, b + 1);
                Face(b + 1, a + 2, b + 2);
            }
            if (!contact || VisualBudget.Economy) return;
            // 기존 투영면과 가장자리 잘림을 재사용한다. 발마다 별도 광선이나 렌더러가 필요하지 않다.
            if (nearby && owners[slot] != runner)
            {
                owners[slot] = runner;
                rigs[slot] = runner.GetComponentInChildren<WindupRig>(true);
            }
            var rig = nearby && lift < .31f ? rigs[slot] : null;
            GroundPatch Patch(bool left)
            {
                if (!rig) return default;
                var sole = left ? rig.LeftSole : rig.RightSole;
                return new GroundPatch(sole, sole ? rig.Hand(left) : null, hit.point, hit.normal, forward);
            }

            var aFoot = Patch(true);
            var bFoot = Patch(false);
            bool hands = aFoot.PalmLoad + bFoot.PalmLoad > 0;
            bool any = hands || aFoot.Load + bFoot.Load > 0;
            var world = display.transform.localToWorldMatrix;
            for (int i = first; i < points.Count; ++i)
            {
                var p = any ? world.MultiplyPoint3x4(points[i]) : default;
                leftContact.Add(aFoot.Boot(p));
                rightContact.Add(bFoot.Boot(p));
                if (!hands)
                {
                    palms.Add(default);
                    continue;
                }
                var l = aFoot.Palm(p, right, forward);
                var r = bFoot.Palm(p, right, forward);
                palms.Add(new Vector4(l.x, l.y, r.x, r.y));
            }
        }

        internal static Vector4 Contact(Transform sole, Vector3 point, Vector3 normal)
        {
            if (!sole) return default;
            var p = sole.position;
            // 들어 올린 발에는 자국을 남기지 않는다. 바닥을 통과하는 장면도 같은 기준으로 지운다.
            float height = Mathf.Abs(Vector3.Dot(p - point, normal));
            float weight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.025f, .245f, height));
            return new Vector4(p.x, p.y, p.z, weight);
        }

        private static Vector3 Edge(RaycastHit hit, Transform deck, Vector3 radial, Vector3 center)
        {
            var ray = new Ray(hit.point + deck.TransformVector(radial) + Vector3.up * .32f, Vector3.down);
            return hit.collider.Raycast(ray, out var edge, .64f) ? deck.InverseTransformPoint(edge.point) : center;
        }

        private static Vector3 Clip(Vector3 point, Vector3 low, Vector3 high) =>
            Vector3.Min(high, Vector3.Max(low, point));

        private void Face(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        internal void Hide() { if (display) display.enabled = false; }

        public void Dispose()
        {
            if (display) Object.Destroy(display.gameObject);
            if (mesh) Object.Destroy(mesh);
            if (paint) Object.Destroy(paint);
        }
    }
}
