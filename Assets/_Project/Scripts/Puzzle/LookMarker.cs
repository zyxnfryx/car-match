using System;

namespace CarMatch
{
    // Flock Five's approved look-at pointer (FlockFiveApp.Coach.cs, Brandon b114, commit 8bbe7bf).
    // A solid gold marker: flat top, straight sides down to a shoulder, then a point. No stem.
    // Width 26, height 34, shoulder at 16. Gold (255,219,77), outline (26,15,5), thin rim.
    // Hover is a sine bob, ~1.2 s, both directions. Paint only; this type has no input.
    public static class LookMarker
    {
        public const float Width = 26f;
        public const float Height = 34f;
        public const float Shoulder = 16f;
        public const float Outline = 2.5f;
        public const float BobPeriod = 1.2f;
        public const float BobAmp = 5f;
        public const byte GoldR = 255, GoldG = 219, GoldB = 77;
        public const byte InkR = 26, InkG = 15, InkB = 5;

        // Half width at 'down' px below the flat top (0 = top edge). Straight to the shoulder,
        // then a straight taper to a point at Height. 0 outside the shape. k is the UI scale.
        public static float HalfWidth(float down, float k)
        {
            float h = Height * k, sh = Shoulder * k, hw = Width * k * 0.5f;
            if (down < 0f || down > h) return 0f;
            if (down <= sh) return hw;
            return hw * (h - down) / Math.Max(0.0001f, h - sh);
        }

        // Outer half-width including the rim. The rim comes to a point under the tip.
        public static float OuterHalf(float down, float k, float outline)
        {
            float h = Height * k;
            float grow = outline * k;
            if (grow < 0.0001f) grow = 0.0001f;
            if (down < -grow || down > h + grow) return 0f;
            if (down < 0f) return HalfWidth(0f, k) + grow;
            if (down > h) return grow * (1f - (down - h) / grow);
            return HalfWidth(down, k) + grow;
        }

        // 2 = gold fill, 1 = dark outline, 0 = empty. down is px below the flat top.
        public static int Region(float down, float dx, float k, float outline)
        {
            float h = Height * k;
            if (dx < 0f) dx = -dx;
            float hwOut = OuterHalf(down, k, outline);
            if (hwOut <= 0f || dx > hwOut) return 0;
            if (down < 0f || down > h) return 1;
            if (dx <= HalfWidth(down, k)) return 2;
            return 1;
        }

        // Eased hover in px (positive = up in Lot Loop's canvas). Sine slows at both ends.
        public static float Bob(float t, float k)
        {
            return (float)Math.Sin(t * (2.0 * Math.PI / BobPeriod)) * BobAmp * k;
        }
    }
}
