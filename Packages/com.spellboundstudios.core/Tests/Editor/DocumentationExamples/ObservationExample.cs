// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Observations;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class ObservationExample {
        public static void MeasureOneBlend(ObservationContext world) {
            using (PaletteObservations.Blend.Measure(world)) {
                BlendPalettes();
            }
        }

        private static void BlendPalettes() { }
    }
}
