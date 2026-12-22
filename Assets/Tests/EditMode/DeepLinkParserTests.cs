using NUnit.Framework;
using Model.Game;
using Service.DeepLinkService;

namespace Tests.EditMode
{
    [TestFixture]
    public class DeepLinkParserTests
    {
        private const string Base = "https://www.mangru.dev/deeplink/solitaire/play/";

        [Test]
        public void Parse_ValidLink_ReturnsDeal()
        {
            var link = DeepLinkParser.Parse(Base + "?c=KL3-1A2B3C4D");

            Assert.AreEqual(PendingLinkKind.Deal, link.Kind);
            Assert.AreEqual(GameType.Klondike, link.GameType);
            Assert.AreEqual(3, link.Variant);
            Assert.AreEqual(0x1A2B3C4D, link.Seed);
            Assert.AreEqual("KL3-1A2B3C4D", link.Code);
        }

        [Test]
        public void Parse_LowerCaseCode_ReturnsDeal()
        {
            var link = DeepLinkParser.Parse(Base + "?c=kl3-1a2b3c4d");

            Assert.AreEqual(PendingLinkKind.Deal, link.Kind);
            Assert.AreEqual("KL3-1A2B3C4D", link.Code);
        }

        [Test]
        public void Parse_SitePage_ReturnsNull() =>
            Assert.IsNull(DeepLinkParser.Parse("https://www.mangru.dev/games/mangru-solitaire/"));

        [Test]
        public void Parse_OtherLinkOfThisGame_ReturnsNull() =>
            Assert.IsNull(DeepLinkParser.Parse("https://www.mangru.dev/deeplink/solitaire/daily/?c=KL3-1A2B3C4D"));

        [Test]
        public void Parse_PathWithoutSlash_ReturnsNull() =>
            Assert.IsNull(DeepLinkParser.Parse("https://www.mangru.dev/deeplink/solitaire/play?c=KL3-1A2B3C4D"));

        [Test]
        public void Parse_OtherHost_ReturnsNull()
        {
            Assert.IsNull(DeepLinkParser.Parse("https://example.com/deeplink/solitaire/play/?c=KL3-1A2B3C4D"));
            Assert.IsNull(DeepLinkParser.Parse("https://mangru.dev/deeplink/solitaire/play/?c=KL3-1A2B3C4D"));
            Assert.IsNull(DeepLinkParser.Parse("https://studio-mangru.github.io/p/?c=KL3-1A2B3C4D"));
        }

        [Test]
        public void Parse_NotHttps_ReturnsNull() =>
            Assert.IsNull(DeepLinkParser.Parse("http://www.mangru.dev/deeplink/solitaire/play/?c=KL3-1A2B3C4D"));

        [Test]
        public void Parse_Empty_ReturnsNull()
        {
            Assert.IsNull(DeepLinkParser.Parse(null));
            Assert.IsNull(DeepLinkParser.Parse(""));
            Assert.IsNull(DeepLinkParser.Parse("not a url"));
        }

        [Test]
        public void Parse_NoCode_ReturnsUnknown() =>
            Assert.AreSame(PendingLink.Unknown, DeepLinkParser.Parse(Base));

        [Test]
        public void Parse_BadCode_ReturnsUnknown() =>
            Assert.AreSame(PendingLink.Unknown, DeepLinkParser.Parse(Base + "?c=ZZZ-12345678"));

        [Test]
        public void Parse_ExtraParams_ReturnsDeal()
        {
            var link = DeepLinkParser.Parse(Base + "?utm_source=x&c=KLO-0000000A");

            Assert.AreEqual(PendingLinkKind.Deal, link.Kind);
            Assert.AreEqual(10, link.Seed);
        }

        [Test]
        public void Unknown_HoldsDefaults()
        {
            Assert.AreEqual(PendingLinkKind.Unknown, PendingLink.Unknown.Kind);
            Assert.AreEqual(GameType.None, PendingLink.Unknown.GameType);
            Assert.AreEqual(0, PendingLink.Unknown.Variant);
            Assert.AreEqual(0, PendingLink.Unknown.Seed);
            Assert.IsNull(PendingLink.Unknown.Code);
        }

        [Test]
        public void PendingLink_Equality()
        {
            var a = PendingLink.Deal(GameType.Klondike, 1, 10, "KLO-0000000A");
            var b = PendingLink.Deal(GameType.Klondike, 1, 10, "KLO-0000000A");
            var c = PendingLink.Deal(GameType.Klondike, 1, 11, "KLO-0000000B");

            Assert.AreEqual(a, b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.IsTrue(a == b);
            Assert.IsTrue(a != c);
            Assert.AreNotEqual(a, PendingLink.Unknown);
        }
    }
}
