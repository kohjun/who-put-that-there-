using UnityEngine;

namespace WhoPutThatThere
{
    // 표정은 로컬에서만 쓴다. 참가자가 고른 눈 번호와 방에서 교환하는 손짓 번호를 늘리지 않는다.
    internal enum RobotMood : byte { Outfit, Wink, Laugh, Star, Wide, Focus, Squeeze, Dizzy, Sad }

    // 같은 손짓을 대기실 모형과 레이스 모델 양쪽에 적용한다. 모터와 캡슐은 갱신하지 않는다.
    internal struct RobotAct
    {
        internal const float VictoryDuration = 3.6f;
        internal const float DefeatDuration = 3.25f;

        internal float Left, Right, Forward, Nodding, Tilt, Look, Crouch, Wrist, Curl, Lift, Face;
        internal float LeftWrist, LeftPitch, RightPitch, Twist, Step, Glance;
        internal float EyeLift, EyeBeat, EyeRoll, LeftReach, RightReach;
        internal RobotMood Mood;

        // 한 발이 땅을 밀면 반대쪽 장갑을 길게 내민다. 같은 보폭의 앞선 위상과
        // 뒤처진 위상을 써서 보간 주기가 다른 원격 주자도 손과 발이 엇갈리지 않는다.
        internal static RobotAct Stride(float swing, float crossing, float drive, float turn = 0, float acceleration = 0)
        {
            float lead = .84f * swing + .54f * crossing;
            float follow = .91f * swing - .41f * crossing;
            float pulse = (2f * swing * swing - 1f) * drive;
            float left = Mathf.Max(0, -lead) * drive, right = Mathf.Max(0, lead) * drive;
            // 회전 바깥쪽 장갑으로 균형을 잡는다. 감속할 때는 양팔을 앞으로 내민다.
            float corner = turn * Mathf.Min(1, drive);
            float brake = Mathf.Max(0, -acceleration) * Mathf.Min(1, drive * 2);
            float outsideLeft = Mathf.Max(0, corner), outsideRight = Mathf.Max(0, -corner);
            return new RobotAct
            {
                Left = 16 * right + 4 * left + 19 * outsideLeft + 9 * brake,
                Right = 16 * left + 4 * right + 19 * outsideRight + 9 * brake,
                LeftReach = .16f * left + .11f * outsideLeft,
                RightReach = .16f * right + .11f * outsideRight,
                LeftPitch = -13 * left - 24 * brake, RightPitch = -13 * right - 24 * brake,
                LeftWrist = 13 * follow * drive, Wrist = -13 * follow * drive,
                Twist = -6 * lead * drive, Tilt = -7 * follow * drive - 5 * corner,
                Nodding = 4 * pulse + 6 * brake, Crouch = .018f * pulse + .035f * brake,
                Look = 9 * corner, Glance = .42f * corner, EyeLift = -.18f * pulse
            };
        }

        // 지지발 판정은 현재 보폭을 쓰는데 관절은 지수 보간을 거쳐 늦게 닿았다.
        // 보간 필터의 위상 지연만큼 고관절과 무릎의 목표각만 앞당긴다.
        // 한 프레임에 반 주기 이상 건너뛴 경우 방향을 추측하지 않는다.
        internal static float LegLead(float cycles, float blend)
        {
            if (cycles <= 0 || cycles >= .5f || blend <= 0 || blend >= 1) return 0;
            float omega = cycles * (2 * Mathf.PI);
            float decay = 1 - blend;
            return Mathf.Min(.8f, Mathf.Atan2(decay * Mathf.Sin(omega), 1 - decay * Mathf.Cos(omega)));
        }

        // 마지막으로 지면을 밀어낸 발의 반대편 무릎을 올린다. 도약 때 장갑을 먼저
        // 뻗고, 정점에서는 발끝을 펴면서 천천히 아래를 본다. 착지 예비 동작에 양보한다.
        internal static RobotAct Airborne(float rise, float launch, float prepare, float response, float side)
        {
            float weight = (1 - prepare) * response;
            float arc = (1 - rise * rise) * weight;
            float push = launch * weight;
            float lead = 15 * push + 6 * arc;
            float reach = .15f * arc;
            float sweep = 10 * arc + 2 * push;
            float curl = 12 * push + 6 * arc;
            return new RobotAct
            {
                LeftReach = reach + .08f * (1 - side) * push,
                RightReach = reach + .08f * (1 + side) * push,
                Left = sweep - side * lead, Right = sweep + side * lead,
                LeftPitch = side * lead, RightPitch = -side * lead,
                LeftWrist = -curl, Wrist = curl, Step = side * (8 * arc + 10 * push),
                Twist = side * (11 * push + 7 * arc),
                Tilt = side * (9 * push - 6 * arc),
                Nodding = -8 * push + 7 * arc,
                Crouch = .028f * arc - .021f * push,
                Glance = .22f * side * arc,
                EyeRoll = -side * 4 * arc
            };
        }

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
            if (gesture == RobotGesture.Victory) return Celebrate(Mathf.Repeat(t, VictoryDuration));
            if (gesture == RobotGesture.Defeat) return Retry(t);

            var pose = new RobotAct();
            float amount = Hold(t, 0, RoomSession.GestureDuration, .26f);
            float wave = Mathf.Sin(14 * t);
            switch (gesture)
            {
                case RobotGesture.Wave:
                    // 손목이 팔보다 한 박자 늦게 꺾이고, 가까이 보이는 쪽 장갑을 내민다.
                    float wink = Hold(t, .34f, 1.03f, .23f);
                    pose.Right = (83 + wave * 15) * amount;
                    pose.Left = 16 * amount;
                    pose.RightPitch = -12 * amount;
                    pose.RightReach = (.18f + .07f * wave) * amount;
                    pose.Wrist = Mathf.Sin(14 * t - .83f) * 46 * amount;
                    pose.Nodding = 7 * Mathf.Sin(t * 6) * amount;
                    pose.Tilt = -7 * amount - 10 * wink;
                    pose.Look = 8 * amount;
                    pose.Twist = -11 * amount;
                    pose.Step = 32 * wink;
                    pose.Glance = -.62f * wink;
                    pose.EyeLift = .6f * wink;
                    pose.EyeBeat = wink;
                    if (t > .44f && t < .85f) pose.Mood = RobotMood.Wink;
                    break;
                case RobotGesture.Cheer:
                    float beat = Mathf.Sin(t * 10.2f);
                    float first = Hop(t, .26f, .32f);
                    float second = Hop(t, .89f, .32f);
                    float high = first + second;
                    pose.Left = (73 + 21 * first + 8 * beat) * amount;
                    pose.Right = (73 + 21 * second + 8 * beat) * amount;
                    pose.LeftReach = (.1f + first * .16f) * amount;
                    pose.RightReach = (.1f + second * .16f) * amount;
                    pose.Lift = high * .091f;
                    pose.Step = 38 * (second - first);
                    pose.Twist = 15 * (first - second);
                    pose.EyeLift = high * .79f;
                    pose.EyeBeat = high;
                    pose.Nodding = -8 * beat * amount;
                    pose.Crouch = .056f * (Hold(t, .03f, .26f, .12f) +
                        Hold(t, .58f, .89f, .16f) + Hold(t, 1.21f, 1.53f, .16f));
                    pose.Tilt = Mathf.Sin(t * 5.1f) * 12 * amount;
                    pose.Curl = (15 - beat * 13) * amount;
                    pose.LeftWrist = -17 * beat * amount;
                    pose.Wrist = -pose.LeftWrist;
                    if (amount > .65f) pose.Mood = RobotMood.Laugh;
                    break;
                case RobotGesture.Bow:
                    float depth = Hold(t, .09f, 1.42f, .38f);
                    float thanks = Hold(t, 1.08f, 1.71f, .25f);
                    pose.Nodding = 13 * depth - 10 * thanks;
                    pose.Forward = 24 * depth;
                    pose.Crouch = .073f * depth;
                    pose.Curl = 37 * depth;
                    pose.Face = .91f * depth;
                    pose.EyeLift = -.7f * depth + .5f * thanks;
                    pose.EyeBeat = thanks;
                    pose.Tilt = 10 * thanks;
                    pose.Left = pose.Right = -17 * depth + 20 * thanks;
                    pose.LeftPitch = pose.RightPitch = -18 * depth;
                    if (t > 1.21f && t < 1.56f) pose.Mood = RobotMood.Laugh;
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
                // 고개를 돌리고 한 박자 뒤에 발끝을 두 번 두드린다.
                float tap = Hop(t, .91f, .32f) + .68f * Hop(t, 1.37f, .32f);
                pose.Step = -22 * tap;
                pose.Crouch = .023f * (Hold(t, 1.23f, 1.39f, .08f) + Hold(t, 1.69f, 1.94f, .12f));
                pose.Left = 12 * tap;
                pose.LeftWrist = 21 * Hold(t, 1.02f, 1.81f, .24f);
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
                pose.EyeLift = -check;
                pose.LeftReach = .12f * check;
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
                pose.Step = 23 * sway;
                pose.LeftWrist = 19 * sway;
                pose.Wrist = -pose.LeftWrist;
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
                pose.LeftReach = pose.RightReach = .18f * stretch;
                pose.EyeLift = .6f * stretch;
                if (stretch > .85f) pose.Mood = RobotMood.Laugh;
            }
            return pose;
        }

        // 손목이 먼저 지나치고 감쇠하면서 돌아온다. 장면을 건너뛰어도 같은 시각이면 같은 자세다.
        private static float Follow(float t, float start)
        {
            float age = Mathf.Max(0, t - start);
            return Mathf.Sin(22 * age) * Mathf.Exp(-8 * age) * Mathf.Clamp01((.55f - age) * 10);
        }

        private static RobotAct Retry(float t)
        {
            // 한 번 어깨가 처지고, 장갑으로 눈가를 훔친 뒤 다시 한쪽 주먹을 쥔다.
            // 실패에 머무르지 않고 중립 자세로 돌아온다.
            if (t >= DefeatDuration) return default;
            float slump = Hold(t, .06f, 1.96f, .33f);
            float peek = Hold(t, .43f, 1.59f, .33f);
            float wipe = Hold(t, .61f, 1.43f, .21f) * Mathf.Sin((t - .66f) * 13);
            float rise = Hold(t, 1.6f, 3.18f, .4f);
            float fist = Hold(t, 1.87f, 3.06f, .34f);
            float flex = Follow(t, 2.13f);
            float nod = Hold(t, 2.43f, 2.93f, .25f);
            return new RobotAct
            {
                Forward = 15 * slump - 9 * peek - 5 * rise + 6 * nod,
                Nodding = 12 * slump - 16 * peek - 8 * rise + 15 * nod,
                Tilt = 15 * peek + 5 * wipe - 12 * fist,
                Look = -18 * peek + 12 * rise,
                Twist = 14 * peek - 21 * fist,
                Crouch = .072f * slump + .03f * nod,
                Left = -6 * slump + 16 * peek + 19 * fist,
                Right = -6 * slump + 84 * fist + 17 * flex,
                LeftPitch = -90 * peek - 14 * wipe,
                RightPitch = -26 * fist,
                LeftWrist = 18 * peek - 36 * wipe,
                Wrist = 38 * fist + 40 * flex,
                LeftReach = .19f * peek,
                RightReach = .2f * fist,
                Curl = 30 * peek + 17 * fist,
                Glance = -.94f * peek + .64f * rise,
                EyeLift = -.7f * slump + peek + .5f * rise,
                EyeBeat = .7f * rise - .5f * nod,
                Step = -26 * fist,
                Face = .67f * slump,
                Mood = nod > .6f ? RobotMood.Wink : fist > .24f ? RobotMood.Focus :
                    slump > .42f ? RobotMood.Sad : RobotMood.Outfit
            };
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
            float crown = Hold(t, 2.47f, 3.5f, .21f);
            float gaze = Hold(t, .83f, 1.59f, .13f) - Hold(t, 1.59f, 2.34f, .13f);
            // 별눈과 함께 좌우로 뻗고, 양팔을 차례로 휘두른 뒤 마지막 한 손을 위로 뻗는다.
            float peak = Hold(t, .29f, .75f, .2f);
            float salute = Hold(t, 2.54f, 3.36f, .22f);
            float kick = Follow(t, 2.72f);
            float press = Hold(t, 2.26f, 2.64f, .19f);
            float settle = Follow(t, .8f);
            return new RobotAct
            {
                Crouch = .084f * load + .069f * land + .053f * press,
                Lift = .165f * jump,
                Left = 83 * open + 93 * left + 16 * right + 37 * finale + 21 * peak - 15 * salute,
                Right = 83 * open + 93 * right + 16 * left + 96 * finale + 21 * peak + 10 * salute + 11 * kick,
                LeftReach = .24f * jump + .28f * left,
                RightReach = .24f * jump + .28f * right + .25f * crown + .1f * salute,
                LeftPitch = -23 * (load + land + finale) - 35 * salute,
                RightPitch = -23 * (load + land) - 24 * press,
                Forward = 16 * (load + land) - 7 * jump + 11 * press - 8 * salute,
                Nodding = -8 * jump + 12 * land - 4 * finale + 9 * settle - 8 * kick,
                Tilt = -14 * side + 12 * finale - 9 * peak + 6 * salute,
                Twist = -19 * side - 22 * finale + 11 * peak - 12 * salute,
                Look = 13 * side + 5 * finale,
                Glance = gaze,
                EyeLift = .83f * jump - land + .56f * crown,
                EyeBeat = jump + crown * (.62f + .38f * Mathf.Cos(16 * (t - 2.8f))),
                Curl = 26 * (load + land) + 13 * (right + left + finale),
                Step = 42 * jump + 29 * side + 32 * crown + 9 * salute,
                LeftWrist = -33 * (jump + left + finale) + 25 * settle,
                Wrist = 33 * (jump + right + finale) + 44 * kick - 25 * settle,
                Mood = land > .7f ? RobotMood.Squeeze : jump > .05f || finale > .48f ? RobotMood.Star :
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
                        ? new RobotAct { Twist = 26, Tilt = 18, Curl = 35, Wrist = -36, LeftWrist = 36, EyeRoll = -8 }
                        : new RobotAct { Tilt = twitch * 12, Curl = 13, Look = -17 * twitch,
                            Glance = -Mathf.Sin(age * .57f + .82f), EyeBeat = 1 - Mathf.Clamp01(age / 8f),
                            EyeLift = .77f * Mathf.Cos(age * .57f) };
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

        // 누적 회전량을 보정할 필요 없이 최근 타격의 경과 시간만으로 같은 연기를 얻는다.
        internal static RobotAct Stagger(in RunnerMotion motion)
        {
            if (!motion.Stunned) return default;
            float age = motion.StrikeAge;
            float lean = Mathf.Sin(24 * age) * motion.StrikeForce;
            float side = motion.StrikeSide;
            float flinch = Hold(age, 0, .32f, .1f) * motion.StrikeForce;
            return new RobotAct
            {
                EyeRoll = 11 * lean,
                Glance = -side * flinch,
                EyeLift = -.65f * lean,
                EyeBeat = flinch,
                Tilt = -12 * side * flinch,
                Nodding = 10 * lean,
                Wrist = 34 * lean,
                LeftWrist = -34 * lean,
                LeftReach = .15f * flinch * (1 + side),
                RightReach = .15f * flinch * (1 - side)
            };
        }

        // 쓰러진 쪽 손을 먼저 뻗고, 반대편 발로 밀어 일어선다. 다시 달리면
        // 보폭을 가리지 않게 손과 고개 위주로 짧게 연출한다.
        internal static RobotAct Stand(in RunnerMotion motion)
        {
            float t = motion.RiseProgress;
            if (t <= 0) return default;
            float side = motion.SupportAxis.X;
            float backward = motion.SupportAxis.Z;
            float plant = Hold(t, 0, .64f, .22f) * motion.StrikeForce;
            float rebound = Hold(t, .38f, 1, .30f) * motion.StrikeForce;
            float slow = 1 - Mathf.Clamp01(motion.Speed / 5f);
            float release = Hold(t, .49f, 1, .22f) * motion.StrikeForce;
            return new RobotAct
            {
                LeftPitch = -plant * (24 + side * 21 - backward * 25),
                RightPitch = -plant * (24 - side * 21 - backward * 25),
                LeftReach = .125f * plant * (1 + side),
                RightReach = .125f * plant * (1 - side),
                Left = rebound * (44 + side * 16),
                Right = rebound * (44 - side * 16),
                LeftWrist = -31 * release,
                Wrist = 31 * release,
                Glance = side * (rebound - plant),
                EyeLift = release - plant,
                EyeBeat = rebound,
                Forward = backward * (10 * rebound - 19 * plant) * slow,
                Twist = side * (21 * plant - 12 * rebound),
                Tilt = side * (8 * plant - 14 * rebound),
                Nodding = 15 * plant - 19 * rebound + 7 * release,
                Curl = 16 * plant,
                Step = -side * 29 * slow * rebound,
                Lift = .05f * slow * rebound,
                Crouch = .032f * slow * plant - .042f * rebound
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
            if (motion.ReactionProgress > 0 && motion.StrikeForce > .35f)
            {
                if (motion.ReactionProgress < .41f) return RobotMood.Squeeze;
                if (motion.ReactionProgress < .86f) return RobotMood.Wide;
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
