// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Simulation;

namespace Spellbound.Core.Editor.Tests {
    public class SeededStreamTests {
        [Test]
        public void RawStateMatchesTheReferenceVectors() {
            var stream = SeededStream.FromState(0, new SeededStreamState(1, 2, 3, 4));
            Assert.AreEqual(11520UL, stream.NextUnsigned());
            Assert.AreEqual(0UL, stream.NextUnsigned());
            Assert.AreEqual(1509978240UL, stream.NextUnsigned());
            Assert.AreEqual(1215971899390074240UL, stream.NextUnsigned());
        }

        [Test]
        public void AllZeroRawStateThrows() {
            Assert.Throws<ArgumentException>(() => SeededStream.FromState(7, default));
            Assert.IsTrue(default(SeededStreamState).IsZero);
        }

        [Test]
        public void SeedZeroMatchesItsGoldenVector() {
            var stream = new SeededStream(0);
            Assert.AreEqual(11091344671253066420UL, stream.NextUnsigned());
            Assert.AreEqual(13793997310169335082UL, stream.NextUnsigned());
            Assert.AreEqual(1900383378846508768UL, stream.NextUnsigned());
            Assert.AreEqual(7684712102626143532UL, stream.NextUnsigned());
            Assert.AreEqual(13521403990117723737UL, stream.NextUnsigned());
        }

        [Test]
        public void SeedFortyTwoMatchesItsGoldenVector() {
            var stream = new SeededStream(42);
            Assert.AreEqual(1546998764402558742UL, stream.NextUnsigned());
            Assert.AreEqual(6990951692964543102UL, stream.NextUnsigned());
            Assert.AreEqual(12544586762248559009UL, stream.NextUnsigned());
            Assert.AreEqual(17057574109182124193UL, stream.NextUnsigned());
            Assert.AreEqual(18295552978065317476UL, stream.NextUnsigned());
        }

        [Test]
        public void SeedFortyTwoMatchesItsGoldenDoubles() {
            var stream = new SeededStream(42);
            Assert.AreEqual(0.08386297105988216, stream.NextDouble());
            Assert.AreEqual(0.3789802506626686, stream.NextDouble());
            Assert.AreEqual(0.6800434110281394, stream.NextDouble());
        }

        [Test]
        public void NextDoubleStaysInTheUnitInterval() {
            var stream = new SeededStream(7);
            for (var draw = 0; draw < 10000; draw++) {
                var value = stream.NextDouble();
                Assert.IsTrue(value >= 0.0 && value < 1.0, value.ToString("R"));
            }
        }

        [Test]
        public void NextFloatStaysInTheUnitInterval() {
            var stream = new SeededStream(7);
            for (var draw = 0; draw < 10000; draw++) {
                var value = stream.NextFloat();
                Assert.IsTrue(value >= 0f && value < 1f, value.ToString("R"));
            }
        }

        [Test]
        public void NextIntegerStaysInRangeAndHitsEveryValue() {
            var stream = new SeededStream(7);
            var hits = new int[4];
            for (var draw = 0; draw < 10000; draw++) {
                var value = stream.NextInteger(3, 7);
                Assert.IsTrue(value >= 3 && value < 7, value.ToString());
                hits[value - 3]++;
            }

            for (var index = 0; index < hits.Length; index++) {
                Assert.Greater(hits[index], 0, "value " + (index + 3));
            }
        }

        [Test]
        public void NextIntegerCoversTheWholeIntegerRange() {
            var stream = new SeededStream(7);
            var lowest = int.MaxValue;
            var highest = int.MinValue;
            for (var draw = 0; draw < 1000; draw++) {
                var value = stream.NextInteger(int.MinValue, int.MaxValue);
                lowest = Math.Min(lowest, value);
                highest = Math.Max(highest, value);
            }

            Assert.Less(lowest, int.MinValue / 2);
            Assert.Greater(highest, int.MaxValue / 2);
        }

        [Test]
        public void NextIntegerWithMaximumNotAboveMinimumThrows() {
            var stream = new SeededStream(7);
            Assert.Throws<ArgumentException>(() => stream.NextInteger(5, 5));
            Assert.Throws<ArgumentException>(() => stream.NextInteger(5, 4));
        }

        [Test]
        public void OneSeedDrawsOneSequence() {
            var first = new SeededStream(99);
            var second = new SeededStream(99);
            for (var draw = 0; draw < 1000; draw++) {
                Assert.AreEqual(first.NextUnsigned(), second.NextUnsigned());
            }
        }

        [Test]
        public void AResumedStreamContinuesTheSequence() {
            var original = new SeededStream(2026);
            for (var draw = 0; draw < 25; draw++) {
                original.NextUnsigned();
            }

            var saved = original.State;
            var resumed = SeededStream.FromState(original.Seed, saved);
            Assert.AreEqual(original.Seed, resumed.Seed);
            Assert.AreEqual(saved, resumed.State);

            for (var draw = 0; draw < 100; draw++) {
                Assert.AreEqual(original.NextUnsigned(), resumed.NextUnsigned());
            }
        }

        [Test]
        public void AResumedStreamForksLikeTheOriginal() {
            var original = new SeededStream(2026);
            original.NextUnsigned();
            var resumed = SeededStream.FromState(original.Seed, original.State);
            var resumedWithAnotherSeed = SeededStream.FromState(1, original.State);

            var originalFork = new SeededStream(0);
            var resumedFork = new SeededStream(0);
            var resumedWithAnotherSeedFork = new SeededStream(0);
            original.Fork(11, originalFork);
            resumed.Fork(11, resumedFork);
            resumedWithAnotherSeed.Fork(11, resumedWithAnotherSeedFork);

            Assert.AreEqual(originalFork.NextUnsigned(), resumedFork.NextUnsigned());
            original.Fork(11, originalFork);
            Assert.AreNotEqual(originalFork.NextUnsigned(), resumedWithAnotherSeedFork.NextUnsigned());
        }

        [Test]
        public void TheStateIsNeverAllZero() {
            Assert.IsFalse(new SeededStream(0).State.IsZero);
            Assert.IsFalse(new SeededStream(ulong.MaxValue).State.IsZero);
        }

        [Test]
        public void ForkDoesNotDependOnWhatTheParentDrew() {
            var fresh = new SeededStream(9);
            var drawn = new SeededStream(9);
            for (var draw = 0; draw < 100; draw++) {
                drawn.NextUnsigned();
            }

            var freshFork = new SeededStream(0);
            var drawnFork = new SeededStream(0);
            fresh.Fork(7, freshFork);
            drawn.Fork(7, drawnFork);
            Assert.AreEqual(freshFork.NextUnsigned(), drawnFork.NextUnsigned());
        }

        [Test]
        public void ForksWithDifferentKeysDiffer() {
            var parent = new SeededStream(9);
            var first = new SeededStream(0);
            var second = new SeededStream(0);
            parent.Fork(1, first);
            parent.Fork(2, second);
            Assert.AreNotEqual(first.NextUnsigned(), second.NextUnsigned());
        }

        [Test]
        public void AlgorithmIsOne() {
            Assert.AreEqual(1, SeededStream.Algorithm);
        }

        [Test]
        public void WritesItsSeed() {
            Assert.AreEqual("42", new SeededStream(42).ToString());
        }

        [Test]
        public void SanityBatteryPasses() {
            const int bitDraws = 100000;
            var bitStream = new SeededStream(12345);
            var setCounts = new int[64];
            for (var draw = 0; draw < bitDraws; draw++) {
                var value = bitStream.NextUnsigned();
                for (var bit = 0; bit < 64; bit++) {
                    if (((value >> bit) & 1UL) != 0) {
                        setCounts[bit]++;
                    }
                }
            }

            var lowestFraction = 1.0;
            var highestFraction = 0.0;
            for (var bit = 0; bit < 64; bit++) {
                var fraction = setCounts[bit] / (double)bitDraws;
                lowestFraction = Math.Min(lowestFraction, fraction);
                highestFraction = Math.Max(highestFraction, fraction);
                Assert.IsTrue(fraction > 0.49 && fraction < 0.51, "bit " + bit + " fraction " + fraction);
            }

            var runStream = new SeededStream(12345);
            var longestRun = 0;
            var currentRun = 0;
            var previous = false;
            for (var draw = 0; draw < 100000; draw++) {
                var value = runStream.NextBoolean();
                currentRun = draw > 0 && value == previous ? currentRun + 1 : 1;
                previous = value;
                longestRun = Math.Max(longestRun, currentRun);
            }

            Assert.Less(longestRun, 40);

            const int byteDraws = 256000;
            var byteStream = new SeededStream(12345);
            var byteCounts = new int[256];
            for (var draw = 0; draw < byteDraws; draw++) {
                byteCounts[(int)(byteStream.NextUnsigned() & 0xFFUL)]++;
            }

            var expected = byteDraws / 256.0;
            var chiSquare = 0.0;
            for (var index = 0; index < byteCounts.Length; index++) {
                var difference = byteCounts[index] - expected;
                chiSquare += difference * difference / expected;
            }

            Assert.Less(chiSquare, 310.457);
            Log.Emit(LogLevel.Info, "SeededStreamTests: monobit fraction " + lowestFraction.ToString("F5") + " to "
                                    + highestFraction.ToString("F5") + ", longest run " + longestRun
                                    + ", chi-square " + chiSquare.ToString("F3") + " over 255 degrees of freedom");
        }
    }
}
