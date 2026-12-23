using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CarMatch.Tests
{
    public class ParentalGateTests
    {
        const int YearNow = 2026;

        [Test]
        public void Hold_RejectsShortPressAndAcceptsThreeSeconds()
        {
            Assert.IsFalse(ParentalGate.HoldComplete(0f));
            Assert.IsFalse(ParentalGate.HoldComplete(2.9f));
            Assert.IsTrue(ParentalGate.HoldComplete(3f));
            Assert.IsTrue(ParentalGate.HoldComplete(4.2f));
        }

        [Test]
        public void Year_RejectsChildEmptyAndEasyMath()
        {
            Assert.IsFalse(ParentalGate.AcceptYear("", YearNow));
            Assert.IsFalse(ParentalGate.AcceptYear("2018", YearNow), "a child birth year is rejected");
            Assert.IsFalse(ParentalGate.AcceptYear("2020", YearNow));
            Assert.IsFalse(ParentalGate.AcceptYear("12+13", YearNow));
            Assert.IsFalse(ParentalGate.AcceptYear("25", YearNow));
            Assert.IsFalse(ParentalGate.AcceptYear("abcd", YearNow));
            Assert.IsTrue(ParentalGate.ChildYearRejected("2016", YearNow));
        }

        [Test]
        public void Year_AcceptsAdultYearsAndNeverLocksOutRetries()
        {
            Assert.IsTrue(ParentalGate.AcceptYear("1990", YearNow));
            Assert.IsTrue(ParentalGate.AcceptYear(" 2008 ", YearNow), "age 18 in 2026");
            Assert.IsTrue(ParentalGate.AcceptYear("1940", YearNow));
            Assert.IsFalse(ParentalGate.AcceptYear("2009", YearNow), "age 17 is not adult");
            Assert.IsFalse(ParentalGate.AcceptYear("1890", YearNow), "implausible age stays rejected");
            // A failed try does not consume a lockout counter; the same adult year still works.
            Assert.IsFalse(ParentalGate.AcceptYear("2019", YearNow));
            Assert.IsTrue(ParentalGate.AcceptYear("1984", YearNow));
        }

        [Test]
        public void GateCopy_IsCalmAndPassesTheAudit()
        {
            foreach (var line in ParentalGate.UserFacingCopy())
            {
                Assert.IsFalse(CopyAudit.ContainsBannedPhrase(line), line);
                Assert.IsFalse(CopyAudit.LooksLikeEasyMathGate(line), line);
            }
            Assert.AreEqual("Confirm to continue", ParentalGate.Title);
            StringAssert.DoesNotContain("grown", ParentalGate.HoldPrompt.ToLowerInvariant());
        }

        [Test]
        public void CopyAudit_FlagsBannedKidLanguageAndEasyMath()
        {
            Assert.IsTrue(CopyAudit.ContainsBannedPhrase("Ask a grown-up to continue"));
            Assert.IsTrue(CopyAudit.ContainsBannedPhrase("Please ask your parents"));
            Assert.IsTrue(CopyAudit.ContainsBannedPhrase("Show mom or dad"));
            Assert.IsTrue(CopyAudit.LooksLikeEasyMathGate("What is 12 + 13?"));
            Assert.IsTrue(CopyAudit.LooksLikeEasyMathGate("12+13"));
            Assert.IsFalse(CopyAudit.ContainsBannedPhrase("Confirm to continue"));
            Assert.IsFalse(CopyAudit.LooksLikeEasyMathGate("Match 3 of the same color"));
        }

        [Test]
        public void CopyAudit_UserFacingScriptsHaveNoBannedPhrasesOrEasyMathGates()
        {
            var root = Path.Combine(Application.dataPath, "_Project/Scripts");
            var hits = new List<string>();
            foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                string norm = file.Replace('\\', '/');
                if (norm.Contains("/Editor/Tests/")) continue;
                if (norm.EndsWith("/CopyAudit.cs")) continue;
                var source = File.ReadAllText(file);
                foreach (var literal in CopyAudit.ExtractQuotedStrings(source))
                {
                    foreach (var hit in CopyAudit.HitsIn(literal))
                        hits.Add(Path.GetFileName(file) + ": " + hit);
                }
            }
            Assert.AreEqual(0, hits.Count, string.Join("\n", hits.ToArray()));
        }

        static readonly float[,] Viewports =
        {
            { 375f, 667f },
            { 402f, 874f },
            { 820f, 1180f }
        };

        [Test]
        public void Layout_ContinueStaysClearAfterRejectedYear()
        {
            Assert.IsTrue(ParentalGateLayout.YearStepKeepsContinue(true));
            Assert.IsFalse(ParentalGate.AcceptYear("2016", YearNow));
            for (int i = 0; i < Viewports.GetLength(0); i++)
            {
                float canvasW, canvasH;
                ParentalGateLayout.CanvasSize(Viewports[i, 0], Viewports[i, 1], out canvasW, out canvasH);
                Assert.IsTrue(
                    ParentalGateLayout.ContinueClearOfStatusAndCancel(canvasW, canvasH),
                    Viewports[i, 0] + "x" + Viewports[i, 1] + " Continue overlaps status or Cancel");
                var cont = ParentalGateLayout.Continue(canvasW, canvasH);
                var status = ParentalGateLayout.Status(canvasW, canvasH);
                var cancel = ParentalGateLayout.Cancel(canvasW, canvasH);
                Assert.Greater(status.Bottom, cont.Top, "status sits above Continue");
                Assert.Greater(cont.Bottom, cancel.Top, "Continue sits above Cancel");
                Assert.IsTrue(ParentalGateLayout.Panel(canvasW, canvasH).Contains(cont, 16f), "Continue stays inside the panel");
            }
        }

        [Test]
        public void Layout_CancelStaysInsidePanelOnShortPhone()
        {
            float canvasW, canvasH;
            ParentalGateLayout.CanvasSize(375f, 667f, out canvasW, out canvasH);
            Assert.IsTrue(ParentalGateLayout.CancelInsidePanel(canvasW, canvasH), "Cancel is clipped by the gate panel");
            var panel = ParentalGateLayout.Panel(canvasW, canvasH);
            var cancel = ParentalGateLayout.Cancel(canvasW, canvasH);
            Assert.GreaterOrEqual(cancel.Bottom, panel.Bottom + ParentalGateLayout.BottomPad);
        }

        [Test]
        public void Layout_SettingsHideWhileGateOrPrivacyOpen()
        {
            Assert.IsTrue(ParentalGateLayout.SettingsHiddenWhileCovered(true, false));
            Assert.IsTrue(ParentalGateLayout.SettingsHiddenWhileCovered(false, true));
            Assert.IsFalse(ParentalGateLayout.SettingsHiddenWhileCovered(false, false));
        }

        [Test]
        public void Layout_DimLayerStretchesInsteadOfHugeFixedSize()
        {
            var gate = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/CarMatchApp.Gate.cs"));
            StringAssert.Contains("Stretch(_screen, \"ParentalGate\")", gate);
            StringAssert.Contains("Stretch(_screen, \"PrivacyPanel\")", gate);
            StringAssert.DoesNotContain("4000f, 4000f", gate);
            StringAssert.Contains("HideSettingsForCover", gate);
            StringAssert.Contains("ShowGateContinue", gate);
            StringAssert.Contains("OpenSettings()", gate);
            var settings = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/CarMatchApp.Nov10.cs"));
            StringAssert.Contains("Stretch(_screen, \"Settings\")", settings);
            StringAssert.DoesNotContain("4000f, 4000f", settings);
        }

        [Test]
        public void Settings_ReturnFromGatePrivacyAndRestoreKeepsFullButtonSet()
        {
            var session = new SettingsSession();
            session.OpenSettings();
            Assert.IsTrue(session.HasCoreButtons(), "fresh Settings has Sound, Privacy, Restore, Close");

            session.OpenGate();
            session.PassGateToPrivacy();
            session.ClosePrivacy();
            Assert.IsTrue(session.SettingsOpen && session.HasCoreButtons(), "Privacy Close rebuilds the full Settings set");
            Assert.IsTrue(session.Has(ParentalGate.PrivacyButton));
            Assert.IsTrue(session.Has(ParentalGate.RestoreButton));

            session.OpenGate();
            session.PassGateToRestore();
            Assert.IsTrue(session.HasCoreButtons(), "Restore close rebuilds the full Settings set");

            session.OpenGate();
            session.CancelGate();
            Assert.IsTrue(session.Has("Sound: On") || session.Has("Sound: Off"));
            Assert.IsTrue(session.Has(ParentalGate.PrivacyButton), "Privacy Policy remains after Gate Cancel");
            Assert.IsTrue(session.Has(ParentalGate.RestoreButton), "Restore Purchases remains after Gate Cancel");
            Assert.IsTrue(session.Has("Close"));
            CollectionAssert.AreEqual(
                SettingsSession.FreshButtons(false, false, true),
                session.Buttons);
        }

        [Test]
        public void HomeBackdrop_IPadCoversFullCanvasWhilePhoneCoverStaysPortrait()
        {
            float phoneW, phoneH, ipadW, ipadH;
            PortraitFit.CanvasSize(375f, 667f, out phoneW, out phoneH);
            PortraitFit.CanvasSize(820f, 1180f, out ipadW, out ipadH);
            Assert.IsTrue(HomeBackdropFit.CoversCanvas(phoneW, phoneH));
            Assert.IsTrue(HomeBackdropFit.CoversCanvas(ipadW, ipadH));
            float w, h;
            HomeBackdropFit.Cover(ipadW, ipadH, out w, out h);
            Assert.GreaterOrEqual(w, ipadW - 0.01f, "iPad Home backdrop fills the wide canvas");
            Assert.IsFalse(HomeBackdropFit.WideViewport(375f, 667f));
            Assert.IsFalse(HomeBackdropFit.WideViewport(390f, 844f));
            Assert.IsFalse(HomeBackdropFit.WideViewport(402f, 874f));
            Assert.IsFalse(HomeBackdropFit.WideViewport(430f, 932f));
            Assert.IsTrue(HomeBackdropFit.WideViewport(820f, 1180f));
        }

        [Test]
        public void RestorePurchases_RebuildsSettingsThenShowsToastOnTop()
        {
            var session = new SettingsSession();
            session.OpenSettings();
            session.OpenGate();
            session.PassGateToRestore();
            Assert.IsTrue(session.HasCoreButtons(), "all 4 Settings buttons restored");
            Assert.IsTrue(session.RestoreToastAboveSettings(), "restore toast stays above Settings");

            var gate = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/CarMatchApp.Gate.cs"));
            int restore = gate.IndexOf("void FinishRestorePurchases()");
            Assert.Greater(restore, 0);
            int rebuild = gate.IndexOf("RestoreSettingsAfterCover();", restore);
            int toast = gate.IndexOf("Toast(", restore);
            Assert.Greater(rebuild, restore);
            Assert.Greater(toast, rebuild, "RestoreSettingsAfterCover runs before the restore toast");

            var app = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/CarMatchApp.cs"));
            int toastFn = app.IndexOf("void Toast(string message)");
            Assert.Greater(toastFn, 0);
            int sibling = app.IndexOf("rt.SetAsLastSibling();", toastFn);
            Assert.Greater(sibling, toastFn);

            var screen = new GameObject("Screen", typeof(RectTransform));
            var settings = new GameObject("Settings", typeof(RectTransform));
            var toastGo = new GameObject("Toast", typeof(RectTransform));
            settings.transform.SetParent(screen.transform, false);
            toastGo.transform.SetParent(screen.transform, false);
            settings.transform.SetAsLastSibling();
            toastGo.transform.SetAsLastSibling();
            try
            {
                Assert.IsTrue(toastGo.activeSelf);
                Assert.Greater(toastGo.transform.GetSiblingIndex(), settings.transform.GetSiblingIndex());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(screen);
            }
        }

        [Test]
        public void RestorePurchases_ToastClearsSettingsButtonsAndStamp()
        {
            float[,] viewports =
            {
                { 402f, 874f },
                { 412f, 915f },
                { 820f, 1180f }
            };
            for (int i = 0; i < viewports.GetLength(0); i++)
            {
                float canvasW, canvasH;
                SettingsLayout.CanvasSize(viewports[i, 0], viewports[i, 1], out canvasW, out canvasH);
                Assert.Greater(canvasH, 10f);
                AssertRestoreToastClear(canvasW, false, viewports[i, 0], viewports[i, 1]);
                AssertRestoreToastClear(canvasW, true, viewports[i, 0], viewports[i, 1]);
            }

            var app = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/CarMatchApp.cs"));
            StringAssert.Contains("SettingsLayout.RestoreToast", app);
            int toastFn = app.IndexOf("void Toast(string message)");
            Assert.Greater(toastFn, 0);
            int sibling = app.IndexOf("rt.SetAsLastSibling();", toastFn);
            Assert.Greater(sibling, toastFn);
        }

        static void AssertRestoreToastClear(float canvasW, bool stripes, float screenW, float screenH)
        {
            string tag = screenW + "x" + screenH + (stripes ? " stripes" : "");
            Assert.IsTrue(SettingsLayout.RestoreToastClearOfSettings(canvasW, stripes), tag + " toast overlaps Settings");
            var start = SettingsLayout.RestoreToast(canvasW, stripes);
            var end = SettingsLayout.RestoreToastAfterRise(canvasW, stripes);
            Assert.IsFalse(start.Overlaps(SettingsLayout.Sound(canvasW, stripes)), tag + " toast overlaps Sound");
            Assert.IsFalse(start.Overlaps(SettingsLayout.Privacy(canvasW, stripes)), tag + " toast overlaps Privacy Policy");
            Assert.IsFalse(start.Overlaps(SettingsLayout.Restore(canvasW, stripes)), tag + " toast overlaps Restore Purchases");
            Assert.IsFalse(start.Overlaps(SettingsLayout.Close(canvasW, stripes)), tag + " toast overlaps Close");
            Assert.IsFalse(end.Overlaps(SettingsLayout.Sound(canvasW, stripes)), tag + " risen toast overlaps Sound");
            Assert.IsFalse(end.Overlaps(SettingsLayout.Close(canvasW, stripes)), tag + " risen toast overlaps Close");
            Assert.IsFalse(start.Overlaps(SettingsLayout.Stamp(canvasW, stripes)), tag + " toast overlaps Build stamp");
            Assert.Less(start.Top, SettingsLayout.Close(canvasW, stripes).Bottom, tag + " toast sits below Close");
            Assert.Greater(start.Bottom, SettingsLayout.Stamp(canvasW, stripes).Top, tag + " toast sits above the Build stamp");
        }
    }
}
