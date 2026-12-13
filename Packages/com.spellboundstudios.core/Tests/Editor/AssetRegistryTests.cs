// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Registries;
using Spellbound.Core.StableIds;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class AssetRegistryTests {
        private class Entry : ScriptableObject, IStableIdEntry {
            public StableId Id { get; private set; }
            public string EntryName { get; private set; }

            public static Entry Create(ulong idValue, string entryName = null, string assetName = null) {
                var entry = CreateInstance<Entry>();
                entry.Id = new StableId(idValue);
                entry.EntryName = entryName;
                entry.name = assetName ?? entryName ?? $"Entry{idValue}";

                return entry;
            }
        }

        private readonly List<Entry> _created = new();

        private Entry Make(ulong idValue, string entryName = null, string assetName = null) {
            var entry = Entry.Create(idValue, entryName, assetName);
            _created.Add(entry);

            return entry;
        }

        private static StableId Id(ulong value) => new(value);

        private static Func<IReadOnlyList<Entry>> SourceOf(params Entry[] entries) => () => entries;

        [TearDown]
        public void TearDown() {
            foreach (var entry in _created)
                UnityEngine.Object.DestroyImmediate(entry);

            _created.Clear();
        }

        [Test]
        public void LoadsLazilyOnFirstAccess() {
            var loads = 0;
            var registry = new AssetRegistry<Entry>(() => {
                loads++;

                return new[] { Make(1), Make(2) };
            });

            Assert.AreEqual(0, loads);
            Assert.AreEqual(2, registry.Count);
            Assert.AreEqual(1, loads);

            _ = registry.All;

            Assert.AreEqual(1, loads);
        }

        [Test]
        public void AnEntryIsFoundByItsIdAndNoneOrAnIdNobodyHoldsFindsNothing() {
            var entry = Make(0x0123456789ABCDEF);
            var registry = new AssetRegistry<Entry>(SourceOf(entry, Make(1)));

            Assert.AreSame(entry, registry.Get(entry.Id));
            Assert.IsTrue(registry.TryGet(entry.Id, out var resolved));
            Assert.AreSame(entry, resolved);
            Assert.IsTrue(registry.Contains(entry.Id));

            foreach (var missing in new[] { StableId.None, Id(99) }) {
                Assert.IsNull(registry.Get(missing), missing.ToString());
                Assert.IsFalse(registry.TryGet(missing, out var nothing), missing.ToString());
                Assert.IsNull(nothing);
                Assert.IsFalse(registry.Contains(missing), missing.ToString());
            }
        }

        [Test]
        public void AnIdHeldByTwoEntriesThrowsNamingBothAndAnEntryHoldingNoneIsSkippedWithAnError() {
            var registry = new AssetRegistry<Entry>(
                SourceOf(Make(3, assetName: "First"), Make(3, assetName: "Second")));

            var exception = Assert.Throws<InvalidOperationException>(() => registry.EnsureLoaded());

            StringAssert.Contains("'First'", exception.Message);
            StringAssert.Contains("'Second'", exception.Message);
            StringAssert.Contains(Id(3).ToString(), exception.Message);

            var held = Make(5);
            var withNone = new AssetRegistry<Entry>(SourceOf(Make(0, assetName: "Unminted"), held));
            var sink = new RecordingLogSink(LogLevel.Verbose);

            using (Log.SuspendSinks())
            using (Log.AddScopedSink(sink, null, LogLevel.Verbose)) {
                Assert.AreEqual(1, withNone.Count);
                Assert.AreSame(held, withNone.Get(held.Id));
            }

            Assert.AreEqual(1, sink.CountOf(LogLevel.Error),
                string.Join("\n", sink.Entries.Select(entry => entry.Message)));
            Assert.IsTrue(sink.Contains(LogLevel.Error, "'Unminted'"));
        }

        [Test]
        public void ANameGivesItsEntrysIdAndThatIdGivesTheNameBack() {
            var entry = Make(7, "Vitality");
            var registry = new AssetRegistry<Entry>(SourceOf(entry), entry => entry.EntryName);

            Assert.AreSame(entry, registry.Get("Vitality"));
            Assert.AreEqual(Id(7), registry.GetId("Vitality"));
            Assert.IsTrue(registry.TryGetId("Vitality", out var id));
            Assert.AreEqual(Id(7), id);
            Assert.IsTrue(registry.IsRegistered("Vitality"));
            Assert.AreEqual("Vitality", registry.GetName(id));
            Assert.IsTrue(registry.TryGetName(id, out var entryName));
            Assert.AreEqual("Vitality", entryName);
            Assert.IsFalse(registry.TryGetName(Id(8), out _));
        }

        [Test]
        public void UnknownNameFailsWithoutThrowingOnTryPath() {
            var registry = new AssetRegistry<Entry>(SourceOf(Make(7, "Vitality")), entry => entry.EntryName);

            Assert.IsNull(registry.Get("Strength"));
            Assert.IsFalse(registry.IsRegistered("Strength"));
            Assert.IsFalse(registry.TryGetId("Strength", out var id));
            Assert.AreEqual(StableId.None, id);
            Assert.Throws<KeyNotFoundException>(() => registry.GetId("Strength"));
        }

        [Test]
        public void NameLookupWithoutSelectorThrows() {
            var registry = new AssetRegistry<Entry>(SourceOf(Make(7, "Vitality")));

            Assert.Throws<InvalidOperationException>(() => registry.Get("Vitality"));
            Assert.Throws<InvalidOperationException>(() => registry.GetName(Id(7)));
        }

        [Test]
        public void NullEntryIsSkipped() {
            var registry = new AssetRegistry<Entry>(() => new[] { null, Make(5) });

            Assert.AreEqual(1, registry.Count);
        }

        [Test]
        public void DuplicateNameThrows() {
            var registry = new AssetRegistry<Entry>(
                SourceOf(Make(1, "Vitality", "A"), Make(2, "Vitality", "B")), entry => entry.EntryName);

            var exception = Assert.Throws<InvalidOperationException>(() => registry.EnsureLoaded());

            StringAssert.Contains("Vitality", exception.Message);
        }

        [Test]
        public void EmptyNameThrows() {
            var registry = new AssetRegistry<Entry>(SourceOf(Make(1, assetName: "Unnamed")), entry => entry.EntryName);

            Assert.Throws<InvalidOperationException>(() => registry.EnsureLoaded());
        }

        [Test]
        public void ValidatorRunsForEveryEntry() {
            var validated = new List<StableId>();
            var registry = new AssetRegistry<Entry>(
                SourceOf(Make(1), Make(2)), validateEntry: entry => validated.Add(entry.Id));

            registry.EnsureLoaded();

            CollectionAssert.AreEqual(new[] { Id(1), Id(2) }, validated);
        }

        [Test]
        public void ValidatorFailureIsRetriedOnNextAccess() {
            var attempts = 0;
            var registry = new AssetRegistry<Entry>(
                () => {
                    attempts++;

                    return attempts == 1 ? new[] { Make(1), Make(2) } : new[] { Make(1) };
                },
                validateEntry: entry => {
                    if (entry.Id == Id(2))
                        throw new InvalidOperationException("bad entry");
                });

            Assert.Throws<InvalidOperationException>(() => registry.EnsureLoaded());
            Assert.AreEqual(1, registry.Count);
            Assert.AreEqual(2, attempts);
        }

        [Test]
        public void ResetClearsAndReloadsOnNextAccess() {
            var loads = 0;
            var registry = new AssetRegistry<Entry>(() => {
                loads++;

                return new[] { Make(1) };
            });

            registry.EnsureLoaded();
            registry.Reset();

            Assert.AreEqual(1, loads);
            Assert.AreEqual(1, registry.Count);
            Assert.AreEqual(2, loads);
        }

        [Test]
        public void ReloadPicksUpNewEntries() {
            var loads = 0;
            var registry = new AssetRegistry<Entry>(() => {
                loads++;

                return loads == 1
                        ? new[] { Make(1, "Vitality") }
                        : new[] { Make(1, "Vitality"), Make(2, "Strength") };
            }, entry => entry.EntryName);

            Assert.AreEqual(1, registry.Count);

            registry.Reload();

            Assert.AreEqual(2, registry.Count);
            Assert.AreEqual(Id(2), registry.GetId("Strength"));
        }

        [Test]
        public void EmptyListIsNotAnError() {
            var registry = new AssetRegistry<Entry>(() => Array.Empty<Entry>());

            Assert.AreEqual(0, registry.Count);
            Assert.IsEmpty(registry.All);
        }

        [Test]
        public void ImplementsTheStableIdRegistryContractForPacking() {
            var entry = Make(11);
            IStableIdRegistry<Entry> registry = new AssetRegistry<Entry>(SourceOf(entry));

            Assert.AreEqual(1, registry.Count);
            Assert.AreSame(entry, registry.Get(entry.Id));
            Assert.IsFalse(typeof(IRegistry<Entry>).IsAssignableFrom(typeof(AssetRegistry<Entry>)));
        }
    }
}
