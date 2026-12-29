using UnityEngine;
using static UnityEngine.Vector3;
using static WhoPutThatThere.SignalMesh;

namespace WhoPutThatThere
{
    // 장치의 작동 궤적과 주자에게 확정된 충격을 분리한다. 빗나간 망치는 별을 만들지 않는다.
    internal sealed class DeviceStrokes
    {
        private static readonly Color Cream = new Color32(255, 239, 204, 255);
        private static readonly Color Honey = new Color32(255, 183, 10, 255);
        private static readonly Color Sky = new Color32(147, 221, 249, 255);
        private static readonly Color Mint = new Color32(0, 207, 189, 255);
        private static readonly Color Red = new Color32(254, 49, 67, 255);
        private static readonly Color Purple = new Color32(141, 100, 255, 255);
        private readonly SignalMesh mesh;

        public DeviceStrokes(SignalMesh mesh) => this.mesh = mesh;

        private static Color Fade(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            return color;
        }

        private void Arrow(Vector3 center, Vector3 dir, float size, Color color)
        {
            var across = Cross(up, dir) * size;
            var tail = center - dir * size;
            mesh.Stroke(center, tail - across, .065f, color, .45f);
            mesh.Stroke(center, tail + across, .065f, color, .45f);
        }

        private void Bolt(Vector3 a, Vector3 b, Vector3 offset, Color color)
        {
            var middle = (a + b) * .5f;
            mesh.Stroke(a, middle + offset, .042f, color);
            mesh.Stroke(middle + offset, middle - offset, .052f, color);
            mesh.Stroke(middle - offset, b, .042f, color);
        }

        private void Spray(Vector3 center, float age, float height, int count, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                var ray = Radial(i * 360f / count + 13f);
                float lift = height * (1 + (i % 3) * .26f);
                var head = center + ray * (.23f + age) + up * (age * (lift - age * 1.8f));
                mesh.Stroke(head, head - (ray + up * (lift - age * 3.6f)) * .12f,
                    .09f * (1f - age), Fade(color, 1f - age), .2f);
            }
        }

        // 0~80ms에는 별을 강조하고 그 뒤 방향선만 가늘게 남긴다.
        private void Strike(Vector3 center, Vector3 dir, float t, int count, Color tint)
        {
            if (t < .22f) mesh.Spark(center - dir * .36f, .36f - t, Cream);
            var side = Cross(up, dir);
            for (int i = 0; i < count; ++i)
            {
                float theta = i * 2f * Mathf.PI / count;
                var offset = side * Mathf.Sin(theta) + up * Mathf.Cos(theta);
                var head = center + offset * (.33f + .58f * t) + dir * (t * 1.65f);
                mesh.Stroke(head, head - dir * (.8f - .48f * t) - offset * .18f,
                    .085f * (1 - t), Fade(tint, 1 - t), .04f);
            }
        }

        public void Protection(Vector3 feet, int tick)
        {
            var center = feet + up * .105f;
            float yaw = tick * (110f / RoomSession.TickRate);
            mesh.Arc(center, .61f, yaw, 360, .052f, Fade(Mint, .94f), 16);
            for (int i = 0; i < 3; i++)
                mesh.Arc(center + up * .08f, .68f, i * 120 - yaw, 54, .035f, Fade(Cream, .86f), 4);
        }

        public void Contact(DeviceKind kind, Vector3 feet, Vector3 dir, Vector3 entrance, float t)
        {
            var ground = feet + up * .11f;
            var chest = feet + up * .86f;
            var side = Cross(up, dir);
            float strength = 1f - t;
            switch (kind)
            {
                case DeviceKind.MovingPlatform:
                    mesh.Arc(ground, .25f + t * .3f, 0, 360, .032f, Fade(Mint, strength * .7f), 12);
                    break;
                case DeviceKind.RotatingHammer:
                    Strike(chest, dir, t, 7, Honey);
                    break;
                case DeviceKind.TeleportPortal:
                    mesh.Arc(entrance + up * (.2f + strength), .9f * strength, 350 * t, 290, .075f, Fade(Purple, strength), 12);
                    mesh.Arc(ground + up * (t * 1.5f), .35f + t, -350 * t, -290, .085f, Fade(Cream, strength), 12);
                    break;
                case DeviceKind.JumpPad:
                    for (int i = 0; i < 2; i++)
                        mesh.Arc(ground + up * t * (1.5f + i), .3f + t * (.95f - i * .39f), 0, 360,
                            .085f, Fade(i == 0 ? Mint : Cream, strength), 14);
                    break;
                case DeviceKind.IceFloor:
                    for (int i = -1; i <= 1; i++)
                    {
                        var start = ground + side * (.21f * i);
                        var end = start - dir * (.34f + t * .65f) + side * (i * .29f);
                        Bolt(start, end, side * .08f + dir * .11f, Fade(Color.white, strength));
                    }
                    break;
                case DeviceKind.Fan:
                    for (int i = -1; i <= 1; ++i)
                    {
                        var end = chest + dir * t * 2f + side * i * .45f;
                        mesh.Stroke(end, end - dir + up * (i * .2f), .04f, Fade(Sky, strength), .1f);
                    }
                    break;
                case DeviceKind.Conveyor:
                    Arrow(ground + dir * (.55f + t), dir, .22f, Fade(Cream, strength));
                    break;
                case DeviceKind.Turntable:
                    mesh.Arc(ground, .46f, 320 * t, 165, .065f, Fade(Honey, strength));
                    break;
                case DeviceKind.Cannon:
                    Strike(chest, dir, t, 4, Red);
                    Spray(chest, t, 1.1f, 6, Honey);
                    break;
                case DeviceKind.Pendulum:
                    Strike(chest, dir, t, 5, Honey);
                    mesh.Arc(chest, .32f + .84f * t, 95, 170, .055f, Fade(Cream, strength), 9, true);
                    break;
                case DeviceKind.Punch:
                    Strike(chest, dir, t, 9, Red);
                    mesh.Arc(chest, .2f + 1.25f * t, 0, 360, .095f * strength, Fade(Cream, strength), 14, true);
                    break;
                case DeviceKind.Crusher:
                    mesh.Arc(ground, .3f + t, 0, 360, .12f * strength, Fade(Red, strength), 14);
                    Spray(ground, t, .9f, 8, Cream);
                    break;
                case DeviceKind.ElectricFloor:
                    for (int i = 0; i < 4; ++i)
                    {
                        var ray = Radial(i * 90 + Mathf.Floor(t * 5) * 53);
                        Bolt(ground + ray * .35f, chest + up * .94f + ray * .65f, ray * .33f + up * .14f, Fade(Honey, strength));
                    }
                    break;
                case DeviceKind.SpeedPad:
                    for (int i = 1; i <= 3; ++i)
                        Arrow(ground + dir * (t * 2f + i * .36f), dir, .36f, Fade(Mint, strength));
                    break;
                case DeviceKind.Banana:
                    for (int i = 0; i < 3; ++i)
                        mesh.Arc(ground + up * (.1f + t * strength * 3f), .35f + t * .6f, i * 120f + 310f * t, 66,
                            .1f, Fade(Honey, strength), 5);
                    break;
                case DeviceKind.BlackHole:
                    mesh.Arc(chest - up * (.52f * t), strength * .67f, -390f * t, 155, .062f, Fade(Purple, strength));
                    break;
                case DeviceKind.BlinkPlatform:
                    for (int i = 0; i < 4; i++)
                        mesh.Stroke(ground + Radial(i * 90f) * .45f, ground + Radial(i * 90f + 30f) * .45f + up * t,
                            .055f, Fade(Purple, strength), .2f);
                    break;
                case DeviceKind.Laser:
                    Strike(ground + up * .45f, dir, t, 3, Red);
                    for (int sign = -1; sign <= 1; sign += 2)
                        mesh.Stroke(chest + side * sign * (.6f + t), ground - side * sign * (.6f + t),
                            .085f * strength, Fade(Red, strength), .2f);
                    break;
                case DeviceKind.Saw:
                    Spray(ground, t, 1.95f, 11, Honey);
                    break;
                case DeviceKind.StickyFloor:
                    for (int i = -1; i <= 1; i++)
                    {
                        var foot = ground + side * i * .18f;
                        mesh.Stroke(foot, foot + dir * (.45f * t) + up * (t * strength * 1.8f), .12f * strength,
                            Fade(Purple, strength), .28f);
                    }
                    break;
                case DeviceKind.Bumper:
                    Strike(chest, dir, t, 6, Mint);
                    mesh.Arc(chest, .52f + .29f * Mathf.Sin(t * Mathf.PI), 0, 360, .06f, Fade(Honey, strength), 12, true);
                    break;
                case DeviceKind.MovingWall:
                    Strike(chest, dir, t, 4, Honey);
                    for (int i = -1; i <= 1; i++)
                        mesh.Stroke(chest + up * i * .4f, chest + up * i * .4f + dir * (1.1f + t),
                            .1f * strength, Fade(Red, strength), .05f);
                    break;
            }
        }

        // 시야를 옮겨도 애니메이션이 처음부터 시작하지 않도록 서버 기준 틱에서 직접 복원한다.
        public void Device(in PlacedDevice d, in DeviceSpec s, int tick, int trigger)
        {
            var pos = PlayerMotor.ToUnity(d.Position);
            var floor = pos + up * .14f;
            var dir = PlayerMotor.ToUnity(DeviceEffects.Forward(d.Rotation));
            var side = Cross(up, dir);
            float clock = tick / (float)RoomSession.TickRate;
            float cycle = Mathf.Repeat(clock, 1f);
            int elapsed = trigger < 0 ? -1 : tick - trigger;
            switch (d.Kind)
            {
                case DeviceKind.MovingPlatform:
                case DeviceKind.MovingWall:
                case DeviceKind.Punch:
                    float offset = MovingPlatformLogic.Offset(s, tick);
                    bool returning = offset < MovingPlatformLogic.Offset(s, Mathf.Max(0, tick - 1));
                    if (d.Kind == DeviceKind.Punch && returning) break;
                    var push = returning ? -dir : dir;
                    bool safe = d.Kind == DeviceKind.MovingPlatform;
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var tip = floor + dir * offset + side * i * (.5f * s.Width + .04f);
                        if (d.Kind == DeviceKind.Punch) tip += up * .7f;
                        mesh.Stroke(tip, tip - push * .96f, .06f, Fade(safe ? Mint : Honey, .68f), .02f);
                        if (!safe) Arrow(tip + push * .84f, push, .23f, Red);
                    }
                    break;
                case DeviceKind.RotatingHammer:
                    float yaw = RotatingHammerLogic.Yaw(d.Rotation * 90, s.AngularSpeed, tick);
                    float trail = Mathf.Clamp(-s.AngularSpeed * .27f, -100, 100);
                    mesh.Arc(pos + up * .85f, s.ArmLength, yaw, trail, .075f, Fade(Honey, .8f));
                    mesh.Arc(pos + up, s.ArmLength + .15f, yaw, trail * .7f, .035f, Fade(Cream, .65f));
                    break;
                case DeviceKind.TeleportPortal:
                    mesh.Arc(floor + up * (.62f * (1 - cycle)), .59f + .21f * (1 - cycle),
                        clock * 204f, 230f, .05f, Fade(Purple, .86f));
                    mesh.Arc(PlayerMotor.ToUnity(d.Exit) + up * (.14f + .62f * cycle), .59f + .21f * cycle,
                        -clock * 204f, -230f, .05f, Fade(Purple, .86f));
                    break;
                case DeviceKind.FakeFloor:
                    if (elapsed < 0) break;
                    int cracked = elapsed - DeviceEffects.Ticks(s.Delay);
                    if (cracked < 0)
                    {
                        for (int i = 0; i < 4; i++)
                            Bolt(floor, floor + Radial(i * 90 + 45) * s.Width * .55f,
                                Radial(i * 90) * .18f, Honey);
                    }
                    else if (cracked < Mathf.Min(13, DeviceEffects.Ticks(s.Restore)))
                        Spray(floor, cracked / 13f, -.35f, 9, Cream);
                    break;
                case DeviceKind.Fan:
                    for (int i = 0; i < 4; i++)
                    {
                        float wind = Mathf.Repeat(clock * s.Speed / s.Travel + i * .25f, 1f);
                        var tip = floor + up * (.25f + i * .31f) + side * Mathf.Sin(i * 4) * s.Width * .34f +
                            dir * wind * s.Travel;
                        mesh.Stroke(tip, tip - dir * Mathf.Min(wind * s.Travel, .94f), .065f,
                            Fade(Sky, 3 * wind * (1f - wind)), .05f);
                    }
                    break;
                case DeviceKind.Conveyor:
                    var belt = floor + dir * ((ConveyorLogic.Phase(tick, s) - .5f) * s.Depth);
                    Arrow(belt + side * .64f, dir, .15f, Mint);
                    Arrow(belt - side * .64f, dir, .15f, Mint);
                    break;
                case DeviceKind.Cannon:
                    var muzzle = pos + up * CannonLogic.Height;
                    if (CannonLogic.Shot(s, tick, out float distance, out int next))
                    {
                        var ball = muzzle + dir * distance;
                        mesh.Stroke(ball, ball - dir * Mathf.Min(distance, 1.8f), .21f, Fade(Honey, .84f), .05f);
                    }
                    else if (next - tick < 12)
                        mesh.Arc(muzzle + dir * s.Depth * .55f, (next - tick) * .046f, 0, 360, .055f, Red, 12, true);
                    break;
                case DeviceKind.Mine:
                    if (elapsed < 0) break;
                    int blast = elapsed - DeviceEffects.Ticks(s.Delay);
                    if (blast < 0)
                        mesh.Arc(floor, s.ArmLength, 0, 360, .07f, Red, 20);
                    else if (blast < Mathf.Min(12, DeviceEffects.Ticks(s.Cooldown)))
                    {
                        float age = blast / 12f;
                        mesh.Arc(floor, s.ArmLength * Mathf.Sqrt(age), 0, 360, .19f, Fade(Honey, 1 - age), 18);
                        Spray(floor, age, 2.5f, 11, Red);
                    }
                    break;
                case DeviceKind.Turntable:
                case DeviceKind.Saw:
                    float rotation = RotatingHammerLogic.Yaw(d.Rotation * 90, s.AngularSpeed, tick);
                    for (int i = 0; i < 3; ++i)
                        mesh.Arc(floor + up * (d.Kind == DeviceKind.Saw ? .21f : 0), s.Width * .51f,
                            rotation + i * 120, -Mathf.Sign(s.AngularSpeed) * 49f, .047f, d.Kind == DeviceKind.Saw ? Red : Honey, 4);
                    break;
                case DeviceKind.Pendulum:
                    var pivot = pos + up * (PendulumLogic.Height + s.ArmLength);
                    var previous = pivot;
                    for (int i = 0; i < 8; i++)
                    {
                        float theta = PendulumLogic.Swing(s, Mathf.Max(0, tick - i)) * Mathf.Deg2Rad;
                        var at = pivot + s.ArmLength * (dir * Mathf.Sin(theta) - up * Mathf.Cos(theta));
                        if (i > 0) mesh.Stroke(previous, at, .125f, Fade(Honey, 1f - i / 8f));
                        previous = at;
                    }
                    break;
                case DeviceKind.Crusher:
                case DeviceKind.BlinkPlatform:
                case DeviceKind.ElectricFloor:
                case DeviceKind.Laser:
                    Timed(d.Kind, s, tick, floor, dir, side);
                    break;
                case DeviceKind.BlackHole:
                    for (int i = 0; i < 3; ++i)
                    {
                        float phase = Mathf.Repeat(cycle + i / 3f, 1f);
                        mesh.Arc(floor + up * .14f, s.ArmLength * (1f - phase), phase * -305, -72, .063f,
                            Fade(Purple, 3 * phase * (1 - phase)), 6);
                    }
                    break;
                case DeviceKind.Lava:
                    for (int i = 0; i < 3; i++)
                    {
                        float bubble = Mathf.Repeat(cycle + i / 3f, 1f);
                        var center = floor + Radial(120 * i) * .51f + up * (.08f + bubble * bubble * .57f);
                        mesh.Arc(center, .045f + .13f * bubble, 0, 360, .035f, Fade(Honey, 1 - bubble * bubble), 7, true);
                    }
                    if (elapsed >= 0 && elapsed < 14) Spray(floor, elapsed / 14f, 3.15f, 10, Red);
                    break;
            }
        }

        private void Timed(DeviceKind kind, in DeviceSpec s, int tick, Vector3 floor, Vector3 dir, Vector3 side)
        {
            bool active = FactoryHazards.Active(s, tick, out bool warning);
            int period = DeviceEffects.Ticks(s.Delay) + DeviceEffects.Ticks(s.Restore);
            int remaining = period - tick % period;
            if (kind == DeviceKind.BlinkPlatform)
            {
                if (warning || (!active && remaining <= 9))
                    for (int i = 0; i < 4; i++)
                        mesh.Arc(floor, s.Width * .44f, i * 90f + 14, 62f, .052f, active ? Red : Mint, 4);
                return;
            }
            if (!active && remaining > 12) return;
            if (kind == DeviceKind.Laser)
            {
                // 열리기 직전에는 바닥에 점선을 긋는다. 실제 광선 높이와 구분한다.
                if (active) mesh.Spark(floor + dir * s.Travel + up * .41f, .15f, Honey);
                else
                    for (int i = 0; i < 8; ++i)
                        mesh.Stroke(floor + dir * s.Travel * (i / 8f), floor + dir * s.Travel * ((i + .55f) / 8f),
                            .045f, Red);
                return;
            }
            if (active)
            {
                if (kind == DeviceKind.Crusher)
                {
                    int age = tick % period;
                    if (age < 9) Spray(floor, age / 9f, 1.2f, 10, Honey);
                }
                else
                {
                    var charge = floor + up * .18f;
                    var kink = dir * (.32f * Mathf.Sin(tick * .81f)) + up * .19f;
                    Bolt(charge - side * s.Width * .41f, charge + side * s.Width * .41f, kink, Cream);
                }
            }
            else
            {
                float distance = s.Width * (.35f + remaining * .019f);
                for (int i = 0; i < 4; i++)
                {
                    var ray = Radial(i * 90f);
                    Arrow(floor + ray * distance, -ray, .2f, Honey);
                }
            }
        }
    }
}
