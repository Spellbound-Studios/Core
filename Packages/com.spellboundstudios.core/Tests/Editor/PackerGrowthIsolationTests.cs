// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Buffers;
using NUnit.Framework;
using Spellbound.Core.Packing;

namespace Spellbound.Core.Editor.Tests {
    public class PackerGrowthIsolationTests {
        private static readonly PackingLimits Small = new(16, 16, 1 << 20);

        [Test]
        public void TryPackInsideAGrowingPackAnswersFalseWhenTheTailIsShort() {
            var answered = true;
            var innerWritten = -1;

            var bytes = Packer.BuildPayload((ref Span<byte> buffer) => {
                Packer.WriteInt(ref buffer, 7);
                answered = Packer.TryPack((ref Span<byte> inner) => {
                    for (var value = 1; value <= 6; value++) {
                        Packer.WriteInt(ref inner, value);
                    }
                }, buffer, out innerWritten);
                buffer = buffer[innerWritten..];
                Packer.WriteInt(ref buffer, 99);
            }, Small);

            Assert.IsFalse(answered);
            Assert.AreEqual(0, innerWritten);
            Assert.AreEqual(8, bytes.Length);
            Assert.AreEqual(7, BitConverter.ToInt32(bytes, 0));
            Assert.AreEqual(99, BitConverter.ToInt32(bytes, 4));
        }

        [Test]
        public void TryPackInsideAGrowingPackCountsWhatItWroteWhenTheTailIsLongEnough() {
            var answered = false;
            var innerWritten = -1;

            var bytes = Packer.BuildPayload((ref Span<byte> buffer) => {
                Packer.WriteInt(ref buffer, 7);
                answered = Packer.TryPack((ref Span<byte> inner) => Packer.WriteInt(ref inner, 8), buffer,
                    out innerWritten);
                buffer = buffer[innerWritten..];
                Packer.WriteInt(ref buffer, 99);
            }, Small);

            Assert.IsTrue(answered);
            Assert.AreEqual(4, innerWritten);
            Assert.AreEqual(12, bytes.Length);
            Assert.AreEqual(8, BitConverter.ToInt32(bytes, 4));
            Assert.AreEqual(99, BitConverter.ToInt32(bytes, 8));
        }

        [Test]
        public void ASpanKeptAcrossGrowthNeverWritesIntoAnotherRentersArray() {
            byte[] otherRenter = null;

            using (var packed = Packer.PackPooled((ref Span<byte> buffer) => {
                       var kept = buffer;

                       for (var value = 0; value < 64; value++) {
                           Packer.WriteInt(ref buffer, value);
                       }

                       otherRenter = ArrayPool<byte>.Shared.Rent(16);
                       Array.Clear(otherRenter, 0, otherRenter.Length);
                       kept[0] = 0xAB;
                   }, Small)) {
                Assert.AreEqual(256, packed.Length);
                Assert.AreEqual(0, packed.Bytes[0]);
            }

            Assert.AreEqual(0, otherRenter[0]);
            ArrayPool<byte>.Shared.Return(otherRenter);
        }
    }
}
