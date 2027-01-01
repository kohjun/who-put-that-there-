using UnityEngine;

namespace WhoPutThatThere
{
    // HUD가 그려진 뒤 남은 자리에만 위치를 정한다. 위젯을 옮겨도 좌표를 두 군데서 바꿀 필요가 없다.
    internal sealed class RaceNameplates
    {
        private readonly Rect[] occupied = new Rect[32 + 2 * RoomSession.Capacity];
        private readonly Candidate[] order = new Candidate[RoomSession.Capacity];
        private int used, visible, previous;
        internal int Count { get; private set; }
        internal Candidate this[int index] => order[index];

        internal struct Candidate
        {
            internal int Slot;
            internal float Priority;
            internal Vector2 Anchor;
        }

        internal void Clear()
        {
            previous = visible;
            used = visible = Count = 0;
        }

        // UI와 달리 멀리 있는 작은 헬멧도 보호한다. 이름표가 없는 내 캐릭터와 관전 대상도 포함한다.
        internal void Project(int slot, Vector3 head, Vector2 feet, float radius, bool label, bool target)
        {
            float top = head.y - radius;
            if (used < occupied.Length)
                occupied[used++] = Rect.MinMaxRect(Mathf.Min(head.x, feet.x) - radius, Mathf.Min(top, feet.y),
                    Mathf.Max(head.x, feet.x) + radius, Mathf.Max(feet.y, head.y + radius));
            if (!label || Count == order.Length) return;

            // 구조 대상, 가까운 주자 순. 깊이가 비슷하면 직전 프레임에 보인 쪽을 유지한다.
            float depth = target ? -1 : head.z * ((previous & (1 << slot)) != 0 ? .92f : 1f);
            int index = Count++;
            while (index > 0 && depth < order[index - 1].Priority)
            {
                order[index] = order[index - 1];
                --index;
            }
            order[index] = new Candidate { Slot = slot, Priority = depth, Anchor = new Vector2(head.x, top - 7) };
        }

        internal void Reserve(Rect bounds)
        {
            if (used < occupied.Length && bounds.width >= 24 && bounds.height >= 20)
                occupied[used++] = bounds;
        }

        internal bool Place(ref Rect box, int slot = -1, bool target = false)
        {
            float minY = Mathf.Max(100, box.y - (target || slot < 0 ? 128 : 40));
            if (used == occupied.Length) return false;
            while (box.y >= minY)
            {
                float next = box.y;
                // 강조한 대상과 이웃한 이름표 사이에도 여백을 남긴다.
                Rect padded = Rect.MinMaxRect(box.xMin - 4, box.yMin - 4, box.xMax + 4, box.yMax + 4);
                for (int i = 0; i < used; i++)
                    if (padded.Overlaps(occupied[i]))
                        next = Mathf.Min(next, occupied[i].yMin - box.height - 4);
                if (next >= box.y)
                {
                    if (slot >= 0) visible |= 1 << slot;
                    occupied[used++] = box;
                    return true;
                }
                box.y = next;
            }
            // 멀리 떨어진 이름표를 다른 주자의 이름으로 오해하지 않도록 이번 프레임만 생략한다.
            return false;
        }
    }
}
