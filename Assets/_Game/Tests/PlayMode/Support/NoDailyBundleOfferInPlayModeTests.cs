using FluffyClimbers.Economy;
using NUnit.Framework;

namespace FluffyClimbers.Tests
{
    /// <summary>Play mode tests never see the wall-clock daily bundle offer unless a test switches it on (menu layouts must not depend on the time of day).</summary>
    [SetUpFixture]
    public class NoDailyBundleOfferInPlayModeTests
    {
        [OneTimeSetUp] public void Off() { ProgressService.BundleOffersOffByDefault = true; }
        [OneTimeTearDown] public void Back() { ProgressService.BundleOffersOffByDefault = false; }
    }
}
