// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Spellbound.Core.Registries.Editor {
    [CustomEditor(typeof(RegistryEntries<>), true)]
    internal sealed class RegistryEntriesInspector : UnityEditor.Editor {
        internal const string RefreshButtonText = "Refresh";

        public override VisualElement CreateInspectorGUI() {
            var root = new VisualElement();
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            root.Add(new Button(Refresh) { text = RefreshButtonText });

            return root;
        }

        internal void Refresh() {
            var entryType = RegistryDefinitions.EntryTypeOf(target.GetType());
            var refreshed = new List<Object>();
            var excluded = RegistryDefinitions.ExcludedPaths(target);

            foreach (var listed in RegistryDefinitions.ListedEntries(target)) {
                if (entryType.IsInstanceOfType(listed) && !refreshed.Contains(listed))
                    refreshed.Add(listed);
            }

            foreach (var definition in RegistryDefinitions.FindDefinitions(entryType)) {
                if (!refreshed.Contains(definition) && !excluded.Contains(AssetDatabase.GetAssetPath(definition)))
                    refreshed.Add(definition);
            }

            serializedObject.Update();
            var entries = serializedObject.FindProperty(RegistryDefinitions.EntriesField);
            entries.arraySize = refreshed.Count;

            for (var index = 0; index < refreshed.Count; index++)
                entries.GetArrayElementAtIndex(index).objectReferenceValue = refreshed[index];

            serializedObject.ApplyModifiedProperties();
        }
    }
}
