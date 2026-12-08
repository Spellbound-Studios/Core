// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using UnityEditor;

namespace Spellbound.Core.Settings.Editor {
    internal static class SettingsConfigObjects {
        [InitializeOnLoadMethod]
        private static void AttachToLookup() {
            SettingsLookup.ReadStoredAssetsWith(Find);
        }

        internal static SettingsAsset Find(Type settingsType) {
            if (!EditorBuildSettings.TryGetConfigObject(settingsType.FullName, out SettingsAsset asset)) {
                return null;
            }

            return settingsType.IsInstanceOfType(asset) ? asset : null;
        }
    }
}
