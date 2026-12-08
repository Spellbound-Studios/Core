// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Packing;

namespace Spellbound.Core.Editor.Tests {
    public class PayloadLimitExceptionTests {
        private const int Limit = 4100;

        private static readonly PackingLimits Limits = new(4096, 4096, Limit);

        private struct InventoryStack : IPacker {
            public int ItemId;
            public int Count;
            public int Slot;
            public float Durability;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteInt(ref buffer, ItemId);
                Packer.WriteInt(ref buffer, Count);
                Packer.WriteInt(ref buffer, Slot);
                Packer.WriteFloat(ref buffer, Durability);
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                ItemId = Packer.ReadInt(ref buffer);
                Count = Packer.ReadInt(ref buffer);
                Slot = Packer.ReadInt(ref buffer);
                Durability = Packer.ReadFloat(ref buffer);
            }
        }

        private struct Inventory : IPacker {
            public List<InventoryStack> Stacks;

            public void Pack(ref Span<byte> buffer) => Packer.PackList(ref buffer, Stacks);

            public void Unpack(ref ReadOnlySpan<byte> buffer) => Stacks = Packer.UnpackList<InventoryStack>(ref buffer);
        }

        [PackerId("spellbound.core.tests.limit-shelf")]
        private struct LimitShelf : ISmartPacker {
            public List<InventoryStack> Stacks;

            public uint Hash => SmartPackerRegistry.GetHash<LimitShelf>();

            public ISmartPacker CreateNewInstance() => new LimitShelf();

            public void Pack(ref Span<byte> buffer) => Packer.PackList(ref buffer, Stacks);

            public void Unpack(ref ReadOnlySpan<byte> buffer) => Stacks = Packer.UnpackList<InventoryStack>(ref buffer);
        }

        [Test]
        public void ThreeHundredStacksOverTheLimitAreRefusedByName() {
            var stacks = Stacks(300);

            var exception = Assert.Throws<PayloadLimitException>(() => Packer.PackListToBytes(stacks, Limits));

            Assert.AreEqual("List<InventoryStack> is over the largest allowed payload of 4100 bytes",
                exception.Message);
        }

        [Test]
        public void TheExceptionCarriesThePayloadTypeAndTheLimit() {
            var stacks = Stacks(300);

            var exception = Assert.Throws<PayloadLimitException>(() => Packer.PackListToBytes(stacks, Limits));

            Assert.AreEqual(typeof(List<InventoryStack>), exception.PayloadType);
            Assert.AreEqual(Limit, exception.MaximumPayloadBytes);
        }

        [Test]
        public void PooledBytesOverTheLimitAreRefusedNamingTheType() {
            var inventory = new Inventory { Stacks = Stacks(300) };

            var exception = Assert.Throws<PayloadLimitException>(() => Packer.PackPooled(in inventory, Limits));

            Assert.AreEqual(Limit, exception.MaximumPayloadBytes);
            Assert.AreEqual(typeof(Inventory), exception.PayloadType);
        }

        [Test]
        public void OnlyARawWriterIsNamedAsAWriter() {
            var stacks = Stacks(300);

            var pooled = Assert.Throws<PayloadLimitException>(() =>
                Packer.PackPooled((ref Span<byte> buffer) => Packer.PackList(ref buffer, stacks), Limits));
            var built = Assert.Throws<PayloadLimitException>(() =>
                Packer.BuildPayload((ref Span<byte> buffer) => Packer.PackList(ref buffer, stacks), Limits));

            Assert.AreEqual(typeof(Packer.PackWriter), pooled.PayloadType);
            Assert.AreEqual(typeof(Packer.PackWriter), built.PayloadType);
        }

        [Test]
        public void ASmartPackOverTheLimitNamesThePackerType() {
            ISmartPacker shelf = new LimitShelf { Stacks = Stacks(300) };

            var exception = Assert.Throws<PayloadLimitException>(() => shelf.SmartPack(Limits));

            Assert.AreEqual(typeof(LimitShelf), exception.PayloadType);
            Assert.AreEqual("LimitShelf is over the largest allowed payload of 4100 bytes", exception.Message);
        }

        [Test]
        public void BytesOverTheDecodingLimitAreRefusedNamingTheType() {
            var bytes = Packer.ToBytes(new Inventory { Stacks = Stacks(300) });

            var exception = Assert.Throws<PayloadLimitException>(() => Packer.FromBytes<Inventory>(bytes, Limits));

            Assert.AreEqual(typeof(Inventory), exception.PayloadType);
            Assert.AreEqual(Limit, exception.MaximumPayloadBytes);
            Assert.AreEqual("Inventory is over the largest allowed payload of 4100 bytes", exception.Message);
        }

        [Test]
        public void APayloadExactlyAtTheLimitPacksToTheLimitsLength() {
            var stacks = Stacks(256);
            byte[] bytes = null;

            Assert.DoesNotThrow(() => bytes = Packer.PackListToBytes(stacks, Limits));
            Assert.AreEqual(Limit, bytes.Length);
            Assert.AreEqual(Limit, Packer.FromBytes<Inventory>(bytes, Limits).Stacks.Count * 16 + sizeof(int));
        }

        [Test]
        public void ArraysAndNestedGenericsAreNamedAsTheyAreWritten() {
            var array = new PayloadLimitException(typeof(InventoryStack[]), 8);
            var nested = new PayloadLimitException(typeof(Dictionary<int, List<string>>), 8);

            Assert.AreEqual("InventoryStack[] is over the largest allowed payload of 8 bytes", array.Message);
            Assert.AreEqual("Dictionary<int, List<string>> is over the largest allowed payload of 8 bytes",
                nested.Message);
        }

        private static List<InventoryStack> Stacks(int count) {
            var stacks = new List<InventoryStack>(count);

            for (var index = 0; index < count; index++) {
                stacks.Add(new InventoryStack { ItemId = index, Count = 1, Slot = index, Durability = 1f });
            }

            return stacks;
        }
    }
}
