using UnityEngine;

namespace WhoPutThatThere
{
    // 한 발과 같은 쪽 손을 하나의 지면에 투영한다. 광선을 추가하지 않고 발판의 잘린 외곽을 공유한다.
    internal readonly struct GroundPatch
    {
        private readonly Vector3 sole, cross, along, palm;
        private readonly float heel;
        internal readonly float Load, PalmLoad;

        internal GroundPatch(Transform boot, Transform wrist, Vector3 floor, Vector3 normal, Vector3 forward)
        {
            this = default;
            var contact = RunnerShade.Contact(boot, floor, normal);
            Load = contact.w;
            if (Load > 0)
            {
                sole = contact;
                var facing = boot.forward;
                var plane = Vector3.ProjectOnPlane(facing, normal);
                var track = plane.sqrMagnitude > .001f ? plane.normalized : forward;
                // 발끝이 들리면 뒤꿈치 쪽으로 접촉 중심이 이동하고 닿는 길이가 짧아진다.
                heel = Mathf.Clamp(Vector3.Dot(facing, normal) * 1.32f, -1, 1);
                cross = Vector3.Cross(normal, track) / .214f;
                along = track / Mathf.Lerp(.313f, .20f, Mathf.Abs(heel));
            }
            if (!wrist) return;
            palm = wrist.TransformPoint(Vector3.down * .095f);
            float gap = Vector3.Dot(palm - floor, normal) - .14f;
            PalmLoad = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.018f, .194f, Mathf.Abs(gap)));
        }

        internal Vector4 Boot(Vector3 point)
        {
            if (Load <= 0) return new Vector4(0, 0, 0, PalmLoad);
            var delta = point - sole;
            return new Vector4(Vector3.Dot(delta, cross), Vector3.Dot(delta, along) + heel * .42f, Load, PalmLoad);
        }

        internal Vector2 Palm(Vector3 point, Vector3 right, Vector3 forward)
        {
            if (PalmLoad <= 0) return default;
            var delta = point - palm;
            return new Vector2(Vector3.Dot(delta, right) / .213f, Vector3.Dot(delta, forward) / .221f);
        }
    }
}
