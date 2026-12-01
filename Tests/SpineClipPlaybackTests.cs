using NUnit.Framework;

namespace RebornFrame.Spell.Spine.Tests
{
    public class SpineClipPlaybackTests
    {
        [Test]
        public void Sample_HoldsLastFrame()
        {
            var sample = SpineClipPlayback.Sample(1f, 2f, 1f, false, false, false, true);

            Assert.AreEqual(1f, sample.Time);
            Assert.AreEqual(0f, sample.TimeScale);
            Assert.IsFalse(sample.Reverse);
        }

        [Test]
        public void Sample_HoldsFirstFrame()
        {
            var sample = SpineClipPlayback.Sample(1f, 2f, 1f, false, false, true, true);

            Assert.AreEqual(0f, sample.Time);
            Assert.AreEqual(0f, sample.TimeScale);
        }

        [Test]
        public void Sample_LoopsInsideDuration()
        {
            var sample = SpineClipPlayback.Sample(1f, 2.25f, 1f, true, false, false, true);

            Assert.AreEqual(0.25f, sample.Time, 0.0001f);
            Assert.AreEqual(1f, sample.TimeScale);
            Assert.IsTrue(sample.Loop);
            Assert.IsFalse(sample.Reverse);
        }

        [Test]
        public void Sample_PingPongMirrorsTheReturn()
        {
            var sample = SpineClipPlayback.Sample(1f, 1.25f, 1f, true, true, false, true);

            Assert.AreEqual(0.25f, sample.Time, 0.0001f);
            Assert.IsTrue(sample.Reverse);
            Assert.IsFalse(sample.Loop);
        }

        [Test]
        public void Sample_SpeedScalesElapsedTime()
        {
            var sample = SpineClipPlayback.Sample(1f, 0.4f, 2f, false, false, false, true);

            Assert.AreEqual(0.8f, sample.Time, 0.0001f);
            Assert.AreEqual(2f, sample.TimeScale);
        }

        [Test]
        public void Sample_ZeroSpeedPlaysAtNormalRate()
        {
            var sample = SpineClipPlayback.Sample(1f, 0.4f, 0f, false, false, false, false);

            Assert.AreEqual(0.4f, sample.Time, 0.0001f);
            Assert.AreEqual(0f, sample.TimeScale);
        }
    }
}
