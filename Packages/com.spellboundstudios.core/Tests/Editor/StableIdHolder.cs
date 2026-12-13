// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.StableIds;
using Spellbound.Core.Tooling;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public sealed class StableIdHolder : ScriptableObject {
        public StableId id;
        [Immutable] public int revision;
    }
}
