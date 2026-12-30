namespace CarMatch
{
    // Pure-C# Settings cover flow. Privacy Policy shows a light confirm; Restore
    // Purchases runs immediately. Returning from either keeps the same button set
    // as a fresh Settings open. The restore toast sits above Settings.
    public sealed class SettingsSession
    {
        public bool SettingsOpen;
        public bool PrivacyConfirmOpen;
        public bool StripesUnlocked;
        public bool RestoreToastActive;
        public int SettingsSibling;
        public int ToastSibling;
        public string[] Buttons = new string[0];

        public static string[] FreshButtons(bool stripesUnlocked, bool muted, bool stripesOn)
        {
            if (stripesUnlocked)
            {
                return new[]
                {
                    muted ? "Sound: Off" : "Sound: On",
                    stripesOn ? "Racing Stripes: On" : "Racing Stripes: Off",
                    SettingsCopy.PrivacyButton,
                    SettingsCopy.RestoreButton,
                    "Close"
                };
            }
            return new[]
            {
                muted ? "Sound: Off" : "Sound: On",
                SettingsCopy.PrivacyButton,
                SettingsCopy.RestoreButton,
                "Close"
            };
        }

        public void OpenSettings()
        {
            SettingsOpen = true;
            PrivacyConfirmOpen = false;
            Buttons = FreshButtons(StripesUnlocked, false, true);
        }

        public void OpenPrivacyConfirm()
        {
            if (!SettingsOpen) return;
            PrivacyConfirmOpen = true;
        }

        public void CancelPrivacyConfirm()
        {
            PrivacyConfirmOpen = false;
        }

        public void ConfirmOpenPrivacy()
        {
            PrivacyConfirmOpen = false;
        }

        public void RestorePurchases()
        {
            if (!SettingsOpen) return;
            PrivacyConfirmOpen = false;
            SettingsSibling = 1;
            RestoreToastActive = true;
            ToastSibling = SettingsSibling + 1;
        }

        public bool RestoreToastAboveSettings()
        {
            return SettingsOpen && RestoreToastActive && ToastSibling > SettingsSibling;
        }

        public void RebuildSettings()
        {
            if (!SettingsOpen) return;
            Buttons = FreshButtons(StripesUnlocked, false, true);
        }

        public bool HasCoreButtons()
        {
            return (Has("Sound: On") || Has("Sound: Off"))
                && Has(SettingsCopy.PrivacyButton)
                && Has(SettingsCopy.RestoreButton)
                && Has("Close");
        }

        public bool Has(string label)
        {
            if (Buttons == null) return false;
            for (int i = 0; i < Buttons.Length; i++)
                if (Buttons[i] == label) return true;
            return false;
        }
    }

    public static class HomeBackdropFit
    {
        public const float ArtW = 1080f;
        public const float ArtH = 2340f;

        public static void Cover(float canvasW, float canvasH, out float width, out float height)
        {
            width = ArtW;
            height = ArtH;
            if (canvasW <= 1f || canvasH <= 1f) return;
            float artAspect = ArtW / ArtH;
            float canvasAspect = canvasW / canvasH;
            if (canvasAspect > artAspect)
            {
                width = canvasW;
                height = canvasW / artAspect;
            }
            else
            {
                height = canvasH;
                width = canvasH * artAspect;
            }
        }

        public static bool CoversCanvas(float canvasW, float canvasH)
        {
            float w, h;
            Cover(canvasW, canvasH, out w, out h);
            return w + 0.01f >= canvasW && h + 0.01f >= canvasH;
        }

        public static bool WideViewport(float screenW, float screenH)
        {
            if (screenH <= 1f) return false;
            return screenW / screenH > 0.60f;
        }
    }
}
