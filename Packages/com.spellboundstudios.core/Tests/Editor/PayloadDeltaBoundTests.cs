// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Packing;

namespace Spellbound.Core.Editor.Tests {
    public class PayloadDeltaBoundTests {
        [Test]
        public void TheBoundForTwelveHundredBytesIsTheBytesPlusTheHeader() {
            Assert.AreEqual(1206, PayloadDelta.LargestDeltaBytes(1200));
        }

        [Test]
        public void TwelveHundredChangedBytesStayWithinTheBound() {
            var baseline = Payload(1200, 0);
            var current = Changed(baseline);
            var delta = new byte[PayloadDelta.LargestDeltaBytes(current.Length)];

            Assert.IsTrue(PayloadDelta.Pack(baseline, current, delta, out var written));
            Assert.LessOrEqual(written, 1206);
            AssertRebuilds(baseline, current, delta, written);
        }

        [Test]
        public void EverySizeUpToTwelveHundredStaysWithinItsBound() {
            for (var length = 0; length <= 1200; length++) {
                var baseline = Payload(length, length);
                var current = Changed(baseline);
                var bound = PayloadDelta.LargestDeltaBytes(length);
                var delta = new byte[bound];

                Assert.IsTrue(PayloadDelta.Pack(baseline, current, delta, out var written), "length " + length);
                Assert.LessOrEqual(written, bound, "length " + length);
            }
        }

        [Test]
        public void RunsOfEqualBytesBetweenChangesStayWithinTheBound() {
            for (var length = 0; length <= 1200; length += 7) {
                for (var period = 5; period <= 9; period++) {
                    var baseline = Payload(length, period);
                    var current = (byte[])baseline.Clone();

                    for (var index = 0; index < length; index += period) {
                        current[index] = (byte)~current[index];
                    }

                    var bound = PayloadDelta.LargestDeltaBytes(length);
                    var delta = new byte[bound];

                    Assert.IsTrue(PayloadDelta.Pack(baseline, current, delta, out var written),
                        "length " + length + " period " + period);
                    Assert.LessOrEqual(written, bound, "length " + length + " period " + period);
                    AssertRebuilds(baseline, current, delta, written);
                }
            }
        }

        private static byte[] Payload(int length, int seed) {
            var bytes = new byte[length];

            for (var index = 0; index < length; index++) {
                bytes[index] = (byte)(index * 31 + seed);
            }

            return bytes;
        }

        private static byte[] Changed(byte[] baseline) {
            var current = new byte[baseline.Length];

            for (var index = 0; index < baseline.Length; index++) {
                current[index] = (byte)~baseline[index];
            }

            return current;
        }

        private static void AssertRebuilds(byte[] baseline, byte[] current, byte[] delta, int written) {
            var rebuilt = new byte[current.Length];

            Assert.IsTrue(PayloadDelta.TryUnpack(baseline, delta.AsSpan(0, written), rebuilt, out var length));
            Assert.AreEqual(current.Length, length);
            Assert.AreEqual(current, rebuilt);
        }
    }
}
