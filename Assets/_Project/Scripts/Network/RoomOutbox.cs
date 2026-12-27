using System;
using System.Collections.Generic;

namespace WhoPutThatThere
{
    // Relay 전송 대기열이 일시적으로 가득 찬 동안에만 메시지를 보관한다. 연결당 하나씩 쓴다.
    public sealed class RoomOutbox
    {
        public enum Result { Sent, Busy, Failed }

        public const int MaxPayload = 4096;
        private const int MaxBytes = 32 * 1024;
        private const int MaxMessages = 128;
        private const int FlushLimit = 16;

        private readonly Func<byte[], Result> transmit;
        private readonly Queue<byte[]> pending = new Queue<byte[]>();
        private int bufferedBytes;

        public RoomOutbox(Func<byte[], Result> transmit) =>
            this.transmit = transmit ?? throw new ArgumentNullException(nameof(transmit));

        public bool Send(byte[] payload)
        {
            if (payload == null || payload.Length == 0 || payload.Length > MaxPayload) return false;
            if (pending.Count == 0)
            {
                var result = transmit(payload);
                if (result != Result.Busy) return result == Result.Sent;
            }

            if (pending.Count >= MaxMessages || bufferedBytes + payload.Length > MaxBytes) return false;
            // 방 명단처럼 같은 배열을 다음 수신자용으로 바꿔 쓸 수 있으므로 원본을 참조하지 않는다.
            pending.Enqueue((byte[])payload.Clone());
            bufferedBytes += payload.Length;
            return true;
        }

        // 한 참가자의 밀린 메시지로 다른 참가자의 이번 프레임 전송을 가로막지 않는다.
        public bool Flush()
        {
            for (int i = 0; i < FlushLimit && pending.Count > 0; ++i)
            {
                var result = transmit(pending.Peek());
                if (result != Result.Sent) return result == Result.Busy;
                bufferedBytes -= pending.Dequeue().Length;
            }
            return true;
        }
    }
}
