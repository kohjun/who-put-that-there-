using UnityEngine;

namespace WhoPutThatThere
{
    // 두 Blender 외장이 15본을 공유한다. 절약 모드에서는 원래 단일 본 스킨을 유지한다.
    [DisallowMultipleComponent]
    public sealed class WindupRig : MonoBehaviour
    {
        private static readonly int[] Parents = { 0,0,0,0,0,0,0,3,4,7,8,5,6,11,12 };
        [SerializeField] private WindupSkin skin;
        [SerializeField] private Transform[] joints;
        [SerializeField] private Transform leftSole, rightSole;
        [SerializeField] private MeshFilter eyes, hat, patch;
        [SerializeField, Range(0, 70)] private float kneeLift = 48;
        [SerializeField, Range(0, 55)] private float elbowCurl = 34;
        [SerializeField, Range(0, 1.5f)] private float followThrough = 1;

        private static readonly Vector3 EyeOrigin = new Vector3(0, -.0363f, .44814f);
        private Mesh chosenEyes, shownEyes;
        private RobotMood expression;
        private bool checkedVisor, stockVisor;
        private Vector3 visorOffset;
        private float visorRoll;
        private WindupInk ink;

        private void OnEnable() => ink ??= WindupInk.Attach(this);

        private void OnDisable()
        {
            ink?.Dispose();
            ink = null;
        }

        public WindupSkin Skin => skin;
        internal bool HeroGloves => ink != null && ink.HeroGloves;
        internal Transform LeftSole => leftSole;
        internal Transform RightSole => rightSole;
        internal Transform Hand(bool left) => joints[left ? 9 : 10];

        // 몸통과 태엽은 기존 애니메이션을 유지한다. 순서는 모델의 스킨 바인딩과 같다.
        internal Transform[] ImpactBones() => new[]
        {
            joints[1], joints[3], joints[4], joints[5], joints[6],
            joints[7], joints[8], joints[9], joints[10], joints[11], joints[12], joints[13], joints[14]
        };

        public bool Valid()
        {
            if (!skin || !skin.Ready || !eyes || !hat || !patch || !leftSole || !rightSole ||
                joints?.Length != Parents.Length || joints[0] != transform || !GetComponent<LODGroup>()) return false;
            for (int i = 1; i < joints.Length; ++i)
                if (!joints[i] || joints[i].parent != joints[Parents[i]]) return false;
            var renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length != 4) return false;
            foreach (var r in renderers)
            {
                if (!r.sharedMesh || !r.sharedMaterial || r.rootBone != transform) return false;
                var bones = r.bones;
                if (bones.Length != joints.Length) return false;
                for (int i = 0; i < bones.Length; ++i)
                    if (bones[i] != joints[i]) return false;
            }
            return true;
        }

        public static WindupRig Install(RunnerVisual visual, PlayerMotor motor, WindupSkin data)
        {
            if (visual.TryGetComponent<WindupRig>(out var existing)) return existing;
            var rig = visual.gameObject.AddComponent<WindupRig>();
            rig.skin = data;
            var bones = rig.joints = new Transform[Parents.Length];
            bones[0] = visual.transform;
            for (int i = 1; i < bones.Length; i++)
                bones[i] = Joint(bones[Parents[i]], i == 2 ? "WindupKey" : data.joints[i], data.pivots[i] - data.pivots[Parents[i]]);
            rig.leftSole = Sole(bones[13]);
            rig.rightSole = Sole(bones[14]);

            var frame = rig.Skinned(data.frame, data.paint);
            var suit = rig.Skinned(data.suit, data.enamel);
            var far = rig.Skinned(data.frameFar, data.paint);
            var distantSuit = rig.Skinned(data.suitFar, data.enamel);
            var group = visual.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[] {
                new LOD(.115f, new Renderer[] { frame, suit }),
                new LOD(0, new Renderer[] { far, distantSuit })
            });
            group.localReferencePoint = Vector3.zero;
            group.size = 2;
            rig.Part(bones[1], "Visor", data.visor);
            rig.Part(bones[1], "Mark", data.mark);
            rig.eyes = rig.Part(bones[1], "Eyes", data.eyes[0]);
            rig.eyes.transform.localPosition = EyeOrigin;
            rig.hat = rig.Part(bones[1], "Headgear", null);
            rig.patch = rig.Part(bones[0], "Patch", null);
            visual.Configure(motor, bones[1], rig.eyes.transform, bones[2], bones[3], bones[4], bones[5],
                bones[6], new Renderer[] { suit, distantSuit });
            rig.Dress(visual.Outfit);
            // 이전 버전의 인스턴스 업그레이드에서는 OnEnable이 뼈대 생성보다 먼저 호출된다.
            rig.ink ??= WindupInk.Attach(rig);
            return rig;
        }

        // 기존 자동 생성 프리팹은 디스크에 그대로 두고 표준 부품이 모두 일치하는 인스턴스만 전환한다.
        internal static WindupRig Upgrade(RunnerVisual visual, PlayerMotor motor)
        {
            var body = visual.transform;
            if (!Application.isPlaying || body.name != "WindupRunner" || body.GetComponent<LODGroup>() ||
                body.GetComponentInChildren<SkinnedMeshRenderer>(true)) return null;
            var visor = body.Find("Head/Visor");
            if (!visor || !visor.TryGetComponent<MeshFilter>(out var source) || !source.sharedMesh ||
                source.sharedMesh.name != "Sphere" || visor.localScale != new Vector3(.758f,.457f,.275f)) return null;
            foreach (var path in new[] { "Head/Crest", "Head/HardHat", "Indicator", "Overalls", "LeftArm/Mitten",
                                        "RightArm/Mitten", "LeftLeg/Sole", "RightLeg/Sole" })
            {
                var part = body.Find(path);
                if (!part || !part.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh != source.sharedMesh)
                    return null;
            }
            if (body.GetComponentInChildren<Collider>(true)) return null;
            // v0.20 기본형은 외장 34개, 안테나와 기절 장식 10개다.
            var parts = body.GetComponentsInChildren<Renderer>(true);
            if (parts.Length != (body.Find("StunSparks") ? 44 : 34)) return null;
            foreach (var part in parts)
            {
                if (!part.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh ||
                    !(filter.sharedMesh.name is "Sphere" or "Cylinder" or "Cube") ||
                    !part.sharedMaterial) return null;
                var name = part.sharedMaterial.name;
                if (!string.IsNullOrEmpty(name) && !name.StartsWith("Toy_", System.StringComparison.Ordinal))
                    return null;
            }
            var data = Resources.Load<WindupSkin>(WindupSkin.Resource);
            if (!data || !data.Ready) return null;
            var previous = Joint(body, "LegacyModel", Vector3.zero);
            previous.gameObject.SetActive(false);
            for (int i = body.childCount - 2; i >= 0; i--) body.GetChild(i).SetParent(previous, false);
            return Install(visual, motor, data);
        }

        private static Transform Joint(Transform parent, string name, Vector3 offset)
        {
            var t = new GameObject(name).transform;
            t.gameObject.layer = parent.gameObject.layer;
            t.SetParent(parent, false);
            t.localPosition = offset;
            return t;
        }

        private static Transform Sole(Transform boot)
        {
            var sole = Joint(boot, "Sole", new Vector3(0, -.241f, .067f));
            sole.localScale = new Vector3(.29f, .043f, .39f);
            return sole;
        }

        private SkinnedMeshRenderer Skinned(Mesh mesh, Material material)
        {
            var part = Joint(transform, mesh.name, Vector3.zero).gameObject.AddComponent<SkinnedMeshRenderer>();
            part.quality = SkinQuality.Bone1;
            part.bones = joints;
            part.rootBone = transform;
            part.sharedMesh = mesh;
            part.sharedMaterial = material;
            part.localBounds = new Bounds(Vector3.zero, Vector3.one * 3);
            part.skinnedMotionVectors = false;
            return part;
        }

        private MeshFilter Part(Transform parent, string name, Mesh mesh)
        {
            var part = Joint(parent, name, Vector3.zero).gameObject;
            var filter = part.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = skin.paint;
            return filter;
        }

        internal void Dress(byte style)
        {
            if (!checkedVisor)
            {
                var visor = joints[1].Find("Visor");
                stockVisor = visor && visor.TryGetComponent<MeshFilter>(out var mesh) && WindupInk.StockVisor(mesh.sharedMesh, skin)
                    && WindupWardrobe.KnownEyes(skin, eyes.sharedMesh);
                checkedVisor = true;
            }
            if (shownEyes && eyes.sharedMesh != shownEyes) stockVisor = false;
            if (stockVisor)
            {
                chosenEyes = WindupWardrobe.Eyes(skin, RoomOutfit.Eyes(style));
                eyes.sharedMesh = shownEyes = chosenEyes;
                expression = RobotMood.Outfit;
                visorOffset = Vector3.zero;
                visorRoll = 0;
                eyes.transform.localPosition = EyeOrigin;
                eyes.transform.localRotation = Quaternion.identity;
                eyes.transform.localScale = Vector3.one;
            }
            SetPart(hat, WindupWardrobe.Head(skin, RoomOutfit.Head(style)));
            SetPart(patch, WindupWardrobe.Suit(skin, RoomOutfit.Suit(style)));
        }

        // 모자나 작업복을 바꾸지 않고 눈만 교체한다. 플레이 중 별도로 바꾼 눈에는 덮어쓰지 않는다.
        internal bool ShowFace(RobotMood mood, float glance) => ShowFace(mood, glance, 1, default);

        internal bool ShowFace(RobotMood mood, float glance, float opening, in RobotAct act)
        {
            if (!stockVisor) return false;
            if (eyes.sharedMesh != shownEyes)
            {
                stockVisor = false;
                return false;
            }
            if (expression != mood)
            {
                shownEyes = mood == RobotMood.Outfit ? chosenEyes : WindupFace.Get(mood);
                eyes.sharedMesh = shownEyes;
                expression = mood;
            }

            // 시선은 눈꺼풀과 독립적으로 움직인다. 짧은 감정 표현은 평소 깜박임보다 우선한다.
            var visor = eyes.transform;
            var offset = new Vector3(.032f * Mathf.Clamp(glance, -1, 1), .032f * Mathf.Clamp(act.EyeLift, -1, 1), 0);
            if (visorOffset != offset)
            {
                visorOffset = offset;
                visor.localPosition = EyeOrigin + offset;
            }
            if (visorRoll != act.EyeRoll)
            {
                visorRoll = act.EyeRoll;
                visor.localRotation = Quaternion.Euler(0, 0, visorRoll);
            }
            float accent = Mathf.Clamp01(act.EyeBeat);
            float height = mood switch
            {
                RobotMood.Sad => .84f,
                RobotMood.Outfit => opening,
                RobotMood.Squeeze => 1 - .34f * accent,
                _ => 1 + .2f * accent
            };
            visor.localScale = new Vector3(1 + .07f * accent, height, 1);
            return mood != RobotMood.Outfit;
        }

        private static void SetPart(MeshFilter part, Mesh mesh)
        {
            part.sharedMesh = mesh;
            part.gameObject.SetActive(mesh != null);
        }

        internal void Accessory(float lag, float lean)
        {
            if (hat.gameObject.activeSelf)
                hat.transform.localRotation = Quaternion.Euler(Mathf.Clamp(lag, -10, 10), 0, Mathf.Clamp(lean, -12, 12));
        }

        internal void PreviewLimbs(in RobotAct pose)
        {
            // 받침대의 경사와 회전을 제외한 좌표로 접지를 계산한다. 시상식에서 한 번에
            // 다른 시각으로 건너뛰어도 이전 발 위치나 실제 코스 바닥을 참조하지 않는다.
            var stage = transform.parent ? transform.parent.worldToLocalMatrix : Matrix4x4.identity;
            var axis = Quaternion.Inverse(transform.localRotation) * Vector3.up;
            var localUp = new Vector3(axis.x / transform.localScale.x, axis.y / transform.localScale.y,
                axis.z / transform.localScale.z);
            for (int i = 0; i < 2; i++)
            {
                float knee = Mathf.Max(0, i == 0 ? pose.Step : -pose.Step) * 1.55f;
                joints[7 + i].localRotation = Quaternion.Euler(-8 - pose.Curl, 0, 0);
                joints[9 + i].localRotation = Quaternion.Euler(0, 0, i == 0 ? pose.LeftWrist : pose.Wrist);
                joints[11 + i].localRotation = Quaternion.Euler(knee, 0, 0);
                var hip = joints[5 + i];
                var boot = joints[13 + i];
                var sole = i == 0 ? leftSole : rightSole;
                hip.localPosition = skin.pivots[5 + i] - skin.pivots[0];
                float raised = Mathf.SmoothStep(0, 1, knee / 42);
                var shin = hip.localRotation * joints[11 + i].localRotation;
                var flat = Quaternion.FromToRotation(Vector3.up, Quaternion.Inverse(shin) * localUp);
                boot.localRotation = Quaternion.Slerp(flat, Quaternion.Euler(-.48f * knee, 0, 0), raised);
                var floor = (stage * sole.localToWorldMatrix).GetRow(1);
                float contact = floor.w - .5f * ((Vector3)floor).magnitude;
                float gap = pose.Lift + .001f - contact;
                hip.localPosition += localUp * Mathf.Clamp(gap, -.07f * (1 - raised), .07f);
            }
        }

        internal void ResetPose()
        {
            foreach (var bone in joints)
            {
                bone.localRotation = Quaternion.identity;
                bone.localScale = Vector3.one;
            }
            // 접지 중 복제한 수상식·상점 모델에서도 기계식 고관절의 이동을 되돌린다.
            for (int i = 5; i <= 6; i++) joints[i].localPosition = skin.pivots[i] - skin.pivots[0];
            joints[3].localRotation = Quaternion.Euler(-8, 0, -13);
            joints[4].localRotation = Quaternion.Euler(-8, 0, 13);
            ShowFace(RobotMood.Outfit, 0);
            hat.transform.localRotation = Quaternion.identity;
        }

        internal (float Thigh, float Knee) SupportAngles(float pressure)
        {
            if (pressure <= 0) return default;
            return RunnerMotion.Fold(joints[11].localPosition.magnitude, joints[13].localPosition.magnitude, pressure);
        }

        // 발이 뒤쪽으로 이동하는 반주기에만 체중을 받는다. 착지 직후에는 두 발로 받는다.
        // 원격 주자도 같은 보폭과 이동 경사를 사용하며 별도의 물리 쿼리가 필요 없다.
        internal void SeatBoots(in RunnerMotion motion, float blend)
        {
            float load = Mathf.Clamp01(Mathf.Max(motion.Landing, Mathf.Max(motion.GetUp, motion.Recovery)));
            if (motion.Speed < .05f && load < .01f) return;
            var up = transform.parent.TransformDirection(new Vector3(0, 1, -motion.Grade).normalized);
            for (int i = 0; i < 2; i++)
            {
                var boot = joints[13 + i];
                float weight = motion.Support(i == 0) * Mathf.Clamp01(blend * 2.2f);
                if (weight < .001f) continue;
                var correction = Quaternion.FromToRotation(boot.up, up);
                boot.rotation = Quaternion.Slerp(Quaternion.identity, correction, weight) * boot.rotation;
                boot.localRotation = Quaternion.RotateTowards(Quaternion.identity, boot.localRotation, 54f);
            }
        }

        // 지지하는 발은 경사에 맞추고, 앞으로 넘어오는 발은 무릎부터 접는다.
        internal void Animate(in RunnerMotion motion, float pace, float phase, float swing, float kick,
            float impulse, float twist, float blend, in RobotAct pose, float prepare, float kneeBend)
        {
            float bend = Mathf.Max(motion.Landing, motion.GetUp);
            float load = Mathf.Max(motion.HardLanding, motion.Recovery);
            float flight = Mathf.Cos(phase) * pace;
            bool run = motion.Grounded && !motion.Diving && !motion.Hanging && !motion.Stunned;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1 : -1;
                float lag = followThrough * (impulse + twist * side);
                float knee, elbow, boot;
                if (run)
                {
                    knee = kneeLift * Mathf.Max(0, side * flight) * (1 - kneeBend / 78f) + kneeBend +
                        1.55f * Mathf.Max(0, side * pose.Step);
                    elbow = 9 + elbowCurl * (pace - side * swing) * .5f + 18 * load + 24 * motion.PushUp;
                    boot = Mathf.Clamp(side * kick - knee * .66f - motion.Grade * 21, -31, 28);
                }
                else if (motion.Stunned)
                {
                    knee = 29 + side * twist + 31 * motion.Tuck;
                    elbow = 24 + side * impulse;
                    boot = 12;
                }
                else if (motion.Diving || motion.Hanging)
                {
                    knee = motion.Diving ? 34 - 28 * motion.DiveReach : 37 + side * swing * 9;
                    elbow = motion.Diving ? 23 - 21 * motion.DiveReach : 13;
                    boot = motion.Diving ? 45 - 23 * motion.DiveReach : -20;
                }
                else
                {
                    knee = 17 + motion.Launch * 37 + Mathf.Max(0, side * kick) * .65f;
                    elbow = 13 + 31 * motion.Launch;
                    boot = -knee * .24f + 20 * motion.Launch;
                    knee = Mathf.Lerp(knee, 34f, prepare);
                    elbow = Mathf.Lerp(elbow, 47f, prepare);
                    boot = Mathf.Lerp(boot, -18f, prepare);
                }
                Turn(joints[7 + i], -Mathf.Clamp(elbow + lag + pose.Curl, 0, 82), 0, blend);
                float wrist = i == 0 ? pose.LeftWrist : pose.Wrist;
                // 장갑과 발끝은 팔꿈치와 무릎보다 약간 늦게 회전한다. 별도 시계를 두지
                // 않고 보폭의 사인·코사인을 써서 로컬과 원격의 동작 위상을 맞춘다.
                float drag = run ? side * flight * followThrough * (1 - load) : 0;
                Turn(joints[9 + i], -lag * .8f - 8 * bend - 12 * drag,
                    side * (motion.Turn * 12 + swing * 9 + lag) + wrist, blend);
                Turn(joints[11 + i], Mathf.Clamp(knee - lag * .7f, 0, 79), 0, blend);
                Turn(joints[13 + i], boot + lag * .58f - 8 * Mathf.Max(0, drag), -motion.Slip * 11, blend);
            }
        }

        private static void Turn(Transform joint, float angle, float roll, float blend) =>
            joint.localRotation = Quaternion.Slerp(joint.localRotation, Quaternion.Euler(angle, 0, roll), blend);
    }
}
