// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Authoring;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.AuthoringFixture {
    public class FixtureLayerMaskDefinition : ScriptableObject, IAuthoredDefinition {
        public LayerMask groundLayers;

        public void Validate(ValidationReport report) { }
    }
}
