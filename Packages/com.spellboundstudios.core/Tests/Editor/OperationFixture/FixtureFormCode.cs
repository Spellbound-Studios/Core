// Copyright (c) Spellbound Studios. All rights reserved.

namespace Spellbound.Core.Editor.Tests.OperationFixture {
    public readonly struct FixtureFormCode {
        public string Letters { get; }
        public int Number { get; }

        public FixtureFormCode(string letters, int number) {
            Letters = letters;
            Number = number;
        }

        public override string ToString() {
            return Letters + " number " + Number;
        }
    }
}
