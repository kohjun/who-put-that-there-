using System;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Threading;

namespace WhoPutThatThere
{
    // 독립 실행 검사에만 포함한다. 실제 수신기가 명단을 적용한 직후의 상태를 관찰한다.
    public sealed partial class RoomSession
    {
        internal void ObserveSmokeRoster(Action observe)
        {
            transport.Received += (_, bytes) =>
            {
                if (bytes.Length > 0 && bytes[0] == (byte)Packet.Roster) observe();
            };
        }
    }
}

namespace WhoPutThatThere.Tools
{
    // 서로 다른 프로세스가 TCP로만 게임 상태를 교환한다. 파일은 포트 번호를 전달할 때만 쓴다.
    internal static partial class RoomSmoke
    {
        private static RoomSession Room;
        private static int count;
        private static bool match, fullRosterSeen;

        private sealed class SmokeFailure : Exception
        {
            public SmokeFailure(string message) : base(message) { }
        }

        private static void Check(bool valid, string step)
        {
            if (!valid) throw new SmokeFailure($"{step}  {Room.State}, {Room.Round}라운드 " + (match ? "" : Room.Message));
        }

        private static RoomPlayer Player(int slot)
        {
            // Poll 도중 퇴장하면 기존 객체를 계속 소비하거나 null에 접근하지 않는다.
            if ((uint)slot >= RoomSession.Capacity || Room.Players[slot] == null)
                throw new SmokeFailure($"슬롯 {slot} 이탈 또는 누락 · {Room.State}, {Room.Round}라운드 · {Room.Count}/{count}명");
            return Room.Players[slot];
        }

        private static void Wait(Func<bool> ready, string step, bool allowDeparture = false)
        {
            var timeout = Stopwatch.StartNew();
            while (true)
            {
                // 출발 직전 이탈로 방이 대기실로 돌아가도 무응답으로 오인하지 않는다.
                if (Room.IsHost && !allowDeparture)
                {
                    if (Room.Count == count) fullRosterSeen = true;
                    else if (fullRosterSeen)
                    {
                        int missing = Array.FindIndex(Room.Players, player => player == null);
                        throw new SmokeFailure($"{step} 중 슬롯 {missing} 이탈 · {Room.Count}/{count}명");
                    }
                }
                if (timeout.ElapsedMilliseconds >= 12000)
                    throw new SmokeFailure($"{step} 12초 초과 · {Room.State}, {Room.Round}라운드 · {Room.Count}/{count}명");
                if (ready()) return;

                // 대기 중에는 소켓만 갱신한다. 가상 경기 시간은 시나리오가 명시적으로 전진시킨다.
                Room.Poll(0);
                Check(Room.State != RoomState.Menu, step);
                Thread.Sleep(1);
            }
        }

        private static void Advance(int seconds)
        {
            if (!Room.IsHost) return;
            for (int i = 0; i < seconds; ++i)
            {
                Room.Poll(1);
                for (int j = 0; j < 5; ++j)
                {
                    Room.Poll(0);
                    Thread.Sleep(1);
                }
            }
        }

        // 각 슬롯의 입력을 따로 대조한다. 시험용 위치와 점프·다이빙 값은 Unity 물리 결과가 아니다.
        private static MoveInput ActionAt(int slot, int tick)
        {
            var buttons = tick == 5 ? MoveButtons.Jump : tick == 6 ? MoveButtons.Dive : MoveButtons.Sprint;
            float x = (slot % 2 == 0 ? -1 : 1) * (slot + 1) / 16f;
            return new MoveInput(tick, x, tick <= 16 ? .5f : -.5f, buttons);
        }

        private static RunnerPose Probe(MoveInput action) => new RunnerPose
        {
            Position = new Vector3(action.X * action.Sequence, action.Sequence == 6 ? 1 : 0,
                                   action.Z * action.Sequence),
            Velocity = new Vector3(action.X, 0, action.Z),
            Yaw = action.X < 0 ? 315 : 45,
            Grounded = action.Sequence != 6,
            Dive = action.Buttons == MoveButtons.Dive ? .2f : 0
        };

        private static void Practice(LocalPair pair)
        {
            if (pair != null)
                Wait(() => { pair.Advance(.001); return Room.State == RoomState.Racing; }, "두 창 자동 시작");
            else
            {
                Wait(() => Room.State == RoomState.Lobby && Room.Count == count, "입장");
                if (Room.IsHost)
                {
                    Wait(() => Room.CanStart, "연습 준비");
                    Room.StartLocalPractice();
                }
                else Room.ToggleReady();
                Wait(() => Room.State == RoomState.Racing, "장치 없이 연습");
            }
            Check(!Room.IsMatch && Room.Count == count && Room.Devices.Count == 0, "연습 상태");
            int slot = Room.LocalSlot;
            for (int tick = 1; tick <= 30; tick++)
            {
                if (Room.IsHost)
                {
                    for (int i = 0; i < count; ++i)
                    {
                        var action = ActionAt(i, tick);
                        if (i != 0)
                        {
                            MoveInput received = default;
                            Wait(() => (received = Player(i).Consume()).Sequence == tick, "연습 입력");
                            Check(action.Equals(received), "이동·점프·다이빙 및 입력 소유권");
                            action = received;
                        }
                        Room.SetResult(i, Probe(action), false, false, false, tick);
                    }
                }
                else Room.Submit(ActionAt(slot, tick));
                if (tick % RoomSession.SnapshotInterval != 0) continue;
                if (Room.IsHost) Room.Publish(tick);
                else Wait(() => Room.SnapshotTick == tick, "연습 스냅샷");
                for (int i = 0; i < count; i++)
                {
                    var player = Player(i);
                    Check(player.Pose.Equals(Probe(ActionAt(i, tick))), "연습 위치·회전·다이빙");
                    Check(player.Acknowledged == (i == 0 ? 0 : tick), "입력 슬롯");
                }
            }

            if (Room.IsHost)
            {
                for (int i = 1; i < count; i++)
                    Wait(() => Player(i).Consume().Sequence == 31, "연습 수신 확인");
                Room.ReturnToLobby();
            }
            else Room.Submit(new MoveInput(31, 0, 0, MoveButtons.None));
            Wait(() => Room.State == RoomState.Lobby, "대기실 복귀");
            if (Room.IsHost) ObserveLocalRoster();
            Check(lobbySeen && !Room.CanStart && (Room.IsHost || !Player(slot).Ready), "재준비");
        }

        // 한 번의 Poll 안에서 복귀와 다른 참가자의 준비, 정산과 다음 카드가 연달아 올 수 있다.
        private static void ObserveLocalRoster()
        {
            if (Room.State == RoomState.Lobby && Room.RaceId == 2 && !lobbySeen)
            {
                Check(Room.SnapshotTick == 0 && Room.ReadyCount == 1 && Player(0).Ready, "연습 후 준비 초기화");
                lobbySeen = true;
            }
            if (Room.State == RoomState.RoundResult)
            {
                Check(Room.Round == settled + 1 && Room.Count == count, "라운드 정산 순서");
                Check(Room.SnapshotTick == 30 && Room.FinishCount == count, "결과표의 마지막 틱과 완주 인원");
                for (int i = 0; i < count; ++i)
                    Check(Player(i).Score == Room.Round * Math.Max(40, 100 - 20 * i) &&
                          Room.Standings[i] == i, "점수·순위");
                settled = Room.Round;
            }
            if (Room.State == RoomState.FinalResult)
            {
                Check(settled == RoomSession.MaxRounds && Room.Count == count, "최종 순위");
                winner = Room.Standings[0];
                winningScore = Player(winner).Score;
                Check(winner == 0 && winningScore == 100 * settled, "최종 우승자와 점수");
                finalSeen = true;
            }
        }

        private static void BuildRound(int round)
        {
            int slot = Room.LocalSlot;
            Wait(() => Room.Round == round && Room.State == RoomState.Building &&
                Player(slot).Cards.Length == 3, "카드");
            var hand = Player(slot).Cards;
            Check(hand[0] != hand[1] && hand[1] != hand[2] && hand[0] != hand[2], "서로 다른 카드 세 장");
            if (!Room.IsHost) Check(Player(0).Cards.Length == 0, "방장의 카드 비공개");
            // 전체 16인×5라운드에 한 칸에 들어가는 카드가 있고, 1라운드 첫 두 자리에는 망치가 있는 시드다.
            var kind = Array.IndexOf(hand, DeviceKind.RotatingHammer) >= 0 ? DeviceKind.RotatingHammer :
                Array.Find(hand, k => k == DeviceKind.JumpPad || k == DeviceKind.IceFloor ||
                    k == DeviceKind.FakeFloor || k == DeviceKind.Mine || k == DeviceKind.Pendulum ||
                    k == DeviceKind.Crusher || k == DeviceKind.ElectricFloor || k == DeviceKind.SpeedPad ||
                    k == DeviceKind.Banana || k == DeviceKind.Lava || k == DeviceKind.BlinkPlatform ||
                    k == DeviceKind.StickyFloor || k == DeviceKind.Bumper);
            // 귀속 검사는 반경 3.5m 안에 다른 망치가 없도록 8명씩 두 줄에 배치한다.
            int x = match ? -16 + slot % 8 * 4 : -18 + slot * 2;
            int z = match ? 12 + ((round - 1) * 2 + slot / 8) * 8 : 16 + (round - 1) * 12;
            if (kind == DeviceKind.FakeFloor || kind == DeviceKind.BlinkPlatform) z += 3;
            const int turn = 0;
            Check(Room.CanPlace(kind, x, z, turn, 0, 0, out var preview, out var reason), $"선택한 카드 {kind} ({x}, {z}) 배치 가능 {reason}");
            Room.Place(kind, x, z, turn, 0, 0);
            // 한 Poll에서 카운트다운과 출발을 연이어 수신할 수 있다.
            Wait(() => Room.State == RoomState.Countdown || Room.State == RoomState.Racing, "설치");
            int preset = match ? RoomSession.MaxPresetDevices : 0;
            Check(Room.Devices.Count == preset + round * count && Room.BuiltCount == count && !Room.BuildPending, "장치 수");
            int owners = 0;
            for (int i = preset + (round - 1) * count; i < Room.Devices.Count; i++)
            {
                var d = Room.Devices[i];
                Check(d.Round == round, "장치 라운드");
                if (d.Owner == slot) Check(d.Equals(preview), "미리보기와 설치 결과");
                owners |= 1 << d.Owner;
            }
            Check(owners == (1 << count) - 1, "소유자");
            Advance(3);
            Wait(() => Room.State == RoomState.Racing, "출발");
        }

        private static void Round(int round)
        {
            BuildRound(round);
            int slot = Room.LocalSlot;
            // 스냅샷마다 실제 입력 2건을 보내고 승인 번호를 대조한다. 위치는 합성한 값이다.
            for (int tick = 2; tick <= 30; tick += 2)
            {
                if (Room.IsHost)
                {
                    for (int i = 1; i < count; ++i)
                    {
                        Wait(() =>
                        {
                            var player = Player(i);
                            return player.Acknowledged == tick || player.Consume().Sequence == tick;
                        }, "명령");
                    }
                    for (int i = 0; i < count; ++i)
                    {
                        var pose = new RunnerPose { Grounded = true, Yaw = i * 20, Velocity = Vector3.UnitZ,
                            Position = new Vector3(i, 0, tick * 2 + i) };
                        Room.SetResult(i, pose, false, false, false, tick);
                    }
                    Room.Publish(tick);
                }
                else
                {
                    Room.Submit(new MoveInput(tick - 1, 0, 1, MoveButtons.Sprint));
                    Room.Submit(new MoveInput(tick, 0, 1, MoveButtons.Sprint));
                    Wait(() => Room.SnapshotTick == tick, "스냅샷");
                    Check(Player(slot).Acknowledged == tick, "승인");
                }
                for (int i = 0; i < count; ++i)
                    Check(Player(i).Pose.Position.Z == tick * 2 + i, "위치");
            }
            // 모든 참가자가 마지막 위치와 승인 순번을 대조한 뒤 정산으로 넘어간다.
            if (Room.IsHost)
            {
                for (int i = 1; i < count; ++i)
                {
                    Wait(() => Player(i).Consume().Sequence == 31, "마지막 스냅샷 확인");
                }
                for (int i = 0; i < count; ++i) Room.SetResult(i, Player(i).Pose, false, false, true);
                Wait(() => Room.State == RoomState.RoundResult, "방장 정산");
                ObserveLocalRoster();
                Advance(7);
            }
            else
            {
                Room.Submit(new MoveInput(31, 0, 0, MoveButtons.None));
                // 마지막 참가자의 수신만 늦춰 여러 상태가 한꺼번에 도착하는 경우도 검사한다.
                if (count > 2 && slot == count - 1 && round == 1)
                {
                    Room.Poll(0);
                    Thread.Sleep(80);
                }
                Wait(() => settled == round, "참가자 정산");
            }
        }

        public static int Main(string[] args)
        {
            try
            {
                count = int.Parse(args[0]);
                int id = int.Parse(args[1]);
                bool devices = args.Length > 3 && args[3] == "devices";
                bool credits = args.Length > 3 && args[3] == "credits";
                Room = new RoomSession(devices ? 1265 : 1869);
                match = args.Length > 3 && args[3] == "match";
                var field = new BuildField();
                if (credits) field.AddDeck(-20, 14, 9, 101, 0);
                else if (devices) field.AddDeck(-12, 12, 20, 32, .7f);
                else if (!match) for (int i = 0; i < 5; ++i) field.AddDeck(-20, 14, 15 + i * 12, 17 + i * 12, 0);
                var specs = new DeviceSpec[DeviceSpec.Count];
                for (int i = 0; i < specs.Length; i++) specs[i] = DeviceSpec.Default((DeviceKind)i);
                if (devices && id == 0) CustomizeDevices(specs);
                Room.ConfigureBuild(field, specs);
                LocalPair pair = null;
                if (match) OpenMockRoom(id, args[2]);
                else if (count == 2 && !credits)
                {
                    int port = 0;
                    if (id != 0)
                        Check(LocalPair.TryReadPort(new[] { LocalPair.JoinArgument, args[2] }, out port), "참가 포트");
                    pair = new LocalPair(Room, port, devices && id == 0);
                }
                else if (id == 0) Room.Host("방장", 0, 0);
                else Room.Join("로봇" + id, id, int.Parse(args[2]));
                if (id == 0)
                {
                    Check(Room.Port != 0, "방 생성");
                    if (!match && !credits && !devices) Check(Room.SetOptions(MatchOptions.Classic), "클래식 설정");
                    File.WriteAllText(args[2], Room.Port.ToString());
                }
                if (credits)
                {
                    RunCreditMatch();
                    return 0;
                }
                if (match)
                {
                    RunMockMatch();
                    return 0;
                }
                if (devices)
                {
                    DevicePractice(pair);
                    return 0;
                }
                if (!Room.IsHost) Room.ObserveSmokeRoster(ObserveLocalRoster);
                Practice(pair);
                if (id == 0)
                {
                    Wait(() => Room.CanStart, "준비");
                    Room.StartMatch();
                }
                else Room.ToggleReady();
                for (int r = 1; r <= RoomSession.MaxRounds; ++r) Round(r);
                // 참가자가 너무 일찍 소켓을 닫아 방장이 최종 결과를 보기 전에 혼자 남는 상황을 막는다.
                if (Room.IsHost)
                {
                    Wait(() => Room.State == RoomState.FinalResult, "방장 최종 순위");
                    ObserveLocalRoster();
                    Room.ReturnToLobby();
                    Wait(() => Room.Count == 1, "최종 결과 수신 후 전원 퇴장", allowDeparture: true);
                }
                else Wait(() => finalSeen && Room.State == RoomState.Lobby, "최종 순위와 복귀");
                Console.WriteLine($"PID {Process.GetCurrentProcess().Id}  슬롯 {Room.LocalSlot}  연습 30틱  대기실 복귀  장치 {count * settled}  스냅샷 75  1위 {winningScore}점");
                return 0;
            }
            catch (Exception error)
            {
                if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true")
                    Console.Error.WriteLine($"::error::TCP {count}명 · 슬롯 {Room.LocalSlot} · " +
                        (error is SmokeFailure ? error.Message : error.GetType().Name));
                if (match) Console.Error.WriteLine($"모의 대전 실패 · 로컬 슬롯 {Room.LocalSlot} · " +
                    (error is SmokeFailure ? error.Message : error.GetType().Name));
                else Console.Error.WriteLine(error);
                return 1;
            }
            finally { Room?.Dispose(); }
        }
    }
}
