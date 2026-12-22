using Gateway.RemoteContent;
using NUnit.Framework;

namespace Tests.EditMode
{
    [TestFixture]
    public class RemoteCatalogTimeoutTests
    {
        private const string CdnRoot = "https://cdn.mangru.dev/solitaire/Android";

        [Test]
        public void NeedsTimeout_RemoteCatalogBinWithoutTimeout_ReturnsTrue()
        {
            Assert.IsTrue(RemoteCatalogTimeout.NeedsTimeout($"{CdnRoot}/catalog_0.0.13.bin", 0));
        }

        [Test]
        public void NeedsTimeout_PlainHttpCatalogBin_ReturnsTrue()
        {
            Assert.IsTrue(RemoteCatalogTimeout.NeedsTimeout("http://127.0.0.1:8765/catalog_0.0.13.bin", 0));
        }

        [Test]
        public void NeedsTimeout_CatalogBinWithQueryString_ReturnsTrue()
        {
            Assert.IsTrue(RemoteCatalogTimeout.NeedsTimeout($"{CdnRoot}/catalog_0.0.13.bin?v=2", 0));
        }

        [Test]
        public void NeedsTimeout_CatalogBinAlreadyBounded_ReturnsFalse()
        {
            Assert.IsFalse(RemoteCatalogTimeout.NeedsTimeout($"{CdnRoot}/catalog_0.0.13.bin", 10));
        }

        [Test]
        public void NeedsTimeout_CatalogHash_ReturnsFalse()
        {
            Assert.IsFalse(RemoteCatalogTimeout.NeedsTimeout($"{CdnRoot}/catalog_0.0.13.hash", 0));
        }

        [Test]
        public void NeedsTimeout_RemoteBundle_ReturnsFalse()
        {
            Assert.IsFalse(RemoteCatalogTimeout.NeedsTimeout($"{CdnRoot}/skins-remote_assets_skin/plain_0123abcd.bundle", 0));
        }

        [Test]
        public void NeedsTimeout_NonCatalogBin_ReturnsFalse()
        {
            Assert.IsFalse(RemoteCatalogTimeout.NeedsTimeout($"{CdnRoot}/data.bin", 0));
        }

        [Test]
        public void NeedsTimeout_LocalJarCatalogBin_ReturnsFalse()
        {
            Assert.IsFalse(RemoteCatalogTimeout.NeedsTimeout("jar:file:///data/app/base.apk!/assets/aa/catalog.bin", 0));
        }

        [Test]
        public void NeedsTimeout_LocalFileCatalogBin_ReturnsFalse()
        {
            Assert.IsFalse(RemoteCatalogTimeout.NeedsTimeout("file:///Users/dev/Library/aa/catalog.bin", 0));
        }

        [Test]
        public void NeedsTimeout_NullOrEmptyUrl_ReturnsFalse()
        {
            Assert.IsFalse(RemoteCatalogTimeout.NeedsTimeout(null, 0));
            Assert.IsFalse(RemoteCatalogTimeout.NeedsTimeout(string.Empty, 0));
        }
    }
}
