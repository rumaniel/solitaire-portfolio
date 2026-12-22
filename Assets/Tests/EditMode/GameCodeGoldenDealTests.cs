using System.Collections.Generic;
using System.Linq;
using Data.Game;
using Model.Board;
using Model.Card;
using Model.Game;
using NUnit.Framework;
using Service.BoardGameService;
using Service.GameService;
using UnityEditor;

namespace Tests.EditMode
{
    /// <summary>
    /// Pins the cards each shared game code deals. A failure here means links people already
    /// shared now open a different deal; change deck, shuffle or deal code only with a migration.
    /// </summary>
    [TestFixture]
    public class GameCodeGoldenDealTests
    {
        private const int MaxRecycles = 3;

        [TestCase("KLO-0000002A", "4H,4D,4C,10C,10D,2C,10H")]
        [TestCase("KL3-0000002A", "4H,4D,4C,10C,10D,2C,10H")]
        [TestCase("EAS-0000002A", "4D,4C,1D,9C,10D,6S,2C")]
        [TestCase("SPI-0000002A", "3S,8S,5S,13S,7S,12S,6S,10S,8S,3S")]
        [TestCase("PYR-0000002A", "3H,3D,4S,5H,13C,12D,10H")]
        [TestCase("TRI-0000002A", "1S,6C,2C,3H,3D,4S,5H,13C,12D,10H")]
        public void Code_OpensTheSameDealForever(string code, string expected)
        {
            var decoded = GameCode.Decode(code);
            Assert.IsNotNull(decoded, code);
            var (gameType, variant, seed) = decoded.Value;

            var actual = gameType switch
            {
                GameType.Pyramid => BoardFingerprint(
                    PyramidLayoutFactory.Create(variant), new PyramidGameService(new FisherYatesShuffleStrategy()),
                    new PyramidMatchRule(), seed, MaxRecycles, Enumerable.Range(21, 7)),
                GameType.TriPeaks => BoardFingerprint(
                    TriPeaksLayoutFactory.Create(variant), new TriPeaksGameService(new FisherYatesShuffleStrategy()),
                    new TriPeaksMatchRule(), seed, 0, Enumerable.Range(18, 10)),
                _ => TableauFingerprint(gameType, variant, seed),
            };

            Assert.AreEqual(expected, actual, $"{code} dealt: {actual}");
        }

        private static string TableauFingerprint(GameType gameType, int variant, int seed)
        {
            var rule = LoadDealRule(gameType, variant);
            var deck = new FisherYatesShuffleStrategy().Shuffle(seed, rule);
            var state = DealBuilder.Build(deck, rule);
            return string.Join(",", state.Tableaus.Select(t => Describe(t.Cards[t.Cards.Count - 1])));
        }

        private static string BoardFingerprint(BoardLayout layout, BoardGameServiceBase service,
            IBoardMatchRule rule, int seed, int maxRecycles, IEnumerable<int> baseRowCells)
        {
            service.Initialize(layout, rule, seed, maxRecycles);
            return string.Join(",", baseRowCells.Select(id => Describe(service.CurrentState.CardAt(new CellId(id)))));
        }

        private static IDealRule LoadDealRule(GameType gameType, int variant)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:GameVariant"))
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameVariant>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset.GameType == gameType && asset.VariantId == variant)
                    return asset.DealRule;
            }

            Assert.Fail($"No GameVariant asset for {gameType} variant {variant}.");
            return null;
        }

        private static string Describe(PlayingCard card) => $"{(int)card.Rank}{card.Suit.ToString()[0]}";
    }
}
