// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Packing;

namespace Spellbound.Core.Editor.Tests {
    public class PackedLayoutFingerprintCoverageTests {
        private struct Stack : IPacker {
            public int ItemId;
            public int Count;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteInt(ref buffer, ItemId);
                Packer.WriteInt(ref buffer, Count);
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                ItemId = Packer.ReadInt(ref buffer);
                Count = Packer.ReadInt(ref buffer);
            }
        }

        private struct Empty : IPacker {
            public void Pack(ref Span<byte> buffer) {
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
            }
        }

        private sealed class Owner {
            public int Value;

            public Owner(int value) => Value = value;
        }

        private struct OwnedStack : IPacker {
            public Owner Holder;

            public void Pack(ref Span<byte> buffer) => Packer.WriteInt(ref buffer, Holder.Value);

            public void Unpack(ref ReadOnlySpan<byte> buffer) => Holder = new Owner(Packer.ReadInt(ref buffer));
        }

        private sealed class Ledger : IPacker {
            public int Total;

            public Ledger(int total) => Total = total;

            public void Pack(ref Span<byte> buffer) => Packer.WriteInt(ref buffer, Total);

            public void Unpack(ref ReadOnlySpan<byte> buffer) => Total = Packer.ReadInt(ref buffer);
        }

        [Test]
        public void APackedSampleCoversTheEncoding() {
            var fingerprint = PackedLayoutFingerprint.Of(typeof(Stack), out var coversEncoding);

            Assert.IsTrue(coversEncoding);
            Assert.AreEqual(PackedLayoutFingerprint.Of(typeof(Stack)), fingerprint);
        }

        [Test]
        public void AListOfPackedSamplesCoversTheEncoding() {
            PackedLayoutFingerprint.Of(typeof(List<Stack>), out var coversEncoding);

            Assert.IsTrue(coversEncoding);
        }

        [Test]
        public void ASampleThatPacksNoBytesStillCoversTheEncoding() {
            PackedLayoutFingerprint.Of(typeof(Empty), out var coversEncoding);

            Assert.IsTrue(coversEncoding);
        }

        [Test]
        public void ASampleThatCannotBePackedGivesTheShapeAlone() {
            var owned = PackedLayoutFingerprint.Of(typeof(OwnedStack), out var ownedCoversEncoding);
            var ledger = PackedLayoutFingerprint.Of(typeof(Ledger), out var ledgerCoversEncoding);

            Assert.IsFalse(ownedCoversEncoding);
            Assert.IsFalse(ledgerCoversEncoding);
            Assert.AreEqual(PackedLayoutFingerprint.Of(typeof(OwnedStack)), owned);
            Assert.AreEqual(PackedLayoutFingerprint.Of(typeof(Ledger)), ledger);
        }

        [Test]
        public void ATypeThatIsNotAPackerGivesTheShapeAlone() {
            PackedLayoutFingerprint.Of(typeof(int), out var coversEncoding);

            Assert.IsFalse(coversEncoding);
        }

        [Test]
        public void NoTypeIsRefusedWithTheFlag() {
            Assert.Throws<ArgumentNullException>(() => PackedLayoutFingerprint.Of(null, out _));
        }
    }
}
