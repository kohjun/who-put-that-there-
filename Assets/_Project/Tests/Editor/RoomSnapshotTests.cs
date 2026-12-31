using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class RoomSnapshotTests
    {
        // 실제 TCP 전송 직전의 본문만 관찰하거나, 오류 검사를 위해 한 번 변형한다.
        private sealed class Tap : IRoomTransport
        {
            private readonly LoopbackTransport link = LoopbackTransport.Listen(0);
            public Func<byte[], byte[]> ChangeNext;
            public int LastBytes { get; private set; }
            public int Port => link.Port;
            public event Action<int> Connected { add => link.Connected += value; remove => link.Connected -= value; }
            public event Action<int> Disconnected { add => link.Disconnected += value; remove => link.Disconnected -= value; }
            public event Action<int, byte[]> Received { add => link.Received += value; remove => link.Received -= value; }
            public void Poll() => link.Poll();
            public void Close(int peer) => link.Close(peer);
            public void Dispose() => link.Dispose();

            public bool Send(int peer, byte[] payload)
            {
                var change = ChangeNext;
                ChangeNext = null;
                LastBytes = payload.Length;
                return link.Send(peer, change == null ? payload : change(payload));
            }
        }

        private RoomSession host, guest;
        private Tap tap;

        [SetUp]
        public void SetUp()
        {
            host = new RoomSession(59);
            guest = new RoomSession();
            tap = new Tap();
            var field = new BuildField();
            field.AddDeck(-10, 10, 10, 30, 0);
            var specs = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < specs.Length; ++i) specs[i] = DeviceSpec.Default((DeviceKind)i);
            host.ConfigureBuild(field, specs);
            host.OpenOnline(tap, true, "test", "방장", 0);
        }

        [TearDown]
        public void TearDown()
        {
            guest.Dispose();
            host.Dispose();
        }

        private void Until(Func<bool> done)
        {
            var timeout = Stopwatch.StartNew();
            while (!done())
            {
                host.Poll(0);
                guest.Poll(0);
                if (timeout.ElapsedMilliseconds > 5000) Assert.Fail("스냅샷 검사 시간 초과");
                Thread.Sleep(1);
            }
        }

        private void StartRace()
        {
            guest.Join("참가", 1, host.Port);
            Until(() => guest.State == RoomState.Lobby);
            guest.ToggleReady();
            Until(() => host.CanStart);
            host.StartRace();
            Until(() => guest.State == RoomState.Building);
            host.Place(DeviceKind.JumpPad, 0, 20, 0, 0, 0);
            guest.SkipBuild();
            Until(() => guest.State == RoomState.Racing);
            Assert.That(guest.Devices.Count, Is.EqualTo(1));
        }

        [Test]
        public void OnlyHostCanStartASharedCheerAndAllSnapshotsRestoreItsAge()
        {
            StartRace();
            Assert.IsFalse(guest.Cheer(1));
            Assert.IsTrue(host.Cheer(1));
            Assert.IsFalse(host.Cheer(1));
            host.Publish(5);
            Until(() => guest.SnapshotTick == 5);
            Assert.AreEqual(1, guest.CheerTick);
            Assert.IsTrue(CheerClock.Active(guest.CheerTick, 150));
            Assert.IsFalse(CheerClock.Active(guest.CheerTick, 151));
            Assert.IsFalse(host.Cheer(240));
            host.Publish(241);
            Until(() => guest.SnapshotTick == 241);
            Assert.AreEqual(CheerClock.Ready, guest.CheerTick);
            Assert.IsTrue(host.Cheer(242));
            host.ReturnToLobby();
            Assert.AreEqual(CheerClock.Ready, host.CheerTick);
        }

        [Test]
        public void ZeroDefaultsReplacePriorSnapshotWithoutQuantizingMotion()
        {
            StartRace();
            var pose = new RunnerPose
            {
                Position = new Vector3(-1.231f, 2.9765f, 20.001f), Yaw = 34.1234f,
                Velocity = new Vector3(1.233f, -3f, 5.5f), Planar = new Vector3(1.234f, 0, 5.5001f),
                Vertical = -3.14f, Coyote = .1f, Buffer = .14f, Dive = .2f, Stun = .4f,
                Recovery = .11f, UsedDive = true, Grounded = true
            };
            host.SetResult(0, pose, false, false, false);
            host.Publish(2);
            int populated = tap.LastBytes;
            Until(() => guest.SnapshotTick == 2);
            Assert.That(guest.Players[0].Pose, Is.EqualTo(pose));

            host.SetResult(0, default, false, false, false);
            host.Publish(4);
            Assert.That(tap.LastBytes, Is.LessThan(populated));
            // 메시지 머리 13바이트, 장치 마스크 1바이트, 기본 상태 2명 각 28바이트(보호 종료 틱, 등반 상태 포함), 응원 1바이트.
            Assert.That(tap.LastBytes, Is.EqualTo(71));
            Until(() => guest.SnapshotTick == 4);
            Assert.That(guest.Players[0].Pose, Is.EqualTo(default(RunnerPose)));
        }

        [Test]
        public void GuestShoveReachesHostAndReturnsAsAuthorizedContactOverTcp()
        {
            StartRace();
            var actor = host.Players[guest.LocalSlot];
            host.Players[0].Pose = new RunnerPose { Position = Vector3.UnitZ * 1.5f, Grounded = true };
            actor.Pose = new RunnerPose { Grounded = true };
            guest.Submit(new MoveInput(1, 0, 0, MoveButtons.Shove));
            MoveInput input = default;
            Until(() => (input = actor.Consume()).Sequence == 1);
            var interaction = new TrapInteraction(host, (a, b) => true);
            interaction.Record(guest.LocalSlot, input.Buttons, 61, false);
            Assert.That(interaction.Resolve(61), Is.EqualTo(1));
            host.Publish(61);
            Until(() => guest.SnapshotTick == 61);
            Assert.That(guest.Players[0].Pose, Is.EqualTo(host.Players[0].Pose));
            Assert.That(guest.Players[0].Contact.BodyShove, Is.True);
            Assert.That(guest.Players[0].Contact.Actor, Is.EqualTo(guest.LocalSlot));
            Assert.That(guest.Players[guest.LocalSlot].ActionCooldown, Is.EqualTo(TrapInteraction.ShoveCooldown));
            Assert.That(guest.Players[guest.LocalSlot].HitPoints, Is.Zero);
            guest.Players[0].Pose = new RunnerPose { Grounded = true, Position = -Vector3.UnitZ * 1.5f };
            var untrusted = new TrapInteraction(guest, (a, b) => true);
            untrusted.Record(0, MoveButtons.Shove, 62, false);
            Assert.That(TrapInteraction.FindTarget(guest, 0, 62, true), Is.EqualTo(guest.LocalSlot));
            Assert.That(untrusted.Resolve(62), Is.Zero);
            Assert.That(guest.Players[0].Contact.Ticks, Is.EqualTo(TrapInteraction.SignalTicks));
        }

        [TestCase(false, 24, 0)]
        [TestCase(true, 25, 0)]
        [TestCase(true, 24, 46)]
        public void InvalidBodyContactOrCooldownIsRejected(bool shove, int ticks, int cooldown)
        {
            StartRace();
            host.Players[0].Contact = new TrapContact(1, TrapContact.Body, shove, ticks);
            host.Players[1].ActionCooldown = cooldown;
            host.Publish(62);
            Until(() => guest.State == RoomState.Menu);
            Assert.That(guest.Message, Does.Contain("호환"));
        }

        [TestCase(40000)]
        [TestCase(65530)]
        public void RespawnProtectionTickIsUnsignedAndSaturatesInsteadOfWrapping(int tick)
        {
            StartRace();
            host.SetResult(1, default, true, false, false, tick);
            host.Publish(tick);
            Until(() => guest.SnapshotTick == tick);
            Assert.That(guest.Players[1].ProtectedUntil,
                Is.EqualTo(System.Math.Min(ushort.MaxValue, tick + RoomSession.RecoveryTicks)));
            Assert.That(guest.Players[0].ProtectedUntil, Is.Zero);
        }

        [TestCase(1.32f)]
        [TestCase(-.225f)]
        public void LedgeStateAndAirJumpSurviveOneSnapshotAndClearOnTheNext(float remaining)
        {
            StartRace();
            var pose = new RunnerPose { Yaw = 90, Position = new Vector3(-2, 16, 7),
                Ledge = remaining, AirJumpUsed = true };
            host.SetResult(1, pose, false, false, false);
            host.Publish(2);
            Until(() => guest.SnapshotTick == 2);
            Assert.That(guest.Players[1].Pose, Is.EqualTo(pose));
            Assert.That(guest.Players[1].ProtectedUntil, Is.EqualTo(host.Players[1].ProtectedUntil));
            host.SetResult(1, default, false, false, false);
            host.Publish(4);
            Until(() => guest.SnapshotTick == 4);
            Assert.That(guest.Players[1].Pose, Is.EqualTo(default(RunnerPose)));
        }

        [TestCase("traversal")]
        [TestCase("ledge")]
        [TestCase("short")]
        [TestCase("extra")]
        [TestCase("mask")]
        [TestCase("nan")]
        [TestCase("cheer")]
        [TestCase("checkpoint")]
        public void MalformedSnapshotDoesNotReusePriorBytes(string corruption)
        {
            StartRace();
            host.SetResult(0, new RunnerPose { Velocity = Vector3.One }, false, false, false);
            host.Publish(2);
            Until(() => guest.SnapshotTick == 2);
            tap.ChangeNext = bytes =>
            {
                switch (corruption)
                {
                    case "traversal": bytes[25] = 4; break;
                    case "ledge": bytes[29] = 0x41; break; // 8초 이상 매달림 불가
                    case "short": Array.Resize(ref bytes, bytes.Length - 1); break;
                    case "extra": Array.Resize(ref bytes, bytes.Length + 1); break;
                    case "mask": bytes[13] = 0x80; break; // 장치 1개인데 8번 비트가 켜져 있다.
                    case "checkpoint": bytes[22] = 1; break; // 체크포인트가 없는 맵
                    case "cheer": bytes[bytes.Length - 1] = 6; break; // 경주 시작 전 발동은 불가
                    case "nan": // 기본 상태의 마지막 필드인 두 번째 주자의 Yaw
                        bytes[bytes.Length - 3] = 0xc0;
                        bytes[bytes.Length - 2] = 0x7f;
                        break;
                }
                return bytes;
            };
            host.SetResult(0, new RunnerPose { Ledge = corruption == "ledge" ? 1f : 0f },
                false, false, false);
            host.Publish(4);
            Until(() => guest.State == RoomState.Menu);
            Assert.That(guest.Message, Does.Contain("호환"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InvalidCourseFramesDisconnectWithoutKeepingPartialTerrain(bool replayDuringRace)
        {
            guest.Join("손님", 1, host.Port);
            Until(() => guest.State == RoomState.Lobby);
            byte[] captured = null;
            tap.ChangeNext = bytes =>
            {
                captured = (byte[])bytes.Clone();
                if (!replayDuringRace) Array.Resize(ref bytes, bytes.Length - 1);
                return bytes;
            };
            Assert.That(host.SelectCourse(CourseLayout.Template(), out _), Is.True);
            if (replayDuringRace)
            {
                Until(() => guest.RaceId == host.RaceId);
                guest.ToggleReady();
                Until(() => host.CanStart);
                host.StartMatch();
                Until(() => guest.State == RoomState.Building);
                tap.ChangeNext = _ => captured;
                host.SkipBuild();
            }
            Until(() => guest.State == RoomState.Menu);
            Assert.That(guest.Message, Does.Contain("호환"));
            Assert.That(guest.Layout, Is.Null);
            Assert.That(guest.Devices, Is.Empty);
        }

        [TestCase(9, 0)]     // 라운드
        [TestCase(13, 255)]  // 설치 코인
        [TestCase(14, 128)]  // 모르는 옵션 비트
        [TestCase(15, 31)]   // 추격 시간은 30초 단위
        [TestCase(15, 210)]
        [TestCase(16, 6)]    // 복귀 보호
        [TestCase(17, 0)]    // 콤보 인정 시간
        [TestCase(17, 6)]
        public void CorruptOptionsDoNotOverrideLocalDefaults(int offset, int data)
        {
            guest.Join("손님", 1, host.Port);
            Until(() => guest.State == RoomState.Lobby);
            tap.ChangeNext = bytes =>
            {
                bytes[offset] = (byte)data;
                return bytes;
            };
            Assert.That(host.SetOptions(MatchOptions.Classic), Is.True);
            Until(() => guest.State == RoomState.Menu);
            Assert.That(guest.Message, Does.Contain("호환"));
            Assert.That(guest.Options, Is.EqualTo(MatchOptions.Default));
        }

        [Test]
        public void TruncatedDefinitionFrameCannotInitializeTheRoom()
        {
            tap.ChangeNext = bytes =>
            {
                Array.Resize(ref bytes, bytes.Length - 1);
                return bytes;
            };
            guest.Join("손님", 1, host.Port);
            Until(() => guest.State == RoomState.Menu);
            Assert.That(guest.Message, Does.Contain("호환"));
            Assert.That(guest.Spec(DeviceKind.Pendulum), Is.EqualTo(DeviceSpec.Default(DeviceKind.Pendulum)));
        }

        [TestCase(2, 6)]
        [TestCase(1, 8)]
        [TestCase(3, 8)]
        [TestCase(0, 9)]
        [TestCase(0, 11)]
        [TestCase(0, 13)]
        [TestCase(0, 17)]
        public void PreviousProtocolCannotJoin(int low, int high)
        {
            using var old = LoopbackTransport.Connect(host.Port);
            byte[] reply = null;
            // 구조물 또는 대전 옵션을 해석할 수 없는 이전 버전은 맵 수신 전에 거절한다.
            old.Connected += id => old.Send(id, new byte[] { 0, (byte)low, (byte)high, 0x50, 0x57 });
            old.Received += (_, data) => reply = data;
            Until(() => { old.Poll(); return reply != null; });
            Assert.That(reply[0], Is.EqualTo(1)); // Reject
            Assert.That(host.Count, Is.EqualTo(1));
        }
    }
}
