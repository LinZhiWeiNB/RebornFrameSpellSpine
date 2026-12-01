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
        public void Sample_TrimmedWindowHoldsItsOwnEnd()
        {
            var sample = SpineClipPlayback.Sample(2f, 3f, 1f, false, false, false, true, 0.5f, 1.5f);

            Assert.AreEqual(1.5f, sample.Time, 0.0001f);
            Assert.AreEqual(0f, sample.TimeScale);
        }

        [Test]
        public void Sample_TrimmedWindowStartsAtTheWindow()
        {
            var sample = SpineClipPlayback.Sample(2f, 0.25f, 1f, false, false, false, true, 0.5f, 1.5f);

            Assert.AreEqual(0.75f, sample.Time, 0.0001f);
        }

        [Test]
        public void Sample_TrimmedPingPongStaysInsideTheWindow()
        {
            var sample = SpineClipPlayback.Sample(2f, 1.25f, 1f, true, true, false, true, 0.5f, 1.5f);

            Assert.AreEqual(1.25f, sample.Time, 0.0001f);
            Assert.IsFalse(sample.Reverse);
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
