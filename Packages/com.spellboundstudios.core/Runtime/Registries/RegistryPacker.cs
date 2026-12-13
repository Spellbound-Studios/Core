// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Spellbound.Core.Packing;
using Spellbound.Core.StableIds;

namespace Spellbound.Core.Registries {
    public static class RegistryPacker {
        public static void Write(ref Span<byte> buffer, IRegistryEntry entry) =>
                Packer.WriteUInt(ref buffer, entry?.Hash ?? 0u);

        public static TEntry Read<TEntry>(ref ReadOnlySpan<byte> buffer, IRegistry<TEntry> registry)
                where TEntry : class {
            var hash = Packer.ReadUInt(ref buffer);

            if (hash == 0u || registry == null)
                return null;

            return registry.TryGet(hash, out var entry)
                    ? entry
                    : null;
        }

        public static void Write(ref Span<byte> buffer, IStableIdEntry entry) =>
                StableIdPacker.Write(ref buffer, entry?.Id ?? StableId.None);

        public static TEntry Read<TEntry>(ref ReadOnlySpan<byte> buffer, IStableIdRegistry<TEntry> registry)
                where TEntry : class {
            var id = StableIdPacker.Read(ref buffer);

            return registry != null && registry.TryGet(id, out var entry)
                    ? entry
                    : null;
        }
    }
}
