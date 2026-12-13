// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Hashing;
using Spellbound.Core.StableIds;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class StableIdExample {
        public static StableId ReadTheId(ColorPalette palette) {
            var key = StableHash.Fnv1A64("palette.warm");
            var id = palette.Id;
            return id;
        }
    }
}
