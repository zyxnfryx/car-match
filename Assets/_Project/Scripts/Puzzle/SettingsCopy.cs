namespace CarMatch
{
    // Player-facing Settings labels, privacy confirm copy, and restore toasts.
    public static class SettingsCopy
    {
        public const string PrivacyButton = "Privacy Policy";
        public const string RestoreButton = "Restore Purchases";
        public const string PrivacyConfirm = "Open privacy policy in your browser?";
        public const string OpenButton = "Open";
        public const string CancelButton = "Cancel";
        public const string PrivacyUrl = "https://zyxnfryx.github.io/zfx-legal/lot-loop-privacy.html";
        public const string RestoreOwned = "Purchases restored.";
        public const string RestoreNone = "No previous purchases were found.";

        public static string[] UserFacingCopy()
        {
            return new[]
            {
                PrivacyButton, RestoreButton, PrivacyConfirm, OpenButton, CancelButton,
                RestoreOwned, RestoreNone
            };
        }
    }
}
