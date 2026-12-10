using System;
using System.Globalization;
using FluffyClimbers.Economy;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// When a guest is reminded to sign in with Google (Bug List 1, B1.c; since 2026-12-10 the pop-up shown is the sign-in notice itself, <see cref="SignInNotice"/>: Privacy Policy,
    /// "Agree and sign in", "Not now" - no detour through Settings). Timing: only after the player completed a level, only while still a guest (never when signed in; also not in a
    /// build without sign-in), at most once every 3 calendar days (UTC date of <see cref="SaveData.LastGooglePromptUtc"/>), at most once per app session, and only on Home
    /// (never during a run). The rules are pure and unit-tested.
    /// </summary>
    public static class GoogleConnectPrompt
    {
        /// <summary>Calendar days that must pass between two prompts (the day of the last prompt does not count).</summary>
        public const int MinDaysBetween = 3;

        /// <summary>True from the first prompt on until the app restarts: one prompt per session.</summary>
        public static bool ShownThisSession;

        /// <summary>Tests turn the automatic prompt on Home off so the Home audit sees the plain Home screen.</summary>
        public static bool AutoShow = true;

        public static void ResetForTests() { ShownThisSession = false; AutoShow = true; }

        /// <summary>True once any level has been completed in ANY Gameplay setting (the first finished run; stars and clears are kept per setting since Final Change 1).</summary>
        public static bool HasCompletedALevel(SaveData data)
        {
            if (data == null || data.Levels == null) return false;
            foreach (LevelProgress p in data.Levels.Values)
                if (p != null && p.ClearedAny()) return true;
            return false;
        }

        /// <summary>Whole UTC calendar days from the last prompt to now; a very large number when it was never shown or the stamp is unreadable.</summary>
        public static int DaysSinceLastPrompt(string lastUtc, DateTime utcNow)
        {
            DateTime last;
            if (string.IsNullOrEmpty(lastUtc) || !DateTime.TryParse(lastUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out last)) return int.MaxValue;
            return (int)(utcNow.ToUniversalTime().Date - last.ToUniversalTime().Date).TotalDays;
        }

        /// <summary>The full rule. <paramref name="state"/> must be Guest; <paramref name="shownThisSession"/> is the session flag.</summary>
        public static bool ShouldShow(SaveData data, AccountPopup.State state, bool shownThisSession, DateTime utcNow)
        {
            if (data == null || shownThisSession) return false;
            if (state != AccountPopup.State.Guest) return false;
            if (!HasCompletedALevel(data)) return false;
            int days = DaysSinceLastPrompt(data.LastGooglePromptUtc, utcNow);
            return days >= MinDaysBetween || days < 0;   // a clock set back never locks the prompt away for good
        }

        /// <summary>Back key (Android back = Escape in the Input System) dismisses the pop-up like Later.</summary>
        internal sealed class BackKey : MonoBehaviour
        {
            public Action OnBack;

            void Update()
            {
                Keyboard kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame && OnBack != null) OnBack();
            }
        }
    }
}
