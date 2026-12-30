using UnityEngine;

namespace WhoPutThatThere
{
    // 표정은 로컬에서만 쓴다. 참가자가 고른 눈 번호와 방에서 교환하는 손짓 번호를 늘리지 않는다.
    internal enum RobotMood : byte { Outfit, Wink, Laugh, Star, Wide, Focus, Squeeze, Dizzy, Sad }

    // 같은 손짓을 대기실 모형과 레이스 모델 양쪽에 적용한다. 모터와 캡슐은 갱신하지 않는다.
    internal struct RobotAct
    {
        internal float Left, Right, Forward, Nodding, Tilt, Look, Crouch, Wrist, Curl, Lift, Face;
        internal float LeftWrist, LeftPitch, RightPitch, Twist, Step, Glance;
        internal RobotMood Mood;

        internal static RobotGesture Key()
        {
            if (!Application.isFocused) return RobotGesture.Idle;
            if (Input.GetKeyDown(KeyCode.F6)) return RobotGesture.Wave;
            if (Input.GetKeyDown(KeyCode.F7)) return RobotGesture.Cheer;
            if (Input.GetKeyDown(KeyCode.F8)) return RobotGesture.Bow;
            return RobotGesture.Idle;
        }

        // 처음과 끝에서 각속도를 0으로 만들어 다음 동작으로 이어지는 구간을 남긴다.
        private static float Hold(float t, float start, float end, float ease) =>
            Mathf.SmoothStep(0, 1, (t - start) / ease) * Mathf.SmoothStep(0, 1, (end - t) / ease);

        // 발이 뜬 구간의 높이만 포물선으로 계산한다. 착지 전후 압축은 따로 연출한다.
        private static float Hop(float t, float start, float duration)
        {
            float u = Mathf.Clamp01((t - start) / duration);
            return 4 * u * (1 - u);
        }

        internal static RobotAct Sample(RobotGesture gesture, float t)
        {
            t = Mathf.Max(0, t);
            if (gesture == RobotGesture.Idle) return Rest(Mathf.Repeat(t, 12));
            if (gesture == RobotGesture.Victory) return Celebrate(Mathf.Repeat(t, 3.6f));

            var pose = new RobotAct();
            float amount = gesture == RobotGesture.Defeat ? Mathf.SmoothStep(0, 1, t * 4) :
                Hold(t, 0, RoomSession.GestureDuration, .26f);
            float wave = Mathf.Sin(14 * t);
            switch (gesture)
            {
                case RobotGesture.Wave:
                    pose.Right = (96 + wave * 15) * amount;
                    pose.Left = 9 * amount;
                    pose.RightPitch = -22 * amount;
                    pose.Wrist = Mathf.Sin(14 * t - .65f) * 41 * amount;
                    pose.Nodding = 6 * Mathf.Sin(t * 6) * amount;
                    pose.Tilt = -9 * amount;
                    pose.Look = 10 * amount;
                    pose.Twist = -8 * amount;
                    if (t > .44f && t < .85f) pose.Mood = RobotMood.Wink;
                    break;
                case RobotGesture.Cheer:
                    float beat = Mathf.Sin(t * 10.2f);
                    pose.Left = pose.Right = (97 + 15 * beat) * amount;
                    pose.Lift = (Hop(t, .26f, .32f) + Hop(t, .89f, .32f)) * .056f;
                    pose.Nodding = -8 * beat * amount;
                    pose.Crouch = .056f * (Hold(t, .03f, .26f, .12f) +
                        Hold(t, .58f, .89f, .16f) + Hold(t, 1.21f, 1.53f, .16f));
                    pose.Tilt = Mathf.Sin(t * 5.1f) * 7 * amount;
                    pose.Curl = (15 - beat * 13) * amount;
                    pose.LeftWrist = -17 * beat * amount;
                    pose.Wrist = -pose.LeftWrist;
                    if (amount > .65f) pose.Mood = RobotMood.Laugh;
                    break;
                case RobotGesture.Bow:
                    float depth = Hold(t, .09f, 1.42f, .38f);
                    pose.Nodding = 18 * depth;
                    pose.Forward = 25 * depth;
                    pose.Crouch = .058f * depth;
                    pose.Curl = 20 * depth;
                    pose.Face = .86f * depth;
                    pose.Left = pose.Right = -9 * depth;
                    if (t > 1.27f && t < 1.56f) pose.Mood = RobotMood.Laugh;
                    break;
                case RobotGesture.Defeat:
                    pose.Forward = 11 * amount;
                    pose.Nodding = (13 + 3 * Mathf.Sin(t * 3)) * amount;
                    pose.Left = pose.Right = -5 * amount;
                    pose.Look = 10 * Mathf.Sin(t * 5) * amount;
                    pose.Crouch = .04f * amount;
                    pose.Face = .67f * amount;
                    if (amount > .5f) pose.Mood = RobotMood.Sad;
                    break;
            }
            return pose;
        }

        private static RobotAct Rest(float t)
        {
            var pose = new RobotAct();
            // 시선이 먼저 움직이고 고개가 뒤따른다. 뒤쪽에 달린 태엽을 돌아보는 동작이다.
            if (t < 3)
            {
                pose.Glance = Hold(t, .2f, 2.1f, .17f);
                float turn = Hold(t, .4f, 2.35f, .6f);
                pose.Look = turn * 22;
                pose.Nodding = -5 * turn;
                pose.Tilt = -7 * turn;
                pose.Twist = 8 * turn;
            }
            else if (t < 6)
            {
                // 왼쪽 장갑을 들어 손목을 돌려 본다.
                float check = Hold(t, 3.12f, 5.72f, .55f);
                pose.Left = 29 * check;
                pose.LeftPitch = -58 * check;
                pose.LeftWrist = 38 * Mathf.Sin(t * 9) * check;
                pose.Look = -19 * check;
                pose.Glance = -check;
                pose.Nodding = 13 * check;
                pose.Tilt = 6 * check;
                pose.Curl = check * 17;
            }
            else if (t < 9)
            {
                // 태엽을 풀듯 어깨를 번갈아 들고 잠시 한쪽으로 기댄다.
                float sway = Hold(t, 6.12f, 8.86f, .54f) * Mathf.Sin((t - 6) * 2.6f);
                pose.Left = 24 * Mathf.Max(0, sway);
                pose.Right = 24 * Mathf.Max(0, -sway);
                pose.Tilt = 9 * sway;
                pose.Twist = -14 * sway;
                pose.Look = -8 * sway;
                if (t > 7.52f && t < 7.88f) pose.Mood = RobotMood.Wink;
            }
            else
            {
                float stretch = Hold(t, 9.28f, 11.63f, .74f);
                pose.Left = pose.Right = 86 * stretch;
                pose.Nodding = -8 * stretch;
                pose.Curl = 18 * stretch;
                pose.LeftWrist = -25 * stretch;
                pose.Wrist = 25 * stretch;
                if (stretch > .85f) pose.Mood = RobotMood.Laugh;
            }
            return pose;
        }

        private static RobotAct Celebrate(float t)
        {
            // 모았다가 한 번 높게 뛰고 양손을 번갈아 든 뒤 마지막에 별눈으로 정면을 본다.
            float load = Hold(t, 0, .28f, .14f);
            float jump = Hop(t, .28f, .48f);
            float land = Hold(t, .76f, 1.05f, .13f);
            float open = Hold(t, .16f, 1.1f, .25f);
            float right = Hold(t, .97f, 1.82f, .29f);
            float left = Hold(t, 1.64f, 2.49f, .29f);
            float finale = Hold(t, 2.35f, 3.54f, .29f);
            float side = right - left;
            return new RobotAct
            {
                Crouch = .084f * load + .069f * land,
                Lift = .165f * jump,
                Left = 96 * open + 102 * left + 17 * right + 83 * finale,
                Right = 96 * open + 102 * right + 17 * left + 105 * finale,
                Forward = 12 * (load + land) - 7 * jump,
                Nodding = -10 * jump + 6 * land - 5 * finale,
                Tilt = -12 * side + 7 * finale,
                Twist = 17 * side,
                Look = -6 * side,
                Curl = 26 * (load + land) + 13 * (right + left + finale),
                Step = 28 * jump + 20 * side,
                LeftWrist = -27 * (left + finale),
                Wrist = 27 * (right + finale),
                Mood = jump > .05f || finale > .48f ? RobotMood.Star :
                    open + left + right > .55f ? RobotMood.Laugh : RobotMood.Outfit
            };
        }

        // 뒤에서 보는 주자도 반응을 읽을 수 있게 팔과 상체로 효과를 구분한다.
        // 같은 잔여 틱은 같은 자세를 낸다. 여기서 힘을 더하거나 지면 판정을 바꾸지 않는다.
        internal static RobotAct Trapped(in RunnerPose pose)
        {
            if (pose.TrapTicks <= 0 || !CourseTile.IsTrapKind(pose.Trap)) return default;
            int age = Mathf.Max(0, MapTrapRules.Duration(pose.Trap) - pose.TrapTicks);
            float twitch = Mathf.Sin(age * .57f);
            switch (pose.Trap)
            {
                case TileKind.Taffy:
                    float stretch = Mathf.Clamp01(age / 14f);
                    return new RobotAct { Forward = -17 * stretch, Left = 36, Right = 19, Step = 17 * stretch,
                        Nodding = 11, Curl = 23 };
                case TileKind.ClockLock:
                    return new RobotAct { Right = 50, LeftPitch = -53, Step = -21, Look = 19, Tilt = 7 };
                case TileKind.Bubble:
                    return pose.TrapPushed
                        ? new RobotAct { Twist = 26, Tilt = 18, Curl = 35, Wrist = -36, LeftWrist = 36 }
                        : new RobotAct { Tilt = twitch * 12, Curl = 13, Look = -17 * twitch };
                case TileKind.Neon:
                    float shock = age / 7 % 2 == 0 ? 1 : -1;
                    return new RobotAct { Twist = 16 * shock, Tilt = -21 * shock,
                        Left = 51 - 37 * shock, Right = 51 + 37 * shock };
                case TileKind.Jet:
                    return new RobotAct { Forward = 16, LeftPitch = -57, RightPitch = -70, Curl = 27, Nodding = 9 };
                case TileKind.Magnet:
                    return new RobotAct { Forward = -15, Left = 31, Right = 31, LeftPitch = 19, RightPitch = 19,
                        Tilt = 8 * twitch };
                case TileKind.Downdraft:
                    return new RobotAct { Forward = 14, Left = 28, Right = 28, Nodding = 12, Curl = 21 };
                case TileKind.Geyser:
                    return new RobotAct { Forward = -8, Nodding = -15, LeftPitch = 31, RightPitch = 31, Step = 22 };
                case TileKind.Popcorn:
                    float kick = age / 14 % 2 == 0 ? 1 : -1;
                    return new RobotAct { Step = 24 * kick, Twist = -14 * kick, Tilt = 19 * kick, Curl = 12 };
                case TileKind.Vortex:
                    return new RobotAct { Twist = 37 * twitch, Look = -22 * twitch, Tilt = 16, Left = 22, Right = 50 };
                case TileKind.Switch:
                    return new RobotAct { Left = 67, RightPitch = -41, Tilt = -17, Look = 21 };
                case TileKind.Wreck:
                    return new RobotAct { Forward = 12, Nodding = 13, Curl = 32, Tilt = -8 * twitch };
                default: return default;
            }
        }

        // 쓰러진 쪽 손을 먼저 뻗고, 반대편 발로 밀어 일어선다. 다시 달리면
        // 보폭을 가리지 않게 손과 고개 위주로 짧게 연출한다.
        internal static RobotAct Stand(in RunnerMotion motion)
        {
            float t = motion.RiseProgress;
            if (t <= 0) return default;
            float side = motion.StrikeSide;
            float plant = Hold(t, 0, .64f, .22f) * motion.StrikeForce;
            float rebound = Hold(t, .38f, 1, .30f) * motion.StrikeForce;
            float slow = 1 - Mathf.Clamp01(motion.Speed / 5f);
            return new RobotAct
            {
                LeftPitch = -plant * (19 + side * 16),
                RightPitch = -plant * (19 - side * 16),
                Left = rebound * (31 + side * 10),
                Right = rebound * (31 - side * 10),
                Twist = side * (14 * plant - 7 * rebound),
                Tilt = -side * rebound * 9,
                Nodding = 12 * plant - 15 * rebound,
                Curl = 16 * plant,
                Step = -side * 18 * slow * rebound,
                Lift = .038f * slow * rebound,
                Crouch = -.042f * rebound
            };
        }

        // 피격·매달림 등은 진행 중인 손짓보다 우선한다. 표정은 판정에 입력으로 사용하지 않는다.
        internal static RobotMood Reaction(in RunnerMotion motion, in RunnerPose pose, RobotMood acting,
            bool reaching, bool pushing)
        {
            if (motion.Stunned)
                return motion.StrikeAge < .087f && motion.StrikeForce > .35f
                    ? RobotMood.Squeeze : RobotMood.Dizzy;
            if (pose.TrapTicks > 0)
            {
                switch (pose.Trap)
                {
                    case TileKind.Neon:
                    case TileKind.Wreck:
                    case TileKind.Vortex: return RobotMood.Dizzy;
                    case TileKind.Taffy:
                    case TileKind.Magnet:
                    case TileKind.Jet: return RobotMood.Squeeze;
                    case TileKind.Bubble: return pose.TrapPushed ? RobotMood.Squeeze : RobotMood.Wide;
                    default: return RobotMood.Wide;
                }
            }
            if (motion.Hanging || motion.Landing > .47f) return RobotMood.Squeeze;
            if (motion.Diving) return RobotMood.Focus;
            if (reaching) return pushing ? RobotMood.Focus : RobotMood.Wink;
            if (motion.RiseProgress > 0 && motion.StrikeForce > .35f)
            {
                if (motion.RiseProgress < .41f) return RobotMood.Squeeze;
                if (motion.RiseProgress < .86f) return RobotMood.Wide;
            }
            if (motion.FallSpeed > 10 || Mathf.Abs(motion.Slip) > .7f) return RobotMood.Wide;
            if (motion.Launch > .5f) return RobotMood.Laugh;
            if (acting != RobotMood.Outfit) return acting;
            if (motion.Speed > 4 && (motion.Drive > .6f || Mathf.Abs(motion.Turn) > .6f))
                return RobotMood.Focus;
            return RobotMood.Outfit;
        }
    }
}
