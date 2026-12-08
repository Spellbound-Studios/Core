// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Operations;

namespace Spellbound.Core.Editor.Tests.OperationFixture {
    public sealed class FixtureAuthorityOperations {
        public int Seized { get; private set; }

        [Operation("seize", "Takes the world over; only a caller with authority may run it.", OperationEffect.Destroys,
            Audience = OperationAudiences.Authority)]
        public string Seize() {
            Seized++;
            return "seized";
        }
    }
}
