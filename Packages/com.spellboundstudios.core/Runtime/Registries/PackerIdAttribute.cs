// Copyright (c) Spellbound Studios. All rights reserved.

using System;

namespace Spellbound.Core.Packing {
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
    public sealed class PackerIdAttribute : Attribute {
        public string Id { get; }

        public PackerIdAttribute(string id) => Id = id;
    }
}