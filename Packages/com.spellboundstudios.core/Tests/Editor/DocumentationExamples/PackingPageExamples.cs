// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Spellbound.Core.Logging;
using Spellbound.Core.Packing;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public struct ShipState : IPacker {
        public Vector3 position;
        public Quaternion rotation;
        public int crew;

        public void Pack(ref Span<byte> buffer) {
            Packer.WriteVector3(ref buffer, in position);
            Packer.WriteQuaternion(ref buffer, in rotation);
            Packer.WriteVarInt(ref buffer, crew);
        }

        public void Unpack(ref ReadOnlySpan<byte> buffer) {
            position = Packer.ReadVector3(ref buffer);
            rotation = Packer.ReadQuaternion(ref buffer);
            crew = Packer.ReadVarInt(ref buffer);
        }
    }

    public static class PackingPageExamples {
        public static void PackWithoutAllocating(ShipState ship) {
            Span<byte> buffer = stackalloc byte[64];

            if (CoreKit.Packing.TryPack(in ship, buffer, out var written)) {
                Send(buffer.Slice(0, written));
            }

            using (var pooled = CoreKit.Packing.PackPooled(in ship)) {
                Send(pooled.Bytes);
            }
        }

        public static void ReadBytesFromTheWire(ReadOnlySpan<byte> received) {
            if (!CoreKit.Packing.TryUnpack(received, out ShipState arrived)) {
                Log.Warn("A ship state arrived short or with bytes left over.");
            }

            var reader = received;
            var limits = new DecodeLimits(256, 4096, 64);

            if (Packer.TryReadString(ref reader, in limits, out var captain)
                && Packer.TryReadVarInt(ref reader, out var crew)) {
                Log.Info(captain + " leads a crew of " + crew + ".");
            }
        }

        public static void BoundTheSize(ShipState ship) {
            var bounds = new PackingLimits(1024, 4096, 65536);

            try {
                Send(Packer.ToBytes(in ship, in bounds));
            }
            catch (PayloadLimitException exception) {
                Log.Error(exception.PayloadType.Name + " is over " + exception.MaximumPayloadBytes + " bytes.");
            }
        }

        public static void PackBits() {
            Span<byte> bits = stackalloc byte[16];
            var writer = new BitWriter(bits);
            var health = Quantization.Linear(0f, 100f, 7);
            writer.WriteBool(true);
            writer.WriteQuantized(57.5f, in health);

            var bitReader = new BitReader(writer.Written);

            if (bitReader.TryReadBool(out var alive) && bitReader.TryReadQuantized(in health, out var restored)) {
                Log.Info("Alive " + alive + " with " + restored + " health.");
            }
        }

        public static void SendOnlyWhatChanged(byte[] baseline, byte[] current) {
            var delta = new byte[PayloadDelta.LargestDeltaBytes(current.Length)];

            if (CoreKit.Packing.PackDelta(baseline, current, delta, out var deltaLength)) {
                Send(new ReadOnlySpan<byte>(delta, 0, deltaLength));
            }
        }

        public static void NoticeALayoutChange() {
            var fingerprint = CoreKit.Packing.Fingerprint(typeof(ShipState), out var coversEncoding);
            Log.Info(CoreKit.Packing.Describe(typeof(ShipState)));
        }

        private static void Send(ReadOnlySpan<byte> bytes) { }
    }
}
