using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace WhoPutThatThere.EditorTools
{
    public static class ProjectValidator
    {
        public static void Check()
        {
            CheckSettings();
            const string factory = ProjectSetup.Root + "/Art/Resources/Factory/";
            ProjectSetup.Required<Shader>(factory + "FactorySky.shader");
            ProjectSetup.Required<Texture2D>(factory + "spacebits_texture.png");
            foreach (var part in new[] { "basemodule_A", "cargo_A_stacked", "tunnel_straight_A", "windturbine_tall" })
            {
                var model = ProjectSetup.Required<GameObject>(factory + part + ".fbx");
                Require(model.GetComponentInChildren<MeshRenderer>(true) && !model.GetComponentInChildren<Collider>(true) &&
                    !model.GetComponentInChildren<Rigidbody>(true), part + " 배경 모델의 메시와 충돌체 설정을 확인하세요.");
            }
            WindupBaker.Check(ProjectSetup.Required<WindupSkin>(WindupBaker.Output));
            var icons = ProjectSetup.Required<Texture2D>(ProjectSetup.IconPath);
            Require(icons.width == 960 && icons.height == 960,
                "장치 아이콘 이미지의 원본 해상도(960×960)와 NPOT 설정(None)을 확인하세요.");
            var rules = ProjectSetup.Required<MatchSettings>(ProjectSetup.MatchPath).Scores;
            Require(rules != null && rules.CreditSeconds >= 0 && rules.CreditSeconds <= RoomSession.RaceDuration &&
                rules.TrapCap >= 0 && rules.Hit >= 0 && rules.Hit <= ushort.MaxValue &&
                rules.HitKindCap >= 0 && rules.HitKindCap <= ushort.MaxValue &&
                rules.HitCap >= 0 && rules.HitCap <= ushort.MaxValue && rules.Combo >= 0 && rules.Combo <= ushort.MaxValue,
                "점수 설정의 귀속 시간과 함정 상한, 타격 점수·전체 상한·종류 상한(0~65535)을 확인하세요.");
            for (int i = 0; i < DeviceSpec.Count; ++i)
            {
                var kind = (DeviceKind)i;
                string path = DevicePrefabBuilder.DefinitionPath(kind);
                var asset = ProjectSetup.Required<DeviceDefinition>(path);
                Require(asset.Prefab && PrefabUtility.IsPartOfPrefabAsset(asset.Prefab), path + "의 Prefab 연결을 확인하세요.");
                Require(asset.Spec.Valid(kind), path + "의 Spec 수치를 확인하세요.");
                CheckDevice(kind, asset.Prefab);
            }
            CheckPrefabs(ProjectSetup.Required<GameObject>(ProjectSetup.PlayerPath),
                ProjectSetup.Required<GameObject>(ProjectSetup.MapPath));
            ProjectSetup.Required<SceneAsset>(ProjectSetup.ScenePath);
            var scene = SceneManager.GetSceneByPath(ProjectSetup.ScenePath);
            bool openedForCheck = !scene.isLoaded;
            if (openedForCheck) scene = EditorSceneManager.OpenPreviewScene(ProjectSetup.ScenePath);
            try { CheckScene(scene); }
            finally
            {
                if (openedForCheck) EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        public static void CheckDevice(DeviceKind kind, DeviceView view)
        {
            Require(view, kind + " 프리팹에 DeviceView가 없습니다.");
            string issue = kind + " 프리팹을 확인하세요. " + AssetDatabase.GetAssetPath(view) + " ";
            Require(view.transform.parent == null && view.gameObject.activeSelf, issue + "루트");
            // 발판 충돌체는 PlatformView가 확정 후에만 만든다. 원본에 있으면 미리보기도 광선과 충돌한다.
            Require(!view.GetComponentInChildren<Collider>(true), issue + "Collider");
            foreach (var component in view.GetComponentsInChildren<Component>(true))
                Require(component, issue + "스크립트 누락");
            var renderers = view.GetComponentsInChildren<Renderer>(true);
            Require(renderers.Length > 0 && renderers.All(r => r.sharedMaterial && r.sharedMaterial.shader),
                issue + "머티리얼");
            using var serialized = new SerializedObject(view);
            void Part(string field)
            {
                var part = serialized.FindProperty(field)?.objectReferenceValue as Transform;
                Require(part && part != view.transform && part.IsChildOf(view.transform), issue + field);
            }
            void Renderers(string field, bool required)
            {
                var parts = serialized.FindProperty(field);
                Require(parts != null && (!required || parts.arraySize > 0), issue + field);
                for (int i = 0; i < parts.arraySize; ++i)
                {
                    var part = parts.GetArrayElementAtIndex(i).objectReferenceValue as Renderer;
                    Require(part && part.transform.IsChildOf(view.transform), issue + field + "[" + i + "]");
                }
            }
            Part("model");
            Renderers("markings", false);
            foreach (string field in new[] { "allowedPreview", "blockedPreview" })
            {
                var material = serialized.FindProperty(field)?.objectReferenceValue as Material;
                Require(material && material.shader, issue + field);
            }
            // 컨베이어의 표시 길이도 이 직렬화된 기준 크기를 사용한다.
            Vector2 size = serialized.FindProperty("originalSize")?.vector2Value ?? Vector2.zero;
            Require(size.x > 0 && size.y > 0, issue + "기준 크기");
            switch (kind)
            {
                case DeviceKind.MovingPlatform:
                case DeviceKind.BlinkPlatform:
                case DeviceKind.FakeFloor:
                    Require(view is PlatformView, issue + nameof(PlatformView));
                    break;
                case DeviceKind.RotatingHammer:
                    Require(view is HammerView, issue + nameof(HammerView));
                    Part("arm");
                    Part("head");
                    Part("direction");
                    break;
                case DeviceKind.TeleportPortal:
                    Require(view is PortalView, issue + nameof(PortalView));
                    Part("direction");
                    Renderers("ring", true);
                    break;
                case DeviceKind.Fan:
                    Require(view is FanView, issue + nameof(FanView));
                    Part("blades");
                    break;
                case DeviceKind.Conveyor:
                    Require(view is ConveyorView, issue + nameof(ConveyorView));
                    Part("chevrons");
                    break;
                case DeviceKind.Cannon:
                    Require(view is CannonView, issue + nameof(CannonView));
                    Part("projectile");
                    break;
                case DeviceKind.Mine:
                    Require(view is MineView, issue + nameof(MineView));
                    Part("button");
                    Part("burst");
                    break;
                case DeviceKind.Pendulum:
                    Require(view is PendulumView, issue + nameof(PendulumView));
                    Part("pivot");
                    Part("weight");
                    Part("cable");
                    Part("post");
                    break;
                case DeviceKind.Punch:
                case DeviceKind.Crusher:
                case DeviceKind.ElectricFloor:
                case DeviceKind.Laser:
                case DeviceKind.BlackHole:
                    Require(view is FactoryView && serialized.FindProperty("machine")?.intValue == (int)kind,
                        issue + nameof(FactoryView));
                    Part("actuator");
                    break;
                case DeviceKind.SpeedPad:
                case DeviceKind.Banana:
                case DeviceKind.Lava:
                case DeviceKind.Saw:
                case DeviceKind.StickyFloor:
                case DeviceKind.Bumper:
                case DeviceKind.MovingWall:
                case DeviceKind.JumpPad:
                case DeviceKind.IceFloor:
                case DeviceKind.Turntable:
                    Require(!(view is PlatformView || view is HammerView || view is PortalView || view is FanView ||
                              view is ConveyorView || view is CannonView || view is MineView || view is PendulumView ||
                              view is FactoryView),
                        issue + nameof(DeviceView));
                    break;
            }
        }

        public static void CheckPipeline(RenderPipelineAsset pipeline)
        {
            Require(pipeline && pipeline is UniversalRenderPipelineAsset, "현재 품질 단계에서 URP가 활성화되지 않았습니다.");
            // GetRenderer는 렌더러를 실제로 생성한다. URP 17의 저장된 기본 인덱스와 참조만 읽는다.
            using var asset = new SerializedObject(pipeline);
            var renderers = asset.FindProperty("m_RendererDataList");
            int index = asset.FindProperty("m_DefaultRendererIndex")?.intValue ?? -1;
            Require(renderers != null && index >= 0 && index < renderers.arraySize &&
                    renderers.GetArrayElementAtIndex(index).objectReferenceValue is ScriptableRendererData renderer && renderer,
                "URP의 기본 렌더러를 확인하세요. " + AssetDatabase.GetAssetPath(pipeline) + " Renderer List[" + index + "]");
        }

        private static void CheckSettings()
        {
            Require(PlayerSettings.productName == "Who Put That There?", "Product Name을 확인하세요.");
            CheckPipeline(GraphicsSettings.currentRenderPipeline);
            Require(EditorBuildSettings.scenes.Count(s => s.enabled && s.path == ProjectSetup.ScenePath) == 1,
                "빌드 씬 목록에서 SkyFactory를 확인하세요.");
            var font = ProjectSetup.Required<Font>(ProjectSetup.FontPath);
            const string trialLabels = TrialText.Title + TrialText.Course + TrialText.Motto + TrialText.Finish +
                TrialText.Back + TrialText.Hanging + TrialText.Falls + TrialText.PersonalBest + TrialText.NoRecord +
                TrialText.Best + "0123456789%:." + "도움말 이동 시점 점프 달리기 다이빙 재시작 메뉴 멀티플레이";
            foreach (char c in trialLabels)
                Require(char.IsWhiteSpace(c) || font.HasCharacter(c), "폰트에 글자가 없습니다. " + c);
#if !ENABLE_LEGACY_INPUT_MANAGER
            throw new InvalidOperationException("Player Settings의 Active Input Handling을 Input Manager (Old) 또는 Both로 바꾸고 재시작하세요.");
#endif
        }

        internal static void CheckPrefabs(GameObject runner, GameObject map)
        {
            var motor = runner.GetComponent<PlayerMotor>();
            Require(runner.activeSelf && motor && motor.enabled,
                ProjectSetup.PlayerPath + "의 루트 PlayerMotor를 확인하세요.");
            Require(!runner.GetComponentInChildren<LocalPlayerInput>(true),
                ProjectSetup.PlayerPath + "에서 LocalPlayerInput은 씬 인스턴스에만 추가하세요.");
            CheckRunner(motor, ProjectSetup.PlayerPath);
            CheckCourse(map.GetComponent<RaceCourse>(), ProjectSetup.MapPath);
        }

        private static void CheckCourse(RaceCourse course, string path)
        {
            Require(course && course.enabled && course.gameObject.activeSelf, path + "의 RaceCourse를 확인하세요.");
            Require(course.Spawn && course.Goal && course.Goal.isTrigger && course.Goal.enabled,
                path + "의 RaceCourse.spawn 및 goal 트리거를 확인하세요.");
            var center = course.Goal.transform.TransformPoint(course.Goal.center);
            Require(course.FallY < course.Spawn.position.y && !course.ContainsGoal(course.Spawn.position) &&
                    course.Progress(center) > .999f, path + "의 출발점과 결승점 위치, 추락 높이를 확인하세요.");
        }

        private static void CheckRunner(PlayerMotor motor, string path)
        {
            var controller = motor.GetComponent<CharacterController>();
            var visual = motor.GetComponentInChildren<RunnerVisual>(true);
            Require(controller && controller.enabled && motor.gameObject.layer == 2,
                path + "의 CharacterController와 캐릭터 레이어를 확인하세요.");
            Require(visual && visual.enabled && visual.gameObject.activeSelf &&
                (EditorUtility.IsPersistent(visual) || visual.gameObject.activeInHierarchy), path + "의 RunnerVisual을 확인하세요.");
            CheckVisual(motor, visual);
        }

        public static void CheckScene(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            T Single<T>() where T : Behaviour
            {
                var matches = roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
                Require(matches.Length == 1 && matches[0].enabled && matches[0].gameObject.activeInHierarchy,
                    scene.path + "에 활성화된 " + typeof(T).Name + " 컴포넌트가 하나 필요합니다.");
                return matches[0];
            }

            var course = Single<RaceCourse>();
            var motor = Single<PlayerMotor>();
            var view = Single<RaceCamera>();
            var input = Single<LocalPlayerInput>();
            var session = Single<SoloTrial>();
            var hud = Single<TrialHud>();
            CheckCourse(course, scene.path);
            CheckRunner(motor, scene.path);
            Require(view.TryGetComponent<Camera>(out var lens) && lens.enabled && view.CompareTag("MainCamera"),
                scene.path + "의 메인 Camera를 확인하세요.");
            Single<AudioListener>();
            // LocalMultiplayer.Open은 SoloTrial 오브젝트에서 HUD를 찾는다.
            Require(hud.gameObject == session.gameObject, scene.path + "의 TrialHud와 SoloTrial을 같은 오브젝트에 두세요.");
            Require(motor.gameObject == input.gameObject && session.Runner == motor && session.Course == course,
                "로컬 입력과 연습 모드 연결을 확인하세요.");

            // 씬 파일로 직렬화된 필드까지 검사한다. 특히 프리팹 인스턴스의 추가 컴포넌트를 확인한다.
            CheckLink(view, "target", motor.transform);
            CheckLink(input, "motor", motor);
            CheckLink(input, "view", view);
            CheckLink(session, "view", view);
            CheckLink(session, "controls", input);
            CheckLink(hud, "trial", session);
            CheckLink(hud, "font", ProjectSetup.Required<Font>(ProjectSetup.FontPath));
            foreach (var root in roots)
            {
                foreach (var component in root.GetComponentsInChildren<Component>(true))
                    Require(component != null, "스크립트가 누락되었습니다. " + root.name);
                foreach (var mesh in root.GetComponentsInChildren<MeshRenderer>(true))
                    Require(mesh.sharedMaterial && mesh.sharedMaterial.shader &&
                            mesh.sharedMaterial.shader.name == "Universal Render Pipeline/Lit",
                        "URP 머티리얼을 확인하세요. " + mesh.name);
            }
        }

        private static void CheckVisual(PlayerMotor motor, RunnerVisual visual)
        {
            CheckLink(visual, "motor", motor);
            if (visual.TryGetComponent<WindupRig>(out var rig))
                Require(rig.Valid(), "태엽 로봇의 관절 및 근거리·원거리 메시를 확인하세요.");
            using var data = new SerializedObject(visual);
            // 물리 관절과 색상 패널은 각 로봇의 자식만 참조해야 한다.
            foreach (var field in new[] { "head", "eyes", "key", "leftArm", "rightArm", "leftLeg", "rightLeg" })
            {
                var bone = data.FindProperty(field)?.objectReferenceValue as Transform;
                Require(bone && bone.IsChildOf(visual.transform), "로봇 모델의 참조를 확인하세요. " + field);
            }
            var panels = data.FindProperty("suitPanels");
            Require(panels != null && panels.arraySize > 0, "로봇 색상 패널이 없습니다.");
            for (int i = 0; i < panels.arraySize; i++)
            {
                var panel = panels.GetArrayElementAtIndex(i).objectReferenceValue as Renderer;
                Require(panel && panel.transform.IsChildOf(visual.transform), "로봇 색상 패널을 확인하세요. " + i);
            }
        }

        private static void CheckLink(Component source, string field, UnityEngine.Object expected)
        {
            using var data = new SerializedObject(source);
            Require(data.FindProperty(field)?.objectReferenceValue == expected,
                source.name + "의 참조를 확인하세요. " + field);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
