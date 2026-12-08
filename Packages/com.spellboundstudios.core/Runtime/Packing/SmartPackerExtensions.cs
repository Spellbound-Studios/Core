// Copyright (c) Spellbound Studios. All rights reserved.

using System;

namespace Spellbound.Core.Packing {
    public static class SmartPackerExtensions {
        public static ISmartPacker SmartUnpack(this byte[] data) => SmartUnpack(data, PackingLimits.Default);

        public static ISmartPacker SmartUnpack(this byte[] data, in PackingLimits limits) {
            if (data != null && data.Length > limits.MaximumPayloadBytes) {
                throw new PayloadLimitException(typeof(ISmartPacker), limits.MaximumPayloadBytes);
            }

            ReadOnlySpan<byte> span = data;
            var hash = Packer.ReadUInt(ref span);
            if (!SmartPackerRegistry.TryCreateInstance(hash, out var instance))
                throw new Exception($"SmartUnpack: no registered packer for hash {hash}");
            instance.Unpack(ref span);
            return instance;
        }
        
        public static byte[] SmartPack(this ISmartPacker packer) => SmartPack(packer, PackingLimits.Default);

        public static byte[] SmartPack(this ISmartPacker packer, in PackingLimits limits) {
            return Packer.BuildPayload((ref Span<byte> buffer) => {
                Packer.WriteUInt(ref buffer, packer.Hash);
                packer.Pack(ref buffer);
            }, packer?.GetType(), limits);
        }
    }
}