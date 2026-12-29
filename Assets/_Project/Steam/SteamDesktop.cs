#if WPTT_STEAMWORKS && UNITY_STANDALONE_WIN && !UNITY_EDITOR && !WPTT_LOCAL_PLAYER
using System;
using System.IO;
using Steamworks;
using UnityEngine;

namespace WhoPutThatThere
{
    // 선택 패키지를 참조할 수 있는 Assembly-CSharp 전용 어댑터다. 일반 UGS·로컬 플레이어에는 포함하지 않는다.
    public sealed class SteamDesktop : MonoBehaviour, ISteamLobby
    {
        private SoloTrial trial;
        private LocalMultiplayer menu;
        private SteamParty party;
        private Callback<GameLobbyJoinRequested_t> invitation;
        private CallResult<LobbyCreated_t> creating;
        private CallResult<LobbyEnter_t> entering;
        private bool initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Attach()
        {
            var trial = UnityEngine.Object.FindFirstObjectByType<SoloTrial>();
            if (!trial || trial.GetComponent<SteamDesktop>()) return;
            trial.gameObject.AddComponent<SteamDesktop>().Open(trial);
        }

        private void Open(SoloTrial owner)
        {
            trial = owner;
            try
            {
                string path = Path.Combine(Application.dataPath, "..", SteamParty.IdFile);
                if (!File.Exists(path) || !SteamParty.TryAppId(File.ReadAllText(path), out uint expected) ||
                    !Packsize.Test() || !SteamAPI.Init()) { Unavailable(); return; }
                initialized = true;
                if (SteamUtils.GetAppID().m_AppId != expected) { Unavailable(); return; }

                creating = CallResult<LobbyCreated_t>.Create();
                entering = CallResult<LobbyEnter_t>.Create();
                party = new SteamParty(this);
                invitation = Callback<GameLobbyJoinRequested_t>.Create(message => Offer(message.m_steamIDLobby));
                trial.Steam = party;
                if (SteamParty.TryLaunch(Environment.GetCommandLineArgs(), out ulong lobby))
                    Offer(new CSteamID(lobby));
            }
            catch (Exception) { Unavailable(); }
        }

        private void Offer(CSteamID lobby)
        {
            if (lobby.IsValid() && lobby.IsLobby()) party.Offer(lobby.m_SteamID, Time.realtimeSinceStartupAsDouble);
        }

        private void Update()
        {
            try
            {
                if (!trial) { Close(); return; }
                if (!menu && !trial.enabled) menu = trial.GetComponent<LocalMultiplayer>();
                var room = menu && menu.isActiveAndEnabled ? menu.Room : null;
                string code = party.Poll(room, Time.realtimeSinceStartupAsDouble);
                if (code != null && menu) menu.PresentInvite(code);
                SteamAPI.RunCallbacks();
            }
            catch (Exception) { Unavailable(); }
        }

        public bool OverlayEnabled => SteamUtils.IsOverlayEnabled();
        public void CreatePrivate(Action<ulong> done)
        {
            if (creating.IsActive()) { done(0); return; }
            var request = SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePrivate, RoomSession.Capacity);
            creating.Set(request, (reply, failed) =>
                done(!failed && reply.m_eResult == EResult.k_EResultOK ? reply.m_ulSteamIDLobby : 0));
            if (!creating.IsActive()) done(0);
        }

        public void Join(ulong lobby, Action<ulong> done)
        {
            if (entering.IsActive()) { done(0); return; }
            entering.Set(SteamMatchmaking.JoinLobby(new CSteamID(lobby)), (reply, failed) =>
                done(!failed && reply.m_EChatRoomEnterResponse == (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess
                    ? reply.m_ulSteamIDLobby : 0));
            if (!entering.IsActive()) done(0);
        }

        public void SetMemberCode(ulong lobby, string code) =>
            SteamMatchmaking.SetLobbyMemberData(new CSteamID(lobby), SteamParty.DataKey, code);

        public string OwnerCode(ulong lobby)
        {
            var id = new CSteamID(lobby);
            var owner = SteamMatchmaking.GetLobbyOwner(id);
            if (!owner.IsValid() || owner == SteamUser.GetSteamID()) return null;
            return SteamMatchmaking.GetLobbyMemberData(id, owner, SteamParty.DataKey);
        }

        public void ShowFriends(ulong lobby) => SteamFriends.ActivateGameOverlayInviteDialog(new CSteamID(lobby));
        public void Leave(ulong lobby) => SteamMatchmaking.LeaveLobby(new CSteamID(lobby));

        private void Unavailable()
        {
            Debug.LogWarning("Steam 초대를 사용할 수 없습니다. 인터넷 방은 참가 코드로 이용하세요.");
            Close();
        }

        private void OnDestroy() => Close();
        private void Close()
        {
            enabled = false;
            if (!initialized) return;
            initialized = false;
            if (trial) trial.Steam = null;
            try
            {
                invitation?.Dispose();
                creating?.Dispose();
                entering?.Dispose();
                party?.Dispose();
            }
            finally { SteamAPI.Shutdown(); }
        }
    }
}
#endif
