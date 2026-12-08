// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Operations;

namespace Spellbound.Core.Editor.Tests.OperationFixture {
    public sealed class FixtureCollidingOperations {
        [Operation("nqgywjog", "Has a name whose identifier is the identifier of gslhttku.", OperationEffect.Reads)]
        public string First() => "first";

        [Operation("gslhttku", "Has a name whose identifier is the identifier of nqgywjog.", OperationEffect.Reads)]
        public string Second() => "second";
    }
}
