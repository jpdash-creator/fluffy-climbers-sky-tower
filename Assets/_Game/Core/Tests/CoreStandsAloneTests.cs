using System;
using System.IO;
using FluffyClimbers.Economy;
using FluffyClimbers.Gameplay;
using FluffyClimbers.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace FluffyCore.Tests
{
    /// <summary>
    /// Proof that the core assemblies stand alone. This assembly references ONLY core assemblies (FluffyCore.Sim, Economy, Services, Ui), never a game assembly:
    /// if a game dependency crept into the core, or a test here needed one, this assembly stops compiling. The tests below use core types only, and the purity test
    /// reads the asmdef files themselves (the same rule as Tools/check_core_deps.py).
    /// </summary>
    public class CoreStandsAloneTests
    {
        [Serializable]
        class AsmdefFile { public string name; public string[] references; }

        static readonly string[] AllowedExternal = { "Unity.Nuget.Newtonsoft-Json", "Unity.InputSystem", "UnityEngine.UI", "UnityEngine.TestRunner", "UnityEditor.TestRunner" };   // the last two are the test assembly's own test-framework references

        [Test]
        public void CoreAsmdefsReferenceOnlyCoreAndEngineAssemblies()
        {
            string coreRoot = Path.Combine(Application.dataPath, "_Game", "Core");
            string[] files = Directory.GetFiles(coreRoot, "FluffyCore.*.asmdef", SearchOption.AllDirectories);
            Assert.GreaterOrEqual(files.Length, 4, "Sim, Economy, Services and Ui");
            foreach (string f in files)
            {
                AsmdefFile a = JsonUtility.FromJson<AsmdefFile>(File.ReadAllText(f));
                Assert.IsTrue(a.name.StartsWith("FluffyCore."), f);
                if (a.references == null) continue;
                foreach (string r in a.references)
                    Assert.IsTrue(r.StartsWith("FluffyCore.") || Array.IndexOf(AllowedExternal, r) >= 0, a.name + " references " + r + ": a core assembly may only reference core assemblies and engine/package assemblies");
            }
        }

        [Test]
        public void SimIsEngineFreeAndDeterministic()
        {
            var a = new Rng(1234);
            var b = new Rng(1234);
            for (int i = 0; i < 100; i++) Assert.AreEqual(a.NextUInt(), b.NextUInt());
            Assert.AreEqual(Fx.FromInt(3).Raw, (Fx.FromInt(1) + Fx.FromInt(2)).Raw);
        }

        [Test]
        public void WeightedDrawIsTotalAndInRange()
        {
            int[] w = { 50, 30, 20 };
            Assert.AreEqual(100, WeightedDraw.Total(w));
            for (ulong r = 0; r < 300; r++)
            {
                int i = WeightedDraw.Index(w, SplitMix64.Mix(r));
                Assert.IsTrue(i >= 0 && i < w.Length);
            }
            Assert.AreEqual(0, WeightedDraw.Index(w, 0UL));
            Assert.AreEqual(1, WeightedDraw.Index(w, 50UL));
            Assert.AreEqual(2, WeightedDraw.Index(w, 80UL));
        }

        [Test]
        public void DayKeysAreStable()
        {
            Assert.AreEqual("20261216", DayKeys.Key(new DateTime(2026, 12, 16)));
            Assert.AreEqual(DayKeys.Number(new DateTime(2026, 12, 16)) + 1, DayKeys.Number(new DateTime(2026, 12, 17)));
        }

        [Test]
        public void QuietUploadGateAllowsOneUploadPerInterval()
        {
            var g = new QuietUploadGate(60.0);
            Assert.IsFalse(g.Due(0.0), "nothing requested");
            g.Request();
            Assert.IsTrue(g.Due(0.0));
            g.Uploaded(0.0);
            g.Request();
            Assert.IsFalse(g.Due(30.0));
            Assert.IsTrue(g.Due(60.0));
        }

        [Test]
        public void UiHooksWithoutAHookAreSilentNotACrash()
        {
            var keep = UiHooks.PlaySfx;
            try
            {
                UiHooks.PlaySfx = null;
                Assert.DoesNotThrow(() => UiHooks.Play(Sfx.Tap));
                int n = 0;
                UiHooks.PlaySfx = s => n++;
                UiHooks.Play(Sfx.Win);
                Assert.AreEqual(1, n);
            }
            finally { UiHooks.PlaySfx = keep; }
        }
    }
}
