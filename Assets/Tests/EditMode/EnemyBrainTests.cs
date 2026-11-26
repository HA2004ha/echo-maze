using EchoMaze.Data;
using EchoMaze.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace EchoMaze.Tests
{
    /// <summary>
    /// Suspicion is a meter, not a switch: one quiet noise makes the creature curious, a second one turns
    /// that into an investigation, a full bar is the chase, and time without noise brings it back.
    /// </summary>
    public class EnemyBrainTests
    {
        EchoTuningProfile profile;

        [SetUp]
        public void BuildProfile()
        {
            profile = ScriptableObject.CreateInstance<EchoTuningProfile>();
            profile.suspicionGainPerLoudness = 1f;
            profile.suspicionDrainPerSecond = 0.25f;
            profile.suspicionCurious = 0.3f;
            profile.suspicionInvestigate = 0.6f;
            profile.suspicionChase = 1f;
            profile.enemyLostSeconds = 5f;
        }

        [TearDown]
        public void DestroyProfile() => Object.DestroyImmediate(profile);

        [Test]
        public void AQuietSound_IsCuriousButNotAHunt()
        {
            var brain = new EnemyBrain(profile);
            brain.Hear(0.35f);
            Assert.AreEqual(EnemyState.Curious, brain.State);
            Assert.IsFalse(brain.IsHunting);
        }

        [Test]
        public void ASecondSound_TurnsCuriousIntoInvestigate()
        {
            var brain = new EnemyBrain(profile);
            brain.Hear(0.35f);
            brain.Hear(0.35f);
            Assert.AreEqual(EnemyState.Investigate, brain.State);
            Assert.IsTrue(brain.IsHunting);
        }

        [Test]
        public void AFullMeter_IsAChase()
        {
            var brain = new EnemyBrain(profile);
            brain.Hear(1f);
            Assert.AreEqual(EnemyState.Chase, brain.State);
            Assert.IsTrue(brain.IsChasing);
        }

        [Test]
        public void TimeWithoutNoise_DrainsTheMeterAndLosesThePlayer()
        {
            profile.suspicionDrainPerSecond = 0.01f;
            var brain = new EnemyBrain(profile);
            brain.Hear(1f);
            Assert.AreEqual(EnemyState.Chase, brain.State);

            for (int i = 0; i < 100; i++)
            {
                brain.Tick(0.1f);
            }

            Assert.AreEqual(EnemyState.Lost, brain.State);
            Assert.IsFalse(brain.IsHunting);
        }

        [Test]
        public void Reset_ReturnsToPatrol()
        {
            var brain = new EnemyBrain(profile);
            brain.Hear(1f);
            brain.Reset();
            Assert.AreEqual(EnemyState.Patrol, brain.State);
            Assert.AreEqual(0f, brain.Suspicion, 1e-4f);
        }
    }
}
