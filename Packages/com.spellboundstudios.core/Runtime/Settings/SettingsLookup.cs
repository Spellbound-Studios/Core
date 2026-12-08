// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Logging;
using UnityEngine;

namespace Spellbound.Core.Settings {
    internal static class SettingsLookup {
        private static readonly Dictionary<Type, SettingsAsset> Defaults = new();
        private static readonly Dictionary<Type, SettingsAsset> Announced = new();
        private static readonly Dictionary<Type, SettingsAsset> Overrides = new();
        private static Func<Type, SettingsAsset> _storedAssets;
        private static int _session;

#if UNITY_EDITOR
        internal static bool ReadsStoredAssets { get; set; } = true;
#else
        internal static bool ReadsStoredAssets { get; set; }
#endif

        internal static event Action<Type, SettingsAsset> Changed;

        internal static T Get<T>() where T : SettingsAsset {
            var type = typeof(T);
            var found = Find(type);
            return (T)(found != null ? found : KeptDefault(type));
        }

        internal static bool TryGet<T>(out T settings) where T : SettingsAsset {
            var found = Find(typeof(T));
            settings = found != null ? (T)found : null;
            return settings != null;
        }

        internal static IDisposable Override(Type type, SettingsAsset instance) {
            if (instance == null) {
                throw new ArgumentNullException(nameof(instance));
            }

            var hadPrevious = Overrides.TryGetValue(type, out var previous);
            Overrides[type] = instance;
            Changed?.Invoke(type, instance);
            return new OverrideScope(type, hadPrevious, previous, _session);
        }

        internal static void Announce(SettingsManifest manifest) {
            if (ReadsStoredAssets || manifest == null) {
                return;
            }

            foreach (var entry in manifest.Entries) {
                var keyType = KeyTypeOf(entry);

                if (keyType != null) {
                    Accept(keyType, entry.Asset);
                }
            }
        }

        internal static void ReadStoredAssetsWith(Func<Type, SettingsAsset> reader) {
            _storedAssets = reader;

            if (!ReadsStoredAssets || reader == null || Defaults.Count == 0) {
                return;
            }

            var keptTypes = new List<Type>(Defaults.Keys);

            foreach (var type in keptTypes) {
                if (Overrides.ContainsKey(type)) {
                    continue;
                }

                var stored = reader(type);

                if (stored != null) {
                    Changed?.Invoke(type, stored);
                }
            }
        }

        internal static void RaiseChangedForStoredAsset(Type type) {
            if (Overrides.ContainsKey(type)) {
                return;
            }

            var found = Find(type);
            Changed?.Invoke(type, found != null ? found : KeptDefault(type));
        }

        private static Type KeyTypeOf(SettingsManifestEntry entry) {
            if (entry.Asset == null) {
                return null;
            }

            for (var type = entry.Asset.GetType(); type != typeof(SettingsAsset); type = type.BaseType) {
                if (type.FullName == entry.KeyTypeName) {
                    return type;
                }
            }

            return null;
        }

        private static void Accept(Type type, SettingsAsset asset) {
            Announced.TryGetValue(type, out var previous);

            if (ReferenceEquals(previous, asset)) {
                return;
            }

            if (previous != null) {
                Log.Emit(LogLevel.Warning, "Two " + type.FullName + " settings assets were announced: '" + asset.name
                    + "' now applies in place of '" + previous.name + "'.", asset);
            }

            Announced[type] = asset;

            if (!Overrides.ContainsKey(type)) {
                Changed?.Invoke(type, asset);
            }
        }

        private static SettingsAsset Find(Type type) {
            if (Overrides.TryGetValue(type, out var overriding)) {
                return overriding;
            }

            if (ReadsStoredAssets) {
                var stored = _storedAssets?.Invoke(type);
                return stored != null ? stored : null;
            }

            return Announced.TryGetValue(type, out var announced) && announced != null ? announced : null;
        }

        private static SettingsAsset KeptDefault(Type type) {
            if (Defaults.TryGetValue(type, out var kept) && kept != null) {
                return kept;
            }

            if (type.IsAbstract || type.ContainsGenericParameters) {
                throw new ArgumentException("The settings type " + type.FullName
                                            + " is abstract or generic, so it has no default to create.");
            }

            kept = (SettingsAsset)ScriptableObject.CreateInstance(type);
            kept.name = type.Name;
            kept.hideFlags = HideFlags.DontSave;
            Defaults[type] = kept;
            return kept;
        }

        private static void Close(OverrideScope scope) {
            if (scope.Session != _session) {
                return;
            }

            if (scope.HadPrevious) {
                Overrides[scope.Type] = scope.Previous;
            }
            else {
                Overrides.Remove(scope.Type);
            }

            var found = Find(scope.Type);
            Changed?.Invoke(scope.Type, found != null ? found : KeptDefault(scope.Type));
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession() {
            Defaults.Clear();
            Announced.Clear();
            Overrides.Clear();
            _session++;
        }
#endif

        private sealed class OverrideScope : IDisposable {
            private bool _closed;

            public OverrideScope(Type type, bool hadPrevious, SettingsAsset previous, int session) {
                Type = type;
                HadPrevious = hadPrevious;
                Previous = previous;
                Session = session;
            }

            public Type Type { get; }
            public bool HadPrevious { get; }
            public SettingsAsset Previous { get; }
            public int Session { get; }

            public void Dispose() {
                if (_closed) {
                    return;
                }

                _closed = true;
                Close(this);
            }
        }
    }
}
