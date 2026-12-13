// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using Spellbound.Core.Participants;
using Spellbound.Core.Simulation;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class TimePageExamples {
        public static void NameWhoeverActs() {
            var host = new ParticipantId(1);
            Log.Info("The host is participant " + host + ".");
        }

        public static void CountStepsOfTime() {
            var rate = TickRate.PerSecond(30);
            var cooldown = rate.FromSeconds(1.5);
            var ready = Tick.Zero.Plus(cooldown);
            Log.Info("Ready at " + ready + ", " + rate.ToSeconds(cooldown) + " seconds in.");
        }

        public static void StartAClock(GameObject gameObject, ObservationContext world) {
            var clock = CoreKit.Time.StartClock(TickRate.PerSecond(30), gameObject.scene, world);
            clock.Stepped += tick => Simulate(tick);
        }

        public static void RollAndFork() {
            var dice = new SeededStream(42);
            var roll = dice.NextInteger(1, 7);
            var chance = dice.NextFloat();
            var heads = dice.NextBoolean();

            var loot = new SeededStream(0);
            var weather = new SeededStream(0);
            dice.Fork(1, loot);
            dice.Fork(2, weather);

            var saved = dice.State;
            var restored = SeededStream.FromState(dice.Seed, in saved);
        }

        private static void Simulate(Tick tick) { }
    }
}
