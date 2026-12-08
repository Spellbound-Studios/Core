// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Packing;

namespace Spellbound.Core.Editor.Tests {
    public class SmartPayloadRuntimeTypeTests {
        private static readonly PackingLimits Limits = new(4, 4, 8);

        [PackerId("spellbound.core.tests.runtime-type-crate")]
        private struct RuntimeTypeCrate : ISmartPacker {
            public long First;
            public long Second;

            public uint Hash => SmartPackerRegistry.GetHash<RuntimeTypeCrate>();

            public ISmartPacker CreateNewInstance() => new RuntimeTypeCrate();

            public void Pack(ref Span<byte> buffer) {
                Packer.WriteLong(ref buffer, First);
                Packer.WriteLong(ref buffer, Second);
            }

            public void Unpack(ref ReadOnlySpan<byte> buffer) {
                First = Packer.ReadLong(ref buffer);
                Second = Packer.ReadLong(ref buffer);
            }
        }

        [Test]
        public void ASmartValuePackedThroughItsInterfaceIsRefusedByItsOwnType() {
            ISmartPacker crate = new RuntimeTypeCrate { First = 1, Second = 2 };

            var exception = Assert.Throws<PayloadLimitException>(() => Packer.SmartToBytes(crate, Limits));

            Assert.AreEqual(typeof(RuntimeTypeCrate), exception.PayloadType);
            StringAssert.StartsWith("RuntimeTypeCrate is over", exception.Message);
        }

        [Test]
        public void ASmartValuePackedByItsOwnTypeIsRefusedByItsOwnType() {
            var crate = new RuntimeTypeCrate { First = 1, Second = 2 };

            var exception = Assert.Throws<PayloadLimitException>(() => Packer.SmartToBytes(crate, Limits));

            Assert.AreEqual(typeof(RuntimeTypeCrate), exception.PayloadType);
        }
    }
}
