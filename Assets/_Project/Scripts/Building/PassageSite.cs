using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere
{
    // 좌표는 코스 원점 기준이다. 바닥과 통과 경로의 원본은 이미 방에서 공유하는 주행 조각이다.
    internal readonly struct PassageSite
    {
        internal readonly CourseTheme Theme;
        internal readonly CourseProfile Profile;
        internal readonly LandmarkPower Power;
        internal readonly Vector3 Entrance, Exit;
        internal readonly float Width, Ceiling;
        internal Vector3 Center => Point(.5f);
        internal Vector3 Forward => Vector3.forward;
        internal float Length => Exit.z - Entrance.z;
        private static readonly Dictionary<LandmarkPower, CourseLayout> patterns = new();

        private PassageSite(LandmarkPower power, CourseTheme theme, CourseProfile profile, float z0,
            float z1, float floor, float rise, float width, float ceiling)
        {
            Power = power;
            Theme = theme;
            Profile = profile;
            Entrance = new Vector3(0, floor, z0);
            Exit = new Vector3(0, floor + rise, z1);
            Width = width;
            Ceiling = ceiling;
        }

        internal Vector3 Point(float t)
        {
            t = Mathf.Clamp01(t);
            var p = Vector3.Lerp(Entrance, Exit, t);
            if (Power == LandmarkPower.Moon)
                p.y = Entrance.y + Mathf.Min((p.z - Entrance.z) * .25f, 2);
            if (Power == LandmarkPower.Comet)
            {
                // S자 도로의 물리 메시와 같은 단면 사이를 보간한다.
                var road = CourseTile.At(TileKind.Curve, 0, 8);
                float row = t * CurvedPath.Sections;
                int i = Mathf.Min((int)row, CurvedPath.Sections - 1);
                p.x = Mathf.Lerp(CurvedPath.Row(road, i, 0).x, CurvedPath.Row(road, i + 1, 0).x, row - i);
            }
            return p;
        }

        internal static bool TryFind(CourseLayout map, out PassageSite site)
        {
            var theme = map?.Theme ?? CourseTheme.Sky;
            var profile = map == null ? CourseProfile.Standard : LandmarkRule.ProfileFor(map);
            var power = LandmarkRule.For(map);
            // 입구 Z, 출구 Z, 입구 높이, 고저차, 기둥 사이 폭, 중앙 천장 높이.
            // 회전판·열차·붕괴탑은 움직이는 발판 직전의 고정 승강장을 사용한다.
            PassageSite Span(float from, float to, float y, float rise, float width, float ceiling) =>
                new PassageSite(power, theme, profile, from, to, y, rise, width, ceiling);
            site = power switch
            {
                LandmarkPower.Wings => Span(24.5f, 35.5f, 0, 0, 31, 10),
                LandmarkPower.Spring => Span(2, 15, 0, 0, 11, 8),
                LandmarkPower.Pause => Span(16.5f, 29.5f, 6, 0, 13, 8.5f),
                LandmarkPower.Bubble => Span(4.5f, 15.5f, 8, 0, 21, 8.2f),
                LandmarkPower.Comet => Span(0, 16, 0, 0, 13, 8),
                LandmarkPower.Chute => Span(9, 23, 0, 0, 9, 7.8f),
                LandmarkPower.Magnet => Span(16, 28, 30, -4, 11, 10),
                LandmarkPower.Moon => Span(16, 28, 6, 2, 11, 9),
                LandmarkPower.Plunge => Span(-2, 7, 96, 0, 17, 8.5f),
                LandmarkPower.Rush => Span(1, 11, 0, 0, 61, 11.5f),
                LandmarkPower.Brake or LandmarkPower.Depart or LandmarkPower.Brace => Span(-1, 7, 0, 0, 13, 8),
                _ => default
            };
            if (power == LandmarkPower.Wings) return true;
            if (power == LandmarkPower.None) return false;
            // 이름, 타일 순서, 도색, 멀리 떨어진 편집은 무관하다. 주행판이 사라지거나 옆길과
            // 상층 구조가 달라졌을 때 공식 건물이 사용자의 지형을 뚫지 않게 양방향으로 검사한다.
            if (!patterns.TryGetValue(power, out var pattern))
                patterns.Add(power, pattern = power switch
                {
                    LandmarkPower.Moon => ChallengeCourses.Create(0),
                    LandmarkPower.Plunge => ChallengeCourses.Create(1),
                    LandmarkPower.Rush => ChallengeCourses.Create(2),
                    LandmarkPower.Brake => KineticCourses.Create(0),
                    LandmarkPower.Depart => KineticCourses.Create(1),
                    LandmarkPower.Brace => KineticCourses.Create(2),
                    _ => OfficialCourses.Create(theme)
                });
            return site.ContainsLocalTiles(map, pattern) && site.ContainsLocalTiles(pattern, map);
        }

        private bool ContainsLocalTiles(CourseLayout map, CourseLayout source)
        {
            float y = Center.y;
            foreach (var tile in source.Tiles)
            {
                if (Mathf.Abs(tile.X) > (Width + tile.Width) * .5f + 5 ||
                    tile.Z + tile.Depth * .5f < Entrance.z - 3 || tile.Z - tile.Depth * .5f > Exit.z + 3 ||
                    tile.Height - tile.Underhang > y + Ceiling + 10 ||
                    tile.Height + tile.Rise < y - 12) continue;
                bool found = false;
                var key = tile;
                foreach (var t in map.Tiles)
                {
                    if (t.X != tile.X || t.Z != tile.Z) continue;
                    key.Tint = t.Tint;
                    if (!key.Equals(t)) continue;
                    found = true;
                    break;
                }
                if (!found) return false;
            }
            return true;
        }
    }
}
