using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere.EditorTools
{
    public static partial class DevicePrefabBuilder
    {
        private const string Ink = "23345A";
        private const string Cream = "FFF3D6";
        private const string White = "FFFDF3";
        private const string Gold = "FFCA36";
        private const string Orange = "FF843E";
        private const string Red = "F65558";
        private const string Teal = "0CABA7";
        private const string Sky = "89D9FF";
        private const string Blue = "3188D9";

        public static string DefinitionPath(DeviceKind kind) =>
            ProjectSetup.Root + "/ScriptableObjects/Resources/" + DeviceDefinition.ResourceFolder + "/" + kind + ".asset";

        public static string PrefabPath(DeviceKind kind) => ProjectSetup.Root + "/Prefabs/Devices/" + kind + ".prefab";

        [MenuItem("Tools/Who Put That There?/Generate Device Prefabs", false, 6)]
        public static void Generate()
        {
            ProjectSetup.RequireEditMode();
            ProjectSetup.EnsureFolders();
            var allowed = PreviewMaterial("Allowed", new Color(.04f, 1, .37f, .48f));
            var blocked = PreviewMaterial("Blocked", new Color(1, .07f, .12f, .48f));

            for (int i = 0; i < DeviceSpec.Count; i++)
            {
                var kind = (DeviceKind)i;
                var prefab = ProjectSetup.EnsurePrefab(PrefabPath(kind), root => Build(root, kind, allowed, blocked));
                var view = prefab.GetComponent<DeviceView>();
                if (!view) throw new InvalidOperationException("장치 프리팹에 DeviceView가 없습니다. " + PrefabPath(kind));

                // 기존 정의의 사용자가 조정한 수치와 교체한 모델을 보존한다.
                string path = DefinitionPath(kind);
                if (ProjectSetup.Existing<DeviceDefinition>(path)) continue;
                var definition = ScriptableObject.CreateInstance<DeviceDefinition>();
                definition.Spec = DeviceSpec.Default(kind);
                definition.Prefab = view;
                AssetDatabase.CreateAsset(definition, path);
            }
            Debug.Log("장치 프리팹과 설정 에셋을 준비했습니다. 기존 파일은 그대로 유지했습니다.");
        }

        private static Material PreviewMaterial(string name, Color color)
        {
            string path = ProjectSetup.Root + "/Materials/DevicePreview" + name + ".mat";
            var existing = ProjectSetup.Existing<Material>(path);
            if (existing) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) throw new InvalidOperationException("URP Unlit 셰이더를 확인하세요.");

            // Resources의 정의 → 프리팹 → 머티리얼 참조로 플레이어 빌드에도 투명 변형을 포함한다.
            var material = new Material(shader);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1);
            material.SetFloat("_Blend", 0);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Build(GameObject root, DeviceKind kind, Material allowed, Material blocked)
        {
            var model = Group(root.transform, "Body", Vector3.zero);
            var spec = DeviceSpec.Default(kind);
            Transform guide = null;
            DeviceView view;
            switch (kind)
            {
                case DeviceKind.MovingPlatform:
                case DeviceKind.FakeFloor:
                    view = root.AddComponent<PlatformView>();
                    guide = Deck(model, spec, kind == DeviceKind.MovingPlatform);
                    break;
                case DeviceKind.RotatingHammer:
                    var hammer = root.AddComponent<HammerView>();
                    guide = Hammer(hammer, model, spec);
                    view = hammer;
                    break;
                case DeviceKind.TeleportPortal:
                    var portal = root.AddComponent<PortalView>();
                    guide = Portal(portal, model);
                    view = portal;
                    break;
                case DeviceKind.JumpPad:
                    view = root.AddComponent<DeviceView>();
                    guide = Spring(model);
                    break;
                case DeviceKind.IceFloor:
                    view = root.AddComponent<DeviceView>();
                    Ice(model);
                    break;
                case DeviceKind.Fan:
                    var fan = root.AddComponent<FanView>();
                    guide = Fan(fan, model);
                    view = fan;
                    break;
                case DeviceKind.Conveyor:
                    var conveyor = root.AddComponent<ConveyorView>();
                    guide = Conveyor(conveyor, model, spec);
                    view = conveyor;
                    break;
                case DeviceKind.Cannon:
                    var cannon = root.AddComponent<CannonView>();
                    guide = Cannon(cannon, model);
                    view = cannon;
                    break;
                case DeviceKind.Mine:
                    var mine = root.AddComponent<MineView>();
                    guide = Mine(mine, model);
                    view = mine;
                    break;
                case DeviceKind.Turntable:
                    view = root.AddComponent<DeviceView>();
                    guide = Turntable(model, spec);
                    break;
                case DeviceKind.Pendulum:
                    var pendulum = root.AddComponent<PendulumView>();
                    guide = Pendulum(pendulum, model, spec);
                    view = pendulum;
                    break;
                default:
                    view = BuildHazard(root, model, kind, spec, out guide);
                    break;
            }
            var signs = guide ? guide.GetComponentsInChildren<Renderer>() : Array.Empty<Renderer>();
            view.Configure(model, spec, allowed, blocked, signs);
        }

        private static Transform Group(Transform parent, string name, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }

        private static void Chevron(Transform parent, float z, float span, string color)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var wing = Art.Box(parent, "Arrow", new Vector3(side * span * .25f, 0, z),
                    new Vector3(span * .61f, .016f, span * .16f), color);
                wing.transform.localRotation = Quaternion.Euler(0, side * 31, 0);
            }
        }

        private static Transform Deck(Transform model, DeviceSpec spec, bool moving)
        {
            Art.Box(model, "Plate", new Vector3(0, -.075f, 0),
                new Vector3(spec.Width, .15f, spec.Depth), moving ? Teal : Cream);
            Art.Box(model, "Casing", new Vector3(0, -.225f, 0),
                new Vector3(spec.Width - .06f, .15f, spec.Depth - .06f), moving ? Ink : Orange);
            for (int side = -1; side <= 1; side += 2)
            for (int end = -1; end <= 1; end += 2)
                Art.Drum(model, "Rivet", new Vector3(side * .73f, -.06f, end * .73f),
                    new Vector3(.16f, .14f, .16f), moving ? Gold : Orange);

            if (!moving)
            {
                // 경고 전에도 가까이 보면 이음새에서 가짜 바닥을 구별할 수 있다.
                for (int i = 0; i < 3; i++)
                    Art.Box(model, "Seam", new Vector3(.18f, 0, (i - 1) * .58f), new Vector3(.035f, .012f, .64f), Orange)
                        .transform.localRotation = Quaternion.Euler(0, i == 1 ? -23 : 23, 0);
                return null;
            }
            for (int side = -1; side <= 1; side += 2)
                Art.Box(model, "Rail", new Vector3(.73f * side, 0, 0), new Vector3(.11f, .035f, 1.1f), Gold);
            var guide = Group(model, "Travel", new Vector3(0, .012f, 0));
            Chevron(guide, .24f, .92f, White);
            Chevron(guide, -.24f, .92f, White);
            return guide;
        }

        private static Transform Hammer(HammerView view, Transform model, DeviceSpec spec)
        {
            Art.Drum(model, "Base", new Vector3(0, .09f, 0), new Vector3(1.6f, .18f, 1.6f), Ink);
            Art.Drum(model, "Collar", new Vector3(0, .24f, 0), new Vector3(1.26f, .22f, 1.26f), Gold);
            Art.Drum(model, "Axle", new Vector3(0, .65f, 0), new Vector3(.62f, .72f, .62f), Red);
            Art.Ball(model, "Cap", new Vector3(0, 1, 0), new Vector3(.64f, .33f, .64f), Gold);

            var arm = Group(view.transform, "Arm", new Vector3(0, .85f, 0));
            Art.Box(arm, "Handle", Vector3.forward * .5f, new Vector3(.26f, .26f, 1), Ink);
            for (int i = 0; i < 3; i++)
                Art.Box(arm, "Stripe", Vector3.forward * (.29f + .17f * i), new Vector3(.28f, .28f, .08f), Gold);
            arm.localScale = new Vector3(1, 1, spec.ArmLength);

            var head = Group(view.transform, "Mallet", arm.localPosition + Vector3.forward * spec.ArmLength);
            Art.Drum(head, "Core", Vector3.zero, new Vector3(.74f, .78f, .74f), Red)
                .transform.localRotation = Quaternion.Euler(0, 0, 90);
            for (int side = -1; side <= 1; side += 2)
                Art.Drum(head, "Bumper", Vector3.right * (side * .37f), new Vector3(.84f, .16f, .84f), Gold)
                    .transform.localRotation = Quaternion.Euler(0, 0, 90);
            var guide = Group(head, "Spin", new Vector3(0, .38f, 0));
            guide.localRotation = Quaternion.Euler(0, 90, 0);
            Chevron(guide, 0, .47f, White);
            view.ConfigureArm(arm, head, guide);
            return guide;
        }

        private static Transform Portal(PortalView view, Transform model)
        {
            var bands = new List<Renderer>();
            Art.Drum(model, "Socket", new Vector3(0, .03f, 0), new Vector3(1.8f, .06f, 1.8f), Ink);
            bands.Add(Art.Drum(model, "Link", new Vector3(0, .06f, 0), new Vector3(1.56f, .02f, 1.56f), Teal)
                .GetComponent<Renderer>());
            Art.Drum(model, "Hub", new Vector3(0, .068f, 0), new Vector3(1.28f, .02f, 1.28f), Ink);

            // 타원형 고리를 짧은 부품으로 나눠 색상 띠와 금속 고정구를 번갈아 배치한다.
            const int segments = 16;
            Vector3 Point(float angle) => new Vector3(.77f * Mathf.Cos(angle), 1.08f + Mathf.Sin(angle), 0);
            for (int i = 0; i < segments; i++)
            {
                Vector3 a = Point(2 * Mathf.PI * i / segments);
                Vector3 b = Point(2 * Mathf.PI * (i + 1) / segments);
                Vector3 edge = b - a;
                bool cuff = i % 4 == 0;
                var band = Art.Box(model, "Band", (a + b) * .5f,
                    new Vector3(edge.magnitude + .05f, cuff ? .23f : .18f, cuff ? .3f : .24f), cuff ? Gold : Teal);
                band.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(edge.y, edge.x) * Mathf.Rad2Deg);
                if (!cuff) bands.Add(band.GetComponent<Renderer>());
            }
            var guide = Group(model, "GateDirection", new Vector3(0, .09f, -.49f));
            Chevron(guide, 0, .6f, White);
            view.ConfigureRing(bands.ToArray(), guide);
            return guide;
        }

        private static Transform Spring(Transform model)
        {
            Art.Drum(model, "Base", new Vector3(0, .016f, 0), new Vector3(1.8f, .032f, 1.8f), Ink);
            Art.Drum(model, "Rim", new Vector3(0, .035f, 0), new Vector3(1.62f, .04f, 1.62f), Orange);
            Art.Drum(model, "Button", new Vector3(0, .055f, 0), new Vector3(1.35f, .04f, 1.35f), Gold);
            var guide = Group(model, "Launch", new Vector3(0, .085f, 0));
            Chevron(guide, -.23f, .84f, Ink);
            Chevron(guide, .23f, .84f, Ink);
            return guide;
        }

        private static void Ice(Transform model)
        {
            Art.Box(model, "Rim", new Vector3(0, .017f, 0), new Vector3(1.8f, .034f, 1.8f), Blue);
            Art.Box(model, "Frost", new Vector3(0, .046f, 0), new Vector3(1.7f, .03f, 1.7f), Sky);
            for (int i = 0; i < 6; i++)
            {
                var spoke = Group(model, "Crystal", new Vector3(0, .064f, 0));
                spoke.localRotation = Quaternion.Euler(0, i * 60, 0);
                Art.Box(spoke, "Ray", new Vector3(0, 0, .34f), new Vector3(.076f, .012f, .68f), White);
                Chevron(spoke, .43f, .33f, White);
            }
        }
    }
}
