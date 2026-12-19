using FluffyClimbers.Economy;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>Owner 2026-12-19: the cloud-save fingerprint also counts cleared (level, setting) pairs, not only stars.</summary>
    public class SaveFingerprintClearsTests
    {
        static SaveData Save() { return new SaveData(); }

        static LevelProgress Level(SaveData d, string id)
        {
            LevelProgress p;
            if (!d.Levels.TryGetValue(id, out p)) { p = new LevelProgress(); d.Levels[id] = p; }
            return p;
        }

        [Test]
        public void AClearWithoutANewStarChangesTheFingerprint()
        {
            var d = Save();
            Level(d, "a").AddClear(0, 1);
            string f = SaveSync.Fingerprint(d);
            Level(d, "b").AddClear(0, 0);
            Assert.AreNotEqual(f, SaveSync.Fingerprint(d));
        }

        [Test]
        public void AZeroStarCompletionChangesTheFingerprint()
        {
            var d = Save();
            string f0 = SaveSync.Fingerprint(d);
            Level(d, "a").AddClear(2, 0);
            Assert.AreNotEqual(f0, SaveSync.Fingerprint(d));
        }

        [Test]
        public void AFailedRunWithOwnedStarsThatBecomesAClearChangesTheFingerprint()
        {
            var d = Save();
            var p = Level(d, "a");
            p.AddStars(1, 3);   // failed run, 2 stars, no clear
            string f = SaveSync.Fingerprint(d);
            p.AddClear(1, 3);   // counts as a clear, repeats owned stars
            Assert.AreNotEqual(f, SaveSync.Fingerprint(d));
        }

        [Test]
        public void StarOnlySettingDiffersFromAClearedOne()
        {
            var a = Save(); var b = Save();
            Level(a, "a").AddStars(0, 1);
            Level(b, "a").AddClear(0, 1);
            Assert.AreNotEqual(SaveSync.Fingerprint(a), SaveSync.Fingerprint(b));
        }

        [Test]
        public void TwoEqualSavesHaveEqualFingerprints()
        {
            var a = Save(); var b = Save();
            Level(a, "a").AddClear(3, 7); Level(b, "a").AddClear(3, 7);
            Assert.AreEqual(SaveSync.Fingerprint(a), SaveSync.Fingerprint(b));
            Assert.AreEqual(SaveSync.Fingerprint(a), SaveSync.Fingerprint(a));
        }

        [Test]
        public void ClearsInDifferentSettingsOfTheSameLevelDiffer()
        {
            var a = Save(); var b = Save(); var c = Save();
            Level(a, "x").AddClear(0, 0);
            Level(b, "x").AddClear(0, 0); Level(b, "x").AddClear(1, 0);
            Level(c, "x").AddClear(1, 0);
            Assert.AreNotEqual(SaveSync.Fingerprint(a), SaveSync.Fingerprint(b));
            Assert.AreEqual(SaveSync.Fingerprint(a), SaveSync.Fingerprint(c), "same count, only the pair total is compared");
        }

        [Test]
        public void ARepeatClearOfTheSamePairChangesNothing()
        {
            var d = Save();
            Level(d, "a").AddClear(0, 1);
            string f = SaveSync.Fingerprint(d);
            Level(d, "a").AddClear(0, 1);
            Assert.AreEqual(f, SaveSync.Fingerprint(d));
        }
    }
}
