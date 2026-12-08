// Copyright (c) Spellbound Studios. All rights reserved.

namespace Spellbound.Core.Editor.Tests.OperationFixture {
    public class FixtureShape {
        public string Name { get; }

        public FixtureShape(string name) {
            Name = name;
        }

        public override string ToString() {
            return "a shape called " + Name;
        }
    }
}
