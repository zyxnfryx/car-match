namespace CarMatch
{
    // Light Settings-style confirm before the privacy policy opens in the browser.
    // Canvas units match PortraitFit: 375x667 and iPad 820x1180 are both 1920 tall.
    public static class PrivacyConfirmLayout
    {
        public const float BottomPad = 36f;
        public const float PanelH = 560f;

        public static void CanvasSize(float screenW, float screenH, out float canvasW, out float canvasH)
        {
            PortraitFit.CanvasSize(screenW, screenH, out canvasW, out canvasH);
        }

        public static float PanelWidth(float canvasW)
        {
            float w = canvasW - 48f;
            if (w > 820f) w = 820f;
            if (w < 560f) w = 560f;
            return w;
        }

        public static GateRect Panel(float canvasW, float canvasH)
        {
            float h = PanelH;
            float max = canvasH - 64f;
            if (h > max) h = max;
            return new GateRect(0f, 20f, PanelWidth(canvasW), h);
        }

        public static GateRect Title(float canvasW, float canvasH)
        {
            var p = Panel(canvasW, canvasH);
            return new GateRect(0f, p.Y + p.H * 0.5f - 130f, p.W - 80f, 160f);
        }

        public static GateRect Open(float canvasW, float canvasH)
        {
            var p = Panel(canvasW, canvasH);
            return new GateRect(0f, p.Y - 20f, SettingsLayout.ButtonWidth(canvasW), SettingsLayout.ButtonH);
        }

        public static GateRect Cancel(float canvasW, float canvasH)
        {
            var p = Panel(canvasW, canvasH);
            return new GateRect(0f, p.Y - 160f, SettingsLayout.ButtonWidth(canvasW), SettingsLayout.CloseH);
        }

        public static bool ButtonsInsidePanel(float canvasW, float canvasH)
        {
            var panel = Panel(canvasW, canvasH);
            return panel.Contains(Open(canvasW, canvasH), 16f)
                && panel.Contains(Cancel(canvasW, canvasH), BottomPad)
                && panel.Contains(Title(canvasW, canvasH), 16f);
        }

        public static bool OpenClearOfCancel(float canvasW, float canvasH)
        {
            return !Open(canvasW, canvasH).Overlaps(Cancel(canvasW, canvasH))
                && !Title(canvasW, canvasH).Overlaps(Open(canvasW, canvasH));
        }
    }
}
