using UnityEngine;

namespace WhoPutThatThere
{
    // 기절한 동안 몸통을 기준으로 머리와 팔다리만 물리로 푼다. 충돌체 없는 관절을 따로 두어
    // PhysX 결과가 호스트의 이동 캡슐이나 다른 플레이어를 밀지 않도록 한다.
    internal sealed class ImpactRig
    {
        private readonly GameObject root = new GameObject("ImpactRig");
        private readonly Rigidbody torso;
        private readonly Transform[] bones;
        private readonly Rigidbody[] bodies;
        public bool Active => root && root.activeSelf;

        public ImpactRig(Transform head, Transform armL, Transform armR, Transform legL, Transform legR)
        {
            bones = new[] { head, armL, armR, legL, legR };
            bodies = new Rigidbody[bones.Length];
            torso = NewBody("Anchor");
            torso.isKinematic = true;
            for (int i = 0; i < bones.Length; i++)
            {
                var body = bodies[i] = NewBody(bones[i].name);
                body.position = bones[i].localPosition;
                bool neck = i == 0;
                bool shoulder = i == 1 || i == 2;
                body.mass = neck ? 1.25f : .5f;
                body.centerOfMass = Vector3.up * (neck ? .09f : -.16f);
                body.inertiaTensor = Vector3.one * (neck ? .065f : .014f);
                body.angularDamping = 2.4f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.maxAngularVelocity = 14;
                var joint = body.gameObject.AddComponent<CharacterJoint>();
                joint.connectedBody = torso;
                joint.autoConfigureConnectedAnchor = false;
                joint.connectedAnchor = bones[i].localPosition;
                joint.axis = Vector3.right;
                joint.swingAxis = Vector3.forward;
                float limit = neck ? 21 : shoulder ? 92 : 53;
                joint.lowTwistLimit = new SoftJointLimit { limit = -limit };
                joint.highTwistLimit = new SoftJointLimit { limit = limit };
                joint.swing1Limit = new SoftJointLimit { limit = limit * .75f };
                joint.swing2Limit = new SoftJointLimit { limit = limit * .5f };
            }
            // 첫 피격은 이어 맞은 충격으로 계산하지 않는다.
            root.SetActive(false);
        }

        private Rigidbody NewBody(string part)
        {
            var node = new GameObject(part);
            node.transform.SetParent(root.transform, false);
            var body = node.AddComponent<Rigidbody>();
            body.detectCollisions = false;
            return body;
        }

        public void Begin(Vector3 localImpact)
        {
            bool chained = Active;
            root.SetActive(true);
            Vector3 kick = Vector3.ClampMagnitude(localImpact, 16f);
            Vector3 spread = Mathf.Clamp01(kick.magnitude * .1f) * new Vector3(3, 1, 5);
            for (int i = 0; i < bones.Length; ++i)
            {
                var body = bodies[i];
                // 연속 피격에는 직전 관절 운동량 일부를 이어받고, 기절이 풀린 뒤에는 초기화한다.
                var followThrough = chained ? body.angularVelocity * .32f : Vector3.zero;
                body.position = bones[i].localPosition;
                body.rotation = Quaternion.RotateTowards(Quaternion.identity, bones[i].localRotation, i == 0 ? 18 : 48);
                body.linearVelocity = Vector3.zero;
                // 관절에 전달된 충격을 질량 중심 기준의 회전으로 바꾼다.
                float side = i == 0 ? 0 : i % 2 == 0 ? 1 : -1;
                Vector3 twist = Vector3.Cross(body.rotation * body.centerOfMass, -kick) * 4f;
                body.angularVelocity = Vector3.ClampMagnitude(followThrough + twist + side * spread, 14);
                body.WakeUp();
            }
        }

        // 기절 중 부딪힌 경우도 기존 회전 방향을 보존해 팔꿈치와 다리가 한 번 더 튕긴다.
        public void Touchdown(float force)
        {
            if (!Active) return;
            for (int i = 0; i < bodies.Length; ++i)
            {
                var body = bodies[i];
                float side = i == 0 ? 0 : i % 2 == 0 ? 1 : -1;
                var impulse = new Vector3(i == 0 ? 3 : i < 3 ? -6 : 5, 0, side * 4);
                body.angularVelocity = Vector3.ClampMagnitude(body.angularVelocity * .58f + force * impulse,
                    body.maxAngularVelocity);
            }
        }

        public void Blend(float amount)
        {
            for (int i = 0; i < bones.Length; ++i)
                bones[i].localRotation = Quaternion.Slerp(bones[i].localRotation, bodies[i].transform.localRotation, amount);
        }

        public void Release()
        {
            if (root) root.SetActive(false);
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root);
        }
    }
}
