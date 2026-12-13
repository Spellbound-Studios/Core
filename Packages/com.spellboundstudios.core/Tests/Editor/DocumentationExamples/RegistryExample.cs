// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Registries;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class RegistryExample {
        public static ColorPalette FindTheWarmPalette() {
            var palettes = AssetRegistry<ColorPalette>.FromEntriesAsset<ColorPaletteEntries>(palette => palette.name);
            var warm = palettes.Get("Warm");
            return warm;
        }
    }
}
