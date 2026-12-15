using System;
using System.Collections.Generic;
using FluffyClimbers.Economy;
using Newtonsoft.Json.Linq;
using Xunit;

namespace FluffyClimbers.Simulation.Tests
{
    /// <summary>ECO-2a: the generic Catalog kit (load, validate, by id, ordered, cached) with a made-up item type that has nothing to do with the game. Category: Economy.</summary>
    public class CatalogTests
    {
        sealed class Thing { public string Id; public int Order; public int Value; }

        static Thing Parse(JToken t) { return new Thing { Id = (string)t["id"], Order = (int?)t["order"] ?? 0, Value = (int)t["value"] }; }
        static string IdOf(Thing t) { return t.Id; }
        static int OrderOf(Thing t) { return t.Order; }
        static string Validate(Thing t) { return t.Value < 0 ? "negative value" : null; }

        const string Good = "[{\"id\":\"b\",\"order\":2,\"value\":2},{\"id\":\"a\",\"order\":1,\"value\":1},{\"id\":\"c\",\"order\":2,\"value\":3}]";

        [Fact]
        public void LoadsOrdersStablyAndFindsById()
        {
            Catalog<Thing> c = Catalog<Thing>.FromJson("things", Good, Parse, IdOf, OrderOf, Validate);
            Assert.Equal(3, c.Count);
            Assert.Equal(new[] { "a", "b", "c" }, new[] { c.All[0].Id, c.All[1].Id, c.All[2].Id });   // equal order keys keep the file order
            Assert.Equal(3, c.Get("c").Value);
            Assert.Null(c.Get("zzz"));
            Assert.Null(c.Get(null));
            Assert.True(c.Contains("a"));
            Assert.Empty(c.Skipped);
        }

        [Fact]
        public void LenientLoadSkipsBadEntriesAndSaysWhy()
        {
            string json = "[{\"id\":\"a\",\"value\":1},{\"id\":\"a\",\"value\":2},{\"id\":\"\",\"value\":3},{\"id\":\"n\",\"value\":-1},{\"id\":\"x\"},{\"id\":\"ok\",\"value\":9}]";
            Catalog<Thing> c = Catalog<Thing>.FromJson("things", json, Parse, IdOf, OrderOf, Validate);
            Assert.Equal(new[] { "a", "ok" }, new[] { c.All[0].Id, c.All[1].Id });
            Assert.Equal(4, c.Skipped.Count);
            Assert.Contains("repeated id", c.Skipped[0]);
            Assert.Contains("empty id", c.Skipped[1]);
            Assert.Contains("negative value", c.Skipped[2]);
        }

        [Fact]
        public void StrictLoadThrowsOnTheFirstProblem()
        {
            Assert.Throws<CatalogException>(() => Catalog<Thing>.FromJson("things", "[{\"id\":\"n\",\"value\":-1}]", Parse, IdOf, OrderOf, Validate, true));
            Assert.Throws<CatalogException>(() => Catalog<Thing>.FromJson("things", "not json", Parse, IdOf, null, null, true));
            Assert.Throws<CatalogException>(() => Catalog<Thing>.FromJson("things", "{}", Parse, IdOf, null, null, true));
        }

        [Fact]
        public void BadFileGivesAnEmptyCatalogWhenLenient()
        {
            Catalog<Thing> c = Catalog<Thing>.FromJson("things", "{ nope", Parse, IdOf);
            Assert.Equal(0, c.Count);
            Assert.Single(c.Skipped);
        }

        [Fact]
        public void ArrayKeyReadsAnArrayInsideAnObject()
        {
            Catalog<Thing> c = Catalog<Thing>.FromJson("things", "{\"rows\":" + Good + "}", Parse, IdOf, OrderOf, Validate, false, "rows");
            Assert.Equal(3, c.Count);
        }

        [Fact]
        public void BuildFromObjectsValidatesAndSorts()
        {
            var items = new List<Thing> { new Thing { Id = "z", Order = 5, Value = 1 }, new Thing { Id = "y", Order = 4, Value = -2 }, new Thing { Id = "x", Order = 1, Value = 1 } };
            Catalog<Thing> c = Catalog<Thing>.Build("things", items, IdOf, OrderOf, Validate);
            Assert.Equal(new[] { "x", "z" }, new[] { c.All[0].Id, c.All[1].Id });
            Assert.Single(c.Skipped);
        }

        [Fact]
        public void SourceLoadsOnceAndCanBeReset()
        {
            int loads = 0;
            var src = new CatalogSource<Catalog<Thing>>(() => { loads++; return Catalog<Thing>.FromJson("things", Good, Parse, IdOf); });
            Assert.Same(src.Value, src.Value);
            Assert.Equal(1, loads);
            src.Reset();
            Assert.Equal(3, src.Value.Count);
            Assert.Equal(2, loads);
        }

        [Fact]
        public void ContentTextsUsesTheProviderThenTheContentFolder()
        {
            try
            {
                ContentTexts.Provider = n => n == "economy/fake" ? "[]" : null;
                Assert.Equal("[]", ContentTexts.Get("economy/fake"));
                Assert.Contains("pw_flight", ContentTexts.Get("economy/powerups"));   // falls through to Content/economy/powerups.json
                Assert.Throws<CatalogException>(() => ContentTexts.Get("economy/does_not_exist"));
            }
            finally { ContentTexts.Provider = null; }
        }
    }
}
