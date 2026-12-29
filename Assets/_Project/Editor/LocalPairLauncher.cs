using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace WhoPutThatThere.EditorTools
{
    [InitializeOnLoad]
    public static class LocalPairLauncher
    {
        // Play 진입 중 도메인을 다시 불러와도 이번에 만든 실행 파일 경로만 한 번 이어받는다.
        private const string Pending = "WhoPutThatThere.PendingLocalPair";
        private const string Mode = "WhoPutThatThere.PendingPairMode";
        private enum PairMode { Local, Devices, Online, Lagged }
        private static double deadline;

        static LocalPairLauncher() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        [MenuItem("Tools/Who Put That There?/Run Local Pair", false, 8)]
        public static void Run() => Launch(PairMode.Local);

        [MenuItem("Tools/Who Put That There?/Run Device Pair", false, 9)]
        public static void RunDevicePair() => Launch(PairMode.Devices);

        [MenuItem("Tools/Who Put That There?/Run Online Pair", false, 10)]
        public static void RunOnlinePair() => Launch(PairMode.Online);

        [MenuItem("Tools/Who Put That There?/Run Online Pair With Lag", false, 12)]
        public static void RunLaggedPair() => Launch(PairMode.Lagged);

        [MenuItem("Tools/Who Put That There?/Check Online Setup", false, 11)]
        public static void CheckOnlineSetup()
        {
            ProjectSetup.RequireEditMode();
            if (!CheckProjectLink()) return;
            ProjectValidator.Check();
            Debug.Log("Unity Cloud 프로젝트 연결과 게임 설정을 확인했습니다. 실제 인증과 Relay 접속은 Run Online Pair에서 인터넷 방 만들기와 코드로 참가를 눌러 확인하세요.");
        }

        // 계정 선택이나 기존 연결을 바꾸지 않는다. 로컬 빌드와 연습에는 이 검사가 필요 없다.
        private static bool CheckProjectLink()
        {
            if (RoomInvite.HasProject(Application.cloudProjectId)) return true;
            const string help = "Edit → Project Settings → Services에서 조직과 프로젝트를 연결한 뒤 다시 실행하세요.";
            if (Application.isBatchMode) throw new InvalidOperationException(help);
            if (EditorUtility.DisplayDialog("Unity Cloud 프로젝트 연결 필요", help, "Services 열기", "닫기"))
                SettingsService.OpenProjectSettings("Project/Services");
            return false;
        }

        private static void Launch(PairMode mode)
        {
            ProjectSetup.RequireEditMode();
            if ((mode == PairMode.Online || mode == PairMode.Lagged) && !CheckProjectLink()) return;
            var target = EditorUserBuildSettings.activeBuildTarget;
            bool native = Application.platform switch
            {
                RuntimePlatform.WindowsEditor => target == BuildTarget.StandaloneWindows64,
                RuntimePlatform.LinuxEditor => target == BuildTarget.StandaloneLinux64,
                RuntimePlatform.OSXEditor => target == BuildTarget.StandaloneOSX,
                _ => false
            };
            if (!native || Application.isBatchMode)
                throw new InvalidOperationException("File → Build Profiles에서 이 PC의 데스크톱 플랫폼으로 전환하세요.");

            string path = LocalPlayerBuild.Create(true);
            if (path == null) return;
            if (target == BuildTarget.StandaloneOSX)
            {
                var binaries = Directory.GetFiles(Path.Combine(path, "Contents", "MacOS"));
                if (binaries.Length != 1) throw new IOException("앱 번들의 게임 실행 파일을 확인하세요.");
                path = binaries[0];
            }
            if (!File.Exists(path)) throw new FileNotFoundException("참가자 빌드가 없습니다.", path);
            SessionState.SetInt(Mode, (int)mode);
            SessionState.SetString(Pending, path);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetString(Pending, "") != "")
            {
                deadline = EditorApplication.timeSinceStartup + 20;
                EditorApplication.update += StartWhenReady;
            }
            else if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
                Clear();
        }

        private static void Clear()
        {
            LocalPair.SimulateRelayLag = false;
            EditorApplication.update -= StartWhenReady;
            SessionState.EraseString(Pending);
            SessionState.EraseInt(Mode);
        }

        private static void StartWhenReady()
        {
            var trial = UnityEngine.Object.FindFirstObjectByType<SoloTrial>();
            if (EditorApplication.isPlaying && (!trial || !trial.didStart) &&
                EditorApplication.timeSinceStartup < deadline) return;
            string path = SessionState.GetString(Pending, "");
            var mode = (PairMode)SessionState.GetInt(Mode, 0);
            Clear();
            if (!EditorApplication.isPlaying || !trial || !trial.didStart || !trial.enabled ||
                trial.gameObject.scene.path != ProjectSetup.ScenePath || !File.Exists(path))
            {
                Debug.LogError("두 창 시험을 시작할 수 없습니다. SkyFactory 씬과 참가자 빌드를 확인하세요.");
                return;
            }

            trial.OpenMultiplayer();
            var host = trial.GetComponent<LocalMultiplayer>();
            string argument;
            bool online = mode == PairMode.Online || mode == PairMode.Lagged;
            if (online)
            {
                // 참가 코드가 프로세스 인자와 Player.log에 남지 않도록 두 창에서 직접 초대한다.
                host.OpenOnlineMenu(true);
                argument = LocalPair.OnlineGuestArgument;
                if (mode == PairMode.Lagged)
                {
                    LocalPair.SimulateRelayLag = true;
                    argument += " " + LocalPair.LagArgument;
                    Debug.Log("Relay 지연 시험 중 · 두 창 각각 송신 100ms, 변동 20ms, 손실 1%. 시험 후 Play와 참가자 창을 종료하세요.");
                }
            }
            else
            {
                host.OpenLocalPair(0, mode == PairMode.Devices);
                if (!host.Room.IsHost)
                {
                    Debug.LogError("로컬 방을 열지 못했습니다. " + host.Message);
                    return;
                }
                argument = $"{LocalPair.JoinArgument} {host.Room.Port}";
            }
            try
            {
                var start = new ProcessStartInfo
                {
                    FileName = path,
                    WorkingDirectory = Path.GetDirectoryName(path),
                    UseShellExecute = false,
                    Arguments = $"{argument} -screen-fullscreen 0 -screen-width 960 -screen-height 540"
                };
                using var client = Process.Start(start);
                if (client == null) throw new InvalidOperationException("참가자 프로세스를 시작하지 못했습니다.");
                Debug.Log(online
                    ? "두 창에서 인터넷 탭을 엽니다. 방장은 인터넷 방 만들기 → 코드 복사, 참가자는 붙여넣기 → 코드로 참가를 선택하세요."
                    : $"로컬 연습 방을 열었습니다. 127.0.0.1  포트 {host.Room.Port}  참가자 PID {client.Id}");
            }
            catch (Exception error)
            {
                LocalPair.SimulateRelayLag = false;
                host.Leave();
                Debug.LogError("참가자 창 실행 실패. Build Local Player로 직접 접속할 수 있습니다. " + error.Message);
            }
        }
    }
}
