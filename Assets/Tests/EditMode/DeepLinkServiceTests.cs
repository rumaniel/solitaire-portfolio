using Model.Game;
using NUnit.Framework;
using Service.DeepLinkService;

namespace Tests.EditMode
{
    [TestFixture]
    public class DeepLinkServiceTests
    {
        private const string UrlA = "https://www.mangru.dev/deeplink/solitaire/play/?c=KL3-1A2B3C4D";
        private const string UrlB = "https://www.mangru.dev/deeplink/solitaire/play/?c=KL1-0000ABCD";

        private FakeDeepLinkGateway gateway;

        [SetUp]
        public void SetUp() => gateway = new FakeDeepLinkGateway();

        private DeepLinkService CreateService() => new(gateway);

        [Test]
        public void ColdStart_ValidLink_SetsPending()
        {
            gateway.ColdStartUrl = UrlA;

            using var service = CreateService();

            Assert.AreEqual(DeepLinkParser.Parse(UrlA), service.Pending.CurrentValue);
            Assert.AreEqual(UrlA, gateway.LastHandledColdStartUrl);
        }

        [Test]
        public void ColdStart_SameAsLastHandled_Ignored()
        {
            gateway.ColdStartUrl = UrlA;
            gateway.LastHandledColdStartUrl = UrlA;

            using var service = CreateService();

            Assert.IsNull(service.Pending.CurrentValue);
        }

        [Test]
        public void Activated_SameUrlTwice_BothHandled()
        {
            using var service = CreateService();

            gateway.Activate(UrlA);
            Assert.IsNotNull(service.Consume());
            gateway.Activate(UrlA);

            Assert.AreEqual(DeepLinkParser.Parse(UrlA), service.Pending.CurrentValue);
        }

        [Test]
        public void Activated_InvalidPathIgnored_PendingUnchanged()
        {
            using var service = CreateService();
            gateway.Activate(UrlA);

            gateway.Activate("https://www.mangru.dev/games/mangru-solitaire/");

            Assert.AreEqual(DeepLinkParser.Parse(UrlA), service.Pending.CurrentValue);
        }

        [Test]
        public void NewLink_ReplacesPending()
        {
            using var service = CreateService();
            gateway.Activate(UrlA);

            gateway.Activate(UrlB);

            Assert.AreEqual(DeepLinkParser.Parse(UrlB), service.Pending.CurrentValue);
        }

        [Test]
        public void Consume_ClearsPending_ReturnsPrevious()
        {
            using var service = CreateService();
            gateway.Activate(UrlA);

            var consumed = service.Consume();

            Assert.AreEqual(DeepLinkParser.Parse(UrlA), consumed);
            Assert.IsNull(service.Pending.CurrentValue);
            Assert.IsNull(service.Consume());
        }

        [Test]
        public void Submit_SetsPending_WithoutTouchingLastHandled()
        {
            using var service = CreateService();
            var link = DeepLinkParser.Parse(UrlA);

            service.Submit(link);

            Assert.AreEqual(link, service.Pending.CurrentValue);
            Assert.IsNull(gateway.LastHandledColdStartUrl);
        }
    }
}
