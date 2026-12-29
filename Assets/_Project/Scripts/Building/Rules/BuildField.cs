using System;
using System.Collections.Generic;
using System.Numerics;

namespace WhoPutThatThere
{
    // Sky Factory의 수평 상판을 사각형으로 읽는다. 입력 미리보기와 방장이 같은 규칙을 실행한다.
    public sealed class BuildField
    {
        public const float Left = -22, Right = 15, NearZ = 8, FarZ = 103, Grid = .5f;
        private const float TrackReach = 3f, PortalSeparation = 3f;
        private const float StaticGap = .1f, TravelGap = .25f, ExitRadius = .38f;
        private const float Tolerance = .00001f;

        private readonly struct Rect
        {
            public readonly float Left, Right, Back, Front, Height;
            public Rect(float left, float right, float back, float front, float height = 0)
            {
                Left = left; Right = right; Back = back; Front = front; Height = height;
            }

            public bool Contains(Rect other) => other.Left >= Left - Tolerance && other.Right <= Right + Tolerance &&
                other.Back >= Back - Tolerance && other.Front <= Front + Tolerance;

            // 반올림 오차로 경계에 딱 맞춘 두 장치의 승인 여부가 설치 순서에 따라 바뀌지 않게 한다.
            private float GapX(Rect other) => Math.Max(Left - other.Right, other.Left - Right);
            private float GapZ(Rect other) => Math.Max(Back - other.Front, other.Back - Front);
            public bool Overlaps(Rect other, float margin = 0) =>
                GapX(other) < margin - Tolerance && GapZ(other) < margin - Tolerance;

            public float DistanceSquared(Rect other)
            {
                float x = Math.Max(0, GapX(other)), z = Math.Max(0, GapZ(other));
                return x * x + z * z;
            }
        }

        private readonly List<Rect> decks = new List<Rect>();
        private readonly List<Rect> excluded = new List<Rect>();
        private readonly Rect bounds = new Rect(Left, Right, NearZ, FarZ);

        public void AddDeck(float left, float right, float back, float front, float height) =>
            decks.Add(new Rect(left, right, back, front, height));

        // 장식은 캐릭터와 충돌하지 않지만 장치나 포털을 가릴 수 없다.
        // 경사면도 평평한 지지면이나 이동 장치용 빈틈으로 취급하지 않는다.
        internal void Exclude(float left, float right, float back, float front) =>
            excluded.Add(new Rect(left, right, back, front));

        private static Rect Footprint(Vector3 at, int rotation, DeviceSpec spec, bool moving)
        {
            float x = (rotation % 2 == 0 ? spec.Width : spec.Depth) * .5f;
            float z = (rotation % 2 == 0 ? spec.Depth : spec.Width) * .5f;
            float travel = moving ? spec.Travel : 0;
            return new Rect(at.X - x - (rotation == 3 ? travel : 0), at.X + x + (rotation == 1 ? travel : 0),
                at.Z - z - (rotation == 2 ? travel : 0), at.Z + z + (rotation == 0 ? travel : 0));
        }

        // 본체는 한 상판이 받치면 된다. 사선과 진자의 궤도는 빈 공간 및 다른
        // 장치와 조합할 수 있지만 벽을 뚫거나 출발·결승 보호 구역에 닿지 않아야 한다.
        private static Rect Reach(PlacedDevice device, DeviceSpec spec, Rect body)
        {
            var at = device.Position;
            int turn = device.Rotation;
            if (device.Kind == DeviceKind.Fan || device.Kind == DeviceKind.Cannon)
            {
                var end = at + DeviceEffects.Forward(turn) * spec.Travel;
                float radius = device.Kind == DeviceKind.Cannon ? CannonLogic.Radius : 0;
                return new Rect(Math.Min(body.Left, end.X - radius), Math.Max(body.Right, end.X + radius),
                    Math.Min(body.Back, end.Z - radius), Math.Max(body.Front, end.Z + radius));
            }
            if (device.Kind == DeviceKind.Pendulum || device.Kind == DeviceKind.Mine)
            {
                float along = device.Kind == DeviceKind.Mine ? spec.ArmLength :
                    spec.ArmLength * .866026f + PendulumLogic.Radius;
                float across = device.Kind == DeviceKind.Mine ? along : PendulumLogic.Radius;
                float x = turn % 2 == 0 ? across : along;
                float z = turn % 2 == 0 ? along : across;
                return new Rect(Math.Min(body.Left, at.X - x), Math.Max(body.Right, at.X + x),
                    Math.Min(body.Back, at.Z - z), Math.Max(body.Front, at.Z + z));
            }
            return body;
        }

        private static Rect ExitRoom(Vector3 at, Rect area) =>
            new Rect(Math.Min(area.Left, at.X - ExitRadius), Math.Max(area.Right, at.X + ExitRadius),
                Math.Min(area.Back, at.Z - ExitRadius), Math.Max(area.Front, at.Z + ExitRadius));

        private static bool Snapped(float value) => Math.Abs(value) < 200 && value / Grid == Math.Round(value / Grid);

        // 기둥 높이 차이를 입출구 간격이나 망치 회피 거리로 계산하지 않는다.
        private static bool TooClose(Vector3 a, Vector3 b, float minimum)
        {
            float x = a.X - b.X, z = a.Z - b.Z;
            return x * x + z * z < minimum * minimum;
        }

        public bool Validate(PlacedDevice request, DeviceSpec[] specs, IReadOnlyList<PlacedDevice> existing,
            bool entryOnly, out PlacedDevice result, out string reason)
        {
            result = request;
            reason = "장치와 회전 방향을 확인하세요.";
            if ((int)request.Kind >= DeviceSpec.Count || (uint)request.Rotation >= 4) return false;
            bool portal = request.Kind == DeviceKind.TeleportPortal;
            if (!CheckPoint(request, false, specs, existing, out result.Position, out reason)) return false;
            result.Exit = default;
            if (!portal || entryOnly) return true;
            if (!CheckPoint(request, true, specs, existing, out result.Exit, out reason)) return false;
            var spec = specs[(int)request.Kind];
            if (TooClose(result.Position, result.Exit, PortalSeparation) ||
                Footprint(result.Position, request.Rotation, spec, false)
                    .Overlaps(Footprint(result.Exit, request.Rotation, spec, false), TravelGap))
            {
                reason = "포털 입구와 출구를 수평으로 3m 이상 떨어뜨리세요.";
                return false;
            }
            return true;
        }

        private bool CheckPoint(PlacedDevice request, bool exit, DeviceSpec[] specs,
            IReadOnlyList<PlacedDevice> existing, out Vector3 point, out string reason)
        {
            point = exit ? request.Exit : request.Position;
            point.Y = 0;
            bool moving = request.Kind == DeviceKind.MovingPlatform;
            bool bridge = moving || request.Kind == DeviceKind.FakeFloor;
            var spec = specs[(int)request.Kind];
            var area = Footprint(point, request.Rotation, spec, moving);
            reason = "보호 구역 또는 맵 경계입니다.";
            if (!Snapped(point.X) || !Snapped(point.Z) || !bounds.Contains(area)) return false;
            if (request.Kind == DeviceKind.RotatingHammer &&
                (point.Z - spec.ArmLength < NearZ || point.Z + spec.ArmLength > FarZ)) return false;

            var support = exit ? ExitRoom(point, area) : area;
            var reach = Reach(request, spec, support);
            if (reach.Back < NearZ || reach.Front > FarZ) return false;
            foreach (var blocked in excluded)
                if (blocked.Overlaps(reach))
                {
                    reason = "장치나 작동 범위가 경사로, 계단, 장식, 벽, 난간 또는 체크포인트와 겹칩니다.";
                    return false;
                }
            if (bridge)
            {
                if (!BridgeHeight(area, out point.Y, out reason)) return false;
            }
            else
            {
                // 작은 포털로 설정해도 출구에는 기본 캐릭터 캡슐이 들어갈 자리가 필요하다.
                if (!DeckHeight(support, out float height))
                {
                    reason = exit ? "출구와 캐릭터가 들어갈 평평한 상판을 고르세요." : "장치 전체가 한 상판 위에 있어야 합니다.";
                    return false;
                }
                point.Y = height;
            }

            for (int i = 0; i < existing.Count; ++i)
            {
                var placed = existing[i];
                var other = specs[(int)placed.Kind];
                var occupied = Footprint(placed.Position, placed.Rotation, other, placed.Kind == DeviceKind.MovingPlatform);
                float gap = moving || placed.Kind == DeviceKind.MovingPlatform ? TravelGap : StaticGap;
                if (area.Overlaps(occupied, gap) || (placed.Kind == DeviceKind.TeleportPortal &&
                    area.Overlaps(Footprint(placed.Exit, placed.Rotation, other, false), gap)))
                {
                    reason = "이미 설치된 장치나 이동 경로와 겹칩니다.";
                    return false;
                }

                // 포털 출구가 타격 범위 안에 갇히지 않도록 양쪽 설치 순서에서 검사한다.
                if ((exit && Danger(placed.Kind) && Reach(placed, other, occupied).Overlaps(support)) ||
                    (Danger(request.Kind) && placed.Kind == DeviceKind.TeleportPortal &&
                     reach.Overlaps(ExitRoom(placed.Exit, Footprint(placed.Exit, placed.Rotation, other, false)))))
                {
                    reason = "포털 출구가 대포, 진자 또는 지뢰의 작동 범위에 있습니다.";
                    return false;
                }
                if ((exit && placed.Kind == DeviceKind.RotatingHammer &&
                     TooClose(point, placed.Position, other.ArmLength + 1f)) ||
                    (request.Kind == DeviceKind.RotatingHammer && placed.Kind == DeviceKind.TeleportPortal &&
                     TooClose(point, placed.Exit, spec.ArmLength + 1f)))
                {
                    reason = "포털 출구를 망치의 회전 범위에서 벗어나게 하세요.";
                    return false;
                }
            }
            reason = string.Empty;
            return true;
        }

        private static bool Danger(DeviceKind kind) => kind == DeviceKind.Cannon ||
            kind == DeviceKind.Pendulum || kind == DeviceKind.Mine;

        private bool DeckHeight(Rect area, out float height)
        {
            // 낮은 상판이 더 높은 단차 아래로 뻗어 있더라도 그 안에 장치를 묻지 않는다.
            height = float.NegativeInfinity;
            float top = float.NegativeInfinity;
            foreach (var deck in decks)
            {
                if (!deck.Overlaps(area)) continue;
                top = Math.Max(top, deck.Height);
                if (deck.Contains(area)) height = Math.Max(height, deck.Height);
            }
            return !float.IsNegativeInfinity(height) && height + Tolerance >= top;
        }

        private bool BridgeHeight(Rect area, out float height, out string reason)
        {
            height = 0;
            reason = "기존 바닥과 겹치지 않는 빈틈에 놓으세요.";
            float nearest = float.PositiveInfinity;
            float low = 0, high = 0;
            foreach (var deck in decks)
            {
                // 왕복 경로 전체에서 가장 가까운 상판을 찾는다. 모서리는 대각선 거리로 검사한다.
                if (deck.Overlaps(area)) return false;
                float distance = deck.DistanceSquared(area);
                if (distance < nearest - Tolerance)
                {
                    nearest = distance;
                    low = high = deck.Height;
                }
                else if (Math.Abs(distance - nearest) <= Tolerance)
                {
                    low = Math.Min(low, deck.Height);
                    high = Math.Max(high, deck.Height);
                }
            }
            reason = "발판을 트랙에서 3m 이내에 놓으세요.";
            if (nearest > TrackReach * TrackReach + Tolerance) return false;
            // 높이가 다른 두 피스톤의 정중앙은 양쪽으로 걸어갈 수 있도록 중간 높이로 맞춘다.
            height = (low + high) * .5f;
            return true;
        }
    }
}
