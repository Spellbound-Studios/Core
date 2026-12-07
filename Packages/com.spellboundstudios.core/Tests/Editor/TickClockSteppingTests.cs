// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Simulation;

namespace Spellbound.Core.Editor.Tests {
    public class TickClockSteppingTests {
        private const double FixedStepSeconds = 0.02;
        private const int FixedSteps = 50;

        [Test]
        public void FixedStepsThatDoNotAdvanceRaiseNeitherTickedNorStepped() {
            var source = new GameTimeTickSource(TickRate.PerSecond(20));
            var clock = new TickClock(source, ObservationContext.Discard);
            var ticked = new List<Tick>();
            var stepped = new List<Tick>();
            clock.Ticked += ticked.Add;
            clock.Stepped += stepped.Add;
            var advancedTicks = 0;

            for (var step = 0; step < FixedSteps; step++) {
                source.FixedStep(FixedStepSeconds);

                if (clock.Advance()) {
                    advancedTicks++;
                }

                clock.RaiseStepped();
            }

            Assert.AreEqual(20, advancedTicks);
            Assert.AreEqual(advancedTicks, ticked.Count);
            Assert.AreEqual(advancedTicks, stepped.Count);

            for (var index = 1; index < stepped.Count; index++) {
                Assert.Greater(stepped[index].Value, stepped[index - 1].Value);
                Assert.Greater(ticked[index].Value, ticked[index - 1].Value);
            }

            CollectionAssert.AreEqual(ticked, stepped);
        }

        [Test]
        public void SteppedIsNotRaisedForTheStartingTick() {
            var source = new GameTimeTickSource(TickRate.PerSecond(20));
            var clock = new TickClock(source, ObservationContext.Discard);
            var stepped = 0;
            clock.Stepped += _ => stepped++;

            clock.RaiseStepped();

            Assert.AreEqual(0, stepped);
        }
    }
}
