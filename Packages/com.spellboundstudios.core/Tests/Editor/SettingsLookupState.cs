// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Settings;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public sealed class SettingsLookupState : IDisposable {
        public readonly List<(Type type, SettingsAsset instance)> Changes = new();

        public SettingsLookupState(bool readsStoredAssets) {
            ForgetEverything();
            SettingsLookup.ReadsStoredAssets = readsStoredAssets;
            CoreKit.Settings.Changed += Record;
        }

        public static MethodInfo PlaySessionReset =>
            typeof(SettingsLookup).GetMethod("ResetForPlaySession", BindingFlags.NonPublic | BindingFlags.Static);

        public static SettingsManifest Manifest(params (Type keyType, SettingsAsset asset)[] listed) {
            var manifest = ScriptableObject.CreateInstance<SettingsManifest>();
            var entries = new List<SettingsManifestEntry>();

            foreach (var (keyType, asset) in listed) {
                entries.Add(new SettingsManifestEntry(keyType.FullName, asset));
            }

            manifest.List(entries);
            return manifest;
        }

        public static void ForgetEverything() {
            var reset = PlaySessionReset;
            Assert.IsNotNull(reset, "The settings lookup has no play session reset.");
            reset.Invoke(null, null);
        }

        public void Dispose() {
            CoreKit.Settings.Changed -= Record;
            SettingsLookup.ReadsStoredAssets = true;
            ForgetEverything();
        }

        private void Record(Type type, SettingsAsset instance) {
            Changes.Add((type, instance));
        }
    }
}
