using System.Collections.Generic;
using NUnit.Framework;
using SendResult = WhoPutThatThere.RoomOutbox.Result;

namespace WhoPutThatThere.Tests
{
    // Unity 서비스 없이 전송 시도 결과를 제어해 Relay의 일시적 송신 정체를 재현한다.
    public sealed class RoomOutboxTests
    {
        [Test]
        public void BriefStallCopiesRosterBeforeReuseAndPreservesOrder()
        {
            var delivered = new List<byte>();
            bool busy = true;
            int calls = 0;
            var box = new RoomOutbox(payload =>
            {
                calls++;
                if (busy) return SendResult.Busy;
                delivered.Add(payload[1]);
                return SendResult.Sent;
            });
            var roster = new byte[] { 1, 1 };
            Assert.That(box.Send(roster), Is.True);
            roster[1] = 2;
            Assert.That(box.Send(roster), Is.True);
            roster[1] = 3;
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(box.Flush(), Is.True);
            Assert.That(delivered, Is.Empty);
            busy = false;
            Assert.That(box.Flush(), Is.True);
            Assert.That(box.Send(roster), Is.True);
            Assert.That(box.Flush(), Is.True);
            Assert.That(delivered, Is.EqualTo(new byte[] { 1, 2, 3 }));
        }

        [Test]
        public void StallDuringFlushOnlyRetriesRemainingMessages()
        {
            var capacity = 0;
            var delivered = new List<byte>();
            var box = new RoomOutbox(payload =>
            {
                if (capacity == 0) return SendResult.Busy;
                capacity--;
                delivered.Add(payload[0]);
                return SendResult.Sent;
            });
            Assert.That(box.Send(new byte[] { 1 }), Is.True);
            Assert.That(box.Send(new byte[] { 2 }), Is.True);
            capacity = 1;
            Assert.That(box.Flush(), Is.True);
            Assert.That(delivered, Is.EqualTo(new byte[] { 1 }));
            capacity = 2;
            Assert.That(box.Send(new byte[] { 3 }), Is.True);
            Assert.That(box.Flush(), Is.True);
            Assert.That(delivered, Is.EqualTo(new byte[] { 1, 2, 3 }));
        }

        [TestCase(4096, 8)]
        [TestCase(1, 128)]
        public void PersistentStallHasByteAndMessageBounds(int size, int limit)
        {
            int delivered = 0;
            bool busy = true;
            var box = new RoomOutbox(payload =>
            {
                if (busy) return SendResult.Busy;
                delivered++;
                return SendResult.Sent;
            });
            var data = new byte[size];
            for (int i = 0; i < limit; i++) Assert.That(box.Send(data), Is.True);
            Assert.That(box.Send(data), Is.False);
            busy = false;
            Assert.That(box.Flush(), Is.True);
            Assert.That(delivered, Is.InRange(1, 16));
            for (int i = 0; i < limit; i++) Assert.That(box.Flush(), Is.True);
            Assert.That(delivered, Is.EqualTo(limit));
            busy = true;
            Assert.That(box.Send(data), Is.True);
        }

        [Test]
        public void InvalidPayloadDoesNotReachDriverAndFatalErrorsAreReported()
        {
            int calls = 0;
            var status = SendResult.Failed;
            var box = new RoomOutbox(payload => { calls++; return status; });
            Assert.That(box.Send(null), Is.False);
            Assert.That(box.Send(new byte[0]), Is.False);
            Assert.That(box.Send(new byte[4097]), Is.False);
            Assert.That(calls, Is.Zero);
            Assert.That(box.Send(new byte[1]), Is.False);
            status = SendResult.Busy;
            Assert.That(box.Send(new byte[1]), Is.True);
            status = SendResult.Failed;
            Assert.That(box.Flush(), Is.False);
        }
    }
}
