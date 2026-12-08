// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Logging;
using Spellbound.Core.Settings;
using UnityEngine;

namespace Spellbound.Core.Registries {
    public sealed class AssetRegistry<TEntry> : IRegistry<TEntry>, IDisposable
            where TEntry : ScriptableObject, IRegistryEntry {
        private readonly Func<IReadOnlyList<TEntry>> _entrySource;
        private readonly Func<TEntry, string> _nameSelector;
        private readonly Action<TEntry> _validateEntry;

        private readonly HashRegistry<TEntry> _entries = new();
        private readonly Dictionary<string, TEntry> _byName = new();

        private Action<Type, SettingsAsset> _settingsChanged;
        private bool _isLoaded;

        public AssetRegistry(
            Func<IReadOnlyList<TEntry>> entrySource,
            Func<TEntry, string> nameSelector = null,
            Action<TEntry> validateEntry = null) {
            _entrySource = entrySource ?? throw new ArgumentNullException(nameof(entrySource));
            _nameSelector = nameSelector;
            _validateEntry = validateEntry;
        }

        public static AssetRegistry<TEntry> FromEntriesAsset<TEntries>(
            Func<TEntry, string> nameSelector = null,
            Action<TEntry> validateEntry = null)
                where TEntries : RegistryEntries<TEntry> {
            var warnedUnassigned = false;

            var registry = new AssetRegistry<TEntry>(() => {
                if (CoreKit.Settings.TryGet<TEntries>(out var entriesAsset))
                    return entriesAsset.Entries;

                if (!warnedUnassigned) {
                    warnedUnassigned = true;
                    Log.Emit(LogLevel.Warning,
                        $"No {typeof(TEntries).Name} entries asset is assigned, so the {typeof(TEntry).Name} " +
                        "registry is empty. Create or assign one under Project Settings, Spellbound.");
                }

                return Array.Empty<TEntry>();
            }, nameSelector, validateEntry);

            registry._settingsChanged = (settingsType, _) => {
                if (typeof(TEntries).IsAssignableFrom(settingsType))
                    registry.Reset();
            };
            CoreKit.Settings.Changed += registry._settingsChanged;

            return registry;
        }

        public int Count {
            get {
                EnsureLoaded();

                return _entries.Count;
            }
        }

        public IReadOnlyList<TEntry> All {
            get {
                EnsureLoaded();

                return _entries.All;
            }
        }

        public bool TryGet(uint hash, out TEntry entry) {
            EnsureLoaded();

            return _entries.TryGet(hash, out entry);
        }

        public TEntry Get(uint hash) {
            EnsureLoaded();

            return _entries.TryGet(hash, out var entry) ? entry : null;
        }

        public bool Contains(uint hash) {
            EnsureLoaded();

            return _entries.Contains(hash);
        }

        public TEntry Get(string entryName) {
            RequireNameIndex();
            EnsureLoaded();

            return entryName != null && _byName.TryGetValue(entryName, out var entry) ? entry : null;
        }

        public uint GetHash(string entryName) {
            var entry = Get(entryName);

            if (entry == null) {
                throw new KeyNotFoundException(
                    $"{typeof(TEntry).Name} '{entryName}' is not registered. List it in the registry's entries.");
            }

            return entry.Hash;
        }

        public bool TryGetHash(string entryName, out uint hash) {
            var entry = Get(entryName);
            hash = entry == null ? 0u : entry.Hash;

            return entry != null;
        }

        public bool IsRegistered(string entryName) => Get(entryName) != null;

        public string GetName(uint hash) {
            RequireNameIndex();
            EnsureLoaded();

            return _entries.TryGet(hash, out var entry) ? _nameSelector(entry) : null;
        }

        public bool TryGetName(uint hash, out string entryName) {
            entryName = GetName(hash);

            return entryName != null;
        }

        public void EnsureLoaded() {
            if (_isLoaded)
                return;

            Load();
        }

        public void Reload() {
            Clear();
            Load();
        }

        public void Reset() => Clear();

        public void Dispose() {
            if (_settingsChanged == null)
                return;

            CoreKit.Settings.Changed -= _settingsChanged;
            _settingsChanged = null;
        }

        private void Load() {
            try {
                var loaded = _entrySource();

                if (loaded != null) {
                    foreach (var entry in loaded) {
                        if (entry == null)
                            continue;

                        if (entry.Hash == 0u) {
                            Log.Error(
                                $"{typeof(TEntry).Name} '{entry.name}' has no stamped identity; select the " +
                                "asset once in the editor so it restamps, then save the project. Entry skipped.");

                            continue;
                        }

                        RejectHashCollision(entry);
                        IndexByName(entry);

                        _validateEntry?.Invoke(entry);

                        _entries.Add(entry);
                    }
                }
            }
            catch {
                Clear();

                throw;
            }

            _isLoaded = true;
        }

        private void RejectHashCollision(TEntry entry) {
            if (!_entries.TryGet(entry.Hash, out var existing))
                return;

            throw new InvalidOperationException(
                $"{typeof(TEntry).Name} hash collision: asset '{entry.name}' collides with '{existing.name}' at hash " +
                $"{entry.Hash}. Regenerate one asset's GUID to resolve.");
        }

        private void IndexByName(TEntry entry) {
            if (_nameSelector == null)
                return;

            var entryName = _nameSelector(entry);

            if (string.IsNullOrEmpty(entryName)) {
                throw new InvalidOperationException(
                    $"{typeof(TEntry).Name} asset '{entry.name}' has an empty name. This registry indexes by name, " +
                    "so every entry needs one.");
            }

            if (_byName.TryAdd(entryName, entry))
                return;

            throw new InvalidOperationException(
                $"Duplicate {typeof(TEntry).Name} name: '{entryName}' (asset '{entry.name}') is already registered " +
                $"by asset '{_byName[entryName].name}'. Names must be unique, rename one.");
        }

        private void RequireNameIndex() {
            if (_nameSelector != null)
                return;

            throw new InvalidOperationException(
                $"AssetRegistry<{typeof(TEntry).Name}> was built without a name selector, so it cannot resolve by " +
                "name. Pass one to the constructor.");
        }

        private void Clear() {
            _entries.Clear();
            _byName.Clear();
            _isLoaded = false;
        }
    }
}
