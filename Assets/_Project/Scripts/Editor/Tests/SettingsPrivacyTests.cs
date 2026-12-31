using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CarMatch.Tests
{
    public class SettingsPrivacyTests
    {
        [Test]
        public void HomeAndSettingsControlsFit()
        {
            RuleChecks.HomeAndSettingsControls();
        }

        [Test]
        public void Hud_OnlyCoinsGetAPlusButton()
        {
            var root = new GameObject("HudTest", typeof(RectTransform));
            root.SetActive(false);
            try
            {
                // The test assembly references Core. The HUD lives in Unity's default assembly.
                var appType = System.Type.GetType("CarMatch.CarMatchApp, Assembly-CSharp", true);
                var app = root.AddComponent(appType);
                var pill = appType.GetMethod("Pill",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                foreach (bool coins in new[] { false, true })
                    pill.Invoke(app, new object[] { root.transform, Vector2.zero, new Vector2(340f, 96f), null, "5", coins });
                Assert.IsNotNull(root.transform.Find("Lives"));
                Assert.IsNull(root.transform.Find("Lives/Plus"));
                Assert.IsNotNull(root.transform.Find("Coins/Plus"));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void SettingsCopy_IsCalmAndPassesTheAudit()
        {
            foreach (var line in SettingsCopy.UserFacingCopy())
            {
                Assert.IsFalse(CopyAudit.ContainsBannedPhrase(line), line);
                Assert.IsFalse(CopyAudit.LooksLikeEasyMathGate(line), line);
            }
            Assert.AreEqual("Open privacy policy in your browser?", SettingsCopy.PrivacyConfirm);
            Assert.AreEqual("Open", SettingsCopy.OpenButton);
            Assert.AreEqual("Cancel", SettingsCopy.CancelButton);
            Assert.AreEqual("https://zyxnfryx.github.io/zfx-legal/lot-loop-privacy.html", SettingsCopy.PrivacyUrl);
        }

        [Test]
        public void CopyAudit_FlagsBannedKidLanguageAndEasyMath()
        {
            Assert.IsTrue(CopyAudit.ContainsBannedPhrase("Ask a grown-up to continue"));
            Assert.IsTrue(CopyAudit.ContainsBannedPhrase("Please ask your parents"));
            Assert.IsTrue(CopyAudit.ContainsBannedPhrase("Show mom or dad"));
            Assert.IsTrue(CopyAudit.LooksLikeEasyMathGate("What is 12 + 13?"));
            Assert.IsTrue(CopyAudit.LooksLikeEasyMathGate("12+13"));
            Assert.IsFalse(CopyAudit.ContainsBannedPhrase("Open privacy policy in your browser?"));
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
            { 412f, 915f },
            { 820f, 1180f }
        };

        [Test]
        public void Layout_PrivacyConfirmFitsPhoneAndTablet()
        {
            for (int i = 0; i < Viewports.GetLength(0); i++)
            {
                float canvasW, canvasH;
                PrivacyConfirmLayout.CanvasSize(Viewports[i, 0], Viewports[i, 1], out canvasW, out canvasH);
                Assert.IsTrue(
                    PrivacyConfirmLayout.ButtonsInsidePanel(canvasW, canvasH),
                    Viewports[i, 0] + "x" + Viewports[i, 1] + " privacy confirm clips the panel");
                Assert.IsTrue(
                    PrivacyConfirmLayout.OpenClearOfCancel(canvasW, canvasH),
                    Viewports[i, 0] + "x" + Viewports[i, 1] + " Open overlaps Cancel or the title");
                var open = PrivacyConfirmLayout.Open(canvasW, canvasH);
                var cancel = PrivacyConfirmLayout.Cancel(canvasW, canvasH);
                Assert.Greater(open.Bottom, cancel.Top, "Open sits above Cancel");
            }
        }

        [Test]
        public void Layout_DimLayerStretchesInsteadOfHugeFixedSize()
        {
            var privacy = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/CarMatchApp.Gate.cs"));
            StringAssert.Contains("Stretch(_screen, \"PrivacyConfirm\")", privacy);
            StringAssert.Contains("Application.OpenURL(SettingsCopy.PrivacyUrl)", privacy);
            StringAssert.DoesNotContain("ParentalGate", privacy);
            StringAssert.DoesNotContain("Hold to Confirm", privacy);
            StringAssert.DoesNotContain("year you were born", privacy);
            StringAssert.DoesNotContain("4000f, 4000f", privacy);
            var settings = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/CarMatchApp.Nov10.cs"));
            StringAssert.Contains("Stretch(_screen, \"Settings\")", settings);
            StringAssert.DoesNotContain("4000f, 4000f", settings);
            StringAssert.DoesNotContain("ParentalGate", settings);
            StringAssert.DoesNotContain("SettingsRestore", settings);
            StringAssert.DoesNotContain("OpenRestorePurchases", settings);
            StringAssert.Contains("TODO(VIP): unhide Restore Purchases in Settings when VIP / IAP ships", settings);
        }

        [Test]
        public void Settings_HasNoRestorePurchasesAndPrivacyConfirmKeepsCoreButtons()
        {
            var session = new SettingsSession();
            session.OpenSettings();
            Assert.IsTrue(session.HasCoreButtons(), "fresh Settings has Sound, Privacy, Close");
            Assert.IsFalse(session.HasRestorePurchases(), "Settings has no Restore Purchases entry");
            Assert.IsFalse(session.Has("Restore Purchases"));

            session.OpenPrivacyConfirm();
            Assert.IsTrue(session.PrivacyConfirmOpen && session.SettingsOpen, "privacy confirm opens over Settings");
            session.CancelPrivacyConfirm();
            Assert.IsTrue(session.SettingsOpen && session.HasCoreButtons(), "Cancel returns to the full Settings set");
            Assert.IsTrue(session.Has(SettingsCopy.PrivacyButton));
            Assert.IsFalse(session.HasRestorePurchases(), "Cancel does not bring back Restore Purchases");

            session.OpenPrivacyConfirm();
            session.ConfirmOpenPrivacy();
            Assert.IsTrue(session.HasCoreButtons(), "Open leaves the full Settings set");
            Assert.IsTrue(session.Has("Sound: On") || session.Has("Sound: Off"));
            Assert.IsTrue(session.Has("Close"));
            Assert.IsFalse(session.HasRestorePurchases());
            CollectionAssert.AreEqual(
                SettingsSession.FreshButtons(false, false, true),
                session.Buttons);
            CollectionAssert.DoesNotContain(session.Buttons, "Restore Purchases");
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
        public void Settings_RowsStayPackedWithoutRestorePurchases()
        {
            for (int i = 0; i < Viewports.GetLength(0); i++)
            {
                float canvasW, canvasH;
                SettingsLayout.CanvasSize(Viewports[i, 0], Viewports[i, 1], out canvasW, out canvasH);
                Assert.Greater(canvasH, 10f);
                Assert.IsTrue(SettingsLayout.RowsPacked(canvasW, false), Viewports[i, 0] + "x" + Viewports[i, 1] + " Settings rows leave a gap or overlap");
                Assert.IsTrue(SettingsLayout.RowsPacked(canvasW, true), Viewports[i, 0] + "x" + Viewports[i, 1] + " striped Settings rows leave a gap or overlap");
                AssertRestoreToastClear(canvasW, false, Viewports[i, 0], Viewports[i, 1]);
                AssertRestoreToastClear(canvasW, true, Viewports[i, 0], Viewports[i, 1]);
            }

            var settings = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/CarMatchApp.Nov10.cs"));
            StringAssert.DoesNotContain("SettingsRestore", settings);
            StringAssert.DoesNotContain("RestoreButton", settings);
            var layout = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/Puzzle/SettingsLayout.cs"));
            StringAssert.DoesNotContain("RestoreLocal", layout);
            StringAssert.DoesNotContain("public static GateRect Restore(", layout);

            var vip = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/Vip.cs"));
            StringAssert.Contains("com.zfxgames.lotloop.vip", vip);
            StringAssert.Contains("TODO(VIP): unhide Restore Purchases in Settings when VIP / IAP ships", vip);
        }

        [Test]
        public void AdFlags_StayOnAndCommentsAreGeneralAudience()
        {
            var ads = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/App/LevelPlayAdService.cs"));
            StringAssert.Contains("LevelPlay.SetMetaData(\"is_child_directed\", \"true\");", ads);
            StringAssert.Contains("LevelPlay.SetMetaData(\"AdMob_TFCD\", \"true\");", ads);
            StringAssert.Contains("LevelPlay.SetMetaData(\"AdMob_TFUA\", \"true\");", ads);
            StringAssert.Contains("LevelPlay.SetMetaData(\"UnityAds_coppa\", \"true\");", ads);
            StringAssert.Contains("LevelPlay.SetMetaData(\"AppLovin_AgeRestrictedUser\", \"true\");", ads);
            StringAssert.Contains("general-audience", ads);
            StringAssert.Contains("family-safe", ads);
            StringAssert.DoesNotContain("Kid-directed", ads);
            StringAssert.DoesNotContain("directed to children", ads);

            var plist = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/Editor/IosAdPlist.cs"));
            StringAssert.Contains("NSUserTrackingUsageDescription", plist);
            StringAssert.Contains("root.values.Remove(\"NSUserTrackingUsageDescription\")", plist);
            StringAssert.Contains("family-safe", plist);
            StringAssert.DoesNotContain("Kid-directed", plist);
        }

        static void AssertRestoreToastClear(float canvasW, bool stripes, float screenW, float screenH)
        {
            string tag = screenW + "x" + screenH + (stripes ? " stripes" : "");
            Assert.IsTrue(SettingsLayout.RestoreToastClearOfSettings(canvasW, stripes), tag + " toast overlaps Settings");
            var start = SettingsLayout.RestoreToast(canvasW, stripes);
            var end = SettingsLayout.RestoreToastAfterRise(canvasW, stripes);
            Assert.IsFalse(start.Overlaps(SettingsLayout.Sound(canvasW, stripes)), tag + " toast overlaps Sound");
            Assert.IsFalse(start.Overlaps(SettingsLayout.Privacy(canvasW, stripes)), tag + " toast overlaps Privacy Policy");
            Assert.IsFalse(start.Overlaps(SettingsLayout.Close(canvasW, stripes)), tag + " toast overlaps Close");
            Assert.IsFalse(end.Overlaps(SettingsLayout.Sound(canvasW, stripes)), tag + " risen toast overlaps Sound");
            Assert.IsFalse(end.Overlaps(SettingsLayout.Close(canvasW, stripes)), tag + " risen toast overlaps Close");
            Assert.IsFalse(start.Overlaps(SettingsLayout.Stamp(canvasW, stripes)), tag + " toast overlaps Build stamp");
            Assert.Less(start.Top, SettingsLayout.Close(canvasW, stripes).Bottom, tag + " toast sits below Close");
            Assert.Greater(start.Bottom, SettingsLayout.Stamp(canvasW, stripes).Top, tag + " toast sits above the Build stamp");
        }
    }
}
