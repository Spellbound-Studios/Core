// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Simulation;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Spellbound.Core.Editor.Tests {
    public class SeededStreamForkAllocationTests {
        [Test]
        public void ForkAllocatesNothing() {
            var stream = new SeededStream(2026);
            var child = new SeededStream(0);
            TestDelegate fork = () => stream.Fork(7, child);
            fork();

            Assert.That(fork, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void ForkReseedsTheChildLikeAFreshStreamOfTheForkedSeed() {
            var stream = new SeededStream(2026);
            var child = new SeededStream(0);
            child.NextUnsigned();

            stream.Fork(7, child);
            var again = new SeededStream(99);
            stream.Fork(7, again);

            Assert.AreEqual(again.Seed, child.Seed);
            Assert.AreEqual(again.State, child.State);
            Assert.AreEqual(new SeededStream(child.Seed).State, child.State);
        }

        [Test]
        public void ForkIntoNoChildThrows() {
            var stream = new SeededStream(2026);

            Assert.Throws<ArgumentNullException>(() => stream.Fork(7, null));
        }
    }
}
