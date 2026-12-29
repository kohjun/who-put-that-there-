using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class LocalPairTests
    {
        [Test]
        public void AcceptsOnlyOneLocalPortAndNeverFallsBackToHost()
        {
            string flag = LocalPair.JoinArgument;
            foreach (var value in new[] { "0", "1023", "-1", "65536", "127.0.0.1:7777", " 7777", "+7777" })
            {
                Assert.That(LocalPair.TryReadPort(new[] { flag, value }, out int port), Is.False);
                Assert.That(port, Is.Zero);
            }
            Assert.That(LocalPair.TryReadPort(Array.Empty<string>(), out _), Is.False);
            Assert.That(LocalPair.TryReadPort(new[] { flag }, out _), Is.False);
            Assert.That(LocalPair.TryReadPort(new[] { flag, "7777", flag, "7778" }, out _), Is.False);
            Assert.That(LocalPair.TryReadPort(new[] { "game", flag, "65535", "-screen-width", "960" },
                out int valid), Is.True);
            Assert.That(valid, Is.EqualTo(65535));
        }

        [Test]
        public void ArtificialLagRequiresOneExplicitOnlineGuestAndLagFlag()
        {
            string online = LocalPair.OnlineGuestArgument, lag = LocalPair.LagArgument;
            Assert.That(LocalPair.IsLaggedGuest(new[] { online, lag, "-screen-width", "960" }), Is.True);
            Assert.That(LocalPair.IsLaggedGuest(new[] { online }), Is.False);
            Assert.That(LocalPair.IsLaggedGuest(new[] { lag }), Is.False);
            Assert.That(LocalPair.IsLaggedGuest(new[] { online, lag, lag }), Is.False);
            Assert.That(LocalPair.IsLaggedGuest(new[] { online, lag, LocalPair.JoinArgument, "7777" }), Is.False);
        }

        private static void PollUntil(RoomSession host, RoomSession client, Func<bool> done,
            LocalPair server = null, LocalPair guest = null)
        {
            var clock = Stopwatch.StartNew();
            while (!done())
            {
                host.Poll(.001);
                client.Poll(.001);
                server?.Advance(.001);
                guest?.Advance(.001);
                if (clock.ElapsedMilliseconds > 4000)
                    Assert.Fail($"대기 시간 초과  {host.State}  {client.State}  {client.Message}");
                Thread.Sleep(1);
            }
        }

        [Test]
        public void StartsOnceThenAllowsTheNormalGameOnTheSameSockets()
        {
            using var host = new RoomSession();
            using var client = new RoomSession();
            var server = new LocalPair(host, 0);
            var guest = new LocalPair(client, host.Port);
            void Until(Func<bool> done) => PollUntil(host, client, done, server, guest);
            Until(() => client.State == RoomState.Racing);
            Assert.That(server.Waiting || guest.Waiting, Is.False);
            Assert.That(host.IsHost && !client.IsHost && !client.IsOnline && !host.IsOnline, Is.True);
            Assert.That(client.LocalSlot, Is.EqualTo(1));
            Assert.That(client.Players[0].Name, Is.EqualTo(LocalPair.HostName));
            Assert.That(host.Players[1].Name, Is.EqualTo(LocalPair.ClientName));
            Assert.That(client.Players[0].Color, Is.Not.EqualTo(host.Players[1].Color));
            Assert.That(client.Devices.Count, Is.Zero);
            Assert.That(host.Players[0].Cards, Is.Empty);
            Assert.That(client.Players[1].Cards, Is.Empty);
            Assert.That(client.IsMatch, Is.False);
            var jump = new MoveInput(1, 0, 1, MoveButtons.Jump);
            client.Submit(jump);
            Until(() => host.Players[1].Consume().Equals(jump));
            Assert.That(host.Players[0].Acknowledged, Is.Zero);
            var first = new RunnerPose { Position = -Vector3.UnitX, Yaw = 270, Grounded = true };
            var second = new RunnerPose { Position = Vector3.UnitY, Vertical = 5, Velocity = Vector3.UnitZ };
            host.SetResult(0, first, false, false, false);
            host.SetResult(1, second, false, false, false);
            host.Publish(2);
            Until(() => client.SnapshotTick == 2);
            Assert.That(client.Players[0].Pose, Is.EqualTo(first));
            Assert.That(client.Players[1].Pose, Is.EqualTo(second));

            host.ReturnToLobby();
            Until(() => client.State == RoomState.Lobby);
            Assert.That(client.Players[1].Ready, Is.False);
            client.ToggleReady();
            Until(() => host.CanStart);
            host.StartMatch();
            Until(() => client.State == RoomState.Building && client.Players[1].Cards.Length == DeviceSpec.Count);
            Assert.That(client.IsMatch, Is.True);
            Assert.That(client.RaceId, Is.EqualTo(2));
        }

        [Test]
        public void WaitingEndsWithoutBlockingManualReadinessOrStartingAnEmptyRoom()
        {
            using var host = new RoomSession();
            using var guest = new RoomSession();
            var pair = new LocalPair(host, 0);
            pair.Advance(46);
            Assert.That(pair.Waiting, Is.False);
            host.StartLocalPractice();
            Assert.That(host.State, Is.EqualTo(RoomState.Lobby));
            guest.Join("참가자", 2, host.Port);
            PollUntil(host, guest, () => guest.State == RoomState.Lobby);
            host.StartLocalPractice();
            Assert.That(host.State, Is.EqualTo(RoomState.Lobby));
            guest.ToggleReady();
            PollUntil(host, guest, () => host.CanStart);
            pair.Advance(1);
            guest.StartLocalPractice();
            Assert.That(guest.State, Is.EqualTo(RoomState.Lobby));
            Assert.That(host.State, Is.EqualTo(RoomState.Lobby));
            host.StartLocalPractice();
            PollUntil(host, guest, () => guest.State == RoomState.Racing);
            Assert.That(guest.IsMatch, Is.False);
        }

        [Test]
        public void DirectPracticeDoesNotChangeOnlineLobbyRules()
        {
            using var host = new RoomSession();
            using var client = new RoomSession();
            host.OpenOnline(LoopbackTransport.Listen(0), true, "TEST", "방장", 0);
            client.Join("참가자", 1, host.Port);
            PollUntil(host, client, () => client.State == RoomState.Lobby);
            client.ToggleReady();
            PollUntil(host, client, () => host.CanStart);
            host.StartLocalPractice();
            Assert.That(host.State, Is.EqualTo(RoomState.Lobby));
            host.StartRace();
            PollUntil(host, client, () => client.State == RoomState.Building);
            Assert.That(host.Players[0].Cards.Length, Is.EqualTo(3));
        }
    }
}
