using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CarMatch.Tests
{
    public class PayoffTests
    {
        [Test]
        public void Combo_BackToBackClearsClimbTheStreak()
        {
            var combo = new ComboTracker();
            Assert.AreEqual(1, combo.NoteClear());
            Assert.IsFalse(combo.ShowCallout);
            combo.Tick(ComboTracker.WindowSeconds * 0.5f);
            Assert.AreEqual(2, combo.NoteClear());
            Assert.IsTrue(combo.ShowCallout);
            Assert.AreEqual("2x", ComboTracker.CalloutText(combo.Streak));
            combo.Tick(0.2f);
            Assert.AreEqual(3, combo.NoteClear());
            Assert.AreEqual(4, combo.NoteClear());
            Assert.AreEqual("4x", ComboTracker.CalloutText(4));
        }

        [Test]
        public void Combo_WindowExpiryResetsTheStreak()
        {
            var combo = new ComboTracker();
            combo.NoteClear();
            combo.NoteClear();
            Assert.AreEqual(2, combo.Streak);
            combo.Tick(ComboTracker.WindowSeconds + 0.01f);
            Assert.AreEqual(0, combo.Streak);
            Assert.IsFalse(combo.Live);
            Assert.AreEqual(1, combo.NoteClear());
        }

        [Test]
        public void Combo_ResetClearsALiveStreak()
        {
            var combo = new ComboTracker();
            combo.NoteClear();
            combo.NoteClear();
            combo.Reset();
            Assert.AreEqual(0, combo.Streak);
            Assert.IsFalse(combo.ShowCallout);
            RuleChecks.ComboWindowAccumulatesAndExpires();
        }

        [Test]
        public void Combo_PitchShiftClamps()
        {
            Assert.AreEqual(1f, ComboTracker.PitchFor(1), 0.0001f);
            Assert.Greater(ComboTracker.PitchFor(3), ComboTracker.PitchFor(2));
            Assert.AreEqual(ComboTracker.PitchMax, ComboTracker.PitchFor(40), 0.0001f);
            Assert.AreEqual(ComboTracker.PitchMin, ComboTracker.PitchFor(-3), 0.0001f);
            for (int s = 1; s <= 20; s++)
            {
                float p = ComboTracker.PitchFor(s);
                Assert.GreaterOrEqual(p, ComboTracker.PitchMin);
                Assert.LessOrEqual(p, ComboTracker.PitchMax);
            }
            RuleChecks.ComboPitchClamps();
        }

        [Test]
        public void Combo_HigherStreaksThrowMoreConfetti()
        {
            Assert.Less(ComboTracker.ConfettiCount(1), ComboTracker.ConfettiCount(2));
            Assert.Less(ComboTracker.ConfettiCount(2), ComboTracker.ConfettiCount(5));
            Assert.LessOrEqual(ComboTracker.ConfettiCount(50), 28);
        }

        [Test]
        public void Payoff_TrioNeverLocksInputOrDimsChrome()
        {
            var machine = new PayoffMachine();
            machine.BeginTrio();
            Assert.IsTrue(machine.Running);
            Assert.IsFalse(machine.LocksInput);
            Assert.IsTrue(PayoffMachine.UndoLit(true, false, false));
            Assert.IsTrue(PayoffMachine.HomeLit());
            Assert.IsTrue(PayoffMachine.BoosterLit(true, false, false));
            float t = 0f;
            int steps = 0;
            while (machine.Running && steps++ < 120)
            {
                machine.Tick(0.016f);
                t += 0.016f;
                Assert.IsFalse(machine.LocksInput, "trio payoff must not take the busy lock");
                Assert.IsTrue(PayoffMachine.UndoLit(true, false, false), "Undo must not flicker off");
                Assert.IsTrue(PayoffMachine.HomeLit(), "Home must not flicker off");
            }
            Assert.IsTrue(machine.Complete);
            Assert.IsFalse(machine.Running);
            Assert.Less(t, PayoffMachine.TotalSec + 0.2f);
            RuleChecks.PayoffMachineCompletesWithoutDeadlock();
        }

        [Test]
        public void Payoff_BoosterLockAlwaysReleases()
        {
            var machine = new PayoffMachine();
            machine.BeginBooster();
            Assert.IsTrue(machine.LocksInput);
            Assert.IsTrue(PayoffMachine.HomeLit());
            Assert.IsTrue(PayoffMachine.UndoLit(true, false, false));
            int steps = 0;
            while (machine.Running && steps++ < 120) machine.Tick(0.02f);
            Assert.IsTrue(machine.Complete);
            Assert.IsFalse(machine.LocksInput);
            machine.BeginBooster();
            machine.Finish();
            Assert.IsFalse(machine.LocksInput);
            Assert.AreEqual(PayoffPhase.Done, machine.Phase);
        }

        [Test]
        public void Payoff_ZeroDeltaDoesNotHangTheMachine()
        {
            var machine = new PayoffMachine();
            machine.BeginTrio();
            machine.Tick(0f);
            machine.Tick(-1f);
            Assert.IsTrue(machine.Running);
            machine.Finish();
            Assert.IsTrue(machine.Complete);
        }

        [TestCase(375, 667, 59f)]
        [TestCase(390, 844, 59f)]
        [TestCase(402, 874, 59f)]
        [TestCase(430, 932, 59f)]
        [TestCase(820, 1180, 0f)]
        [TestCase(820, 1180, 24f)]
        public void Combo_CalloutFitsPortrait(int width, int height, float inset)
        {
            Assert.IsTrue(ComboTracker.CalloutClearOfChrome(width, height, inset, ComboTracker.DefaultTrayY));
            float x, y, w, h;
            ComboTracker.CalloutLayout(width, height, inset, ComboTracker.DefaultTrayY, out x, out y, out w, out h);
            Assert.GreaterOrEqual(w, 200f);
            Assert.GreaterOrEqual(h, 80f);
            Assert.IsTrue(ComboTracker.CalloutClearOfChrome(width, height, inset, ComboTracker.DefaultTrayY, true));
            float capX, capY, capW, capH;
            ComboTracker.CalloutLayout(width, height, inset, ComboTracker.DefaultTrayY, true, out capX, out capY, out capW, out capH);
            Assert.Greater(capH, h);
            Assert.GreaterOrEqual(capY - capH * 0.5f, ComboTracker.DefaultTrayY + 64f);
            Assert.Less(y + h * 0.5f, ComboTracker.TitleY - ComboTracker.TitleH * 0.5f);
            float hx, hy, cx, cy, lx, ly;
            ComboTracker.HudRects(width, height, inset, out hx, out hy, out cx, out cy, out lx, out ly);
            Assert.IsFalse(ComboTracker.Overlaps(x, y, w, h, ComboTracker.TitleX, ComboTracker.TitleY,
                ComboTracker.TitleW, ComboTracker.TitleH, 8f));
            Assert.IsFalse(ComboTracker.Overlaps(x, y, w, h, hx, hy, ComboTracker.HudHomeS, ComboTracker.HudHomeS, 8f));
            Assert.IsFalse(ComboTracker.Overlaps(x, y, w, h, cx, cy, ComboTracker.HudPillW, ComboTracker.HudPillH, 8f));
            Assert.IsFalse(ComboTracker.Overlaps(x, y, w, h, lx, ly, ComboTracker.HudPillW, ComboTracker.HudPillH, 8f));
            if (width < 500)
                Assert.IsTrue(PortraitFit.PhoneLayout(width, height));
            else
                Assert.IsFalse(PortraitFit.PhoneLayout(width, height));
        }

        [Test]
        public void Combo_CalloutClearsHudAndTitleSuite()
        {
            RuleChecks.ComboCalloutClearsHudAndTitle();
        }

        [Test]
        public void Combo_FirstCaptionShowsOnceThenHides()
        {
            Assert.IsTrue(ComboTracker.ShouldShowFirstCaption(false, 2));
            Assert.IsFalse(ComboTracker.ShouldShowFirstCaption(true, 2));
            Assert.IsFalse(ComboTracker.ShouldShowFirstCaption(false, 1));
            Assert.AreEqual("Combo! Two matches in a row.", ComboTracker.FirstCaption);
            Assert.AreEqual("lotloop.combo.caption", ComboTracker.FirstCaptionPref);
            RuleChecks.ComboPillAndFirstCaption();
        }

        [Test]
        public void Combo_PillHasNavyBackingAndGoldRim()
        {
            var text = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/CarMatchApp.cs"));
            StringAssert.Contains("ComboRim", text);
            StringAssert.Contains("ComboBody", text);
            StringAssert.Contains("ComboCaption", text);
            StringAssert.Contains("ComboTracker.FirstCaption", text);
            StringAssert.Contains("ComboTracker.ShouldShowFirstCaption", text);
            StringAssert.Contains("new Color(0.08f, 0.12f, 0.24f, 0.96f)", text);
            StringAssert.Contains("new Color(1f, 0.86f, 0.28f, 1f)", text);
            StringAssert.DoesNotContain("ComboCallout\", new Vector2(fromX, fromY), new Vector2(w, h));\n            var img = _comboPill.gameObject.AddComponent<Image>();", text);
        }

        [Test]
        public void Payoff_EffectsNeverShakeOrScalePulse()
        {
            var root = Path.Combine(Application.dataPath, "_Project/Scripts/App");
            foreach (var name in new[] { "PayoffEffects.cs" })
            {
                var text = File.ReadAllText(Path.Combine(root, name));
                StringAssert.DoesNotContain("Shake(", text, name);
                StringAssert.DoesNotContain("UiShake", text, name);
                StringAssert.DoesNotContain("localScale", text, name);
                StringAssert.DoesNotContain("orthographicSize", text, name);
            }
            var pop = File.ReadAllText(Path.Combine(root, "CarMatchApp.cs"));
            StringAssert.Contains("PayoffEffects.TrioPayoff", pop);
            StringAssert.Contains("PlayPitched(Sfx.MatchClear", pop);
            StringAssert.Contains("ComboTracker.PitchFor", pop);
            StringAssert.DoesNotContain("set[i].localScale", pop);
        }

        [Test]
        public void Payoff_ShuffleAndSuperStayBusyUntilTheFxEnds()
        {
            var text = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/CarMatchApp.cs"));
            StringAssert.Contains("IEnumerator ShuffleFx", text);
            StringAssert.Contains("PayoffEffects.PaintDust", text);
            var dust = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/PayoffEffects.cs"));
            StringAssert.Contains("new Vector2(40f, 40f)", dust);
            StringAssert.Contains("PaintSwirl", dust);
            StringAssert.Contains("c.a = 0.95f", dust);
            StringAssert.Contains("PayoffEffects.SuperSpotlight", text);
            StringAssert.Contains("PayoffEffects.SuperPullOut", text);
            StringAssert.Contains("PayoffEffects.WinRibbon", text);
            StringAssert.Contains("button.interactable = legal && _board != null && !_board.Won && !_board.Failed;", text);
            StringAssert.Contains("home.interactable = true;", text);
        }

        [Test]
        public void Payoff_ComboWinTransitionCancelsCleanly()
        {
            RuleChecks.ComboWinTransitionCancelsPayoffs();
            var combo = new ComboTracker();
            var guard = new PayoffGuard();
            combo.NoteClear();
            combo.Tick(0.2f);
            Assert.AreEqual(2, combo.NoteClear());
            int stamp = guard.Stamp();
            combo.Reset();
            guard.Cancel();
            Assert.AreEqual(0, combo.Streak);
            Assert.IsFalse(guard.Alive(stamp));
            Assert.IsTrue(guard.Alive(guard.Stamp()));
        }

        [Test]
        public void Payoff_CoroutinesNullCheckDestroyedObjects()
        {
            var fx = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/PayoffEffects.cs"));
            StringAssert.Contains("if (pill == null || !Live(guard, stamp)) yield break;", fx);
            StringAssert.Contains("if (pill == null || group == null || !Live(guard, stamp)) yield break;", fx);
            StringAssert.Contains("if (parent == null || !Live(guard, stamp)) yield break;", fx);
            StringAssert.Contains("if (imgs[i] == null) continue;", fx);
            StringAssert.Contains("if (parent == null) return null;", fx);
            var app = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/CarMatchApp.cs"));
            StringAssert.Contains("void CancelActivePayoffs()", app);
            StringAssert.Contains("_payoffGuard.Cancel()", app);
            StringAssert.Contains("CancelActivePayoffs();", app);
            var audio = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/AudioManager.cs"));
            StringAssert.Contains("if (src == null) return;", audio);
        }
    }
}
