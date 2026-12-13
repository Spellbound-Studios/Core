// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Authoring;
using Spellbound.Core.Registries;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public sealed class ColorPalette : StableIdAsset, IAuthoredDefinition {
        public Color[] colors = new Color[0];

        public void Validate(ValidationReport report) {
            if (colors.Length == 0) {
                report.Error("mygame.empty-palette", "A palette needs at least one colour.", "colors");
            }
        }
    }
}
