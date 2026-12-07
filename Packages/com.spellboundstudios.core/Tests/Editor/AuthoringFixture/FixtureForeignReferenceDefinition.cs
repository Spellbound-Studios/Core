// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Authoring;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.AuthoringFixture {
    public class FixtureForeignReferenceDefinition : ScriptableObject, IAuthoredDefinition {
        [SerializeReference] public object value;

        public void Validate(ValidationReport report) { }
    }
}
