// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Simulation;
using Spellbound.Core.Testing;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class TestingPageExamples {
        public static void PinAHundredRolls(string expectedHexadecimal) {
            var stream = new SeededStream(7);
            var hash = GoldenHash.Start();

            for (var roll = 0; roll < 100; roll++) {
                hash = hash.Append(stream.NextInteger(1, 7));
            }

            DeterminismAssert.GoldenHash(expectedHexadecimal, hash, "a hundred rolls of seed 7");
        }

        public static void TripTheGuards() {
            using (var world = CoreKit.Observations.CreateContext("guard test")) {
                var tripped = GuardTripping.TripAll("mygame", world);
                Assert.Greater(tripped, 0);
            }
        }

        public static void FindAJobWithoutDeterministicFloats() {
            var report = DeterministicFloatModeScan.Check(new[] { "MoveShipsJob" }, "Assets/MyGame/Jobs");
            Assert.IsFalse(report.HasErrors, report.ToText());
        }
    }
}
