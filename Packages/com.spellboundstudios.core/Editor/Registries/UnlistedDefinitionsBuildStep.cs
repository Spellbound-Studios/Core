// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Logging;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Registries.Editor {
    internal sealed class UnlistedDefinitionsBuildStep : IPreprocessBuildWithContext {
        public int callbackOrder => PreloadedSettingsBuildStep.Order + 1;

        public void OnPreprocessBuild(BuildCallbackContext context) {
            foreach (var definition in UnlistedDefinitions()) {
                Log.Emit(LogLevel.Warning,
                    $"'{AssetDatabase.GetAssetPath(definition)}' is a {definition.GetType().Name} that no assigned " +
                    "entries asset lists, so the build's registry will not hold it. Press Refresh on the entries " +
                    "asset to list it.", definition);
            }
        }

        internal static List<Object> UnlistedDefinitions() {
            var entryTypes = new HashSet<Type>();
            var accountedFor = new HashSet<Object>();
            var excluded = new HashSet<string>(StringComparer.Ordinal);

            foreach (var entriesType in RegistryDefinitions.EntriesTypes()) {
                var entriesAsset = SettingsConfigObjects.Find(entriesType);
                entryTypes.Add(RegistryDefinitions.EntryTypeOf(entriesType));
                accountedFor.UnionWith(RegistryDefinitions.ListedEntries(entriesAsset));
                excluded.UnionWith(RegistryDefinitions.ExcludedPaths(entriesAsset));
            }

            var unlisted = new List<Object>();

            foreach (var entryType in entryTypes) {
                foreach (var definition in RegistryDefinitions.FindDefinitions(entryType)) {
                    if (accountedFor.Contains(definition) || unlisted.Contains(definition))
                        continue;

                    if (!excluded.Contains(AssetDatabase.GetAssetPath(definition)))
                        unlisted.Add(definition);
                }
            }

            return unlisted;
        }
    }
}
