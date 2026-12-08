// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Packing;

namespace Spellbound.Core.Editor.Tests {
    public class PackedLayoutFingerprintTests {
        private struct StackWithCount : IPacker {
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

        private struct StackWithAmount : IPacker {
            public int ItemId;
            public int Amount;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteInt(ref buffer, ItemId);
                Packer.WriteInt(ref buffer, Amount);
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                ItemId = Packer.ReadInt(ref buffer);
                Amount = Packer.ReadInt(ref buffer);
            }
        }

        private struct StackWithLongCount : IPacker {
            public int ItemId;
            public long Count;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteInt(ref buffer, ItemId);
                Packer.WriteInt(ref buffer, (int)Count);
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                ItemId = Packer.ReadInt(ref buffer);
                Count = Packer.ReadInt(ref buffer);
            }
        }

        private struct StackWithCountFirst : IPacker {
            public int Count;
            public int ItemId;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteInt(ref buffer, ItemId);
                Packer.WriteInt(ref buffer, Count);
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                ItemId = Packer.ReadInt(ref buffer);
                Count = Packer.ReadInt(ref buffer);
            }
        }

        private struct StackWithVariableCount : IPacker {
            public int ItemId;
            public int Count;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteInt(ref buffer, ItemId);
                Packer.WriteVarInt(ref buffer, Count);
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                ItemId = Packer.ReadInt(ref buffer);
                Count = Packer.ReadVarInt(ref buffer);
            }
        }

        private struct Shelf : IPacker {
            public string Label;
            public List<StackWithCount> Stacks;
            public StackWithCount[] Spare;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteString(ref buffer, Label);
                Packer.PackList(ref buffer, Stacks);
                Packer.PackArray(ref buffer, Spare);
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                Label = Packer.ReadString(ref buffer);
                Stacks = Packer.UnpackList<StackWithCount>(ref buffer);
                Spare = Packer.UnpackArray<StackWithCount>(ref buffer);
            }
        }

        private struct Box<T> {
            public T Item;
        }

        private struct Crate<T> {
            public T Item;
        }

        private struct BoxedStack : IPacker {
            public Box<int> Held;

            public void Pack(ref Span<byte> buffer) => Packer.WriteInt(ref buffer, Held.Item);

            public void Unpack(ref ReadOnlySpan<byte> buffer) => Held.Item = Packer.ReadInt(ref buffer);
        }

        private struct CratedStack : IPacker {
            public Crate<int> Held;

            public void Pack(ref Span<byte> buffer) => Packer.WriteInt(ref buffer, Held.Item);

            public void Unpack(ref ReadOnlySpan<byte> buffer) => Held.Item = Packer.ReadInt(ref buffer);
        }

        private struct StackWithSwappedWrites : IPacker {
            public int Count;
            public int ItemId;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteInt(ref buffer, Count);
                Packer.WriteInt(ref buffer, ItemId);
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                Count = Packer.ReadInt(ref buffer);
                ItemId = Packer.ReadInt(ref buffer);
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

        private struct RenamedOwnedStack : IPacker {
            public Owner Keeper;

            public void Pack(ref Span<byte> buffer) => Packer.WriteInt(ref buffer, Keeper.Value);

            public void Unpack(ref ReadOnlySpan<byte> buffer) => Keeper = new Owner(Packer.ReadInt(ref buffer));
        }

        private sealed class Ledger : IPacker {
            public int Total;

            public Ledger(int total) => Total = total;

            public void Pack(ref Span<byte> buffer) => Packer.WriteInt(ref buffer, Total);

            public void Unpack(ref ReadOnlySpan<byte> buffer) => Total = Packer.ReadInt(ref buffer);
        }

        [Test]
        public void ARenamedFieldKeepsTheFingerprint() {
            Assert.AreEqual(PackedLayoutFingerprint.Of(typeof(StackWithCount)),
                PackedLayoutFingerprint.Of(typeof(StackWithAmount)));
        }

        [Test]
        public void AFieldWithAnotherTypeChangesTheFingerprint() {
            Assert.AreNotEqual(PackedLayoutFingerprint.Of(typeof(StackWithCount)),
                PackedLayoutFingerprint.Of(typeof(StackWithLongCount)));
        }

        [Test]
        public void AFieldMovedBeforeAnotherChangesTheFingerprint() {
            Assert.AreNotEqual(PackedLayoutFingerprint.Of(typeof(StackWithCount)),
                PackedLayoutFingerprint.Of(typeof(StackWithCountFirst)));
        }

        [Test]
        public void ListsWhoseElementsDifferInOneFieldTypeHaveDifferentFingerprints() {
            Assert.AreNotEqual(PackedLayoutFingerprint.Of(typeof(List<StackWithCount>)),
                PackedLayoutFingerprint.Of(typeof(List<StackWithLongCount>)));
            Assert.AreEqual(PackedLayoutFingerprint.Of(typeof(List<StackWithCount>)),
                PackedLayoutFingerprint.Of(typeof(List<StackWithAmount>)));
        }

        [Test]
        public void PackersThatWriteTheSameFieldsDifferentlyHaveDifferentFingerprints() {
            Assert.AreNotEqual(PackedLayoutFingerprint.Of(typeof(StackWithCount)),
                PackedLayoutFingerprint.Of(typeof(StackWithVariableCount)));
        }

        [Test]
        public void TheFingerprintIsStableAndCoversNestedCollections() {
            var first = PackedLayoutFingerprint.Of(typeof(Shelf));

            Assert.AreEqual(first, PackedLayoutFingerprint.Of(typeof(Shelf)));
            Assert.AreNotEqual(first, PackedLayoutFingerprint.Of(typeof(StackWithCount)));
            Assert.Throws<ArgumentNullException>(() => PackedLayoutFingerprint.Of(null));
        }

        [Test]
        public void AUserGenericTypeIsDescribedByItsShapeAndNotItsName() {
            Assert.AreEqual(PackedLayoutFingerprint.Of(typeof(BoxedStack)),
                PackedLayoutFingerprint.Of(typeof(CratedStack)));
        }

        [Test]
        public void SameTypeFieldsSwappedTogetherWithTheirWritesKeepTheFingerprint() {
            Assert.AreEqual(PackedLayoutFingerprint.Of(typeof(StackWithCount)),
                PackedLayoutFingerprint.Of(typeof(StackWithSwappedWrites)));
        }

        [Test]
        public void ATypeWhoseSampleCannotBeBuiltGivesItsShapeAlone() {
            ulong owned = 0;
            ulong ledger = 0;

            Assert.DoesNotThrow(() => owned = PackedLayoutFingerprint.Of(typeof(OwnedStack)));
            Assert.DoesNotThrow(() => ledger = PackedLayoutFingerprint.Of(typeof(Ledger)));
            Assert.AreEqual(owned, PackedLayoutFingerprint.Of(typeof(RenamedOwnedStack)));
            Assert.AreNotEqual(owned, ledger);
        }
    }
}
