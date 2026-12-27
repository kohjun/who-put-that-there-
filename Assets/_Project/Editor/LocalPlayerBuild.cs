using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WhoPutThatThere.EditorTools
{
    public static class LocalPlayerBuild
    {
        [MenuItem("Tools/Who Put That There?/Build Local Player", false, 5)]
        public static void Build() => Create(false);

        internal static string Create(bool runPair)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Play를 중지한 뒤 다시 실행하세요.");

            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            string extension = target switch
            {
                BuildTarget.StandaloneWindows64 => ".exe",
                BuildTarget.StandaloneLinux64 => ".x86_64",
                BuildTarget.StandaloneOSX => ".app",
                _ => throw new InvalidOperationException("File → Build Profiles에서 데스크톱 빌드 대상을 선택하세요.")
            };

            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return null;
            if (runPair)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                if (scene.path != ProjectSetup.ScenePath || UnityEngine.SceneManagement.SceneManager.sceneCount != 1 ||
                    scene.isDirty)
                    throw new InvalidOperationException("Setup Project로 SkyFactory 씬만 열고 변경 사항을 저장한 뒤 실행하세요.");
            }
            ProjectValidator.Check();
            string directory = "Builds/Local_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            if (Directory.Exists(directory)) throw new IOException("이미 같은 출력 폴더가 있습니다.");
            Directory.CreateDirectory(directory);
            string path = directory + "/WhoPutThatThere" + extension;

            // 테스트 창에만 적용한 설정은 빌드가 실패한 경우에도 되돌린다.
            var mode = PlayerSettings.fullScreenMode;
            int width = PlayerSettings.defaultScreenWidth, height = PlayerSettings.defaultScreenHeight;
            bool background = PlayerSettings.runInBackground;
            try
            {
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.defaultScreenWidth = 960;
                PlayerSettings.defaultScreenHeight = 540;
                PlayerSettings.runInBackground = true;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ProjectSetup.ScenePath },
                    locationPathName = path,
                    target = target,
                    extraScriptingDefines = new[] { "WPTT_LOCAL_PLAYER" },
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("로컬 테스트 빌드에 실패했습니다. Console을 확인하세요.");
                Debug.Log("로컬 테스트 플레이어를 생성했습니다. " + path);
                if (!runPair && !Application.isBatchMode) EditorUtility.RevealInFinder(path);
                return Path.GetFullPath(path);
            }
            finally
            {
                PlayerSettings.fullScreenMode = mode;
                PlayerSettings.defaultScreenWidth = width;
                PlayerSettings.defaultScreenHeight = height;
                PlayerSettings.runInBackground = background;
            }
        }
    }
}
