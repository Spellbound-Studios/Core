// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Buffers;
using System.Text;
using NUnit.Framework;
using Spellbound.Core.Packing;

namespace Spellbound.Core.Editor.Tests {
    public class PackerDirectWriteTests {
        private const string Secret = "password=hunter2";

        private static byte[] Pattern(int length) {
            var data = new byte[length];

            for (var index = 0; index < data.Length; index++) {
                data[index] = (byte)(index * 7 + 3);
            }

            return data;
        }

        private static void PackSecret(ref Span<byte> buffer) {
            Packer.WriteInt(ref buffer, 0x5EC12E7);
            Packer.WriteString(ref buffer, Secret);
        }

        private static bool Contains(ReadOnlySpan<byte> bytes, string text) =>
            bytes.IndexOf(Encoding.UTF8.GetBytes(text)) >= 0;

        private static void FillPooledArrays(params int[] sizes) {
            var secret = Encoding.UTF8.GetBytes(Secret);

            foreach (var size in sizes) {
                var array = ArrayPool<byte>.Shared.Rent(size);

                for (var offset = 0; offset + secret.Length <= array.Length; offset += secret.Length) {
                    secret.CopyTo(array, offset);
                }

                ArrayPool<byte>.Shared.Return(array);
            }
        }

        [Test]
        public void AWriterThatCopiesPastTheStackBufferPacksTheRightBytes() {
            var data = Pattern(5000);

            var bytes = Packer.BuildPayload((ref Span<byte> buffer) => {
                Packer.WriteInt(ref buffer, data.Length);
                data.AsSpan().CopyTo(buffer);
                buffer = buffer[data.Length..];
            }, PackingLimits.Default);

            Assert.AreEqual(5004, bytes.Length);
            Assert.AreEqual(5000, BitConverter.ToInt32(bytes, 0));
            CollectionAssert.AreEqual(data, bytes.AsSpan(4).ToArray());
        }

        [Test]
        public void AWriterThatIndexesPastTheStackBufferPacksTheRightBytes() {
            var data = Pattern(6000);

            var bytes = Packer.BuildPayload((ref Span<byte> buffer) => {
                Packer.WriteInt(ref buffer, data.Length);

                for (var index = 0; index < data.Length; index++) {
                    buffer[index] = data[index];
                }

                buffer = buffer[data.Length..];
            }, PackingLimits.Default);

            Assert.AreEqual(6004, bytes.Length);
            CollectionAssert.AreEqual(data, bytes.AsSpan(4).ToArray());
        }

        [Test]
        public void APooledWriterThatCopiesPastTwoRentsPacksTheRightBytes() {
            var data = Pattern(20000);

            using var packed = Packer.PackPooled((ref Span<byte> buffer) => {
                Packer.WriteInt(ref buffer, data.Length);
                data.AsSpan().CopyTo(buffer);
                buffer = buffer[data.Length..];
            }, PackingLimits.Default);

            Assert.AreEqual(20004, packed.Length);
            CollectionAssert.AreEqual(data, packed.Bytes[4..].ToArray());
        }

        [Test]
        public void AWriterThatCopiesPastTheLimitIsRefusedByTheLimit() {
            var data = Pattern(300);
            var limits = new PackingLimits(64, 64, 256);

            var exception = Assert.Throws<PayloadLimitException>(() => Packer.BuildPayload((ref Span<byte> buffer) => {
                data.AsSpan().CopyTo(buffer);
                buffer = buffer[data.Length..];
            }, limits));

            Assert.AreEqual(256, exception.MaximumPayloadBytes);
        }

        [Test]
        public void ASkippedSlotNeverCarriesAnEarlierPayloadFromTheStack() {
            Packer.BuildPayload(PackSecret, PackingLimits.Default);

            var bytes = Packer.BuildPayload((ref Span<byte> buffer) => {
                var slot = buffer;
                buffer = buffer[24..];

                for (var index = 0; index < 2000; index++) {
                    Packer.WriteInt(ref buffer, 7);
                }

                Packer.WriteInt(ref slot, 2000);
            }, PackingLimits.Default);

            Assert.AreEqual(8024, bytes.Length);
            Assert.IsFalse(Contains(bytes, Secret));
            CollectionAssert.AreEqual(new byte[24], bytes.AsSpan(0, 24).ToArray());
        }

        [Test]
        public void ASkippedSlotNeverCarriesAnEarlierPayloadFromAPooledArray() {
            Packer.PackPooled(PackSecret, PackingLimits.Default).Dispose();

            using var packed = Packer.PackPooled((ref Span<byte> buffer) => {
                buffer = buffer[24..];
                Packer.WriteInt(ref buffer, 7);
            }, PackingLimits.Default);

            Assert.AreEqual(28, packed.Length);
            Assert.IsFalse(Contains(packed.Bytes, Secret));
        }

        [Test]
        public void ASkippedSlotNeverCarriesStaleBytesFromAGrownArray() {
            FillPooledArrays(8192, 16384);

            var bytes = Packer.BuildPayload((ref Span<byte> buffer) => {
                for (var index = 0; index < 1250; index++) {
                    Packer.WriteInt(ref buffer, 7);
                }

                buffer = buffer[3000..];

                for (var index = 0; index < 1250; index++) {
                    Packer.WriteInt(ref buffer, 7);
                }
            }, PackingLimits.Default);

            Assert.AreEqual(13000, bytes.Length);
            Assert.IsFalse(Contains(bytes, Secret));
        }
    }
}
