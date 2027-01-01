using UnityEngine;
using static UnityEngine.Vector3;
using static WhoPutThatThere.SignalMesh;

namespace WhoPutThatThere
{
    // 주자 중심의 충격선과 구분되는 장치 중심 연출이다. 모두 기존 신호 메시 한 장에 그린다.
    internal sealed partial class DeviceStrokes
    {
        // 삼각기둥의 윗면, 단면, 밑면을 따로 채색한다. 시점에서 최대 세 면만 보인다.
        private void Wedge(Vector3 a, Vector3 b, Vector3 c, Vector3 under, Color top, Color edge)
        {
            mesh.Face(a, b, c, c, top);
            mesh.Face(a + under, c + under, b + under, b + under, Color.Lerp(edge, Color.black, .38f));
            mesh.Face(b, a, a + under, b + under, edge);
            mesh.Face(c, b, b + under, c + under, Color.Lerp(edge, Color.white, .18f));
            mesh.Face(a, c, c + under, a + under, Color.Lerp(edge, Color.black, .2f));
        }

        private void Chip(Vector3 at, float radius, float rotation, Color tint)
        {
            var q = Quaternion.Euler(rotation * 1.4f, rotation, rotation * .39f);
            var right = q * Vector3.right * radius;
            var front = q * forward * radius;
            Wedge(at - front, at + front - right, at + front + right, q * down * radius * .84f,
                tint, Color.Lerp(tint, new Color32(25, 39, 74, 255), .32f));
        }

        // 붕괴 경고의 네 대각선대로 갈라진다. 판은 다시 밟을 수 없도록 아래로만 흩어진다.
        private void SplitDeck(Vector3 at, Vector3 side, Vector3 dir, float t, bool economy)
        {
            float size = .97f * (1 - Mathf.SmoothStep(0, 1, (t - .54f) / .46f));
            var corner = dir - side;
            for (int i = 0; i < 4; ++i)
            {
                var next = i switch { 0 => dir + side, 1 => side - dir, 2 => -dir - side, _ => dir - side };
                var center = (corner + next) / 3f;
                var normal = center.normalized;
                var axis = Cross(up, normal);
                var rotation = Quaternion.AngleAxis(t * (111 + i * 31), axis);
                var start = at + center + normal * (.06f + .63f * t)
                    - up * (t * (.31f + i * .12f + t * 3.8f));
                var a = start - rotation * center * size;
                var b = a + rotation * corner * size;
                var c = a + rotation * next * size;
                Wedge(a, b, c, rotation * down * (.29f * size), Cream, new Color32(255, 105, 31, 255));
                if (!economy)
                    Chip(at + corner * (.58f + t) + up * (t * (1.1f - 4.6f * t)), .105f * size, 89 * i + t * 245, Honey);
                corner = next;
            }
        }

        // 포구와 장갑의 면을 따라 퍼지는 압력파. 카메라가 옆으로 돌아도 축이 바뀌지 않는다.
        private void Pressure(Vector3 at, Vector3 side, float radius, float t, Color tint, bool economy)
        {
            int count = economy ? 8 : 12;
            var last = at + up * radius;
            for (int i = 1; i <= count; ++i)
            {
                var angle = Radial(i * 360f / count);
                var ray = side * angle.x + up * angle.z;
                var next = at + ray * radius;
                mesh.Stroke(last, next, .105f * (1 - t), Fade(i % 3 == 1 ? Cream : tint, 1 - t * t));
                if (!economy && i % 3 == 0)
                    mesh.Stroke(next + ray * .06f, next + ray * (.34f - t * .26f), .115f * (1 - t), tint, .12f);
                last = next;
            }
        }

        // 양면 과녁의 둘레에서 튀어나와 다시 감기는 스프링이다. 첫 반동에서 가장 길어진다.
        private void Recoil(Vector3 at, Vector3 side, Vector3 axis, float t, bool economy)
        {
            float spring = Mathf.Sin(Mathf.PI * Mathf.Pow(t, .57f)) * (1 - t);
            int segments = economy ? 7 : 12;
            var start = at + up * .43f;
            for (int i = 1; i <= segments; ++i)
            {
                float along = i / (float)segments;
                var phase = Radial(along * 380);
                var end = at + axis * (along * spring) +
                    (side * phase.x + up * phase.z) * (.43f + .38f * along * spring);
                mesh.Stroke(start, end, (.059f + .032f * along) * (1 - t),
                    Fade(Cream, (1 - t) * (economy ? .55f : .79f)));
                start = end;
            }
        }

        private void Scatter(Vector3 at, float t, int count, float spread, float lift, Color tint)
        {
            for (int i = 0; i < count; ++i)
            {
                var ray = Radial(i * (360f / count) + 17f);
                var p = at + ray * (.21f + spread * t)
                    + up * (t * (lift * (1 + .14f * (i % 3)) - t * 3.5f));
                Chip(p, (.137f + .038f * (i % 2)) * (1 - t), 37 * i + t * 307, i == 0 ? Cream : tint);
            }
        }

        // 충격 직후 굵은 쪽이 먼저 나아가고 꼬리가 따라잡는다. 기계의 회전 방향을 시점과 분리한다.
        private void StrikeFan(Vector3 at, Vector3 impulse, float offset, float t, Color tint, bool economy)
        {
            float wave = t * (2 - t);
            float tail = 1 - t;
            Vector3 across = Cross(up, impulse);
            int rays = economy ? 3 : 5;
            for (int i = 0; i < rays; ++i)
            {
                float f = i * 2f / (rays - 1) - 1;
                Vector3 ray = (impulse + across * (.64f * f) + up * (.38f - .46f * f * f)).normalized;
                var head = at + ray * (offset + wave * (1.38f - .41f * f * f));
                mesh.Stroke(head, head - ray * (.6f * tail + .1f), .16f * tail,
                    Fade(f == 0 ? Cream : tint, tail), .1f);
            }
        }

        internal void Breakup(in PlacedDevice d, in DeviceSpec s, Vector3 at, float t, bool exit, bool economy,
            Vector3 impulse = default)
        {
            var dir = PlayerMotor.ToUnity(DeviceEffects.Forward(d.Rotation));
            if (impulse.sqrMagnitude < .001f) impulse = dir;
            var side = Cross(up, dir);
            var floor = at + up * .16f;
            float wave = t * (2 - t);
            float decay = 1 - t;
            float rise = t * decay * 4;
            int count = economy ? 3 : 5;
            switch (d.Kind)
            {
                case DeviceKind.FakeFloor:
                    SplitDeck(at, side * (.5f * s.Width), dir * (.5f * s.Depth), t, economy);
                    break;
                case DeviceKind.Bumper:
                    for (int sign = -1; sign <= 1; sign += 2)
                        Recoil(at + up * .8f + dir * (sign * .59f * s.Depth), side * sign, dir * sign, t, economy);
                    break;
                case DeviceKind.RotatingHammer:
                    StrikeFan(at, impulse, .57f, t, Red, economy);
                    break;
                case DeviceKind.Mine:
                    Scatter(floor, t, count, Mathf.Min(s.ArmLength, 2.5f), 3.4f, Honey);
                    break;
                case DeviceKind.Lava:
                    Scatter(floor, t, count, .83f, 4.35f, Red);
                    break;
                case DeviceKind.IceFloor:
                    Scatter(floor, t, count, 1.45f, 1.75f, Sky);
                    break;
                case DeviceKind.Crusher:
                    Scatter(at + up * .08f, t, count, s.Width * .86f, 1.95f, Honey);
                    break;
                case DeviceKind.Cannon:
                    Pressure(at + dir * (.1f + wave * .7f), side, .32f + wave * .56f, t, Red, economy);
                    break;
                case DeviceKind.Punch:
                    Pressure(at + dir * (.64f + t * 1.65f) + up * .83f, side, .42f + wave * .76f, t, Cream, economy);
                    break;
                case DeviceKind.JumpPad:
                    // 1.5바퀴 스프링이 솟았다가 발판 안으로 되감긴다.
                    int steps = economy ? 12 : 21;
                    var previous = floor + dir * .56f;
                    for (int i = 1; i <= steps; i++)
                    {
                        float f = i / (float)steps;
                        var point = floor + Radial(d.Rotation * 90 + f * 540) * (.56f - .22f * f)
                            + up * (rise * f * 1.22f);
                        mesh.Stroke(previous, point, .075f * decay, Honey);
                        previous = point;
                    }
                    break;
                case DeviceKind.TeleportPortal:
                    for (int i = 0; i < count; ++i)
                    {
                        float phase = exit ? t : decay;
                        var arc = Radial(i * 360f / count + phase * 135);
                        var p = at + up * 1.08f + (side * (.73f * arc.x) + up * (.92f * arc.z)) * phase;
                        Chip(p + dir * (.64f * rise), .092f * decay, i * 50 + t * 280, exit ? Mint : Purple);
                    }
                    break;
                case DeviceKind.BlackHole:
                case DeviceKind.Turntable:
                case DeviceKind.Saw:
                    bool sink = d.Kind == DeviceKind.BlackHole;
                    bool saw = d.Kind == DeviceKind.Saw;
                    float radius = sink ? Mathf.Min(2.4f, s.ArmLength) * decay : s.Width * .5f + .48f * t;
                    for (int i = 0; i < count; i++)
                    {
                        var radial = Radial(i * 360f / count + t * (sink ? -310 : Mathf.Sign(s.AngularSpeed) * 180));
                        var tip = floor + radial * radius + up * (saw ? .31f + .5f * rise : sink ? .44f * decay : .12f);
                        if (sink) Chip(tip, .142f * decay, (i + t) * 241, Purple);
                        else mesh.Stroke(tip, tip - Cross(up, radial) * (Mathf.Sign(s.AngularSpeed) * (saw ? .5f : .31f)),
                            decay * .14f, saw ? Honey : Mint, saw ? .02f : .56f);
                    }
                    break;
                case DeviceKind.Pendulum:
                    StrikeFan(at, impulse, PendulumLogic.Radius + .15f, t, Honey, economy);
                    break;
                case DeviceKind.Fan:
                    for (int i = 0; i < count; i++)
                    {
                        var spin = Radial(t * 300 + 360f * i / count);
                        var p = at + up * .97f + (side * spin.x + up * spin.z) * (.51f + .41f * t);
                        var tip = p + dir * (.34f + s.Travel * .64f * t);
                        mesh.Stroke(tip, tip - dir * (.22f + .42f * rise), .11f * decay, Sky, .16f);
                    }
                    break;
                case DeviceKind.Banana:
                    // 세 갈래의 껍질이 끝부터 들려 바깥쪽으로 접힌다.
                    for (int i = 0; i < 3; i++)
                    {
                        var ray = Radial(i * 120 + wave * 56);
                        var hinge = floor + ray * (.48f + .31f * t);
                        var curl = hinge + up * (.43f * rise) + ray * (.34f - .54f * rise);
                        mesh.Stroke(floor + ray * .21f, hinge, decay * .21f, Honey);
                        mesh.Stroke(hinge, curl, decay * .21f, Cream, .33f);
                    }
                    break;
                case DeviceKind.StickyFloor:
                    for (int i = -1; i <= 1; i++)
                    {
                        var start = floor + side * (s.Width * .29f * i);
                        var end = start + up * (rise * (.89f - .14f * i)) + dir * (.25f * wave);
                        mesh.Stroke(start, end, .23f * decay, Purple, .18f);
                        Chip(end, .13f * decay, 72f * i + 90 * t, Purple);
                    }
                    break;
                case DeviceKind.ElectricFloor:
                case DeviceKind.BlinkPlatform:
                    for (int i = 0; i < 4; i++)
                    {
                        var corner = floor + side * ((i < 2 ? -.43f : .43f) * s.Width)
                            + dir * ((i % 2 == 0 ? -.43f : .43f) * s.Depth);
                        if (d.Kind == DeviceKind.ElectricFloor)
                            Bolt(corner, corner + up * (.16f + .69f * rise), (side + dir) * .19f, Fade(Honey, decay));
                        else Chip(corner + up * (.7f * t), .19f * decay, i * 60 + 370 * t, Purple);
                    }
                    break;
                case DeviceKind.Laser:
                    for (int i = 0; i < count; i++)
                    {
                        var from = at + up * .55f + dir * (s.Travel * (i + .5f) / count);
                        var ray = side * (i % 2 == 0 ? 1 : -1) + up;
                        mesh.Stroke(from + ray * (.14f + .6f * t), from + ray * (.44f + .7f * t),
                            .11f * decay, Red, .02f);
                    }
                    break;
                case DeviceKind.MovingPlatform:
                case DeviceKind.Conveyor:
                case DeviceKind.SpeedPad:
                case DeviceKind.MovingWall:
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        var edge = at + side * (sign * s.Width * .51f);
                        if (d.Kind == DeviceKind.MovingWall)
                        {
                            for (int i = 0; i < (economy ? 1 : 2); i++)
                            {
                                var tip = edge + up * (.61f + .46f * i) + impulse * (.51f + wave * (1.16f - i * .27f));
                                mesh.Stroke(tip, tip - impulse * .66f, .126f * decay, i == 0 ? Red : Cream, .16f);
                            }
                        }
                        else if (d.Kind == DeviceKind.MovingPlatform)
                            mesh.Arc(edge - up * (.1f + .52f * t), .23f + wave * .35f, 0, 360, .082f * decay, Sky);
                        else if (d.Kind == DeviceKind.Conveyor)
                        {
                            for (int i = -1; i <= 1; i++)
                                Chip(edge + up * (.19f * rise) + dir * ((i * .28f + t * .3f) * s.Depth),
                                    .104f * decay, 360 * t, Honey);
                        }
                        else
                        {
                            var nose = edge + up * (.19f + rise * .24f) + dir * (wave * 2.1f);
                            mesh.Stroke(nose, nose - dir * 1.64f, .145f * decay, Mint, .08f);
                            mesh.Stroke(nose + up * .15f, nose + up * .15f - dir, .065f * decay, Cream, .15f);
                        }
                    }
                    break;
            }
        }
    }
}
