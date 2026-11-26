using EchoMaze.Core;
using EchoMaze.Data;
using EchoMaze.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace EchoMaze.Tests
{
    /// <summary>
    /// The hearing rule without a scene: walls and closed doors shrink the radius, a hollow does what the
    /// GDD says, and a sound at the edge is heard faintly rather than fully.
    /// </summary>
    public class NoiseHearingTests
    {
        EchoTuningProfile profile;

        [SetUp]
        public void BuildProfile()
        {
            profile = ScriptableObject.CreateInstance<EchoTuningProfile>();
            profile.rho = 0.8f;
            profile.minRadius = 2f;
            profile.maxRadius = 6.5f;
            profile.hearingWallAttenuation = 0.5f;
            profile.hearingDoorAttenuation = 0.25f;
            profile.hearingNoiseZoneAttenuation = 0.3f;
            profile.hollowHearingMultiplier = 0.15f;
            profile.hollowBreaksAbove = 0.25f;
        }

        [TearDown]
        public void DestroyProfile() => Object.DestroyImmediate(profile);

        [Test]
        public void AShoutAtHalfItsReach_IsHeardButFaintly()
        {
            float reach = NoiseHearing.EffectiveRadius(1f, 0, 0, false, false, false, profile);
            float heard = NoiseHearing.Audibility(reach * 0.5f, 1f, 0, 0, false, false, false, profile);
            Assert.Greater(heard, 0f);
            Assert.Less(heard, 1f);
        }

        [Test]
        public void AWallAndAClosedDoor_BothShrinkTheRadius()
        {
            float open = NoiseHearing.EffectiveRadius(1f, 0, 0, false, false, false, profile);
            float wall = NoiseHearing.EffectiveRadius(1f, 1, 0, false, false, false, profile);
            float door = NoiseHearing.EffectiveRadius(1f, 0, 1, false, false, false, profile);
            Assert.Less(wall, open);
            Assert.Less(door, wall, "a closed door must be better cover than a wall");
        }

        [Test]
        public void AQuietSoundInAHollow_IsAlmostSilentAndALoudOneBreaksIt()
        {
            float quiet = NoiseHearing.EffectiveRadius(profile.footstepLoudness, 0, 0, true, false, false,
                                                       profile);
            float open = NoiseHearing.EffectiveRadius(profile.footstepLoudness, 0, 0, false, false, false,
                                                      profile);
            Assert.Less(quiet, open);
            Assert.AreEqual(0f, NoiseHearing.Audibility(open, profile.footstepLoudness, 0, 0, true, false, false,
                                                        profile), 1e-4f);

            float loud = NoiseHearing.EffectiveRadius(profile.manualEchoLoudness, 0, 0, true, false, false,
                                                      profile);
            float loudOpen = NoiseHearing.EffectiveRadius(profile.manualEchoLoudness, 0, 0, false, false, false,
                                                         profile);
            Assert.AreEqual(loudOpen, loud, 1e-3f, "pinging from cover should not hide the ping");
        }

        [Test]
        public void ANoiseZone_AttenuatesHearing()
        {
            float open = NoiseHearing.EffectiveRadius(1f, 0, 0, false, false, false, profile);
            float zoned = NoiseHearing.EffectiveRadius(1f, 0, 0, false, false, true, profile);
            Assert.Less(zoned, open);
        }
    }
}
