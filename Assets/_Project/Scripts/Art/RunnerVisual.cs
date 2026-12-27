using UnityEngine;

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

        [Header("동작 연출")]
        [SerializeField, Min(.1f)] private float strideLength = 2.65f;
        [SerializeField, Min(1f)] private float poseResponse = 19f;
        [SerializeField, Range(0, .3f)] private float landingSquash = .14f;
        [SerializeField] private float keyDegreesPerMetre = 54f;
        [SerializeField, Range(0, 1.5f)] private float impactResponse = 1f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock tint;
        private Vector3 rest;
        private float stride;
        private float keyAngle;
        private float squash;
        private bool wasGrounded;
        private bool wasStunned;
        private float lastYaw;
        private Hinge torso, neck, arms, knees;
        private ImpactRig impact;
        public bool RagdollActive => impact?.Active == true;

        private void OnDisable()
        {
            impact?.Release();
            wasStunned = false;
        }

        private void OnDestroy() => impact?.Dispose();

        // 표현 전용 회전 스프링. 끝까지 꺾인 관절은 일부 에너지만 반사한 뒤 중립으로 돌아온다.
        private struct Hinge
        {
            private float angle, speed;

            public void Hit(float impulse) => speed += impulse;

            public float Step(float dt, float stiffness, float limit)
            {
                if (angle == 0 && speed == 0) return 0;
                float left = Mathf.Min(dt, .1f);
                while (left > 0)
                {
                    float h = Mathf.Min(left, 1f / 90f);
                    speed -= (angle * stiffness + speed * 8f) * h;
                    angle += speed * h;
                    if (Mathf.Abs(angle) > limit)
                    {
                        angle = Mathf.Clamp(angle, -limit, limit);
                        speed *= -.28f;
                    }
                    left -= h;
                }
                if (Mathf.Abs(angle) < .04f && Mathf.Abs(speed) < .4f) angle = speed = 0;
                return angle;
            }
        }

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
            rest = transform.localPosition;
            wasGrounded = true;
            if (motor) lastYaw = motor.transform.eulerAngles.y;
        }

        private void LateUpdate()
        {
            if (!motor) return;
            float dt = Time.deltaTime;
            float time = Time.time;
            Vector3 velocity = motor.Velocity;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            bool grounded = motor.IsGrounded;
            bool stunned = motor.IsStunned;
            bool diving = motor.IsDiving && !stunned;
            float blend = 1f - Mathf.Exp(-poseResponse * dt);
            float yaw = motor.transform.eulerAngles.y;
            float turn = Mathf.DeltaAngle(lastYaw, yaw) / Mathf.Max(.001f, dt);
            lastYaw = yaw;

            if (stunned && !wasStunned)
            {
                if (impactResponse > 0 && Application.isPlaying)
                {
                    impact ??= new ImpactRig(head, leftArm, rightArm, leftLeg, rightLeg);
                    impact.Begin(motor.transform.InverseTransformDirection(velocity) * impactResponse);
                }
                float side = Mathf.Sign(Vector3.Dot(velocity, motor.transform.right));
                float hit = side * Mathf.Clamp(speed * .12f, .65f, 1.4f) * impactResponse;
                torso.Hit(530f * hit);
                neck.Hit(-430f * hit);
                arms.Hit(980f * hit);
                knees.Hit(-720f * hit);
            }
            if (!stunned && wasStunned) impact?.Release();
            wasStunned = stunned;

            // 시간 대신 이동 거리에 맞춰 발을 구르고 태엽을 감는다.
            float distance = speed * dt;
            if (grounded) stride = Mathf.Repeat(stride + distance / strideLength, 1f);
            float swing = Mathf.Sin(stride * (2 * Mathf.PI)) * Mathf.Clamp01(speed / 4f);
            float bob = grounded ? Mathf.Abs(swing) * .05f : 0;
            keyAngle = Mathf.Repeat(keyAngle + distance * keyDegreesPerMetre, 360f);
            key.localRotation = Quaternion.Euler(0, 0, keyAngle);

            // 착지 순간 몸을 눌러도 발바닥이 바닥 아래로 가라앉지 않도록 중심도 옮긴다.
            squash = grounded && !wasGrounded ? landingSquash : Mathf.MoveTowards(squash, 0, dt * .92f);
            wasGrounded = grounded;
            transform.localScale = new Vector3(1 + squash * .5f, 1 - squash, 1 + squash * .5f);
            transform.localPosition = rest + Vector3.up * (bob - rest.y * squash);

            float pitch = Mathf.Min(speed * 1.45f, 12f);
            float roll = swing * 3f - Mathf.Clamp(turn * .018f, -7, 7) * Mathf.Clamp01(speed * .2f);
            float arm = 0, spread = 12f + Mathf.Sin(time * 3f) * 3, armSwing = swing * 48f, kick = swing * 44f;
            if (stunned)
            {
                pitch = -22f;
                roll = 0;
                arm = -85f;
                spread = 51f;
                armSwing = kick = 0;
            }
            else if (diving)
            {
                pitch = 74f;
                roll = 0;
                arm = -155f;
                spread = 20f;
                armSwing = kick = 0;
            }
            else if (!grounded)
            {
                pitch = -Mathf.Clamp(velocity.y, -12f, 10f);
                roll = 0;
                arm = -25f;
                spread = velocity.y > 0 ? 114f : 78f;
                armSwing = 0;
                kick = 32f;
            }

            roll += torso.Step(dt, 186, 28);
            armSwing += arms.Step(dt, 290, 52);
            kick += knees.Step(dt, 245, 38);
            Pose(transform, pitch, roll, blend);
            Pose(head, -pitch * .43f + Mathf.Sin(time * 3f) * 2f, -roll * .45f + neck.Step(dt, 360, 18), blend);
            Pose(leftArm, arm + armSwing, -spread, blend);
            Pose(rightArm, arm - armSwing, spread, blend);
            Pose(leftLeg, -kick, 0, blend);
            Pose(rightLeg, kick, 0, blend);
            if (RagdollActive) impact.Blend(1f - Mathf.Exp(-36f * dt));
            float blink = Mathf.Abs(Mathf.Repeat(time, 3.4f) - 1.1f);
            eyes.localScale = new Vector3(1, stunned ? .18f : Mathf.Clamp(blink * 14f, .08f, 1), 1);
        }

        private static void Pose(Transform joint, float pitch, float roll, float blend)
        {
            joint.localRotation = Quaternion.Slerp(joint.localRotation, Quaternion.Euler(pitch, 0, roll), blend);
        }
    }
}
