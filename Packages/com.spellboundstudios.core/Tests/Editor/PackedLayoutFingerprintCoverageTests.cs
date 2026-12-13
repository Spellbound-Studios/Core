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

        private struct PriceList : IPacker {
            public Dictionary<string, int> Prices;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteVarInt(ref buffer, Prices.Count);

                foreach (var price in Prices) {
                    Packer.WriteString(ref buffer, price.Key);
                    Packer.WriteInt(ref buffer, price.Value);
                }
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                var count = Packer.ReadVarInt(ref buffer);
                Prices = new Dictionary<string, int>(count);

                for (var index = 0; index < count; index++) {
                    var item = Packer.ReadString(ref buffer);
                    Prices.Add(item, Packer.ReadInt(ref buffer));
                }
            }
        }

        private struct TagSet : IPacker {
            public HashSet<int> Tags;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteVarInt(ref buffer, Tags.Count);

                foreach (var tag in Tags) {
                    Packer.WriteInt(ref buffer, tag);
                }
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                var count = Packer.ReadVarInt(ref buffer);
                Tags = new HashSet<int>();

                for (var index = 0; index < count; index++) {
                    Tags.Add(Packer.ReadInt(ref buffer));
                }
            }
        }

        private struct Cell : IPacker {
            public int Depth;
            public Dictionary<int, Cell> Neighbours;
            public HashSet<Cell> Linked;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteInt(ref buffer, Depth);
                Packer.WriteVarInt(ref buffer, Neighbours.Count);

                foreach (var neighbour in Neighbours) {
                    Packer.WriteInt(ref buffer, neighbour.Key);
                    neighbour.Value.Pack(ref buffer);
                }

                Packer.WriteVarInt(ref buffer, Linked.Count);

                foreach (var linked in Linked) {
                    linked.Pack(ref buffer);
                }
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                Depth = Packer.ReadInt(ref buffer);
                var neighbourCount = Packer.ReadVarInt(ref buffer);
                Neighbours = new Dictionary<int, Cell>(neighbourCount);

                for (var index = 0; index < neighbourCount; index++) {
                    var direction = Packer.ReadInt(ref buffer);
                    var neighbour = new Cell();
                    neighbour.Unpack(ref buffer);
                    Neighbours.Add(direction, neighbour);
                }

                var linkedCount = Packer.ReadVarInt(ref buffer);
                Linked = new HashSet<Cell>();

                for (var index = 0; index < linkedCount; index++) {
                    var linked = new Cell();
                    linked.Unpack(ref buffer);
                    Linked.Add(linked);
                }
            }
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
        public void ADictionaryPackedByHandCoversTheEncoding() {
            PackedLayoutFingerprint.Of(typeof(PriceList), out var coversEncoding);

            Assert.IsTrue(coversEncoding);
        }

        [Test]
        public void AHashSetPackedByHandCoversTheEncoding() {
            PackedLayoutFingerprint.Of(typeof(TagSet), out var coversEncoding);

            Assert.IsTrue(coversEncoding);
        }

        [Test]
        public void ADictionaryAndAHashSetOfTheTypeBeingFilledAreSampledEmpty() {
            var coversEncoding = false;

            Assert.DoesNotThrow(() => PackedLayoutFingerprint.Of(typeof(Cell), out coversEncoding));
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
