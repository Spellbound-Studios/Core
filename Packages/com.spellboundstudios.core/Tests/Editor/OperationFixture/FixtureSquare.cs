// Copyright (c) Spellbound Studios. All rights reserved.

namespace Spellbound.Core.Editor.Tests.OperationFixture {
    public sealed class FixtureSquare : FixtureShape {
        public FixtureSquare(string name) : base(name) { }

        public override string ToString() {
            return "a square called " + Name;
        }
    }
}
