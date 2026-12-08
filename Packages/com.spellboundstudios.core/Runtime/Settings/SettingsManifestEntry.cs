// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using UnityEngine;

namespace Spellbound.Core.Settings {
    [Serializable]
    internal struct SettingsManifestEntry {
        [SerializeField] private string keyTypeName;
        [SerializeField] private SettingsAsset asset;

        public SettingsManifestEntry(string keyTypeName, SettingsAsset asset) {
            this.keyTypeName = keyTypeName;
            this.asset = asset;
        }

        public string KeyTypeName => keyTypeName;
        public SettingsAsset Asset => asset;
    }
}
