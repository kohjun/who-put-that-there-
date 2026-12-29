using System;
using System.Numerics;

namespace WhoPutThatThere.Tools
{
    internal static partial class RoomSmoke
    {
        // 여러 프로세스가 동시에 네 번씩 구매한다. 시간은 합성하지만 모든 승인은 실제 소켓을 거친다.
        private static void RunCreditMatch()
        {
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
                    Player(slot).Cards.Length == 12, "전체 장치 목록");
                Check(Room.CreditBuild && Player(slot).Credits == 8 && Player(slot).HitPoints == 0, "예산 초기화");
                for (int purchase = 0; purchase < 4; ++purchase)
                {
                    Room.Place(DeviceKind.IceFloor, -18 + slot * 2, 12 + round * 20 + purchase * 3, 0, 0, 0);
                    Wait(() => !Room.BuildPending, "호스트 차감");
                    Check(Player(slot).Credits == 6 - 2 * purchase, "승인당 2 크레딧");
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
                }
                Wait(() => Room.State == RoomState.RoundResult, "정산");
                Check(Player(slot).Breakdown.Hit == 5 &&
                      Player(slot).Score == round * (Math.Max(40, 100 - slot * 20) + 5), "타격과 완주 합산");
                Advance(7);
            }
            Wait(() => Room.State == RoomState.FinalResult, "최종 순위");
            Check(Room.Standings[0] == 0 && Player(0).Score == 315, "최종 점수");
            if (Room.IsHost)
            {
                Room.ReturnToLobby();
                Wait(() => Room.Count == 1, "복귀 후 종료", allowDeparture: true);
            }
            else Wait(() => Room.State == RoomState.Lobby, "복귀");
            Console.WriteLine($"크레딧 대전 통과 · 슬롯 {slot} · 3라운드 · 장치 {count * 12}개 · 재도전과 타격 정산");
        }
    }
}
