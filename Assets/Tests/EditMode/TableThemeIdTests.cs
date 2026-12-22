using Model.Table;
using NUnit.Framework;

namespace Tests.EditMode
{
    [TestFixture]
    public class TableThemeIdTests
    {
        [Test]
        public void Equals_SameValue_AreEqualWithSameHash()
        {
            Assert.AreEqual(new TableThemeId("classic"), new TableThemeId("classic"));
            Assert.AreEqual(new TableThemeId("classic").GetHashCode(), new TableThemeId("classic").GetHashCode());
        }

        [Test]
        public void Equals_DifferentValue_AreNotEqual()
        {
            Assert.AreNotEqual(new TableThemeId("classic"), new TableThemeId("dark"));
        }

        [Test]
        public void IsEmpty_TrueForNullOrEmpty()
        {
            Assert.IsTrue(new TableThemeId(null).IsEmpty);
            Assert.IsTrue(new TableThemeId("").IsEmpty);
            Assert.IsFalse(new TableThemeId("classic").IsEmpty);
        }
    }
}
