using System.Collections.Generic;
using System.Text.RegularExpressions;
using Data.Table;
using Model.Table;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.EditMode
{
    [TestFixture]
    public class TableThemeCatalogLookupTests
    {
        private static TableThemeCatalogEntry Entry(string id)
            => new TableThemeCatalogEntry(id, $"table.{id}", null, new TableThemeAssetReference($"{id}-guid"));

        [Test]
        public void TryGet_ReturnsEntry_ForKnownId()
        {
            var lookup = new TableThemeCatalogLookup(new List<TableThemeCatalogEntry> { Entry("classic"), Entry("dark") });
            Assert.IsTrue(lookup.TryGet(new TableThemeId("dark"), out var entry));
            Assert.AreEqual("dark", entry.Id.Value);
        }

        [Test]
        public void TryGet_ReturnsFalse_ForUnknownId()
        {
            var lookup = new TableThemeCatalogLookup(new List<TableThemeCatalogEntry> { Entry("classic") });
            Assert.IsFalse(lookup.TryGet(new TableThemeId("ghost"), out _));
        }

        [Test]
        public void Contains_MatchesTryGet()
        {
            var lookup = new TableThemeCatalogLookup(new List<TableThemeCatalogEntry> { Entry("classic") });
            Assert.IsTrue(lookup.Contains(new TableThemeId("classic")));
            Assert.IsFalse(lookup.Contains(new TableThemeId("dark")));
        }

        [Test]
        public void Themes_PreservesOrder()
        {
            var lookup = new TableThemeCatalogLookup(new List<TableThemeCatalogEntry> { Entry("classic"), Entry("dark"), Entry("neon") });
            Assert.AreEqual(3, lookup.Themes.Count);
            Assert.AreEqual("classic", lookup.Themes[0].Id.Value);
            Assert.AreEqual("neon", lookup.Themes[2].Id.Value);
        }

        [Test]
        public void DuplicateId_FirstWins_AndWarns()
        {
            LogAssert.Expect(LogType.Warning, new Regex("Duplicate table theme id"));
            var lookup = new TableThemeCatalogLookup(new List<TableThemeCatalogEntry> { Entry("classic"), Entry("classic") });
            Assert.AreEqual(1, lookup.Themes.Count);
        }
    }
}
