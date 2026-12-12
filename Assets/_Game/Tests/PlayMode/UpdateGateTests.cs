using System;
using System.Collections;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace FluffyClimbers.Tests.PlayMode
{
    /// <summary>Forced update (owner 2026-12-12): card only when Play confirms a newer version; Close game, Back and a cancelled install close the game.</summary>
    public sealed class UpdateGateTests
    {
        int quits;

        [SetUp]
        public void SetUp()
        {
            GameSession.InitForTests(new MemorySaveStore());
            UpdateGate.Reset();
            quits = 0;
        }

        [TearDown]
        public void TearDown() { UpdateGate.Reset(); }

        static Func<Action<bool>, IEnumerator> Answer(bool value) { return done => Run(done, value); }
        static IEnumerator Run(Action<bool> done, bool value) { yield return null; done(value); }

        IEnumerator LoadHome(bool newer, Action<MetaController> then)
        {
            UpdateGate.CheckOverride = Answer(newer);
            SceneManager.LoadScene("Meta");
            yield return null;
            yield return null;
            var meta = UnityEngine.Object.FindFirstObjectByType<MetaController>();
            meta.QuitApp = () => quits++;
            meta.ShowMenu();
            for (int i = 0; i < 5; i++) yield return null;
            then(meta);
        }

        static Button Btn(string name)
        {
            foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) if (b.name == name) return b;
            return null;
        }

        [UnityTest]
        public IEnumerator NoCardWithoutANewerVersion()
        {
            yield return LoadHome(false, meta => Assert.IsFalse(meta.UpdatePromptOpen));
        }

        [UnityTest]
        public IEnumerator CloseGameAndBackCloseTheGame()
        {
            yield return LoadHome(true, meta =>
            {
                Assert.IsTrue(meta.UpdatePromptOpen);
                Btn(MetaController.UpdateCloseName).onClick.Invoke();
                Assert.AreEqual(1, quits);
                meta.HandleBack();
                Assert.AreEqual(2, quits, "Back closes the game too");
                Assert.IsTrue(meta.UpdatePromptOpen, "the card cannot be dismissed");
            });
        }

        [UnityTest]
        public IEnumerator CancellingTheInstallClosesTheGame()
        {
            UpdateGate.InstallOverride = Answer(false);
            yield return LoadHome(true, meta => Btn(MetaController.UpdateNowName).onClick.Invoke());
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(1, quits);
        }
    }
}
