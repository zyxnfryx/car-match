namespace CarMatch
{
    // Tutorial spotlight (Dec 9): a rounded hole with a feathered falloff instead of four hard-cornered panels.
    // Pure math so the shape can be tested: 0 inside the lit area, easing up to full dim past the feather.
    public static class Spotlight
    {
        public const float Feather = 120f;       // canvas units from the lit edge to full dim
        public const float MaxDim = 0.50f;       // same dim strength as before
        public const float CornerOfShort = 0.45f; // corner radius as a share of the shorter half-side

        // Signed distance to a rounded rectangle: negative inside, positive outside.
        public static float Distance(float px, float py, float cx, float cy, float halfW, float halfH, float radius)
        {
            if (radius > halfW) radius = halfW;
            if (radius > halfH) radius = halfH;
            float dx = System.Math.Abs(px - cx) - (halfW - radius);
            float dy = System.Math.Abs(py - cy) - (halfH - radius);
            float ox = dx > 0f ? dx : 0f, oy = dy > 0f ? dy : 0f;
            float inner = dx > dy ? dx : dy;
            if (inner > 0f) inner = 0f;
            return (float)System.Math.Sqrt(ox * ox + oy * oy) + inner - radius;
        }

        // 0 at and inside the edge, 1 at the end of the feather, smooth between.
        public static float Strength(float distance, float feather)
        {
            if (distance <= 0f) return 0f;
            if (feather <= 0.001f) return 1f;
            float t = distance / feather;
            if (t >= 1f) return 1f;
            return t * t * (3f - 2f * t);
        }

        public static float Alpha(float px, float py, float cx, float cy, float halfW, float halfH)
        {
            float r = (halfW < halfH ? halfW : halfH) * CornerOfShort;
            return MaxDim * Strength(Distance(px, py, cx, cy, halfW, halfH, r), Feather);
        }
    }
}
