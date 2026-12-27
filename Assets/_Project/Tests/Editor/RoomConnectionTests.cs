using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    // 계정과 외부 서비스 없이 취소·재시도·오래 걸리는 할당의 수명을 검사한다.
    public sealed class RoomConnectionTests
    {
        [Test]
        public void OnlinePairOnlyOpensTheInternetTabWithAnUnambiguousArgument()
        {
            string flag = LocalPair.OnlineGuestArgument;
            Assert.That(LocalPair.IsOnlineGuest(new[] { "game", flag, "-screen-fullscreen", "0" }), Is.True);
            Assert.That(LocalPair.IsOnlineGuest(new[] { flag, flag }), Is.False);
            Assert.That(LocalPair.IsOnlineGuest(new[] { flag, LocalPair.JoinArgument, "7777" }), Is.False);
            Assert.That(LocalPair.IsOnlineGuest(Array.Empty<string>()), Is.False);
            Assert.That(RoomInvite.HasProject(Guid.NewGuid().ToString()), Is.True);
            Assert.That(RoomInvite.HasProject(Guid.Empty.ToString()), Is.False);
            Assert.That(RoomInvite.HasProject(""), Is.False);
            Assert.That(RoomInvite.HasProject("project"), Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task LateAllocationCannotReplaceAnotherRoomOrHoldItsPort(bool timeout)
        {
            using var room = new RoomSession();
            using var late = LoopbackTransport.Listen(0);
            var result = new TaskCompletionSource<(IRoomTransport, string)>();
            Action<string> progress = null;
            CancellationToken captured = default;
            var task = room.ConnectOnlineAsync(true, "처음", 3, (token, report) =>
            {
                progress = report;
                report("인증 중");
                captured = token;
                return result.Task;
            });
            Assert.That(room.Busy, Is.True);
            Assert.That(room.ConnectionStatus, Is.EqualTo("인증 중"));
            bool duplicate = false;
            await room.ConnectOnlineAsync(false, "다른 방", 2, (_, _) =>
            {
                duplicate = true;
                return result.Task;
            });
            room.Host("중복", 1, 0);
            Assert.That(duplicate || room.IsHost, Is.False);
            if (timeout)
            {
                room.Poll(RoomSession.ServiceTimeout - .5);
                Assert.That(room.Busy, Is.True);
                room.Poll(.5);
                Assert.That(room.Message, Does.Contain("초과"));
            }
            else room.Leave();
            Assert.That(room.Busy, Is.False);
            Assert.That(captured.IsCancellationRequested, Is.True);
            room.Host("다음", 2, 0);
            Assert.That(room.State, Is.EqualTo(RoomState.Lobby));
            progress("늦은 응답");
            result.SetResult((late, "MOCK"));
            await task;
            Assert.That(room.IsHost && !room.IsOnline, Is.True);
            Assert.That(room.Players[0].Name, Is.EqualTo("다음"));
            Assert.That(room.ConnectionStatus, Is.Empty);
            Assert.That(room.Message, Is.Empty);
            using var released = LoopbackTransport.Listen(late.Port);
        }

        [Test]
        public async Task InvalidNameAndServiceFailureAreRecoverable()
        {
            using var room = new RoomSession();
            int calls = 0;
            Task<(IRoomTransport, string)> Fail(CancellationToken token, Action<string> progress)
            {
                calls++;
                return Task.FromException<(IRoomTransport, string)>(new Exception("private response"));
            }
            await room.ConnectOnlineAsync(false, "!", 0, Fail);
            Assert.That(calls, Is.Zero);
            await room.ConnectOnlineAsync(false, "참가자", 1, Fail);
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(room.Message, Does.Not.Contain("private response"));
            Assert.That(room.Message, Is.Not.Empty);
            Assert.That(room.Busy || room.IsOnline, Is.False);
            room.Host("로컬", 0, 0);
            Assert.That(room.IsHost, Is.True);
        }

        [Test]
        public async Task BothSidesKeepTheInviteOnlyUntilTheyLeave()
        {
            using var host = new RoomSession();
            using var client = new RoomSession();
            await host.ConnectOnlineAsync(true, "방장", 0, (_, _) =>
                Task.FromResult<(IRoomTransport, string)>((LoopbackTransport.Listen(0), " mock ")));
            await client.ConnectOnlineAsync(false, "친구", 1, (_, _) =>
                Task.FromResult<(IRoomTransport, string)>((LoopbackTransport.Connect(host.Port), "Mock")));
            var timer = Stopwatch.StartNew();
            void Wait(Func<bool> ready)
            {
                while (!ready())
                {
                    host.Poll(.001);
                    client.Poll(.001);
                    if (timer.ElapsedMilliseconds > 5000) Assert.Fail("방 연결 시간 초과");
                    Thread.Sleep(1);
                }
            }
            Wait(() => client.State == RoomState.Lobby);
            Assert.That(client.JoinCode, Is.EqualTo(host.JoinCode).And.EqualTo("MOCK"));
            Assert.That(client.ReadyCount, Is.EqualTo(1));
            client.ToggleReady();
            Wait(() => host.CanStart && client.ReadyCount == 2);
            host.StartMatch();
            Wait(() => client.State == RoomState.Building);
            host.ReturnToLobby();
            Wait(() => client.State == RoomState.Lobby);
            Assert.That(client.ReadyCount, Is.EqualTo(1));
            Assert.That(client.IsOnline && host.IsOnline, Is.True);
            host.Leave();
            Wait(() => client.State == RoomState.Menu);
            Assert.That(host.JoinCode, Is.Empty);
            Assert.That(client.JoinCode, Is.Empty);
            Assert.That(client.Message, Does.Contain("끊겼"));
        }
    }
}
