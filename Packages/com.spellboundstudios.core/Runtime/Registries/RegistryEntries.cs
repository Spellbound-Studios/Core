// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using Spellbound.Core.Settings;
using UnityEngine;

namespace Spellbound.Core.Registries {
    internal interface IRegistryExclusions {
        IReadOnlyList<string> Excluded { get; }
    }

    public abstract class RegistryEntries<TEntry> : SettingsAsset, IRegistryExclusions
        where TEntry : ScriptableObject, IRegistryEntry {
        [SerializeField] private List<TEntry> entries = new();
        [SerializeField] private List<string> excluded = new();

        public IReadOnlyList<TEntry> Entries => entries;
        public IReadOnlyList<string> Excluded => excluded;
    }
}
