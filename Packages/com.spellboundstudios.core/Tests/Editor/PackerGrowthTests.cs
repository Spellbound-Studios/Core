// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Packing;

namespace Spellbound.Core.Editor.Tests {
    public class PackerGrowthTests {
        private const int StackBytes = 16;
        private const int StartingBytes = sizeof(int) + 256 * StackBytes;

        private static readonly PackingLimits Small = new(StartingBytes, 8192, 1 << 24);
        private static readonly PackingLimits Large = new(PackingLimits.LargestStackBufferBytes, 1 << 20, 1 << 24);

        private static int _packCalls;
        private static int _exceptionsThroughPack;

        private struct InventoryStack : IPacker {
            public int ItemId;
            public int Count;
            public int Slot;
            public float Durability;

            public void Pack(ref Span<byte> buffer) {
                _packCalls++;

                try {
                    Packer.WriteInt(ref buffer, ItemId);
                    Packer.WriteInt(ref buffer, Count);
                    Packer.WriteInt(ref buffer, Slot);
                    Packer.WriteFloat(ref buffer, Durability);
                }
                catch (Exception) {
                    _exceptionsThroughPack++;
                    throw;
                }
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                ItemId = Packer.ReadInt(ref buffer);
                Count = Packer.ReadInt(ref buffer);
                Slot = Packer.ReadInt(ref buffer);
                Durability = Packer.ReadFloat(ref buffer);
            }
        }

        private struct Inventory : IPacker {
            public int Owner;
            public List<InventoryStack> Stacks;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteInt(ref buffer, Owner);
                Packer.PackList(ref buffer, Stacks);
                Packer.WriteString(ref buffer, "end");
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                Owner = Packer.ReadInt(ref buffer);
                Stacks = Packer.UnpackList<InventoryStack>(ref buffer);
                Packer.ReadString(ref buffer);
            }
        }

        [SetUp]
        public void ResetCount() {
            _packCalls = 0;
            _exceptionsThroughPack = 0;
        }

        [Test]
        public void ThreeHundredStacksFromASmallStartingBufferRaiseNoException() {
            var stacks = Stacks(300);

            var exceptions = CountExceptions(() => Packer.PackListToBytes(stacks, Small));

            Assert.AreEqual(0, exceptions);
        }

        [Test]
        public void TheSmallAndTheLargeStartingBufferGiveTheSameBytes() {
            var stacks = Stacks(300);

            var fromSmall = Packer.PackListToBytes(stacks, Small);
            var fromLarge = Packer.PackListToBytes(stacks, Large);

            Assert.AreEqual(fromLarge, fromSmall);
        }

        [Test]
        public void APayloadThatDoublesTheBufferThreeTimesRaisesNoExceptionAndUnpacks() {
            var stacks = Stacks(2100);
            byte[] bytes = null;

            var exceptions = CountExceptions(() => bytes = Packer.PackListToBytes(stacks, Small));

            Assert.AreEqual(0, exceptions);
            Assert.GreaterOrEqual(bytes.Length, StartingBytes * 8);
            Assert.AreEqual(stacks, Packer.UnpackListFromBytes<InventoryStack>(bytes));
        }

        [Test]
        public void ThreeHundredStacksArePackedOnceEach() {
            var stacks = Stacks(300);

            var bytes = Packer.PackListToBytes(stacks, Small);

            Assert.AreEqual(300, _packCalls);
            Assert.AreEqual(4804, bytes.Length);
        }

        [Test]
        public void APayloadThatDoublesTheBufferThreeTimesPacksEachItemOnce() {
            var stacks = Stacks(2100);

            var bytes = Packer.PackListToBytes(stacks, Small);

            Assert.AreEqual(stacks.Count, _packCalls);
            Assert.GreaterOrEqual(bytes.Length, StartingBytes * 8);
        }

        [Test]
        public void AListInsideAPayloadGrowsWithoutAnExceptionOrASecondPass() {
            var inventory = new Inventory { Owner = 9, Stacks = Stacks(2100) };
            byte[] fromSmall = null;

            var exceptions = CountExceptions(() => fromSmall = Packer.ToBytes(inventory, Small));

            Assert.AreEqual(0, exceptions);
            Assert.AreEqual(2100, _packCalls);
            Assert.AreEqual(Packer.ToBytes(inventory, Large), fromSmall);
            var unpacked = Packer.FromBytes<Inventory>(fromSmall);
            Assert.AreEqual(9, unpacked.Owner);
            Assert.AreEqual(inventory.Stacks, unpacked.Stacks);
        }

        [Test]
        public void PooledBytesGrowWithoutAnExceptionAndHoldTheSameBytes() {
            var stacks = Stacks(2100);
            var expected = Packer.PackListToBytes(stacks, Large);
            var limits = new PackingLimits(16, 64, 1 << 24);
            var length = 0;
            var equal = false;

            var exceptions = CountExceptions(() => {
                using var pooled = Packer.PackPooled((ref Span<byte> buffer) => Packer.PackList(ref buffer, stacks),
                    limits);
                length = pooled.Length;
                equal = pooled.Bytes.SequenceEqual(expected);
            });

            Assert.AreEqual(0, exceptions);
            Assert.AreEqual(expected.Length, length);
            Assert.IsTrue(equal);
        }

        private static List<InventoryStack> Stacks(int count) {
            var stacks = new List<InventoryStack>(count);

            for (var index = 0; index < count; index++) {
                stacks.Add(new InventoryStack {
                    ItemId = 1000 + index, Count = index % 64, Slot = index, Durability = index * 0.25f
                });
            }

            return stacks;
        }

        private static int CountExceptions(Action action) {
            var before = _exceptionsThroughPack;
            action();
            return _exceptionsThroughPack - before;
        }
    }
}
