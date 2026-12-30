using UnityEngine;

namespace WhoPutThatThere
{
    // HUD가 그려진 뒤 남은 자리에만 위치를 정한다. 위젯을 옮겨도 좌표를 두 군데서 바꿀 필요가 없다.
    internal sealed class RaceNameplates
    {
        private readonly Rect[] occupied = new Rect[32 + RoomSession.Capacity];
        private int used;

        internal void Clear() => used = 0;

        internal void Reserve(Rect bounds)
        {
            if (used < occupied.Length && bounds.width >= 24 && bounds.height >= 20)
                occupied[used++] = bounds;
        }

        internal bool Place(ref Rect box)
        {
            float minY = Mathf.Max(100, box.y - 128);
            if (used == occupied.Length) return false;
            while (box.y >= minY)
            {
                float next = box.y;
                // 대상 테두리와 이웃한 이름표 사이에도 여백을 남긴다.
                Rect padded = Rect.MinMaxRect(box.xMin - 4, box.yMin - 4, box.xMax + 4, box.yMax + 4);
                for (int i = 0; i < used; i++)
                    if (padded.Overlaps(occupied[i]))
                        next = Mathf.Min(next, occupied[i].yMin - box.height - 4);
                if (next >= box.y)
                {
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
