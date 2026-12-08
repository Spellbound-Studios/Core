// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Packing;

namespace Spellbound.Core.Editor.Tests {
    public class PayloadDecodeLimitTests {
        private const int Limit = 64;

        private static readonly PackingLimits Limits = new(Limit, Limit, Limit);

        private struct Reading : IPacker {
            public int Value;

            public void Pack(ref Span<byte> buffer) => Packer.WriteInt(ref buffer, Value);

            public void Unpack(ref ReadOnlySpan<byte> buffer) => Value = Packer.ReadInt(ref buffer);
        }

        [PackerId("spellbound.core.tests.decode-limit-gauge")]
        private struct Gauge : ISmartPacker {
            public int Value;

            public uint Hash => SmartPackerRegistry.GetHash<Gauge>();

            public ISmartPacker CreateNewInstance() => new Gauge();

            public void Pack(ref Span<byte> buffer) => Packer.WriteInt(ref buffer, Value);

            public void Unpack(ref ReadOnlySpan<byte> buffer) => Value = Packer.ReadInt(ref buffer);
        }

        [Test]
        public void TryUnpackRefusesBytesOverTheLimitNamingTheType() {
            var bytes = new byte[Limit + 1];

            var exception = Assert.Throws<PayloadLimitException>(() => Packer.TryUnpack<Reading>(bytes, Limits, out _));

            AssertNames(typeof(Reading), exception);
        }

        [Test]
        public void UnpackListFromBytesRefusesBytesOverTheLimitNamingTheList() {
            var bytes = Packer.PackListToBytes(Readings(20));

            var exception = Assert.Throws<PayloadLimitException>(() =>
                Packer.UnpackListFromBytes<Reading>(bytes, Limits));

            AssertNames(typeof(List<Reading>), exception);
        }

        [Test]
        public void UnpackArrayFromBytesRefusesBytesOverTheLimitNamingTheArray() {
            var bytes = Packer.PackArrayToBytes(Readings(20).ToArray());

            var exception = Assert.Throws<PayloadLimitException>(() =>
                Packer.UnpackArrayFromBytes<Reading>(bytes, Limits));

            AssertNames(typeof(Reading[]), exception);
        }

        [Test]
        public void TrySmartUnpackRefusesBytesOverTheLimitNamingTheType() {
            var bytes = new byte[Limit + 1];

            var exception = Assert.Throws<PayloadLimitException>(() =>
                Packer.TrySmartUnpack<Gauge>(bytes, Limits, out _));

            AssertNames(typeof(Gauge), exception);
        }

        [Test]
        public void SmartListFromBytesRefusesBytesOverTheLimitNamingTheList() {
            var gauges = new List<Gauge>();

            for (var index = 0; index < 20; index++) {
                gauges.Add(new Gauge { Value = index });
            }

            var bytes = Packer.SmartListToBytes(gauges);

            var exception = Assert.Throws<PayloadLimitException>(() =>
                Packer.SmartListFromBytes<Gauge>(bytes, Limits));

            AssertNames(typeof(List<Gauge>), exception);
        }

        [Test]
        public void SmartUnpackRefusesBytesOverTheLimit() {
            var bytes = new byte[Limit + 1];

            var exception = Assert.Throws<PayloadLimitException>(() => bytes.SmartUnpack(Limits));

            AssertNames(typeof(ISmartPacker), exception);
        }

        [Test]
        public void BytesExactlyAtTheLimitUnpackThroughEveryEntry() {
            var readings = Readings(15);
            var listBytes = Packer.PackListToBytes(readings);
            var arrayBytes = Packer.PackArrayToBytes(readings.ToArray());
            var single = Packer.ToBytes(new Reading { Value = 5 });
            var smart = Packer.SmartToBytes(new Gauge { Value = 6 });

            Assert.AreEqual(Limit, listBytes.Length);
            Assert.AreEqual(readings, Packer.UnpackListFromBytes<Reading>(listBytes, Limits));
            Assert.AreEqual(readings.ToArray(), Packer.UnpackArrayFromBytes<Reading>(arrayBytes, Limits));
            Assert.IsTrue(Packer.TryUnpack<Reading>(single, Limits, out var reading));
            Assert.AreEqual(5, reading.Value);
            Assert.IsTrue(Packer.TrySmartUnpack<Gauge>(smart, Limits, out var gauge));
            Assert.AreEqual(6, gauge.Value);
            Assert.AreEqual(6, ((Gauge)smart.SmartUnpack(Limits)).Value);
        }

        private static List<Reading> Readings(int count) {
            var readings = new List<Reading>(count);

            for (var index = 0; index < count; index++) {
                readings.Add(new Reading { Value = index });
            }

            return readings;
        }

        private static void AssertNames(Type payloadType, PayloadLimitException exception) {
            Assert.AreEqual(payloadType, exception.PayloadType);
            Assert.AreEqual(Limit, exception.MaximumPayloadBytes);
        }
    }
}
