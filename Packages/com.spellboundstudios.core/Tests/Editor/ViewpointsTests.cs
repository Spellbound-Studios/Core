// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using NUnit.Framework.Constraints;
using Spellbound.Core.Viewpoints;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Spellbound.Core.Editor.Tests {
    public class ViewpointsTests {
        private static readonly Vector3 Origin = new Vector3(1f, 2f, 3f);
        private static readonly Vector3 Destination = new Vector3(-4f, 5f, 6f);

        [Test]
        public void Add_IssuesIdsFromOneAndNeverReusesThem() {
            var registry = new Viewpoints.Viewpoints();
            var first = registry.Add(Origin, 50f, 200f);
            var second = registry.Add(Origin, 50f, 200f);
            Assert.IsTrue(registry.Remove(first));
            var third = registry.Add(Origin, 50f, 200f);

            Assert.AreEqual(1u, first.Value);
            Assert.AreEqual(2u, second.Value);
            Assert.AreEqual(3u, third.Value);
            Assert.AreEqual(2, registry.Count);
        }

        [Test]
        public void Add_RefusesANegativeOrUndefinedRadius() {
            var registry = new Viewpoints.Viewpoints();
            Assert.Throws<ArgumentOutOfRangeException>(() => registry.Add(Origin, -1f, 10f));
            Assert.Throws<ArgumentOutOfRangeException>(() => registry.Add(Origin, 10f, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => registry.Add(Origin, float.PositiveInfinity, 10f));
            Assert.AreEqual(0, registry.Count);
        }

        [Test]
        public void Add_RefusesAPositionThatIsNotFinite() {
            var registry = new Viewpoints.Viewpoints();
            Assert.Throws<ArgumentOutOfRangeException>(() => registry.Add(new Vector3(float.NaN, 0f, 0f), 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => registry.Add(new Vector3(0f, float.PositiveInfinity, 0f), 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => registry.Add(new Vector3(0f, 0f, float.NegativeInfinity), 1f, 1f));
            Assert.AreEqual(0, registry.Count);
        }

        [Test]
        public void Move_RefusesAPositionThatIsNotFinite() {
            var registry = new Viewpoints.Viewpoints();
            var id = registry.Add(Origin, 50f, 200f);
            Assert.Throws<ArgumentOutOfRangeException>(() => registry.Move(id, new Vector3(0f, float.NaN, 0f)));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => registry.Move(id, new Vector3(float.NegativeInfinity, 0f, 0f)));
            Assert.AreEqual(Origin, registry.All[0].Position);
        }

        [Test]
        public void Update_ChangesThePositionAndRadiiAndRaisesMovedOnce() {
            var registry = new Viewpoints.Viewpoints();
            var moved = new List<Viewpoint>();
            var id = registry.Add(Origin, 50f, 200f);
            registry.Moved += (in Viewpoint viewpoint) => moved.Add(viewpoint);

            Assert.IsTrue(registry.Update(id, Destination, 10f, 20f));

            Assert.AreEqual(1, moved.Count);
            AssertViewpoint(moved[0], id, Destination, 10f, 20f);
            AssertViewpoint(registry.All[0], id, Destination, 10f, 20f);
        }

        [Test]
        public void Update_AnswersFalseForAnUnknownIdAndRefusesWhatAddRefuses() {
            var registry = new Viewpoints.Viewpoints();
            var id = registry.Add(Origin, 50f, 200f);
            var moved = 0;
            registry.Moved += (in Viewpoint viewpoint) => moved++;

            Assert.IsFalse(registry.Update(new ViewpointId(99), Destination, 1f, 1f));
            Assert.IsFalse(registry.Update(ViewpointId.None, Destination, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => registry.Update(id, Destination, -1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => registry.Update(id, Destination, 1f, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => registry.Update(id, new Vector3(float.NaN, 0f, 0f), 1f, 1f));
            Assert.AreEqual(0, moved);
            AssertViewpoint(registry.All[0], id, Origin, 50f, 200f);
        }

        [Test]
        public void ViewpointId_NoneIsDefaultAndEqualityFollowsTheValue() {
            Assert.AreEqual(default(ViewpointId), ViewpointId.None);
            Assert.IsTrue(ViewpointId.None.IsNone);
            Assert.IsTrue(new ViewpointId(7) == new ViewpointId(7));
            Assert.IsTrue(new ViewpointId(7) != new ViewpointId(8));
            Assert.IsFalse(new ViewpointId(7).IsNone);
        }

        [Test]
        public void Move_AnswersFalseForAnUnknownId() {
            var registry = new Viewpoints.Viewpoints();
            registry.Add(Origin, 50f, 200f);
            Assert.IsFalse(registry.Move(new ViewpointId(99), Destination));
            Assert.IsFalse(registry.Move(ViewpointId.None, Destination));
            Assert.AreEqual(Origin, registry.All[0].Position);
        }

        [Test]
        public void Remove_AnswersFalseTheSecondTime() {
            var registry = new Viewpoints.Viewpoints();
            var id = registry.Add(Origin, 50f, 200f);
            Assert.IsTrue(registry.Remove(id));
            Assert.IsFalse(registry.Remove(id));
            Assert.IsFalse(registry.Remove(ViewpointId.None));
            Assert.AreEqual(0, registry.Count);
        }

        [Test]
        public void Events_FireOnceEachWithTheViewpointsValues() {
            var registry = new Viewpoints.Viewpoints();
            var added = new List<Viewpoint>();
            var moved = new List<Viewpoint>();
            var removed = new List<Viewpoint>();
            registry.Added += (in Viewpoint viewpoint) => added.Add(viewpoint);
            registry.Moved += (in Viewpoint viewpoint) => moved.Add(viewpoint);
            registry.Removed += (in Viewpoint viewpoint) => removed.Add(viewpoint);

            var id = registry.Add(Origin, 50f, 200f);
            Assert.IsTrue(registry.Move(id, Destination));
            Assert.IsTrue(registry.Remove(id));

            Assert.AreEqual(1, added.Count);
            AssertViewpoint(added[0], id, Origin, 50f, 200f);
            Assert.AreEqual(1, moved.Count);
            AssertViewpoint(moved[0], id, Destination, 50f, 200f);
            Assert.AreEqual(1, removed.Count);
            AssertViewpoint(removed[0], id, Destination, 50f, 200f);
        }

        [Test]
        public void Read_FillsTheCallersList() {
            var registry = new Viewpoints.Viewpoints();
            var first = registry.Add(Origin, 50f, 200f);
            var second = registry.Add(Destination, 10f, 20f);
            var into = new List<Viewpoint> { default, default, default };

            registry.Read(into);

            Assert.AreEqual(2, into.Count);
            AssertViewpoint(into[0], first, Origin, 50f, 200f);
            AssertViewpoint(into[1], second, Destination, 10f, 20f);
            Assert.Throws<ArgumentNullException>(() => registry.Read(null));
        }

        [Test]
        public void All_IsASpanOfCountEntries() {
            var registry = new Viewpoints.Viewpoints(1);
            var ids = new List<ViewpointId>();

            for (var i = 0; i < 6; i++) {
                ids.Add(registry.Add(new Vector3(i, 0f, 0f), i, i * 2f));
            }

            registry.Remove(ids[2]);
            var viewpoints = registry.All;

            Assert.AreEqual(registry.Count, viewpoints.Length);
            Assert.AreEqual(5, viewpoints.Length);
            var seen = new HashSet<ViewpointId>();

            foreach (var viewpoint in viewpoints) {
                Assert.IsTrue(seen.Add(viewpoint.Id));
                Assert.AreEqual(viewpoint.Id.Value - 1f, viewpoint.Position.x);
            }

            Assert.IsFalse(seen.Contains(ids[2]));
        }

        [Test]
        public void All_NoAllocation() {
            var registry = new Viewpoints.Viewpoints();
            var id = registry.Add(Origin, 50f, 200f);
            registry.Add(Destination, 10f, 20f);
            var into = new List<Viewpoint> { default, default, default, default };
            var movedCount = 0;
            ViewpointHandler onMoved = (in Viewpoint viewpoint) => movedCount++;
            registry.Moved += onMoved;
            var total = 0f;
            TestDelegate action = () => {
                registry.Move(id, Destination);
                registry.Update(id, Origin, 40f, 100f);
                registry.Read(into);
                var viewpoints = registry.All;

                for (var i = 0; i < viewpoints.Length; i++) {
                    total += viewpoints[i].CollisionRadius;
                }
            };

            action();
            var constraint = ((IResolveConstraint)Is.Not.AllocatingGCMemory()).Resolve();
            constraint.ApplyTo(action);
            Assert.That(action, constraint);
            Assert.Greater(total, 0f);
            Assert.Greater(movedCount, 0);
            Assert.AreEqual(2, into.Count);
        }

        [Test]
        public void TwoRegistriesShareNothing() {
            var first = new Viewpoints.Viewpoints();
            var second = new Viewpoints.Viewpoints();
            var secondEvents = 0;
            second.Added += (in Viewpoint viewpoint) => secondEvents++;
            second.Moved += (in Viewpoint viewpoint) => secondEvents++;
            second.Removed += (in Viewpoint viewpoint) => secondEvents++;

            var inFirst = first.Add(Origin, 50f, 200f);
            first.Move(inFirst, Destination);
            var inSecond = second.Add(Destination, 5f, 6f);

            Assert.AreEqual(1u, inFirst.Value);
            Assert.AreEqual(1u, inSecond.Value);
            Assert.AreEqual(1, secondEvents);
            Assert.AreEqual(1, first.Count);
            Assert.AreEqual(1, second.Count);
            AssertViewpoint(second.All[0], inSecond, Destination, 5f, 6f);

            Assert.IsTrue(first.Remove(inFirst));
            Assert.AreEqual(0, first.Count);
            Assert.AreEqual(1, second.Count);
            Assert.AreEqual(1, secondEvents);
        }

        [Test]
        public void ACrossingIsRemovedFromOneRegistryThenAddedToTheOther() {
            var leaving = new Viewpoints.Viewpoints();
            var entering = new Viewpoints.Viewpoints();
            var order = new List<string>();
            leaving.Removed += (in Viewpoint viewpoint) => order.Add("removed " + viewpoint.Position);
            entering.Added += (in Viewpoint viewpoint) => order.Add("added " + viewpoint.Position);
            var id = leaving.Add(Origin, 50f, 200f);
            var crossing = leaving.All[0];

            Assert.IsTrue(leaving.Remove(id));
            entering.Add(crossing.Position, crossing.CollisionRadius, crossing.DetailRadius);

            CollectionAssert.AreEqual(new[] { "removed " + Origin, "added " + Origin }, order);
            Assert.AreEqual(0, leaving.Count);
            Assert.AreEqual(1, entering.Count);
        }

        private static void AssertViewpoint(in Viewpoint viewpoint, ViewpointId id, Vector3 position,
            float collisionRadius, float detailRadius) {
            Assert.AreEqual(id, viewpoint.Id);
            Assert.AreEqual(position, viewpoint.Position);
            Assert.AreEqual(collisionRadius, viewpoint.CollisionRadius);
            Assert.AreEqual(detailRadius, viewpoint.DetailRadius);
        }
    }
}
