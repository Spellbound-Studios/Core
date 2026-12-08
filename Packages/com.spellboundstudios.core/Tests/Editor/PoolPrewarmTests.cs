// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Pooling;
using UnityEngine.Pool;

namespace Spellbound.Core.Editor.Tests {
    public class PoolPrewarmTests {
        private class Spare { }

        private int _created;
        private int _destroyed;

        [SetUp]
        public void ResetCounts() {
            _created = 0;
            _destroyed = 0;
        }

        private ObjectPool<Spare> CountingPool(int maximumSize = 10000) {
            return new ObjectPool<Spare>(() => {
                _created++;

                return new Spare();
            }, actionOnDestroy: _ => _destroyed++, maxSize: maximumSize);
        }

        [Test]
        public void PrewarmOfSixteenLeavesSixteenInactiveSparesAndRunsTheCreatorSixteenTimes() {
            var pool = CountingPool();

            pool.Prewarm(16);

            Assert.AreEqual(16, pool.CountInactive);
            Assert.AreEqual(0, pool.CountActive);
            Assert.AreEqual(16, _created);
        }

        [Test]
        public void PrewarmCreatesOnlyTheShortfallOverTheSparesAlreadyInThePool() {
            var pool = CountingPool();
            pool.Prewarm(4);

            pool.Prewarm(16);

            Assert.AreEqual(16, pool.CountInactive);
            Assert.AreEqual(16, _created);
        }

        [Test]
        public void PrewarmPastTheMaximumSizeKeepsTheMaximumAndDestroysTheRest() {
            var pool = CountingPool(8);

            pool.Prewarm(16);

            Assert.AreEqual(8, pool.CountInactive);
            Assert.AreEqual(16, _created);
            Assert.AreEqual(8, _destroyed);
        }

        [Test]
        public void PrewarmOfZeroCreatesNothing() {
            var pool = CountingPool();

            pool.Prewarm(0);

            Assert.AreEqual(0, pool.CountInactive);
            Assert.AreEqual(0, _created);
        }
    }
}
