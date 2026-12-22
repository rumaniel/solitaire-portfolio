using NUnit.Framework;
using Scene.Shared;

namespace Tests.EditMode
{
    [TestFixture]
    public class ShareIntentsTests
    {
        /// <summary>A share text has line breaks and a hashtag; unescaped, X would cut the post at the "#".</summary>
        [Test]
        public void TwitterUrl_EscapesNewlinesAndHash()
        {
            Assert.AreEqual("https://twitter.com/intent/tweet?text=a%0a%23b", ShareIntents.TwitterUrl("a\n#b"));
        }
    }
}
