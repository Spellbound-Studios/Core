// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Observations;

namespace Spellbound.Core.Editor.Tests {
    public static class ListPagingObservations {
        public static readonly Counter Ore = CoreKit.Observations.Counter("pagingtests.listing.ore",
            "A key the paged listing shows first.");

        public static readonly Counter Quartz = CoreKit.Observations.Counter("pagingtests.listing.quartz",
            "A key the paged listing shows second.");

        public static readonly Counter Slate = CoreKit.Observations.Counter("pagingtests.listing.slate",
            "A key the paged listing shows third.");
    }
}
