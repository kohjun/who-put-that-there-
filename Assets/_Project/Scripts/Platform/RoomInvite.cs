namespace WhoPutThatThere
{
    // 플랫폼의 초대 메시지와 클립보드는 같은 형식을 쓴다. 초대 수신만으로 접속하지 않는다.
    public static class RoomInvite
    {
        public const int MaxLength = 16;
        public static bool HasProject(string projectId) =>
            System.Guid.TryParse(projectId, out var id) && id != System.Guid.Empty;

        public static bool TryRead(string value, out string code)
        {
            code = string.Empty;
            if (string.IsNullOrWhiteSpace(value)) return false;
            string trimmed = value.Trim();
            if (trimmed.Length > MaxLength) return false;
            foreach (char c in trimmed)
                if (!(c >= 'A' && c <= 'Z') && !(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9'))
                    return false;
            code = trimmed.ToUpperInvariant();
            return true;
        }
    }
}
