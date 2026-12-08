// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Authoring;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.AuthoringFixture {
    public abstract class FixtureBaseDefinition : ScriptableObject, IAuthoredDefinition {
        public string label;

        public void Validate(ValidationReport report) { }
    }
}
