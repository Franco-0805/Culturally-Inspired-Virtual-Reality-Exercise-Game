using FYP2.LocalData;
namespace FYP2.Shared
{
    // Compatibility names for older scene navigation. These identify local profiles, not cloud authentication.
    public static class SessionAccount
    {
        public static string UserId{get{try{return LocalGameDatabase.ActiveProfile.id;}catch(System.Exception){return "";}}}
        public static bool IsSignedIn=>!string.IsNullOrEmpty(UserId);
        public static void CaptureCurrentUser(){var selected=UserId;}
    }
}
