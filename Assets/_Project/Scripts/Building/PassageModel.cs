using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    // 날개 두 개와 지붕은 카메라가 주자와 마주 보는 쪽만 걷어낼 수 있게 분리한다.
    internal static class PassageModel
    {
        private static (int shell, int lining, int trim) Paint(LandmarkPower power) => power switch
        {
            LandmarkPower.Wings => (2, 5, 4),
            LandmarkPower.Spring => (2, 3, 6),
            LandmarkPower.Pause => (2, 3, 4),
            LandmarkPower.Bubble => (2, 4, 3),
            LandmarkPower.Comet => (2, 1, 4),
            LandmarkPower.Chute => (2, 5, 7),
            LandmarkPower.Magnet => (3, 2, 5),
            LandmarkPower.Moon => (1, 5, 4),
            LandmarkPower.Plunge => (2, 3, 4),
            LandmarkPower.Rush => (4, 6, 2),
            LandmarkPower.Brake => (1, 5, 3),
            LandmarkPower.Depart => (7, 5, 6),
            _ => (3, 2, 7)
        };

        private static float Rise(PassageSite s) => s.Power switch
        {
            LandmarkPower.Wings or LandmarkPower.Pause or LandmarkPower.Moon or LandmarkPower.Rush => 2.6f,
            LandmarkPower.Bubble or LandmarkPower.Spring => 2.1f,
            LandmarkPower.Comet or LandmarkPower.Depart or LandmarkPower.Brace => .9f,
            _ => 1.5f
        };

        internal static Mesh Roof(PassageSite s, bool economy)
        {
            var m = new ToyMould();
            var (shell, lining, trim) = Paint(s.Power);
            float half = s.Width * .5f + 1.04f, depth = s.Length * .5f;
            float y = s.Ceiling, rise = Rise(s);
            int sections = economy ? 12 : 24;
            // 주행면의 유효 높이는 그대로 두고, 지붕 윗면으로 건물의 부피를 만든다.
            // 일체형 객차와 라디오, 계단식 사무실은 수평 천장을 공유한다.
            switch (s.Power)
            {
                case LandmarkPower.Depart:
                case LandmarkPower.Comet:
                case LandmarkPower.Brace:
                    m.Bolster(shell, up * (y + .92f), new Vector3(2 * half + .6f, 2.12f, s.Length));
                    m.Bolster(lining, up * y, new Vector3(2 * half - .64f, .66f, s.Length - .82f));
                    break;
                case LandmarkPower.Pause:
                    // 급경사 박공과 벽돌 층을 분리해 시계 뒤로 집의 윤곽이 이어진다.
                    m.Vault(6, lining, half, y, rise, 0, s.Length, 3.6f, true, sections);
                    m.Vault(shell, shell, half + .79f, y + 3.32f, rise + .38f, 0,
                        s.Length + 1.28f, .92f, true, sections);
                    break;
                case LandmarkPower.Bubble:
                case LandmarkPower.Moon:
                case LandmarkPower.Plunge:
                    m.Vault(shell, lining, half, y, rise, 0, s.Length, 1.57f, false, sections);
                    break;
                case LandmarkPower.Spring:
                    m.Vault(shell, lining, half, y, rise, 0, s.Length, 3.08f, false, sections);
                    m.Vault(6, 6, half + .59f, y + 2.22f, rise, 0, s.Length + 1.21f, 1.47f, false, sections);
                    break;
                default:
                    // 공장과 역은 가운데를 열어서 실제 하늘을 보이게 한다.
                    bool gable = s.Power == LandmarkPower.Chute;
                    float thick = s.Power == LandmarkPower.Rush ? 4.4f : 2.42f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        m.Vault(shell, lining, half, y, rise, side * (depth + .2f) * .5f,
                            depth - .44f, thick, gable, sections);
                        m.Vault(trim, 6, half + .13f, y - .19f, rise, side * depth,
                            1.03f, .94f, gable, sections);
                    }
                    break;
            }
            PassageCrest.Crown(m, s, shell, trim, economy);
            return m.Finish("PassageVault_" + s.Power);
        }

        internal static Mesh Wing(PassageSite s, CourseLayout map, int side, bool economy)
        {
            var m = new ToyMould();
            var (shell, lining, trim) = Paint(s.Power);
            float half = s.Width * .5f;
            float eave = s.Ceiling - Rise(s);
            float x = (half + 1.02f) * side;
            float end = s.Length * .5f - .62f;
            float y = -Mathf.Abs(s.Exit.y - s.Entrance.y) * .5f;
            var cornice = new Vector3(x, eave - .24f, 0);

            // 지붕 양옆의 상층 관람실은 색면 하나와 길게 파인 유리창으로 읽힌다.
            // 측면 주행로 위에서는 아래층만 열고 창 안쪽에 간접등을 숨긴다.
            var outboard = right * side;
            var lounge = cornice + outboard * .69f;
            float height = Mathf.Min(4.2f, eave - 2.7f);
            m.Bolster(shell, lounge, new Vector3(3.91f, height, s.Length + .86f));
            m.Bolster(0, lounge - outboard * 1.86f, new Vector3(.32f, height * .56f, s.Length - 2));
            m.Bolster(lining, lounge - outboard * 2, new Vector3(.15f, height * .42f, s.Length - 2.32f));
            m.Bolster(6, lounge - outboard * 1.74f - up * (height * .39f),
                new Vector3(.55f, .36f, s.Length - 1.34f));
            if (!economy)
            {
                m.Bolster(0, lounge + outboard * 1.84f, new Vector3(.39f, height * .45f, s.Length - 1.68f));
                m.Bolster(trim, lounge + outboard * 1.67f - up * (height * .32f),
                    new Vector3(.66f, .29f, s.Length - .87f));
            }

            if (s.Power == LandmarkPower.Wings)
            {
                // 공장 분류 광장 바깥은 항공기 격납고의 양쪽 외벽이다.
                m.Bolster(shell, new Vector3(side * (half + 2.41f), eave * .41f, 0),
                    new Vector3(3.28f, eave + .84f, s.Length - .31f));
            }

            if (Free(map, s, x, 0, end))
            {
                // 주행 경계 너머의 열린 창이다. 낮은 창턱 너머로 실제 주변 경관이 보인다.
                m.Bolster(shell, new Vector3(x, (y - .05f) * .5f, 0),
                    new Vector3(1.46f, 3.5f - y, s.Length));
                m.Bolster(trim, new Vector3(x, 1.52f, 0), new Vector3(1.8f, .47f, s.Length));
                if (!economy)
                    m.Bolster(lining, new Vector3(x - side * .72f, .52f, 0),
                        new Vector3(.23f, 1.24f, s.Length - 2.8f));
            }

            float first = -s.Length;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                // 합류로 위를 막지 않게 가장 가까운 빈 자리를 찾는다. 폭이 좁은 승강장과
                // 양옆 계단 사이 1m 틈에는 가느다란 강철 지주를 쓴다.
                if (FindPier(map, s, x, sign, first, out float at, out float radius))
                {
                    first = at;
                    float pavement = s.Point(.5f + at / s.Length).y - s.Center.y;
                    var foot = new Vector3(x, pavement, at);
                    var cap = new Vector3(x, eave - 1, at);
                    bool slab = s.Power is LandmarkPower.Pause or LandmarkPower.Comet or LandmarkPower.Depart
                        or LandmarkPower.Brace or LandmarkPower.Chute or LandmarkPower.Magnet or LandmarkPower.Brake;
                    if (slab)
                    {
                        float run = radius;
                        while (run < 2.15f && Free(map, s, x, at, run + .28f - radius, radius + .04f))
                            run += .28f;
                        // 좁은 승강장은 양쪽에 여백이 확인되는 방향으로만 벽체를 넓힌다.
                        float cross = radius;
                        if (radius < .5f)
                            for (float dx = .29f; dx < .95f; dx += .29f)
                            {
                                if (!Free(map, s, x - dx, at, run - radius, radius + .04f) ||
                                    !Free(map, s, x + dx, at, run - radius, radius + .04f)) break;
                                cross = radius + dx;
                            }
                        int wall = s.Power == LandmarkPower.Pause ? 6 :
                            s.Power is LandmarkPower.Depart or LandmarkPower.Brake ? 0 : shell;
                        m.Bolster(wall, (foot + cap) * .5f,
                            new Vector3(cross * 1.92f, cap.y - pavement + 2, 1.94f * run));
                    }
                    else
                        m.Cord(shell, foot - up * 1.23f, cap, radius * 1.9f);
                    m.Bolster(trim, foot - up * .41f, new Vector3(radius * 2, 1.4f, radius * 2));
                    // S자 길의 빈 곳에 바닥처럼 보이는 가로보가 생기지 않도록 생략한다.
                    if (s.Power != LandmarkPower.Comet)
                    {
                        var joint = foot - up * 1.16f;
                        m.Spar(0, joint, new Vector3(0, joint.y, joint.z), radius * 1.16f);
                    }
                }
            }
            PassageCrest.Tower(m, s, side, cornice, shell, trim, economy);
            return m.Finish("PassageWing_" + s.Power);
        }

        private static bool FindPier(CourseLayout map, PassageSite s, float x, int side, float first,
            out float at, out float radius)
        {
            for (int size = 0; size < 2; ++size)
            {
                radius = size == 0 ? .96f : .38f;
                for (float step = .5f; step < s.Length; step += .25f)
                {
                    at = side * (s.Length * .5f - step);
                    if (at - first >= 3 && Free(map, s, x, at, 0, radius + .04f)) return true;
                }
            }
            at = radius = 0;
            return false;
        }

        private static bool Free(CourseLayout map, PassageSite site, float x, float z, float span, float radius = 1.14f)
        {
            if (site.Power == LandmarkPower.Wings) return true;
            var center = site.Center;
            foreach (var tile in map.Tiles)
            {
                if (tile.Height - tile.Underhang > center.y + site.Ceiling + 1 ||
                    tile.Height + tile.Rise < center.y - 9) continue;
                if (Mathf.Abs(tile.X - x) <= tile.Width * .5f + radius &&
                    Mathf.Abs(tile.Z - (z + center.z)) <= tile.Depth * .5f + span + radius) return false;
            }
            return true;
        }
    }
}
