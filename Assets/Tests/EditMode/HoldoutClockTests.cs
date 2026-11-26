using EchoMaze.Gameplay;
using NUnit.Framework;

namespace EchoMaze.Tests
{
    /// <summary>
    /// The holdout rule without a scene: the count runs only while the player is in the ring, and the
    /// remaining seconds are displayed the way an impatient person reads a clock.
    /// </summary>
    public class HoldoutClockTests
    {
        [Test]
        public void ATick_AddsTimeAndClampsAtTheDuration()
        {
            var clock = new HoldoutClock(5f);
            Assert.IsFalse(clock.Tick(2f));
            Assert.AreEqual(2f, clock.Elapsed, 1e-4f);
            Assert.AreEqual(3, clock.RemainingSeconds);
            Assert.IsTrue(clock.Tick(10f));
            Assert.AreEqual(5f, clock.Elapsed, 1e-4f);
            Assert.AreEqual(0, clock.RemainingSeconds);
            Assert.IsTrue(clock.Complete);
        }

        [Test]
        public void TheRemainingSeconds_RoundUpSoTheLastSecondIsOne()
        {
            var clock = new HoldoutClock(3f);
            clock.Tick(2.2f);
            Assert.AreEqual(1, clock.RemainingSeconds, "2.2 of 3 seconds should read as one second left");
            clock.Tick(0.8f);
            Assert.AreEqual(0, clock.RemainingSeconds);
        }

        [Test]
        public void Reset_ReturnsTheClockToTheFullDuration()
        {
            var clock = new HoldoutClock(4f);
            clock.Tick(4f);
            Assert.IsTrue(clock.Complete);
            clock.Reset();
            Assert.AreEqual(0f, clock.Elapsed, 1e-4f);
            Assert.IsFalse(clock.Complete);
        }

        [Test]
        public void ANegativeDelta_DoesNotMoveTheClockBackwards()
        {
            var clock = new HoldoutClock(4f);
            clock.Tick(1f);
            clock.Tick(-5f);
            Assert.AreEqual(1f, clock.Elapsed, 1e-4f);
        }
    }
}
