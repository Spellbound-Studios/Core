// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Spellbound.Core.Authoring;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.AuthoringFixture {
    public class FixtureGameValueDefinition : ScriptableObject, IAuthoredDefinition {
        public FixtureGameValue reward = new FixtureGameValue();

        public void Validate(ValidationReport report) { }
    }

    [Serializable]
    public class FixtureGameValue {
        public int amount = 3;
    }
}
