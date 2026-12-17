using System;
using FluffyClimbers.Economy;
using FluffyClimbers.Leaderboard;
using FluffyClimbers.Monetization;
using UnityEngine;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// The account state logic (owner issue 35.3, docs/35 section 8). Three states: SignedOut (never linked: only the editor, tests and development builds without sign-in get
    /// past the launch sign-in like this), SignedIn and Unavailable (this build cannot sign in at all). Settings shows <see cref="AccountSync.AccountLine"/> and Save Progress.
    /// </summary>
    public static class AccountPopup
    {
        public enum State { SignedOut, SignedIn, Unavailable }

        public const string UnavailableText = "Google sign-in is not available in this build.";
        public const string SaveLabel = "Save Progress";
        /// <summary>The two results of Save Progress (they replace the button label for a moment).</summary>
        public const string SavedText = SaveBackupRules.SavedText;
        public const string SaveFailedText = SaveBackupRules.SaveFailedText;

        // ---------------- pure logic ----------------

        /// <summary>A linked Google account is SignedIn (even offline); otherwise SignedOut, or Unavailable when this build cannot sign in at all.</summary>
        public static State StateFor(bool googleLinked, bool available)
        {
            if (googleLinked) return State.SignedIn;
            return available ? State.SignedOut : State.Unavailable;
        }

        public static State Current { get { return StateFor(AccountSync.IsGoogleMode, AccountSync.Account.IsAvailable); } }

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
                Debug.Log("[Settings] Save Progress: phone=Ok, no linked account (no cloud copies)");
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
