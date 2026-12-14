namespace Pawgoons.Online
{
    public static class AuthSession
    {
        public static string UserId { get; private set; }
        public static string Email { get; private set; }
        public static string DisplayName { get; private set; }

        public static bool IsGuest { get; private set; }

        public static bool HasUser => !string.IsNullOrEmpty(UserId);

        public static void SetOnline(string uid, string email, string displayName)
        {
            UserId = uid;
            Email = email;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? NameFromEmail(email) : displayName.Trim();
            if (DisplayName.Length > 16) DisplayName = DisplayName.Substring(0, 16); // database rule limit
            IsGuest = false;
        }

        public static void SetGuest()
        {
            UserId = "guest-local";
            Email = "";
            DisplayName = "Guest";
            IsGuest = true;
        }

        public static void Clear()
        {
            UserId = null;
            Email = null;
            DisplayName = null;
            IsGuest = false;
        }

        public static string NameFromEmail(string email)
        {
            if (string.IsNullOrEmpty(email)) return "Player";
            int at = email.IndexOf('@');
            return at > 0 ? email.Substring(0, at) : email;
        }
    }
}
