// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Spellbound.Core.Registries;

namespace Spellbound.Core.Packing {
    public interface ISmartPacker : IPacker, IRegistryEntry {
        ISmartPacker CreateNewInstance();
    }
}
