using UnityEngine;

namespace WhoPutThatThere
{
    // 태엽 로봇의 무릎과 팔꿈치는 로컬 X축으로만 접힌다. 상위 몸통의 눌림과 기울기를
    // 제거한 공간에서 풀어야 착지하거나 한쪽으로 쓰러진 상태에서도 양쪽 길이가 같다.
    internal static class LimbIK
    {
        internal const float ReachLimit = 1.52f;

        internal static void Solve(Transform end, Vector3 target, float weight, Vector3 palm = default)
        {
            var hinge = end.parent;
            var root = hinge.parent;
            Vector3 delta = root.parent.InverseTransformVector(target - root.position);
            bool arm = palm != Vector3.zero;
            float upper = hinge.localPosition.magnitude;
            float lower = end.localPosition.magnitude + palm.magnitude;
            if (upper < .0001f || lower < .0001f || delta.sqrMagnitude < .000001f) return;

            // 발목이 골반보다 높은 단차에서는 무릎을 뒤집지 않고 고관절 레일로 남은 높이를 받는다.
            if (!arm) delta.y = Mathf.Min(delta.y, -.045f);
            float reach = delta.magnitude;
            float stretch = 1;
            if (arm)
            {
                // 짧은 장난감 팔의 기존 가동 범위를 지킨다. 펴진 팔에도 약간의 굽힘을 남긴다.
                var scale = root.localScale;
                stretch = Mathf.Clamp(Mathf.Max(scale.y, 1.025f * reach / (upper + lower)), 1, ReachLimit);
                scale.y = Mathf.Lerp(scale.y, stretch, weight);
                root.localScale = scale;
            }
            var bend = RunnerMotion.BendTo(upper, lower, reach, stretch, arm);
            // 손은 바닥에서 머리 위 선반까지 뻗는다. 아래 방향의 정반대에서 축이 튀지 않게
            // 팔은 정면, 다리는 아래 방향부터 각도를 잰다. 왼쪽과 오른쪽 모두 무릎은 앞을 향한다.
            Quaternion aim = arm
                ? Quaternion.FromToRotation(Vector3.forward, delta) * Quaternion.AngleAxis(-90, Vector3.right)
                : Quaternion.FromToRotation(Vector3.down, delta);
            var pose = aim * Quaternion.AngleAxis(-bend.Root, Vector3.right);
            if (!arm) pose = Quaternion.RotateTowards(root.localRotation, pose, 48);
            root.localRotation = Quaternion.Slerp(root.localRotation, pose, weight);
            hinge.localRotation = Quaternion.Slerp(hinge.localRotation,
                Quaternion.AngleAxis(bend.Hinge, Vector3.right), weight);
            // 장갑 중심이 손목 바깥에 있는 모델도 접촉점과 아래팔이 일직선이 되도록 손목을 꺾는다.
            if (arm) end.localRotation = Quaternion.Slerp(end.localRotation,
                Quaternion.FromToRotation(palm, Vector3.down), weight);
        }
    }
}
