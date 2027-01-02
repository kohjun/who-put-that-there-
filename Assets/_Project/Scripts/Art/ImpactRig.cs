using UnityEngine;

namespace WhoPutThatThere
{
    // 몸통 기준 공간에 충돌체 없는 별도 관절을 둔다. PhysX는 표시용 관절만 풀고
    // 코스·장치·다른 주자와의 충돌은 기존 이동 캡슐만 처리한다.
    internal sealed class ImpactRig
    {
        private readonly GameObject root = new GameObject("ImpactRig");
        private readonly Rigidbody torso;
        private readonly Transform[] bones;
        private readonly Rigidbody[] bodies, parents;
        private readonly Quaternion[] lastHit, locomotion;
        private readonly Vector3[] releaseSpin;
        private float released, planted, lastStun;
        private bool recovering, displayed;
        public bool Active => root && root.activeSelf;
        internal bool Articulated => bodies.Length > 5;
        internal Transform Root => root.transform;

        public ImpactRig(Transform head, Transform armL, Transform armR, Transform legL, Transform legR, WindupRig rig)
        {
            bones = rig ? rig.ImpactBones() : new[] { head, armL, armR, legL, legR };
            bodies = new Rigidbody[bones.Length];
            parents = new Rigidbody[bones.Length];
            lastHit = new Quaternion[bones.Length];
            locomotion = new Quaternion[bones.Length];
            releaseSpin = new Vector3[bones.Length];
            torso = NewBody("Anchor");
            torso.isKinematic = true;
            torso.interpolation = RigidbodyInterpolation.Interpolate;
            // 머리, 양팔, 양다리, 팔꿈치, 손목, 무릎, 발목 순으로 항상 부모부터 생성한다.
            for (int i = 0; i < bones.Length; i++)
            {
                var body = bodies[i] = NewBody(bones[i].name);
                int parentIndex = System.Array.IndexOf(bones, bones[i].parent, 0, i);
                var parent = parents[i] = parentIndex < 0 ? torso : bodies[parentIndex];
                body.position = parent.position + bones[i].localPosition;
                bool neck = i == 0;
                bool shoulder = i == 1 || i == 2;
                bool elbow = i == 5 || i == 6;
                bool knee = i == 9 || i == 10;
                bool tip = i == 7 || i == 8 || i >= 11;
                body.mass = neck ? 1.25f : tip ? .18f : i >= 5 ? .32f : .5f;
                body.centerOfMass = Vector3.up * (neck ? .09f : tip ? -.06f : i >= 5 ? -.095f : -.13f);
                body.inertiaTensor = Vector3.one * (neck ? .065f : tip ? .003f : i >= 5 ? .006f : .014f);
                body.angularDamping = tip ? 4.2f : 2.4f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.maxAngularVelocity = 14;
                var joint = body.gameObject.AddComponent<CharacterJoint>();
                joint.autoConfigureConnectedAnchor = false;
                joint.connectedBody = parent;
                joint.connectedAnchor = bones[i].localPosition;
                joint.axis = Vector3.right;
                joint.swingAxis = Vector3.forward;
                // 팔꿈치와 무릎은 반대 방향으로 접히고, 측면으로는 거의 꺾이지 않는다.
                float limit = neck ? 21 : shoulder ? 92 : tip ? 30 : 53;
                joint.lowTwistLimit = new SoftJointLimit { limit = elbow ? -85 : knee ? 0 : -limit };
                joint.highTwistLimit = new SoftJointLimit { limit = elbow ? 0 : knee ? 82 : limit };
                joint.swing1Limit = new SoftJointLimit { limit = elbow || knee ? 9 : limit * .75f };
                joint.swing2Limit = new SoftJointLimit { limit = elbow || knee ? 6 : limit * .5f };
                joint.enableProjection = true;
                joint.projectionDistance = .015f;
                joint.projectionAngle = 5f;
            }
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

        public void Begin(Vector3 localImpact) => Begin(localImpact, Quaternion.identity);

        public void Begin(Vector3 localImpact, Quaternion orientation)
        {
            recovering = false;
            lastStun = 1f;
            bool chained = Active;
            root.SetActive(true);
            torso.rotation = orientation;
            Vector3 kick = Vector3.ClampMagnitude(localImpact, 16f);
            var localKick = Quaternion.Inverse(orientation) * kick;
            for (int i = 0; i < bones.Length; ++i)
            {
                var body = bodies[i];
                var parent = parents[i];
                // 충격 첫 프레임부터 관절 중심을 일치시킨다. 연속 피격은 이전 움직임 일부를 이어받는다.
                var followThrough = chained ? body.angularVelocity * .32f : Vector3.zero;
                var offset = parent.rotation * bones[i].localPosition;
                body.position = parent.position + offset;
                body.rotation = parent.rotation * LimitHinge(i, Quaternion.RotateTowards(Quaternion.identity,
                    bones[i].localRotation, i == 0 ? 18 : i >= 5 ? 29 : 48));
                var lever = Quaternion.Inverse(orientation) * (body.rotation * body.centerOfMass);
                var reaction = Swing(i, localKick, lever);
                body.angularVelocity = Vector3.ClampMagnitude(followThrough + orientation * reaction, body.maxAngularVelocity);
                // 중심점 속도를 맞춰 관절이 벌어졌다가 갑자기 당겨지는 현상을 줄인다.
                body.linearVelocity = parent.GetPointVelocity(body.position)
                    + Vector3.Cross(body.angularVelocity, body.rotation * body.centerOfMass);
                body.WakeUp();
            }
        }

        // 밀려나는 방향의 반대쪽이 먼저 충격을 받는다. 손발은 뒤늦게 채찍처럼 따라가고
        // 무거운 머리는 덜 회전한다. 좌우를 뒤집을 때 회전 벡터의 Y와 Z 부호만 바뀐다.
        internal static Vector3 Swing(int bone, Vector3 kick, Vector3 lever)
        {
            var spin = Vector3.Cross(lever, -kick);
            if (bone == 0) return spin * 2.7f;
            float side = bone % 2 == 0 ? 1 : -1;
            float load = 1 - side * Mathf.Clamp(kick.x / 12, -1, 1) * .37f;
            float amount = Mathf.Clamp01(kick.magnitude / 10);
            bool arm = bone == 1 || bone == 2 || (bone >= 5 && bone <= 8);
            bool tip = bone == 7 || bone == 8 || bone >= 11;
            float bend = arm ? -1 : 1;
            var spread = new Vector3(bend * (tip ? 1.3f : 2.4f), side * 1.25f, side * (arm ? 5 : 3));
            if (bone == 5 || bone == 6 || bone == 9 || bone == 10)
                spread = Vector3.right * (bend * 4.2f);
            return (spin * (tip ? 6 : 4) + spread * amount) * load;
        }

        // 외부 프록시의 고정점을 회전시켜 팔꿈치와 무릎이 관성으로 뒤따르게 한다.
        // 다음 PhysX 스텝에서 풀어낸 뼈의 부모 기준 회전만 실제 모델에 넘긴다.
        public void Drive(Quaternion orientation) => torso.MoveRotation(orientation);

        public void Touchdown(float force)
        {
            if (!Active) return;
            var basis = torso.rotation;
            float tilt = Vector3.Dot(basis * Vector3.right, Vector3.up);
            for (int i = 0; i < bodies.Length; ++i)
            {
                var body = bodies[i];
                float side = i == 0 ? 0 : i % 2 == 0 ? 1 : -1;
                bool arm = i == 1 || i == 2 || (i >= 5 && i <= 8);
                var impulse = new Vector3(i == 0 ? 3 : arm ? -6 : 5, 0, side * 4);
                // 몸이 옆으로 기운 채 착지하면 바닥 쪽 팔과 무릎이 먼저 하중을 받는다.
                float load = Mathf.Clamp01(force) * (1 - side * tilt * .48f);
                body.angularVelocity = Vector3.ClampMagnitude(body.angularVelocity * .58f + basis * (load * impulse),
                    body.maxAngularVelocity);
            }
        }

        // 남은 기절 시간으로 복귀 순서를 정한다. 로컬 관절 단위로 섞어 부모 회전을 두 번 적용하지 않는다.
        internal static float ReleaseWeight(int bone, float remaining)
        {
            float seconds = bone == 0 ? .22f : bone < 5 ? .145f : .095f;
            return Mathf.SmoothStep(0, 1, remaining / seconds);
        }

        // 빠른 연쇄 피격과 보간에서 물리 관절 한계를 잠시 넘는 경우가 있다.
        // X축 굽힘과 옆 흔들림을 분리해서 반대로 접힌 팔꿈치나 무릎을 다음 자세로 넘기지 않는다.
        internal static Quaternion LimitHinge(int bone, Quaternion pose)
        {
            if (bone is not (5 or 6 or 9 or 10)) return pose;
            float length = Mathf.Sqrt(pose.w * pose.w + pose.x * pose.x);
            if (length < .00001f) return Quaternion.identity;
            var twist = new Quaternion(pose.x / length, 0, 0, pose.w / length);
            var swing = pose * Quaternion.Inverse(twist);
            float angle = Mathf.DeltaAngle(0, 2 * Mathf.Atan2(twist.x, twist.w) * Mathf.Rad2Deg);
            float flex = bone < 9 ? Mathf.Clamp(angle, -85, 0) : Mathf.Clamp(angle, 0, 82);
            return Quaternion.RotateTowards(Quaternion.identity, swing, 9) * Quaternion.AngleAxis(flex, Vector3.right);
        }

        public void Blend(float amount, float remaining = 1f)
        {
            lastStun = remaining;
            // 물리 프록시는 평평한 계층이다.
            for (int i = 0; i < bones.Length; ++i)
            {
                var local = Quaternion.Inverse(parents[i].transform.rotation) * bodies[i].transform.rotation;
                bones[i].localRotation = LimitHinge(i,
                    Quaternion.Slerp(bones[i].localRotation, local, amount * ReleaseWeight(i, remaining)));
            }
        }

        // 네트워크 스냅샷이 기절 말미를 건너뛰어도 실제로 보이던 마지막 뼈 자세에서 시작한다.
        // 물리 관절은 즉시 끄므로 조작·재피격에 대기 시간이 없다.
        internal void Recover(bool airborne = false)
        {
            // 공중에서 래그돌을 끌 때 손끝이 멈추지 않게 부모와의 상대 각속도만 보존한다.
            // 무릎과 팔꿈치에는 관절 한계를 넘길 수 있는 추가 회전을 넣지 않는다.
            for (int i = 0; i < bones.Length; ++i)
            {
                lastHit[i] = LimitHinge(i, bones[i].localRotation);
                releaseSpin[i] = Vector3.zero;
                if (!airborne || i is 5 or 6 or 9 or 10) continue;
                var parent = parents[i];
                var relative = bodies[i].angularVelocity - parent.angularVelocity;
                float limit = i == 0 ? .5f : i < 5 ? 1f : 1.45f;
                releaseSpin[i] = Quaternion.Inverse(parent.rotation) * Vector3.ClampMagnitude(relative, limit)
                    * ReleaseWeight(i, lastStun);
            }
            Release();
            released = planted = 0;
            recovering = true;
        }

        internal void RestorePose()
        {
            if (!displayed) return;
            for (int i = 0; i < bones.Length; ++i) bones[i].localRotation = locomotion[i];
            displayed = false;
        }

        internal void Settle(float dt, bool grounded = false)
        {
            if (!recovering) return;
            dt = Mathf.Max(0, dt);
            released += dt;
            // 반동이 끝나 바닥을 다시 딛는 동안 무릎과 발목은 더 빨리 지지 자세로 복귀한다.
            // 플랫폼 끝에서 다시 낙하해도 이미 돌려준 관절을 물리 자세로 되감지 않는다.
            if (grounded) planted += dt * .65f;
            if (RunnerMotion.ResidualPose(7, released) == 0)
            {
                recovering = false;
                return;
            }
            for (int i = 0; i < bones.Length; ++i)
            {
                locomotion[i] = bones[i].localRotation;
                bool leg = i is 3 or 4 or >= 9;
                float weight = RunnerMotion.ResidualPose(i, leg ? released + planted : released);
                var carry = lastHit[i];
                var spin = releaseSpin[i];
                if (weight > 0 && spin.sqrMagnitude > .0001f)
                {
                    carry = Quaternion.AngleAxis(released * spin.magnitude * Mathf.Rad2Deg, spin) * carry;
                    if (grounded && leg)
                    {
                        lastHit[i] = carry;
                        releaseSpin[i] = Vector3.zero;
                    }
                }
                bones[i].localRotation = Quaternion.Slerp(locomotion[i], carry, weight);
            }
            displayed = true;
        }

        public void Release()
        {
            recovering = false;
            if (root) root.SetActive(false);
        }

        public void Dispose()
        {
            Release();
            if (root) Object.Destroy(root);
        }
    }
}
