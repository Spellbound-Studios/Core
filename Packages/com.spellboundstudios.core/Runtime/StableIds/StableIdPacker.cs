// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Spellbound.Core.Packing;

namespace Spellbound.Core.StableIds {
    public static class StableIdPacker {
        public static void Write(ref Span<byte> buffer, StableId id) {
            Packer.WriteULong(ref buffer, id.Value);
        }

        public static StableId Read(ref ReadOnlySpan<byte> buffer) {
            return new StableId(Packer.ReadULong(ref buffer));
        }

        public static bool TryRead(ref ReadOnlySpan<byte> buffer, out StableId id) {
            var read = Packer.TryReadULong(ref buffer, out var value);
            id = new StableId(value);
            return read;
        }
    }
}
