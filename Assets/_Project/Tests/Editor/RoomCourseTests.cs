using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class RoomCourseTests
    {
        private static CourseLayout WithPad()
        {
            var map = CourseLayout.Template();
            map.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.JumpPad, Position = new Vector3(5, 20, 43), Owner = 0, Round = 4
            });
            return map;
        }

        [Test]
        public void LabCanEditAllSixDevicesAndReplayWithoutOpeningASocket()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(CourseLayout.Template(), out var reason), Is.True, reason);
            Assert.That(room.Port, Is.Zero);
            Assert.That(room.IsHost && room.IsLab && !room.IsOnline, Is.True);
            Assert.That(room.Count, Is.EqualTo(1));
            Assert.That(room.Players[0].Cards, Is.EqualTo(Enum.GetValues(typeof(DeviceKind))));
            int first = room.RaceId;
            room.Poll(3600);
            room.SkipBuild();
            Assert.That(room.State, Is.EqualTo(RoomState.Building));
            room.Place(DeviceKind.JumpPad, 0, 13, 0, 0, 0);
            room.Place(DeviceKind.FakeFloor, 0, 19, 0, 0, 0);
            room.Place(DeviceKind.MovingPlatform, 4, 20, 0, 0, 0);
            room.Place(DeviceKind.RotatingHammer, 0, 24, 0, 0, 0);
            room.Place(DeviceKind.IceFloor, 0, 35, 0, 0, 0);
            room.Place(DeviceKind.TeleportPortal, 0, 54, 1, 0, 89);
            Assert.That(room.Devices.Count, Is.EqualTo(6), room.BuildMessage);
            Assert.That(room.Layout.Devices, Is.EqualTo(room.Devices));
            Assert.That(room.Players[0].Built, Is.False);
            room.Place(DeviceKind.IceFloor, 0, 89, 0, 0, 0);
            Assert.That(room.BuildMessage, Is.Not.Empty);
            Assert.That(room.Devices.Count, Is.EqualTo(6));

            room.SetLabPlaying(true);
            Assert.That(room.RaceId, Is.GreaterThan(first));
            Assert.That(room.State, Is.EqualTo(RoomState.Racing));
            Assert.That(room.RemoveLabDevice(0), Is.False);
            Assert.That(room.SetLabLayout(WithPad(), out _), Is.False);
            var simulation = new DeviceSimulation(room);
            var pose = new RunnerPose { Position = room.Devices[0].Position, Grounded = true };
            simulation.Resolve(1, 0, ref pose, out _);
            Assert.That(pose.Vertical, Is.GreaterThan(0));
            pose = new RunnerPose { Position = room.Devices[1].Position, Grounded = true };
            simulation.Resolve(2, 0, ref pose, out _);
            Assert.That(room.TriggerTicks[1], Is.EqualTo(2));
            room.SetResult(0, pose, true, false, false);
            Assert.That(room.Players[0].Respawns, Is.EqualTo(1));
            room.SetResult(0, pose, false, false, true);
            room.Publish(4);
            Assert.That(room.FinishCount, Is.EqualTo(1));
            room.SetLabPlaying(true);
            Assert.That(room.SnapshotTick, Is.Zero);
            Assert.That(room.TriggerTicks[1], Is.EqualTo(-1));
            Assert.That(room.Players[0].Done, Is.False);
            room.SetLabPlaying(false);
            Assert.That(room.State, Is.EqualTo(RoomState.Building));
            Assert.That(room.Devices.Count, Is.EqualTo(6));
            Assert.That(room.RemoveLabDevice(5), Is.True);
            Assert.That(room.RemoveLabDevice(5), Is.False);
            Assert.That(room.CanPlace(DeviceKind.IceFloor, 0, 89, 0, 0, 0, out _, out _), Is.True);
            Assert.That(room.Layout.Devices, Is.EqualTo(room.Devices));
            room.Leave();
            Assert.That(room.IsLab, Is.False);
            Assert.That(room.Layout, Is.Null);
            Assert.That(room.Devices, Is.Empty);
            room.Host("방장", 0, 0);
            Assert.That(room.State, Is.EqualTo(RoomState.Lobby));
        }

        [Test]
        public void PreviewAndInvalidEditsPreserveOriginalTerrainAndDevices()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(null, out _), Is.True);
            Assert.That(room.Layout, Is.Not.Null);
            var original = room.Layout;
            int race = room.RaceId;
            var map = WithPad();
            Assert.That(room.CanUseLayout(map, out var reason), Is.True, reason);
            Assert.That(room.Layout, Is.SameAs(original));
            Assert.That(room.Devices, Is.Empty);
            Assert.That(room.SetLabLayout(map, out reason), Is.True, reason);
            var approved = room.Layout;
            Assert.That(room.Devices[0].Position.Y, Is.EqualTo(1));
            Assert.That(room.Devices[0].Owner, Is.EqualTo(-1));
            Assert.That(map.RemoveAt(map.IndexAt(5, 43)), Is.True);
            Assert.That(room.CanUseLayout(map, out _), Is.False);
            Assert.That(room.SetLabLayout(map, out _), Is.False);
            Assert.That(room.Layout, Is.SameAs(approved));
            Assert.That(room.RaceId, Is.EqualTo(race));
            Assert.That(room.Devices, Is.EqualTo(approved.Devices));
        }

        [Test]
        public void OriginalMapAndLocalSettingsReturnAfterLeavingACustomRoom()
        {
            using var host = new RoomSession();
            using var client = new RoomSession();
            var field = new BuildField();
            field.AddDeck(-3, 3, 26, 32, .75f);
            var settings = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < settings.Length; ++i) settings[i] = DeviceSpec.Default((DeviceKind)i);
            client.ConfigureBuild(field, settings);
            settings[(int)DeviceKind.IceFloor].Braking = .23f;
            host.ConfigureBuild(field, settings);
            host.Host("방장", 0, 0);
            Assert.That(host.SelectCourse(WithPad(), out _), Is.True);
            client.Join("손님", 1, host.Port);
            Until(() => client.State == RoomState.Lobby, host, client);
            Assert.That(client.Spec(DeviceKind.IceFloor).Braking, Is.EqualTo(.23f));
            client.Leave();
            Assert.That(client.StartLab(null, out _), Is.True);
            Assert.That(client.Spec(DeviceKind.IceFloor).Braking, Is.EqualTo(DeviceSpec.Default(DeviceKind.IceFloor).Braking));
            client.Place(DeviceKind.IceFloor, 0, 29, 0, 0, 0);
            Assert.That(client.Devices.Count, Is.EqualTo(1), client.BuildMessage);
            Assert.That(client.Devices[0].Position.Y, Is.EqualTo(.75f));
        }

        private static void Until(Func<bool> condition, params RoomSession[] rooms)
        {
            var timeout = Stopwatch.StartNew();
            while (!condition())
            {
                foreach (var room in rooms) room.Poll(0);
                if (timeout.ElapsedMilliseconds > 5000) Assert.Fail("코스 전송 시간 초과");
                Thread.Sleep(1);
            }
        }

        [Test]
        public void SharedSignalsSurviveLavaRecoveryAndDoNotReplaceOtherDeviceTriggers()
        {
            using var host = new RoomSession();
            using var guest = new RoomSession();
            var map = CourseLayout.Template();
            map.Devices.Add(new PlacedDevice { Kind = DeviceKind.Lava, Position = new Vector3(0, 0, 13) });
            map.Devices.Add(new PlacedDevice { Kind = DeviceKind.FakeFloor, Position = new Vector3(0, 0, 19) });
            host.Host("방장", 0, 0);
            Assert.That(host.SelectCourse(map, out var reason), Is.True, reason);
            guest.Join("손님", 1, host.Port);
            Until(() => guest.State == RoomState.Lobby, host, guest);
            guest.ToggleReady();
            Until(() => host.CanStart, host, guest);
            host.StartMatch();
            Until(() => guest.State == RoomState.Building, host, guest);
            host.SkipBuild();
            guest.SkipBuild();
            Until(() => host.State == RoomState.Countdown, host, guest);
            host.Poll(RoomSession.CountdownDuration);
            Until(() => guest.State == RoomState.Racing, host, guest);

            var effects = new DeviceSimulation(host);
            var pose = new RunnerPose { Position = host.Devices[1].Position, Grounded = true };
            effects.Resolve(1, 0, ref pose, out _);
            Assert.That(host.TriggerTicks[0], Is.EqualTo(-1));
            pose.Position = host.Devices[0].Position;
            effects.Resolve(2, 1, ref pose, out _);
            Assert.That(effects.LethalHit(2, 1), Is.True);
            host.SetResult(1, default, true, false, false, 2);
            host.Publish(2);
            Until(() => guest.SnapshotTick == 2, host, guest);
            Assert.That(guest.Players[1].Respawns, Is.EqualTo(1));
            Assert.That(guest.Players[1].LastDevice, Is.EqualTo(-1));
            Assert.That(guest.TriggerTicks[0], Is.EqualTo(2));
            Assert.That(guest.TriggerTicks[1], Is.EqualTo(1));

            // 보호 중에는 분출 시각을 갱신하지 않는다. 다음 스냅샷에도 두 기록이 함께 남는다.
            effects.Resolve(3, 1, ref pose, out _);
            Assert.That(effects.LethalHit(3, 1), Is.False);
            host.Publish(4);
            Until(() => guest.SnapshotTick == 4, host, guest);
            Assert.That(guest.TriggerTicks[0], Is.EqualTo(2));
            Assert.That(guest.TriggerTicks[1], Is.EqualTo(1));
        }

        [Test]
        public void HostSwapsSixDistrictsRethemesSameCourseAndResetsSky()
        {
            using var host = new RoomSession();
            using var guest = new RoomSession();
            host.Host("방장", 0, 0);
            guest.Join("손님", 1, host.Port);
            Until(() => guest.State == RoomState.Lobby, host, guest);
            for (int i = 1; i <= OfficialCourses.Count; ++i)
            {
                var theme = (CourseTheme)i;
                Assert.That(host.SelectCourse(OfficialCourses.Create(theme), out var reason), Is.True, reason);
                Until(() => guest.RaceId == host.RaceId, host, guest);
                Assert.That(guest.Layout.Theme, Is.EqualTo(theme));
                Assert.That(guest.Layout.Tiles, Is.EqualTo(host.Layout.Tiles));
                Assert.That(guest.Layout.Devices, Is.EqualTo(host.Layout.Devices));
            }
            int previous = host.RaceId;
            var same = host.Layout.Clone();
            same.Theme = CourseTheme.Bubble;
            Assert.That(host.SelectCourse(same, out _), Is.True);
            Assert.That(host.RaceId, Is.Not.EqualTo(previous));
            Until(() => guest.RaceId == host.RaceId, host, guest);
            Assert.That(guest.Layout.Theme, Is.EqualTo(same.Theme));
            Assert.That(host.SelectCourse(null, out _), Is.True);
            Until(() => guest.RaceId == host.RaceId, host, guest);
            Assert.That(guest.Layout, Is.Null);
        }

        [Test]
        public void LongestTunedMapAndAllPortalsFitOnePacketAndReachLateJoiners()
        {
            var map = CourseLayout.Empty();
            map.Name = new string('섬', CourseLayout.MaxNameLength);
            void Portal(int x, int z) => map.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.TeleportPortal, Owner = -1,
                Position = new Vector3(x - 3, 0, z), Exit = new Vector3(x + 3, 0, z)
            });
            for (int i = 0; i < CourseLayout.MaxTiles - 2; ++i)
            {
                int x = -224 + i % 16 * 30, z = -236 + i / 16 * 24;
                map.Tiles.Add(CourseTile.At(TileKind.RoundIsland, x, z).Shaped(20, 20, 0, 0));
                Portal(x, z - 3);
                if (i < 2) Portal(x, z + 3);
            }
            var encoded = CourseCodec.Encode(map);
            Assert.AreEqual(CourseCodec.MaxBytes, encoded.Length);
            Assert.LessOrEqual(encoded.Length + 1, RoomOutbox.MaxPayload);
            Assert.IsTrue(CourseWorkshop.TryReadCode("WPTT9-" + Convert.ToBase64String(encoded), out var copy));

            using var host = new RoomSession();
            using var guest = new RoomSession();
            using var late = new RoomSession();
            host.Host("방장", 0, 0);
            guest.Join("손님", 1, host.Port);
            Until(() => guest.State == RoomState.Lobby, host, guest);
            Assert.IsTrue(host.SelectCourse(copy, out var reason), reason);
            Until(() => guest.RaceId == host.RaceId, host, guest);
            Assert.AreEqual(encoded, CourseCodec.Encode(guest.Layout));
            guest.ToggleReady();
            Until(() => host.CanStart, host, guest);
            int raceId = host.RaceId;
            // 장치와 좌표는 그대로 두고 곡률만 변경해도 맵을 다시 승인해야 한다.
            map.Tiles[2] = map.Tiles[2].Shaped(20, 20, 3, 0);
            Assert.IsTrue(host.SelectCourse(map, out reason), reason);
            Assert.AreNotEqual(raceId, host.RaceId);
            Assert.IsFalse(host.CanStart);
            late.Join("추가", 2, host.Port);
            Until(() => guest.RaceId == host.RaceId && late.State == RoomState.Lobby, host, guest, late);
            var changed = CourseCodec.Encode(map);
            Assert.AreEqual(changed, CourseCodec.Encode(guest.Layout));
            Assert.AreEqual(changed, CourseCodec.Encode(late.Layout));
        }

        [TestCase(CourseTheme.Candy, -62, 106, 18)]
        [TestCase(CourseTheme.Midnight, 26, 126, 2)]
        [TestCase(CourseTheme.Express, 29, 153, 0)]
        public void GuestCanPlaceAboveHostInsideTheSameGallery(CourseTheme theme, int x, int z, int y)
        {
            using var host = new RoomSession();
            using var guest = new RoomSession();
            host.Host("방장", 0, 0);
            Assert.That(host.SelectCourse(OfficialCourses.Create(theme), out var reason), Is.True, reason);
            guest.Join("손님", 1, host.Port);
            Until(() => guest.State == RoomState.Lobby, host, guest);
            Assert.That(guest.Layout.Tiles, Is.EqualTo(host.Layout.Tiles));
            guest.ToggleReady();
            Until(() => host.CanStart, host, guest);
            host.StartMatch();
            Until(() => guest.State == RoomState.Building, host, guest);
            int count = host.Devices.Count;
            host.Place(DeviceKind.IceFloor, x, z, 0, 0, 0, y, 0);
            guest.Place(DeviceKind.IceFloor, x, z, 0, 0, 0, y + 6, 0);
            Until(() => guest.Devices.Count == count + 2, host, guest);
            Assert.That(guest.Devices, Is.EqualTo(host.Devices));
            Assert.That(guest.Devices[count].Position.Y, Is.EqualTo(y));
            Assert.That(guest.Devices[count + 1].Position.Y, Is.EqualTo(y + 6));
            Assert.That(guest.Devices[count + 1].Owner, Is.EqualTo(guest.LocalSlot));
        }

        [Test]
        public void CourseReplacesReadinessOnceAndReachesLateJoinersBeforeRace()
        {
            using var host = new RoomSession();
            using var client = new RoomSession();
            using var late = new RoomSession();
            host.Host("방장", 0, 0);
            Assert.That(host.SetOptions(MatchOptions.Classic), Is.True);
            client.Join("손님", 1, host.Port);
            Until(() => client.State == RoomState.Lobby, host, client);
            Assert.That(client.SelectCourse(WithPad(), out _), Is.False);
            client.ToggleReady(); // 현재 맵의 준비 요청은 새 맵에서 효력을 잃는다.
            var preset = WithPad();
            Assert.That(host.SelectCourse(preset, out var reason), Is.True, reason);
            preset.Devices.Clear();
            Until(() => client.RaceId == host.RaceId, host, client);
            Assert.That(client.Layout.Devices, Is.EqualTo(host.Layout.Devices));
            Assert.That(client.Layout.Tiles, Is.EqualTo(host.Layout.Tiles));
            Assert.That(client.Layout.Devices.Count, Is.EqualTo(1));
            Assert.That(host.CanStart, Is.False);
            client.ToggleReady();
            Until(() => host.CanStart && client.ReadyCount == 2, host, client);
            int revision = host.RaceId;
            Assert.That(host.SelectCourse(WithPad(), out _), Is.True);
            Assert.That(host.RaceId, Is.EqualTo(revision));
            Assert.That(host.CanStart, Is.True);

            late.Join("다음", 2, host.Port);
            Until(() => late.State == RoomState.Lobby, host, client, late);
            Assert.That(late.Layout.Name, Is.EqualTo(host.Layout.Name));
            Assert.That(late.Layout.Devices, Is.EqualTo(host.Layout.Devices));
            late.ToggleReady();
            Until(() => host.CanStart, host, client, late);
            host.StartMatch();
            Until(() => late.State == RoomState.Building && client.State == RoomState.Building, host, client, late);
            Assert.That(host.SelectCourse(null, out _), Is.False);
            Assert.That(late.Devices, Is.EqualTo(host.Devices));
            Assert.That(client.Devices[0].Round, Is.Zero);
            foreach (var room in new[] { host, client, late }) room.SkipBuild();
            Until(() => host.State == RoomState.Countdown, host, client, late);
            host.Poll(3);
            Until(() => late.State == RoomState.Racing, host, client, late);
            var pose = new RunnerPose { Position = host.Devices[0].Position, Grounded = true };
            new DeviceSimulation(host).Resolve(1, 1, ref pose, out _);
            host.SetResult(1, pose, true, false, false, 2);
            host.SetResult(0, default, false, false, true);
            host.SetResult(2, default, false, false, true);
            host.Publish(2);
            Until(() => late.State == RoomState.RoundResult, host, client, late);
            Assert.That(late.Players[1].EliminatedBy, Is.Zero);
            Assert.That(late.Players[0].Score, Is.EqualTo(100));
            Assert.That(late.Players[0].Breakdown.Trap, Is.Zero);
            host.ReturnToLobby();
            Until(() => late.State == RoomState.Lobby, host, client, late);
            Assert.That(late.Layout, Is.Not.Null);
            Assert.That(late.Devices, Is.Empty);
            Assert.That(host.SelectCourse(null, out _), Is.True);
            Until(() => late.Layout == null && client.Layout == null, host, client, late);
            Assert.That(host.Layout, Is.Null);
        }
    }
}
