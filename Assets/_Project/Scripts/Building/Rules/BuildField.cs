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
            public readonly int Rise, Underhang;
            private readonly CourseTile deck;
            public readonly TileKind Kind;

            public Rect(float left, float right, float back, float front, float height = 0, int rise = 0,
                int underhang = 1, TileKind kind = TileKind.Deck, CourseTile tile = default)
            {
                deck = tile;
                Left = left; Right = right; Back = back; Front = front; Height = height;
                Rise = rise; Underhang = underhang; Kind = kind;
            }

            public bool ConflictsAt(float y)
            {
                if (Height > y) return Height - y < Math.Max(CourseLayout.LayerSpacing, 4 + Underhang);
                return y - Height - Rise < (Kind == TileKind.Finish ? 8 : CourseLayout.LayerSpacing);
            }

            public bool Contains(Rect other) => other.Left >= Left - Tolerance && other.Right <= Right + Tolerance &&
                other.Back >= Back - Tolerance && other.Front <= Front + Tolerance &&
                CurvedPath.Supports(deck, (other.Left + other.Right - Left - Right) * .5f,
                    (other.Front + other.Back - Front - Back) * .5f, (other.Right - other.Left) * .5f, (other.Front - other.Back) * .5f);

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
        private List<(int Side, Rect Strip)> ribbons;
        private readonly Rect bounds;
        private readonly bool custom;

        public BuildField(bool custom = false)
        {
            this.custom = custom;
            bounds = custom ? new Rect(CourseLayout.MinX, CourseLayout.MaxX, CourseLayout.MinZ, CourseLayout.MaxZ)
                : new Rect(Left, Right, NearZ, FarZ);
        }

        public void AddDeck(float left, float right, float back, float front, float height, int underhang = 1,
            CourseTile tile = default) =>
            decks.Add(new Rect(left, right, back, front, height, 0, underhang, tile.Kind, tile));

        internal void Exclude(float left, float right, float back, float front, float height, int rise, TileKind kind, int underhang = 1) =>
            excluded.Add(new Rect(left, right, back, front, height, rise, underhang, kind));

        internal const string RibbonConflict = "장치 또는 이동 경로가 공장 경사로와 겹칩니다.";

        internal void ReserveRibbon(int side, float left, float right, float back, float front)
        {
            ribbons ??= new List<(int, Rect)>(2 * CurvedPath.Sections);
            ribbons.Add((1 << side, new Rect(left, right, back, front)));
        }

        internal int RibbonMask(PlacedDevice device, DeviceSpec spec)
        {
            // 평평한 상판 밖으로 나갈 수 있는 장치만 검사한다. 발판과 벽은 왕복 구간을 포함한다.
            if (ribbons == null || !Travels(device.Kind) &&
                device.Kind != DeviceKind.BlinkPlatform && device.Kind != DeviceKind.FakeFloor) return 0;
            var area = Footprint(device.Position, device.Rotation, spec, Travels(device.Kind));
            int mask = 0;
            foreach (var band in ribbons)
                if (band.Strip.Overlaps(area)) mask |= band.Side;
            return mask;
        }

        private bool SameLayer(float a, float b) => !custom || Math.Abs(a - b) < CourseLayout.LayerSpacing;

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
            if (device.Kind == DeviceKind.Fan || device.Kind == DeviceKind.Cannon ||
                device.Kind == DeviceKind.Laser || device.Kind == DeviceKind.Punch)
            {
                var end = at + DeviceEffects.Forward(turn) * spec.Travel;
                float radius = device.Kind == DeviceKind.Cannon ? CannonLogic.Radius :
                    device.Kind == DeviceKind.Punch ? FactoryHazards.PunchRadius : 0;
                return new Rect(Math.Min(body.Left, end.X - radius), Math.Max(body.Right, end.X + radius),
                    Math.Min(body.Back, end.Z - radius), Math.Max(body.Front, end.Z + radius));
            }
            if (device.Kind == DeviceKind.Pendulum || device.Kind == DeviceKind.Mine ||
                device.Kind == DeviceKind.BlackHole)
            {
                float along = device.Kind == DeviceKind.Pendulum ?
                    spec.ArmLength * .866026f + PendulumLogic.Radius : spec.ArmLength;
                float across = device.Kind == DeviceKind.Pendulum ? PendulumLogic.Radius : along;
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

        private static bool Snapped(float value) => Math.Abs(value) <= CourseLayout.MaxX && value / Grid == Math.Round(value / Grid);

        // 기둥 높이 차이를 입출구 간격이나 망치 회피 거리로 계산하지 않는다.
        private static bool TooClose(Vector3 a, Vector3 b, float minimum)
        {
            float x = a.X - b.X, z = a.Z - b.Z;
            return x * x + z * z < minimum * minimum;
        }

        public bool Validate(PlacedDevice request, DeviceSpec[] specs, IReadOnlyList<PlacedDevice> existing,
            bool entryOnly, out PlacedDevice result, out string reason, bool exactHeight = false)
        {
            if (!ValidateBase(request, specs, existing, entryOnly, out result, out reason, exactHeight)) return false;
            if (RibbonMask(result, specs[(int)result.Kind]) == 0) return true;
            reason = RibbonConflict;
            return false;
        }

        // 기존 코스는 먼저 원래 지지면으로 복구하고, 충돌하는 추가 경사로만 뺀다.
        internal bool ValidateBase(PlacedDevice request, DeviceSpec[] specs, IReadOnlyList<PlacedDevice> existing,
            bool entryOnly, out PlacedDevice result, out string reason, bool exactHeight = false)
        {
            result = request;
            reason = "장치와 회전 방향을 확인하세요.";
            if ((int)request.Kind >= DeviceSpec.Count || (uint)request.Rotation >= 4) return false;
            bool portal = request.Kind == DeviceKind.TeleportPortal;
            if (!CheckPoint(request, false, specs, existing, out result.Position, out reason, exactHeight)) return false;
            result.Exit = default;
            if (!portal || entryOnly) return true;
            if (!CheckPoint(request, true, specs, existing, out result.Exit, out reason, exactHeight)) return false;
            if (!SameLayer(result.Position.Y, result.Exit.Y)) return true;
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
            IReadOnlyList<PlacedDevice> existing, out Vector3 point, out string reason, bool exactHeight)
        {
            point = exit ? request.Exit : request.Position;
            float target = point.Y;
            bool moving = Travels(request.Kind);
            bool bridge = request.Kind == DeviceKind.MovingPlatform || request.Kind == DeviceKind.FakeFloor ||
                request.Kind == DeviceKind.BlinkPlatform;
            var spec = specs[(int)request.Kind];
            var area = Footprint(point, request.Rotation, spec, moving);
            reason = "보호 구역 또는 맵 경계입니다.";
            if (!Snapped(point.X) || !Snapped(point.Z) || !bounds.Contains(area) ||
                float.IsNaN(target) || float.IsInfinity(target)) return false;
            var support = exit ? ExitRoom(point, area) : request.Kind == DeviceKind.MovingWall
                ? Footprint(point, request.Rotation, spec, false) : area;
            var reach = Reach(request, spec, exit ? support : area);
            if (request.Kind == DeviceKind.RotatingHammer)
            {
                reach = new Rect(point.X - spec.ArmLength, point.X + spec.ArmLength,
                    point.Z - spec.ArmLength, point.Z + spec.ArmLength);
            }
            if (!bounds.Contains(reach)) return false;
            if (bridge)
            {
                if (!BridgeHeight(area, target, out point.Y, out reason)) return false;
            }
            else
            {
                // 작은 포털로 설정해도 출구에는 기본 캐릭터 캡슐이 들어갈 자리가 필요하다.
                if (!DeckHeight(support, target, out float height))
                {
                    reason = exit ? "출구와 캐릭터가 들어갈 평평한 상판을 고르세요." : "장치 전체가 한 상판 위에 있어야 합니다.";
                    return false;
                }
                point.Y = height;
            }

            if (exactHeight && Math.Abs(point.Y - target) > Tolerance)
            {
                reason = "지정한 높이에 장치를 받칠 상판이 없습니다.";
                return false;
            }
            foreach (var blocked in excluded)
            {
                if (!blocked.ConflictsAt(point.Y) || !blocked.Overlaps(reach)) continue;
                reason = CourseTile.IsTrapKind(blocked.Kind) ? "코스 함정과 장치의 작동 범위가 겹칩니다." :
                    blocked.Kind >= TileKind.Rotor ? "움직이는 지형의 작동 범위는 비워 두세요." :
                    blocked.Kind == TileKind.Start || blocked.Kind == TileKind.Finish ?
                    "출발 또는 결승 보호 구역과 겹칩니다." :
                    "장치나 작동 범위가 경사로, 계단, 장식, 벽, 난간 또는 체크포인트와 겹칩니다.";
                return false;
            }

            for (int i = 0; i < existing.Count; ++i)
            {
                var placed = existing[i];
                var other = specs[(int)placed.Kind];
                bool travels = Travels(placed.Kind);
                float gap = moving || travels ? TravelGap : StaticGap;
                bool sameEntry = SameLayer(placed.Position.Y, point.Y);
                bool sameExit = placed.Kind == DeviceKind.TeleportPortal && SameLayer(placed.Exit.Y, point.Y);
                if (!sameEntry && !sameExit) continue;
                var occupied = Footprint(placed.Position, placed.Rotation, other, travels);
                if (sameEntry && area.Overlaps(occupied, gap) || sameExit &&
                    area.Overlaps(Footprint(placed.Exit, placed.Rotation, other, false), gap))
                {
                    reason = "이미 설치된 장치나 이동 경로와 겹칩니다.";
                    return false;
                }

                // 입구와 출구가 서로 다른 높이에 있어도 출구 층의 위험만 대조한다.
                if (sameEntry && exit && Danger(placed.Kind) && Reach(placed, other, occupied).Overlaps(support) ||
                    sameExit && Danger(request.Kind) &&
                    reach.Overlaps(ExitRoom(placed.Exit, Footprint(placed.Exit, placed.Rotation, other, false))))
                {
                    reason = "포털 출구가 공격 장치의 작동 범위에 있습니다.";
                    return false;
                }
                if (sameEntry && exit && placed.Kind == DeviceKind.RotatingHammer &&
                    TooClose(point, placed.Position, other.ArmLength + 1f) ||
                    sameExit && request.Kind == DeviceKind.RotatingHammer &&
                    TooClose(point, placed.Exit, spec.ArmLength + 1f))
                {
                    reason = "포털 출구를 망치의 회전 범위에서 벗어나게 하세요.";
                    return false;
                }
            }
            reason = string.Empty;
            return true;
        }

        private static bool Travels(DeviceKind kind) => kind == DeviceKind.MovingPlatform || kind == DeviceKind.MovingWall;

        private static bool Danger(DeviceKind kind) => kind == DeviceKind.Cannon ||
            kind == DeviceKind.Pendulum || kind == DeviceKind.Mine || kind == DeviceKind.Punch ||
            kind == DeviceKind.Laser || kind == DeviceKind.MovingWall || kind == DeviceKind.BlackHole;

        private bool DeckHeight(Rect area, float target, out float height)
        {
            height = float.NegativeInfinity;
            float distance = float.PositiveInfinity;
            float top = float.NegativeInfinity;
            foreach (var deck in decks)
            {
                if (!deck.Overlaps(area)) continue;
                top = Math.Max(top, deck.Height);
                if (!deck.Contains(area)) continue;
                // 고정 맵의 겹친 지지면은 기존처럼 가장 위쪽만 쓴다.
                float diff = custom ? Math.Abs(deck.Height - target) : 0;
                if (diff > distance || diff == distance && height >= deck.Height) continue;
                height = deck.Height;
                distance = diff;
            }
            return !float.IsNegativeInfinity(height) && (custom || height + Tolerance >= top);
        }

        // 조각이 바뀔 때만 다리의 후보 높이를 만든다. 한 층의 양쪽 지지면만 평균을 낼 수 있다.
        public static void CollectBridgeHeights(CourseLayout layout, List<float> result)
        {
            result.Clear();
            const int range = CourseLayout.MaxHeight - CourseLayout.MinHeight;
            var levels = new bool[range * 2 + 1];
            foreach (var tile in layout.Tiles)
            {
                int offset = tile.Height - CourseLayout.MinHeight;
                if (!tile.IsKinetic && !tile.IsProp && !tile.IsIncline && (uint)offset <= range) levels[offset * 2] = true;
            }
            // 평균으로 만든 높이를 재사용하지 않도록 원본 지지면끼리만 조합한다.
            foreach (var a in layout.Tiles)
            {
                if (a.IsProp || a.IsIncline || a.IsKinetic) continue;
                foreach (var b in layout.Tiles)
                {
                    if (b.IsProp || b.IsIncline || b.IsKinetic || a.Height >= b.Height ||
                        b.Height - a.Height > (CourseLayout.LayerSpacing - 1) * 2) continue;
                    int index = a.Height + b.Height - 2 * CourseLayout.MinHeight;
                    if ((uint)index < levels.Length) levels[index] = true;
                }
            }
            for (int i = levels.Length - 1; i >= 0; --i)
                if (levels[i]) result.Add(CourseLayout.MinHeight + i * Grid);
        }

        private bool BridgeHeight(Rect area, float target, out float height, out string reason)
        {
            if (!FindBridgeHeight(area, target, out height, out reason)) return false;
            if (!custom || height == target) return true;

            // 보정된 높이가 다음 검사의 입력이 된다. 저장·방 전송마다 다른 층을
            // 선택하는 위치는 승인하지 않는다. 사용자 코스 높이는 0.5m 단위다.
            if (FindBridgeHeight(area, height, out float repeated, out reason) && repeated == height)
                return true;
            reason = "발판을 받칠 층이 모호합니다. 가까운 상판의 위치나 높이를 조정하세요.";
            return false;
        }

        private bool FindBridgeHeight(Rect area, float target, out float height, out string reason)
        {
            // 서로 포개진 길의 높이들을 평균 내면 어느 쪽에서도 닿지 못한다. 먼저 가까운 층을 고른다.
            float center = 0, vertical = float.PositiveInfinity;
            if (custom)
            {
                foreach (var deck in decks)
                {
                    if (deck.DistanceSquared(area) > TrackReach * TrackReach + Tolerance) continue;
                    float delta = Math.Abs(deck.Height - target);
                    if (delta > vertical || delta == vertical && deck.Height < center) continue;
                    vertical = delta;
                    center = deck.Height;
                }
            }
            height = 0;
            reason = "기존 바닥과 겹치지 않는 빈틈에 놓으세요.";
            float nearest = float.PositiveInfinity;
            float low = 0, high = 0;
            foreach (var deck in decks)
            {
                // 왕복 경로 전체에서 가장 가까운 상판을 찾는다. 모서리는 대각선 거리로 검사한다.
                if (!SameLayer(deck.Height, center)) continue;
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
            if (custom)
                foreach (var deck in decks)
                    if (deck.ConflictsAt(height) && deck.Overlaps(area)) return false;
            return true;
        }
    }
}
