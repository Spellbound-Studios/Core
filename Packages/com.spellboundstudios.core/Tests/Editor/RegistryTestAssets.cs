// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using Spellbound.Core.StableIds;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public static class RegistryTestAssets {
        public static RegistryTestDefinition Definition(ulong idValue, string definitionName) {
            var definition = ScriptableObject.CreateInstance<RegistryTestDefinition>();
            definition.id = new StableId(idValue);
            definition.definitionName = definitionName;
            definition.name = definitionName;

            return definition;
        }

        public static RegistryTestEntries Entries(params RegistryTestDefinition[] definitions) {
            var entries = ScriptableObject.CreateInstance<RegistryTestEntries>();
            List(entries, definitions);

            return entries;
        }

        public static void List(RegistryTestEntries entries, IReadOnlyList<RegistryTestDefinition> definitions) {
            Fill(entries, "entries", definitions);
        }

        public static void Exclude(RegistryTestEntries entries, params RegistryTestDefinition[] definitions) {
            using var serializedEntries = new SerializedObject(entries);
            var list = serializedEntries.FindProperty("excluded");
            list.arraySize = definitions.Length;

            for (var index = 0; index < definitions.Length; index++)
                list.GetArrayElementAtIndex(index).stringValue = AssetDatabase.GetAssetPath(definitions[index]);

            serializedEntries.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Fill(RegistryTestEntries entries, string field,
            IReadOnlyList<RegistryTestDefinition> definitions) {
            using var serializedEntries = new SerializedObject(entries);
            var list = serializedEntries.FindProperty(field);
            list.arraySize = definitions.Count;

            for (var index = 0; index < definitions.Count; index++)
                list.GetArrayElementAtIndex(index).objectReferenceValue = definitions[index];

            serializedEntries.ApplyModifiedPropertiesWithoutUndo();
        }

        public static T Save<T>(T asset, string folder) where T : Object {
            AssetDatabase.CreateAsset(asset, folder + "/" + asset.name + ".asset");

            return asset;
        }
    }
}
