using UnityEngine;

namespace WhoPutThatThere
{
    // Camera-Shake의 KickShake처럼 방향과 시간 함수를 분리한다. 시야각·회전과 보간용 기준점은 보존한다.
    // 실제 렌더링 직전에만 평가하므로 같은 입력의 재예측은 추가 진동을 발생시키지 않는다.
    internal struct CameraReaction
    {
        private RunnerPose previous;
        private Vector3 kick;
        private bool sampled;
        private float age;

        public Vector3 Step(in RunnerPose pose, float dt)
        {
            if (!sampled || dt <= 0 || System.Numerics.Vector3.DistanceSquared(previous.Position, pose.Position) > 16f)
            {
                sampled = true;
                previous = pose;
                kick = Vector3.zero;
                age = 0;
                return Vector3.zero;
            }

            float landing = pose.Grounded ? RunnerMotion.Touchdown(previous) : 0;
            bool strike = RunnerMotion.Strike(pose, previous.Stun, previous.Velocity);
            if (landing > 0 || strike)
            {
                // 큰 충격만 선명하게 표현한다. 연타도 최대 12cm 이내로 제한하고 열차 진동은 전달하지 않는다.
                var push = strike ? PlayerMotor.ToUnity(previous.Velocity - pose.Velocity) * .0075f : Vector3.zero;
                kick = Vector3.ClampMagnitude(push + Vector3.down * (.112f * landing), .12f);
                age = 0;
            }
            previous = pose;

            const float attack = .042f, release = .22f;
            age = Mathf.Min(age + dt, attack + release);
            if (age >= attack + release) return Vector3.zero;
            float amount = age < attack ? Mathf.SmoothStep(0, 1, age / attack)
                : Mathf.SmoothStep(1, 0, (age - attack) / release);
            return kick * amount;
        }
    }
}
