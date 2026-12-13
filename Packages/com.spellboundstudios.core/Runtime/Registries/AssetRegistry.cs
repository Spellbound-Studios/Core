// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Logging;
using Spellbound.Core.Settings;
using Spellbound.Core.StableIds;
using UnityEngine;

namespace Spellbound.Core.Registries {
    public sealed class AssetRegistry<TEntry> : IStableIdRegistry<TEntry>, IDisposable
            where TEntry : ScriptableObject, IStableIdEntry {
        private readonly Func<IReadOnlyList<TEntry>> _entrySource;
        private readonly Func<TEntry, string> _nameSelector;
        private readonly Action<TEntry> _validateEntry;

        private readonly Dictionary<StableId, TEntry> _byId = new();
        private readonly List<TEntry> _all = new();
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

                return _all.Count;
            }
        }

        public IReadOnlyList<TEntry> All {
            get {
                EnsureLoaded();

                return _all;
            }
        }

        public bool TryGet(StableId id, out TEntry entry) {
            EnsureLoaded();

            if (!id.IsNone)
                return _byId.TryGetValue(id, out entry);

            entry = null;

            return false;
        }

        public TEntry Get(StableId id) => TryGet(id, out var entry) ? entry : null;

        public bool Contains(StableId id) => TryGet(id, out _);

        public TEntry Get(string entryName) {
            RequireNameIndex();
            EnsureLoaded();

            return entryName != null && _byName.TryGetValue(entryName, out var entry) ? entry : null;
        }

        public StableId GetId(string entryName) {
            var entry = Get(entryName);

            if (entry == null) {
                throw new KeyNotFoundException(
                    $"{typeof(TEntry).Name} '{entryName}' is not registered. List it in the registry's entries.");
            }

            return entry.Id;
        }

        public bool TryGetId(string entryName, out StableId id) {
            var entry = Get(entryName);
            id = entry == null ? StableId.None : entry.Id;

            return entry != null;
        }

        public bool IsRegistered(string entryName) => Get(entryName) != null;

        public string GetName(StableId id) {
            RequireNameIndex();

            return TryGet(id, out var entry) ? _nameSelector(entry) : null;
        }

        public bool TryGetName(StableId id, out string entryName) {
            entryName = GetName(id);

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

                        if (entry.Id.IsNone) {
                            Log.Error(
                                $"{typeof(TEntry).Name} '{entry.name}' holds no id, so it was skipped. The editor " +
                                "gives an asset its id when it first imports or loads it; save the project after.");

                            continue;
                        }

                        RejectSharedId(entry);
                        IndexByName(entry);

                        _validateEntry?.Invoke(entry);

                        _byId.Add(entry.Id, entry);
                        _all.Add(entry);
                    }
                }
            }
            catch {
                Clear();

                throw;
            }

            _isLoaded = true;
        }

        private void RejectSharedId(TEntry entry) {
            if (!_byId.TryGetValue(entry.Id, out var existing))
                return;

            throw new InvalidOperationException(
                $"{typeof(TEntry).Name} assets '{existing.name}' and '{entry.name}' both hold the id {entry.Id}. The " +
                "editor reports this when they are imported. Keep the one other content refers to, then duplicate " +
                "the other and delete it: the duplicate gets a new id.");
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
            _byId.Clear();
            _all.Clear();
            _byName.Clear();
            _isLoaded = false;
        }
    }
}
