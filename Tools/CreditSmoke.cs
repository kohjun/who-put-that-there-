using System;
using System.Numerics;

namespace WhoPutThatThere.Tools
{
    internal static partial class RoomSmoke
    {
        // 가속 시계에서는 정산과 다음 라운드 또는 최종 순위와 복귀가 한 번의 Poll에 도착한다.
        // 각 명단이 적용된 직후 검증해 중간 결과를 놓치지 않는다.
        private static void ObserveCreditRoster()
        {
            if (Room.State == RoomState.RoundResult)
            {
                Check(Room.Round == settled + 1 && Room.Count == count, "설치 코인 정산 순서");
                for (int i = 0; i < count; ++i)
                    Check(Player(i).Breakdown.Hit == 5 &&
                          Player(i).Score == Room.Round * (Math.Max(40, 100 - i * 20) + 5), "타격과 완주 합산");
                settled = Room.Round;
            }
            if (Room.State == RoomState.FinalResult)
            {
                Check(settled == 3 && Room.Count == count && Room.Standings[0] == 0 &&
                      Player(0).Score == 315, "설치 코인 최종 점수");
                finalSeen = true;
            }
        }

        // 여러 프로세스가 동시에 네 번씩 구매한다. 시간은 합성하지만 모든 승인은 실제 소켓을 거친다.
        private static void RunCreditMatch()
        {
            if (!Room.IsHost) Room.ObserveSmokeRoster(ObserveCreditRoster);
            Wait(() => Room.State == RoomState.Lobby && Room.Count == count, "입장");
            Check(Room.Options.Equals(MatchOptions.Default), "기본 설정 수신");
            if (Room.IsHost)
            {
                Wait(() => Room.CanStart, "준비");
                Room.StartMatch();
            }
            else Room.ToggleReady();
            int slot = Room.LocalSlot;
            for (int round = 1; round <= 3; ++round)
            {
                Wait(() => Room.Round == round && Room.State == RoomState.Building &&
                    Player(slot).Cards.Length == DeviceSpec.Count, "전체 장치 목록");
                Check(Room.CreditBuild && Player(slot).Credits == 8 && Player(slot).HitPoints == 0, "예산 초기화");
                for (int purchase = 0; purchase < 4; ++purchase)
                {
                    Room.Place(DeviceKind.IceFloor, -18 + slot * 2, 12 + round * 20 + purchase * 3, 0, 0, 0);
                    Wait(() => !Room.BuildPending, "호스트 차감");
                    Check(Player(slot).Credits == 6 - 2 * purchase, "승인당 2 코인");
                }
                Wait(() => Room.State == RoomState.Countdown || Room.State == RoomState.Racing, "전원 설치");
                Check(Room.BuiltCount == count && Room.Devices.Count == round * count * 4, "누적");
                for (int i = 0; i < count; ++i) Check(Player(i).Credits == 0, "모두 소진");
                Advance(3);
                Wait(() => Room.State == RoomState.Racing, "출발");
                Check(!Room.EliminationRace && !Room.BoostActive && Room.Remaining == 600, "10분 재도전");
                ConfirmStep(1);

                // 남의 얼음 위에서 움직인 뒤 떨어져도 다시 달리고 같은 장치에 점수를 또 주지 않는다.
                if (Room.IsHost)
                {
                    var sim = new DeviceSimulation(Room);
                    for (int i = 0; i < count; ++i)
                    {
                        var pose = new RunnerPose { Position = new Vector3(-18 + (i + 1) % count * 2, 0, 12 + round * 20),
                            Grounded = true, Velocity = Vector3.UnitZ };
                        sim.Resolve(1, i, ref pose, out _);
                        Room.SetResult(i, default, true, false, false, 2);
                        sim.Resolve(3, i, ref pose, out _);
                        Room.SetResult(i, pose, false, false, false, 3);
                    }
                    Room.Publish(3);
                }
                else Wait(() => Room.SnapshotTick == 3, "타격·재도전 동기화");
                for (int i = 0; i < count; ++i)
                    Check(Player(i).HitPoints == 5 && Player(i).Respawns == 1 && !Player(i).Done, "타격 중복 방지");
                ConfirmStep(2);
                if (Room.IsHost)
                {
                    for (int i = 0; i < count; ++i) Room.SetResult(i, default, false, false, true, 4);
                    Room.Poll(0);
                    ObserveCreditRoster();
                    Check(settled == round, "방장 정산");
                    Advance(7);
                }
                else Wait(() => settled == round, "참가자 정산");
            }
            if (Room.IsHost)
            {
                ObserveCreditRoster();
                Check(finalSeen, "방장 최종 순위");
                Room.ReturnToLobby();
                Wait(() => Room.Count == 1, "복귀 후 종료", allowDeparture: true);
            }
            else Wait(() => finalSeen && Room.State == RoomState.Lobby, "최종 순위와 복귀");
            Console.WriteLine($"설치 코인 대전 통과 · 슬롯 {slot} · 3라운드 · 장치 {count * 12}개 · 재도전과 타격 정산");
        }
    }
}
