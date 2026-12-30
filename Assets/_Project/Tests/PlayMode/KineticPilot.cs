#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    // 통과 검사와 촬영이 같은 이동 입력을 쓴다. 위치·속도·발판 시각을 직접 설정하지 않는다.
    internal sealed class KineticPilot
    {
        private readonly NetworkRace race;
        private readonly Vector3 origin;
        private Vector3 Feet => Vector3.ProjectOnPlane(race.Runner(0).transform.position - origin, Vector3.up);
        internal int Tick => race.DeviceTick;
        internal KineticPilot(NetworkRace race, Vector3 origin) { this.race = race; this.origin = origin; }

        private IEnumerable<PlayerCommand> Approach(Vector3 target)
        {
            for (int i = 0; i < 175; i++)
            {
                var delta = target - Feet;
                if (delta.sqrMagnitude < .82f) break;
                yield return new PlayerCommand(delta.normalized, true, false, false);
            }
            for (int i = 0; i < 10; i++) yield return default;
        }

        private IEnumerable<PlayerCommand> Board(Vector3 start, Vector3 heading, int align)
        {
            bool jumped = false;
            while (Tick < align + 10)
            {
                float distance = Vector3.Dot(Feet - start, heading);
                bool leap = !jumped && distance >= 1.55f;
                if (leap) jumped = true;
                yield return distance < 7.3f ? new PlayerCommand(heading, true, leap, false) : default;
            }
        }

        private IEnumerable<PlayerCommand> Dock(Vector3 center, Vector3 heading, int exit)
        {
            bool jumped = false;
            for (int i = 0; i < 90; i++)
            {
                float along = Vector3.Dot(Feet - center, heading);
                if (along >= exit + 4) yield break;
                bool leap = !jumped && along >= exit - 1.6f;
                if (leap) jumped = true;
                yield return new PlayerCommand((center + heading * (exit + 7) - Feet).normalized, true, leap, false);
            }
        }

        private int Next(int period, int phase)
        {
            int at = (Tick / period) * period + phase;
            return at > Tick ? at : at + period;
        }

        internal IEnumerable<PlayerCommand> Route(int index)
        {
            Vector3 east = Vector3.right, north = Vector3.forward;
            if (index == 2)
            {
                var starts = new[] { north * 5, new Vector3(-6, 0, 59), new Vector3(5, 0, 108) };
                for (int j = 0; j < 3; ++j)
                {
                    var start = starts[j];
                    var dir = j == 2 ? east : north;
                    if (j == 1)
                        foreach (var c in Approach(new Vector3(-6, 0, 54))) yield return c;
                    foreach (var c in Approach(start)) yield return c;
                    int at = Next(KineticMotion.TowerPeriod, j == 2 ? 208 : 28);
                    while (Tick < at) yield return default;
                    int jump = 0;
                    for (int i = 0; i < 164; ++i)
                    {
                        float d = Vector3.Dot(Feet - start, dir);
                        if (d >= 43) break;
                        bool leap = jump < 4 && d >= 1.6f + 12 * jump;
                        if (leap) jump++;
                        yield return new PlayerCommand(dir, true, leap, false);
                    }
                    foreach (var c in Approach(start + dir * 49)) yield return c;
                }
                yield break;
            }

            bool train = index == 1;
            Vector3[] staging = train ?
                new[] { north * 5, new Vector3(5, 0, 62), new Vector3(57, 0, 67) } :
                new[] { north * 5, new Vector3(29, 0, 24), new Vector3(48, 0, 53) };
            for (int i = 0; i < 3; i++)
            {
                var start = staging[i];
                Vector3 entry = i == 1 ? east : north;
                Vector3 exit = train ? entry : i == 0 ? east : north;
                foreach (var c in Approach(start)) yield return c;
                int align = Next(train ? KineticMotion.TrainPeriod : KineticMotion.RotorPeriod / 2, 0);
                if (align < Tick + 34) align += train ? KineticMotion.TrainPeriod : KineticMotion.RotorPeriod / 2;
                while (Tick < align - 30) yield return default;
                foreach (var c in Board(start, entry, align)) yield return c;
                if (train)
                {
                    // 1번 차량의 후미에 올라탄 뒤 지붕 중앙까지 조금 전진해 정차 시점에 내린다.
                    for (int n = 0; n < 15; n++) yield return new PlayerCommand(entry, true, false, false);
                    while (Tick < align + 118) yield return default;
                }
                else
                {
                    int turnTicks = i == 2 ? KineticMotion.RotorPeriod / 2 : KineticMotion.RotorPeriod / 4;
                    while (Tick < align + turnTicks - 8) yield return default;
                }
                Vector3 center = start + entry * (train ? 40 : 19);
                foreach (var c in Dock(center, exit, train ? 9 : 15)) yield return c;
                if (i != 2)
                {
                    Vector3 station = center + exit * (train ? 17 : 24);
                    foreach (var c in Approach(station)) yield return c;
                }
            }
            if (train)
            {
                foreach (var c in Approach(new Vector3(62, 0, 148))) yield return c;
            }
            else
            {
                foreach (var c in Approach(new Vector3(44, 0, 94))) yield return c;
                foreach (var c in Approach(new Vector3(44, 0, 112))) yield return c;
            }
        }
    }
}
#endif
