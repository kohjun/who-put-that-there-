using UnityEngine;

namespace WhoPutThatThere
{
    // Camera-Shake의 KickShake처럼 방향과 시간 함수를 분리한다. 시야각·회전과 보간용 기준점은 보존한다.
    // 실제 렌더링 직전에만 평가하므로 같은 입력의 재예측은 추가 진동을 발생시키지 않는다.
    internal struct CameraReaction
    {
        private RunnerPose previous;
        private Vector3 kick;
        private bool sampled, recoil;
        private float age;

        public Vector3 Step(in RunnerPose pose, float dt)
        {
            if (!sampled || dt <= 0 || System.Numerics.Vector3.DistanceSquared(previous.Position, pose.Position) > 16f)
            {
                sampled = true;
                previous = pose;
                kick = Vector3.zero;
                recoil = false;
                age = 0;
                return Vector3.zero;
            }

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
                kick = Vector3.ClampMagnitude(push + Vector3.down * (.112f * landing), .12f);
                age = 0;
            }
            previous = pose;

            const float attack = .042f, release = .22f;
            age = Mathf.Min(age + dt, attack + release);
            if (age >= attack + release) return Vector3.zero;
            float amount = age < attack ? Mathf.SmoothStep(0, 1, age / attack)
                : Mathf.SmoothStep(1, 0, (age - attack) / release);
            // 충돌 후 한 번만 살짝 반대편으로 당긴다. 착지와 지속 장판에는 반복 반동을 주지 않는다.
            if (recoil && age > attack)
            {
                float t = (age - attack) / release;
                amount *= Mathf.Cos(t * Mathf.PI);
            }
            return kick * amount;
        }
    }
}
