// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Authoring.Editor {
    internal static class DefinitionReferences {
        private const string StoredElement = ".Array.data[";

        public static IReadOnlyList<DefinitionReference> OutsideFolder(ScriptableObject asset, string folder) {
            var references = new List<DefinitionReference>();

            if (asset == null) {
                return references;
            }

            var ownerPath = AssetDatabase.GetAssetPath(asset);
            Collect(asset, "", ownerPath, folder, references);
            if (AssetDatabase.IsMainAsset(asset)) {
                foreach (var item in AssetDatabase.LoadAllAssetsAtPath(ownerPath)) {
                    if (item != asset && item is Registries.StableIdAsset part)
                        Collect(part, part.name + ".", ownerPath, folder, references);
                }
            }
            return references;
        }

        private static void Collect(ScriptableObject asset, string prefix, string ownerPath, string folder,
            List<DefinitionReference> references) {
            using (var serialized = new SerializedObject(asset)) {
                var property = serialized.GetIterator();
                var visited = new HashSet<long>();
                var descend = true;
                while (property.Next(descend)) {
                    descend = property.propertyType != SerializedPropertyType.ManagedReference ||
                              visited.Add(property.managedReferenceId);
                    if (property.propertyType != SerializedPropertyType.ObjectReference
                        || !(property.objectReferenceValue is ScriptableObject target) || target == asset) {
                        continue;
                    }

                    var path = ProjectPaths.Normalize(AssetDatabase.GetAssetPath(target));

                    if (path.Length == 0 || path == ownerPath || ProjectPaths.IsInside(path, folder)) {
                        continue;
                    }

                    if (AssetDatabase.IsSubAsset(target))
                        target = AssetDatabase.LoadMainAssetAtPath(path) as ScriptableObject;
                    if (!DefinitionAssets.IsDefinition(target))
                        continue;
                    references.Add(new DefinitionReference(prefix + FieldName(property.propertyPath), target,
                        PackageLabel.Of(target.GetType())));
                }
            }

        }

        private static string FieldName(string propertyPath) {
            return propertyPath.Replace(StoredElement, "[");
        }
    }
}
