using UnityEngine;

namespace WhoPutThatThere
{
    // 결승선 근처에서만 내 로봇의 실제 화면 자세를 기록한다. 네트워크 주자나 지형 시간은 되감지 않는다.
    internal sealed class FinishTape
    {
        private const int Capacity = 32;
        private const float Interval = 1f / 30f;
        private struct Bone
        {
            public Vector3 Position, Scale;
            public Quaternion Rotation;
        }

        private readonly Bone[] frames;
        private readonly Transform[] bones;
        private readonly MeshFilter eyes;
        private readonly Mesh[] expressions = new Mesh[Capacity + 1];
        private readonly float[] times = new float[Capacity];
        private readonly Vector3[] feet = new Vector3[Capacity];
        private readonly Quaternion[] headings = new Quaternion[Capacity];
        private int first, count;
        private bool showing;
        private int At(int index) => (first + index) % Capacity;
        internal float Span => count < 2 ? 0 : Mathf.Min(.88f, times[At(count - 1)] - times[first]);
        internal bool Showing => showing;
        internal bool Valid => bones.Length > 0 && bones[0];
        internal bool Ready(Vector3 finish) => Valid && Span >= .23f &&
            (feet[At(count - 1)] - finish).sqrMagnitude <= 16;
        internal bool Matches(Transform actor) => Valid && bones[0] == actor;

        internal FinishTape(Transform model)
        {
            // 사용자가 물리 컴포넌트를 붙인 모델은 위치를 재생하지 않는다.
            if (!model || model.GetComponentInChildren<Collider>(true) || model.GetComponentInChildren<Rigidbody>(true))
            {
                bones = System.Array.Empty<Transform>();
                return;
            }
            bones = model.GetComponentsInChildren<Transform>(true);
            if (bones.Length > 192) bones = System.Array.Empty<Transform>();
            frames = new Bone[(Capacity + 1) * bones.Length];
            var face = model.Find("Head/Eyes");
            if (face) eyes = face.GetComponent<MeshFilter>();
        }

        internal void Clear()
        {
            Restore();
            count = first = 0;
        }

        private void Read(int index, bool world)
        {
            if (eyes) expressions[index] = eyes.sharedMesh;
            for (int i = 0; i < bones.Length; ++i)
            {
                var t = bones[i];
                if (!t) continue;
                ref Bone bone = ref frames[index * bones.Length + i];
                if (world && i == 0) t.GetPositionAndRotation(out bone.Position, out bone.Rotation);
                else t.GetLocalPositionAndRotation(out bone.Position, out bone.Rotation);
                bone.Scale = t.localScale;
            }
        }

        internal void Add(float now, Transform root, bool last = false)
        {
            if (!Valid || !root) return;
            if (count != 0)
            {
                int prior = At(count - 1);
                float gap = now - times[prior];
                if (gap < 0 || gap > .21f || (feet[prior] - root.position).sqrMagnitude > 16f) Clear();
                else if (!last && gap < Interval - .0001f) return;
            }
            if (count == Capacity)
            {
                first = At(1);
                --count;
            }
            int sample = At(count++);
            times[sample] = now;
            feet[sample] = root.position;
            headings[sample] = root.rotation;
            Read(sample, true);
        }

        // 마지막 한 칸은 현재 라이브 자세 전용이다. 다음 시뮬레이션 전에 반드시 되돌린다.
        internal bool Show(float progress, out Pose follow)
        {
            follow = default;
            if (!Valid || Span < .23f) return false;
            if (!showing) Read(Capacity, false);
            showing = true;
            float time = times[At(count - 1)] - (1 - Mathf.Clamp01(progress)) * Span;
            int high = 1;
            while (high < count - 1 && times[At(high)] < time) ++high;
            int a = At(high - 1), b = At(high);
            float t = Mathf.InverseLerp(times[a], times[b], time);
            follow = new Pose(Vector3.Lerp(feet[a], feet[b], t), Quaternion.Slerp(headings[a], headings[b], t));
            if (eyes) eyes.sharedMesh = expressions[t < .5f ? a : b];
            for (int i = 0; i < bones.Length; ++i)
            {
                if (!bones[i]) continue;
                ref var from = ref frames[a * bones.Length + i];
                ref var to = ref frames[b * bones.Length + i];
                var p = Vector3.Lerp(from.Position, to.Position, t);
                var q = Quaternion.Slerp(from.Rotation, to.Rotation, t);
                if (i == 0) bones[i].SetPositionAndRotation(p, q);
                else bones[i].SetLocalPositionAndRotation(p, q);
                bones[i].localScale = Vector3.Lerp(from.Scale, to.Scale, t);
            }
            return true;
        }

        internal void Restore()
        {
            if (!showing) return;
            showing = false;
            if (eyes) eyes.sharedMesh = expressions[Capacity];
            for (int i = 0; i < bones.Length; ++i)
            {
                if (!bones[i]) continue;
                ref var bone = ref frames[Capacity * bones.Length + i];
                bones[i].SetLocalPositionAndRotation(bone.Position, bone.Rotation);
                bones[i].localScale = bone.Scale;
            }
        }
    }
}
