// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Settings;
using Spellbound.Core.Settings.Editor;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Registries.Editor {
    internal static class RegistryDefinitions {
        internal const string EntriesField = "entries";

        private const string SearchFolder = "Assets";
        private const string SamplesFolder = "Assets/Samples/";

        internal static Type EntryTypeOf(Type entriesType) {
            for (var type = entriesType; type != null; type = type.BaseType) {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(RegistryEntries<>))
                    return type.GetGenericArguments()[0];
            }

            return null;
        }

        internal static List<Type> EntriesTypes() {
            var entriesTypes = new List<Type>();

            foreach (var settingsType in TypeCache.GetTypesDerivedFrom<SettingsAsset>()) {
                if (!SettingsTypes.IsAssignable(settingsType))
                    continue;

                if (EntryTypeOf(settingsType) != null)
                    entriesTypes.Add(settingsType);
            }

            return entriesTypes;
        }

        internal static List<Object> FindDefinitions(Type entryType) {
            var definitions = new List<Object>();

            foreach (var guid in AssetDatabase.FindAssets("t:" + entryType.Name, new[] { SearchFolder })) {
                var path = AssetDatabase.GUIDToAssetPath(guid);

                if (path.StartsWith(SamplesFolder, StringComparison.Ordinal))
                    continue;

                var definition = AssetDatabase.LoadAssetAtPath(path, entryType);

                if (definition != null && !definitions.Contains(definition))
                    definitions.Add(definition);
            }

            definitions.Sort((first, second) =>
                string.CompareOrdinal(AssetDatabase.GetAssetPath(first), AssetDatabase.GetAssetPath(second)));

            return definitions;
        }

        internal static List<Object> ListedEntries(Object entriesAsset) =>
            ReferencedEntries(entriesAsset, EntriesField);

        internal static HashSet<string> ExcludedPaths(Object entriesAsset) {
            var paths = new HashSet<string>(StringComparer.Ordinal);

            if (!(entriesAsset is IRegistryExclusions exclusions) || exclusions.Excluded == null)
                return paths;

            foreach (var path in exclusions.Excluded) {
                if (!string.IsNullOrWhiteSpace(path))
                    paths.Add(path.Trim().Replace('\\', '/'));
            }

            return paths;
        }

        private static List<Object> ReferencedEntries(Object entriesAsset, string field) {
            var referenced = new List<Object>();

            if (entriesAsset == null)
                return referenced;

            using var serializedEntries = new SerializedObject(entriesAsset);
            var entries = serializedEntries.FindProperty(field);

            for (var index = 0; index < entries.arraySize; index++) {
                var entry = entries.GetArrayElementAtIndex(index).objectReferenceValue;

                if (entry != null)
                    referenced.Add(entry);
            }

            return referenced;
        }
    }
}
