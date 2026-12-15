using System;
using FluffyClimbers.Economy;
using FluffyClimbers.Leaderboard;
using FluffyClimbers.Monetization;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The account state logic (owner issue 35.3, docs/35 section 8). Three states: Guest (Sign in with Google Play), SignedIn and Unavailable (a release build
    /// without the Google plugin). The pop-up and the round Home account button are gone; Settings holds the Google button and Save Progress. The state logic and
    /// texts are pure (unit-tested).
    /// </summary>
    public static class AccountPopup
    {
        public enum State { Guest, SignedIn, Unavailable }

        public const string UnavailableText = "Google sign-in is not available in this build.";
        public const string SignedOutText = "Signed out. Your progress stays on this device.";
        public const string SignInLabel = "Sign in with Google";
        public const string UnlinkLabel = "Unlink Google Account";
        public const string SaveLabel = "Save Progress";
        /// <summary>The two results of Save Progress (they replace the button label for a moment).</summary>
        public const string SavedText = SaveBackupRules.SavedText;
        public const string SaveFailedText = SaveBackupRules.SaveFailedText;

        // ---------------- pure logic ----------------

        /// <summary>A linked Google account is SignedIn (even offline); otherwise Guest, or Unavailable when this build cannot sign in at all.</summary>
        public static State StateFor(bool googleLinked, bool available)
        {
            if (googleLinked) return State.SignedIn;
            return available ? State.Guest : State.Unavailable;
        }

        public static State Current { get { return StateFor(AccountSync.IsGoogleMode, AccountSync.Account.IsAvailable); } }

        /// <summary>Label of the Google button in Settings: Sign in with Google (guest) or Unlink Google Account (signed in); "" when there is none (unavailable build).</summary>
        public static string SettingsButtonLabel(State state)
        {
            switch (state)
            {
                case State.SignedIn: return UnlinkLabel;
                case State.Guest: return SignInLabel;
                default: return "";
            }
        }

        /// <summary>The player-facing text after an action: the message when there is one, else a short success line.</summary>
        public static string ResultText(bool ok, string message)
        {
            if (!string.IsNullOrEmpty(message)) return message;
            return ok ? "Signed in." : "Something went wrong. Try again.";
        }

        /// <summary>Sign in (guest) or sign out (signed in): the one action shared by this pop-up and the Settings button. done(ok, text) runs once.</summary>
        public static void RunPrimary(State state, Action<bool, string> done)
        {
            switch (state)
            {
                case State.Guest:
                    AccountSync.SignInAndLink((ok, message) => { if (done != null) done(ok, ResultText(ok, message)); });
                    break;
                case State.SignedIn:
                    AccountSync.SignOut();
                    if (done != null) done(true, SignedOutText);
                    break;
                default:
                    if (done != null) done(false, UnavailableText);
                    break;
            }
        }

        /// <summary>
        /// Settings > Save Progress. The save is always written to this device first. A player linked to Google also pushes it to Google Saved Games
        /// (AccountSync.SyncNow, the SaveSync upload) and then to the Firebase backup copy. done(ok, text) runs once: text is only "Saved" (the phone save worked and,
        /// for a Google player, at least one cloud copy is ok) or "Save failed" (<see cref="SaveBackupRules.ResultText"/>); the per-target detail goes to the log only.
        /// </summary>
        public static void SaveProgress(ProgressService progress, Action<bool, string> done)
        {
            if (progress == null)
            {
                Debug.Log("[Settings] Save Progress: no progress to save");
                if (done != null) done(false, SaveFailedText);
                return;
            }
            try { progress.SaveLocalNow(); }
            catch (Exception e)
            {
                Debug.Log("[Settings] Save Progress: phone=Failed (" + e.Message + ")");
                if (done != null) done(false, SaveFailedText);
                return;
            }
            if (!AccountSync.IsGoogleMode)
            {
                Debug.Log("[Settings] Save Progress: phone=Ok, guest (no cloud copies)");
                if (done != null) done(true, SavedText);
                return;
            }
            // Final Bugs 1 item 12: two targets, reported separately. Google Saved Games first (also compares with the account save); then the Firebase backup copy, only when the device is in step with the account.
            AccountSync.SyncNow((ok, text) =>
            {
                SaveTargetResult google = ok ? SaveTargetResult.Ok : SaveTargetResult.Failed;
                AccountSync.BackupNow(firebase =>
                {
                    Debug.Log("[Settings] Save Progress: phone=Ok, google=" + google + " (" + text + "), firebase=" + firebase
                        + (firebase == SaveTargetResult.Failed ? " (" + SaveBackup.LastFailure + ")" : ""));
                    if (done == null) return;
                    done(SaveBackupRules.AnyOk(google, firebase), SaveBackupRules.ResultText(google, firebase));
                });
            });
        }
    }
}
