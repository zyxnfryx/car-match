using System;

namespace CarMatch
{
    // Portrait layout in canvas units. The CanvasScaler reference is 1080x1920.
    // Phones (taller than 9:16) match 0.5; iPad (wider) matches height.
    // Shared by the screen and the tests so a bay, a label, or a booster that fits here
    // is the same rect the player gets on 820 / 402 / 412.
    public static class PortraitFit
    {
        public const float RefW = 1080f, RefH = 1920f;
        public const float DesignAspect = RefW / RefH;
        // Lot stays near the old 1080-wide design on a wide tablet, but never wider than the screen.
        public const float LotHalfCap = 524f;
        public const float EdgePad = 16f;
        public const float BayScale = 1.05f;
        public const float GloveHeightOfCanvas = 0.1311f;
        public const float GloveTabletScale = 0.80f;

        public static void CanvasSize(float screenW, float screenH, out float width, out float height)
        {
            width = RefW;
            height = RefH;
            if (screenW <= 1f || screenH <= 1f) return;
            float match = screenW / screenH > DesignAspect + 0.001f ? 1f : 0.5f;
            double logW = Math.Log(screenW / RefW);
            double logH = Math.Log(screenH / RefH);
            double scale = Math.Exp(logW * (1.0 - match) + logH * match);
            width = (float)(screenW / scale);
            height = (float)(screenH / scale);
        }

        public static float Wide(float screenW, float screenH)
        {
            if (screenH <= 0f || screenW <= 0f) return 0f;
            float aspect = screenW / screenH;
            if (aspect > 1f) aspect = 1f / aspect;
            float u = ((aspect < 0.75f ? aspect : 0.75f) - 9f / 16f) / (0.75f - 9f / 16f);
            if (u < 0f) return 0f;
            if (u > 1f) return 1f;
            return u;
        }

        public static float GloveHeight(float canvasH, float wide)
        {
            float s = 1f + (GloveTabletScale - 1f) * wide;
            return canvasH * GloveHeightOfCanvas * s;
        }

        // Largest square piece. Side carports (bayScale times the piece) stay inside half - EdgePad,
        // and the lot does not stretch past LotHalfCap on a wide tablet.
        public static float LotPiece(int lanes, int depth, int sideCols, float half, float gutter, float gap, float pitchX, float pitchY, float maxPiece, float availH, float bayScale)
        {
            if (lanes < 1) lanes = 1;
            if (depth < 1) depth = 1;
            float limit = half - EdgePad;
            if (limit > LotHalfCap) limit = LotHalfCap;
            if (limit < 80f) limit = 80f;
            float availW = limit * 2f - gutter * 2f;
            if (availW < 40f) availW = 40f;
            float byW = (availW + gap) / (lanes * pitchX);
            float byH = availH / (depth * pitchY);
            float piece = byW < byH ? byW : byH;
            if (piece > maxPiece) piece = maxPiece;
            if (sideCols > 0)
            {
                float side = MaxSidePiece(lanes, sideCols, pitchX, bayScale, limit);
                if (piece > side) piece = side;
            }
            return piece;
        }

        // Outermost side column is `cols` pitches past the outer lane. The carport extends bayScale/2 past its center.
        public static float MaxSidePiece(int lanes, int cols, float pitchX, float bayScale, float limit)
        {
            float pitches = (lanes - 1) * 0.5f + cols;
            float denom = pitches * pitchX + bayScale * 0.5f;
            if (denom < 0.01f) return limit;
            return limit / denom;
        }

        // Distance from center to the outer edge of the outermost carport.
        public static float SideOuter(int lanes, int cols, float piece, float pitchX, float bayScale)
        {
            float pitches = (lanes - 1) * 0.5f + cols;
            return pitches * piece * pitchX + piece * bayScale * 0.5f;
        }

        // Four fixed booster slots, shrunk until the outer button face is `margin` inside the screen.
        public static void FitBoosters(float half, float margin, float preferredW, float preferredGap, float minGap, int slots, out float buttonW, out float gap, out float firstCenter)
        {
            if (slots < 1) slots = 1;
            buttonW = preferredW;
            gap = preferredGap;
            float avail = half * 2f - margin * 2f;
            if (avail < 40f) avail = 40f;
            float need = slots * buttonW + (slots - 1) * gap;
            if (need > avail)
            {
                float extra = need - avail;
                if (slots > 1)
                {
                    float room = (slots - 1) * (gap - minGap);
                    if (room < 0f) room = 0f;
                    float cut = extra < room ? extra : room;
                    gap -= cut / (slots - 1);
                    extra -= cut;
                }
                if (extra > 0f) buttonW -= extra / slots;
            }
            if (buttonW < 80f) buttonW = 80f;
            float step = buttonW + gap;
            firstCenter = -((slots - 1) * 0.5f) * step;
        }

        public static float LabelWidth(string text, float half, float margin, float perChar, float pad, float maxW)
        {
            int n = text == null ? 0 : text.Length;
            float want = perChar * n + pad;
            float room = half * 2f - margin * 2f;
            float w = want < maxW ? want : maxW;
            if (w > room) w = room;
            if (w < 80f) w = 80f;
            return w;
        }

        public static float LabelX(float anchorX, float labelW, float half, float margin)
        {
            float min = -half + labelW * 0.5f + margin;
            float max = half - labelW * 0.5f - margin;
            if (min > max) return 0f;
            if (anchorX < min) return min;
            if (anchorX > max) return max;
            return anchorX;
        }

        // Dec 9: where the fingertip lands on a parked car, as a share of the piece from its centre (y up).
        // The eyes sit just under the centre (about 0.01-0.09 below); the hood is below them, so the tip goes
        // right of centre and down onto the hood.
        // The bumper outline starts at row 162 on the 192-square truck layers.
        // Leave the darker base and shadow below it. Hover withdraws up to 2 px.
        public const float HoodDx = 0.12f, HoodDy = -(162f - 96f) / 192f;
        public const float ContactInset = 7f;

        static float BumperTipY(float cy, float side, float pixel)
        {
            return cy + side * HoodDy + ContactInset * pixel;
        }

        public static void HoodTip(float cx, float cy, float pieceW, float pieceH, out float x, out float y, float pixel = 1f)
        {
            float side = pieceW < pieceH ? pieceW : pieceH;
            x = cx + side * HoodDx;
            y = BumperTipY(cy, side, pixel);
        }

        // Underground lifts: the fingertip rests on the bottom-right edge of the target, so the opening,
        // the car coming out and the count badge stay in view. The hand trails down and away from it.
        public const float EdgeDx = 0.10f;

        public static void EdgeTip(float cx, float cy, float pieceW, float pieceH, out float x, out float y, float pixel = 1f)
        {
            float side = pieceW < pieceH ? pieceW : pieceH;
            x = cx + side * EdgeDx;
            y = BumperTipY(cy, side, pixel);
        }

        // The peek sprite sits 6% below the tunnel centre at 52% scale. Aim at its
        // painted bumper, interpolating between the phone and tablet reference layouts.
        public static void TunnelTip(float cx, float cy, float size, float wide, out float x, out float y)
        {
            float t = Math.Min(1f, wide / Wide(820f, 1180f));
            x = cx + size * (0.039f - 0.022f * t);
            y = cy - size * (0.183f + 0.029f * t);
        }

        public static float SuperBlend(float wide)
        {
            return Math.Min(1f, wide / Wide(820f, 1180f));
        }

        public static void SuperPose(float wide, float height, float pixel, out float size,
            out float degrees, out float shiftX, out float glideDown, out float blend)
        {
            blend = SuperBlend(wide);
            degrees = 35f + 10f * blend;
            shiftX = -3f * pixel * blend;
            glideDown = 2f * pixel;
            size = height * (wide > 0f ? 0.50f : 0.65f);
        }

        // Keep contact 60 units below the button centre on both dock heights.
        static float WideSuperInset(float buttonHeight) => buttonHeight * 0.5f - 60f;

        public static float SuperTipY(float wide, float center, float buttonHeight, float rim, float pixel)
        {
            float edge = center - buttonHeight * 0.5f;
            return wide > 0f ? edge + WideSuperInset(buttonHeight) : edge + 2f * rim + 6f * pixel;
        }

        public static float WideBoosterBase(float canvasH, float wide, float pixel, float inset, float buttonHeight)
        {
            SuperPose(wide, GloveHeight(canvasH, wide), pixel, out float size,
                out float degrees, out _, out float glide, out _);
            // Round the raster pivot (86,260) outward and include press widening.
            GloveBounds(size, 220f / 300f * 1.07f, 0.40f, 0.87f, 1f, degrees,
                out _, out _, out float bottom, out _);
            float clip = Math.Max(34f * pixel, inset);
            return clip + 2f * pixel + Math.Max(glide, 2f * pixel) - bottom - WideSuperInset(buttonHeight);
        }

        public static float GloveDegrees(bool rightHalf, bool flip)
        {
            // Inspector Dec 9: a near-upright hand (6 degrees) reads as a touch; 18 read as a jab.
            float tilt = rightHalf ? -6f : 6f;
            return flip ? 180f - tilt : tilt;
        }

        // Booster pose (Inspector Dec 9): the hand comes in from the side, finger pointing across, tip on the
        // button's edge at 52% height. fromRight: hand on the right, finger pointing left.
        public static float SideDegrees(bool fromRight) { return fromRight ? 90f : -90f; }

        public const float BoosterTipHeight = 0.52f, BoosterTipInset = 3f;

        public static void BoosterTip(float cx, float cy, float w, float h, bool fromRight, out float x, out float y, float inset = BoosterTipInset)
        {
            x = cx + (fromRight ? 1f : -1f) * (w * 0.5f - inset);
            y = cy + h * (0.5f - BoosterTipHeight);
        }

        public static bool GloveFlip(float targetY, float height, float yMin)
        {
            return targetY - height * 0.95f < yMin + 12f;
        }

        // Axis-aligned span of the glove texture around its fingertip, after mirror and Z rotation.
        public static void GloveBounds(float height, float aspect, float tipU, float tipV, float mirror, float degrees, out float minX, out float maxX, out float minY, out float maxY)
        {
            double rad = degrees * Math.PI / 180.0;
            double c = Math.Cos(rad), s = Math.Sin(rad);
            float w = height * aspect;
            minX = maxX = minY = maxY = 0f;
            bool first = true;
            for (int i = 0; i < 4; i++)
            {
                float u = (i & 1) == 0 ? 0f : 1f;
                float v = (i & 2) == 0 ? 0f : 1f;
                double lx = (u - tipU) * w * mirror;
                double ly = (v - tipV) * height;
                float x = (float)(lx * c - ly * s);
                float y = (float)(lx * s + ly * c);
                if (first) { minX = maxX = x; minY = maxY = y; first = false; }
                else
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }

        // Prefer `prefer` (±1). Flip it when that pose crosses [xMin, xMax] and the other pose fits better.
        public static float GloveMirror(float targetX, float height, float aspect, float tipU, float tipV, float degrees, float xMin, float xMax, float prefer)
        {
            float minA, maxA, minB, maxB, iy, ay;
            GloveBounds(height, aspect, tipU, tipV, prefer, degrees, out minA, out maxA, out iy, out ay);
            float other = -prefer;
            GloveBounds(height, aspect, tipU, tipV, other, degrees, out minB, out maxB, out iy, out ay);
            float overA = Overflow(targetX + minA, targetX + maxA, xMin, xMax);
            float overB = Overflow(targetX + minB, targetX + maxB, xMin, xMax);
            if (overA <= 0.5f) return prefer;
            if (overB < overA - 0.5f) return other;
            return prefer;
        }

        static float Overflow(float left, float right, float xMin, float xMax)
        {
            float o = 0f;
            if (left < xMin) o += xMin - left;
            if (right > xMax) o += right - xMax;
            return o;
        }

        // Typical iPhone status-bar / Dynamic Island height, in screen pixels.
        public const float PhoneTopInsetPx = 59f;
        // Bait look-here marker: stay near the 26x34 design, never the large lesson size.
        public const float BaitMarkerMin = 28f, BaitMarkerPrefer = 34f, BaitTipGapPrefer = 6f;

        // Tall phone (9:16 or taller). iPad and other wide portraits are the exception.
        public static bool PhoneLayout(float screenW, float screenH)
        {
            return Wide(screenW, screenH) < 0.001f;
        }

        // Top safe-area inset in canvas units. `safeTopPx` is Screen.height - Screen.safeArea.yMax.
        // When the runtime reports no inset (WebGL, editor) a tall phone still reserves PhoneTopInsetPx
        // so the HUD sits below a real iPhone notch. A device that reports its own inset keeps it
        // (Samsung status bar, iPad status bar). iPad with no inset gets no phone-notch fallback.
        public static float TopInset(float screenW, float screenH, float safeTopPx, float canvasH)
        {
            float px = safeTopPx;
            if (px < 0f) px = 0f;
            if (px < 1f && PhoneLayout(screenW, screenH)) px = PhoneTopInsetPx;
            if (screenH <= 1f || canvasH <= 0f) return 0f;
            return px / screenH * canvasH;
        }

        public const float PlayPillOffset = 70f, PaintedPillHeight = 128f, PlayHomeOffset = 86f;
        public const float LotBase = -370f, RoadWidth = 58f, RingGap = 10f, LotMargin = 16f;
        public const float CurbOffset = 8f, CurbHeight = 18f;
        public const float LotAboveCells = RoadWidth + RingGap + LotMargin + CurbOffset + CurbHeight * 0.5f;

        // Screen-centred Y, positive upwards. SafeLayer measures offsets down from its top.
        public static float PlayHudBottom(float canvasH, float inset)
        {
            return canvasH * 0.5f - inset - Math.Max(PlayPillOffset + PaintedPillHeight * 0.5f,
                PlayHomeOffset + LotCoach.MinTapUnits * 0.5f);
        }

        public static void FitLevelTitle(float canvasH, float inset, out float y, out float height)
        {
            float hudBottom = PlayHudBottom(canvasH, inset);
            float room = hudBottom - 740f;
            // Retain the design centre when there is space for a readable line.
            if (room >= 54f)
            {
                y = 740f;
                height = Math.Min(130f, 2f * (room - 4f));
                return;
            }
            height = hudBottom >= 700f ? 110f : 96f;
            y = hudBottom - 12f - height * 0.5f;
        }

        // Reserve the back road and curb even when depth limits the piece size.
        public static float PlayBoardHeight(float lift, float headerBottom)
        {
            return Math.Min(930f, headerBottom - 14f - LotAboveCells - LotBase) - lift;
        }

        // How much taller than `shape` the marker reaches at the top of its 1.2 s bob, including the rim.
        public static float MarkerFitScale()
        {
            return 1f + (LookMarker.BobAmp + LookMarker.Outline) / LookMarker.Height;
        }

        // Height and tip Y for the Level 13 bait marker. The tip stays on or just above Undo;
        // the body (and its bob) stays at or below `ceilingY` (the tray-car / slot floor).
        public static float BaitMarkerHeight(float undoTop, float ceilingY, out float tipY)
        {
            float scale = MarkerFitScale();
            float prefer = BaitMarkerPrefer;
            tipY = undoTop + BaitTipGapPrefer;
            float room = ceilingY - tipY;
            if (room >= prefer * scale)
            {
                float h = room / scale;
                float cap = prefer * 1.25f;
                if (h > cap) h = cap;
                return h;
            }
            tipY = ceilingY - prefer * scale;
            float lowest = undoTop - prefer;
            if (tipY < lowest) tipY = lowest;
            room = ceilingY - tipY;
            float fitted = room / scale;
            if (fitted < BaitMarkerMin) fitted = BaitMarkerMin;
            if (fitted > prefer * 1.25f) fitted = prefer * 1.25f;
            return fitted;
        }
    }
}
