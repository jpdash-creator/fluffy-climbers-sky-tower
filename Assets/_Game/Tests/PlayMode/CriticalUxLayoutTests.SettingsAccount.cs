using System.Collections;
using System.Collections.Generic;
using System.Text;
using FluffyClimbers.Content;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Monetization;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static FluffyClimbers.Tests.UxHarness;

namespace FluffyClimbers.Tests
{
    /// <summary>Critical UX: the settings and admin pop-ups, the account and sign-in states, the legal pages and the settings scroll rules.</summary>
    public partial class CriticalUxLayoutTests
    {
        /// <summary>
        /// Settings (Bug List 1 B2): one compact popup. All five switch cells, the two value buttons, the Google button, Save Progress, Reset, Restore, the Admin icon and
        /// the version tap sit inside the panel (the content scrolls only when the panel is at its height cap), every target is at least 48 dp and at least 8 dp from its
        /// neighbours, and the popup is much shorter than the old screen. Also checks the Google button label per state and that Save Progress writes locally / to Google.
        /// </summary>
        [UnityTest]
        public IEnumerator SettingsPopupIsCompactAndEverythingStaysInside()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var problems = new List<string>();
            GameSettings.ShowDevRowsForTests = true;
            AccountScenario("guest");
            var holder = new RenderTexture[1];
            string[] names = { "SoundToggle", "MusicToggle", "HapticsToggle", "Reduced motionToggle", "Left-handedToggle", "Pace ghostToggle", "TextsizeButton", "Google", "SaveProgress", "NotificationsToggle", "Reset", "RestorePurchases", "PrivacyPolicy", "TermsOfUse", "Admin" };
            foreach (UxAspect a in Aspects)
            {
                UiKit.SafeAreaNormalized = () => FullSafe;
                meta.ShowSettings();
                yield return ApplyAspect(a, holder);
                yield return null;
                RectTransform panel = FindRt("Panel");
                RectTransform content = FindRt("Content");
                if (panel == null || content == null) { problems.Add(a.Name + ": settings popup (Panel/Content) missing"); continue; }
                Rect pb = CanvasBox(panel);
                if (pb.height > 1500f) problems.Add(a.Name + ": the settings popup is " + Mathf.RoundToInt(pb.height) + " tall, it must stay compact (under 1500)");
                ScrollRect sr = content.GetComponentInParent<ScrollRect>();
                if (sr != null) problems.Add(a.Name + ": Settings must not scroll (Bug List 6 item 7) but has a ScrollRect");
                if (FindRt("DifficultyButton", panel) != null) problems.Add(a.Name + ": the Difficulty row moved to the level screen (Bug List 6 item 6)");
                bool scrolls = false;   // never: the screen has no scroll view, so every item must sit inside the panel
                var boxes = new List<KeyValuePair<string, Rect>>();
                foreach (string n in names)
                {
                    RectTransform rt = FindRt(n, panel);
                    if (rt == null) { problems.Add(a.Name + ": " + n + " missing"); continue; }
                    Rect bb = CanvasBox(rt);
                    boxes.Add(new KeyValuePair<string, Rect>(n, bb));
                    if (bb.width < UiKit.MinTouchPx - 1f || bb.height < UiKit.MinTouchPx - 1f) problems.Add(a.Name + ": " + n + " below 48 dp");
                    if (!scrolls && (bb.xMin < pb.xMin || bb.xMax > pb.xMax || bb.yMin < pb.yMin || bb.yMax > pb.yMax)) problems.Add(a.Name + ": " + n + " leaves the popup " + pb);
                }
                for (int i = 0; i < boxes.Count; i++)
                    for (int j = i + 1; j < boxes.Count; j++)
                    {
                        Rect p = boxes[i].Value, q = boxes[j].Value;
                        float gap = Mathf.Max(Mathf.Max(p.xMin - q.xMax, q.xMin - p.xMax), Mathf.Max(p.yMin - q.yMax, q.yMin - p.yMax));
                        if (gap < UiKit.MinSpacingPx - 1f) problems.Add(a.Name + ": " + boxes[i].Key + " and " + boxes[j].Key + " are only " + Mathf.RoundToInt(gap) + " apart (needs 8 dp)");
                    }
                if (FindRt("Back") != null) problems.Add(a.Name + ": Settings has no Back button any more (the X closes it)");
                if (FindRt("RestorePurchases", panel) != null && FindRt("Reset", panel) != null && !(CanvasBox(FindRt("Reset", panel)).center.x < CanvasBox(FindRt("RestorePurchases", panel)).center.x))
                    problems.Add(a.Name + ": Reset and Restore are one row: Reset left, Restore right");
                RectTransform privacy = FindRt("PrivacyPolicy", panel), terms = FindRt("TermsOfUse", panel), restoreRt = FindRt("RestorePurchases", panel);
                if (privacy != null && terms != null && restoreRt != null)
                {
                    // owner 2026-11-09: the legal links are the last row, Privacy left and Terms right, directly under Reset / Restore
                    if (!(CanvasBox(privacy).center.x < CanvasBox(terms).center.x)) problems.Add(a.Name + ": Privacy and Terms are one row: Privacy left, Terms right");
                    if (!(CanvasBox(privacy).yMax <= CanvasBox(restoreRt).yMin + 1f)) problems.Add(a.Name + ": the Privacy / Terms row sits under Reset / Restore");
                    if (Mathf.Abs(CanvasBox(privacy).center.y - CanvasBox(terms).center.y) > 1f) problems.Add(a.Name + ": Privacy and Terms are not aligned");
                }
            }
            GameSettings.ShowDevRowsForTests = false;
            Restore(holder);
            Report(problems);
            AccountCleanup();
        }

        /// <summary>
        /// Owner 2026-11-09 (docs/47): the Privacy and Terms buttons open the hosted legal pages (https only) through LegalLinks.Opener, show the short words and
        /// tell screen readers that the browser opens. The cap rule stays pure: the fixed 1470 on a 3:4 canvas, the safe height minus the margins on a tall phone.
        /// </summary>
        [UnityTest]
        public IEnumerator SettingsPrivacyAndTermsButtonsOpenTheLegalPages()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            var opened = new List<string>();
            LegalLinks.Opener = url => opened.Add(url);
            try
            {
                AccountScenario("guest");
                meta.ShowSettings();
                yield return null;
                RectTransform privacy = FindRt("PrivacyPolicy"), terms = FindRt("TermsOfUse");
                Assert.IsNotNull(privacy, "Privacy button");
                Assert.IsNotNull(terms, "Terms button");
                Assert.AreEqual(LegalLinks.PrivacyA11y, privacy.GetComponent<A11yLabel>().Text);
                Assert.AreEqual(LegalLinks.TermsA11y, terms.GetComponent<A11yLabel>().Text);
                Assert.AreEqual(LegalLinks.PrivacyLabel, privacy.GetComponentInChildren<Text>().text);
                Assert.AreEqual(LegalLinks.TermsLabel, terms.GetComponentInChildren<Text>().text);
                privacy.GetComponent<Button>().onClick.Invoke();
                terms.GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual(2, opened.Count, "each tap opens exactly one page");
                Assert.AreEqual(LegalLinks.PrivacyUrl, opened[0]);
                Assert.AreEqual(LegalLinks.TermsUrl, opened[1]);
                Assert.IsTrue(LegalLinks.IsWebUrl(opened[0]) && LegalLinks.IsWebUrl(opened[1]), "https pages only");

                Assert.AreEqual(1470f, MetaController.SettingsCapFor(1660f), 0.01f, "3:4 canvas keeps the fixed cap");
                Assert.AreEqual(1471f, MetaController.SettingsCapFor(1663f), 0.01f, "the real 3:4 safe height is one unit above the fixed cap: still safe");
                Assert.AreEqual(1470f, MetaController.SettingsCapFor(1246f), 0.01f, "a short editor window keeps the fixed cap");
                Assert.AreEqual(1728f, MetaController.SettingsCapFor(1920f), 0.01f, "9:16 phone: safe height minus 96 above and below");
                Assert.AreEqual(1800f, MetaController.SettingsCapFor(2400f), 0.01f, "never above 1800");
            }
            finally
            {
                LegalLinks.ResetForTests();
                AccountCleanup();
            }
        }

        /// <summary>Google button: Sign in with Google (guest) or Unlink Google Account (signed in) with the existing sign-in logic; Save Progress: guest saves on the phone, signed in saves to the cloud too; the button says only Saved or Save failed.</summary>
        [UnityTest]
        public IEnumerator SettingsGoogleButtonAndSaveProgress()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            AccountScenario("guest");
            meta.ShowSettings();
            yield return null;
            Assert.AreEqual(AccountPopup.SignInLabel, FindRt("Google").GetComponent<A11yLabel>().Text, "guest: Sign in with Google");
            FindRt("SaveProgress").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(AccountPopup.SavedText, meta.SaveButtonTextForTests, "guest: Saved");
            Assert.IsFalse(AccountSync.IsGoogleMode);
            FindRt("Google").GetComponent<Button>().onClick.Invoke();   // the notice comes first
            yield return null;
            Assert.IsFalse(AccountSync.IsGoogleMode, "nothing is signed in before the notice is accepted");
            FindRt(SignInNotice.NotNowName).GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsFalse(AccountSync.IsGoogleMode, "Not now keeps the player a guest");
            FindRt("Google").GetComponent<Button>().onClick.Invoke();
            yield return null;
            FindRt(SignInNotice.AgreeName).GetComponent<Button>().onClick.Invoke();   // the stub signs in at once and Settings rebuilds
            yield return null;
            yield return null;
            Assert.IsTrue(AccountSync.IsSignedIn, "signed in after the tap");
            Assert.AreEqual(AccountPopup.UnlinkLabel, FindRt("Google").GetComponent<A11yLabel>().Text, "signed in: Unlink Google Account");
            FindRt("SaveProgress").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(AccountPopup.SavedText, meta.SaveButtonTextForTests, "signed in: Saved");
            FindRt("Google").GetComponent<Button>().onClick.Invoke();   // unlink
            yield return null;
            yield return null;
            Assert.IsFalse(AccountSync.IsGoogleMode, "guest again after Unlink");
            Assert.AreEqual(AccountPopup.SignInLabel, FindRt("Google").GetComponent<A11yLabel>().Text);
            AccountCleanup();
        }

        /// <summary>The Admin popup: System Test master switch first, a PROD READY / TEST MODE pill, test rows disabled while it is off, and OFF clears every test switch.</summary>
        [UnityTest]
        public IEnumerator AdminPopupSystemTestMasterSwitch()
        {
            yield return Load("Meta");
            var meta = Object.FindFirstObjectByType<MetaController>();
            AdminScenario(false);
            meta.ShowSettings();
            meta.ShowAdmin();
            yield return null;
            Assert.AreEqual(AdminAccess.PillText(false), FindRt("StatusPill").GetComponentInChildren<Text>().text, "System Test off: PROD READY");
            RectTransform master = FindRt("System TestToggle"), game = FindRt("Game TestToggle");
            Assert.IsNotNull(master);
            Assert.IsNotNull(game);
            Assert.Greater(CanvasBox(game).yMax, 0f);
            Assert.Greater(CanvasBox(master).yMin, CanvasBox(game).yMax - 1f, "System Test sits above Game Test");
            Assert.IsFalse(game.GetComponentInParent<CanvasGroup>().interactable, "Game Test is disabled while System Test is off");
            Assert.IsNull(FindRt("Big_walletButton"), "no test tools while System Test is off");
            Assert.IsNull(FindRt("Main_rewards_OFFButton"), "no Main rewards test button while System Test is off");
            master.GetComponent<Button>().onClick.Invoke();   // System Test on
            yield return null;
            yield return null;
            Assert.IsTrue(GameSettings.SystemTest);
            Assert.AreEqual(AdminAccess.PillText(true), FindRt("StatusPill").GetComponentInChildren<Text>().text, "System Test on: TEST MODE");
            FindRt("Shop TestToggle").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            Assert.IsTrue(GameSettings.ShopTest);
            Assert.IsNotNull(FindRt("Big_walletButton"), "Shop Test on: its tools show");
            Assert.IsNotNull(FindRt("Main_rewards_OFFButton"), "System Test on: the Main rewards test button shows (Game Test group)");
            FindRt("System TestToggle").GetComponent<Button>().onClick.Invoke();   // System Test off again: everything off
            yield return null;
            yield return null;
            Assert.IsFalse(GameSettings.SystemTest);
            Assert.IsFalse(GameSettings.ShopTest);
            Assert.IsFalse(GameSettings.GameJumpTest);
            Assert.IsFalse(GameSettings.CharacterTest);
            Assert.IsNull(FindRt("Big_walletButton"));
            AdminCleanup();
        }

        /// <summary>Tests: an install where the admin code was accepted (so the test switches are real), with System Test on or off and optionally every sub switch on.</summary>
        static void AdminScenario(bool systemTest, bool subSwitches = true)
        {
            PlayerPrefs.SetInt("settings.adminunlocked", 1);
            GameSettings.SystemTest = systemTest;
            if (!systemTest) return;
            GameSettings.GameJumpTest = subSwitches;
            GameSettings.ShopTest = subSwitches;
            GameSettings.CharacterTest = subSwitches;
        }

        static void AdminCleanup()
        {
            foreach (string k in new[] { "settings.adminunlocked", "settings.systemtest", "settings.gamejumptest", "settings.shoptest", "settings.charactertest" }) PlayerPrefs.DeleteKey(k);
            GameSettings.ApplyFlags();
        }
        /// <summary>Puts the account layer in one of three states: "guest" (stub available), "signed-in" (stub signed in as Test Player, save linked) or "unavailable" (release build without the plugin).</summary>
        static void AccountScenario(string which)
        {
            ProgressService p = GameSession.Progress;
            AccountSync.Hook(p);
            if (which == "unavailable") { Services.Account = new UnavailableAccountService(); p.SetAccount("guest", ""); return; }
            var stub = new StubAccountService { UseMemoryOnly = true };
            Services.Account = stub;
            if (which == "signed-in") { stub.SignIn(null); p.SetAccount("google", stub.PlayerId); }
            else p.SetAccount("guest", "");
        }

        static void AccountCleanup()
        {
            GameSession.Progress.SetAccount("guest", "");
            Services.Account = null;   // back to the default (stub in the editor)
            AccountSync.ResetForTests();
        }

        /// <summary>Settings (Bug List 6 item 7): no ScrollRect anywhere, every row inside the popup, at 100 and 130 percent text on every aspect and with a notch.</summary>
        [UnityTest]
        public IEnumerator SettingsHasNoScrollViewAndFitsAt130Percent()
        {
            foreach (int percent in new[] { 100, 130 })
            {
                GameSettings.TextPercent = percent;
                yield return Load("Meta");
                var meta = Object.FindFirstObjectByType<MetaController>();
                var problems = new List<string>();
                GameSettings.ShowDevRowsForTests = true;
                AccountScenario("guest");
                yield return CheckScreen("settings-" + percent, () => meta.ShowSettings(), problems);
                meta.ShowSettings();
                yield return null;
                RectTransform panel = FindRt("Panel");
                Assert.IsNotNull(panel);
                Assert.AreEqual(0, panel.GetComponentsInChildren<ScrollRect>(true).Length, "Settings has no ScrollRect at " + percent + " percent");
                Assert.IsNull(panel.GetComponentInParent<ScrollRect>(), "Settings sits in no scroll view");
                Assert.IsNull(FindRt("DifficultyButton", panel), "no Difficulty row in Settings");
                GameSettings.ShowDevRowsForTests = false;
                AccountCleanup();
                Report(problems);
            }
        }
    }
}
