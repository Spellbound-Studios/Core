// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Simulation;
using Spellbound.Core.Testing;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class TestingExample {
        public static void PinTheFirstRoll(string expectedHexadecimal) {
            var hash = GoldenHash.Start().Append(new SeededStream(7).NextUnsigned());
            DeterminismAssert.GoldenHash(expectedHexadecimal, hash, "the first roll of seed 7");
        }
    }
}
