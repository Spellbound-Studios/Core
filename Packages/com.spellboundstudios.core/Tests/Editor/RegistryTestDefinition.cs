// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.StableIds;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public sealed class RegistryTestDefinition : ScriptableObject, IStableIdEntry {
        public StableId id;
        public string definitionName;

        public StableId Id => id;
    }
}
