// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Authoring;
using Spellbound.Core.Registries;

namespace Spellbound.Core.Editor.Tests.AuthoringFixture {
    public class FixtureStableIdDefinition : StableIdAsset, IAuthoredDefinition {
        public string title;
        public int threshold;

        public void Validate(ValidationReport report) { }
    }
}
