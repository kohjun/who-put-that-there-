using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace WhoPutThatThere.EditorTools
{
    public static class ProjectSetup
    {
        public const string Root = "Assets/_Project";
        public const string ScenePath = Root + "/Scenes/SkyFactory.unity";
        public const string PlayerPath = Root + "/Prefabs/Characters/WhoPutThatThereRunner.prefab";
        public const string MapPath = Root + "/Prefabs/Environment/SkyFactory.prefab";
        public const string MatchPath = Root + "/ScriptableObjects/Resources/MatchSettings.asset";
        public const string IconPath = Root + "/Art/Resources/UI/DeviceIcons.png";
        public const string FontPath = Root + "/Art/Fonts/Pretendard-Bold.ttf";
        private const string PipelinePath = Root + "/Settings/WhoPutThatThereURP.asset";
        private const string RendererPath = Root + "/Settings/WhoPutThatThereRenderer.asset";
        private const string Menu = "Tools/Who Put That There?/";
        private const string Product = "Who Put That There?";

        [MenuItem(Menu + "Setup Project", false, 1)]
        public static void Setup()
        {
            if (!MayOpenScene()) return;
            EnsureFolders();
            var font = Required<Font>(FontPath);
            EnsurePipeline();
            SurfaceVariants.Prepare();
            WindupBaker.Ensure();
            PlayerSettings.productName = Product;

            // 기존 에셋을 다시 쓰지 않는다. 생성 중인 프리팹은 임시 씬 안에만 둔다.
            var runner = EnsurePrefab(PlayerPath, BuildPlayer);
            var map = EnsurePrefab(MapPath, BuildMap);
            // 씬을 교체하기 전에 기존 프리팹의 루트와 출발점 연결부터 확인한다.
            ProjectValidator.CheckPrefabs(runner, map);
            DevicePrefabBuilder.Generate();
            if (!Existing<MatchSettings>(MatchPath))
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MatchSettings>(), MatchPath);
            if (Existing<SceneAsset>(ScenePath))
                OpenExisting();
            else
                CreateTrialScene(font);

            RegisterScene();
            Validate();
        }

        [MenuItem(Menu + "Generate Test Map", false, 2)]
        public static void GenerateMap()
        {
            RequireEditMode();
            EnsureFolders();
            Selection.activeObject = EnsurePrefab(MapPath, BuildMap);
            Debug.Log("Sky Factory 맵 프리팹을 선택했습니다. 기존 프리팹은 보존됩니다.");
        }

        [MenuItem(Menu + "Open Test Scene", false, 3)]
        public static void OpenScene()
        {
            if (!MayOpenScene()) return;
            Required<SceneAsset>(ScenePath);
            OpenExisting();
        }

        [MenuItem(Menu + "Validate Project", false, 4)]
        public static void Validate()
        {
            RequireEditMode();
            ProjectValidator.Check();
            Debug.Log("Who Put That There? | Sky Factory 설정 검사 통과. Play로 연습을 시작하세요.");
        }

        internal static void RequireEditMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Play를 중지한 뒤 다시 실행하세요.");
        }

        private static bool MayOpenScene()
        {
            RequireEditMode();
            return EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        private static void OpenExisting()
        {
            if (SceneManager.GetActiveScene().path != ScenePath || SceneManager.sceneCount != 1)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        internal static void EnsureFolders()
        {
            string[] folders = {
                "Art/Fonts", "Animations", "Audio", "Materials", "Models", "Prefabs/Characters",
                "Prefabs/Devices", "Prefabs/Environment", "Prefabs/Network", "Prefabs/UI", "Scenes",
                "Scripts/Art", "Scripts/Core", "Scripts/Player", "Scripts/Camera", "Scripts/Network",
                "Scripts/Devices", "Scripts/Building", "Scripts/GameModes", "Scripts/Scoring",
                "Scripts/UI", "Scripts/Data", "Scripts/Utilities", "ScriptableObjects/Resources/Devices", "Settings",
                "Editor", "Tests/Editor", "Tests/PlayMode"
            };
            foreach (string folder in folders)
            {
                string parent = "Assets";
                foreach (string segment in ("_Project/" + folder).Split('/'))
                {
                    string path = parent + "/" + segment;
                    if (!AssetDatabase.IsValidFolder(path))
                        AssetDatabase.CreateFolder(parent, segment);
                    parent = path;
                }
            }
        }

        internal static T Existing<T>(string path) where T : Object
        {
            T value = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!value && File.Exists(path))
                throw new InvalidOperationException("기존 파일을 덮어쓸 수 없습니다. 형식과 임포트 상태를 확인하세요. " + path);
            return value;
        }

        internal static T Required<T>(string path) where T : Object
        {
            T value = Existing<T>(path);
            if (!value)
                throw new InvalidOperationException("에셋을 찾을 수 없습니다. 패키지 임포트와 Setup Project를 확인하세요. " + path);
            return value;
        }

        private static void EnsurePipeline()
        {
            var active = GraphicsSettings.currentRenderPipeline;
            if (active is UniversalRenderPipelineAsset)
            {
                ProjectValidator.CheckPipeline(active);
                return;
            }
            if (active)
                throw new InvalidOperationException("다른 렌더 파이프라인이 설정되어 있어 자동 교체를 중단했습니다.");

            var pipeline = Existing<UniversalRenderPipelineAsset>(PipelinePath);
            if (!pipeline)
            {
                var renderer = Existing<UniversalRendererData>(RendererPath);
                if (!renderer)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    renderer.postProcessData = Required<PostProcessData>(
                        UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset");
                    AssetDatabase.CreateAsset(renderer, RendererPath);
                    // URP 17의 기본 렌더러 생성 절차처럼 에셋 저장 후 패키지 참조를 채운다.
                    ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
                    AssetDatabase.SaveAssetIfDirty(renderer);
                }
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.shadowDistance = 65;
                pipeline.shadowCascadeCount = 2;
                pipeline.msaaSampleCount = 4;
                // URP 17의 soft shadow setter는 패키지 내부 전용이다.
                using var serialized = new SerializedObject(pipeline);
                var soft = serialized.FindProperty("m_SoftShadowsSupported");
                if (soft != null)
                {
                    soft.boolValue = true;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            ProjectValidator.CheckPipeline(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
        }

        internal static GameObject EnsurePrefab(string path, Action<GameObject> build)
        {
            var existing = Existing<GameObject>(path);
            if (existing) return existing;

            // 최초 실행 시 이름 없는 씬이 열려 있어도 사용자 씬을 저장하거나 교체하지 않는다.
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(Path.GetFileNameWithoutExtension(path));
                SceneManager.MoveGameObjectToScene(root, scene);
                build(root);
                var asset = PrefabUtility.SaveAsPrefabAsset(root, path);
                if (!asset) throw new InvalidOperationException("프리팹 저장 실패 " + path);
                return asset;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void BuildPlayer(GameObject root)
        {
            root.layer = LayerMask.NameToLayer("Ignore Raycast");
            var capsule = root.AddComponent<CharacterController>();
            capsule.height = 1.7f;
            capsule.radius = .38f;
            capsule.center = Vector3.up * .85f;
            capsule.skinWidth = .035f;
            capsule.stepOffset = .4f;
            capsule.slopeLimit = 48;
            capsule.minMoveDistance = 0;
            CharacterBuilder.Build(root.transform, root.AddComponent<PlayerMotor>());
        }

        private static void BuildMap(GameObject root)
        {
            SkyFactoryBuilder.Build(root.transform);
            var spawn = new GameObject("Spawn").transform;
            spawn.SetParent(root.transform, false);
            spawn.localPosition = SkyFactoryBuilder.Spawn;
            var finish = new GameObject("Finish").AddComponent<BoxCollider>();
            finish.transform.SetParent(root.transform, false);
            finish.transform.localPosition = SkyFactoryBuilder.Finish;
            finish.size = SkyFactoryBuilder.FinishSize;
            finish.center = Vector3.up * (finish.size.y * .5f);
            finish.isTrigger = true;
            root.AddComponent<RaceCourse>().Configure(spawn, finish);
        }

        private static void CreateTrialScene(Font font)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var map = (GameObject)PrefabUtility.InstantiatePrefab(Required<GameObject>(MapPath));
            var player = (GameObject)PrefabUtility.InstantiatePrefab(Required<GameObject>(PlayerPath));
            var course = map.GetComponent<RaceCourse>();
            var motor = player.GetComponent<PlayerMotor>();
            player.transform.SetPositionAndRotation(course.Spawn.position, course.Spawn.rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);

            var lens = new GameObject("RaceCamera").AddComponent<Camera>();
            lens.tag = "MainCamera";
            lens.fieldOfView = 63;
            lens.nearClipPlane = .06f;
            lens.farClipPlane = 270;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color32(111, 205, 253, 255);
            lens.gameObject.AddComponent<AudioListener>();
            var view = lens.gameObject.AddComponent<RaceCamera>();
            view.Configure(player.transform);
            view.Snap();

            // 프리팹에는 로컬 전용 입력과 카메라 참조를 저장하지 않는다.
            var controls = player.AddComponent<LocalPlayerInput>();
            controls.Configure(motor, view);
            var trial = new GameObject("SoloTrial").AddComponent<SoloTrial>();
            trial.Configure(course, motor, view, controls);
            trial.gameObject.AddComponent<TrialHud>().Configure(trial, font);
            SetLighting(lens.backgroundColor);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Sky Factory 씬 저장에 실패했습니다.");
        }

        private static void SetLighting(Color sky)
        {
            var sun = new GameObject("MorningSun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(48, -36, 0);
            sun.color = new Color32(255, 244, 223, 255);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .66f;
            RenderSettings.sun = sun;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(201, 227, 255, 255);
            RenderSettings.ambientEquatorColor = new Color32(170, 202, 239, 255);
            RenderSettings.ambientGroundColor = new Color32(194, 163, 178, 255);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = sky;
            RenderSettings.fogStartDistance = 45;
            RenderSettings.fogEndDistance = 160;
        }

        private static void RegisterScene()
        {
            var list = EditorBuildSettings.scenes.ToList();
            var existing = list.FirstOrDefault(s => s.path == ScenePath);
            if (existing == null)
                list.Add(new EditorBuildSettingsScene(ScenePath, true));
            else
                existing.enabled = true;
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
