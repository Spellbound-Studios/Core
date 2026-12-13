// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Spellbound.Core.Registries;

namespace Spellbound.Core.Editor.Tests {
    public sealed class StableIdMarkedOnEveryValidationTestAsset : StableIdAsset {
        public string note;

        [NonSerialized] public int validations;

        protected override void OnValidateAsset() {
            validations++;
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
