// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Authoring;
using Spellbound.Core.Registries;
using Spellbound.Core.StableIds;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.AuthoringFixture {
    public class FixtureStableIdDefinition : StableIdAsset, IAuthoredDefinition {
        public string title;
        public int threshold;
        [HideInInspector] public StableId[] rowIds;
        public FixturePart[] parts = System.Array.Empty<FixturePart>();

        public void Validate(ValidationReport report) { }
    }
}
