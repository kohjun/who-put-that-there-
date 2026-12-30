using UnityEngine;

namespace WhoPutThatThere
{
    // 카메라 반동은 일회성 변위와 짧은 렌즈 압축으로 나눈다. 시선 회전과 추적 기준점은 유지한다.
    // 실제 렌더링 직전에만 평가하므로 같은 입력의 재예측은 추가 진동을 발생시키지 않는다.
    internal struct CameraReaction
    {
        private RunnerPose previous;
        private Vector3 kick;
        private bool sampled, recoil;
        private float age, compression;

        // 속도에 의한 넓은 시야와 타격 직후의 좁은 시야를 별도로 계산한다.
        // 이동 발판에 서 있을 때는 월드 속도가 달라져도 렌즈가 따라 움직이지 않는다.
        public float SpeedBlend { get; private set; }
        public float ImpactBlend { get; private set; }

        private void TrackSpeed(in RunnerPose pose, float dt)
        {
            float speed = Mathf.Sqrt(pose.Planar.X * pose.Planar.X + pose.Planar.Z * pose.Planar.Z);
            float cruise = Mathf.SmoothStep(0, .64f, Mathf.InverseLerp(5.9f, 8.6f, speed));
            float burst = Mathf.SmoothStep(0, .36f, Mathf.InverseLerp(8.6f, 12f, speed));
            float goal = pose.Stun > 0 || pose.Ledge > 0 || pose.TrapTicks > 0 ? 0 : cruise + burst;
            // 고정 속도에서 프레임 수에 관계없이 같은 시간에 같은 폭으로 수렴한다.
            float tau = goal > SpeedBlend ? .15f : .24f;
            SpeedBlend = Mathf.Lerp(SpeedBlend, goal, 1 - Mathf.Exp(-dt / tau));
            if (SpeedBlend < .0001f) SpeedBlend = 0;
        }

        public Vector3 Step(in RunnerPose pose, float dt)
        {
            if (!sampled || dt <= 0 || System.Numerics.Vector3.DistanceSquared(previous.Position, pose.Position) > 16f)
            {
                sampled = true;
                previous = pose;
                kick = Vector3.zero;
                recoil = false;
                age = compression = SpeedBlend = ImpactBlend = 0;
                return Vector3.zero;
            }

            TrackSpeed(pose, dt);
            float landing = pose.Grounded ? RunnerMotion.Touchdown(previous) : 0;
            bool strike = RunnerMotion.Strike(pose, previous.Stun, previous.Velocity);
            bool caught = pose.TrapTicks > 0 && (previous.TrapTicks <= 0 ||
                pose.TrapIndex != previous.TrapIndex || (pose.TrapPushed && !previous.TrapPushed));
            if (landing > 0 || strike || caught)
            {
                // 큰 충격만 선명하게 표현한다. 연타도 최대 12cm 이내로 제한하고 열차 진동은 전달하지 않는다.
                recoil = strike || caught;
                var push = recoil ? PlayerMotor.ToUnity(previous.Velocity - pose.Velocity) * .0075f : Vector3.zero;
                if (caught && !strike)
                    push = Vector3.ClampMagnitude(push + .026f * Vector3.down, .068f);
                // 착지 때는 살짝 눌리기만 하고 피격 때는 당긴 뒤 느슨하게 풀린다.
                compression = Mathf.Max(.72f * landing, Mathf.Clamp01(push.magnitude / .11f));
                kick = Vector3.ClampMagnitude(push + Vector3.down * (.112f * landing), .12f);
                age = 0;
            }
            previous = pose;

            const float attack = .042f, release = .22f;
            age = Mathf.Min(age + dt, attack + release);
            ImpactBlend = 0;
            if (age >= attack + release) return Vector3.zero;
            float amount = age < attack ? Mathf.SmoothStep(0, 1, age / attack)
                : Mathf.SmoothStep(1, 0, (age - attack) / release);
            // 충돌 후 한 번만 살짝 반대편으로 당긴다. 착지와 지속 장판에는 반복 반동을 주지 않는다.
            if (recoil && age > attack)
            {
                float t = (age - attack) / release;
                amount *= Mathf.Cos(t * Mathf.PI);
            }
            ImpactBlend = compression * amount;
            return kick * amount;
        }
    }
}
