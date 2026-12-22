using NUnit.Framework;
using Service.ClipboardService;

namespace Tests.EditMode
{
    [TestFixture]
    public class ClipboardServiceTests
    {
        private FakeClipboardGateway gateway;
        private ClipboardService service;

        [SetUp]
        public void SetUp()
        {
            gateway = new FakeClipboardGateway();
            service = new ClipboardService(gateway);
        }

        [Test]
        public void ReadGameCodeOrEmpty_CannotRead_ReturnsEmptyWithoutReading()
        {
            gateway.CanRead = false;
            gateway.Contents = "KL3-1A2B3C4D";

            Assert.AreEqual(string.Empty, service.ReadGameCodeOrEmpty());
            Assert.AreEqual(0, gateway.ReadCount);
        }

        [Test]
        public void ReadGameCodeOrEmpty_SharePost_ReturnsCanonicalCode()
        {
            gateway.CanRead = true;
            gateway.Contents = "Mangru Solitaire\nCode kl3-1a2b3c4d\n#MangruSolitaire";

            Assert.AreEqual("KL3-1A2B3C4D", service.ReadGameCodeOrEmpty());
        }

        [Test]
        public void ReadGameCodeOrEmpty_NoCode_ReturnsEmpty()
        {
            gateway.CanRead = true;
            gateway.Contents = "hello";

            Assert.AreEqual(string.Empty, service.ReadGameCodeOrEmpty());
        }

        [Test]
        public void Copy_ForwardsTextAndResult()
        {
            gateway.CopyResult = false;

            Assert.IsFalse(service.Copy("abc"));
            Assert.AreEqual("abc", gateway.LastCopied);
        }
    }
}
