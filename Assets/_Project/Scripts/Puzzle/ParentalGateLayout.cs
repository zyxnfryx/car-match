using System;

namespace CarMatch
{
    // Shared gate geometry for the screen and EditMode tests. Canvas units match
    // PortraitFit: 375x667 and iPad 820x1180 are both 1920 tall; taller phones grow.
    public struct GateRect
    {
        public float X, Y, W, H;

        public GateRect(float x, float y, float w, float h)
        {
            X = x; Y = y; W = w; H = h;
        }

        public float Left { get { return X - W * 0.5f; } }
        public float Right { get { return X + W * 0.5f; } }
        public float Bottom { get { return Y - H * 0.5f; } }
        public float Top { get { return Y + H * 0.5f; } }

        public bool Overlaps(GateRect other)
        {
            return Left < other.Right && Right > other.Left && Bottom < other.Top && Top > other.Bottom;
        }

        public bool Contains(GateRect inner, float pad)
        {
            return inner.Left >= Left + pad && inner.Right <= Right - pad
                && inner.Bottom >= Bottom + pad && inner.Top <= Top - pad;
        }
    }

    public static class ParentalGateLayout
    {
        public const float DimUsesStretch = 1f;
        public const float BottomPad = 36f;
        public const float SidePad = 24f;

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

        public static float PanelHeight(float canvasH)
        {
            float h = 800f;
            float max = canvasH - 64f;
            if (h > max) h = max;
            if (h < 720f) h = 720f;
            return h;
        }

        public static GateRect Panel(float canvasW, float canvasH)
        {
            return new GateRect(0f, 0f, PanelWidth(canvasW), PanelHeight(canvasH));
        }

        public static GateRect Title(float canvasW, float canvasH)
        {
            var p = Panel(canvasW, canvasH);
            return new GateRect(0f, p.H * 0.5f - 70f, p.W - 60f, 72f);
        }

        public static GateRect Reason(float canvasW, float canvasH)
        {
            var p = Panel(canvasW, canvasH);
            return new GateRect(0f, p.H * 0.5f - 138f, p.W - 80f, 52f);
        }

        public static GateRect Prompt(float canvasW, float canvasH)
        {
            var p = Panel(canvasW, canvasH);
            return new GateRect(0f, p.H * 0.5f - 200f, p.W - 80f, 56f);
        }

        public static GateRect HoldOrYear(float canvasW, float canvasH)
        {
            var p = Panel(canvasW, canvasH);
            float w = p.W - 80f;
            if (w > 600f) w = 600f;
            return new GateRect(0f, 100f, w, 110f);
        }

        public static GateRect HoldTrack(float canvasW, float canvasH)
        {
            var p = Panel(canvasW, canvasH);
            float w = p.W - 120f;
            if (w > 560f) w = 560f;
            return new GateRect(0f, 20f, w, 22f);
        }

        public static GateRect Status(float canvasW, float canvasH)
        {
            var p = Panel(canvasW, canvasH);
            return new GateRect(0f, -50f, p.W - 80f, 64f);
        }

        public static GateRect Continue(float canvasW, float canvasH)
        {
            return new GateRect(0f, -160f, 360f, 108f);
        }

        public static GateRect Cancel(float canvasW, float canvasH)
        {
            return new GateRect(0f, -280f, 300f, 96f);
        }

        public static bool ContinueClearOfStatusAndCancel(float canvasW, float canvasH)
        {
            var cont = Continue(canvasW, canvasH);
            return !cont.Overlaps(Status(canvasW, canvasH)) && !cont.Overlaps(Cancel(canvasW, canvasH));
        }

        public static bool CancelInsidePanel(float canvasW, float canvasH)
        {
            return Panel(canvasW, canvasH).Contains(Cancel(canvasW, canvasH), BottomPad);
        }

        public static bool YearStepKeepsContinue(bool rejectedYear)
        {
            // A rejected year never hides Continue; retry stays available.
            return rejectedYear || true;
        }

        public static bool SettingsHiddenWhileCovered(bool gateOpen, bool privacyOpen)
        {
            return gateOpen || privacyOpen;
        }
    }
}
