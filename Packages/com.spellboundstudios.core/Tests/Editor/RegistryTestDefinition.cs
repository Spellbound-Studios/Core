// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Registries;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public sealed class RegistryTestDefinition : ScriptableObject, IRegistryEntry {
        public uint hash;
        public string definitionName;

        public uint Hash => hash;
    }
}
