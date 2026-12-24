using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CarMatch.Tests
{
    public class LotRulesTests
    {
        [TestCase(375, 667, 59, false)]
        [TestCase(375, 667, 0, true)]
        [TestCase(402, 874, 59, false)]
        [TestCase(820, 1180, 0, true)]
        [TestCase(820, 1180, 24, false)]
        public void LevelTitleClearsHudAndLot(int width, int height, int topPx, bool keepCenter)
        {
            PortraitFit.CanvasSize(width, height, out _, out float canvasH);
            // Test a literal zero inset without the phone notch fallback.
            float inset = topPx / (float)height * canvasH;
            PortraitFit.FitLevelTitle(canvasH, inset, out float y, out float h);
            Assert.GreaterOrEqual(h, 90f);
            if (keepCenter) Assert.AreEqual(740f, y);
            float top = y + h * 0.5f;
            float bottom = y - h * 0.5f;
            float safeTop = canvasH * 0.5f - inset;
            float pillBottom = safeTop - PortraitFit.PlayPillOffset - PortraitFit.PaintedPillHeight * 0.5f;
            Assert.Greater(pillBottom - top, 0f, "Coins and Lives");
            Assert.Greater(safeTop - PortraitFit.PlayHomeOffset - LotCoach.MinTapUnits * 0.5f - top, 0f, "HomeHouse");
            foreach (float lift in new[] { 0f, 100f })
            {
                float cells = PortraitFit.PlayBoardHeight(lift, bottom);
                Assert.Greater(cells, 0f);
                float curb = PortraitFit.LotBase + lift + cells + PortraitFit.LotAboveCells;
                Assert.Greater(bottom - curb, 0f, "Lot curb");
            }
        }

        static string Json()
        {
            return File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/levels.json"));
        }

        [Test]
        public void MatchLogic_ThreeOfAColorClear()
        {
            RuleChecks.MatchThreeClears();
        }

        [Test]
        public void Bar_InsertsAfterSameColorAndSlides()
        {
            RuleChecks.BarKeepsColorsGrouped();
        }

        [Test]
        public void Progression_WinOpensExactlyTheNextLevel()
        {
            RuleChecks.ProgressionNeverSkips();
        }

        [Test]
        public void BarOverflow_SeventhCarFails()
        {
            RuleChecks.SeventhCarFails();
        }

        [Test]
        public void BarOverflow_MatchOnTheSeventhDoesNotFail()
        {
            RuleChecks.MatchOnSeventhDoesNotFail();
        }

        [Test]
        public void HiddenCars_RevealWhenUncovered()
        {
            RuleChecks.HiddenRevealsWhenUncovered();
        }

        [Test]
        public void Tunnels_BlockUntilTheQueueIsEmpty()
        {
            RuleChecks.TunnelBlocksUntilEmpty();
        }

        [Test]
        public void SideLots_WaitForAClearPath()
        {
            RuleChecks.SideLotWaitsForAClearPath();
        }

        [Test]
        public void Boosters_UndoRestoresTheBoard()
        {
            RuleChecks.UndoRestoresThePreviousBoard();
        }

        [Test]
        public void Boosters_SuperUndoReturnsThreeCars()
        {
            RuleChecks.SuperUndoReturnsThreeCars();
        }

        [Test]
        public void Boosters_ContinueClearsAFullBar()
        {
            RuleChecks.ContinueUndoesAFullBar();
        }

        [Test]
        public void Boosters_SolverSkipsTheParkingStrip()
        {
            RuleChecks.SolverSkipsTheParkingStrip();
        }

        [Test]
        public void Ads_InterstitialPlan()
        {
            RuleChecks.InterstitialPlanChecks();
        }

        [Test]
        public void Levels_DifficultyKeepsRising()
        {
            RuleChecks.DifficultyCurveRises(Json());
        }

        [Test]
        public void Boosters_ShuffleKeepsColorCounts()
        {
            RuleChecks.ShuffleKeepsColorCounts();
        }

        [Test]
        public void Boosters_ShuffleRefusesWhenNothingCanChange()
        {
            RuleChecks.ShuffleRefusesWhenNothingCanChange();
        }

        [Test]
        public void Lanes_BackOfLaneCannotExit()
        {
            RuleChecks.BackOfLaneCannotExit();
        }

        [Test]
        public void Idle_AliveLoopNeverBlocksInput()
        {
            RuleChecks.IdleLoopNeverBlocksInput();
        }

        [Test]
        public void Garages_RefillWhenSpotsClear()
        {
            RuleChecks.GarageRefillsWhenSpotsClear();
        }

        [Test]
        public void Taps_RapidMultiTap()
        {
            RuleChecks.RapidMultiTap();
        }

        [Test]
        public void Taps_ReservedSlotsMatchInOrder()
        {
            RuleChecks.ReservedSlotsMatchInOrder();
        }

        [Test]
        public void Taps_ReservedSlotsCountTowardFail()
        {
            RuleChecks.ReservedSlotsCountTowardFail();
        }

        [Test]
        public void Boosters_MagnetPullsASetOfThree()
        {
            RuleChecks.MagnetPullsASetOfThree();
        }

        [Test]
        public void Boosters_ShuffleSuperMagnetOnEveryLevel()
        {
            RuleChecks.BoostersOnEveryLevel(Json());
        }

        [Test]
        public void Levels_NoTwoShareALayout()
        {
            RuleChecks.LevelsAreUnique(Json());
        }

        [Test]
        public void Boosters_EachIsFreeOnceThenPriced()
        {
            RuleChecks.EachBoosterOnceFree();
        }

        [Test]
        public void Boosters_MagnetLeavesParkedCarsInPlace()
        {
            RuleChecks.MagnetClosesLaneGaps();
        }

        [Test]
        public void MysteryBoxes_BreakNextToAMatch()
        {
            RuleChecks.MysteryBoxBreaksNextToAMatch();
        }

        [Test]
        public void Levels_EveryTenthIsSuperHard()
        {
            RuleChecks.SuperHardEveryTenth(Json());
        }

        [Test]
        public void Boosters_SuperClearsASet()
        {
            RuleChecks.SuperClearsASet();
        }

        [Test]
        public void Eyes_OpenOnlyWhenTheExitIsClear()
        {
            RuleChecks.OpenEyesOnlyOnAClearExit();
        }

        [Test]
        public void Headings_FollowTheNearestDirection()
        {
            RuleChecks.HeadingUsesTheNearestDirection();
        }

        [Test]
        public void Economy_OnlyWinsPay()
        {
            RuleChecks.OnlyWinsPay();
        }

        [Test]
        public void Economy_LoseGivesNoCoins()
        {
            RuleChecks.LoseGivesNoCoins();
        }

        [Test]
        public void Economy_LivesSpendAndRegen()
        {
            RuleChecks.LivesSpendAndRegen();
        }

        [Test]
        public void Levels_NoEmptyStartingCells()
        {
            RuleChecks.NoEmptyStartingCells(Json());
        }

        [Test]
        public void Levels_AreSolvable()
        {
            RuleChecks.AllLevelsSolvable(Json());
        }

        [Test]
        public void Lanes_SidewaysExitWhenTheNextStallIsOpen()
        {
            RuleChecks.SidewaysExitWhenTheNextStallIsOpen();
        }

        [Test]
        public void Lanes_BackwardPathStaysBlocked()
        {
            RuleChecks.BackwardPathStaysBlocked();
        }

        [Test]
        public void Tutorial_Level1MatchThenReleases()
        {
            RuleChecks.Level1TutorialMatchesThreeThenReleases(Json());
        }

        [Test]
        public void Coach_LessonsTriggerOnTheirLevels()
        {
            RuleChecks.CoachLessonsTriggerOnTheirLevels();
        }

        [Test]
        public void Levels_EarlyRampStaysOnTheFrontRow()
        {
            RuleChecks.EarlyLevelsStayOnTheFrontRow(Json());
        }

        [Test]
        public void SuperGlove_820UsesFullPoseAtPartialCanvasBlend()
        {
            float wide = PortraitFit.Wide(820f, 1180f);
            Assert.AreEqual(125f / 177f, wide, 0.00001f);
            PortraitFit.SuperPose(wide, 100f, 1f, out float size, out float degrees,
                out float dx, out float glide, out float blend);
            Assert.AreEqual(1f, blend);
            Assert.AreEqual(50f, size);
            Assert.AreEqual(45f, degrees);
            Assert.AreEqual(-3f, dx);
            Assert.AreEqual(2f, glide);
        }

        [TestCase(820, 1180, 200f)]
        [TestCase(820, 1180, 156f)]
        [TestCase(768, 1024, 200f)]
        [TestCase(720, 1180, 200f)]
        public void SuperGlove_WideGlideAndHoverStayAboveSafeBand(int width, int height, float buttonH)
        {
            PortraitFit.CanvasSize(width, height, out _, out float canvasH);
            float pixel = canvasH / height;
            float wide = PortraitFit.Wide(width, height);
            float normal = PortraitFit.GloveHeight(canvasH, wide);
            float row = PortraitFit.WideBoosterBase(canvasH, wide, pixel, 0f, buttonH);
            float center = row + buttonH * 0.5f;
            float tip = PortraitFit.SuperTipY(wide, center, buttonH, 22f, pixel);
            Assert.AreEqual(22f, center - 38f - tip, 0.001f); // Gap to the pill's lower edge.
            PortraitFit.SuperPose(wide, normal, pixel, out float size, out float degrees,
                out float dx, out float glide, out float blend);
            Assert.GreaterOrEqual(size, normal * 0.5f);
            Assert.That(degrees, Is.InRange(35f, 45f));
            PortraitFit.GloveBounds(size, 220f / 300f * 1.07f, 86f / 220f, 260f / 300f,
                1f, degrees, out float left, out float right, out float bottom, out _);
            float clearance = (tip + bottom) / pixel - 34f;
            Assert.GreaterOrEqual(clearance - glide / pixel, 2f);
            Assert.GreaterOrEqual(clearance - 2f, 2f);
            Assert.Greater(left + dx, -150f);
            Assert.Less(right + dx + 46f * Mathf.Sin(degrees * Mathf.Deg2Rad), 150f);
        }

        [TestCase(402, 874)]
        [TestCase(375, 812)]
        [TestCase(412, 915)]
        [TestCase(430, 932)]
        public void SuperGlove_PhonePoseIsUnchanged(int width, int height)
        {
            float wide = PortraitFit.Wide(width, height);
            PortraitFit.CanvasSize(width, height, out _, out float canvasH);
            float pixel = canvasH / height;
            Assert.AreEqual(-820f - 100f + 44f + 6f * pixel,
                PortraitFit.SuperTipY(wide, -820f, 200f, 22f, pixel));
            PortraitFit.SuperPose(wide, 100f, 1f,
                out float size, out float degrees,
                out float dx, out float glide, out float blend);
            Assert.AreEqual(2f, glide);
            Assert.AreEqual(65f, size);
            Assert.AreEqual(35f, degrees);
            Assert.AreEqual(0f, dx);
            Assert.AreEqual(0f, blend);
        }

        [Test]
        public void Glove_StaysInsidePortraitScreens()
        {
            RuleChecks.GloveStaysInsidePortraitScreens();
        }

        [Test]
        public void Ui_TapTargetsClear44Pt()
        {
            RuleChecks.TapTargetsClearThe44PtBar();
        }

        [Test]
        public void Plane_FliesOncePerLocalDay()
        {
            RuleChecks.UsaPlaneFliesOncePerLocalDay();
        }

        [Test]
        public void Lift_DropsThenRisesAndTicksTheBadge()
        {
            RuleChecks.DrivewayLiftDropsThenRises();
        }

        [Test]
        public void SideLots_SitOutsideEveryLane()
        {
            RuleChecks.SideLotsSitOutsideTheLot(Json());
        }

        [Test]
        public void Lift_IsTaughtOnItsLevelAndStep2PointsAtACar()
        {
            RuleChecks.UndergroundLiftIsTaughtOnItsLevel(Json());
        }

        [Test]
        public void Coach_LookMarkerMatchesFlockFive()
        {
            RuleChecks.LookMarkerIsTheFlockFivePin();
        }

        [Test]
        public void Layout_HintsStayInsidePortraitScreens()
        {
            RuleChecks.HintLessonsStayInsidePortraitScreens();
        }

        [Test]
        public void Layout_BaitMarkerFitsBetweenTrayAndUndo()
        {
            RuleChecks.BaitMarkerFitsBetweenTrayAndUndo();
        }

        [Test]
        public void Layout_TopInsetClearsThePhoneNotch()
        {
            RuleChecks.TopInsetClearsThePhoneNotch();
        }

        [Test]
        public void Coach_EveryLessonHasACaption()
        {
            RuleChecks.EveryLessonHasACaption();
        }

        [Test]
        public void Coach_Level4PointsAtTheFrontCarFirst()
        {
            RuleChecks.Level4PointsAtTheFrontCarFirst(Json());
        }

        [Test]
        public void Boosters_ArriveWithTheirLessons()
        {
            RuleChecks.BoostersArriveWithTheirLessons();
        }

        [Test]
        public void Taps_BlockedPathStopsAtTheBlocker()
        {
            RuleChecks.BlockedPathStopsAtTheBlocker();
        }

        [Test]
        public void Rewards_PaintSkinIsAFixedVisibleGoal()
        {
            RuleChecks.PaintSkinIsAFixedVisibleGoal();
        }

        [Test]
        public void Levels_BaitLevelIsFriendly()
        {
            RuleChecks.BaitLevelIsFriendly(Json());
        }

        [Test]
        public void Levels_TwoForkLevelsHaveATidyRoute()
        {
            RuleChecks.TwoForkLevelsHaveATidyRoute(Json());
        }

        [Test]
        public void Levels_OneIdeaPerLevel()
        {
            RuleChecks.OneIdeaPerLevel(Json());
        }

        [Test]
        public void Levels_SawtoothCurveForNewPlayers()
        {
            RuleChecks.SawtoothCurve(Json());
        }

        [Test]
        public void Motion_NoScaleOrShakeInTheNov10Code()
        {
            var file = System.IO.Path.Combine(UnityEngine.Application.dataPath, "_Project/Scripts/App/CarMatchApp.Nov10.cs");
            var text = System.IO.File.ReadAllText(file);
            StringAssert.DoesNotContain("localScale", text, "no zoom or scale pulse");
            StringAssert.DoesNotContain("Shake(", text, "no shake");
            StringAssert.DoesNotContain("Pulse>", text, "no pulse");
        }

        [Test]
        public void Levels_SuperHardEarnsTheLabel()
        {
            RuleChecks.SuperHardLevelsEarnTheLabel(Json());
        }

        [Test]
        public void Combo_WindowAccumulatesAndExpires()
        {
            RuleChecks.ComboWindowAccumulatesAndExpires();
        }

        [Test]
        public void Combo_PitchClamps()
        {
            RuleChecks.ComboPitchClamps();
        }

        [Test]
        public void Payoff_MachineCompletesWithoutDeadlock()
        {
            RuleChecks.PayoffMachineCompletesWithoutDeadlock();
        }

        [Test]
        public void Combo_CalloutClearsHudAndTitle()
        {
            RuleChecks.ComboCalloutClearsHudAndTitle();
        }

        [Test]
        public void Combo_PillAndFirstCaption()
        {
            RuleChecks.ComboPillAndFirstCaption();
        }

        [Test]
        public void Payoff_ComboWinTransitionCancelsCleanly()
        {
            RuleChecks.ComboWinTransitionCancelsPayoffs();
        }
    

        [Test]
        public void Drives_NoPathOverlapsAnOccupiedCell()
        {
            int routes = RouteChecks.NoPathOverlapsOccupiedCell(Json());
            Assert.Greater(routes, 100, "routes checked");
        }

        [Test]
        public void Drives_ReturnRoutesNeverCrossCars()
        {
            RouteChecks.ReturnRoutesNeverCrossCars();
        }

        [Test]
        public void Celebration_NeverScalesTheCameraOrBoard()
        {
            var root = System.IO.Path.Combine(UnityEngine.Application.dataPath, "_Project/Scripts/App");
            foreach (var file in System.IO.Directory.GetFiles(root, "*.cs"))
            {
                var text = System.IO.File.ReadAllText(file);
                StringAssert.DoesNotContain("UiShake", text, file);
                StringAssert.DoesNotContain("orthographicSize", text, file);
                StringAssert.DoesNotContain("fieldOfView", text, file);
                StringAssert.DoesNotContain("screenRt.localScale", text, file);
                StringAssert.DoesNotContain("UiArt.Get(\"glove\")", text, file + " uses the Flock Five glove, not the placeholder");
            }
        }

        [Test]
        public void Audio_WinJingleSkipsRandomPitch()
        {
            var file = System.IO.Path.Combine(UnityEngine.Application.dataPath, "_Project/Scripts/App/AudioManager.cs");
            var text = System.IO.File.ReadAllText(file);
            StringAssert.Contains("if (sfx == Sfx.Win) return 1f;", text);
            StringAssert.Contains("src.pitch = CuePitch(sfx, pitch,", text);
        }

        [Test]
        public void Spotlight_HoleIsClearAndEdgesFeatherSmoothly()
        {
            float cx = 540f, cy = 960f, hw = 150f, hh = 110f;
            Assert.AreEqual(0f, Spotlight.Alpha(cx, cy, cx, cy, hw, hh), 1e-4f, "target is fully lit");
            Assert.AreEqual(0f, Spotlight.Alpha(cx + hw * 0.9f, cy, cx, cy, hw, hh), 1e-4f, "inside the hole is lit");
            float far = Spotlight.Alpha(cx + hw + 400f, cy, cx, cy, hw, hh);
            Assert.AreEqual(Spotlight.MaxDim, far, 1e-4f, "far from the hole is the full dim");
            float prev = -1f;
            for (float d = 0f; d <= Spotlight.Feather + 10f; d += 4f)
            {
                float a = Spotlight.Alpha(cx + hw + d, cy, cx, cy, hw, hh);
                Assert.GreaterOrEqual(a, prev - 1e-5f, "dim only ever grows moving away from the hole");
                prev = a;
            }
            // Rounded corner: the corner of the bounding box is dimmer-or-equal vs the middle of the edge at equal outward offset.
            float corner = Spotlight.Alpha(cx + hw, cy + hh, cx, cy, hw, hh);
            Assert.Greater(corner, Spotlight.Alpha(cx + hw, cy, cx, cy, hw, hh), "corner is rounded, not a hard square");
        }

        [Test]
        public void Glove_FingertipLandsOnTheHoodBelowTheEyes()
        {
            PortraitFit.HoodTip(500f, 800f, 200f, 220f, out float x, out float y);
            Assert.Greater(x, 500f, "right of centre");
            Assert.Less(y, 800f - 200f * 0.15f, "well below the middle of the piece, which is where the eyes are");
            Assert.Greater(y, 800f - 200f * 0.5f, "still on the car");
        }

        [TestCase(1f)]
        [TestCase(2.5f)]
        public void Glove_HoodAndLiftShareSevenPixelBumperInset(float pixel)
        {
            PortraitFit.HoodTip(0f, 0f, 192f, 220f, out _, out float hood, pixel);
            PortraitFit.EdgeTip(0f, 0f, 192f, 220f, out _, out float lift, pixel);
            // Row 162 is 66 units below the sprite centre.
            Assert.AreEqual(-66f + 7f * pixel, hood, 0.001f);
            Assert.AreEqual(hood, lift, 0.001f);
        }

        [Test]
        public void PaintSkins_StripesLockUntilTenLevels()
        {
            Assert.IsTrue(PaintSkins.Locked(0, "stripes"));
            Assert.IsTrue(PaintSkins.Locked(9, "stripes"));
            Assert.IsFalse(PaintSkins.Locked(10, "stripes"));
            Assert.IsFalse(PaintSkins.Locked(25, "stripes"));
        }

        [TestCase(402f, 874f, 0.039f, 0.183f)]
        [TestCase(820f, 1180f, 0.017f, 0.212f)]
        public void Glove_TunnelTipRestsOnThePeekCarBumper(float width, float height, float dx, float drop)
        {
            PortraitFit.TunnelTip(500f, 800f, 200f, PortraitFit.Wide(width, height), out float x, out float y);
            Assert.AreEqual(500f + 200f * dx, x, 0.001f);
            Assert.AreEqual(800f - 200f * drop, y, 0.001f);
        }

        [Test]
        public void Glove_UndergroundTipRestsOnTheBumperBelowTheEyes()
        {
            PortraitFit.EdgeTip(0f, 0f, 200f, 200f, out float x, out float y);
            Assert.Greater(x, 0f, "a touch right of center, clear of the opening");
            Assert.Less(x, 200f * 0.25f, "on the bumper, not the corner");
            Assert.Less(y, -200f * 0.25f, "below the eyes");
            Assert.LessOrEqual(Mathf.Abs(x), 200f * 0.5f, "still touching the target");
            Assert.LessOrEqual(Mathf.Abs(y), 200f * 0.5f, "still touching the target");
        }
    }
}
