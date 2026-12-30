using System;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Threading;

namespace WhoPutThatThere.Tools
{
    // 단일 프로세스 안에서 실제 TCP 방을 만든다. 시간과 결승 판정만 합성한다.
    // 주자가 물리적으로 발판을 타는 검사는 Unity의 KineticRaceTests에서 수행한다.
    internal sealed class KineticSmoke : IDisposable
    {
        private readonly RoomSession[] rooms;
        private readonly RoomSession[] guests;
        private RoomSession Host => rooms[0];
        private int outcomes;

        private KineticSmoke(int count)
        {
            rooms = Enumerable.Range(0, count).Select(_ => new RoomSession()).ToArray();
            guests = rooms.Skip(1).ToArray();
        }

        public static int Run()
        {
            foreach (int count in new[] { 2, RoomSession.Capacity })
            {
                using var check = new KineticSmoke(count);
                check.RunRoom();
            }
            return 0;
        }

        public void Dispose()
        {
            for (int i = rooms.Length - 1; i >= 0; i--) rooms[i].Dispose();
        }

        private void Wait(Func<bool> ready, string phase)
        {
            var timer = Stopwatch.StartNew();
            while (!ready())
            {
                foreach (var room in rooms) room.Poll(0);
                if (timer.ElapsedMilliseconds > 10000)
                    throw new TimeoutException(phase + " " + string.Join(", ", rooms.Select(r => $"{r.State}/{r.Round}")));
                Thread.Sleep(1);
            }
        }

        private void WaitFor(RoomState state) => Wait(() => rooms.All(r => r.State == state), state.ToString());

        private void Ready()
        {
            foreach (var guest in guests) guest.ToggleReady();
            Wait(() => Host.CanStart, "준비");
        }

        private int SelectAndCheckTraps(CourseLayout map)
        {
            Ready();
            if (!Host.SelectCourse(map, out var reason)) throw new InvalidOperationException(reason);
            Wait(() => guests.All(r => r.RaceId == Host.RaceId && r.ReadyCount == 1), "코스 전환");
            var bytes = CourseCodec.Encode(map);
            if (Host.CanStart || rooms.Any(r => !CourseCodec.Encode(r.Layout).SequenceEqual(bytes)))
                throw new InvalidOperationException(map.Name + " 전환 후 코스 또는 준비 불일치");

            Ready();
            Host.StartMatch();
            WaitFor(RoomState.Building);
            SkipToRace();
            int checkedStates = CheckTraps(map);
            CheckPairs(map);
            Host.ReturnToLobby();
            WaitFor(RoomState.Lobby);
            return checkedStates;
        }

        // 실제 방에 모든 주자의 동시 접촉과 각기 다른 점프 입력을 합성한다. 이동과 충돌체는 PlayMode에서 검증한다.
        private int CheckTraps(CourseLayout map)
        {
            var ids = Enumerable.Range(0, map.Tiles.Count).Where(i => map.Tiles[i].IsTrap).ToArray();
            var kind = map.Tiles[ids.First()].Kind;
            int first = Enumerable.Range(1, RoomSession.TickRate * 4).First(t => MapTrapRules.Active(kind, t));
            var simulation = new DeviceSimulation(Host);
            var poses = new RunnerPose[rooms.Length];
            int last = first + MapTrapRules.Duration(kind) + MapTrapRules.Immunity;
            int checks = 0;
            for (int tick = first; tick <= last; ++tick)
            {
                for (int slot = 0; slot < poses.Length; ++slot)
                {
                    ref var pose = ref poses[slot];
                    if (tick == first)
                    {
                        var tile = map.Tiles[ids[slot % ids.Length]];
                        pose.Position = new Vector3(tile.X, tile.Height + (kind == TileKind.Downdraft ? 1 : 0), tile.Z);
                        var start = pose;
                        if (!simulation.Resolve(tick, slot, start, ref pose, out _) || pose.Trap != kind)
                            throw new InvalidOperationException($"{map.Name} 주자 {slot} 피격 누락");
                    }
                    else
                    {
                        bool jump = slot % 3 != 0 && (slot + tick - first) % (slot % 4 + 2) == 0;
                        MapTrapRules.Advance(map, ref pose, jump, out _);
                    }
                    Host.SetResult(slot, pose, false, false, false, tick);
                }
                if (tick != first && tick != last && tick % RoomSession.SnapshotInterval != 0) continue;
                Host.Publish(tick);
                Wait(() => guests.All(r => r.SnapshotTick == tick), "코스 함정 전송");
                foreach (var client in guests)
                for (int slot = 0; slot < poses.Length; ++slot)
                {
                    var expected = poses[slot];
                    var received = client.Players[slot];
                    var actual = received.Pose;
                    if (expected.Trap != actual.Trap || expected.TrapTicks != actual.TrapTicks ||
                        expected.TrapCooldown != actual.TrapCooldown || expected.TrapIndex != actual.TrapIndex ||
                        received.HitPoints != 0)
                        throw new InvalidOperationException($"{map.Name} 참가자 {client.LocalSlot}, 주자 {slot}, 틱 {tick} 불일치");
                    checks++;
                }
            }
            if (poses.Any(p => p.TrapTicks != 0 || p.TrapCooldown != 0))
                throw new InvalidOperationException(map.Name + " 재진입 보호 종료 실패");
            return checks;
        }

        // 같은 원 안의 주자를 한 줄로 세우고 각자 가장 가까운 파트너가 실제 소켓으로 버튼을 보낸다.
        // 동일한 배치로 구조와 방해를 비교한다. 벽과 이동은 별도의 Unity 테스트에서 검증한다.
        private void CheckPairs(CourseLayout map)
        {
            var tile = map.Tiles.First(t => t.IsTrap);
            var simulation = new DeviceSimulation(Host);
            var action = new TrapInteraction(Host, (_, _) => true);
            int tick = Host.SnapshotTick;
            for (int seq = 1; seq <= 2; ++seq)
            {
                bool shove = seq == 2;
                tick = Enumerable.Range(tick + 1, RoomSession.TickRate * 4).First(t => MapTrapRules.Active(tile.Kind, t));
                int expected = 0;
                var button = shove ? MoveButtons.Shove : MoveButtons.Rescue;
                foreach (var guest in guests)
                    if (guest.LocalSlot % 2 == 1) guest.Submit(new MoveInput(seq, 0, 0, button));

                for (int slot = 0; slot < rooms.Length; slot += 2)
                {
                    float x = tile.X + .2f * (slot / 2 - (rooms.Length / 2 - 1) * .5f);
                    var pose = new RunnerPose { Position = new Vector3(x, tile.Height +
                        (tile.Kind == TileKind.Downdraft ? 1 : 0), tile.Z) };
                    var from = pose;
                    if (!simulation.Resolve(tick, slot, from, ref pose, out _) || pose.Trap != tile.Kind)
                        throw new InvalidOperationException(map.Name + " 파트너 피격 누락");
                    Host.SetResult(slot, pose, false, false, false, tick);
                    var actor = Host.Players[slot + 1];
                    actor.Pose = new RunnerPose { Position = new Vector3(x, tile.Height, tile.Z - 2) };
                    MoveInput input = default;
                    Wait(() => (input = actor.Consume()).Sequence == seq, "상호작용 버튼 수신");
                    if (input.Buttons != button) throw new InvalidOperationException("단발 입력 불일치");
                    action.Record(slot + 1, input.Buttons, tick, false);
                    expected |= 1 << slot;
                }
                if (action.Resolve(tick) != expected) throw new InvalidOperationException(map.Name + " 동시 판정 누락");
                for (int age = 0; age <= TrapInteraction.SignalTicks; ++age)
                {
                    if (age > 0)
                    {
                        tick++;
                        for (int slot = 0; slot < rooms.Length; ++slot)
                        {
                            var pose = Host.Players[slot].Pose;
                            MapTrapRules.Advance(map, ref pose, false, out _);
                            Host.Players[slot].Pose = pose;
                            action.Record(slot, 0, tick, false);
                        }
                    }
                    if (age != 0 && age != 3 && age != TrapInteraction.SignalTicks) continue;
                    Host.Publish(tick);
                    Wait(() => guests.All(g => g.SnapshotTick == tick), "상호작용 상태");
                    foreach (var g in guests)
                    for (int slot = 0; slot < rooms.Length; slot += 2)
                    {
                        var actual = g.Players[slot];
                        var partner = g.Players[slot + 1];
                        var result = actual.Contact;
                        var truth = Host.Players[slot].Pose;
                        int left = TrapInteraction.SignalTicks - age;
                        if (result.Ticks != left || partner.ActionCooldown != left ||
                            partner.Acknowledged != seq || partner.HitPoints != 0 || actual.HitPoints != 0 ||
                            left > 0 && (result.Actor != slot + 1 || result.Shove != shove || result.Trap != tile.Kind) ||
                            actual.Pose.TrapPushed != (shove && tile.Kind == TileKind.Bubble) ||
                            actual.Pose.Planar != truth.Planar || actual.Pose.Vertical != truth.Vertical ||
                            actual.Pose.Stun != truth.Stun || actual.Pose.TrapTicks != truth.TrapTicks ||
                            actual.Pose.TrapCooldown != truth.TrapCooldown)
                            throw new InvalidOperationException($"{map.Name} {button} 주자 {slot}, 틱 {tick} 동기화 불일치");
                        outcomes++;
                    }
                }
            }
        }

        private void RunRoom()
        {
            Host.Host("방장", 0, 0);
            for (int i = 1; i < rooms.Length; i++) rooms[i].Join("주자" + i, i % 8, Host.Port);
            Wait(() => rooms.All(r => r.State == RoomState.Lobby && r.Count == rooms.Length), "입장");
            int checks = 0;
            foreach (CourseTheme theme in Enum.GetValues(typeof(CourseTheme)))
                if (theme != CourseTheme.Sky) checks += SelectAndCheckTraps(OfficialCourses.Create(theme));
            for (int i = 0; i < ChallengeCourses.Count; i++) checks += SelectAndCheckTraps(ChallengeCourses.Create(i));
            for (int i = 0; i < KineticCourses.Count; i++)
            {
                var map = KineticCourses.Create(i);
                checks += SelectAndCheckTraps(map);
                Ready();
                Host.StartMatch();
                for (int round = 1; round <= 3; round++) Round(map, round);
                WaitFor(RoomState.FinalResult);
                Host.ReturnToLobby();
                WaitFor(RoomState.Lobby);
                Console.WriteLine($"TCP {rooms.Length}명 모의 대전 · {map.Name} 3라운드 설치·주기·정산·복귀 통과");
            }
            Console.WriteLine($"TCP {rooms.Length}명 구조·방해 24종 · 원격 판정·속도·만료 {outcomes}건 일치");
            Console.WriteLine($"TCP {rooms.Length}명 코스 함정 12종 동시 피격·해제 · 원격 상태 {checks}건 일치");
        }

        private void SkipToRace()
        {
            foreach (var room in rooms) room.SkipBuild();
            WaitFor(RoomState.Countdown);
            Host.Poll(RoomSession.CountdownDuration);
            WaitFor(RoomState.Racing);
        }

        private void Round(CourseLayout map, int round)
        {
            WaitFor(RoomState.Building);
            var guest = guests[0];
            int slot = guest.LocalSlot;
            int expected = map.Devices.Count + round - 1;
            var target = map.Tiles.First(t => t.IsKinetic);
            guest.Place(DeviceKind.IceFloor, target.X, target.Z, 0, 0, 0);
            Wait(() => !guest.BuildPending, "거절 응답");
            if (rooms.Any(r => r.Devices.Count != expected || r.Players[slot].Credits != 8))
                throw new InvalidOperationException("동적 지형 설치 거절 또는 누적 장치 불일치");

            // 세 맵의 고정 출발대에 매 라운드 새 얼음을 놓고 비용과 소유자를 확인한다.
            guest.Place(DeviceKind.IceFloor, -2 + 3 * (round - 1), 4, 0, 0, 0);
            Wait(() => rooms.All(r => r.Devices.Count == expected + 1 && !r.BuildPending), "설치 승인");
            if (Host.Devices[expected].Owner != slot ||
                rooms.Any(r => r.Players[slot].Credits != 6 || !r.Devices.SequenceEqual(Host.Devices)))
                throw new InvalidOperationException("설치 승인 후 잔액 또는 장치 불일치");

            SkipToRace();
            // 경고 전후, 붕괴와 복귀, 열차와 회전교의 주기 경계에서 참가자가 받은 타일과 틱을 사용한다.
            foreach (int tick in new[] { 2, 124, 126, 158, 160, 238, 240, 298, 300, 478, 480 })
            {
                Host.Publish(tick);
                Wait(() => guests.All(r => r.SnapshotTick == tick), "틱 전송");
                foreach (var client in guests)
                for (int j = 0; j < map.Tiles.Count; ++j)
                {
                    var tile = map.Tiles[j];
                    if (!tile.IsKinetic) continue;
                    var copy = client.Layout.Tiles[j];
                    var state = new KineticMotion(copy.MotionKind, copy.Rotation, client.SnapshotTick);
                    if (!state.Equals(new KineticMotion(tile.MotionKind, tile.Rotation, tick)))
                        throw new InvalidOperationException($"{map.Name} 조각 {j} 틱 {tick} 불일치");
                }
            }
            for (int i = 0; i < rooms.Length; i++) Host.SetResult(i, default, false, false, true, 481);
            WaitFor(RoomState.RoundResult);
            if (rooms.Any(r => r.Players[0].Score != round * 100))
                throw new InvalidOperationException("라운드 정산 불일치");
            Host.Poll(RoomSession.ResultsDuration);
        }
    }
}
