using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace WhoPutThatThere.Tools
{
    // 개발자용 확장 검사. Unity 실행, 게임 저장 폴더, 실시간 경기 시계, 외부 서비스는 사용하지 않는다.
    internal static class WorkshopSmoke
    {
        public static int Run()
        {
            using var host = new RoomSession();
            using var guest = new RoomSession();
            host.Host("테스트", 0, 0);
            guest.Join("참가자", 1, host.Port);
            Wait(host, guest, () => guest.State == RoomState.Lobby);
            VerifyShop(host, guest);
            string folder = Directory.CreateTempSubdirectory("WPTT-").FullName;
            try { VerifyMaps(host, guest, new CourseLibrary(folder)); }
            finally { Directory.Delete(folder, true); }
            return 0;
        }

        private static void Wait(RoomSession host, RoomSession guest, Func<bool> ready)
        {
            var timer = Stopwatch.StartNew();
            while (!ready())
            {
                if (timer.ElapsedMilliseconds > 8000)
                    throw new TimeoutException($"호스트 {host.State} / 참가자 {guest.State} / {guest.BuildMessage}");
                host.Poll(0);
                guest.Poll(0);
                Thread.Sleep(1);
            }
        }

        private static void VerifyShop(RoomSession host, RoomSession guest)
        {
            // 한 장치에 한 구역을 준다. 공간이 서로 겹치지 않으므로 구매 조건만 독립적으로 검사한다.
            var map = CourseLayout.Empty();
            int budget = MatchOptions.Default.Credits;
            for (int i = 0; i < budget / MatchOptions.MinCredits; ++i)
                map.Tiles.Add(CourseTile.At(TileKind.Deck, 60 + i * 32, 90).Sized(16, 16));
            if (!host.SelectCourse(map, out var error)) throw new InvalidDataException(error);
            Wait(host, guest, () => guest.Layout != null && guest.RaceId == host.RaceId);

            var cart = new List<DeviceKind>();
            int orders = 0, purchases = 0;
            var seen = new HashSet<DeviceKind>();
            void Buy()
            {
                guest.ToggleReady();
                Wait(host, guest, () => host.CanStart);
                host.StartMatch();
                Wait(host, guest, () => guest.State == RoomState.Building &&
                    guest.Players[1].Cards.Length == DeviceSpec.Count);
                int coins = budget;
                for (int i = 0; i < cart.Count; ++i)
                {
                    var kind = cart[i];
                    int x = 60 + i * 32 + (NeedsGap(kind) ? 10 : 0);
                    guest.Place(kind, x, 90, 0, x + 4, 90, 0, 0);
                    Wait(host, guest, () => !guest.BuildPending);
                    coins -= RoomSession.DeviceCost(kind);
                    if (guest.Devices.Count != i + 1 || guest.Devices[i].Kind != kind ||
                        guest.Players[1].Credits != coins || host.Players[1].Credits != coins)
                        throw new InvalidDataException($"구매 {kind} / 잔액 {coins} / {guest.BuildMessage}");
                    seen.Add(kind);
                    ++purchases;
                }
                if (!guest.Players[1].Built || coins != 0 || !host.Devices.SequenceEqual(guest.Devices))
                    throw new InvalidDataException("설치 완료 또는 동기화 불일치");
                ++orders;
                host.ReturnToLobby();
                Wait(host, guest, () => guest.State == RoomState.Lobby && guest.RaceId == host.RaceId);
            }

            // 같은 종류의 반복 구매를 포함하되 설치 순서만 다른 경우는 한 번 센다.
            void Visit(int first, int remaining)
            {
                if (remaining == 0) { Buy(); return; }
                for (int i = first; i < DeviceSpec.Count; ++i)
                {
                    int cost = RoomSession.DeviceCost((DeviceKind)i);
                    if (cost < MatchOptions.MinCredits) throw new InvalidDataException("최소 설치 비용 미달");
                    if (cost > remaining) continue;
                    cart.Add((DeviceKind)i);
                    Visit(i, remaining - cost);
                    cart.RemoveAt(cart.Count - 1);
                }
            }

            Visit(0, budget);
            if (seen.Count != DeviceSpec.Count) throw new InvalidDataException("구매에서 빠진 장치가 있습니다.");
            Console.WriteLine($"설치 코인 {budget}개 조합 {orders}건, 승인 {purchases}건");
        }

        private static bool NeedsGap(DeviceKind kind) => kind == DeviceKind.MovingPlatform ||
            kind == DeviceKind.FakeFloor || kind == DeviceKind.BlinkPlatform;

        private static void VerifyMaps(RoomSession host, RoomSession guest, CourseLibrary library)
        {
            var random = new Random(404661);
            int attempts = 0, accepted = 0, portals = 0;
            var kinds = new HashSet<DeviceKind>();
            for (int k = 0; k < CourseLibrary.Slots; ++k)
            {
                var map = CourseLayout.Empty();
                map.Name = $"코스 {k + 1}";
                map.Tiles[0] = CourseTile.At(TileKind.Start, -195, -191, k * 5, k % 4);
                map.Tiles[1] = CourseTile.At(TileKind.Finish, -195, -191, 200, k % 4);
                for (int j = 0; j < 100; ++j)
                    map.Tiles.Add(CourseTile.At(TileKind.Deck, -100 + j % 5 * 32, -112 + j / 5 % 5 * 32,
                        10 + j / 25 * 60, random.Next(4), random.Next(8)).Sized(16, 16));

                using var lab = new RoomSession();
                if (!lab.StartLab(map, out var reason)) throw new InvalidDataException(reason);
                for (int n = 0; n < 900 && lab.Devices.Count < CourseCodec.MaxDevices; ++n)
                {
                    var kind = (DeviceKind)random.Next(DeviceSpec.Count);
                    var deck = map.Tiles[2 + random.Next(100)];
                    var other = map.Tiles[2 + random.Next(100)];
                    int turn = random.Next(4);
                    float x = deck.X + (NeedsGap(kind) && turn % 2 == 0 ? 10 : random.Next(-12, 13) * .5f);
                    float z = deck.Z + (NeedsGap(kind) && turn % 2 != 0 ? 10 : random.Next(-12, 13) * .5f);
                    ++attempts;
                    if (!lab.CanPlace(kind, x, z, turn, other.X, other.Z, out var p, out _, deck.Height, other.Height))
                        continue;
                    int before = lab.Devices.Count;
                    lab.Place(kind, x, z, turn, other.X, other.Z, p.Position.Y, p.Exit.Y);
                    if (lab.Devices.Count != before + 1) throw new InvalidDataException(lab.BuildMessage);
                    ++accepted;
                    kinds.Add(kind);
                    if (kind == DeviceKind.TeleportPortal && p.Exit.Y != p.Position.Y) ++portals;
                }

                var edits = new CourseWorkshop(lab);
                byte[] expected = CourseCodec.Encode(lab.Layout);
                bool Same(CourseLayout current) => expected.SequenceEqual(CourseCodec.Encode(current));
                if (lab.Devices.Count != CourseCodec.MaxDevices ||
                    !edits.Save(library, k, map.Name, false, out reason) ||
                    !library.Read(k, out var saved, out reason) || !Same(saved))
                    throw new InvalidDataException($"{k + 1}번 슬롯 / {reason}");

                // 물리 주행은 PlayMode에서 검증한다. 여기서는 완주 기록이 있는 편집기의 전송 경로만 다룬다.
                lab.SetLabPlaying(true);
                lab.SetResult(0, default, false, false, true);
                edits.RecordClear();
                lab.SetLabPlaying(false);
                if (!edits.TryExport(out var code) || !CourseWorkshop.TryReadCode(code, out var read) || !Same(read) ||
                    !host.SelectCourse(read, out reason) || !Same(host.Layout))
                    throw new InvalidDataException($"공유 코드 / {map.Name} / {reason}");
                Wait(host, guest, () => guest.Layout?.Name == map.Name);
                if (!Same(guest.Layout)) throw new InvalidDataException($"참가자 데이터 불일치 / {map.Name}");
            }
            if (kinds.Count != DeviceSpec.Count || portals == 0) throw new InvalidDataException("장치 또는 층간 포털 누락");
            Console.WriteLine($"슬롯 {CourseLibrary.Slots}개 왕복, {kinds.Count}종, {accepted}/{attempts}개 승인, 층간 포털 {portals}쌍");
        }
    }
}
