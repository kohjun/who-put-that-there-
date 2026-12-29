using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading.Tasks;

namespace WhoPutThatThere.Tools
{
    internal static partial class RoomSmoke
    {
        private static readonly int[] totals = new int[RoomSession.Capacity];
        private static int countdown, settled, winner, winningScore;
        private static bool finalSeen, lobbySeen;

        // 방장만 만든 지형을 전송한다. 각 4×4 상판의 왼쪽은 기본 장치 2개, 오른쪽은 경기 중 설치 칸이다.
        private static CourseLayout CreateTestCourse()
        {
            var course = CourseLayout.Empty();
            course.Name = "시험 조립 라인";
            for (int i = 0; i < RoomSession.Capacity * RoomSession.MaxRounds; ++i)
            {
                int x = -17 + i % 8 * 4, z = 12 + i / 8 * 8;
                course.Tiles.Add(CourseTile.At(TileKind.Step, x, z));
                for (int offset = -1; offset <= 1; offset += 2)
                    course.Devices.Add(new PlacedDevice
                    {
                        Kind = DeviceKind.JumpPad, Position = new Vector3(x - 1, 0, z + offset), Owner = -1
                    });
            }
            // 장치가 차지하지 않는 끝 구간에 새 조각을 모두 넣어 실제 전송과 재경기를 검사한다.
            course.Tiles.AddRange(new[]
            {
                CourseTile.At(TileKind.Ramp, -16, 93, 0, 1),
                CourseTile.At(TileKind.Stairs, -8, 93, 0, 3),
                CourseTile.At(TileKind.Truss, 0, 94, 2),
                CourseTile.At(TileKind.Piston, 5, 94, 1),
                CourseTile.At(TileKind.Flag, 0, 94, 2),
                CourseTile.At(TileKind.Sign, -8, 98, 2, 2),
                CourseTile.At(TileKind.Pinwheel, 6, 98, 3),
                CourseTile.At(TileKind.Balloon, 11, 95, -1)
            });
            return course;
        }

        private static void OpenMockRoom(int id, string argument)
        {
            // UGS 인증·Relay 할당은 호출하지 않는다. 방 규칙에는 로컬 TCP와 시험용 식별자만 넘긴다.
            bool host = id == 0;
            var link = host ? LoopbackTransport.Listen(0) : LoopbackTransport.Connect(int.Parse(argument));
            Room.ConnectOnlineAsync(host, "로봇" + id, id, (_, _) =>
                Task.FromResult<(IRoomTransport, string)>((link, "MOCK" + count))).GetAwaiter().GetResult();
            Check(Room.IsOnline && Room.IsHost == host, "온라인 방 경로");
            // 한 Poll에 결과표와 다음 라운드가 함께 올 수 있어 방이 각 메시지를 처리한 직후 검사한다.
            if (!host) link.Received += (_, _) => ObserveMatch();
            else
            {
                Check(Room.SetOptions(MatchOptions.Classic), "클래식 설정");
                Check(Room.SelectCourse(CreateTestCourse(), out _), "사용자 코스 선택");
                Room.StartMatch();
                Check(Room.State == RoomState.Lobby && !Room.CanStart && Room.ReadyCount == 1, "혼자 대전 시작 차단");
            }
        }

        private static void ObserveMatch()
        {
            if (Room.State == RoomState.Countdown) countdown = Room.RaceId - 2; // 첫 두 번호는 옵션과 코스 선택에 사용한다.
            if (Room.State == RoomState.RoundResult && settled < Room.Round)
            {
                Check(Room.Round == settled + 1 && Room.Count == count, "누락 없는 라운드 정산");
                VerifySettlement(++settled, true);
            }
            if (Room.State == RoomState.FinalResult && !finalSeen)
            {
                Check(settled == 5, "다섯 라운드 완료");
                VerifySettlement(5, false);
                winner = Room.Standings[0];
                winningScore = totals[winner];
                finalSeen = true;
            }
            if (Room.State == RoomState.Lobby && finalSeen && !lobbySeen)
            {
                Check(countdown == 6 && Room.Count == count && Room.ReadyCount == 1 &&
                      !Room.CanStart && !Room.IsMatch && Room.IsOnline && Room.Round == 0 &&
                      Room.Devices.Count == 0 && Room.BuiltCount == 0, "재대전 뒤 같은 방 대기실 복귀");
                lobbySeen = true;
            }
        }

        private static void RunMockMatch()
        {
            Wait(() => Room.State == RoomState.Lobby && Room.Count == count, "전원 입장");
            Check(Room.Layout?.Name == "시험 조립 라인" && Room.Layout.Tiles.Count == 90 &&
                  Room.Layout.Devices.Count == RoomSession.MaxPresetDevices && Room.RaceId == 2, "방장 코스 자동 수신");
            var expected = CreateTestCourse().Tiles;
            for (int i = 0; i < expected.Count; i++)
                Check(Room.Layout.Tiles[i].Equals(expected[i]), $"코스 조각 {i} 위치·회전·높이");
            int slot = Room.LocalSlot;
            if (Room.IsHost)
            {
                Wait(() => Room.CanStart && Room.ReadyCount == count, "방장 포함 전원 준비");
                Room.StartLocalPractice();
                Check(Room.State == RoomState.Lobby, "인터넷 방에서 로컬 전용 연습 차단");
                Room.StartMatch();
            }
            else
            {
                Check(!Room.CanStart && !Player(slot).Ready, "참가자 대기");
                // 참가자의 단독 시작은 무시되고 준비 패킷을 보낸 뒤에만 참가한다.
                Room.StartMatch();
                Check(Room.State == RoomState.Lobby, "방장만 시작");
                Room.ToggleReady();
            }

            for (int round = 1; round <= 5; ++round)
            {
                BuildRound(round);
                Check(Room.IsOnline && Room.IsMatch && Room.ReadyCount == count &&
                      (Room.IsHost || countdown == round), "모의 인터넷 대전 출발");
                RaceScenario(round);
                if (Room.IsHost)
                {
                    Wait(() => Room.State == RoomState.RoundResult, "호스트 정산");
                    ObserveMatch();
                    Advance(7);
                }
                else Wait(() => settled == round, "참가자 정산");
            }

            if (Room.IsHost)
            {
                Check(Room.State == RoomState.FinalResult, "최종 결과");
                ObserveMatch();
                Room.Rematch();
            }
            Wait(() => finalSeen && Room.State == RoomState.Building && Room.RaceId == 8 &&
                Player(slot).Cards.Length == 3, "재대전 카드");
            Check(Room.Round == 1 && Room.Devices.Count == RoomSession.MaxPresetDevices, "재대전 장치 초기화");
            for (int i = 0; i < Room.Devices.Count; ++i)
                Check(Room.Devices[i].Owner == -1 && Room.Devices[i].Equals(Room.Layout.Devices[i]), "기본 장치만 복구");
            for (int i = 0; i < count; i++)
            {
                var p = Player(i);
                Check(!p.Done && !p.TimedOut && p.Score == 0 && p.RoundScore == 0 &&
                      p.LastDevice == -1 && p.EliminatedBy == -1, "재대전 점수·귀속 초기화");
            }
            Room.SkipBuild();
            if (Room.IsHost)
            {
                Wait(() => Room.State == RoomState.Countdown, "재대전 카운트다운");
                ObserveMatch();
                Room.ReturnToLobby();
                ObserveMatch();
                Check(lobbySeen, "방장 대기실 복귀");
                Wait(() => Room.Count == 1, "복귀 확인 후 전원 퇴장", allowDeparture: true);
            }
            else Wait(() => lobbySeen, "모의 대전 대기실 복귀");
            Console.WriteLine($"모의 온라인 대전 통과 · 로컬 TCP · PID {Process.GetCurrentProcess().Id} · 슬롯 {slot} · " +
                $"사용자 맵 기본 {RoomSession.MaxPresetDevices}개 + 5라운드 장치 {count * 5}개 · 추락·시간 초과·귀속·정산 · 1위 슬롯 {winner} {winningScore}점 · 재대전·복귀");
        }

        // 실제 참가자 입력을 확인한 후에만 호스트 시계를 진행한다. 전송 지연으로 상태 검사를 건너뛰지 않는다.
        private static void ConfirmStep(int sequence)
        {
            if (!Room.IsHost)
            {
                Room.Submit(ActionAt(Room.LocalSlot, sequence));
                return;
            }
            for (int i = 1; i < count; i++)
            {
                MoveInput received = default;
                Wait(() => (received = Player(i).Consume()).Sequence == sequence, "참가자 입력 확인");
                Check(received.Equals(ActionAt(i, sequence)), "슬롯별 입력");
            }
        }

        // 첫 라운드에 남긴 장치를 다음 라운드에도 밟는다. 번호는 실제 설치 승인 순서에서 찾는다.
        private static int Contact(int round, int slot)
        {
            int owner = round switch
            {
                2 or 5 when slot == 0 => 1,
                3 when slot > 0 => slot == 1 ? 1 : 0,
                4 when slot > 0 => 0,
                _ => -1
            };
            if (owner < 0) return -1;
            for (int i = RoomSession.MaxPresetDevices; i < RoomSession.MaxPresetDevices + count; i++)
                if (Room.Devices[i].Round == 1 && Room.Devices[i].Owner == owner) return i;
            throw new SmokeFailure("지난 라운드 장치 누락");
        }

        private static void RaceScenario(int round)
        {
            int sequence = 1;
            ConfirmStep(sequence);
            // 4라운드는 90초 만료 직전까지 진행한다. 통신 무응답 제한보다 짧은 간격으로 양쪽을 동기화한다.
            if (round == 4)
                for (int time = 8; time <= 88; time += 8)
                {
                    int at = time * RoomSession.TickRate;
                    if (Room.IsHost)
                    {
                        Room.Poll(8);
                        Check(Room.State == RoomState.Racing && Room.Remaining == Room.Options.RaceSeconds - time,
                            $"가상 레이스 시계 {time}초 · 남은 시간 {Room.Remaining:F3}초");
                        Room.Publish(at);
                    }
                    else Wait(() => Room.SnapshotTick == at, "시간 초과 직전까지 동기화");
                    ConfirmStep(++sequence);
                }

            int tick = round == 4 ? 88 * RoomSession.TickRate + 1 : 6;
            if (Room.IsHost)
            {
                var sim = new DeviceSimulation(Room);
                for (int i = 0; i < count; i++)
                {
                    int index = Contact(round, i);
                    if (index < 0) continue;
                    var pose = new RunnerPose { Position = Room.Devices[index].Position, Grounded = true };
                    sim.Resolve(tick, i, ref pose, out _);
                    Room.SetResult(i, pose, false, false, false, tick);
                }
                Room.Publish(tick);
            }
            else Wait(() => Room.SnapshotTick == tick, "장치 접촉 수신");
            for (int i = 0; i < count; i++)
            {
                int index = Contact(round, i);
                var player = Player(i);
                Check(player.LastDevice == index &&
                      player.LastDeviceTick == (index < 0 ? 0 : tick), "판정 전 장치 접촉");
            }
            ConfirmStep(++sequence);
            if (!Room.IsHost) return;

            // 1은 전원 완주, 2는 선두 추락, 3은 자폭과 함정 상한, 4는 시간 초과, 5는 귀속 만료 후 추락이다.
            int end = tick + (round == 5 ? 6 * RoomSession.TickRate : 1);
            for (int i = 0; i < count; i++)
            {
                int slot = round == 5 ? count - 1 - i : i;
                if (round == 4 && slot > 0) continue;
                bool fell = Contact(round, slot) >= 0;
                var pose = new RunnerPose { Position = new Vector3(slot, fell ? -10 : 0, 112) };
                Room.SetResult(slot, pose, fell, false, !fell, end);
            }
            Room.Publish(end);
            if (round == 4)
            {
                // 응답 대기와 분리한 시계에서도 만료 직전·직후 판정을 모두 확인한다.
                Check(Room.Remaining == 2 && Player(0).FinishPlace == 1, "88초 완주");
                Room.Poll(1.999);
                Check(Room.State == RoomState.Racing && !Player(1).Done, "90초 직전 조기 탈락 금지");
                Room.Poll(.002);
                Check(Room.State == RoomState.RoundResult && Player(1).TimedOut, "90초 만료 정산");
            }
        }

        // 실제 점수 계산기를 재사용하지 않고 이 시나리오에서 기대하는 항목별 점수를 비교한다.
        private static void VerifySettlement(int round, bool accumulate)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Player(i);
                int place = round switch
                {
                    1 => i + 1,
                    2 => i,
                    3 or 4 => i == 0 ? 1 : 0,
                    _ => i == 0 ? 0 : count - i
                };
                bool timedOut = round == 4 && i > 0;
                int credit = round == 2 || round == 3 ? Contact(round, i) : -1;
                Check(p.FinishPlace == place && p.Eliminated == (place == 0) && p.TimedOut == timedOut &&
                    p.Falls == (place == 0 && !timedOut ? 1 : 0) && p.EliminatedBy == credit, "완주·추락·시간 초과·귀속");
                var details = p.Breakdown;
                int finish = place == 0 ? 0 : Math.Max(40, 120 - place * 20);
                int trap = round == 2 && i == 1 ? 20 : round == 3 && i == 0 ? Math.Min(60, (count - 2) * 20) : 0;
                int leader = round == 2 && i == 1 ? 30 : 0;
                int solo = place == 1 && (round == 3 || round == 4 || (count == 2 && round != 1)) ? 50 : 0;
                int self = round == 3 && i == 1 ? -10 : 0;
                // 타격은 추락 귀속이 만료되거나 레이스가 시간 초과되어도 유효하다.
                int hit = (round == 2 || round == 5) && i == 1 ? 5 :
                    round == 3 && i == 0 ? Math.Min(30, (count - 2) * 5) :
                    round == 4 && i == 0 ? Math.Min(30, (count - 1) * 5) : 0;
                int points = finish + trap + leader + solo + self + hit;
                if (accumulate) totals[i] += points;
                Check(details.Base == finish && details.Hit == hit && details.Trap == trap && details.Leader == leader &&
                      details.Solo == solo && details.Self == self && p.RoundScore == points &&
                      p.Score == totals[i], $"슬롯 {i} 항목별 점수와 누계");
            }
            for (int i = 0; i < count; i++)
            {
                int rank = 0;
                for (int j = 0; j < count; j++)
                    if (totals[j] > totals[i] || (totals[j] == totals[i] && j < i)) ++rank;
                Check(Room.Standings[rank] == i, "동점 순서를 포함한 순위");
            }
        }
    }
}
