// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Authoring.Editor {
    internal static class DefinitionReferences {
        private const string StoredElement = ".Array.data[";

        internal static string RevisionLinkRefusal(ScriptableObject asset, string folder) {
            foreach (var (field, target, path) in ExternalLinks(asset)) {
                if (ProjectPaths.IsInside(path, folder) && DefinitionDrafts.IsMarkedRevision(target))
                    return field + " references another revision at " + path + "; point it to the original instead";
            }
            return null;
        }

        internal static IEnumerable<DefinitionReference> OutsideFolder(ScriptableObject asset, string folder) {
            foreach (var (field, linked, path) in ExternalLinks(asset)) {
                if (ProjectPaths.IsInside(path, folder))
                    continue;
                var target = linked;
                if (AssetDatabase.IsSubAsset(target)) {
                    var owner = AssetDatabase.LoadMainAssetAtPath(path) as ScriptableObject;
                    if (DefinitionAssets.IsDefinition(owner))
                        target = owner;
                }
                if (DefinitionAssets.IsDefinition(target))
                    yield return new DefinitionReference(field, target, PackageLabel.Of(target.GetType()));
            }
        }

        private static IEnumerable<(string, ScriptableObject, string)> ExternalLinks(ScriptableObject asset) {
            var ownerPath = AssetDatabase.GetAssetPath(asset);
            foreach (var link in Links(asset, "", ownerPath))
                yield return link;
            if (!AssetDatabase.IsMainAsset(asset))
                yield break;
            foreach (var item in AssetDatabase.LoadAllAssetsAtPath(ownerPath)) {
                if (item == asset || !(item is Registries.StableIdAsset part))
                    continue;
                var identifier = GlobalObjectId.GetGlobalObjectIdSlow(part).targetObjectId;
                foreach (var link in Links(part, $"[{identifier}] {part.name}.", ownerPath))
                    yield return link;
            }
        }

        private static IEnumerable<(string, ScriptableObject, string)> Links(ScriptableObject asset, string prefix,
            string ownerPath) {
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

                    if (path.Length != 0 && path != ownerPath)
                        yield return (prefix + FieldName(property.propertyPath), target, path);
                }
            }

        }

        private static string FieldName(string propertyPath) {
            return propertyPath.Replace(StoredElement, "[");
        }
    }
}
