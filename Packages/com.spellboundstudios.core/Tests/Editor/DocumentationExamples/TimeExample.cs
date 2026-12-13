// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Observations;
using Spellbound.Core.Simulation;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public sealed class TimeExample : MonoBehaviour {
        public int StartTheClock(ObservationContext world) {
            var dice = new SeededStream(42);
            var roll = dice.NextInteger(1, 7);
            var clock = CoreKit.Time.StartClock(TickRate.PerSecond(30), gameObject.scene, world);
            clock.Stepped += tick => Simulate(tick);
            return roll;
        }

        private static void Simulate(Tick tick) { }
    }
}
