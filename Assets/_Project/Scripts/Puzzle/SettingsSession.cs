namespace CarMatch
{
    // Pure-C# Settings cover flow. Returning from the gate, Privacy Policy, or
    // Restore Purchases must rebuild the same button set as a fresh Settings open.
    public sealed class SettingsSession
    {
        public bool SettingsOpen;
        public bool GateOpen;
        public bool PrivacyOpen;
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
                    ParentalGate.PrivacyButton,
                    ParentalGate.RestoreButton,
                    "Close"
                };
            }
            return new[]
            {
                muted ? "Sound: Off" : "Sound: On",
                ParentalGate.PrivacyButton,
                ParentalGate.RestoreButton,
                "Close"
            };
        }

        public void OpenSettings()
        {
            SettingsOpen = true;
            GateOpen = false;
            PrivacyOpen = false;
            Buttons = FreshButtons(StripesUnlocked, false, true);
        }

        public void OpenGate()
        {
            if (!SettingsOpen) return;
            GateOpen = true;
            PrivacyOpen = false;
        }

        public void PassGateToPrivacy()
        {
            if (!GateOpen) return;
            GateOpen = false;
            PrivacyOpen = true;
        }

        public void ClosePrivacy()
        {
            PrivacyOpen = false;
            RebuildSettings();
        }

        public void PassGateToRestore()
        {
            if (!GateOpen) return;
            GateOpen = false;
            RebuildSettings();
            SettingsSibling = 1;
            RestoreToastActive = true;
            ToastSibling = SettingsSibling + 1;
        }

        public bool RestoreToastAboveSettings()
        {
            return SettingsOpen && RestoreToastActive && ToastSibling > SettingsSibling;
        }

        public void CancelGate()
        {
            GateOpen = false;
            RebuildSettings();
        }

        public void RebuildSettings()
        {
            if (!SettingsOpen) return;
            Buttons = FreshButtons(StripesUnlocked, false, true);
        }

        public bool HasCoreButtons()
        {
            return (Has("Sound: On") || Has("Sound: Off"))
                && Has(ParentalGate.PrivacyButton)
                && Has(ParentalGate.RestoreButton)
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
