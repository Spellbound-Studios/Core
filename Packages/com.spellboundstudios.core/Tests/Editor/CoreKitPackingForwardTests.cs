// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Packing;

namespace Spellbound.Core.Editor.Tests {
    public class CoreKitPackingForwardTests {
        private struct Crate : IPacker {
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

        [Test]
        public void TheFingerprintMatchesTheLayoutFingerprint() {
            Assert.AreEqual(PackedLayoutFingerprint.Of(typeof(Crate)), CoreKit.Packing.Fingerprint(typeof(Crate)));
        }

        [Test]
        public void TheFingerprintSaysWhetherItCoversTheEncoding() {
            var expected = PackedLayoutFingerprint.Of(typeof(Crate), out var expectedCoverage);

            var fingerprint = CoreKit.Packing.Fingerprint(typeof(Crate), out var coversEncoding);

            Assert.AreEqual(expected, fingerprint);
            Assert.AreEqual(expectedCoverage, coversEncoding);
        }

        [Test]
        public void FromBytesWithLimitsReadsAPayloadUnderTheLimit() {
            var bytes = Packer.ToBytes(new Crate { ItemId = 7, Count = 3 });

            var crate = CoreKit.Packing.FromBytes<Crate>(bytes, new PackingLimits(64, 64, 64));

            Assert.AreEqual(7, crate.ItemId);
            Assert.AreEqual(3, crate.Count);
        }

        [Test]
        public void FromBytesWithLimitsRefusesAPayloadOverTheLimit() {
            var bytes = Packer.ToBytes(new Crate { ItemId = 7, Count = 3 });

            var exception = Assert.Throws<PayloadLimitException>(() =>
                CoreKit.Packing.FromBytes<Crate>(bytes, new PackingLimits(4, 4, 4)));

            Assert.AreEqual(typeof(Crate), exception.PayloadType);
        }
    }
}
