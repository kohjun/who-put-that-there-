using UnityEngine;

namespace WhoPutThatThere
{
    // 화면 좌측에 상위 세 명을 표시하고 내가 그 밖에 있을 때만 내 행을 추가한다.
    internal sealed class LiveStandings
    {
        internal const int Leaders = 3;
        private const float Left = 24, Width = 240;
        internal const float Right = Left + Width;
        private readonly int[] slots = new int[Leaders + 1];
        private readonly int[] positions = new int[Leaders + 1];
        internal int Count { get; private set; }
        internal int Slot(int row) => slots[row];
        internal int Position(int row) => positions[row];

        internal static Rect Row(int index) => new Rect(Left, 22 + index * 46, Width, 40);

        internal void Refresh(RoomSession room, int localSlot)
        {
            System.Array.Fill(slots, -1);
            for (int slot = 0; slot < room.Players.Length; slot++)
            {
                int rank = RaceOrder.Position(room, slot);
                if (rank == 0) continue;
                if (rank <= Leaders) slots[rank - 1] = slot;
                else if (slot == localSlot)
                {
                    slots[Leaders] = slot;
                    positions[Leaders] = rank;
                }
            }

            // 완주 후 퇴장한 사람이 있어도 후속 완주자의 실제 등수는 유지한다.
            Count = 0;
            for (int i = 0; i < slots.Length; ++i)
            {
                if (slots[i] < 0) continue;
                slots[Count] = slots[i];
                positions[Count] = i < Leaders ? i + 1 : positions[Leaders];
                ++Count;
            }
        }
    }
}
