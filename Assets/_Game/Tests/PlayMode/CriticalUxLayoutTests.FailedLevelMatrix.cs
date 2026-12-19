using System.Collections;
using System.Collections.Generic;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static FluffyClimbers.Tests.UxHarness;

namespace FluffyClimbers.Tests
{
    /// <summary>
    /// Critical UX (owner 2026-12-19): EVERY text variant of the failed LEVEL pop-up (0 to 3 stars, 15/25/50/75 percent, cleared or not, singular and plural stars, big coin numbers,
    /// the daily limit, the short-run note, the limit combined with a clear) on 9:16, 9:19.5, 9:21 and 3:4, at 100 and 130 percent text, right- and left-handed.
    /// </summary>
    public partial class CriticalUxLayoutTests
    {
        [UnityTest]
        public IEnumerator FailedLevelMatrixAt100PercentRightHanded() { return FailedLevelMatrixAudit(100, false); }

        [UnityTest]
        public IEnumerator FailedLevelMatrixAt130PercentRightHanded() { return FailedLevelMatrixAudit(130, false); }

        [UnityTest]
        public IEnumerator FailedLevelMatrixAt100PercentLeftHanded() { return FailedLevelMatrixAudit(100, true); }

        [UnityTest]
        public IEnumerator FailedLevelMatrixAt130PercentLeftHanded() { return FailedLevelMatrixAudit(130, true); }

        static FailedRunInfo Variant(int stars, int percent, int coins, int gained, bool clear, bool limit = false, bool tooShort = false)
        {
            return new FailedRunInfo { Valid = true, Coins = coins, Percent = percent, StarsInRun = stars, StarsGained = gained, CountsAsClear = clear, DailyLimitReached = limit, TooShortForCoins = tooShort };
        }

        IEnumerator FailedLevelMatrixAudit(int textPercent, bool leftHanded)
        {
            GameSettings.TextPercent = textPercent;
            GameSettings.LeftHanded = leftHanded;
            GameSettings.ReducedMotion = true;
            GameSession.Progress.AddGems(500);
            var problems = new List<string>();
            GameSession.CurrentLevelId = "lvl_001_03";
            yield return Load("Run");
            var rc = Object.FindFirstObjectByType<RunController>();
            rc.Hud.SkipIntro();
            yield return null;
            rc.enabled = false;   // the run controller must not settle or rebuild the pop-up while the screens are audited
            rc.Session.State.Grounded = false;
            rc.Session.State.Y = Fx.FromInt(-200);
            rc.Session.Step(0);
            Assert.IsTrue(rc.Session.Over);

            var variants = new List<KeyValuePair<string, FailedRunInfo>>();
            int[] percents = { 15, 25, 50, 75 };
            for (int stars = 0; stars <= 3; stars++)
                for (int p = 0; p < percents.Length; p++)
                {
                    variants.Add(new KeyValuePair<string, FailedRunInfo>("s" + stars + "-p" + percents[p] + "-new", Variant(stars, percents[p], 1230, stars, stars >= 2)));
                    variants.Add(new KeyValuePair<string, FailedRunInfo>("s" + stars + "-p" + percents[p] + "-none", Variant(stars, percents[p], 30, 0, stars >= 2)));
                }
            variants.Add(new KeyValuePair<string, FailedRunInfo>("one-new-star", Variant(1, 25, 40, 1, false)));
            variants.Add(new KeyValuePair<string, FailedRunInfo>("big-coins", Variant(3, 75, 12345678, 3, true)));
            variants.Add(new KeyValuePair<string, FailedRunInfo>("limit-clear", Variant(3, 75, 0, 2, true, limit: true)));
            variants.Add(new KeyValuePair<string, FailedRunInfo>("limit-no-clear", Variant(1, 25, 0, 1, false, limit: true)));
            variants.Add(new KeyValuePair<string, FailedRunInfo>("too-short", Variant(0, 0, 0, 0, false, tooShort: true)));
            variants.Add(new KeyValuePair<string, FailedRunInfo>("too-short-and-limit", Variant(0, 0, 0, 0, false, limit: true, tooShort: true)));

            foreach (KeyValuePair<string, FailedRunInfo> v in variants)
            {
                FailedRunInfo info = v.Value;
                yield return CheckScreen("run-failed-matrix-" + v.Key, () => rc.Hud.ShowFailed(rc.Session, 500, true, info), problems, shots: false);
                RectTransform noteRt = FindRt(RunHud.CoinNoteName, FindRt("Overlay"));
                if (noteRt != null)
                {
                    Text t = noteRt.GetComponent<Text>();
                    if (t != null) Assert.AreEqual(FailedLevelSettlement.NoteText(info), t.text, v.Key + ": the note is the built-once text of the info");
                }
            }
            Report(problems);
        }
    }
}
