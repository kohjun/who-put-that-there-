using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WhoPutThatThere.EditorTools
{
    public static class WindowsBuild
    {
        private const string Version = "0.36.0";

        [MenuItem("Tools/Who Put That There?/Build Windows x64", false, 7)]
        public static void Create()
        {
            ProjectSetup.RequireEditMode();
            const BuildTarget target = BuildTarget.StandaloneWindows64;
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException("Unity Hub에서 Windows Build Support 모듈을 설치하세요.");
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new InvalidOperationException("File → Build Profiles에서 Windows x64로 전환하세요.");
            if (!Application.isBatchMode &&
                !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ProjectValidator.Check();
            bool steam = SteamSetup.Enabled;
            if (steam) SteamSetup.ValidateForPlayer();

            // CI에서만 검사한다. 로컬 에디터의 Services 연결은 수정하지 않는다.
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-wpttVerifyProject") >= 0)
            {
                PlayerSettings.bundleVersion = Version;
                string expected = File.ReadAllText("TestResults/WpttCloudProject.txt").Trim();
                if (expected.Length == 0 ? RoomInvite.HasProject(Application.cloudProjectId)
                    : !RoomInvite.HasProject(expected) ||
                      !string.Equals(expected, Application.cloudProjectId, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Unity가 불러온 Cloud Project ID와 CI의 설정이 다릅니다.");
            }

            // 새 디렉터리에만 기록한다. 배포 설정이나 사용자가 지정한 해상도를 덮어쓰지 않는다.
            string output = "Builds/Windows64_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            if (Directory.Exists(output)) throw new IOException("빌드 출력 경로가 이미 있습니다.");
            Directory.CreateDirectory(output);
            string executable = Path.Combine(output, "WhoPutThatThere.exe");
            string previousVersion = PlayerSettings.bundleVersion;
            BuildReport report;
            try
            {
                if (steam) PlayerSettings.bundleVersion = Version;
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ProjectSetup.ScenePath },
                    target = target,
                    locationPathName = executable,
                    extraScriptingDefines = steam ? new[] { SteamSetup.Define } : Array.Empty<string>(),
                    options = BuildOptions.StrictMode
                });
            }
            finally
            {
                if (steam) PlayerSettings.bundleVersion = previousVersion;
            }
            if (report.summary.result != BuildResult.Succeeded || !File.Exists(executable) ||
                !File.Exists(Path.Combine(output, "UnityPlayer.dll")) ||
                !Directory.Exists(Path.Combine(output, "WhoPutThatThere_Data")))
                throw new InvalidOperationException("Windows 빌드 산출물을 확인하세요. " + output);

            if (steam) SteamSetup.WriteNotices(output);
            if (!RoomInvite.HasProject(Application.cloudProjectId))
                Debug.LogWarning("Unity Cloud 프로젝트가 연결되지 않았습니다. 로컬 방만 테스트할 수 있습니다.");
            Debug.Log("Windows x64 빌드 성공 " + Path.GetFullPath(executable));
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(executable);
        }
    }
}
