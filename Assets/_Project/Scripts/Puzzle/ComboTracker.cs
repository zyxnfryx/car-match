using System;

namespace CarMatch
{
    // Back-to-back Match-3 momentum. Pure C#: the tray payoff, magnet, and super
    // all note a clear; undo, shuffle, fail, and a new lot reset the streak.
    // Layout lives here so EditMode tests can prove the callout never covers the
    // HUD pills or the Level N title on iPhone portrait (iPad is the wide exception).
    public sealed class ComboTracker
    {
        public const float WindowSeconds = 2.4f;
        public const float PitchBase = 1f;
        public const float PitchStep = 0.055f;
        public const float PitchMin = 1f;
        public const float PitchMax = 1.28f;
        public const int CalloutFrom = 2;

        public const float TitleX = 0f;
        public const float TitleY = 740f;
        public const float TitleW = 760f;
        public const float TitleH = 130f;
        public const float SuperHardY = 650f;
        public const float SuperHardW = 420f;
        public const float SuperHardH = 90f;
        public const float DefaultTrayY = -620f;
        public const float CalloutW = 320f;
        public const float CalloutH = 102f;
        public const float CaptionH = 40f;
        public const float CalloutGap = 18f;
        public const float PillRim = 6f;
        public const string FirstCaptionPref = "lotloop.combo.caption";
        public const string FirstCaption = "Combo! Two matches in a row.";
        public const float HudHomeX = -430f;
        public const float HudHomeY = -86f;
        public const float HudCoinX = -40f;
        public const float HudCoinY = -70f;
        public const float HudLifeX = 320f;
        public const float HudLifeY = -70f;
        public const float HudPillW = 290f;
        public const float HudPillH = 96f;
        public const float HudHomeS = 140f;

        int _streak;
        float _age;
        bool _live;

        public int Streak { get { return _streak; } }
        public bool Live { get { return _live && _streak > 0; } }
        public bool ShowCallout { get { return Live && _streak >= CalloutFrom; } }

        public void Reset()
        {
            _streak = 0;
            _age = 0f;
            _live = false;
        }

        // A Match-3 (tray, magnet, or super) landed. Returns the new streak.
        public int NoteClear()
        {
            if (!_live || _age > WindowSeconds) _streak = 0;
            _streak++;
            _age = 0f;
            _live = true;
            return _streak;
        }

        public void Tick(float dt)
        {
            if (!_live) return;
            if (dt < 0f) dt = 0f;
            _age += dt;
            if (_age > WindowSeconds) Reset();
        }

        public static float PitchFor(int streak)
        {
            if (streak < 1) streak = 1;
            float pitch = PitchBase + PitchStep * (streak - 1);
            if (pitch < PitchMin) pitch = PitchMin;
            if (pitch > PitchMax) pitch = PitchMax;
            return pitch;
        }

        public static int ConfettiCount(int streak)
        {
            if (streak < 1) streak = 1;
            int n = 8 + (streak - 1) * 4;
            if (n > 28) n = 28;
            return n;
        }

        public static string CalloutText(int streak)
        {
            if (streak < CalloutFrom) return "";
            return streak.ToString() + "x";
        }

        // First 2x+ of a save gets a one-time caption so a new player knows what fired.
        public static bool ShouldShowFirstCaption(bool alreadySeen, int streak)
        {
            return !alreadySeen && streak >= CalloutFrom;
        }

        // Rest pose of the combo pill in canvas units (origin at screen centre, y up).
        // iPhone: sits in the band above the holding tray, clear of the Level N title
        // and the top HUD. iPad (wide): same band, slightly tighter pill.
        public static void CalloutLayout(float screenW, float screenH, float safeTopPx, float trayY,
            out float x, out float y, out float w, out float h)
        {
            CalloutLayout(screenW, screenH, safeTopPx, trayY, false, out x, out y, out w, out h);
        }

        public static void CalloutLayout(float screenW, float screenH, float safeTopPx, float trayY,
            bool withCaption, out float x, out float y, out float w, out float h)
        {
            float canvasW, canvasH;
            PortraitFit.CanvasSize(screenW, screenH, out canvasW, out canvasH);
            float wide = PortraitFit.Wide(screenW, screenH);
            w = CalloutW - 24f * wide;
            h = CalloutH - 6f * wide;
            if (withCaption) h += CaptionH;
            if (trayY == 0f) trayY = DefaultTrayY;
            x = 0f;
            y = trayY + 156f + 12f * wide;
            if (withCaption) y += CaptionH * 0.35f;
            float titleBottom = TitleY - TitleH * 0.5f;
            float ceiling = titleBottom - CalloutGap - h * 0.5f;
            if (y > ceiling) y = ceiling;
            float floor = trayY + 78f + h * 0.5f;
            if (y < floor) y = floor;
            float halfW = canvasW * 0.5f;
            float maxX = halfW - w * 0.5f - 16f;
            if (x > maxX) x = maxX;
            if (x < -maxX) x = -maxX;
            // Keep a gap under the Super Hard badge on every-tenth lots.
            float badgeBottom = SuperHardY - SuperHardH * 0.5f;
            float badgeClear = badgeBottom - CalloutGap - h * 0.5f;
            if (y + h * 0.5f > badgeBottom - CalloutGap && y < titleBottom)
            {
                if (badgeClear > floor) y = Math.Min(y, badgeClear);
            }
            _ = safeTopPx;
            _ = canvasH;
        }

        public static void SlideFrom(float restX, float restY, float canvasW, out float fromX, out float fromY)
        {
            fromX = restX + canvasW * 0.5f + CalloutW;
            fromY = restY;
        }

        public static bool Overlaps(float ax, float ay, float aw, float ah,
            float bx, float by, float bw, float bh, float pad)
        {
            float aL = ax - aw * 0.5f - pad, aR = ax + aw * 0.5f + pad;
            float aB = ay - ah * 0.5f - pad, aT = ay + ah * 0.5f + pad;
            float bL = bx - bw * 0.5f, bR = bx + bw * 0.5f;
            float bB = by - bh * 0.5f, bT = by + bh * 0.5f;
            return aL < bR && aR > bL && aB < bT && aT > bB;
        }

        public static void HudRects(float screenW, float screenH, float safeTopPx,
            out float homeX, out float homeY, out float coinX, out float coinY,
            out float lifeX, out float lifeY)
        {
            float canvasW, canvasH;
            PortraitFit.CanvasSize(screenW, screenH, out canvasW, out canvasH);
            float inset = PortraitFit.TopInset(screenW, screenH, safeTopPx, canvasH);
            float safeTop = canvasH * 0.5f - inset;
            homeX = HudHomeX;
            homeY = safeTop + HudHomeY;
            coinX = HudCoinX;
            coinY = safeTop + HudCoinY;
            lifeX = HudLifeX;
            lifeY = safeTop + HudLifeY;
            _ = canvasW;
        }

        public static bool CalloutClearOfChrome(float screenW, float screenH, float safeTopPx, float trayY)
        {
            return CalloutClearOfChrome(screenW, screenH, safeTopPx, trayY, false)
                && CalloutClearOfChrome(screenW, screenH, safeTopPx, trayY, true);
        }

        public static bool CalloutClearOfChrome(float screenW, float screenH, float safeTopPx, float trayY, bool withCaption)
        {
            float x, y, w, h;
            CalloutLayout(screenW, screenH, safeTopPx, trayY, withCaption, out x, out y, out w, out h);
            float hx, hy, cx, cy, lx, ly;
            HudRects(screenW, screenH, safeTopPx, out hx, out hy, out cx, out cy, out lx, out ly);
            if (Overlaps(x, y, w, h, TitleX, TitleY, TitleW, TitleH, 8f)) return false;
            if (Overlaps(x, y, w, h, 0f, SuperHardY, SuperHardW, SuperHardH, 8f)) return false;
            if (Overlaps(x, y, w, h, hx, hy, HudHomeS, HudHomeS, 8f)) return false;
            if (Overlaps(x, y, w, h, cx, cy, HudPillW, HudPillH, 8f)) return false;
            if (Overlaps(x, y, w, h, lx, ly, HudPillW, HudPillH, 8f)) return false;
            float canvasW, canvasH;
            PortraitFit.CanvasSize(screenW, screenH, out canvasW, out canvasH);
            if (x - w * 0.5f < -canvasW * 0.5f + 8f) return false;
            if (x + w * 0.5f > canvasW * 0.5f - 8f) return false;
            if (y - h * 0.5f < -canvasH * 0.5f + 8f) return false;
            if (y + h * 0.5f > canvasH * 0.5f - 8f) return false;
            // Stay above the holding tray so the pill never sits on the slots.
            float tray = trayY == 0f ? DefaultTrayY : trayY;
            if (y - h * 0.5f < tray + 64f) return false;
            return true;
        }
    }

    public enum PayoffPhase
    {
        Idle = 0,
        Headlight = 1,
        Burst = 2,
        Zip = 3,
        Done = 4
    }

    // View-only Match-3 payoff clock. Trio clears never take the busy lock, so
    // Undo and Home keep the same interactable look they had before the clear.
    public sealed class PayoffMachine
    {
        public const float HeadlightSec = 0.12f;
        public const float BurstSec = 0.16f;
        public const float ZipSec = 0.38f;
        public const float TotalSec = HeadlightSec + BurstSec + ZipSec;

        PayoffPhase _phase;
        float _t;
        bool _locksInput;

        public PayoffPhase Phase { get { return _phase; } }
        public bool Running { get { return _phase != PayoffPhase.Idle && _phase != PayoffPhase.Done; } }
        public bool Complete { get { return _phase == PayoffPhase.Done || _phase == PayoffPhase.Idle; } }
        public bool LocksInput { get { return _locksInput && Running; } }
        public float Elapsed { get { return _t; } }

        public void Reset()
        {
            _phase = PayoffPhase.Idle;
            _t = 0f;
            _locksInput = false;
        }

        public void BeginTrio()
        {
            _phase = PayoffPhase.Headlight;
            _t = 0f;
            _locksInput = false;
        }

        public void BeginBooster()
        {
            _phase = PayoffPhase.Headlight;
            _t = 0f;
            _locksInput = true;
        }

        public void Tick(float dt)
        {
            if (!Running) return;
            if (dt < 0f) dt = 0f;
            if (dt > 0.05f) dt = 0.05f;
            _t += dt;
            if (_t < HeadlightSec) _phase = PayoffPhase.Headlight;
            else if (_t < HeadlightSec + BurstSec) _phase = PayoffPhase.Burst;
            else if (_t < TotalSec) _phase = PayoffPhase.Zip;
            else
            {
                _phase = PayoffPhase.Done;
                _locksInput = false;
            }
        }

        public void Finish()
        {
            _phase = PayoffPhase.Done;
            _locksInput = false;
            if (_t < TotalSec) _t = TotalSec;
        }

        // Undo stays available whenever the booster row would already show it.
        public static bool UndoLit(bool hasHistory, bool won, bool failed)
        {
            return hasHistory && !won && !failed;
        }

        // Home keeps its normal look; taps during a drive are ignored in the handler.
        public static bool HomeLit()
        {
            return true;
        }

        public static bool BoosterLit(bool legal, bool won, bool failed)
        {
            return legal && !won && !failed;
        }
    }

    // Generation stamp for view payoffs. Cancel() on win, fail, home, or a
    // level teardown so a stale combo/match/ribbon coroutine never touches a
    // destroyed Unity object after the next yield.
    public sealed class PayoffGuard
    {
        int _gen = 1;

        public int Generation { get { return _gen; } }

        public int Stamp()
        {
            return _gen;
        }

        public void Cancel()
        {
            _gen++;
            if (_gen == 0) _gen = 1;
        }

        public bool Alive(int stamp)
        {
            return stamp == _gen;
        }
    }
}
