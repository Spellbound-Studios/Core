// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Hashing;

namespace Spellbound.Core.Editor.Tests {
    public class StableHashTests {
        [Test]
        public void Fnv1A32MatchesCanonicalVectorAndReservesZeroForNullOrEmpty() {
            Assert.AreEqual(0xE40C292Cu, StableHash.Fnv1A32("a"));
            Assert.AreEqual(0u, StableHash.Fnv1A32((string)null));
            Assert.AreEqual(0u, StableHash.Fnv1A32(string.Empty));
        }
    }
}
