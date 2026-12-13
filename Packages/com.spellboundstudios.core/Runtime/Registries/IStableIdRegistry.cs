// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using Spellbound.Core.StableIds;

namespace Spellbound.Core.Registries {
    public interface IStableIdRegistry<TEntry> where TEntry : class {
        bool TryGet(StableId id, out TEntry entry);
        TEntry Get(StableId id);
        bool Contains(StableId id);
        int Count { get; }
        IReadOnlyList<TEntry> All { get; }
    }
}
