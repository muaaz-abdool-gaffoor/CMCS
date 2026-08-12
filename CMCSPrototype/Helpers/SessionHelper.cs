namespace CMCSPrototype.Helpers
{
    public static class SessionHelper
    {
        public static void SetUserId(ISession session, int userId)
        {
            session.SetInt32("UserId", userId);
        }

        public static int? GetUserId(ISession session)
        {
            return session.GetInt32("UserId");
        }

        public static void SetUserRole(ISession session, string role)
        {
            session.SetString("UserRole", role);
        }

        public static string? GetUserRole(ISession session)
        {
            return session.GetString("UserRole");
        }

        public static void SetUserName(ISession session, string name)
        {
            session.SetString("UserName", name);
        }

        public static string? GetUserName(ISession session)
        {
            return session.GetString("UserName");
        }

        public static void ClearSession(ISession session)
        {
            session.Clear();
        }

        public static bool IsLoggedIn(ISession session)
        {
            return session.GetInt32("UserId") != null;
        }
    }
}