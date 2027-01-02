using UnityEngine;
using Hinge = WhoPutThatThere.RunnerMotion.Hinge;

namespace WhoPutThatThere
{
    // 표현 계층만 갱신한다. 이동과 판정은 모델의 뼈대 및 애니메이션에 의존하지 않는다.
    [DisallowMultipleComponent]
    public sealed class RunnerVisual : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Transform head;
        [SerializeField] private Transform eyes;
        [SerializeField] private Transform key;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Renderer[] suitPanels;

        [Header("참가자 위치 보정")]
        [Tooltip("호스트 판정과 캐릭터 표시 사이의 최대 거리(m). 0이면 즉시 맞춘다.")]
        [SerializeField, Range(0f, 1f)] private float correctionLimit = .85f;
        [Tooltip("남은 위치 차이를 약 37%로 줄이는 시간(초)")]
        [SerializeField, Range(.01f, .1f)] private float correctionTime = .05f;
        internal float CorrectionLimit => correctionLimit;
        internal float CorrectionTime => correctionTime;

        [Header("동작 연출")]
        [SerializeField, Min(.1f)] private float strideLength = 2.65f;
        [SerializeField, Min(1f)] private float poseResponse = 19f;
        [SerializeField, Range(0, .3f)] private float landingSquash = .14f;
        [SerializeField, Range(0f, 20f)] private float turnLean = 10f;
        [SerializeField, Range(0f, 20f)] private float driveLean = 11f;
        [SerializeField, Range(0f, .09f)] private float strideLift = .045f;
        [Tooltip("기준 보폭에서 질주 동작으로 넘어가는 속도(m/s)")]
        [SerializeField, Min(1)] private float sprintPoseSpeed = 8.6f;
        [Tooltip("속도가 붙을 때 균형을 잡으려고 장갑을 더 벌리는 각도")]
        [SerializeField, Range(0, 50)] private float runningSpread = 27;
        [SerializeField] private float keyDegreesPerMetre = 54f;
        [SerializeField, Range(0, 1.5f)] private float impactResponse = 1f;
        [SerializeField, Range(0, 80)] private float knockdownAngle = 62f;
        [Tooltip("전신 구르기를 일으키는 수평 속도 변화(m/s). 0이면 구르기만 끈다.")]
        [SerializeField, Range(0, 30)] private float tumbleSpeed = 10f;
        [Tooltip("피격 뒤 첫 착지에서 인형이 되튀는 최대 높이(m)")]
        [SerializeField, Range(0, .22f)] private float reboundHeight = .14f;
        [SerializeField, Range(0, 50)] private float fallFlail = 31f;
        [SerializeField, Range(0, 40)] private float heavyLandingBend = 29f;

        [Header("태엽 로봇의 반동")]
        [Tooltip("도약과 공중 점프 직후 다리를 앞으로 접는 각도")]
        [SerializeField, Range(0, 45)] private float jumpTuck = 25f;
        [Tooltip("지면에서 기절이 풀릴 때 몸을 숙이고 일어나는 각도")]
        [SerializeField, Range(0, 30)] private float standBend = 16f;
        [Tooltip("장갑을 짚고 반대쪽 발로 일어설 때 골반이 움직이는 최대 거리(m)")]
        [SerializeField, Range(0, .07f)] private float standShift = .045f;
        [Tooltip("옆으로 미끄러질 때 반대 방향으로 기우는 각도")]
        [SerializeField, Range(0, 25)] private float balanceLean = 13f;
        [Tooltip("태엽과 안테나가 충격, 방향 전환과 도약에 따라 튀는 정도")]
        [SerializeField, Range(0, 1.5f)] private float springResponse = 1f;
        [Tooltip("타격된 면이 눌리는 비율. 반대쪽 폭과 높이를 함께 조절해 몸의 부피를 유지한다.")]
        [SerializeField, Range(0, .24f)] private float impactPinch = .17f;
        [Tooltip("옆으로 튕길 때 몸이 관성으로 뒤처지는 최대 거리(m)")]
        [SerializeField, Range(0, .13f)] private float impactLag = .088f;
        [Tooltip("착지와 일어나기에서 양발로 하중을 받는 다리의 최대 압축 비율")]
        [SerializeField, Range(0, 1)] private float legPressure = .93f;
        [Tooltip("다이빙 중 몸을 내밀 때 장갑이 앞으로 뻗는 비율")]
        [SerializeField, Range(0, .55f)] private float diveReach = .42f;
        [SerializeField] private bool showSignals = true;
        [Tooltip("이전 기본 모델을 직접 수정했다면 자동 외형 전환을 건너뜁니다.")]
        [SerializeField] private bool keepCustomModel = false;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock tint;
        private Vector3 rest, leftArmScale, rightArmScale;
        private Transform leftSole, rightSole;
        private float keyAngle, footOffset, breathPhase;
        private BootContact leftFoot, rightFoot;
        private GloveContact leftPalm, rightPalm;
        private float wallProbeDelay, pelvisOffset;
        internal bool SupportedLeft => leftFoot.Support > .5f;
        internal bool SupportedRight => rightFoot.Support > .5f;
        private RunnerMotion motion;
        private Quaternion balance, spin;
        private Hinge torso, recoil, neck, arms, knees;
        private Hinge winding, mastPitch, mastRoll;
        private RunnerSignal signal;
        private Hinge wristPitch, wristRoll;
        private WindupRig rig;
        [SerializeField] private byte outfit;
        public byte Outfit => outfit;

        public void SetOutfit(byte style)
        {
            if (!RoomOutfit.IsValid(style)) return;
            outfit = style;
            if (!rig) rig = GetComponent<WindupRig>();
            if (rig) rig.Dress(style);
        }

        // 미리보기 복제본이 원본 모터를 따라가거나 기절 상태의 자세를 보여주지 않게 한다.
        public void PreparePreview()
        {
            enabled = false;
            motor = null;
            if (!rig) rig = GetComponent<WindupRig>();
            if (rig)
            {
                rig.ResetPose();
                transform.localPosition = Vector3.up * .84f;
            }
            signal?.ResetPose();
        }
        private RobotGesture gesture;
        private float gestureStart, restingTime;
        private float reachUntil, reachTurn;
        private bool pushing;

        // 시각적 상체만 돌린다. 이동 캡슐의 위치와 게임에 쓰는 방향에는 영향을 주지 않는다.
        internal void ReachForTrap(bool shove, int ticks, Vector3 direction)
        {
            pushing = shove;
            reachUntil = Time.time + ticks / (float)RoomSession.TickRate;
            direction.y = 0;
            reachTurn = transform.parent && direction.sqrMagnitude > .001f
                ? Mathf.Clamp(Vector3.SignedAngle(transform.parent.forward, direction, Vector3.up), -49f, 49f) : 0;
        }
        private Hinge ornament;
        private Hinge headPitch;
        [Tooltip("착지할 바닥을 미리 확인하고 무릎을 접는 시간(초)")]
        [SerializeField, Range(0, .22f)] private float braceAhead = .15f;

        internal void Perform(RobotGesture value, float age = 0)
        {
            // 완주 후 네트워크가 같은 결과를 매 프레임 전달해도 첫 도약을 다시 시작하지 않는다.
            if (value == RobotGesture.Victory || value == RobotGesture.Defeat)
            {
                if (gesture == value) return;
                age = 0;
            }
            gesture = value;
            gestureStart = Time.time - age;
        }

        // 일시정지된 꾸미기 화면과 결과 화면에서는 전달받은 독립 시계만 사용한다.
        internal void PreviewPose(RobotGesture value, float elapsed)
        {
            if (motor || !rig || !head) return;
            var act = RobotAct.Sample(value, elapsed);
            float breath = Mathf.Sin(elapsed * 3);
            float squash = act.Crouch - .007f * breath;
            transform.localPosition = Vector3.up * (.84f * (1 - squash) + act.Lift);
            transform.localScale = new Vector3(1 + squash * .5f, 1 - squash, 1 + squash * .5f);
            transform.localRotation = Quaternion.Euler(act.Forward, act.Twist, act.Tilt * .32f);
            // 인사할 때 상체가 골반을 중심으로 숙여지게 한다. 발의 지지점은 받침 위에 둔다.
            var hip = Vector3.up * (rig.Skin.pivots[5].y * transform.localScale.y);
            transform.localPosition += hip - transform.localRotation * hip;
            head.localRotation = Quaternion.Euler(act.Nodding + breath * 2f, act.Look - act.Twist, act.Tilt);
            leftLeg.localRotation = Quaternion.Euler(-act.Forward - Mathf.Max(0, act.Step), 0, -act.Tilt * .32f);
            rightLeg.localRotation = Quaternion.Euler(-act.Forward - Mathf.Max(0, -act.Step), 0, -act.Tilt * .32f);
            leftArm.localRotation = Quaternion.Euler(-8 + act.LeftPitch, 0, -13 - breath * 3f - act.Left);
            rightArm.localRotation = Quaternion.Euler(-8 + act.RightPitch, 0, 13 + breath * 3f + act.Right);
            key.localRotation = Quaternion.Euler(0, 0, elapsed * 32f + act.Nodding + act.Lift * 260);
            leftArm.localScale = Vector3.one + act.LeftReach * Vector3.up;
            rightArm.localScale = Vector3.one + act.RightReach * Vector3.up;
            Express(act.Mood, Blink(elapsed) * (1 - act.Face), act, 0);
            rig.PreviewLimbs(act);
            rig.Accessory(-act.Nodding * .42f, breath * 2f - act.Tilt * .5f);
        }

        private void Express(RobotMood mood, float openness, in RobotAct act, float turn)
        {
            if (rig) rig.ShowFace(mood, act.Glance + turn * .6f, openness, act);
            else eyes.localScale = new Vector3(1, openness, 1);
        }

        // 눈을 빨리 감고 한 프레임 쉬었다가 조금 느리게 뜬다. 매 프레임 누적하지 않는다.
        private static float Blink(float time)
        {
            float t = Mathf.Repeat(time, 3.4f) - 1.1f;
            return t < 0 ? Mathf.SmoothStep(.08f, 1, -t / .054f)
                         : Mathf.SmoothStep(.08f, 1, (t - .025f) / .109f);
        }

        private ImpactRig impact;
        public bool RagdollActive => impact?.Active == true;

        private void OnDisable()
        {
            RestoreLayers();
            leftFoot = rightFoot = default;
            ClearHands();
            impact?.Release();
            motion = default;
            reachUntil = 0;
            gesture = RobotGesture.Idle;
        }

        private void OnDestroy() => impact?.Dispose();

        public void Configure(PlayerMotor source, Transform helmet, Transform visorEyes, Transform windupKey,
            Transform armL, Transform armR, Transform legL, Transform legR, Renderer[] panels)
        {
            motor = source;
            head = helmet;
            eyes = visorEyes;
            key = windupKey;
            leftArm = armL;
            rightArm = armR;
            leftLeg = legL;
            rightLeg = legR;
            suitPanels = panels;
        }

        // 새 프리팹은 생성할 때, 기존 프리팹은 플레이 인스턴스에만 장식을 연결한다.
        public void PrepareSignal() => signal ??= RunnerSignal.Attach(transform, head);

        // 공유 머티리얼과 다른 플레이어의 색을 바꾸지 않는다.
        public void SetTint(Color color)
        {
            tint ??= new MaterialPropertyBlock();
            foreach (var panel in suitPanels)
            {
                panel.GetPropertyBlock(tint);
                tint.SetColor(BaseColor, color);
                panel.SetPropertyBlock(tint);
            }
        }

        public void ClearTint()
        {
            foreach (var panel in suitPanels)
                if (panel) panel.SetPropertyBlock(null);
        }

        private void Awake()
        {
            rig = GetComponent<WindupRig>();
            if (!rig && !keepCustomModel) rig = WindupRig.Upgrade(this, motor);
            if (rig) SetOutfit(outfit);
            rest = transform.localPosition;
            leftArmScale = leftArm ? leftArm.localScale : Vector3.one;
            rightArmScale = rightArm ? rightArm.localScale : Vector3.one;
            // 기본 로봇의 타원형 밑창이 있는 경우만 높이를 보정한다.
            leftSole = rig ? rig.LeftSole : leftLeg ? leftLeg.Find("Sole") : null;
            rightSole = rig ? rig.RightSole : rightLeg ? rightLeg.Find("Sole") : null;
            PrepareSignal();
        }

        // 원격 주자의 뼈대 계산만 덜 자주 한다. 표시 기준점, 지면과 캡슐은 매 프레임 그대로 움직인다.
        private float poseInterval, poseDebt;
        internal void SetDistance(float metresSquared)
        {
            float near = VisualBudget.Economy ? 12 : 22;
            // 경계에 머무를 때 발 접지와 관절 갱신 빈도가 번갈아 바뀌지 않게 복귀 거리를 짧게 둔다.
            float full = poseInterval > 0 ? near * .9f : near;
            float medium = poseInterval > 1f / 30f ? near * 1.8f : near * 2;
            bool detailed = poseInterval == 0;
            poseInterval = metresSquared < full * full ? 0 : metresSquared < medium * medium ? 1f / 30f : 1f / 15f;
            if (detailed && poseInterval > 0)
            {
                // 먼 주자의 다음 자세 틱을 앞당기지 않고 방금 보인 손발 접촉만 해제한다.
                RestoreContacts();
                leftFoot = rightFoot = default;
                ClearHands();
            }
        }

        internal float PoseStep(float delta)
        {
            poseDebt += delta;
            if (poseDebt + .00001f < poseInterval && motor && motor.IsGrounded && motor.CanControl &&
                gesture == RobotGesture.Idle && !RagdollActive && !motion.Stunned && !motion.Diving &&
                motion.Grounded && reachUntil <= Time.time && delta > 0) return 0;
            float elapsed = poseDebt;
            poseDebt = 0;
            return elapsed;
        }

        private void LateUpdate()
        {
            float step = PoseStep(Time.deltaTime);
            if (step > 0 || poseInterval == 0 || Time.deltaTime == 0) Animate(step);
        }

        private void RestoreLayers()
        {
            // 접지는 래그돌의 잔여 회전 이후에 더한 층이다. 적용 순서의 역순으로 거둔다.
            RestoreContacts();
            impact?.RestorePose();
        }

        private void RestoreContacts()
        {
            leftPalm.Restore();
            rightPalm.Restore();
            leftFoot.Restore();
            rightFoot.Restore();
            if (pelvisOffset != 0) transform.position -= Vector3.up * pelvisOffset;
            pelvisOffset = 0;
        }

        internal void Animate(float dt)
        {
            if (!motor) return;
            RestoreLayers();
            var pose = motor.CapturePose();
            // 호스트의 원격 캐릭터는 캡슐과 모델 사이에 보간용 부모가 있다.
            if (transform.parent) pose.Yaw = transform.parent.eulerAngles.y;
            // 결승선을 공중에서 지난 뒤에도 정지된 표시 모델은 승리 자세를 취한다.
            // 캡슐이나 호스트가 확정한 결승 위치를 수정하지 않는다.
            if (gesture == RobotGesture.Victory && pose.Velocity == System.Numerics.Vector3.Zero)
                pose.Grounded = true;
            float threshold = tumbleSpeed > 0 && impactResponse > 0 ? tumbleSpeed : float.PositiveInfinity;
            float previousPhase = motion.Phase;
            bool reset = motion.Step(pose, dt, strideLength, threshold);
            if (reset)
            {
                impact?.Release();
                leftFoot = rightFoot = default;
                ClearHands();
                balance = spin = Quaternion.identity;
                torso = recoil = neck = arms = knees = default;
                winding = mastPitch = mastRoll = wristPitch = wristRoll = default;
                headPitch = default;
                restingTime = footOffset = keyAngle = 0;
                reachUntil = 0;
                ornament = default;
                if (gesture != RobotGesture.Victory && gesture != RobotGesture.Defeat)
                    gesture = RobotGesture.Idle;
                breathPhase = Mathf.Repeat(pose.Position.X * .31f + pose.Position.Z * .73f, Mathf.PI * 2);
            }
            if (motion.Hit && impactResponse > 0) Strike();
            else if (motion.Diving || motion.Hanging || motion.Launch > 0 || pose.TrapTicks > 0)
            {
                if (!motion.Stunned) impact?.Release();
            }
            else if (!motion.Stunned && RagdollActive) impact.Recover(!motion.Grounded);

            float blend = reset ? 1f : 1f - Mathf.Exp(-poseResponse * dt);
            float time = Time.time;
            float breath = Mathf.Sin(time * 3f + breathPhase);
            float speed = motion.Speed;
            float pace = Mathf.Clamp01(speed / 5f) * (1 - motion.Recovery * .7f);
            // 걷기와 질주는 동일한 주기의 발을 쓴다. 속도를 바꿔도 지지하는 발이 뒤바뀌지 않는다.
            float sprint = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.57f, 1f, speed / Mathf.Max(1, sprintPoseSpeed)));
            float phase = motion.Phase * (2f * Mathf.PI);
            float swing = Mathf.Sin(phase) * pace;
            float crossing = Mathf.Cos(phase);
            float legPhase = phase;
            // 공중에서는 이동 위상이 멈춘다. 도약 뒤에도 같은 쪽 다리를 앞으로 둔다.
            float leadKnee = rig ? Mathf.Clamp(crossing * 2f, -1f, 1f) : 1f;
            float turn = motion.Turn;
            float landing = motion.Landing;
            if (motion.ContactForce > 0) Cushion(motion.ContactForce);
            float prepare = AnticipateLanding(pose);
            float recovery = motion.Recovery;
            keyAngle = Mathf.Repeat(keyAngle + speed * dt * keyDegreesPerMetre, 360f);
            float windup = winding.Step(dt, 205, 48) + motion.Launch * 36f - landing * 23f + motion.GetUp * 24f;
            // 급출발할 때 태엽과 안테나가 뒤처지고 멈추면 살짝 앞질러 간다.
            // 누적 회전량은 바꾸지 않아 정속으로 돌아오면 다시 같은 위치를 가리킨다.
            float drag = rig && motion.Grounded && !motion.Stunned && !motion.Diving && pose.TrapTicks == 0
                ? motion.Drive : 0;
            key.localRotation = Quaternion.Euler(0, 0, keyAngle + (windup - 14 * drag) * springResponse);

            // 급출발과 급정지에는 서로 반대 방향의 기울기를 주고, 시선은 회전을 앞선다.
            float pitch = Mathf.Min(speed * 1.25f, 12f) + motion.Drive * driveLean +
                landing * 10f + recovery * 19f + motion.Grade * 14f;
            float roll = swing * 3f - turn * turnLean;
            float twist = -swing * 4f;
            float arm = -8f - 26f * recovery;
            float spread = 13f + breath * 3f + Mathf.Abs(turn) * 12f + landing * 16f;
            float armSwing = swing * 53f, kick = swing * 49f;
            float hip = -pitch - motion.Grade * 34f;
            float squash = landing * landingSquash + recovery * .065f - breath * .006f;
            bool stepping = motion.Grounded && !motion.Diving && !motion.Stunned;
            float kneeBend = 0;
            float reach = motion.DiveReach;
            float pushUp = motion.PushUp;
            if (motion.Stunned)
            {
                pitch = -13f;
                roll = twist = hip = 0;
                // 충돌 직후 움츠렸다가 팔을 크게 벌린다. 회전 방향은 충격을 받은 옆면에 따른다.
                float force = motion.StrikeForce * impactResponse;
                float tuck = force * Mathf.SmoothStep(1, 0, motion.StrikeAge / .14f);
                float flail = force * Mathf.Sin(Mathf.PI * Mathf.Clamp01((motion.StrikeAge - .05f) / .29f));
                arm = -85f + 26 * tuck;
                spread = 51f - 27 * tuck + 48 * flail;
                hip -= 24 * tuck;
                armSwing = 33 * flail * motion.StrikeSide;
                kick = -27 * flail * motion.StrikeSide;
                twist = 19 * (tuck - flail) * motion.StrikeSide;
            }
            else if (pose.Trap == TileKind.Bubble && pose.TrapTicks > 0)
            {
                // 발을 모아 웅크린 뒤 좌우로 버둥거린다. 점프 연타로 잔여 틱이 줄면 자세도 앞당겨진다.
                float beat = Mathf.Sin(pose.TrapTicks * .52f);
                stepping = false;
                pitch = -10f;
                roll = beat * 8f;
                hip = -18f;
                arm = -87f;
                spread = 47f;
                armSwing = 34f * beat;
                kick = -25f * beat;
            }
            else if (motion.Hanging)
            {
                // 장갑이 턱을 향하도록 두 팔을 위로 뻗고 발은 벽 쪽으로 모은다.
                pitch = 3f;
                roll = twist = armSwing = 0;
                arm = -126f;
                spread = 4f;
                hip = -17f;
                kick = breath * 11f;
            }
            else if (motion.Diving)
            {
                // 첫 동작은 장갑이 이끌고 뒷발은 늦게 뻗는다. 착지하면 양손으로 바닥을 짚는다.
                float handBrace = motion.Grounded ? 1 : Mathf.Clamp01(motion.FallSpeed * .16f);
                pitch = 70f + reach * 13f - handBrace * 9f;
                roll = twist = 0;
                arm = -152f - reach * 20f + handBrace * 19f;
                spread = 30f - reach * 21f + handBrace * 10f;
                hip = 16f - 17f * reach;
                armSwing = 0;
                kick = 10f * (1 - reach);
                squash += .042f * handBrace - .093f * reach;
            }
            else if (!motion.Grounded)
            {
                // 상승·정점·하강의 속도에 따라 팔을 펴고 착지 전에 두 발을 모은다.
                float rise = Mathf.Clamp(pose.Velocity.Y / 9f, -1, 1);
                pitch = -rise * 11f + recovery * 31f;
                roll = twist = armSwing = 0;
                arm = -32f + rise * 13f - recovery * 37f;
                spread = 99f + rise * 22f;
                hip = -pitch + rise * 8f;
                kick = leadKnee * (24f + rise * 16f);
                squash = -Mathf.Max(0, rise) * .038f - .061f * motion.Launch;
                // 도약 직후 무릎을 모으면서 팔을 당긴 다음 정점에서 활짝 편다.
                float tuck = jumpTuck * motion.Launch;
                hip -= tuck;
                arm -= tuck * 2f;
                spread -= tuck;
                kick -= leadKnee * tuck * .62f;
                float wind = Mathf.Clamp01((motion.FallSpeed - 10f) / 17f) * fallFlail;
                armSwing = Mathf.Sin(time * 16f + breathPhase) * wind;
                kick += Mathf.Cos(time * 14f + breathPhase) * wind * .65f;
                // 착지 직전에는 허공을 젓던 장갑을 앞으로 모으고 발끝을 바닥과 나란히 한다.
                armSwing *= 1 - prepare;
                arm -= prepare * 29;
                spread = Mathf.Lerp(spread, 42, prepare);
                kick = Mathf.Lerp(kick, 5 * leadKnee, prepare);
                hip -= prepare * 16;
                pitch += prepare * 9;
                squash += prepare * .032f;
            }
            else
            {
                // 한 걸음 안에서 몸통을 먼저 비틀고, 둥근 장갑과 태엽은 살짝 늦게 따라온다.
                // 발을 내딛을 때 몸이 낮아졌다가 발이 교차할 때 위로 튀어 오른다.
                float run = sprint * (1 - recovery) * (1 - motion.GetUp);
                if (pose.TrapTicks > 0) run = 0;
                float reachBack = Mathf.Sin(phase - .44f);
                spread += run * (runningSpread + 5 * crossing * crossing);
                arm += 16 * run;
                armSwing = Mathf.Lerp(armSwing, 42 * reachBack, run);
                twist -= swing * run * 6;
                roll += 5 * crossing * run;
                float lean = run * (3f + 4f * swing * swing);
                pitch += lean;
                hip -= lean;
                if (rig && pace > 0 && !reset && pose.TrapTicks <= 0)
                {
                    float cycles = Mathf.Repeat(motion.Phase - previousPhase, 1);
                    float stride = (1 - Mathf.Clamp01(landing + recovery + motion.GetUp)) * (1 - Mathf.Abs(motion.Slip));
                    legPhase += RobotAct.LegLead(cycles, blend) * stride;
                    kick = Mathf.Sin(legPhase) * pace * (49 + 10 * run);
                }
                else kick += 10 * swing * run;
                squash += run * .039f * (swing * swing - crossing * crossing);
                // 높은 곳에서 떨어져 기절이 동시에 풀려도 접히는 각도를 중첩하지 않는다.
                float bend = Mathf.Max(motion.HardLanding * heavyLandingBend, motion.GetUp * standBend);
                pitch += bend;
                hip -= bend * 1.35f;
                arm -= bend * 1.7f;
                if (pose.TrapTicks <= 0)
                {
                    // 가슴을 먼저 밀어 올리고 손과 발이 뒤따른다. 보행 중에는 실제 보폭을 유지한다.
                    float rise = Mathf.Max(pushUp, motion.GetUp);
                    arm -= 59 * recovery + 28 * rise;
                    spread += 24 * rise;
                    pitch += 26 * recovery - 12 * pushUp;
                    hip -= 26 * recovery - 12 * pushUp;
                    if (rig)
                    {
                        float pressure = Mathf.Max(Mathf.Max(landing * .84f + motion.HardLanding * .28f,
                            motion.GetUp * .92f), recovery * .96f);
                        var support = rig.SupportAngles(pressure * legPressure);
                        kneeBend = support.Knee;
                        hip += bend * .35f - support.Thigh;
                        kick *= 1 - .68f * pressure;
                    }
                }
                squash += Mathf.Max(motion.HardLanding * .065f, motion.GetUp * standBend * .003f);
                float balance = motion.Slip * balanceLean;
                roll += balance;
                spread += Mathf.Abs(balance) * 2.55f;
                armSwing += balance * 1.6f;
                kick *= 1f - Mathf.Clamp01(Mathf.Abs(balance) * .04f);
            }

            // 발과 캡슐이 먼저 밀린다. 상체는 관성으로 뒤에 남다가 기절이 풀릴 때 원래 자세로 돌아온다.
            float elapsed = time - gestureStart;
            if (elapsed >= RoomSession.GestureDuration && gesture != RobotGesture.Victory && gesture != RobotGesture.Defeat)
                gesture = RobotGesture.Idle;
            bool reaching = time < reachUntil && !motion.Stunned && !motion.Hanging && !motion.Diving && pose.TrapTicks == 0;
            bool free = stepping && motion.Recovery <= 0 && landing <= 0 && !reaching && pose.TrapTicks == 0;
            bool still = free && speed < .45f;
            restingTime = still && gesture == RobotGesture.Idle ? restingTime + dt : 0;
            // 순간이동과 착지 직후에는 먼저 중립 자세를 복원한 뒤 대기 동작으로 넘어간다.
            RobotAct act = default;
            if (motion.Stunned)
                act = RobotAct.Stagger(motion);
            else if (pose.TrapTicks > 0 && !motion.Diving && !motion.Hanging)
                act = RobotAct.Trapped(pose);
            else if (motion.GetUp > 0 && !reaching && gesture != RobotGesture.Victory && gesture != RobotGesture.Defeat)
                act = RobotAct.Stand(motion);
            else if (gesture == RobotGesture.Idle)
            {
                if (restingTime > .5f) act = RobotAct.Sample(gesture, restingTime - .5f + breathPhase);
                else if (rig && !reaching && !motion.Diving && !motion.Hanging && pose.TrapTicks <= 0)
                {
                    if (free && !still)
                    {
                        float drive = pace * (.35f + .65f * sprint) * springResponse;
                        act = RobotAct.Stride(swing, crossing, drive, turn, motion.Drive);
                    }
                    else if (!motion.Grounded && motion.AirBrace <= 0)
                    {
                        float rise = Mathf.Clamp(pose.Velocity.Y / 9f, -1, 1);
                        act = RobotAct.Airborne(rise, motion.Launch, prepare, springResponse, leadKnee);
                    }
                }
            }
            else if (still || free && gesture == RobotGesture.Wave)
            {
                act = RobotAct.Sample(gesture, elapsed);
                if (!still) act.Step = 0; // 움직이며 손을 흔들 때는 실제 보폭을 우선한다.
            }
            pitch += act.Forward;
            hip -= act.Forward;
            roll += act.Tilt * .32f;
            twist += act.Twist;
            squash += act.Crouch;
            // 수직 힘은 높이를 누르고, 수평 타격은 맞은 면을 더 많이 누른다.
            float strike = motion.Crush * Mathf.Min(1, impactResponse);
            squash += strike * (.122f - Mathf.Abs(motion.CrushBias) * .068f);
            float tilt = knockdownAngle * impactResponse;
            var axis = motion.KnockTilt;
            float down = Mathf.Clamp01(axis.Length() * impactResponse);
            // 오일러 X축을 줄이면 뒤로, Z축을 늘리면 왼쪽으로 기울어 관절 반동과 같은 방향이 된다.
            pitch -= axis.Z * tilt;
            roll += axis.X * tilt;
            pitch += recoil.Step(dt, 205, 34);
            roll += torso.Step(dt, 186, 28);
            armSwing += arms.Step(dt, 290, 52);
            kick += knees.Step(dt, 245, 38);
            if (reaching)
            {
                float age = 1 - (reachUntil - time) * RoomSession.TickRate / TrapInteraction.SignalTicks;
                float reachWeight = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.18f, .78f, age));
                // 구조는 양팔을 당겨 접고, 밀기는 손바닥을 펼친 뒤 손목만 짧게 튕긴다.
                float follow = Mathf.Sin(Mathf.Clamp01((age - .12f) / .69f) * Mathf.PI);
                act.Curl = (pushing ? 8 : 43) * follow;
                act.Wrist = (pushing ? 23 : -12) * follow;
                act.LeftWrist = -act.Wrist;
                act.Glance = reachWeight * reachTurn / 49f;
                act.EyeBeat = follow;
                twist = Mathf.Lerp(twist, reachTurn, reachWeight);
                arm = Mathf.Lerp(arm, pushing ? -100f : -74f, reachWeight);
                armSwing *= 1 - reachWeight;
                spread = Mathf.Lerp(spread, pushing ? 9f : 24f, reachWeight);
                pitch += (pushing ? 18f : -13f) * reachWeight;
                hip -= (pushing ? 18f : -13f) * reachWeight;
            }
            // 기절이 풀린 뒤에도 착지할 때까지 떨어지는 쪽 장갑을 먼저 내민다.
            // 회전이 끝나기 전에는 팔을 몸 가까이 두고 구조나 밀기가 시작되면 즉시 양보한다.
            bool balancing = !reaching && gesture == RobotGesture.Idle;
            if (balancing && motion.AirBrace > 0)
            {
                float guard = motion.AirBrace * Mathf.Min(1, impactResponse);
                float side = motion.SupportAxis.X * guard;
                float back = motion.SupportAxis.Z * guard;
                pitch += 10 * guard - 17 * back;
                roll += 14 * side;
                armSwing -= 24 * side;
                arm += 19 * back - 9 * guard;
                spread = Mathf.Lerp(spread, 35, guard);
                hip -= 20 * guard;
                kick -= 14 * side;
            }
            bool bracing = balancing && motion.GetUp > 0;
            Vector3 transfer = Vector3.zero;
            if (bracing)
            {
                transfer = PlayerMotor.ToUnity(motion.WeightShift) * (standShift * Mathf.Min(1, impactResponse));
                // 손바닥을 쓰러진 방향으로 벌려 몸을 받친 뒤, 가슴보다 한 박자 늦게 손목을 거둔다.
                float left = motion.PalmLoad(true), right = motion.PalmLoad(false);
                float load = Mathf.Max(left, right);
                roll += 8f * (left - right);
                twist += 12f * (right - left);
                pitch += 13f * load;
                hip -= 13f * load;
                act.LeftPitch += 22f * left;
                act.RightPitch += 22f * right;
                act.LeftWrist -= 32f * left;
                act.Wrist += 32f * right;
                act.Curl -= 18 * load;
                if (rig)
                {
                    act.LeftReach += .27f * left;
                    act.RightReach += .27f * right;
                }
            }
            // 회전은 절대각으로 한 번만 더한다. 중간에 다른 장치에 맞아 축이 바뀌거나
            // 다이빙으로 벗어날 때도 방금 본 자세에서 다음 자세까지 짧게 잇는다.
            float tuckWeight = motion.Tuck;
            if (tuckWeight > 0)
            {
                pitch *= 1 - .9f * tuckWeight;
                roll *= 1 - .9f * tuckWeight;
                hip = Mathf.Lerp(hip, -49, tuckWeight);
                kick *= 1 - .72f * tuckWeight;
                arm = Mathf.Lerp(arm, -71, tuckWeight);
                spread = Mathf.Lerp(spread, 28, tuckWeight);
                squash += .052f * tuckWeight;
            }
            var target = motion.TumbleAngle > 0 ?
                Quaternion.AngleAxis(motion.TumbleAngle, PlayerMotor.ToUnity(motion.TumbleAxis)) : Quaternion.identity;
            spin = Quaternion.RotateTowards(spin, target, dt * 1650f);
            balance = Quaternion.Slerp(balance, Quaternion.Euler(pitch, twist, roll), blend);
            transform.localRotation = spin * balance;
            Pose(head, -pitch * .43f + breath * 2f + act.Nodding + headPitch.Step(dt, 330, 17), -roll * .45f + neck.Step(dt, 360, 18) + act.Tilt,
                blend, turn * 12f - twist + act.Look);
            Pose(leftArm, arm + armSwing + act.LeftPitch, -spread - act.Left, blend);
            Pose(rightArm, arm - armSwing + act.RightPitch, spread + act.Right, blend);
            // 골반이 옆으로 움직일 때 고관절은 반대쪽으로 틀어 짧은 두 다리를 지면에 남긴다.
            float counter = Mathf.Rad2Deg / .23f;
            hip += transfer.z * counter;
            Pose(leftLeg, hip - kick - Mathf.Max(0, act.Step), -transfer.x * counter, blend);
            Pose(rightLeg, hip + kick - Mathf.Max(0, -act.Step), -transfer.x * counter, blend);
            // 태엽 인형의 짧은 팔을 손짓 방향으로만 잠시 늘려 큰 머리 뒤에 장갑이 숨지 않게 한다.
            float extension = motion.Hanging ? .23f : diveReach * (reach + .52f * recovery);
            var leftReach = Vector3.one + Vector3.up * (extension + (rig ? act.LeftReach : 0));
            var rightReach = Vector3.one + Vector3.up * (extension + (rig ? act.RightReach : 0));
            leftArm.localScale = Vector3.Lerp(leftArm.localScale, Vector3.Scale(leftArmScale, leftReach), blend);
            rightArm.localScale = Vector3.Lerp(rightArm.localScale, Vector3.Scale(rightArmScale, rightReach), blend);
            if (rig)
                rig.Animate(motion, pace, legPhase, swing, kick,
                    wristPitch.Step(dt, 258, 32), wristRoll.Step(dt, 232, 28), blend, act, prepare, kneeBend);
            if (RagdollActive)
            {
                // 손·발까지 기본 자세를 계산한 뒤 물리를 섞는다. 고개부터 차례로 자세를 되찾는다.
                if (dt > 0) impact.Drive(transform.localRotation);
                impact.Blend(1f - Mathf.Exp(-36f * dt), pose.Stun);
            }
            else impact?.Settle(dt, stepping && motion.Bounce <= 0);
            float open = Blink(time + breathPhase) * (1 - act.Face);
            float brace = Mathf.Max(Mathf.Max(landing, motion.GetUp), prepare * .61f);
            var mood = RobotAct.Reaction(motion, pose, act.Mood, reaching, pushing);
            if (!motion.Stunned && !motion.Grounded && pose.TrapTicks == 0)
            {
                act.EyeLift = Mathf.Clamp(pose.Velocity.Y / 9f, -1, 1);
                act.EyeBeat = Mathf.Max(motion.Launch, Mathf.InverseLerp(10, 18, motion.FallSpeed));
            }
            Express(mood, motion.Stunned ? .18f : open * (1f - brace * .62f + motion.Launch * .2f), act, turn);

            float lift = stepping ? crossing * crossing * pace * strideLift * (1 + .48f * sprint) : 0;
            float lower = motion.StepRise + down * (motion.Grounded ? .2f : .05f);
            // 뒤집힌 동안에는 머리가 발 대신 바닥에 닿는다. 착지 반동은 표시 모델에만 적용한다.
            lift += motion.Bounce * reboundHeight * Mathf.Min(1, impactResponse);
            if (spin != Quaternion.identity)
                lift += .35f * Mathf.Max(0, -(transform.localRotation * Vector3.up).y);
            AlignFeet(squash, lift + act.Lift - lower, stepping && down < .2f && tuckWeight < .1f, blend);
            if (bracing) transform.localPosition += transfer;
            bool contact = rig && transform.parent && poseInterval == 0 && !VisualBudget.Economy &&
                tuckWeight < .1f && gesture == RobotGesture.Idle && !reaching &&
                pose.TrapTicks <= 0 && motion.Bounce <= 0;
            if (contact && stepping && leftSole && rightSole && down < .2f)
            {
                float floor = transform.parent.position.y;
                float follow = 1 - Mathf.Exp(-31f * dt);
                leftFoot.Probe(leftSole, floor, motor.GroundMask, motion.Support(true), follow, speed > .5f);
                rightFoot.Probe(rightSole, floor, motor.GroundMask, motion.Support(false), follow, speed > .5f);
                float pelvis = BootContact.Pelvis(leftFoot, rightFoot);
                if (Mathf.Abs(pelvis) > .0001f)
                {
                    pelvisOffset = pelvis;
                    transform.position += Vector3.up * pelvis;
                }
                leftFoot.Plant(pelvis);
                rightFoot.Plant(pelvis);
            }
            else leftFoot = rightFoot = default;
            if (contact && (stepping || motion.Hanging)) SupportHands(dt, bracing);
            else ClearHands();
            // 관절 및 발 높이 보정 뒤 신호등을 갱신해야 몸이 넘어져도 별이 머리 위에 남는다.
            float sway = mastRoll.Step(dt, 184, 46) + turn * 19f - swing * 6f;
            float lag = mastPitch.Step(dt, 184, 44) - pace * 17f - motion.Launch * 12f + landing * 29f
                - reach * 17f + pushUp * 15f - drag * 12f;
            if (rig)
                rig.Accessory((ornament.Step(dt, 243, 11) + lag * .21f - act.Nodding * .25f) * springResponse,
                    (sway * .35f - act.Tilt * .4f) * springResponse);
            signal?.Animate(head, motion, lag * springResponse, sway * springResponse, time, showSignals);
        }

        private void ClearHands()
        {
            leftPalm = rightPalm = default;
            wallProbeDelay = 0;
        }

        private void SupportHands(float dt, bool bracing)
        {
            var basis = transform.parent;
            bool hero = rig.HeroGloves;
            int mask = motor.GroundMask;
            if (bracing || motion.Recovery > 0)
            {
                // 반동이 끝나면 먼저 한쪽 손으로 받친다. 다이빙에서 밀어 일어날 때는 양손을 함께 쓴다.
                wallProbeDelay = 0;
                float strength = 1f - Mathf.Clamp01(motion.Speed / 5f);
                float push = bracing ? 0 : motion.Recovery * (.85f - .3f * Mathf.Clamp01(motion.Speed / 12));
                float reachZ = bracing ? .09f - .24f * motion.SupportAxis.Z : .22f;
                leftPalm.Brace(rig.Hand(true), basis.TransformDirection(-.1f, 0, reachZ), basis.position.y,
                    mask, push + strength * motion.PalmLoad(true), hero);
                rightPalm.Brace(rig.Hand(false), basis.TransformDirection(.1f, 0, reachZ), basis.position.y,
                    mask, push + strength * motion.PalmLoad(false), hero);
                return;
            }
            // 접촉 중에는 매 프레임 추적한다. 벽이 없는 길에서는 조사를 줄인다.
            wallProbeDelay -= dt;
            if (wallProbeDelay > 0 && !motion.Hanging) return;
            float follow = 1 - Mathf.Exp(-30 * dt);
            leftPalm.Touch(rig.Hand(true), basis, mask, motion.Hanging, hero, follow);
            rightPalm.Touch(rig.Hand(false), basis, mask, motion.Hanging, hero, follow);
            if (!leftPalm.Touching && !rightPalm.Touching)
                wallProbeDelay = motion.Speed > 1 ? .032f : .08f;
        }

        // 두 다리가 교차할 때만 살짝 뜨고, 다리를 벌렸을 때는 낮은 발이 닿도록 한다.
        private void AlignFeet(float squash, float lift, bool stepping, float blend)
        {
            float height = Mathf.Clamp(1 - squash, .69f, 1.2f);
            float width = 1 / Mathf.Sqrt(height);
            float bias = motion.Crush * motion.CrushBias * impactPinch * Mathf.Min(1, impactResponse);
            float pinch = 1 - Mathf.Min(Mathf.Abs(bias), .24f);
            float lateral = bias >= 0 ? pinch : 1 / pinch;
            // X와 Z의 변형을 서로 역수로 적용한다. 누르는 방향이 바뀌어도 부피는 같다.
            transform.localScale = new Vector3(width * lateral, height, width / lateral);
            float support = 0;
            if (stepping && leftSole && rightSole && transform.parent)
            {
                if (rig && poseInterval == 0 && !VisualBudget.Economy)
                    rig.SeatBoots(motion, blend);
                var parent = transform.parent.worldToLocalMatrix;
                float low = Mathf.Min(Bottom(parent, leftSole), Bottom(parent, rightSole));
                support = Mathf.Clamp(transform.localPosition.y - low - rest.y * height, -.12f, .11f);
            }
            // 압축될 때 밑창이 바닥으로 파고들지 않게 하고, 지지면을 떠날 때는 천천히 해제한다.
            float settle = stepping && motion.Landing > 0 ? Mathf.Max(blend, motion.Landing) : blend;
            // 발이 내려올 때 바닥에 파묻히는 지연만 없앤다. 발을 뗄 때는 기존 완충을 유지한다.
            if (stepping && rig && support > footOffset) settle = 1;
            footOffset = Mathf.Lerp(footOffset, support, settle);
            Vector3 shift = PlayerMotor.ToUnity(motion.Inertia) * (impactLag * Mathf.Min(1, impactResponse));
            transform.localPosition = rest + Vector3.up * (lift + footOffset + rest.y * (height - 1)) + shift;
        }

        // 밑창 타원체를 경사면의 상대 높이(y - 경사 × z)로 투영한다.
        private float Bottom(Matrix4x4 parent, Transform sole)
        {
            var m = parent * sole.localToWorldMatrix;
            var height = m.GetRow(1) - motion.Grade * m.GetRow(2);
            return height.w - .5f * ((Vector3)height).magnitude;
        }

        private float AnticipateLanding(in RunnerPose pose)
        {
            if (braceAhead <= 0 || motion.Grounded || motion.Hanging || motion.Stunned || motion.Diving ||
                motion.FallSpeed < 3 || VisualBudget.Economy) return 0;
            // 현재 발밑이 아니라 짧은 시간 뒤의 수평 위치에서 상판을 찾는다. 절벽에서는 팔다리를 계속 젓는다.
            var forward = PlayerMotor.ToUnity(pose.Velocity);
            forward.y = 0;
            float look = motion.FallSpeed * braceAhead;
            float offset = .07f;
            var start = PlayerMotor.ToUnity(pose.Position) + forward * braceAhead + Vector3.up * offset;
            if (!Physics.Raycast(start, Vector3.down, out var hit, look + offset, motor.GroundMask,
                QueryTriggerInteraction.Ignore) || hit.normal.y < .65f) return 0;
            return Mathf.SmoothStep(1, 0, (hit.distance - offset) / look);
        }

        private void Cushion(float force)
        {
            float load = Mathf.Sqrt(force) * springResponse;
            // 발목을 통해 올라온 하중이 머리·손목·태엽으로 전달된다. 같은 지면 포즈에서는 한 번만 발생한다.
            headPitch.Hit(172 * load);
            wristPitch.Hit(-201 * load);
            ornament.Hit(142 * load);
            winding.Hit(-196 * load);
            mastPitch.Hit(142 * load);
            if (RagdollActive) impact.Touchdown(load);
        }

        private void Strike()
        {
            Vector3 hit = Vector3.ClampMagnitude(PlayerMotor.ToUnity(motion.Impact), 16f) * impactResponse;
            if (Application.isPlaying)
            {
                var detail = VisualBudget.Economy ? null : rig;
                // 절약 모드는 5관절로 제한한다. 피격 중 설정이 바뀌면 다음 충격부터 교체한다.
                if (impact != null && !impact.Active && impact.Articulated != (detail != null))
                {
                    impact.Dispose();
                    impact = null;
                }
                impact ??= new ImpactRig(head, leftArm, rightArm, leftLeg, rightLeg, detail);
                impact.Begin(hit, transform.localRotation);
            }
            // 진행 방향의 충격은 앞뒤, 측면 충격은 좌우로 전달한다. 위로만 뜨면 좌우로 꺾이지 않는다.
            ornament.Hit(-19f * hit.z + 14f * hit.y);
            torso.Hit(58f * hit.x);
            recoil.Hit(-56f * hit.z - 15f * hit.y);
            neck.Hit(-45f * hit.x);
            headPitch.Hit(27 * hit.z + 11 * hit.y);
            arms.Hit(97f * hit.x);
            knees.Hit(-72f * hit.x);
            winding.Hit(55f * hit.x - 39f * hit.z + 28f * hit.y);
            wristPitch.Hit(-57f * hit.z + 34f * hit.y);
            wristRoll.Hit(61f * hit.x);
            mastRoll.Hit(73f * hit.x);
            mastPitch.Hit(-73f * hit.z - 19f * hit.y);
        }

        private static void Pose(Transform joint, float pitch, float roll, float blend, float yaw = 0)
        {
            joint.localRotation = Quaternion.Slerp(joint.localRotation, Quaternion.Euler(pitch, yaw, roll), blend);
        }
    }
}
