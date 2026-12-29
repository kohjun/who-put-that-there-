using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace WhoPutThatThere.EditorTools
{
    // 로컬에서 직접 준비한 Steam 전용 작업 사본만 사용한다. CI와 일반 UGS에는 선택 패키지가 필요 없다.
    public static class SteamSetup
    {
        public const string ConfigPath = "UserSettings/" + SteamParty.IdFile;
        internal const string Define = "WPTT_STEAMWORKS";
        private const string Package = "com.rlabrecque.steamworks.net";
        private const string ExpectedVersion = "2025.165.0";
        private const string License = "Steamworks.NET-LICENSE.txt";

        [MenuItem("Tools/Who Put That There?/Check Steam Setup", false, 8)]
        public static void Check()
        {
            ProjectSetup.RequireEditMode();
            ProjectValidator.Check();
            var package = RequirePackage(out _);
            Debug.Log("Steam 사전 검사 통과 · " + package.displayName + " " + package.version +
                " · Windows x64, UGS, App ID 형식과 배포 파일 원본 확인. Steam 로그인과 소유권, 실제 배포는 별도 확인하세요.");
        }

        private static PackageInfo RequirePackage(out uint appId)
        {
            if (!File.Exists(ConfigPath) || !SteamParty.TryAppId(File.ReadAllText(ConfigPath), out appId))
                throw new InvalidOperationException("본인 게임의 Steam App ID를 " + ConfigPath +
                    "에 숫자 한 줄로 저장하세요. 일반 UGS 테스트에는 필요하지 않습니다.");
            var package = PackageInfo.FindForAssetPath("Packages/" + Package + "/package.json");
            if (package == null || package.name != Package || package.version != ExpectedVersion ||
                !File.Exists(Path.Combine(package.resolvedPath, "LICENSE.md")) ||
                !File.Exists(Path.Combine(package.resolvedPath, "Plugins", "steam_api64.dll")))
                throw new InvalidOperationException("Steamworks.NET " + ExpectedVersion +
                    "의 UPM 패키지, LICENSE.md와 steam_api64.dll을 확인하세요. STEAM_RELEASE.md를 참고하세요.");
            if (!RoomInvite.HasProject(Application.cloudProjectId))
                throw new InvalidOperationException("Project Settings → Services에서 인터넷 방을 위한 Unity 프로젝트를 연결하세요.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 ||
                !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64) ||
                PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone) != ScriptingImplementation.Mono2x)
                throw new InvalidOperationException("Build Profiles에서 Windows x64, Player Settings에서 Mono를 확인하세요.");
            return package;
        }

        internal static bool Enabled => !Application.isBatchMode && File.Exists(ConfigPath);

        internal static void ValidateForPlayer() => RequirePackage(out _);

        internal static void WriteNotices(string output)
        {
            var package = RequirePackage(out uint id);
            string data = Path.Combine(output, "WhoPutThatThere_Data");
            if (!File.Exists(Path.Combine(data, "Managed", "Assembly-CSharp.dll")) ||
                !File.Exists(Path.Combine(data, "Managed", Package + ".dll")) ||
                !File.Exists(Path.Combine(data, "Plugins", "x86_64", "steam_api64.dll")) ||
                File.Exists(Path.Combine(output, "steam_appid.txt")))
                throw new InvalidOperationException("Steam 런타임 파일 또는 개발용 steam_appid.txt 포함 여부를 확인하세요.");
            File.Copy(Path.Combine(package.resolvedPath, "LICENSE.md"), Path.Combine(output, License));
            File.WriteAllText(Path.Combine(output, SteamParty.IdFile), id.ToString(CultureInfo.InvariantCulture));
        }
    }
}
