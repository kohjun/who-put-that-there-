using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class LoopbackTransportTests
    {
        private static void Until(Func<bool> condition, params LoopbackTransport[] transports)
        {
            var timeout = Stopwatch.StartNew();
            while (!condition())
            {
                foreach (var transport in transports) transport.Poll();
                if (timeout.ElapsedMilliseconds > 4000) Assert.Fail("루프백 이벤트 대기 시간 초과");
                Thread.Sleep(1);
            }
        }

        [Test]
        public void ConnectedCallbacksCanSendAndMessagesStayInOrder()
        {
            using var host = LoopbackTransport.Listen(0);
            using var client = LoopbackTransport.Connect(host.Port);
            int hostPeer = -1;
            var echo = new List<byte[]>();
            host.Connected += id => hostPeer = id;
            host.Received += (id, data) =>
            {
                Assert.That(id, Is.EqualTo(hostPeer));
                Assert.That(host.Send(id, data), Is.True);
            };
            client.Connected += id =>
            {
                Assert.That(id, Is.Zero);
                byte[] data = new byte[4096];
                data[4095] = 99;
                Assert.That(client.Send(id, data), Is.True);
                data[4095] = 0;
                Assert.That(client.Send(id, new byte[] { 7 }), Is.True);
            };
            client.Received += (id, data) => echo.Add(data);

            Assert.That(client.Send(0, new byte[] { 1 }), Is.False);
            Until(() => echo.Count == 2, host, client);
            Assert.That(hostPeer, Is.Positive);
            Assert.That(echo[0].Length, Is.EqualTo(4096));
            Assert.That(echo[0][4095], Is.EqualTo(99));
            Assert.That(echo[1], Is.EqualTo(new byte[] { 7 }));
        }

        [Test]
        public void ClosingInsideReceiveDeliversFinalReasonOnceAndNeverReusesId()
        {
            using var host = LoopbackTransport.Listen(0);
            using var first = LoopbackTransport.Connect(host.Port);
            var ids = new List<int>();
            var events = new List<string>();
            int removed = 0;
            host.Connected += ids.Add;
            host.Received += (id, data) =>
            {
                Assert.That(host.Send(id, new byte[] { 42 }), Is.True);
                host.Close(id);
                host.Close(id);
                Assert.That(host.Send(id, data), Is.False);
            };
            host.Disconnected += id => removed++;
            first.Connected += id => first.Send(id, new byte[] { 1 });
            first.Received += (id, data) => events.Add(data[0].ToString());
            first.Disconnected += id => events.Add("종료");
            Until(() => events.Count >= 2 && removed > 0, host, first);

            using var second = LoopbackTransport.Connect(host.Port);
            Until(() => ids.Count == 2, host, first, second);
            Assert.That(ids[1], Is.GreaterThan(ids[0]));
            Assert.That(events, Is.EqualTo(new[] { "42", "종료" }));
            Assert.That(removed, Is.EqualTo(1));
        }

        [Test]
        public void FragmentedHeaderAndBodyAreReassembledBeforeDelivery()
        {
            using var host = LoopbackTransport.Listen(0);
            using var client = new TcpClient(AddressFamily.InterNetwork) { NoDelay = true };
            int peer = -1;
            byte[] received = null;
            host.Connected += id => peer = id;
            host.Received += (id, data) => received = data;
            client.Connect(IPAddress.Loopback, host.Port);
            Until(() => peer >= 0, host);
            var stream = client.GetStream();
            stream.WriteByte(0);
            host.Poll();
            stream.Write(new byte[] { 3, 7, 8 }, 0, 3);
            host.Poll();
            Assert.That(received, Is.Null);
            stream.WriteByte(9);
            Until(() => received != null, host);
            Assert.That(received, Is.EqualTo(new byte[] { 7, 8, 9 }));
        }

        [TestCase(0)]
        [TestCase(4097)]
        public void InvalidLengthDisconnectsOnlyTheSender(int length)
        {
            using var host = LoopbackTransport.Listen(0);
            using var bad = new TcpClient(AddressFamily.InterNetwork);
            bad.Connect(IPAddress.Loopback, host.Port);
            int left = 0;
            host.Disconnected += id => left++;
            bad.GetStream().Write(new byte[] { (byte)(length >> 8), (byte)(length & 255) }, 0, 2);
            using var good = LoopbackTransport.Connect(host.Port);
            int received = 0;
            host.Received += (id, data) => received++;
            good.Connected += id => good.Send(id, new byte[] { 1 });
            Until(() => left == 1 && received == 1, host, good);
        }

        [Test]
        public void DisposeInCallbackStopsFurtherDelivery()
        {
            using var host = LoopbackTransport.Listen(0);
            using var client = LoopbackTransport.Connect(host.Port);
            int count = 0;
            bool closed = false;
            client.Connected += id =>
            {
                client.Send(id, new byte[] { 1 });
                client.Send(id, new byte[] { 2 });
            };
            client.Disconnected += id => closed = true;
            host.Received += (id, data) =>
            {
                count++;
                host.Dispose();
            };
            Until(() => closed, host, client);
            Assert.That(count, Is.EqualTo(1));
        }

        [Test]
        public void RefusedConnectionRaisesOnlyOneDisconnectDuringPoll()
        {
            // 포트를 점유하되 Listen을 호출하지 않아 다른 프로세스가 개입할 여지를 줄인다.
            using var reserved = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            reserved.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            using var client = LoopbackTransport.Connect(((IPEndPoint)reserved.LocalEndPoint).Port);
            int count = 0;
            client.Connected += id => Assert.Fail("열리지 않은 TCP 포트에 연결됨");
            client.Disconnected += id =>
            {
                Assert.That(id, Is.Zero);
                count++;
            };
            Until(() => count > 0, client);
            client.Poll();
            Assert.That(count, Is.EqualTo(1));
        }

        [Test]
        public void OutgoingDataIsBoundedEvenWithoutPolling()
        {
            using var host = LoopbackTransport.Listen(0);
            using var client = LoopbackTransport.Connect(host.Port);
            bool ready = false;
            client.Connected += id => ready = true;
            Until(() => ready, host, client);
            Assert.That(client.Send(0, null), Is.False);
            Assert.That(client.Send(0, Array.Empty<byte>()), Is.False);
            Assert.That(client.Send(0, new byte[4097]), Is.False);
            var packet = new byte[4096];
            int accepted = 0;
            while (accepted < 64 && client.Send(0, packet)) accepted++;
            Assert.That(accepted, Is.InRange(1, 63));
        }
    }
}
