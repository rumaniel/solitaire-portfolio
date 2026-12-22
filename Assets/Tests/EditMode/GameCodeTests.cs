using System;
using NUnit.Framework;
using Model.Game;
using Service.GameService;
using Service.RouteService;

namespace Tests.EditMode
{
    [TestFixture]
    public class GameCodeTests
    {
        // --- Encode ---

        [Test]
        public void Encode_Klondike_CorrectPrefix()
        {
            var code = GameCode.Encode(GameType.Klondike, 1, 0);
            Assert.IsTrue(code.StartsWith("KLO-"), $"Expected 'KLO-' prefix, got: {code}");
        }

        [Test]
        public void Encode_Easthaven_CorrectPrefix()
        {
            var code = GameCode.Encode(GameType.Easthaven, 1, 0);
            Assert.IsTrue(code.StartsWith("EAS-"), $"Expected 'EAS-' prefix, got: {code}");
        }

        [Test]
        public void Encode_PositiveSeed_8CharHex()
        {
            var code = GameCode.Encode(GameType.Klondike, 1, 255);
            Assert.AreEqual("KLO-000000FF", code);
        }

        [Test]
        public void Encode_NegativeSeed_HandledCorrectly()
        {
            var code = GameCode.Encode(GameType.Klondike, 1, -1);
            // -1 as uint = 0xFFFFFFFF
            Assert.AreEqual("KLO-FFFFFFFF", code);
        }

        [Test]
        public void Encode_MaxIntSeed()
        {
            var code = GameCode.Encode(GameType.Klondike, 1, int.MaxValue);
            Assert.AreEqual("KLO-7FFFFFFF", code);
        }

        [Test]
        public void Encode_MinIntSeed()
        {
            var code = GameCode.Encode(GameType.Klondike, 1, int.MinValue);
            Assert.AreEqual("KLO-80000000", code);
        }

        // --- Decode ---

        [Test]
        public void Decode_ValidKlondike_Success()
        {
            var result = GameCode.Decode("KLO-000000FF");
            Assert.IsNotNull(result);
            Assert.AreEqual(GameType.Klondike, result.Value.gameType);
            Assert.AreEqual(255, result.Value.seed);
        }

        [Test]
        public void Decode_ValidEasthaven_Success()
        {
            var result = GameCode.Decode("EAS-00001234");
            Assert.IsNotNull(result);
            Assert.AreEqual(GameType.Easthaven, result.Value.gameType);
            Assert.AreEqual(0x1234, result.Value.seed);
        }

        [Test]
        public void Decode_CaseInsensitive()
        {
            var result = GameCode.Decode("klo-000000ff");
            Assert.IsNotNull(result);
            Assert.AreEqual(GameType.Klondike, result.Value.gameType);
            Assert.AreEqual(255, result.Value.seed);
        }

        [Test]
        public void Decode_WithWhitespace_Trimmed()
        {
            var result = GameCode.Decode("  KLO-000000FF  ");
            Assert.IsNotNull(result);
            Assert.AreEqual(255, result.Value.seed);
        }

        [Test]
        public void Decode_NegativeSeedRoundtrip()
        {
            var result = GameCode.Decode("KLO-FFFFFFFF");
            Assert.IsNotNull(result);
            Assert.AreEqual(-1, result.Value.seed);
        }

        // --- Decode Invalid ---

        [Test]
        public void Decode_Null_ReturnsNull()
        {
            Assert.IsNull(GameCode.Decode(null));
        }

        [Test]
        public void Decode_Empty_ReturnsNull()
        {
            Assert.IsNull(GameCode.Decode(""));
        }

        [Test]
        public void Decode_NoDash_ReturnsNull()
        {
            Assert.IsNull(GameCode.Decode("KLO000000FF"));
        }

        [Test]
        public void Decode_UnknownPrefix_ReturnsNull()
        {
            Assert.IsNull(GameCode.Decode("XYZ-000000FF"));
        }

        [Test]
        public void Decode_InvalidHex_ReturnsNull()
        {
            Assert.IsNull(GameCode.Decode("KLO-GHIJKLMN"));
        }

        [Test]
        public void Decode_EmptyHex_ReturnsNull()
        {
            Assert.IsNull(GameCode.Decode("KLO-"));
        }

        [Test]
        public void Decode_EmptyPrefix_ReturnsNull()
        {
            Assert.IsNull(GameCode.Decode("-000000FF"));
        }

        [Test]
        public void Decode_ShortHex_ReturnsNull()
        {
            // Encode always produces 8 hex chars; shorter input should be rejected
            Assert.IsNull(GameCode.Decode("KLO-FF"));
        }

        [Test]
        public void Decode_LongHex_ReturnsNull()
        {
            Assert.IsNull(GameCode.Decode("KLO-000000FF00"));
        }

        // --- Roundtrip ---

        [Test]
        public void Roundtrip_Klondike_PositiveSeed()
        {
            int seed = 42;
            var code = GameCode.Encode(GameType.Klondike, 1, seed);
            var result = GameCode.Decode(code);
            Assert.IsNotNull(result);
            Assert.AreEqual(GameType.Klondike, result.Value.gameType);
            Assert.AreEqual(seed, result.Value.seed);
        }

        [Test]
        public void Roundtrip_Easthaven_NegativeSeed()
        {
            int seed = -999;
            var code = GameCode.Encode(GameType.Easthaven, 1, seed);
            var result = GameCode.Decode(code);
            Assert.IsNotNull(result);
            Assert.AreEqual(GameType.Easthaven, result.Value.gameType);
            Assert.AreEqual(seed, result.Value.seed);
        }

        [Test]
        public void Roundtrip_CryptoSeed()
        {
            int seed = DeckFactory.CreateRandomSeed();
            var code = GameCode.Encode(GameType.Klondike, 1, seed);
            var result = GameCode.Decode(code);
            Assert.IsNotNull(result);
            Assert.AreEqual(seed, result.Value.seed);
        }
            // --- Variant ---

        [Test]
        public void Encode_KlondikeDraw3_UsesItsOwnPrefix()
        {
            Assert.AreEqual("KL3-000000FF", GameCode.Encode(GameType.Klondike, 3, 255));
        }

        [Test]
        public void Encode_Variant1_KeepsTheBasePrefix()
        {
            Assert.AreEqual("KLO-000000FF", GameCode.Encode(GameType.Klondike, 1, 255));
            StringAssert.StartsWith("SPI-", GameCode.Encode(GameType.Spider, 1, 0));
        }

        [Test]
        public void Encode_UnsupportedVariant_Throws()
        {
            Assert.Throws<ArgumentException>(() => GameCode.Encode(GameType.Spider, 3, 0));
        }

        [Test]
        public void Decode_Kl3_IsKlondikeDraw3()
        {
            var result = GameCode.Decode("KL3-000000FF");
            Assert.IsNotNull(result);
            Assert.AreEqual(GameType.Klondike, result.Value.gameType);
            Assert.AreEqual(3, result.Value.variant);
            Assert.AreEqual(255, result.Value.seed);
        }

        [Test]
        public void Decode_LegacyKlondikeCode_IsDraw1()
        {
            Assert.AreEqual(1, GameCode.Decode("KLO-000000FF").Value.variant);
        }

        [TestCase(GameType.Klondike, 1)]
        [TestCase(GameType.Klondike, 3)]
        [TestCase(GameType.Easthaven, 1)]
        [TestCase(GameType.Spider, 1)]
        [TestCase(GameType.Pyramid, 1)]
        [TestCase(GameType.TriPeaks, 1)]
        public void RoundTrip_KeepsTypeVariantAndSeed(GameType gameType, int variant)
        {
            var result = GameCode.Decode(GameCode.Encode(gameType, variant, -123456));
            Assert.IsNotNull(result);
            Assert.AreEqual((gameType, variant, -123456), result.Value);
        }

        [Test]
        public void EveryGameVariantAsset_HasADealCode()
        {
            // A win panel encodes the game it shows; a variant with no code would throw there and hide the panel.
            var guids = UnityEditor.AssetDatabase.FindAssets("t:GameVariant");
            Assert.IsNotEmpty(guids);
            foreach (var guid in guids)
            {
                var variant = UnityEditor.AssetDatabase.LoadAssetAtPath<Data.Game.GameVariant>(
                    UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                var code = GameCode.Encode(variant.GameType, variant.VariantId, 42);
                Assert.AreEqual((variant.GameType, variant.VariantId, 42), GameCode.Decode(code).Value, variant.name);
            }
        }

        [Test]
        public void DealRoute_CarriesTheVariant()
        {
            var query = GameRouteParams.ForDeal(GameType.Klondike, 3, 255);
            Assert.AreEqual("Klondike", query[GameRouteParams.GameType]);
            Assert.AreEqual("3", query[GameRouteParams.Variant]);
            Assert.AreEqual("255", query[GameRouteParams.Seed]);
        }

        // --- FindFirst ---

        [Test]
        public void FindFirst_WholeSharePost_ReturnsCode()
        {
            const string post = "망루 솔리테어 · 클론다이크 드로 3\n⏱️ 6:40\n🔗 https://www.mangru.dev/deeplink/solitaire/play/?c=KL3-1A2B3C4D\n코드 KL3-1A2B3C4D";
            Assert.AreEqual("KL3-1A2B3C4D", GameCode.FindFirst(post));
        }

        [Test]
        public void FindFirst_LowerCase_ReturnsUpperCased()
        {
            Assert.AreEqual("KL3-1A2B3C4D", GameCode.FindFirst("kl3-1a2b3c4d"));
        }

        [Test]
        public void FindFirst_UnknownPrefixThenValid_SkipsUnknown()
        {
            Assert.AreEqual("KLO-0000000A", GameCode.FindFirst("ZZZ-12345678 KLO-0000000A"));
        }

        [Test]
        public void FindFirst_NineHexDigits_ReturnsNull()
        {
            Assert.IsNull(GameCode.FindFirst("KLO-123456789"));
        }

        [Test]
        public void FindFirst_NullOrEmpty_ReturnsNull()
        {
            Assert.IsNull(GameCode.FindFirst(null));
            Assert.IsNull(GameCode.FindFirst(string.Empty));
        }
    }
}
