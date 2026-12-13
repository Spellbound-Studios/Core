// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Registries;
using Spellbound.Core.StableIds;

namespace Spellbound.Core.Editor.Tests {
    public class RegistryPackerTests {
        private readonly List<StableIdTestAsset> _created = new();

        [TearDown]
        public void DestroyTheEntries() {
            foreach (var entry in _created)
                UnityEngine.Object.DestroyImmediate(entry);

            _created.Clear();
        }

        [Test]
        public void AnEntryWrittenAndReadBackThroughTheRegistryTakesEightBytesAndAMissingOrUnheldIdReadsNothing() {
            var entry = Make(0x0123456789ABCDEF);
            var registry = new AssetRegistry<StableIdTestAsset>(() => new[] { entry, Make(2) });

            Assert.AreSame(entry, RoundTrip(entry, registry, out var written));
            Assert.AreEqual(8, written);

            IStableIdEntry missing = null;
            Assert.IsNull(RoundTrip(missing, registry, out written));
            Assert.AreEqual(8, written);

            var unheld = Make(99);
            Assert.IsNull(RoundTrip(unheld, registry, out written));
            Assert.AreEqual(8, written);

            Assert.IsNull(RoundTrip(entry, null, out written));

            var buffer = new byte[8];
            var writing = new Span<byte>(buffer);
            RegistryPacker.Write(ref writing, entry);
            var reading = new ReadOnlySpan<byte>(buffer);
            Assert.AreSame(entry, RegistryPacker.Read(ref reading, registry));
        }

        [Test]
        public void IStableIdEntry_CustomImplementation() {
            var id = new StableId(0x0A0B0C0D0E0F1011);
            var buffer = new byte[8];
            var writing = new Span<byte>(buffer);
            RegistryPacker.Write(ref writing, new RowEntry(id));

            var reading = new ReadOnlySpan<byte>(buffer);
            Assert.AreEqual(id, StableIdPacker.Read(ref reading));
        }

        [Test]
        public void IStableIdRegistry_CustomImplementation() {
            var entry = new RowEntry(new StableId(42));
            var buffer = new byte[8];
            var writing = new Span<byte>(buffer);
            RegistryPacker.Write(ref writing, entry);

            var reading = new ReadOnlySpan<byte>(buffer);
            Assert.AreSame(entry, RegistryPacker.Read(ref reading, new SingleEntryRegistry(entry)));
        }

        private StableIdTestAsset Make(ulong idValue) {
            var entry = StableIdAsset.Create<StableIdTestAsset>(new StableId(idValue));
            _created.Add(entry);

            return entry;
        }

        private static StableIdTestAsset RoundTrip(IStableIdEntry entry, IStableIdRegistry<StableIdTestAsset> registry,
            out int written) {
            var buffer = new byte[16];
            var writing = new Span<byte>(buffer);
            RegistryPacker.Write(ref writing, entry);
            written = buffer.Length - writing.Length;

            var reading = new ReadOnlySpan<byte>(buffer, 0, written);
            var read = RegistryPacker.Read(ref reading, registry);
            Assert.AreEqual(0, reading.Length, "the read left bytes behind");

            return read;
        }

        private sealed class RowEntry : IStableIdEntry {
            public RowEntry(StableId id) => Id = id;

            public StableId Id { get; }
        }

        private sealed class SingleEntryRegistry : IStableIdRegistry<RowEntry> {
            private readonly RowEntry _entry;

            public SingleEntryRegistry(RowEntry entry) => _entry = entry;

            public int Count => 1;

            public IReadOnlyList<RowEntry> All => new[] { _entry };

            public bool TryGet(StableId id, out RowEntry entry) {
                entry = id == _entry.Id ? _entry : null;

                return entry != null;
            }

            public RowEntry Get(StableId id) => TryGet(id, out var entry) ? entry : null;

            public bool Contains(StableId id) => TryGet(id, out _);
        }
    }
}
