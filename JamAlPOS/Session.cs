using JamAlPOS.Models;

namespace JamAlPOS
{
    public static class Session
    {
        public static User CurrentUser { get; set; }
        public static bool IsLoggedIn => CurrentUser != null;
    }
}