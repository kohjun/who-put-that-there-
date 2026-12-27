using UnityEngine;

namespace WhoPutThatThere
{
    // Steamworks의 초대 콜백을 추가할 때도 대기실·인증·경기 상태를 직접 바꾸지 않는다.
    public static class DesktopInvites
    {
        public static bool Copy(RoomSession room)
        {
            if (room == null || room.State != RoomState.Lobby || !room.IsOnline) return false;
            GUIUtility.systemCopyBuffer = room.JoinCode;
            return true;
        }

        public static bool Paste(LocalMultiplayer menu) =>
            menu && menu.PresentInvite(GUIUtility.systemCopyBuffer);
    }
}
