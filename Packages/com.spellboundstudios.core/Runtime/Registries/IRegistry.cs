// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;

namespace Spellbound.Core.Registries {
    public interface IRegistry<TEntry> where TEntry : class {
        bool TryGet(uint hash, out TEntry entry);
        TEntry Get(uint hash);
        bool Contains(uint hash);
        int Count { get; }
        IReadOnlyList<TEntry> All { get; }
    }
}
