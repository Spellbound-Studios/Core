// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Buffers;
using NUnit.Framework;
using NUnit.Framework.Constraints;
using Spellbound.Core.Packing;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Spellbound.Core.Editor.Tests {
    public class PooledPackedBytesTests {
        private struct Position : IPacker {
            public int Id;
            public float X;
            public float Y;
            public float Z;

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteInt(ref buffer, Id);
                Packer.WriteFloat(ref buffer, X);
                Packer.WriteFloat(ref buffer, Y);
                Packer.WriteFloat(ref buffer, Z);
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                Id = Packer.ReadInt(ref buffer);
                X = Packer.ReadFloat(ref buffer);
                Y = Packer.ReadFloat(ref buffer);
                Z = Packer.ReadFloat(ref buffer);
            }
        }

        private static readonly Position Sample = new() { Id = 3, X = 1f, Y = 2f, Z = 3f };

        [Test]
        public void APooledPackAfterWarmUpAllocatesNothing() {
            var position = Sample;
            TestDelegate action = () => {
                using var packed = Packer.PackPooled(in position);
            };

            for (var warm = 0; warm < 3; warm++) {
                action();
            }

            var constraint = ((IResolveConstraint)Is.Not.AllocatingGCMemory()).Resolve();
            constraint.ApplyTo(action);
            Assert.That(action, constraint);
        }

        [Test]
        public void DisposingReturnsTheArrayAndTheNextRentOfThatSizeHandsItBack() {
            var limits = new PackingLimits(16, 4096, 1 << 20);
            byte[] array;

            using (var packed = Packer.PackPooled(in Sample, limits)) {
                array = packed.Array;
                Assert.AreEqual(16, packed.Length);
                Assert.AreEqual(Packer.ToBytes(Sample), packed.Bytes.ToArray());
            }

            var rented = ArrayPool<byte>.Shared.Rent(array.Length);

            try {
                Assert.AreSame(array, rented);
            }
            finally {
                ArrayPool<byte>.Shared.Return(rented);
            }
        }

        [Test]
        public void ADefaultValueHoldsNoBytesAndDisposesSafely() {
            var empty = default(PooledPackedBytes);

            Assert.AreEqual(0, empty.Length);
            Assert.AreEqual(0, empty.Bytes.Length);
            Assert.AreEqual(0, empty.Array.Length);
            empty.Dispose();
        }
    }
}
