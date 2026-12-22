using NUnit.Framework;
using Shared;

namespace Tests.EditMode
{
    [TestFixture]
    public class TimeFormatHelperTests
    {
        private const string W = TimeFormatHelper.DigitWidth;

        [Test]
        public void Format_IsUnchanged()
        {
            Assert.AreEqual("12:41", TimeFormatHelper.Format(761f));
        }

        [Test]
        public void FormatFixedWidth_UnderOneHour()
        {
            Assert.AreEqual(
                $"<mspace={W}>12</mspace>:<mspace={W}>41</mspace>",
                TimeFormatHelper.FormatFixedWidth(761f));
        }

        [Test]
        public void FormatFixedWidth_Zero()
        {
            Assert.AreEqual(
                $"<mspace={W}>0</mspace>:<mspace={W}>00</mspace>",
                TimeFormatHelper.FormatFixedWidth(0f));
        }

        [Test]
        public void FormatFixedWidth_OneHourAndOver()
        {
            Assert.AreEqual(
                $"<mspace={W}>1</mspace>:<mspace={W}>02</mspace>:<mspace={W}>41</mspace>",
                TimeFormatHelper.FormatFixedWidth(3761f));
        }
    }
}
