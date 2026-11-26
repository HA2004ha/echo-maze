using System.Collections;
using EchoMaze.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EchoMaze.Tests.PlayMode
{
    /// <summary>
    /// The plate is solved by a ping, not by a trigger. This pins the two halves of that rule: a shout at
    /// the plate lights it, and a plate that asks for the full-circle pulse refuses a cone.
    /// </summary>
    public class ResonancePlateTests : BlockoutRig
    {
        [UnityTest]
        public IEnumerator AShoutAtAnAnyEchoPlate_LightsIt()
        {
            var go = New("rig plate");
            var plate = go.AddComponent<ResonancePlate>();
            plate.Build(director, 0f, false);

            director.ForcePing(1f, player.Position, 0f);
            yield return null;
            Assert.IsTrue(plate.IsLit, "a shout at the plate did not light it");
        }

        [UnityTest]
        public IEnumerator AFullCirclePlate_RefusesACone()
        {
            var go = New("rig full-circle plate");
            var plate = go.AddComponent<ResonancePlate>();
            plate.Build(director, 0f, true);

            director.ForcePing(1f, player.Position, 0f);
            yield return null;
            Assert.IsFalse(plate.IsLit, "a cone lit a plate that asks for the full circle");

            director.TryWeakPulse();
            yield return null;
            Assert.IsTrue(plate.IsLit, "the weak pulse did not light its plate");
        }
    }
}
