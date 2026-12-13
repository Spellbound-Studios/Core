// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Observations;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class PaletteObservations {
        public static readonly Cost Blend = CoreKit.Observations.Cost("mygame.palette.blend",
            "Time to blend two colour palettes.", ObservationUnit.Milliseconds, 0.5, 0);
    }
}
