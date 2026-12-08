// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using UnityEngine;

namespace Spellbound.Core.Settings {
    public sealed class SettingsManifest : ScriptableObject {
        [SerializeField] private List<SettingsManifestEntry> entries = new();

        internal IReadOnlyList<SettingsManifestEntry> Entries => entries;

        internal void List(IEnumerable<SettingsManifestEntry> listed) {
            entries.Clear();
            entries.AddRange(listed);
        }

        private void OnEnable() {
            SettingsLookup.Announce(this);
        }
    }
}
