using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class RoomOutfitTests
    {
        // 방장에게 잘못된 요청을 보내거나 실제 전송 직전의 명단 크기를 측정한다.
        private sealed class Wire : IRoomTransport
        {
            public int Port => 0;
            public event Action<int> Connected;
            public event Action<int, byte[]> Received;
            public event Action<int> Disconnected;
            public int Closed;
            public byte[] Roster, Definitions;
            public void Poll() { }
            public void Dispose() { }
            public void Close(int peer)
            {
                Closed++;
                Disconnected?.Invoke(peer);
            }

            public bool Send(int peer, byte[] payload)
            {
                if (payload[0] == (byte)Packet.Roster) Roster = (byte[])payload.Clone();
                if (payload[0] == (byte)Packet.Definitions) Definitions = (byte[])payload.Clone();
                return true;
            }

            public void Deliver(int peer, byte[] payload) => Received?.Invoke(peer, payload);

            public void Ask(int peer, int version, byte? outfit)
            {
                Connected?.Invoke(peer);
                using var bytes = new MemoryStream();
                using var writer = new BinaryWriter(bytes, RoomProtocol.Utf8);
                writer.Write((byte)Packet.Hello);
                writer.Write(version);
                writer.Write(new string('별', 12));
                writer.Write((byte)0);
                if (outfit.HasValue) writer.Write(outfit.Value);
                Deliver(peer, bytes.ToArray());
            }
        }

        [Test]
        public void EveryVariantRoundTripsAndInvalidValuesDoNotReplaceSavedChoice()
        {
            using var room = new RoomSession();
            for (byte i = 0; i < 36; i++)
            {
                Assert.That(room.SelectOutfit(i), Is.True);
                Assert.That(RoomOutfit.Encode(i % 4, i / 4 % 3, i / 12), Is.EqualTo(i));
                Assert.That(RoomOutfit.Encode(RoomOutfit.Head(i), RoomOutfit.Eyes(i), RoomOutfit.Suit(i)), Is.EqualTo(i));
            }
            Assert.That(room.SelectOutfit(RoomOutfit.Count), Is.False);
            Assert.That(room.SelectOutfit(255), Is.False);
            Assert.That(room.SelectedOutfit, Is.EqualTo(35));
            Assert.That(room.StartLab(CourseLayout.Template(), out string reason), Is.True, reason);
            room.SetLabPlaying(true);
            Assert.That(room.SelectOutfit(1), Is.False);
            room.SetLabPlaying(false);
            Assert.That(room.Players[0].Outfit, Is.EqualTo(35));
        }

        [Test]
        public void WardrobeIncludesAllCombinationsWithDistinctStableIndices()
        {
            var seen = new bool[RoomOutfit.CombinationCount];
            Assert.That(seen.Length, Is.EqualTo(240));
            using var room = new RoomSession();
            for (int h = 0; h < RoomOutfit.HeadCount; h++)
            for (int e = 0; e < RoomOutfit.EyeCount; e++)
            for (int s = 0; s < RoomOutfit.SuitCount; s++)
            {
                byte code = RoomOutfit.Encode(h, e, s);
                Assert.That(room.SelectOutfit(code), Is.True);
                Assert.That(seen[code], Is.False);
                seen[code] = true;
                Assert.That(RoomOutfit.Head(code), Is.EqualTo(h));
                Assert.That(RoomOutfit.Eyes(code), Is.EqualTo(e));
                Assert.That(RoomOutfit.Suit(code), Is.EqualTo(s));
            }
            Assert.That(seen, Is.All.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => RoomOutfit.Encode(8, 4, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => RoomOutfit.Encode(7, -1, 5));
        }

        [Test]
        public void ThreeMatchingSetsUseOnlyPreviouslyUnusedValuesAndRetainTheChosenEyes()
        {
            using var room = new RoomSession();
            Assert.AreEqual(255, RoomOutfit.Count);
            for (byte i = 0; i < 240; i++) Assert.AreEqual(-1, RoomOutfit.SetIndex(i));
            for (int set = 0; set < 3; ++set)
            for (int eye = 0; eye < 5; ++eye)
            {
                byte code = RoomOutfit.Collection(set, eye);
                Assert.AreEqual(240 + set * 5 + eye, code);
                Assert.AreEqual(set, RoomOutfit.SetIndex(code));
                Assert.AreEqual(eye, RoomOutfit.Eyes(code));
                Assert.AreEqual(8 + set, RoomOutfit.Head(code));
                Assert.AreEqual(6 + set, RoomOutfit.Suit(code));
                Assert.AreEqual(code, RoomOutfit.Encode(8 + set, eye, 6 + set));
                Assert.IsTrue(room.SelectOutfit(code));
            }
            Assert.IsFalse(room.SelectOutfit(255));
            Assert.AreEqual(254, room.SelectedOutfit);
            Assert.Throws<ArgumentOutOfRangeException>(() => RoomOutfit.Collection(3, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => RoomOutfit.Collection(0, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => RoomOutfit.Collection(0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => RoomOutfit.Encode(8, 1, 7));
            Assert.Throws<ArgumentOutOfRangeException>(() => RoomOutfit.Encode(1, 1, 6));
        }

        [Test]
        public void HostOwnsGestureIdentityAndRejectsRepeatedOrMalformedMessages()
        {
            using var host = new RoomSession();
            var link = new Wire();
            host.OpenOnline(link, true, "test", "방장", 0);
            link.Ask(5, RoomProtocol.Version, 239);
            Assert.That(host.Players[1].Outfit, Is.EqualTo(239));
            byte[] Request(RobotGesture action) => new byte[] {
                (byte)Packet.Gesture, (byte)action, 0, 0, 0, 0, (byte)RoomState.Lobby
            };
            link.Deliver(5, Request(RobotGesture.Wave));
            Assert.That(host.Gesture(0, out _), Is.EqualTo(RobotGesture.Idle));
            Assert.That(host.Gesture(1, out _), Is.EqualTo(RobotGesture.Wave));
            link.Deliver(5, Request(RobotGesture.Cheer));
            Assert.That(host.Gesture(1, out _), Is.EqualTo(RobotGesture.Wave));
            host.Poll(RoomSession.GestureDuration);
            Assert.That(host.Gesture(1, out _), Is.EqualTo(RobotGesture.Idle));
            host.Poll(RoomSession.GestureInterval - RoomSession.GestureDuration);
            link.Deliver(5, Request(RobotGesture.Bow));
            Assert.That(host.Gesture(1, out _), Is.EqualTo(RobotGesture.Bow));
            link.Deliver(5, Request(RobotGesture.Victory));
            Assert.That(link.Closed, Is.EqualTo(1));
            Assert.That(host.Count, Is.EqualTo(1));
        }

        [Test]
        public void InvalidHelloCannotTakeASeatAndFullRosterFitsRelayLimit()
        {
            using var host = new RoomSession();
            var wire = new Wire();
            host.OpenOnline(wire, true, "test", new string('옷', 12), 0);
            wire.Ask(21, 0x57501300, null);
            wire.Ask(22, RoomProtocol.Version, null);
            wire.Ask(23, RoomProtocol.Version, RoomOutfit.Count);
            wire.Ask(24, RoomProtocol.Version, 255);
            Assert.That(wire.Closed, Is.EqualTo(4));
            Assert.That(host.Count, Is.EqualTo(1));
            for (int i = 1; i < 16; i++) wire.Ask(i, RoomProtocol.Version, (byte)(20 + i));
            Assert.That(host.Count, Is.EqualTo(16));
            Assert.That(wire.Roster.Length, Is.LessThanOrEqualTo(RoomOutbox.MaxPayload));
            TestContext.WriteLine("16인 명단 {0}바이트", wire.Roster.Length);

            using var wrongStyle = new RoomSession();
            var invalid = new Wire();
            wrongStyle.OpenOnline(invalid, false, "test", new string('별', 12), 0);
            invalid.Deliver(0, wire.Definitions);
            invalid.Deliver(0, wire.Roster);
            Assert.That(wrongStyle.State, Is.EqualTo(RoomState.Menu));

            using var client = new RoomSession();
            var link = new Wire();
            client.SelectOutfit(35);
            client.OpenOnline(link, false, "test", new string('별', 12), 0);
            link.Deliver(0, wire.Definitions);
            link.Deliver(0, wire.Roster);
            Assert.That(client.Count, Is.EqualTo(16));
            for (int i = 1; i < 16; i++)
            {
                Assert.That(client.Players[i].Color, Is.EqualTo(i));
                Assert.That(client.Players[i].Outfit, Is.EqualTo(20 + i));
            }
            // 첫 이름 다음의 색상은 보존하고 장식 바이트만 손상시킨다.
            byte[] name = RoomProtocol.Utf8.GetBytes(new string('옷', 12));
            int offset = wire.Roster.AsSpan().IndexOf(name.AsSpan());
            Assert.That(offset, Is.Positive);
            wire.Roster[offset + name.Length + 1] = byte.MaxValue;
            link.Deliver(0, wire.Roster);
            Assert.That(client.State, Is.EqualTo(RoomState.Menu));

            // 대기실보다 큰 16인 점수 정산 명단도 전송 한도 안에 있어야 한다.
            foreach (var player in host.Players) player.Ready = true;
            host.StartMatch();
            foreach (var player in host.Players) player.Built = true;
            host.Poll(0);
            host.Poll(RoomSession.CountdownDuration);
            Assert.That(host.State, Is.EqualTo(RoomState.Racing));
            for (int i = 0; i < 16; i++) host.SetResult(i, default, false, false, true);
            host.Poll(0);
            Assert.That(host.State, Is.EqualTo(RoomState.RoundResult));
            Assert.That(wire.Roster.Length, Is.LessThanOrEqualTo(RoomOutbox.MaxPayload));
            TestContext.WriteLine("16인 정산 명단 {0}바이트", wire.Roster.Length);
        }

        [TestCase(239, 9)]
        [TestCase(240, 254)]
        [TestCase(246, 35)]
        public void RealTcpKeepsIndependentStylesAcrossRacesAndReconnects(int home, int away)
        {
            using var host = new RoomSession();
            using var guest = new RoomSession();
            void Until(Func<bool> done)
            {
                var timer = Stopwatch.StartNew();
                while (!done())
                {
                    host.Poll(0);
                    guest.Poll(0);
                    if (timer.ElapsedMilliseconds > 5000) Assert.Fail("꾸미기 동기화 시간 초과");
                    Thread.Sleep(1);
                }
            }

            host.SelectOutfit((byte)home);
            guest.SelectOutfit((byte)away);
            host.Host("방장", 2, 0);
            for (int i = 0; i < 2; i++)
            {
                guest.Join("손님", 2, host.Port);
                Assert.That(guest.SelectOutfit(1), Is.False);
                Until(() => guest.State == RoomState.Lobby);
                Assert.That(guest.TryGesture(RobotGesture.Wave), Is.True);
                Assert.That(guest.TryGesture(RobotGesture.Cheer), Is.False);
                Until(() => guest.Gesture(1, out _) == RobotGesture.Wave);
                Assert.That(host.Gesture(1, out _), Is.EqualTo(RobotGesture.Wave));
                guest.ToggleReady();
                Until(() => host.CanStart && guest.Players[1].Ready);
                Assert.That(guest.Gesture(1, out _), Is.EqualTo(RobotGesture.Wave));
                host.StartRace();
                Until(() => guest.State == RoomState.Building);
                guest.SkipBuild();
                host.SkipBuild();
                Until(() => guest.State == RoomState.Racing);
                Assert.That(host.Players[1].Outfit, Is.EqualTo(away));
                Assert.That(guest.Players[0].Outfit, Is.EqualTo(home));
                Assert.That(guest.Gesture(1, out _), Is.EqualTo(RobotGesture.Idle));
                Assert.That(guest.Players[1].Color, Is.Not.EqualTo(2));
                // 위 대기 루프는 논리 시간을 진행하지 않는다. 재접속해도 방장 동작의 재사용 제한은 유지된다.
                if (i > 0)
                {
                    Assert.That(host.TryGesture(RobotGesture.Cheer), Is.False);
                    host.Poll(RoomSession.GestureInterval);
                    guest.Poll(RoomSession.GestureInterval);
                }
                Assert.That(host.TryGesture(RobotGesture.Cheer), Is.True);
                Until(() => guest.Gesture(0, out _) == RobotGesture.Cheer);
                host.ReturnToLobby();
                Until(() => guest.State == RoomState.Lobby);
                Assert.That(guest.Players[1].Outfit, Is.EqualTo(away));
                Assert.That(guest.Gesture(0, out _), Is.EqualTo(RobotGesture.Idle));
                guest.Leave();
                Until(() => host.Count == 1);
            }
        }
    }
}
