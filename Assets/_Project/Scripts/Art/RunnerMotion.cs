using System;
using System.Numerics;

namespace WhoPutThatThere
{
    // 로컬과 원격 모두 이번 화면에 보이는 최종 자세 한 개만 사용한다.
    // 예측 명령을 다시 실행하는 동안에는 보폭, 착지, 피격이 중복되지 않는다.
    public struct RunnerMotion
    {
        public float Speed { get; private set; }
        public float Phase { get; private set; }
        public float Turn { get; private set; }
        public float Drive { get; private set; }
        public float Grade { get; private set; }
        public float Landing { get; private set; }
        public float ContactForce { get; private set; }
        public float Recovery { get; private set; }
        public float HardLanding { get; private set; }
        public float StepRise { get; private set; }
        public float Slip { get; private set; }
        public float Launch { get; private set; }
        public float GetUp { get; private set; }
        public float RiseProgress { get; private set; }
        internal float ReactionProgress { get; private set; }
        public float StrikeAge { get; private set; }
        public float StrikeForce { get; private set; }
        public float StrikeSide => impactAxis.X;
        internal Vector3 SupportAxis { get; private set; }
        internal Vector3 WeightShift { get; private set; }
        internal float AirBrace { get; private set; }
        // 충격이 들어온 방향의 압축과 그 반동을 렌더 간격과 무관한 시간 곡선으로 계산한다.
        internal float Crush { get; private set; }
        internal float CrushBias => impactAxis.X * impactAxis.X - impactAxis.Z * impactAxis.Z;
        internal Vector3 Inertia => -impactAxis * Crush;
        internal float DiveReach { get; private set; }
        internal float PushUp => Recovery * (1f - Recovery) * 4f;
        private float compressionTime, diveTime;

        public Vector3 TumbleAxis { get; private set; }
        public float TumbleAngle { get; private set; }
        public float Tuck { get; private set; }
        public float Bounce { get; private set; }
        private float turnTime, turnDuration, rebound, reboundAge;
        public float FallSpeed { get; private set; }
        public Vector3 KnockTilt { get; private set; }
        public bool Hanging { get; private set; }
        public bool Grounded { get; private set; }
        public bool Diving { get; private set; }
        public bool Stunned { get; private set; }
        public bool Hit { get; private set; }
        public Vector3 Impact { get; private set; }

        private bool sampled, wasWaiting, usedAirJump;
        private float yaw, turnRate, acceleration, previousStun;
        private float descent, landingAge, landingStrength, recoveryTime;
        private const float RiseDuration = .34f;
        private float launchTime, standTime;
        private bool riseOnLanding;
        private Vector3 previousVelocity, impactAxis, worldImpact;
        private Vector3 releaseTilt;
        private float releaseAge;

        // 낙하의 마지막 속도를 연출 공통 척도로 쓴다. 2m/s 이하의 작은 단차와 접촉 떨림은 제외한다.
        private static float Force(float descent) => Math.Clamp((descent - 2f) / 21f, 0, 1);

        public static float Touchdown(in RunnerPose air) =>
            air.Grounded || air.Ledge > 0 ? 0 : Force(-Math.Min(air.Vertical, air.Velocity.Y));

        internal static bool Strike(in RunnerPose pose, float oldStun, Vector3 oldVelocity) =>
            pose.Stun > 0 && (oldStun <= 0 || (pose.Stun > oldStun + .06f &&
                Vector3.DistanceSquared(pose.Velocity, oldVelocity) > 16f));

        // 상태가 바뀔 때만 시작하는 한 번의 반동. 동일한 네트워크 프레임을 여러 번 그려도
        // 처음부터 재생하지 않는다. 입력 이력이나 게임 시뮬레이션에는 기록하지 않는다.
        private static float Pulse(ref float remaining, float duration, bool trigger, bool active, float dt)
        {
            if (trigger) remaining = duration;
            remaining = active ? Math.Max(0, remaining - dt) : 0;
            return remaining > 0 ? (float)Math.Sin((1 - remaining / duration) * Math.PI) : 0;
        }

        // 리스폰, 포털 및 카운트다운의 정지 자세는 지면 판정 전에도 바로 세운다.
        // 반환값이 참이면 보간하던 이전 뼈대도 초기화한다.
        public bool Step(in RunnerPose pose, float dt, float strideLength, float tumbleSpeed = 10f)
        {
            bool waiting = !pose.Grounded && pose.Ledge == 0 && !pose.AirJumpUsed && pose.Velocity == Vector3.Zero &&
                pose.Vertical == 0 && pose.Planar == Vector3.Zero && pose.Dive <= 0 &&
                pose.Recovery <= 0 && pose.Stun <= 0 && !pose.UsedDive && pose.Coyote <= 0;
            bool reset = !sampled || (waiting && !wasWaiting);
            if (reset) this = default;
            sampled = true;
            wasWaiting = waiting;
            bool previousContact = Grounded;
            bool wasHanging = Hanging, wasStunned = Stunned, wasDiving = Diving;
            Grounded = pose.Grounded || waiting;
            // 같은 상태를 다시 수신하면 한 번만 재생한다. 회복 중 다른 망치가
            // 기절 시간을 연장하고 속도까지 바꾼 경우에는 새 충격으로 본다.
            Hit = Strike(pose, previousStun, previousVelocity);
            previousStun = pose.Stun;
            Stunned = pose.Stun > 0;
            Diving = !Stunned && pose.Dive > 0;
            Hanging = !Stunned && !Diving && !Grounded && pose.Ledge > 0;

            var velocity = pose.Velocity;
            float speed = (float)Math.Sqrt(velocity.X * velocity.X + velocity.Z * velocity.Z);
            float angle = pose.Yaw * ((float)Math.PI / 180);
            float c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            if (Hit)
            {
                // 이미 달리던 속도를 빼서 진행 방향과 실제 충격 방향을 구분한다.
                Vector3 change = velocity - previousVelocity;
                Impact = new Vector3(change.X * c - change.Z * s, change.Y, change.Z * c + change.X * s);
                StrikeAge = 0;
                StrikeForce = Math.Min(1f, Impact.Length() / 12f);
                var direction = new Vector3(Impact.X, 0, Impact.Z);
                float scale = Math.Max(10f, direction.Length());
                impactAxis = direction / scale;
                worldImpact = new Vector3(change.X, 0, change.Z) / scale;
            }
            else Impact = Vector3.Zero;

            dt = Math.Clamp(dt, 0, .1f);
            if (Stunned) StrikeAge = Math.Min(1, StrikeAge + dt);
            DiveReach = Pulse(ref diveTime, .255f, !wasDiving && Diving, Diving, dt);
            if (Hit) compressionTime = 0;
            if (Diving || Hanging || pose.TrapTicks > 0) compressionTime = .3f;
            Crush = 0;
            if (StrikeForce > 0 && compressionTime < .3f)
            {
                compressionTime = Math.Min(.3f, compressionTime + dt);
                // 첫 눌림, 반대쪽으로 한 번 늘어남, 진정. 기절이 먼저 끝나도 남은 반동은 마무리한다.
                float phase = compressionTime / .3f;
                float envelope = (1 - phase) * (1 - phase);
                Crush = StrikeForce * Math.Min(1f, envelope * 1.54f * (float)Math.Sin(phase * 2.5 * Math.PI));
            }
            // 충격으로 남은 몸통 각도만 임계 감쇠시킨다. 일어나면서 방향을 바꾸더라도
            // 이동용 새 자세는 즉시 적용되고 이전 기울기만 약 0.1초에 걸쳐 절반 이하로 준다.
            if (Stunned)
            {
                var target = impactAxis * (Grounded ? 1f : .72f);
                KnockTilt = Vector3.Lerp(KnockTilt, target, 1f - (float)Math.Exp(-14f * dt));
            }
            else if (KnockTilt != Vector3.Zero)
            {
                if (wasStunned)
                {
                    releaseTilt = KnockTilt;
                    releaseAge = 0;
                }
                releaseAge += dt;
                KnockTilt = releaseTilt * ((1f + 12f * releaseAge) * (float)Math.Exp(-20f * releaseAge));
                if (KnockTilt.LengthSquared() < .00001f) KnockTilt = Vector3.Zero;
            }
            bool stepping = Grounded && !Diving && !Stunned;
            bool continuous = stepping && previousContact && !reset;
            // 발끝을 벗어난 뒤의 점프 유예와 접지 프레임을 건너뛴 점프 발판도 포함한다.
            bool takeoff = !reset && Math.Max(pose.Vertical, velocity.Y) > 2f &&
                (previousContact || wasHanging || (pose.AirJumpUsed && !usedAirJump) ||
                 (previousVelocity.Y <= 0 && velocity.Y > 3f));
            // 기절이 공중에서 먼저 풀리면 첫 착지까지 버티는 동작을 보류한다.
            // 공중 점프·매달리기 등으로 스스로 빠져나왔거나 새 충격을 받으면 취소한다.
            if (wasStunned && !Stunned) riseOnLanding = true;
            bool interrupt = Diving || Hanging || (pose.AirJumpUsed && !usedAirJump) || pose.TrapTicks > 0;
            if (Stunned || interrupt || (takeoff && !Grounded)) riseOnLanding = false;
            usedAirJump = pose.AirJumpUsed;
            Launch = Pulse(ref launchTime, .19f, takeoff, !Grounded && !Diving && !Hanging && !Stunned, dt);
            if (dt > 0)
            {
                // 각도 변화와 가속을 시간으로 평활화한 뒤 제한한다. 30Hz 자세를 여러
                // 프레임 동안 표시해도 갱신이 없는 사이에 선회와 감속이 끊기지 않는다.
                float filter = 1 - (float)Math.Exp(-12f * dt);
                float yawChange = (pose.Yaw - yaw + 540) % 360 - 180;
                float targetTurn = stepping && !reset ? yawChange / dt : 0;
                float targetAcceleration = continuous ? (speed - Speed) / dt : 0;
                turnRate += (targetTurn - turnRate) * filter;
                acceleration += (targetAcceleration - acceleration) * filter;
                // 빙판이나 벨트에서 몸이 바라보는 방향과 실제 이동이 다르면 팔로 균형을 잡는다.
                float sideways = (velocity.X * c - velocity.Z * s) / 6f;
                Slip += ((stepping ? Math.Clamp(sideways, -1, 1) : 0) - Slip) * filter;
                // 경사 구간의 실제 변위를 사용한다. 옆으로 미끄러질 때와 착지
                // 직후의 급격한 높이 변화는 앞뒤 기울기로 오인하지 않는다.
                float grade = 0, travelSpeed = speed;
                if (continuous && speed > 1f && Math.Abs(velocity.Y) <= speed * .5f)
                {
                    float ahead = velocity.Z * c + velocity.X * s;
                    grade = velocity.Y * ahead / (speed * speed);
                    travelSpeed = velocity.Length();
                }
                Grade += (grade - Grade) * filter;
                // 캡슐은 단차를 즉시 오른다. 모델은 화면상 잔여 높이만 완만하게 따라간다.
                float climb = continuous && velocity.Y > Math.Max(2f, speed * .6f) ? velocity.Y * dt : 0;
                StepRise = continuous ? Math.Min(.24f, StepRise * (1 - filter) + climb) : 0;
                if (stepping) Phase = (Phase + travelSpeed * dt / Math.Max(.1f, strideLength)) % 1;
            }
            Turn = Math.Clamp(turnRate / 440f, -1, 1) * Math.Min(1, speed * .25f);
            Drive = Math.Clamp(acceleration / 34f, -1, 1);
            Speed = speed;
            previousVelocity = velocity;
            yaw = pose.Yaw;

            // 다이빙이 끝난 뒤 실제 모터의 회복 시간에 맞춰 팔과 상체를 되돌린다.
            recoveryTime = pose.Recovery > 0 ? Math.Max(recoveryTime, pose.Recovery) : 0;
            Recovery = !Diving && !Stunned && recoveryTime > 0 ? pose.Recovery / recoveryTime : 0;
            ContactForce = Grounded && !previousContact ? Force(descent) : 0;
            if (!Grounded)
            {
                descent = Hanging ? 0 : Math.Max(0, -Math.Min(pose.Vertical, velocity.Y));
                FallSpeed = descent;
                landingStrength = Landing = HardLanding = 0;
            }
            else
            {
                FallSpeed = 0;
                if (!previousContact)
                {
                    // 작은 접지 오차는 무시한다. 큰 낙하는 최대 변형에서 제한한다.
                    landingStrength = Math.Clamp((descent - 1.5f) / 9f, 0, 1);
                    HardLanding = Math.Clamp((descent - 15f) / 14f, 0, 1);
                    landingAge = descent = 0;
                }
                landingAge += dt;
                HardLanding *= (float)Math.Exp(-9f * dt);
                if (HardLanding < .002f) HardLanding = 0;
                // 약 45ms 후 최대 압축, 한 번의 작은 반동 후 평상 자세로 수렴한다.
                Landing = landingAge < .27f && landingStrength > 0 ?
                    landingStrength * 2.17f * (float)(Math.Exp(-14 * landingAge) * Math.Sin(23 * landingAge)) : 0;
            }
            float delay = Roll(dt, tumbleSpeed, interrupt || (takeoff && !Stunned), previousContact);
            Recover(dt, delay, stepping && !interrupt, c, s);
            return reset;
        }

        private void Recover(float dt, float delay, bool stepping, float c, float s)
        {
            // 얼굴은 착지 순간 바로 반응한다. 몸이 지면을 다시 잡을 때 표정을 두 번 재생하지 않는다.
            ReactionProgress = stepping && (riseOnLanding || standTime > 0)
                ? Math.Min(1, ReactionProgress + dt / RiseDuration) : 0;
            // 반동과 구르기가 겹쳐도 둘 중 마지막에 끝난 시점부터 손을 짚는다.
            // 달리기를 재개한 주자는 발을 붙잡지 않고 원래 보폭으로 바로 복귀한다.
            float elapsed = riseOnLanding && Speed < 5f ? Math.Max(0, dt - delay) : dt;
            bool start = riseOnLanding && stepping && elapsed > 0;
            GetUp = Pulse(ref standTime, RiseDuration, start, stepping, elapsed);
            if (start) riseOnLanding = false;
            RiseProgress = standTime > 0 ? 1 - standTime / RiseDuration : 0;

            // 피격 후 공중에서 방향을 바꿔도 원래 넘어진 쪽 손으로 받친다.
            SupportAxis = default;
            WeightShift = default;
            AirBrace = 0;
            if (!riseOnLanding && standTime <= 0) return;
            SupportAxis = new Vector3(worldImpact.X * c - worldImpact.Z * s, 0,
                worldImpact.Z * c + worldImpact.X * s);
            if (riseOnLanding)
            {
                float prepare = Grounded ? 1 - Math.Min(1, Speed / 5) : Math.Clamp(FallSpeed / 8, 0, 1);
                AirBrace = prepare * StrikeForce * (1 - Tuck);
                return;
            }
            // 첫 반주기에는 짚은 손 쪽으로, 다음에는 반대 발 쪽으로 중심을 옮긴다.
            float transfer = GetUp * (float)Math.Sin(2 * Math.PI * RiseProgress);
            WeightShift = -SupportAxis * (transfer * StrikeForce * (1 - Math.Min(1, Speed / 5)));
        }

        // 회전 스프링의 감쇠 진동 해를 직접 평가한다. 먼 주자의 갱신 간격이 길어도
        // 시간 간격 때문에 위상이 바뀌지 않는다. 관절 한계에서는 충격 일부만 되돌린다.
        internal struct Hinge
        {
            private float angle, speed;

            public void Hit(float impulse) => speed += impulse;

            public float Step(float dt, float stiffness, float limit)
            {
                if (angle == 0 && speed == 0) return 0;
                float h = Math.Clamp(dt, 0, .1f);
                if (h == 0) return angle;
                const float drag = 4;
                stiffness = Math.Max(drag * drag, stiffness);
                float frequency = (float)Math.Sqrt(stiffness - drag * drag);
                float decay = (float)Math.Exp(-drag * h);
                float c = (float)Math.Cos(frequency * h);
                float s = frequency > 0 ? (float)Math.Sin(frequency * h) / frequency : h;
                float previous = angle;
                angle = decay * (previous * c + (speed + drag * previous) * s);
                speed = decay * (speed * c - (stiffness * previous + drag * speed) * s);
                if (Math.Abs(angle) > limit)
                {
                    angle = Math.Clamp(angle, -limit, limit);
                    if (angle * speed > 0) speed *= -.28f;
                }
                if (Math.Abs(angle) < .04f && Math.Abs(speed) < .4f) angle = speed = 0;
                return angle;
            }
        }

        // 발을 앞으로 내딛는 동안은 원래의 보폭을 살린다. 착지와 기상 중에는 두 발로 몸을 받친다.
        internal float Support(bool left)
        {
            float pressure = Math.Clamp(Math.Max(Landing, Math.Max(GetUp, Recovery)), 0, 1);
            float sweep = (float)Math.Cos(Phase * 2 * Math.PI) * (left ? 1 : -1);
            float swing = Math.Clamp(.5f + 1.4f * sweep, 0, 1);
            return 1 - Math.Min(1, Speed / 5) * (1 - pressure) * swing * swing * (3 - 2 * swing);
        }

        // 왼쪽으로 쓰러지면 왼손으로 먼저 몸을 받친다. 무게가 발로 옮겨가면 양손을 놓는다.
        internal float PalmLoad(bool left)
        {
            if (GetUp <= 0 || Tuck > .1f || Bounce > 0) return 0;
            float side = Math.Clamp(.63f + (left ? SupportAxis.X : -SupportAxis.X) * .65f, .12f, 1f);
            float phase = Math.Clamp(RiseProgress / .72f, 0, 1);
            return side * StrikeForce * (float)Math.Sin(Math.PI * phase);
        }

        // 기절이 한 프레임에 풀려도 표시됐던 자세를 유지하다가 발과 가슴, 끝으로 손을 놓는다.
        internal static float ResidualPose(int bone, float elapsed)
        {
            float duration = bone == 0 ? .085f : bone is 7 or 8 ? .185f : bone is 1 or 2 or 5 or 6 ? .145f : .11f;
            float t = Math.Clamp(elapsed / duration, 0, 1);
            return (1 - t) * (1 - t) * (1 + 2 * t);
        }

        // 경사진 바닥에서 지지하는 발목을 위로 옮긴다. 두 마디를 늘리지 않고 현재 굽힘에서
        // 필요한 만큼만 추가로 접어 발목의 전후 위치와 무릎이 향하는 방향을 유지한다.
        internal static (float Thigh, float Knee) TerrainFold(float upper, float lower, float knee, float rise)
        {
            if (rise <= .001f || upper < .0001f || lower < .0001f || knee >= 78) return default;
            const float radians = (float)Math.PI / 180;
            float angle = Math.Max(0, knee) * radians;
            float reach = (float)Math.Sqrt(upper * upper + lower * lower + 2 * upper * lower * Math.Cos(angle));
            float oldThigh = (float)Math.Atan2(lower * Math.Sin(angle), upper + lower * Math.Cos(angle));
            var target = BendTo(upper, lower, Math.Max(0, reach - rise));
            return (target.Root - oldThigh / radians, target.Hinge - angle / radians);
        }

        // 다리를 지지 방향으로 압축할 때 두 관절이 구부러질 각도다. 두 마디의 실제 길이를 쓰고
        // 무릎이 마디 반대쪽으로 꺾이거나 과도하게 접히지 않도록 최대 굽힘을 78도로 제한한다.
        internal static (float Thigh, float Knee) Fold(float upper, float lower, float pressure)
        {
            if (pressure < .001f || upper < .0001f || lower < .0001f) return default;
            pressure = Math.Min(1, pressure);
            float reach = (upper + lower) * (1 - .22f * pressure * pressure);
            return BendTo(upper, lower, reach);
        }

        // 장갑은 어깨의 세로축만 늘어난다. 팔을 접으면 아래팔의 앞쪽 성분은 늘어나지 않으므로
        // 길이 전체에 배율을 곱하면 손바닥이 접촉면을 뚫는다. 마디를 더한 뒤 세로축 배율을 적용한다.
        // 거리² = (늘림 × (위팔 + 아래팔 × cos))² + (아래팔 × sin)²
        internal static (float Root, float Hinge) BendTo(float upper, float lower, float reach,
            float stretch = 1, bool elbow = false)
        {
            if (upper < .0001f || lower < .0001f || stretch < 1 || reach >= (upper + lower) * stretch)
                return default;
            float scale2 = stretch * stretch;
            float a = (scale2 - 1) * lower * lower;
            float b = scale2 * upper * lower;
            float c = scale2 * upper * upper + lower * lower - reach * reach;
            // 배율이 1일 때도 식을 바꾸지 않도록 양의 근을 유리화한다.
            float cosine = -c / (b + (float)Math.Sqrt(Math.Max(0, b * b - a * c)));
            // 팔꿈치는 82도, 무릎은 78도 이내만 쓴다. 물리 관절의 끝까지 꺾지 않는다.
            float hinge = (float)Math.Acos(Math.Clamp(cosine, elbow ? .1392f : .208f, 1f));
            float root = (float)Math.Atan2(lower * Math.Sin(hinge), stretch * (upper + lower * Math.Cos(hinge)));
            float degrees = (elbow ? -180f : 180f) / (float)Math.PI;
            return (root * degrees, hinge * degrees);
        }

        // 발 쪽으로 전달된 수평 충격의 토크를 한 바퀴 연출로 제한한다.
        // 몸통만 돌리며 발판 판정, 조작 방향, 호스트 캡슐에는 쓰지 않는다.
        private float Roll(float dt, float threshold, bool cancel, bool previousContact)
        {
            if (Hit || cancel)
            {
                turnDuration = turnTime = rebound = 0;
                TumbleAxis = Vector3.Zero;
                if (Hit && !cancel)
                {
                    Vector3 torque = Vector3.Cross(-Vector3.UnitY, Impact);
                    float impulse = torque.Length();
                    if (impulse >= Math.Max(1, threshold))
                    {
                        TumbleAxis = torque / impulse;
                        // 강한 범퍼에 튕기면 짧게, 망치에 걸리면 조금 더 느리게 회전한다.
                        turnDuration = .39f + .16f * Math.Clamp((18f - impulse) / 8f, 0, 1);
                    }
                }
            }
            float delay = turnDuration > 0 ? turnDuration - turnTime : 0;
            TumbleAngle = Tuck = Bounce = 0;
            if (turnDuration > 0)
            {
                turnTime += dt;
                float t = Math.Min(1, turnTime / turnDuration);
                // 각속도의 지수 감쇠를 해석적으로 적분한 뒤, 마지막의 잔여 속도를 0으로 만든다.
                float u = (1 - (float)Math.Exp(-.85f * t)) / (1 - (float)Math.Exp(-.85f));
                float phase = u + u * u * (1 - u);
                TumbleAngle = 360f * phase;
                Tuck = 4 * phase * (1 - phase);
                if (t >= 1)
                {
                    turnDuration = TumbleAngle = Tuck = 0;
                    TumbleAxis = Vector3.Zero;
                }
            }
            if (!Grounded) rebound = 0;
            else if (!previousContact && !cancel && (turnDuration > 0 || riseOnLanding || Stunned))
            {
                // 첫 접지 압축이 풀리는 시점부터 작은 포물선을 그린다. 같은 스냅샷에서는 다시 뛰지 않는다.
                reboundAge = -.06f;
                rebound = Math.Min(1f, (float)Math.Sqrt(ContactForce) * 1.55f) * StrikeForce;
            }
            if (rebound > 0)
            {
                const float duration = .19f;
                delay = Math.Max(delay, duration - reboundAge);
                reboundAge += dt;
                float t = Math.Clamp(reboundAge / duration, 0, 1);
                Bounce = rebound * 4f * t * (1 - t);
                if (t >= 1) rebound = 0;
            }
            return delay;
        }
    }
}
