using System;

namespace CarMatch
{
    // Axis-aligned canvas rect used by Settings, the privacy confirm, and tests.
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

    // Home uses the lower-left safe corner for Settings and the bottom centre for Goal and Play.
    // Stack from the same baseline so the reward card cannot cover Settings on shorter canvases.
    public static class HomeLayout
    {
        public const float MinBottomPx = 34f;
        public const int SettingsFont = 46;
        const float SettingsW = 340f;
        public static readonly GateRect Settings = FromBottom(24f + SettingsW / 2f, 20f, SettingsW, LotCoach.MinTapUnits);
        public static readonly GateRect Goal = FromBottom(0f, Settings.Top + 16f, 760f, 176f);
        public static readonly GateRect Play = FromBottom(0f, Goal.Top + 28f, 700f, 256f);

        public static float SuperHardY => Play.Top + 12f;

        // Park beside Level, leaving room for its press animation. Only add the lower
        // pair when a full-size car fits beside the wider card and above Settings.
        public static GateRect[] ParkedCars(float safeWidth)
        {
            const float full = 190f, edge = 20f;
            float outer = safeWidth / 2f - edge;
            float inner = Play.Right + 44f;
            float side = Math.Min(full, outer - inner);
            if (side < 64f) return Array.Empty<GateRect>();
            float x = (outer + inner) / 2f;
            float y = Play.Top - 32f - side / 2f;
            var left = new GateRect(-x, y, side, side);
            var right = new GateRect(x, y, side, side);
            if (outer - Goal.Right < full + edge) return new[] { left, right };

            float lowerX = (outer + Goal.Right + edge) / 2f;
            float lowerY = Math.Max(Goal.Y, Settings.Top + edge + full / 2f);
            return new[] { left, right, new GateRect(-lowerX, lowerY, full, full), new GateRect(lowerX, lowerY, full, full) };
        }

        static GateRect FromBottom(float x, float bottom, float w, float h)
        {
            return new GateRect(x, bottom + h / 2f, w, h);
        }
    }

    // Shared Settings card geometry for the screen and EditMode tests.
    // Restore Purchases is hidden until VIP / IAP ships, so the card is one row shorter.
    // Toast sits in the navy gap between Close and the Build stamp,
    // including the short upward drift while the toast fades.
    public static class SettingsLayout
    {
        public const float PanelCenterY = 20f;
        public const float PanelMaxW = 820f;
        public const float PanelH = 800f;
        public const float PanelHStripes = 940f;
        public const float ButtonH = 118f;
        public const float CloseH = 110f;
        public const float StampH = 50f;
        public const float ToastW = 720f;
        public const float ToastH = 120f;
        public const float ToastRise = 48f;
        public const float ToastPad = 12f;
        public const float DefaultToastY = 260f;

        public static void CanvasSize(float screenW, float screenH, out float canvasW, out float canvasH)
        {
            PortraitFit.CanvasSize(screenW, screenH, out canvasW, out canvasH);
        }

        public static float PanelWidth(float canvasW)
        {
            float w = PanelMaxW;
            if (canvasW > 10f) w = Math.Min(PanelMaxW, canvasW - 48f);
            return w;
        }

        public static float PanelHeight(bool stripes)
        {
            return stripes ? PanelHStripes : PanelH;
        }

        // UI sprites and the canvas both use 100 PPU. Scale both axes equally so the
        // top and bottom slices leave the same centre band as the painted button.
        public static float BorderMultiplier(float spriteHeight, float buttonHeight)
        {
            return spriteHeight / buttonHeight;
        }

        // render_ui.py paints both radii at 42% of face height (green 190, blue 140).
        // Match the blue horizontal radius, keeping 30% per vertical slice and 40% centre.
        public const float GreenMultiplier = 190f / 140f;
        public static float GreenBorderY(float buttonHeight) => buttonHeight * 0.30f * GreenMultiplier;

        public static float ButtonWidth(float canvasW)
        {
            return Math.Min(600f, PanelWidth(canvasW) - 80f);
        }

        public static GateRect Panel(float canvasW, bool stripes)
        {
            return new GateRect(0f, PanelCenterY, PanelWidth(canvasW), PanelHeight(stripes));
        }

        public static GateRect Sound(float canvasW, bool stripes)
        {
            return ScreenButton(canvasW, stripes, SoundLocalY(stripes), ButtonWidth(canvasW), ButtonH);
        }

        public static GateRect Privacy(float canvasW, bool stripes)
        {
            return ScreenButton(canvasW, stripes, PrivacyLocalY(stripes), ButtonWidth(canvasW), ButtonH);
        }

        public static GateRect Close(float canvasW, bool stripes)
        {
            return ScreenButton(canvasW, stripes, CloseLocalY(stripes), ButtonWidth(canvasW), CloseH);
        }

        public static GateRect Stamp(float canvasW, bool stripes)
        {
            float top = PanelHeight(stripes) * 0.5f;
            return new GateRect(0f, PanelCenterY - top + 46f, PanelWidth(canvasW) - 60f, StampH);
        }

        public static GateRect SoundLocal(float canvasW, bool stripes)
        {
            return new GateRect(0f, SoundLocalY(stripes), ButtonWidth(canvasW), ButtonH);
        }

        public static GateRect PrivacyLocal(float canvasW, bool stripes)
        {
            return new GateRect(0f, PrivacyLocalY(stripes), ButtonWidth(canvasW), ButtonH);
        }

        public static GateRect CloseLocal(float canvasW, bool stripes)
        {
            return new GateRect(0f, CloseLocalY(stripes), ButtonWidth(canvasW), CloseH);
        }

        public static GateRect StampLocal(float canvasW, bool stripes)
        {
            float top = PanelHeight(stripes) * 0.5f;
            return new GateRect(0f, -top + 46f, PanelWidth(canvasW) - 60f, StampH);
        }

        public static GateRect StripesLocal(float canvasW)
        {
            return new GateRect(0f, SoundLocalY(true) - 132f, ButtonWidth(canvasW), ButtonH);
        }

        public static GateRect RestoreToast(float canvasW, bool stripes)
        {
            var close = Close(canvasW, stripes);
            var stamp = Stamp(canvasW, stripes);
            float w = ToastW;
            float maxW = PanelWidth(canvasW) - 48f;
            if (w > maxW) w = maxW;
            float y = stamp.Top + ToastPad + ToastH * 0.5f;
            float endTop = y + ToastH * 0.5f + ToastRise;
            float maxTop = close.Bottom - ToastPad;
            if (endTop > maxTop) y -= endTop - maxTop;
            return new GateRect(0f, y, w, ToastH);
        }

        public static GateRect RestoreToastAfterRise(float canvasW, bool stripes)
        {
            var toast = RestoreToast(canvasW, stripes);
            return new GateRect(toast.X, toast.Y + ToastRise, toast.W, toast.H);
        }

        public static bool RestoreToastClearOfSettings(float canvasW, bool stripes)
        {
            var start = RestoreToast(canvasW, stripes);
            var end = RestoreToastAfterRise(canvasW, stripes);
            return ClearOfCard(start, canvasW, stripes) && ClearOfCard(end, canvasW, stripes);
        }

        static bool ClearOfCard(GateRect toast, float canvasW, bool stripes)
        {
            if (toast.Overlaps(Sound(canvasW, stripes))) return false;
            if (toast.Overlaps(Privacy(canvasW, stripes))) return false;
            if (toast.Overlaps(Close(canvasW, stripes))) return false;
            if (toast.Overlaps(Stamp(canvasW, stripes))) return false;
            if (stripes)
            {
                var stripe = StripesLocal(canvasW);
                var screen = new GateRect(stripe.X, PanelCenterY + stripe.Y, stripe.W, stripe.H);
                if (toast.Overlaps(screen)) return false;
            }
            return Panel(canvasW, stripes).Contains(toast, 8f);
        }

        static GateRect ScreenButton(float canvasW, bool stripes, float localY, float w, float h)
        {
            return new GateRect(0f, PanelCenterY + localY, w, h);
        }

        static float SoundLocalY(bool stripes)
        {
            return PanelHeight(stripes) * 0.5f - 200f;
        }

        static float PrivacyLocalY(bool stripes)
        {
            float y = SoundLocalY(stripes) - 132f;
            if (stripes) y -= 132f;
            return y;
        }

        static float CloseLocalY(bool stripes)
        {
            return PrivacyLocalY(stripes) - 140f;
        }

        public static bool RowsPacked(float canvasW, bool stripes)
        {
            var sound = Sound(canvasW, stripes);
            var privacy = Privacy(canvasW, stripes);
            var close = Close(canvasW, stripes);
            var stamp = Stamp(canvasW, stripes);
            var panel = Panel(canvasW, stripes);
            if (sound.Overlaps(privacy) || privacy.Overlaps(close) || close.Overlaps(stamp)) return false;
            if (sound.Bottom <= privacy.Top) return false;
            if (stripes)
            {
                var stripe = StripesLocal(canvasW);
                var screen = new GateRect(stripe.X, PanelCenterY + stripe.Y, stripe.W, stripe.H);
                if (sound.Overlaps(screen) || screen.Overlaps(privacy)) return false;
                if (sound.Bottom <= screen.Top || screen.Bottom <= privacy.Top) return false;
            }
            if (privacy.Bottom <= close.Top) return false;
            if (close.Bottom <= stamp.Top) return false;
            return panel.Contains(sound, 8f) && panel.Contains(privacy, 8f)
                && panel.Contains(close, 8f) && panel.Contains(stamp, 8f);
        }
    }
}
