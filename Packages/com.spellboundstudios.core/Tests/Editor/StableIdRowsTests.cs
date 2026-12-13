// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Spellbound.Core.StableIds;

namespace Spellbound.Core.Editor.Tests {
    public class StableIdRowsTests {
        private struct ValueRow {
            public StableId Id;
            public string Label;
        }

        private sealed class ObjectRow {
            public StableId Id;
            public string Label;
        }

        private static readonly Func<ValueRow, StableId> ValueIdOf = row => row.Id;

        private static readonly Func<ValueRow, StableId, ValueRow> ValueWithId = (row, id) => {
            row.Id = id;
            return row;
        };

        private static readonly Func<ObjectRow, StableId> ObjectIdOf = row => row.Id;

        private static readonly Func<ObjectRow, StableId, ObjectRow> ObjectWithId = (row, id) => {
            row.Id = id;
            return row;
        };

        private static List<ValueRow> ValueRows(params ulong[] ids) =>
            ids.Select((id, index) => new ValueRow { Id = new StableId(id), Label = "row " + index }).ToList();

        private static List<ObjectRow> ObjectRows(params ulong[] ids) =>
            ids.Select((id, index) => new ObjectRow { Id = new StableId(id), Label = "row " + index }).ToList();

        [Test]
        public void EnsureUniqueMintsAnIdForEveryRowHoldingNoneAndReturnsTheRowsChanged() {
            var values = ValueRows(0, 7, 0);
            Assert.AreEqual(2, StableIdRows.EnsureUnique(values, ValueIdOf, ValueWithId));
            Assert.IsFalse(values[0].Id.IsNone);
            Assert.AreEqual(new StableId(7), values[1].Id);
            Assert.IsFalse(values[2].Id.IsNone);
            Assert.AreNotEqual(values[0].Id, values[2].Id);
            Assert.AreEqual("row 0", values[0].Label);

            var objects = ObjectRows(0, 7, 0);
            var first = objects[0];
            Assert.AreEqual(2, StableIdRows.EnsureUnique(objects, ObjectIdOf, ObjectWithId));
            Assert.AreSame(first, objects[0]);
            Assert.IsFalse(objects[0].Id.IsNone);
            Assert.AreEqual(new StableId(7), objects[1].Id);
            Assert.IsFalse(objects[2].Id.IsNone);
            Assert.AreNotEqual(objects[0].Id, objects[2].Id);
        }

        [Test]
        public void EnsureUniqueGivesTheLaterOfTwoRowsWithOneIdANewIdAndTheEarlierKeepsItsOwn() {
            var values = ValueRows(3, 5, 5);
            Assert.AreEqual(1, StableIdRows.EnsureUnique(values, ValueIdOf, ValueWithId));
            Assert.AreEqual(new StableId(3), values[0].Id);
            Assert.AreEqual(new StableId(5), values[1].Id);
            Assert.IsFalse(values[2].Id.IsNone);
            Assert.AreNotEqual(new StableId(5), values[2].Id);
            Assert.AreNotEqual(new StableId(3), values[2].Id);
            Assert.AreEqual("row 2", values[2].Label);

            var objects = ObjectRows(3, 5, 5);
            Assert.AreEqual(1, StableIdRows.EnsureUnique(objects, ObjectIdOf, ObjectWithId));
            Assert.AreEqual(new StableId(3), objects[0].Id);
            Assert.AreEqual(new StableId(5), objects[1].Id);
            Assert.IsFalse(objects[2].Id.IsNone);
            Assert.AreNotEqual(new StableId(5), objects[2].Id);
            Assert.AreNotEqual(new StableId(3), objects[2].Id);
        }

        [Test]
        public void EnsureUniqueChangesNoRowAndReturnsZeroWhenEveryIdDiffers() {
            var values = ValueRows(1, 2, 3);
            Assert.AreEqual(0, StableIdRows.EnsureUnique(values, ValueIdOf, ValueWithId));
            CollectionAssert.AreEqual(new[] { 1UL, 2UL, 3UL }, values.Select(row => row.Id.Value));

            var objects = ObjectRows(1, 2, 3);
            Assert.AreEqual(0, StableIdRows.EnsureUnique(objects, ObjectIdOf, ObjectWithId));
            CollectionAssert.AreEqual(new[] { 1UL, 2UL, 3UL }, objects.Select(row => row.Id.Value));
        }

        [Test]
        public void TryFindDuplicateNamesTheTwoRowsOfARepeatedIdAndIsFalseWithoutOne() {
            Assert.IsTrue(StableIdRows.TryFindDuplicate(ValueRows(4, 9, 6, 9), ValueIdOf,
                out var firstIndex, out var duplicateIndex));
            Assert.AreEqual(1, firstIndex);
            Assert.AreEqual(3, duplicateIndex);

            Assert.IsTrue(StableIdRows.TryFindDuplicate(ObjectRows(8, 8), ObjectIdOf,
                out firstIndex, out duplicateIndex));
            Assert.AreEqual(0, firstIndex);
            Assert.AreEqual(1, duplicateIndex);

            Assert.IsFalse(StableIdRows.TryFindDuplicate(ValueRows(4, 9, 6), ValueIdOf,
                out firstIndex, out duplicateIndex));
            Assert.AreEqual(-1, firstIndex);
            Assert.AreEqual(-1, duplicateIndex);

            Assert.IsFalse(StableIdRows.TryFindDuplicate(ObjectRows(0, 2, 0), ObjectIdOf,
                out firstIndex, out duplicateIndex));
            Assert.AreEqual(-1, firstIndex);
            Assert.AreEqual(-1, duplicateIndex);
        }

        [Test]
        public void EnsureUniqueAndTryFindDuplicateRefuseNullArguments() {
            var values = ValueRows(1);
            Assert.Throws<ArgumentNullException>(() => StableIdRows.EnsureUnique(null, ValueIdOf, ValueWithId));
            Assert.Throws<ArgumentNullException>(() => StableIdRows.EnsureUnique(values, null, ValueWithId));
            Assert.Throws<ArgumentNullException>(() => StableIdRows.EnsureUnique(values, ValueIdOf, null));
            Assert.Throws<ArgumentNullException>(() =>
                StableIdRows.TryFindDuplicate<ValueRow>(null, ValueIdOf, out _, out _));
            Assert.Throws<ArgumentNullException>(() => StableIdRows.TryFindDuplicate(values, null, out _, out _));
        }
    }
}
